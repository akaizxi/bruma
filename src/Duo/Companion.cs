// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using System.Runtime.InteropServices;

namespace Bruma {
    internal sealed class Mochi : FrameworkElement {
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Render);
        readonly Stopwatch reloj=Stopwatch.StartNew();
        readonly bool ensayo;
        readonly Perfil perfil;
        internal readonly Ritmo Danza=new Ritmo();
        internal readonly Hogar Casa;
        internal double Tiempo,Caricia=-20,Bocado=-20,Sueno,Agua=-20,Juego=-20;
        internal int Fruta;
        double ultimo,rev,verReposo,jugandoHasta=-1;
        bool dormir;
        [StructLayout(LayoutKind.Sequential)] struct Actividad {internal uint longitud,instante;}
        [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref Actividad dato);
        internal Mochi(Perfil p,Hogar casa,bool ejemplo=false){
            perfil=p;Casa=casa;ensayo=ejemplo;
            Width=220;Height=212;
            timer.Interval=TimeSpan.FromMilliseconds(30);timer.Tick+=Animar;
            IsVisibleChanged+=delegate{if(IsVisible&&IsLoaded)timer.Start();else Parar();};
            Loaded+=delegate{if(IsVisible)timer.Start();};Unloaded+=delegate{Parar();};
        }
        internal string Nombre {get{
            int actual=Casa.Datos.Puestos[4];
            return actual>=0&&(Casa.Juntos||perfil.Apodo=="Mochi")?Armario.Nombre(actual):Casa.Juntos?"Mochi":perfil.Apodo;
        }}
        internal Mochi ParaFoto(){return new Mochi(perfil,Casa,true){Tiempo=1.52,Caricia=1.07};}
        internal double OpacidadSala {get{return perfil.Gato.Opacidad/100.0;}}
        internal void Tocar(){Bocado=-20;Caricia=Tiempo;Sueno=0;InvalidateVisual();}
        internal void Comer(int i){Caricia=-20;Fruta=i;Bocado=Tiempo;Sueno=0;InvalidateVisual();}
        internal void Burbujas(){Tocar();Agua=Tiempo;}
        internal void Saltar(){Tocar();Juego=Tiempo;}
        internal void Parar(){timer.Stop();Danza.Parar();}
        internal void VistaEditor(){if(ensayo&&!IsLoaded)Animar(null,EventArgs.Empty);}
        internal bool Bailando {get{return Danza.Activo(Milisegundos);}}
        long Milisegundos {get{return (long)Math.Round(Tiempo*1000);}}
        internal void Pulsar(){
            if(perfil.Teclea)Bailar();
        }
        internal void Jugar(){
            DetenerBaile();Sueno=0;dormir=false;
            jugandoHasta=Tiempo+Carrera.Fin;verReposo=jugandoHasta+1;
            timer.Interval=TimeSpan.FromMilliseconds(15);
        }
        internal void TerminarJuego(){jugandoHasta=-1;}
        internal void Bailar(){
            Tiempo=reloj.Elapsed.TotalSeconds;
            if(Tiempo<jugandoHasta)return;
            if(!Bailando){Sueno=0;dormir=false;verReposo=Tiempo+2;}
            Danza.Tocar(Milisegundos);
            if(timer.Interval.TotalMilliseconds>15)timer.Interval=TimeSpan.FromMilliseconds(15);
            InvalidateVisual();
        }
        internal void DetenerBaile(){Danza.Parar();InvalidateVisual();}
        void Animar(object o,EventArgs e){
            Tiempo=reloj.Elapsed.TotalSeconds;
            double dt=Math.Min(.2,Tiempo-ultimo);ultimo=Tiempo;
            if(!ensayo&&Tiempo>=verReposo){
                // Únicamente para la siesta. La danza nunca se inicia aquí.
                var tick=new Actividad{longitud=8};
                dormir=GetLastInputInfo(ref tick)&&unchecked((uint)Environment.TickCount-tick.instante)>80000;
                verReposo=Tiempo+1;
            }
            bool gesto=Tiempo<2.35+Math.Max(Math.Max(Caricia,Bocado),Math.Max(Agua,Juego));
            Sueno=L(Sueno+(dormir&&!gesto&&!Bailando?1:-3)*dt);
            if(Tiempo>=rev){Casa.Actualizar();rev=Tiempo+20;}
            double ms=Bailando||Tiempo<jugandoHasta?15:gesto?25:Sueno>.1?75:95;
            if(timer.Interval.TotalMilliseconds!=ms)timer.Interval=TimeSpan.FromMilliseconds(ms);
            if(Opacity>0)InvalidateVisual();
        }
        static double L(double f){return Math.Min(1,Math.Max(0,f));}
        static double Suave(double x){x=L(x);return x*x*(3-2*x);}
        static double Gesto(double t,double entrada,double pausa,double salida){
            return Suave(t/entrada)*(1-Suave((t-entrada-pausa)/salida));
        }
        internal int[] Ropa(int probar){
            int[] puestos=Casa.Datos.Puestos;
            if(probar==-2)return puestos;
            var copia=(int[])puestos.Clone();
            copia[probar==-1?4:Armario.Sitio(probar)]=probar;
            return copia;
        }
        internal static double EscalaDe(int[] puestos){
            int n=puestos[0];
            return puestos[4]>=0||n>=0&&n!=7&&n!=1?1.09:1.232;
        }
        internal void Pintar(Pincel b,Pose jugando=null,int[] prueba=null,bool sombra=true){
            bool mueve=Bailando||jugando!=null;
            double correr=jugando==null?0:1;
            double t=Tiempo,a=t-Caricia,c=t-Bocado,q=t-Juego,h=t-Agua;
            double fiesta=Gesto(q,.13,1.42,.36),agua=Gesto(h,.23,1.65,.37);
            double feliz=Math.Max(fiesta,Math.Max(Gesto(a,.17,.63,.31),Gesto(c-1.39,.15,.5,.38)))*(1-correr);
            double comer=Gesto(c,.45,.96,.4)*(1-correr),mastica=Gesto(c-.47,.1,.8,.16);
            int[] ropa=prueba??Casa.Datos.Puestos;
            int n=ropa[0];
            var f=jugando??Danza.Muestra(Milisegundos);
            if(!mueve&&feliz>0)f=Pose.Mezclar(f,Baile.Dibujo(4),feliz*.80);
            double salto=mueve?0:fiesta*Math.Abs(Math.Sin(q*6.2))*16+6*feliz;
            double k=EscalaDe(ropa);
            double x=110-k*88.5,y=199-k*160-salto;
            if(!mueve&&comer>0)y+=2*mastica*Math.Sin(c*17);
            if(sombra&&jugando==null)b.E(110,199,42-6*feliz,5.3,"25302322");
            b.Mover(x,y,k);
            f.Dibujar(b,mueve?0:Sueno,jugando!=null,ropa[4],ropa[3]);
            if(n>=0){
                bool lado=n==1||n==7||n==19;
                double cx=f.Cima.X+(lado?29:n==3?-6:0);
                double cy=f.Arriba+(lado?12:n==4?25:n==8?-13:n==0?-10:n==18?-4:-5);
                b.Mover(cx,cy,n==4?1.30:lado?.57:n==3?.88:.72,f.Giro+(lado?18:n==3?-11:0));
                b.Accesorio(n);b.Fin();
            }
            if(ropa[1]>=0){
                b.Mover(f.Cuello.X,f.Cuello.Y+3,ropa[1]==10?.45:.57,f.Giro*.52);
                b.Accesorio(ropa[1]);b.Fin();
            }
            if(comer>0){
                double escala=comer*(.64-.42*Suave((c-.54)/1));
                b.Mover(f.X-26*(1-comer),f.Y+44-27*comer+2*mastica*Math.Sin(c*17),escala,6*Math.Sin(t*5));
                b.Comida(Fruta);b.Fin();
            }
            b.Fin();
            if(ropa[2]>=0){b.Mover(35,176+.7*Math.Sin(t*2.3),.78);b.Accesorio(ropa[2]);b.Fin();}
            if(feliz>.03){
                double u=L((a<1.96?a:c-1.4)/1.14);
                b.Alfa(feliz);b.Mover(192+3*Math.Sin(t),63-u*32,.78*feliz,13);b.Corazon(0,0,1);b.Fin();b.Fin();
            }
            if(agua>0)for(int j=0;j<14;j++){
                double u=(h*.64+j*.233)%1,xx=110+(55+j%4*7)*Math.Sin(j*4.63+u*.6),yy=195-u*141;
                double s=5+j%5*2.1;
                b.Alfa(agua*Math.Sin(u*Math.PI));b.E(xx,yy,s,s,"CFCAEFEC","559FAF",1.8);b.E(xx-s*.29,yy-s*.38,s*.22,s*.22,"FFFDF6");b.Fin();
            }
            if(Sueno>.35&&!mueve)for(int j=0;j<2;j++){
                double u=(t*.38+j*.5)%1;
                b.Alfa(Sueno*Math.Sin(u*Math.PI));b.Mover(175+u*22,76-u*49,.49+.4*u,-11);
                b.Forma("M-7 -6 L7 -7 L-7 6 L6 5",null,"272326",5);b.Forma("M-7 -6 L7 -7 L-7 6 L6 5",null,"FFFFFF",2.5);b.Fin();b.Fin();
            }
        }
        protected override void OnRender(DrawingContext d){Pintar(new Pincel(d));}
    }
}
