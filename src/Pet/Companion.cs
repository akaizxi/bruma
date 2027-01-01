// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace Bruma.Jardin {
    internal sealed partial class Mochi : FrameworkElement {
        internal readonly Ritmo Danza=new Ritmo();
        internal readonly Hogar Casa;
        internal double Tiempo,Caricia=-20,Bocado=-20,Sueno,Agua=-20,Juego=-20;
        internal double RunAt=-10;
        internal int Fruta;
        internal double Despertador=-15;
        internal bool Taza;
        bool alarma;
        double volverABailar=-20;
    internal void Amanecer(bool cafe){
        Taza=cafe;alarma=true;Despertador=Tiempo;
    }
    internal void Animar(double t,bool jugando){
        double dt=Math.Max(0,Math.Min(.1,t-Tiempo));Tiempo=t;
        MusicStep(dt,jugando);
        if(Casa.Dormido&&!jugando){
            if(Sueno==0){Danza.Parar();Bocado=Caricia=Agua=Juego=Despertador=volverABailar=-20;}
            Sueno=Math.Min(1,Sueno+dt/Descanso.Acostarse);alarma=false;
        }else if(!Casa.Dormido){
            Sueno=Math.Max(0,Sueno-dt/Descanso.Levantarse);
            if(Sueno==0&&alarma){volverABailar=t;alarma=false;Tocar();}
            if(Sueno==0&&t-volverABailar>.23&&t-volverABailar<1.28&&Danza.Corte-Milisegundos<100)Bailar();
        }
    }
    void Levantarse(Pincel b,double t){
            if(t<0||t>2.2||Casa.Dormido)return;
            double f=Gesto(t,.15,.83,.34);
            b.Alfa(f);
            b.Mover(190,71-18*f+2*Math.Sin(8*t),.77,Taza?-8:15*Math.Sin(23*t));
            if(Taza){
                b.Accesorio(13);
                for(int j=-1;j<=1;j++){
                    b.Mover(j*10,-25-((t+j+1)*21)%15,.7);
                    b.Forma("M0 0 C-9 -10 7 -14 0 -22",null,"FFFFFF",3.5);b.Fin();
                }
            }else{
                b.E(-14,-14,10,9,"F68078",Pincel.T,3);
                b.E(14,-14,10,9,"F68078",Pincel.T,3);
                b.E(0,3,19,19,"FFF8EA",Pincel.T,3.4);
                b.Forma("M0 -8 V3 L8 7 M-12 17 L-16 23 M12 17 L16 23",null,Pincel.T,3);
                b.Luz(-29,-10,.75,"FFD870");b.Luz(29,-10,.65,"FFF1BB");
            }
            b.Fin();b.Fin();
        }
        internal Mochi(Hogar casa){Casa=casa;Width=220;Height=212;MotionStrip.Prepare();}
        internal double OpacidadSala {get{return 1;}}
        internal void Tocar(){if(Casa.Dormido||Sueno>0||Tiempo-Bocado<1.45)return; Bocado=-20;Caricia=Tiempo;InvalidateVisual();}
        internal void Comer(int i){Danza.Parar();Caricia=-20;Fruta=i;Bocado=Tiempo;InvalidateVisual();}
        internal bool Bailando {get{return Danza.Activo(Milisegundos);}}
        long Milisegundos{get{return (long)Math.Round(Tiempo*1000);}}
        internal void Bailar(){if(!Casa.Dormido&&Sueno==0&&Tiempo-Bocado>=1.6)Danza.Tocar(Milisegundos);}
        internal void DetenerBaile(){Danza.Parar();}
        internal void Jugar(){Danza.Parar();Sueno=0;}
        internal void TerminarJuego(){}
        static double L(double f){return Math.Min(1,Math.Max(0,f));}
        static double Suave(double x){x=L(x);return x*x*(3-2*x);}
        static double Gesto(double t,double entrada,double pausa,double salida){
            return Suave(t/entrada)*(1-Suave((t-entrada-pausa)/salida));
        }

        internal int Animal{get{return Casa.Datos.Puestos[4];}}
        internal Rutina Ficha{get{return Rutina.De(Animal);}}
        internal static double EscalaDe(int[] puestos){
            int n=puestos[0];
            return !Armario.Dog(puestos[4])||n>=0&&n!=7&&n!=1?1.09:1.232;
        }
        internal void Pintar(Pincel b,Pose jugando=null,int[] prueba=null,bool sombra=true){
            double run=Tiempo-RunAt;
            if(run>=0&&run<.64&&jugando==null&&Sueno==0)jugando=Pose.Mezclar(Baile.Quieto,Carrera.Zancada(run/.64,139),Gesto(run,.08,.4,.16));
            if(Sueno>0&&jugando==null){
            Descanso.Pintar(b,Casa.Datos.Puestos,Tiempo,Sueno,!Casa.Dormido,sombra);
            Levantarse(b,Tiempo-Despertador);return;
        }
        bool gesture=Bailando&&!Greeting&&Tiempo>=DemoUntil;
        bool mueve=gesture||jugando!=null||Beat>0||Greeting;
            double correr=jugando==null?0:1;
            double t=Tiempo,a=t-Caricia,c=t-Bocado,q=t-Juego,h=t-Agua;
            double fiesta=Gesto(q,.13,1.42,.36),agua=Gesto(h,.23,1.65,.37);
            double feliz=Math.Max(fiesta,Math.Max(Gesto(a,.17,.63,.31),Gesto(c-1.39,.15,.5,.38)))*(1-correr);
            var ropa=prueba??Casa.Datos.Puestos;
        // A live input gesture briefly takes precedence over automatic music.
        // Keep the music clock running. Explicit previews and greetings finish normally.
        bool performance=jugando==null&&!gesture;
        if(performance&&PlayStrip(b,ropa,sombra))return;
        int n=ropa[0];double ojos=0;
        var f=jugando??(gesture?Danza.Muestra(Milisegundos):Pose.Reposo(t,feliz,c,out ojos));
        if(performance)f=Perform(f,ref ojos);
        double salto=mueve?0:fiesta*Math.Abs(Math.Sin(q*6.2))*16;
        double k=EscalaDe(ropa);
        double x=110-k*88.5,y=199-k*160-salto;
        if(sombra&&jugando==null)b.E(110,199,42-6*feliz,5.3,"25302322");
            b.Mover(x,y,k);
        if(performance&&Greeting&&TurningBack)f.BackView(b,ropa[4],ropa[3]);
        else f.Dibujar(b,ojos,jugando!=null,ropa[4],ropa[3],ropa[1],performance&&Beat>.45&&current==0);
        if(performance)Props(b,f,ropa[4]);
            Ajuste.Cabeza(b,f,ropa[4],n);
            if(!mueve&&c<1.5)Pose.Bocadito(b,Rutina.De(ropa[4]).Menu[Fruta],ropa[4],c);
        b.Fin();
        if(ropa[2]>=0&&jugando==null)Extra(b,ropa[2],t);
            if(feliz>.03){
                double u=L((a<1.96?a:c-1.4)/1.14);
                b.Alfa(feliz);b.Mover(192+3*Math.Sin(t),63-u*32,.78*feliz,13);b.Corazon(0,0,1);b.Fin();b.Fin();
            }
            if(agua>0)for(int j=0;j<14;j++){
                double u=(h*.64+j*.233)%1,xx=110+(55+j%4*7)*Math.Sin(j*4.63+u*.6),yy=195-u*141;
                double s=5+j%5*2.1;
                b.Alfa(agua*Math.Sin(u*Math.PI));b.E(xx,yy,s,s,"CFCAEFEC","559FAF",1.8);b.E(xx-s*.29,yy-s*.38,s*.22,s*.22,"FFFDF6");b.Fin();
            }
            Levantarse(b,t-Despertador);
             }
    internal static void Extra(Pincel b,int id,double t){
            if(id==16||id>=40&&id<=43){Sastreria.Amigo(b,id,t,true);return;}
            bool aire=id==15||id==17||id==25;
            double x=id==13?26:29;
            if(!aire)b.E(x,199,18,3,"25302322");
            b.Mover(x,aire?146+4*Math.Sin(t*2.25):199-(id==24?26:24)*.75,.75);
            b.Accesorio(id);b.Fin();
        }
        protected override void OnRender(DrawingContext d){d.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,Width,Height));Pintar(new Pincel(d));}
    }
}
