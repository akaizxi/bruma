// SPDX-License-Identifier: GPL-3.0-only
// Modified for Bruma on 2026-12-30. WPF timer and status display adaptation. See lib/NOTICE.txt.
using System;
using System.Linq;
using System.Globalization;
using System.Management;
using System.Text.RegularExpressions;
using Windows.Networking.Connectivity;

namespace Bruma
{
    internal sealed class Cuenta {
        internal const int Maximo=180*60;
        internal static readonly int[] Preset={5,15,25,50};
        internal static int Leer(string valor){
            string v=(valor??"").Trim();
            if(!Regex.IsMatch(v,@"^(?:[0-9]{1,5}|[0-9]{1,3}:[0-9]{1,2})$"))return 0;
            int x=v.IndexOf(':');
            int m=x==-1?int.Parse(v)/100:int.Parse(v.Substring(0,x));
            int s=x==-1?int.Parse(v)%100:int.Parse(v.Substring(x+1));
            int total=m*60+s;
            return s<60 && total>0 && total<=Maximo?total:0;
        }
        internal static string Formato(int n){
            n=Math.Max(0,n);
            return (n/60).ToString("00")+":"+(n%60).ToString("00");
        }
        internal string Entrada;
        internal int Total,Base;
        internal DateTime? Fin;
        internal bool Terminada,Lista;
        internal bool EnMarcha{get{return Fin.HasValue;}}
        internal int Restante{get{return Fin.HasValue?Math.Max(0,(int)Math.Ceiling((Fin.Value-DateTime.UtcNow).TotalSeconds)):Base;}}
        internal Cuenta(int segundos){Configurar(segundos);}
        internal Cuenta Copia(){var c=(Cuenta)MemberwiseClone();c.Entrada=null;return c;}
        internal void Configurar(int segundos){
            Total=segundos<1||segundos>Maximo?1500:segundos;Reiniciar();
        }
        internal void Reiniciar(){Entrada=null;Fin=null;Base=Total;Terminada=Lista=false;}
        internal void Alternar(){
            if(EnMarcha){Base=Restante;Fin=null;return;}
            if(Base==0)Base=Total;
            Terminada=false;Lista=true;Fin=DateTime.UtcNow.AddSeconds(Base);
        }
        internal bool Tick(){
            if(!EnMarcha || Restante!=0)return false;
            Terminada=true;Base=0;Fin=null;return true;
        }
        internal bool Aceptar(){
            int v=Leer(Entrada);
            if(v==0)return false;
            Configurar(v);Lista=true;return true;
        }
    }
    internal sealed class Conexion {
        internal bool Wifi,Conectado,Internet;
        internal int Barras=-1;
        internal string Nombre="Sin conexión";
        // Solo perfiles activos. No se escanean redes cercanas ni se almacena el SSID.
        internal static Conexion Actual(){
            var dato=new Conexion();
            try{
                var perfiles=new System.Collections.Generic.List<ConnectionProfile>();
                var principal=NetworkInformation.GetInternetConnectionProfile();
                if(principal!=null)perfiles.Add(principal);
                if(principal==null||(!principal.IsWlanConnectionProfile&&principal.NetworkAdapter==null))
                    try{perfiles.AddRange(NetworkInformation.GetConnectionProfiles());}catch(Exception){}
                foreach(var p in perfiles){
                    var nivel=p.GetNetworkConnectivityLevel();
                    if(nivel==NetworkConnectivityLevel.None)continue;
                    if(p.IsWlanConnectionProfile){
                        dato.Wifi=dato.Conectado=true;dato.Internet=nivel==NetworkConnectivityLevel.InternetAccess;
                        try{var n=p.GetSignalBars();if(n.HasValue)dato.Barras=n.Value;}catch(Exception){}
                        string nombre=null;
                        try{nombre=p.WlanConnectionProfileDetails.GetConnectedSsid();}catch(Exception){}
                        dato.Nombre=string.IsNullOrWhiteSpace(nombre)?"Wi-Fi sin nombre":nombre.Replace('\n',' ').Replace('\r',' ');
                        return dato;
                    }
                    if(p.NetworkAdapter!=null && p.NetworkAdapter.IanaInterfaceType==6){dato.Internet=nivel==NetworkConnectivityLevel.InternetAccess;dato.Nombre="Ethernet";dato.Conectado=true;return dato;}
                }
                if(!dato.Conectado && NetworkInformation.GetInternetConnectionProfile()!=null){
                    dato.Internet=NetworkInformation.GetInternetConnectionProfile().GetNetworkConnectivityLevel()==NetworkConnectivityLevel.InternetAccess;dato.Conectado=true;dato.Nombre="Red conectada";
                }
            }catch(Exception){dato.Nombre="Red no disponible";}
            return dato;
        }
    }
    internal static class Pantalla {
        internal static int Nivel(int porcentaje=-1){
            try{
                if(porcentaje>=0){
                    using(var consulta=new ManagementObjectSearcher(@"root\WMI","SELECT * FROM WmiMonitorBrightnessMethods WHERE Active=TRUE"))
                    using(var objetos=consulta.Get())foreach(ManagementObject o in objetos)using(o){
                        o.InvokeMethod("WmiSetBrightness",new object[]{(uint)1,(byte)Math.Min(100,porcentaje)});break;
                    }
                }
                using(var consulta=new ManagementObjectSearcher(@"root\WMI","SELECT * FROM WmiMonitorBrightness WHERE Active=TRUE"))
                using(var objetos=consulta.Get())foreach(ManagementObject o in objetos)using(o){return Convert.ToInt32(o["CurrentBrightness"]);}
            }catch(Exception){}
            return -1;
        }
    }
}
