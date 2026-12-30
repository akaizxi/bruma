// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace Bruma.Jardin {
 internal sealed class Recreo:FrameworkElement {
  internal static readonly string[] Titulos={"Pesca","Patitos","Cocina"};
  internal static readonly string[] Ayuda={"Recogé cuando la boya cruce la franja verde. Tenés cinco intentos.","Tocá los patitos que aparecen en el estanque. Juntá doce en 20 segundos.","Elegí dos ingredientes y serví cuando la aguja entre en la zona verde."};
  readonly Mochi pet;
  internal int Tipo,Estado,Puntos,Intentos,XP,Premio=-1,Subidas;
  internal int Primero=-1,Segundo=-1;
  double inicio,ultima=-5,efecto=-8;
  bool acierto;
  Point brillo;
  readonly double[] volver={0,0,0};
  internal Action Cambio;
  internal double Reloj{get{return Math.Max(0,pet.Tiempo-inicio);}}
  internal int Limite{get{return Tipo==1?20:Tipo==2?15:18;}}
  internal int Maximo{get{return Tipo==1?12:Tipo==0?5:3;}}
  internal double CursorX{get{return .5-.5*Math.Cos(Reloj*(Tipo==2?3.6:2.83));}}
  static readonly double[] objetivos={.57,.28,.74,.38,.65};
  internal double Meta{get{return objetivos[Intentos%5];}}
  internal Recreo(Mochi m){
   pet=m;Width=398;Height=302;ClipToBounds=true;Focusable=true;Cursor=Cursors.Hand;
   MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
    if(Estado!=1)return;
    Focus();Tocar(e.GetPosition(this));e.Handled=true;
   };
   KeyDown+=delegate(object sender,KeyEventArgs e){
    if(e.Key==Key.Space&&!e.IsRepeat&&Estado==1&&Tipo!=1){Tocar(new Point());e.Handled=true;}
   };
  }
  void Avisar(){InvalidateVisual();if(Cambio!=null)Cambio();}
  internal void Elegir(int n){
   if(n<0||n>2||Estado==1)return;
   Tipo=n;Puntos=Intentos=XP=Subidas=0;Premio=Primero=Segundo=-1;Estado=0;efecto=-8;Avisar();
  }
  internal void Ingrediente(int n){
   if(n<0||n>2||Estado!=0||Tipo!=2)return;
   if(Primero==n){Primero=Segundo;Segundo=-1;}else if(Segundo==n)Segundo=-1;
   else if(Primero<0)Primero=n;else Segundo=n;
   Avisar();
  }
  internal void Empezar(){
   if(Estado!=0||pet.Casa.Dormido||pet.Sueno>0||Tipo==2&&Segundo<0)return;
   inicio=pet.Tiempo;ultima=-4;efecto=-8;Estado=1;Array.Clear(volver,0,3);Avisar();
   if(IsVisible)Focus();
  }
  internal Point Pato(int i){
   double t=Reloj;
   return new Point(226+114*Math.Sin(t*(1.02+i*.19)+i*2.23),122+58*i+5*Math.Sin(t*3+i));
  }
  internal void Tocar(Point punto){
   if(Estado!=1||pet.Casa.Dormido||Reloj-ultima<.18)return;
   if(Reloj>=Limite){Terminar();return;}
   if(Tipo==1){
    int encontrado=-1;
    for(int i=0;i<3;i++)if(Reloj>=volver[i]&&(Pato(i)-punto).Length<=29){encontrado=i;break;}
    if(encontrado<0)return;
    brillo=Pato(encontrado);volver[encontrado]=Reloj+.78;acierto=true;
   }else{
    acierto=Math.Abs(CursorX-Meta)<=.128;
    brillo=new Point(57+284*CursorX,231);
   }
   efecto=ultima=Reloj;Intentos++;
   if(acierto){Puntos++;pet.Tocar();}
   if(Intentos>=Maximo)Terminar();else Avisar();
  }
  internal void Paso(){
   if(Estado==1&&Reloj>=Limite)Terminar();
   InvalidateVisual();
  }
  void Terminar(){
   if(Estado!=1)return;
   Estado=2;
   XP=Puntos*(Tipo==0?12:Tipo==1?5:20);
   Premio=Puntos>0&&Puntos*2>=Maximo?(Tipo==2?Segundo:Tipo==0?2:0):-1;
   if(XP>0){Subidas=pet.Casa.FinJuego(XP,Premio);pet.Bailar();}
   Avisar();
  }
  void Animal(Pincel b,double x,double y,double k){
   b.Mover(x-110*k,y-199*k,k);pet.Pintar(b);b.Fin();
  }
  internal static Arte Icono(int n){
   return new Arte(78,53,b=>{
    if(n==0){b.Mover(0,0,.79,-9);Rutina.Plato(b,7);b.Fin();}
    else if(n==1){b.Mover(0,0,.86);b.Pato(false);b.Fin();}
    else Ollita(b,0,0,.76,0);
   });
  }
  static void Ollita(Pincel b,double x,double y,double k,double t){
   b.Mover(x,y,k);
   b.Linea(-37,-4,37,-4,"5D4341",8);
   b.Forma("M-30 -9 H30 Q31 21 15 22 H-15 Q-31 21 -30 -9Z","F67B63","553941",3.2);
   b.E(0,-9,30,8,"F9D272","553941",3);b.E(-10,-9,5,3,"77AC62");b.E(9,-7,5,3,"F9F2D5");
   b.Linea(8,-10,19+4*Math.Sin(4*t),-30,"70422D",5);
   b.Linea(-19,3,-17,9,"FFD6BE",4);b.Fin();
  }
  protected override void OnRender(DrawingContext dc){
   var b=new Pincel(dc);double t=pet.Tiempo;
   double fase=Math.Min(1,Math.Max(0,(Reloj-efecto)/.54));
   double salto=acierto?Math.Sin(fase*Math.PI):0;
   if(Tipo==2){
    b.Caja(0,0,398,302,0,"FFE0B8");
    for(int j=0;j<16;j++)b.Caja(j*26,0,13,180,0,"FFEBCE");
    b.Caja(218,26,133,97,14,"ADE6F3","B7825E",5);
    b.E(249,57,16,16,"FFDB81");b.Linea(284,30,284,120,"FFFCED",6);
    b.Linea(220,83,345,83,"FFFCED",6);b.Caja(0,169,398,140,0,"E2A673");
    Animal(b,115,184,.77);
    b.Caja(0,178,398,12,2,"F6C995","AE7659",2);
    Ollita(b,264,146-salto*3,1.64,t);
    if(salto>.01&&Primero>=0&&Segundo>=0){
     b.Mover(181+83*fase,167-40*fase-74*salto,.42,50*fase);
     Rutina.Plato(b,pet.Ficha.Menu[Intentos%2==0?Segundo:Primero]);b.Fin();
    }
    for(int i=0;i<3;i++){double u=(t*.64+i*.33)%1;b.Alfa((1-u)*.65);b.E(239+i*17,127-u*63,4+4*u,6+5*u,"FFFFFF");b.Fin();}
    int j2=0;
    foreach(var n in new[]{Primero,Segundo}){if(n>=0){b.Mover(186+j2*32,173,.45);Rutina.Plato(b,pet.Ficha.Menu[n]);b.Fin();}j2++;}
   }else{
    b.Mover(0,0,398.0/360,0,.89);Paisajes.Pintar(b,1,t);b.Fin();
    b.Caja(0,101,398,205,0,"80D8DB/4CAAAD");
    for(int j=0;j<19;j++){
     double x=(j*79+8*Math.Sin(t+j)+21)%385,y=115+(j*31)%150;
     b.Linea(x,y,x+9+j%4*3,y,"75FFFADE",2.2);
    }
    bool pesca=Tipo==0;
    double madera=pesca?175:95;
    b.Caja(-12,madera+5,pesca?168:101,18,5,"AE7355","614744",2.6);
    b.Caja(-9,madera,pesca?172:105,14,5,"F8CB8D","614744",3);
    Animal(b,pesca?74:46,madera+4,pesca?.68:.37);
    if(pesca){
     double flotador=166+6*Math.Sin(t*3)-51*salto;
     double finX=198-18*salto,finY=65-15*salto;
     b.Linea(101,151,finX,finY,"4C373A",6);b.Linea(101,151,finX,finY,"B9804B",2.8);
     b.Linea(finX,finY,259,flotador,"FFF7DB",1.8);
     b.E(259,172,21+8*salto,4+3*salto,"474DA6AB","D7F6F4",1.5);
     b.E(259,flotador,8,10,"F37964","473442",2.4);b.Linea(253,flotador,265,flotador,"FFFFFF",4);
     b.Mover((303+17*Math.Sin(t*2))*(1-salto)+259*salto,181-51*salto,.55,8+78*salto);Rutina.Plato(b,7);b.Fin();
    }else{
     if(salto>.01){
      b.Alfa(1-fase);
      b.E(brillo.X,brillo.Y+16,12+32*fase,3+7*fase,null,"E7FFFD",2.5);
      for(int v=-2;v<=2;v++)b.E(brillo.X+24*fase*v,brillo.Y+9-(46-5*v*v)*salto,3,4,"E7FFFD");
      b.Fin();
     }
     for(int i=0;i<3;i++){
      Point p=Pato(i);if(Reloj<volver[i])continue;
      double lado=Math.Cos(Reloj*(1.02+i*.19)+i*2.23)>0?-1:1;
      b.E(p.X,p.Y+17,31,6,"B3EFED");b.Mover(p.X,p.Y,lado*.88,0,.88);b.Pato(false);b.Fin();
     }
    }
   }
   if(Tipo!=1){
    b.Caja(42,221,314,36,18,"FFF9EC","473E48",2.6);b.Caja(57,233,284,12,6,"EACDC0");
    b.Caja(57+284*(Meta-.128),229,284*.256,20,9,"54B888");
    b.E(57+284*(Estado==1?CursorX:.12),239,8,12,"FFB352","443640",3);
   }
   if(Estado==1){
    double dt=Reloj-efecto;
    if(dt<.51){b.Alfa(1-dt/.51);b.Mover(brillo.X,brillo.Y-45*dt);if(acierto)b.Estrella(0,0,1.12);else{b.Linea(-7,-7,7,7,"CA4453",5);b.Linea(-7,7,7,-7,"CA4453",5);}b.Fin();b.Fin();}
   }
  }
 }
 internal sealed partial class Ficha {
  internal Recreo recreo;
  TextBlock tiempo;
  void RecreoPaso(){
    if(recreo==null)return;
    recreo.Paso();
    if(tiempo!=null&&recreo.Estado==1)tiempo.Text=Math.Max(0,Math.Ceiling(recreo.Limite-recreo.Reloj))+" s";
  }
  void Juegos(){
   var r=recreo;tiempo=null;
   r.Cambio=delegate{if(recreo==r){Cuerpo();if(r.Estado==2&&r.Subidas>0)Mostrar(casa.Aviso);}};
   var t=U.Pila();
   if(r.Estado==0){
    t.Children.Add(Linea(U.Texto("Jugar",18,U.Tinta,true),U.Texto(p.Experiencia+" / "+p.Meta+" XP",13,U.Verde,true)));
    var iconosJuego=Enumerable.Range(0,3).Select(i=>{
     int n=i;
     return (FrameworkElement)U.Pulso(U.Pila(Recreo.Icono(i),U.Texto(Recreo.Titulos[i],13,U.Tinta,true,true)),Recreo.Titulos[i],()=>r.Elegir(n),r.Tipo==n?"D2ECDE":miel,"F7DDAC",16,4);
    }).ToArray();
    t.Children.Add(U.Margen(U.Repartir(3,iconosJuego),0,5));
    if(r.Tipo==2){
     var platos=Enumerable.Range(0,3).Select(i=>(FrameworkElement)U.Boton(Rutina.Platos[p.Dieta.Menu[i]],()=>r.Ingrediente(i),r.Primero==i||r.Segundo==i,29,12)).ToArray();
     t.Children.Add(U.Repartir(3,platos));
    }
    t.Children.Add(U.Margen(U.Texto(Recreo.Ayuda[r.Tipo],12.5,U.Sec,false,true),0,0,0,6));
    var inicio=U.Boton("Empezar",r.Empezar,true,35);
    if(r.Tipo==2&&r.Segundo<0){inicio.IsEnabled=false;inicio.Opacity=.48;}t.Children.Add(inicio);
   }else if(r.Estado==1){
    tiempo=U.Texto("",19,U.Verde,true);
    t.Children.Add(Linea(U.Texto(Recreo.Titulos[r.Tipo],20,U.Tinta,true),tiempo));
    t.Children.Add(U.Margen(U.Texto(r.Puntos+" / "+r.Maximo,24,U.Verde,true,true),0,10));
    t.Children.Add(U.Margen(U.Texto(Recreo.Ayuda[r.Tipo],14,U.Sec,false,true),0,6,0,14));
    if(r.Tipo!=1)t.Children.Add(U.Boton(Idioma.T(r.Tipo==0?"Recoger":"Servir")+"   ·   "+(r.Maximo-r.Intentos),()=>r.Tocar(new Point()),true,48,17));
    t.Children.Add(U.Margen(U.Boton("Salir del juego",()=>Ir(6),false,31),0,12));
   }else{
    t.Children.Add(U.Texto(Recreo.Titulos[r.Tipo],18,U.Tinta,true,true));
    t.Children.Add(U.Margen(U.Texto("+"+r.XP+" XP",32,U.Verde,true,true),0,7));
    t.Children.Add(U.Texto(r.Puntos+" / "+r.Maximo+(r.Premio<0?"":"    ·    +1 "+Idioma.T(Rutina.Platos[p.Dieta.Menu[r.Premio]])),15,U.Sec,true,true));
    t.Children.Add(U.Margen(Barra((p.Experiencia-p.Piso)/(double)(p.Meta-p.Piso),318),0,14,0,8));
    t.Children.Add(U.Texto(Idioma.T("Nivel")+" "+p.Nivel+"    ·    "+p.Experiencia+" / "+p.Meta+" XP",13,U.Sec,true,true));
    t.Children.Add(U.Margen(U.Boton("Volver a jugar",()=>r.Elegir(r.Tipo)),0,15));
   }
   contenido.Children.Add(t);
  }
 }
}