using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Bruma
{
    internal sealed class LecturaAudio
    {
        internal bool Silencio;
        internal int Volumen;
    }
    internal static class Mezclador
    {
        [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ListaDispositivos {
            void Enumerar(int flujo,uint estados,out IntPtr lista);
            void Predeterminado(int flujo,int rol,out Dispositivo dispositivo);
        }
        [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Dispositivo {
            void Activar(ref Guid id,uint contexto,IntPtr parametros,[MarshalAs(UnmanagedType.IUnknown)] out object objeto);
        }
        [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface VolumenEquipo {
            void Registrar(IntPtr callback);
            void Quitar(IntPtr callback);
            void Canales(out uint cantidad);
            void AsignarDB(float nivel,ref Guid origen);
            void Asignar(float nivel,ref Guid origen);
            void NivelDB(out float nivel);
            void Nivel(out float nivel);
            void AsignarCanalDB(uint canal,float nivel,ref Guid origen);
            void AsignarCanal(uint canal,float nivel,ref Guid origen);
            void LeerCanalDB(uint canal,out float nivel);
            void LeerCanal(uint canal,out float nivel);
            void Silenciar([MarshalAs(UnmanagedType.Bool)]bool valor,ref Guid origen);
            void Silenciado([MarshalAs(UnmanagedType.Bool)]out bool valor);
        }
        internal static float Ajuste(float nivel,int pasos)
        {
            return Math.Max(0f,Math.Min(1f,nivel+pasos*.02f));
        }
        static void Liberar(object valor)
        {
            if(valor!=null && Marshal.IsComObject(valor))Marshal.ReleaseComObject(valor);
        }
        [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Medidor{void Pico(out float nivel);}
        // Medición de la salida predeterminada de Windows. No se abren dispositivos de entrada.
        internal sealed class Picos : IDisposable {
            object obj;DateTime vencer;
            public void Dispose(){if(obj!=null){Liberar(obj);obj=null;}}
            internal double Leer(){
                try{
                    if(DateTime.UtcNow>vencer){
                        Dispose();vencer=DateTime.UtcNow.AddSeconds(5);
                        ListaDispositivos lista=null;Dispositivo d=null;
                        try{
                            lista=(ListaDispositivos)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
                            lista.Predeterminado(0,0,out d);
                            var id=typeof(Medidor).GUID;d.Activar(ref id,23,IntPtr.Zero,out obj);
                        }finally{Liberar(d);Liberar(lista);}
                    }
                    if(obj==null)return 0;
                    float nivel;((Medidor)obj).Pico(out nivel);return Math.Sqrt(Math.Min(1,Math.Max(0,nivel)));
                }catch(Exception){Dispose();return 0;}
            }
        }
        internal static bool SilencioFinal(bool mudo,bool alternar,int pasos,int absoluto,bool desdeBarra)
        {
            if(desdeBarra&&(pasos>0||absoluto>0))mudo=false;
            return alternar?!mudo:mudo;
        }
        internal static LecturaAudio Consultar(int pasos,bool alternar,int absoluto=-1,bool desdeBarra=false)
        {
            ListaDispositivos lista=null;Dispositivo dispositivo=null;object obj=null;
            try {
                lista=(ListaDispositivos)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
                lista.Predeterminado(0,0,out dispositivo);
                var id=typeof(VolumenEquipo).GUID;
                dispositivo.Activar(ref id,23,IntPtr.Zero,out obj);
                var canal=(VolumenEquipo)obj;
                float valor;bool mudo;Guid contexto=Guid.Empty;
                canal.Nivel(out valor);
                canal.Silenciado(out mudo);
                if(absoluto>=0)canal.Asignar(Math.Min(absoluto,100)/100f,ref contexto);
                else if(pasos!=0)canal.Asignar(Ajuste(valor,pasos),ref contexto);
                bool silenciar=SilencioFinal(mudo,alternar,pasos,absoluto,desdeBarra);
                if(silenciar!=mudo)canal.Silenciar(silenciar,ref contexto);
                if(absoluto>=0||pasos!=0||alternar){canal.Nivel(out valor);canal.Silenciado(out mudo);}
                return new LecturaAudio{Volumen=(int)Math.Round(valor*100),Silencio=mudo};
            }catch(Exception){return null;}
            finally { Liberar(obj);Liberar(dispositivo);Liberar(lista); }
        }
    }
    internal sealed partial class Barra
    {
        Border sonido;
        ToolTip avisoNivel;
        int restoRueda,restoBrillo,ultimoAviso;
        bool visualSilencio;
        double siguienteAudio;
        internal static int AcumularRueda(int delta,ref int resto)
        {
            resto+=delta;int saltos=resto/120;resto-=saltos*120;return saltos;
        }
        void AbrirAjustesRapidos()
        {
            if(fin||prueba||Superpuesta)return;
            CerrarClima();OcultarVistas();
            acciones.Atajo('A');
        }
        void GirarNivel(int delta,bool brillo)
        {
            if(fin||prueba||Superpuesta)return;
            if(brillo)luzBarra.Girar(AcumularRueda(delta,ref restoBrillo));
            else volumenBarra.Girar(AcumularRueda(delta,ref restoRueda));
        }
        void CrearSonido()
        {
            sonido=UI.Boton(33,"Sonido y configuración rápida",UI.Sonido(),AbrirAjustesRapidos);
            volumenBarra.Resultado+=MostrarAudio;
            luzBarra.Resultado+=delegate(bool cambio){
                if(!cambio||fin||enMenu)return;
                var dato=luzBarra.Actual;
                NivelVisible(dato==null?"Brillo no disponible · Revisá DDC/CI en el monitor":"Brillo "+dato.Valor+" %");
            };
            Closed+=delegate{volumenBarra.Cerrar();luzBarra.Cerrar();};
            sonido.PreviewMouseWheel+=delegate(object o,MouseWheelEventArgs e){
                e.Handled=true;GirarNivel(e.Delta,(Keyboard.Modifiers&ModifierKeys.Shift)!=0);
            };
            sonido.PreviewKeyDown+=delegate(object o,KeyEventArgs e){
                if(e.Key==Key.Up||e.Key==Key.Down){
                    e.Handled=true;GirarNivel(e.Key==Key.Up?120:-120,(Keyboard.Modifiers&ModifierKeys.Shift)!=0);
                }
            };
            sonido.MouseUp+=delegate(object o,MouseButtonEventArgs e){
                if(e.ChangedButton==MouseButton.Middle&&!fin&&!prueba&&!Superpuesta){
                    e.Handled=true;volumenBarra.Silenciar();
                }
            };
            sonido.MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){
                e.Handled=true;
                if(!fin&&!prueba&&!Superpuesta)Mostrar(MenuSonido());
            };
            sistema.Children.Add(sonido);
        }
        ContextMenu MenuSonido()
        {
            var m=UI.Menu();
            FilaNivel(m,"Volumen",volumenBarra,"Revisá la salida de audio predeterminada de Windows.");
            FilaNivel(m,"Brillo",luzBarra,"El monitor principal no responde. Si es externo, revisá DDC/CI.");
            UI.Separar(m);
            UI.Item(m,"Abrir el mezclador de volumen",delegate{Ajustes("apps-volume");});
            UI.Item(m,"Configuración de sonido",delegate{Ajustes("sound");});
            UI.Item(m,"Silenciar o activar sonido",volumenBarra.Silenciar);
            UI.Separar(m);
            UI.Item(m,"Red e Internet",delegate{Ajustes("network-status");});
            UI.Item(m,"Bluetooth y dispositivos",delegate{Ajustes("bluetooth");});
            return m;
        }
        void MostrarAudio(bool cambio)
        {
            if(fin)return;
            var dato=volumenBarra.Actual;
            string aviso=dato==null?"Sonido no disponible":(dato.Silencio?"Silenciado · ":"Volumen ")+dato.Valor+" %";
            sonido.ToolTip=aviso+"\nRueda para volumen · Mayús + rueda para brillo\nClic central para silenciar · Clic derecho para ajustar";
            if(dato!=null&&visualSilencio!=dato.Silencio) {
                visualSilencio=dato.Silencio;
                var icono=UI.Sonido();
                if(visualSilencio){
                    var cont=(Canvas)icono;
                    cont.Children.Clear();
                    cont.Children.Add(new System.Windows.Shapes.Path {
                        Stroke=UI.Blanco,StrokeThickness=1.45,StrokeLineJoin=PenLineJoin.Round,
                        Data=Geometry.Parse("M 2,7 L 5,7 10,3 10,17 5,13 2,13 Z M 13,7 L 19,13 M 19,7 L 13,13")
                    });
                }
                sonido.Child=icono;
            }
            if(cambio&&!enMenu)NivelVisible(aviso);
        }
        async void NivelVisible(string texto)
        {
            if(avisoNivel==null)avisoNivel=new ToolTip{PlacementTarget=sonido,Placement=PlacementMode.Top};
            int id=++ultimoAviso;
            avisoNivel.Content=texto;avisoNivel.IsOpen=true;tolerar=reloj.Elapsed.TotalSeconds+1.2;
            await Task.Delay(1100);
            if(id==ultimoAviso)avisoNivel.IsOpen=false;
        }
    }
}
