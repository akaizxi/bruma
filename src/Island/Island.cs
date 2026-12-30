// SPDX-License-Identifier: GPL-3.0-only
// Modified for Bruma on 2026-12-30. WPF interaction and layout adaptation. See lib/NOTICE.txt.
using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Automation;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Net.NetworkInformation;
using Forms=System.Windows.Forms;

namespace Bruma
{
    internal sealed class Capsula : FrameworkElement
    {
        internal readonly DatosIsla A;
        readonly Multimedia medios;
        readonly DispatcherTimer paso=new DispatcherTimer();
        readonly Stopwatch reloj=Stopwatch.StartNew();
        readonly Mezclador.Picos medidor=new Mezclador.Picos();
        readonly Func<Tiempo> deBarra;
        CancellationTokenSource consulta;
        int fallosTiempo;
        double ultimo,ancho,velAncho,alto,velAlto,radio=18,velRadio,anim=1,finAviso,espera,cierre,sonido,lecturaNivel,revision,clima,ultimaRueda=-1,brillo;
        double y,velY;
        int rueda,pulsado,solicitudAudio;
        bool leyendo,arrastrando,bloqueo,consultando,redOcupada,brilloOcupado,seleccion;
        Point origen;
        internal bool Abierta{get{return A.Abierta;}}
        internal double AnchoActual{get{return ancho;}}
        internal double AltoActual{get{return alto;}}
        internal Action Configurar,VerBandeja,Guardar;
        internal bool SoloVista;
        internal Capsula(Perfil perfil,bool demo,Multimedia fuente=null,Func<Tiempo> proveedor=null){
            A=new DatosIsla(perfil,demo);medios=fuente;deBarra=proveedor;
            Width=552;Height=321;VerticalAlignment=VerticalAlignment.Top;
            HorizontalAlignment=HorizontalAlignment.Center;Focusable=true;Cursor=Cursors.Hand;
            AutomationProperties.SetName(this,"Isla dinámica · Clic para abrir y rueda para cambiar de vista");
            alto=A.Alto;ancho=A.Ancho;
            paso.Tick+=Pulso;
            Loaded+=delegate{Activar();};
            Unloaded+=delegate{Detener();};
            MouseEnter+=delegate{
                cierre=0;
                if((A.Config.Pasar || A.Config.Hay(2)) && !bloqueo && !Abierta && !(A.Burbuja && Mouse.GetPosition(this).X>Width/2+ancho/2)){espera=Seg+.12;Rapido();}
            };
            MouseLeave+=delegate{
                A.Sobre=0;ToolTip=null;espera=0;bloqueo=false;
                if(!IsMouseCaptured && A.Foco.Entrada==null){cierre=Seg+.22;Rapido();}
                InvalidateVisual();
            };
            MouseMove+=delegate(object o,MouseEventArgs e){
                var pos=e.GetPosition(this);
                if(IsMouseCaptured && (pos-origen).Length>6)arrastrando=true;
                if(IsMouseCaptured && Abierta && pulsado==26)Accion(26,pos.X-Width/2+A.Ancho/2);
                int k=Zona(pos);
                if(k!=A.Sobre){A.Sobre=k;ToolTip=Ayuda(k);System.Windows.Controls.ToolTipService.SetInitialShowDelay(this,k>=70?180:480);InvalidateVisual();}
            };
            MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
                Focus();origen=e.GetPosition(this);pulsado=Zona(origen);arrastrando=false;
                CaptureMouse();e.Handled=true;
            };
            MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){
                if(!IsMouseCaptured)return;
                var q=e.GetPosition(this);ReleaseMouseCapture();e.Handled=true;
                int id=pulsado;
                double x=q.X-Width/2+A.Ancho/2;
                if((id==4||id==25||id==26) && Abierta)Accion(id,x);
                else if(arrastrando && Math.Abs(q.X-origen.X)>38)Cambiar(A.Modo+(q.X<origen.X?1:-1));
                else if(!arrastrando && id==Zona(q))Accion(id,x);
                if(!IsMouseOver && A.Foco.Entrada==null)cierre=Seg+.24;
            };
            MouseWheel+=delegate(object o,MouseWheelEventArgs e){
                e.Handled=true;
                int z=Abierta?Zona(e.GetPosition(this)):0;
                if((z==26||z==28)&&A.Brillo>=0){Brillo(Math.Max(0,Math.Min(100,A.Brillo+(e.Delta>0?5:-5))));return;}
                if(A.Foco.Entrada!=null || Seg-ultimaRueda<.25)return;
                rueda+=e.Delta;
                if(Math.Abs(rueda)>=5){
                    if(A.Abierta && A.Modo==3 && e.GetPosition(this).Y>38){
                        if(e.GetPosition(this).X<Width/2+30)Accion(rueda>0?31:32,0);
                    }else Cambiar(Abierta?A.Modo+(rueda<0?1:-1):A.Modo);
                    rueda=0;ultimaRueda=Seg;
                }
            };
            KeyDown+=Tecla;
            TextInput+=delegate(object o,TextCompositionEventArgs e){
                if(A.Foco.Entrada==null)return;
                foreach(char c in e.Text)if(c>='0' && c<='9'||c==':'){
                    if(seleccion){A.Foco.Entrada="";seleccion=false;}
                    if(A.Foco.Entrada.Length<6)A.Foco.Entrada+=c;
                }
                InvalidateVisual();e.Handled=true;
            };
            LostKeyboardFocus+=delegate{if(A.Foco.Entrada!=null){A.Foco.Entrada=null;InvalidateVisual();if(!IsMouseOver)cierre=Seg+.25;}};
        }
        void Tecla(object o,KeyEventArgs e){
            var f=A.Foco;
            if(f.Entrada!=null){
                if(e.Key==Key.Escape)f.Entrada=null;
                else if(e.Key==Key.Enter)Aceptar();
                else if(e.Key==Key.Back || e.Key==Key.Delete){
                    if(seleccion || e.Key==Key.Delete)f.Entrada="";else if(f.Entrada.Length>0)f.Entrada=f.Entrada.Substring(0,f.Entrada.Length-1);
                    seleccion=false;
                }else return;
                InvalidateVisual();if(!IsMouseOver && f.Entrada==null)cierre=Seg+.35;
            }else if(e.Key==Key.Escape && A.EnRed)Cambiar(1);
            else if(e.Key==Key.Escape)Abrir(false);
            else if(e.Key==Key.Left || e.Key==Key.Right)Cambiar(A.Modo+(e.Key==Key.Left?-1:1));
            else if(e.Key==Key.Enter)Abrir(!Abierta);
            else if(e.Key==Key.Space)Accion(A.Modo==3?33:2,0);
            else return;
            e.Handled=true;
        }
        void Aceptar(){
            if(!A.Foco.Aceptar()){Avisar("00:01 a 180:00");return;}
            A.Config.SegundosFoco=A.Foco.Total;
            if(Guardar!=null)Guardar();
        }
        double Seg{get{return reloj.Elapsed.TotalSeconds;}}
        void Rapido(){paso.Interval=TimeSpan.FromMilliseconds(15);}
        internal void Activar(){
            ultimo=Seg;revision=0;sonido=0;lecturaNivel=0;Rapido();paso.Start();InvalidateVisual();
        }
        internal void Detener(){
            paso.Stop();medidor.Dispose();solicitudAudio++;leyendo=false;
            if(consulta!=null){consulta.Cancel();consulta=null;clima=0;}
        }
        internal void Abrir(bool valor){
            A.Abierta=valor;A.Estado=false;espera=cierre=0;
            if(!valor){A.EnRed=false;A.Foco.Entrada=null;bloqueo=IsMouseOver;A.VerVolumen=false;}
            anim=0;Rapido();InvalidateVisual();
        }
        internal void Cambiar(int modo){
            A.EnRed=false;A.Modo=((modo%4)+4)%4;A.Sobre=0;A.Foco.Entrada=null;ToolTip=null;A.Aviso=null;A.VerVolumen=false;
            revision=0;lecturaNivel=0;Abrir(true);
            AutomationProperties.SetName(this,"Isla · "+Perfil.Modos[A.Modo]);
        }
        internal void Recibir(Pista pista){
            bool cambio=pista!=null && (A.Pista==null || pista.Clave!=A.Pista.Clave || pista.Huella!=A.Pista.Huella);
            if(cambio){A.Previa=A.Pista;A.Giro=A.Pista==null?.5:0;}
            if(pista==null || pista.Suena)A.Pausa=null;
            else if(cambio || !A.Pausa.HasValue)A.Pausa=DateTime.UtcNow;
            A.Pista=pista;
            if(paso.IsEnabled){Rapido();InvalidateVisual();}
        }
        void Avisar(string texto){A.Aviso=texto;finAviso=Seg+1.9;InvalidateVisual();}
        internal bool Contiene(Point q){
            var r=new Rect((Width-ancho)/2,y,ancho,alto);
            if(A.Burbuja && new Rect(r.Right,3,38,30).Contains(q))return true;
            return new RectangleGeometry(r,radio,radio).FillContains(q);
        }
        protected override HitTestResult HitTestCore(PointHitTestParameters p){
            return Contiene(p.HitPoint)?new PointHitTestResult(this,p.HitPoint):null;
        }
        internal object Ayuda(int id){
            if(id>=70&&id<73)return Widgets.Etiqueta(id-70);
            switch(id){
                case 1:return "Anterior";case 2:return "Reproducir o pausar";case 3:return "Siguiente";
                case 4:return "Cambiar posición de reproducción";case 5:return "Cambiar tamaño del reproductor";
                case 6:return "Abrir el reproductor";case 7:return "Mostrar volumen";case 8:return "Volver al reloj";
                case 10:return "Panel anterior";case 11:return "Panel siguiente";case 12:return "Calendario y temporizador";
                case 20:return "Silenciar o activar sonido";case 25:return "Volumen";case 26:case 28:return "Brillo";
                case 21:return A.Red.Wifi?"Wi-Fi · "+A.Red.Nombre:"Wi-Fi";
                case 22:return "Configurar la barra";case 23:return "Bluetooth";case 24:return "Configurar la isla";
                case 30:return "Escribí minutos y segundos y pulsá Intro";case 31:return "Mes anterior";case 32:return "Mes siguiente";
                case 33:return "Iniciar, pausar o aceptar";case 34:return "Reiniciar";case 35:return "Hoy";
                case 40:return "Notificaciones";case 41:return "Energía";case 42:return "Bandeja del sistema";
                case 43:return "Centro de notificaciones";case 44:return "Abrir Bruma";case 45:return "Actualizar estado";
                case 46:return A.Red.Nombre;
                case 47:return "Volver a controles";
                case 48:return "Configuración de Wi-Fi";
                default:return null;
            }
        }
        internal int Zona(Point pt){
            double x=pt.X-Width/2+A.Ancho/2,y=pt.Y;
            if(A.Adjuntos&&y>=(A.Abierta?155:37)&&y<=(A.Abierta?186:68)&&x>=15&&x<A.Ancho-15){
                var anexos=A.Config.Anclados(2);return 70+anexos[Math.Min(anexos.Length-1,(int)((x-15)*anexos.Length/(A.Ancho-30)))];
            }
            if(A.Burbuja && pt.X>Width/2+ancho/2)return 6;
            if(!Abierta){
                if(A.Musica && (x>A.Ancho-46 || x<47))return 6;
                if(A.Estado && x>A.Ancho-120)return 46;
                return 0;
            }
            if(A.EnRed){
                if(y<51)return x<56?47:x>315?45:-1;
                if(y>232)return 48;
                if(y<120)return 46;
                return -1;
            }
            if(A.Modo!=0 && y<37){
                if(x<114 && x>68 && A.Pista!=null)return 6;
                double dx=x-A.Ancho/2;
                if(Math.Abs(dx)<34)return 12;
                if(Math.Abs(dx)<70)return dx<0?10:11;
                if(dx>70)return 46;
                return 0;
            }
            if(A.Modo==0){
                if(A.Compacto){
                    if(x<60 && y<51)return 5;
                    bool dur=A.Pista!=null && A.Pista.Duracion>0;
                    if(A.VerVolumen && y>A.Alto-40)return x<45?20:25;
                    if(dur && y>=50 && y<79)return 4;
                    if(y>(dur?79:56))return x<58?8:x<125?1:x<175?2:x<236?3:7;
                }else{
                    if(x<=114)return 5;
                    if(y>82)return 4;
                    if(y>49 && x>153 && x<304)return x<203?1:x<253?2:3;
                }
            }else if(A.Modo==1){
                if(y<122)return y<81?(x<187?21:22):(x<187?23:24);
                if(y<162)return 40+Math.Max(0,Math.Min(5,(int)((x-14)/58)));
                if(y<194)return x<49?20:25;
                return x<49?28:26;
            }else if(A.Modo==2){
                if(y>108)return 46;
            }else if(A.Modo==3){
                if(y<79 && x>175 && x<270)return x<207?31:x<234?35:32;
                if(x>=280){
                    double dy=y-(A.Alto/2+18);
                    if(dy<0)return 30;
                    if(dy<47)return x<413?33:34;
                    if(dy<87)return 36+Math.Max(0,Math.Min(3,(int)((x-290)/41)));
                }
            }
            return 0;
        }
        internal async void Accion(int id,double x){
            try{
                var f=A.Foco;
                if(id>=70&&id<73){Widgets.Desplegar(id-70,this,true);return;}
                if(id==0){Abrir(!Abierta);return;}
                if(id==5){A.Compacto=!A.Compacto;A.VerVolumen=false;anim=0;}
                if(id==6){Cambiar(0);return;}
                if(id==7){A.VerVolumen=!A.VerVolumen;lecturaNivel=0;}
                if(id==8){Abrir(false);return;}
                if(id==10 || id==11){Cambiar(A.Modo+(id==10?-1:1));return;}
                if(id==12){if(A.Modo==3)Abrir(false);else Cambiar(3);return;}
                if(id==47){Cambiar(1);return;}
                if(id==21 || id==46){
                    Cambiar(1);A.EnRed=true;revision=0;return;
                }
                if(id>=1 && id<=4){
                    double k=Math.Max(0,Math.Min(1,A.Compacto?(x-52)/195:(x-130)/196));
                    if(A.Demo){
                        if(id==2){A.Pista.Suena=!A.Pista.Suena;A.Pausa=A.Pista.Suena?(DateTime?)null:DateTime.UtcNow;}
                        if(id==4)A.ProgresoDemo=k;
                        if(id==1 || id==3){A.Pista.Titulo=A.Pista.Titulo=="Dusk"?"Luz de tarde":"Dusk";A.ProgresoDemo=0;}
                    }else if(SoloVista)Avisar("Vista previa");
                    else{
                        if(consultando)return;
                        consultando=true;
                        try{if(!await medios.Controlar(id,A.Pista,k))Avisar("Sin control");}
                        finally{consultando=false;}
                    }
                }
                if(id==20 || id==25){
                    int v=id==20?-1:Math.Max(0,Math.Min(100,(int)Math.Round(A.Modo==0?(x-50)*100/190:(x-53)*100/255)));
                    if(A.Demo || SoloVista){if(id==20)A.Silencio=!A.Silencio;else A.Volumen=v;}
                    else Volumen(id==20,v);
                }
                if(id==26){
                    int v=Math.Max(0,Math.Min(100,(int)Math.Round((x-53)*100/255)));
                    if(A.Demo)A.Brillo=v;else Brillo(v);
                }else if(id==48 || id>=22 && id<=24 || id>=40 && id<=45){
                    if(id==45){revision=lecturaNivel=brillo=clima=0;Avisar("Actualizado");}
                    else if(A.Demo || SoloVista)Avisar("Vista previa");
                    else if(id==22 || id==24 || id==44){if(Configurar!=null)Configurar();Abrir(false);}
                    else if(id==42){if(VerBandeja!=null)VerBandeja();Abrir(false);}
                    else if(id==43){Win.Tecla(0x4E);Abrir(false);}
                    else{
                        string ruta=id==48?"ms-settings:network-status":id==23?"ms-settings:bluetooth":id==40?"ms-settings:notifications":id==41?"ms-settings:powersleep":"ms-settings:display";
                        Process.Start(new ProcessStartInfo(ruta){UseShellExecute=true});Abrir(false);
                    }
                }
                if(id==30){if(f.EnMarcha)f.Alternar();f.Entrada=Cuenta.Formato(f.Restante);seleccion=true;Focus();}
                if(id==31 || id==32)A.Mes=Math.Max(-120,Math.Min(120,A.Mes+(id==31?-1:1)));
                if(id==35)A.Mes=0;
                if(id==33){if(f.Entrada!=null)Aceptar();else f.Alternar();}
                if(id==34)f.Reiniciar();
                if(id>=36 && id<=39){f.Configurar(Cuenta.Preset[id-36]*60);f.Alternar();}
                Rapido();InvalidateVisual();
            }catch(Exception){Avisar("No disponible");}
        }
        int brilloPendiente=-1;
        async void Brillo(int n=-1){
            if(n>=0){A.Brillo=n;InvalidateVisual();}
            if(brilloOcupado){if(n>=0)brilloPendiente=n;return;}
            brilloOcupado=true;brillo=Seg+8;
            try{
                do{
                    bool pedido=n>=0;brilloPendiente=-1;
                    int leido=await Task.Run(()=>BrilloBarra.Consultar(0,n));
                    n=brilloPendiente;
                    if(n<0){A.Brillo=leido;if(pedido&&leido<0)Avisar("El monitor no respondió");}
                }while(n>=0);
                InvalidateVisual();
            }finally{brilloOcupado=false;}
        }
        async void Volumen(bool alternar=false,int nivel=-1){
            if(leyendo && !alternar && nivel<0)return;
            int turno=++solicitudAudio;leyendo=true;lecturaNivel=Seg+.6;
            try{
                var r=await Task.Run(()=>Mezclador.Consultar(0,alternar,nivel));
                if(turno==solicitudAudio && r!=null){A.Volumen=r.Volumen;A.Silencio=r.Silencio;InvalidateVisual();}
            }catch(Exception){Avisar("Sin audio");}
            finally{if(turno==solicitudAudio)leyendo=false;}
        }
        async void LeerClima(){
            if(!A.Config.ClimaIsla || A.Demo || consulta!=null)return;
            if(deBarra!=null){A.Tiempo=deBarra();clima=Seg+1;return;}
            var c=consulta=new CancellationTokenSource();
            try{
                var t=await Meteo.Consultar(c.Token,false);
                if(consulta==c){fallosTiempo=0;A.Tiempo=t;InvalidateVisual();}
            }catch(Exception){if(consulta==c)fallosTiempo=Math.Min(3,fallosTiempo+1);}
            finally{if(consulta==c){consulta=null;clima=Seg+Meteo.Espera(fallosTiempo).TotalSeconds;}c.Dispose();}
        }
        async void ActualizarEstado(){
            if(redOcupada)return;redOcupada=true;
            try{
                A.Red=await Task.Run(()=>Conexion.Actual());
                var energia=Forms.SystemInformation.PowerStatus;
                if((energia.BatteryChargeStatus & Forms.BatteryChargeStatus.NoSystemBattery)!=0 || energia.BatteryLifePercent>1)A.Energia="Corriente";
                else A.Energia=((int)Math.Round(energia.BatteryLifePercent*100))+" %";
            }catch(Exception){A.Energia="Equipo";}finally{redOcupada=false;InvalidateVisual();}
        }
        // Mismas constantes de los muelles de App.tsx, con pasos pequeños a intervalos variables.
        static void Resorte(ref double valor,ref double vel,double meta,double delta,double k,double friccion){
            while(delta>0){
                double dt=Math.Min(delta,.003);delta-=dt;
                vel+=((meta-valor)*k-friccion*vel)*dt;valor+=vel*dt;
            }
            if(Math.Abs(valor-meta)<.01 && Math.Abs(vel)<.06){valor=meta;vel=0;}
        }
        internal void Avanzar(double dt){
            Resorte(ref ancho,ref velAncho,A.Ancho,dt,400,31);
            Resorte(ref alto,ref velAlto,A.Alto,dt,450,29);
            if(alto<36){alto=36;velAlto=0;}
            Resorte(ref radio,ref velRadio,Abierta && A.Modo==3?28:18,dt,1000,40);
            Resorte(ref y,ref velY,0,dt,550/.8,45/.8);
            anim=Math.Min(1,anim+dt*5.4);A.Giro=Math.Min(1,A.Giro+dt/.6);
            if(A.Giro==1)A.Previa=null;
        }
        void Pulso(object sender,EventArgs e){
            double t=Seg,dt=Math.Min(.08,t-ultimo);ultimo=t;
            if(espera>0 && t>=espera){espera=0;if(IsMouseOver && !A.Abierta){A.Estado=true;revision=0;}}
            if(!Widgets.Abierto && cierre>0 && t>=cierre && A.Foco.Entrada==null){cierre=0;if(!IsMouseOver)Abrir(false);}
            if(A.Aviso!=null && t>=finAviso)A.Aviso=null;
            if(A.Foco.Tick())Avisar("Tiempo cumplido");
            if(!A.Demo){
                A.Ahora=DateTime.Now;
                if(Abierta && (A.Modo==1 || A.VerVolumen) && t>=lecturaNivel)Volumen();
                if(Abierta && A.Modo==1 && t>=brillo)Brillo();
                if((Abierta || A.Estado) && t>=revision){revision=t+4;ActualizarEstado();}
                if(A.Config.ClimaIsla && t>=clima && (Abierta || A.Estado))LeerClima();
            }else if(A.Pista.Suena)A.ProgresoDemo=(A.ProgresoDemo+dt/A.Pista.Duracion)%1;
            bool suena=(!Abierta||A.Modo==0) && A.Pista!=null && A.Pista.Suena && A.Config.Reaccion;
            if(suena && t>=sonido){
                sonido=t+.052;
                for(int i=4;i>0;i--)A.Niveles[i]=A.Niveles[i-1];
                A.Niveles[0]=A.Demo?.53+.38*Math.Sin(11*t):medidor.Leer();
            }
            A.Segundos=t;Avanzar(dt);InvalidateVisual();
            bool transicion=ancho!=A.Ancho || alto!=A.Alto || anim<1 || A.Giro<1 || espera>0 || cierre>0;
            paso.Interval=TimeSpan.FromMilliseconds(transicion?15:suena?42:Abierta?160:390);
        }
        protected override void OnRender(DrawingContext dc){
            dc.PushTransform(new TranslateTransform(Width/2,0));
            new LienzoIsla(dc,A).Dibujar(ancho,alto,radio,anim,y);dc.Pop();
        }
    }

    internal sealed class Isla : Window {
        readonly Motor motor;
        readonly DispatcherTimer revisar=new DispatcherTimer();
        internal Capsula Vista;
        IntPtr h;
        bool atajo,oculta;
        internal Isla(Motor m){
            motor=m;
            WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
            WindowStartupLocation=WindowStartupLocation.Manual;Title="Bruma · Isla dinámica";
            ShowInTaskbar=false;ShowActivated=false;Topmost=true;ResizeMode=ResizeMode.NoResize;
            SourceInitialized+=delegate{h=new WindowInteropHelper(this).Handle;HwndSource.FromHwnd(h).AddHook(Mensaje);};
            revisar.Interval=TimeSpan.FromMilliseconds(450);
            revisar.Tick+=delegate{Revisar();};
            Loaded+=delegate{Revisar();revisar.Start();};
            Closed+=delegate{Atajo(false);revisar.Stop();if(Vista!=null)Vista.Detener();};
            MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){
                e.Handled=true;
                var menu=UI.Menu();
                UI.Item(menu,"Abrir Bruma…",motor.Mostrar);
                UI.Separar(menu);
                for(int i=0;i<4;i++){
                    int k=i;UI.Item(menu,Perfil.Modos[k],delegate{Vista.Cambiar(k);});
                }
                UI.Separar(menu);
                UI.Item(menu,"Restaurar Windows y salir",motor.Salir);
                menu.PlacementTarget=Vista;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint;menu.IsOpen=true;
            };
        }
        internal void Preparar(Perfil p,Multimedia medios,Func<Tiempo> clima){
            if(Vista!=null)Vista.Detener();
            Vista=new Capsula(p,motor.Prueba,medios,clima);
            Vista.Configurar=motor.Mostrar;Vista.VerBandeja=motor.AbrirBandeja;Vista.Guardar=motor.GuardarActivo;
            Vista.SoloVista=motor.EnVista;
            Content=Vista;Posicionar();oculta=false;Opacity=1;IsHitTestVisible=true;
            if(IsVisible)Revisar();
        }
        void Posicionar(){
            var p=Vista.A.Config;
            double k=p.EscalaIsla/100.0;
            k=Math.Min(k,Math.Min(SystemParameters.PrimaryScreenWidth/558.0,SystemParameters.PrimaryScreenHeight/330.0));
            Vista.LayoutTransform=new ScaleTransform(k,k);
            Width=552*k;Height=321*k;
            double centro=(SystemParameters.PrimaryScreenWidth-Width)/2;
            double margen=Math.Min(centro,14);
            Left=p.AnclaIsla==1?margen:p.AnclaIsla==2?centro*2-margen:centro;
            Top=5;
        }
        internal void Atajo(bool registrar){
            if(h==IntPtr.Zero)return;
            if(atajo && !registrar){Win.UnregisterHotKey(h,72);atajo=false;}
            if(!atajo && registrar)atajo=Win.RegisterHotKey(h,72,0x4003,0x7A);
        }
        void Revisar(){
            bool ocultar=Vista.A.Config.FueraDeJuegos && Win.PantallaCompleta(Win.GetForegroundWindow(),h);
            if(ocultar==oculta)return;
            oculta=ocultar;Opacity=oculta?0:1;IsHitTestVisible=!oculta;
            if(oculta){Vista.Abrir(false);Vista.Detener();}else Vista.Activar();
        }
        IntPtr Mensaje(IntPtr ventana,int msg,IntPtr w,IntPtr l,ref bool hecho){
            if(msg==0x312 && w.ToInt32()==72){hecho=true;Dispatcher.BeginInvoke(new Action(motor.Salir));}
            if(msg==0x7E || msg==0x2E0)Dispatcher.BeginInvoke(new Action(delegate{if(IsVisible)Posicionar();}));
            if(msg==0x84 && Vista!=null && Vista.IsLoaded && !Vista.IsMouseCaptured){
                var xy=l.ToInt64();
                var punto=Vista.PointFromScreen(new Point((short)xy,(short)(xy>>16)));
                if(oculta || !Vista.Contiene(punto)){hecho=true;return new IntPtr(-1);}
            }
            return IntPtr.Zero;
        }
    }
}
