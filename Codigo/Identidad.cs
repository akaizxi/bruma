using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Bruma
{
    internal static partial class Aplicaciones
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Propiedad { public Guid Fmt; public uint Id; }
        [StructLayout(LayoutKind.Explicit,Size=24)]
        struct Valor { [FieldOffset(0)] public ushort Tipo; [FieldOffset(8)] public IntPtr Texto; }
        [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Propiedades {
            [PreserveSig] int GetCount(out uint n);
            [PreserveSig] int GetAt(uint n,out Propiedad p);
            [PreserveSig] int GetValue(ref Propiedad p,out Valor v);
        }
        [DllImport("shell32.dll",ExactSpelling=true)] static extern int SHGetPropertyStoreForWindow(IntPtr h,ref Guid iid,out Propiedades datos);
        [DllImport("shell32.dll",ExactSpelling=true,CharSet=CharSet.Unicode)] static extern int SHGetPropertyStoreFromParsingName(string path,IntPtr ctx,uint flags,ref Guid iid,out Propiedades datos);
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref Valor v);

        static void Liberar(object obj) { if(obj!=null && Marshal.IsComObject(obj)) Marshal.ReleaseComObject(obj); }
        static string LeerPropiedad(Propiedades p,string guid,uint id)
        {
            var key=new Propiedad{ Fmt=new Guid(guid),Id=id };
            Valor v;
            if(p.GetValue(ref key,out v)!=0)return "";
            try {return v.Tipo==31 && v.Texto!=IntPtr.Zero ? Marshal.PtrToStringUni(v.Texto) : "";}
            finally {PropVariantClear(ref v);}
        }
        static string Modelo(IntPtr h,string ruta,ref string destino)
        {
            Propiedades p=null;
            try {
                var iid=typeof(Propiedades).GUID;
                int hr=h!=IntPtr.Zero?SHGetPropertyStoreForWindow(h,ref iid,out p):
                    SHGetPropertyStoreFromParsingName(ruta,IntPtr.Zero,64,ref iid,out p);
                if(hr!=0 || p==null)return "";
                if(h==IntPtr.Zero && Clave(destino)==Clave(ruta)){
                    var real=LeerPropiedad(p,"B9B4B3FC-2B51-4A42-B5D8-324146AFCF25",2);
                    if(!string.IsNullOrWhiteSpace(real))destino=real;
                }
                return Clave(LeerPropiedad(p,"9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3",5));
            } catch(Exception) {return "";}
            finally { Liberar(p); }
        }
        // Una identidad de aplicación es independiente del proceso y del perfil de navegador.
        internal static string Identificar(string destino,string modelo,string nombre,string argumentos,bool carpeta)
        {
            string clave=Clave(Environment.ExpandEnvironmentVariables((destino??"").Trim().Trim('"')));
            if(carpeta)return "DIR:"+clave;
            string mod=Clave(modelo);
            if(Uwp(clave))mod=clave.Substring(Apps.Length);
            int j=clave.LastIndexOf('\\');
            string exe=clave.Substring(j+1);
            string alias=Clave(nombre);
            bool lnk=exe.EndsWith(".LNK",StringComparison.Ordinal);
            if(exe=="EXPLORER.EXE" || mod=="MICROSOFT.WINDOWS.EXPLORER" ||
                lnk && (alias=="FILE EXPLORER"||alias=="EXPLORADOR DE ARCHIVOS"))return "APP:EXPLORER";
            if(exe=="CHROME.EXE" || mod=="CHROME" || mod.StartsWith("CHROME.") ||
                lnk && (alias=="GOOGLE CHROME" || alias=="CHROME"))return "APP:CHROME";
            if(exe=="MSEDGE.EXE" || mod=="MSEDGE" || mod.StartsWith("MSEDGE.") ||
                lnk && alias=="MICROSOFT EDGE")return "APP:EDGE";
            if(exe=="FIREFOX.EXE")return "APP:FIREFOX";
            if(exe=="SPOTIFY.EXE" || mod.StartsWith("SPOTIFYAB.SPOTIFYMUSIC_") || lnk && alias=="SPOTIFY")return "APP:SPOTIFY";
            if(exe=="UPDATE.EXE" && !string.IsNullOrWhiteSpace(argumentos)){
                var m=Regex.Match(argumentos,@"--processStart(?:\s+|=)[""']?([^""'\\/]+?\.exe)\b",RegexOptions.IgnoreCase);
                if(m.Success)return "SQUIRREL:"+Clave(m.Groups[1].Value);
            }
            if(exe=="DISCORD.EXE" || exe=="DISCORDPTB.EXE" || exe=="DISCORDCANARY.EXE" ||
                Regex.IsMatch(clave,@"\\APP-[\d\.]+\\[^\\]+\.EXE$"))
                return "SQUIRREL:"+exe;
            if(Uwp(clave) || (lnk && mod.Length>0))return "MODELO:"+mod;
            if(exe=="APPLICATIONFRAMEHOST.EXE" && mod.Length>0)return "MODELO:"+mod;
            return clave;
        }
        static bool MismoModelo(string a,string b)
        {
            return !string.IsNullOrEmpty(a) && a==b && a!="MICROSOFT.WINDOWS.EXPLORER";
        }
        internal static bool Equivalentes(Acceso a,Acceso b)
        {
            return a.Id==b.Id || (!a.EsCarpeta && !b.EsCarpeta && MismoModelo(a.Modelo,b.Modelo));
        }
        internal static bool Vigente(Tarea t)
        {
            if(t==null || t.H==IntPtr.Zero || !Win.IsWindow(t.H))return false;
            int pid;Win.GetWindowThreadProcessId(t.H,out pid);
            return t.Pid>0 && t.Pid==pid;
        }
        internal static bool CerrarSolo(Tarea t)
        {
            // WM_CLOSE deja los avisos de documentos sin guardar en manos de cada aplicación.
            return Vigente(t) && Win.PostMessage(t.H,0x0010,IntPtr.Zero,IntPtr.Zero);
        }
        static object Obtener(object o,string nombre,params object[] args)
        {
            return o.GetType().InvokeMember(nombre,BindingFlags.GetProperty|BindingFlags.InvokeMethod,null,o,args);
        }
        // Se consulta Explorer solamente si el usuario ancló alguna carpeta concreta.
        static void VincularCarpetas(List<Tarea> lista)
        {
            var exploradores=lista.Where(t=>t.Id=="APP:EXPLORER").ToList();
            if(exploradores.Count==0)return;
            object shell=null,ventanas=null;
            try {
                shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                ventanas=Obtener(shell,"Windows");
                int n=Convert.ToInt32(Obtener(ventanas,"Count"));
                for(int i=0;i<n;i++){
                    object v=null;
                    try {
                        v=Obtener(ventanas,"Item",i);
                        var h=new IntPtr(Convert.ToInt64(Obtener(v,"HWND")));
                        var t=exploradores.FirstOrDefault(x=>x.H==h);
                        if(t==null)continue;
                        Uri u;
                        if(Uri.TryCreate(Convert.ToString(Obtener(v,"LocationURL")),UriKind.Absolute,out u) && u.IsFile)
                            t.Carpeta=Clave(u.LocalPath);
                    } catch(Exception){}finally{Liberar(v);}
                }
            }catch(Exception){}finally{Liberar(ventanas);Liberar(shell);}
        }
        internal static List<Acceso> Agrupar(List<Acceso> fijas,List<Acceso> previas,List<Tarea> abiertas)
        {
            var lista=new List<Acceso>();
            foreach(var a in fijas)if(!lista.Any(p=>Equivalentes(a,p)))lista.Add(a);
            var anteriores=previas.Where(a=>!a.Fijo).ToList();
            var grupos=new Dictionary<Acceso,List<Tarea>>();
            var vistas=new HashSet<IntPtr>();
            foreach(var t in abiertas){
                if(t.H!=IntPtr.Zero && !vistas.Add(t.H))continue;
                Acceso a=null;
                if(t.Id=="APP:EXPLORER" && !string.IsNullOrEmpty(t.Carpeta))
                    a=lista.FirstOrDefault(p=>p.EsCarpeta && Clave(p.Destino)==Clave(t.Carpeta));
                if(a==null)a=lista.FirstOrDefault(p=>p.Id==t.Id);
                if(a==null)a=lista.FirstOrDefault(p=>!p.EsCarpeta && MismoModelo(p.Modelo,t.Modelo));
                if(a==null)a=anteriores.FirstOrDefault(p=>p.Id==t.Id || MismoModelo(p.Modelo,t.Modelo));
                if(a==null){
                    a=!string.IsNullOrEmpty(t.Ruta)?Crear(t.Ruta,false):
                        new Acceso{Ruta="",Nombre=t.Titulo};
                    a.Id=t.Id; a.Modelo=t.Modelo; anteriores.Add(a);
                }
                List<Tarea> grupo;
                if(!grupos.TryGetValue(a,out grupo)) grupos[a]=grupo=new List<Tarea>();
                grupo.Add(t);
            }
            lista.AddRange(anteriores.Where(a=>grupos.ContainsKey(a)));
            foreach(var a in lista){
                List<Tarea> grupo;
                if(!grupos.TryGetValue(a,out grupo)){a.Ventanas.Clear();continue;}
                // La enumeración de Windows cambia con el foco. Conservamos el orden de las tarjetas.
                var prev=a.Ventanas.Select(v=>v.H).ToList();
                var orden=grupo.OrderBy(v=>{int idx=prev.IndexOf(v.H);return idx<0?int.MaxValue:idx;}).ToArray();
                a.Ventanas.Clear();a.Ventanas.AddRange(orden);
            }
            return lista;
        }
    }
}
