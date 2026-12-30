// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Bruma {
    // Cada pulsación aporta sólo un tramo. Al soltar el ritmo, la figura
    // se relaja en el punto alcanzado. Nunca queda una vuelta en espera.
    internal sealed class Ritmo {
        internal const int Aporte=148, Soltar=150, ColaMaxima=255;
        internal long Inicio {get;private set;}
        internal long Corte {get;private set;}
        internal long Fin {get;private set;}
        long fase,reanuda;
        Pose transicion;
        internal bool Activo(long tiempo){return tiempo>=Inicio&&tiempo<Fin;}
        internal long Avance(long tiempo){return fase+Math.Max(0,Math.Min(tiempo,Corte)-reanuda);}
        static double S(double x){x=Math.Min(1,Math.Max(0,x));return x*x*(3-2*x);}
        internal void Tocar(long tiempo){
            if(!Activo(tiempo)){
                transicion=null;Inicio=reanuda=tiempo;fase=0;
                Corte=tiempo+Aporte;
            }else if(tiempo>=Corte){
                transicion=Muestra(tiempo);
                fase=Avance(tiempo);reanuda=tiempo;
                Corte=tiempo+196;
            }else{
                Corte=Math.Min(tiempo+ColaMaxima,Math.Max(Corte+Aporte,tiempo+210));
            }
            Fin=Corte+Soltar;
        }
        internal Pose Muestra(long tiempo){
            if(!Activo(tiempo))return Baile.Quieto;
            var p=Baile.En(Avance(tiempo));
            if(transicion!=null&&tiempo<reanuda+82)
                p=Pose.Mezclar(transicion,p,S((tiempo-reanuda)/82.0));
            return Pose.Mezclar(p,Baile.Quieto,S((tiempo-Corte)/(double)Soltar));
        }
        internal void Parar(){Inicio=Fin=Corte=reanuda=fase=0;transicion=null;}
    }

}
