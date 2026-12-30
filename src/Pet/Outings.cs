// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Automation;

namespace Bruma.Jardin {
    internal sealed partial class Paseo:FrameworkElement {
        internal static readonly string[] Rutas={"Mirador del Sol","Faro del Este","Bosque de Luna"};
        readonly Mochi amigo;
        internal int[] SharedOutfit;
        internal int Lugar;
        int anterior;
        internal Action<int> Completar;
        internal double Inicio=-100,Marca=-100,Cambio=-100;
        double destino,altura;
        bool pendiente,dos;
        int especie;
        internal bool Jugando {get{return amigo.Tiempo-Inicio<Carrera.Fin;}}
        internal Paseo(Mochi perro){
            amigo=perro;Width=360;Height=268;Clip=new RectangleGeometry(new Rect(0,0,360,268),8,8);
            Focusable=true;Cursor=Cursors.Hand;
            AutomationProperties.SetName(this,"Jugar en el paisaje o acariciar a la mascota");
            MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){
                var p=e.GetPosition(this);e.Handled=true;
                if(Jugando||amigo.Casa.Dormido||amigo.Sueno>0)return;
                if(p.X>119&&p.X<240&&p.Y>85&&p.Y<236)amigo.Tocar();else Lanzar(p.X,p.Y);
            };
            KeyDown+=delegate(object o,KeyEventArgs e){
                if(e.Key==Key.Space||e.Key==Key.Enter){e.Handled=true;Lanzar(destino>0?34:326,72);}
            };
        }
        internal bool Viajar(int lugar){
            if(lugar<0||lugar>2||lugar==Lugar||Jugando)return false;
            anterior=Lugar;Lugar=lugar;Cambio=amigo.Tiempo;Marca=Inicio=-100;InvalidateVisual();return true;
        }
        internal void Lanzar(double x,double y){
            if(Jugando||pendiente||amigo.Casa.Dormido||amigo.Sueno>0||amigo.Tiempo-amigo.Bocado<1.6)return;
            destino=(x<180?-1:1)*Math.Min(101,Math.Max(65,Math.Abs(x-180)*.76));
            altura=Math.Min(159,Math.Max(78,209-y));
            especie=amigo.Animal;dos=amigo.Casa.Juntos;pendiente=true;Inicio=amigo.Tiempo;
            amigo.Bocado=amigo.Juego=amigo.Caricia=amigo.Agua=-20;amigo.Jugar();
        }
        internal void Paso(){
            if(pendiente&&(dos!=amigo.Casa.Juntos||especie!=amigo.Animal)){pendiente=false;Inicio=-100;amigo.TerminarJuego();}
            if(pendiente&&amigo.Tiempo-Inicio>=Carrera.Fin){
                pendiente=false;
                bool nuevo=(amigo.Casa.Datos.Sellos&(1<<Lugar))==0;
                if(amigo.Casa.Pasear(Lugar)){
                    if(nuevo)Marca=amigo.Tiempo;
                    amigo.TerminarJuego();amigo.Tocar();
                    if(Completar!=null)Completar(Lugar);
                }
            }
            InvalidateVisual();
        }
        static double L(double x){return Math.Max(0,Math.Min(1,x));}
        static double S(double x){x=L(x);return x*x*(3-2*x);}
        internal static void Pelota(Pincel b,double x,double y,double s,double giro){
            b.Mover(x,y,s,giro);
            b.E(0,0,15,15,"E5523C","482D33",2.8);
            b.Forma("M-14 -4 Q0 6 14 -4 L14 1 Q0 12 -14 1Z","FFF5CD",null);
            b.E(-6,-7,3,2.2,"FFBC8D");b.Fin();
        }
        internal void Fondo(Pincel b,double t){
            Paisajes.Pintar(b,Lugar,t);
        }
        internal void Sombra(Pincel b,double x,double y,double escala){
            b.E(x,y+1,45*escala,6*escala,Paisajes.Sombra(Lugar));
        }
        protected override void OnRender(DrawingContext dc){
            var b=new Pincel(dc);double t=amigo.Tiempo;
            double mezcla=S((t-Cambio)/.48);
            if(mezcla<1){
                Paisajes.Pintar(b,anterior,t);
                b.Alfa(mezcla);Fondo(b,t);b.Fin();
            }else Fondo(b,t);
            if(amigo.Sueno>0){
                double fase=amigo.Sueno;
                if(Lugar!=2){
                    if(fase>=.46)Paisajes.Pintar(b,2,t);
                    double noche=Descanso.S(fase,.07,.46)*(1-Descanso.S(fase,.46,.88));
                    b.Alfa(noche);b.Caja(0,0,360,268,0,"303252");b.Fin();
                }
                b.Alfa(fase);
                b.Caja(0,0,360,268,0,"49172744");
                for(int j=1;j<=10;j++){
                    double x=17+(j*103)%326,y=13+(j*55)%69;
                    b.Luz(x,y,.36+.16*Math.Sin(t*2+j),"FFE99F");
                }
                b.Fin();
            }
            double dt=t-Inicio;
            bool juega=dt>=0&&dt<Carrera.Fin;
            var ropa=SharedOutfit??amigo.Casa.Datos.Puestos;
            if(juega){
                if(ropa[2]>=0){
                    b.Alfa(amigo.OpacidadSala);b.Mover(180-110*.868,230-199*.868,.868);
                    Mochi.Extra(b,ropa[2],t);b.Fin();b.Fin();
                }
                Jugar(b,dt,ropa);
            }
            else{
                Sombra(b,180,230,1);
                b.Alfa(amigo.OpacidadSala);b.Mover(180-110*.868,230-199*.868,.868);
                amigo.Pintar(b,null,ropa,false);b.Fin();b.Fin();
            }
            double sello=t-Marca;
            if(sello>=0&&sello<2.3){
                b.Alfa(S(sello/.13)*(1-S((sello-1.8)/.5)));
                b.Mover(298,56,1+.8*(1-S(sello/.27))+.06*Math.Sin(sello*15)*Math.Exp(-sello*2),12);
                b.E(0,0,32,32,"FDF7E5");SelloViaje.Forma(b,Lugar,true,1.14);b.Fin();b.Fin();
            }
        }
    }
    internal sealed class SelloViaje:FrameworkElement {
        readonly int lugar;
        readonly bool hecho;
        internal SelloViaje(int n,bool si){lugar=n;hecho=si;Width=43;Height=43;IsHitTestVisible=false;}
        internal static void Forma(Pincel b,int n,bool si,double escala){
            string color=!si?"B1A593":n==0?"267163":n==1?"C2513E":"535680";
            b.Mover(0,0,escala,n==0?-9:n==1?7:-6);
            b.E(0,0,26,26,null,color,2.2);b.E(0,0,22.5,22.5,null,color,1);
            if(n==0){
                b.Forma("M-17 10 L-8 -9 0 2 7 -12 17 10Z M-12 0 L-8 -2 -5 1 M4 -6 L7 -4 10 -6",null,color,2.1);
                b.E(-2,-11,3.4,3.4,color);
            }else if(n==1){
                b.Forma("M-8 9 L-5 -6 H5 L8 9Z M-9 -6 H9 M-7 -12 L0 -16 7 -12Z M-15 11 Q-10 8 -5 11 Q0 13 5 11 Q10 8 15 11 M-11 -11 L-16 -9 M11 -11 L16 -9",null,color,2.2);
                b.Caja(-4,-11,8,5,0,color);b.Linea(-5,0,5,0,color,3);
            }else{
                b.Forma("M-17 9 L-6 -10 4 9Z M-8 8 L-5 2 -2 8 M6 -5 L11 -12 16 -5 H13 L17 3 H5 L9 -5Z M11 3 V10",null,color,2);
                b.Luz(-10,-12,.45,color);b.Luz(0,-15,.34,color);
            }
            if(si)b.Forma("M-8 15 L-3 18 6 13",null,color,2.4);
            b.Fin();
        }
        protected override void OnRender(DrawingContext d){var b=new Pincel(d);b.Mover(21.5,21.5);Forma(b,lugar,hecho,.73);b.Fin();}
    }
    internal sealed class Anillas:FrameworkElement {
        internal Anillas(){Width=37;Height=362;IsHitTestVisible=false;}
        protected override void OnRender(DrawingContext d){
            var b=new Pincel(d);
            b.Caja(8,1,20,360,3,"F7EDDA");b.Linea(18,3,18,360,"D2C6AE",1.2);
            for(int i=0;i<6;i++){
                double y=34+i*58;
                b.E(6,y,4.7,5.1,"BEB19D");b.E(30,y,4.7,5.1,"BEB19D");
                b.Linea(6,y+1.3,30,y+1.3,"6C5B41",6);
                b.Linea(6,y,30,y,"C2905B",4.6);b.Linea(7,y-1,28,y-1,"F3D69A",1.75);
            }
        }
    }
}
