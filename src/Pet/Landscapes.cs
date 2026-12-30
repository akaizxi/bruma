// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Media;

namespace Bruma.Jardin {
    // El cuaderno y las postales comparten el dibujo a escala 360 x 268.
    // Cada plano estático se traza una vez. Sólo se mueven los elementos
    // que quedan entre planos, por ejemplo el velero detrás de la orilla.
    internal static class Paisajes {
        static DrawingGroup Plano(Action<Pincel> trazar){
            var grupo=new DrawingGroup();
            using(var dc=grupo.Open())trazar(new Pincel(dc));
            grupo.Freeze();return grupo;
        }
        static readonly DrawingGroup[] fondo={
            Plano(Montanas),Plano(Bahia),Plano(Laguna)
        };
        static readonly DrawingGroup[] cerca={
            Plano(Pradera),Plano(Arena),Plano(Campamento)
        };
        static readonly string[] sombras={"525E7841","54B56855","65282D54"};
        internal static string Sombra(int lugar){return sombras[lugar];}

        internal static void Pintar(Pincel b,int lugar,double t){
            b.Clip("M0 0 H360 V268 H0Z");
            if(lugar==0){
                b.Caja(0,0,360,268,0,"ADE4F2");
                Nube(b,53+8*Math.Sin(t*.14),49,.92,"FDFDF2","74B8CF");
                Nube(b,178+11*Math.Sin(t*.1),33,.54,"FDFDF2","74B8CF");
            }else if(lugar==1){
                b.Caja(0,0,360,268,0,"FFC1AB");
                Nube(b,17+7*Math.Cos(t*.13),67,.85,"FFE9C3","ED998D");
                Nube(b,184+9*Math.Sin(t*.11),61,.73,"FFE9C3","ED998D");
            }else b.Caja(0,0,360,268,0,"45497B");
            b.d.DrawDrawing(fondo[lugar]);
            if(lugar==0){
                Rizo(b,121,144,11,t,"EBFFFF");
                Rizo(b,254,150,14,t+1,"E0FFFF");
                Rizo(b,285,143,7,t+3,"E0FFFF");
            }else if(lugar==1){
                Velero(b,t);
                Rizo(b,83,132,19,t,"FFF1B6");
                Rizo(b,92,140,14,t+.8,"FFF1B6");
                Rizo(b,81,149,22,t+2,"FFF1B6");
                Rizo(b,89,159,10,t+3,"FFF1B6");
                Rizo(b,263,155,18,t+1,"E8FFF3");
                Rizo(b,311,164,10,t+4,"E8FFF3");
            }else{
                Estrellita(b,56,68,.52,t);
                Estrellita(b,155,40,.63,t+2);
                Estrellita(b,236,69,.48,t+4);
                Estrellita(b,278,28,.46,t+1);
                Rizo(b,111,147,10,t,"A6CAD5");
                Rizo(b,232,145,13,t+3,"A6CAD5");
            }
            b.d.DrawDrawing(cerca[lugar]);
            if(lugar==0){
                // El tallo queda fijo al inclinarse la flor.
                Margarita(b,16,258,.89,-9+4*Math.Sin(t*1.9));
                Margarita(b,313,260,.66,-5+5*Math.Sin(t*1.8-.6));
                Margarita(b,341,255,.94,11+4*Math.Sin(t*1.8-.9));
            }else if(lugar==1){
                double brillo=.5+.5*Math.Cos(t*1.62);
                b.Alfa(brillo*brillo);
                b.E(294,56,7,7,"FFF4A6");b.E(294,56,3,5,"FFFFEB");b.Fin();
            }else{
                Fuego(b,t);
                Luciernaga(b,38,121,t);
                Luciernaga(b,108,159,t+.9);
                Luciernaga(b,316,95,t+2.4);
                Luciernaga(b,244,105,t+4.6);
            }
            b.Fin();
        }

        static void Nube(Pincel b,double x,double y,double s,string crema,string tinta){
            b.Mover(x,y,s);
            b.Forma("M-34 1 C-47 1 -44 -16 -30 -16 Q-27 -16 -25 -15 C-22 -35 7 -39 13 -18 C24 -25 34 -17 33 -10 C44 -11 45 1 35 1Z",crema,tinta,2.45);
            b.Fin();
        }
        static void Rizo(Pincel b,double x,double y,double radio,double t,string color){
            double k=.72+.28*Math.Sin(t*1.7),cx=x+2.5*Math.Cos(t*1.3);
            b.Linea(cx-radio*k,y,cx+radio*k,y,color,2.5);
        }
        static void Pino(Pincel b,double x,double y,double s,bool noche=false){
            string tinta=noche?"263357":"365E54";
            b.Mover(x,y,s);
            b.Caja(-5,-27,10,35,3,noche?"916456":"BE8258",tinta,3.2);
            // Copas con ramas romas y una única línea de sombra.
            b.Forma("M-6 -96 Q0 -107 6 -96 L20 -70 Q25 -59 14 -59 L26 -41 Q30 -32 19 -32 L31 -17 Q38 -6 22 -6 Q0 -3 -22 -6 Q-38 -6 -31 -17 L-19 -32 Q-30 -32 -26 -41 L-14 -59 Q-25 -59 -20 -70Z",noche?"376578":"60B288",tinta,3.5);
            b.Forma("M-14 -59 Q-5 -57 1 -61 M-19 -32 Q-8 -30 -2 -34 M12 -32 H19",null,tinta,2.9);
            b.Fin();
        }
        static void Brote(Pincel b,double x,double y,double s,string tono,double ang=0){
            b.Mover(x,y,s,ang);
            b.Forma("M-6 -5 L-2 0 M1 -1 L5 -8",null,tono,3.3);
            b.Fin();
        }
        static void Margarita(Pincel b,double x,double y,double s,double ang){
            b.Mover(x,y,s,ang);
            const string tinta="426447";
            b.Linea(0,0,0,-14,tinta,2.8);
            b.Forma("M0 0 Q-10 0 -10 -7 Q-3 -8 0 0 Q4 -9 10 -7 Q10 0 0 0Z","74C571",tinta,2);
            b.Mover(0,-17);
            b.Forma("M-4 -5 C-4 -13 6 -12 5 -5 C13 -6 13 4 6 4 C8 11 -1 12 0 6 C-3 12 -11 8 -6 3 C-14 2 -11 -8 -4 -5Z","FFFDF3",tinta,2.1);
            b.E(0,0,3.35,3.35,"FFCC54");b.Fin();b.Fin();
        }

        // Mirador del Sol
        static void Montanas(Pincel b){
            b.Mover(263,46);
            for(int i=0;i<8;i++){
                b.Mover(0,0,1,i*45+8);
                b.Linea(0,-28,0,-33,"E99148",3.4);b.Fin();
            }
            b.E(0,0,21.8,21.8,"FFE385","E99148",2.9);b.Fin();
            b.Forma("M-8 108 Q37 72 73 111 L111 132 H-8Z M187 135 Q213 115 241 96 Q272 76 287 98 Q324 68 372 114 V139 H180Z","91C9C2","659FA9",2.1);
            b.Forma("M35 131 L97 58 Q108 45 119 57 L184 132 L199 116 Q208 106 218 115 L241 135Z","87B8DA","56889E",2.45);
            b.Forma("M76 83 L97 58 Q108 45 119 57 L144 87 Q139 92 130 88 Q125 85 120 88 Q114 93 107 86 Q101 80 95 85 Q84 93 76 83Z","F6FDFF","56889E",2.45);
            b.Forma("M-8 96 Q44 98 106 122 Q181 142 248 116 Q316 89 366 94 V143 H-8Z","80C999","508F77",2.3);
            b.Caja(-3,133,366,65,0,"8FD9DD","569DA8",2.2);
            b.Linea(117,155,128,155,"E0FFFF",2.4);
            b.Linea(274,139,286,139,"E0FFFF",2.4);
        }
        static void Pradera(Pincel b){
            b.Forma("M-5 146 Q47 132 127 158 Q208 173 261 158 Q319 141 369 154 V273 H-5Z","C3E58F","5D985C",2.6);
            Pino(b,6,147,.82);Pino(b,106,149,.52);
            Pino(b,283,160,.67);Pino(b,319,160,1.04);
            const string tinta="624336";
            // Casita de campo con hastial y puerta en arco.
            b.Mover(55,159);
            b.Caja(12,-60,11,24,2,"D98764",tinta,2.7);
            b.Forma("M-29 0 V-34 L0 -55 L29 -34 V0Z","FFF0BD",tinta,3);
            b.Forma("M-30 -28 Q-34 -25 -37 -29 Q-40 -33 -35 -37 L-6 -59 Q0 -64 6 -59 L35 -37 Q40 -33 37 -29 Q34 -25 30 -28 L0 -50Z","EE7963",tinta,3.1);
            b.E(0,-34,5.5,5.5,"A8E2E2",tinta,2.4);
            b.Forma("M-10 0 V-14 C-10 -28 10 -28 10 -14 V0Z","D28E56",tinta,2.8);
            b.E(4,-8,1.7,1.7,"664A37");b.Fin();
            b.Forma("M-5 146 Q4 139 13 148 Q15 138 24 140 Q31 141 32 150 Q44 149 44 160 H-5Z M75 160 Q74 150 83 150 C84 136 103 136 104 149 Q116 148 116 160Z","82CC78","4A8051",2.4);
            b.Forma("M-5 196 Q52 173 124 184 Q256 209 371 166 V273 H-5Z","ACDB7C","77B15B",2.4);
            b.Forma("M49 160 C65 180 159 171 145 185 C125 197 83 198 89 225 Q94 245 77 275 H292 C278 229 247 208 200 197 C168 190 188 184 163 177 C140 171 79 170 62 160Z","F8E5A9","D1BB7B",2.1);
            b.Mover(332,201,1,-5);
            b.Caja(-53,-20,96,10,3,"D99E61",tinta,2.7);
            for(int i=-1;i<=1;i++)b.Caja(i*31-6,-28,12,33,4,"F2BE78",tinta,2.9);
            b.Fin();
            Brote(b,61,201,.92,"639D53");Brote(b,48,251,.76,"689D4F",9);
            Brote(b,17,212,.65,"75AB5D");Brote(b,312,222,.72,"629A56");
            Brote(b,281,237,.73,"76AE5D",12);
            b.E(120,244,4.7,2.1,"E0C48A");b.E(131,248,2.4,1.7,"E0C48A");
            b.E(240,216,4,1.9,"E0C48A");
        }

        // Faro del Este
        static void Bahia(Pincel b){
            b.E(86,105,37,37,"FFE69C","ED9365",2.7);
            b.Forma("M-4 102 Q15 97 32 109 Q49 110 69 126 H-4Z M163 128 Q184 116 200 117 Q220 98 253 104 L294 130Z","E3A3A6","B67E8B",2.25);
            b.Caja(-4,125,368,95,0,"84CDD1","577D96",2.6);
            b.Linea(12,140,26,140,"D7FAF5",2.6);b.Linea(6,161,19,161,"E4FCF7",2.4);
            b.Linea(108,166,122,166,"E6FFFF",2.3);
            // La costa con una cornisa de pasto a los pies del faro.
            b.Forma("M217 141 Q223 132 233 133 Q242 112 282 112 Q321 104 364 91 V155 Q329 155 313 148 H237 Q218 149 217 141Z","CA8B88","865970",2.6);
            b.Forma("M241 122 Q255 107 277 108 Q313 108 323 99 Q347 90 367 91 L365 106 Q341 107 323 115 Q308 125 241 122Z","98BC7C","79615D",2.5);
            const string tinta="613F49";
            b.Mover(294,118);
            b.Forma("M-20 0 L-12 -53 H12 L20 0Z","FFF8DC",tinta,3.1);
            b.Forma("M-17 -20 L-15 -35 H15 L17 -20Z","E86758",tinta,2.8);
            b.Forma("M-5 0 V-8 C-5 -16 5 -16 5 -8 V0Z",tinta,tinta,2.6);
            b.Caja(-13,-72,26,20,3,"FFDA85",tinta,3);
            b.Caja(-19,-55,38,6,2.8,"CA5551",tinta,3);
            b.Linea(0,-93,0,-85,tinta,3.1);
            b.Forma("M-15 -71 Q-20 -71 -17 -75 L-4 -86 Q0 -89 4 -86 L17 -75 Q20 -71 15 -71Z","F27561",tinta,3);
            b.Linea(0,-66,0,-58,"FFFDE3",4);b.Fin();
            b.Forma("M313 119 C312 110 318 106 324 108 Q327 97 338 99 Q346 100 347 109 Q357 107 362 115 V119Z","8AB375","516A4A",2.5);
            b.Forma("M246 135 L249 132 M261 138 L265 133 M334 139 L337 132",null,"A7676A",2.3);
            b.Forma("M220 68 Q227 67 230 73 Q231 67 238 65 M236 55 Q241 54 243 58 Q244 54 249 53",null,"885660",2.8);
        }
        static void Velero(Pincel b,double t){
            b.Mover(41+5*Math.Sin(t*.37),148+1.1*Math.Sin(t*1.87),1,3*Math.Sin(t*1.87-.75));
            const string tinta="514256";
            b.Linea(0,-32,0,-3,tinta,2.4);
            b.Forma("M-4 -30 Q-14 -22 -16 -10 H-4Z","FFFBEC",tinta,2.3);
            b.Forma("M4 -24 Q12 -19 15 -10 H4Z","FFE99D",tinta,2.3);
            b.Forma("M-18 -4 H18 Q14 6 8 6 H-8 Q-15 5 -18 -4Z","ED7971",tinta,2.55);
            b.Linea(-13,7,14,7,"FFF7DC",2.6);b.Fin();
        }
        static void Arena(Pincel b){
            // Un solo perfil para el borde de espuma y la arena.
            const string orilla="M-8 177 Q22 164 47 174 Q69 185 94 178 Q129 168 162 178 C208 193 241 160 283 177 Q304 186 328 180 Q354 174 370 182 V276 H-8Z";
            b.Forma(orilla,"FFE5AD","FFFDF0",10.5);
            b.Forma(orilla,"FFE5AD","D7996C",2.15);
            b.Forma("M16 191 Q25 187 34 189 M93 193 L102 191 M271 190 Q280 189 286 192 M341 195 L347 193",null,"EEB980",2.7);
            b.E(19,255,14,3.2,"EBBC82");
            b.Mover(19,248,.84,-18);
            b.Forma("M-6 9 C-9 4 -18 0 -16 -7 Q-15 -12 -10 -11 Q-6 -17 0 -14 Q8 -17 11 -10 Q18 -9 16 -3 Q15 1 6 9Z","FFB5A1","874E47",2.85);
            b.Forma("M-9 -6 L-4 2 M0 -9 V1 M9 -6 L4 2",null,"CD7668",2.2);
            b.Fin();
            b.E(340,255,15,3.2,"EBBC82");
            b.Mover(340,245,.89,14);
            b.Forma("M-5 -7 C-1 -21 4 -20 6 -7 C20 -7 20 -2 10 4 C15 17 9 18 0 10 C-11 18 -15 16 -10 4 C-21 -5 -18 -8 -5 -7Z","FF906B","894B3F",2.8);
            b.E(-2,-3,2,2,"FFCC99");b.E(3,2,1.6,1.6,"FFCC99");b.Fin();
            b.Forma("M19 213 h4 M63 241 h5 M95 230 h3 M272 243 h4 M303 205 h3 M310 251 h4 M344 222 h3 M122 253 h3 M245 206 h4",null,"DBA567",3.1);
        }

        // Bosque de Luna
        static void Laguna(Pincel b){
            b.Forma("M130 32 C103 44 111 78 138 69 Q144 67 140 73 C122 94 87 82 89 54 C90 34 108 22 129 27 Q135 28 130 32Z","FFF0A9","312F52",2.8);
            b.Forma("M22 17 h.2 M70 17 h.2 M36 42 h.2 M81 79 h.2 M155 74 h.2 M184 56 h.2 M211 25 h.2 M297 80 h.2 M339 28 h.2 M251 46 h.2 M312 43 h.2",null,"FFF0C0",3.1);
            b.Forma("M-6 109 Q37 82 92 122 L135 100 Q151 92 169 103 L193 118 Q224 85 243 94 Q276 104 288 118 L367 98 V150 H-6Z","696D9F","38395E",2.4);
            b.Forma("M-4 112 Q40 112 90 133 C121 124 157 144 202 134 Q252 115 287 123 Q344 108 367 106 V171 H-4Z","37516B","2A3559",2.6);
            b.Caja(-4,139,368,43,0,"5687A5","27365A",2.4);
            b.Linea(86,143,97,143,"92C0CC",2.2);
            b.Linea(245,150,262,150,"92C0CC",2.2);
        }
        static void Estrellita(Pincel b,double x,double y,double s,double t){
            b.Luz(x,y,s*(1+.22*Math.Sin(t*1.68)),"FFEEA6");
        }
        static void Luciernaga(Pincel b,double x,double y,double t){
            x+=6*Math.Sin(t*.92);y+=5*Math.Cos(t*1.18);
            b.Alfa(.56+.44*Math.Sin(t*2.5));
            b.E(x,y,4.8,4.8,"42FFF19C");b.E(x,y,2.05,2.05,"FFEC93");b.Fin();
        }
        static void Campamento(Pincel b){
            b.Forma("M-4 136 Q46 122 120 158 Q186 171 254 155 Q313 127 366 132 V272 H-4Z","43877D","273657",2.8);
            Pino(b,41,138,.56,true);Pino(b,9,155,1.19,true);
            Pino(b,303,131,.68,true);Pino(b,343,139,1.09,true);
            b.Forma("M-6 180 Q45 154 113 175 Q155 189 232 172 Q302 162 367 188 V273 H-6Z","6CABA0","365F69",2.5);
            b.Forma("M-7 243 Q49 208 97 202 Q180 191 266 206 Q333 216 368 240 V276 H-7Z","98C3AD","4B857A",2.45);
            b.Mover(33,11,.92);
            b.E(292,183,64,7,"4D29445A");
            const string tinta="3A3047";
            b.Forma("M236 181 L271 119 Q274 114 280 115 L319 119 Q324 119 326 125 L350 177 Q352 183 345 183 H240Z","ED865A",tinta,3.4);
            b.Forma("M241 183 Q233 183 237 176 L270 118 Q274 112 278 118 L311 177 Q314 183 308 183Z","FFCE7B",tinta,3.35);
            b.Forma("M255 183 L274 144 L293 183Z","593E54",tinta,3.1);
            b.Forma("M268 108 L281 126 M281 108 L267 125",null,tinta,3);
            b.Forma("M313 138 L319 150 M321 155 L322 157",null,"FFB874",2.8);b.Fin();
            b.E(76,191,34,6,"762E4051");
            Brote(b,20,207,.85,"326C63",-8);Brote(b,113,199,.64,"387A6D");
            Brote(b,347,202,.84,"366E65",9);Brote(b,308,211,.68,"327569");
            b.E(101,245,5,2.1,"75A798");b.E(112,242,2.8,1.8,"75A798");
            b.E(274,239,5,2.1,"75A798");b.E(265,236,2.6,1.8,"75A798");
            Hongo(b,18,258,.82,-9);Hongo(b,37,260,.57,12);
            Hongo(b,340,256,.81,12);
            Brote(b,314,252,.85,"416D5F");
        }
        static void Hongo(Pincel b,double x,double y,double s,double a){
            const string tinta="373049";
            b.Mover(x,y,s,a);b.Caja(-6,-14,12,14,4,"FFF1CA",tinta,2.7);
            b.Forma("M-10 -9 C-19 -9 -11 -26 0 -26 C11 -26 19 -9 10 -9Z","F98275",tinta,2.8);
            b.E(-5,-16,2.3,2.3,"FFF4DF");b.E(3,-20,2.4,2.4,"FFF4DF");b.Fin();
        }
        static void Fuego(Pincel b,double t){
            b.Mover(76,188);
            double osc=Math.Sin(t*6.8)+.38*Math.Sin(t*9.3);
            b.E(0,-17,33+osc,30+osc,"25FFE38D");
            b.Mover(0,-4,1,2*osc,1+.05*osc);
            b.Forma("M0 0 C-16 0 -24 -16 -15 -29 Q-13 -23 -9 -22 C-4 -29 0 -34 -3 -44 Q11 -39 11 -21 Q15 -22 17 -27 C25 -11 13 0 0 0Z","FF8052","58313D",3);
            b.Forma("M-1 0 C-10 0 -12 -9 -8 -15 L-4 -11 Q1 -16 1 -25 C13 -12 11 0 -1 0Z","FFE680",null);
            b.Fin();
            b.Linea(-16,-7,16,3,"422E3A",10);b.Linea(-16,-7,16,3,"955448",5);
            b.Linea(-16,3,16,-7,"422E3A",10);b.Linea(-16,3,16,-7,"BA754D",5);
            b.E(-16,3,3,3,"F6B86D");
            for(int i=0;i<3;i++){
                double u=(t*.64+i/3.0)%1;
                b.Alfa(1-u);b.E(-8+i*9+4*Math.Sin(i+u*5),-40-u*27,1.85,2.3,"FFDC77");b.Fin();
            }
            b.Fin();
        }
    }
}
