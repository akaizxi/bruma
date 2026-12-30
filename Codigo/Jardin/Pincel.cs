// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Media;
using System.Collections.Generic;

namespace Bruma.Jardin {
    // Siluetas vectoriales compartidas entre el escritorio, el probador y los sobres.
    internal sealed class Pincel {
        internal const string T="443633",W="FFFDF6",N="EEA16E",R="ED8278",L="AB9DCE",M="97C5A7",O="F3C664";
        internal static void Vaciar(){tintas.Clear();trazos.Clear();plumas.Clear();}
        static readonly Dictionary<string,Brush> tintas=new Dictionary<string,Brush>();
        static readonly Dictionary<string,Geometry> trazos=new Dictionary<string,Geometry>();
        static readonly Dictionary<string,Pen> plumas=new Dictionary<string,Pen>();
        internal readonly DrawingContext d;
        internal Pincel(DrawingContext contexto){d=contexto;}
        internal static Brush B(string color){
            if(color==null)return null;
            Brush b;
            if(!tintas.TryGetValue(color,out b)){
                string[] tonos=color.Split('/');
                b=tonos.Length==1?D.B(color):(Brush)new LinearGradientBrush(D.C(tonos[0]),D.C(tonos[1]),85);
                b.Freeze();tintas[color]=b;
            }
            return b;
        }
        internal static Pen P(string tono,double ancho){
            if(tono==null)return null;
            string k=tono+ancho.ToString(System.Globalization.CultureInfo.InvariantCulture);Pen pl;
            if(!plumas.TryGetValue(k,out pl)){
                pl=new Pen(B(tono),ancho){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
                pl.Freeze();plumas[k]=pl;
            }
            return pl;
        }
        static Geometry G(string forma){
            Geometry g;
            if(!trazos.TryGetValue(forma,out g)){g=Geometry.Parse(forma);g.Freeze();trazos[forma]=g;}
            return g;
        }
        internal void Clip(string forma){d.PushClip(G(forma));}
        internal void Forma(string forma,string relleno=null,string borde=T,double a=3.3){d.DrawGeometry(B(relleno),P(borde,a),G(forma));}
        internal void E(double x,double y,double rx,double ry,string color,string borde=null,double a=3.1){
            d.DrawEllipse(B(color),P(borde,a),new Point(x,y),rx,ry);
        }
        internal void Caja(double x,double y,double w,double h,double r,string color,string borde=null,double a=3){
            d.DrawRoundedRectangle(B(color),P(borde,a),new Rect(x,y,w,h),r,r);
        }
        internal void Linea(double x,double y,double u,double v,string color=T,double a=3){
            d.DrawLine(P(color,a),new Point(x,y),new Point(u,v));
        }
        internal void Mover(double x,double y,double s=1,double giro=0,double? vertical=null){
            double q=giro*Math.PI/180,c=Math.Cos(q),a=Math.Sin(q),sy=vertical??s;
            d.PushTransform(new MatrixTransform(s*c,s*a,-sy*a,sy*c,x,y));
        }
        internal void Alfa(double a){d.PushOpacity(Math.Max(0,Math.Min(1,a)));}
        internal void Fin(){d.Pop();}
        internal void Luz(double x,double y,double s,string color=O){
            Mover(x,y,s);Forma("M0 -11 Q1 -2 9 0 Q1 2 0 11 Q-1 2 -9 0 Q-1 -2 0 -11Z",color,null);Fin();
        }
        internal void Estrella(double x,double y,double s,string color=O,double r=0){
            Mover(x,y,s,r);Forma("M-3 -9 Q0 -16 3 -9 L5 -5 11 -4 Q15 -3 12 1 L8 5 9 11 Q9 15 5 13 L0 10 -5 13 Q-10 15 -9 10 L-8 5 -12 1 Q-16 -3 -11 -4 L-6 -5Z",color,T,2.4);
            E(-3,-3,1.8,1.4,"FFF6C2");Fin();
        }
        internal void Corazon(double x,double y,double s,string color=R){
            Mover(x,y,s);
            Forma("M0 12 C-25 -5 -7 -16 0 -7 C7 -16 25 -5 0 12Z",color,"CF4E71",1.6);
            E(-6,-4,2,1.4,"FFDFDC");Fin();
        }
        internal void Comida(int id){
            if(id==0){
                Forma("M-1 -14 C8 -22 25 -17 23 0 C21 15 12 30 0 24 Q-9 29 -15 20 C-26 9 -29 -16 -14 -17 Q-9 -19 -1 -14Z","ED6A55");
                Forma("M0 -11 Q-1 -20 4 -24",null,T,3.7);
                Forma("M-1 -16 Q-17 -15 -18 -27 Q-4 -30 -1 -16Z","87BC80",T,2.6);
                Forma("M-16 -6 Q-20 -1 -16 7",null,"FFDCB6",3.4);
            }else if(id==1){
                Mover(0,0,1,-26);
                Forma("M-15 -9 C-22 -26 -39 -12 -30 -1 C-42 10 -24 25 -15 10 L15 10 C25 25 42 11 31 0 C42 -11 25 -25 15 -9Z","ECA45B");
                Forma("M-28 -7 Q-22 -14 -18 -5 L16 -5",null,"FFDA98",3.3);
                for(int x=-9;x<=9;x+=9)E(x,1,1.8,2,"9D5C3B");Fin();
            }else{
                Mover(0,1,1,-39);
                Forma("M-24 -5 C-35 -18 -45 -1 -37 1 C-41 12 -28 13 -23 5 H0 V-5Z",W);
                Forma("M-19 -1 C-16 -20 17 -30 27 -14 C41 8 23 26 3 19 Q-16 14 -19 -1Z","E59B50");
                Forma("M0 -10 Q12 -19 18 -11",null,"FFDF96",4.7);
                E(19,6,2,2,"BC6A37");E(10,11,2,2,"BC6A37");Fin();
            }
        }
        internal void Lazo(string tono){
            Forma("M-2 -5 C-21 -22 -35 -23 -32 -7 L-29 12 Q-27 23 0 6 Q31 28 32 10 L30 -12 Q25 -25 -2 -5Z",tono);
            Forma("M-15 -4 L-6 0 -15 5 M15 -4 L6 0 15 5",null,T,2.4);
            Forma("M-8 -4 Q-5 -11 4 -8 Q10 -6 8 5 Q5 10 -5 8 Q-9 6 -8 -4Z",tono,T,3.2);
        }
        internal void Pato(bool pollito,bool duerme=false){
            E(0,22,23,4,"33432A43");
            Forma("M-20 7 Q-29 -17 -7 -24 C10 -31 25 -16 21 2 L28 -1 Q27 28 -3 23 Q-19 23 -20 7Z","FFD572");
            Forma("M3 3 Q19 -1 14 9 Q9 16 1 13","FFCF57","DE9146",2.3);
            if(duerme)Forma("M-16 -7 Q-13 -4 -10 -7",null,T,2.4);else E(-13,-7,2.7,3.3,T);
            E(-6,-1,4.3,2.5,"FF8990");
            E(-22,0,7,4,"FF9763",T,2.5);
            if(pollito)Forma("M-3 -23 Q0 -29 5 -29 M-3 -23 L-6 -29",null,T,2.5);
        }
        internal void Accesorio(int id){
            if(id>=36){Sastreria.Pieza(this,id);return;}
            if(id>=18){Atelier.Miniatura(this,id);return;}
            switch(id){
            case 0:
                Forma("M0 18 Q7 2 -2 -9",null,T,5);
                Forma("M-1 0 Q-31 8 -32 -22 Q-7 -26 -1 0Z","B5CD87");
                Forma("M1 7 Q5 -22 30 -17 Q28 8 1 7Z",M);
                Forma("M-18 -12 L-2 0 M17 -7 L4 3",null,"49846A",2.5);
                break;
            case 1:Lazo("EB786C");break;
            case 2:case 16:Pato(id==16);break;
            case 3:
                Forma("M-32 8 C-48 -2 -34 -24 -6 -23 C19 -24 45 -12 31 10Z","BD8AA3");
                Caja(-32,5,64,12,6,"85488E",T);Linea(-2,-23,1,-29,T,5);Estrella(16,-7,.57);break;
            case 4:
                Forma("M-34 11 C-38 -36 38 -36 34 11",null,T,13);
                Forma("M-34 11 C-38 -36 38 -36 34 11",null,L,7);
                for(int j=-1;j<=1;j+=2){
                    Caja(33*j-8,0,16,27,7,"A59ACC",T,3);
                    E(35*j,12,3,5,"F8E1FF");
                }break;
            case 5:
                Forma("M-29 12 L-35 -18 -15 -4 0 -26 15 -4 35 -18 29 12Z","F5CC71");
                Caja(-29,10,58,10,5,O,T);E(0,4,7,8,R,T,2.5);
                E(-34,-18,4,4,O,T,2);E(34,-18,4,4,O,T,2);E(0,-26,4,4,O,T,2);break;
            case 6:
                Forma("M-23 7 Q-13 -33 16 -30 L11 -17 25 7Z","8B7AA7");Caja(-34,5,68,13,6,"8059B9",T);
                Forma("M-21 -3 L20 -3 25 5 -25 5Z",R,T,2);Estrella(4,1,.72);Luz(-4,-16,.55,W);break;
            case 7:
                for(int j=0;j<7;j++){Mover(0,0,1,j*360.0/7);E(0,-15,9,13,"FFFCFB",T,2.5);Fin();}
                E(0,0,11,11,O,T,2.7);E(-3,-4,2,2,W);break;
            case 8:
                E(0,2,32,10,null,T,12);E(0,2,32,10,null,O,6);Luz(-14,-7,.85,W);Luz(21,-9,.81,"FFFFAE");break;
            case 9:
                Forma("M10 1 Q14 23 30 22 L34 6 17 -8Z","5E9CD1");Forma("M-36 -9 Q-33 -17 -7 -13 Q8 -10 28 -13 C42 -16 43 13 29 12 Q-3 16 -31 11 Q-41 8 -36 -9Z","8CB4CD");
                Forma("M-22 -11 L-27 8 M-16 -11 L-21 9 M27 -10 L21 10",null,"EBF2EE",3);break;
            case 10:Lazo("DB6259");break;
            case 11:
                Forma("M-36 -12 Q0 -7 36 -12 Q29 8 0 24 Q-28 11 -36 -12Z","B3A3D2");
                Luz(0,6,.76,W);Luz(-14,0,.35,W);Luz(17,-1,.4,W);break;
            case 12:
                Caja(-37,-12,74,15,7,R,T);E(0,6,17,17,"F6C565",T);
                Linea(-15,4,15,4,T,2.6);E(0,11,3,3,T);Linea(0,11,0,20,T,2.5);break;
            case 13:
                E(20,5,10,11,null,T,8);E(20,5,10,11,null,"E294A4",3.3);
                Forma("M-22 -7 Q-25 25 -6 24 H6 Q22 24 21 -7Z","E59887");
                E(0,-8,22,6,"8E5353",T,2.5);Corazon(0,9,.65,W);
                Forma("M-8 -16 Q-15 -20 -8 -28 M6 -16 Q1 -20 6 -26",null,W,3);break;
            case 14:
                E(0,-8,11,22,M,T);E(-13,-5,9,13,"ADE28A",T);E(13,-9,8,15,"B3EC86",T);
                Forma("M-22 0 L-16 24 H15 L21 0Z","FF9F79");Caja(-24,-3,48,8,3,"FFBC91",T,2.8);
                E(-7,13,1.7,2.1,T);E(7,13,1.7,2.1,T);break;
            case 15:
                Forma("M-22 16 L-21 -6 C-21 -33 21 -32 21 -6 L26 19 Q20 25 12 17 Q2 28 -6 18 Q-22 27 -22 16Z","F6F1ED");
                E(-9,-4,2.5,4,T);E(7,-4,2.5,4,T);E(0,3,2.7,3.3,T);
                E(-14,3,4,2,"FFB7BC");E(14,3,4,2,"FFB7BC");break;
            case 17:
                Forma("M-3 -26 C-38 -22 -33 29 2 24 Q24 23 27 3 C4 17 -11 -9 -3 -26Z","F4CB68");
                Forma("M-20 0 Q-17 5 -14 0",null,T,2);Estrella(16,-15,.71,"FFE58C");break;
            }
        }
    }
}
