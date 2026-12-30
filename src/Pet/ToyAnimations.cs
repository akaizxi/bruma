// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
namespace Bruma.Jardin{
    internal sealed partial class Paseo {
        void MascotaEn(Pincel b,int[] ropa,Pose pose,double x,double y,double k){
            b.Alfa(amigo.OpacidadSala);b.Mover(x-110*k,y-199*k,k);
            amigo.Pintar(b,pose,ropa,false);b.Fin();b.Fin();
        }
        void Jugar(Pincel b,double t,int[] ropa){
            int id=ropa[4];
            if(id==32){Tunel(b,t,ropa);return;}
            if(id==33){Abrazo(b,t,ropa);return;}
            if(id==34){Lana(b,t,ropa);return;}
            // El zorro se agazapa, da un salto y alcanza el ratón al caer.
            double u=id==35&&t<1.32?1.32*S((t-.21)/1.11):t;
            var z=Carrera.Evaluar(u,destino,altura,Mochi.EscalaDe(ropa));
            double salto=id==35?23*Math.Sin(Math.PI*L((u-.51)/.6)):0;
            Sombra(b,z.X,z.Y,(z.Tamano/.868)*(1-salto*.009));
            double sombra=1-L((217-z.Pelota.Y)/147);
            b.E(z.Pelota.X,231,7+6*sombra,2+sombra,"37392833");
            MascotaEn(b,ropa,z.Perro,z.X,z.Y-salto,z.Tamano);
            double x=z.Pelota.X,y=z.Pelota.Y;
            if(id==35){
                double corre=1-S((t-.65)/.5);
                x+=corre*(180+destino*1.35*(.5+.5*S(t/.91))-x);
                y+=corre*(219-5*Math.Abs(Math.Sin(t*12))-y);
                b.Mover(x,y,destino<0?1:-1,0,1);
                Rutina.Objeto(b,id,0,0,z.Radio,7*Math.Sin(t*10));b.Fin();
            }else Rutina.Objeto(b,id,x,y,z.Radio,z.Giro);
        }
        static Pose Manos(double f,bool dos,int lado){
            Pose p=Baile.Quieto;
            var iz=dos?Pose.P(61,97,49,102,54,125,76,131,83,121,68,111):p.brazoI;
            var de=dos?Pose.P(120,96,130,103,124,125,103,131,96,120,112,110):
                Pose.P(120,95,134,95,149,109,152,127,143,129,123,114);
            var gesto=new Pose(p.cabeza,p.cara,p.izq,p.der,p.cuerpo,iz,de,p.cola.X,p.cola.Y);
            return Pose.Mezclar(p,Carrera.Frente(gesto,lado),f);
        }
        void Abrazo(Pincel b,double t,int[] ropa){
            double dar=S((t-.09)/.89),soltar=S((t-2.91)/.78);
            double a=dar-soltar,latido=a*Math.Pow(Math.Sin(3.8*t),2);
            double x=180+destino*(1-a),y=215-26*a-46*Math.Sin(a*Math.PI)-latido*3;
            Sombra(b,180,230,1);
            b.Alfa(S(t/.18)*(1-S((t-3.48)/.34)));
            b.E(x,231,16,3,"30392833");b.Fin();
            MascotaEn(b,ropa,Manos(a,true,1),180,230-3*latido,.868);
            b.Alfa(S(t/.18)*(1-S((t-3.48)/.34)));
            Rutina.Objeto(b,33,x,y,1.19,-12*(1-a)+3*latido);
            if(a>.75){
                b.Alfa(S((a-.75)/.25));
                for(int j=-1;j<=1;j+=2){
                    b.Mover(180+17*j,y+4,j,0,1);
                    b.Forma("M8 -6 Q-6 -10 -6 0 Q-6 9 8 6",Atelier.Pelo(33),"000000",3.9);b.Fin();
                }
                b.Fin();
            }
            if(t>1&&t<2.8)b.Corazon(239,123-(t-1)*25,.82*Math.Sin((t-1)*Math.PI/1.8));
            b.Fin();
        }
        void Lana(Pincel b,double t,int[] ropa){
            int lado=Math.Sign(destino);
            double u=L((t-.59)/2.73)*3;
            double golpe=Math.Pow(.5+.5*Math.Cos(2*Math.PI*u),3)*S(t/.59)*(1-S((t-3.3)/.4));
            double distancia=103+Math.Abs(destino)*.29;
            double avance=Math.Abs(Math.Sin(Math.PI*u));
            double radio=distancia-(distancia-69)*S(t/.59)+(distancia-69)*avance;
            double x=180+lado*radio,y=217-20*S(t/.59)*(1-avance)-65*(1-S(t/.59))+15*S((t-3.35)/.47);
            double z=180+lado*golpe*7;
            Sombra(b,z,230,1);
            MascotaEn(b,ropa,Manos(golpe,false,lado),z,230,.868);
            b.Alfa(S(t/.21)*(1-S((t-3.39)/.43)));
            b.E(x,232,14,2.7,"37392833");
            b.Mover(x,230,lado*(1-.4*avance),0,1);
            b.Forma("M0 -6 Q12 5 24 -1 C38 -9 38 6 27 5 Q20 3 27 -2 Q39 -10 47 1",null,"AC486E",2.5);b.Fin();
            b.Linea(x,y+11,x,227,"B34B70",2.4);
            Rutina.Objeto(b,34,x,y,1,lado*(radio-69)*3.8);b.Fin();
        }
        static void Aro(Pincel b,double x,double y,double escala,bool frente){
            b.Mover(x,y,escala);
            if(!frente){
                b.E(0,0,57,64,"315A64","303746",4.8);
                b.E(0,0,51,58,null,"6CAC94",6);
            }else{
                b.E(0,0,58,66,null,"243642",13);
                b.E(0,0,58,66,null,"83D9BB",7);
                b.Forma("M-42 -45 Q-32 -59 -17 -62",null,"E4FFE4",4);
            }
            b.Fin();
        }
        void Tunel(Pincel b,double t,int[] ropa){
            double a=S(t/.34)*(1-S((t-3.37)/.45));
            double x=180+destino*.84,y=231-66*a;
            double ida=S((t-.06)/1.25),salida=S((t-1.55)/1.48);
            double viaje=ida-salida;
            double h=16*Math.Abs(Math.Sin(ida*Math.PI*2))+18*Math.Abs(Math.Sin(salida*Math.PI*2));
            double k=.868-.31*ida+.31*S((t-1.5)/.9);
            double px=180+(x-180)*viaje,py=230-25*viaje-h;
            if(a>.001)Aro(b,x,y,a,false);
            Sombra(b,px,230-25*viaje,k/.868-h/82);
            var pose=Pose.Mezclar(Baile.Quieto,Baile.Dibujo(5),h/20);
            // Mientras está en el centro del aro, pasa de detrás a delante.
            if(a>.001&&t>=1.52)Aro(b,x,y,a,true);
            MascotaEn(b,ropa,pose,px,py,k);
            if(a>.001&&t<1.52)Aro(b,x,y,a,true);
        }
    }
}