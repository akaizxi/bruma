// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
namespace Bruma{
    internal sealed class AvisosAccesorios{
        readonly Dictionary<string,int> nivel=new Dictionary<string,int>();
        internal string[] Consultar(IEnumerable<BateriaAccesorio> equipos){
            var mensajes=new List<string>();
            foreach(var a in equipos){
                if(!a.Porcentaje.HasValue||a.Id==null)continue;
                int valor=a.Porcentaje.Value,n=valor<=10?2:valor<=20?1:0,anterior;
                nivel.TryGetValue(a.Id,out anterior);
                if(valor>25){nivel.Remove(a.Id);continue;}
                if(n>anterior){nivel[a.Id]=n;mensajes.Add(a.Nombre+" · "+valor+" %"+(n==2?" · Carga crítica":""));}
            }
            return mensajes.ToArray();
        }
    }
    internal static class Widgets{
        internal const int Escritorio=0,Barra=1,Isla=2;
        internal static readonly string[] Nombres={"Rendimiento","Periféricos","Red y Wi-Fi"};
        internal static readonly string[] Sitios={"Escritorio","Barra de inicio","Isla dinámica"};
        static readonly Window[] ventanas=new Window[3];
        static readonly Tarjeta[] vistas=new Tarjeta[3];
        static readonly AvisosAccesorios avisos=new AvisosAccesorios();
        static readonly DispatcherTimer pulso=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        static Motor motor;static Perfil perfil;
        static PruebaRed prueba;
        static Trafico trafico;
        static MuestreadorRendimiento sensor;
        static MuestraRendimiento lectura;
        static List<BateriaAccesorio> equipos;
        static bool errorBT,leyendo,red,bt;
        static int generacion;
        static DateTime revisarBT,confirmacion,cierre;static int ultimo=-1;
        static Popup popup;static Tarjeta flotante;
        internal static bool Abierto{get{return popup!=null&&popup.IsOpen;}}
        internal static bool HayEscritorio{get{return perfil!=null&&perfil.Hay(0);}}
        internal static bool En(int w,int lugar){return perfil!=null&&perfil.Modulos[w].Activo&&perfil.Modulos[w].Sitio==lugar;}
        static bool Activo(int w){return perfil!=null&&perfil.Modulos[w].Activo;}
        internal static void Ahorro(bool v){pulso.Interval=TimeSpan.FromSeconds(v?3:1);}
        static Widgets(){pulso.Tick+=delegate{Actualizar();};}
        internal static Brush Tinta(int w){
            if(w==1&&equipos!=null){
                var menor=equipos.Select(x=>x.Porcentaje).Min();
                if(menor.HasValue)return new SolidColorBrush(Tarjeta.Tono(menor.Value));
            }
            return D.B(Tarjeta.Acentos[w]);
        }
        internal static string Texto(int i){
            if(i==0)return lectura!=null&&lectura.Cpu.HasValue?"CPU "+lectura.Cpu+" %":"CPU —";
            if(i==1){
                int? v=equipos==null?null:equipos.Select(x=>x.Porcentaje).Min();
                return v.HasValue?"BT "+v+" %":"BT —";
            }
            if(trafico==null||!trafico.Rx.HasValue)return "Red —";
            double n=trafico.Rx.Value/1000000;
            return n>=1?"↓ "+n.ToString("0.#")+" MB/s":"↓ "+Math.Round(n*1000)+" KB/s";
        }
        internal static object Etiqueta(int w){
            if(w==2&&trafico!=null)return Tarjeta.Detalle(trafico.Uso);
            if(w==1&&equipos!=null&&equipos.Count>0)return string.Join("\n",equipos.Select(e=>e.Nombre+" · "+(e.Porcentaje.HasValue?e.Porcentaje+" %":"Sin dato")));
            return Nombres[w];
        }
        internal static void Ayuda(FrameworkElement boton,int w){
            boton.ToolTipOpening+=delegate{boton.ToolTip=Etiqueta(w);};
            ToolTipService.SetInitialShowDelay(boton,220);
        }
        static void ActualizarVista(int w){
            var v=vistas[w];if(v==null)return;
            if(w==0&&lectura!=null)v.Medir(lectura);
            if(w==1)v.Accesorios(equipos,errorBT);
            if(w==2&&trafico!=null)v.ConexionActual(trafico,prueba,DateTime.UtcNow<confirmacion);
        }
        static void Actualizar(){
            if(perfil==null)return;
            int turno=generacion;
            if(Activo(0)&&!leyendo)Rendimiento(turno);
            if(Activo(1)&&!bt&&DateTime.UtcNow>=revisarBT)Accesorios(turno);
            if(Activo(2)&&!red)Internet(turno);
        }
        static async void Rendimiento(int turno){
            leyendo=true;var s=sensor;
            try{
                var m=await Task.Run(()=>s.Leer());
                if(turno!=generacion)return;lectura=m;ActualizarVista(0);
            }catch(Exception){}finally{if(turno==generacion)leyendo=false;}
        }
        static async void Accesorios(int turno){
            bt=true;revisarBT=DateTime.UtcNow.AddSeconds(30);
            try{
                var lista=await Task.Run(()=>BateriasBluetooth.Leer());
                if(turno!=generacion)return;
                equipos=lista;errorBT=false;ActualizarVista(1);
                if(!motor.EnVista&&!motor.Prueba&&!perfil.SinAvisos){
                    string[] aviso=avisos.Consultar(equipos);if(aviso.Length>0)motor.AvisarBateria(string.Join("\n",aviso));
                }
            }catch(Exception){if(turno==generacion){errorBT=true;equipos=new List<BateriaAccesorio>();ActualizarVista(1);}}
            finally{if(turno==generacion)bt=false;}
        }
        static async void Internet(int turno){
            red=true;var actual=trafico;
            try{
                await actual.Actualizar();if(turno!=generacion)return;
                ActualizarVista(2);if(actual.NecesitaPerfil())Conciliar(actual,turno);
            }catch(Exception){}finally{if(turno==generacion)red=false;}
        }
        static async void Conciliar(Trafico actual,int turno){
            await actual.Conciliar();if(turno==generacion)ActualizarVista(2);
        }
        static async void Test(){
            if(prueba==null)return;
            if(!prueba.Activa&&DateTime.UtcNow>=confirmacion){confirmacion=DateTime.UtcNow.AddSeconds(8);ActualizarVista(2);return;}
            confirmacion=DateTime.MinValue;
            await prueba.Ejecutar();
        }
        internal static void Configurar(Motor m,Perfil p){
            Detener();motor=m;perfil=p;
            if(!p.Modulos.Any(x=>x.Activo))return;
            if(Activo(0))sensor=new MuestreadorRendimiento{Avanzado=p.SensoresExtra};
            if(Activo(2)){
                trafico=new Trafico{Guardar=!m.EnVista&&!m.Prueba};trafico.Inicializar();
                prueba=new PruebaRed{Cambio=()=>ActualizarVista(2),Contar=n=>{if(trafico!=null){trafico.Uso.Pruebas+=n;trafico.Grabar();}}};
            }
            for(int w=0;w<3;w++)if(En(w,Escritorio))EscritorioNuevo(w);
            pulso.Start();Actualizar();
        }
        static Tarjeta Crear(int w){
            var t=new Tarjeta(w);vistas[w]=t;t.Fondo(perfil.Modulos[w].Opacidad);t.Solicitar=Test;ActualizarVista(w);
            t.MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){
                e.Handled=true;
                if(motor==null||motor.EnVista)return;
                Cerrar();motor.MostrarFicha(w);
            };
            return t;
        }
        static void EscritorioNuevo(int w){
            var lugar=perfil.Modulos[w];var tarjeta=Crear(w);
            var v=new Window{Title="Bruma · "+Nombres[w],WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Topmost=lugar.Encima||motor.EnVista,
                ShowInTaskbar=false,ShowActivated=false,SizeToContent=SizeToContent.WidthAndHeight,Background=Brushes.Transparent,WindowStartupLocation=WindowStartupLocation.Manual};
            var zona=SystemParameters.WorkArea;
            var envoltura=new ScrollViewer{Content=tarjeta,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
                MaxHeight=Math.Max(160,zona.Height-38),MaxWidth=Tarjeta.Ancho+20,Margin=new Thickness(12)};

            v.Content=envoltura;
            int indice=Enumerable.Range(0,w).Count(i=>En(i,Escritorio));
            int porColumna=Math.Max(1,(int)((zona.Height-15)/261));
            int columna=indice/porColumna;
            if(perfil.Widget&&(perfil.Posicion==0||perfil.Posicion==2)&&zona.Width>1100)columna++;
            var x=Math.Max(zona.Left,zona.Right-384-columna*360);
            var y=zona.Top+7+(indice%porColumna)*261;
            if(perfil.Isla&&perfil.AnclaIsla==2&&y<zona.Top+40)y=zona.Top+43;
            if(lugar.Movido){x=lugar.X;y=lugar.Y;}
            v.Left=x;v.Top=y;
            v.SizeChanged+=delegate{
                if(v.Top>=zona.Top&&v.Top<zona.Bottom&&v.Left>=zona.Left-8&&v.Left<zona.Right&&v.Top+v.ActualHeight>zona.Bottom)
                    v.Top=Math.Max(zona.Top,zona.Bottom-v.ActualHeight);
            };
            if(!lugar.Fijo){
                tarjeta.Asa.Cursor=Cursors.SizeAll;tarjeta.Asa.ToolTip="Arrastrá para mover · Clic derecho para configurar";
                tarjeta.Asa.MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
                    if(e.LeftButton!=MouseButtonState.Pressed)return;
                    try{v.DragMove();}catch(InvalidOperationException){}
                    if(ventanas[w]!=v)return;
                    Limitar(v);lugar.Movido=true;lugar.X=v.Left;lugar.Y=v.Top;
                    if(motor.EnVista)motor.ActualizarPosicion(w,lugar);
                    motor.GuardarActivo();
                };
            }
            v.Closing+=delegate(object o,System.ComponentModel.CancelEventArgs e){
                if(ventanas[w]!=v)return;e.Cancel=true;
                v.Dispatcher.BeginInvoke(new Action(()=>{if(motor==null)return;if(motor.EnVista)motor.Cancelar();else motor.MostrarFicha(w);}));
            };
            if(!motor.Prueba&&!motor.EnVista&&!perfil.Isla&&!perfil.Barra&&!perfil.Widget&&!perfil.Notas&&indice==0){
                IntPtr h=IntPtr.Zero;bool registrado=false;
                v.SourceInitialized+=delegate{
                    h=new WindowInteropHelper(v).Handle;
                    HwndSource.FromHwnd(h).AddHook(delegate(IntPtr id,int msg,IntPtr tecla,IntPtr extra,ref bool hecho){
                        if(msg==0x312&&tecla.ToInt32()==73){
                            hecho=true;var gestor=motor;
                            if(gestor!=null)v.Dispatcher.BeginInvoke(new Action(gestor.Salir));
                        }
                        return IntPtr.Zero;
                    });
                    registrado=Win.RegisterHotKey(h,73,0x4003,0x7A);
                };
                v.Closing+=delegate(object o,System.ComponentModel.CancelEventArgs e){if(!e.Cancel&&registrado)Win.UnregisterHotKey(h,73);};
            }
            ventanas[w]=v;v.Show();Limitar(v);D.Aparecer(tarjeta);
        }
        static void Limitar(Window v){
            var area=SystemParameters.WorkArea;
            var fuente=PresentationSource.FromVisual(v);
            if(fuente!=null&&fuente.CompositionTarget!=null){
                var m=fuente.CompositionTarget.TransformFromDevice;
                foreach(var a in System.Windows.Forms.Screen.AllScreens){
                    var r=a.WorkingArea;
                    var limites=new Rect(m.Transform(new Point(r.Left,r.Top)),m.Transform(new Point(r.Right,r.Bottom)));
                    if(limites.Contains(new Point(v.Left+v.ActualWidth/2,v.Top+30))){area=limites;break;}
                }
            }
            v.Left=Math.Max(area.Left-8,Math.Min(v.Left,area.Right-v.ActualWidth+8));
            v.Top=Math.Max(area.Top-8,Math.Min(v.Top,area.Bottom-v.ActualHeight+8));
        }
        internal static void Cerrar(){if(popup!=null)popup.IsOpen=false;}
        internal static void Desplegar(int w,FrameworkElement ancla,bool isla){
            if(!En(w,isla?2:1)||ancla==null||!ancla.IsLoaded)return;
            if(Abierto&&flotante==vistas[w]){Cerrar();return;}
            if(ultimo==w&&(DateTime.UtcNow-cierre).TotalSeconds<.2)return;
            Cerrar();var t=flotante=Crear(w);t.Focusable=true;
            var contenedor=new ScrollViewer{Content=t,MaxWidth=Tarjeta.Ancho+19,MaxHeight=SystemParameters.WorkArea.Height-75,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            var p=popup=new Popup{PlacementTarget=ancla,Placement=isla?PlacementMode.Bottom:PlacementMode.Top,Child=contenedor,
                AllowsTransparency=true,StaysOpen=false,PopupAnimation=PopupAnimation.Fade,VerticalOffset=isla?6:-8,
                HorizontalOffset=(ancla.ActualWidth-Tarjeta.Ancho)/2};
            if(isla&&ancla is Capsula)p.PlacementRectangle=new Rect(0,0,ancla.ActualWidth,((Capsula)ancla).A.Alto);
            p.Closed+=delegate{
                if(vistas[w]==t)vistas[w]=null;
                if(popup==p){popup=null;flotante=null;ultimo=w;cierre=DateTime.UtcNow;}
            };
            t.PreviewKeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Escape){p.IsOpen=false;e.Handled=true;}};
            p.IsOpen=true;t.Focus();if(w==1)revisarBT=DateTime.MinValue;
        }
        internal static void Detener(){
            generacion++;pulso.Stop();Cerrar();
            for(int w=0;w<3;w++){
                var v=ventanas[w];ventanas[w]=null;vistas[w]=null;if(v!=null)v.Close();
            }
            if(sensor!=null){var s=sensor;Task.Run(()=>s.Dispose());sensor=null;}
            if(prueba!=null){prueba.Dispose();prueba=null;}
            if(trafico!=null){trafico.Grabar();trafico.Guardar=false;trafico=null;}
            leyendo=red=bt=errorBT=false;revisarBT=confirmacion=DateTime.MinValue;
            equipos=null;lectura=null;perfil=null;motor=null;
        }
    }
}