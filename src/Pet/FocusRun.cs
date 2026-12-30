// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Globalization;

namespace Bruma.Jardin {
    internal sealed class CarreraFoco : FrameworkElement {
        internal double T;
        internal bool Izquierda,Suave;
        readonly Mochi amigo;
        internal CarreraFoco(Mochi m){amigo=m;Width=314;Height=188;IsHitTestVisible=false;}
        internal static double Fase(double s){
            s=Math.Max(0,Math.Min(1,s));return s*s*(3-2*s);
        }
        internal static double Avance(double t){
            return Fase(t/1.16)-Fase((t-2.16)/.76);
        }
        internal static double Saltar(double t,bool suave){
            if(suave)return 0;
            return 52*(Fase((t-1.19)/.31)-Fase((t-1.54)/.37));
        }
        internal static string Frase(int especie,bool suave){
            if(suave)return "¿Volvemos a lo nuestro?";
            switch(especie){
                case 32:return "¡Saltemos la distracción!";
                case 33:return "¡Eso puede esperar!";
                case 34:return "¡Miau! A concentrarse.";
                case 35:return "¡Te vi! Volvé a lo tuyo.";
                default:return "¡Ey! Nada de distraerse.";
            }
        }
        // El brazo va hacia el botón mientras se frunce el ceño.
        static Pose Gesto(int id,double u){
            var p=Baile.Quieto;
            var brazo=id==33?Pose.P(120,95,135,99,128,116,95,122,90,109,116,103):
                Pose.P(120,95,136,99,150,81,158,68,149,62,122,90);
            var iz=id==33?Pose.P(61,97,49,104,56,121,93,128,100,117,70,108):p.brazoI;
            return Pose.Mezclar(p,new Pose(p.cabeza,p.cara,p.izq,p.der,p.cuerpo,iz,brazo,p.cola.X,p.cola.Y),u);
        }
        protected override void OnRender(DrawingContext dc){
            Pincel b=new Pincel(dc);
            double av=Avance(T),vel=Fase(Math.Min(av,1-av)*10);
            double golpe=Fase((T-1.17)/.33)-Fase((T-1.78)/.36);
            int id=amigo.Animal;
            double dir=T<2.16?1:-1;
            var pose=Pose.Mezclar(Gesto(id,golpe),Carrera.Frente(Carrera.Zancada(T,340),(int)(dir*(Izquierda?-1:1))),vel);
            var ropa=amigo.Casa.Datos.Puestos;
            double k=.704,escala=Mochi.EscalaDe(ropa)*k;
            double cx=235,cy=175;
            if(id==32)cy-=Math.Abs(Math.Sin(T*13))*golpe*10;
            b.Mover(cx-110*k,cy-199*k,k);amigo.Pintar(b,pose,ropa,false);b.Fin();
            if(golpe>0){
                b.Alfa(golpe);
                b.Mover(cx-88.5*escala,cy-160*escala,escala);
                if(!Suave){
                    b.Linea(64,60,78,65,"30222D",4.3);
                    b.Linea(114,59,101,64,"30222D",4.3);
                }
                b.Fin();
                if(id!=33&&!Suave){
                    b.Mover(cx+71,cy-84,.79);
                    b.Forma("M-12 -8 L-6 -2 M0 -14 V-6 M12 -8 L6 -2",null,"D5553D",4);b.Fin();
                }
                b.Fin();
            }
            double a=Fase((T-.92)/.23)-Fase((T-2.04)/.18);
            if(a>0){
                b.Alfa(a);
                b.Mover(7,48-12*a+Saltar(T,Suave));
                b.Caja(0,3,179,44,17,"38322A27");
                b.Caja(0,0,179,44,17,"FFFAEA","5B493F",2);
                b.Forma("M147 43 Q153 53 170 54 L164 42","FFFAEA","5B493F",2);
                var text=new FormattedText(Idioma.T(Frase(id,Suave)),CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,
                    new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal),13.3,Pincel.B("413530"),1);
                if(text.Width>167)text.SetFontSize(13.3*167/text.Width);
                dc.DrawText(text,new Point((179-text.Width)/2,(44-text.Height)/2));
                b.Fin();b.Fin();
            }
        }
    }
    internal sealed class AvisoFoco:Window{
        readonly CarreraFoco dibujo;
        IntPtr h;
        [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int Estilo(IntPtr h,int indice,int valor);
        internal AvisoFoco(Mochi m){
            Title="Bruma · Aviso";Width=314;Height=188;ShowInTaskbar=false;
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;
            Background=Brushes.Transparent;ShowActivated=false;Topmost=true;IsHitTestVisible=false;
            dibujo=new CarreraFoco(m);Content=dibujo;
            Left=-3000;Top=-3000;
            SourceInitialized+=delegate{
                h=new WindowInteropHelper(this).Handle;
                Estilo(h,-20,Win.GetWindowLong(h,-20)|0x08000000|0x80|0x20);
            };
        }
        internal void Mover(double t,Caja destino,Point desde,bool suave){
            if(!IsVisible)Show();
            var d=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
            var pantalla=System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(destino.R-34,destino.Y+24)).Bounds;
            double finX=Math.Min(pantalla.Right-80*d.M11,destino.R-80*d.M11);
            double finY=Math.Max(pantalla.Top+155*d.M22,destino.Y+160*d.M22);
            double a=CarreraFoco.Avance(t);
            double x=desde.X+(finX-desde.X)*a-235*d.M11;
            double y=desde.Y+(finY-desde.Y)*a-(175+Math.Sin(Math.PI*a)*42+CarreraFoco.Saltar(t,suave))*d.M22;
            dibujo.Izquierda=desde.X>finX;dibujo.T=t;dibujo.Suave=suave;
            Win.SetWindowPos(h,new IntPtr(-1),(int)Math.Round(x),(int)Math.Round(y),0,0,0x11);
            dibujo.InvalidateVisual();
        }
    }

}
