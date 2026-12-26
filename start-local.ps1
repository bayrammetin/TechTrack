$ErrorActionPreference = 'Stop'
$pgBin = 'C:\Program Files\PostgreSQL\17\bin'
$pgData = Join-Path $PSScriptRoot '.pgdata'
$pgLog = Join-Path $pgData 'postgres.log'

# 1. PostgreSQL 17 yerel sunucusu çalışmıyorsa başlat
& "$pgBin\pg_isready.exe" -h localhost -p 5432 | Out-Null
if ($LASTEXITCODE -ne 0) {
    if (-not (Test-Path (Join-Path $pgData 'PG_VERSION'))) {
        Write-Host 'Yerel PostgreSQL 17 veri dizini olusturuluyor...' -ForegroundColor Cyan
        $pwFile = Join-Path $env:TEMP 'techtrack_pgpass.txt'
        [System.IO.File]::WriteAllText($pwFile, 'postgres', [System.Text.UTF8Encoding]::new($false))
        & "$pgBin\initdb.exe" -D $pgData -U postgres --pwfile="$pwFile" -E UTF8 --locale=C -A scram-sha-256
        Remove-Item -Force $pwFile
    }

    Write-Host 'PostgreSQL 17 baslatiliyor (localhost:5432)...' -ForegroundColor Cyan
    & "$pgBin\pg_ctl.exe" -D $pgData -l $pgLog start
}

# 2. techtrack_db yoksa olustur ve SQL scriptlerini uygula
$env:PGPASSWORD = 'postgres'
$dbExists = & "$pgBin\psql.exe" -h localhost -p 5432 -U postgres -tAc "SELECT 1 FROM pg_database WHERE datname='techtrack_db'"
if ($dbExists -ne '1') {
    Write-Host 'techtrack_db veritabani olusturuluyor...' -ForegroundColor Cyan
    & "$pgBin\createdb.exe" -h localhost -p 5432 -U postgres techtrack_db
    & "$pgBin\psql.exe" -h localhost -p 5432 -U postgres -d techtrack_db -v ON_ERROR_STOP=1 `
        -f (Join-Path $PSScriptRoot 'database\01_schema_and_constraints.sql') `
        -f (Join-Path $PSScriptRoot 'database\02_seed_data.sql') `
        -f (Join-Path $PSScriptRoot 'database\03_views_procedures_functions.sql') `
        -f (Join-Path $PSScriptRoot 'database\04_roles_and_masking.sql')
}

# 3. ASP.NET Core uygulamasini baslat
Write-Host 'TechTrack uygulamasi baslatiliyor -> http://localhost:5196' -ForegroundColor Green
dotnet run --launch-profile http
