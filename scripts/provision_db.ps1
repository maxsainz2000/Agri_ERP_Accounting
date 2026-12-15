param(
    [string]$Database = 'vista_central',
    [string]$DbHost = '127.0.0.1',
    [int]$Port = 3306,
    [string]$AdminUser = 'root',
    [string]$AdminPwd = '',
    [switch]$Recreate,
    [switch]$PostRestore,
    [switch]$ViewsAndTriggersOnly,
    [hashtable]$CredentialMap = @{},
    [string]$ClientExe = ''
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

if ($Database -notmatch '^[A-Za-z0-9_]+$') {
    Write-Error "Invalid database identifier '$Database'. Must match ^[A-Za-z0-9_]+$."
    exit 1
}

if ($PostRestore -and $Recreate) {
    Write-Error "-PostRestore cannot be combined with -Recreate because -Recreate drops the restored database."
    exit 1
}

if ($ViewsAndTriggersOnly -and -not $PostRestore) {
    Write-Error "-ViewsAndTriggersOnly requires -PostRestore."
    exit 1
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$dbDir = Join-Path $repoRoot 'db'

# Resolve MariaDB/MySQL CLI client
$resolvedExe = $null
if (-not [string]::IsNullOrWhiteSpace($ClientExe)) {
    if (-not (Test-Path $ClientExe)) {
        Write-Error "Specified -ClientExe does not exist: $ClientExe"
        exit 1
    }
    $resolvedExe = $ClientExe
} else {
    foreach ($candidate in @('mariadb', 'mysql')) {
        $cmd = Get-Command $candidate -ErrorAction SilentlyContinue
        if ($null -ne $cmd) {
            $resolvedExe = $cmd.Source
            break
        }
    }
    if ($null -eq $resolvedExe) {
        $xamppDefault = 'C:\xampp\mysql\bin\mysql.exe'
        if (Test-Path $xamppDefault) {
            $resolvedExe = $xamppDefault
        }
    }
}

if ([string]::IsNullOrWhiteSpace($resolvedExe)) {
    Write-Error "No MariaDB/MySQL CLI client found (checked mariadb, mysql, C:\xampp\mysql\bin\mysql.exe)."
    exit 1
}

# Resolve target DB accounts & validate credentials before connecting
$isTestTarget = ($Database -eq 'vista_test')
$userBindings = if ($isTestTarget) {
    @{
        'vista_pur' = 'vista_test_pur'
        'vista_inv' = 'vista_test_inv'
        'vista_pos' = 'vista_test_pos'
        'vista_acc' = 'vista_test_acc'
    }
} else {
    @{
        'vista_pur' = 'vista_pur'
        'vista_inv' = 'vista_inv'
        'vista_pos' = 'vista_pos'
        'vista_acc' = 'vista_acc'
    }
}

$defaultTestPasswords = @{
    'vista_pur' = 'VistaTestPur!2026'
    'vista_inv' = 'VistaTestInv!2026'
    'vista_pos' = 'VistaTestPos!2026'
    'vista_acc' = 'VistaTestAcc!2026'
}

$resolvedPasswords = @{}
if (-not ($PostRestore -and $ViewsAndTriggersOnly)) {
    foreach ($key in @('vista_pur', 'vista_inv', 'vista_pos', 'vista_acc')) {
        $pwdValue = $null
        if ($null -ne $CredentialMap -and $CredentialMap.ContainsKey($key)) {
            $pwdValue = [string]$CredentialMap[$key]
        }

        if ($isTestTarget -and [string]::IsNullOrWhiteSpace($pwdValue)) {
            $pwdValue = $defaultTestPasswords[$key]
        }

        if ([string]::IsNullOrWhiteSpace($pwdValue)) {
            Write-Error "Missing or empty credential for '$key' when provisioning '$Database'."
            exit 1
        }
        if ($pwdValue -match '__VISTA_' -or $pwdValue -match 'CHANGE_ME') {
            Write-Error "Placeholder credential rejected for '$key' when provisioning '$Database'."
            exit 1
        }
        $resolvedPasswords[$key] = $pwdValue
    }
}

function Escape-MySqlLiteral([string]$val) {
    return $val.Replace('\', '\\').Replace("'", "''")
}

function Invoke-MariaDbSql {
    param(
        [string]$SqlContent,
        [string]$TargetDatabase = '',
        [switch]$QueryMode
    )

    $argList = [System.Collections.Generic.List[string]]::new()
    $argList.Add("--host=$DbHost")
    $argList.Add("--port=$Port")
    $argList.Add("--user=$AdminUser")
    $argList.Add("--default-character-set=utf8mb4")
    $argList.Add("--batch")
    if ($QueryMode) {
        $argList.Add("--skip-column-names")
    } else {
        $argList.Add("--raw")
    }
    if (-not [string]::IsNullOrEmpty($AdminPwd)) {
        $argList.Add("--password=$AdminPwd")
    }
    if (-not [string]::IsNullOrWhiteSpace($TargetDatabase)) {
        $argList.Add("--database=$TargetDatabase")
    }

    $psi = [System.Diagnostics.ProcessStartInfo]::new()
    $psi.FileName = $resolvedExe
    $psi.Arguments = (($argList | ForEach-Object {
        if ($_ -match '[\s"]') { '"' + $_.Replace('"', '\"') + '"' } else { $_ }
    }) -join ' ')
    $psi.UseShellExecute = $false
    $psi.RedirectStandardInput = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.StandardOutputEncoding = $utf8NoBom
    $psi.StandardErrorEncoding = $utf8NoBom
    $psi.CreateNoWindow = $true

    $proc = [System.Diagnostics.Process]::new()
    $proc.StartInfo = $psi
    [void]$proc.Start()

    $writer = [System.IO.StreamWriter]::new($proc.StandardInput.BaseStream, $utf8NoBom)
    $writer.Write($SqlContent)
    $writer.Flush()
    $writer.Close()

    $stdout = $proc.StandardOutput.ReadToEnd()
    $stderr = $proc.StandardError.ReadToEnd()
    $proc.WaitForExit()

    if ($proc.ExitCode -ne 0) {
        Write-Error "MariaDB client exited with code $($proc.ExitCode): $stderr"
        exit 1
    }

    return $stdout
}

function Replace-VistaTokens {
    param(
        [string]$SqlText,
        [bool]$IncludePasswords = $false
    )

    $out = $SqlText
    $out = $out.Replace('__VISTA_PUR_USER__', (Escape-MySqlLiteral $userBindings['vista_pur']))
    $out = $out.Replace('__VISTA_INV_USER__', (Escape-MySqlLiteral $userBindings['vista_inv']))
    $out = $out.Replace('__VISTA_POS_USER__', (Escape-MySqlLiteral $userBindings['vista_pos']))
    $out = $out.Replace('__VISTA_ACC_USER__', (Escape-MySqlLiteral $userBindings['vista_acc']))
    if ($IncludePasswords) {
        $out = $out.Replace('__VISTA_PUR_PWD__', (Escape-MySqlLiteral $resolvedPasswords['vista_pur']))
        $out = $out.Replace('__VISTA_INV_PWD__', (Escape-MySqlLiteral $resolvedPasswords['vista_inv']))
        $out = $out.Replace('__VISTA_POS_PWD__', (Escape-MySqlLiteral $resolvedPasswords['vista_pos']))
        $out = $out.Replace('__VISTA_ACC_PWD__', (Escape-MySqlLiteral $resolvedPasswords['vista_acc']))
    }
    return $out
}

function Get-SqlSection {
    param(
        [string]$SqlText,
        [string]$StartMarker,
        [string]$EndMarker
    )

    $startIdx = $SqlText.IndexOf($StartMarker, [System.StringComparison]::Ordinal)
    if ($startIdx -lt 0) {
        throw "Missing section start marker: $StartMarker"
    }
    $endIdx = $SqlText.IndexOf($EndMarker, $startIdx + $StartMarker.Length, [System.StringComparison]::Ordinal)
    if ($endIdx -lt 0) {
        throw "Missing section end marker: $EndMarker"
    }
    return $SqlText.Substring($startIdx, ($endIdx + $EndMarker.Length) - $startIdx)
}

if ($PostRestore) {
    # Post-restore path: verify target DB exists, skip 01_schema / 04_seed / 06 backfill UPDATEs,
    # re-apply 02_views + all 14 triggers, and optionally re-apply grants.
    $dbExistsOut = (Invoke-MariaDbSql -SqlContent "SELECT SCHEMA_NAME FROM INFORMATION_SCHEMA.SCHEMATA WHERE SCHEMA_NAME = '$(Escape-MySqlLiteral $Database)';" -QueryMode).Trim()
    if ($dbExistsOut -ne $Database) {
        Write-Error "Target database '$Database' does not exist for -PostRestore."
        exit 1
    }

    foreach ($scriptName in @('02_views.sql', '03_triggers.sql')) {
        $scriptPath = Join-Path $dbDir $scriptName
        if (-not (Test-Path $scriptPath)) {
            Write-Error "Missing SQL script: $scriptPath"
            exit 1
        }
        Write-Output "Re-applying $scriptName to restored '$Database'..."
        $sqlText = [System.IO.File]::ReadAllText($scriptPath, $utf8NoBom)
        [void](Invoke-MariaDbSql -SqlContent $sqlText -TargetDatabase $Database)
    }

    $glShiftsPath = Join-Path $dbDir '06_gl_and_shifts.sql'
    $glShiftsSql = [System.IO.File]::ReadAllText($glShiftsPath, $utf8NoBom)
    $glTriggers = Get-SqlSection -SqlText $glShiftsSql -StartMarker '-- 3. GL & Chart of Accounts Immutability Triggers (6 triggers)' -EndMarker 'DELIMITER ;'
    Write-Output "Re-applying 06_gl_and_shifts.sql triggers to restored '$Database'..."
    [void](Invoke-MariaDbSql -SqlContent ("DELIMITER `$$`n" + $glTriggers) -TargetDatabase $Database)

    $activityPath = Join-Path $dbDir '07_activity_logs.sql'
    $activitySql = [System.IO.File]::ReadAllText($activityPath, $utf8NoBom)
    $activityTriggers = Get-SqlSection -SqlText $activitySql -StartMarker '-- === TRIGGERS START ===' -EndMarker '-- === TRIGGERS END ==='
    Write-Output "Re-applying 07_activity_logs.sql triggers to restored '$Database'..."
    [void](Invoke-MariaDbSql -SqlContent $activityTriggers -TargetDatabase $Database)

    $wave1Path = Join-Path $dbDir '08_procurement_closed_loop.sql'
    $wave1Sql = [System.IO.File]::ReadAllText($wave1Path, $utf8NoBom)
    $wave1Triggers = Get-SqlSection -SqlText $wave1Sql -StartMarker '-- === TRIGGERS START ===' -EndMarker '-- === TRIGGERS END ==='
    Write-Output "Re-applying 08_procurement_closed_loop.sql triggers to restored '$Database'..."
    [void](Invoke-MariaDbSql -SqlContent $wave1Triggers -TargetDatabase $Database)

    if (-not $ViewsAndTriggersOnly) {
        $grantsPath = Join-Path $dbDir '05_grants.sql'
        Write-Output "Re-applying 05_grants.sql to restored '$Database'..."
        $grantsSql = Replace-VistaTokens -SqlText ([System.IO.File]::ReadAllText($grantsPath, $utf8NoBom)) -IncludePasswords $true
        [void](Invoke-MariaDbSql -SqlContent $grantsSql -TargetDatabase $Database)

        $glGrants = Get-SqlSection -SqlText $glShiftsSql -StartMarker '-- 5. Least-Privilege MariaDB Grants for New Tables' -EndMarker 'FLUSH PRIVILEGES;'
        Write-Output "Re-applying 06_gl_and_shifts.sql grants to restored '$Database'..."
        [void](Invoke-MariaDbSql -SqlContent (Replace-VistaTokens -SqlText $glGrants) -TargetDatabase $Database)

        $activityGrants = Get-SqlSection -SqlText $activitySql -StartMarker '-- === GRANTS START ===' -EndMarker '-- === GRANTS END ==='
        Write-Output "Re-applying 07_activity_logs.sql grants to restored '$Database'..."
        [void](Invoke-MariaDbSql -SqlContent ((Replace-VistaTokens -SqlText $activityGrants) + "`nFLUSH PRIVILEGES;`n") -TargetDatabase $Database)

        $wave1Grants = Get-SqlSection -SqlText $wave1Sql -StartMarker '-- === GRANTS START ===' -EndMarker '-- === GRANTS END ==='
        Write-Output "Re-applying 08_procurement_closed_loop.sql grants to restored '$Database'..."
        [void](Invoke-MariaDbSql -SqlContent ((Replace-VistaTokens -SqlText $wave1Grants) + "`nFLUSH PRIVILEGES;`n") -TargetDatabase $Database)
    }
} else {
    # 1. Server-scope CREATE / DROP DATABASE
    $bootstrapSql = ""
    if ($Recreate) {
        $bootstrapSql += "DROP DATABASE IF EXISTS ``$Database``;`n"
    }
    $bootstrapSql += "CREATE DATABASE IF NOT EXISTS ``$Database`` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;`n"
    [void](Invoke-MariaDbSql -SqlContent $bootstrapSql)

    # 2. Apply 01_schema.sql .. 04_seed.sql sequentially
    foreach ($scriptName in @('01_schema.sql', '02_views.sql', '03_triggers.sql', '04_seed.sql')) {
        $scriptPath = Join-Path $dbDir $scriptName
        if (-not (Test-Path $scriptPath)) {
            Write-Error "Missing SQL script: $scriptPath"
            exit 1
        }
        Write-Output "Applying $scriptName to $Database..."
        $sqlText = [System.IO.File]::ReadAllText($scriptPath, $utf8NoBom)
        [void](Invoke-MariaDbSql -SqlContent $sqlText -TargetDatabase $Database)
    }

    # 3. Apply 05_grants.sql with in-memory .Replace() substitution
    $grantsPath = Join-Path $dbDir '05_grants.sql'
    if (-not (Test-Path $grantsPath)) {
        Write-Error "Missing SQL script: $grantsPath"
        exit 1
    }
    Write-Output "Applying 05_grants.sql to $Database..."
    $grantsSql = Replace-VistaTokens -SqlText ([System.IO.File]::ReadAllText($grantsPath, $utf8NoBom)) -IncludePasswords $true
    [void](Invoke-MariaDbSql -SqlContent $grantsSql -TargetDatabase $Database)

    # 3b. Apply 06_gl_and_shifts.sql with in-memory .Replace() user substitution
    $glShiftsPath = Join-Path $dbDir '06_gl_and_shifts.sql'
    if (-not (Test-Path $glShiftsPath)) {
        Write-Error "Missing SQL script: $glShiftsPath"
        exit 1
    }
    Write-Output "Applying 06_gl_and_shifts.sql to $Database..."
    $glShiftsSql = Replace-VistaTokens -SqlText ([System.IO.File]::ReadAllText($glShiftsPath, $utf8NoBom))
    [void](Invoke-MariaDbSql -SqlContent $glShiftsSql -TargetDatabase $Database)

    # 3c. Apply 07_activity_logs.sql with in-memory .Replace() user substitution
    $activityPath = Join-Path $dbDir '07_activity_logs.sql'
    if (-not (Test-Path $activityPath)) {
        Write-Error "Missing SQL script: $activityPath"
        exit 1
    }
    Write-Output "Applying 07_activity_logs.sql to $Database..."
    $activitySql = Replace-VistaTokens -SqlText ([System.IO.File]::ReadAllText($activityPath, $utf8NoBom))
    [void](Invoke-MariaDbSql -SqlContent $activitySql -TargetDatabase $Database)

    # 3d. Apply 08_procurement_closed_loop.sql with in-memory .Replace() user substitution
    $wave1Path = Join-Path $dbDir '08_procurement_closed_loop.sql'
    if (-not (Test-Path $wave1Path)) {
        Write-Error "Missing SQL script: $wave1Path"
        exit 1
    }
    Write-Output "Applying 08_procurement_closed_loop.sql to $Database..."
    $wave1Sql = Replace-VistaTokens -SqlText ([System.IO.File]::ReadAllText($wave1Path, $utf8NoBom))
    [void](Invoke-MariaDbSql -SqlContent $wave1Sql -TargetDatabase $Database)

    # 3e. Apply 09_cross_module_hardening.sql (additive columns & index only; zero triggers/grants)
    $wave2Path = Join-Path $dbDir '09_cross_module_hardening.sql'
    if (-not (Test-Path $wave2Path)) {
        Write-Error "Missing SQL script: $wave2Path"
        exit 1
    }
    Write-Output "Applying 09_cross_module_hardening.sql to $Database..."
    $wave2Sql = [System.IO.File]::ReadAllText($wave2Path, $utf8NoBom)
    [void](Invoke-MariaDbSql -SqlContent $wave2Sql -TargetDatabase $Database)
}

# 4. Post-apply server variable verification
$varOut = (Invoke-MariaDbSql -SqlContent "SELECT @@GLOBAL.innodb_lock_wait_timeout, @@GLOBAL.sql_mode;" -TargetDatabase $Database -QueryMode).Trim()
$parts = $varOut -split "`t", 2
if ($parts.Count -lt 2) {
    Write-Error "Unexpected server variable output: '$varOut'"
    exit 1
}

$lockTimeout = 0
if (-not [int]::TryParse($parts[0].Trim(), [ref]$lockTimeout)) {
    Write-Error "Could not parse @@GLOBAL.innodb_lock_wait_timeout: '$($parts[0])'"
    exit 1
}
$sqlMode = $parts[1].Trim()

if ($lockTimeout -gt 5) {
    Write-Error "Server @@GLOBAL.innodb_lock_wait_timeout is $lockTimeout (must be <= 5). Merge db/my.vista.cnf into my.ini and restart MariaDB."
    exit 1
}
if ($sqlMode -notmatch 'STRICT_TRANS_TABLES') {
    Write-Error "Server @@GLOBAL.sql_mode '$sqlMode' is missing STRICT_TRANS_TABLES. Merge db/my.vista.cnf into my.ini and restart MariaDB."
    exit 1
}

Write-Output "PASS: Provisioned '$Database' cleanly (innodb_lock_wait_timeout=$lockTimeout, sql_mode=$sqlMode)."
exit 0
