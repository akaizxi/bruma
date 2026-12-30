// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;

namespace Bruma.Jardin {
 internal sealed partial class Pose {
  // Reposo, mimos y bocados. La cabeza conserva siempre su contorno y los pies
  // quedan sobre la misma línea de suelo. Los brazos rodean el alimento.
  static readonly Point[] tomarI=P(60,97,55,108,60,118,73,122,80,116,74,107);
  static readonly Point[] tomarD=P(120,96,127,108,121,119,108,122,100,116,106,105);
  static readonly Point[] alzarI=P(61,96,55,103,62,111,76,111,81,104,74,98);
  static readonly Point[] alzarD=P(121,95,126,101,120,109,107,110,101,104,107,97);
  static double Pausa(double t,double a,double b,double c,double d){
   return Descanso.S(t,a,b)*(1-Descanso.S(t,c,d));
  }
  static Point[] Inclinar(Point[] puntos,double x,double y,double angulo){
   double a=Math.Cos(angulo),s=Math.Sin(angulo);
   var r=new Point[puntos.Length];
   for(int i=0;i<r.Length;i++){
    double dx=puntos[i].X-90,dy=puntos[i].Y-93;
    r[i]=new Point(90+x+a*dx-s*dy,93+y+s*dx+a*dy);
   }
   return r;
  }
  internal static Pose Reposo(double t,double mimo,double bocado,out double ojos){
   var p=Baile.Quieto;
   double fase=t%13.4;
   double mira=Pausa(fase,3.2,3.56,4.6,4.95)-.8*Pausa(fase,8.3,8.68,9.8,10.23);
   double parpadeo=Pausa(fase,2.04,2.12,2.17,2.25)+Pausa(fase,5.1,5.18,5.2,5.28)
        +Pausa(fase,5.38,5.44,5.46,5.54)+Pausa(fase,10.88,10.95,11,11.1);
   double aire=Pausa(t%3.47,.08,1.33,1.37,3.35);
   double tomar=Pausa(bocado,0,.3,1.24,1.63);
   double alzar=Pausa(bocado,.22,.52,1.16,1.44);
   double mordida=Pausa(bocado,.39,.54,.58,.76)+Pausa(bocado,.8,.91,.98,1.16);
   mira*=1-Math.Max(mimo,tomar);
   ojos=Math.Min(1,Math.Max(parpadeo,Math.Max(mordida,mimo)));
   double dx=1.3*mira,dy=-1.55*aire+1.7*tomar+2.9*mordida-2.4*mimo;
   double g=.073*mira-.115*mimo+.035*mordida;
   double oreja=Pausa(fase,7.27,7.4,7.42,7.67);
   var caraNueva=Inclinar(p.cara,dx+1.15*mira,dy+.4*mordida,g);
   var izquierda=Unir(p.brazoI,Unir(tomarI,alzarI,alzar),tomar);
   var derecha=Unir(p.brazoD,Unir(tomarD,alzarD,alzar),tomar);
   return new Pose(Inclinar(p.cabeza,dx,dy,g),caraNueva,
     Inclinar(p.izq,dx,dy-.5*aire-1.8*oreja,g),Inclinar(p.der,dx,dy-.5*aire,g),
     p.cuerpo,izquierda,derecha,p.cola.X,p.cola.Y);
  }
  internal static void Bocadito(Pincel b,int plato,int animal,double c){
   if(c<0||c>1.46)return;
   double acercar=Descanso.S(c,0,.29),subir=Descanso.S(c,.22,.52)*(1-Descanso.S(c,1.08,1.34));
   double mordida1=Descanso.S(c,.51,.6),mordida2=Descanso.S(c,.91,1.04);
   double x=90-16*(1-acercar),y=113+18*(1-acercar)-18*subir;
   double escala=(.45+.06*acercar-.17*mordida1)*(1-mordida2);
   if(escala>0){
    b.Alfa(acercar);b.Mover(x,y,escala,-8+12*acercar);Rutina.Plato(b,plato);b.Fin();b.Fin();
   }
   double mano=acercar*(1-Descanso.S(c,1,1.25));
   if(mano>0)foreach(int lado in new[]{-1,1}){
    b.Mover(x+lado*(14-5*mordida1),y+5,mano,lado*22);
    b.E(0,0,6.2,7.4,Atelier.Pelo(animal),"161117",3);b.Fin();
   }
   for(int i=0;i<4;i++){
    double u=(c-(i<2?.53:.95))/.36;
    if(u<=0||u>=1)continue;
    int signo=i%2==0?-1:1;
    b.E(90+signo*(6+13*u),91+21*u*u-8*u,2*(1-u),2.5*(1-u),i%2==0?"CC7147":"F3BB65");
   }
  }
 }
}
