using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Documents;
using Forms=System.Windows.Forms;
namespace Bruma
{
    internal sealed class RelojFlotante : Window
    {
        internal readonly Vista vista=new Vista();
        readonly Motor motor;
        Perfil perfil;
        DateTime? pausa;
        IntPtr h;
        bool registrado;
        internal int Pixeles {get{return vista.Pixeles;}}
        internal RelojFlotante(Motor m)
        {
            motor=m;
            Title="Bruma · Widget";
            WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
            ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;ShowActivated=false;
            SizeToContent=SizeToContent.WidthAndHeight;WindowStartupLocation=WindowStartupLocation.Manual;
            Content=vista.Panel;
            SourceInitialized+=delegate{
                h=new WindowInteropHelper(this).Handle;
                HwndSource.FromHwnd(h).AddHook(Mensaje);
            };
            Loaded+=delegate{Limitar();};
            Closed+=delegate{Atajo(false);vista.Mostrar(null);};
            MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
                if(perfil.Bloqueado || e.ButtonState!=MouseButtonState.Pressed)return;
                var x=Left;var y=Top;
                try{DragMove();}catch(InvalidOperationException){}
                Limitar();
                if(Math.Abs(x-Left)>.1||Math.Abs(y-Top)>.1){
                    perfil.X=Left;perfil.Y=Top;perfil.Posicion=4;motor.GuardarActivo();
                }
            };
            MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){
                e.Handled=true;
                var menu=UI.Menu();
                UI.Item(menu,"Abrir Bruma…",motor.Mostrar);
                UI.Separar(menu);
                UI.Item(menu,(perfil.Encima?"✓  ":"")+"Siempre encima",delegate{Topmost=perfil.Encima=!perfil.Encima;motor.GuardarActivo();});
                UI.Item(menu,(perfil.Bloqueado?"✓  ":"")+"Bloquear posición",delegate{perfil.Bloqueado=!perfil.Bloqueado;motor.GuardarActivo();});
                UI.Item(menu,"Restablecer posición",delegate{perfil.Posicion=0;Configurar(perfil);motor.GuardarActivo();});
                UI.Separar(menu);UI.Item(menu,"Restaurar Windows y salir",motor.Salir);
                menu.PlacementTarget=vista.Panel;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint;menu.IsOpen=true;
            };
        }
        internal void Atajo(bool activar){
            if(h==IntPtr.Zero)return;
            if(registrado && !activar){Win.UnregisterHotKey(h,70);registrado=false;}
            else if(!registrado && activar)registrado=Win.RegisterHotKey(h,70,0x4003,0x7A);
        }
        IntPtr Mensaje(IntPtr v,int msg,IntPtr w,IntPtr l,ref bool hecho){
            if(msg==0x312 && w.ToInt32()==70){hecho=true;Dispatcher.BeginInvoke(new Action(motor.Salir));}
            if(msg==0x7E || msg==0x2E0)Dispatcher.BeginInvoke(new Action(delegate{if(IsVisible)Configurar(perfil);}));
            return IntPtr.Zero;
        }
        internal void Configurar(Perfil p){
            perfil=p;Topmost=p.Encima;Opacity=p.OpacidadWidget/100.0;
            vista.Animaciones=!p.SinAnimacion;
            vista.Segundos=p.SegundosWidget;
            double factor=p.Tamano/100.0;
            vista.Tema(false,factor);
            TextElement.SetForeground(vista.Panel,UI.Color(p.TextoReal));
            vista.Reloj(DateTime.Now);
            if(p.SoloHora)vista.Mostrar(null);
            var a=SystemParameters.WorkArea;
            bool izquierda=p.Posicion==1||p.Posicion==3;
            vista.AlinearIzquierda(izquierda);
            Left=izquierda?a.Left+48:a.Right-vista.Panel.Width*factor-48;
            Top=p.Posicion>=2?a.Bottom-(p.SoloHora?65:232)*factor-65:a.Top+48;
            if(p.Posicion==4){Left=p.X;Top=p.Y;}
            Limitar();
        }
        void Limitar(){
            if(perfil==null)return;
            double factor=perfil.Tamano/100.0, ancho=vista.Panel.Width*factor;
            var area=SystemParameters.WorkArea;
            var fuente=PresentationSource.FromVisual(this);
            if(fuente!=null && fuente.CompositionTarget!=null) {
                var m=fuente.CompositionTarget.TransformFromDevice;
                foreach(var monitor in Forms.Screen.AllScreens){
                    var a=monitor.WorkingArea;
                    var limites=new Rect(m.Transform(new Point(a.Left,a.Top)),m.Transform(new Point(a.Right,a.Bottom)));
                    if(limites.Contains(new Point(Left+ancho/2,Top+20))){area=limites;break;}
                }
            }
            Left=Math.Max(area.Left,Math.Min(Left,area.Right-ancho));
            Top=Math.Max(area.Top,Math.Min(Top,area.Bottom-(perfil.SoloHora?65:232)*factor));
        }
        internal void Hora(DateTime ahora){vista.Reloj(ahora);}
        internal void Cancion(Pista pista){
            if(perfil.SoloHora){vista.Mostrar(null);return;}
            if(pista==null||(!pista.Suena&&!perfil.ConPausa)){
                if(!pausa.HasValue)pausa=DateTime.UtcNow;
                if((DateTime.UtcNow-pausa.Value).TotalMilliseconds>1200)vista.Mostrar(null);
                return;
            }
            pausa=null;vista.Mostrar(pista);
        }
    }
}
