#requires -Version 7
<#
Copies the database from SQL Server on this PC into the Docker database. The source is only read.
Refuses when the Docker database already holds tasks, groups or milestones, unless -Force.
Stop anything that writes to the source first (a local `dotnet run`), or the counts won't match.
#>
param(
    [string]$SourceServer = '.\SQLEXPRESS',
    [ValidatePattern('^[\w-]+$')][string]$SourceDatabase = 'TaskTracker',
    [switch]$Force
)
$ErrorActionPreference = 'Stop'

# The SQL Server service account can write here, and you can read what it wrote.
$backup = 'C:\Users\Public\TaskTracker-move.bak'
$inContainer = '/var/opt/mssql/data/move.bak'

function Invoke-Compose {
    docker compose @args
    if ($LASTEXITCODE) { throw "docker compose $args failed." }
}

function Invoke-SourceSql([string]$Query) {
    $out = sqlcmd -S $SourceServer -E -C -b -h -1 -W -Q "SET NOCOUNT ON; $Query"
    if ($LASTEXITCODE) { throw "SQL Server $SourceServer refused: $out" }
    $out
}

function Invoke-DockerSql([string]$Query) {
    $run = 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -h -1 -W -Q "$1"'
    $out = docker compose exec -T db bash -c $run bash "SET NOCOUNT ON; $Query"
    if ($LASTEXITCODE) { throw "The Docker database refused: $out" }
    $out
}

function Get-CountQuery([string]$Database) {
    "SELECT CONCAT((SELECT COUNT(*) FROM [$Database].dbo.Tasks), ' ', (SELECT COUNT(*) FROM [$Database].dbo.Groups), ' ', (SELECT COUNT(*) FROM [$Database].dbo.Milestones))"
}

Push-Location (Split-Path $PSScriptRoot)
$appStopped = $false
try {
    Invoke-Compose up -d --wait db
    Invoke-Compose run --rm db-init

    $present = Invoke-DockerSql (Get-CountQuery 'TaskTracker')
    if ($present -ne '0 0 0' -and -not $Force) {
        throw "The Docker database already holds data (tasks groups milestones: $present). Nothing was changed. -Force replaces it with $SourceDatabase."
    }

    Invoke-SourceSql "BACKUP DATABASE [$SourceDatabase] TO DISK = N'$backup' WITH COPY_ONLY, INIT" | Out-Null

    $data = @(Invoke-SourceSql "SELECT name FROM [$SourceDatabase].sys.database_files WHERE type = 0")
    $log = @(Invoke-SourceSql "SELECT name FROM [$SourceDatabase].sys.database_files WHERE type = 1")
    if ($data.Count -ne 1 -or $log.Count -ne 1) { throw 'Expected one data file and one log file in the source.' }

    Invoke-Compose stop app
    $appStopped = $true
    Invoke-Compose cp $backup "db:$inContainer"
    Invoke-DockerSql ("RESTORE DATABASE [TaskTracker] FROM DISK = N'$inContainer' WITH REPLACE, " +
        "MOVE N'$($data[0])' TO N'/var/opt/mssql/data/TaskTracker.mdf', " +
        "MOVE N'$($log[0])' TO N'/var/opt/mssql/data/TaskTracker_log.ldf'") | Out-Null
    # An older source gets the upgrade scripts.
    Invoke-Compose run --rm db-init

    $from = Invoke-SourceSql (Get-CountQuery $SourceDatabase)
    $to = Invoke-DockerSql (Get-CountQuery 'TaskTracker')
    if ($from -ne $to) { throw "The counts differ (tasks groups milestones: source $from, Docker $to). Was something still writing to the source?" }
}
finally {
    if (Test-Path $backup) { Remove-Item $backup }
    if ($appStopped) {
        docker compose exec -T -u 0 db rm -f $inContainer
        docker compose up -d app
    }
    elseif (-not (docker compose ps --status running -q app)) {
        docker compose up -d app
    }
    Pop-Location
}

# Last, so it is not buried under Compose's progress lines. Source = Docker.
$names = 'Tasks', 'Groups', 'Milestones'
0..2 | ForEach-Object { '{0} {1} = {2}' -f $names[$_], $from.Split(' ')[$_], $to.Split(' ')[$_] }
'Moved.'
