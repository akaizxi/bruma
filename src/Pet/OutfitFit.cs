// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;

namespace Bruma.Jardin {
    internal static class Ajuste {
        // Coordenadas locales de la pose, también al girar de perfil.
        static double Lim(double x,double a,double b){return Math.Max(a,Math.Min(x,b));}
        static double Angulo(Point i,Point d){return Math.Atan2(d.Y-i.Y,d.X-i.X)*180/Math.PI;}
        internal static void Cabeza(Pincel b,Pose f,int animal,int id){
            if(id<0)return;
            Point iz=f.cabeza[4],de=f.cabeza[6];
            double giro=Angulo(iz,de),ancho=Lim((de-iz).Length/58,.82,1.12);
            bool largas=animal==32,puntas=animal==34||animal==35;
            if(id==4){
                // La diadema sigue la bóveda. Cada almohadilla sigue su sien.
                Point a=Pose.Entre(f.cabeza[3],f.cabeza[2],.31);
                Point d=Pose.Entre(f.cabeza[7],f.cabeza[8],.31);
                Point c=Pose.Entre(a,d,.5);
                double r=(d-a).Length/2;
                b.Mover(c.X,c.Y,r/44,Angulo(a,d),Lim((c-f.Cima).Length/37,.8,1.31));
                b.Forma("M-44 0 C-45 -58 45 -58 44 0",null,Pincel.T,12);
                b.Forma("M-44 0 C-45 -58 45 -58 44 0",null,"AE9EDA",6);
                b.Fin();
                for(int j=-1;j<=1;j+=2){
                    Point p=j<0?a:d;
                    b.Mover(p.X,p.Y,ancho,giro+j*5);
                    b.Caja(-8,-13,16,29,7,"AA96D5",Pincel.T,3);
                    b.E(2*j,1,3,5,"ECE4FF");b.Fin();
                }
                return;
            }
            if(id==1||id==7||id==19||id==46||id==47){
                // La hebilla se apoya donde nace la oreja, incluso al agacharse.
                Point raiz=Armario.Dog(animal)?f.der[0]:de;
                b.Mover(raiz.X,raiz.Y,1,giro);
                b.Mover(animal<0?1:-1,largas?2:animal==33?3:1,
                    ancho*(id==7?.5:id==19?.49:.54),id==19?10:15);
                b.Accesorio(id);b.Fin();b.Fin();return;
            }
            Point centro=Pose.Entre(f.Cima,Pose.Entre(iz,de,.5),.29);
            double k=ancho*(largas?.605:puntas?.655:animal==33?.695:.76);
            double x=0,y=-7;
            switch(id){
                case 36:case 37:case 38:case 39:case 44:case 45:y=1;k*=1.23;break;
                case 0:y=-14;k=.64;break;
                case 2:y=-13;k=.56;break;
                case 3:x=-4;y=-5;break;
                case 5:y=-9;break;
                case 6:y=-8;break;
                case 8:y=largas?-20:puntas?-19:-17;k=largas?.54:.66;break;
                case 18:x=3;break;
                case 20:y=-9;break;
            }
            b.Mover(centro.X,centro.Y,1,giro);
            b.Mover(x,y,k,id==3?-8:0);
            b.Accesorio(id);b.Fin();b.Fin();
        }
        internal static void Cuello(Pincel b,Pose f,int animal,int id){
            if(id<0)return;
            Point a=f.cabeza[0],d=f.cabeza[10],c=f.Cuello;
            double giro=Angulo(a,d);
            double k=Lim((d-a).Length/70,.56,.79);
            double y=id==22?9:id==23?9:id==11?4:id==12?7:3;
            if(id==10)k*=.81;
            if(id==23)k*=1.24;
            if(animal==33||animal==35)y+=1;
            b.Mover(c.X,c.Y,1,giro);
            b.Mover(0,y,k,0);b.Accesorio(id);b.Fin();b.Fin();
        }
    }
}
