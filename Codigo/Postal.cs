// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Bruma {
    internal sealed class Camara:FrameworkElement {
        internal Camara(){Width=23;Height=23;IsHitTestVisible=false;}
        protected override void OnRender(DrawingContext dc){
            var b=new Pincel(dc);
            b.Mover(11.5,11.5,.92);
            b.Forma("M-10 -5 H-6 L-4 -8 H4 L6 -5 H10 V8 H-10Z","FFF6DF","365B50",1.8);
            b.E(0,1,4.6,4.6,"669F91","365B50",1.6);
            b.E(1,-.1,1.3,1.3,"FFFCDD");b.E(7,-2,1,1,"BE5E43");b.Fin();
        }
    }
    internal static class Postal {
        static void Rotulo(DrawingContext dc,string s,double x,double y,double tam,string fuente,string color,double max){
            var letras=new FormattedText(s,CultureInfo.GetCultureInfo("es-AR"),FlowDirection.LeftToRight,
                new Typeface(new FontFamily(fuente),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),tam,Pincel.B(color),1);
            if(letras.Width>max)letras.SetFontSize(tam*max/letras.Width);
            dc.DrawText(letras,new Point(x,y));
        }
        internal static BitmapSource Crear(Paseo paseo,Mochi mochi,DateTime fecha){
            var perro=mochi.ParaFoto();var lienzo=new DrawingVisual();int destino=paseo.Lugar;
            using(var dc=lienzo.RenderOpen()){
                var b=new Pincel(dc);
                b.Caja(0,0,392,365,0,"FFFAEA");
                b.Mover(16,16);
                dc.PushClip(new RectangleGeometry(new Rect(0,0,360,268),2,2));
                paseo.Fondo(b,mochi.Tiempo);
                paseo.Sombra(b,180,233,1);
                b.Mover(84,59,.876);perro.Pintar(b,sombra:false);b.Fin();
                b.Fin();b.Fin();
                Rotulo(dc,mochi.Nombre+" · "+Paseo.Rutas[destino],19,297,19.5,"Georgia","2A493F",273);
                Rotulo(dc,fecha.ToString("d 'de' MMMM 'de' yyyy",CultureInfo.GetCultureInfo("es-AR")),20,328,11.9,"Segoe Print","856447",240);
                for(int i=0;i<3;i++)b.Forma(i==0?"M276 320 Q286 313 296 320 T314 320":i==1?"M276 325 Q286 318 296 325 T314 325":"M276 330 Q286 323 296 330 T314 330",null,"AD9580",1.1);
                b.Mover(344,323,1,10);SelloViaje.Forma(b,destino,true,1.21);b.Fin();
            }
            var imagen=new RenderTargetBitmap(1568,1460,384,384,PixelFormats.Pbgra32);
            imagen.Render(lienzo);imagen.Freeze();return imagen;
        }
        internal static void Guardar(Paseo escena,Mochi mochi){
            if((mochi.Casa.Datos.Sellos&(1<<escena.Lugar))==0)return;
            try{
                var ahora=DateTime.Now;
                var archivo=new SaveFileDialog{Title="Guardar una postal de Bruma",Filter="Imagen PNG|*.png",DefaultExt=".png",AddExtension=true,
                    FileName="Bruma - "+Paseo.Rutas[escena.Lugar]+" - "+ahora.ToString("yyyyMMdd-HHmmss")+".png",OverwritePrompt=true};
                var foto=Crear(escena,mochi,ahora);
                if(archivo.ShowDialog()!=true)return;
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(foto));
                using(var f=archivo.OpenFile())png.Save(f);
            }catch(Exception ex){MessageBox.Show("No se pudo guardar la postal.\n"+ex.Message,"Bruma",MessageBoxButton.OK,MessageBoxImage.Warning);}
        }
    }
}
