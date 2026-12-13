#requires -Version 7
<#
Backs up the Docker database, but only when something in it changed since the last backup.
-CopyTo keeps a second copy of the backups, on another disk. -Install schedules this script in Windows
with the same -Folder, -CopyTo and -Keep: daily at -At and after you sign in.
Only files named <database>-auto-* are ever pruned; backups you made yourself stay.
#>
param(
    # Not on C:, where the database is.
    [string]$Folder = 'S:\TaskTracker-backups',
    [string]$CopyTo,
    [ValidateRange(1, 1000)][int]$Keep = 30,
    # How long to wait for the database, for a run right after signing in while Docker is still starting.
    [int]$WaitMinutes = 10,
    [switch]$Install,
    [string]$At = '12:00'
)
$ErrorActionPreference = 'Stop'
$database = 'TaskTracker'
$inContainer = '/var/opt/mssql/data/auto.bak'

if ($Install) {
    $arguments = "--headless `"$((Get-Command pwsh).Source)`" -NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -Folder `"$Folder`" -Keep $Keep"
    if ($CopyTo) { $arguments += " -CopyTo `"$CopyTo`"" }
    $user = "$env:USERDOMAIN\$env:USERNAME"
    $logon = New-ScheduledTaskTrigger -AtLogOn -User $user
    $logon.Delay = 'PT5M'
    $task = @{
        TaskName  = 'TaskTracker backup'
        # conhost --headless: no console window popping up.
        Action    = New-ScheduledTaskAction -Execute 'conhost.exe' -Argument $arguments
        Trigger   = (New-ScheduledTaskTrigger -Daily -At $At), $logon
        # StartWhenAvailable: a run missed while the PC was off happens when it is on again.
        Settings  = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Minutes 30)
        Principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive
    }
    Register-ScheduledTask @task -Force | Out-Null
    "Scheduled 'TaskTracker backup': daily at $At and 5 minutes after you sign in."
    return
}

function Write-Log([string]$Message) {
    $Message
    # The folder's drive may be the thing that is missing.
    try { Add-Content (Join-Path $Folder 'backup.log') "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')  $Message" } catch {}
}

function Invoke-DockerSql([string]$Query) {
    $run = 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -I -h -1 -W -d "$2" -Q "$1"'
    $out = docker compose exec -T db bash -c $run bash "SET NOCOUNT ON; $Query" $database 2>&1
    if ($LASTEXITCODE) { throw "The Docker database refused: $out" }
    $out
}

# One hash over every column and row of every table. A backup file cannot be compared instead:
# two backups of the same data differ.
$fingerprint = @'
CREATE TABLE #rows (Name nvarchar(300), Hash varbinary(32));
INSERT #rows
SELECT CONCAT(SCHEMA_NAME(t.schema_id), '.', t.name),
       HASHBYTES('SHA2_256', CONCAT(c.name, ' ', TYPE_NAME(c.user_type_id), ' ', c.max_length, ' ', c.is_nullable))
FROM sys.tables t JOIN sys.columns c ON c.object_id = t.object_id;
DECLARE @sql nvarchar(max) = N'';
SELECT @sql += N'INSERT #rows SELECT ' + QUOTENAME(CONCAT(SCHEMA_NAME(schema_id), '.', name), '''')
    + N', HASHBYTES(''SHA2_256'', (SELECT t.* FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER)) FROM '
    + QUOTENAME(SCHEMA_NAME(schema_id)) + N'.' + QUOTENAME(name) + N' AS t;'
FROM sys.tables;
EXEC sys.sp_executesql @sql;
SELECT CONVERT(char(64), HASHBYTES('SHA2_256',
    STRING_AGG(CONVERT(varchar(max), CONCAT(Name, CONVERT(char(64), Hash, 2))), '') WITHIN GROUP (ORDER BY Name, Hash)), 2)
FROM #rows;
'@

function Get-AutoBackups([string]$Path) {
    @(Get-ChildItem $Path -Filter "$database-auto-*.bak" | Sort-Object Name)
}

function Remove-OldBackups([string]$Path) {
    Get-AutoBackups $Path | Select-Object -SkipLast $Keep | ForEach-Object {
        Remove-Item $_.FullName
        Remove-Item ([IO.Path]::ChangeExtension($_.FullName, 'hash')) -ErrorAction Ignore
    }
}

Push-Location (Split-Path $PSScriptRoot)
try {
    New-Item -ItemType Directory -Force $Folder | Out-Null
    $deadline = (Get-Date).AddMinutes($WaitMinutes)
    while ($true) {
        try { Invoke-DockerSql 'SELECT 1' | Out-Null; break }
        catch {
            if ((Get-Date) -ge $deadline) { throw }
            Start-Sleep -Seconds 15
        }
    }

    # Taken before the backup: a change made in between is picked up again next time.
    $hash = "$(Invoke-DockerSql $fingerprint | Select-Object -Last 1)".Trim()
    if ($hash -notmatch '^[0-9A-F]{64}$') { throw "Could not fingerprint the database: $hash" }

    $last = Get-AutoBackups $Folder | Select-Object -Last 1
    $lastHash = if ($last) { Get-Content ([IO.Path]::ChangeExtension($last.FullName, 'hash')) -ErrorAction Ignore }

    if ($hash -eq $lastHash) {
        Write-Log "No changes since $($last.Name)."
    }
    else {
        $name = "$database-auto-$(Get-Date -Format 'yyyyMMdd-HHmmss').bak"
        $file = Join-Path $Folder $name
        Invoke-DockerSql "BACKUP DATABASE [$database] TO DISK = N'$inContainer' WITH COPY_ONLY, CHECKSUM, FORMAT, INIT" | Out-Null
        Invoke-DockerSql "RESTORE VERIFYONLY FROM DISK = N'$inContainer' WITH CHECKSUM" | Out-Null
        docker compose cp "db:$inContainer" "$file.partial" 2>&1 | Out-Null
        if ($LASTEXITCODE) { throw 'Could not copy the backup out of the container.' }
        $expected = ("$(docker compose exec -T db sha256sum $inContainer)" -split ' ')[0]
        if ((Get-FileHash "$file.partial").Hash -ne $expected) { throw 'The copied backup differs from the one in the container.' }
        Move-Item "$file.partial" $file
        Set-Content ([IO.Path]::ChangeExtension($file, 'hash')) $hash
        docker compose exec -T -u 0 db rm -f $inContainer
        Write-Log "Backed up to $name."
    }
    Remove-OldBackups $Folder

    if ($CopyTo) {
        # Everything that is missing there, so backups made while the disk was away still get copied.
        New-Item -ItemType Directory -Force $CopyTo | Out-Null
        foreach ($backup in Get-AutoBackups $Folder) {
            $target = Join-Path $CopyTo $backup.Name
            if (-not (Test-Path $target) -or (Get-Item $target).Length -ne $backup.Length) {
                Copy-Item $backup.FullName "$target.partial"
                Move-Item "$target.partial" $target -Force
                Write-Log "Copied $($backup.Name) to $CopyTo."
            }
        }
        Remove-OldBackups $CopyTo
    }
}
catch {
    Write-Log "FAILED: $_"
    # The scheduled run has no window, and conhost drops the exit code, so say it on screen.
    Add-Type -AssemblyName System.Windows.Forms, System.Drawing
    $icon = [System.Windows.Forms.NotifyIcon]@{ Icon = [System.Drawing.SystemIcons]::Warning; Visible = $true }
    $icon.ShowBalloonTip(10000, 'TaskTracker backup failed', "$_", 'Warning')
    Start-Sleep -Seconds 10
    $icon.Dispose()
    exit 1
}
finally { Pop-Location }
