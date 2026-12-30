using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Bruma
{
    internal static class CopiaEscritorio
    {
        [ComImport, Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Operacion
        {
            void Advise(IntPtr a,out uint b);
            void Unadvise(uint n);
            void SetOperationFlags(uint flags);
            void SetProgressMessage(IntPtr s);
            void SetProgressDialog(IntPtr p);
            void SetProperties(IntPtr t);
            void SetOwnerWindow(IntPtr h);
            void ApplyPropertiesToItem(IntPtr i);
            void ApplyPropertiesToItems(IntPtr items);
            void RenameItem(IntPtr a,IntPtr b,IntPtr c);
            void RenameItems(IntPtr a,IntPtr b);
            void MoveItem(IntPtr a,IntPtr b,IntPtr c,IntPtr d);
            void MoveItems(IntPtr a,IntPtr b);
            void CopyItem(IntPtr a,IntPtr b,IntPtr nombre,IntPtr progreso);
            void CopyItems(IntPtr a,IntPtr b);
            void DeleteItem(IntPtr a,IntPtr b);
            void DeleteItems(IntPtr a);
            void NewItem(IntPtr a,uint b,IntPtr c,IntPtr d,IntPtr e);
            void PerformOperations();
            void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)]out bool cancelado);
        }
        [DllImport("shell32.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
        static extern int SHCreateItemFromParsingName(string ruta,IntPtr ctx,ref Guid tipo,out IntPtr resultado);
        static IntPtr Elemento(string ruta)
        {
            Guid iid=new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
            IntPtr p;Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(ruta,IntPtr.Zero,ref iid,out p));
            if(p==IntPtr.Zero)throw new IOException("No se encontró el elemento.");
            return p;
        }
        internal static List<string> Validar(string[] rutas,string destino)
        {
            if(string.IsNullOrWhiteSpace(destino) || !Path.IsPathRooted(destino) || !Directory.Exists(destino))
                throw new DirectoryNotFoundException("No se pudo localizar el escritorio de Windows.");
            var lista=new List<string>();
            var vistos=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string carpeta=Path.GetFullPath(destino).TrimEnd('\\');
            foreach(var nombre in rutas){
                if(string.IsNullOrWhiteSpace(nombre) || !Path.IsPathRooted(nombre))
                    throw new InvalidDataException("El archivo no tiene una ruta local.");
                var ruta=Path.GetFullPath(nombre).TrimEnd('\\');
                if(string.IsNullOrEmpty(Path.GetFileName(ruta)) || (!File.Exists(ruta) && !Directory.Exists(ruta)))
                    throw new FileNotFoundException("No se puede copiar el elemento seleccionado.");
                if((carpeta+"\\").StartsWith(ruta+"\\",StringComparison.OrdinalIgnoreCase))
                    throw new IOException("No se puede copiar una carpeta dentro de sí misma.");
                if(!string.Equals(Path.GetDirectoryName(ruta),carpeta,StringComparison.OrdinalIgnoreCase) && vistos.Add(ruta))
                    lista.Add(ruta);
            }
            return lista;
        }
        internal static int Copiar(string[] origen,string destino,IntPtr ventana,bool prueba)
        {
            var lista=Validar(origen,destino);
            if(lista.Count==0)return 0;
            var op=(Operacion)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09"),true));
            IntPtr dir=IntPtr.Zero;
            try{
                if(ventana!=IntPtr.Zero)op.SetOwnerWindow(ventana);
                // Copia con nombres únicos y extensión intacta. El shell mantiene el historial de Deshacer.
                op.SetOperationFlags(0x8u|0x00200000u|(prueba?0x614u:0x20000000u));
                dir=Elemento(destino);
                foreach(var ruta in lista){
                    var item=Elemento(ruta);
                    try{op.CopyItem(item,dir,IntPtr.Zero,IntPtr.Zero);}
                    finally{Marshal.Release(item);}
                }
                op.PerformOperations();
                bool cancelado;op.GetAnyOperationsAborted(out cancelado);
                return cancelado?-1:lista.Count;
            }finally{if(dir!=IntPtr.Zero)Marshal.Release(dir);Marshal.ReleaseComObject(op);}
        }
        internal static Task<int> Ejecutar(string[] rutas,IntPtr hwnd)
        {
            var fin=new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            // El Explorador gestiona la copia en un STA independiente para no detener el reloj ni el arrastre.
            var hilo=new Thread(delegate(){
                try{
                    string destino=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    fin.SetResult(Copiar(rutas,destino,hwnd,false));
                }catch(Exception ex){fin.SetException(ex);}
            });
            hilo.SetApartmentState(ApartmentState.STA);hilo.Start();return fin.Task;
        }
    }

    internal sealed partial class Barra
    {
        readonly DispatcherTimer relojArrastre=new DispatcherTimer();
        ToolTip ayudaArrastre;
        bool enFranja;
        int indiceAyuda;
        internal static bool ArrastreCompatible(IDataObject datos)
        {
            try{return datos!=null && (datos.GetDataPresent(DataFormats.FileDrop,false) ||
                datos.GetDataPresent("FileGroupDescriptorW",false) || datos.GetDataPresent("FileGroupDescriptor",false) ||
                datos.GetDataPresent("UniformResourceLocatorW",false) || datos.GetDataPresent("UniformResourceLocator",false) ||
                datos.GetDataPresent("Shell IDList Array",false) || datos.GetDataPresent(DataFormats.UnicodeText,false) ||
                datos.GetDataPresent(DataFormats.Bitmap,false));}catch(Exception){return false;}
        }
        internal static bool PuedeCopiar(IDataObject datos,DragDropEffects permitidos)
        {
            try{return datos!=null && (permitidos&DragDropEffects.Copy)!=0 && datos.GetDataPresent(DataFormats.FileDrop,false);}
            catch(Exception){return false;}
        }
        internal void IniciarArrastre()
        {
            relojArrastre.Interval=TimeSpan.FromMilliseconds(55);
            relojArrastre.Tick+=delegate{
                if(fin || destinoArrastre==null || !IsLoaded){LimpiarArrastre();return;}
                Punto mouse;
                if(!Win.GetCursorPos(out mouse)){LimpiarArrastre();return;}
                var local=PointFromScreen(new Point(mouse.X,mouse.Y));
                var destino=EsEsquina(local)?(object)esquina:BajoPuntero(mouse);
                if(destino!=destinoArrastre){LimpiarArrastre();return;}
                double s=reloj.Elapsed.TotalSeconds;tolerar=s+1;
                ActivarConArrastre(destino,s);
            };
            PreviewDragEnter+=SeguirArchivo;
            PreviewDragOver+=SeguirArchivo;
            PreviewDrop+=SoltarEnFranja;
            PreviewDragLeave+=delegate{LimpiarArrastre();};
        }
        void AyudaFranja(string mensaje)
        {
            if(ayudaArrastre==null)ayudaArrastre=new ToolTip{PlacementTarget=esquina,Placement=PlacementMode.Top,
                IsHitTestVisible=false,StaysOpen=true,Background=UI.Color("232B38"),Foreground=UI.Blanco,
                BorderBrush=UI.Color("526884"),Padding=new Thickness(11,7,11,7),VerticalOffset=-6};
            ayudaArrastre.Content=mensaje;ayudaArrastre.IsOpen=true;
        }
        async void AvisoCopia(string texto)
        {
            if(fin)return;
            int id=++indiceAyuda;
            AyudaFranja(texto);tolerar=reloj.Elapsed.TotalSeconds+2.7;
            await Task.Delay(2500);
            if(indiceAyuda==id && !enFranja && ayudaArrastre!=null)ayudaArrastre.IsOpen=false;
        }
        void SoltarEnFranja(object o,DragEventArgs e)
        {
            bool franja=EsEsquina(e.GetPosition(this));
            LimpiarArrastre();
            if(!franja)return;
            e.Handled=true;e.Effects=DragDropEffects.None;
            if(arrastrada!=null || !PuedeCopiar(e.Data,e.AllowedEffects))return;
            try{
                var rutas=e.Data.GetData(DataFormats.FileDrop,false) as string[];
                if(rutas==null || rutas.Length==0)return;
                var copia=(string[])rutas.Clone();
                e.Effects=DragDropEffects.Copy;
                Dispatcher.BeginInvoke(new Action(delegate{CopiarAlEscritorio(copia);}));
            }catch(Exception){AvisoCopia("Windows no pudo leer estos elementos.");}
        }
        async void CopiarAlEscritorio(string[] rutas)
        {
            try{
                int n=await CopiaEscritorio.Ejecutar(rutas,hwnd);
                AvisoCopia(n<0?"Copia interrumpida":n==0?"Ya está en el escritorio":
                    n==1?"Elemento copiado al escritorio":n+" elementos copiados al escritorio");
            }catch(Exception ex){AvisoCopia("No se completó la copia. "+ex.GetBaseException().Message);}
        }
    }
}
