@echo off
setlocal
cd /d "%~dp0"

set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [HATA] Windows yerlesik .NET Framework 4.x csc.exe derleyicisi bulunamadi.
    exit /b 1
)

echo WolfTeamUniversalLauncher.exe derleniyor...
"%CSC%" /nologo /target:winexe /optimize+ /warnaserror+ /win32manifest:app.manifest ^
    /reference:System.dll ^
    /reference:System.Core.dll ^
    /reference:System.Drawing.dll ^
    /reference:System.Web.Extensions.dll ^
    /reference:System.Windows.Forms.dll ^
    /out:WolfTeamUniversalLauncher.exe ^
    src\Program.cs ^
    src\Models\ServerProfile.cs ^
    src\Services\AvitalBypassService.cs ^
    src\Services\BrokerLoopbackRelayService.cs ^
    src\Services\ServerProbeAndPatchService.cs ^
    src\UI\RegisterDialog.cs ^
    src\UI\MainForm.cs

if errorlevel 1 (
    echo [HATA] Derleme basarisiz oldu.
    exit /b 1
)

echo [OK] WolfTeamUniversalLauncher.exe basariyla olusturuldu.
endlocal
