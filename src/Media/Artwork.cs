using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Bruma
{
    // El remuestreo se hace una vez, en segundo plano, al tamaño físico del widget.
    internal sealed class Portada
    {
        internal readonly string Huella;
        internal readonly int Resolucion, Ancho, Alto;
        private readonly BitmapSource fuente;
        private BitmapSource lista;

        internal Portada(byte[] bytes, string huella)
        {
            Huella = huella;
            int ancho, alto;
            using (var flujo = new MemoryStream(bytes, false))
            {
                var lector = BitmapDecoder.Create(flujo, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                var cuadro = lector.Frames[0];
                ancho = cuadro.PixelWidth;
                alto = cuadro.PixelHeight;
            }
            Ancho = ancho;
            Alto = alto;
            Resolucion = Math.Min(ancho, alto);
            if (Resolucion <= 0) throw new InvalidDataException();
            using (var flujo = new MemoryStream(bytes, false))
            {
                var imagen = new BitmapImage();
                imagen.BeginInit();
                imagen.CacheOption = BitmapCacheOption.OnLoad;
                if ((long)ancho * alto > 16777216L || Math.Max(ancho, alto) > 8192)
                {
                    if (ancho >= alto) imagen.DecodePixelWidth = 4096;
                    else imagen.DecodePixelHeight = 4096;
                }
                imagen.StreamSource = flujo;
                imagen.EndInit();
                imagen.Freeze();
                fuente = imagen;
            }
        }

        internal BitmapSource Preparar(int lado)
        {
            lado = Math.Max(1, Math.Min(1024, lado));
            if (lista != null && lista.PixelWidth == lado) return lista;
            int n = Math.Min(fuente.PixelWidth, fuente.PixelHeight);
            var centro = new Int32Rect((fuente.PixelWidth - n) / 2, (fuente.PixelHeight - n) / 2, n, n);
            BitmapSource recorte = new CroppedBitmap(fuente, centro);
            if (recorte.Format != PixelFormats.Pbgra32)
                recorte = new FormatConvertedBitmap(recorte, PixelFormats.Pbgra32, null, 0);
            var datos = new byte[4 * n * n];
            recorte.CopyPixels(datos, n * 4, 0);
            var salida = n == lado ? datos : Ajustar(datos, n, lado);
            lista = BitmapSource.Create(lado, lado, 96, 96, PixelFormats.Pbgra32, null, salida, lado * 4);
            lista.Freeze();
            return lista;
        }

        private static double Sinc(double x)
        {
            if (Math.Abs(x) < 1e-8) return 1;
            x *= Math.PI;
            return Math.Sin(x) / x;
        }

        private sealed class Filtro
        {
            internal int Inicio;
            internal float[] Pesos;
            internal Filtro(double centro, double radio, int n)
            {
                Inicio = Math.Max(0, (int)Math.Ceiling(centro - 3 * radio));
                int fin = Math.Min(n - 1, (int)Math.Floor(centro + 3 * radio));
                Pesos = new float[fin - Inicio + 1];
                double total = 0;
                for (int i = 0; i < Pesos.Length; i++)
                {
                    double x = (Inicio + i - centro) / radio;
                    double w = Sinc(x) * Sinc(x / 3);
                    Pesos[i] = (float)w;
                    total += w;
                }
                for (int i = 0; i < Pesos.Length; i++) Pesos[i] /= (float)total;
            }
        }

        private static byte Canal(float valor, int limite)
        {
            return (byte)Math.Min(limite, Math.Max(0, (int)(valor + 0.5f)));
        }

        // Lanczos de tres lóbulos. Se filtran por separado los dos ejes y el canal alfa.
        private static byte[] Ajustar(byte[] entrada, int n, int lado)
        {
            double factor = (double)n / lado;
            var filtros = new Filtro[lado];
            for (int i = 0; i < lado; i++)
                filtros[i] = new Filtro((i + 0.5) * factor - 0.5, Math.Max(1, factor), n);

            var filas = new float[n * lado * 4];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < lado; x++)
            {
                Filtro f = filtros[x];
                int pos = 4 * (y * n + f.Inicio);
                float b = 0, g = 0, r = 0, a = 0;
                foreach (float w in f.Pesos)
                {
                    b += w * entrada[pos++]; g += w * entrada[pos++];
                    r += w * entrada[pos++]; a += w * entrada[pos++];
                }
                int p = 4 * (y * lado + x);
                filas[p] = b; filas[p+1] = g; filas[p+2] = r; filas[p+3] = a;
            }
            var pixeles = new byte[lado * lado * 4];
            for (int y = 0; y < lado; y++)
            for (int x = 0; x < lado; x++)
            {
                Filtro f = filtros[y];
                int pos = 4 * (f.Inicio * lado + x);
                float b = 0, g = 0, r = 0, a = 0;
                foreach (float w in f.Pesos)
                {
                    b += w * filas[pos]; g += w * filas[pos+1];
                    r += w * filas[pos+2]; a += w * filas[pos+3];
                    pos += lado * 4;
                }
                int p = 4 * (y * lado + x);
                byte alpha = Canal(a, 255);
                pixeles[p] = Canal(b, alpha); pixeles[p+1] = Canal(g, alpha);
                pixeles[p+2] = Canal(r, alpha); pixeles[p+3] = alpha;
            }

            // Contraste local moderado para recuperar bordes al reducir carátulas.
            var salida = (byte[])pixeles.Clone();
            int paso = 4 * lado;
            for (int y = 1; y < lado - 1; y++)
            for (int x = 1; x < lado - 1; x++)
            {
                int p = 4 * (y * lado + x);
                if (pixeles[p+3] < 250) continue;
                for (int k = p; k < p + 3; k++)
                {
                    float vecinos = (pixeles[k-4]+pixeles[k+4]+pixeles[k-paso]+pixeles[k+paso]) * 0.25f;
                    float realce = Math.Max(-10f, Math.Min(10f, (pixeles[k] - vecinos) * 0.28f));
                    salida[k] = Canal(pixeles[k] + realce, pixeles[p+3]);
                }
            }
            return salida;
        }
    }
}
