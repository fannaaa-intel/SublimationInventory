@echo off
rem Restores the NEWEST file in database\backups\ into XAMPP MySQL.
rem Creates the sublimationinventory database if it is missing.
rem WARNING: replaces the current items, users, stocktransactions and settings.
setlocal
set MYSQLBIN=C:\xampp\mysql\bin
set HERE=%~dp0
set LATEST=
for /f "delims=" %%f in ('dir /b /o:n "%HERE%backups\backup_*.sql"') do set LATEST=%%f

if "%LATEST%"=="" (
  echo No backup_*.sql found in %HERE%backups
  pause & exit /b 1
)

echo This will REPLACE the sublimationinventory database with:
echo   backups\%LATEST%
echo.
set /p OK=Type YES to continue:
if /i not "%OK%"=="YES" ( echo Cancelled. & pause & exit /b 0 )

"%MYSQLBIN%\mysql.exe" -u root -e "CREATE DATABASE IF NOT EXISTS sublimationinventory CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci"
if errorlevel 1 (
  echo.
  echo Cannot connect. Start MySQL in the XAMPP Control Panel first.
  pause & exit /b 1
)
"%MYSQLBIN%\mysql.exe" -u root sublimationinventory < "%HERE%backups\%LATEST%"
if errorlevel 1 ( echo. & echo RESTORE FAILED - see the error above. & pause & exit /b 1 )

echo.
echo Restored. Sign in with Inventory / 1234 (unless you changed it).
pause
