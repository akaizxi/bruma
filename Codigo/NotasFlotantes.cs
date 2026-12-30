using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace Bruma {
    internal sealed class NotasFlotantes:Window {
        readonly Motor motor;
        readonly Perfil config;
        readonly ArchivoNotas archivo;
        internal readonly VistaNotas Vista;
        readonly DispatcherTimer apariencia=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)};
        bool registrada,cerrar;
        IntPtr h;

        internal NotasFlotantes(Motor m,Perfil p,ArchivoNotas a){
            motor=m;config=p;archivo=a;
            Title="Bruma · Notas";ShowInTaskbar=false;ShowActivated=false;
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;
            Background=Brushes.Transparent;WindowStartupLocation=WindowStartupLocation.Manual;
            Topmost=config.NotasEncima||motor.EnVista;
            Vista=new VistaNotas(p,archivo.Datos);
            Vista.Editada=archivo.Cambio;
            Vista.Mover=Mover;
            Vista.Menu=MenuNotas;
            Vista.Aspecto=delegate{apariencia.Stop();apariencia.Start();};
            apariencia.Tick+=delegate{apariencia.Stop();if(!cerrar)motor.GuardarActivo();};
            Width=Vista.Width+32;Height=Vista.Height+32;
            var contenedor=new Grid();
            Vista.Effect=new DropShadowEffect{Color=D.C("040814"),BlurRadius=18,ShadowDepth=5,Opacity=.24};
            contenedor.Children.Add(Vista);Content=contenedor;
            SourceInitialized+=delegate{
                h=new WindowInteropHelper(this).Handle;
                HwndSource.FromHwnd(h).AddHook(Mensaje);
            };
            Loaded+=delegate{Colocar();D.Aparecer(Vista);};
            Deactivated+=delegate{archivo.Guardar();GuardarApariencia();};
            Closing+=delegate(object o,System.ComponentModel.CancelEventArgs e){
                if(cerrar)return;
                e.Cancel=true;Dispatcher.BeginInvoke(new Action(delegate{
                    if(!cerrar && IsVisible){if(motor.EnVista)motor.Cancelar();else motor.AlternarNotas();}
                }));
            };
            Closed+=delegate{apariencia.Stop();Atajo(false);};
            Colocar();
        }
        internal void GuardarApariencia(){
            if(!apariencia.IsEnabled || cerrar)return;
            apariencia.Stop();motor.GuardarActivo();
        }
        internal void Terminar(){
            cerrar=true;apariencia.Stop();archivo.Guardar();Atajo(false);Close();
        }
        internal void Atajo(bool activar){
            if(h==IntPtr.Zero)return;
            if(registrada && !activar){Win.UnregisterHotKey(h,73);registrada=false;}
            if(!registrada && activar)registrada=Win.RegisterHotKey(h,73,0x4003,0x7A);
        }
        IntPtr Mensaje(IntPtr hwnd,int msg,IntPtr w,IntPtr l,ref bool tratado){
            if(msg==0x312 && w.ToInt32()==73){tratado=true;Dispatcher.BeginInvoke(new Action(motor.Salir));}
            if(msg==0x7E || msg==0x2E0)Dispatcher.BeginInvoke(new Action(delegate{if(IsVisible)Colocar();}));
            return IntPtr.Zero;
        }
        void MenuNotas(){
            var menu=UI.Menu();
            if(!motor.EnVista)UI.Item(menu,"Abrir Bruma…",motor.Mostrar);
            UI.Item(menu,"Nueva nota",Vista.Nueva);
            UI.Item(menu,"Mis notas",Vista.MostrarLista);
            UI.Separar(menu);
            UI.Item(menu,(config.NotasEncima?"✓  ":"")+"Siempre encima",delegate{
                config.NotasEncima=!config.NotasEncima;
                Topmost=config.NotasEncima||motor.EnVista;motor.GuardarActivo();
            });
            UI.Item(menu,"Restablecer posición",delegate{config.PosicionNotas=1;Colocar();motor.GuardarActivo();});
            if(!motor.EnVista){
                UI.Item(menu,"Ocultar Notas",motor.AlternarNotas);
                UI.Separar(menu);UI.Item(menu,"Restaurar Windows y salir",motor.Salir);
            }
            menu.PlacementTarget=Vista;menu.Placement=PlacementMode.MousePoint;menu.IsOpen=true;
        }
        void Mover(){
            double x=Left,y=Top;
            try{DragMove();}catch(InvalidOperationException){return;}
            if(cerrar || (Math.Abs(Left-x)<.5 && Math.Abs(Top-y)<.5))return;
            Limitar();
            config.NotasX=Left;config.NotasY=Top;config.PosicionNotas=4;motor.GuardarActivo();
        }
        void Colocar(){
            var a=SystemParameters.WorkArea;
            int pos=config.PosicionNotas;
            Left=pos==4?config.NotasX:(pos==1||pos==3?a.Left+24:a.Right-Width-24);
            Top=pos==4?config.NotasY:(pos<2?a.Top+32:a.Bottom-Height-32);
            Limitar();
        }
        void Limitar(){
            var area=SystemParameters.WorkArea;
            var fuente=PresentationSource.FromVisual(this);
            if(fuente!=null && fuente.CompositionTarget!=null){
                var m=fuente.CompositionTarget.TransformFromDevice;
                foreach(var pantalla in Forms.Screen.AllScreens){
                    var a=pantalla.WorkingArea;
                    var limites=new Rect(m.Transform(new Point(a.Left,a.Top)),m.Transform(new Point(a.Right,a.Bottom)));
                    if(limites.Contains(new Point(Left+Width/2,Top+34))){area=limites;break;}
                }
            }else if(config.PosicionNotas==4)return;
            Left=Math.Max(area.Left-12,Math.Min(Left,area.Right-Width+12));
            Top=Math.Max(area.Top-12,Math.Min(Top,area.Bottom-Height+12));
        }
    }
}
