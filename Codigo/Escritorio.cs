using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Linq;
using System.Diagnostics;
using System.IO;

namespace Bruma
{
    internal class AccionesWindows
    {
        internal virtual void Atajo(int tecla){Win.Tecla(tecla);}
        internal virtual void VistaEscritorio()
        {
            object shell=null;
            try {
                shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application",true));
                Alternar(shell);
            } catch(Exception) {
                Atajo('D');
            } finally {
                if(shell!=null && Marshal.IsComObject(shell))Marshal.ReleaseComObject(shell);
            }
        }
        internal static void Alternar(object shell)
        {
            shell.GetType().InvokeMember("ToggleDesktop",BindingFlags.InvokeMethod,null,shell,null);
        }
        internal virtual void Ejecutar(string destino)
        {
            try { Process.Start(new ProcessStartInfo(destino){UseShellExecute=true}); }
            catch(Exception ex){ MessageBox.Show(ex.Message,"Bruma"); }
        }
        internal virtual void Activar(Tarea t)
        {
            if(Aplicaciones.Vigente(t))Win.Frente(t.H,false);
        }
        internal virtual void Otra(Acceso a)
        {
            if(!string.IsNullOrEmpty(a.Ruta))Aplicaciones.Abrir(a.Ruta);
        }
    }

    internal sealed partial class Barra
    {
        const double AnchoEsquina=12;
        Button esquina;
        AccionesWindows acciones=new AccionesWindows();
        object destinoArrastre;
        double arrastreDesde;
        bool arrastreMostrado;
        [DllImport("user32.dll",EntryPoint="SetWindowLongW")]
        static extern int EstiloVentana(IntPtr handle,int indice,int valor);

        void PrepararBarra()
        {
            // La barra sigue accesible al mostrar el escritorio y no entra en Alt+Tab.
            int extendido=Win.GetWindowLong(hwnd,-20);
            EstiloVentana(hwnd,-20,(extendido|0x80)&~0x40000);
        }
        void CrearEsquina()
        {
            esquina=new Button{
                Width=AnchoEsquina,HorizontalAlignment=HorizontalAlignment.Right,
                VerticalAlignment=VerticalAlignment.Stretch,Margin=new Thickness(0),Padding=new Thickness(0),
                Background=Brushes.Transparent,BorderThickness=new Thickness(0),Focusable=false,
                ToolTip="Mostrar escritorio (Win + D)",AllowDrop=true,Cursor=Cursors.Arrow
            };
            AutomationProperties.SetName(esquina,"Mostrar escritorio o restaurar ventanas");
            AutomationProperties.SetAutomationId(esquina,"Bruma.MostrarEscritorio");
            ToolTipService.SetInitialShowDelay(esquina,360);
            esquina.Template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
                <Grid x:Name='area' Background='Transparent' SnapsToDevicePixels='True'>
                  <Border x:Name='linea' HorizontalAlignment='Left' Width='1' Margin='1,7,0,7' Background='#5CAAC4DC'/>
                </Grid>
                <ControlTemplate.Triggers>
                    <Trigger Property='IsMouseOver' Value='True'>
                        <Setter TargetName='area' Property='Background' Value='#279BD6FF'/>
                        <Setter TargetName='linea' Property='Background' Value='#BCDFF5FF'/>
                    </Trigger>
                    <Trigger Property='IsPressed' Value='True'>
                        <Setter TargetName='area' Property='Background' Value='#387EC3F8'/>
                    </Trigger>
                </ControlTemplate.Triggers></ControlTemplate>");
            esquina.Click+=delegate(object sender,RoutedEventArgs e){e.Handled=true;MostrarEscritorio();};
            esquina.MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){
                e.Handled=true;
                var m=UI.Menu();
                UI.Item(m,"Mostrar escritorio    Win + D",MostrarEscritorio);
                UI.Item(m,"Configuración de la barra",MenuPersonalizar);
                Mostrar(m);
            };
            fondo.Children.Add(esquina); Panel.SetZIndex(esquina,5);
            IniciarArrastre();
        }
        internal bool EsEsquina(Point p)
        {
            return !prefs.SinEsquina && p.X>=ActualWidth-AnchoEsquina && p.X<ActualWidth && p.Y>=0 && p.Y<ActualHeight;
        }
        internal bool ClickEnEsquina(int mensaje,IntPtr l)
        {
            // WM_MOUSEACTIVATE: no es necesario que Bruma reciba el foco para mostrar el escritorio.
            if(mensaje!=0x0021 || ((((long)l)>>16)&0xFFFF)!=0x0201 || !IsLoaded || prefs.SinEsquina)return false;
            Punto punto;
            return Win.GetCursorPos(out punto) && EsEsquina(PointFromScreen(new Point(punto.X,punto.Y)));
        }
        void MostrarEscritorio()
        {
            if(fin)return;
            OcultarVistas();
            tolerar=reloj.Elapsed.TotalSeconds+1;
            acciones.VistaEscritorio();
            proximo=0;
        }
        void LimpiarArrastre()
        {
            relojArrastre.Stop();destinoArrastre=null;arrastreMostrado=false;enFranja=false;
            if(ayudaArrastre!=null)ayudaArrastre.IsOpen=false;
        }
        internal void ActivarConArrastre(object destino,double s)
        {
            if(destino==null){LimpiarArrastre();return;}
            if(destino!=destinoArrastre){
                destinoArrastre=destino;arrastreDesde=s;arrastreMostrado=false;
            }
            if(arrastreMostrado || s-arrastreDesde<.58)return;
            arrastreMostrado=true;
            if(destino==esquina){
                var clase=Win.Clase(Win.GetForegroundWindow());
                if(clase!="Progman" && clase!="WorkerW")MostrarEscritorio();
                if(enFranja)AyudaFranja("Arrastrá hasta el lugar del escritorio donde querés soltarlo");
                return;
            }
            var app=destino as Acceso;
            if(app==null)return;
            if(app.Ventanas.Count==1){
                ignorar=app;OcultarVistas();acciones.Activar(app.Ventanas[0]);
            }else if(app.Ventanas.Count>1)VerVistas(app);
        }
        void SeguirArchivo(object sender,DragEventArgs e)
        {
            if(arrastrada!=null || !ArrastreCompatible(e.Data))return;
            var p=e.GetPosition(this);double s=reloj.Elapsed.TotalSeconds;
            tolerar=s+1;
            if(EsEsquina(p)){
                bool copiar=PuedeCopiar(e.Data,e.AllowedEffects);
                e.Effects=copiar?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;
                if(!enFranja){
                    enFranja=true;indiceAyuda++;
                    AyudaFranja(copiar?"Soltá para copiar al escritorio o mantené para mostrarlo":"Mantené para mostrar el escritorio");
                }
                ActivarConArrastre(esquina,s);
            }else{
                if(enFranja)LimpiarArrastre();
                var a=BajoPuntero(new Punto{X=(int)(p.X*escala),Y=pos+(int)(p.Y*escala)});
                ActivarConArrastre(a!=null && a.Ventanas.Count>0?a:null,s);
            }
            if(destinoArrastre!=null && !relojArrastre.IsEnabled)relojArrastre.Start();
        }
    }
}
