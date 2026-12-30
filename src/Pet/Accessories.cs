// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Media;
namespace Bruma.Jardin {
    internal static class Atelier {
        const string negro="000000",blanco="FFF9EB",tinta="3C3040";
        static readonly string[] piel={"FFF9F6","E9AD73","FFFCF4","F59452"};
        internal static string Pelo(int id){return id==Armario.Canela?"F4BC6B":id<Armario.Animal?"FFFFFF":piel[id-Armario.Animal];}
        internal static void Colita(Pincel b,Pose p,int id,string pelo){
            double lado=p.cola.X<p.X?-1:1;
            b.Mover(p.cola.X,p.cola.Y,lado,0,1);
            if(id==32||id==33)b.E(0,0,8,8,pelo,negro,4.7);
            if(id==34)b.Forma("M-5 0 Q10 -2 7 -13 C4 -28 19 -26 18 -10 Q16 12 -4 11Z","403539",negro,4.5);
            if(id==35){
                b.Forma("M-6 9 Q-1 -12 13 -18 Q21 -22 20 -29 C33 -12 24 10 -4 14Z",pelo,negro,5);
                b.Forma("M11 -14 Q20 -18 20 -22 Q25 -10 20 -4 L14 -10 L15 -5Z",blanco,null);
            }
            b.Fin();
        }
        internal static void Orejas(Pincel b,Pose p,int id,string pelo,double descanso=0,double tic=0){
            foreach(int lado in new[]{-1,1}){
                Point a=p.cabeza[lado<0?4:6];
                double flex=(lado<0?p.izq[2].Y:p.der[2].Y)-p.Y;
                b.Mover(a.X,a.Y+6,1,p.Giro+lado*(id==32?13+flex*.48+descanso*29:8+descanso*3)+(lado<0?-4:9)*tic);
                if(id==32){
                    b.E(0,-15,11.4,25,pelo,negro,5.3);
                    b.E(0,-15,5.7,17,"F4A9AE");
                }else if(id==33){
                    b.E(0,0,15,15,pelo,negro,5.4);b.E(0,0,8,8,"B9744D");
                }else{
                    b.Mover(0,1,lado,0,1);
                    b.Forma("M-19 -1 Q-4 -22 10 -24 Q17 -18 13 15Z",id==34?(lado<0?"3C3538":"E99646"):pelo,negro,5.3);
                    b.Forma("M-8 -3 L7 -16 L8 6Z",id==34?"F8B8BF":"753E32",null);
                    b.Fin();
                }
                b.Fin();
            }
        }
        internal static void Cara(Pincel b,Pose p,int id){
            b.Mover(p.X,p.Y,1,p.Giro);
            if(id==33)b.E(0,3,13,10,"FFDBAB");
            if(id==34){
                b.Forma("M-7 4 Q-4 8 0 3 Q4 8 7 4",null,negro,2);
                b.Forma("M-22 0 L-29 -1 M-22 5 L-28 7 M21 0 L26 -1 M21 5 L26 7",null,"334D66",1.8);
            }
            if(id==35){
                b.Forma("M-21 3 Q-9 -1 0 4 Q10 -2 20 3 Q17 14 0 15 Q-16 15 -21 3Z","FFF2DC",null);
                b.E(-13,-14,3.9,2.2,blanco);b.E(12,-14,3.9,2.2,blanco);
            }
            if(id==32||id==33){b.E(-19,5,5,2.8,"F1A4A0");b.E(18,5,5,2.8,"F1A4A0");}
            if(id==33||id==32)b.Forma("M0 0 L0 4 M-5 5 Q-3 8 0 4 Q2 8 5 5",null,negro,1.8);
            b.Fin();
        }
        static readonly string[] fondos={"7166BF","FFACB6","82C7E7","F9C343","375D91","368A78"};
        static readonly string[] ribetes={"504384","CB5575","478CBA","D77E21","273859","215648"};
        internal static void Fresa(Pincel b,double x,double y,double s){
            b.Mover(x,y,s,-16);
            b.Forma("M0 -4 Q-11 -10 -9 1 Q-6 11 0 11 Q6 11 9 1 Q11 -10 0 -4Z","E94D64","AA3048",1.4);
            b.Forma("M-7 -4 L-3 -5 L-5 -9 L0 -6 L4 -10 L4 -6 L8 -5 L1 -2Z","317D59",null);
            b.E(-3,1,1,1.4,blanco);b.E(3,2,1,1.4,blanco);b.E(0,6,1,1.2,blanco);b.Fin();
        }
        // La tela se recorta al contorno de cada pose antes de dibujar las patitas.
        internal static void Tela(Pincel b,int id,bool lazo=true){
            if(id>=50){Coleccion.Coser(b,id);return;}
            if(id>=36){Sastreria.Prenda(b,id);return;}
            int n=id-Armario.Traje;
            string baseT=fondos[n],borde=ribetes[n];
            b.Caja(-45,-10,90,66,1,baseT);
            if(n<=2){
                for(int i=0;i<3;i++)for(int j=0;j<4;j++){
                    double x=-31+20*j+(i%2)*8,y=12+i*16;
                    if(n==0){
                        b.Luz(x,y,.52,(i+j)%2==0?"FFD971":blanco);
                        b.E(x+5,y-5,1,1,blanco);
                    }else if(n==1)Fresa(b,x,y,.5);
                    else{
                        b.Mover(x,y,.58);
                        b.Forma("M-11 4 Q-17 -1 -9 -5 Q-5 -15 3 -7 Q11 -9 11 -2 Q17 5 10 5Z",blanco,null);b.Fin();
                    }
                }
                b.Forma("M-22 10 L-10 30 L0 23 L10 30 L22 10",blanco,borde,1.9);
                b.Linea(0,24,0,52,borde,1.8);
                b.E(3,35,2.1,2.1,blanco,borde,1);b.E(3,45,2.1,2.1,blanco,borde,1);
            }else if(n==3){
                b.Forma("M-31 33 H-12 L-14 44 H-29Z M12 33 H31 L29 44 H14Z","FFDA74",borde,1.9);
                b.Linea(0,16,0,52,borde,2);
                for(int i=0;i<3;i++)b.E(4,23+i*11,2.2,2.2,blanco,"905531",1.3);
            }else if(n==4){
                b.Forma("M-26 13 L-16 31 L0 24 L16 31 L26 13Z",blanco,"243652",2.1);
                b.Linea(-40,45,40,45,blanco,2);
                if(lazo)b.Forma("M0 27 L-9 38 L-4 38 L0 35 L4 40 L9 39Z","E56059","902F38",1.5);
                if(lazo){b.Mover(0,25,.31);b.Lazo("F46161");b.Fin();}
            }else{
                b.Caja(-40,24,80,16,1,"FDDEAA");
                for(int i=-3;i<4;i++){
                    double j=i*12;
                    b.Linea(j-5,32,j,26,borde,2);b.Linea(j,26,j+5,32,borde,2);
                    b.Linea(j-5,32,j,38,borde,2);b.Linea(j,38,j+5,32,borde,2);
                    b.E(j,32,1.6,1.6,"D35340");
                }
            }
            b.Caja(-42,51,84,6,0,borde);b.Linea(-41,52,41,52,blanco,1.5);
        }
        internal static void Miniatura(Pincel b,int id){
            if(id>=Armario.Animal){
                b.Mover(-36,-34,.40);Baile.Quieto.Dibujar(b,0,false,id);b.Fin();return;
            }
            if(id>=Armario.Traje){
                const string forma="M-13 -25 Q0 -14 13 -25 L26 -20 37 0 24 8 19 1 21 26 Q0 30 -21 26 L-19 1 -24 8 -37 0 -26 -20Z";
                b.Clip(forma);b.Mover(0,-37,1,0,1.16);Tela(b,id);b.Fin();b.Fin();
                b.Forma(forma,null,tinta,3.2);
                b.Linea(20,1,23,-6,tinta,2.4);b.Linea(-20,1,-23,-6,tinta,2.4);
                return;
            }
            switch(id){
            case 18:
                b.Forma("M-33 9 Q-31 -33 4 -26 Q34 -22 32 4 Q14 -12 14 10Z","7D70C3",tinta);
                b.Luz(-12,-11,.62,blanco);b.Luz(1,-15,.42,"FFE677");
                b.Caja(-36,4,62,13,6,"DDDBFF",tinta);b.E(34,7,10,10,blanco,tinta);break;
            case 19:
                b.Forma("M-13 13 Q-6 5 0 -19 Q14 -5 13 10",null,"33674D",5);
                b.Forma("M0 -18 Q-12 -31 -27 -17 Q-19 -5 0 -18Z","7CB669",tinta);
                foreach(int j in new[]{-1,1}){b.E(14*j,11,13,13,"E44557",tinta);b.E(14*j-3,6,3.4,3,blanco);}break;
            case 20:
                b.Forma("M-35 10 L-24 -17 Q0 -29 23 -17 L35 11 Q4 18 -35 10Z","FFD858",tinta);
                b.Forma("M-35 3 Q-4 10 33 3 L40 14 Q4 25 -40 14Z","EEA84C",tinta);
                b.E(11,-5,6,7,"FFF797",tinta,1.8);b.E(15,-12,4,2.5,"458860");break;
            case 21:
                b.Forma("M-31 8 Q-45 -12 -23 -19 Q-4 -28 20 -20 Q43 -12 31 8Z",blanco,tinta);
                b.Caja(-33,3,66,14,6,"364D7B",tinta);b.E(0,-8,6,6,"F7CB67",tinta,2);
                b.Forma("M26 8 L40 17 33 18 30 26 20 11Z","DE5851",tinta,2);break;
            case 22:
                b.Forma("M-31 -17 Q0 15 31 -17",null,tinta,5);b.Forma("M-31 -17 Q0 15 31 -17",null,"F8C856",2.5);
                b.E(0,10,15,15,"FBA748",tinta);b.Luz(0,10,.92,"FFFBB4");break;
            case 23:
                b.Forma("M-25 -16 Q0 -9 25 -16 L36 18 Q5 29 -36 18Z","668E72",tinta);
                b.Forma("M-28 -15 L-6 5 0 -8 6 5 28 -15 Q0 -9 -28 -15Z","98C583",tinta,2.1);
                b.E(0,0,6,6,"F2CB68",tinta,2);break;
            case 24:
                foreach(int j in new[]{-1,1}){b.E(15*j,-18,8,8,"D99964",tinta);b.E(12*j,17,9,9,"D99964",tinta);}
                b.E(0,9,15,14,"E3AD7E",tinta);b.E(0,-9,19,15,"EBB886",tinta);
                b.E(-7,-10,2.4,2.8,tinta);b.E(7,-10,2.4,2.8,tinta);b.E(0,-5,6,5,blanco);b.E(0,-6,3,2,tinta);
                b.Mover(0,7,.38);b.Lazo("E9655C");b.Fin();break;
            case 25:
                b.E(0,-20,9,9,null,tinta,3);
                b.Caja(-11,-22,22,44,3,"845C57",tinta);b.E(0,0,20,17,"EF7962",tinta);
                b.Forma("M-9 -14 Q-15 0 -9 15 M9 -14 Q15 0 9 15",null,"C23B44",2.4);
                b.Luz(0,0,.93,"FFF2AC");b.Linea(0,23,0,30,"CE5F51",5);break;
            }
        }
    }
}
