// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Linq;
namespace Bruma.Jardin {
 internal sealed class Partida {
    public int Version=36, Saciedad=52, Sobres=3, Sellos, Packs, Lavados, Abiertos, Despertares, Comidas, Lugar;
    public long Teclas,Clics,XPJuegos;
    public int Partidas;
    internal long Experiencia{get{return Total+XPJuegos;}}
    public int[] Puestos={-1,-1,16,-1,-1};
    public List<int> Piezas=new List<int>{16,34};
    public int[] Almacen=Enumerable.Repeat(2,11).ToArray();
    public bool Nocturno=true;
    public int Cama=23*60,Alarma=7*60;
    public long Cafe, Despierto, UltimaComida=DateTime.UtcNow.Ticks;
    public int Hitos;
    public string Nombre="Mochi";
    public List<string> Logros=new List<string>();
    internal long Total{get{return Teclas+Clics;}}
    internal int Nivel{get{return Experiencia<100?1:Experiencia<500?2:Experiencia<1500?3:4+(int)((Experiencia-1500)/2500);}}
    internal string Etapa{get{return Nivel<3?"Bebé":Nivel<6?"Peque":Nivel<11?"Joven":"Adulto";}}
    internal long Piso{get{return Nivel==1?0:Nivel==2?100:Nivel==3?500:1500L+(Nivel-4)*2500L;}}
    internal long Meta{get{return Nivel==1?100:Nivel==2?500:Nivel==3?1500:Piso+2500;}}
    internal int Animal{get{return Puestos[4];}}
    internal Rutina Dieta{get{return Rutina.De(Animal);}}
    internal string Apodo{get{return Animal<0?Nombre:Armario.Nombre(Animal);}}
    internal bool Valida(){
        if(XPJuegos<0||XPJuegos>10000000000L||Partidas<0||(Version!=34&&Version!=35&&Version!=36)||Teclas<0||Clics<0||Teclas>10000000000L||Clics>10000000000L||Piezas==null||
            Puestos==null||Puestos.Length!=5||Almacen==null||Almacen.Length!=11||Logros==null||Piezas.Any(i=>i<0||i>=Armario.Pieza.Length)||
            Abiertos<0||Lugar<0||Lugar>2||Sobres<0||Packs<0||Saciedad<0||Saciedad>100||Almacen.Any(i=>i<0)||Cama<0||Cama>=1440||Alarma<0||Alarma>=1440||Cama==Alarma)return false;
        for(int j=0;j<5;j++){int id=Puestos[j];if(id!=-1&&(!Piezas.Contains(id)||Armario.Sitio(id)!=j&&!(j==0&&Armario.Conjunto(id))))return false;}
        return true;
    }
 }
 internal sealed class Reparto {
    internal static readonly string[] Grupos={"Cabeza y cuello","Ropa","Mascotas","Conjuntos","Amigos","Comida × 4"};
    internal readonly int[] Pesos={17,27,8,10,13,25};
    readonly int[] suma=new int[6], pesos=new int[Armario.Pieza.Length+3];
    int total;
    internal static int Grupo(int n){return n>=Armario.Pieza.Length?5:Armario.Conjunto(n)?3:Armario.Sitio(n)==2?4:Armario.Sitio(n)==3?1:Armario.Sitio(n)==4?2:0;}
    internal Reparto(Partida p){
        for(int n=0;n<pesos.Length;n++)if(n>=Armario.Pieza.Length||!p.Piezas.Contains(n)){
            int g=Grupo(n);
            pesos[n]=g==0||g==1?new[]{10,5,2}[Armario.Tipo[n]]:1;
            suma[g]+=pesos[n];
        }
        for(int g=0;g<6;g++){if(suma[g]==0)Pesos[g]=0;total+=Pesos[g];}
    }
    internal double GrupoPct(int g){return 100.0*Pesos[g]/total;}
    internal double Prob(int n){int g=Grupo(n);return pesos[n]==0?0:GrupoPct(g)*pesos[n]/suma[g];}
    internal int Elegir(Random azar){
        int g=0,x=azar.Next(total);
        while(x>=Pesos[g])x-=Pesos[g++];
        x=azar.Next(suma[g]);
        for(int i=0;i<pesos.Length;i++)if(Grupo(i)==g&&(x-=pesos[i])<0)return i;
        throw new InvalidOperationException();
    }
 }
 internal sealed class Hogar {
    internal Partida Datos=new Partida();
    internal bool Dormido, Pendiente, Importado;
    internal bool Juntos{get{return false;}}
    internal readonly Random Azar;
    internal string Aviso="";

    internal const int Racion=100, Costo=500;
    internal static readonly long[] Metas={100000,1000000,10000000};
    internal static readonly int[] Regalo={5,15,50};
    internal static readonly string[] Id={"BRUMA_BATH","BRUMA_FOOD","BRUMA_TRAVEL","BRUMA_SET","BRUMA_WAKE","BRUMA_100K","BRUMA_1M","BRUMA_10M"};
    internal static readonly string[] Titulos={"Como nuevo","Buen provecho","Tres paisajes","De punta en blanco","¡Arriba!","Cien mil huellas","Un millón de huellas","Diez millones de huellas"};
    internal static readonly string[] Logro={"Completá el baño","Dale de comer 5 veces","Jugá en los 3 destinos","Conseguí un conjunto","Despertalo con café o alarma","100.000 · 5 sobres y 1 pack","1.000.000 · 15 sobres y 3 packs","10.000.000 · 50 sobres y 10 packs"};
    internal Hogar(int? seed=null){Azar=seed.HasValue?new Random(seed.Value):new Random();}
    internal void Cambiar(string nota=""){
        Pendiente=true;Aviso=nota;
        var p=Datos;
        bool[] pruebas={p.Lavados>=1,p.Comidas>=5,(p.Sellos&7)==7,p.Piezas.Any(Armario.Conjunto),p.Despertares>0,(p.Hitos&1)!=0,(p.Hitos&2)!=0,(p.Hitos&4)!=0};
        for(int i=0;i<Id.Length;i++)if(pruebas[i]&&!p.Logros.Contains(Id[i])){
            p.Logros.Add(Id[i]);if(Aviso=="")Aviso="Logro · "+Titulos[i];
        }
        
    }
    internal bool Pulso(bool clic){
        var p=Datos;int anterior=p.Nivel;
        if(clic)p.Clics++;else p.Teclas++;
        Pendiente=true;
        if(p.Total%Racion!=0){
            if(p.Nivel==anterior)return false;
            p.Sobres+=2;p.Packs++;Cambiar(Idioma.F("Nivel {0} · +2 sobres y 1 pack",p.Nivel));return true;
        }
        int comida=p.Dieta.Menu[Azar.Next(3)];p.Almacen[comida]++;
        int sobres=p.Total%Costo==0?1:0,packs=0;
        string nota="+1 "+Idioma.T(Rutina.Platos[comida]);
        if(anterior!=p.Nivel){sobres+=2;packs++;nota=Idioma.T("Nivel")+" "+p.Nivel+" · "+nota;}
        for(int n=0;n<3;n++)if(p.Total>=Metas[n]&&(p.Hitos&(1<<n))==0){
            p.Hitos|=1<<n;sobres+=Regalo[n];packs+=new[]{1,3,10}[n];nota=Idioma.T(Titulos[5+n]);
        }
        p.Sobres+=sobres;p.Packs+=packs;
        Cambiar(nota+(sobres>0?" · +"+sobres+" "+Idioma.T("Sobres"):"")+(packs>0?" · +"+packs+" "+Idioma.T("Pack de comida"):""));return true;
    }
    internal int FinJuego(int xp,int porcion){
        if(xp<=0||xp>100||porcion < -1||porcion>2||Dormido)return 0;
        var p=Datos;int antes=p.Nivel;
        p.XPJuegos+=xp;p.Partidas++;
        int delta=p.Nivel-antes;
        p.Sobres+=2*delta;p.Packs+=delta;
        if(porcion>=0)p.Almacen[p.Dieta.Menu[porcion]]++;
        Cambiar(delta>0?Idioma.F("Nivel {0} · +2 sobres y 1 pack",p.Nivel):"+"+xp+" XP");
        return delta;
    }
    internal int Abrir(){
        var p=Datos;if(p.Sobres<=0)return -1;
        int sorteo=new Reparto(p).Elegir(Azar);
        p.Sobres--;p.Abiertos++;
        if(sorteo<Armario.Pieza.Length)p.Piezas.Add(sorteo);
        else{int n=p.Dieta.Menu[sorteo-Armario.Pieza.Length];p.Almacen[n]+=4;sorteo=Armario.Comida+n;}
        Cambiar();return sorteo;
    }
    internal bool Canjear(int n){
        var p=Datos;if(p.Packs<=0||n<0||n>2)return false;
        int id=p.Dieta.Menu[n];p.Packs--;p.Almacen[id]+=6;Cambiar("+6 "+Idioma.T(Rutina.Platos[id]));return true;
    }
    internal bool Alimentar(int n){
        var p=Datos;if(Dormido||n<0||n>2||p.Saciedad>=100)return false;
        int id=p.Dieta.Menu[n];if(p.Almacen[id]<1)return false;
        p.Almacen[id]--;p.Comidas++;
        p.Saciedad=Math.Min(100,p.Saciedad+Armario.Puntos[n]);p.UltimaComida=DateTime.UtcNow.Ticks;
        Cambiar(p.Saciedad>=100?"¡Pancita llena!":"¡Ñam!");return true;
    }
    internal bool Equipar(int n){
        if(n < -1||n>=Armario.Pieza.Length||n!=-1&&!Datos.Piezas.Contains(n))return false;
        int sitio=n<0?4:Armario.Sitio(n);var r=Datos.Puestos;
        if(r[sitio]==n&&sitio!=4){
            if(Armario.Conjunto(n)&&r[0]==n)r[0]=-1;r[sitio]=-1;
        }else Armario.Vestir(r,n);
        Cambiar();return true;
    }
    internal bool Pasear(int lugar){Datos.Sellos|=(1<<lugar);Cambiar();return true;}
    internal void Banar(){Datos.Lavados++;Cambiar("¡Qué bien huele!");}
    internal bool Noche(DateTime ahora){
        int m=ahora.Hour*60+ahora.Minute;
        return Datos.Nocturno&&(Datos.Cama>Datos.Alarma?m>=Datos.Cama||m<Datos.Alarma:m>=Datos.Cama&&m<Datos.Alarma);
    }
    internal bool Revisar(DateTime ahora){
        var p=Datos;long t=ahora.Ticks;
        long hambre=(ahora.ToUniversalTime().Ticks-p.UltimaComida)/(TimeSpan.TicksPerMinute*18);
        if(hambre>0){p.Saciedad=(int)Math.Max(0,p.Saciedad-hambre);p.UltimaComida+=hambre*TimeSpan.TicksPerMinute*18;Pendiente=true;}
        bool nuevo=Noche(ahora)&&t>=p.Cafe&&t>=p.Despierto;
        if(nuevo==Dormido)return false;
        Dormido=nuevo;
        if(!nuevo&&p.Nocturno)p.Despertares++;
        Cambiar(nuevo?"Shhh… hora de dormir":"¡Buen día, "+p.Apodo+"!");return true;
    }
    internal void Despertar(DateTime ahora,bool cafe){
        if(!Dormido)return;
        var p=Datos;
        if(cafe)p.Cafe=ahora.AddMinutes(30).Ticks;
        else{var fin=ahora.Date.AddMinutes(p.Alarma);if(fin<=ahora)fin=fin.AddDays(1);p.Despierto=fin.Ticks;}
        Revisar(ahora);
    }
 }
 internal sealed class Archivo {
    readonly string carpeta;
    internal string Ruta{get{return Path.Combine(carpeta,"partida.json");}}
    readonly JavaScriptSerializer js=new JavaScriptSerializer{MaxJsonLength=64000,RecursionLimit=12};
    internal bool Respaldo;
    internal Archivo(string dir){carpeta=dir;}
    Partida Leer(string f){
        try{
            if(!File.Exists(f)||new FileInfo(f).Length>64000)return null;
            var p=js.Deserialize<Partida>(File.ReadAllText(f));
            return p.Valida()?p:null;
        }catch{return null;}
    }
    internal Hogar Copiar(Hogar casa){
        return new Hogar{Datos=js.Deserialize<Partida>(js.Serialize(casa.Datos)),Dormido=casa.Dormido};
    }
    static void Migrar(Hogar casa,Partida partida){
        if(partida.Version<36){
            // En 3.5 estos dos regalos se asignaban antes del primer sorteo.
            // Los conjuntos 36..39 y las prendas nuevas nunca existieron en 3.2.
            partida.Piezas.RemoveAll(i=>i==50||i==51||
                partida.Abiertos==0&&(Armario.Conjunto(i)||i>=50));
            for(int j=0;j<partida.Puestos.Length;j++)
                if(!partida.Piezas.Contains(partida.Puestos[j]))partida.Puestos[j]=-1;
            if(partida.Abiertos==0&&!partida.Piezas.Any(Armario.Conjunto))
                partida.Logros.RemoveAll(id=>id==Hogar.Id[3]);
            casa.Pendiente=true;partida.Version=36;
        }
        casa.Datos=partida;
    }
    internal void Cargar(Hogar casa,string anterior,string juego34=null,string juego35=null){
        if(File.Exists(Ruta)||File.Exists(Ruta+".bak")){
            var p=Leer(Ruta);if(p==null){p=Leer(Ruta+".bak");Respaldo=true;}
            if(p==null)throw new InvalidDataException("No se pudo leer la partida ni su respaldo. Se mantuvieron los dos archivos.");
            Migrar(casa,p);return;
        }
        if(!string.IsNullOrEmpty(juego35)&&(File.Exists(juego35)||File.Exists(juego35+".bak")))juego34=juego35;
        if(!string.IsNullOrEmpty(juego34)&&(File.Exists(juego34)||File.Exists(juego34+".bak"))){
            var inicial=Leer(juego34)??Leer(juego34+".bak");
            if(inicial==null)throw new InvalidDataException("No se pudo leer la partida de Mascotas. Se conservaron los archivos originales.");
            casa.Importado=true;Migrar(casa,inicial);casa.Pendiente=true;return;
        }
        casa.Datos.Version=36;
        if(!string.IsNullOrEmpty(anterior)){
            var previo=Leer(anterior)??Leer(anterior+".bak");
            if(previo!=null){
                var p=casa.Datos;
                p.Saciedad=previo.Saciedad;p.Sobres=previo.Sobres;p.Sellos=previo.Sellos;
                foreach(var n in previo.Piezas)if(!p.Piezas.Contains(n)&&n<36)p.Piezas.Add(n);
                p.Puestos=previo.Puestos;casa.Importado=true;
            }
        }
        casa.Pendiente=true;
    }
    internal void Guardar(Hogar casa){
        if(!casa.Pendiente)return;
        Directory.CreateDirectory(carpeta);
        if(!casa.Datos.Valida())throw new InvalidDataException();
        string texto=js.Serialize(casa.Datos);
        File.WriteAllText(Ruta+".tmp",texto);
        if(File.Exists(Ruta))File.Replace(Ruta+".tmp",Ruta,Respaldo?Ruta+".rota":Ruta+".bak");
        else File.Move(Ruta+".tmp",Ruta);
        casa.Pendiente=false;Respaldo=false;
    }
 }
}