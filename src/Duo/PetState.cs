// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Bruma {
    internal static class Armario {
        internal const int Traje=26,Animal=32,Ranuras=5;
        internal static readonly string[] Pieza={"Brote de menta","Moño de fresa","Patito","Boina de ciruela","Auriculares","Corona de miel","Sombrero lunar","Margarita","Aureola",
            "Bufanda de mar","Moño de coral","Pañuelo lila","Cascabel","Taza de cacao","Suculenta","Fantasmin","Pollito","Luna dormida",
            "Gorro de dormir","Cerecitas","Piluso de limón","Boina marinera","Medalla de sol","Capa de viajero","Osito de felpa","Farol de papel",
            "Pijama de luna","Pijama de fresas","Pijama de nubes","Piloto amarillo","Traje marinero","Jersey de pino",
            "Nube · Conejita","Miel · Osito","Nori · Gatito","Chispa · Zorrito"};
        internal static readonly string[] Sitios={"Cabeza","Cuello","Amigos","Trajes","Mascotas"};
        internal static readonly string[] Rareza={"Común","Especial","Estelar"};
        internal static readonly string[] Tono={"81D6BB","C3A8EF","FFCA60"};
        internal static readonly int[] Tipo={0,0,1,0,1,2,2,0,1, 0,0,1,2, 0,0,1,1,2,
            1,0,0,1,2,1,2,1, 2,1,0,0,1,1, 1,1,1,2};
        internal static readonly string[] Comida={"Manzana","Galletita","Pollo"};
        internal static readonly int[] Puntos={10,16,24};
        internal static int Sitio(int id){return id<9?0:id<13?1:id<18?2:id<22?0:id<24?1:id<Traje?2:id<Animal?3:4;}
        internal static int Grupo(int id){return id<Traje?0:id<Animal?1:2;}
        internal static int Peso(int id){return Tipo[id]==2?2:Tipo[id]==1?5:10;}
        internal static string Nombre(int id){return id<0?"Mochi":Pieza[id].Split('·')[0].Trim();}
    }

    // Un sorteo de grupo, seguido de uno de pieza. La tabla de la interfaz
    // utiliza exactamente las mismas opciones y los mismos pesos.
    internal sealed class Reparto {
        internal static readonly string[] Grupos={"Accesorios","Trajes","Mascotas"};
        readonly int[] grupo={65,25,10},sumas=new int[3];
        readonly int[] pesos=new int[Armario.Pieza.Length];
        readonly int total;
        internal Reparto(Crianza c){
            for(int i=0;i<pesos.Length;i++)if(!c.Piezas.Contains(i)){
                int g=Armario.Grupo(i);
                pesos[i]=g==2?1:Armario.Peso(i);
                sumas[g]+=pesos[i];
            }
            for(int i=0;i<3;i++){if(sumas[i]==0)grupo[i]=0;total+=grupo[i];}
        }
        internal double PorGrupo(int g){return total==0?0:100.0*grupo[g]/total;}
        internal double PorPieza(int n){
            int g=Armario.Grupo(n);
            return pesos[n]==0?0:PorGrupo(g)*pesos[n]/sumas[g];
        }
        internal static string Mostrar(double valor){
            return valor.ToString("0.##",System.Globalization.CultureInfo.GetCultureInfo("es-AR"))+" %";
        }
        internal int Sortear(Random azar){
            if(total==0)return -1;
            int v=azar.Next(total),g=0;
            while(v>=grupo[g])v-=grupo[g++];
            v=azar.Next(sumas[g]);
            for(int n=0;n<pesos.Length;n++)if(Armario.Grupo(n)==g&&(v-=pesos[n])<0)return n;
            throw new InvalidOperationException();
        }
    }
    internal sealed class Crianza {
        public long Bano {get;set;}
        public long Juego {get;set;}
        internal bool Compartida;
        public int Sellos {get;set;}
        public int Saciedad {get;set;}
        public int Sobres {get;set;}
        public long ComidaUtc {get;set;}
        public long SobreUtc {get;set;}
        public int DiaPremio {get;set;}
        public int[] Puestos {get;set;}
        public List<int> Piezas {get;set;}
        internal const long Racion=TimeSpan.TicksPerMinute*18;
        internal const long Espera=TimeSpan.TicksPerHour*6;
        internal bool Completa {get{return Piezas.Count==Armario.Pieza.Length;}}
        public Crianza(){
            Saciedad=52;Sobres=2;ComidaUtc=SobreUtc=DateTime.UtcNow.Ticks;
            Puestos=Enumerable.Repeat(-1,Armario.Ranuras).ToArray();Piezas=new List<int>();
        }
        internal Crianza Copia(){
            var c=(Crianza)MemberwiseClone();c.Puestos=(int[])Puestos.Clone();c.Piezas=Piezas.ToList();return c;
        }
        internal void Validar(long ahora){
            Sellos&=7;
            Saciedad=Perfil.Limite(Saciedad,0,100);Sobres=Perfil.Limite(Sobres,0,4);
            Piezas=(Piezas??new List<int>()).Where(i=>i>=0&&i<Armario.Pieza.Length).Distinct().ToList();
            Puestos=(Puestos??new int[0]).Concat(Enumerable.Repeat(-1,Armario.Ranuras)).Take(Armario.Ranuras).ToArray();
            for(int i=0;i<Armario.Ranuras;i++)if(!Piezas.Contains(Puestos[i])||Armario.Sitio(Puestos[i])!=i)Puestos[i]=-1;
            Avanzar(ahora);
        }
        internal void Avanzar(long ahora){
            if(Compartida)return;
            if(ComidaUtc<=0||ComidaUtc>ahora)ComidaUtc=ahora;
            if(SobreUtc<=0||SobreUtc>ahora)SobreUtc=ahora;
            long r=(ahora-ComidaUtc)/Racion;
            Saciedad-= (int)Math.Min(Saciedad,r);
            ComidaUtc+=r*Racion;
            if(Completa){Sobres=0;return;}
            if(Sobres<3){
                long d=(ahora-SobreUtc)/Espera;
                Sobres+=(int)Math.Min(3-Sobres,d);
                SobreUtc+=d*Espera;
            }
            if(Sobres>=3)SobreUtc=ahora;
        }
        internal bool Comer(int id,DateTime utc,int dia){
            Avanzar(utc.Ticks);
            if(id<0||id>=Armario.Puntos.Length||Saciedad>=100)return false;
            Saciedad=Math.Min(100,Saciedad+Armario.Puntos[id]);ComidaUtc=utc.Ticks;
            if(!Completa&&dia>DiaPremio&&Sobres<4){Sobres++;DiaPremio=dia;}
            return true;
        }
        internal int Abrir(Random azar,long ahora){
            Avanzar(ahora);
            if(Completa||Sobres<=0)return -1;
            int elegido=new Reparto(this).Sortear(azar);
            Piezas.Add(elegido);Sobres--;
            if(Completa)Sobres=0;
            return elegido;
        }
        internal bool Vestir(int id){
            if(!Piezas.Contains(id))return false;
            int k=Armario.Sitio(id);Puestos[k]=Puestos[k]==id?-1:id;return true;
        }
    }

    // La partida se comparte entre sesiones de escritorio. Un ensayo siempre
    // usa una copia en memoria. Una apertura se guarda antes de mostrar el premio.
    internal sealed class Hogar {
        readonly string ruta;
        readonly Random azar;
        readonly JavaScriptSerializer json=new JavaScriptSerializer();
        Crianza propia;
        internal readonly Dupla Dos;
        internal bool Juntos {get{return Dos!=null&&Dos.Activa;}}
        internal Crianza Datos {get{return Juntos?Dos.Estado:propia;}private set{propia=value;}}
        internal void Actualizar(){if(Juntos)Dos.Recalcular();else propia.Avanzar(DateTime.UtcNow.Ticks);}
        internal bool Fallo {get;private set;}
        internal Hogar(string nombre,Buzon transporte=null){
            ruta=nombre;if(ruta!=null)Dos=new Dupla(ruta+".duo",transporte);azar=new Random();
            Datos=Leer(ruta)??(ruta==null?null:Leer(ruta+".bak"))??new Crianza();
        }
        Crianza Leer(string fichero){
            try{
                if(fichero==null||!File.Exists(fichero))return null;
                var c=json.Deserialize<Crianza>(File.ReadAllText(fichero));c.Validar(DateTime.UtcNow.Ticks);return c;
            }catch(Exception){return null;}
        }
        internal void Iniciar(){
            if(ruta!=null&&!File.Exists(ruta))Aplicar(c=>true);
            if(Dos!=null)Dos.Reanudar();
        }
        internal Hogar Ensayo(){return new Hogar(null){Datos=propia.Copia()};}
        bool Aplicar(Func<Crianza,bool> cambio){
            Fallo=false;
            var c=propia.Copia();if(!cambio(c))return false;
            if(ruta!=null){
                try{
                    Directory.CreateDirectory(Path.GetDirectoryName(ruta));
                    string tmp=ruta+".nuevo";File.WriteAllText(tmp,json.Serialize(c));
                    if(File.Exists(ruta))File.Replace(tmp,ruta,ruta+".bak");else File.Move(tmp,ruta);
                }catch(Exception){Fallo=true;return false;}
            }
            Datos=c;return true;
        }
        internal bool Dar(int id){
            if(Juntos)return Dueto(0,id);
            var hoy=DateTime.Today;
            return Aplicar(c=>c.Comer(id,DateTime.UtcNow,hoy.Year*10000+hoy.Month*100+hoy.Day));
        }
        internal int Sobre(){
            if(Juntos){
                var antes=Datos.Piezas;
                return Dueto(1,0)?Datos.Piezas.Except(antes).Single():-1;
            }
            int pieza=-1;
            return Aplicar(c=>(pieza=c.Abrir(azar,DateTime.UtcNow.Ticks))>=0)?pieza:-1;
        }
        internal bool Equipar(int id){if(Juntos)return Dueto(2,id);return Aplicar(c=>c.Vestir(id));}
        internal bool Pasear(int lugar){
            if(lugar<0||lugar>2)return false;
            if(Juntos)return Dueto(4,lugar);
            return Aplicar(c=>{c.Sellos|=1<<lugar;c.Juego=DateTime.UtcNow.Ticks;return true;});
        }
        internal bool Cuidar(int k){
            if(Juntos)return Dueto(3,k);
            return Aplicar(c=>{if(k==0)c.Bano=DateTime.UtcNow.Ticks;else c.Juego=DateTime.UtcNow.Ticks;return true;});
        }
        bool Dueto(int tipo,int id){
            bool hecho=Dos.Cambiar(tipo,id);Fallo=Dos.Fallo;return hecho;
        }
    }
}
