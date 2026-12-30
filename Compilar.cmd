@echo off
setlocal
pushd "%~dp0Codigo" || exit /b 1
set "RT=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
set "MD=%SystemRoot%\System32\WinMetadata"
if not exist "%RT%\csc.exe" goto fallo
"%RT%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:"..\Bruma.exe" /win32icon:Bruma.ico ^
 /r:"%RT%\WPF\PresentationFramework.dll" /r:"%RT%\WPF\PresentationCore.dll" /r:"%RT%\WPF\WindowsBase.dll" ^
 /r:"%RT%\WPF\UIAutomationClient.dll" /r:"%RT%\WPF\UIAutomationTypes.dll" ^
 /resource:Widget.xaml,Widget.xaml /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
 /r:"..\Librerias\LibreHardwareMonitorLib.dll" /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:System.Net.Http.dll /r:System.Management.dll /r:"%MD%\Windows.Networking.winmd" ^
 /r:"%RT%\System.Runtime.dll" /r:"%RT%\System.Runtime.WindowsRuntime.dll" /r:"%RT%\System.Threading.Tasks.dll" ^
 /r:"%MD%\Windows.Foundation.winmd" /r:"%MD%\Windows.Media.winmd" /r:"%MD%\Windows.Storage.winmd" /r:"%MD%\Windows.Devices.winmd" ^
 Programa.cs Gaming.cs Idioma.cs /resource:Idiomas.txt,Idiomas.txt Sistema.cs Barra.cs Dock.cs Aplicaciones.cs Identidad.cs Miniaturas.cs Hover.cs BandejaWindows.cs IconosOcultos.cs Visual.cs Clima.cs Tiempo.cs Multimedia.cs Portada.cs Escritorio.cs Gestos.cs Personalizar.cs AudioBarra.cs BrilloBarra.cs AjustesBarra.cs ControlNativo.cs InicioSesion.cs Pronostico.cs PanelHoras.cs ClimaBarra.cs Soltar.cs Funciones.cs Barrido.cs Vista.cs RelojFlotante.cs Perfiles.cs Motor.cs Estudio.cs Diseno.cs Escena.cs Detalles.cs Isla.cs LienzoIsla.cs Estado.cs Confirmacion.cs Cuaderno.cs VistaNotas.cs NotasFlotantes.cs EditorWidgets.cs MiniWidgets.cs WidgetsDatos.cs ConexionRed.cs PruebaRed.cs Tarjeta.cs Puente.cs Mascota.cs Pincel.cs Mochi.cs Baile.cs Dibujo.cs Atelier.cs AbrirSobre.cs Carrera.cs Refugio.cs Compania.cs Paseo.cs Paisajes.cs Insignia.cs Postal.cs Dos.cs Mensajes.cs Jardin\*.cs /r:System.Security.dll
if errorlevel 1 goto fallo
echo Bruma.exe compilada.
popd
if /i not "%~1"=="prueba" pause
exit /b 0
:fallo
echo No se pudo compilar. Cerra Bruma y revisa el mensaje de arriba.
popd
if /i not "%~1"=="prueba" pause
exit /b 1


