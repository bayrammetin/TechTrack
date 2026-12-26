@echo off
rem TechTrack: veritabanini ve siteyi acar. Cift tiklayin.
setlocal
cd /d "%~dp0"
set "PGBIN=C:\Program Files\PostgreSQL\17\bin"
set "PGPASSWORD=postgres"
set "PGCLIENTENCODING=UTF8"

if not exist "%PGBIN%\pg_ctl.exe" (
    echo PostgreSQL 17 bulunamadi: %PGBIN%
    goto hata
)

"%PGBIN%\pg_isready.exe" -h localhost -p 5432 >nul
if not errorlevel 1 goto veritabani

if exist ".pgdata\PG_VERSION" goto sunucu
echo Ilk kurulum yapiliyor...
>"%TEMP%\techtrack_pw.txt" echo postgres
"%PGBIN%\initdb.exe" -D .pgdata -U postgres --pwfile="%TEMP%\techtrack_pw.txt" -E UTF8 --locale=C -A scram-sha-256
if errorlevel 1 goto hata
del "%TEMP%\techtrack_pw.txt"

:sunucu
echo PostgreSQL baslatiliyor...
rem Sunucu ayri, gizli bir pencerede baslar; bu pencereyi kapatmak onu bozmaz.
powershell -NoProfile -Command "(Start-Process -FilePath '%PGBIN%\pg_ctl.exe' -ArgumentList '-D','.pgdata','-l','.pgdata\postgres.log','-w','start' -WindowStyle Hidden -PassThru).WaitForExit()"
"%PGBIN%\pg_isready.exe" -h localhost -p 5432 >nul
if errorlevel 1 goto hata

:veritabani
"%PGBIN%\psql.exe" -h localhost -U postgres -tAc "SELECT 1 FROM pg_database WHERE datname='techtrack_db'" | findstr 1 >nul
if not errorlevel 1 goto site
echo Veritabani olusturuluyor...
"%PGBIN%\createdb.exe" -h localhost -U postgres techtrack_db
if errorlevel 1 goto hata
"%PGBIN%\psql.exe" -h localhost -U postgres -d techtrack_db -v ON_ERROR_STOP=1 -q -f database\01_schema_and_constraints.sql -f database\02_seed_data.sql -f database\03_views_procedures_functions.sql -f database\04_roles_and_masking.sql
if errorlevel 1 goto hata

:site
rem pgAdmin'i ac (veritabanini gormek icin)
set "PGADMIN=C:\Program Files\PostgreSQL\17\pgAdmin 4\runtime\pgAdmin4.exe"
if exist "%PGADMIN%" start "" "%PGADMIN%"

rem Site zaten aciksa yalnizca tarayiciyi ac
curl -s -o nul --max-time 5 http://localhost:5196
if not errorlevel 1 (
    start "" http://localhost:5196
    exit /b 0
)

rem Site hazir olunca tarayiciyi kendiliginden ac
start "" /min cmd /c "curl -s --retry 90 --retry-delay 1 --retry-connrefused -o nul http://localhost:5196 && start http://localhost:5196"

echo Site aciliyor: http://localhost:5196  (kapatmak icin Ctrl+C)
dotnet run --launch-profile http
if errorlevel 1 goto hata
exit /b 0

:hata
echo.
echo Bir hata olustu. Yukaridaki mesaji okuyun.
pause
exit /b 1
