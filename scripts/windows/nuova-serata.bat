@echo off
rem Archivia gli ordini della serata e fa ripartire la numerazione da 1.
cd /d "%~dp0"
tasklist /fi "imagename eq FestaOrdini.Web.exe" | find /i "FestaOrdini.Web.exe" >nul
if not errorlevel 1 (
  echo L'app e' ancora accesa: chiudila prima di iniziare una nuova serata.
  pause
  exit /b 1
)
if not exist dati (
  echo Nessun ordine da archiviare: la numerazione partira' gia' da 1.
  pause
  exit /b 0
)
for /f %%i in ('powershell -NoProfile -Command "Get-Date -Format yyyyMMdd-HHmm"') do set TS=%%i
if not exist archivio mkdir archivio
move dati "archivio\dati-%TS%" >nul
echo Ordini archiviati in archivio\dati-%TS%. La prossima serata parte dall'ordine 1.
pause
