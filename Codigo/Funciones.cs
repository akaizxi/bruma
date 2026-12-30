using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Bruma
{
    internal static partial class Aplicaciones
    {
        [ComImport,Guid("3C594F9F-9F30-47A1-979A-C9E83D3D0A06"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Documentos
        {
            [PreserveSig] int SetAppID([MarshalAs(UnmanagedType.LPWStr)]string id);
            [PreserveSig] int GetList(int clase,uint maximo,ref Guid iid,out Objetos lista);
        }
        [ComImport,Guid("92CA9DCD-5622-4BBA-A805-5E9F541BD8C9"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Objetos
        {
            [PreserveSig] int GetCount(out uint n);
            [PreserveSig] int GetAt(uint i,ref Guid iid,out Documento doc);
        }
        [ComImport,Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Documento
        {
            [PreserveSig] int BindToHandler(IntPtr ctx,ref Guid b,ref Guid i,out IntPtr obj);
            [PreserveSig] int GetParent(out IntPtr padre);
            [PreserveSig] int GetDisplayName(uint tipo,out IntPtr s);
        }
        internal static string IdDocumentos(Acceso a)
        {
            if(a.EsCarpeta)return "";
            if(a.Id=="APP:EXPLORER")return "Microsoft.Windows.Explorer";
            if(Uwp(a.Ruta))return a.Ruta.Substring(Apps.Length);
            // Las claves de agrupación están normalizadas. Para la consulta, conservar la
            // escritura del identificador de la ventana o del acceso directo.
            var tarea=a.Ventanas.FirstOrDefault(Vigente);
            if(tarea!=null && Uwp(tarea.Ruta))return tarea.Ruta.Substring(Apps.Length);
            Propiedades p=null;
            try{
                var iid=typeof(Propiedades).GUID;
                if(tarea!=null)SHGetPropertyStoreForWindow(tarea.H,ref iid,out p);
                else if(!string.IsNullOrEmpty(a.Ruta) && a.Ruta.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))
                    SHGetPropertyStoreFromParsingName(a.Ruta,IntPtr.Zero,64,ref iid,out p);
                if(p!=null){
                    string original=LeerPropiedad(p,"9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3",5);
                    if(!string.IsNullOrWhiteSpace(original))return original;
                }
            }catch(Exception){}finally{Liberar(p);}
            string id=a.Modelo;
            if(string.IsNullOrEmpty(id))id=a.Ventanas.Select(t=>t.Modelo).FirstOrDefault(v=>!string.IsNullOrEmpty(v));
            return id??"";
        }
        // Solo al abrir el menú. Windows decide si expone elementos recientes para esa aplicación.
        internal static List<string> Recientes(string id)
        {
            var datos=new List<string>();
            if(string.IsNullOrWhiteSpace(id) || id.Length>128)return datos;
            Documentos rec=null;Objetos elementos=null;
            try{
                rec=(Documentos)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("86BEC222-30F2-47E0-9F25-60D11CD75C28")));
                Guid iid=typeof(Objetos).GUID, doc=typeof(Documento).GUID;
                if(rec.SetAppID(id)!=0 || rec.GetList(0,8,ref iid,out elementos)!=0 || elementos==null)return datos;
                uint total;if(elementos.GetCount(out total)!=0)return datos;
                for(uint j=0;j<Math.Min(total,8u) && datos.Count<5;j++){
                    Documento d=null;IntPtr texto=IntPtr.Zero;
                    try{
                        if(elementos.GetAt(j,ref doc,out d)!=0 || d==null || d.GetDisplayName(0x80058000,out texto)!=0)continue;
                        var nombre=Marshal.PtrToStringUni(texto);
                        if(string.IsNullOrEmpty(nombre)||nombre.StartsWith(@"\\")||!Path.IsPathRooted(nombre))continue;
                        if(Directory.Exists(nombre)||File.Exists(nombre))datos.Add(nombre);
                    }finally{if(texto!=IntPtr.Zero)Marshal.FreeCoTaskMem(texto);Liberar(d);}
                }
            } catch(Exception){} finally{Liberar(elementos);Liberar(rec);}
            return datos;
        }
    }
    internal sealed partial class Barra
    {
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int RegisterWindowMessage(string nombre);
        [DllImport("user32.dll")] static extern bool RegisterShellHookWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool DeregisterShellHookWindow(IntPtr h);
        int mensajeShell;
        readonly Dictionary<IntPtr,int> avisos=new Dictionary<IntPtr,int>();
        void RegistrarAvisos()
        {
            if(prueba)return;
            try{
                int m=RegisterWindowMessage("SHELLHOOK");
                if(m!=0 && RegisterShellHookWindow(hwnd))mensajeShell=m;
            }catch(EntryPointNotFoundException){}
        }
        void QuitarAvisos()
        {
            if(mensajeShell==0)return;
            mensajeShell=0;
            try{DeregisterShellHookWindow(hwnd);}catch(EntryPointNotFoundException){}
        }
        void SolicitarAtencion(IntPtr h)
        {
            if(prefs.SinAvisos || h==IntPtr.Zero || h==foco || fin)return;
            int pid;
            if(Win.GetWindowThreadProcessId(h,out pid)==0 || pid<=0)return;
            if(avisos.ContainsKey(h) && avisos[h]==pid)return;
            avisos[h]=pid;
            if(avisos.Count>100)avisos.Clear();
            firma=null;proximo=0;
        }
        bool Pendiente(Acceso a)
        {
            return !prefs.SinAvisos && a.Ventanas.Any(t=>avisos.ContainsKey(t.H)&&avisos[t.H]==t.Pid);
        }
        void MostrarAviso(Grid panel)
        {
            var capa=new Border{CornerRadius=new CornerRadius(7),Background=UI.Color("66FF9E45"),IsHitTestVisible=false,Opacity=.45};
            panel.Children.Add(capa);
            if(SystemParameters.ClientAreaAnimation)capa.BeginAnimation(OpacityProperty,new DoubleAnimation(.45,1,TimeSpan.FromMilliseconds(600)){
                RepeatBehavior=new RepeatBehavior(3),AutoReverse=true,FillBehavior=FillBehavior.Stop});
        }
        internal static bool AdmiteAdministrador(Acceso a)
        {
            if(a==null || a.EsCarpeta || string.IsNullOrEmpty(a.Ruta) || Aplicaciones.Uwp(a.Ruta))return false;
            string ext=Path.GetExtension(a.Ruta).ToLowerInvariant();
            return ext==".exe" || (ext==".lnk" && string.Equals(Path.GetExtension(a.Destino),".exe",StringComparison.OrdinalIgnoreCase));
        }
        void ComoAdministrador(Acceso a)
        {
            OcultarVistas();
            if(!AdmiteAdministrador(a))return;
            try{
                Process.Start(new ProcessStartInfo(a.Ruta){UseShellExecute=true,Verb="runas"});
            }catch(System.ComponentModel.Win32Exception ex){
                if(ex.NativeErrorCode!=1223)MessageBox.Show(ex.Message,"Bruma");
            }catch(Exception ex){MessageBox.Show(ex.Message,"Bruma");}
        }
        void AgregarRecientes(ContextMenu m,Acceso a)
        {
            if(prefs.SinRecientes || prueba)return;
            var lista=Aplicaciones.Recientes(Aplicaciones.IdDocumentos(a));if(lista.Count==0)return;
            var titulo=new MenuItem{Header="Recientes",IsEnabled=false,Foreground=UI.Suave,FontSize=11};m.Items.Add(titulo);
            foreach(var ruta in lista){
                string r=ruta;
                UI.Item(m,Cortar(Path.GetFileName(r),48),delegate{acciones.Ejecutar(r);});
                ((MenuItem)m.Items[m.Items.Count-1]).ToolTip=r;
            }
            UI.Separar(m);
        }
    }
}
