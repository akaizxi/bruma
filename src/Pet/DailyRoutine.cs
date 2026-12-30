// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Media;

namespace Bruma.Jardin {
    // En partida y Dúo se sigue enviando el índice de la ración (0, 1, 2).
    // La mascota decide qué se ve, sin cambiar el valor ni el archivo guardado.
    internal sealed class Rutina {
        internal readonly string Juguete,Invitar,Juego;
        internal readonly int[] Menu;
        internal static readonly string[] Platos={"Manzana","Galletita","Pollo","Croquetas","Heno","Hojas","Zanahoria","Pescado","Frutos rojos","Huevo","Paté"};
        internal static readonly int[] Animales={-1,32,33,34,35,Armario.Canela};
        static readonly Rutina[] todos={
            new Rutina("Pelota","Tocá el paisaje para tirar la pelota","¡A buscar la pelota!",1,3,2),
            new Rutina("Túnel","Tocá el paisaje para poner el túnel","¡Saltitos por el túnel!",4,5,6),
            new Rutina("Peluche","Tocá el paisaje para darle su osito","¡Un abrazo para mi osito!",0,8,7),
            new Rutina("Ovillo","Tocá el paisaje para lanzar el ovillo","¡A jugar con la lana!",10,2,7),
            new Rutina("Ratón","Tocá el paisaje para lanzar el ratón","¡A atrapar el ratón!",8,9,2)
        };
        Rutina(string nombre,string pista,string juego,params int[] menu){Juguete=nombre;Invitar=pista;Juego=juego;Menu=menu;}
        internal static Rutina De(int animal){return todos[animal<32||animal>35?0:animal-31];}
        internal static void Plato(Pincel b,int id){
            const string t="49383B",amarillo="F8CD64";
            if(id<=2){b.Comida(id);return;}
            switch(id){
            case 3:case 10:
                if(id==3){
                    for(int i=0;i<7;i++){
                        double x=i<4?-18+i*12:-12+(i-4)*12;
                        b.E(x,i<4?-6:-15,6,6,i%2==0?"D9935A":"A76645",t,2.6);
                    }
                }else{
                    b.Forma("M-22 -1 V-13 C-22 -25 22 -25 22 -13 V-1Z","E78D86",t,3);
                    b.E(0,-14,22,6,"FFBC9C",t,2.5);b.Linea(-10,-14,-6,-15,"E19579",2.2);
                }
                b.Forma("M-24 -2 H24 L30 15 Q31 22 24 22 H-24 Q-31 22 -30 15Z",id==3?"7DC2D0":"C8A6DD",t);
                b.Caja(-28,-6,56,9,4,id==3?"B0E7E2":"EDCCF3",t);b.Corazon(0,12,.53,"FFFBE8");break;
            case 4:
                b.Mover(0,0,1,18);
                b.Caja(-26,-15,52,32,5,"F5D171",t);
                b.Forma("M-25 -7 L-5 -6 M4 -8 L24 -9 M-26 9 L-1 8 M6 3 H26 M-22 0 H-6",null,"BF8740",2.6);
                b.Caja(-16,-17,7,36,2,"82B879",t,2.3);b.Caja(10,-17,7,36,2,"82B879",t,2.3);b.Fin();break;
            case 5:
                for(int j=-1;j<=1;j++){
                    b.Mover(0,20,j==0?1:.84,46*j);
                    b.Forma("M0 2 Q-17 -8 -14 -20 C-26 -37 -6 -52 0 -43 Q15 -50 16 -31 Q19 -11 0 2Z",j==0?"B2DC72":"6ABB7A",t,3);
                    b.Forma("M0 -1 V-34 M0 -13 L9 -23 M0 -20 L-7 -27",null,"427C46",2.8);b.Fin();
                }break;
            case 6:
                b.Mover(0,1,1,37);
                b.Forma("M-3 -10 C-22 -22 -15 -34 -6 -25 Q1 -42 6 -24 C20 -34 20 -17 3 -10Z","77BF6D",t);
                b.Forma("M-15 -8 C-16 -20 15 -21 15 -8 C15 2 4 29 0 29 C-5 29 -14 6 -15 -8Z","FF9D4E",t);
                b.Forma("M-13 -4 H-6 M12 1 H5 M-7 11 H-2",null,"CB6533",2.5);b.Fin();break;
            case 7:
                b.Mover(0,0,1,-16);b.Forma("M-25 -2 Q-3 -33 18 -8 L30 -15 Q26 0 30 13 L17 6 Q-5 29 -25 3Z","82C5E1",t);
                b.Forma("M-7 -14 Q2 -1 -7 14",null,"456889",2.5);b.E(-14,-2,3,3,t);
                b.Linea(5,-7,3,-1,"D5EDFF",3);b.Linea(11,-5,9,1,"D5EDFF",3);b.Fin();break;
            case 8:
                b.Forma("M-2 -6 Q-24 -11 -18 -25 Q-3 -26 1 -10 Q8 -28 21 -22 Q21 -10 -2 -6Z","76B96A",t);
                for(int j=0;j<3;j++){
                    double x=j==2?0:j==0?-12:12,y=j==2?12:-2;
                    b.E(x,y,12,12,j==1?"C34965":"F26C75",t);
                    b.E(x-4,y-4,3.2,2.7,"FFD5CE");
                }break;
            case 9:
                b.Forma("M-25 3 Q-28 -9 -15 -14 C-8 -28 12 -23 16 -13 C31 -11 33 5 22 11 Q18 23 2 20 Q-19 26 -25 3Z","FFFCED",t);
                b.E(0,0,12,12,amarillo,"D98930",2.7);b.E(-3,-4,3,2,"FFF5BC");break;
            }
        }
        internal static void Objeto(Pincel b,int animal,double x,double y,double s,double giro){
            if(Armario.Dog(animal)){Paseo.Pelota(b,x,y,s,giro);return;}
            b.Mover(x,y,s,giro);
            const string t="533643";
            if(animal==34){
                b.E(0,0,15,15,"F994AC",t,2.5);
                b.Forma("M-13 -4 Q-2 -7 8 11 M-11 -9 Q2 -11 13 5 M-14 1 Q-5 2 1 14 M-10 9 Q-8 5 -5 4 M3 -13 Q14 -5 13 1",null,"B04A75",1.85);
                b.Forma("M-8 -7 Q2 -6 9 5 M-12 5 Q-5 7 -3 12",null,"FFDBD9",1.9);
            }else if(animal==33){
                b.Mover(0,0,.68);b.Accesorio(24);b.Fin();
            }else if(animal==35){
                b.Forma("M10 3 Q24 11 24 -2 Q22 -11 17 -7",null,t,2.8);
                b.Forma("M-16 2 Q-4 -17 8 -10 Q24 3 9 10 Q-17 13 -16 2Z","C7B6D9",t,2.5);
                b.E(1,-8,6,6,"E8B1C9",t,2.3);b.E(-7,0,2,2,t);b.E(-16,4,2.5,2.5,t);
            }else{
                b.Forma("M-16 -13 L9 -11 Q22 -8 20 9 L-8 14Z","82D3BA",t,2.6);
                b.E(-11,0,10,14,"416460",t,2.6);b.Forma("M-2 -12 Q7 -10 5 11 M7 -11 Q15 -8 14 10",null,"FFE58C",2.6);
            }
            b.Fin();
        }
    }
    internal sealed class JugueteVista:FrameworkElement{
        readonly int animal;
        internal JugueteVista(int id){animal=id;Width=65;Height=57;IsHitTestVisible=false;}
        protected override void OnRender(DrawingContext d){Rutina.Objeto(new Pincel(d),animal,31,29,1.36,-9);}
    }
}
