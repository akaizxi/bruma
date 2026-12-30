// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Automation;
using System.Windows.Media.Effects;
using System.Collections.Generic;
using System.Globalization;

namespace Bruma{
    internal sealed class Historia:FrameworkElement{
        readonly List<double> datos=new List<double>();
        readonly Color color;
        internal Historia(string tono){color=D.C(tono);Height=31;Margin=new Thickness(1,3,1,0);}
        internal void Sumar(int? n){
            datos.Add(n.HasValue?n.Value:-1);if(datos.Count>36)datos.RemoveAt(0);InvalidateVisual();
        }
        protected override void OnRender(DrawingContext dc){
            double w=ActualWidth-5,h=ActualHeight-4;if(w<5)return;
            var solido=new SolidColorBrush(color);
            var degradado=new LinearGradientBrush(Color.FromArgb(98,color.R,color.G,color.B),Color.FromArgb(0,color.R,color.G,color.B),90);
            dc.DrawLine(new Pen(D.B("22FFFFFF"),1),new Point(0,h+2),new Point(w+5,h+2));
            var pts=new List<Point>();
            for(int i=0;i<=datos.Count;i++){
                if(i<datos.Count&&datos[i]>=0){
                    var p=new Point(2+w*(36-datos.Count+i)/35.0,2+h*(1-datos[i]/100.0));
                    pts.Add(p);if(i==datos.Count-1)dc.DrawEllipse(solido,null,p,2.4,2.4);
                }else if(pts.Count>0){
                    var trazo=new StreamGeometry();
                    using(var s=trazo.Open()){
                        s.BeginFigure(new Point(pts[0].X,h+2),true,false);
                        s.LineTo(pts[0],false,false);
                        s.PolyLineTo(pts.Skip(1).ToList(),true,true);
                        s.LineTo(new Point(pts.Last().X,h+2),false,false);
                    }
                    dc.DrawGeometry(degradado,new Pen(solido,1.65){LineJoin=PenLineJoin.Round},trazo);pts.Clear();
                }
            }
        }
    }
    internal sealed class Tarjeta:Border{
        internal const int Ancho=344;
        internal static readonly string[] Signos={"pulso","carga","wifi"};
        internal static readonly string[] Acentos={"ABACFF","6BE2AE","6CD4FD"};
        internal static readonly string[] Titulos={"Rendimiento","Periféricos","Red y Wi-Fi"};
        readonly int tipo;
        readonly bool demo;
        readonly StackPanel cuerpo=new StackPanel();
        readonly TextBlock cabDato=D.Texto("",12,D.Sec,true);
        readonly TextBlock[] valores=new TextBlock[3];
        readonly Historia[] graficas=new Historia[3];
        TextBlock espacio,temp,trafico,uso,estado,probar,detalleEnlace;
        readonly Border equipo=new Border();bool? wifi;
        Grid bandas;
        StackPanel filas,detalle;
        ToolTip emergente;
        internal Border Resumen;
        internal Action Solicitar;
        internal FrameworkElement Asa;
        internal Tarjeta(int id,bool ejemplo=false){
            tipo=id;demo=ejemplo;
            Width=Ancho;CornerRadius=new CornerRadius(21);BorderBrush=D.B("405C718B");BorderThickness=new Thickness(1);
            SnapsToDevicePixels=true;Padding=new Thickness(17,14,17,15);Child=cuerpo;
            var cab=new DockPanel{Height=24,Margin=new Thickness(0,0,0,13)};Asa=cab;
            var ico=D.Icono(Signos[id],21,D.B(Acentos[id]));ico.Margin=new Thickness(0,0,8,0);equipo.Child=ico;D.Add(cab,equipo,Dock.Left);
            cabDato.MaxWidth=152;D.Add(cab,cabDato,Dock.Right);
            cab.Children.Add(D.Texto(Titulos[id],16,D.Blanco,true));cuerpo.Children.Add(cab);
            if(id==0)Rendimiento();else if(id==1)Baterias();else Red();
            Fondo(96);if(ejemplo)Ejemplo();
        }
        internal void Fondo(int nivel){
            var fondo=new LinearGradientBrush(D.C("202939"),D.C("111822"),63);
            fondo.GradientStops.Add(new GradientStop(D.C("18212F"),.6));
            fondo.Opacity=nivel/100d;Background=fondo;
        }
        internal static string Cantidad(double bytes,bool tasa=false){
            if(bytes<0)return "—";
            string[] u={"B","KB","MB","GB","TB"};int i=0;
            while(bytes>=1000&&i<4){bytes/=1000;i++;}
            return bytes.ToString(i==0||bytes>=100?"0":bytes>=10?"0.#":"0.##",CultureInfo.GetCultureInfo("es-AR"))+" "+u[i]+(tasa?"/s":"");
        }
        static string P(int? n){return n.HasValue?n+" %":"—";}
        static Grid Columnas(int n){var g=new Grid();for(int i=0;i<n;i++)g.ColumnDefinitions.Add(new ColumnDefinition());return g;}
        static Border Franja(){return new Border{Height=1,Background=D.B("323F50"),Margin=new Thickness(0,11,0,9)};}
        void Rendimiento(){
            cabDato.Text=Idioma.T("Leyendo…");
            var g=Columnas(3);cuerpo.Children.Add(g);
            string[] nombres={"CPU","RAM","GPU"},paleta={"73D7FF","61E2B5","B69CFF"};
            for(int i=0;i<3;i++){
                var c=new StackPanel();c.Children.Add(D.Texto(nombres[i],11.5,D.B(paleta[i]),true));
                c.Children.Add(valores[i]=D.Texto("—",21,D.Blanco,true));c.Children.Add(graficas[i]=new Historia(paleta[i]));
                D.Col(g,new Border{Child=c,Background=D.B("0DDAE8FF"),CornerRadius=new CornerRadius(12),Margin=new Thickness(i==0?0:3,0,i==2?0:3,0),Padding=new Thickness(10,7,10,7)},i);
            }
            var disco=new DockPanel{Height=29,Margin=new Thickness(0,7,0,0)};
            D.Add(disco,temp=D.Texto("—",12.5,D.Blanco,true),Dock.Right);
            disco.Children.Add(espacio=D.Texto("Disco",12.5,D.Sec));cuerpo.Children.Add(disco);
            var linea=new DockPanel{Height=23};
            D.Add(linea,trafico=D.Texto("—",12.5,D.Blanco,true),Dock.Right);
            linea.Children.Add(D.Texto("Red",12.5,D.Sec));cuerpo.Children.Add(linea);
        }
        internal void Medir(MuestraRendimiento m,bool registrar=true){
            cabDato.Text=demo?Idioma.T("Ejemplo"):DateTime.Now.ToString("HH:mm:ss");
            int?[] v={m.Cpu,m.Memoria,m.Gpu};
            for(int i=0;i<3;i++){valores[i].Text=P(v[i]);if(registrar)graficas[i].Sumar(v[i]);}
            valores[0].ToolTip=m.TemperaturaCpu.HasValue?m.TemperaturaCpu+" °C":"Uso total de CPU";
            valores[2].ToolTip=(m.TemperaturaGpu.HasValue?m.TemperaturaGpu+" °C · ":"")+(m.VramUsadaMb.HasValue?Math.Round(m.VramUsadaMb.Value)+" MB de VRAM en uso":"Uso de GPU");
            espacio.Text=Idioma.T("Disco")+" "+m.UnidadDisco+(m.EspacioLibreBytes.HasValue?"   ·   "+Cantidad(m.EspacioLibreBytes.Value)+" "+Idioma.T("libres"):"");
            temp.Text=m.TemperaturaDisco.HasValue?m.TemperaturaDisco+" °C":Idioma.T("Sin sensor");
            temp.ToolTip="Temperatura más alta informada por los discos";
            trafico.Text="↓ "+Cantidad(m.Bajada??-1,true)+"     ↑ "+Cantidad(m.Subida??-1,true);
        }
        internal static Color Tono(int p){
            var rojo=D.C("FF6473");var ambar=D.C("FFD164");var verde=D.C("60DFA6");
            var a=p<50?rojo:ambar;var b=p<50?ambar:verde;
            double n=Math.Min(1,Math.Max(0,p<50?(p-20)/30d:(p-50)/45d));
            return Color.FromRgb((byte)(a.R+(b.R-a.R)*n),(byte)(a.G+(b.G-a.G)*n),(byte)(a.B+(b.B-a.B)*n));
        }
        void Baterias(){
            filas=new StackPanel();
            cuerpo.Children.Add(new ScrollViewer{Content=filas,MaxHeight=214,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            Accesorios(null,false);
        }
        static string Tipo(string s){
            s=s.ToLowerInvariant();
            if(new[]{"auric","buds","head","havit","jbl","airpods","earphone","sony wh","soundcore"}.Any(s.Contains))return "audioBT";
            if(new[]{"mouse","mice","ratón","raton","mx master","mx anywhere"}.Any(s.Contains))return "mouseBT";
            if(new[]{"pad","control","dual","xbox","joystick","mando"}.Any(s.Contains))return "mandoBT";
            if(new[]{"teclado","keyboard","mx keys","keychron"}.Any(s.Contains))return "teclasBT";
            return "bluetoothBT";
        }
        internal void Accesorios(IList<BateriaAccesorio> lista,bool fallo){
            filas.Children.Clear();cabDato.Text=demo?Idioma.T("Ejemplo"):lista==null||lista.Count==0?"Bluetooth":Idioma.F("{0} conectados",lista.Count);
            if(lista==null||lista.Count==0){
                var v=D.Texto(lista==null?"Consultando Bluetooth…":fallo?"Bluetooth no disponible":"Sin accesorios conectados",13,D.Sec);
                v.Margin=new Thickness(1,5,0,7);filas.Children.Add(v);return;
            }
            foreach(var a in lista){
                var nivel=a.Porcentaje;var tono=nivel.HasValue?new SolidColorBrush(Tono(nivel.Value)):D.Sec;
                var fila=new DockPanel{Height=52,ToolTip=a.Nombre};
                var ico=new Border{Child=D.Icono(Tipo(a.Nombre),21,D.Blanco),Width=36,Height=36,CornerRadius=new CornerRadius(12),Background=D.B("293649"),Margin=new Thickness(0,0,12,0)};
                D.Add(fila,ico,Dock.Left);
                var carga=D.Texto(nivel.HasValue?P(nivel):"Sin dato",13,tono,true);carga.Width=65;carga.TextAlignment=TextAlignment.Right;D.Add(fila,carga,Dock.Right);
                var interior=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
                var nombre=D.Texto(a.Nombre,13.5,D.Blanco,true);interior.Children.Add(nombre);
                if(nivel.HasValue){
                    if(nivel.Value<=20){
                        var etiqueta=D.Texto(nivel.Value<=10?"Carga crítica":"Batería baja",10.5,tono,true);
                        interior.Children.Add(etiqueta);
                    }
                    var barra=new Grid{Height=5,Margin=new Thickness(0,6,0,1)};var relleno=new Border{Background=tono,CornerRadius=new CornerRadius(3),HorizontalAlignment=HorizontalAlignment.Left};
                    barra.Children.Add(new Border{Background=D.B("344356"),CornerRadius=new CornerRadius(3)});barra.Children.Add(relleno);
                    barra.SizeChanged+=delegate{relleno.Width=barra.ActualWidth*nivel.Value/100.0;};
                    interior.Children.Add(barra);
                }
                fila.Children.Add(interior);filas.Children.Add(fila);
            }
        }
        void Red(){
            var g=Columnas(3);
            string[] labels={"Descarga","Subida","Ping"},iconos={"abajoBT","arribaBT","pulso"},tintas={"73D7FF","61E2B5","B69CFF"};
            for(int i=0;i<3;i++){
                var centro=new StackPanel();
                var l=D.Fila();l.Children.Add(D.Icono(iconos[i],15,D.B(tintas[i])));
                var etiqueta=D.Texto(labels[i],12,D.B(tintas[i]),true);etiqueta.Margin=new Thickness(4,0,0,0);l.Children.Add(etiqueta);centro.Children.Add(l);
                var valor=valores[i]=D.Texto("—",21,D.Blanco,true);valor.Margin=new Thickness(0,2,0,0);centro.Children.Add(valor);
                centro.Children.Add(D.Texto(i==2?"ms":"Mbps",11,D.Sec));
                D.Col(g,new Border{Child=centro,Padding=new Thickness(i==0?0:14,0,0,0),BorderThickness=new Thickness(i==0?0:1,0,0,0),BorderBrush=D.Linea},i);
            }
            cuerpo.Children.Add(g);cuerpo.Children.Add(Franja());
            var datos=new StackPanel();
            var titulo=new DockPanel();
            uso=D.Texto("—",14.5,D.Blanco,true);D.Add(titulo,uso,Dock.Right);
            var fila=D.Fila();fila.Children.Add(D.Texto("Usado hoy",13,D.Blanco,true));
            var iUso=D.Icono("infoBT",15,D.Sec);iUso.Margin=new Thickness(6,1,0,0);fila.Children.Add(iUso);
            titulo.Children.Add(fila);datos.Children.Add(titulo);
            bandas=new Grid{Height=6,Margin=new Thickness(0,8,0,5)};datos.Children.Add(bandas);
            detalleEnlace=D.Texto("Consultando la red…",11.5,D.Sec);datos.Children.Add(detalleEnlace);
            Resumen=new Border{Child=datos,Padding=new Thickness(4,3,4,4),Margin=new Thickness(-4,-3,-4,5),CornerRadius=new CornerRadius(7)};
            cuerpo.Children.Add(Resumen);
            emergente=new ToolTip{Background=Brushes.Transparent,BorderThickness=new Thickness(),Padding=new Thickness(),HasDropShadow=false,Placement=PlacementMode.Bottom};
            ToolTipService.SetInitialShowDelay(Resumen,120);ToolTipService.SetShowDuration(Resumen,60000);Resumen.ToolTip=emergente;
            D.Pulsable(Resumen,"Ver consumo por categoría",delegate{ActualizarDetalle();detalle.Visibility=detalle.IsVisible?Visibility.Collapsed:Visibility.Visible;Resumen.ToolTip=detalle.Visibility==Visibility.Visible?null:emergente;},
                Brushes.Transparent,D.B("102BCAFF"));
            detalle=new StackPanel{Visibility=Visibility.Collapsed,Margin=new Thickness(0,4,0,11)};cuerpo.Children.Add(detalle);
            var pie=new DockPanel{Height=32};
            probar=D.Texto(demo?Idioma.T("Ejemplo"):"Hacer test",12.5,D.B("142634"),true);probar.HorizontalAlignment=HorizontalAlignment.Center;
            var boton=new Border{Child=probar,Width=106,CornerRadius=new CornerRadius(10)};
            if(demo){boton.Background=D.Campo;probar.Foreground=D.Sec;}
            else D.Pulsable(boton,"Iniciar o cancelar prueba de velocidad",delegate{if(Solicitar!=null)Solicitar();},D.B(Acentos[2]),D.B("AFF0FF"));
            D.Add(pie,boton,Dock.Right);
            estado=D.Texto("Sin prueba",11.7,D.Sec);pie.Children.Add(estado);cuerpo.Children.Add(pie);
        }
        internal static Border Detalle(Consumo u,bool ejemplo=false){
            var panel=new StackPanel();
            var titulo=D.Texto(ejemplo?"Consumo de ejemplo":"Consumo de hoy",14,D.Blanco,true);
            titulo.Margin=new Thickness(0,0,0,5);panel.Children.Add(titulo);
            var v=u.Desglose();
            for(int i=0;i<6;i++){
                var fila=new DockPanel{Height=23};
                D.Add(fila,new Border{Background=D.B(Consumo.Colores[i]),Width=8,Height=8,CornerRadius=new CornerRadius(4),Margin=new Thickness(0,0,8,0)},Dock.Left);
                D.Add(fila,D.Texto(Cantidad(v[i]),12,D.Blanco,true),Dock.Right);
                fila.Children.Add(D.Texto(Consumo.Etiquetas[i],12,D.Sec));panel.Children.Add(fila);
            }
            var texto=D.Texto(ejemplo?"Datos simulados":(u.Completo?(u.SoloPerfil?"Red actual y actividad reciente":"Total de Windows y actividad reciente"):"Acumulado mientras Bruma estuvo activo")+"\nCategorías estimadas · "+(u.Web.Any(n=>n>0)?"Con datos web":"Sin datos del complemento"),10.8,D.Sec);
            texto.TextWrapping=TextWrapping.Wrap;texto.Margin=new Thickness(0,7,0,0);panel.Children.Add(texto);
            return new Border{Child=panel,Background=D.B("141C28"),BorderBrush=D.B("3B5069"),BorderThickness=new Thickness(1),Padding=new Thickness(14,10,14,12),Width=278,CornerRadius=new CornerRadius(15)};
        }
        Consumo consumo;
        string anterior="";
        static string Firma(Consumo u){return u.Total+" "+u.Completo+" "+u.SoloPerfil+" "+string.Join(",",u.Desglose());}
        internal void ConexionActual(Trafico t,PruebaRed r,bool confirmado=false){
            var c=t.Red;var u=consumo=t.Uso;
            if(wifi!=c.Wifi){
                wifi=c.Wifi;
                var ico=D.Icono(c.Wifi?"wifi":"pantalla",21,D.B(Acentos[2]));ico.Margin=new Thickness(0,0,8,0);equipo.Child=ico;
            }
            cabDato.Text=c.Nombre;
            cabDato.ToolTip=(c.Wifi?"Wi-Fi · ":"")+c.Nombre+(c.Wifi&&c.Barras>=0?"  ·  Señal "+c.Barras+"/5":"");
            valores[0].Text=Numero(r.Bajada);valores[1].Text=Numero(r.Subida);valores[2].Text=r.Ping.HasValue?r.Ping.Value.ToString("0"):"—";
            valores[2].ToolTip="Mediana de 5 solicitudes HTTPS a Cloudflare";
            uso.Text=Cantidad(u.Total);
            estado.Text=demo?Idioma.T("Prueba de las 10:24"):r.Activa?Idioma.T(r.Paso):confirmado?"Cloudflare · ≤ 16 MB":string.IsNullOrEmpty(r.Ultima)?Idioma.T("Hasta 16 MB por prueba"):r.Ultima;
            if(!demo)probar.Text=Idioma.T(r.Activa?"Cancelar":confirmado?"Iniciar test":r.Bajada.HasValue?"Repetir test":"Hacer test");
            detalleEnlace.Text="Ahora    ↓ "+Cantidad(t.Rx??-1,true)+"      ↑ "+Cantidad(t.Tx??-1,true);
            string firma=Firma(u);if(firma==anterior)return;anterior=firma;
            bandas.Children.Clear();bandas.ColumnDefinitions.Clear();
            var partes=u.Desglose();
            for(int j=0;j<6;j++){
                var n=partes[j];if(n==0&&!(j==5&&u.Total==0))continue;
                int i=bandas.ColumnDefinitions.Count;
                bandas.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(100*(n/(double)Math.Max(1,u.Total))+(u.Total==0?1:0),GridUnitType.Star)});
                D.Col(bandas,new Border{Background=D.B(Consumo.Colores[j]),Margin=new Thickness(i==0?0:1,0,0,0),CornerRadius=new CornerRadius(3)},i);
            }
            if(emergente.Content==null){
                emergente.Content=Detalle(u,demo);
                Resumen.ToolTipOpening+=delegate{emergente.Content=Detalle(consumo,demo);};
            }
            if(detalle.Visibility==Visibility.Visible)ActualizarDetalle();
            else if(detalle.Children.Count==0)detalle.Children.Add(Detalle(u,demo));
        }
        internal void ActualizarDetalle(){if(consumo!=null){detalle.Children.Clear();detalle.Children.Add(Detalle(consumo,demo));}}
        static string Numero(double? n){return n.HasValue?n.Value.ToString(n.Value>=1000?"0":"0.#",CultureInfo.GetCultureInfo("es-AR")):"—";}
        internal static Consumo EjemploUso(){return new Consumo{Entrada=6150000000,Salida=270000000,Pruebas=15500000,Web=new long[]{2980000000,1870000000,483000000,685000000},Completo=true};}
        void Ejemplo(){
            if(tipo==0){
                int[] curva={15,20,22,17,28,25,20,20,46,42,30,27,24,27,23,31,25,19,20,24,17,21,44,54,68,50,47,37,38,22,28,25,30,32,29,26};
                for(int j=0;j<36;j++)Medir(new MuestraRendimiento{Cpu=curva[j],Memoria=53+curva[(j+12)%36]/4,Gpu=curva[(j+14)%36],TemperaturaDisco=39,EspacioLibreBytes=214000000000,UnidadDisco="C:",Bajada=7840000,Subida=328000});
            }else if(tipo==1)Accesorios(new[]{new BateriaAccesorio{Nombre="Havit Space NH01T",Porcentaje=94},new BateriaAccesorio{Nombre="Mouse Bluetooth",Porcentaje=50},new BateriaAccesorio{Nombre="Control Xbox",Porcentaje=12}},false);
            else using(var prueba=new PruebaRed{Bajada=486.2,Subida=95.4,Ping=14})ConexionActual(new Trafico{Red=new Conexion{Wifi=true,Conectado=true,Nombre="Casa 5 GHz",Barras=5},Rx=7840000,Tx=328000,Uso=EjemploUso()},prueba);
        }
        internal static FrameworkElement Escaparate(bool abierto){
            var panel=new StackPanel{Margin=new Thickness(24,21,24,25)};
            var titulo=new DockPanel{Margin=new Thickness(3,0,3,17)};
            D.Add(titulo,D.Texto("Datos de ejemplo",13,D.Sec),Dock.Right);
            titulo.Children.Add(D.Texto("Bruma   /   Widgets",21,D.Blanco,true));panel.Children.Add(titulo);
            var grupo=D.Fila();grupo.VerticalAlignment=VerticalAlignment.Top;
            var izquierda=new StackPanel{VerticalAlignment=VerticalAlignment.Top};grupo.Children.Add(izquierda);
            for(int i=0;i<3;i++){
                var tarjeta=new Tarjeta(i,true){VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(i==2?15:0,i==1?21:0,0,0)};
                if(abierto&&i==2){tarjeta.detalle.Visibility=Visibility.Visible;tarjeta.Resumen.ToolTip=null;}
                if(i==2)grupo.Children.Add(tarjeta);else izquierda.Children.Add(tarjeta);
            }
            panel.Children.Add(grupo);
            return new Border{Background=new LinearGradientBrush(D.C("233B52"),D.C("222039"),23),Child=panel};
        }
        internal static void Demostrar(){
            var app=new Application();var area=SystemParameters.WorkArea;
            var w=new Window{Title="Bruma · Vista de ejemplo",WindowStartupLocation=WindowStartupLocation.CenterScreen,Width=Math.Min(775,area.Width-18),Height=Math.Min(635,area.Height-24),
                Background=D.Base,Content=new Viewbox{Child=Escaparate(true),StretchDirection=StretchDirection.DownOnly,VerticalAlignment=VerticalAlignment.Top}};
            w.KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Escape)w.Close();};app.Run(w);
        }
    }
}
