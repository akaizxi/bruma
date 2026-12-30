using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using System.Diagnostics;

namespace Bruma
{
    // Una región vacía evita que la barra pinte o reciba el ratón incluso si
    // el Explorador vuelve a darle visibilidad. No sustituir regiones ajenas.
    internal sealed class Recorte
    {
        readonly string archivo;
        internal Recorte(string ruta){archivo=ruta;}
        [DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int x,int y,int r,int b);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr rgn);
        [DllImport("user32.dll")] static extern int GetWindowRgn(IntPtr h,IntPtr region);
        [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h,IntPtr region,bool redibujar);
        [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);

        internal static int Tipo(IntPtr h)
        {
            IntPtr r=CreateRectRgn(0,0,0,0);
            if(r==IntPtr.Zero)return -1;
            try{return GetWindowRgn(h,r);}
            finally{DeleteObject(r);}
        }
        static string Id(IntPtr h)
        {
            int pid;
            if(h==IntPtr.Zero || Win.GetWindowThreadProcessId(h,out pid)==0 || pid<=0)return null;
            return h.ToInt64().ToString()+","+pid;
        }
        internal bool Aplicar(IntPtr h)
        {
            if(h==IntPtr.Zero || !Win.IsWindow(h) || IsHungAppWindow(h) || Tipo(h)!=0)return false;
            string id=Id(h);
            if(id==null)return false;
            // Persistir la identidad antes de recortar permite recuperarse tras un cierre abrupto.
            try {
                if(!File.Exists(archivo)||File.ReadAllText(archivo)!=id) {
                    string tmp=archivo+".nuevo";
                    File.WriteAllText(tmp,id);
                    if(File.Exists(archivo))File.Replace(tmp,archivo,null);else File.Move(tmp,archivo);
                }
            }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
            IntPtr r=CreateRectRgn(0,0,0,0);
            if(r==IntPtr.Zero)return false;
            if(Id(h)!=id || Tipo(h)!=0 || SetWindowRgn(h,r,true)==0) {
                DeleteObject(r);return false;
            }
            // A partir de aquí el sistema es dueño del objeto GDI.
            return Tipo(h)==1;
        }
        internal bool Restaurar(IntPtr h)
        {
            try {
                if(!File.Exists(archivo))return true;
                if(h==IntPtr.Zero)return false;
                if(Id(h)==File.ReadAllText(archivo) && Tipo(h)==1) {
                    if(IsHungAppWindow(h)||SetWindowRgn(h,IntPtr.Zero,true)==0)return false;
                }
                File.Delete(archivo);
                return true;
            }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
        }
    }

    internal sealed class ControlNativo : IDisposable
    {
        const uint Mostrar=0x8002,Mover=0x800B;
        delegate void Aviso(IntPtr hook,uint ev,IntPtr h,int objeto,int hijo,uint hilo,uint tiempo);
        [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint min,uint max,IntPtr dll,Aviso callback,uint proceso,uint hilo,uint opciones);
        [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int RegisterWindowMessage(string texto);
        internal static readonly int Recreada=RegisterWindowMessage("TaskbarCreated");
        readonly Func<IntPtr> buscar;
        readonly Recorte region;
        readonly Dispatcher cola;
        readonly Aviso callback;
        readonly Stopwatch reloj=Stopwatch.StartNew();
        IntPtr principal,mostrarHook,moverHook;
        int proceso;
        bool pendiente,fin,recortada,menu;
        long reintento,fallo=-1,ultimaOrden=-100;
        internal bool Interrumpido {get{return fallo>=0 && reloj.ElapsedMilliseconds-fallo>1750;}}
        internal bool ConEventos {get{return mostrarHook!=IntPtr.Zero;}}
        internal bool PanelActivo {get{return menu;}}
        internal bool ConRecorte {get{return recortada && Recorte.Tipo(principal)==1;}}
        internal ControlNativo(Func<IntPtr> origen,Recorte recorte)
        {
            buscar=origen;region=recorte;cola=Dispatcher.CurrentDispatcher;
            callback=AlCambiar;
        }
        void AlCambiar(IntPtr hook,uint ev,IntPtr h,int objeto,int hijo,uint hilo,uint tiempo)
        {
            if(fin || objeto!=0 || hijo!=0 || h==IntPtr.Zero || h!=principal || pendiente)return;
            pendiente=true;
            // El callback sólo agenda trabajo. No se cargan DLL ni se ejecuta código en Explorer.
            cola.BeginInvoke(DispatcherPriority.Send,new Action(delegate{
                pendiente=false;
                if(!fin && h==principal && buscar()==h)Proteger();
            }));
        }
        void Soltar()
        {
            if(mostrarHook!=IntPtr.Zero)UnhookWinEvent(mostrarHook);
            if(moverHook!=IntPtr.Zero)UnhookWinEvent(moverHook);
            mostrarHook=moverHook=IntPtr.Zero;
        }
        internal bool Revisar()
        {
            if(fin)return false;
            IntPtr nueva=buscar();
            int pid=0;
            if(nueva!=IntPtr.Zero && Win.GetWindowThreadProcessId(nueva,out pid)==0)nueva=IntPtr.Zero;
            bool cambio=nueva!=principal || pid!=proceso;
            if(cambio) {
                Soltar();
                if(principal!=IntPtr.Zero && Win.IsWindow(principal) && nueva!=principal) {
                    region.Restaurar(principal);
                }
                principal=nueva;proceso=pid;recortada=false;menu=false;fallo=-1;reintento=0;ultimaOrden=-100;
                if(nueva!=IntPtr.Zero && pid>0) {
                    // Solo eventos del PID de la barra actual, fuera de proceso.
                    mostrarHook=SetWinEventHook(Mostrar,Mostrar,IntPtr.Zero,callback,(uint)pid,0,0);
                    moverHook=SetWinEventHook(Mover,Mover,IntPtr.Zero,callback,(uint)pid,0,0);
                }
            }
            if(principal!=IntPtr.Zero)Proteger();
            return cambio;
        }
        void Proteger()
        {
            long ahora=reloj.ElapsedMilliseconds;
            if(recortada && Recorte.Tipo(principal)!=1)recortada=false;
            if(!recortada && ahora>=reintento) {
                reintento=ahora+1500;
                recortada=region.Aplicar(principal);
            }
            // La accesibilidad puede necesitar WS_VISIBLE. Solo se permite
            // temporalmente si se comprobó que el área dibujable es vacía.
            bool visible=Win.IsWindowVisible(principal);
            if(visible && !(menu && recortada)) {
                if(ahora-ultimaOrden>=40){Win.ShowWindowAsync(principal,0);ultimaOrden=ahora;}
                if(!recortada && fallo<0)fallo=ahora;
            }
            if(!visible || recortada)fallo=-1;
        }
        internal bool AutorizarPanel(IntPtr h)
        {
            if(fin || h==IntPtr.Zero || principal!=h || buscar()!=h || !ConRecorte)return false;
            menu=true;
            if(!Win.IsWindowVisible(h))Win.ShowWindowAsync(h,8);
            return true;
        }
        internal void CerrarPanel()
        {
            menu=false;ultimaOrden=-100;
            if(!fin)Revisar();
        }
        public void Dispose()
        {
            if(fin)return;
            fin=true;Soltar();
            region.Restaurar(principal);
            GC.KeepAlive(callback);
        }
    }
}
