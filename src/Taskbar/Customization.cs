using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Threading;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.IO;
using System.Globalization;

namespace Bruma
{
    internal sealed partial class Barra
    {
        Border relojBoton,lengua,conexion,energia;
        TextBlock idiomaTexto;
        double siguienteEstado;
        bool bateriaPresente;
        [StructLayout(LayoutKind.Sequential)]
        struct EnergiaEquipo
        {
            public byte AC,Indicador,Porcentaje,Ahorro;
            public uint Restante,Llena;
        }
        [DllImport("kernel32.dll")]static extern bool GetSystemPowerStatus(out EnergiaEquipo estado);
        [DllImport("user32.dll")]static extern IntPtr GetKeyboardLayout(uint hilo);
        void Ajustes(string seccion){acciones.Ejecutar("ms-settings:"+seccion);}
        void Tareas(){acciones.Ejecutar(Path.Combine(Environment.SystemDirectory,"Taskmgr.exe"));}
        void RelojSistema(StackPanel visual)
        {
            relojBoton=UI.Boton(76,"Calendario y notificaciones",visual,delegate{acciones.Atajo('N');});
            relojBoton.MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e) {
                e.Handled=true;
                var m=UI.Menu();
                UI.Item(m,"Ajustar fecha y hora",delegate{Ajustes("dateandtime");});
                UI.Item(m,"Configuración de notificaciones",delegate{Ajustes("notifications");});
                UI.Item(m,(prefs.Segundos?"✓  ":"")+"Mostrar segundos",delegate{Cambiar(delegate{prefs.Segundos=!prefs.Segundos;});});
                Mostrar(m);
            };
            sistema.Children.Add(relojBoton);
        }
        readonly Border[] extras=new Border[3];
        void AccesosSistema()
        {
            for(int i=0;i<3;i++) {
                int w=i;
                var t=UI.Texto("",11.5,UI.Blanco,true);
                t.HorizontalAlignment=HorizontalAlignment.Center;
                extras[w]=UI.Boton(w==0?80:74,Widgets.Nombres[w],t,delegate{Widgets.Desplegar(w,extras[w],false);});
                Widgets.Ayuda(extras[w],w);extras[w].Visibility=Visibility.Collapsed;
                sistema.Children.Add(extras[w]);
            }
            idiomaTexto=UI.Texto("",11.5,UI.Blanco,true);
            idiomaTexto.HorizontalAlignment=HorizontalAlignment.Center;
            lengua=UI.Boton(38,"Idioma del teclado",idiomaTexto,delegate{acciones.Atajo(0x20);});
            lengua.MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){ e.Handled=true;Ajustes("regionlanguage"); };
            sistema.Children.Add(lengua);
            conexion=UI.Boton(26,"Red",null,AbrirAjustesRapidos);
            conexion.MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){e.Handled=true;Ajustes("network-status");};
            sistema.Children.Add(conexion);
            energia=UI.Boton(30,"Batería",null,AbrirAjustesRapidos);
            energia.MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){e.Handled=true;Ajustes("powersleep");};
            sistema.Children.Add(energia);
        }
        static string NombreIdioma(CultureInfo cultura)
        {
            if(cultura.TwoLetterISOLanguageName=="es")return "ESP";
            if(cultura.TwoLetterISOLanguageName=="en")return "ENG";
            if(cultura.TwoLetterISOLanguageName=="pt")return "POR";
            return cultura.ThreeLetterISOLanguageName.ToUpperInvariant();
        }
        void RefrescarSistema(bool forzar)
        {
            if(prefs.Idioma) {
                try {
                    int pid;var ventana=Win.GetForegroundWindow();
                    if(ventana==hwnd)ventana=foco;
                    uint hilo=Win.GetWindowThreadProcessId(ventana,out pid);
                    int lcid=(int)(GetKeyboardLayout(hilo).ToInt64()&0xffff);
                    var cultura=CultureInfo.GetCultureInfo(lcid);
                    idiomaTexto.Text=NombreIdioma(cultura);
                    lengua.ToolTip=cultura.DisplayName+" · Win + Espacio";
                }catch(Exception){idiomaTexto.Text="ABC";}
            }
            if(!forzar && reloj.Elapsed.TotalSeconds<siguienteEstado){
                for(int i=0;i<3;i++)if(Widgets.En(i,Widgets.Barra)){
                    var txt=(TextBlock)extras[i].Child;txt.Text=Widgets.Texto(i);txt.Foreground=Widgets.Tinta(i);
                }
                return;
            }
            siguienteEstado=reloj.Elapsed.TotalSeconds+5;
            if(prefs.Red){
                var red=Conexion.Actual();
                string aviso=red.Conectado?red.Nombre+(red.Internet?"":" · Sin Internet"):"Sin conexión de red";
                if(conexion.Child==null || !aviso.Equals(conexion.ToolTip)) {
                    conexion.ToolTip=aviso;
                    conexion.Child=new System.Windows.Shapes.Path{
                        Stroke=UI.Blanco,StrokeThickness=1.5,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                        VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,
                        Data=Geometry.Parse("M1,5 Q9,-2 17,5 M4,9 Q9,5 14,9 M9,13 L9,13.1"+(red.Conectado?"":" M2,1 L16,15"))
                    };
                }
            }
            bool cambio=false;
            for(int w=0;w<3;w++) {
                bool ver=Widgets.En(w,Widgets.Barra);
                if(ver!=(extras[w].Visibility==Visibility.Visible))cambio=true;
                extras[w].Visibility=ver?Visibility.Visible:Visibility.Collapsed;
                if(ver){((TextBlock)extras[w].Child).Text=Widgets.Texto(w);((TextBlock)extras[w].Child).Foreground=Widgets.Tinta(w);}
            }
            if(cambio && !forzar)Ordenar();
            bool antes=bateriaPresente;
            EnergiaEquipo pc=new EnergiaEquipo();
            bateriaPresente=!prefs.SinBateria && GetSystemPowerStatus(out pc) && pc.Indicador!=255 && (pc.Indicador&128)==0 && pc.Porcentaje<=100;
            if(bateriaPresente) {
                energia.ToolTip="Batería "+pc.Porcentaje+" %"+(pc.AC==1?" · Conectada":"");
                var dibujo=new Canvas{Width=21,Height=12,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
                dibujo.Children.Add(new Border{Width=19,Height=12,BorderThickness=new Thickness(1.2),BorderBrush=UI.Blanco,CornerRadius=new CornerRadius(2)});
                dibujo.Children.Add(new Border{Width=15*pc.Porcentaje/100.0,Height=8,Background=pc.AC==1?UI.Color("8EE4C4"):pc.Porcentaje<=15?UI.Color("FFBD66"):UI.Blanco,CornerRadius=new CornerRadius(1),Margin=new Thickness(2,2,0,0)});
                dibujo.Children.Add(new Border{Width=1.7,Height=4,Background=UI.Blanco,Margin=new Thickness(20,4,0,0)});
                energia.Child=dibujo;
            }
            if(antes!=bateriaPresente && !forzar)Ordenar();
        }
        void MostrarAccesos()
        {
            esquina.Visibility=prefs.SinEsquina?Visibility.Collapsed:Visibility.Visible;
            sistema.Margin=new Thickness(0,0,prefs.SinEsquina?8:AnchoEsquina+3,0);
            lengua.Visibility=prefs.Idioma?Visibility.Visible:Visibility.Collapsed;
            conexion.Visibility=prefs.Red?Visibility.Visible:Visibility.Collapsed;
            energia.Visibility=bateriaPresente?Visibility.Visible:Visibility.Collapsed;
        }
        internal double Reserva()
        {
            MostrarAccesos();
            sistema.Measure(new Size(double.PositiveInfinity,48));
            return Math.Ceiling(sistema.DesiredSize.Width)+10;
        }
        void Cambiar(Action accion)
        {
            accion();
            if(!prueba)prefs.Guardar();
            OcultarVistas();
            RefrescarSistema(true);MostrarHora(DateTime.Now);Ordenar();
            tolerar=reloj.Elapsed.TotalSeconds+1.5;
        }
        void Opcion(ContextMenu m,string texto,bool activo,Action cambio)
        {
            UI.Item(m,(activo?"✓  ":"     ")+texto,delegate{Cambiar(cambio);});
        }
        void MenuPersonalizar()
        {
            var m=UI.Menu();
            Opcion(m,"Buscar",prefs.Buscar,delegate{prefs.Buscar=!prefs.Buscar;});
            Opcion(m,"Vista de tareas",prefs.Vista,delegate{prefs.Vista=!prefs.Vista;});
            Opcion(m,"Widgets de Windows",prefs.Widgets,delegate{prefs.Widgets=!prefs.Widgets;});
            UI.Separar(m);
            Opcion(m,"Idioma del teclado",prefs.Idioma,delegate{prefs.Idioma=!prefs.Idioma;});
            Opcion(m,"Conexión de red",prefs.Red,delegate{prefs.Red=!prefs.Red;});
            if(bateriaPresente||prefs.SinBateria)Opcion(m,"Batería",!prefs.SinBateria,delegate{prefs.SinBateria=!prefs.SinBateria;});
            Opcion(m,"Segundos en el reloj",prefs.Segundos,delegate{prefs.Segundos=!prefs.Segundos;});
            UI.Separar(m);
            Opcion(m,"Alinear a la izquierda",prefs.Izquierda,delegate{prefs.Izquierda=!prefs.Izquierda;});
            Opcion(m,"Resaltar apps que piden atención",!prefs.SinAvisos,delegate{prefs.SinAvisos=!prefs.SinAvisos;avisos.Clear();});
            if(!prueba)Opcion(m,"Mostrar archivos recientes",!prefs.SinRecientes,delegate{prefs.SinRecientes=!prefs.SinRecientes;});
            Opcion(m,"Mostrar escritorio en la esquina",!prefs.SinEsquina,delegate{prefs.SinEsquina=!prefs.SinEsquina;});
            UI.Item(m,"Configuración de la barra de Windows",delegate{Ajustes("taskbar");});
            Mostrar(m);
        }
        void MenuDiferido(Action abrir){ Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,abrir); }
        static FrameworkElement Lupa()
        {
            return new System.Windows.Shapes.Path { Stroke=UI.Blanco,StrokeThickness=1.9,StrokeEndLineCap=PenLineCap.Round,
                Data=Geometry.Parse("M16 9 A7 7 0 1 1 2 9 A7 7 0 1 1 16 9 M14 14 L20 20"),
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center };
        }
        static FrameworkElement Escritorios()
        {
            var c=new Canvas{Width=23,Height=20,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            c.Children.Add(new Border{Background=UI.Color("93AABC"),Margin=new Thickness(6,6,0,0),Width=17,Height=14,CornerRadius=new CornerRadius(2.5)});
            c.Children.Add(new Border{Background=UI.Blanco,Width=17,Height=14,CornerRadius=new CornerRadius(2.5)});
            return c;
        }
        static FrameworkElement PanelWidgets()
        {
            var c=new Canvas{Width=22,Height=20,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            c.Children.Add(new Border{Background=UI.Azul,Width=9,Height=20,CornerRadius=new CornerRadius(2.5)});
            c.Children.Add(new Border{Background=UI.Blanco,Width=11,Height=9,CornerRadius=new CornerRadius(2.5),Margin=new Thickness(11,0,0,0)});
            c.Children.Add(new Border{Background=UI.Color("6BABEE"),Width=11,Height=9,CornerRadius=new CornerRadius(2.5),Margin=new Thickness(11,11,0,0)});
            return c;
        }
        int AccesosPrevios(int huecos)
        {
            int n=1+(prefs.Buscar?1:0)+(prefs.Vista?1:0)+(prefs.Widgets?1:0);
            return Math.Min(n,Math.Max(1,huecos-1));
        }
        void PonerInicio(int cantidad)
        {
            var boton=UI.Boton(42,"Inicio",UI.Inicio(),delegate{acciones.Atajo(0);});
            boton.MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){e.Handled=true;acciones.Atajo('X');};
            centro.Children.Add(boton);
            if(prefs.Buscar && centro.Children.Count<cantidad)
                centro.Children.Add(UI.Boton(42,"Buscar · Win + S",Lupa(),delegate{acciones.Atajo('S');}));
            if(prefs.Vista && centro.Children.Count<cantidad)
                centro.Children.Add(UI.Boton(42,"Vista de tareas · Win + Tab",Escritorios(),delegate{acciones.Atajo(9);}));
            if(prefs.Widgets && centro.Children.Count<cantidad)
                centro.Children.Add(UI.Boton(42,"Widgets · Win + W",PanelWidgets(),delegate{acciones.Atajo('W');}));
        }
    }
}
