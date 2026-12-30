// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
namespace Bruma.Jardin {
 // Los pies y la costura inferior de la colcha comparten la línea de apoyo y=199.
 // Se animan las capas en forma independiente. El reloj está en segundos.
 internal static class Descanso {
  const string Borde="372D41",Blanco="FFF8E8",Lavanda="A59AE5",Lila="7466AC";
  internal const double Acostarse=1.62,Levantarse=1.40;
  internal static double S(double x,double a,double b){
   double f=Math.Max(0,Math.Min((x-a)/(b-a),1));return f*f*(3-2*f);
  }
  static double Pulso(double x,double a,double b,double c){return S(x,a,b)*(1-S(x,b,c));}
  static double Respirar(double t){
   t=t%3.85;
   return S(t,0,1.36)*(1-S(t,1.52,3.5));
  }
  static void Cama(Pincel b,double h){
   if(h<=0)return;
   b.Clip("M0 50 H220 V199 H0Z");b.Mover(0,88*(1-h));
   b.Forma("M12 173 Q15 153 44 151 L183 148 Q210 148 212 178 Q215 198 189 199 H34 Q9 198 12 173Z","7766A7",Borde,4);
   b.Forma("M16 177 Q26 181 73 180 L203 174 Q208 195 177 194 H37 Q15 193 16 177Z","C1B6F4",null);
   b.Forma("M14 152 Q3 124 17 118 C34 110 60 116 92 122 Q127 127 130 156 C135 187 91 193 62 191 Q28 193 17 181 Q4 188 9 171 Q6 161 14 152Z","FFE7CE",Borde,3.8);
   b.Forma("M17 152 Q9 124 20 122 Q37 116 69 126 Q109 133 116 156 Q110 184 53 185 Q9 183 17 152Z","FFFBF0",null);
   b.Forma("M17 151 Q25 150 29 157 M18 180 Q24 172 31 174",null,"CE9E88",2.4);
   b.Fin();b.Fin();
  }
  static void Manta(Pincel b,double h){
   if(h<=0)return;
   b.Clip("M0 50 H220 V199 H0Z");b.Mover(0,98*(1-h));
   const string forma="M68 173 C90 168 100 153 113 131 Q125 105 151 107 C187 108 203 129 203 163 Q215 177 202 187 Q196 198 163 196 C132 198 112 194 94 193 Q72 194 68 185 Q65 180 68 173Z";
   b.Forma(forma,Lavanda,Borde,4.1);
   b.Clip(forma);
   b.Forma("M63 166 Q108 193 147 186 Q181 183 181 149 Q184 169 177 177 Q200 173 199 139 L222 158 V209 H62Z","8879C7",null);
   b.Forma("M104 145 C131 108 159 110 182 122 Q143 114 130 165 Q121 181 98 174Z","B4ABED",null);
   b.Forma("M185 143 Q187 169 174 180 M205 165 Q200 173 198 175 M122 181 Q119 188 109 190",null,Lila,2.7);
   b.Estrella(153,142,.96,"FFDC83",15);
   b.Luz(135,165,.54,Blanco);b.Luz(176,129,.42,Blanco);b.Luz(190,164,.45,Blanco);
   b.Forma("M149 171 Q142 166 148 159 Q148 167 157 167 Q155 173 149 171Z","FFDE88",null);
   b.E(163,177,1.9,1.9,Blanco);b.E(172,153,2.1,2.1,Blanco);b.E(128,181,1.7,1.7,Blanco);
   b.Fin();
   // Borde mullido que pasa por delante del cuello y termina sobre la almohada.
   b.Forma("M61 173 Q63 167 73 166 Q94 163 106 140 Q120 107 139 106 Q154 104 157 112 Q141 112 132 131 C124 158 109 183 81 185 Q58 189 61 173Z","E8E0FA",Borde,3.4);
   b.Forma("M66 174 Q97 173 111 146 C120 129 124 115 138 111",null,"FFF8F7",4.2);
   b.Forma("M84 181 Q110 175 120 147",null,"C2AFE7",2.1);
   b.Fin();b.Fin();
  }
  static void Patita(Pincel b,double x,double y,int especie,double giro,double q){
   if(q<=0)return;
   string color=Atelier.Pelo(especie);
   b.Mover(x,y,q,giro);
   b.Forma("M-11 0 C-11 -8 -5 -10 2 -9 Q11 -8 11 1 Q11 9 4 9 L-5 9 Q-12 8 -11 0Z",color,"221B23",3.6);
   b.Linea(-4,5,-4,8,"AA7965",1.45);b.Linea(2,5,2,8,"AA7965",1.45);
   b.Fin();
  }
  static void Dormitar(Pincel b,double t,double n){
   for(int j=0;j<2;j++){
    double u=(t*.29+.48*j)%1;
    b.Alfa(n*Pulso(u,0,.4,1));b.Mover(155+24*u+3*Math.Sin(u*6),76-51*u,.51+.49*u,9-22*u);
    const string z="M-7 -6 L6 -6 L-6 6 L7 6";
    b.Forma(z,null,"40395C",5.2);b.Forma(z,null,Blanco,2.7);b.Fin();b.Fin();
   }
  }
  internal static void Pintar(Pincel b,int[] ropa,double t,double u,bool saliendo,bool sombra){
   var id=ropa[4];int amigo=ropa[2];
   double recostar=S(u,.14,.77),bajar=S(u,.04,.68),cama=S(u,.04,.54);
   double meter=S(u,.18,.73),tapar=S(u,.16,.70),acomodo=Pulso(u,.66,.79,.97);
   double apoyar=S(u,.32,.8),quietud=S(u,.78,.98);
   double aire=Respirar(t)*quietud,oreja=Pulso(t%9.78,5.04,5.18,5.41)*quietud;
   double estirar=saliendo?Pulso(u,.03,.22,.49):0;
   double cerrar=saliendo?S(u,.08,.35):S(u,.045,.34);
   var pose=Baile.Quieto;
   double k=Mochi.EscalaDe(ropa);
   double cx=110-38*recostar,cy=199-92*k;
   cy+=(132-cy)*bajar+2.1*acomodo-aire*.85-estirar*6;
   if(sombra)b.E(110,199,42+54*cama,5.6,"32352545");
   Cama(b,cama);
   {
    b.Mover(110-15*meter,199-13*meter,k,0,k*(1-.48*meter));
    b.Mover(-88.5,-160);
    pose.TroncoEnCama(b,id,ropa[3],ropa[1],estirar,meter);b.Fin();b.Fin();
   }
   if(amigo>=0){
    double vuelo=S(u,.24,.81),a=4*vuelo*(1-vuelo);
    double desde=amigo==42?143:179;
    b.Mover(31+133*vuelo,desde+(97-desde-aire*2.2)*vuelo-(amigo==42?76:97)*a,.76-.17*vuelo,9*a-4*vuelo);
    if(amigo==16||amigo>=40&&amigo<=43)Sastreria.Amigo(b,amigo,vuelo>=.95?0:t,false,vuelo>=.95);
    else b.Accesorio(amigo);
    b.Fin();
   }
   // Al apoyar la mejilla la cabeza conserva su tamaño. Las orejas siguen el giro.
   b.Mover(cx,cy,k+(1.03-k)*recostar,-12*apoyar-2*acomodo+estirar*4);
   b.Mover(-88.5,-68);
   pose.CaraEnCama(b,id,cerrar,apoyar,oreja);
   if(ropa[1]>=0&&apoyar<1){b.Alfa(1-apoyar);Ajuste.Cuello(b,pose,id,ropa[1]);b.Fin();}
   if(ropa[0]>=0&&recostar<1){b.Alfa(1-recostar);Ajuste.Cabeza(b,pose,id,ropa[0]);b.Fin();}
   b.Fin();b.Fin();
   double mano=S(u,.37,.72);
   Patita(b,56-4*mano,183-10*mano-aire*.7,id,6,.93*mano);
   double alto=tapar*(1+.025*aire-.018*acomodo);
   Manta(b,alto);
   Patita(b,100+3*mano,191-32*alto,id,18,mano);
   Dormitar(b,t,quietud);
  }
 }
 internal sealed partial class Pose {
  static readonly Point[] recogerI=P(64,96,62,102,61,115,65,123,78,124,81,117),recogerD=P(118,94,124,101,123,114,112,122,104,120,100,112);
  static readonly Point[] desperezarI=P(60,95,49,85,37,79,30,85,33,94,55,113);
  static readonly Point[] desperezarD=P(119,94,141,77,149,78,153,87,146,95,124,111);
  internal void TroncoEnCama(Pincel b,int id,int traje,int cuello,double estirar,double plegar){
   string pelo=Atelier.Pelo(id);
   if(id==Armario.Canela)b.E(cola.X,cola.Y,10,7,"D47735","38242C",4);else if(id<0)b.E(cola.X,cola.Y,6.2,5.45,"000000");else Atelier.Colita(b,this,id,pelo);
   Trazo(b,cuerpo,false,0,pelo,traje,cuello,id==34?2:0);

   Trazo(b,Unir(Unir(brazoI,recogerI,plegar),desperezarI,estirar),false,1,pelo);
   Trazo(b,Unir(Unir(brazoD,recogerD,plegar),desperezarD,estirar),false,-1,pelo);
  }
  internal void CaraEnCama(Pincel b,int id,double cerrado,double apoyo,double tic){
   if(!Armario.Dog(id))Atelier.Orejas(b,this,id,Atelier.Pelo(id),apoyo,tic);
   Trazo(b,cabeza,false,0,Atelier.Pelo(id),-1,-1,id==34?1:0);
   if(id==Armario.Canela)Canela(b);else if(id<0){
    b.Mover(60,37,1,-14*apoyo-tic*8);b.Mover(-60,-37);Trazo(b,izq,true);b.Fin();b.Fin();
    b.Mover(115,36,1,13*apoyo+tic*7);b.Mover(-115,-36);Trazo(b,der,true);b.Fin();b.Fin();
   }else Atelier.Cara(b,this,id);
   b.Alfa(apoyo*.74);b.E(65,79,6.1,2.7,"FFB2A3");b.E(114,77,6.1,2.7,"FFB2A3");b.Fin();
   for(int i=0;i<3;i++){
    var p=cara[i];
    if(i==1)b.E(p.X,p.Y,3.85,3.15,"0E0B12");
    else if(cerrado<.77)b.E(p.X,p.Y,4.15,4.4-4.1*cerrado,"000000");
    else{
     b.Mover(p.X,p.Y,1,-2);b.Forma("M-5 -1 Q0 3.7 5 -1",null,"15121B",3.1);b.Fin();
    }
   }
  }
 }
}
