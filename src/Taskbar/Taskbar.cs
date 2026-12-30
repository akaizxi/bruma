using System;
using System.Linq;
using System.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Globalization;

namespace Bruma
{
    internal sealed partial class Barra : Window
    {
        readonly bool prueba;
        internal bool Superpuesta;
        internal void BandejaDesdeIsla(){AlternarIconos();}
        readonly Relevo relevo;
        readonly EventWaitHandle cerrar;
        internal readonly Clima clima=new Clima();
        internal readonly EnCurso musica=new EnCurso();
        internal readonly Grid fondo=new Grid();
        readonly StackPanel centro=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
        readonly StackPanel sistema=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,0,9,0)};
        internal readonly TextBlock hora=UI.Texto("",12.6,UI.Blanco,true),fecha=UI.Texto("",11.4,UI.Suave,false);
        readonly DispatcherTimer latido=new DispatcherTimer(),animacion=new DispatcherTimer();
        readonly Stopwatch reloj=Stopwatch.StartNew();
        Preferencias prefs;
        IntPtr hwnd;
        double escala=1;
        int alto,ancho,baseY,pos=int.MinValue;
        bool enMenu,soltando,oculto,fin,escaneando,avisado;
        double desde,hasta,t0,progreso,tolerar=5,proximaArea,proximo,proximaPista,proximoClima=3;
        int indice;
        internal static readonly string[] Modos={"sol","nublado","lluvia","tormenta","noche","lluvia nocturna","nieve","niebla"};
        bool rotar;
        internal Barra(Relevo control,EventWaitHandle salir,bool demo)
        {
            prueba=demo; relevo=control; cerrar=salir;
            prefs=Preferencias.Leer();
            if(demo)prefs.Ocultar=false;
            Title="Barra Bruma";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
            ShowInTaskbar=false;Topmost=true;ShowActivated=!demo;AllowsTransparency=true;Background=Brushes.Transparent;
            WindowStartupLocation=WindowStartupLocation.Manual;
            Left=0;Top=Win.Alto;Width=Win.Ancho;Height=48;
            UseLayoutRounding=true;SnapsToDevicePixels=true;fondo.ClipToBounds=true;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            fondo.Background=new LinearGradientBrush(Color.FromRgb(31,35,43),Color.FromRgb(21,24,30),90);
            fondo.Children.Add(new Border{Height=1,VerticalAlignment=VerticalAlignment.Top,Background=UI.Color("27C2D8EF"),IsHitTestVisible=false});
            fondo.Children.Add(musica); fondo.Children.Add(centro); fondo.Children.Add(sistema);
            Content=fondo;
            CrearEsquina();
            var flecha=UI.Glifo("M0 5 L5 0 L10 5 L9 6 L5 2 L1 6 Z",UI.Blanco,11,6);
            CrearFlecha(flecha);
            AccesosSistema();CrearSonido();
            clima.Margin=new Thickness(8,0,7,0);
            PrepararClima();
            clima.MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e) {e.Handled=true; MenuClima();};
            sistema.Children.Add(clima);
            hora.HorizontalAlignment=fecha.HorizontalAlignment=HorizontalAlignment.Right;
            var relojVisual=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,4,0)};
            relojVisual.Children.Add(hora);relojVisual.Children.Add(fecha);
            RelojSistema(relojVisual);MostrarAccesos();
            if(demo) {clima.Simular("sol");rotar=true;}
            MostrarHora(DateTime.Now);
            MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){ if(!e.Handled)MenuPrincipal(); };
            AllowDrop=true;
            DragOver+=AlArrastrar;Drop+=AlSoltar;
            KeyDown+=delegate(object o,KeyEventArgs e){ if(e.Key==Key.Escape){ if(ViendoClima){e.Handled=true;CerrarClima();}else if(ViendoIconos){e.Handled=true;AlternarIconos();}else if(vistas!=null)AccionVista(null,false);else if(prueba)Close(); } };
            SourceInitialized+=delegate {
                hwnd=new WindowInteropHelper(this).Handle;
                PrepararBarra();
                HwndSource.FromHwnd(hwnd).AddHook(Mensaje);
            };
            Loaded+=Iniciar;
            Closed+=delegate{
                fin=true;CerrarClima();LimpiarArrastre();if(avisoNivel!=null)avisoNivel.IsOpen=false;FinalizarBandeja();OcultarVistas();latido.Stop();animacion.Stop();clima.Animar=false;clima.ActualizarAnimacion();
                QuitarAvisos();
                if(hwnd!=IntPtr.Zero)Win.UnregisterHotKey(hwnd,71);
                if(relevo!=null)relevo.Dispose();
            };
        }
        long ultimoSegundo=-1;
        internal void MostrarHora(DateTime n)
        {
            ultimoSegundo=n.Ticks/TimeSpan.TicksPerSecond;
            hora.Text=n.ToString(prefs.Segundos?"HH:mm:ss":"HH:mm");fecha.Text=n.ToString("dd/MM/yyyy");
            relojBoton.ToolTip=n.ToString("dddd d 'de' MMMM 'de' yyyy",CultureInfo.GetCultureInfo("es-AR"))+" · Calendario y notificaciones";
        }
        IntPtr Mensaje(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled)
        {
            if(mensajeShell!=0 && msg==mensajeShell && w.ToInt64()==0x8006)SolicitarAtencion(l);
            if(relevo!=null && msg!=0 && msg==ControlNativo.Recreada) {
                Dispatcher.BeginInvoke(DispatcherPriority.Send,new Action(delegate{
                    if(fin || !latido.IsEnabled)return;
                    relevo.Cubrir();Medir();proximaArea=0;
                }));
            }
            if(!Superpuesta && ClickEnEsquina(msg,l)){handled=true;return new IntPtr(3);}
            if(msg==0x312 && w.ToInt32()==71){handled=true;Dispatcher.BeginInvoke(new Action(Close));}
            if(msg==0x7E || msg==0x02E0) Dispatcher.BeginInvoke(new Action(delegate{if(!fin && latido.IsEnabled)Medir();}));
            return IntPtr.Zero;
        }
        void Iniciar(object sender,RoutedEventArgs args)
        {
            Loaded-=Iniciar;
            RegistrarAvisos();
            var lista=prefs.Pines;
            RefrescarSistema(true);
            foreach(string p in lista) {
                try { if(Aplicaciones.Valida(p)) Agregar(p,-1); }catch(Exception){}
            }
            if(relevo!=null)relevo.Iniciar();
            if(!Superpuesta && !Win.RegisterHotKey(hwnd,71,0x4003,0x7A)) avisado=true;
            Medir();
            if(relevo!=null)relevo.Cubrir();
            Actualizar(Aplicaciones.Abiertas(HayCarpetas));
            latido.Interval=TimeSpan.FromMilliseconds(90);
            latido.Tick+=Pulso;
            animacion.Interval=TimeSpan.FromMilliseconds(16);
            animacion.Tick+=delegate{Paso(reloj.Elapsed.TotalSeconds);};
            latido.Start();
            tolerar=reloj.Elapsed.TotalSeconds+5;
            Pulso(null,null);
        }
        void Medir()
        {
            CerrarClima();
            escala=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
            alto=(int)Math.Round(48*escala);
            ancho=Win.Ancho; Width=ancho/escala;Height=48;
            if(relevo!=null)relevo.Aplicar(prefs.Ocultar,alto);
            baseY=Superpuesta?Win.Alto-alto:prueba?Win.Area().B-alto-10:Win.Alto-alto;
            OcultarVistas();Mover(true);Ordenar();
        }
        void Mover(bool forzar)
        {
            int y=baseY+(int)Math.Round(alto*progreso);
            if(forzar || pos!=y) {
                pos=y;Win.SetWindowPos(hwnd,new IntPtr(-1),0,y,ancho,alto,0x0010);
            }
        }
        internal static double Curva(double t)
        {
            t=Math.Max(0,Math.Min(1,t));
            return t*t*t*(10+t*(-15+6*t));
        }
        void Paso(double s)
        {
            double f=Curva((s-t0)/.32);
            progreso=desde+(hasta-desde)*f;
            Mover(false);
            if(f>=1) {
                animacion.Stop();
                if(oculto) {clima.Animar=false; clima.ActualizarAnimacion();musica.Visibility=Visibility.Hidden;}
            }
        }
        void Deslizar(bool esconder,double s)
        {
            if(oculto==esconder)return;
            if(esconder)OcultarVistas();
            oculto=esconder; desde=progreso;hasta=oculto?1:0;t0=s;
            if(!oculto) {clima.Animar=true;clima.ActualizarAnimacion();musica.Visibility=Visibility.Visible;Mover(true);}
            animacion.Start();
        }
        void Pulso(object sender,EventArgs e)
        {
            if(fin)return;
            if(cerrar.WaitOne(0)){ Close();return; }
            double s=reloj.Elapsed.TotalSeconds;
            if(relevo!=null && !relevo.ConCustodia){Close();return;}
            if(relevo!=null){
                if(relevo.Cubrir())Medir();
                if(relevo.Rechazado){
                    Close();
                    MessageBox.Show("Windows no permitió ocultar su barra. Bruma se cerró para evitar que aparezcan las dos juntas.","Barra Bruma");
                    return;
                }
                if(s>=proximaArea){proximaArea=s+2;relevo.RevisarArea(prefs.Ocultar,alto);}
            }
            RevisarBandeja(s);
            if(ViendoClima){panelClima.Animar(s);tolerar=s+.9;}
            if(Win.IsIconic(hwnd)){ Win.ShowWindowAsync(hwnd,4);Mover(true); }
            if(!oculto && prefs.Segundos){
                DateTime ahora=DateTime.Now;
                if(ultimoSegundo!=ahora.Ticks/TimeSpan.TicksPerSecond)MostrarHora(ahora);
            }
            if(!oculto && s>=siguienteAudio){siguienteAudio=s+2;volumenBarra.Leer();}
            if(s>=proximo) {
                proximo=s+.75;
                if(!prefs.Segundos)MostrarHora(DateTime.Now);
                if(!oculto)RefrescarSistema(false);
                Examinar();
            }
            if(Centro==null && s>=proximaPista && !oculto) {
                proximaPista=s+1; ActualizarMusica();
            }
            if(rotar && !ViendoClima && s>=proximoClima){proximoClima=s+3;indice=(indice+1)%Modos.Length;clima.Simular(Modos[indice]);}
            Punto p;
            if(!Win.GetCursorPos(out p))return;
            bool dentro=p.X>=0 && p.X<ancho && p.Y<Win.Alto && p.Y>=baseY-(oculto?0:4*escala);
            bool borde=dentro && p.Y>=Win.Alto-Math.Max(2,Math.Round(escala*2));
            bool pantalla=Win.PantallaCompleta(Win.GetForegroundWindow(),hwnd);
            if(pantalla && !prueba)CerrarClima();
            if(Superpuesta || Widgets.Abierto || ViendoIconos || ViendoClima || (pantalla && !prueba))OcultarVistas();else SeguirPuntero(p,s);
            if(ViendoIconos||vistas!=null||(centro.IsKeyboardFocusWithin && InputManager.Current.MostRecentInputDevice is KeyboardDevice)||enMenu||soltando||IsMouseCaptured||(!oculto && dentro)||borde) tolerar=s+.76;
            bool esconder=pantalla || (prefs.Ocultar && s>=tolerar);
            if(Widgets.Abierto || enMenu || soltando || Superpuesta || prueba || ViendoIconos || ViendoClima)esconder=false;
            Deslizar(esconder,s);
        }
        async void Examinar()
        {
            if(escaneando || enMenu || soltando)return;
            escaneando=true;
            try {
                bool carpetas=HayCarpetas;
                var tareas=await Task.Run(()=>Aplicaciones.Abiertas(carpetas));
                if(!fin && !enMenu && !soltando) Actualizar(tareas);
            }catch(Exception){}finally{escaneando=false;}
        }
        async void ActualizarMusica()
        {
            bool hay=musica.Actual!=null;
            await musica.Revisar();
            if(!fin && hay!=(musica.Actual!=null))Ordenar();
        }
        void Mostrar(ContextMenu m)
        {
            CerrarClima();
            OcultarVistas();enMenu=true;
            m.PlacementTarget=this;
            m.Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint;
            m.Closed+=delegate{enMenu=false;tolerar=reloj.Elapsed.TotalSeconds+1;};
            m.IsOpen=true;
        }
        void MenuClima()
        {
            var m=UI.Menu();
            UI.Item(m,"Clima real · Actualizar",delegate{rotar=false;clima.Simular("real");});
            UI.Separar(m);
            foreach(string nombre in Modos) {
                string estado=nombre;
                UI.Item(m,(clima.Modo==estado?"✓  ":"")+CultureInfo.CurrentCulture.TextInfo.ToTitleCase(estado),delegate{rotar=false;clima.Simular(estado);});
            }
            UI.Separar(m);
            UI.Item(m,"Probar todos los climas",delegate{rotar=true;indice=0;clima.Simular("sol"); proximoClima=reloj.Elapsed.TotalSeconds+3;});
            UI.Item(m,"Datos de Open-Meteo ↗",delegate{try{Process.Start("https://open-meteo.com/");}catch(Exception){}});
            Mostrar(m);
        }
        void MenuPrincipal()
        {
            var m=UI.Menu();
            if(Centro!=null){UI.Item(m,"Abrir Bruma…",Centro);UI.Separar(m);}
            if(estilo!=null && estilo.Notas && CambiarNotas!=null)
                UI.Item(m,VerNotas!=null && VerNotas()?"Ocultar Notas":"Mostrar Notas",CambiarNotas);
            UI.Item(m,"Anclar aplicación…",Elegir);
            UI.Item(m,"Aplicaciones instaladas",delegate{
                try { Process.Start(Aplicaciones.Explorer,"shell:AppsFolder"); }catch(Exception){}
            });
            UI.Item(m,"Mostrar escritorio    Win + D",MostrarEscritorio);
            UI.Separar(m);
            UI.Item(m,"Buscar    Win + S",delegate{acciones.Atajo('S');});
            UI.Item(m,"Vista de tareas    Win + Tab",delegate{acciones.Atajo(9);});
            UI.Item(m,"Widgets    Win + W",delegate{acciones.Atajo('W');});
            UI.Item(m,"Administrador de tareas",Tareas);
            UI.Item(m,"Personalizar Bruma…",delegate{MenuDiferido(MenuPersonalizar);});
            if(!prueba) {
                UI.Item(m,(InicioSesion.Activo?"✓  ":"")+"Iniciar con Windows",InicioSesion.Alternar);
                UI.Item(m,(prefs.Ocultar?"✓  ":"")+"Ocultar automáticamente",delegate {
                    prefs.Ocultar=!prefs.Ocultar;tolerar=reloj.Elapsed.TotalSeconds+1.25;Medir();Guardar();
                });
            }
            UI.Separar(m);
            UI.Item(m,prueba?"Cerrar vista previa":"Restaurar Windows y salir"+(avisado?"":"   Ctrl+Alt+F11"),Close);
            Mostrar(m);
        }
        void Elegir()
        {
            var dlg=new Microsoft.Win32.OpenFileDialog{Title="Anclar a Bruma",Multiselect=true,DereferenceLinks=false,
                Filter="Aplicaciones y accesos|*.exe;*.lnk;*.url;*.appref-ms"};
            soltando=true;
            try { if(dlg.ShowDialog(this)==true) { foreach(var p in dlg.FileNames) Agregar(p,-1); Guardar(); } }
            finally {soltando=false;}
        }
    }
}
