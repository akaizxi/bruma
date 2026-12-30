using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Markup;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;

namespace Bruma
{
    internal static class UI
    {
        internal static Brush Color(string col)
        {
            var b=(SolidColorBrush)new BrushConverter().ConvertFromString("#"+col); b.Freeze(); return b;
        }
        internal static readonly Brush Blanco=Color("F0F6FC"), Suave=Color("B3C5D8"), Azul=Color("8CD5FF"),
            Activo=Color("22A3CCF9"), Encima=Color("1FFFFFFF"), Base=Color("181B21");
        internal static TextBlock Texto(string s,double tam,Brush tinta,bool medio)
        {
            return new TextBlock{Text=s,FontFamily=new FontFamily("Segoe UI"),FontSize=tam,FontWeight=medio?FontWeights.SemiBold:FontWeights.Normal,
              Foreground=tinta,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center,
              TextWrapping=TextWrapping.NoWrap};
        }
        internal static Border Boton(double ancho,string tip,UIElement contenido,Action click)
        {
            var b=new Border{Width=ancho,Height=38,CornerRadius=new CornerRadius(7),VerticalAlignment=VerticalAlignment.Center,
                Child=contenido,Background=Brushes.Transparent,ToolTip=Idioma.T(tip),Margin=new Thickness(1,0,1,0),Cursor=Cursors.Hand};
            ToolTipService.SetInitialShowDelay(b,480);
            b.Focusable=true;
            System.Windows.Automation.AutomationProperties.SetName(b,tip??"");
            b.KeyDown+=delegate(object sender,KeyEventArgs e){
                if(e.Key==Key.Space||e.Key==Key.Enter){e.Handled=true;click();}
                else if(e.Key==Key.Left||e.Key==Key.Right){e.Handled=true;b.MoveFocus(new TraversalRequest(e.Key==Key.Left?FocusNavigationDirection.Previous:FocusNavigationDirection.Next));}
            };
            b.MouseEnter+=delegate {b.Background=Encima;};
            b.MouseLeave+=delegate {b.Background=Brushes.Transparent;};
            b.MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){ e.Handled=true; click(); };
            return b;
        }
        internal static FrameworkElement Glifo(string dato,Brush b,double ancho,double alto)
        {
            return new Path{Data=Geometry.Parse(dato),Fill=b,Stretch=Stretch.Fill,Width=ancho,Height=alto,
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        }
        internal static FrameworkElement Inicio()
        {
            var grad=new LinearGradientBrush(System.Windows.Media.Color.FromRgb(132,226,255),System.Windows.Media.Color.FromRgb(16,145,245),70);
            return Glifo("M0 0h10v10H0z M12 0h10v10H12z M0 12h10v10H0z M12 12h10v10H12z",grad,22,22);
        }
        internal static FrameworkElement Sonido()
        {
            var panel=new Canvas{Width=20,Height=20,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
            panel.Children.Add(new Path{Data=Geometry.Parse("M 2,7 L 5,7 10,3 10,17 5,13 2,13 Z M 13,7 Q 16,10 13,13 M 15.8,4 Q 21.5,10 15.8,16"),
              Stroke=Blanco,StrokeThickness=1.4,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round});
            return panel;
        }
        internal static ContextMenu Menu()
        {
            var m=new ContextMenu{Background=Color("242932"),BorderBrush=Color("434C59"),BorderThickness=new Thickness(1),
                Foreground=Blanco,Padding=new Thickness(5),MinWidth=210,FontFamily=new FontFamily("Segoe UI"),FontSize=13,HasDropShadow=true};
            m.Template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ContextMenu'>
            <Border Background='{TemplateBinding Background}' Padding='5' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='9'>
              <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/>
            </Border></ControlTemplate>");
            return m;
        }
        static ControlTemplate estilo;
        internal static void Item(ContextMenu m,string nombre,Action accion)
        {
            if(estilo==null) estilo=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
               xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='MenuItem'>
               <Border x:Name='box' CornerRadius='5' Background='Transparent' Padding='11,7'>
                   <ContentPresenter ContentSource='Header' RecognizesAccessKey='False'/>
               </Border>
               <ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='box' Property='Background' Value='#374554'/></Trigger></ControlTemplate.Triggers>
            </ControlTemplate>");
            var item=new MenuItem{Header=Idioma.T(nombre),Template=estilo,Foreground=Blanco};
            item.Click+=delegate{accion();};m.Items.Add(item);
        }
        internal static void Separar(ContextMenu m)
        {
            m.Items.Add(new Separator{Height=1,Background=Color("404854"),Margin=new Thickness(8,4,8,4)});
        }
        internal static void Fundir(UIElement e,double desde,double hasta,int ms,Action fin)
        {
            var anim=new DoubleAnimation(desde,hasta,TimeSpan.FromMilliseconds(ms)) { EasingFunction=new CubicEase{EasingMode=EasingMode.EaseInOut} };
            if(fin!=null) anim.Completed+=delegate{fin();};
            e.BeginAnimation(UIElement.OpacityProperty,anim);
        }
    }

    internal sealed class EnCurso : Grid
    {
        internal Multimedia Fuente=new Multimedia {Lado=80};
        internal Pista Actual;
        bool buscando;
        public EnCurso()
        {
            Width=210;Height=38;Background=Brushes.Transparent;ClipToBounds=true;
            Cursor=Cursors.Hand;ToolTipService.SetInitialShowDelay(this,400);
            MouseEnter+=delegate{Background=UI.Encima;};
            MouseLeave+=delegate{Background=Brushes.Transparent;};
            MouseLeftButtonUp+=async delegate(object o,MouseButtonEventArgs e) {
                e.Handled=true;
                try { await Fuente.Alternar(); }catch(Exception) {}
            };
        }
        internal async Task Revisar()
        {
            if(buscando)return;
            buscando=true;
            try {
                var pista=await Task.Run(()=>Fuente.Leer());
                Poner(pista,false);
            }catch(Exception){}
            finally{buscando=false;}
        }
        internal void Poner(Pista p,bool directo)
        {
            if(p==null && Actual==null)return;
            if(!directo && p!=null && Actual!=null && p.Clave==Actual.Clave && p.Huella==Actual.Huella && p.Suena==Actual.Suena)return;
            Actual=p;
            foreach(UIElement ant in Children.Cast<UIElement>().ToArray()) {
                var viejo=ant;
                if(directo)Children.Remove(viejo);
                else UI.Fundir(viejo,viejo.Opacity,0,425,delegate{ Children.Remove(viejo); });
            }
            if(p==null){ToolTip=null;IsHitTestVisible=false;return;}
            IsHitTestVisible=true;
            ToolTip=p.Titulo+(p.Artista==""?"":"\n"+p.Artista)+"\n"+(p.Suena?"Clic para pausar":"Clic para reanudar");
            var capa=new Grid{Margin=new Thickness(4,0,4,0)};
            var portada=new Border {Width=32,Height=32,CornerRadius=new CornerRadius(6),HorizontalAlignment=HorizontalAlignment.Left,
                Background=p.Portada==null?UI.Color("304C65"):new ImageBrush(p.Portada){Stretch=Stretch.UniformToFill}};
            RenderOptions.SetBitmapScalingMode(portada,BitmapScalingMode.HighQuality);
            if(p.Portada==null){var nota=UI.Texto("♫",18,UI.Azul,true);nota.HorizontalAlignment=HorizontalAlignment.Center;portada.Child=nota;}
            capa.Children.Add(portada);
            var letras=new StackPanel{Margin=new Thickness(41,0,19,0),VerticalAlignment=VerticalAlignment.Center};
            letras.Children.Add(UI.Texto(p.Titulo,12.8,UI.Blanco,true));
            if(p.Artista!="")letras.Children.Add(UI.Texto(p.Artista,11.1,UI.Suave,false));
            capa.Children.Add(letras);
            var barras=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center};
            for(int j=0;j<3;j++) {
                var linea=new Border{Width=2,Height=p.Suena?(j==1?12:8):3,Background=UI.Azul,CornerRadius=new CornerRadius(1),Margin=new Thickness(1,0,1,0)};
                if(p.Suena && !directo) {
                    var a=new DoubleAnimation(3,12+j%2*3,TimeSpan.FromSeconds(.35+.095*j)){
                        AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,BeginTime=TimeSpan.FromSeconds(.17*j),
                        EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}};
                    linea.BeginAnimation(HeightProperty,a);
                }
                barras.Children.Add(linea);
            }
            capa.Children.Add(barras);
            capa.SizeChanged+=delegate {
                bool compacto=capa.ActualWidth<100;
                barras.Visibility=letras.Visibility=compacto?Visibility.Collapsed:Visibility.Visible;
                portada.HorizontalAlignment=compacto?HorizontalAlignment.Center:HorizontalAlignment.Left;
            };
            Children.Add(capa);
            if(!directo)UI.Fundir(capa,0,1,680,null);
        }
    }
}
