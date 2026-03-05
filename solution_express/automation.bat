@echo off
setlocal enabledelayedexpansion

:: ----------------- CONFIG DE BLOQUEO -----------------------------------------------
set "LOCK_DIR=%temp%\nicelabel_script.lock"
:: Extraigo el nombre del archivo para buscar la ventana despues
set "LABEL_NAME=%~nx1"

:wait_loop
:: Creo la carpeta de bloqueo
mkdir "%LOCK_DIR%" 2>nul
if %errorlevel% neq 0 (
    echo [ESPERANDO] Otra etiqueta en proceso...
    timeout /t 1 /nobreak >nul
    goto wait_loop
)

:: ------------------ SETEO ----------------------

SET ENGINE="C:\Program Files\NiceLabel\NiceLabel 2017\bin.net\NiceLabelPrint.exe"
SET LABEL="%~1"
SET LOG_FILE="C:\Users\admin\Desktop\dataBase.csv"

:: LOG
echo @Producto, @Marca, @Elaboracion, @Vencimiento, @Lote, @peso > %LOG_FILE%
echo %~2,%~3,%~4,%~5,%~6,%~7 >> %LOG_FILE%

:: ------------------ LLAMO A NICELABEL CON LA ETIQUETA -----------------------------
start "" %ENGINE% %LABEL%

:: -------------- TIEMPO DE CARGA PARA LA INTERFAZ GRAFICA ---------------------------
timeout /t 2 /nobreak >nul

:: ----------------------- PowerShell -----------------------------
powershell -Command ^
    "$code = '[DllImport(\"user32.dll\")] public static extern bool SetForegroundWindow(IntPtr hWnd); [DllImport(\"user32.dll\")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow); [DllImport(\"user32.dll\")] public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, int dwExtraInfo);';" ^
    "$type = Add-Type -MemberDefinition $code -Name 'Win32' -Namespace 'Utils' -PassThru;" ^
    "$timeout = 20; $start = Get-Date; $found = $false;" ^
    "while (((Get-Date) - $start).TotalSeconds -lt $timeout) {" ^
    "   $p = Get-Process NiceLabelPrint -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowTitle -like '*%LABEL_NAME%*' };" ^
    "    if ($p) { $found = $true; break; }" ^
    "    Start-Sleep -Milliseconds 500;" ^
    "}" ^
    "if ($found) {" ^
    "    Start-Sleep -s 1;" ^
    "    $handle = $p[0].MainWindowHandle;" ^
    "    [Utils.Win32]::keybd_event(0x12, 0, 0, 0); [Utils.Win32]::keybd_event(0x12, 0, 2, 0);" ^
    "    [Utils.Win32]::ShowWindow($handle, 9);" ^
    "    [Utils.Win32]::SetForegroundWindow($handle);" ^
    "    $wshell = New-Object -ComObject WScript.Shell;" ^
    "    $wshell.AppActivate($p[0].Id);" ^
    "    $wshell.SendKeys('{TAB}{TAB}{TAB}{TAB}{TAB}{TAB}{TAB} {TAB}1+{TAB}+{TAB}+{TAB}+{TAB}+{TAB}+{TAB}+{TAB}{ENTER}');" ^
    "}"

:: ------ FIN -----------
timeout /t 3 /nobreak >nul
taskkill /f /im NiceLabelPrint.exe

:: -------- LIBERO EL BLOQUEO -------------
rd "%LOCK_DIR%" 2>nul

exit