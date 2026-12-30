// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Diagnostics;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Bruma {
    internal sealed class OpcionesFoco {
        public int Minutos{get;set;}
        public int Grupos{get;set;}
        public bool Estricto{get;set;}
        public List<string> Juegos{get;set;}
        public List<string> Omitir{get;set;}
        internal static readonly string[] GruposWeb={"Juegos","Redes sociales","YouTube","Streaming","Discord"};
        internal static readonly string[][] Lista={
            new[]{"RocketLeague","GTA5","GTA5_Enhanced","PlayGTAV","cs2","VALORANT-Win64-Shipping","League of Legends","Minecraft.Windows","RobloxPlayerBeta","FortniteClient-Win64-Shipping","Brawlhalla","FallGuys_client_game","Terraria","Among Us","Stardew Valley","GenshinImpact","Overwatch","r5apex","dota2","FC25","FC26","eFootball","RustClient"},
            new[]{"TikTok","Instagram","Facebook","Twitter","Snapchat","Telegram","WhatsApp"},
            new string[0],new[]{"Netflix","DisneyPlus"},new[]{"Discord","DiscordPTB","DiscordCanary"}
        };
        static readonly string[] reservados={"chrome","msedge","firefox","brave","opera","vivaldi","msedgewebview2","explorer","bruma","cmd","powershell","pwsh","conhost","taskmgr","notepad","winword","excel","powerpnt","code","devenv","applicationframehost","java","javaw","python","node","svchost","windowsTerminal","rundll32","dllhost","steam","epicgameslauncher"};
        internal static readonly string Ruta=Path.Combine(Programa.Datos,"focus-3.3.json");
        public OpcionesFoco(){Minutos=25;Grupos=23;Estricto=true;Juegos=new List<string>();Omitir=new List<string>();}
        internal bool Grupo(int n){return n>=0&&n<5&&(Grupos&(1<<n))!=0;}
        internal static bool Seguro(string ruta){
            try{
                return !string.IsNullOrWhiteSpace(ruta)&&ruta.Length<520&&ruta.Length>5&&ruta[1]==':'&&ruta[2]=='\\'&&
                    ruta.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&
                    !reservados.Contains(Path.GetFileNameWithoutExtension(ruta),StringComparer.OrdinalIgnoreCase)&&
                    !new[]{"wallpaper","lively","rainmeter","deskscapes","securityhealth","antimalware","defender","msmpeng","bruma.exe"}.Any(n=>ruta.IndexOf(n,StringComparison.OrdinalIgnoreCase)>=0)&&
                    !Path.GetFullPath(ruta).StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows)+"\\",StringComparison.OrdinalIgnoreCase);
            }catch{return false;}
        }
        internal int Buscar(string nombre,Func<string> obtener){
            if(string.IsNullOrWhiteSpace(nombre)||reservados.Contains(nombre,StringComparer.OrdinalIgnoreCase)||Omitir.Contains(nombre,StringComparer.OrdinalIgnoreCase))return -1;
            for(int i=0;i<Lista.Length;i++)
                if(Grupo(i)&&Lista[i].Contains(nombre,StringComparer.OrdinalIgnoreCase))return i;
            if(Grupo(0)&&Juegos.Any(f=>string.Equals(Path.GetFileNameWithoutExtension(f),nombre,StringComparison.OrdinalIgnoreCase))){
                string ruta=obtener();
                if(Seguro(ruta)&&Juegos.Contains(ruta,StringComparer.OrdinalIgnoreCase))return 0;
            }
            return -1;
        }
        internal static OpcionesFoco Leer(){
            try{
                var o=new JavaScriptSerializer().Deserialize<OpcionesFoco>(File.ReadAllText(Ruta));
                if(o!=null&&new[]{0,15,25,45,50,60,90}.Contains(o.Minutos)&&o.Juegos!=null&&o.Omitir!=null){
                    o.Juegos=o.Juegos.Where(Seguro).Distinct(StringComparer.OrdinalIgnoreCase).Take(80).ToList();
                    o.Grupos&=31;return o;
                }
            }catch{}
            return new OpcionesFoco();
        }
        internal bool Guardar(){
            try{
                Directory.CreateDirectory(Programa.Datos);
                File.WriteAllText(Ruta+".tmp",new JavaScriptSerializer().Serialize(this));
                if(File.Exists(Ruta))File.Replace(Ruta+".tmp",Ruta,null);else File.Move(Ruta+".tmp",Ruta);
                return true;
            }catch{return false;}
        }
    }

    internal sealed class Objetivo {
        internal IntPtr H;
        internal int Pid;
        internal long Started;
        internal string Nombre;
        internal Caja Pos;
        internal int App=-1;
        internal bool Web{get{return Nombre=="chrome"||Nombre=="msedge";}}
        internal bool Igual(Objetivo otro){
            return otro!=null&&otro.Pid==Pid&&otro.Started==Started&&otro.H==H&&otro.Nombre==Nombre;
        }
        internal static Objetivo Ver(OpcionesFoco config){
            try{
                IntPtr h=Win.GetForegroundWindow();int pid;Caja lugar;
                if(h==IntPtr.Zero||!Win.IsWindowVisible(h)||Win.IsIconic(h)||Win.GetWindow(h,4)!=IntPtr.Zero||
                   !Win.GetWindowRect(h,out lugar)||lugar.Ancho<165||lugar.Alto<100||Win.Clase(h)=="#32770")return null;
                Win.GetWindowThreadProcessId(h,out pid);
                using(var p=Process.GetProcessById(pid)){
                    string nombre=p.ProcessName.ToLowerInvariant();
                    int tipo=config.Buscar(nombre,()=>p.MainModule.FileName);
                    if(tipo>=0&&(!OpcionesFoco.Seguro(p.MainModule.FileName)||p.MainWindowHandle!=h))return null;
                    if(tipo<0&&nombre!="chrome"&&nombre!="msedge")return null;
                    return new Objetivo{H=h,Pid=pid,Started=p.StartTime.ToUniversalTime().Ticks,Nombre=nombre,App=tipo,Pos=lugar};
                }
            }catch{return null;}
        }
        internal bool PedirCierre(){
            int pid;Win.GetWindowThreadProcessId(H,out pid);
            return !Web&&App>=0&&pid==Pid&&H==Win.GetForegroundWindow()&&Win.PostMessage(H,0x10,IntPtr.Zero,IntPtr.Zero);
        }
    }

    // Máquina de sesión. Sólo recibe el proceso en primer plano y el grupo web.
    // Nunca interpreta títulos de ventanas ni envía pulsaciones de teclado.
    internal sealed class SesionFoco {
        internal readonly OpcionesFoco Config;
        internal const double Contacto=1.54,Final=2.92;
        internal bool Activa,Termino,Prueba;
        internal double Inicio,Desde;
        internal int Avisos;
        internal Objetivo Actual;
        internal string Nota="";
        Objetivo atendido;
        bool tocado;
        internal bool EnRegreso{get{return Actual!=null&&tocado;}}
        Action<int> responder;
        internal Func<Objetivo,bool> Cerrar=o=>o.PedirCierre();
        internal SesionFoco(OpcionesFoco config,bool prueba){Config=config;Prueba=prueba;}
        internal double Restante(double t){return Config.Minutos==0?t-Inicio:Math.Max(0,Config.Minutos*60-(t-Inicio));}
        internal string Reloj(double t){
            double s=Math.Max(0,Restante(t));
            int n=(int)(Config.Minutos==0?Math.Floor(s):Math.Ceiling(s));
            return (n/60).ToString("00")+":"+(n%60).ToString("00");
        }
        internal void Iniciar(double t){
            Parar();Inicio=t;Activa=true;Termino=false;Avisos=0;Nota="";
        }
        void Resolver(int valor){
            var devolver=responder;responder=null;if(devolver!=null)devolver(valor);
        }
        internal void Parar(){
            Activa=false;Actual=atendido=null;Resolver(0);
        }
        void Comenzar(Objetivo o,double t){
            Actual=o;Desde=t;tocado=false;Avisos++;
        }
        internal void Web(int grupo,Objetivo navegador,double t,Action<int> respuesta){
            if(!Activa||Prueba||Actual!=null||navegador==null||!navegador.Web||
               grupo<1||grupo>4||!Config.Grupo(grupo)){respuesta(0);return;}
            responder=respuesta;Comenzar(navegador,t);
        }
        internal void Paso(double t,Objetivo o){
            if(!Activa)return;
            if(Config.Minutos!=0&&Restante(t)<=0){Termino=true;Parar();return;}
            if(atendido!=null&&!atendido.Igual(o))atendido=null;
            if(Actual==null){
                if(o!=null&&o.App>=0&&Config.Grupo(o.App)&&!o.Web&&atendido==null)Comenzar(o,t);
                return;
            }
            if(!tocado&&!Actual.Igual(o)){Actual=null;Resolver(0);return;}
            if(!tocado&&t-Desde>=Contacto){
                tocado=true;
                bool estricto=Config.Estricto&&!Prueba;
                if(t-Desde>Contacto+.7){Actual=null;Resolver(0);return;}
                if(Actual.Web)Resolver(estricto?2:1);
                else{
                    atendido=Actual;
                    if(estricto&&o.App==Actual.App&&Config.Grupo(o.App)&&!Cerrar(o))Nota="Windows no aceptó el cierre. Cerrá la ventana manualmente.";
                }
            }
            if(t-Desde>=Final){Actual=null;Resolver(0);}
        }
    }
}
