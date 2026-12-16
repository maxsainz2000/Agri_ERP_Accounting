param(
    [ValidateSet('Provision', 'SeedDefense', 'Query', 'SyncQaAdmin')]
    [string]$Action = 'Provision',
    [string]$Database = 'vista_test',
    [switch]$Recreate,
    [switch]$NonVat,
    [switch]$SkipPasswordRotation,
    [string]$Sql = '',
    [switch]$ConfirmCentralMutation
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

. (Join-Path $PSScriptRoot 'RemoteHostCommon.ps1')

if ($Database -notmatch '^[A-Za-z0-9_]+$') {
    Write-Error "Invalid database name '$Database'."
    exit 1
}

$isDestructive = ($Action -in @('Provision', 'SeedDefense')) -or
    ($Action -eq 'Query' -and $Sql -match '(?i)\b(DROP|TRUNCATE|DELETE|UPDATE|INSERT|ALTER|CREATE|GRANT|REVOKE)\b')

if ($Database -eq 'vista_central' -and $isDestructive -and -not $ConfirmCentralMutation) {
    Write-Error "Refused: '$Action' against 'vista_central' is protected. Pass -ConfirmCentralMutation explicitly to proceed."
    exit 1
}

$repoRoot = Get-VistaRepoRoot
$profile = Get-VistaHostProfile
$hostRepo = [string]$profile.hostRepoPath
$dbPort = [int]$profile.dbPort
$qaUser = [string]$profile.qaAdminUser
$qaPwd = [string]$profile.qaAdminPwd

function Get-LocalAppCredentials {
    $map = @{}
    $specs = @(
        @{ Key = 'vista_pur'; Mod = 'VISTA.Procurement' },
        @{ Key = 'vista_inv'; Mod = 'VISTA.Inventory' },
        @{ Key = 'vista_pos'; Mod = 'VISTA.PointOfSale' },
        @{ Key = 'vista_acc'; Mod = 'VISTA.Accounting' }
    )
    foreach ($s in $specs) {
        $cfgPath = Join-Path $repoRoot "src\$($s.Mod)\$($s.Mod)\appsettings.json"
        if (-not (Test-Path $cfgPath)) {
            throw "Missing '$cfgPath' needed to extract credentials for '$Database'."
        }
        $cfg = ([System.IO.File]::ReadAllText($cfgPath, $utf8NoBom)) | ConvertFrom-Json
        $conn = [string]$cfg.ConnectionStrings.VistaCentral
        $m = [regex]::Match($conn, '(?:^|;)\s*(?:Pwd|Password)=([^;]+)')
        if (-not $m.Success) {
            throw "Could not extract password from '$cfgPath'."
        }
        $map[$s.Key] = $m.Groups[1].Value
    }
    return $map
}

function Build-QaAdminGrantScript([string]$UserName, [string]$Password, [int]$Port) {
    $escapedUser = $UserName.Replace('\', '\\').Replace("'", "''")
    $escapedPwd = $Password.Replace('\', '\\').Replace("'", "''")
    return @"
`$sql = @"
CREATE USER IF NOT EXISTS '$escapedUser'@'%' IDENTIFIED BY '$escapedPwd';
ALTER USER '$escapedUser'@'%' IDENTIFIED BY '$escapedPwd';
REVOKE ALL PRIVILEGES, GRANT OPTION FROM '$escapedUser'@'%';
GRANT ALL PRIVILEGES ON vista_test.* TO '$escapedUser'@'%';
GRANT ALL PRIVILEGES ON vista_restore_test.* TO '$escapedUser'@'%';
GRANT SELECT ON mysql.user TO '$escapedUser'@'%';
FLUSH PRIVILEGES;
`"@
`$sql | & 'C:\xampp\mysql\bin\mysql.exe' --host=127.0.0.1 --port=$Port --user=root --default-character-set=utf8mb4
if (`$LASTEXITCODE -ne 0) { throw "Failed to grant $UserName privileges." }
"@
}

switch ($Action) {
    'SyncQaAdmin' {
        $script = Build-QaAdminGrantScript -UserName $qaUser -Password $qaPwd -Port $dbPort
        $res = Invoke-VistaHostSsh -Profile $profile -ScriptText $script -ThrowOnError
        Write-Output "PASS: Synced scoped '$qaUser'@'%' on host ($($profile.hostIp):$dbPort)."
    }
    'Provision' {
        $credSnippet = ''
        if ($Database -ne 'vista_test') {
            $creds = Get-LocalAppCredentials
            $pairs = foreach ($k in $creds.Keys) {
                $v = $creds[$k].Replace("'", "''")
                "    '$k' = '$v'"
            }
            $credSnippet = "`$credMap = @{`n" + ($pairs -join "`n") + "`n}`n"
        } else {
            $credSnippet = "`$credMap = @{}`n"
        }

        $recreateFlag = if ($Recreate) { '-Recreate' } else { '' }
        $qaSnippet = if ($Database -eq 'vista_test') { Build-QaAdminGrantScript -UserName $qaUser -Password $qaPwd -Port $dbPort } else { '' }

        $remoteScript = @"
`$ErrorActionPreference = 'Stop'
$credSnippet
& '$hostRepo\scripts\provision_db.ps1' -Database '$Database' -DbHost '127.0.0.1' -Port $dbPort -AdminUser 'root' -CredentialMap `$credMap $recreateFlag
if (`$LASTEXITCODE -ne 0) { exit `$LASTEXITCODE }
$qaSnippet
"@
        $res = Invoke-VistaHostSsh -Profile $profile -ScriptText $remoteScript -TimeoutSeconds 180 -ThrowOnError
        Write-Output $res.StdOut.TrimEnd()
    }
    'SeedDefense' {
        $nonVatFlag = if ($NonVat) { '-NonVat' } else { '' }
        $skipRotFlag = if ($SkipPasswordRotation) { '-SkipPasswordRotation' } else { '' }
        $remoteScript = @"
`$ErrorActionPreference = 'Stop'
& '$hostRepo\scripts\seed_defense_demo.ps1' -Database '$Database' -DbHost '127.0.0.1' -Port $dbPort -AdminUser 'root' $nonVatFlag $skipRotFlag
exit `$LASTEXITCODE
"@
        $res = Invoke-VistaHostSsh -Profile $profile -ScriptText $remoteScript -TimeoutSeconds 180 -ThrowOnError
        Write-Output $res.StdOut.TrimEnd()
    }
    'Query' {
        if ([string]::IsNullOrWhiteSpace($Sql)) {
            Write-Error 'Specify -Sql when -Action Query is used.'
            exit 1
        }
        $b64Sql = [Convert]::ToBase64String($utf8NoBom.GetBytes($Sql))
        $remoteScript = @"
`$ErrorActionPreference = 'Stop'
`$sqlText = [System.Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('$b64Sql'))
`$sqlText | & 'C:\xampp\mysql\bin\mysql.exe' --host=127.0.0.1 --port=$dbPort --user=root --database='$Database' --default-character-set=utf8mb4 --batch
exit `$LASTEXITCODE
"@
        $res = Invoke-VistaHostSsh -Profile $profile -ScriptText $remoteScript -ThrowOnError
        Write-Output $res.StdOut.TrimEnd()
    }
}

exit 0
