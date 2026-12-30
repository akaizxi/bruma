using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace Bruma
{
    // Máscara de transición generada al crear la vista.
    internal sealed class Barrido
    {
        // El reloj de WPF debe animar la capa visible. Un Freezable separado
        // puede clonarse al iniciar el storyboard y perder su observador.
        private static readonly DependencyProperty ControlProperty = DependencyProperty.RegisterAttached(
            "Control", typeof(Barrido), typeof(Barrido), new PropertyMetadata(null));
        private static readonly DependencyProperty UmbralProperty = DependencyProperty.RegisterAttached(
            "Umbral", typeof(double), typeof(Barrido), new PropertyMetadata(1.0, AlCambiar));

        private static void AlCambiar(DependencyObject objeto, DependencyPropertyChangedEventArgs cambio)
        {
            var control = (Barrido)objeto.GetValue(ControlProperty);
            if (control != null) control.Dibujar((double)cambio.NewValue);
        }
        private readonly byte[] gradiente, alfa = new byte[256];
        private readonly int lado;
        private readonly byte[] datos;
        private readonly WriteableBitmap mascara;
        private FrameworkElement capa;
        private int indice = -1;

        internal Barrido()
        {
            lado=256;
            gradiente=new byte[lado*lado];
            datos=new byte[gradiente.Length*4];
            for(int y=0;y<lado;y++)for(int x=0;x<lado;x++){
                double onda=8*Math.Sin(.051*y)+3*Math.Cos(.092*x+.062*y);
                gradiente[y*lado+x]=(byte)Math.Max(0,Math.Min(255,.69*x+.31*y+onda));
            }
            mascara = new WriteableBitmap(lado, lado, 96, 96, PixelFormats.Pbgra32, null);
        }

        internal void Agregar(Storyboard animacion, FrameworkElement saliente)
        {
            capa = saliente;
            saliente.SetValue(ControlProperty, this);
            Dibujar(1);
            saliente.OpacityMask = new ImageBrush(mascara) { Stretch = Stretch.Fill };
            saliente.Opacity = 1;
            var barrido = new DoubleAnimation(1, 0, TimeSpan.FromSeconds(1.0 / 0.75));
            Storyboard.SetTarget(barrido, saliente);
            Storyboard.SetTargetProperty(barrido, new PropertyPath(UmbralProperty));
            animacion.Children.Add(barrido);
        }

        internal void Quitar()
        {
            if (capa == null) return;
            capa.ClearValue(ControlProperty);
            capa.Opacity = 0;
            capa.OpacityMask = null;
            capa = null;
            indice = -1;
        }

        private void Dibujar(double valor)
        {
            if (capa == null) return;
            int paso = (int)Math.Round(valor * 512);
            if (paso == indice) return;
            indice = paso;
            // Misma curva smoothstep y amplitud 0,05 de la escena. Solo
            // se actualiza el alfa durante el cambio, sin remuestrear las fotos.
            for (int i = 0; i < 256; i++)
            {
                double g = i / 255.0, a = Math.Max(0, g - 0.05), b = Math.Min(1, g + 0.05);
                double t = Math.Max(0, Math.Min(1, (valor - a) / (b - a)));
                alfa[i] = (byte)Math.Round(t * t * (3 - 2 * t) * 255);
            }
            for (int i = 0; i < gradiente.Length; i++)
                datos[4*i + 3] = alfa[gradiente[i]];
            mascara.WritePixels(new Int32Rect(0, 0, lado, lado), datos, lado * 4, 0);
        }
    }
}
