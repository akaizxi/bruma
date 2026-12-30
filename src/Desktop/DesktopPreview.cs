using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;

namespace Bruma
{
    internal sealed class Escena : FrameworkElement
    {
        internal Perfil Perfil;

        const double W=480,H=270;

        static ImageSource disco;
        static Typeface ligera;
        static Brush B(string s){return UI.Color(s);}
        static Color C(string s){return D.C(s);}
        internal static ImageSource Disco {
            get{
                if(disco==null){
                    var arte=new DrawingGroup();
                    using(var g=arte.Open()){
                        g.DrawRectangle(new LinearGradientBrush(C("323258"),C("F4937E"),90),null,new Rect(0,0,100,100));
                        g.DrawEllipse(B("FFE2A3"),null,new Point(65,46),19,19);
                        g.DrawGeometry(B("694C78"),null,Geometry.Parse("M0 62 Q26 40 59 67 Q76 58 100 50 V100 H0Z"));
                        g.DrawGeometry(B("252C4F"),null,Geometry.Parse("M0 74 Q15 62 48 78 Q86 63 100 64 V100 H0Z"));
                        g.DrawGeometry(B("AC7295"),null,Geometry.Parse("M27 100 Q70 91 54 86 Q43 81 60 76 Q55 81 66 85 Q83 92 60 100Z"));
                    }
                    disco=new DrawingImage(arte);disco.Freeze();
                }
                return disco;
            }
        }
        static void Texto(DrawingContext d,string s,double x,double y,double tam,Brush b,bool derecha,bool fino)
        {
            if(ligera==null)ligera=new Typeface("Segoe UI Light");
            var t=new FormattedText(s,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,fino?ligera:new Typeface("Segoe UI"),tam,b,1.5);
            d.DrawText(t,new Point(derecha?x-t.Width:x,y));
        }
        static void MiniBarra(DrawingContext d,Perfil p){
            double y=248;
            d.PushOpacity(p.Opacidad/100.0);
            d.DrawRectangle(B(p.ColorReal),null,new Rect(0,y,W,22));d.Pop();
            d.DrawLine(new Pen(B("3CFFFFFF"),.8),new Point(0,y),new Point(W,y));
            double x=p.Opciones.Izquierda?11:181;
            for(int i=0;i<2;i++)for(int j=0;j<2;j++)d.DrawRectangle(B("50C3F2"),null,new Rect(x+i*5.7,254+j*5.7,5,5));
            x+=19;
            if(p.Opciones.Buscar){var pl=new Pen(Brushes.White,1.1);d.DrawEllipse(null,pl,new Point(x+4,258),4,4);d.DrawLine(pl,new Point(x+7,261),new Point(x+10,264));x+=19;}
            if(p.Opciones.Vista){d.DrawRoundedRectangle(B("70A3CB"),null,new Rect(x+3,257,9,7),1.5,1.5);d.DrawRoundedRectangle(B("EDFAFF"),null,new Rect(x,254,9,7),1.5,1.5);x+=19;}
            d.DrawRoundedRectangle(B("F5AC46"),null,new Rect(x,254,6,3),1,1);
            d.DrawRoundedRectangle(B("FFDC66"),null,new Rect(x,256,12,8),1.3,1.3);x+=20;
            d.DrawEllipse(B("2097ED"),null,new Point(x+5,259),5.7,5.7);
            d.DrawEllipse(B("4FD6AB"),null,new Point(x+6,257),4.9,3.6);
            d.DrawEllipse(B("0D5894"),null,new Point(x+7,259),3.1,2.3);x+=20;
            d.DrawEllipse(B("1BD462"),null,new Point(x+5,259),5.7,5.7);
            d.PushTransform(new TranslateTransform(x,255));
            for(int k=0;k<3;k++){d.DrawGeometry(null,new Pen(B("12342D"),1),Geometry.Parse("M1,2 Q5,1 9,3"));d.PushTransform(new TranslateTransform(.22,1.9));}
            for(int k=0;k<4;k++)d.Pop();x+=20;
            d.DrawRoundedRectangle(B("6579FF"),null,new Rect(x,254,11,10),3,3);
            d.DrawEllipse(Brushes.White,null,new Point(x+3.7,259),1.1,1.1);d.DrawEllipse(Brushes.White,null,new Point(x+7.2,259),1.1,1.1);
            d.DrawRoundedRectangle(B("8FD8FF"),null,new Rect(x+1,266,9,1.6),.8,.8);
            double izq=p.Clima?391:429;
            if(p.Musica){
                double a=izq-73;
                d.DrawImage(Disco,new Rect(a,252,13,13));Texto(d,"Dusk",a+17,251,6.2,Brushes.White,false,false);Texto(d,"Bruma",a+17,258.5,5.1,B("B9C3DD"),false,false);
                for(int i=0;i<3;i++)d.DrawRectangle(B("8BD9FD"),null,new Rect(a+53+i*2.4,i==1?255:257,1.2,i==1?8:4));
            }
            d.PushTransform(new TranslateTransform(izq-9,257));
            d.DrawGeometry(null,new Pen(Brushes.White,1),Geometry.Parse("M0,3 L3,0 6,3"));d.Pop();
            if(p.Clima){
                d.DrawRoundedRectangle(B("42B97A2E"),null,new Rect(396,251,38,16),4,4);
                Clima.Icono(d,Tiempo.Simular("sol"),404,259,.48,2);
                Texto(d,"26°C",431,254,7.8,Brushes.White,true,false);
            }
            Texto(d,p.Opciones.Segundos?"17:38:04":"17:38",471,251,6.5,Brushes.White,true,false);
            Texto(d,"22/12/2026",471,259,5.6,B("DDE3F0"),true,false);
            if(!p.Opciones.SinEsquina)d.DrawRectangle(B("50B8D4FF"),null,new Rect(475,251,.6,16));
            if(p.Opciones.Ocultar){d.DrawRoundedRectangle(B("909FB2C4"),null,new Rect(217,268,46,1),1,1);}
        }
        readonly int indice;
        internal Escena(Perfil p,int modulo){Perfil=p;indice=modulo;ClipToBounds=true;}
        protected override void OnRender(DrawingContext d){
            if(ActualWidth<1 || ActualHeight<1)return;
            double w=ActualWidth,h=ActualHeight;
            var area=new Rect(RenderSize);
            d.PushClip(new RectangleGeometry(area,12,12));
            var t=D.C(Perfil.TextoReal);
            bool claro=indice==1 && (t.R+t.G+t.B)<260;
            d.DrawRectangle(B(claro?"DCE5EE":"273443"),null,area);
            var puntos=B(claro?"200B2850":"1BD1E1F4");
            for(int x=11;x<w;x+=17)for(int y=11;y<h;y+=17)d.DrawEllipse(puntos,null,new Point(x,y),.8,.8);
            if(indice==2){
                var a=new DatosIsla(Perfil,true);a.Abierta=true;
                double k=Math.Min(Math.Min((w-16)/a.Ancho,(h-12)/a.Alto),Perfil.EscalaIsla/100.0);
                d.PushTransform(new MatrixTransform(k,0,0,k,w/2,(h-a.Alto*k)/2));
                new LienzoIsla(d,a).Dibujar(a.Ancho,a.Alto,a.Modo==3?28:18,1,0);d.Pop();
            }else if(indice==0){
                double k=w/480;
                d.PushTransform(new MatrixTransform(k,0,0,k,0,h/2-259*k));
                MiniBarra(d,Perfil);d.Pop();
            }else{
                double k=Math.Min(1.18,Perfil.Tamano/100.0);
                var b=B(Perfil.TextoReal);
                d.PushTransform(new MatrixTransform(k,0,0,k,w/2,(h-100*k)/2));
                d.PushOpacity(Perfil.OpacidadWidget/100.0);
                Texto(d,Perfil.SegundosWidget?"17:38:04":"17:38",Perfil.SoloHora?54:79,Perfil.SoloHora?24:0,30,b,true,true);
                if(!Perfil.SoloHora){
                    d.DrawImage(Disco,new Rect(25,38,54,54));Texto(d,"Dusk",10,44,21,b,true,true);Texto(d,"Bruma",10,70,15,b,true,true);
                }
                d.Pop();d.Pop();
            }
            d.Pop();
        }
    }
}
