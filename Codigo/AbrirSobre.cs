// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Globalization;

namespace Bruma {
    // El mismo dibujo sirve para el arrastre directo y la apertura con botón.
    internal sealed class Envoltorio:FrameworkElement {
        internal const double Final=1.58;
        internal double T,Rotura,Desde;
        internal int Premio=-1,Lado=1;
        internal bool Disponible;
        internal Action<int,double> Confirmar;
        double inicio;
        internal Envoltorio(){
            Width=730;Height=388;ClipToBounds=true;
            AutomationProperties.SetName(this,"Sobre de Bruma. Deslizá sobre el borde de arriba para abrirlo.");
            MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
                var p=e.GetPosition(this);
                if(!Disponible||Premio>=0||!Tira(p))return;
                inicio=p.X;Lado=inicio>212?-1:1;Rotura=0;CaptureMouse();e.Handled=true;
            };
            MouseMove+=delegate(object o,MouseEventArgs e){
                var p=e.GetPosition(this);
                Cursor=Disponible&&Premio<0&&(IsMouseCaptured||Tira(p))?Cursors.Hand:Cursors.Arrow;
                if(IsMouseCaptured)Mover(p.X);
            };
            MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){
                if(!IsMouseCaptured)return;
                e.Handled=true;Mover(e.GetPosition(this).X);
                if(IsMouseCaptured)ReleaseMouseCapture();
            };
            LostMouseCapture+=delegate{Rotura=0;InvalidateVisual();};
        }
        static bool Tira(Point p){return p.X>=68&&p.X<=350&&p.Y>=47&&p.Y<130;}
        internal static double Cortar(double origen,double x,int sentido){
            return L((x-origen)*sentido/Math.Max(70,(212-origen)*sentido+78));
        }
        void Mover(double x){
            Rotura=Cortar(inicio,x,Lado);InvalidateVisual();
            if(Rotura<1||Confirmar==null)return;
            ReleaseMouseCapture();Confirmar(Lado,1);
        }
        static double L(double x){return Math.Max(0,Math.Min(1,x));}
        static double S(double x){x=L(x);return x*x*(3-2*x);}
        static LinearGradientBrush Degrade(double angulo,params string[] colores){
            var b=new LinearGradientBrush();double a=angulo*Math.PI/180;
            b.StartPoint=new Point(.5-.5*Math.Cos(a),.5-.5*Math.Sin(a));
            b.EndPoint=new Point(1-b.StartPoint.X,1-b.StartPoint.Y);
            for(int j=0;j<colores.Length;j++)b.GradientStops.Add(new GradientStop(D.C(colores[j]),j/(double)(colores.Length-1)));
            b.Freeze();return b;
        }
        static RadialGradientBrush Halo(string color){
            var c=D.C(color);var d=c;d.A=0;var h=new RadialGradientBrush(c,d);h.Freeze();return h;
        }
        static readonly Brush cielo=Degrade(78,"11162D","242A50","17203C");
        static readonly Brush lamina=Degrade(23,"5265AC","91E8E5","FAEAC9","FEAADD","907AD6","82DBED","FDCAA2");
        static readonly Brush plata=Degrade(3,"716DB4","BAE1FA","E4FBEE","AFC4E1","F2E5FB","E2B1CD","8577C0");
        static readonly Brush noche=Degrade(84,"211F59","4358AB","7D6CC3","F19DAE");
        static readonly Brush reflejo=Degrade(18,"00FFFFFF","00FFFFFF","4BFFFFFF","00FFFFFF","00FFFFFF");
        static readonly Brush brillo=Halo("8A88BAFF");
        static readonly Brush[] halos={Halo("9671E7CC"),Halo("B0CC98FF"),Halo("CEF6B750")};
        static void Letra(Pincel b,string texto,double tam,double centro,double y,string tono,bool titulo=false){
            var fuente=new Typeface(new FontFamily(titulo?"Georgia":"Segoe UI Semibold"),FontStyles.Normal,titulo?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal);
            var l=new FormattedText(texto,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,fuente,tam,Pincel.B(tono),1);
            b.d.DrawText(l,new Point(centro-l.Width*.5,y));
        }
        static void Pliegues(Pincel b,double y){
            b.d.DrawRectangle(plata,null,new Rect(-87,y,174,14));
            for(int i=-86;i<87;i+=4){
                b.Linea(i,y+2,i,y+12,"52503176",1.1);b.Linea(i+1.2,y+1,i+1.2,y+12,"AFFFFFFF",1);
            }
            b.Linea(-86,y+1,86,y+1,"B1EDF7FF",.75);
            b.Linea(-86,y+13,86,y+13,"8D52438F",.8);
        }
        static void Fuelle(Pincel b,double tiempo){
            b.d.DrawRectangle(lamina,null,new Rect(-87,-93,174,212));
            b.d.DrawRectangle(noche,null,new Rect(-82,-92,164,205));
            b.Clip("M-82 -92H82V112H-82Z");
            for(int i=0;i<44;i++){
                double x=(43*i)%164-82,y=i*21%165-89;
                if(i%6==0)b.Luz(x,y,.45,"E5F9FF");else b.E(x,y,.85,.9,"C7E5FF");
            }
            b.E(-4,18,63,63,"FFDEA2","FFF0C1",2.1);
            b.E(-11,14,52,58,"FFD0A2");
            b.Forma("M-83 28 Q-50 10 -18 45 Q24 5 86 33 V114 H-83Z","F9CCBA",null);
            b.Forma("M-86 49 Q-45 20 -13 54 Q13 63 41 35 Q69 14 85 27 V110 H-86Z","BC91D5",null);
            b.Mover(-50,-37,.55,-5);Baile.Quieto.Dibujar(b,0,false,-1,26);b.Fin();
            b.Mover(2,-25,.55,-10);b.Accesorio(18);b.Fin();
            b.Forma("M-84 47 Q-62 36 -50 57 Q-20 46 -9 65 Q15 48 41 58 Q64 37 86 44 V114 H-86Z","575394",null);
            b.Forma("M-84 61 Q-57 43 -41 74 Q-9 88 22 66 Q52 47 84 70 V114 H-86Z","292963",null);
            b.Luz(-55,14,.79,"FFFBB2");b.Luz(55,-12,.78,"D4FFFF");b.Luz(30,44,.52);
            b.Luz(-44,82,.50,"88F4F4");b.Luz(44,82,.5,"88F4F4");
            Letra(b,"BRUMA",27,0,-86,"FFF8D9",true);
            Letra(b,"Dulces sueños",16,0,60,"FFF7DC",true);
            Letra(b,"S E R I E   0 1",8.5,0,88,"BFEEFF");
            double x0=395*((tiempo*.34)%1)-275;
            b.d.DrawRectangle(reflejo,null,new Rect(x0,-94,140,205));b.Fin();
            b.Linea(-81,-91,-81,110,"A6FFFFFF",1);b.Linea(80,-91,80,110,"76593BA0",2);
            Pliegues(b,105);
        }
        static void Tapa(Pincel b){
            b.d.DrawRectangle(lamina,null,new Rect(-87,-119,174,27));
            Pliegues(b,-119);
            b.Linea(-87,-93,87,-93,"73544F85",1.3);
        }
        internal void Pintar(Pincel b){
            bool abierto=Premio>=0;
            double t=abierto?T:0,parte=abierto?Desde+(1-Desde)*S(t/.27):Rotura;
            double arranque=Desde>0?.025:.27;
            double tira=L((t-arranque)/.55),cae=L((t-arranque-.09)/.56);
            double aparece=L((t-arranque-.24)/.56),onda=L((t-arranque-.21)/1.01);
            double brilloCorte=Math.Sin(Math.PI*L((t-arranque)/.45));
            int rareza=abierto?Armario.Tipo[Premio]:0;
            b.d.DrawRectangle(cielo,null,new Rect(0,0,730,388));
            b.Mover(365,172);
            b.d.DrawEllipse(brillo,null,new Point(0,0),310,260);
            if(abierto){
                b.Alfa(S(aparece*2));b.d.DrawEllipse(halos[rareza],null,new Point(0,5),330,253);b.Fin();
            }
            for(int i=0;i<82;i++){
                double a=i*2.4,r=100+(i*57%297);
                double x=r*Math.Cos(a),y=r*.7*Math.Sin(a);
                b.Alfa(.40+.28*Math.Sin(i+T*2.1));
                if(i%5==0)b.Luz(x,y,.27+i%4*.125,"FFEACD");else b.E(x,y,1.1,1.1,"C0D7FF");b.Fin();
            }
            if(aparece>0){
                b.Alfa(Math.Min(1,aparece*3));
                for(int i=0;i<20;i++){
                    b.Mover(0,-14,1,i*18+T*5);
                    b.Forma("M-3 38 L-22 219 30 240 3 38Z","0CFFEFEC",null);b.Fin();
                }
                b.Fin();
            }
            if(aparece>0){
                double a=aparece-1,h=1+2.45*a*a*a+1.45*a*a;
                b.Alfa(L(aparece*4));b.Mover(0,-17+28*(1-aparece)+2*Math.Sin(T*3),h,-20*(1-aparece));
                if(Premio>=Armario.Animal){
                    b.Mover(-96,-92,1.08);Baile.Quieto.Dibujar(b,0,false,Premio);b.Fin();
                }else if(Premio>=Armario.Traje){
                    b.Mover(-96,-92,1.08);Baile.Quieto.Dibujar(b,0,false,-1,Premio);b.Fin();
                }else{
                    b.Mover(0,0,2.03);b.Accesorio(Premio);b.Fin();
                }
                b.Luz(-91,23,.94,"FFEFC2");b.Luz(80,-23,.7,"FFFFFF");b.Fin();b.Fin();
            }
            if(cae<1){
                double centro=1-S((t-arranque)/.45);
                b.Mover(-153*centro,20*centro+(abierto?0:Math.Sin(T*2)*1.8),1+.14*centro);
                b.Mover(0,285*cae*cae,1,-11*cae*Lado);
                Fuelle(b,abierto?0:T);b.Fin();
                if(tira<1){
                    b.Mover(Lado*195*tira,-119*tira-21*Math.Sin(tira*Math.PI),1,38*Lado*tira);
                    Tapa(b);b.Fin();
                }
                if(tira==0){
                    b.Mover(0,-93,Lado,0,1);
                    for(int j=-85;j<85;j+=9)b.Linea(j,0,j+4,0,"FFEFFF",1.3);
                    double x=-87+174*parte;
                    if(parte>0){
                        b.Linea(-87,0,x,0,"16153F",6);b.Linea(-87,-1,x,-1,"CAFAFF",2.4);
                        b.Luz(x,0,1.25,"FFFEEE");
                        for(int j=0;j<9;j++)b.Luz(x-j*3,10*Math.Sin(j*3+T*16),.23,"FFFFAA");
                    }else if(Disponible){
                        b.Mover(-103+4*Math.Sin(T*5),0);
                        b.Forma("M-10 -5L-4 0 -10 5 M-3 -5L3 0 -3 5",null,"DAFFFF",2.7);b.Fin();
                    }
                    b.Fin();
                }
                b.Fin();
            }
            if(brilloCorte>.001){
                b.Mover(-153*(1-S((t-arranque)/.45)),0);b.Alfa(brilloCorte);b.d.DrawEllipse(brillo,null,new Point(0,-91),225,60);
                b.d.DrawEllipse(brillo,null,new Point(0,-92),140,5);b.Fin();b.Fin();
            }
            if(onda>0&&onda<1)for(int i=0;i<48;i++){
                double p=i*2.4,r=60+(1-Math.Pow(1-onda,3))*(76+13*(i%12));
                double xx=r*Math.Sin(p),yy=r*Math.Cos(p)*.8-32+97*onda*onda;
                b.Alfa(Math.Sin(onda*Math.PI));b.Mover(xx,yy,1,i*61+onda*330);
                string color=i%3==0?"FFFADE":i%3==1?"FFB9BC":Armario.Tono[rareza];
                if(i%5==0)b.Luz(0,0,.74,color);else b.Caja(-2,-4,4,8,1,color);b.Fin();b.Fin();
            }
            b.Fin();
        }
        protected override void OnRender(DrawingContext dc){Pintar(new Pincel(dc));}
    }
    internal sealed partial class Refugio {
        readonly Canvas capa=new Canvas{Width=730,Height=388,Clip=new RectangleGeometry(new Rect(0,0,730,388),16,16)};
        int seccion=4,grupo;
        bool detalle;
        double desde;
        int lado=1;
        static readonly Brush hielo=D.B("F6FAFF"),cieloTexto=D.B("BBCFEF");
        static Border Accion(string titulo,Action accion,double ancho,bool resaltar=false){
            var b=new Border{Width=ancho,Height=33,CornerRadius=new CornerRadius(14),Child=Texto(titulo,13,resaltar?D.B("172C4D"):hielo,true,23)};
            D.Pulsable(b,titulo,accion,D.B(resaltar?"A9EBDE":"3D4872"),D.B(resaltar?"F8D994":"55638E"));
            return b;
        }
        void Centro(string texto,int y,double size,Brush color,bool fuerte=false){
            var label=Texto(texto,size,color,fuerte,size+12);label.Width=456;label.IsHitTestVisible=false;
            Poner(capa,label,137,y);
        }
        internal void Abrir(){Abrir(1,0);}
        void Abrir(int sentido,double corte){
            if(pagina!=1||detalle||animando||premio>=0||casa.Datos.Sobres<=0)return;
            lado=sentido;desde=corte;
            premio=casa.Sobre();
            if(premio>=0){animando=true;momento=reloj.Elapsed.TotalSeconds;}
            Pintar();
        }
        internal void Probabilidades(int g){
            if(pagina!=1||premio>=0||animando)return;
            grupo=g;detalle=true;Pintar();
        }
        void Tabla(Crianza d,Reparto r){
            capa.Background=D.B("18203C");
            Poner(capa,Accion("‹   Sobres",delegate{detalle=false;Pintar();},105),16,14);
            Centro("Probabilidades del próximo sobre",15,17,hielo,true);
            Poner(capa,Texto("Sin repetidos",12.5,cieloTexto,true,30),614,15);
            for(int i=0;i<3;i++){
                int g=i;
                Poner(capa,Accion(Reparto.Grupos[g]+"    "+Reparto.Mostrar(r.PorGrupo(g)),()=>Probabilidades(g),209,grupo==g),41+220*g,60);
            }
            var panel=new StackPanel();
            var opciones=Enumerable.Range(0,Armario.Pieza.Length).Where(i=>Armario.Grupo(i)==grupo&&r.PorPieza(i)>0).ToList();
            foreach(int n in opciones){
                var fila=new DockPanel{Height=40,Margin=new Thickness(6,0,16,0)};
                D.Add(fila,new Vineta(n,50,38){Margin=new Thickness(0,0,12,0)},Dock.Left);
                D.Add(fila,Texto(Reparto.Mostrar(r.PorPieza(n)),14,hielo,true,26),Dock.Right);
                var rareza=Texto(Armario.Rareza[Armario.Tipo[n]],12,D.B(Armario.Tono[Armario.Tipo[n]]),true,23);
                rareza.Width=125;rareza.Margin=new Thickness(0,0,37,0);D.Add(fila,rareza,Dock.Right);
                var nombre=Texto(Armario.Pieza[n],14,hielo,true,25);nombre.TextAlignment=TextAlignment.Left;
                fila.Children.Add(nombre);
                panel.Children.Add(new Border{BorderBrush=D.B("394365"),BorderThickness=new Thickness(0,0,0,1),Child=fila});
            }
            if(opciones.Count==0)panel.Children.Add(Texto("Completaste esta categoría",15,hielo,true,92));
            var lista=new ScrollViewer{Width=650,Height=214,Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Background=D.B("232E50")};
            Poner(capa,lista,40,105);
            Centro("Un premio por sobre. Los que ya tenés salen del sorteo.",323,12.8,hielo);
            Centro("Al completar un grupo, su porcentaje se reparte entre los demás.",346,12,cieloTexto);
        }
        void Sobres(){
            var d=casa.Datos;
            var r=new Reparto(d);
            if(detalle){Tabla(d,r);return;}
            capa.Background=Brushes.Transparent;
            bolsa=new Envoltorio{Premio=premio,T=reloj.Elapsed.TotalSeconds-momento,Desde=desde,Lado=lado,Disponible=d.Sobres>0&&premio<0};
            bolsa.Confirmar=Abrir;Poner(capa,bolsa,0,0);
            if(animando)return;
            Poner(capa,Accion("‹   Cuaderno",()=>Ir(5),114),17,16);
            if(premio>=0){
                int n=premio,g=Armario.Grupo(n);
                Centro(new[]{"Nuevo accesorio","Nuevo traje","Nueva mascota"}[g],12,16,hielo,true);
                Centro(Armario.Pieza[n],241,24,hielo,true);
                var sello=new Border{Width=194,Height=26,CornerRadius=new CornerRadius(13),Background=D.B("252140"),
                    Child=Texto(casa.Fallo?"No se pudo equipar":Armario.Rareza[Armario.Tipo[n]]+"   ·   "+Armario.Sitios[Armario.Sitio(n)],13,D.B(Armario.Tono[Armario.Tipo[n]]),true,20)};
                Poner(capa,sello,268,282);
                Poner(capa,Accion(g==2?"Elegir mascota":"Equipar",delegate{
                    if(casa.Datos.Puestos.Contains(n)||casa.Equipar(n)){gato.Tocar();seccion=Armario.Sitio(n);Ir(2);}else Pintar();
                },160,true),198,327);
                Poner(capa,Accion(d.Sobres>0?"Ver otro sobre":"Guardar",()=>Ir(1),160),372,327);
                return;
            }
            Poner(capa,Accion("Probabilidades",()=>Probabilidades(0),137),575,16);
            Centro(d.Completa?"Colección completa":d.Sobres==1?"1 sobre disponible":d.Sobres+" sobres disponibles",16,14,hielo,true);
            Poner(capa,Texto("S E R I E   0 1",11,D.B("AFF3DD"),true,18),399,73);
            var titulo=Titulo("Dulces sueños",28);titulo.Width=245;titulo.Foreground=hielo;titulo.Height=37;titulo.TextAlignment=TextAlignment.Left;Poner(capa,titulo,398,92);
            string dato=d.Piezas.Count+" de "+Armario.Pieza.Length+" premios   ·   Sin repetidos";
            Poner(capa,Texto(dato,13,cieloTexto,false,23),399,131);
            for(int j=0;j<3;j++){
                int i=j;
                var fila=new DockPanel{Width=221,Height=28,Margin=new Thickness(8,0,8,0)};
                D.Add(fila,new Border{Width=8,Height=8,CornerRadius=new CornerRadius(4),Background=D.B(Armario.Tono[i]),Margin=new Thickness(0,0,10,0)},Dock.Left);
                D.Add(fila,Texto(Reparto.Mostrar(r.PorGrupo(i)),14,hielo,true,24),Dock.Right);
                var label=Texto(Reparto.Grupos[i],14,hielo,false,23);label.TextAlignment=TextAlignment.Left;fila.Children.Add(label);
                var tex=new Border{Child=fila,CornerRadius=new CornerRadius(8),ToolTip="Ver probabilidades por premio"};
                D.Pulsable(tex,Reparto.Grupos[i],()=>Probabilidades(i),Brushes.Transparent,D.B("434D76"));
                Poner(capa,tex,391,163+31*i);
            }
            if(d.Completa||d.Sobres==0){
                var falta=TimeSpan.FromTicks(Math.Max(0,d.SobreUtc+Crianza.Espera-DateTime.UtcNow.Ticks));
                string texto=d.Completa?"¡Completaste la colección!":string.Format("Próximo en {0} h {1:00} min",falta.Hours,falta.Minutes);
                Poner(capa,Texto(texto,13.5,hielo,true,23),399,265);
                Poner(capa,Accion("Ver armario",()=>Ir(2),222,true),399,297);return;
            }
            var boton=Accion("Abrir sobre",Abrir,222,true);boton.Height=39;Poner(capa,boton,399,274);
            var nota=Texto(casa.Fallo?"No se pudo guardar. Conservás tu sobre.":"Deslizá sobre la tira para abrir",12.5,hielo,false,22);nota.Width=295;
            Poner(capa,nota,64,337);
        }
        void Ropa(){
            var d=casa.Datos;var r=new Reparto(d);
            var tabs=new StackPanel{Orientation=Orientation.Horizontal,Height=30,HorizontalAlignment=HorizontalAlignment.Center};
            foreach(int j in new[]{4,3,0,1,2}){
                int s=j;
                string texto=Armario.Sitios[s];
                var tab=new Border{Height=27,CornerRadius=new CornerRadius(8),Padding=new Thickness(5,0,5,0),Child=Texto(texto,11.5,s==seccion?Claro:Tinta,true,19)};
                D.Pulsable(tab,texto,delegate{seccion=s;mensaje=null;Pintar();},s==seccion?Verde:Brushes.Transparent,s==seccion?D.B("20604B"):D.B("EDD8BF"));
                tabs.Children.Add(tab);
            }
            contenido.Children.Add(tabs);
            var entradas=Enumerable.Range(0,Armario.Pieza.Length).Where(i=>Armario.Sitio(i)==seccion).ToList();
            if(seccion==4)entradas.Insert(0,-1);
            int columnas=entradas.Count>10?5:3;
            var lista=new UniformGrid{Columns=columnas,Rows=(entradas.Count+columnas-1)/columnas,Height=153,Margin=new Thickness(0,6,0,0)};
            foreach(int j in entradas){
                int n=j;bool tiene=n==-1||d.Piezas.Contains(n),puesto=d.Puestos[seccion]==n;
                double tam=columnas==5?44:76;
                var imagen=new Vineta(n,tam,tam*.79){Opacity=tiene?1:.55};
                var panel=new Grid();panel.Children.Add(imagen);
                if(puesto||!tiene){
                    var tilde=Texto(puesto?"✓":"·",11,puesto?Claro:Tinta,true,15);tilde.Width=15;
                    var sello=new Border{Background=puesto?Verde:D.B("E8C79B"),Height=15,Width=15,CornerRadius=new CornerRadius(8),Child=tilde,
                        HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom};
                    if(!tiene){
                        var icono=new Viewbox{Width=9,Height=10,Child=new System.Windows.Shapes.Path{Data=Geometry.Parse("M2 5V3 A3 3 0 0 1 8 3V5 M1 5H9V11H1Z M5 7V9"),Stroke=Tinta,StrokeThickness=1.4}};
                        sello.Child=icono;
                    }
                    panel.Children.Add(sello);
                }
                var b=new Border{Child=panel,CornerRadius=new CornerRadius(11),Margin=new Thickness(2),
                    BorderBrush=puesto?Verde:n<0?D.B("E4BD87"):tiene?D.B(Armario.Tono[Armario.Tipo[n]]):D.B("ECDCC3"),BorderThickness=new Thickness(puesto?2:1)};
                string nombre=n<0?"Mochi · Perrito":Armario.Pieza[n];
                string dato=!tiene?Reparto.Mostrar(r.PorPieza(n))+" por sobre":puesto?"En uso":n<0?"Inicial":Armario.Rareza[Armario.Tipo[n]];
                b.ToolTip=nombre+" · "+dato;
                b.MouseEnter+=delegate{if(tiene&&!escena.Jugando){escena.Prueba=n;escena.InvalidateVisual();}};
                b.MouseLeave+=delegate{if(escena.Prueba==n){escena.Prueba=-2;escena.InvalidateVisual();}};
                D.Pulsable(b,nombre+" · "+dato,delegate{
                    if(tiene){
                        if(n<0&&puesto)mensaje="Mochi ya está en casa.";
                        else if(casa.Equipar(n<0?d.Puestos[4]:n)){
                            gato.Tocar();
                            mensaje=n<0||puesto&&seccion==4?"¡Volvió Mochi!":(puesto?"Guardaste ":"Elegiste ")+Armario.Nombre(n);
                        }else mensaje="No se pudo guardar.";
                    }else mensaje=nombre+" · "+dato;
                    Pintar();
                },D.B(puesto?"D7EEE0":tiene?"FAEDD7":"F3ECDD"),D.B("F9D6A7"));
                lista.Children.Add(b);
            }
            contenido.Children.Add(lista);
            Nota(mensaje??(seccion==4?"Pasá el mouse para conocerlos. Elegí con un clic entre los que ya tenés.":"Pasá el mouse para probar. Un clic pone o quita lo que ya tenés."),43);
        }
    }
}
