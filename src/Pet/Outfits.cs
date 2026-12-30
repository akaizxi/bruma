// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Media;
namespace Bruma.Jardin{
 internal static class D{
    internal static Color C(string hex){return (Color)ColorConverter.ConvertFromString("#"+hex);}
    internal static Brush B(string hex){return new SolidColorBrush(C(hex));}
 }
 internal static class Sastreria{
    const string T="43312F",W="FFF9EC",O="FFCC57",R="DE5964",M="80BE8B";
    static void Cereza(Pincel b){
        b.Forma("M-8 5 Q-4 -1 0 -11 L10 6",null,T,2.5);
        b.Forma("M0 -10 Q-2 -20 -14 -15 Q-11 -7 0 -10Z","7DB985",T,2.4);
        b.E(-8,6,6.5,6.5,"F65869",T,2.4);b.E(9,7,6.5,6.5,"ED5260",T,2.4);
        b.E(-10,4,2,1.5,W);b.E(7,5,1.7,1.5,W);
    }
    static void Flor(Pincel b,string tono){
        for(int j=0;j<6;j++){b.Mover(0,0,1,j*60);b.E(0,-13,8.5,10,tono,T,2.6);b.Fin();}
        b.E(0,0,9,9,O,T,2.4);b.E(-2,-3,2,1.2,W);
    }
    internal static void Prenda(Pincel b,int id){
        if(id==36){
            b.Caja(-45,-15,90,70,1,"F39098");
            for(int j=-40;j<=40;j+=11)b.Caja(j,0,5,55,0,"55FFF8DE");
            for(int j=0;j<55;j+=11)b.Caja(-45,j,90,5,0,"59FFF8DE");
            b.Forma("M-35 7 Q-20 41 0 22 Q24 40 35 7Z",W,"A4494C",1.8);
            b.Mover(0,35,.6);Cereza(b);b.Fin();
            for(int j=-36;j<=36;j+=12)b.E(j,54,6.3,5,W,"B25660",1.2);
        }else if(id==37){
            b.Caja(-45,-12,90,71,1,"A4D686");b.Caja(-23,19,46,45,18,"FFF1C3","62925D",1.5);
            b.Forma("M-12 30 Q0 36 12 30 L11 45 Q0 51 -11 45Z","EAC687","855C41",1.6);
            b.E(-16,22,2.8,2.8,O,T,1.3);b.E(16,22,2.8,2.8,O,T,1.3);
            b.Mover(0,37,.25);Flor(b,W);b.Fin();
        }else if(id==38){
            b.Caja(-45,-13,90,70,6,"FFCB49");b.Caja(-45,22,90,8,0,"744638");b.Caja(-45,40,90,8,0,"744638");
            b.E(-8,15,10,7,W,T,1.5);b.E(8,15,10,7,W,T,1.5);
            b.Mover(0,27,.47);Flor(b,"FFFBF2");b.Fin();b.Caja(-40,54,80,4,1,"A66733");
        }else{
            b.Caja(-42,-11,84,71,2,"584883");
            b.Forma("M-38 12 L-11 51 L0 39 L11 51 L38 12", "8C76BE","362F59",2);
            for(int i=0;i<6;i++) b.Luz(i%2==0?-20:20,18+6*i,.31,"FEDA91");
            b.Linea(-40,53,40,53,O,2.6);b.E(0,24,7,7,"F1B865",T,1.6);b.E(0,24,4.4,4.4,"82E4E4",T,1.4);
        }
    }
    internal static void Pieza(Pincel b,int id){
        switch(id){
        case 36:
            b.Forma("M-36 6 Q-43 -20 -13 -23 Q2 -33 25 -22 Q41 -17 35 4Z","F6959B",T,3.6);
            b.Forma("M-36 5 Q-12 -1 37 5 L34 13 Q-1 10 -36 13Z",W,T,3.2);
            b.Mover(9,-13,.83,-11);Cereza(b);b.Fin();b.Linea(-24,-10,-19,-14,W,3);break;
        case 37:
            b.Forma("M-35 7 Q-31 -25 1 -24 Q32 -23 35 8Z","91CD79",T,3.4);
            for(int k=-1;k<=1;k+=2){b.E(k*18,-19,11,11,"92CD75",T,3);b.E(k*18,-18,6.4,6.5,W);b.E(k*18,-18,3,3.5,T);}
            b.Forma("M-7 -8 Q1 1 7 -8",null,T,2.5);
            b.Forma("M-35 3 Q1 -1 35 3 L43 10 Q0 17 -44 10Z","9DDE80",T,3);break;
        case 38:
            for(int i=-1;i<=1;i+=2){b.Linea(i*10,-13,i*18,-29,T,3.5);b.E(i*18,-30,5,5,O,T,3);}
            b.Forma("M-30 8 Q-26 -17 -4 -18 Q21 -23 33 9Z",O,T,3.6);
            b.Caja(-33,0,68,10,5,"714638",T,3);b.Mover(22,0,.48);Flor(b,W);b.Fin();break;
        case 39:
            b.Forma("M-25 4 Q-18 -25 -5 -40 Q3 -49 25 -28 Q10 -30 19 -8 L27 6Z","6F5C9E",T,3.5);
            b.Forma("M-24 -6 Q1 0 19 -9 L24 6 L-27 5Z","E2A44C",T,2.5);
            b.E(0,7,43,8,"8B7BC5",T,3.5);b.E(8,-3,6,6,"8AE3DC",T,2.1);b.Luz(-6,-19,.7,O);b.Luz(25,-25,.68,W);break;
        case 44:
            b.Forma("M-27 9 Q-39 -22 0 -19 Q37 -25 30 9Z","FEA485",T,3.8);
            b.Caja(-32,1,65,12,5,"FFC99B",T,3);
            b.Forma("M0 -18 Q2 -36 19 -30 Q18 -16 0 -18Z",M,T,3);
            b.Linea(0,-21,-5,-27,T,4);b.E(-17,-8,6,3,"FFE7CE");break;
        case 45:
            b.Forma("M-29 6 Q-45 -2 -29 -16 Q-19 -26 -10 -21 Q4 -36 18 -20 Q37 -19 32 0 L24 10Z","A9D7ED",T,3.7);
            b.Caja(-30,2,58,11,5,W,T,3);b.Luz(12,-11,.71,W);break;
        case 46:Flor(b,"FFB3BA");break;
        case 47:
            for(int i=-1;i<=1;i+=2){b.Mover(0,0,i,0,1);b.Forma("M0 0 Q3 -23 20 -21 Q31 -10 17 0 Q23 16 11 18 Q0 16 0 0Z","97C8FB",T,3.4);b.E(14,-12,4,4,W);b.Fin();}b.E(0,0,4,11,T);break;
        case 48:b.Lazo("F3B54D");b.E(0,0,6,6,W,T,2.5);break;
        case 49:
            b.Forma("M8 0 Q17 12 20 31 L35 26 Q30 9 13 -4Z","AF8BBC",T,3);
            b.Caja(-36,-10,72,21,10,"BEA3CE",T,3);for(int i=-24;i<35;i+=16)b.Linea(i,-6,i-5,6,W,4);break;
        }
    }
    internal static void Icono(Pincel b,int id,double t=0){
        if(id>=Armario.Comida){Rutina.Plato(b,id-Armario.Comida);return;}
        if(id>=50&&id!=Armario.Canela){Coleccion.Icono(b,id);return;}
        if(Armario.Conjunto(id)||Armario.Dog(id)||id>=32&&id<36){
            b.Mover(-35,-36,.4);
            var p=Baile.Quieto;
            if(Armario.Conjunto(id)){p.Dibujar(b,0,false,34,id);Ajuste.Cabeza(b,p,34,id);}
            else p.Dibujar(b,0,false,id);b.Fin();
        }else if(id==16||id>=40&&id<=43)Amigo(b,id,t,false);
        else b.Accesorio(id);
    }
    static double Brinco(double t,double inicio,double largo){
        double u=(t-inicio)/largo;return u<0||u>1?0:4*u*(1-u);
    }
    internal static void Amigo(Pincel b,int id,double t,bool cerca,bool dormido=false){
        double ciclo=t%6.4;
    double impulso=Brinco(ciclo,1.8,.37)+.52*Brinco(ciclo,2.27,.28)+.74*Brinco(ciclo,5.14,.48);
    double paso=id==41||id==43?Math.Sin(2.4*t):impulso*(ciclo<4?1:-1);
    double aleteo=id==42?Math.Sin(t*23):impulso*Math.Sin(t*21);
    double alto=id==42?5*Math.Sin(t*3)-35:id==43?0:-10*impulso;
    double x=id==43?8*Math.Sin(t*1.55):7*(Descanso.S(ciclo,1.8,2.17)+.5*Descanso.S(ciclo,2.27,2.55)-1.5*Descanso.S(ciclo,5.14,5.62));
        if(cerca){b.E(31+x,199,19,.4+Math.Max(1.6,3+alto*.03),"25302322");b.Mover(31+x,179+alto,.76,3*paso);}
        else b.Mover(0,0,1,3*paso);
        if(id==16){
            b.Mover(0,0,-1,0,1);
            b.E(-10,22,5,3,"ED8B3C",T,2.1);b.E(9,21+paso*2,5,3,"ED8B3C",T,2.1);
            b.Pato(true,dormido||ciclo>.93&&ciclo<1.08||ciclo>4.39&&ciclo<4.5);
            b.Mover(2,4,.94,-27*aleteo-10);b.Forma("M0 0 Q24 -6 17 6 Q5 17 -2 9","FFDF83",T,2.6);b.Fin();
            b.Fin();
        }else if(id==40){
            b.E(0,0,21,24,"444F6D",T,3);b.E(0,6,17,16,W);
            b.E(-8,-5,9,11,W);b.E(8,-5,9,11,W);
            for(int j=-1;j<=1;j+=2){if(dormido)b.Linea(j*8-3,-6,j*8+3,-6,T,2.4);else b.E(j*8,-6,2.4,2.8,T);b.E(j*9,22+j*paso*2,7,3,"F59F53",T,2);
                b.Mover(j*18,1,j,25*paso*j,1);b.Forma("M-2 0 Q11 -1 9 11 Q0 14 -2 4","434F67",T,2.6);b.Fin();}
            b.E(0,0,5,3,O,T,1.8);b.Caja(-20,5,40,7,3,"E06E6F",T,2);
        }else if(id==41){
            b.E(0,13,13,11,"FFBDBF",T,3);
            for(int j=-1;j<=1;j+=2){
                b.Mover(j*16,-5,j,paso*6*j,1);
                b.Forma("M0 -3 L8 -15 Q15 -17 11 -6 Q22 -8 16 0 Q20 10 1 7Z","F4809C",T,2.4);b.Fin();}
            b.E(0,-5,23,17,"FFD3D5",T,3);
            for(int j=-1;j<=1;j+=2){if(dormido)b.Linea(j*11-3,-5,j*11+3,-5,T,2.4);else b.E(j*11,-5,2.7,2.8,T);b.E(j*15,0,3.8,2,"EE8A97");b.E(j*10,19,5,4,"FFBBCC",T,2);}
            b.Forma("M-5 -2 Q0 4 5 -2",null,T,2);
        }else if(id==42){
            for(int j=-1;j<=1;j+=2){b.Mover(j*9,-7,1,25*j+aleteo*j*23);b.E(0,-11,8,13,"E9FBFF",T,2.5);b.Fin();}
            b.E(0,3,23,17,O,T,3);b.Forma("M-11 -10 Q-2 1 -9 16 M-19 -4 Q-13 4 -18 11",null,"614336",4);
            b.E(12,2,13,13,"FFDF76",T,2.3);if(dormido){b.Linea(6,1,10,1,T,2);b.Linea(16,1,20,1,T,2);}else{b.E(8,1,2,2,T);b.E(18,1,2,2,T);}b.E(14,5,2,1.6,T);
        }else{
            b.E(-7,1,18,18,"E4AC83",T,3);b.Forma("M-4 3 Q-3 -3 -9 -2 Q-17 2 -9 9 Q1 15 6 3 Q9 -7 -3 -12",null,"AB6751",2.7);
            b.Forma("M-25 15 Q-14 12 10 10 Q6 -8 19 -8 Q30 -6 27 12 Q25 24 -21 21Z","C2D890",T,3);
            for(int j=0;j<2;j++){double u=11+j*12;double y=-14+paso*4*(j==1?1:-1);b.Linea(u,-6,u,y,T,2.5);b.E(u,y,3,3,T);}
            b.Forma("M14 3 Q18 8 22 3",null,T,2);
        }
        b.Fin();
    }
 }
}