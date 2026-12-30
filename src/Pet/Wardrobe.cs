// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Bruma.Jardin {
    internal static class Armario {
        internal const int Traje=26,Animal=32,Canela=62,Ranuras=5,Comida=100;
        internal static readonly string[] Pieza={"Brote de menta","Moño de fresa","Patito","Boina de ciruela","Auriculares","Corona de miel","Sombrero lunar","Margarita","Aureola",
            "Bufanda de mar","Moño de coral","Pañuelo lila","Cascabel","Taza de cacao","Suculenta","Fantasmin","Pollito","Luna dormida",
            "Gorro de dormir","Cerecitas","Piluso de limón","Boina marinera","Medalla de sol","Capa de viajero","Osito de felpa","Farol de papel",
            "Pijama de luna","Pijama de fresas","Pijama de nubes","Piloto amarillo","Traje marinero","Jersey de pino",
            "Nube · Conejita","Miel · Osito","Nori · Calicó","Chispa · Zorrito",
            "Pastel de cereza","Ranita de lluvia","Miel de abeja","Noche de magia",
            "Pipo · Pingüino","Lila · Ajolote","Bibi · Abejita","Mora · Caracol",
            "Gorro de durazno","Boinita de nube","Clavel de té","Mariposa azul","Lacito de miel","Bufanda de mora",
            "Jardinero azul","Vestido rosa","Cárdigan limón","Peto de hojas","Camiseta mar","Pijama de osos",
            "Suéter de fresas","Vestido de tul","Chaqueta varsity","Piloto de rana","Kimono sakura","Blusa de encaje","Canela · Perrito"};
        internal static readonly string[] Sitios={"Cabeza","Cuello","Amigos","Ropa","Mascotas"};
        internal static readonly string[] Rareza={"Común","Especial","Estelar"};
        internal static readonly string[] Tono={"81D6BB","C3A8EF","FFCA60"};
        internal static readonly int[] Tipo={0,0,1,0,1,2,2,0,1, 0,0,1,2, 0,0,1,1,2,
            1,0,0,1,2,1,2,1, 2,1,0,0,1,1, 1,1,1,2, 1,1,2,2, 1,2,1,1, 0,0,1,1,0,1, 0,0,0,1,0,1,1,2,1,1,2,1,2};
        internal static readonly int[] Puntos={10,16,24};

        internal static bool Conjunto(int n){return n>=36&&n<40;}
        internal static bool Dog(int id){return id<0||id==Canela;}
        internal static int Sitio(int id){return id==Canela?4:id<9?0:id<13?1:id<18?2:id<22?0:id<24?1:id<Traje?2:id<Animal?3:id<36?4:id<40?3:id<44?2:id<48?0:id<50?1:3;}
        internal static string Nombre(int id){return id<0?"Mochi":Pieza[id].Split('·')[0].Trim();}
        internal static void Vestir(int[] r,int id){
            int sitio=id==-1?4:Sitio(id);
            if(sitio==3&&Conjunto(r[3])&&r[0]==r[3])r[0]=-1;
            r[sitio]=id;
            if(Conjunto(id)){r[0]=id;r[1]=-1;}
        }
    }
}