@echo off
setlocal
pushd "%~dp0" || exit /b 1

set "launcher=%~dp0scripts\Start-NakamaLocalDemo.ps1"
set "frontend=http://localhost:5511/"
set "health=http://localhost:5510/health/ready"

curl.exe -fs --noproxy "*" --max-time 2 "%health%" >nul
if errorlevel 1 goto start_services
curl.exe -fs --noproxy "*" --max-time 2 "%frontend%" >nul
if not errorlevel 1 goto open_app

:start_services
for /f "delims=" %%P in ('where.exe pwsh.exe 2^>nul') do if not defined pwsh set "pwsh=%%P"
if not defined pwsh if exist "%ProgramFiles%\PowerShell\7\pwsh.exe" set "pwsh=%ProgramFiles%\PowerShell\7\pwsh.exe"
if not defined pwsh (
    rem Codex can provide PowerShell 7 without adding it to the Windows PATH.
    for /f "delims=" %%P in ('powershell.exe -NoProfile -Command "Get-AppxPackage -Name 'OpenAI.CodexPrimaryRuntime*' | ForEach-Object { Join-Path $_.InstallLocation 'dependencies/native/powershell/pwsh.exe' } | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1"') do set "pwsh=%%P"
)
if not defined pwsh (
    echo No se encontro PowerShell 7. Instalalo para iniciar Nakama.
    goto failed
)

echo Iniciando Nakama local. El navegador se abrira cuando este listo.
curl.exe -s --noproxy "*" --max-time 2 "%health%" >nul
if errorlevel 1 start "Nakama - API" /min "%pwsh%" -NoLogo -NoProfile -NoExit -File "%launcher%" Api
curl.exe -s --noproxy "*" --max-time 2 "%frontend%" >nul
if errorlevel 1 start "Nakama - interfaz" /min "%pwsh%" -NoLogo -NoProfile -NoExit -File "%launcher%" Frontend

curl.exe -fs --noproxy "*" --max-time 2 --retry 120 --retry-delay 1 --retry-connrefused --retry-max-time 120 "%health%" >nul
if errorlevel 1 goto startup_failed
curl.exe -fs --noproxy "*" --max-time 2 --retry 120 --retry-delay 1 --retry-connrefused --retry-max-time 120 "%frontend%" >nul
if errorlevel 1 goto startup_failed

:open_app
start "" "%frontend%"
if errorlevel 1 (
    echo Abre %frontend% en tu navegador.
    goto failed
)
popd
exit /b 0

:startup_failed
echo Nakama no termino de arrancar. Revisa las ventanas Nakama - API y Nakama - interfaz.
:failed
pause
popd
exit /b 1
