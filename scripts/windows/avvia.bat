@echo off
rem Avvia OrderFood e apre la pagina della cucina nel browser.
cd /d "%~dp0"
echo.
echo  OrderFood in avvio... NON chiudere questa finestra durante la festa.
echo  Per fermare l'app: premi Ctrl+C oppure chiudi la finestra.
echo.
start "" cmd /c "timeout /t 4 >nul & start http://localhost:5000/cucina"
FestaOrdini.Web.exe
pause
