// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Linq;
namespace Bruma.Jardin {
 internal sealed class Bano:FrameworkElement {
    readonly Mochi m;
    static readonly Point[] zonas={new Point(150,84),new Point(180,76),new Point(210,84),new Point(145,113),new Point(177,107),new Point(210,113),new Point(153,141),new Point(182,138),new Point(207,142),new Point(162,169),new Point(196,169)};
    internal readonly bool[] burbujas=new bool[zonas.Length];
    internal int Fase,Cuantas;
    internal bool Arrastra;
    internal Point Punta;
    internal Action Cambio;
    internal int Porcentaje{get{return (int)Math.Round(100.0*Cuantas/zonas.Length);}}
    internal static Point Inicio(int n){return new Point(n==0?43:317,172);}
    internal Bano(Mochi amigo){
        m=amigo;Width=360;Height=268;ClipToBounds=true;Cursor=Cursors.Hand;
        MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
            var p=e.GetPosition(this);
            if(Empezar(p)){CaptureMouse();e.Handled=true;}
        };
        MouseMove+=delegate(object sender,MouseEventArgs e){if(Arrastra)Mover(e.GetPosition(this));};
        MouseLeftButtonUp+=delegate{Soltar();};
        LostMouseCapture+=delegate{Arrastra=false;InvalidateVisual();};
    }
    internal bool Empezar(Point pos){
        if(Fase>1||m.Casa.Dormido||(pos-Inicio(Fase)).Length>36)return false;
        Punta=pos;Arrastra=true;InvalidateVisual();return true;
    }
    internal void Soltar(){Arrastra=false;if(IsMouseCaptured)ReleaseMouseCapture();InvalidateVisual();}
    internal void Mover(Point pos){
        if(!Arrastra||Fase==2||m.Casa.Dormido)return;
        var anterior=Punta;Punta=pos;
        int n=Math.Max(1,Math.Min(100,(int)Math.Ceiling((pos-anterior).Length/7)));
        for(int j=1;j<=n;j++){
            Point p=anterior+(pos-anterior)*((double)j/n);
            for(int i=0;i<zonas.Length;i++){
                if(burbujas[i]!=(Fase==0)&&(zonas[i]-p).Length<29){
                    burbujas[i]=Fase==0;Cuantas++;
                }
            }
        }
        if(Cuantas==zonas.Length){
            Fase++;Soltar();
            if(Fase==2){m.Agua=m.Tiempo;m.Tocar();m.Casa.Banar();}
            else Cuantas=0;
        }
        if(Cambio!=null)Cambio();InvalidateVisual();
    }
    internal static void Herramienta(Pincel b,bool agua){
        if(agua){
            b.Forma("M1 -2 L14 -18 Q19 -22 23 -17 Q26 -14 20 -9 L6 4Z","89ADCA",Pincel.T,2.6);
            b.Forma("M-19 0 Q-20 -14 -6 -14 Q6 -14 6 0Z","DAEBF0",Pincel.T,2.7);
            b.Caja(-22,-2,31,6,3,"91B8D1",Pincel.T,2.7);
            for(int j=0;j<4;j++)b.Linea(-16+j*6,8,-19+j*8,15,"339ED5",2.6);
        }else{
            b.Caja(-21,-10,42,25,9,"E88D9A",Pincel.T,2.8);b.Caja(-21,-14,42,22,10,"FFC4CA",Pincel.T,2.7);
            b.E(0,-4,12,6,"FFA3AD","E7808B",1.5);
            b.Linea(-8,-5,4,-5,"FFEBD4",2.7);b.E(16,-14,6,6,"F0FDFF","7695A5",1.8);
            b.E(7,-21,3.5,3.5,"FBFFFF","7695A5",1.5);
        }
    }
    protected override void OnRender(DrawingContext dc){
        double t=m.Tiempo;
        var b=new Pincel(dc);
        b.Caja(0,0,360,268,0,"DAF2EF");
        for(int j=0;j<=8;j++){b.Linea(j*45,0,j*45,268,"FFFDF4",2.6);b.Linea(0,j*45,360,j*45,"FFFDF4",2.6);}
        b.Caja(19,19,67,75,16,"FFF4D2","7FA7A0",2.6);
        b.Caja(25,25,55,62,11,"96D8E9");
        b.E(61,46,12,12,"FFDE87");b.Linea(52,20,52,92,"FFF5D9",5);b.Linea(23,56,81,56,"FFF5D9",5);
        b.Caja(268,31,18,36,6,"FFAA94","775049",2);b.Caja(273,26,8,6,2,"FDF7E8","775049",2);
        b.Caja(297,42,32,24,7,"F6D48A","775049",2);b.Caja(296,40,34,7,3,"FEFAF2","775049",2);
        b.Caja(254,65,89,8,3,"DAA37D","775049",2);
        b.Caja(0,224,360,44,0,"F5D2AE");
        b.E(180,243,122,12,"2F75553B");
        b.Caja(85,158,190,63,29,"B9DCE2","6A5048",3.5);
        var vestir=new[]{-1,-1,-1,-1,m.Animal};
        int frame=(int)(t*12)%12;
        double amount=Arrastra?1:Fase==2?1-Descanso.S(t-m.Agua,.55,1.2):0;
        Pose pose=Pose.Mezclar(Baile.Quieto,Pose.Wash(frame,Fase!=0),amount);
        b.Mover(70,7);m.Pintar(b,pose,vestir,false);b.Fin();
        if(Fase==2&&amount>0){
            b.Alfa(amount);
            for(int j=0;j<6;j++){
                int side=(j%2==0)?-1:1;
                double u=Descanso.S(t-m.Agua,j*.04,.57+j*.04);
                b.E(180+side*(40+50*u),113-36*Math.Sin(u*Math.PI)+15*(j/2),3.5,4.8,"98D4EB","5597AB",1.5);
            }
            b.Fin();
        }
        b.Caja(84,185,192,56,28,"FDF9EE","5B4840",3.7);
        b.Caja(74,182,212,15,7,"FFFDF4","5B4840",3.6);
        b.Mover(180,218,.63);b.Corazon(0,0,1.4,"EF9593");b.Fin();
        for(int j=0;j<zonas.Length;j++){
            var p=zonas[j];
            if(burbujas[j]){
                b.Mover(p.X,p.Y+1.5*Math.Sin(j+t*3),1);
                b.E(0,0,17,14,"E7FBFF","76ACBF",1.2);b.E(-7,-7,10,9,"F5FEFF");b.E(7,-9,8,8,"F3FFFF");
                b.E(-9,-9,3.5,3.5,"FFFFFF");b.E(5,6,5,4.5,"C1E9F6");b.Fin();
            }else if(Fase==0&&Cuantas>0){b.E(p.X,p.Y,3.6,3.6,"F4CF7A","96683C",1.3);}
        }
        for(int j=0;j<2;j++){
            Point sitio=Inicio(j);bool activo=Fase==j;
            b.E(sitio.X,sitio.Y,30,30,activo?"FFFFF3":"DCF0EB",activo?"397B6E":"A2C6B7",2.5);
            var h=activo&&Arrastra?Punta:sitio;
            if(activo&&Arrastra&&j==1){
                for(int r=0;r<6;r++){double k=(t*2.7+r*.34)%1;b.Linea(h.X-11+r*5,h.Y-22+k*32,h.X-14+r*6,h.Y-13+k*32,"329BD6",3);}
                h.Y-=38;h.X+=6;
            }
            b.Alfa(activo?1:.48);b.Mover(h.X,h.Y,1,j==0?-12:0);Herramienta(b,j==1);b.Fin();b.Fin();
        }
        if(Fase==2)for(int i=0;i<6;i++)b.Luz(i%2==0?105:246,46+21*i,.76+.25*Math.Cos(i+t*4),"FFBE56");
    }
 }
}