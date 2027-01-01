// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Diagnostics;
namespace Bruma.Jardin {
 internal sealed class Vida {
    readonly Archivo disco=new Archivo(Path.Combine(Programa.Datos,"Jardin","v36"));
    Hogar actual;
    readonly bool prueba;
    internal Vida(bool demo){prueba=demo;}
    internal Hogar Obtener(bool ensayo){
        if(actual==null){
            var juego=new Hogar();
            if(!prueba)disco.Cargar(juego,Path.Combine(Programa.Datos,"mochi.json"),
              Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BrumaMascotas","partida.json"),
              Path.Combine(Programa.Datos,"Jardin","partida.json"));
            actual=juego;
        }
        return ensayo||prueba?disco.Copiar(actual):actual;
    }
    internal void Guardar(Hogar juego){if(!prueba&&juego==actual)disco.Guardar(actual);}
    internal static void Paso(Mochi pet,Ficha ficha,double t){
        pet.Animar(t,ficha!=null&&ficha.Sala.Jugando);
        if(ficha!=null)ficha.Paso();else pet.InvalidateVisual();
    }
 }
}
namespace Bruma {
    internal sealed partial class Compania : Window {
        readonly Motor motor;
        readonly Perfil perfil;
        readonly Jardin.Mochi gatito;
        readonly Jardin.Hogar juego;
        readonly Hogar duo;
        readonly DispatcherTimer estado=new DispatcherTimer();
        readonly Stopwatch reloj=Stopwatch.StartNew();
        readonly bool ensayo;
        Window menu;
        Jardin.Ficha ficha;
        Jardin.Contador contador;
        readonly Jardin.LogrosSteam logros=new Jardin.LogrosSteam();
        double revisar,guardar;
        bool error;
        internal bool Global{get{return contador!=null&&contador.Activo;}}
        [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int PonerEstilo(IntPtr h,int indice,int valor);
        Point inicio;
        double izq,arriba;
        bool mueve,atajo;
        IntPtr hwnd;
        
        DateTime cerrado;
        internal Compania(Motor m,Perfil p,Hogar casa){
            motor=m;perfil=p;duo=casa;ensayo=m.EnVista||m.Prueba;
            juego=m.Visita.Obtener(ensayo);
            if(juego.Datos.Nombre!=p.Apodo){juego.Datos.Nombre=p.Apodo;juego.Pendiente=true;}
            juego.Revisar(DateTime.Now);
            WindowStyle=WindowStyle.None;AllowsTransparency=true;ShowActivated=false;ShowInTaskbar=false;
            ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.Manual;
            Background=Brushes.Transparent;Topmost=m.EnVista||p.Gato.Encima;Title="Bruma · "+p.Apodo;
            double k=p.TamanoGato*.00755;
            Width=220*k;Height=212*k;
            
            gatito=new Jardin.Mochi(juego){Opacity=p.Gato.Opacidad/100.0,Sueno=juego.Dormido?1:0,DanceStyle=p.DanceStyle};
            Content=new Viewbox{Child=gatito,Stretch=Stretch.Uniform};Cursor=Cursors.Hand;
            if(!ensayo)BuildReminder();
            AutomationProperties.SetName(gatito,p.Apodo+" · Clic para cuidar, arrastrá para mover");
            var zona=Zona();Situar(p.Gato.Movido?p.Gato.X:zona.Right-Width-48,p.Gato.Movido?p.Gato.Y:zona.Bottom-Height);
            
            MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
                if(menu!=null){Cerrar();return;}
                Local(true);mueve=false;inicio=PointToScreen(e.GetPosition(this));izq=Left;arriba=Top;
                CaptureMouse();e.Handled=true;
            };
            MouseMove+=delegate(object o,MouseEventArgs e){
                if(!IsMouseCaptured||e.LeftButton!=MouseButtonState.Pressed)return;
                var pos=PointToScreen(e.GetPosition(this));
                Vector dif=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(pos-inicio);
                if(!mueve&&dif.Length<4)return;
                mueve=true;Situar(izq+dif.X,arriba+dif.Y);
            };
            MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){
                if(!IsMouseCaptured)return;
                ReleaseMouseCapture();e.Handled=true;
                if(mueve){
                    mueve=false;p.Gato.Movido=true;p.Gato.X=Left;p.Gato.Y=Top;motor.PosicionGato(p.Gato);
                }else if((DateTime.UtcNow-cerrado).TotalMilliseconds>180){gatito.Tocar();Mostrar(0);}
            };
            MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){e.Handled=true;Mostrar(2);};
            KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Escape)Cerrar();};
            SourceInitialized+=delegate{
                hwnd=new WindowInteropHelper(this).Handle;
                PonerEstilo(hwnd,-20,(Win.GetWindowLong(hwnd,-20)|0x80)&~0x40000);
                if(!motor.EnVista&&!motor.Prueba&&!p.Barra&&!p.Isla&&!p.Widget&&!p.Notas&&!p.Hay(0)){
                    atajo=Win.RegisterHotKey(hwnd,74,0x4003,0x7A);
                    if(atajo)HwndSource.FromHwnd(hwnd).AddHook(Atajo);
                }
            };
            
            IsVisibleChanged+=delegate{if(!IsVisible)Pausar();else if(IsLoaded)Reanudar();};
            estado.Interval=TimeSpan.FromMilliseconds(33);
            estado.Tick+=Paso;
            Loaded+=delegate{if(!ensayo){AttachFocus();logros.Iniciar();}RitmoJuego();estado.Start();Reanudar();};
            Closing+=delegate{Pausar();Cerrar();};
            Closed+=delegate{
                if(!ensayo){motor.Focus.Detach();ReturnHome();logros.Dispose();}
                estado.Stop();if(atajo)Win.UnregisterHotKey(hwnd,74);
                if(duo.Dos!=null)duo.Dos.Pausar();Guardar();
            };
        }
        internal void Alternar(){
            if(ensayo)return;
            SetCount(!perfil.DesktopCount);
            motor.PetChanged();
            if(ficha!=null)ficha.RefreshOptions();
        }
        void SetCount(bool enabled){
            perfil.DesktopCount=enabled;
            motor.EscritorioSolicitado=enabled;
            if(enabled)Reanudar();else Pausar();
        }
        internal void OnMusic(bool on){gatito.Playing=on&&perfil.MusicDance&&IsVisible&&!ensayo;}
        void SaveOptions(){
            if(ensayo)return;
            if(perfil.DesktopCount!=motor.EscritorioSolicitado)SetCount(perfil.DesktopCount);
            if(!perfil.Teclea)gatito.DetenerBaile();
            if(!perfil.MusicDance)OnMusic(false);
            gatito.DanceStyle=perfil.DanceStyle;
            motor.PetChanged();
        }
        internal void RitmoJuego(){
            estado.Interval=TimeSpan.FromMilliseconds(motor.Gaming&&!ensayo&&menu==null?83:33);
        }
        internal static bool PuedeReanudar(bool permiso,bool visible,bool prueba,bool activo){
            return permiso&&visible&&!prueba&&!activo;
        }
        void Reanudar(){
            if(hwnd==IntPtr.Zero||!PuedeReanudar(motor.EscritorioSolicitado,IsVisible,ensayo,Global))return;
            contador=new Jardin.Contador(HwndSource.FromHwnd(hwnd));
            if(!Global){perfil.DesktopCount=false;Detener();MessageBox.Show(Idioma.T("No se pudo activar. Podés seguir jugando dentro de Bruma."));}
            else motor.IndicarActividad(true);
        }
        void Recoger(){
            if(Global)Procesar(contador.Recoger());
        }
        internal void Procesar(Jardin.Contador.Lote lote){
            // Reward totals and gestures are independent. Never count a key twice.
            for(int n=0;n<lote.Teclas;n++)Toque(false);
            for(int n=0;n<lote.Clics;n++)Toque(true);
            if(!perfil.Teclea||gatito.Busy||(ficha!=null&&ficha.Sala.Jugando))return;
            for(int n=0;n<lote.Inicios+lote.Clics;n++)gatito.Bailar();
        }
        internal void Detener(){motor.EscritorioSolicitado=false;Pausar();}
        void Pausar(){
            if(contador!=null){Recoger();contador.Dispose();contador=null;motor.IndicarActividad(false);Guardar();}
            gatito.Quiet();gatito.DetenerBaile();
        }
        void Local(bool clic){
            if(Global)return;
            Procesar(clic?new Jardin.Contador.Lote{Clics=1}:new Jardin.Contador.Lote{Teclas=1,Inicios=1});
        }
        void Toque(bool clic){
            if(juego.Pulso(clic)){
                if(ficha!=null)ficha.Mostrar(juego.Aviso);
                Guardar();
            }
        }
        void Guardar(){
            if(ensayo||!juego.Pendiente)return;
            try{motor.Visita.Guardar(juego);error=false;}
            catch(Exception){
                if(!error){error=true;MessageBox.Show("No se pudo guardar la partida. Revisá el espacio disponible. Bruma volverá a intentarlo.","Bruma");}
            }
        }
        void Paso(object o,EventArgs a){
            double t=reloj.Elapsed.TotalSeconds;
            if(t>=revisar){
                revisar=t+.55;
                bool ocultar=menu==null&&!ensayo&&t>=until&&perfil.OcultarGato&&Win.PantallaCompleta(Win.GetForegroundWindow(),hwnd);
                if(ocultar&&IsVisible)Hide();else if(!ocultar&&!IsVisible)Show();
                if(!IsMouseCaptured&&menu==null&&IsVisible)Situar(Left,Top);
                if((!ensayo||ficha==null)&&juego.Revisar(DateTime.Now)&&!juego.Dormido)gatito.Amanecer(false);
            }
            if(!ensayo){FocusTick(t);logros.Paso(juego.Datos.Logros);}
            if(t>=guardar){guardar=t+3;Guardar();}
            if(!IsVisible)return;
            gatito.Busy=ficha!=null&&(ficha.Pagina==1||ficha.Pagina==3||ficha.Pagina==6);
            // Timestamp a fresh gesture with this frame, even after a slow UI tick.
            Jardin.Vida.Paso(gatito,ficha,t);Recoger();
        }
        IntPtr Atajo(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
            if(msg==0x312&&w.ToInt32()==74){handled=true;Dispatcher.BeginInvoke(new Action(motor.Salir));}
            return IntPtr.Zero;
        }
        Rect Zona(){
            var z=SystemParameters.WorkArea;
            if(perfil.Barra)z.Height=Math.Max(1,Math.Min(z.Height,SystemParameters.PrimaryScreenHeight-48-z.Top));
            return z;
        }
        void Situar(double x,double y){
            var z=Zona();
            Left=Math.Max(z.Left,Math.Min(x,z.Right-Width));
            Top=Math.Max(z.Top,Math.Min(y,z.Bottom-Height));
        }
        
        void Cerrar(){if(menu!=null)menu.Close();}
        internal void Mostrar(int pagina){
            if(menu!=null){if(ficha!=null)ficha.Ir(pagina);menu.Activate();return;}
            if(!IsVisible)return;
            ficha=new Jardin.Ficha(gatito,Cerrar,SaveOptions,pagina,ensayo,perfil,motor.Focus,ensayo?null:duo);
            ficha.PreviewMouseDown+=delegate{Local(true);};
            ficha.PreviewKeyDown+=delegate(object s,KeyEventArgs e){if(!e.IsRepeat&&e.Key!=Key.Escape)Local(false);};
            FrameworkElement panel=ficha;
            var zona=Zona();
            double escala=Math.Min(1,Math.Min((zona.Height-14)/panel.Height,(zona.Width-14)/panel.Width));
            double w=panel.Width*escala,h=panel.Height*escala;
            var ventana=new Window{Owner=this,ShowInTaskbar=false,Title="Bruma · Mascota",
             WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,
             Background=Brushes.Transparent,WindowStartupLocation=WindowStartupLocation.Manual,Topmost=Topmost,
             Width=w,Height=h,Content=new Viewbox{Child=panel,Stretch=Stretch.Uniform},
             Left=Math.Max(zona.Left+6,Math.Min(Left+(Width-w)*.5,zona.Right-w-6)),
             Top=Math.Max(zona.Top+6,Math.Min(Top+Height-h,zona.Bottom-h-6))};
            ventana.Deactivated+=delegate{
                ventana.Dispatcher.BeginInvoke(new Action(delegate{if(!linking&&!motor.Focus.Picking&&menu==ventana&&!ventana.IsActive&&ventana.IsVisible)Cerrar();}));
            };
            ventana.PreviewKeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Escape){e.Handled=true;Cerrar();}};
            ventana.Closed+=delegate{
                if(!ensayo&&duo.Dos!=null)duo.Dos.Pausar();
                if(ficha!=null){ficha.Soltar();ficha=null;}
                menu=null;RitmoJuego();gatito.Opacity=perfil.Gato.Opacidad/100.0;cerrado=DateTime.UtcNow;Guardar();
            };
            menu=ventana;RitmoJuego();gatito.Opacity=0;menu.Show();panel.Focus();
        }
    }

    internal sealed partial class Estudio {
        void ConfigurarGato(StackPanel cuerpo){
            var p=actual;
            Jardin.Hogar hogar;
            try{hogar=motor.Visita.Obtener(true);}catch(Exception error){Explicar(cuerpo,error.Message);return;}
            hogar.Datos.Nombre=p.Apodo;
            hogar.Datos.Sobres=Math.Max(2,hogar.Datos.Sobres);
            hogar.Datos.Saciedad=Math.Min(52,hogar.Datos.Saciedad);
            hogar.Datos.Packs=Math.Max(1,hogar.Datos.Packs);
            hogar.Dormido=false;
            var gato=new Jardin.Mochi(hogar);
            var panel=new Jardin.Ficha(gato,null,null,0,true);
            var tablero=new Viewbox{Child=panel,Stretch=Stretch.Uniform,MaxHeight=505};
            var animar=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};
            var tiempo=Stopwatch.StartNew();
            animar.Tick+=delegate{Jardin.Vida.Paso(gato,panel,tiempo.Elapsed.TotalSeconds);};
            tablero.IsVisibleChanged+=delegate{if(tablero.IsVisible)animar.Start();else animar.Stop();};
            tablero.Unloaded+=delegate{animar.Stop();panel.Soltar();};
            var conjunto=new Grid();
            var parcial=new ColumnDefinition();var ajustes=new ColumnDefinition{Width=new GridLength(305)};
            conjunto.ColumnDefinitions.Add(parcial);conjunto.ColumnDefinitions.Add(ajustes);
            conjunto.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            conjunto.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            var muestraPet=new StackPanel{Margin=new Thickness(0,0,24,0)};
            var controles=new StackPanel();
            Grid.SetColumn(controles,1);conjunto.Children.Add(muestraPet);conjunto.Children.Add(controles);
            cuerpo.Children.Add(conjunto);
            conjunto.SizeChanged+=delegate{
                bool chico=conjunto.ActualWidth<578;
                if((Grid.GetRow(controles)==1)==chico)return;
                ajustes.Width=new GridLength(chico?0:305);
                Grid.SetColumn(controles,chico?0:1);Grid.SetRow(controles,chico?1:0);
                muestraPet.Margin=new Thickness(0,0,chico?0:24,0);
            };
            var activa=motor.MascotaActiva;
            if(activa!=null){
                var fila=new DockPanel{Margin=new Thickness(0,0,0,14)};
                D.Add(fila,D.Boton("Dúo",delegate{if(motor.MascotaActiva!=null)motor.MascotaActiva.Mostrar(8);},"",0,94),Dock.Right);
                fila.Children.Add(D.Boton("Abrir mi mascota",delegate{if(motor.MascotaActiva!=null)motor.MascotaActiva.Mostrar(0);},"",1,178));
                controles.Children.Add(fila);
            }
            muestraPet.Children.Add(tablero);
            muestraPet.Children.Add(new Border{Height=8});
            Explicar(muestraPet,"Vista interactiva. Podés probar ropa, comidas y sobres sin gastar nada de tu partida.");
            if(activa==null)controles.Children.Add(Opcion("Contador de escritorio",p.DesktopCount,v=>{p.DesktopCount=v;Cambiar();}));
            if(activa==null)Explicar(controles,"Activá Mascota y confirmá la vista previa. Después, tocá al animalito en tu escritorio para cuidarlo.");
            var estadoCuenta=D.Texto("",13,D.Blanco,true);
        var zonaBoton=new ContentControl{Margin=new Thickness(0,6,0,14)};
        if(activa!=null){
            controles.Children.Add(estadoCuenta);controles.Children.Add(zonaBoton);
        }
        var datos=new DockPanel{Margin=new Thickness(0,2,0,5)};
            var caja=new TextBox{Text=p.Apodo,MaxLength=16,Width=128};
            var editar=D.CampoTexto(caja,"Mochi");editar.HorizontalAlignment=HorizontalAlignment.Right;
            caja.TextChanged+=delegate{p.Apodo=caja.Text;hogar.Datos.Nombre=p.Apodo;panel.Ir(panel.Pagina);Cambiar();};
            D.Add(datos,editar,Dock.Right);
            var restablecer=D.Boton("Volver a la esquina",delegate{p.Gato.Movido=false;Cambiar();},"reiniciar",3,169);
            datos.Children.Add(D.Texto("Nombre de la mascota"));controles.Children.Add(datos);
            controles.Children.Add(Rango("Tamaño",p.TamanoGato,65,175,5,n=>{p.TamanoGato=n;Cambiar();}));
            controles.Children.Add(Rango("Opacidad",p.Gato.Opacidad,30,100,1,n=>{p.Gato.Opacidad=n;tablero.Opacity=n/100.0;Cambiar();}));
            tablero.Opacity=p.Gato.Opacidad/100.0;
            var baile=new DockPanel{Height=38};
            D.Add(baile,D.Switch(p.Teclea,delegate(bool activo){
                p.Teclea=activo;if(!activo)gato.DetenerBaile();Cambiar();
            },"Baile con teclas y clics"),Dock.Right);
            var probar=D.Boton("Probar baile",gato.Bailar,"",0,110,29);probar.ToolTip=Idioma.T("Tocá una vez para un gesto o varias veces para encadenar el baile.");probar.Margin=new Thickness(0,0,14,0);
            D.Add(baile,probar,Dock.Right);baile.Children.Add(D.Texto("Baile con teclas y clics",13,D.Blanco));controles.Children.Add(baile);
            KeyEventHandler ensayo=delegate(object sender,KeyEventArgs e){
                if(!tablero.IsVisible||e.IsRepeat)return;
                if(probar.IsKeyboardFocused&&(e.Key==Key.Enter||e.Key==Key.Space))return;
                if(p.Teclea)gato.Bailar();
            };
            MouseButtonEventHandler click=delegate{
                if(!probar.IsMouseOver&&tablero.IsVisible&&p.Teclea&&panel.Pagina!=1&&panel.Pagina!=3&&panel.Pagina!=6&&!panel.Sala.Jugando)gato.Bailar();
            };
            tablero.Loaded+=delegate{PreviewKeyDown+=ensayo;PreviewMouseDown+=click;};
            tablero.Unloaded+=delegate{PreviewKeyDown-=ensayo;PreviewMouseDown-=click;};
            controles.Children.Add(Opcion("Siempre encima",p.Gato.Encima,v=>{p.Gato.Encima=v;Cambiar();}));
            controles.Children.Add(Opcion("Ocultar en pantalla completa",p.OcultarGato,v=>{p.OcultarGato=v;Cambiar();}));
            
            restablecer.Margin=new Thickness(0,6,0,5);
        controles.Children.Add(restablecer);
        controles.Children.Add(new Border{Height=1,Background=D.Linea,Margin=new Thickness(0,12,0,0)});
        bool? ultimo=null;
            Action refrescar=delegate{
                var ahora=motor.MascotaActiva;
                var datosJuego=ahora==null?hogar.Datos:motor.Visita.Obtener(false).Datos;
                bool global=ahora!=null&&motor.EscritorioSolicitado;
                estadoCuenta.Text=Idioma.T(global?(ahora.Global?"Escritorio activo":"En pausa"):"Solo dentro de la mascota")+"   ·   "+datosJuego.Total.ToString("N0");
                if(ultimo==global)return;
                ultimo=global;
                if(ahora!=null)zonaBoton.Content=D.Boton(global?"Detener contador de escritorio":"Contar también en el escritorio",delegate{
                    if(motor.MascotaActiva!=null)motor.MascotaActiva.Alternar();
                },"",0,245);
            };
            refrescar();double proximo=0;
            animar.Tick+=delegate{if(gato.Tiempo>=proximo){proximo=gato.Tiempo+.5;refrescar();}};
            Explicar(controles,"Cada 100 teclas o clics ganás una porción. Cada 500, un sobre. Cada nivel suma dos sobres y seis porciones a elección.");
        }
    }
}
