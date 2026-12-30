using System;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.IO;
using System.Linq;

namespace Bruma
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct Caja
    {
        internal int X,Y,R,B;
        internal int Ancho {get{return R-X;}}
        internal int Alto {get{return B-Y;}}
        internal bool Igual(Caja b){return X==b.X && R==b.R && Y==b.Y && B==b.B;}
    }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Punto {internal int X,Y;}
    internal static class Win
    {
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindow(string clase,string titulo);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h,out Caja c);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool GetCursorPos(out Punto p);
        [DllImport("user32.dll")] internal static extern bool ShowWindowAsync(IntPtr h,int modo);
        [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] internal static extern int GetSystemMetrics(int n);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr h,IntPtr orden,int x,int y,int w,int alto,uint flags);
        [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr h,int id);
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder s,int n);
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")] internal static extern int GetWindowLong(IntPtr h,int indice);
        [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr h,int cmd);
        [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
        [DllImport("user32.dll")] internal static extern bool SystemParametersInfo(uint accion,uint n,ref Caja c,uint flags);
        [DllImport("user32.dll")] internal static extern bool EnumWindows(Visitar fn,IntPtr p);
        internal delegate bool Visitar(IntPtr h,IntPtr param);
        [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(IntPtr h,int a,out int v,int n);
        [DllImport("user32.dll")] static extern void keybd_event(byte vk,byte scan,uint flags,UIntPtr info);
        internal static void Tecla(int combo)
        {
            keybd_event(0x5B,0,1,UIntPtr.Zero);
            if(combo!=0) {
                keybd_event((byte)combo,0,0,UIntPtr.Zero);
                keybd_event((byte)combo,0,2,UIntPtr.Zero);
            }
            keybd_event(0x5B,0,3,UIntPtr.Zero);
        }
        internal static string Clase(IntPtr h)
        {
            var s=new StringBuilder(160); GetClassName(h,s,160); return s.ToString();
        }
        internal static IntPtr Original {get{return FindWindow("Shell_TrayWnd",null);}}
        internal static int Ancho {get{return GetSystemMetrics(0);}}
        internal static int Alto {get{return GetSystemMetrics(1);}}
        internal static Caja Area()
        {
            Caja c=new Caja(); if(!SystemParametersInfo(48,0,ref c,0)) throw new IOException("Windows no pudo leer el área de trabajo.");
            return c;
        }
        internal static void Frente(IntPtr h,bool activa)
        {
            if(!IsWindow(h))return;
            if(activa && !IsIconic(h)) ShowWindowAsync(h,6);
            else {
                if(IsIconic(h))ShowWindowAsync(h,9);
                SetForegroundWindow(h);
            }
        }
        internal static bool PantallaCompleta(IntPtr h,IntPtr barra)
        {
            if(h==barra || h==IntPtr.Zero || IsIconic(h)) return false;
            Caja c;
            if(!GetWindowRect(h,out c) || c.X>0 || c.Y>0 || c.R<Ancho || c.B<Alto) return false;
            string k=Clase(h);
            // Las ventanas maximizadas con marco conservan acceso a la barra al rozar el borde.
            return k!="Progman" && k!="WorkerW" && k!="Shell_TrayWnd" && k!="Windows.UI.Core.CoreWindow"
                && (GetWindowLong(h,-16)&0x00C00000)==0;
        }
    }

    // Esta clase conserva la barra de Explorer intacta. No finaliza su proceso ni escribe preferencias del shell.
    internal sealed class Relevo : IDisposable
    {
        internal const string Salir=@"Local\Bruma.Barra.Salir.v1";
        static string Archivo {get{return Path.Combine(Programa.Datos,"area.tmp");}}
        Caja origen,aplicada;
        int ancho,alto;
        bool previa,activa;
        static Recorte Mascara {get{return new Recorte(Path.Combine(Programa.Datos,"recorte.tmp"));}}
        internal ControlNativo Control {get;private set;}
        internal bool Rechazado { get{return activa && Control!=null && Control.Interrumpido;} }
        Process vigilante;
        EventWaitHandle retiro;
        // El proceso principal puede seguir activo con el widget solo.
        // La custodia termina al restaurar la barra o al cerrarse el proceso.
        sealed class FinDeProceso : WaitHandle
        {
            internal FinDeProceso(Process p){
                SafeWaitHandle=new Microsoft.Win32.SafeHandles.SafeWaitHandle(p.Handle,false);
            }
        }
        internal bool ConCustodia {get{return vigilante!=null && !vigilante.HasExited;}}
        internal static void Vigilar(string[] args)
        {
            if(args.Length!=3) return;
            try {
                int pid=int.Parse(args[1]);
                using(var dueño=Process.GetProcessById(pid))
                using(var listo=EventWaitHandle.OpenExisting(args[2]))
                using(var fin=EventWaitHandle.OpenExisting(args[2]+".fin"))
                using(var salida=new FinDeProceso(dueño)) {
                    if(!string.Equals(dueño.MainModule.FileName,Programa.Exe,StringComparison.OrdinalIgnoreCase)) return;
                    listo.Set();
                    if(WaitHandle.WaitAny(new WaitHandle[]{fin,salida})==0)return;
                    if(File.Exists(Archivo)) {
                        // No tocar una sesión nueva iniciada justo después del cierre de la anterior.
                        var datos=File.ReadAllText(Archivo).Split(',');
                        if(datos.Length==12 && datos[11]==pid.ToString())Recuperar(false);
                    }
                }
            } catch(Exception) {}
        }
        static void MostrarOriginal()
        {
            var h=Win.Original;
            if(h!=IntPtr.Zero) Win.ShowWindowAsync(h,8);
        }
        internal static void Recuperar(bool forzar)
        {
            bool recorteRestaurado=Mascara.Restaurar(Win.Original);
            try {
                if(File.Exists(Archivo)) {
                    var a=File.ReadAllText(Archivo).Split(',').Select(int.Parse).ToArray();
                    if(a.Length==12 && a[0]==Win.Ancho && a[1]==Win.Alto) {
                        var antes=new Caja{X=a[2],Y=a[3],R=a[4],B=a[5]};
                        var despues=new Caja{X=a[6],Y=a[7],R=a[8],B=a[9]};
                        if(!antes.Igual(despues) && Win.Area().Igual(despues) && antes.Ancho>0 && antes.Alto>0
                            && antes.B<=Win.Alto && antes.B>Win.Alto-250)
                            Win.SystemParametersInfo(47,0,ref antes,2);
                    }
                    if(a.Length==12 && a[10]==1) MostrarOriginal();
                    if(recorteRestaurado)File.Delete(Archivo);
                }
            } catch(Exception) { MostrarOriginal(); }
            if(forzar) MostrarOriginal();
        }
        internal void Iniciar()
        {
            bool pendiente=File.Exists(Archivo);
            Recuperar(false);
            if(Win.Original==IntPtr.Zero)throw new InvalidOperationException("Abrí el Explorador de Windows y volvé a intentar.");
            if(pendiente){
                // La restauración de una ejecución previa usa ShowWindowAsync.
                for(int i=0;i<16 && !Win.IsWindowVisible(Win.Original);i++)Thread.Sleep(15);
            }
            string llave=@"Local\Bruma.Barra."+Guid.NewGuid().ToString("N");
            retiro=new EventWaitHandle(false,EventResetMode.ManualReset,llave+".fin");
            using(var listo=new EventWaitHandle(false,EventResetMode.ManualReset,llave)) {
                vigilante=Process.Start(new ProcessStartInfo(Programa.Exe,"--cuidar "+Process.GetCurrentProcess().Id+" "+llave) {
                    UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden });
                if(!listo.WaitOne(4500) || !ConCustodia)
                    throw new IOException("No se pudo activar la recuperación automática. La barra original sigue disponible.");
            }
            Medir();
            Guardar(aplicada);
            activa=true;
            Control=new ControlNativo(delegate{return Win.Original;},Mascara);
            Control.Revisar();
        }
        void Medir()
        {
            previa=Win.IsWindowVisible(Win.Original);
            ancho=Win.Ancho;alto=Win.Alto;
            origen=aplicada=Win.Area();
        }
        void Guardar(Caja proxima)
        {
            string nuevo=Archivo+".nuevo";
            File.WriteAllText(nuevo,string.Join(",",new int[]{ancho,alto,origen.X,origen.Y,origen.R,origen.B,
                proxima.X,proxima.Y,proxima.R,proxima.B,previa?1:0,Process.GetCurrentProcess().Id}));
            if(File.Exists(Archivo)) File.Replace(nuevo,Archivo,null); else File.Move(nuevo,Archivo);
        }
        internal static Caja Destino(Caja baseArea,int alto,int barra,bool ocultar)
        {
            // Si ya hay otro panel que ocupa una franja grande, se respeta.
            if(baseArea.B>alto-2*barra-8)baseArea.B=ocultar?alto:alto-barra;
            return baseArea;
        }
        internal void Aplicar(bool ocultar,int barra)
        {
            if(!activa)return;
            var pantalla=Win.Area();
            if(ancho!=Win.Ancho || alto!=Win.Alto) {
                bool visible=previa;
                Medir();previa=visible;Guardar(aplicada);
            }
            var objetivo=Destino(origen,alto,barra,ocultar);
            if(!objetivo.Igual(aplicada))Guardar(objetivo);
            if(!objetivo.Igual(pantalla)) {
                if(!Win.SystemParametersInfo(47,0,ref objetivo,2)) throw new IOException("No se pudo ajustar el área de trabajo.");
            }
            aplicada=objetivo;
        }
        internal bool Cubrir()
        {
            if(!activa || Control==null)return false;
            if(!previa && !Control.PanelActivo && Win.IsWindowVisible(Win.Original)){
                previa=true;Guardar(aplicada);
            }
            return Control.Revisar();
        }
        internal void RevisarArea(bool ocultar,int barra)
        {
            if(!activa || Win.Original==IntPtr.Zero)return;
            var actual=Win.Area();
            if(actual.Igual(aplicada))return;
            // No disputar la reserva de otros paneles si el usuario los configuró.
            if(actual.X==aplicada.X && actual.Y==aplicada.Y && actual.R==aplicada.R &&
                (actual.B==origen.B || actual.B==alto || actual.B==alto-barra || actual.B==alto-2))Aplicar(ocultar,barra);
        }
        public void Dispose()
        {
            if(activa) {
                activa=false;
                try{ if(Control!=null)Control.Dispose(); }
                finally{ Recuperar(false); }
            }
            if(retiro!=null){
                if(!File.Exists(Archivo))retiro.Set();
                retiro.Dispose();retiro=null;
            }
            if(vigilante!=null){vigilante.Dispose();vigilante=null;}
        }
    }
}
