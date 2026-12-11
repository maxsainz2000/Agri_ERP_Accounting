param(
    [ValidateSet('setup-null-printer', 'use-null', 'use-pdf', 'restore', 'status')]
    [string]$Action = 'status',
    [string]$NullPrinterName = 'VISTA-QA-Null',
    [string]$PdfPrinterName = 'Microsoft Print to PDF',
    [string]$FallbackPrinter = 'EPSON L3110 Series',
    [string]$StatePath = ''
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if ([string]::IsNullOrWhiteSpace($StatePath)) {
    $StatePath = Join-Path $repoRoot 'artifacts\qa-stage\printer-state.json'
}

function Get-DefaultPrinter {
    $printers = @(Get-CimInstance -ClassName Win32_Printer)
    foreach ($p in $printers) {
        if ($p.Default -eq $true) {
            return $p
        }
    }
    return $null
}

function Get-PrinterByName([string]$name) {
    $printers = @(Get-CimInstance -ClassName Win32_Printer)
    foreach ($p in $printers) {
        if ($p.Name -eq $name) {
            return $p
        }
    }
    return $null
}

function Set-DefaultPrinterStrict([string]$targetName) {
    $target = Get-PrinterByName $targetName
    if ($null -eq $target) {
        Write-Error "Printer '$targetName' is not installed on this host."
        exit 1
    }
    $res = Invoke-CimMethod -InputObject $target -MethodName SetDefaultPrinter
    if ($null -ne $res -and $res.ReturnValue -ne 0) {
        Write-Error "SetDefaultPrinter('$targetName') failed with Win32 return code $($res.ReturnValue)."
        exit 1
    }
    $verify = Get-DefaultPrinter
    if ($null -eq $verify -or $verify.Name -ne $targetName) {
        $actual = if ($null -eq $verify) { '<none>' } else { $verify.Name }
        Write-Error "Failed to verify default printer '$targetName' (actual: '$actual')."
        exit 1
    }
}

function Save-OriginalDefaultIfNeeded {
    $current = Get-DefaultPrinter
    if ($null -eq $current) { return }
    if ($current.Name -eq $NullPrinterName -or $current.Name -eq $PdfPrinterName) {
        return
    }
    if (Test-Path $StatePath) {
        try {
            $existing = Get-Content -Path $StatePath -Raw -Encoding UTF8 | ConvertFrom-Json
            if ($null -ne $existing -and -not [string]::IsNullOrWhiteSpace($existing.previousDefault) -and
                $existing.previousDefault -ne $NullPrinterName -and $existing.previousDefault -ne $PdfPrinterName) {
                return
            }
        } catch {
            # Overwrite malformed state file with current real default
        }
    }
    $stateDir = Split-Path -Parent $StatePath
    if (-not (Test-Path $stateDir)) {
        New-Item -ItemType Directory -Path $stateDir -Force | Out-Null
    }
    $payload = [ordered]@{
        previousDefault = $current.Name
        savedAtUtc      = [DateTime]::UtcNow.ToString('o')
    } | ConvertTo-Json -Depth 3
    [System.IO.File]::WriteAllText($StatePath, $payload, $utf8NoBom)
}

switch ($Action) {
    'setup-null-printer' {
        $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
        $principal = [Security.Principal.WindowsPrincipal]::new($identity)
        if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
            $scriptFull = $MyInvocation.MyCommand.Path
            Write-Error "Action 'setup-null-printer' requires an elevated Administrator PowerShell prompt. Run:`n  powershell -ExecutionPolicy Bypass -File `"$scriptFull`" -Action setup-null-printer"
            exit 1
        }

        $driverName = 'Generic / Text Only'
        $driver = Get-PrinterDriver -Name $driverName -ErrorAction SilentlyContinue
        if ($null -eq $driver) {
            Add-PrinterDriver -Name $driverName
        }

        $port = Get-PrinterPort -Name 'NUL:' -ErrorAction SilentlyContinue
        if ($null -eq $port) {
            Add-PrinterPort -Name 'NUL:'
        }

        $existingPrinter = Get-Printer -Name $NullPrinterName -ErrorAction SilentlyContinue
        if ($null -eq $existingPrinter) {
            Add-Printer -Name $NullPrinterName -DriverName $driverName -PortName 'NUL:'
        }

        $verified = Get-Printer -Name $NullPrinterName -ErrorAction SilentlyContinue
        if ($null -eq $verified) {
            Write-Error "Failed to verify installation of '$NullPrinterName'."
            exit 1
        }
        Write-Output "PASS: Virtual null printer '$NullPrinterName' ready (Driver='$driverName', Port='NUL:')."
        exit 0
    }

    'use-null' {
        $nullPrinter = Get-PrinterByName $NullPrinterName
        if ($null -eq $nullPrinter) {
            $scriptFull = $MyInvocation.MyCommand.Path
            Write-Error "Virtual printer '$NullPrinterName' is not installed. Run once as Administrator:`n  powershell -ExecutionPolicy Bypass -File `"$scriptFull`" -Action setup-null-printer"
            exit 1
        }
        Save-OriginalDefaultIfNeeded
        Set-DefaultPrinterStrict $NullPrinterName
        Write-Output "PASS: Default printer switched to '$NullPrinterName'."
        exit 0
    }

    'use-pdf' {
        $pdfPrinter = Get-PrinterByName $PdfPrinterName
        if ($null -eq $pdfPrinter) {
            Write-Error "Printer '$PdfPrinterName' is not installed."
            exit 1
        }
        Save-OriginalDefaultIfNeeded
        Set-DefaultPrinterStrict $PdfPrinterName
        Write-Output "PASS: Default printer temporarily switched to '$PdfPrinterName'."
        exit 0
    }

    'restore' {
        $target = $FallbackPrinter
        if (Test-Path $StatePath) {
            try {
                $state = Get-Content -Path $StatePath -Raw -Encoding UTF8 | ConvertFrom-Json
                if ($null -ne $state -and -not [string]::IsNullOrWhiteSpace($state.previousDefault) -and
                    $state.previousDefault -ne $NullPrinterName -and $state.previousDefault -ne $PdfPrinterName) {
                    $target = [string]$state.previousDefault
                }
            } catch {
                $target = $FallbackPrinter
            }
        }

        $targetPrinter = Get-PrinterByName $target
        if ($null -eq $targetPrinter -and $target -ne $FallbackPrinter) {
            $target = $FallbackPrinter
        }

        Set-DefaultPrinterStrict $target
        if (Test-Path $StatePath) {
            Remove-Item -Path $StatePath -Force
        }
        Write-Output "PASS: Default printer restored to '$target'."
        exit 0
    }

    'status' {
        $defaultPrinter = Get-DefaultPrinter
        $nullPrinter = Get-PrinterByName $NullPrinterName
        $pdfPrinter = Get-PrinterByName $PdfPrinterName
        $savedState = $null
        if (Test-Path $StatePath) {
            try {
                $savedState = Get-Content -Path $StatePath -Raw -Encoding UTF8 | ConvertFrom-Json
            } catch {
                $savedState = $null
            }
        }
        $statusObj = [ordered]@{
            currentDefault      = if ($null -ne $defaultPrinter) { $defaultPrinter.Name } else { $null }
            nullPrinterName     = $NullPrinterName
            nullPrinterReady    = ($null -ne $nullPrinter)
            pdfPrinterReady     = ($null -ne $pdfPrinter)
            fallbackPrinter     = $FallbackPrinter
            savedPreviousDefault= if ($null -ne $savedState) { $savedState.previousDefault } else { $null }
        }
        Write-Output ($statusObj | ConvertTo-Json -Depth 3)
        exit 0
    }
}
