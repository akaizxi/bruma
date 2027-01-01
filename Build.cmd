@echo off
setlocal
pushd "%~dp0src" || exit /b 1
set "RT=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
set "MD=%SystemRoot%\System32\WinMetadata"
if not exist "%RT%\csc.exe" goto failed
call :compile /target:winexe /out:"..\Bruma.exe"
if errorlevel 1 goto failed
call :motion "..\PetMotion" || goto failed
echo Built Bruma.exe
if /i not "%~1"=="test" goto done

if not exist "..\tests\out" mkdir "..\tests\out"
if not exist "..\tests\out\lib" mkdir "..\tests\out\lib"
copy /y "..\lib\*.dll" "..\tests\out\lib\" >nul || goto failed
copy /y "..\Bruma.exe.config" "..\tests\out\Bruma.Tests.exe.config" >nul || goto failed
call :compile /target:exe /main:Bruma.Jardin.Control /out:"..\tests\out\Bruma.Tests.exe" "..\tests\IntegrationTests.cs"
if errorlevel 1 goto failed
call :motion "..\tests\out\PetMotion" || goto failed
pushd "..\tests\out" || goto failed
Bruma.Tests.exe
set "result=%errorlevel%"
popd
if not "%result%"=="0" goto failed

:done
popd
exit /b 0

:failed
echo Build or tests failed. Check the messages above. 1>&2
popd
exit /b 1

:motion
if not exist "%~1" mkdir "%~1" || exit /b 1
for %%G in (music steps food heart) do (
    if not exist "%~1\%%G.gif" (
        copy /b "..\assets\pets\%%G.gif" "%~1\%%G.gif" >nul || exit /b 1
    )
)
exit /b 0

:compile
"%RT%\csc.exe" /nologo /platform:x64 /optimize+ /codepage:65001 /win32icon:Bruma.ico %* ^
 /r:"%RT%\WPF\PresentationFramework.dll" /r:"%RT%\WPF\PresentationCore.dll" /r:"%RT%\WPF\WindowsBase.dll" ^
 /r:"%RT%\WPF\UIAutomationClient.dll" /r:"%RT%\WPF\UIAutomationTypes.dll" ^
 /resource:Media\Widget.xaml,Widget.xaml /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
 /r:"..\lib\LibreHardwareMonitorLib.dll" /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:System.Net.Http.dll /r:System.Management.dll /r:"%MD%\Windows.Networking.winmd" ^
 /r:"%RT%\System.Runtime.dll" /r:"%RT%\System.Runtime.WindowsRuntime.dll" /r:"%RT%\System.Threading.Tasks.dll" ^
 /r:"%MD%\Windows.Foundation.winmd" /r:"%MD%\Windows.Media.winmd" /r:"%MD%\Windows.Storage.winmd" /r:"%MD%\Windows.Devices.winmd" ^
 /resource:Strings.txt,Strings.txt /r:System.Security.dll ^
 *.cs Desktop\*.cs Platform\*.cs Taskbar\*.cs Island\*.cs Media\*.cs ^
 Weather\*.cs Widgets\*.cs Pet\*.cs Duo\*.cs
exit /b %errorlevel%
