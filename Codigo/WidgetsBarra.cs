using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Bruma
{
    internal sealed class PanelRendimiento : Border
    {
        readonly TextBlock cpu,memoria,gpu,vram,disco,espacio,red;
        readonly Border cpuBarra,memoriaBarra,gpuBarra;
        readonly TextBlock estado;
        static readonly CultureInfo Es=CultureInfo.GetCultureInfo("es-AR");
        internal PanelRendimiento()
        {
            Width=348;Padding=new Thickness(16,13,16,15);
            Background=UI.Color("242932");BorderBrush=UI.Color("434C59");BorderThickness=new Thickness(1);
            CornerRadius=new CornerRadius(10);
            var raiz=new StackPanel();
            raiz.Children.Add(UI.Texto("Rendimiento del sistema",15,UI.Blanco,true));
            estado=UI.Texto("Lecturas de Windows",11,UI.Suave,false);
            estado.Margin=new Thickness(0,3,0,9);raiz.Children.Add(estado);
            cpu=Fila(raiz,"CPU",out cpuBarra);
            memoria=Fila(raiz,"RAM",out memoriaBarra);
            gpu=Fila(raiz,"GPU",out gpuBarra);
            vram=Valor(raiz,"VRAM usada / total");
            disco=Valor(raiz,"Temperatura de disco");
            espacio=Valor(raiz,"Espacio del sistema");
            red=Valor(raiz,"Red ↓ / ↑");
            Child=raiz;
            Actualizar(null);
        }
        static TextBlock Fila(StackPanel raiz,string titulo,out Border barra)
        {
            var fila=new DockPanel{Margin=new Thickness(0,3,0,1)};
            var etiqueta=UI.Texto(titulo,11.5,UI.Suave,false);
            etiqueta.Width=94;DockPanel.SetDock(etiqueta,Dock.Left);fila.Children.Add(etiqueta);
            var dato=UI.Texto("No disponible",11.5,UI.Blanco,true);dato.TextAlignment=TextAlignment.Right;
            fila.Children.Add(dato);raiz.Children.Add(fila);
            var fondo=new Border{Height=3,Background=UI.Color("3A414D"),CornerRadius=new CornerRadius(2),Margin=new Thickness(94,2,0,4)};
            barra=new Border{Height=3,Width=0,HorizontalAlignment=HorizontalAlignment.Left,Background=UI.Color("86CCFF"),CornerRadius=new CornerRadius(2)};
            fondo.Child=barra;raiz.Children.Add(fondo);
            return dato;
        }
        static TextBlock Valor(StackPanel raiz,string titulo)
        {
            var fila=new DockPanel{Margin=new Thickness(0,4,0,0)};
            var etiqueta=UI.Texto(titulo,11.5,UI.Suave,false);DockPanel.SetDock(etiqueta,Dock.Left);fila.Children.Add(etiqueta);
            var dato=UI.Texto("No disponible",11.5,UI.Blanco,true);dato.TextAlignment=TextAlignment.Right;fila.Children.Add(dato);
            raiz.Children.Add(fila);return dato;
        }
        static void Porcentaje(TextBlock destino,Border barra,int? valor,int? temperatura)
        {
            int n=valor.HasValue?Math.Max(0,Math.Min(100,valor.Value)):0;
            destino.Text=valor.HasValue?n+" %":"No disponible";
            if(temperatura.HasValue)destino.Text+=" · "+temperatura.Value+" °C";
            barra.Width=220*n/100.0;
        }
        static string FormatoVram(MuestraRendimiento lectura)
        {
            if(lectura==null || !lectura.VramUsadaMb.HasValue || !lectura.VramTotalMb.HasValue)return "No disponible";
            return (lectura.VramUsadaMb.Value/1024).ToString("0.#",Es)+" / "+
                (lectura.VramTotalMb.Value/1024).ToString("0.#",Es)+" GB";
        }
        static string FormatoEspacio(MuestraRendimiento lectura)
        {
            if(lectura==null || !lectura.EspacioLibreBytes.HasValue || !lectura.EspacioTotalBytes.HasValue)return "No disponible";
            double libre=lectura.EspacioLibreBytes.Value/(1024.0*1024*1024);
            double total=lectura.EspacioTotalBytes.Value/(1024.0*1024*1024);
            return lectura.UnidadDisco+" · "+libre.ToString("0.#",Es)+" / "+total.ToString("0.#",Es)+" GB libres";
        }
        internal void Actualizar(MuestraRendimiento lectura)
        {
            if(lectura==null){Porcentaje(cpu,cpuBarra,null,null);Porcentaje(memoria,memoriaBarra,null,null);Porcentaje(gpu,gpuBarra,null,null);
                vram.Text=disco.Text=espacio.Text=red.Text="No disponible";return;}
            Porcentaje(cpu,cpuBarra,lectura.Cpu,lectura.TemperaturaCpu);
            Porcentaje(memoria,memoriaBarra,lectura.Memoria,null);
            Porcentaje(gpu,gpuBarra,lectura.Gpu,lectura.TemperaturaGpu);
            vram.Text=FormatoVram(lectura);
            disco.Text=lectura.TemperaturaDisco.HasValue?lectura.TemperaturaDisco.Value+" °C":"No disponible";
            espacio.Text=FormatoEspacio(lectura);
            if(lectura.Bajada.HasValue && lectura.Subida.HasValue)
                red.Text=FormatoTasa(lectura.Bajada.Value)+" / "+FormatoTasa(lectura.Subida.Value);
            else red.Text="Midiendo…";
            estado.Text=lectura.Error??"Sensores locales";
        }
        static string FormatoTasa(double bytes)
        {
            if(bytes>=1024*1024)return (bytes/(1024*1024)).ToString("0.0",Es)+" MB/s";
            return (bytes/1024).ToString("0",Es)+" KB/s";
        }
    }

    internal sealed class PanelBaterias : Border
    {
        readonly StackPanel filas=new StackPanel();
        readonly TextBlock estado;
        internal PanelBaterias()
        {
            Width=348;Padding=new Thickness(16,13,16,14);Background=UI.Color("242932");
            BorderBrush=UI.Color("434C59");BorderThickness=new Thickness(1);CornerRadius=new CornerRadius(10);
            var raiz=new StackPanel();raiz.Children.Add(UI.Texto("Baterías Bluetooth",15,UI.Blanco,true));
            estado=UI.Texto("Consultando dispositivos…",11,UI.Suave,false);estado.Margin=new Thickness(0,3,0,9);raiz.Children.Add(estado);
            raiz.Children.Add(new ScrollViewer{Content=filas,MaxHeight=280,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            Child=raiz;
        }
        static Color Tono(int porcentaje)
        {
            double t;Color a,b;
            if(porcentaje>=50){a=Color.FromRgb(103,210,157);b=Color.FromRgb(246,205,83);t=(100-porcentaje)/50.0;}
            else{a=Color.FromRgb(246,205,83);b=Color.FromRgb(239,103,99);t=(50-porcentaje)/50.0;}
            t=Math.Max(0,Math.Min(1,t));
            return Color.FromRgb((byte)(a.R+(b.R-a.R)*t),(byte)(a.G+(b.G-a.G)*t),(byte)(a.B+(b.B-a.B)*t));
        }
        void Dispositivo(BateriaAccesorio dato)
        {
            var fila=new StackPanel{Margin=new Thickness(0,4,0,5)};
            var linea=new DockPanel();
            var nombre=UI.Texto(dato.Nombre,12,UI.Blanco,true);nombre.MaxWidth=240;
            nombre.TextTrimming=TextTrimming.CharacterEllipsis;DockPanel.SetDock(nombre,Dock.Left);linea.Children.Add(nombre);
            var nivel=UI.Texto(dato.Porcentaje.HasValue?dato.Porcentaje.Value+" %":"No disponible",12,
                dato.Porcentaje.HasValue && dato.Porcentaje.Value<=20?UI.Color("EF6763"):UI.Blanco,true);
            nivel.TextAlignment=TextAlignment.Right;linea.Children.Add(nivel);fila.Children.Add(linea);
            if(dato.Porcentaje.HasValue){
                int n=Math.Max(0,Math.Min(100,dato.Porcentaje.Value));
                var pista=new Border{Height=4,Background=UI.Color("3A414D"),CornerRadius=new CornerRadius(2),Margin=new Thickness(0,4,0,0)};
                pista.Child=new Border{Width=316*n/100.0,Height=4,HorizontalAlignment=HorizontalAlignment.Left,
                    Background=new SolidColorBrush(Tono(n)),CornerRadius=new CornerRadius(2)};
                fila.Children.Add(pista);
                if(n<=20){
                    var aviso=UI.Texto("Batería baja",10.5,UI.Color("FF8F85"),true);
                    aviso.Margin=new Thickness(0,2,0,0);fila.Children.Add(aviso);
                }
            }
            filas.Children.Add(fila);
        }
        internal void Actualizar(IList<BateriaAccesorio> dispositivos,bool error)
        {
            filas.Children.Clear();
            if(error){estado.Text="Windows no pudo consultar las baterías.";return;}
            if(dispositivos==null || dispositivos.Count==0){
                estado.Text="Sin accesorios conectados con batería reportada.";
                var nota=UI.Texto("Algunos dispositivos no exponen su nivel a Windows.",11,UI.Suave,false);
                nota.TextWrapping=TextWrapping.Wrap;nota.Margin=new Thickness(0,0,0,1);filas.Children.Add(nota);return;
            }
            estado.Text=dispositivos.Count==1?"1 accesorio conectado":dispositivos.Count+" accesorios conectados";
            foreach(var dispositivo in dispositivos)Dispositivo(dispositivo);
        }
    }

    internal sealed partial class Barra
    {
        Border rendimientoBoton,bateriasBoton;
        Popup popupRendimiento,popupBaterias;
        PanelRendimiento panelRendimiento;
        PanelBaterias panelBaterias;
        MuestraRendimiento lecturaRendimiento;
        IList<BateriaAccesorio> lecturaBaterias=new List<BateriaAccesorio>();
        bool errorBaterias;
        bool ViendoRendimiento{get{return popupRendimiento!=null && popupRendimiento.IsOpen;}}
        bool ViendoBaterias{get{return popupBaterias!=null && popupBaterias.IsOpen;}}
        bool ViendoWidgets{get{return ViendoRendimiento||ViendoBaterias;}}

        static FrameworkElement IconoRendimiento()
        {
            var c=new Canvas{Width=20,Height=20};
            c.Children.Add(new Border{Width=16,Height=16,BorderBrush=UI.Blanco,BorderThickness=new Thickness(1.3),
                CornerRadius=new CornerRadius(3),Margin=new Thickness(2,2,0,0)});
            c.Children.Add(new System.Windows.Shapes.Path{Stroke=UI.Color("86CCFF"),StrokeThickness=1.5,StrokeLineJoin=PenLineJoin.Round,
                Data=Geometry.Parse("M4,11 L7,11 9,6 12,14 14,9 17,9"),Margin=new Thickness(0,0,0,0)});
            return c;
        }
        void CrearWidgets()
        {
            rendimientoBoton=UI.Boton(31,"Monitor de rendimiento",IconoRendimiento(),AlternarRendimiento);
            AutomationProperties.SetAutomationId(rendimientoBoton,"Bruma.Rendimiento");
            bateriasBoton=UI.Boton(31,"Baterías Bluetooth",new TextBlock{Text="\uE702",FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
                FontSize=15,Foreground=UI.Blanco,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center},AlternarBaterias);
            AutomationProperties.SetAutomationId(bateriasBoton,"Bruma.BateriasBluetooth");
            sistema.Children.Add(rendimientoBoton);sistema.Children.Add(bateriasBoton);
            ActualizarWidgetsVisibles();
        }
        void ActualizarWidgetsVisibles()
        {
            if(rendimientoBoton==null)return;
            bool barra=estilo!=null;
            rendimientoBoton.Visibility=barra && estilo.MonitorRendimiento && estilo.UbicacionRendimiento==0?Visibility.Visible:Visibility.Collapsed;
            bateriasBoton.Visibility=barra && estilo.BateriasBluetooth && estilo.UbicacionBaterias==0?Visibility.Visible:Visibility.Collapsed;
            if(!ViendoRendimiento && !ViendoBaterias)return;
            if(rendimientoBoton.Visibility!=Visibility.Visible)CerrarRendimiento();
            if(bateriasBoton.Visibility!=Visibility.Visible)CerrarBaterias();
        }
        internal void ActualizarRendimiento(MuestraRendimiento dato)
        {
            lecturaRendimiento=dato;
            if(panelRendimiento!=null)panelRendimiento.Actualizar(dato);
        }
        internal void ActualizarBaterias(IList<BateriaAccesorio> datos,bool error)
        {
            lecturaBaterias=datos??new List<BateriaAccesorio>();errorBaterias=error;
            if(panelBaterias!=null)panelBaterias.Actualizar(lecturaBaterias,errorBaterias);
        }
        void CerrarRendimiento(){if(popupRendimiento!=null)popupRendimiento.IsOpen=false;}
        void CerrarBaterias(){if(popupBaterias!=null)popupBaterias.IsOpen=false;}
        internal void CerrarWidgets(){CerrarRendimiento();CerrarBaterias();}
        void AlternarRendimiento()
        {
            if(ViendoRendimiento){CerrarRendimiento();return;}
            if(fin || enMenu || !IsLoaded || ViendoIconos)return;
            CerrarWidgets();CerrarClima();OcultarVistas();UpdateLayout();
            panelRendimiento=new PanelRendimiento();panelRendimiento.Actualizar(lecturaRendimiento);
            popupRendimiento=AbrirWidgetPopup(rendimientoBoton,panelRendimiento,delegate{
                popupRendimiento=null;panelRendimiento=null;tolerar=reloj.Elapsed.TotalSeconds+.8;
            });
        }
        void AlternarBaterias()
        {
            if(ViendoBaterias){CerrarBaterias();return;}
            if(fin || enMenu || !IsLoaded || ViendoIconos)return;
            CerrarWidgets();CerrarClima();OcultarVistas();UpdateLayout();
            panelBaterias=new PanelBaterias();panelBaterias.Actualizar(lecturaBaterias,errorBaterias);
            popupBaterias=AbrirWidgetPopup(bateriasBoton,panelBaterias,delegate{
                popupBaterias=null;panelBaterias=null;tolerar=reloj.Elapsed.TotalSeconds+.8;
            });
        }
        Popup AbrirWidgetPopup(FrameworkElement ancla,FrameworkElement contenido,Action alCerrar)
        {
            var pop=new Popup{AllowsTransparency=true,StaysOpen=false,PlacementTarget=ancla,
                Placement=PlacementMode.Custom,Child=contenido,PopupAnimation=PopupAnimation.None};
            pop.CustomPopupPlacementCallback=delegate(Size panel,Size boton,Point offset){
                return new[]{new CustomPopupPlacement(new Point((ancla.ActualWidth-panel.Width)/2,-panel.Height-7),PopupPrimaryAxis.Horizontal)};
            };
            pop.Closed+=delegate{alCerrar();};
            pop.IsOpen=true;tolerar=reloj.Elapsed.TotalSeconds+1;
            return pop;
        }
    }
}
