using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Media.Animation;
using System.Collections.Generic;
using Forma=System.Windows.Shapes.Path;

namespace Bruma
{
    internal static class D
    {
        internal static Brush B(string s){return UI.Color(s);}
        internal static Color C(string s){return ((SolidColorBrush)UI.Color(s)).Color;}
        internal static readonly Brush Blanco=B("F1F5FC"),Sec=B("A1ADBD"),Tenue=B("8796AA"),Azul=B("86CCFF"),
            Linea=B("2B323F"),Panel=B("171E29"),Base=B("10161F"),Campo=B("222A36"),Suave=B("283340");
        internal static TextBlock Texto(string s,double tam=13,Brush color=null,bool fuerte=false)
        {
            var t=UI.Texto(Idioma.T(s),tam,color??Blanco,fuerte);
            t.FontFamily=new FontFamily("Segoe UI");return t;
        }
        internal static StackPanel Fila(){return new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};}
        internal static void Add(DockPanel padre,FrameworkElement el,Dock lado){
            DockPanel.SetDock(el,lado);padre.Children.Add(el);
        }
        internal static void Col(Grid grid,FrameworkElement el,int columna){
            Grid.SetColumn(el,columna);grid.Children.Add(el);
        }
        internal static void Row(Grid grid,FrameworkElement el,int fila){
            Grid.SetRow(el,fila);grid.Children.Add(el);
        }
        internal static Grid Filas(params double[] hs){
            var g=new Grid();foreach(double n in hs)g.RowDefinitions.Add(new RowDefinition{Height=n<0?new GridLength(1,GridUnitType.Star):new GridLength(n)});return g;
        }
        internal static Border LineaH(){return new Border{Background=Linea,Height=1};}
        internal static FrameworkElement Icono(string forma,double tam,Brush tono=null)
        {
            var color=tono??Sec;
            string dato="M5,12 H19 M12,5 V19";
            bool rellenar=false;
            switch(forma){
                case "plus":break;
                case "huella":dato="M12 10 C9 10 8 13 6 15 C3 18 6 22 9 21 L12 20 15 21 C19 22 21 18 18 15 C16 13 15 10 12 10 Z M2 10 A2 2.6 0 1 1 6 10 A2 2.6 0 1 1 2 10 M7 5.5 A2 2.8 0 1 1 11 5.5 A2 2.8 0 1 1 7 5.5 M13 5.5 A2 2.8 0 1 1 17 5.5 A2 2.8 0 1 1 13 5.5 M18 10 A2 2.6 0 1 1 22 10 A2 2.6 0 1 1 18 10";rellenar=true;break;
                case "wifi":dato="M2 8 Q12 -0.5 22 8 M5 12 Q12 5.5 19 12 M8 16 Q12 12 16 16 M12 19 H12.2";break;
                case "pulso":dato="M2 12 H6 L9 4 14 20 17 12 H22";break;
                case "carga":dato="M4 6.5 H17 Q19 6.5 19 9 V15 Q19 17.5 17 17.5 H4 Q2 17.5 2 15 V9 Q2 6.5 4 6.5 Z M22 10 V14 M6 10 V14 M10 10 V14";break;
                case "infoBT":dato="M12 2 A10 10 0 1 0 12 22 A10 10 0 1 0 12 2 M12 11 V16 M12 7.4 V7.5";break;
                case "audioBT":dato="M3 14 V11 A9 9 0 0 1 21 11 V14 M3 13 Q3 12 5 12 H6 Q8 12 8 14 V19 Q8 21 6 21 H5 Q3 21 3 19 Z M21 13 Q21 12 19 12 H18 Q16 12 16 14 V19 Q16 21 18 21 H19 Q21 21 21 19 Z";break;
                case "mouseBT":dato="M5 9 A7 7 0 0 1 19 9 V15 A7 7 0 0 1 5 15 Z M12 6 V10";break;
                case "mandoBT":dato="M7 6 H17 C21 6 23 18 21 19 C19 21 17 17 15 16 H9 C7 17 5 21 3 19 C1 18 3 6 7 6 Z M5.5 11 H9.5 M7.5 9 V13 M15 11.5 H15.4 M18 9.5 H18.4";break;
                case "teclasBT":dato="M2 6 H22 V18 H2Z M6 10 H7 M11 10 H12 M16 10 H17 M7 14 H17";break;
                case "bluetoothBT":dato="M5 7 L18 17 12 22 12 2 18 7 5 17";break;
                case "abajoBT":dato="M12 3 V20 M5 13 L12 20 19 13";break;
                case "arribaBT":dato="M12 21 V4 M5 11 L12 4 19 11";break;
                case "pantalla":dato="M3 4 H21 V17 H3Z M12 17 V21 M8 21 H16";break;
                case "notas":dato="M6,3 H18 Q21,3 21,6 V18 Q21,21 18,21 H6 Q3,21 3,18 V6 Q3,3 6,3Z M3,8 H21 M7,12 H17 M7,16 H13";break;
                case "regresar":dato="M15,5 L8,12 15,19";break;
                case "escribir":dato="M12,4 H5 Q3,4 3,6 V19 Q3,21 5,21 H18 Q20,21 20,19 V12 M10,14 L11,10 19,2 Q20,1 22,4 L14,13 Z M17.5,3.5 L20.5,6.5";break;
                case "agregar":dato="M12,2.5 A9.5,9.5 0 1 1 12,21.5 A9.5,9.5 0 1 1 12,2.5 M7,12 H17 M12,7 V17";break;
                case "borrar":dato="M3,6 H21 M9,6 V3 H15 V6 M5,6 L6,21 H18 L19,6 M10,10 V17 M14,10 V17";break;
                case "buscar":dato="M17,10 A7,7 0 1 0 3,10 A7,7 0 1 0 17,10 M15,15 L21,21";break;
                case "ok":dato="M4,12 L9,17 20,6";break;
                case "max":dato="M5 5 H19 V19 H5 Z";break;
                case "min":dato="M5 12 H19";break;
                case "x":dato="M5,5 L19,19 M19,5 L5,19";break;
                case "volver":dato="M10,5 L3,12 10,19 M4,12 H21";break;
                case "desplegar":dato="M6,9 L12,15 18,9";break;
                case "siguiente":dato="M9,5 L16,12 9,19";break;
                case "editar":dato="M4 16 L16 4 20 8 8 20 3 21 Z M14 6 L18 10";break;
                case "ajustes":dato="M3,6 H8 M12,6 H21 M3,17 H13 M17,17 H21 M12,6 A2.5,2.5 0 1 0 7,6 A2.5,2.5 0 1 0 12,6 M18,17 A2.5,2.5 0 1 0 13,17 A2.5,2.5 0 1 0 18,17";break;
                case "expandir":dato="M9,4 H4 V9 M15,4 H20 V9 M9,20 H4 V15 M15,20 H20 V15";break;
                case "reiniciar":dato="M4,11 A8,8 0 1 1 6,18 M4,4 V11 H11";break;
                case "favorito":case "estrella":rellenar=forma=="favorito";dato="M12,2 L15,8.4 22,9.4 16.8,14.3 18.1,21 12,17.7 5.9,21 7.2,14.3 2,9.4 9,8.4Z";break;
                case "barra":dato="M3 4 H21 V20 H3 Z M3 15.5 H21 M10 17.7 H14";break;
                case "isla":dato="M7,7 H17 A5,5 0 0 1 17,17 H7 A5,5 0 0 1 7,7 M7,11 V13 M10,10 V14 M13,11 V13";break;
                case "widget":dato="M3,3 H10 V10 H3Z M14,3 H21 V10 H14Z M3,14 H10 V21 H3Z M14,14 H21 V21 H14Z";break;
                case "power":dato="M12,2 V12 M7,5 A9,9 0 1 0 17,5";break;
                case "opciones":dato="M5 12 A1 1 0 1 0 3 12 A1 1 0 1 0 5 12 M13 12 A1 1 0 1 0 11 12 A1 1 0 1 0 13 12 M21 12 A1 1 0 1 0 19 12 A1 1 0 1 0 21 12";rellenar=true;break;
                case "guardar":dato="M4 3 H17 L21 7 V21 H4 Z M8 3 V10 H16 V3 M8 21 V14 H17 V21";break;
                case "logo":dato="M3,16 C5,6 11,2 21,4 C17,6 12,10 10,16 Z M5,20 H12 C15,12 18,9 23,8 C22,14 18,20 14,20Z";rellenar=true;break;
            }
            var lienzo=new Canvas{Width=24,Height=24};
            lienzo.Children.Add(new Forma{Data=Geometry.Parse(dato),StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,
                StrokeEndLineCap=PenLineCap.Round,StrokeThickness=forma=="logo"?0:1.8,Stroke=color,Fill=rellenar?color:null});
            return new Viewbox{Child=lienzo,Width=tam,Height=tam,VerticalAlignment=VerticalAlignment.Center};
        }
        internal static void Pulsable(Border b,string nombre,Action accion,Brush reposo,Brush hover)
        {
            b.Focusable=true;b.Cursor=Cursors.Hand;b.Background=reposo;
            AutomationProperties.SetName(b,Idioma.T(nombre));
            b.MouseEnter+=delegate{b.Background=hover;};b.MouseLeave+=delegate{b.Background=reposo;};
            b.MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){if(e.Handled)return;e.Handled=true;accion();};
            b.KeyDown+=delegate(object o,KeyEventArgs e){if(!e.Handled && (e.Key==Key.Space || e.Key==Key.Enter)){e.Handled=true;accion();}};
            b.IsKeyboardFocusedChanged+=delegate{b.Opacity=b.IsKeyboardFocused?.82:1;};
        }
        internal static Border Boton(string texto,Action accion,string icono="",int clase=0,double ancho=0,double alto=34)
        {
            bool destacado=clase==1, plano=clase==2||clase==3;
            var tinta=destacado?B("0B2332"):clase==3?Sec:Blanco;
            var baseColor=destacado?Azul:plano?Brushes.Transparent:Campo;
            var b=new Border{Height=alto,Padding=new Thickness(ancho>0?0:13,0,ancho>0?0:13,0),CornerRadius=new CornerRadius(7),
                VerticalAlignment=VerticalAlignment.Center};
            if(ancho>0)b.Width=ancho;
            var fila=Fila();fila.HorizontalAlignment=HorizontalAlignment.Center;
            if(icono!=""){
                var dibujo=Icono(icono,18,tinta);dibujo.Margin=new Thickness(0,0,texto==""?0:7,0);
                fila.Children.Add(dibujo);
            }
            if(texto!="")fila.Children.Add(Texto(texto,13,tinta,destacado||clase!=3));
            b.Child=ancho>0?(UIElement)new Viewbox{Child=fila,StretchDirection=StretchDirection.DownOnly,MaxWidth=Math.Max(25,ancho-8)}:fila;
            Pulsable(b,texto==""?icono:texto,accion,baseColor,destacado?B("ABE0FF"):B("333D4D"));
            return b;
        }
        internal static Border Ico(string simbolo,string nombre,Action accion,double lado=31){
            var b=Boton("",accion,simbolo,3,lado,lado);b.ToolTip=Idioma.T(nombre);
            AutomationProperties.SetName(b,Idioma.T(nombre));return b;
        }
        internal static Border Switch(bool valor,Action<bool> cambiar,string nombre){
            var pista=new Border{CornerRadius=new CornerRadius(11),Width=36,Height=20,VerticalAlignment=VerticalAlignment.Center};
            var bolita=new Border{CornerRadius=new CornerRadius(7),Width=14,Height=14,Margin=new Thickness(3,0,3,0)};
            Action ver=delegate{pista.Background=valor?Azul:B("424C59");bolita.Background=valor?B("102538"):B("D3DCE7");bolita.HorizontalAlignment=valor?HorizontalAlignment.Right:HorizontalAlignment.Left;};
            pista.Child=bolita;ver();var envoltorio=new Border{Child=pista,Width=40,Height=30,CornerRadius=new CornerRadius(12)};
            Pulsable(envoltorio,nombre,delegate{valor=!valor;ver();cambiar(valor);},Brushes.Transparent,B("15397BC4"));
            return envoltorio;
        }
        internal static Border CampoTexto(TextBox caja,string ejemplo,string icono=""){
            caja.Background=Brushes.Transparent;caja.BorderThickness=new Thickness(0);caja.Foreground=Blanco;
            caja.FontFamily=new FontFamily("Segoe UI");caja.FontSize=13;caja.CaretBrush=Azul;
            caja.VerticalContentAlignment=VerticalAlignment.Center;caja.Padding=new Thickness(0);
            AutomationProperties.SetName(caja,ejemplo);
            var fondo=new Border{Height=35,Background=B("191F2A"),BorderBrush=B("303949"),BorderThickness=new Thickness(1),
               CornerRadius=new CornerRadius(7),Padding=new Thickness(10,0,9,0),VerticalAlignment=VerticalAlignment.Center};
            var cuerpo=new DockPanel();fondo.Child=cuerpo;
            if(icono!=""){var i=Icono(icono,16);i.Margin=new Thickness(0,0,8,0);Add(cuerpo,i,Dock.Left);}
            var hint=Texto(ejemplo,13,Tenue);hint.Margin=new Thickness(2,0,0,0);hint.IsHitTestVisible=false;
            var g=new Grid();g.Children.Add(caja);g.Children.Add(hint);
            cuerpo.Children.Add(g);
            caja.GotKeyboardFocus+=delegate{fondo.BorderBrush=Azul;};
            caja.LostKeyboardFocus+=delegate{fondo.BorderBrush=B("303949");};
            Action revisar=delegate{hint.Visibility=caja.Text.Length==0?Visibility.Visible:Visibility.Collapsed;};
            caja.TextChanged+=delegate{revisar();};revisar();return fondo;
        }
        internal static ScrollViewer Scroll(FrameworkElement vista){
            var sv=new ScrollViewer{Content=vista,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                PanningMode=PanningMode.VerticalOnly,Focusable=false};
            var estilo=(Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>
                <Setter Property='Width' Value='8'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Grid Background='Transparent'>
                <Track x:Name='PART_Track' Orientation='Vertical' IsDirectionReversed='True'><Track.Thumb><Thumb>
                <Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#475367' Margin='2,1,1,1' CornerRadius='3'/></ControlTemplate></Thumb.Template>
                </Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>");
            sv.Resources[typeof(ScrollBar)]=estilo;return sv;
        }
        internal static Slider Deslizador(double desde,double hasta,double salto,double valor,Action<int> cambiar){
            var s=new Slider{Minimum=desde,Maximum=hasta,Value=valor,Height=23,VerticalAlignment=VerticalAlignment.Center,
                IsSnapToTickEnabled=true,TickFrequency=salto,SmallChange=salto,LargeChange=salto,IsMoveToPointEnabled=true};
            s.Template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Slider'>
              <Grid Background='Transparent'><Border Background='#414C5D' VerticalAlignment='Center' CornerRadius='2' Height='4'/>
               <Track x:Name='PART_Track'><Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge'>
               <RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Height='4' VerticalAlignment='Center' CornerRadius='2' Background='#86CCFF'/></ControlTemplate></RepeatButton.Template>
               </RepeatButton></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Opacity='0'/></Track.IncreaseRepeatButton>
               <Track.Thumb><Thumb Width='14' Height='14'><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Fill='#A8DDFF' Stroke='#14293B' StrokeThickness='1'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
               </Track></Grid></ControlTemplate>");
            s.ValueChanged+=delegate{cambiar((int)Math.Round(s.Value));};return s;
        }
        internal static void Aparecer(FrameworkElement panel){
            if(!SystemParameters.ClientAreaAnimation)return;
            panel.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.5,1,TimeSpan.FromMilliseconds(175)));
        }
    }
}
