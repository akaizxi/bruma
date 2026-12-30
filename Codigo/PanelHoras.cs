using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Automation;

namespace Bruma
{
    internal sealed class IconoActual : FrameworkElement
    {
        internal Tiempo Dato;
        internal double Segundo;
        protected override void OnRender(DrawingContext d)
        {
            if(Dato!=null)Clima.Icono(d,Dato,ActualWidth/2,ActualHeight/2,2.0,Segundo);
        }
    }

    internal sealed class FranjaHoras : FrameworkElement
    {
        internal List<HoraClima> Datos=new List<HoraClima>();
        internal DateTime Ahora;
        internal int Capacidad;
        int sobre=-1;
        static readonly Brush texto=UI.Blanco, secundario=UI.Color("BDCDDF"), celeste=UI.Color("8BD2FF"),
            fondo=UI.Color("193AAFFF"), marca=UI.Color("53A3D5FF"), neutro=UI.Color("0CFFFFFF");
        static readonly Geometry gota=Geometry.Parse("M 0,-5 C -1,-3 -3.5,-1 -3.5,1.1 A 3.5,3.5 0 1 0 3.5,1.1 C 3.5,-1 1,-3 0,-5 Z");
        static readonly Typeface normal=new Typeface("Segoe UI"), medio=new Typeface("Segoe UI Semibold");
        internal FranjaHoras()
        {
            Height=149;ClipToBounds=true;
            ToolTipService.SetInitialShowDelay(this,270);
            MouseLeave+=delegate{sobre=-1;InvalidateVisual();};
            MouseMove+=delegate(object sender,MouseEventArgs e){
                int j=(int)(e.GetPosition(this).X*Capacidad/Math.Max(1,ActualWidth));
                if(j==sobre)return;
                sobre=j;InvalidateVisual();ToolTip=null;
                if(j>=0 && j<Datos.Count){
                    var h=Datos[j];
                    ToolTip=h.Fecha.ToString("HH:mm")+" · "+h.Estado.Estado+" · "+h.Estado.Grados+" °C\n"+
                        (h.Probabilidad.HasValue?"Probabilidad de precipitación · "+h.TextoLluvia:"Sin dato de precipitación");
                }
            };
        }
        void Letra(DrawingContext d,string s,double x,double y,double tam,Brush tinta,bool fuerte)
        {
            var t=new FormattedText(s,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,fuerte?medio:normal,tam,tinta,VisualTreeHelper.GetDpi(this).PixelsPerDip);
            d.DrawText(t,new Point(Math.Round(x-t.Width/2),Math.Round(y-t.Height/2)));
        }
        internal void Poner(List<HoraClima> hs,int capacidad,DateTime reloj)
        {
            Datos=hs;Capacidad=capacidad;Ahora=reloj;sobre=-1;ToolTip=null;
            AutomationProperties.SetName(this,string.Join(". ",hs.Select(h=>h.Fecha.ToString("HH:mm")+", "+h.Estado.Estado+", "+h.Estado.Grados+" °C, precipitación "+h.TextoLluvia)));
            InvalidateVisual();
        }
        protected override void OnRender(DrawingContext d)
        {
            if(Datos.Count==0||ActualWidth<=0)return;
            double w=ActualWidth/Capacidad;
            double min=Datos.Min(h=>h.Valor),max=Datos.Max(h=>h.Valor),rango=Math.Max(4,max-min);
            var puntos=new List<Point>();
            d.DrawRectangle(Brushes.Transparent,null,new Rect(RenderSize));
            for(int i=0;i<Datos.Count;i++){
                var h=Datos[i];double x=w*(i+.5);
                bool actual=h.Fecha.Date==Ahora.Date && h.Fecha.Hour==Ahora.Hour;
                var area=new Rect(w*i+2,1,Math.Max(1,w-4),ActualHeight-2);
                if(actual || i==sobre)d.DrawRoundedRectangle(actual?fondo:neutro,actual?new Pen(marca,.85):null,area,9,9);
                Letra(d,actual?"Ahora":h.Fecha.ToString("HH:mm"),x,17,12,actual?celeste:secundario,actual);
                Clima.Icono(d,h.Estado,x,46,1.05,1.7+i*.34);
                Letra(d,h.Estado.Grados+"°",x,75,16,texto,true);
                puntos.Add(new Point(x,103-((h.Valor-(min+max)/2)/rango)*17));
                if(h.Probabilidad.HasValue){
                    d.PushTransform(new TranslateTransform(x-14,131));
                    d.DrawGeometry(celeste,null,gota);d.Pop();
                }
                Letra(d,h.TextoLluvia,x+(h.Probabilidad.HasValue?5:0),131,11.5,celeste,false);
            }
            var curva=new StreamGeometry();
            using(var g=curva.Open()){
                g.BeginFigure(puntos[0],false,false);
                for(int i=1;i<puntos.Count;i++){
                    Point a=puntos[i-1],b=puntos[i];double cx=(a.X+b.X)/2;
                    g.BezierTo(new Point(cx,a.Y),new Point(cx,b.Y),b,true,true);
                }
            }
            d.DrawGeometry(null,new Pen(UI.Color("85C9FF"),1.55),curva);
            foreach(var p in puntos)d.DrawEllipse(UI.Color("D3EFFF"),new Pen(UI.Color("215982"),1.2),p,3,3);
        }
    }

    internal sealed class PanelHoras : Border
    {
        readonly TextBlock lugar=UI.Texto("",12.6,UI.Blanco,true),grados=UI.Texto("",35,UI.Blanco,true),
            estado=UI.Texto("",15,UI.Blanco,true),extremos=UI.Texto("",12,UI.Suave,false),
            fuente=UI.Texto("",11,UI.Suave,false),fecha=UI.Texto("",11.5,UI.Suave,false),
            vacio=UI.Texto("",13,UI.Suave,false);
        readonly IconoActual icono=new IconoActual{Width=57,Height=63};
        readonly Border anterior,siguiente,hoy,manana,recargar;
        internal readonly FranjaHoras tira=new FranjaHoras();
        readonly Clima widget;
        readonly int cantidad;
        int dia,inicio;
        DateTime claveHora;
        Tiempo lectura;
        List<HoraClima> horas=new List<HoraClima>();
        internal int Inicio {get{return inicio;}}
        internal int Dia {get{return dia;}}
        internal const double Alto=334;
        internal PanelHoras(Clima clima,double ancho,Action cerrar)
        {
            widget=clima;Width=ancho;Height=Alto;CornerRadius=new CornerRadius(15);
            BorderBrush=UI.Color("477D9ABA");BorderThickness=new Thickness(1);
            cantidad=Math.Max(3,Math.Min(6,(int)((ancho-24)/59)));
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            Focusable=true;SnapsToDevicePixels=true;
            AutomationProperties.SetName(this,"Pronóstico por hora");
            var basePanel=new StackPanel{Margin=new Thickness(13,8,13,0)};
            Child=basePanel;
            var cabecera=new DockPanel{Height=32};
            var cerrarBoton=Boton("Cerrar","M4,4 L14,14 M14,4 L4,14",cerrar);
            recargar=Boton("Actualizar el clima","M15,8 A6.4,6.4 0 1 0 13,14 M15,3 L15,8 10,8",delegate{widget.Refrescar();});
            Agregar(cabecera,cerrarBoton,Dock.Right);Agregar(cabecera,recargar,Dock.Right);
            var posicion=Dibujo("M8,16 Q2,9 2,6 A6,6 0 1 1 14,6 Q14,10 8,16 M10,6 A2,2 0 1 0 6,6 A2,2 0 1 0 10,6",UI.Azul);
            posicion.Margin=new Thickness(3,0,6,0);
            Agregar(cabecera,posicion,Dock.Left);cabecera.Children.Add(lugar);basePanel.Children.Add(cabecera);
            var actual=new DockPanel{Height=67};
            Agregar(actual,icono,Dock.Left);grados.Margin=new Thickness(7,0,18,3);
            Agregar(actual,grados,Dock.Left);
            var frases=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            extremos.Margin=new Thickness(0,3,0,0);
            frases.Children.Add(estado);frases.Children.Add(extremos);actual.Children.Add(frases);
            basePanel.Children.Add(actual);
            basePanel.Children.Add(new Border{Height=1,Background=UI.Color("24FFFFFF"),Margin=new Thickness(4,4,4,3)});
            var controles=new DockPanel{Height=38};
            anterior=Boton("Horas anteriores","M11,4 L6,9 11,14",delegate{Desplazar(-cantidad);});
            siguiente=Boton("Horas siguientes","M7,4 L12,9 7,14",delegate{Desplazar(cantidad);});
            Agregar(controles,siguiente,Dock.Right);Agregar(controles,anterior,Dock.Right);
            hoy=Pestana("Hoy",51,delegate{Seleccionar(0);});
            manana=Pestana("Mañana",70,delegate{Seleccionar(1);});
            Agregar(controles,hoy,Dock.Left);Agregar(controles,manana,Dock.Left);
            fecha.Margin=new Thickness(8,0,4,0);controles.Children.Add(fecha);basePanel.Children.Add(controles);
            var horasPanel=new Grid{Height=149};
            vacio.HorizontalAlignment=HorizontalAlignment.Center;
            horasPanel.Children.Add(vacio);horasPanel.Children.Add(tira);basePanel.Children.Add(horasPanel);
            var pie=new DockPanel{Height=29,Margin=new Thickness(4,0,4,0)};
            var api=UI.Texto("Open-Meteo ↗",11,UI.Azul,false);
            api.Cursor=Cursors.Hand;api.ToolTip="Open-Meteo · CC BY 4.0";
            api.MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){
                e.Handled=true;
                try{System.Diagnostics.Process.Start("https://open-meteo.com/");}catch(Exception){}
                cerrar();
            };
            Agregar(pie,api,Dock.Right);pie.Children.Add(fuente);basePanel.Children.Add(pie);
            MouseWheel+=delegate(object o,MouseWheelEventArgs e){Desplazar(e.Delta>0?-1:1);e.Handled=true;};
            PreviewKeyDown+=delegate(object o,KeyEventArgs e){
                switch(e.Key){
                    case Key.Escape:cerrar();break;
                    case Key.Left:Desplazar(-1);break;
                    case Key.Right:Desplazar(1);break;
                    case Key.Home:Desplazar(-100);break;
                    case Key.End:Desplazar(100);break;
                    case Key.PageUp:Seleccionar(0);break;
                    case Key.PageDown:Seleccionar(1);break;
                    default:return;
                }e.Handled=true;
            };
            Actualizar();
        }
        static void Agregar(DockPanel padre,FrameworkElement item,Dock lado)
        {
            DockPanel.SetDock(item,lado);padre.Children.Add(item);
        }
        static FrameworkElement Dibujo(string path,Brush b)
        {
            return new System.Windows.Shapes.Path{Data=Geometry.Parse(path),Stroke=b,StrokeThickness=1.4,Width=18,Height=18,
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,StrokeLineJoin=PenLineJoin.Round,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
        }
        Border Boton(string etiqueta,string trazo,Action accion)
        {
            var b=UI.Boton(28,etiqueta,Dibujo(trazo,UI.Blanco),accion);b.Height=27;return b;
        }
        Border Pestana(string nombre,double ancho,Action accion)
        {
            var txt=UI.Texto(nombre,12,UI.Blanco,true);txt.HorizontalAlignment=HorizontalAlignment.Center;
            var b=UI.Boton(ancho,nombre,txt,accion);b.Height=26;b.MouseLeave+=delegate{Resaltar();};return b;
        }
        void Resaltar()
        {
            hoy.Background=dia==0?UI.Color("274DABF3"):Brushes.Transparent;
            manana.Background=dia==1?UI.Color("274DABF3"):Brushes.Transparent;
            ((TextBlock)hoy.Child).Foreground=dia==0?UI.Azul:UI.Suave;
            ((TextBlock)manana.Child).Foreground=dia==1?UI.Azul:UI.Suave;
        }
        static void Habilitar(Border b,bool on){ b.IsEnabled=on;b.Opacity=on?1:.28; }
        internal void Desplazar(int n)
        {
            inicio=Math.Max(0,Math.Min(horas.Count-cantidad,inicio+n));Redibujar();
        }
        internal void Seleccionar(int n)
        {
            if(n==1 && !manana.IsEnabled)return;
            dia=n;inicio=-1;Actualizar();
        }
        void Redibujar()
        {
            Habilitar(anterior,inicio>0);Habilitar(siguiente,inicio+cantidad<horas.Count);
            var visibles=horas.Skip(inicio).Take(cantidad).Select(h=>
                h.Fecha.Date==claveHora.Date && h.Fecha.Hour==claveHora.Hour?
                new HoraClima{Fecha=h.Fecha,Estado=lectura,Valor=double.Parse(lectura.Grados,CultureInfo.InvariantCulture),Probabilidad=h.Probabilidad}:h
            ).ToList();
            tira.Poner(visibles,cantidad,claveHora);
            Resaltar();
        }
        internal void Animar(double t)
        {
            icono.Segundo=t;icono.InvalidateVisual();
            if(lectura.Prevision!=null && lectura.Prevision.Ahora.Hour!=claveHora.Hour)Actualizar();
        }
        internal void Actualizar()
        {
            var t=widget.Lectura;
            var p=t.Prevision;
            var ahora=p==null?DateTime.Now:p.Ahora;
            bool cambio=lectura!=t || ahora.Date!=claveHora.Date || ahora.Hour!=claveHora.Hour;
            bool demo=widget.Modo!=null;
            if(ahora.Date!=claveHora.Date)dia=0;
            claveHora=ahora;lectura=t;
            icono.Dato=t;icono.InvalidateVisual();
            var acento=t.Noche?"26375D":t.Tipo==Cielo.Tormenta?"3B385A":t.Tipo==Cielo.Sol?"433932":t.Tipo==Cielo.Lluvia?"1F4263":"2A3C4E";
            var fondo=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(.12,1)};
            fondo.GradientStops.Add(new GradientStop(((SolidColorBrush)UI.Color(acento)).Color,0));
            fondo.GradientStops.Add(new GradientStop(Color.FromRgb(29,34,44),.47));
            fondo.GradientStops.Add(new GradientStop(Color.FromRgb(23,27,35),1));Background=fondo;
            lugar.Text=demo?"Vista previa":t.Tipo==Cielo.Espera?"Clima":t.Respaldo?Meteo.Ciudad+" · Respaldo":"Ubicación actual";
            grados.Text=t.Tipo==Cielo.Espera?"–°":t.Grados+"°";
            estado.Text=t.Tipo==Cielo.Espera && widget.Error!=null && !widget.Consultando?widget.Error:t.Estado;
            estado.ToolTip=estado.Text;
            Habilitar(recargar,!widget.Consultando&&!demo);
            var hoyDatos=p==null?new List<HoraClima>():p.Dia(ahora);
            var luego=p==null?new List<HoraClima>():p.Dia(ahora.AddDays(1));
            Habilitar(manana,luego.Count>0);
            if(!manana.IsEnabled)dia=0;
            horas=dia==0?hoyDatos:luego;
            extremos.Text=hoyDatos.Count==0?"": "Máx. "+hoyDatos.OrderByDescending(a=>a.Valor).First().Estado.Grados+"°    Mín. "+hoyDatos.OrderBy(a=>a.Valor).First().Estado.Grados+"°";
            fecha.Text=horas.Count>0?ahora.AddDays(dia).ToString("ddd d MMM",CultureInfo.GetCultureInfo("es-AR")).Replace(".",""):"";
            bool espera=widget.Consultando || (t.Tipo==Cielo.Espera && widget.Error==null);
            vacio.Text=horas.Count>0?"":espera?"Consultando el pronóstico…":widget.Error!=null?
                "Se reintentará automáticamente.":"Sin datos por hora. Probá actualizar.";
            fuente.Text=demo?"Datos de ejemplo":espera?"Actualizando…":widget.Error!=null?
                (t.Tipo==Cielo.Espera?"Pendiente de actualización": "Último dato · "+t.Actualizado.ToString("dd/MM HH:mm")):"Actualizado a las "+t.Actualizado.ToString("HH:mm");
            fuente.ToolTip=widget.Error;
            if(widget.Error!=null)fuente.Foreground=UI.Color("FFCB8C");else fuente.Foreground=UI.Suave;
            if(cambio || inicio<0)inicio=dia==0?Pronostico.Inicio(horas,ahora,cantidad):0;
            Desplazar(0);
        }
    }
}
