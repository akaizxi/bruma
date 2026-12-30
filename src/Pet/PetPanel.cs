// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Collections.Generic;
namespace Bruma.Jardin {
internal sealed partial class Ficha : Grid {
 internal readonly Mochi Pet;
 internal readonly Paseo Sala;
 internal readonly Bano Tina;
 internal Envoltorio Sobre;
 readonly Hogar casa;
 Partida p{get{return casa.Datos;}}
 readonly Grid fondo=new Grid(),nav=new Grid(),contenido=new Grid();
 readonly Canvas flotante=new Canvas{IsHitTestVisible=false};
 readonly TextBlock nombre=U.Texto("",15,U.Tinta,true),nivel=U.Texto("",12,U.Verde,true);
 readonly Border aviso=U.Caja(null,"F4373235",17,8);
 readonly Action cerrar;
 internal readonly bool Ensayo;
 internal int Pagina=-1,Sitio=3;
 bool canje,probabilidades,mostrado;
 double finAviso,inicio;
 int cantidad=-1,comidas=-1;
 bool durmiendo;
 static readonly string[] tabs={"Comer","Baño","Ropa","Sobres","Dormir","Logros","Jugar"};
 static readonly int[] iconos={1,2,4,3,5,6,10};
 const string papel="FFFCF5",miel="FFF0D5",rosa="FFE5D8",lavanda="EEE9FC";
 static T Arriba<T>(T e,double y, HorizontalAlignment x=HorizontalAlignment.Stretch,double izq=0,double der=0) where T:FrameworkElement{
  e.VerticalAlignment=VerticalAlignment.Top;e.HorizontalAlignment=x;e.Margin=new Thickness(izq,y,der,0);return e;
 }
 static Border Chip(string texto,Action hacer,string tono="FFFDF9",string tinta=U.Verde,int lado=32){
  var f=U.Pulso(U.Texto(texto,20,tinta,true,true),texto,hacer,tono,"FCE9C0",lado/2);
  f.Width=f.Height=lado;return f;
 }
 internal Ficha(Mochi amigo,Action salir,Action ajustes=null,int pagina=0,bool ensayo=false,
               Perfil profile=null,FocusSession session=null,Bruma.Hogar shared=null){
  settings=profile??Perfil.Base();save=ajustes;focus=session??new FocusSession();pair=shared;
  nombre.MaxWidth=107;nombre.TextWrapping=TextWrapping.NoWrap;nombre.TextTrimming=TextTrimming.CharacterEllipsis;
  
  Ensayo=ensayo;Pet=amigo;casa=Pet.Casa;cerrar=salir;
  Width=398;Height=624;Clip=new RectangleGeometry(new Rect(0,0,Width,Height),26,26);
  Background=U.B(papel);Focusable=true;
  Sala=new Paseo(Pet){Lugar=p.Lugar,Clip=null};
  Tina=new Bano(Pet);Tina.Cambio=delegate{if(Pagina==1)Cuerpo();};
  Sala.Completar=delegate(int l){if(Pagina==5)Cuerpo();};
  Children.Add(Arriba(fondo,0));fondo.Height=302;fondo.ClipToBounds=true;
  var perfil=U.Caja(U.Fila(U.Margen(nombre,13,0,9),U.Margen(nivel,0,0,13)),"F7FFFDF5",19);
  perfil.Height=36;Children.Add(Arriba(perfil,13,HorizontalAlignment.Left,14));
  if(ensayo)Children.Add(Arriba(U.Caja(U.Texto("Prueba",11,U.Verde,true),U.Menta,13,6),17,HorizontalAlignment.Right,0,54));
  else if(ajustes!=null){
   HeaderButton(7,"Ajustes",55);
   HeaderButton(8,"Dúo",96);
   HeaderButton(9,"Concentración",137);
  }
  if(salir!=null){var b=Chip("×",salir);b.ToolTip="Cerrar";Children.Add(Arriba(b,15,HorizontalAlignment.Right,0,14));}
  var baseHoja=Arriba(U.Caja(null,papel,24),277);baseHoja.Height=370;Children.Add(baseHoja);
  Children.Add(Arriba(nav,287,HorizontalAlignment.Stretch,9,9));nav.Height=63;
  contenido.Margin=new Thickness(16,70+288,16,12);Children.Add(contenido);
  Children.Add(flotante);
  aviso.IsHitTestVisible=false;aviso.Visibility=Visibility.Hidden;aviso.MaxWidth=365;
  Children.Add(Arriba(aviso,232,HorizontalAlignment.Center));
  Children.Add(new Border{CornerRadius=new CornerRadius(26),BorderBrush=U.B("55FFFFFF"),BorderThickness=new Thickness(1.4),IsHitTestVisible=false});
  PreviewKeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Escape&&cerrar!=null){e.Handled=true;cerrar();}};
  Unloaded+=delegate{Soltar();};
  Ir(pagina);
 }
 internal void Soltar(){
  Tina.Soltar();if(Sobre!=null&&Sobre.IsMouseCaptured)Sobre.ReleaseMouseCapture();
  flotante.Children.Clear();
 }
 internal void Mostrar(string s){
  if(string.IsNullOrEmpty(s))return;
  aviso.Child=U.Margen(U.Texto(s,13,"FFFFFF",true,true),5,0,5);aviso.Visibility=Visibility.Visible;
  finAviso=Pet.Tiempo+2.3;
 }
 internal void Paso(){
  if(Pet.Tiempo>finAviso)aviso.Visibility=Visibility.Hidden;
  Sala.Paso();
  if(Pagina>=7){UpdateSheet();return;}
  if(Pagina==6){
    if(casa.Dormido){Ir(4);return;}
    RecreoPaso();return;
  }
  if(Pagina==1)Tina.InvalidateVisual();
  if(Sobre!=null){
   Sobre.T=Sobre.Premio<0?Pet.Tiempo:Pet.Tiempo-inicio;Sobre.InvalidateVisual();
   if(!mostrado&&Sobre.Premio>=0&&Sobre.T>=Envoltorio.Final){mostrado=true;Cuerpo();}
  }
  if(casa.Dormido&&Pagina==1){Ir(4);return;}
  if(durmiendo!=casa.Dormido||cantidad!=p.Sobres||comidas!=p.Almacen.Sum()){
   if(flotante.Children.Count==0&&!Tina.Arrastra)Cuerpo();
  }
 }
 internal void Ir(int n){
  if((n==1||n==6)&&casa.Dormido)n=4;
  if(n>=7&&(Ensayo||save==null))n=0;
  if(Pagina==8&&n!=8&&pair!=null&&pair.Dos!=null)pair.Dos.Pausar();
  if(Pagina==8&&n!=8){Sala.Lugar=p.Lugar;unlink=false;invite="";}
  Sala.SharedOutfit=null;Sala.IsHitTestVisible=n!=8;
  if(n==8&&Pagina!=8){Pet.Greet();if(pair!=null&&pair.Dos!=null)pair.Dos.Reanudar();}
  recreo=null;
  bool cambiar=Pagina!=n;
  Soltar();Pagina=n;canje=false;probabilidades=false;Sobre=null;
  foreach(var vista in fondo.Children.OfType<Viewbox>())vista.Child=null;
  fondo.Children.Clear();aviso.Visibility=Visibility.Hidden;
  if(n==2&&cambiar)paginaRopa=0;
  if(n==1&&Tina.Fase==2){Tina.Cuantas=0;Tina.Fase=0;}
  if(n==6){
   recreo=new Recreo(Pet);
   fondo.Background=U.B("AFE1E9");fondo.Children.Add(recreo);
  }else if(n==3){
   Sobre=new Envoltorio{Disponible=p.Sobres>0};Sobre.Confirmar=Abrir;
   fondo.Background=U.B("292857");fondo.Children.Add(Arriba(Sobre,0));
  }else{
   fondo.Background=null;
   fondo.Children.Add(new Viewbox{Child=n==1?(UIElement)Tina:Sala,Stretch=Stretch.UniformToFill});
   if(n!=1&&n!=8){
    foreach(int d in new[]{-1,1}){
     int delta=d;var b=Chip(d<0?"‹":"›",delegate{
      if(Sala.Viajar((p.Lugar+3+delta)%3)){p.Lugar=Sala.Lugar;casa.Cambiar();Mostrar(Paseo.Rutas[p.Lugar]);}
     },"DFFFFFF2");
     b.ToolTip=Idioma.T("Cambiar paisaje");fondo.Children.Add(Arriba(b,134,d<0?HorizontalAlignment.Left:HorizontalAlignment.Right,13,13));
    }
   }
  }
  var fila=new Grid();
  for(int i=0;i<tabs.Length;i++){
   fila.ColumnDefinitions.Add(new ColumnDefinition());
   int j=i;bool sel=n==j;
   var boton=U.Pulso(U.Pila(U.Simbolo(iconos[i],29),new Viewbox{Height=18,MaxWidth=47,StretchDirection=StretchDirection.DownOnly,Child=U.Texto(tabs[i],12,sel?U.Verde:U.Sec,true,true)}),tabs[i],()=>{if(Pagina!=j)Ir(j);},sel?"DDEFE3":papel,sel?"D4E9DA":"FAF0DF",15,3);
   Grid.SetColumn(boton,i);fila.Children.Add(boton);
  }
  nav.Children.Clear();nav.Children.Add(fila);Cuerpo();
  if(cambiar&&IsLoaded&&SystemParameters.ClientAreaAnimation){
   var subir=new TranslateTransform();contenido.RenderTransform=subir;
   subir.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(7,0,TimeSpan.FromMilliseconds(170)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
   contenido.BeginAnimation(OpacityProperty,new DoubleAnimation(.48,1,TimeSpan.FromMilliseconds(170)));
  }
 }
 void Cuerpo(){
  cantidad=p.Sobres;comidas=p.Almacen.Sum();durmiendo=casa.Dormido;
  nombre.Text=p.Apodo;nivel.Text=Idioma.T("Nv.")+" "+p.Nivel;contenido.Children.Clear();
  switch(Pagina){
   case 7:Options();break;case 8:Together();break;case 9:FocusPage();break;
   case 0:Comer();break;case 1:Lavar();break;case 2:Vestir();break;
   case 3:Sobres();break;case 4:Hora();break;case 5:Logros();break;case 6:Juegos();break;
  }
 }
 static Grid Linea(FrameworkElement izq,FrameworkElement der){
  var g=new Grid();izq.HorizontalAlignment=HorizontalAlignment.Left;der.HorizontalAlignment=HorizontalAlignment.Right;
  g.Children.Add(izq);g.Children.Add(der);return g;
 }
 static Grid Barra(double v,double ancho,double previo=-1){
  var g=new Grid{Width=ancho,Height=10,VerticalAlignment=VerticalAlignment.Center};
  g.Children.Add(U.Caja(null,"EEE9DA",5));
  var parte=U.Caja(null,v<.24?"ED925C":"69BF97",5);parte.Width=v*ancho;parte.HorizontalAlignment=HorizontalAlignment.Left;
  if(previo>=0)parte.BeginAnimation(WidthProperty,new DoubleAnimation(previo*ancho,v*ancho,TimeSpan.FromMilliseconds(420)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
  g.Children.Add(parte);return g;
 }
 int antes=-1;
 void Comer(){
  var t=U.Pila();
  if(canje)t.Children.Add(Linea(U.Texto("Elegí un plato  ×6",18,U.Tinta,true),U.Boton("  Volver  ",delegate{canje=false;Cuerpo();},false,26,12)));
  else{
   t.Children.Add(Linea(U.Texto("Pancita",18,U.Tinta,true),U.Fila(Barra(p.Saciedad/100.0,197,antes/100.0),U.Margen(U.Texto(p.Saciedad+" %",14,U.Verde,true),10))));
   antes=p.Saciedad;
  }
  bool lleno=p.Saciedad>=100;
  string pista=canje?"Tocá un plato para guardarlo en tu despensa.":durmiendo?"Está durmiendo. Despertalo para comer.":lleno?"¡Ya comió suficiente! Guardá el resto para después.":Idioma.F("Tocá un plato o arrastralo hasta {0}.",p.Apodo);
  t.Children.Add(U.Margen(U.Texto(pista,13,U.Sec),0,3,0,11));
  var platos=new List<FrameworkElement>();
  for(int i=0;i<3;i++){
   int j=i,id=p.Dieta.Menu[i],stock=p.Almacen[id];string plato=Rutina.Platos[id];
   var arte=U.Dibujo(Armario.Comida+id,82,69,.85);var comida=new Grid();
   comida.Children.Add(arte);
   comida.Children.Add(Arriba(U.Caja(U.Margen(U.Texto(canje?"+6":"×"+stock,12,U.Tinta,true,true),6,2,6,2),"F8FFFFFF",10),2,HorizontalAlignment.Right,0,2));
   string nota=canje?"Guardar":stock==0?"Sin stock":"+"+Armario.Puntos[j]+" %";
   var boton=U.Pulso(U.Pila(comida,U.Texto(plato,14,U.Tinta,true,true),U.Texto(nota,12,U.Verde,true,true)),plato,()=>Dar(j),new[]{miel,rosa,"E4F1E6"}[i],"F9D6A0",18,5);
   boton.Height=123;
   if(!canje&&(stock==0||lleno||durmiendo))arte.Opacity=.55;
   if(!canje&&stock>0&&!lleno&&!durmiendo)Arrastrar(boton,j,id);
   platos.Add(boton);
  }
  t.Children.Add(U.Repartir(3,platos.ToArray()));
  if(canje)t.Children.Add(U.Texto("Usás 1 pack. La comida se guarda para más tarde.",13,U.Sec,false,true));
  else if(durmiendo)t.Children.Add(U.Boton("Ir a Dormir para despertarlo",()=>Ir(4),true,40));
  else if(p.Packs>0)t.Children.Add(U.Boton(Idioma.T("Canjear 6 porciones")+"   ·   ×"+p.Packs,delegate{canje=true;Cuerpo();},true,42));
  else{
   t.Children.Add(U.Boton("Buscar comida en sobres   ›",()=>Ir(3),false,36));
   t.Children.Add(U.Margen(U.Texto("También ganás porciones al escribir y hacer clic.",12,U.Sec,false,true),0,5));
  }
  contenido.Children.Add(t);
 }
 internal void Dar(int j){
  if(canje){
   if(casa.Canjear(j)){canje=false;Mostrar(casa.Aviso);Cuerpo();}return;
  }
  if(durmiendo){Ir(4);return;}
  if(Pet.Sueno>0||Sala.Jugando||Pet.Tiempo-Pet.Bocado<1.6){Mostrar("Un segundito…");return;}
  if(casa.Alimentar(j)){Pet.Comer(j);Cuerpo();if(p.Saciedad==100)Mostrar(casa.Aviso);}
  else Mostrar(p.Saciedad>=100?"¡Pancita llena!":"Conseguí más comida escribiendo o en sobres");
 }
 void Arrastrar(Border tarjeta,int n,int id){
  Point inicial=new Point();Arte plato=null;
  tarjeta.PreviewMouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
   inicial=e.GetPosition(this);tarjeta.CaptureMouse();e.Handled=true;
  };
  tarjeta.MouseMove+=delegate(object o,MouseEventArgs e){
   if(!tarjeta.IsMouseCaptured)return;
   Point pos=e.GetPosition(this);
   if(plato==null&&(pos-inicial).Length>5){plato=U.Dibujo(Armario.Comida+id,78,68,.9);flotante.Children.Add(plato);tarjeta.Opacity=.55;}
   if(plato!=null){Canvas.SetLeft(plato,pos.X-39);Canvas.SetTop(plato,pos.Y-36);}
  };
  tarjeta.PreviewMouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){
   if(!tarjeta.IsMouseCaptured)return;
   bool ok=plato==null?tarjeta.RenderSize.Width>0&&new Rect(tarjeta.RenderSize).Contains(e.GetPosition(tarjeta)):new Rect(100,58,160,180).Contains(e.GetPosition(Sala));
   e.Handled=true;tarjeta.ReleaseMouseCapture();if(ok)Dar(n);
  };
  tarjeta.LostMouseCapture+=delegate{if(plato!=null)flotante.Children.Remove(plato);plato=null;tarjeta.Opacity=1;};
 }
}
}