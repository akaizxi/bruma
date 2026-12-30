using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace Bruma
{
    internal class Acceso
    {
        internal string Id,Ruta,Nombre,Destino,Modelo;
        internal bool EsCarpeta;
        internal ImageSource Icono;
        internal readonly List<Tarea> Ventanas=new List<Tarea>();
        internal bool Fijo;
    }
    internal sealed class Tarea
    {
        internal IntPtr H;
        internal string Titulo,Id,Ruta,Modelo,Carpeta;
        internal int Pid;
    }
    internal static partial class Aplicaciones
    {
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint acceso,bool hereda,int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h,int f,StringBuilder b,ref int n);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr h,ref uint n,StringBuilder id);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
        [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string ruta,IntPtr contexto,ref Guid iid,[MarshalAs(UnmanagedType.Interface)] out ImagenShell item);
        [ComImport,Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ImagenShell
        {
            [PreserveSig] int GetImage(Tamano px,uint flags,out IntPtr hBmp);
        }
        [StructLayout(LayoutKind.Sequential)] struct Tamano {internal int X,Y;}
        internal static readonly string Explorer=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
        internal const string Apps=@"shell:AppsFolder\";
        static readonly int propio=Process.GetCurrentProcess().Id;
        internal static bool Uwp(string ruta)
        {
            return !string.IsNullOrEmpty(ruta) && ruta.StartsWith(Apps,StringComparison.OrdinalIgnoreCase) &&
                ruta.Length>Apps.Length && ruta.Length<512 &&
                ruta.Substring(Apps.Length).IndexOfAny(new[]{'\\','/','"',':','\r','\n'})<0;
        }
        internal static bool Valida(string ruta)
        {
            if(string.IsNullOrWhiteSpace(ruta))return false;
            if(Uwp(ruta) || Directory.Exists(ruta))return true;
            string ext=Path.GetExtension(ruta).ToLowerInvariant();
            return (ext==".lnk" || ext==".exe" || ext==".url" || ext==".appref-ms") && File.Exists(ruta);
        }
        internal static string Clave(string ruta){ return (ruta??"").Trim().TrimEnd('\\').ToUpperInvariant(); }
        static string Resolver(string ruta) {string args;return Resolver(ruta,out args);}
        static string Resolver(string ruta,out string args)
        {
            args="";
            if(!ruta.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)) return ruta;
            object shell=null,acceso=null;
            try {
                var tipo=Type.GetTypeFromProgID("WScript.Shell");
                shell=Activator.CreateInstance(tipo);
                acceso=tipo.InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{ruta});
                string destino=(string)acceso.GetType().InvokeMember("TargetPath",BindingFlags.GetProperty,null,acceso,null);
                try { args=Convert.ToString(Obtener(acceso,"Arguments")); }catch(Exception){}
                if(!string.IsNullOrWhiteSpace(destino))return Environment.ExpandEnvironmentVariables(destino);
            } catch(Exception) {}
            finally{
                if(acceso!=null) Marshal.ReleaseComObject(acceso);
                if(shell!=null) Marshal.ReleaseComObject(shell);
            }
            return ruta;
        }
        internal static ImageSource Imagen(string ruta)
        {
            if(string.IsNullOrEmpty(ruta))return null;
            ImagenShell item=null;
            IntPtr bmp=IntPtr.Zero;
            try {
                Guid iid=typeof(ImagenShell).GUID;
                if(SHCreateItemFromParsingName(ruta,IntPtr.Zero,ref iid,out item)!=0) return null;
                if(item.GetImage(new Tamano{X=48,Y=48},0x05,out bmp)!=0 || bmp==IntPtr.Zero) return null;
                var fuente=Imaging.CreateBitmapSourceFromHBitmap(bmp,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
                fuente.Freeze(); return fuente;
            } catch(Exception){ return null; }
            finally { if(bmp!=IntPtr.Zero) DeleteObject(bmp);if(item!=null)Marshal.ReleaseComObject(item); }
        }
        internal static Acceso Crear(string ruta,bool fijo)
        {
            string args;
            var dest=Resolver(ruta,out args);
            string modelo=Uwp(ruta)?Clave(ruta.Substring(Apps.Length)):"";
            if(ruta.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)) modelo=Modelo(IntPtr.Zero,ruta,ref dest);
            bool carpeta=!Uwp(dest) && Directory.Exists(dest);
            string nombre=Uwp(ruta)?ruta.Substring(Apps.Length).Split('!')[0].Split('_')[0].Split('.').Last():Path.GetFileNameWithoutExtension(ruta);
            if(Clave(dest)==Clave(Explorer)) nombre="Explorador de archivos";
            else if(nombre=="msedge") nombre="Microsoft Edge";
            else if(nombre=="chrome") nombre="Google Chrome";
            if(string.IsNullOrEmpty(nombre))nombre=ruta;
            string id=Identificar(dest,modelo,nombre,args,carpeta);
            return new Acceso { Id=id,Modelo=modelo,EsCarpeta=carpeta,Nombre=nombre,Ruta=ruta,Destino=dest,Fijo=fijo,Icono=Imagen(ruta)??Imagen(dest) };
        }
        static string Proceso(int pid)
        {
            IntPtr p=OpenProcess(0x1000,false,pid);
            if(p==IntPtr.Zero)return "";
            try {
                uint n=512;var s=new StringBuilder((int)n);
                if(GetApplicationUserModelId(p,ref n,s)==0 && s.Length>0 && s.ToString().Contains("!"))
                    return Apps+s;
                s=new StringBuilder(2048);int tam=s.Capacity;
                return QueryFullProcessImageName(p,0,s,ref tam)?s.ToString():"";
            } finally {CloseHandle(p);}
        }
        internal static List<Tarea> Abiertas(bool conCarpetas=false)
        {
            var tareas=new List<Tarea>();
            var cache=new Dictionary<int,string>();
            Win.EnumWindows(delegate(IntPtr h,IntPtr param) {
                try {
                    if(!Win.IsWindowVisible(h))return true;
                    int pid;Win.GetWindowThreadProcessId(h,out pid);
                    if(pid==propio || pid<=0)return true;
                    int estilo=Win.GetWindowLong(h,-20);
                    if((estilo&0x40000)==0 && ((estilo&0x08000080)!=0 || Win.GetWindow(h,4)!=IntPtr.Zero))return true;
                    int oculto;if(Win.DwmGetWindowAttribute(h,14,out oculto,4)==0 && oculto!=0)return true;
                    string clase=Win.Clase(h);
                    if(clase=="Progman"||clase=="WorkerW"||clase=="Shell_TrayWnd"||clase=="Shell_SecondaryTrayWnd"
                        ||clase=="Windows.UI.Core.CoreWindow"||clase=="MultitaskingViewFrame"||clase=="XamlExplorerHostIslandWindow")return true;
                    var titulo=new StringBuilder(512);
                    if(Win.GetWindowText(h,titulo,titulo.Capacity)<1)return true;
                    string ruta;
                    if(!cache.TryGetValue(pid,out ruta)) cache[pid]=ruta=Proceso(pid);
                    if(clase=="CabinetWClass" || clase=="ExploreWClass")ruta=Explorer;
                    string modelo=Uwp(ruta)?Clave(ruta.Substring(Apps.Length)):Modelo(h,null,ref ruta);
                    if(Clave(ruta).EndsWith(@"\APPLICATIONFRAMEHOST.EXE") && modelo.Contains("!"))ruta=Apps+modelo;
                    string id=Identificar(ruta,modelo,null,null,false);
                    if(id.Length==0)id=string.IsNullOrEmpty(modelo)?"VENTANA-"+pid:"MODELO:"+modelo;
                    tareas.Add(new Tarea{H=h,Pid=pid,Ruta=ruta,Id=id,Modelo=modelo,Titulo=titulo.ToString()});
                } catch(Exception) {}
                return true;
            },IntPtr.Zero);
            if(conCarpetas)VincularCarpetas(tareas);
            return tareas;
        }
        internal static List<string> Iniciales()
        {
            string basePin=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
            var originales=new List<string>();
            try{ if(Directory.Exists(basePin)) originales.AddRange(Directory.GetFiles(basePin,"*.lnk").Take(12)); }catch(Exception){}
            if(!originales.Any(r=>Clave(Resolver(r))==Clave(Explorer))) originales.Insert(0,Explorer);
            string edge=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Microsoft\Edge\Application\msedge.exe");
            if(originales.Count==1 && File.Exists(edge)) originales.Add(edge);
            return originales;
        }
        internal static void Abrir(string ruta)
        {
            try {
                if(Uwp(ruta)) Process.Start(new ProcessStartInfo(Explorer,"\""+ruta+"\""){UseShellExecute=true});
                else if(Valida(ruta)) Process.Start(new ProcessStartInfo(ruta){UseShellExecute=true});
                else throw new IOException("El acceso dejó de estar disponible. Volvé a anclarlo.");
            } catch(Exception ex) { MessageBox.Show(ex.Message,"Bruma · Abrir aplicación"); }
        }
    }
}
