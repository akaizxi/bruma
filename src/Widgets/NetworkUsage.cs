// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using Windows.Networking.Connectivity;
using Redes=Windows.Networking.Connectivity.NetworkInformation;
using System.Web.Script.Serialization;
namespace Bruma{
    internal class Consumo {
        public string Dia{get;set;}
        public long Entrada{get;set;}
        public long Salida{get;set;}
        public long Pruebas{get;set;}
        public bool SoloPerfil{get;set;}
        public bool Completo{get;set;}
        public long[] PorApp{get;set;}
        [System.Web.Script.Serialization.ScriptIgnore] public long[] Web=new long[4];
        internal long Total{get{return Entrada+Salida;}}
        internal static readonly string[] Etiquetas={"Multimedia","Descargas","Imágenes","Web y documentos","Pruebas de red","Sin clasificar"};
        internal static readonly string[] Colores={"9D9AFF","61C8FF","F1A7C5","65DFB1","FFCA77","58687F"};
        internal long[] Desglose(){
            var r=new long[6];long quedan=Total;
            r[4]=Math.Min(quedan,Math.Max(0,Pruebas));quedan-=r[4];
            for(int i=0;i<4;i++){
                long n=Web[i]+(PorApp!=null&&PorApp.Length==4?PorApp[i]:0);
                r[i]=Math.Min(quedan,Math.Max(0,n));quedan-=r[i];
            }
            r[5]=quedan;return r;
        }
        internal static int Grupo(string nombre){
            string n=(nombre??"").ToLowerInvariant().Replace('\\','/').Split('/').Last();
            if(new[]{"spotify.exe","vlc.exe","music.ui.exe","netflix.exe","tidal.exe","applemusic.exe","wmplayer.exe"}.Contains(n))return 0;
            if(new[]{"qbittorrent.exe","transmission-qt.exe","jdownloader2.exe","idman.exe","fdm.exe","aria2c.exe"}.Contains(n))return 1;
            return -1;
        }
    }
    internal sealed class Trafico{
        internal Conexion Red=new Conexion();
        internal double? Rx,Tx;
        internal Consumo Uso=new Consumo();
        internal string Dia{get{return DateTime.Today.ToString("yyyy-MM-dd");}}
        internal string Ruta=Path.Combine(Programa.Datos,"red-hoy.json");
        internal bool Guardar;
        Dictionary<string,long[]> antes=new Dictionary<string,long[]>();
        DateTime lectura,proximo,proximoArchivo,proximoPerfil,proximoWeb;
        internal bool PerfilOcupado;
        bool denegado;
        internal static Dictionary<string,long[]> Contadores(){
            var r=new Dictionary<string,long[]>();
            try{
                foreach(var a in NetworkInterface.GetAllNetworkInterfaces()){
                    if(a.OperationalStatus!=OperationalStatus.Up)continue;
                    var tipo=a.NetworkInterfaceType;
                    if(tipo!=NetworkInterfaceType.Wireless80211&&tipo!=NetworkInterfaceType.Ethernet&&tipo!=NetworkInterfaceType.GigabitEthernet)continue;
                    if(a.Description.IndexOf("Virtual",StringComparison.OrdinalIgnoreCase)>=0||a.Name.StartsWith("vEthernet",StringComparison.OrdinalIgnoreCase))continue;
                    try{var d=a.GetIPStatistics();r[a.Id]=new[]{d.BytesReceived,d.BytesSent};}catch(Exception){}
                }
            }catch(Exception){}
            return r;
        }
        internal void Inicializar(){
            Uso=new Consumo{Dia=Dia};
            try{
                var v=new JavaScriptSerializer().Deserialize<Consumo>(File.ReadAllText(Ruta));
                if(v!=null&&v.Dia==Dia&&v.Entrada>=0&&v.Salida>=0&&v.Entrada<1000000000000000L&&v.Salida<1000000000000000L)Uso=v;
            }catch(Exception){}
            antes.Clear();Rx=Tx=null;lectura=proximo=proximoArchivo=proximoPerfil=proximoWeb=DateTime.MinValue;
        }
        internal void Grabar(){
            if(!Guardar||Uso.Dia!=Dia)return;
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(Ruta));
                string tmp=Ruta+".tmp";File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(Uso));
                if(File.Exists(Ruta))File.Replace(tmp,Ruta,null);else File.Move(tmp,Ruta);
            }catch(Exception){}
        }
        internal void Sumar(Dictionary<string,long[]> datos,DateTime ahora){
            if(Uso.Dia!=Dia)Inicializar();
            double tiempo=(ahora-lectura).TotalSeconds;long rx=0,tx=0;bool hay=false;
            foreach(var par in datos){
                long[] ant;if(!antes.TryGetValue(par.Key,out ant))continue;
                long a=par.Value[0]-ant[0],b=par.Value[1]-ant[1];
                if(a<0||b<0)continue;
                rx+=a;tx+=b;hay=true;
            }
            antes=datos;lectura=ahora;
            Uso.Entrada+=rx;Uso.Salida+=tx;
            Rx=Tx=null;
            if(hay&&tiempo>.05&&tiempo<15){Rx=rx/tiempo;Tx=tx/tiempo;}
        }
        internal bool NecesitaPerfil(){return !PerfilOcupado&&DateTime.UtcNow>=proximo;}
        internal async Task Conciliar(){
            PerfilOcupado=true;var uso=Uso;proximo=DateTime.UtcNow.AddMinutes(1);
            try{
                var total=await Task.Run(()=>LeerHoy());
                if(total!=null&&uso==Uso&&total.Dia==Dia){
                    // El acumulado de Windows ya incluye los deltas locales. Nunca sumarlos dos veces.
                    uso.Entrada=Math.Max(uso.Entrada,total.Entrada);
                    uso.Salida=Math.Max(uso.Salida,total.Salida);
                    uso.PorApp=total.PorApp;uso.Completo=total.Completo;uso.SoloPerfil=total.SoloPerfil;
                }
            }catch(Exception){}finally{PerfilOcupado=false;}
        }
        async Task<Consumo> LeerHoy(){
            var ahora=DateTimeOffset.Now;var desde=new DateTimeOffset(DateTime.Today);
            var filtro=new NetworkUsageStates{Roaming=TriStates.DoNotCare,Shared=TriStates.DoNotCare};
            var r=new Consumo{Dia=Dia,PorApp=new long[4]};int cuantos=0;bool parcial=false;
            var vistos=new HashSet<string>();
            var perfiles=new List<ConnectionProfile>();
            var principal=Redes.GetInternetConnectionProfile();
            if(principal!=null)perfiles.Add(principal);
            try{perfiles.AddRange(Redes.GetConnectionProfiles());}catch(Exception){r.SoloPerfil=true;}
            foreach(var p in perfiles){
                try{
                    var a=p.NetworkAdapter;
                    if(a==null||(a.IanaInterfaceType!=6&&a.IanaInterfaceType!=71))continue;
                    string clave=a.NetworkAdapterId.ToString();
                    try{clave+="/"+p.ProfileName;}catch(Exception){}
                    if(!vistos.Add(clave))continue;
                    var datos=await BateriasBluetooth.Esperar(p.GetNetworkUsageAsync(desde,ahora,DataUsageGranularity.Total,filtro),3);
                    if(datos.Count==0)continue;
                    cuantos++;
                    foreach(var d in datos){r.Entrada+=(long)d.BytesReceived;r.Salida+=(long)d.BytesSent;}
                    if(!denegado)try{
                        var apps=await BateriasBluetooth.Esperar(p.GetAttributedNetworkUsageAsync(desde,ahora,filtro),3);
                        foreach(var app in apps){
                            int c=Consumo.Grupo(app.AttributionId);
                            if(c>=0)r.PorApp[c]+=(long)app.BytesReceived+(long)app.BytesSent;
                        }
                    }catch(UnauthorizedAccessException){denegado=true;}catch(Exception){}
                    if((DateTimeOffset.Now-ahora).TotalSeconds>12){parcial=true;break;}
                }catch(Exception){parcial=true;}
            }
            if(cuantos==0)return null;
            r.Completo=!parcial;return r;
        }
        internal async Task Actualizar(){
            var ahora=DateTime.UtcNow;bool buscar=ahora>=proximoPerfil;
            if(buscar)proximoPerfil=ahora.AddSeconds(6);
            var d=await Task.Run(()=>new{Datos=Contadores(),Perfil=buscar?Conexion.Actual():null});
            if(d.Perfil!=null)Red=d.Perfil;
            Sumar(d.Datos,DateTime.UtcNow);
            if(ahora>=proximoWeb){proximoWeb=ahora.AddSeconds(5);Uso.Web=Puente.Leer(Dia);}
            if(ahora>=proximoArchivo){proximoArchivo=ahora.AddSeconds(25);Grabar();}
        }
    }
}
