// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;

namespace Bruma {
    internal class Vineta : FrameworkElement {
        readonly int id;
        readonly bool plato;
        internal Vineta(int n,double w,double h,bool comida=false){id=n;plato=comida;Width=w;Height=h;IsHitTestVisible=false;}
        protected override void OnRender(DrawingContext dc){
            var b=new Pincel(dc);b.Mover(Width/2,Height/2,Math.Min(Width/82,Height/67));
            if(plato)b.Comida(id);else if(id==-1){b.Mover(-36,-35,.40);Baile.Quieto.Dibujar(b);b.Fin();}else b.Accesorio(id);b.Fin();
        }
    }
    internal sealed partial class Refugio : Border {
        readonly Canvas papel=new Canvas{Width=730,Height=388,ClipToBounds=true};
        readonly Hogar casa;
        readonly Mochi gato;
        readonly StackPanel contenido=new StackPanel();
        readonly DispatcherTimer ciclo=new DispatcherTimer(DispatcherPriority.Background);
        readonly Stopwatch reloj=Stopwatch.StartNew();
        readonly Action cerrar;
        
        readonly TextBlock nombre,modo;
        internal readonly Paseo escena;
        readonly TextBlock sitio,notaViaje;
        readonly Border izq,der,camara;
        int pagina,premio=-1,version=-1;
        double momento,proxima;
        bool animando,confirmar,ingreso;
        string mensaje,entrada="";
        Envoltorio bolsa;
        TextBlock estado;
        static readonly Brush Tinta=D.B("423A32"),Sec=D.B("7C6956"),Verde=D.B("276755"),Claro=D.B("FFFAEA"),Rosa=D.B("A44845");
        static readonly string[] Titulos={"Darle de comer","Sobres","Armario","Jugar y cuidar","Dúo"};
        static TextBlock Texto(string s,double tam=13,Brush color=null,bool negrita=false,double alto=22){
            var t=D.Texto(s,tam,color??Tinta,negrita);t.Height=alto;t.TextAlignment=TextAlignment.Center;
            t.VerticalAlignment=VerticalAlignment.Center;t.TextTrimming=TextTrimming.CharacterEllipsis;
            if(negrita)t.FontFamily=new FontFamily("Segoe UI Semibold");return t;
        }
        Border Boton(string titulo,Action hacer,bool activo=true,bool secundario=false){
            var b=new Border{Height=35,CornerRadius=new CornerRadius(12),Margin=new Thickness(3,2,3,2),
                Child=Texto(titulo,13,!activo?Sec:secundario?Tinta:Claro,true,20)};
            if(activo)D.Pulsable(b,titulo,hacer,D.B(secundario?"F6E6D5":"387869"),D.B(secundario?"F5D4B6":"275E53"));
            else b.Background=D.B("F0E5DA");return b;
        }
        void Par(Border izq,Border der){
            var dos=new UniformGrid{Columns=2,Rows=1};dos.Children.Add(izq);dos.Children.Add(der);contenido.Children.Add(dos);
        }
        internal Refugio(Mochi mochi,Action salir=null,bool horizontal=false){
            gato=mochi;casa=mochi.Casa;cerrar=salir;
            Width=730;Height=388;pagina=5;
            Background=D.B("26554F");CornerRadius=new CornerRadius(20);
            var basePanel=new Grid();basePanel.Children.Add(papel);basePanel.Children.Add(capa);
            Poner(papel,new Border{Width=712,Height=370,Background=D.B("C5B395"),CornerRadius=new CornerRadius(13)},9,11);
            Poner(papel,new Border{Width=712,Height=370,Background=Claro,CornerRadius=new CornerRadius(13)},9,7);
            Poner(papel,new Border{Width=394,Height=370,Background=D.B("F9F1DC"),CornerRadius=new CornerRadius(13,0,0,13)},9,7);
            Poner(papel,new Anillas(),384,10);
            escena=new Paseo(gato);
            escena.Completar=delegate(int n){
                if(pagina==3){mensaje="¡Otra vuelta!";Pintar();}else if(pagina==0||pagina==5){mensaje=null;Pintar();}else Refrescar();
            };
            Poner(papel,escena,25,23);
            var foto=D.Fila();foto.HorizontalAlignment=HorizontalAlignment.Center;foto.Children.Add(new Camara());
            var rotulo=Texto("Postal",12.6,Verde,true,20);rotulo.Margin=new Thickness(4,0,0,0);foto.Children.Add(rotulo);
            camara=new Border{Width=87,Height=32,Child=foto,CornerRadius=new CornerRadius(16),ToolTip="Guardar postal en esta PC",Visibility=Visibility.Collapsed};
            D.Pulsable(camara,"Guardar postal en PNG",()=>Postal.Guardar(escena,gato),D.B("F5FFF9E8"),Claro);
            Poner(papel,camara,35,34);
            // Los bordes de la ilustración descansan sobre la hoja, con una tira de cinta.
            var cinta=new Border{Width=81,Height=15,Background=D.B("BEEAC588"),IsHitTestVisible=false,RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(-4)};
            Poner(papel,cinta,160,15);
            izq=Flecha("‹","Destino anterior",-1);der=Flecha("›","Destino siguiente",1);
            Poner(papel,izq,27,314);Poner(papel,der,345,314);
            sitio=Titulo("",20);sitio.Width=271;Poner(papel,sitio,70,301);
            notaViaje=Texto("",12.8,Sec,false,24);notaViaje.Width=286;Poner(papel,notaViaje,62,338);
            var fila=new DockPanel{Width=270,Height=43};
            nombre=Titulo("",25);nombre.TextAlignment=TextAlignment.Left;nombre.Height=34;
            if(cerrar!=null){
                var fin=new Border{CornerRadius=new CornerRadius(16),Width=30,Height=30,Child=Texto("×",20,Tinta,false,29),Margin=new Thickness(7,0,0,0)};
                D.Pulsable(fin,"Cerrar el cuaderno",cerrar,D.B("F3E7D3"),D.B("F0DAC0"));D.Add(fila,fin,Dock.Right);
            }
            var vinculo=new Border{CornerRadius=new CornerRadius(17),Padding=new Thickness(9,0,10,0),Height=31,VerticalAlignment=VerticalAlignment.Center};
            var titulo=D.Fila();titulo.Children.Add(new Insignia(4,22));modo=Texto("",12.4,Verde,true,19);modo.Margin=new Thickness(6,0,0,0);
            titulo.Children.Add(modo);vinculo.Child=titulo;
            D.Pulsable(vinculo,"Dúo · Invitaciones y partida individual",()=>Ir(4),D.B("E3EDDE"),D.B("CADFCD"));
            D.Add(fila,vinculo,Dock.Right);fila.Children.Add(nombre);Poner(papel,fila,432,21);
            Poner(papel,new Border{Width=270,Height=1,Background=D.B("DECFB5")},432,68);
            contenido.Width=276;Poner(papel,contenido,429,74);
            Child=basePanel;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            ciclo.Tick+=Pulso;ciclo.Interval=TimeSpan.FromMilliseconds(39);
            Unloaded+=delegate{ciclo.Stop();};Loaded+=delegate{if(IsVisible)ciclo.Start();};
            IsVisibleChanged+=delegate{if(IsVisible&&IsLoaded)ciclo.Start();else ciclo.Stop();};
            Pintar();
        }
        static void Poner(Canvas baseVista,FrameworkElement v,double x,double y){
            Canvas.SetLeft(v,x);Canvas.SetTop(v,y);baseVista.Children.Add(v);
        }
        static TextBlock Titulo(string s,double size){
            var t=Texto(s,size,D.B("2A443F"),true,32);t.FontFamily=new FontFamily("Georgia");return t;
        }
        Border Flecha(string s,string pista,int n){
            var t=Texto(s,25,Verde,true,37);t.Margin=new Thickness(0,-5,0,0);
            var b=new Border{CornerRadius=new CornerRadius(19),Width=38,Height=38,Child=t,ToolTip=pista,BorderThickness=new Thickness(1),BorderBrush=D.B("DECDB2")};
            D.Pulsable(b,pista,()=>Destino((escena.Lugar+n+3)%3),Claro,D.B("EFE2C4"));return b;
        }
        internal void Destino(int lugar){
            if(escena.Viajar(lugar)){if(pagina==5)Pintar();else Refrescar();}
        }
        void Refrescar(){
            sitio.Text=Paseo.Rutas[escena.Lugar];
            bool disponible=(casa.Datos.Sellos&(1<<escena.Lugar))!=0&&!escena.Jugando;
            camara.Visibility=disponible?Visibility.Visible:Visibility.Collapsed;
            string nota=escena.Prueba!=-2?"Vista previa · "+(escena.Prueba<0?"Mochi":Armario.Pieza[escena.Prueba]):escena.Jugando?"¡A buscar la pelota!":gato.Tiempo-escena.Marca<2.32?"¡Un sello nuevo para el cuaderno!":casa.Fallo?"No se pudo guardar en esta PC.":"Tocá el paisaje para tirar la pelota";
            if(notaViaje.Text!=nota)notaViaje.Text=nota;
            if(izq.IsEnabled==escena.Jugando){
                izq.IsEnabled=der.IsEnabled=!escena.Jugando;izq.Opacity=der.Opacity=escena.Jugando?.5:1;
            }
        }
        internal void Renombrar(){
            nombre.Text=string.IsNullOrWhiteSpace(gato.Nombre)?"Mochi":gato.Nombre;
            nombre.ToolTip=nombre.Text;
            nombre.FontSize=nombre.Text.Length>12?16:nombre.Text.Length>8?19:25;
            modo.Text=casa.Juntos?"De a dos":"Dúo";
        }
        internal void Detener(){ciclo.Stop();gato.TerminarJuego();}
        void Pulso(object o,EventArgs e){
            gato.VistaEditor();escena.Paso();Refrescar();
            double intervalo=gato.Bailando||escena.Jugando||animando||bolsa!=null&&bolsa.IsMouseCaptured?15:39;
            if(ciclo.Interval.TotalMilliseconds!=intervalo)ciclo.Interval=TimeSpan.FromMilliseconds(intervalo);
            double t=reloj.Elapsed.TotalSeconds;
            if(bolsa!=null){
                bolsa.T=t-momento;bolsa.InvalidateVisual();
                if(animando&&bolsa.T>=Envoltorio.Final){animando=false;Pintar();return;}
            }
            var d=casa.Dos;
            if(d!=null&&d.Version!=version&&!animando){
                if(d.Activa){ingreso=false;entrada="";}Pintar();return;
            }
            if(t>proxima&&!animando){
                int antes=casa.Datos.Sobres,v=casa.Datos.Saciedad;
                casa.Actualizar();proxima=t+1;
                if(estado!=null&&d!=null&&d.Buscando&&d.Codigo!=null)estado.Text=Espera(d);
                if(!detalle&&pagina!=4&&(antes!=casa.Datos.Sobres||v!=casa.Datos.Saciedad||(pagina==1&&premio<0&&antes==0&&!casa.Datos.Completa)))Pintar();
            }
        }
        internal void Ir(int n){
            if(animando)return;
            if(n==5&&!casa.Juntos&&cerrar!=null){cerrar();return;}
            pagina=n;detalle=false;desde=0;lado=1;premio=-1;mensaje=null;confirmar=ingreso=false;entrada="";
            momento=reloj.Elapsed.TotalSeconds;Pintar();
        }
        void Pintar(){
            if(bolsa!=null&&bolsa.IsMouseCaptured)bolsa.ReleaseMouseCapture();
            escena.Prueba=-2;bolsa=null;estado=null;contenido.Children.Clear();capa.Children.Clear();
            capa.Visibility=pagina==1?Visibility.Visible:Visibility.Collapsed;
            papel.Visibility=pagina==1?Visibility.Collapsed:Visibility.Visible;
            casa.Actualizar();Renombrar();Refrescar();version=casa.Dos==null?0:casa.Dos.Version;
            if(pagina==1){Sobres();return;}
            if(pagina==5)Portada();
            else{
                var linea=new DockPanel{Margin=new Thickness(3,4,3,10),Height=35};
                var volver=new Border{Height=31,CornerRadius=new CornerRadius(10),Width=85,Child=Texto("‹  Volver",13,Verde,true,20)};
                D.Pulsable(volver,"Volver al cuaderno",()=>Ir(5),D.B("E8EFDD"),D.B("D3E6CB"));D.Add(linea,volver,Dock.Left);
                var titulo=Texto(Titulos[pagina],15,Tinta,true,24);
                titulo.TextAlignment=TextAlignment.Right;linea.Children.Add(titulo);contenido.Children.Add(linea);
                if(pagina==0)Comida();else if(pagina==2)Ropa();else if(pagina==3)Cuidados();else Pareja();
            }
            ciclo.Interval=TimeSpan.FromMilliseconds(animando||escena.Jugando?24:39);
        }
        void Portada(){
            var d=casa.Datos;
            var hambre=new DockPanel{Height=32,Margin=new Thickness(4,1,4,0)};
            D.Add(hambre,Texto("Saciedad",13,Tinta,true,21),Dock.Left);
            D.Add(hambre,Texto(d.Saciedad+" %",12.5,Verde,true,21),Dock.Right);
            var barra=new Grid{Margin=new Thickness(11,0,10,2),Height=8};
            barra.Children.Add(new Border{Background=D.B("ECE3D0"),CornerRadius=new CornerRadius(5)});
            var lineas=new Grid();lineas.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(d.Saciedad,GridUnitType.Star)});
            lineas.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(100-d.Saciedad,GridUnitType.Star)});
            D.Col(lineas,new Border{Background=D.B(d.Saciedad<20?"E7865A":"66AE83"),CornerRadius=new CornerRadius(5)},0);
            barra.Children.Add(lineas);hambre.Children.Add(barra);contenido.Children.Add(hambre);
            foreach(int v in new[]{0,3,1,2}){
                int n=v;
                var linea=new DockPanel{Margin=new Thickness(5,0,7,0)};
                D.Add(linea,new Insignia(n,34),Dock.Left);
                D.Add(linea,Texto("›",20,Sec,false,32),Dock.Right);
                if(n==1||n==2){
                    var nota=Texto(n==1?d.Sobres.ToString():d.Piezas.Count+" / "+Armario.Pieza.Length,12.4,n==1?D.B("B4432D"):Sec,true,18);
                    D.Add(linea,new Border{CornerRadius=new CornerRadius(12),Height=22,Padding=new Thickness(9,0,9,0),Background=n==1?D.B("FFE3C8"):Brushes.Transparent,Child=nota,Margin=new Thickness(1,0,7,0)},Dock.Right);
                }
                var label=Texto(Titulos[n],14,Tinta,true,23);
                label.Margin=new Thickness(12,0,0,0);label.TextAlignment=TextAlignment.Left;linea.Children.Add(label);
                var opcion=new Border{CornerRadius=new CornerRadius(6),Height=43,Child=linea};
                D.Pulsable(opcion,Titulos[n],()=>Ir(n),Brushes.Transparent,D.B("F4E7CD"));contenido.Children.Add(opcion);
                contenido.Children.Add(new Border{Height=1,Background=D.B("E9DECA"),Margin=new Thickness(4,0,4,0)});
            }
            var coleccion=new DockPanel{Margin=new Thickness(4,12,1,0),Height=55};
            var sellos=new UniformGrid{Rows=1,Columns=3,Width=145};
            int total=0;
            for(int i=0;i<3;i++){
                int j=i;bool hecho=(d.Sellos&(1<<i))!=0;if(hecho)total++;
                var zona=new Border{CornerRadius=new CornerRadius(21),Height=43,Width=43,Child=new SelloViaje(i,hecho),ToolTip=Paseo.Rutas[i]+(hecho?" · Conseguido":" · Jugá a la pelota")};
                D.Pulsable(zona,Paseo.Rutas[i],()=>Destino(j),j==escena.Lugar?D.B("F2E7CE"):Brushes.Transparent,D.B("F4DBB4"));sellos.Children.Add(zona);
            }
            D.Add(coleccion,sellos,Dock.Right);
            var resumen=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            var sup=Texto("Mis sellos",13.7,Tinta,true,22);sup.TextAlignment=TextAlignment.Left;resumen.Children.Add(sup);
            var cuenta=Texto(total==3?"Ruta completa":total+" de 3 paseos",12,Sec,false,20);cuenta.TextAlignment=TextAlignment.Left;resumen.Children.Add(cuenta);
            coleccion.Children.Add(resumen);contenido.Children.Add(coleccion);
        }
        internal void Alimentar(int n){
            if(escena.Jugando){mensaje="¡Ya vuelvo con la pelota!";Pintar();return;}
            int antes=casa.Datos.Sobres,previo=casa.Datos.Saciedad;
            if(casa.Dar(n)){
                gato.Comer(n);
                mensaje=antes<casa.Datos.Sobres?"¡La primera comida del día te dio un sobre!":"+"+Math.Max(0,casa.Datos.Saciedad-previo)+" de saciedad";
            }else mensaje=casa.Fallo?"No se pudo guardar la partida.":"Estoy lleno, gracias.";
            Pintar();
        }
        Border Opcion(UIElement dibujo,string texto,string nota,Action hacer,int i){
            var p=new StackPanel{VerticalAlignment=VerticalAlignment.Center};p.Children.Add(dibujo);
            p.Children.Add(Texto(texto,12.7,Tinta,true,19));p.Children.Add(Texto(nota,11.8,Sec,true,19));
            var b=new Border{Child=p,CornerRadius=new CornerRadius(15),Margin=new Thickness(3,0,3,0)};
            D.Pulsable(b,texto,hacer,D.B(new[]{"FCE6DF","F4EBD1","DAEDE7"}[i]),D.B("FFD6B4"));return b;
        }
        void Comida(){
            var d=casa.Datos;
            var fila=new DockPanel{Margin=new Thickness(5,4,5,0),Height=30};
            D.Add(fila,Texto(d.Saciedad+" %",13,Verde,true),Dock.Right);
            var etiqueta=Texto(d.Saciedad<22?"¿Comemos algo?":d.Saciedad>=100?"¡Pancita llena!":"Saciedad",15,Tinta,true,25);
            etiqueta.TextAlignment=TextAlignment.Left;fila.Children.Add(etiqueta);contenido.Children.Add(fila);
            var barra=new Grid{Height=8,Margin=new Thickness(5,4,5,14)};
            barra.Children.Add(new Border{CornerRadius=new CornerRadius(6),Background=D.B("EDE2D6")});
            barra.Children.Add(new Border{CornerRadius=new CornerRadius(6),Background=D.B("68B399"),Width=(2.66)*d.Saciedad,HorizontalAlignment=HorizontalAlignment.Left});
            contenido.Children.Add(barra);
            var platos=new UniformGrid{Columns=3,Rows=1,Height=117};
            for(int i=0;i<3;i++){
                int n=i;platos.Children.Add(Opcion(new Vineta(n,75,61,true),Armario.Comida[n],"+"+Armario.Puntos[n],()=>Alimentar(n),n));
            }
            contenido.Children.Add(platos);
            Nota(mensaje??(d.Completa?"¡Completaste la colección!":"La primera comida del día da un sobre."),42,mensaje==null?Sec:Verde);
        }
        static string Hace(long fecha){
            if(fecha==0)return "Sin estrenar";
            double m=Math.Max(0,(DateTime.UtcNow.Ticks-fecha)/(double)TimeSpan.TicksPerMinute);
            return m<1?"Recién":m<60?"Hace "+(int)m+" min":m<1440?"Hace "+(int)(m/60)+" h":"Hace "+(int)(m/1440)+" d";
        }
        internal void Atender(int n){
            if(escena.Jugando)return;
            if(n==2){gato.Tocar();mensaje="¡Me encantan los mimos!";}
            else if(n==1){escena.Lanzar(331,78);mensaje="¡A buscar la pelota!";}
            else if(!casa.Cuidar(n))mensaje="No se pudo guardar.";
            else {gato.Burbujas();mensaje="¡Hasta la cola tiene burbujas!";}
            Pintar();
        }
        void Cuidados(){
            contenido.Children.Add(Texto("¿Qué hacemos hoy?",16,Tinta,true,36));
            var cosas=new UniformGrid{Columns=3,Rows=1,Height=123};
            cosas.Children.Add(Opcion(new Insignia(3,57),"Baño",Hace(casa.Datos.Bano),()=>Atender(0),0));
            cosas.Children.Add(Opcion(new Insignia(6,57),"Pelota",Hace(casa.Datos.Juego),()=>Atender(1),1));
            cosas.Children.Add(Opcion(new Insignia(5,57),"Mimos","Acariciar",()=>Atender(2),2));
            contenido.Children.Add(cosas);
            Nota(mensaje??"También podés tocarlo en el paisaje.",46);
        }
        static string Espera(Dupla d){
            var t=d.Vence-DateTime.UtcNow;
            return string.Format("Un solo uso   ·   Vence en {0:00}:{1:00}",Math.Max(0,t.Minutes),Math.Max(0,t.Seconds));
        }
        void Nota(string s,double alto=44,Brush color=null){
            var t=Texto(s,11.8,color??Sec,false,alto);t.TextWrapping=TextWrapping.Wrap;
            t.Height=double.NaN;t.TextTrimming=TextTrimming.None;
            t.Margin=new Thickness(4,0,4,0);contenido.Children.Add(new Border{Child=t,Height=alto});
        }
        void Pareja(){
            var d=casa.Dos;
            if(d==null){
                contenido.Children.Add(Texto("Un paseo de a dos",16,Tinta,true,36));
                contenido.Children.Add(new Insignia(4,65));
                Nota("Tu partida individual queda aparte. En Dúo comparten paseos, cuidados y accesorios.",50);
                Nota("Confirmá el escritorio y tocá a Mochi para crear o pegar un código en Dúo.",51,Verde);return;
            }
            if(d.Existe){
                if(d.Buscando){
                    contenido.Children.Add(Texto("Enlazando las dos PC",16,Tinta,true,38));
                    contenido.Children.Add(new Insignia(4,60));Nota("Esperando la confirmación de tu compañero…",53);
                    contenido.Children.Add(Boton("Cancelar enlace",()=>{d.Olvidar();Ir(4);},true,true));return;
                }
                if(confirmar){
                    contenido.Children.Add(Texto("¿Desvincular esta PC?",16,Tinta,true,39));
                    Nota("Se borrará la partida compartida de esta PC. La otra persona conservará su copia.",59);
                    Nota("Tu mascota individual seguirá igual.",38);
                    Par(Boton("Cancelar",()=>Ir(4)),Boton("Desvincular",()=>{d.Olvidar();Ir(4);},true,true));return;
                }
                contenido.Children.Add(Texto(d.Activa?"Crianza de a dos":"Partida individual",16,Tinta,true,33));
                Nota(d.Activa?d.Actividad:"La otra partida está guardada en esta PC.",46);
                Nota(d.Activa?d.Nota:"La sincronización está en pausa.",34,Verde);
                contenido.Children.Add(Boton(d.Activa?"Volver a individual":"Retomar de a dos",()=>{d.Usar(!d.Activa);Ir(4);}));
                contenido.Children.Add(Boton("Desvincular esta PC",()=>{confirmar=true;Pintar();},true,true));
                return;
            }
            if(d.Buscando){
                if(d.Codigo!=null){
                    contenido.Children.Add(Texto("Invitá a una persona",16,Tinta,true,34));
                    var codigo=Texto(d.Codigo,13,Verde,true,47);codigo.FontFamily=new FontFamily("Consolas");
                    contenido.Children.Add(new Border{Background=D.B("E0EFDF"),CornerRadius=new CornerRadius(12),Child=codigo});
                    estado=Texto(Espera(d),12,Sec,false,33);contenido.Children.Add(estado);
                    Nota(mensaje??d.Nota,35,Verde);
                    Par(Boton("Copiar código",delegate{
                        try{if(d.Codigo==null)return;Clipboard.SetText(d.Codigo);mensaje="¡Copiado! Mandalo en privado.";}
                        catch{mensaje="No se pudo copiar el código.";}Pintar();
                    }),Boton("Cancelar",()=>{d.Cancelar();Ir(4);},true,true));
                }else{
                    contenido.Children.Add(new Insignia(4,66));Nota(d.Nota,45);
                    Nota("Dejá Bruma abierto en las dos PC.",36,Verde);contenido.Children.Add(Boton("Cancelar",()=>{d.Cancelar();Ir(4);}));
                }
                return;
            }
            if(ingreso){
                contenido.Children.Add(Texto("Unirme con código",16,Tinta,true,36));
                var caja=new TextBox{Text=entrada,FontSize=14,MaxLength=60,FontFamily=new FontFamily("Consolas"),TextAlignment=TextAlignment.Center,
                    Padding=new Thickness(3,6,3,5),Background=Brushes.Transparent,Foreground=Tinta,BorderThickness=new Thickness(0),VerticalContentAlignment=VerticalAlignment.Center};
                caja.TextChanged+=delegate{entrada=caja.Text;mensaje=null;};
                caja.KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Enter){mensaje=null;d.Entrar(entrada);e.Handled=true;Pintar();}};
                AutomationProperties.SetName(caja,"Código de invitación");
                contenido.Children.Add(new Border{Child=caja,Background=Brushes.White,BorderBrush=D.B("DDC8B7"),BorderThickness=new Thickness(1),Height=42,CornerRadius=new CornerRadius(11)});
                Nota(mensaje??(d.Nota==""?"Pegá el código que te pasaron.":d.Nota),41,Verde);
                Par(Boton("Pegar",delegate{
                    try{string s=Clipboard.GetText().Trim();if(Sello.Clave(s)==null){mensaje="Copiá un código válido.";Pintar();return;}
                        entrada=caja.Text=s;mensaje=null;Pintar();}catch{mensaje="No se pudo leer el portapapeles.";Pintar();}
                },true,true),Boton("Unirme",()=>{mensaje=null;d.Entrar(entrada);Pintar();}));
                contenido.Children.Add(Boton("Volver",()=>{d.Cancelar();Ir(4);},true,true));return;
            }
            contenido.Children.Add(Texto("Un paseo de a dos",16,Tinta,true,33));
            Nota("Compartan paseos, sellos y accesorios. Tu partida individual se guarda aparte.",45);
            Par(Boton("Crear código",()=>{d.Invitar();Pintar();}),Boton("Tengo un código",()=>{ingreso=true;Pintar();},true,true));
            Nota(d.Nota==""?"Dúo envía los cuidados cifrados por ntfy.sh. Compartí el código en privado.":d.Nota,54,d.Nota==""?Sec:Rosa);
            contenido.Children.Add(Boton("Seguir en individual",()=>Ir(5),true,true));
        }
    }
}
