using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using System.Globalization;
using System.Threading;

namespace Bruma
{
    internal sealed class Vista
    {
        internal readonly StackPanel Panel = (StackPanel)Programa.Recurso("Widget.xaml");
        internal readonly TextBlock Hora, Titulo, Artista;
        internal readonly Image Portada;
        internal Pista Actual { get; private set; }
        internal Storyboard entrada;
        private readonly FrameworkElement reproduccion, cuadro, saliente, entrante, textoNuevo, textoAnterior;
        private readonly Image anterior;
        private readonly TextBlock tituloAnterior, artistaAnterior;
        private readonly FrameworkElement nota, notaAnterior;
        private readonly TranslateTransform ajuste = new TranslateTransform();
        private readonly Barrido barrido = new Barrido();
        private double escala = 1;

        internal Vista()
        {
            Hora = (TextBlock)Panel.FindName("Hora");
            Titulo = (TextBlock)Panel.FindName("Titulo");
            Artista = (TextBlock)Panel.FindName("Artista");
            Portada = (Image)Panel.FindName("Portada");
            anterior = (Image)Panel.FindName("Anterior");
            tituloAnterior = (TextBlock)Panel.FindName("TituloAnterior");
            artistaAnterior = (TextBlock)Panel.FindName("ArtistaAnterior");
            reproduccion = Buscar("Reproduccion");
            cuadro = Buscar("Cuadro");
            saliente = Buscar("Saliente");
            entrante = Buscar("Entrante");
            textoNuevo = Buscar("TextoNuevo");
            textoAnterior = Buscar("TextoAnterior");
            nota = Buscar("SinPortada");
            notaAnterior = Buscar("NotaAnterior");
            TextElement.SetFontFamily(Panel,new FontFamily("Segoe UI Light"));
            cuadro.RenderTransform = ajuste;
            Panel.LayoutUpdated += Alinear;
            Reloj(DateTime.Now);
            Tema(false, 1);
        }

        private FrameworkElement Buscar(string nombre)
        {
            return (FrameworkElement)Panel.FindName(nombre);
        }

        private double Factor
        {
            get
            {
                var origen = PresentationSource.FromVisual(Panel);
                double dpi = origen != null && origen.CompositionTarget != null ?
                    origen.CompositionTarget.TransformToDevice.M11 : 1;
                return escala * dpi;
            }
        }

        internal int Pixeles
        {
            get
            {
                const double ancho = 78;
                return (int)Math.Max(1, Math.Round(ancho * Factor));
            }
        }

        private void Alinear(object sender, EventArgs args)
        {
            // Al 125 % o 150 % la esquina del cuadro puede caer entre dos píxeles.
            if (cuadro.ActualWidth == 0 || reproduccion.Visibility != Visibility.Visible) return;
            double factor = Factor;
            double tam = Pixeles / factor;
            if (Math.Abs(cuadro.Width - tam) > 0.0001)
            {
                cuadro.Width = cuadro.Height = tam;
                return;
            }
            Point esquina = cuadro.TranslatePoint(new Point(), Panel);
            double dx = Math.Round(esquina.X * factor) / factor - esquina.X;
            double dy = Math.Round(esquina.Y * factor) / factor - esquina.Y;
            if (Math.Abs(dx) > 0.0001) ajuste.X += dx;
            if (Math.Abs(dy) > 0.0001) ajuste.Y += dy;
        }

        internal bool Animaciones=true,Segundos;
        internal void AlinearIzquierda(bool izq){
            foreach(var a in new[]{Hora,Titulo,Artista,tituloAnterior,artistaAnterior}){
                a.HorizontalAlignment=izq?HorizontalAlignment.Left:HorizontalAlignment.Right;
                a.TextAlignment=izq?TextAlignment.Left:TextAlignment.Right;
            }
            ((FrameworkElement)cuadro.Parent).HorizontalAlignment=izq?HorizontalAlignment.Left:HorizontalAlignment.Right;
        }
        internal void Reloj(DateTime ahora)
        {
            string hora = ahora.ToString(Segundos?"HH:mm:ss":"HH:mm", CultureInfo.InvariantCulture);
            if (Hora.Text != hora) Hora.Text = hora;
        }

        internal void Tema(bool oscuro, double factor)
        {
            escala = factor;
            Panel.LayoutTransform = new ScaleTransform(escala, escala);
            TextElement.SetForeground(Panel, new SolidColorBrush(
                oscuro ? Color.FromRgb(13, 28, 50) : Color.FromRgb(173, 224, 255)));
        }

        internal void Mostrar(Pista pista)
        {
            var previa = Actual;
            if (pista == null)
            {
                if (previa == null) return;
                Detener();
                reproduccion.Visibility = Visibility.Collapsed;
                Portada.Source = null;
                cuadro.ToolTip = null;
                Titulo.Text = Artista.Text = "";
                Titulo.ToolTip = Artista.ToolTip = null;
                Actual = null;
                return;
            }

            bool nueva = previa == null || previa.Clave != pista.Clave ||
                         previa.Titulo != pista.Titulo || previa.Artista != pista.Artista;
            bool cambiaFoto = previa == null || !ReferenceEquals(previa.Portada, pista.Portada);
            if (!nueva && !cambiaFoto) return;
            Actual = pista;
            cuadro.ToolTip = pista.Detalle;

            if (!nueva && (entrada != null || (previa.Huella != null && previa.Huella == pista.Huella)))
            {
                // Una versión más nítida de la misma pista no interrumpe el movimiento.
                Portada.Source = pista.Portada;
                nota.Visibility = pista.Portada == null ? Visibility.Visible : Visibility.Collapsed;
                return;
            }

            Detener();
            reproduccion.Visibility = Visibility.Visible;
            if (previa != null)
            {
                anterior.Source = previa.Portada;
                notaAnterior.Visibility = previa.Portada == null ? Visibility.Visible : Visibility.Collapsed;
                if (nueva)
                {
                    tituloAnterior.Text = previa.Titulo;
                    artistaAnterior.Text = previa.Artista;
                    artistaAnterior.Visibility = previa.Artista == "" ? Visibility.Collapsed : Visibility.Visible;
                    textoAnterior.Visibility = Visibility.Visible;
                }
            }
            Portada.Source = pista.Portada;
            nota.Visibility = pista.Portada == null ? Visibility.Visible : Visibility.Collapsed;
            Titulo.Text = pista.Titulo;
            Artista.Text = pista.Artista;
            Titulo.ToolTip = pista.Titulo;
            Artista.ToolTip = pista.Artista;
            Artista.Visibility = pista.Artista == "" ? Visibility.Collapsed : Visibility.Visible;
            bool mismaFoto = previa != null && (ReferenceEquals(previa.Portada, pista.Portada) ||
                (pista.Huella != null && previa.Huella == pista.Huella));
            if(Animaciones)Transicion(previa != null, nueva, mismaFoto);else LimpiarAnterior();
        }

        private void Detener()
        {
            barrido.Quitar();
            if (entrada != null) entrada.Remove(Panel);
            entrada = null;
            LimpiarAnterior();
        }

        private void LimpiarAnterior()
        {
            anterior.Source = null;
            notaAnterior.Visibility = Visibility.Collapsed;
            textoAnterior.Visibility = Visibility.Collapsed;
            tituloAnterior.Text = artistaAnterior.Text = "";
        }

        private void Animar(FrameworkElement capa, bool mover, double desde, double hasta,
                            int demora, int duracion, EasingMode modo)
        {
            var cambio = new DoubleAnimation(desde, hasta, TimeSpan.FromMilliseconds(duracion))
            {
                BeginTime = TimeSpan.FromMilliseconds(demora),
                EasingFunction = new SineEase { EasingMode = modo }
            };
            Storyboard.SetTarget(cambio, capa);
            Storyboard.SetTargetProperty(cambio, mover
                ? new PropertyPath("(0).(1)", UIElement.RenderTransformProperty, TranslateTransform.YProperty)
                : new PropertyPath(UIElement.OpacityProperty));
            entrada.Children.Add(cambio);
        }

        private void Transicion(bool hayAnterior, bool nueva, bool mismaFoto)
        {
            entrada = new Storyboard { FillBehavior = FillBehavior.Stop };
            var esta = entrada;
            if (hayAnterior)
            {
                barrido.Agregar(entrada, saliente);
                // Si no cambia la foto, la atenuación hace visible el paso de tema.
                if (mismaFoto)
                    Animar(entrante, false, 0.42, 1, 0, 1320, EasingMode.EaseIn);
            }
            else
            {
                Animar(entrante, true, 12, 0, 0, 650, EasingMode.EaseOut);
                Animar(entrante, false, 0, 1, 0, 500, EasingMode.EaseInOut);
            }

            if (nueva)
            {
                if (hayAnterior)
                {
                    Animar(textoAnterior, false, 1, 0, 0, 365, EasingMode.EaseInOut);
                    Animar(textoAnterior, true, 0, -10, 0, 420, EasingMode.EaseIn);
                }
                int demora = hayAnterior ? 470 : 70;
                // Mantener la capa oculta antes del primer fotograma de entrada.
                var revelar = new DoubleAnimationUsingKeyFrames();
                revelar.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                revelar.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(demora))));
                revelar.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(demora + 485)),
                                      new SineEase { EasingMode = EasingMode.EaseInOut }));
                Storyboard.SetTarget(revelar, textoNuevo);
                Storyboard.SetTargetProperty(revelar, new PropertyPath(UIElement.OpacityProperty));
                entrada.Children.Add(revelar);
                Animar(textoNuevo, true, 12, 0, demora, 535, EasingMode.EaseOut);
            }

            esta.Completed += (s, e) =>
            {
                if (entrada == esta) Detener();
            };
            // Iniciar en el siguiente fotograma. El último puede ser de hace minutos
            // si el escritorio estuvo quieto durante toda la canción.
            esta.Begin(Panel, HandoffBehavior.SnapshotAndReplace, true);
        }
    }

}
