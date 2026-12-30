// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;

namespace Bruma.Jardin {
    internal static class Carrera {
        // Tiempos en segundos relativos al lanzamiento. Posición y dibujo
        // comparten el reloj, incluida la pelota mientras está en el hocico.
        internal const double Recoge=1.32, Suelta=2.94, Fin=3.82;
        internal struct Instante {
            internal Pose Perro;
            internal double X,Y,Tamano,Giro,Radio;
            internal Point Pelota;
            internal Point Boca(double escala){
                return new Point(X+(Perro.X-88.5)*Tamano*escala,Y+(Perro.Y+15-160)*Tamano*escala);
            }
        }
        static Point[] P(params double[] xy){return Pose.P(xy);}
        static double L(double x){return Math.Max(0,Math.Min(1,x));}
        static double S(double t,double a,double b){
            double x=L((t-a)/(b-a));return x*x*(3-2*x);
        }
        static Point[] Reflejo(Point[] v,bool invertir){
            var r=new Point[v.Length];
            for(int i=0;i<v.Length;i++){
                var p=v[invertir?v.Length-1-i:i];r[i]=new Point(177-p.X,p.Y);
            }
            return r;
        }
        static Pose Espejo(Pose p){
            return new Pose(Reflejo(p.cabeza,true),Reflejo(p.cara,true),Reflejo(p.der,false),Reflejo(p.izq,false),
                Reflejo(p.cuerpo,true),Reflejo(p.brazoD,false),Reflejo(p.brazoI,false),177-p.cola.X,p.cola.Y);
        }
        // Mirada de tres cuartos y oreja recogida. Cada apoyo tiene su propio
        // contorno de vientre y extremidades. En el vuelo la oreja queda atrás.
        static Pose Perfil(double adelanto,double alto,double angulo,double viento,Point[] patas,Point[] izq,Point[] der,double x,double y){
            var h=P(84,97,71,91,62,77,63,57,75,36,106,27,133,34,146,52,153,77,147,93,129,99);
            var f=P(99,68,120,73,135,69);
            var i=P(81,34,65,43,53,63,55,74,74,73,84,57);
            var d=P(131,34,143,42,151,53,151,63,144,63,140,49);
            i[1]+=new Vector(-8*viento,-2*viento);i[2]+=new Vector(-15*viento,-13*viento);
            i[3]+=new Vector(-14*viento,-17*viento);i[4]+=new Vector(-7*viento,-10*viento);
            double r=angulo*Math.PI/180,co=Math.Cos(r),si=Math.Sin(r);
            foreach(var v in new[]{h,f,i,d})for(int j=0;j<v.Length;j++){
                double u=v[j].X-101,a=v[j].Y-89;
                v[j]=new Point(101+adelanto+u*co-a*si,89+alto+u*si+a*co);
            }
            return new Pose(h,f,i,d,patas,izq,der,x,y);
        }
        static readonly Pose atento=Perfil(-4,0,-5,0,
            P(77,83,65,99,60,110,55,130,61,145,70,156,82,155,87,146,101,146,106,155,117,154,129,131,121,85),
            P(75,92,63,99,57,112,61,120,69,120,78,107),P(123,92,132,98,136,108,132,115,125,113,123,109),54,129);
        static readonly Pose resorte=Perfil(2,12,-4,.12,
            P(77,89,62,108,56,121,51,139,57,146,69,150,74,156,87,152,102,148,112,156,122,154,128,133,117,92),
            P(76,103,60,104,48,111,46,120,54,122,70,117),P(124,100,134,108,139,119,135,124,129,123,123,116),48,132);
        static readonly Pose estira=Perfil(5,-6,-4,.96,
            P(81,79,66,93,57,116,40,124,38,137,50,142,64,133,82,132,96,134,113,146,125,138,122,115,126,76),
            P(76,90,57,91,42,98,40,104,49,110,64,106),P(124,90,140,93,151,100,150,109,142,110,127,105),46,114);
        static readonly Pose apoya=Perfil(2,4,2,.64,
            P(78,84,61,101,58,117,44,132,50,143,64,137,74,144,89,146,103,156,118,153,116,143,124,125,119,88),
            P(76,98,62,101,55,114,58,121,66,122,76,112),P(123,100,136,104,139,112,135,118,126,118,121,113),48,126);
        static readonly Pose cruza=Perfil(0,1,-2,.36,
            P(74,84,65,102,60,114,58,128,66,142,76,147,84,154,98,155,101,147,113,143,120,135,122,118,119,87),
            P(75,95,71,111,78,121,87,120,89,113,87,105),P(121,95,129,100,131,111,127,116,123,115,121,111),54,122);
        static readonly Pose salta=Perfil(5,-5,-6,.94,
            P(80,83,66,94,57,111,42,117,42,131,56,137,69,128,84,132,96,131,112,143,128,140,123,120,124,75),
            P(84,90,78,108,91,115,108,113,112,104,101,99),P(118,89,126,95,129,104,126,112,122,111,119,105),47,107);
        static readonly Pose cae=Perfil(1,5,3,.66,
            P(76,85,63,101,58,114,45,128,49,141,63,137,77,142,89,144,103,155,116,154,120,138,124,123,121,89),
            P(78,102,73,114,80,126,93,125,98,117,92,111),P(120,91,129,101,130,112,128,114,124,113,120,108),48,121);
        static readonly Pose recoge=Perfil(0,1,-2,.37,
            P(81,84,66,100,60,114,58,128,66,143,80,156,94,154,99,145,110,144,118,138,119,131,123,116,120,85),
            P(75,94,61,103,55,114,61,120,68,119,78,108),P(123,92,134,94,138,101,137,111,130,111,123,108),54,121);
        static readonly Pose freno=Perfil(2,6,10,.12,
            P(74,87,62,101,55,116,55,132,62,147,72,156,84,155,87,149,102,147,114,155,127,152,125,130,118,88),
            P(73,98,63,110,65,124,73,129,81,123,84,118),P(126,103,138,110,139,120,134,124,128,124,124,118),50,124);
        // La cabeza baja al suelo sin reducirse. Oreja colgante, patas
        // flexionadas y cola alta. Nariz y boca quedan sobre el punto de toma.
        static readonly Pose hocico=new Pose(
            P(86,137,71,127,65,112,69,91,86,74,116,70,142,80,152,99,156,124,148,139,132,144),
            P(112,122,133,133,145,127),
            P(94,70,74,77,63,99,68,111,87,105,94,91),P(142,78,154,90,158,107,155,115,149,110,146,92),
            P(84,87,64,91,49,102,41,119,42,137,45,151,60,155,75,151,89,150,100,156,112,153,116,138,114,106),
            P(73,113,65,129,68,144,75,153,87,152,90,138),P(106,115,114,133,119,145,118,154,110,156,104,151),43,97);
        static readonly Pose entrega=new Pose(
            P(67,112,52,106,44,91,44,71,57,48,91,38,115,46,126,66,133,89,127,103,113,110),
            P(71,87,91,92,108,86),
            P(60,47,48,55,39,72,44,89,57,86,62,65),P(117,47,132,55,141,69,140,84,130,79,124,61),
            P(71,88,57,106,61,119,56,135,60,145,74,157,86,155,89,150,97,150,101,155,114,155,128,132,121,92),
            P(61,100,50,106,47,120,52,129,61,127,67,119),P(117,101,130,106,135,118,131,127,123,127,118,120),90,128);
        static readonly Pose[] ciclo={cruza,estira,apoya,recoge,salta,cae,cruza};
        internal static Pose Zancada(double avance,double distancia){
            double fase=avance*distancia/66;
            // Apoyo largo, impulso corto y un pequeño tiempo en el aire.
            double z=fase-Math.Floor(fase);
            int i=0;
            while(i<5&&z>=contactos[i+1])i++;
            double u=(z-contactos[i])/(contactos[i+1]-contactos[i]);
            return Pose.Mezclar(ciclo[i],ciclo[i+1],u);
        }
        static readonly double[] contactos={0,.14,.295,.51,.645,.855,1};
        // Aceleración breve, velocidad de crucero y frenada. La fase se
        // calcula con la distancia real, incluso en los lanzamientos cortos.
        static double Recorrido(double t){
            const double a=.21; t=L(t);
            if(t<a)return t*t/(2*a*(1-a));
            if(t>1-a)return 1-(1-t)*(1-t)/(2*a*(1-a));
            return (t-a*.5)/(1-a);
        }
        static readonly Pose hocicoI=Espejo(hocico);
        internal static Pose Frente(Pose p,int sentido){return sentido>=0?p:p==hocico?hocicoI:Espejo(p);}
        static Pose Perro(double t,int lado,double distancia,double ida,double vuelta){
            Pose baseP=Baile.Quieto;
            if(t<1.72){
                var p=Pose.Mezclar(atento,resorte,S(t,.20,.335));
                p=Pose.Mezclar(p,Zancada(ida,distancia),S(t,.33,.49));
                p=Pose.Mezclar(p,freno,S(t,.89,1.095));
                p=Pose.Mezclar(p,hocico,S(t,1.07,Recoge)*(1-S(t,1.41,1.69)));
                p=Pose.Mezclar(p,atento,S(t,1.56,1.72));
                return Pose.Mezclar(baseP,Frente(p,lado),S(t,0,.155)*(1-S(t,1.64,1.82)));
            }
            var inicio=Pose.Mezclar(Frente(atento,lado),baseP,S(t,1.64,1.82));
            var u=Pose.Mezclar(atento,resorte,S(t,1.89,1.98));
            u=Pose.Mezclar(u,Zancada(vuelta,distancia),S(t,1.95,2.11));
            u=Pose.Mezclar(u,freno,S(t,2.55,2.735));
            var centro=Pose.Mezclar(baseP,entrega,S(t,2.76,Suelta)*(1-S(t,Suelta,3.16)));
            var v=Pose.Mezclar(inicio,Frente(u,-lado),S(t,1.82,1.97));
            return Pose.Mezclar(v,centro,S(t,2.64,2.875));
        }
        internal static Instante Evaluar(double t,double destino,double altura,double escala){
            int lado=destino>=0?1:-1;
            double ida=Recorrido((t-.34)/.72),vuelta=Recorrido((t-1.965)/.815);
            double pos=ida-vuelta;
            var r=new Instante{X=180+destino*pos,Y=230+2*pos,Tamano=.868-.045*pos,Radio=.9,
                Perro=Perro(t,lado,Math.Abs(destino),ida,vuelta)};
            if(t<Recoge){
                var meta=new Instante{Perro=Frente(hocico,lado),X=180+destino,Y=232,Tamano=.823}.Boca(escala);
                // La pelota entra por encima del cachorro. El segundo bote
                // conserva una fracción de la altura y del avance del primero.
                double v=L(t/.60),u=L((t-.60)/.32),w=L((t-.92)/.20);
                double dx=.15+.635*v+.162*u+.053*(1-(1-w)*(1-w));
                double dy=4*((30+altura*.2)*v*(1-v)+altura*.243*u*(1-u)+altura*.057*w*(1-w));
                r.Pelota=new Point(180+(meta.X-180)*dx,-18+(meta.Y+18)*v-dy);
                r.Giro=lado*465*dx;
            }else if(t<Suelta){
                r.Pelota=r.Boca(escala);
                r.Giro=lado*465+r.Perro.Giro-Frente(hocico,lado).Giro;
            }else{
                var salida=new Instante{Perro=entrega,X=180,Y=230,Tamano=.868}.Boca(escala);
                double q=t-Suelta;
                double a=L(q/.34),b=L((q-.34)/.27),c=L((q-.61)/.13),u=L(q/(Fin-Suelta));
                r.Pelota=new Point(salida.X+lado*201*u*(1.22-.22*u),salida.Y+(218-salida.Y)*a*a-4*(15*b*(1-b)+3*c*(1-c)));
                r.Giro=lado*(465+730*u)+entrega.Giro-Frente(hocico,lado).Giro;
            }
            return r;
        }
    }
}

