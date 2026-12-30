// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Automation;
namespace Bruma.Jardin {
 internal sealed class Arte:FrameworkElement{
    readonly Action<Pincel> pintar;
    internal Arte(double ancho,double alto,Action<Pincel> dibujo){Width=ancho;Height=alto;pintar=dibujo;IsHitTestVisible=false;}
    protected override void OnRender(DrawingContext d){var b=new Pincel(d);b.Mover(Width/2,Height/2);pintar(b);b.Fin();}
 }
 internal static class U{
    internal const string Tinta="343331",Sec="756450",Verde="266659",Menta="E0EEDD",Papel="FFFCF2",Durazno="F7D7BC",Fondo="FAF2E2";
    internal static Brush B(string color){return Pincel.B(color);}
    internal static TextBlock Texto(string s,double tam=14,string color=Tinta,bool fuerte=false,bool centro=false,bool serif=false){
        return new TextBlock{Text=Idioma.T(s),FontFamily=new FontFamily(serif?"Georgia":"Segoe UI"),Foreground=B(color),FontSize=tam,
            FontWeight=fuerte?(serif?FontWeights.Bold:FontWeights.SemiBold):FontWeights.Normal,
            VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap,
            TextAlignment=centro?TextAlignment.Center:TextAlignment.Left};
    }
    internal static StackPanel Pila(params UIElement[] piezas){var p=new StackPanel();foreach(var e in piezas)p.Children.Add(e);return p;}
    internal static StackPanel Fila(params UIElement[] piezas){var p=Pila(piezas);p.Orientation=Orientation.Horizontal;return p;}
    internal static T Margen<T>(T e,double l,double u=0,double r=0,double d=0)where T:FrameworkElement{e.Margin=new Thickness(l,u,r,d);return e;}
    internal static Border Caja(UIElement e,string tono,int radio=15,double pad=0,string borde=null){
        return new Border{Child=e,CornerRadius=new CornerRadius(radio),Padding=new Thickness(pad),Background=B(tono),BorderThickness=new Thickness(borde==null?0:1),BorderBrush=B(borde)};
    }
    internal static Border Pulso(UIElement e,string titulo,Action a,string tono=Verde,string sobre="367E6D",int radio=12,double pad=0){
        var b=Caja(e,tono,radio,pad);
        b.Cursor=Cursors.Hand;b.Focusable=true;AutomationProperties.SetName(b,Idioma.T(titulo));
        b.MouseEnter+=delegate{b.Background=B(sobre);};b.MouseLeave+=delegate{b.Background=B(tono);};
        b.MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs x){x.Handled=true;if(b.IsEnabled&&b.IsMouseOver)a();};
        b.KeyDown+=delegate(object o,KeyEventArgs x){if(x.Key==Key.Enter||x.Key==Key.Space){x.Handled=true;if(!x.IsRepeat)a();}};
        b.GotKeyboardFocus+=delegate{b.Background=B(sobre);};b.LostKeyboardFocus+=delegate{b.Background=B(tono);};return b;
    }
    internal static Border Boton(string s,Action a,bool elegido=true,double alto=39,double tam=14){
        var boton=Pulso(Texto(s,tam,elegido?Papel:Verde,true,true),s,a,elegido?Verde:Menta,elegido?"347A66":"C9E2C9");
        boton.Height=alto;return boton;
    }
    internal static Grid Repartir(int n,params FrameworkElement[] items){
        var g=new Grid();
        for(int i=0;i<n;i++)g.ColumnDefinitions.Add(new ColumnDefinition());
        for(int i=0;i<items.Length;i++){
            if(i%n==0)g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            var f=items[i];Grid.SetRow(f,i/n);Grid.SetColumn(f,i%n);f.Margin=new Thickness(i%n==0?0:4,0,i%n==n-1?0:4,8);g.Children.Add(f);
        }return g;
    }
    internal static Arte Dibujo(int id,double w,double h,double s=1){return new Arte(w,h,b=>{b.Mover(0,0,s);Sastreria.Icono(b,id);b.Fin();});}
    internal static Arte Simbolo(int id,double lado=34){
        return new Arte(lado,lado,b=>{
            const string t="503D37",y="FBC45E",r="F38B8A",a="82C6A9",w="FFF8E5";
            b.Mover(0,0,lado/44);
            switch(id){
            case 0:
                b.Caja(-16,-11,32,26,5,"E9C58F",t,2.7);b.Caja(-19,-15,38,11,4,"F2D6A0",t,2.7);b.Corazon(0,3,.66,r);break;
            case 1:
                b.E(-7,-6,6,6,"935438",t,2.6);b.E(2,-10,6,6,"C27C48",t,2.6);b.E(11,-6,5,5,"915138",t,2.6);
                b.Forma("M-14 -4 H14 L19 11 Q17 15 12 15 H-13 Q-19 14 -19 11Z",r,t,2.8);b.Caja(-17,-6,34,6,3,w,t,2.5);b.E(0,7,4,3,w);break;
            case 2:b.Mover(0,2,.8);Bano.Herramienta(b,false);b.Fin();break;
            case 3:
                b.Forma("M-15 -17 L13 -17 L17 16 L-13 18Z","B0A3DA",t,2.8);b.Linea(-14,-11,14,-12,t,2.1);b.Linea(-12,12,16,10,t,2.1);b.E(1,0,8,8,w,t,2.1);b.Luz(1,0,.66,y);break;
            case 4:
                b.Forma("M-8 -15 Q0 -5 8 -15 L19 -8 L14 1 L10 -1 L11 14 H-11 L-10 -1 L-14 1 L-19 -8Z",a,t,2.8);b.Corazon(0,2,.6,w);break;
            case 5:
                b.Forma("M4 -17 C-5 -5 7 9 18 3 A17 17 0 1 1 4 -17Z",y,t,2.8);b.Luz(12,-9,.76,"A483C5");break;
            case 6:
                b.Forma("M-11 -9 H-17 Q-19 1 -9 2 M10 -9 H17 Q20 1 9 2",null,t,3);
                b.Linea(0,4,0,12,t,3);b.Caja(-10,11,20,5,2,"D39B65",t,2);
                b.Forma("M-12 -14 H12 Q13 6 0 8 Q-13 6 -12 -14Z",y,t,2.7);b.Luz(0,-4,.58,w);break;
            case 7:
                b.E(-8,-11,8,8,r,t,2.8);b.E(8,-11,8,8,r,t,2.8);b.E(0,1,15,15,w,t,2.7);
                b.Forma("M0 -8 V1 L7 5 M-8 13 L-11 18 M8 13 L11 18",null,t,2.8);break;
            case 8:b.Mover(0,0,.56);b.Accesorio(13);b.Fin();break;
            case 10:
      b.Forma("M-10 -13 Q-17 -13 -20 7 Q-22 20 -12 14 L-7 8 H7 L12 14 Q22 20 20 7 Q17 -13 10 -13Z","9FADFA",t,2.8);
      b.Linea(-13,-2,-5,-2,t,3);b.Linea(-9,-6,-9,2,t,3);b.E(7,0,2.6,2.6,y,t,1);b.E(12,-5,2.5,2.5,r,t,1);break;
     case 9:
                b.E(0,8,11,8,"356759");for(int j=0;j<4;j++)b.E(-14+j*9,-5-(j==1||j==2?6:0),4,5,"356759");break;
            }
            b.Fin();
        });
    }
 }
}