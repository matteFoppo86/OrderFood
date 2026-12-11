@echo off
rem Consente ai telefoni della rete Wi-Fi di raggiungere l'app sulla porta 5000.
rem Da eseguire UNA volta: clic destro -> "Esegui come amministratore".
net session >nul 2>&1
if errorlevel 1 (
  echo Serve eseguire questo file come amministratore: clic destro, "Esegui come amministratore".
  pause
  exit /b 1
)
netsh advfirewall firewall delete rule name="OrderFood" >nul 2>&1
netsh advfirewall firewall add rule name="OrderFood" dir=in action=allow protocol=TCP localport=5000 profile=any
echo.
echo Fatto: la porta 5000 e' aperta per i telefoni della rete.
pause
