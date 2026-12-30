using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Bruma
{
    internal sealed partial class Barra
    {
        BandejaWindows notificacion=new BandejaWindows();
        Border botonOcultos;
        readonly RotateTransform giroFlecha=new RotateTransform();
        IntPtr panelIconos;
        bool usandoRecorte;
        CancellationTokenSource cambioIconos;
        bool cerrarAlSoltar;
        double ultimoCierre=-1,ajustarPanel;
        ToolTip avisoIconos;
        bool ViendoIconos { get { return panelIconos!=IntPtr.Zero || cambioIconos!=null; } }
        void CrearFlecha(FrameworkElement flecha)
        {
            flecha.RenderTransformOrigin=new Point(.5,.5);
            flecha.RenderTransform=giroFlecha;
            botonOcultos=UI.Boton(28,"Mostrar íconos ocultos",flecha,AlternarIconos);
            AutomationProperties.SetName(botonOcultos,"Mostrar íconos ocultos");
            botonOcultos.PreviewMouseLeftButtonDown+=delegate{
                // El propio shell puede descartar el panel antes del evento MouseUp.
                cerrarAlSoltar=panelIconos!=IntPtr.Zero || notificacion.PanelActual()!=IntPtr.Zero ||
                    reloj.Elapsed.TotalSeconds-ultimoCierre<.20;
            };
            sistema.Children.Add(botonOcultos);
        }
        void IndicarIconos(bool abierto)
        {
            string nombre=abierto?"Ocultar íconos":"Mostrar íconos ocultos";
            botonOcultos.ToolTip=nombre;
            AutomationProperties.SetName(botonOcultos,nombre);
            giroFlecha.BeginAnimation(RotateTransform.AngleProperty,
                new DoubleAnimation(abierto?180:0,TimeSpan.FromMilliseconds(140)){
                    EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
        }
        void ColocarIconos()
        {
            if(panelIconos==IntPtr.Zero || fin || !IsLoaded)return;
            var centroFlecha=botonOcultos.TranslatePoint(new Point(botonOcultos.ActualWidth/2,0),this);
            notificacion.Colocar(panelIconos,(int)Math.Round(centroFlecha.X*escala),pos,ancho,
                Math.Max(5,(int)Math.Round(8*escala)));
        }
        async void AlternarIconos()
        {
            bool cerrarPanel=cerrarAlSoltar || panelIconos!=IntPtr.Zero || notificacion.PanelActual()!=IntPtr.Zero;
            cerrarAlSoltar=false;
            await CambiarIconos(!cerrarPanel);
        }
        void RestablecerBandeja()
        {
            usandoRecorte=false;
            if(relevo!=null && relevo.Control!=null && !fin)relevo.Control.CerrarPanel();
            if(!fin && hwnd!=IntPtr.Zero && IsLoaded)Mover(true);
        }
        void FinIconos()
        {
            if(panelIconos!=IntPtr.Zero)ultimoCierre=reloj.Elapsed.TotalSeconds;
            panelIconos=IntPtr.Zero;ajustarPanel=0;
            if(!fin)IndicarIconos(false);
            tolerar=reloj.Elapsed.TotalSeconds+.84;
            RestablecerBandeja();
        }
        void FinalizarBandeja()
        {
            if(avisoIconos!=null)avisoIconos.IsOpen=false;
            if(cambioIconos!=null)cambioIconos.Cancel();
            if(panelIconos!=IntPtr.Zero && notificacion.PanelActual()==panelIconos) {
                Win.PostMessage(panelIconos,0x0100,new IntPtr(0x1B),IntPtr.Zero);
                Win.PostMessage(panelIconos,0x0101,new IntPtr(0x1B),IntPtr.Zero);
            }
            if(panelIconos!=IntPtr.Zero || usandoRecorte)FinIconos();
        }
        async void AvisoBandeja(string mensaje)
        {
            if(fin)return;
            if(avisoIconos!=null)avisoIconos.IsOpen=false;
            var info=avisoIconos=new ToolTip{Content=mensaje,PlacementTarget=botonOcultos,Placement=PlacementMode.Top};
            info.IsOpen=true;tolerar=reloj.Elapsed.TotalSeconds+3.2;
            await Task.Delay(3000);
            info.IsOpen=false;
            if(avisoIconos==info)avisoIconos=null;
        }
        void RevisarBandeja(double s)
        {
            if(panelIconos==IntPtr.Zero || cambioIconos!=null)return;
            if(notificacion.PanelActual()!=panelIconos){FinIconos();return;}
            if(ajustarPanel>0 && s>=ajustarPanel) {ajustarPanel=0;ColocarIconos();}
        }
        async Task<bool> CambiarIconos(bool abrir)
        {
            if(fin || cambioIconos!=null)return false;
            if(avisoIconos!=null)avisoIconos.IsOpen=false;
            OcultarVistas();
            var ctrl=cambioIconos=new CancellationTokenSource();
            var token=ctrl.Token;
            ctrl.CancelAfter(3200);
            try {
                IntPtr panel=notificacion.PanelActual();
                if(!abrir && panel==IntPtr.Zero){FinIconos();return true;}
                IntPtr raiz=notificacion.BarraNativa;
                if(raiz==IntPtr.Zero)throw new InvalidOperationException();
                if((panel!=IntPtr.Zero)!=abrir) {
                    var resultado=BandejaWindows.Respuesta.SinFlecha;
                    for(int i=0;i<3;i++){
                        // El primer intento usa accesibilidad sin cambiar la visibilidad.
                        // Algunas versiones de Windows solo exponen la flecha con WS_VISIBLE.
                        if(i==1 && abrir && !Win.IsWindowVisible(raiz) && relevo!=null && relevo.Control!=null) {
                            usandoRecorte=relevo.Control.AutorizarPanel(raiz);
                            if(usandoRecorte) {
                                for(int j=0;j<12 && !Win.IsWindowVisible(raiz);j++)await Task.Delay(16,token);
                                if(fin || !relevo.Control.ConRecorte)throw new OperationCanceledException();
                            }
                        }
                        token.ThrowIfCancellationRequested();
                        if(raiz!=notificacion.BarraNativa)throw new OperationCanceledException();
                        var tarea=Task.Run(()=>notificacion.Invocar(raiz,abrir,token),token);
                        if(await Task.WhenAny(tarea,Task.Delay(3300,token))!=tarea)throw new OperationCanceledException();
                        resultado=await tarea;
                        if(resultado==BandejaWindows.Respuesta.Hecho || resultado==BandejaWindows.Respuesta.Cancelado)break;
                        await Task.Delay(90,token);
                    }
                    if(resultado==BandejaWindows.Respuesta.SinFlecha && abrir){
                        AvisoBandeja("Windows no tiene disponible la flecha de íconos ocultos.");
                        return false;
                    }
                    for(int i=0;i<45;i++){
                        token.ThrowIfCancellationRequested();
                        panel=notificacion.PanelActual();
                        if((panel!=IntPtr.Zero)==abrir)break;
                        await Task.Delay(24,token);
                    }
                }
                token.ThrowIfCancellationRequested();
                if(fin)return false;
                if(panel==IntPtr.Zero) {
                    if(!abrir){FinIconos();return true;}
                    throw new InvalidOperationException();
                }
                panelIconos=panel;
                IndicarIconos(true);
                ColocarIconos();
                ajustarPanel=reloj.Elapsed.TotalSeconds+.26;
                return abrir;
            } catch(Exception) {
                if(!fin)AvisoBandeja(prueba?"Windows no respondió. Probá la flecha de la barra original.":"Windows no permitió abrir los íconos ocultos. Podés volver a Windows con Ctrl + Alt + F11.");
                return false;
            } finally {
                if(ctrl==cambioIconos)cambioIconos=null;
                ctrl.Dispose();
                if(panelIconos==IntPtr.Zero && usandoRecorte)RestablecerBandeja();
            }
        }
    }
}

