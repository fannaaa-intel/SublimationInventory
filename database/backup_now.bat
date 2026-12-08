@echo off
rem Saves a full copy of the sublimationinventory database (structure + data)
rem to database\backups\backup_YYYY-MM-DD.sql. XAMPP MySQL must be running.
setlocal
set MYSQLBIN=C:\xampp\mysql\bin
set HERE=%~dp0
for /f %%d in ('powershell -NoProfile -Command "Get-Date -Format yyyy-MM-dd"') do set TODAY=%%d
set OUT=%HERE%backups\backup_%TODAY%.sql

if not exist "%MYSQLBIN%\mysqldump.exe" (
  echo Cannot find %MYSQLBIN%\mysqldump.exe - is XAMPP installed in C:\xampp?
  pause & exit /b 1
)

"%MYSQLBIN%\mysqldump.exe" -u root --single-transaction --add-drop-table --default-character-set=utf8mb4 --databases sublimationinventory --result-file="%OUT%"
if errorlevel 1 (
  echo.
  echo BACKUP FAILED. Is MySQL started in the XAMPP Control Panel?
  pause & exit /b 1
)

echo.
echo Backup saved to:
echo   %OUT%
echo.
echo Commit it to git, or copy it off this PC, so it survives a disk failure.
pause
