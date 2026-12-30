// SPDX-License-Identifier: GPL-3.0-only
using System;
namespace Bruma.Jardin {
internal static class Coleccion {
 const string leche="FFF9E9",tinta="483640",miel="FFCA57";
 static readonly string[] colores={"FFF6D7","FFB2C8","FFE585","FFEFCF","FBF6EE","BDE5E3","EB6980","C3ADFA","C0454E","96DC85","F78EA3","9AD8ED"};
 static void Flor(Pincel b,double x,double y,double s,string c){
  b.Mover(x,y,s);for(int i=0;i<5;i++){b.Mover(0,0,1,i*72);b.E(0,-5,3.5,4.6,c);b.Fin();}
  b.E(0,0,3.1,3.1,miel);b.Fin();
 }
 static void Lazo(Pincel b,int y,string rosa,string hilo){
  b.Mover(0,y,.88);b.Forma("M0 0 Q-21 -17 -17 1 Q-18 15 0 1 Q19 15 17 -2 Q18 -16 0 0Z",rosa,hilo,2);
  b.E(0,0,4,5,rosa,hilo,2);b.Fin();
 }
 static void Volado(Pincel b,double y,string c,string linea){
  b.Caja(-42,y-6,84,7,1,c);
  for(int j=-4;j<=4;j++)b.Forma("M"+(10*j-5)+" "+y+" q5 9 10 0",c,linea,1.5);
 }
 internal static void Coser(Pincel b,int id){
  string color=colores[id-50];
  b.Caja(-45,-10,90,64,1,color);
  switch(id){
   case 50:case 53:{
    bool jean=id==50;string c=jean?"639FE1":"65BD90",h=jean?"335887":"327859";
    b.Caja(-45,35,90,23,2,c);
    for(int k=-1;k<=1;k+=2){
     b.Linea(22*k,4,13*k,32,h,12);b.Linea(22*k,3,13*k,32,c,8);
    }
    b.Forma("M-40 35 H-25 Q-20 35 -20 27 V23 H20 V27 Q20 35 25 35 H40",c,h,2.2);
    for(int k=-1;k<=1;k+=2)b.E(14*k,28,3,3,miel,h,1.5);
    b.Forma("M-12 36 H12 V46 Q0 56 -12 46Z",jean?"91C6FC":"A5E4A1",h,1.8);
    if(jean)Flor(b,1,42,.58,leche);else {b.E(-4,39,5,3,h);b.E(3,36,4.5,3.5,h);b.Linea(0,39,0,44,h,2);}
    break;}
   case 51:case 57:{
    bool tul=id==57;string h=tul?"8368B4":"D6527C";
    for(int j=-3;j<=3;j++)b.Linea(7*j,30,11*j,56,tul?"E5D8FF":"FFE1EE",4);
    Volado(b,53,leche,tul?"BA92EB":"EC88A5");b.Linea(-38,35,38,35,h,6);
    for(int i=-1;i<=1;i+=2){b.E(i*11,17,12,10,leche);if(tul)b.Luz(i*17,44,.55,leche);}
    Lazo(b,32,tul?"FFE073":"FF6992",h);break;}
   case 52:case 58:{
    bool v=id==58;string h=v?"803549":"DC8B3A";
    b.Forma("M-24 8 L0 31 24 8Z",leche,h,3);b.Linea(0,31,0,55,h,3);
    if(v){b.Linea(-40,49,40,49,leche,3.2);b.Estrella(14,33,.52,miel);}
    else {b.E(16,32,5,6,miel,h,1.4);b.E(19,26,4,2,"6BA174");b.Linea(-21,43,-12,43,h,2);}
    for(int i=0;i<2;i++)b.E(0,34+i*10,2.6,2.6,leche,h,1.5);break;}
   case 54:
    for(int i=0;i<4;i++)b.Linea(-42,16+i*10,42,16+i*10,"4E8DC9",5);
    b.Linea(-42,53,42,53,"275680",4);b.Corazon(9,31,.77,"FF5B59");break;
   case 55:
    for(int j=-2;j<=2;j++){b.E(j*15,20,2.4,2.4,leche);b.E(j*15,49,2.4,2.4,leche);}
    for(int i=-1;i<=1;i+=2)b.E(i*10,28,5,5,"B77A56",tinta,1.6);
    b.E(0,35,13,11,"D69D67",tinta,1.7);b.E(0,38,7,5,leche);
    b.E(0,36,2.3,1.7,tinta);b.E(-5,33,1.6,2,tinta);b.E(5,33,1.6,2,tinta);break;
   case 56:
    b.Linea(-40,51,40,51,"AC325B",6);
    for(int i=-2;i<=2;i++){b.E(i*12,20,1.5,2,leche);b.E(i*12,43,1.5,2,leche);}
    b.E(0,33,13,13,leche);Atelier.Fresa(b,0,34,.96);break;
   case 59:
    b.Linea(0,6,0,55,"3C9868",3);
    for(int i=-1;i<=1;i+=2){
     b.E(i*12,33,5,5,leche,"348755",2);b.E(i*12,33,2,2,tinta);
     b.Caja(i*16-6,42,12,8,3,"73CA74","348755",1.5);
    }
    b.Forma("M-7 35 Q0 42 7 35",null,"2D644D",2.4);b.E(0,48,3,3,miel);break;
   case 60:
    b.Linea(-27,4,15,36,leche,6);b.Linea(28,4,-14,36,leche,6);
    b.Caja(-38,33,76,14,2,"78407F");b.Linea(-37,40,37,40,miel,3);
    Flor(b,-17,26,.7,"FFDCD9");Flor(b,16,50,.75,leche);Flor(b,5,40,.9,"FFE5F1");break;
   case 61:
    Volado(b,52,leche,"66A7C5");Volado(b,24,leche,"77AECC");
    Lazo(b,25,"4094BD","28608B");
    for(int j=-2;j<=2;j++)Flor(b,j*16,39,.55,leche);break;
  }
  if(id!=51&&id!=57&&id!=61)b.Linea(-37,id==50||id==53?58:54,37,id==50||id==53?58:54,tinta,2);
 }
 internal static void Falda(Pincel b,int id){
  bool tul=id==57;
  string franja=tul?"8368B4":"D6527C",doblez=tul?"E6DCFF":"FFE0EC";
  const string forma="M-33 34 Q-40 38 -43 52 Q-44 58 -36 57 Q-31 63 -24 58 Q-19 64 -12 59 Q-5 64 0 60 Q6 64 12 59 Q19 64 24 58 Q30 63 36 57 Q44 58 43 52 Q40 38 33 34";
  b.Forma(forma,colores[id-50],null);b.Clip(forma);
  for(int i=-3;i<=3;i++)b.Forma("M"+(8*i)+" 34 l"+(3*i-3)+" 22 h7Z",doblez,null);
  b.Forma("M-45 49 Q0 57 45 49 L45 70 H-45Z",leche,franja,1);
  b.Fin();b.Forma(forma,null,"151116",3.9);
  b.Linea(-32,35,32,35,franja,5.5);
  for(int i=-1;i<=1;i+=2)if(tul)b.Luz(20*i,45,.54,leche);else b.E(20*i,45,2,2,leche);
  Lazo(b,33,tul?"FFE073":"FF6992",franja);
 }
 internal static void Icono(Pincel b,int id){
  const string forma="M-13 -25 Q0 -14 13 -25 L26 -20 37 0 24 8 19 1 21 26 Q0 30 -21 26 L-19 1 -24 8 -37 0 -26 -20Z";
  if(id==51||id==57)FormaVestido(b,id);else{
  b.Clip(forma);b.Mover(0,-37,1,0,1.16);Coser(b,id);b.Fin();b.Fin();
  b.Forma(forma,null,tinta,3);}
 }
 static void FormaVestido(Pincel b,int id){
  const string fig="M-10 -26 Q0 -18 10 -26 Q30 -27 29 -9 L18 -5 15 -10 14 0 Q25 10 31 23 Q0 32 -31 23 Q-25 10 -14 0 L-15 -10 -18 -5 -29 -9 Q-30 -27 -10 -26Z";
  b.Clip(fig);b.Mover(0,-35,.88,0,1.06);Coser(b,id);b.Fin();b.Fin();
  b.Forma(fig,null,tinta,3);
 }
}
}