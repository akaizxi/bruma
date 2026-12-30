// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Media;

namespace Bruma {
    // Iconos de navegación y elementos de cuidado dibujados en la misma escala que la comida.
    internal sealed class Insignia : FrameworkElement {
        int id;
        internal Insignia(int n,double ancho){id=n;Width=ancho;Height=ancho;IsHitTestVisible=false;}
        protected override void OnRender(DrawingContext d){
            var b=new Pincel(d);b.Mover(Width/2,Height/2,Width/63);
            const string t="563D3E";
            switch(id){
            case 0:
                b.Mover(0,-8,.74);b.Comida(1);b.Fin();
                b.Forma("M-26 -2 H26 Q23 23 0 21 Q-23 23 -26 -2Z","FFBD7D",t,4);b.Corazon(0,8,.45,"FFFEED");break;
            case 1:
                b.Mover(0,1,1,-8);b.Caja(-26,-18,52,37,5,"FFDC9B",t,4);b.Forma("M-24 -14 L-1 4 24 -14",null,t,3.6);
                b.E(0,4,9,9,"EB8060",t,3);b.Fin();break;
            case 2:b.Forma("M-12 -21 L-29 -7 -19 5 -14 1 -14 23 H14 V1 L19 5 29 -7 12 -21 Q0 -3 -12 -21Z","A1D3BD",t,4);b.Corazon(0,6,.51);break;
            case 3:
                b.E(-6,6,18,17,"96D6E1",t,3.6);b.E(14,-12,11,11,"CBECF1",t,3.6);
                b.E(-11,0,5,4,"FBFEF8");b.E(11,-15,3,3,"FBFEF8");b.Luz(-16,-17,.74);break;
            case 4:
                for(int i=-1;i<=1;i+=2){b.Mover(i*12,i*3,.87);b.E(0,11,16,13,i<0?"A0CEB0":"FFB1A0",t,4);b.E(0,-8,13,14,"FFEFCA",t,4);b.Fin();}
                b.Corazon(0,14,.75);break;
            case 5:b.Mover(0,0,1.5);b.Corazon(0,0,1);b.Fin();break;
            case 6:
                b.E(0,0,22,22,"F5BC67",t,3.3);b.Forma("M-15 -15 Q2 -8 -5 21 Q8 25 14 16 Q20 0 3 -21 Q-8 -23 -15 -15Z","F58980",t,2.4);
                b.E(-10,-11,4,3,"FFF6E1");break;
            }
            b.Fin();
        }
    }
}
