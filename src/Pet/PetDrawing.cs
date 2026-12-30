// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Media;

namespace Bruma.Jardin {
    // Dibujos clave en una mesa de 177 x 177. Los puntos homólogos siguen
    // la silueta, no son píxeles. Las patas se apoyan sobre la línea 157.
    internal sealed partial class Pose {
        internal Point[] cabeza,cara,izq,der,cuerpo,brazoI,brazoD;
        internal Point cola;
        internal double X{get{return cara[1].X;}}
        internal double Y{get{return cara[1].Y;}}
        internal double Arriba{get{return cabeza[5].Y-3;}}
        internal Point Cima{get{return cabeza[5];}}
        internal Point Cuello{get{return Entre(cabeza[0],cabeza[10],.5);}}
        internal double Giro{get{return Math.Atan2(cara[2].Y-cara[0].Y,cara[2].X-cara[0].X)*180/Math.PI;}}
        internal static Point Entre(Point a,Point b,double u){return a+(b-a)*u;}
        internal static Point[] P(params double[] xy){
            Point[] v=new Point[xy.Length/2];
            for(int i=0;i<v.Length;i++)v[i]=new Point(xy[2*i],xy[2*i+1]);
            return v;
        }
        internal Pose(Point[] h,Point[] f,Point[] i,Point[] d,Point[] c,Point[] bi,Point[] bd,double x,double y){
            if(h.Length!=11||f.Length!=3||i.Length!=6||d.Length!=6||c.Length!=13||bi.Length!=6||bd.Length!=6)
                throw new ArgumentException("Contorno de mascota incompleto");
            cabeza=h;cara=f;izq=i;der=d;cuerpo=c;brazoI=bi;brazoD=bd;cola=new Point(x,y);
        }
        static Point[] Unir(Point[] a,Point[] b,double u){
            var p=new Point[a.Length];
            for(int i=0;i<p.Length;i++)p[i]=Entre(a[i],b[i],u);
            return p;
        }
        internal static Pose Mezclar(Pose a,Pose b,double u){
            if(u<=0)return a;if(u>=1)return b;
            var r=Entre(a.cola,b.cola,u);
            return new Pose(Unir(a.cabeza,b.cabeza,u),Unir(a.cara,b.cara,u),Unir(a.izq,b.izq,u),
                Unir(a.der,b.der,u),Unir(a.cuerpo,b.cuerpo,u),Unir(a.brazoI,b.brazoI,u),
                Unir(a.brazoD,b.brazoD,u),r.X,r.Y);
        }
        // Curvas cúbicas con tangente compartida y longitud limitada para
        // que los dedos y la separación de las patas conserven el trazo.
        static void Trazo(Pincel b,Point[] v,bool oreja=false,int brazo=0,string pelo="FFFFFF",int traje=-1,int cuello=-1,int manchas=0){
            var fondo=Pincel.B(pelo);
            if(brazo!=0){
                // Reservar el hombro antes de entintar. La curva queda abierta
                // en la unión con el pecho, con el extremo redondeado.
                var relleno=new StreamGeometry();
                using(var c=relleno.Open()){
                    c.BeginFigure(v[0],true,true);
                    c.LineTo(v[v.Length-1],false,false);
                    c.LineTo(v[v.Length-1]+new Vector(11*brazo,-16),false,false);
                    c.LineTo(v[0]+new Vector(6*brazo,0),false,false);
                }
                relleno.Freeze();b.d.DrawGeometry(fondo,null,relleno);
            }
            var g=new StreamGeometry();
            using(var c=g.Open()){
                c.BeginFigure(v[0],true,oreja);
                int n=v.Length;
                for(int j=0;j<(oreja?n:n-1);j++){
                    Point a=v[j],d=v[(j+1)%n];
                    Point p=j==0&&!oreja?a:v[(j+n-1)%n],q=j+2>=n&&!oreja?d:v[(j+2)%n];
                    double tope=(d-a).Length*.49;
                    Vector s=d-p,t=q-a;
                    c.BezierTo(a+s*Math.Min(.185,tope/(s.Length+.0001)),d-t*Math.Min(.185,tope/(t.Length+.0001)),d,true,true);
                }
            }
            g.Freeze();
            b.d.DrawGeometry(oreja?(pelo=="F4BC6B"?Pincel.B("B86035"):Brushes.Black):fondo,null,g);
            if(manchas!=0){
                b.d.PushClip(g);var caja=g.Bounds;
                b.Mover(caja.Left,caja.Top,caja.Width/100,0,caja.Height/100);
                if(manchas==1){
                    b.Forma("M-6 -6 H51 Q53 20 37 27 C23 38 21 51 -2 56Z","393338",null);
                    b.Forma("M54 -5 C57 18 78 15 74 44 Q90 53 108 48 L108 -6Z","E89142",null);
                    b.Forma("M86 5 Q76 28 102 40 L113 -4Z","393338",null);
                    b.E(11,74,9,12,"EDAA61");
                }else{
                    b.E(8,38,27,27,"ED9C53");b.E(94,62,25,28,"393338");b.E(22,81,12,9,"3A3439");
                }
                b.Fin();b.Fin();
            }
            if(traje>=0){
                b.d.PushClip(g);
                var rect=g.Bounds;
                double ancho=rect.Width,alto=rect.Height;
                b.Mover(rect.Left+ancho/2,rect.Top,ancho/72,0,alto/73);
                Atelier.Tela(b,traje,cuello<0);b.Fin();b.Fin();
            }
            if(pelo=="F4BC6B")b.d.DrawGeometry(null,Pincel.P(oreja?"502E27":"261D25",oreja?4.5:5.2),g);
            else if(!oreja)b.d.DrawGeometry(null,Pincel.P("000000",6.15),g);
            if(traje==51||traje==57){
                var r=g.Bounds;b.Mover(r.Left+r.Width/2,r.Top,r.Width/72,0,r.Height/73);
                Coleccion.Falda(b,traje);b.Fin();
            }
        }
        void Canela(Pincel b){
            Trazo(b,izq,true,0,"F4BC6B");Trazo(b,der,true,0,"F4BC6B");
            b.Mover(X,Y,1,Giro);
            b.Forma("M-12 -4 Q-3 -23 2 -22 Q8 -22 11 -7 C29 2 12 15 0 12 C-19 14 -25 1 -12 -4Z","FFF4D9",null);
            b.E(-27,2,5,2.8,"ED9664");b.E(27,2,5,2.8,"ED9664");
            b.Forma("M-6 5 Q-3 8 0 4 Q4 8 7 5",null,"58342B",1.9);
            b.Fin();
        }
        internal void Dibujar(Pincel b,double cerrar=0,bool carrera=false,int animal=-1,int traje=-1,int cuello=-1,bool side=false){
            string pelo=Atelier.Pelo(animal);
            if(animal==Armario.Canela)b.E(cola.X,cola.Y,10,7,"D47735","38242C",4);
            else if(animal<0)b.E(cola.X,cola.Y,6.2,5.45,"000000");
            else Atelier.Colita(b,this,animal,pelo);
            bool atrasI=carrera&&X<Cima.X-5,atrasD=carrera&&X>Cima.X+5;
            if(atrasI)Trazo(b,brazoI,false,1,pelo);
            if(atrasD)Trazo(b,brazoD,false,-1,pelo);
            if(!Armario.Dog(animal))Atelier.Orejas(b,this,animal,pelo);
            Trazo(b,cuerpo,false,0,pelo,traje,cuello,animal==34?2:0);
            if(!atrasI)Trazo(b,brazoI,false,1,pelo);
            if(!atrasD&&!side)Trazo(b,brazoD,false,-1,pelo);
            bool inclinado=Cuello.Y>cuerpo[0].Y+34;
            if(inclinado)Ajuste.Cuello(b,this,animal,cuello);
            Trazo(b,cabeza,false,0,pelo,-1,-1,animal==34?1:0);
            if(animal==Armario.Canela)Canela(b);
            else if(animal<0){Trazo(b,izq,true);Trazo(b,der,true);}
            else Atelier.Cara(b,this,animal);
            if(!inclinado)Ajuste.Cuello(b,this,animal,cuello);
            for(int i=0;i<3;i++){
                var p=cara[i];
                if(i==1)b.E(p.X,p.Y,3.85,3.15,"000000");
                else if(cerrar>.86){b.Mover(p.X,p.Y);b.Forma("M-4 1 Q0 -4 4 1",null,"100E17",2.8);b.Fin();}
                else b.E(p.X,p.Y,i==0?4.35:3.87,(i==0?4.25:4.5)*(1-.84*cerrar),"000000");
            }
        }
    }

    internal static class Baile {
        // Original keyboard poses. A key press advances the existing 1.71 s cycle only while typing.
        static Point[] P(params double[] xy){return Pose.P(xy);}
        // En orden: cabeza de mejilla a mejilla, ojos y nariz, orejas,
        // tronco con las dos patitas, brazos y extremo de la cola.
        static readonly Pose[] dibujos={
        new Pose( // 0 · primer cruce
            P(72,102, 57,97, 50,82, 50,63, 64,40, 96,31, 120,38, 132,56, 138,80, 132,96, 120,102),
            P(78,73,98,77,115,73),
            P(65,39,41,53,35,66,41,71,55,65,63,53), P(122,41,132,48,143,63,140,72,131,69,129,55),
            P(72,85,59,105,62,116,58,133,64,145,79,152,94,160,100,157,98,146,101,154,119,145,130,128,125,86),
            P(61,95,52,110,47,118,49,124,56,124,62,114),P(123,96,136,98,142,104,139,110,131,115,130,121),87,130),
        new Pose( // 1
            P(71,103,55,98,48,83,48,66,62,41,96,31,120,39,130,57,137,81,132,94,118,100),
            P(75,75,95,78,112,73),
            P(61,40,39,62,36,72,43,77,55,67,61,56),P(120,39,134,48,144,63,143,70,133,65,126,55),
            P(70,84,59,106,61,119,57,135,63,146,79,152,94,160,100,157,99,147,102,153,121,146,129,127,119,87),
            P(61,97,52,103,49,113,52,121,59,120,62,112),P(121,97,135,103,142,107,142,115,136,119,126,116),90,130),
        new Pose( // 2 · reposo
            P(67,100,52,96,44,81,44,61,57,38,91,28,115,36,126,56,133,79,127,93,113,98),
            P(71,71,91,74,108,69),
            P(60,37,48,45,39,62,43,74,57,71,62,55),P(115,36,139,46,146,56,143,63,130,61,123,51),
            P(71,81,57,106,61,115,55,131,60,143,76,157,86,155,89,148,97,148,101,155,111,155,129,130,129,85),
            P(61,97,50,100,44,112,49,118,56,117,61,111),P(120,94,135,97,144,105,145,114,138,116,126,111),90,128),
        new Pose( // 3 · salto
            P(64,100,49,95,42,80,42,61,56,38,87,28,111,35,123,53,129,78,125,92,112,97),
            P(69,70,89,74,106,69),
            P(57,37,44,45,34,62,37,71,50,68,56,56),P(110,34,127,44,137,57,137,67,127,69,121,53),
            P(69,84,55,105,59,113,52,127,54,145,59,152,72,148,84,146,96,148,108,154,116,151,128,129,124,82),
            P(55,95,48,96,45,103,48,111,55,113,60,110),P(117,93,129,92,138,99,140,108,136,112,124,110),90,124),
        new Pose( // 4
            P(62,98,48,94,40,81,39,63,54,38,85,27,108,34,120,53,127,78,123,92,110,96),
            P(66,70,86,72,103,68),
            P(55,36,42,43,31,61,34,71,47,68,54,54),P(109,34,123,45,132,59,130,68,120,65,117,52),
            P(68,81,53,104,59,112,52,125,49,141,55,149,67,145,85,143,101,144,115,149,124,145,129,125,117,84),
            P(51,93,45,95,43,103,47,109,55,111,60,110),P(116,92,127,92,138,100,139,109,134,112,123,110),90,126),
        new Pose( // 5
            P(60,100,45,95,38,83,37,64,51,40,82,29,105,35,118,53,126,79,121,92,107,98),
            P(64,72,84,76,101,71),
            P(52,38,37,47,26,66,30,75,44,72,51,57),P(109,39,119,49,127,65,125,72,117,68,115,55),
            P(64,82,50,108,57,111,49,123,45,143,53,147,67,143,83,141,102,142,119,147,126,143,129,126,113,86),
            P(48,94,40,94,39,103,44,108,52,108,57,103),P(112,94,126,92,139,97,141,104,136,109,118,107),132,121),
        new Pose( // 7 · apoyo ancho
            P(52,106,37,99,30,85,29,66,43,47,76,36,98,41,112,60,119,87,115,100,99,107),
            P(58,81,78,86,95,82),
            P(48,45,29,50,23,62,30,73,45,74,56,63),P(105,49,123,52,131,61,127,72,112,73,109,62),
            P(61,88,42,109,49,110,44,122,41,144,49,148,63,144,79,143,101,144,121,148,128,142,127,127,105,89),
            P(42,98,33,99,34,106,39,111,45,111,49,108),P(108,98,121,97,128,100,129,108,126,112,111,111),135,136),
        new Pose( // 9
            P(56,101,42,96,35,84,34,64,50,41,82,30,105,37,117,54,123,81,118,94,104,100),
            P(60,72,79,76,97,72),
            P(51,39,36,48,26,68,31,81,45,78,52,61),P(102,35,117,46,127,63,125,74,115,69,111,51),
            P(64,85,46,106,49,110,42,122,48,142,54,149,63,149,75,141,87,140,100,150,109,148,117,126,114,84),
            P(46,94,39,95,38,103,43,109,50,109,54,103),P(109,95,116,95,118,99,117,106,115,110,113,111),91,129),
        new Pose( // 10
            P(57,98,45,94,39,81,44,63,56,42,81,29,111,37,123,54,127,79,119,94,105,100),
            P(60,70,76,75,97,72),
            P(54,41,40,49,33,66,38,72,46,70,50,55),P(110,37,123,44,135,63,132,76,117,77,109,62),
            P(65,83,47,104,48,110,43,123,51,138,57,150,67,150,78,143,88,144,96,153,105,151,120,127,115,85),
            P(47,91,41,95,39,104,44,109,53,109,56,101),P(112,96,117,95,120,102,119,109,118,112,117,114),80,130),
        new Pose( // 11 · manos juntas
            P(60,95,49,91,43,77,50,61,62,40,86,27,118,36,129,54,132,79,124,95,108,100),
            P(66,66,82,72,102,70),
            P(61,40,47,49,37,61,40,69,51,67,56,54),P(117,36,130,46,137,61,134,77,117,78,111,60),
            P(66,80,53,102,53,111,47,122,52,135,65,142,81,152,84,143,82,152,90,155,105,147,124,129,119,85),
            P(55,92,46,100,44,109,50,115,58,113,60,102),P(116,96,120,97,122,102,122,108,121,112,121,115),72,132),
        new Pose( // 13 · giro de la cadera
            P(64,93,55,89,49,73,55,58,67,39,92,27,123,36,136,55,139,79,129,97,111,102),
            P(70,65,86,72,106,71),
            P(72,32,53,34,45,42,46,52,55,57,61,44),P(125,38,136,46,135,65,123,74,113,69,114,51),
            P(70,80,58,95,53,107,54,124,65,140,79,149,83,149,89,142,83,150,90,157,109,148,126,129,119,88),
            P(62,93,59,111,64,123,74,123,76,114,70,104),P(115,88,119,86,120,89,120,94,117,96,115,98),57,132),
        new Pose( // 15 · media vuelta
            P(74,95,64,91,56,77,61,60,72,40,98,27,130,36,143,53,145,77,137,93,121,99),
            P(77,67,93,72,114,70),
            P(76,36,58,40,50,50,52,61,62,64,69,50),P(131,36,142,46,139,61,127,70,118,66,118,48),
            P(80,79,65,92,58,105,56,122,64,138,70,149,82,150,95,142,90,151,99,157,115,148,130,129,123,85),
            P(71,92,67,120,71,129,80,129,83,120,79,110),P(119,86,123,84,125,87,124,91,121,93,118,95),51,120),
        new Pose( // 16
            P(80,96,69,92,62,78,67,59,78,40,101,27,133,35,147,52,150,76,143,91,128,98),
            P(83,68,99,72,119,69),
            P(80,38,64,45,54,59,56,68,67,71,73,55),P(133,36,145,46,144,62,133,72,124,65,126,50),
            P(81,82,70,94,66,106,59,124,59,139,64,147,78,144,92,144,101,153,113,155,124,144,134,131,130,86),
            P(76,91,65,115,65,128,74,130,81,123,81,112),P(124,84,127,83,130,87,129,91,125,93,123,95),54,114),
        new Pose( // 17
            P(84,99,73,95,65,83,68,66,80,44,104,29,135,36,149,54,153,78,147,94,132,99),
            P(87,70,103,75,123,71),
            P(81,42,69,51,62,63,63,72,71,73,75,58),P(136,37,150,50,150,65,140,76,130,73,129,54),
            P(85,85,75,98,64,111,59,128,54,143,60,147,77,143,98,143,113,149,124,153,132,143,141,131,136,85),
            P(81,96,68,104,61,120,67,127,73,125,79,114),P(128,84,131,84,134,87,133,91,130,93,127,95),59,117),
        new Pose( // 18 · impulso
            P(90,106,78,101,71,89,73,70,82,48,108,34,137,39,153,55,158,78,152,97,137,104),
            P(91,78,108,82,128,77),
            P(85,44,77,53,72,63,71,72,77,72,80,57),P(138,40,153,51,161,68,158,82,145,81,137,67),
            P(91,87,77,99,66,108,56,125,48,147,61,148,82,146,103,146,121,149,137,152,141,137,145,122,140,90),
            P(83,98,70,96,57,104,55,115,61,118,75,113),P(140,100,149,105,152,115,149,121,145,120,142,117),51,131),
        new Pose( // 19 · cambio de lado
            P(97,104,85,100,76,87,75,68,87,47,113,34,140,39,155,58,164,84,159,99,146,106),
            P(105,77,126,82,142,78),
            P(94,40,78,50,70,68,73,80,90,78,96,61),P(149,46,160,56,168,71,167,80,158,81,155,65),
            P(92,88,75,102,67,111,56,126,46,146,60,148,82,146,109,146,127,148,142,151,142,137,145,121,144,88),
            P(86,96,70,93,60,99,56,108,61,111,79,109),P(144,101,153,104,157,110,154,116,148,117,143,117),54,137),
        new Pose( // 21 · extensión
            P(98,102,85,98,76,86,74,68,86,44,119,30,144,36,157,54,164,80,159,94,146,101),
            P(104,71,124,76,141,72),
            P(92,39,76,48,67,67,71,77,88,75,95,58),P(144,34,158,44,171,60,168,73,157,72,153,55),
            P(94,85,77,99,67,113,58,127,51,150,65,150,85,147,112,147,132,150,138,147,140,135,146,116,143,89),
            P(85,93,66,90,57,96,56,104,62,107,77,106),P(154,97,159,106,154,114,146,112,145,104,149,97),62,133),
        new Pose( // 23 · recogida
            P(97,96,82,92,73,79,73,57,86,35,118,25,142,32,155,51,158,76,153,89,141,96),
            P(96,67,117,70,133,65),
            P(86,33,69,43,61,60,66,72,84,68,89,52),P(143,32,154,40,164,57,160,68,150,65,148,49),
            P(94,84,75,98,70,111,61,129,64,152,76,153,87,147,110,146,123,152,132,151,136,140,143,120,140,86),
            P(82,88,65,88,56,96,55,105,61,108,76,103),P(148,95,154,102,151,112,142,112,137,103,141,94),80,133),
        new Pose( // 24 · final
            P(90,96,78,92,68,79,66,58,79,35,112,25,136,31,149,48,155,74,149,89,137,95),
            P(93,66,113,70,130,65),
            P(81,33,66,43,59,61,64,71,80,69,85,52),P(135,30,151,41,158,57,156,66,146,64,143,49),
            P(87,83,72,100,71,112,64,131,73,146,77,156,87,155,94,145,108,145,114,153,126,153,141,127,135,84),
            P(78,91,65,94,58,101,59,110,65,112,76,106),P(144,96,150,104,146,113,138,112,134,104,138,95),85,133),
        new Pose( // 25
            P(84,99,69,94,59,80,59,60,72,37,103,27,130,33,144,51,147,77,142,93,128,100),
            P(87,69,107,72,124,68),
            P(75,35,62,44,51,61,54,74,66,72,74,54),P(131,34,145,44,153,60,151,70,142,67,139,53),
            P(81,82,68,103,65,114,58,131,65,145,80,156,91,156,95,146,98,153,108,158,120,151,134,130,129,86),
            P(72,94,59,99,52,110,54,117,61,117,69,109),P(128,97,130,105,135,111,141,111,143,102,138,95),84,132)
        };
        static readonly double[] claves={0,1,2,3,4,5,7,9,10,11,13,15,16,17,18,19,21,23,24,25,26};
        static readonly int[] tiempos={0,30,70,100,130,170,200,230,270,300,330,370,400,430,470,500,530,570,600,630,670,700,730,770,800,830,870,900,930,970,1000,1030,1070,1100,1130,1170,1200,1230,1270,1300,1330,1370,1400,1430,1470,1500,1530,1570,1600,1630,1670,1710};
        static readonly double[] pasos={0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,
            0,2,3,4,5,6,7,7.62,8.33,9,11,12,13,14,15,16,17,17.5,18,20,21,22,23,24,25,26};
        internal const int Duracion=1710;
        internal static Pose Quieto{get{return dibujos[2];}}
        internal static Pose Dibujo(double cuadro){
            if(cuadro>=26)return dibujos[0];
            int i=0;while(cuadro>claves[i+1])i++;
            return Pose.Mezclar(dibujos[i],dibujos[(i+1)%dibujos.Length],(cuadro-claves[i])/(claves[i+1]-claves[i]));
        }
        internal static Pose En(long ms){
            int t=(int)((ms+70)%Duracion);
            int i=0;while(t>=tiempos[i+1])i++;
            double u=(double)(t-tiempos[i])/(tiempos[i+1]-tiempos[i]);
            double a=pasos[i],b=i==25?26:pasos[i+1];
            // Cuando la repetición saltea un dibujo, repartimos el giro
            // entre los dos instantes vecinos sin acelerar a mitad de tramo.
            // Dejar ver el acento de la pose antes de pasar al dibujo siguiente.
            if(a==2||a==5||a==10||a==16||a==21||a==25)
                u=Descanso.S(u,.24,1);
            return Pose.Mezclar(Dibujo(a),Dibujo(b),u);
        }
    }
}

