// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
namespace Bruma{
    // Puente local optativo. Solo acepta cuatro sumas de bytes y el día local.
    internal static class Puente{
        internal const string Host="com.bruma.consumo";
        static readonly string Carpeta=Path.Combine(Programa.Directorio,"browser");
        static readonly string Ruta=Path.Combine(Programa.Datos,"web-hoy.txt");
        static string Hoy{get{return DateTime.Today.ToString("yyyy-MM-dd");}}
        static string Clave(bool edge,bool foco=false){return @"Software\"+(edge?@"Microsoft\Edge":@"Google\Chrome")+@"\NativeMessagingHosts\"+(foco?"com.bruma.focus":Host);}
        static string Archivo(bool edge,bool foco=false){return Path.Combine(Carpeta,(foco?"focus-":"")+(edge?"edge.json":"chrome.json"));}
        internal static long[] Leer(string dia){
            try{
                var datos=File.ReadAllLines(Ruta);
                if(datos.Length==5&&datos[0]==dia){
                    var sumas=datos.Skip(1).Select(long.Parse).ToArray();
                    if(sumas.All(x=>x>=0&&x<1000000000000000L))return sumas;
                }
            }catch(Exception){}
            return new long[4];
        }
        public sealed class Metrica{public string dia{get;set;}public long[] bytes{get;set;}}
        internal static bool Correcta(Metrica m,string dia){
            return m!=null&&m.dia==dia&&m.bytes!=null&&m.bytes.Length==4&&m.bytes.All(n=>n>=0&&n<10000000000000L);
        }
        static bool Registrar(Metrica m){
            if(!Correcta(m,Hoy))return false;
            using(var bloqueo=new Mutex(false,@"Local\Bruma.Red.Web.1")){
                try{if(!bloqueo.WaitOne(3000))return false;}catch(AbandonedMutexException){}
                try{
                    Directory.CreateDirectory(Programa.Datos);
                    var acumulado=Leer(m.dia);string tmp=Ruta+".tmp";
                    File.WriteAllLines(tmp,new[]{m.dia}.Concat(acumulado.Select((x,i)=>(x+m.bytes[i]).ToString())));
                    if(File.Exists(Ruta))File.Replace(tmp,Ruta,null);else File.Move(tmp,Ruta);
                    return true;
                }finally{bloqueo.ReleaseMutex();}
            }
        }
        static void Recibir(string origen){
            if(!Regex.IsMatch(origen,@"^chrome-extension://[a-p]{32}/$"))return;
            bool permitido=false;
            foreach(bool edge in new[]{false,true}){
                string archivo=Archivo(edge);
                using(var k=Registry.CurrentUser.OpenSubKey(Clave(edge))){
                    if(k!=null&&string.Equals(k.GetValue("") as string,archivo,StringComparison.OrdinalIgnoreCase)&&File.Exists(archivo)&&File.ReadAllText(archivo).Contains("\""+origen+"\""))permitido=true;
                }
            }
            if(!permitido){
                foreach(bool edge in new[]{false,true})using(var k=Registry.CurrentUser.OpenSubKey(Clave(edge,true))){
                    string ruta=Archivo(edge,true);
                    if(k!=null&&string.Equals(k.GetValue("") as string,ruta,StringComparison.OrdinalIgnoreCase)&&
                       File.Exists(ruta)&&File.ReadAllText(ruta).Contains("\""+origen+"\"")){
                        CanalFoco.Recibir();return;
                    }
                }
                return;
            }
            var js=new JavaScriptSerializer{MaxJsonLength=384,RecursionLimit=4};
            using(var lector=new BinaryReader(Console.OpenStandardInput()))
            using(var escritor=new BinaryWriter(Console.OpenStandardOutput())){
                while(true){
                    int n=lector.ReadInt32();if(n<1||n>384)return;
                    var b=lector.ReadBytes(n);if(b.Length!=n)return;
                    bool bien=Registrar(js.Deserialize<Metrica>(Encoding.UTF8.GetString(b)));
                    var respuesta=Encoding.UTF8.GetBytes(bien?"{\"ok\":true}":"{\"ok\":false}");
                    escritor.Write(respuesta.Length);escritor.Write(respuesta);escritor.Flush();
                }
            }
        }
        static void Asociar(bool edge,string id,bool quitar,bool foco){
            if(!quitar&&!Regex.IsMatch(id,"^[a-p]{32}$"))throw new Exception("Pegá el ID de 32 letras de la extensión Bruma.");
            string ruta=Archivo(edge,foco);
            using(var activo=Registry.CurrentUser.OpenSubKey(Clave(edge,foco))){
                if(activo!=null&&!string.Equals(activo.GetValue("") as string,ruta,StringComparison.OrdinalIgnoreCase))
                    throw new Exception("Ya hay otra copia vinculada. Desvinculala desde esa carpeta primero.");
            }
            if(quitar){
                Registry.CurrentUser.DeleteSubKey(Clave(edge,foco),false);
                if(File.Exists(ruta))File.Delete(ruta);
                return;
            }
            var json=new JavaScriptSerializer().Serialize(new{name=foco?"com.bruma.focus":Host,description=foco?"Bruma Focus":"Bruma · Daily network usage",path=Programa.Exe,type="stdio",allowed_origins=new[]{"chrome-extension://"+id+"/"}});
            File.WriteAllText(ruta,json,new UTF8Encoding(false));
            using(var clave=Registry.CurrentUser.CreateSubKey(Clave(edge,foco)))clave.SetValue("",ruta);
        }
        internal static bool Procesar(string[] args){
            if(args.Length==0)return false;
            if(args[0].StartsWith("chrome-extension://",StringComparison.Ordinal)){try{Recibir(args[0]);}catch(Exception){}return true;}
            bool foco=args[0]=="--link-focus"||args[0]=="--vincular-focus";
            if(!foco&&args[0]!="--link-browser" && args[0]!="--vincular")return false;
            var app=Application.Current==null?new Application():null;
            var formulario=new StackPanel{Margin=new Thickness(25)};
            var w=new Window{Title="Bruma · Conectar navegador",SizeToContent=SizeToContent.Height,Width=460,WindowStartupLocation=WindowStartupLocation.CenterScreen,
                ResizeMode=ResizeMode.NoResize,Background=D.Base,Content=formulario};
            formulario.Children.Add(D.Texto(foco?"Bruma Focus":"Desglose del navegador",21,D.Blanco,true));
            var info=D.Texto(foco?"Cargá browser/focus en Chrome o Edge y pegá el ID de Bruma Focus.":"Cargá la carpeta browser/extension como extensión sin empaquetar. Pegá el ID para autorizar el envío de cuatro totales a Bruma en esta PC. Esto registra un conector en tu usuario de Windows.",13,D.Sec);
            info.TextWrapping=TextWrapping.Wrap;info.Margin=new Thickness(0,10,0,12);formulario.Children.Add(info);
            var combo=new ComboBox{ItemsSource=new[]{"Google Chrome","Microsoft Edge"},SelectedIndex=0,Height=30};formulario.Children.Add(combo);
            var campo=new TextBox();var caja=D.CampoTexto(campo,"ID de la extensión Bruma");caja.Margin=new Thickness(0,10,0,14);formulario.Children.Add(caja);
            Action<bool> guardar=quitar=>{
                try{Asociar(combo.SelectedIndex==1,campo.Text.Trim(),quitar,foco);MessageBox.Show(w,quitar?"Conector desvinculado. Quitá también la extensión del navegador.":"Vinculado. Recargá la extensión desde el navegador.","Bruma");}
                catch(Exception ex){MessageBox.Show(w,ex.Message,"Bruma");}
            };
            var botones=D.Fila();botones.Children.Add(D.Boton("Vincular",()=>guardar(false),"ok",1,149));
            botones.Children.Add(D.Boton("Desvincular",()=>guardar(true),"",3,140));formulario.Children.Add(botones);
            if(app==null)w.ShowDialog();else app.Run(w);return true;
        }
    }
}
