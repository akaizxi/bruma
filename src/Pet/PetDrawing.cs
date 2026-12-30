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
            b.d.DrawGeometry(oreja?Pincel.B("B86035"):fondo,null,g);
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
            b.d.DrawGeometry(null,Pincel.P(oreja?"502E27":"261D25",oreja?4.5:5.2),g);
            if(traje==51||traje==57){
                var r=g.Bounds;b.Mover(r.Left+r.Width/2,r.Top,r.Width/72,0,r.Height/73);
                Coleccion.Falda(b,traje);b.Fin();
            }
        }
        void Canela(Pincel b){
            Trazo(b,izq,true);Trazo(b,der,true);
            b.Mover(X,Y,1,Giro);
            b.Forma("M-12 -4 Q-3 -23 2 -22 Q8 -22 11 -7 C29 2 12 15 0 12 C-19 14 -25 1 -12 -4Z","FFF4D9",null);
            b.E(-27,2,5,2.8,"ED9664");b.E(27,2,5,2.8,"ED9664");
            b.Forma("M-6 5 Q-3 8 0 4 Q4 8 7 5",null,"58342B",1.9);
            b.Fin();
        }
        internal void Dibujar(Pincel b,double cerrar=0,bool carrera=false,int animal=-1,int traje=-1,int cuello=-1){
            string pelo=Atelier.Pelo(animal);
            if(animal<0)b.E(cola.X,cola.Y,10,7,"D47735","38242C",4);
            else Atelier.Colita(b,this,animal,pelo);
            bool atrasI=carrera&&X<Cima.X-5,atrasD=carrera&&X>Cima.X+5;
            if(atrasI)Trazo(b,brazoI,false,1,pelo);
            if(atrasD)Trazo(b,brazoD,false,-1,pelo);
            if(animal>=0)Atelier.Orejas(b,this,animal,pelo);
            Trazo(b,cuerpo,false,0,pelo,traje,cuello,animal==34?2:0);
            if(!atrasI)Trazo(b,brazoI,false,1,pelo);
            if(!atrasD)Trazo(b,brazoD,false,-1,pelo);
            bool inclinado=Cuello.Y>cuerpo[0].Y+34;
            if(inclinado)Ajuste.Cuello(b,this,animal,cuello);
            Trazo(b,cabeza,false,0,pelo,-1,-1,animal==34?1:0);
            if(animal<0){Canela(b);}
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

    // Ocho apoyos por vuelta. El pie de apoyo permanece en el suelo.
    internal static class Baile {
        internal const int Duracion=1920;
        static readonly Pose reposo=Crear(0,0,0,0,0,0);
        static readonly Pose[] pasos={
            reposo,Crear(-5,3,-.07,.34,.05,0),Crear(-10,-3,-.18,1,.24,1),
            Crear(-7,0,-.12,.78,.36,.55),Crear(-2,4,.04,.24,.18,0),
            Crear(5,2,.09,.12,.48,0),Crear(10,-4,.17,.24,1,-1),
            Crear(6,-1,.11,.38,.76,-.55),Crear(0,4,.015,.3,.36,0),
            Crear(-3,1,-.09,.7,.65,0),Crear(-6,-5,-.14,1,.9,.74),
            Crear(0,3,.04,.46,.39,0),Crear(5,-4,.12,.78,1,-.76),
            Crear(2,-1,.08,.62,.8,0),Crear(0,3,-.02,.26,.2,0),
            Crear(0,-1,0,.06,.06,0)
        };
        static Point[] P(params double[] xy){return Pose.P(xy);}
        internal static Pose Crear(double x,double y,double giro,double a,double b,double paso){
            var cabeza=P(77,98,54,96,41,83,39,62,53,39,89,27,123,37,139,58,140,79,128,94,102,99);
            var cara=P(68,66,88,74,108,66);
            var izquierda=P(68,35,52,29,35,40,25,58,40,63,52,54);
            var derecha=P(111,35,125,30,140,35,154,51,146,60,126,52);
            izquierda[3].Y-=a*8;derecha[3].Y-=b*8;
            double c=Math.Cos(giro),s=Math.Sin(giro);
            foreach(var parte in new[]{cabeza,cara,izquierda,derecha})for(int i=0;i<parte.Length;i++){
                double dx=parte[i].X-89,dy=parte[i].Y-91;
                parte[i]=new Point(89+x+c*dx-s*dy,91+y+c*dy+s*dx);
            }
            var torso=P(65,86,57,107,56,128,57,147,63,156,78,156,89,146,99,156,115,156,121,147,121,128,120,107,113,86);
            for(int j=0;j<torso.Length;j++){
                double t=(157-torso[j].Y)/71;
                double pie=j==6?0:Math.Max(0,j<6?-paso:paso);
                torso[j]+=new Vector(x*t+pie*(j<6?-6:6)*(1-t),y*t-12*pie*(1-t));
            }
            var iz=P(61,94,48,102-a*13,40-a*6,117-a*26,45-a*9,125-a*28,54,123-a*21,59,112);
            var de=P(116,94,131,103-b*13,138+b*6,117-b*26,134+b*9,125-b*28,124,123-b*21,119,112);
            foreach(var brazo in new[]{iz,de})for(int i=0;i<brazo.Length;i++)brazo[i]+=new Vector(.85*x,y);
            return new Pose(cabeza,cara,izquierda,derecha,torso,iz,de,127+x*.5,130+y+a*7-b*7);
        }
        internal static Pose Quieto{get{return reposo;}}
        internal static Pose Dibujo(double cuadro){
            double f=(cuadro%16+16)%16;int n=(int)f;double t=f-n;
            return Pose.Mezclar(pasos[n],pasos[(n+1)%16],t*t*(3-2*t));
        }
        internal static Pose En(long ms){return Dibujo((ms%Duracion)/120.0);}
    }
}
