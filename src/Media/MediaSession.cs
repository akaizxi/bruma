using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Sesion = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Estado = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

namespace Bruma
{
    internal sealed class Pista
    {
        internal string Titulo, Artista; internal bool Suena;
        internal ImageSource Portada;
        internal string Clave, Huella, Detalle;
        internal double Inicio,Duracion,Posicion;
        internal bool Buscar,Anterior,Siguiente,Reproducir;
        internal DateTime Instante;
        internal double Progreso {get{return Duracion>0?Math.Max(0,Math.Min(1,(Posicion+(Suena?Math.Max(0,(DateTime.UtcNow-Instante).TotalSeconds):0))/Duracion)):0;}}
        internal Pista(string titulo, string artista, ImageSource portada)
        {
            Titulo = titulo;
            Artista = artista;
            Portada = portada;
        }
    }

    internal sealed class Multimedia
    {
        private GlobalSystemMediaTransportControlsSessionManager gestor;
        private Sesion enPantalla;
        internal async Task<bool> Playback(bool pause){
            try{
                var manager=await Esperar(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
                var session=manager.GetCurrentSession();
                if(session==null)return false;
                var info=session.GetPlaybackInfo();
                if(pause&&info.PlaybackStatus==Estado.Playing&&info.Controls.IsPauseEnabled)
                    return await Esperar(session.TryPauseAsync());
                if(!pause&&info.PlaybackStatus==Estado.Paused&&info.Controls.IsPlayEnabled)
                    return await Esperar(session.TryPlayAsync());
            }catch{}
            return false;
        }
        internal async Task<bool> MusicPlaying(){
            try{
                if(gestor==null)gestor=await Esperar(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
                foreach(var session in gestor.GetSessions()){
                    var info=session.GetPlaybackInfo();
                    if(info==null||info.PlaybackStatus!=Estado.Playing)continue;
                    // A number of desktop players do not set a playback type.
                    if(!info.PlaybackType.HasValue||info.PlaybackType.Value==Windows.Media.MediaPlaybackType.Music)return true;
                }
            }catch{}
            return false;
        }
        internal async Task Alternar()
        {
            var s=enPantalla;
            if(s!=null) await Esperar(s.TryTogglePlayPauseAsync());
        }
        internal async Task<bool> Controlar(int tarea,Pista p,double punto){
            var s=enPantalla;
            if(s==null || p==null || p.Clave!=ultimaClave)return false;
            try{
                if(tarea==1 && p.Anterior)return await Esperar(s.TrySkipPreviousAsync());
                if(tarea==2 && p.Reproducir){
                    var c=s.GetPlaybackInfo().Controls;
                    if(c.IsPlayPauseToggleEnabled)return await Esperar(s.TryTogglePlayPauseAsync());
                    if(p.Suena && c.IsPauseEnabled)return await Esperar(s.TryPauseAsync());
                    if(!p.Suena && c.IsPlayEnabled)return await Esperar(s.TryPlayAsync());
                }
                if(tarea==3 && p.Siguiente)return await Esperar(s.TrySkipNextAsync());
                if(tarea==4 && p.Buscar && p.Duracion>0)return await Esperar(s.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(p.Inicio+Math.Max(0,Math.Min(1,punto))*p.Duracion).Ticks));
            }catch(Exception){}
            return false;
        }
        private string ultimaClave;
        private Portada original;
        internal volatile int Lado = 78;
        private string descartada;
        private int consultas;
        private bool local;
        private string huellaPrevia;
        private DateTime revisarPortada;

        // Esta función se ejecuta en segundo plano. No necesita micrófono ni claves de Spotify.
        internal async Task<Pista> Leer()
        {
            try
            {
                if (gestor == null)
                    gestor = await Esperar(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());

                var actual = gestor.GetCurrentSession();
                // Evita que una pestaña pausada tape al reproductor que sí está sonando.
                var sesion = Elegir(actual, () => gestor.GetSessions(), EnCurso);
                if(sesion==null && actual!=null && actual.GetPlaybackInfo().PlaybackStatus==Estado.Paused) sesion=actual;
                enPantalla=sesion;
                if (sesion == null)
                {
                    IniciarPista(null);
                    return null;
                }

                var datos = await Esperar(sesion.TryGetMediaPropertiesAsync());
                if (datos == null) { IniciarPista(null); return null; }

                string titulo = Limpiar(datos.Title);
                string artista = Limpiar(datos.Artist);
                if (artista.Length == 0) artista = Limpiar(datos.AlbumArtist);
                if (artista.Length == 0) artista = Limpiar(datos.Subtitle);
                if (artista.Equals(titulo, StringComparison.OrdinalIgnoreCase)) artista = "";
                if (titulo.Length == 0) titulo = "En reproducción";

                string clave = sesion.SourceAppUserModelId + "\n" + titulo + "\n" + artista + "\n" + datos.AlbumTitle;
                if (clave != ultimaClave) IniciarPista(clave);
                if (DateTime.UtcNow >= revisarPortada)
                {
                    if (consultas == 0) BuscarLocal(titulo, artista);
                    try { await LeerPortada(datos.Thumbnail); }
                    catch (Exception) { } // Un fallo temporal no descarta la mejor imagen ya obtenida.
                    // Algunas apps entregan una miniatura antes que la carátula grande.
                    double segundos = consultas == 0 ? 0.38 : consultas == 1 ? 1.4
                        : original == null ? 2 : consultas == 2 ? 4 : (original.Resolucion < Lado * 2 ? 5 : 15);
                    consultas = Math.Min(3, consultas + 1);
                    revisarPortada = DateTime.UtcNow.AddSeconds(segundos);
                }
                var pista=new Pista(titulo, artista, original == null ? null : original.Preparar(Lado))
                {
                    Suena=EnCurso(sesion), Clave = clave,
                    Huella = original == null ? null : original.Huella,
                    Detalle = original == null ? null : (local ? "Archivo local · " : "Windows · ") +
                        original.Ancho + " × " + original.Alto + " px" + "  →  " + Lado + " × " + Lado + " px"
                };
                try{
                    var info=sesion.GetPlaybackInfo();
                    var c=info.Controls;
                    pista.Anterior=c.IsPreviousEnabled;pista.Siguiente=c.IsNextEnabled;
                    pista.Reproducir=c.IsPlayPauseToggleEnabled || c.IsPlayEnabled || c.IsPauseEnabled;
                    pista.Buscar=c.IsPlaybackPositionEnabled;
                    var tiempo=sesion.GetTimelineProperties();
                    pista.Instante=DateTime.UtcNow;
                    pista.Inicio=tiempo.StartTime.TotalSeconds;
                    pista.Duracion=(tiempo.EndTime-tiempo.StartTime).TotalSeconds;
                    if(pista.Duracion<=0 || pista.Duracion>7*86400)pista.Duracion=0;
                    double dt=(pista.Instante-tiempo.LastUpdatedTime.UtcDateTime).TotalSeconds;
                    pista.Posicion=(tiempo.Position-tiempo.StartTime).TotalSeconds+(pista.Suena && dt>0 && dt<86400?dt*(info.PlaybackRate??1):0);
                }catch(Exception){pista.Duracion=0;}
                return pista;
            }
            catch
            {
                gestor = null; // Windows puede haber reiniciado la sesión de medios.
                throw;
            }
        }

        private void IniciarPista(string clave)
        {
            huellaPrevia = clave == null || original == null ? null : original.Huella;
            local = false;
            ultimaClave = clave;
            original = null;
            descartada = null;
            consultas = 0;
            revisarPortada = DateTime.MinValue;
        }

        internal static T Elegir<T>(T actual, Func<IEnumerable<T>> todas, Func<T, bool> suena) where T : class
        {
            if (actual != null && suena(actual)) return actual;
            foreach (T otra in todas()) if (otra != null && suena(otra)) return otra;
            return null;
        }

        private static bool EnCurso(Sesion sesion)
        {
            try
            {
                var info = sesion.GetPlaybackInfo();
                return info != null && info.PlaybackStatus == Estado.Playing;
            }
            catch (System.Runtime.InteropServices.COMException) { return false; }
        }

        internal static string Limpiar(string valor)
        {
            return (valor ?? "").Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ').Trim();
        }

        // Solamente se consideran archivos cuyo nombre coincide con los metadatos.
        internal void BuscarLocal(string titulo, string artista)
        {
            string nombre = artista.Length == 0 || titulo.StartsWith(artista + " - ",
                StringComparison.OrdinalIgnoreCase) ? titulo : artista + " - " + titulo;
            if (nombre.Length == 0 || nombre.Length > 210 ||
                nombre.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || nombre.EndsWith(".")) return;
            string carpeta = Path.Combine(Programa.Directorio, "Covers");
            if (!Directory.Exists(carpeta)) carpeta = Path.Combine(Programa.Directorio, "Portadas");
            foreach (string ext in new [] { ".png", ".jpg", ".jpeg" })
            {
                try
                {
                    var f = new FileInfo(Path.Combine(carpeta, nombre + ext));
                    if (!f.Exists || f.Length < 1 || f.Length > 64L * 1024 * 1024 ||
                        (f.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    var antes = original;
                    ImagenDe(File.ReadAllBytes(f.FullName));
                    if (original != null && original != antes) local = true;
                }
                catch (Exception) { } // Si el archivo falla, sigue disponible la portada de Windows.
            }
        }

        // Se lee el flujo completo entregado por Windows.
        internal async Task<ImageSource> LeerPortada(IRandomAccessStreamReference referencia)
        {
            if (referencia == null) return null;
            using (var archivo = await Esperar(referencia.OpenReadAsync()))
            {
                ulong longitud = archivo.Size;
                if (longitud == 0 || longitud > 64UL * 1024 * 1024) return null;
                using (var lector = new DataReader(archivo.GetInputStreamAt(0)))
                {
                    byte[] bytes = new byte[(int)longitud];
                    byte[] bloque = bytes.Length <= 1048576 ? bytes : new byte[1048576];
                    int posicion = 0;
                    while (posicion < bytes.Length)
                    {
                        int cantidad = Math.Min(bloque.Length, bytes.Length - posicion);
                        uint leidos = await Esperar<uint>(lector.LoadAsync((uint)cantidad));
                        if (leidos == 0) return null;
                        if (leidos != bloque.Length) bloque = new byte[leidos];
                        lector.ReadBytes(bloque);
                        if (!ReferenceEquals(bytes, bloque))
                            System.Buffer.BlockCopy(bloque, 0, bytes, posicion, bloque.Length);
                        posicion += bloque.Length;
                    }
                    return ImagenDe(bytes);
                }
            }
        }

        // Windows puede devolver un objeto distinto con exactamente la misma foto.
        // Al reutilizar la imagen, la comprobación periódica no reinicia el fundido.
        internal ImageSource ImagenDe(byte[] bytes)
        {
            string nueva;
            using (var sha = SHA256.Create())
                nueva = Convert.ToBase64String(sha.ComputeHash(bytes));
            if (original != null && (nueva == original.Huella || nueva == descartada))
                return original.Preparar(Lado);
            var candidata = new Portada(bytes, nueva);
            // Tras un salto algunas apps vuelven a entregar la carátula anterior.
            // Admitir la correcta en cuanto llegue, aunque sea más pequeña.
            if (original == null || (original.Huella == huellaPrevia && !local && consultas <= 2) ||
                candidata.Resolucion > original.Resolucion ||
                (candidata.Resolucion == original.Resolucion && !local))
            {
                candidata.Preparar(Lado);
                local = false;
                original = candidata;
                descartada = null;
            }
            else descartada = nueva;
            return original.Preparar(Lado);
        }

        // Puente entre Windows Runtime y el compilador C# incluido con .NET Framework.
        private static async Task<T> Esperar<T>(IAsyncOperation<T> operacion)
        {
            var fin = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            operacion.Completed = (op, estado) =>
            {
                try { fin.TrySetResult(op.GetResults()); }
                catch (Exception e) { fin.TrySetException(e); }
            };
            if (await Task.WhenAny(fin.Task, Task.Delay(5000)) != fin.Task)
            {
                fin.TrySetCanceled();
                try { operacion.Cancel(); } catch (Exception) { }
                throw new TimeoutException("Windows no respondió a tiempo.");
            }
            return await fin.Task;
        }
    }
}
