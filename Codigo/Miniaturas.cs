using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Automation;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Linq;
using System.Collections.Generic;

namespace Bruma
{
    // DWM compone las vistas en esta ventana opaca, sin copiar el escritorio ni guardar capturas.
    internal sealed class Miniaturas : Window
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Dimensiones {internal int W,H;}
        [StructLayout(LayoutKind.Sequential)]
        struct Datos {
            internal uint Flags;
            internal Caja Destino,Origen;
            internal byte Opacidad;
            internal int Visible,Cliente;
        }
        [DllImport("dwmapi.dll")]static extern int DwmRegisterThumbnail(IntPtr ventana,IntPtr fuente,out IntPtr thumb);
        [DllImport("dwmapi.dll")]static extern int DwmQueryThumbnailSourceSize(IntPtr thumb,out Dimensiones tam);
        [DllImport("dwmapi.dll")]static extern int DwmUpdateThumbnailProperties(IntPtr thumb,ref Datos datos);
        [DllImport("dwmapi.dll")]static extern int DwmUnregisterThumbnail(IntPtr thumb);
        [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int n);
        sealed class Tarjeta
        {
            internal IntPtr Thumb;
            internal Tarea Tarea;
            internal TextBlock Titulo;
            internal Border Lienzo;
            internal int W,H;
        }
        readonly List<Tarjeta> visibles=new List<Tarjeta>();
        readonly StackPanel fila=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(5)};
        readonly Border exterior;
        readonly Action<Tarea,bool> seleccionar;
        internal readonly Acceso Grupo;
        int pagina,porPagina;
        double centro,basePantalla,escala,anchoPantalla,anchoTarjeta;
        string firma;
        IntPtr hwnd;
        internal int EnVivo {get {return visibles.Count(v=>v.Thumb!=IntPtr.Zero);}}
        internal int Cantidad {get {return visibles.Count;}}
        internal int Pagina {get{return pagina;}}
        internal Miniaturas(Acceso a,Action<Tarea,bool> accion)
        {
            Grupo=a;seleccionar=accion;
            Title="Bruma · "+a.Nombre;
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
            WindowStartupLocation=WindowStartupLocation.Manual;
            ShowActivated=false;ShowInTaskbar=false;Topmost=true;
            Background=UI.Color("20242B"); UseLayoutRounding=true;
            exterior=new Border{Child=fila,BorderThickness=new Thickness(1),BorderBrush=UI.Color("454D5A"),
                Background=UI.Color("20242B"),CornerRadius=new CornerRadius(9)};
            Content=exterior;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            SourceInitialized+=delegate {
                hwnd=new WindowInteropHelper(this).Handle;
                int modo=2;DwmSetWindowAttribute(hwnd,33,ref modo,4);
            };
            Closed+=delegate{Soltar();};
            MouseWheel+=delegate(object sender,MouseWheelEventArgs e){Pasar(e.Delta<0?1:-1);e.Handled=true;};
            KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Escape)seleccionar(null,false);};
        }
        internal static Caja Ajustar(Caja caja,int w,int h)
        {
            if(w<1 || h<1 || caja.Ancho<1 || caja.Alto<1)return caja;
            double k=Math.Min(1,Math.Min(caja.Ancho/(double)w,caja.Alto/(double)h));
            int ancho=Math.Max(1,(int)(w*k)),alto=Math.Max(1,(int)(h*k));
            int x=caja.X+(caja.Ancho-ancho)/2, y=caja.Y+(caja.Alto-alto)/2;
            return new Caja{X=x,Y=y,R=x+ancho,B=y+alto};
        }
        internal static double Origen(double cx,double w,double pantalla)
        {
            return Math.Round(Math.Max(6,Math.Min(pantalla-6-w,cx-w/2)));
        }
        internal void Posicionar(double x,double barraY,double ancho,double factor)
        {
            centro=x;basePantalla=barraY;anchoPantalla=ancho;escala=factor;
            Refrescar();
        }
        internal bool Contiene(Punto p)
        {
            Caja r;
            return hwnd!=IntPtr.Zero && Win.GetWindowRect(hwnd,out r) &&
                p.X>=r.X && p.X<r.R && p.Y>=r.Y && p.Y<r.B;
        }
        internal void Pasar(int paso)
        {
            if(porPagina<1)return;
            int tope=Math.Max(0,(Grupo.Ventanas.Count-1)/porPagina);
            int nueva=Math.Min(tope,Math.Max(0,pagina+paso));
            if(nueva!=pagina){pagina=nueva;Refrescar();}
        }
        internal void Refrescar()
        {
            if(Grupo.Ventanas.Count==0)return;
            int max=Math.Max(1,(int)((anchoPantalla-24)/244));
            bool navegar=Grupo.Ventanas.Count>max;
            porPagina=navegar?Math.Max(1,(int)((anchoPantalla-88)/244)):max;
            int total=(Grupo.Ventanas.Count-1)/porPagina+1;
            pagina=Math.Min(total-1,Math.Max(0,pagina));
            int cantidad=Math.Min(porPagina,Grupo.Ventanas.Count);
            anchoTarjeta=Math.Min(244,Math.Floor((anchoPantalla-(navegar?88:24))/cantidad));
            var items=Grupo.Ventanas.Skip(pagina*porPagina).Take(porPagina).ToList();
            double ancho=items.Count*anchoTarjeta+(navegar?64:0)+12;
            double izq=Origen(centro,ancho,anchoPantalla);
            string clave=pagina+"|"+total+"|"+ancho+"|"+escala+"|"+string.Join(";",items.Select(v=>v.H+"/"+v.Pid));
            bool cambio=clave!=firma;
            if(cambio){
                Soltar();fila.Children.Clear();
                if(navegar)Navegacion(-1,pagina>0);
                foreach(var v in items)CrearTarjeta(v);
                if(navegar)Navegacion(1,pagina+1<total);
                firma=clave;
            }
            for(int i=0;i<items.Count;i++) {
                visibles[i].Tarea=items[i];
                visibles[i].Titulo.Text=items[i].Titulo;
            }
            Width=ancho;Height=182;
            Left=izq;Top=basePantalla-Height-6;
            if(!IsVisible)Show();
            if(cambio)UpdateLayout();
            foreach(var v in visibles) Vincular(v,cambio);
        }
        void Navegacion(int delta,bool activa)
        {
            var letra=UI.Texto(delta>0?"›":"‹",26,UI.Blanco,false);
            letra.HorizontalAlignment=HorizontalAlignment.Center;
            var b=UI.Boton(30,delta>0?"Siguiente":"Anterior",letra,delegate{Pasar(delta);});
            b.Opacity=activa?1:.3;b.IsEnabled=activa;fila.Children.Add(b);
        }
        void CrearTarjeta(Tarea v)
        {
            var tarjeta=new Tarjeta{Tarea=v};
            var grid=new Grid();
            grid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(31)});
            grid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
            var contenedor=new Border{
                Width=anchoTarjeta-4,Height=166,Margin=new Thickness(2),Padding=new Thickness(6,0,6,6),
                CornerRadius=new CornerRadius(6),Background=UI.Color("292F38"),Child=grid,Cursor=Cursors.Hand
            };
            var normal=contenedor.Background;var sobre=UI.Color("394555");
            contenedor.MouseEnter+=delegate{contenedor.Background=sobre;};
            contenedor.MouseLeave+=delegate{contenedor.Background=normal;};
            var logo=new Image{Source=Grupo.Icono,Width=16,Height=16,Margin=new Thickness(3,0,0,0),HorizontalAlignment=HorizontalAlignment.Left};
            RenderOptions.SetBitmapScalingMode(logo,BitmapScalingMode.HighQuality);grid.Children.Add(logo);
            tarjeta.Titulo=UI.Texto(v.Titulo,12.2,UI.Blanco,false);
            tarjeta.Titulo.Margin=new Thickness(Grupo.Icono==null?3:26,0,32,0);
            grid.Children.Add(tarjeta.Titulo);
            var cruz=UI.Glifo("M0,1 L1,0 5,4 9,0 10,1 6,5 10,9 9,10 5,6 1,10 0,9 4,5 Z",UI.Blanco,11,11);
            var cerrar=new Border{Width=27,Height=25,CornerRadius=new CornerRadius(4),Background=Brushes.Transparent,Child=cruz,
                HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center,Tag="Cerrar",Cursor=Cursors.Hand};
            AutomationProperties.SetName(cerrar,"Cerrar ventana");
            cerrar.MouseEnter+=delegate{cerrar.Background=UI.Color("C42B38");};
            cerrar.MouseLeave+=delegate{cerrar.Background=Brushes.Transparent;};
            cerrar.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){e.Handled=true;cerrar.CaptureMouse();};
            cerrar.MouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e){
                e.Handled=true;var pos=e.GetPosition(cerrar);
                bool vale=cerrar.IsMouseCaptured && new Rect(cerrar.RenderSize).Contains(pos);
                cerrar.ReleaseMouseCapture();
                if(vale)seleccionar(tarjeta.Tarea,true);
            };
            grid.Children.Add(cerrar);
            var caja=new Border{Background=UI.Color("15191F"),CornerRadius=new CornerRadius(4),ClipToBounds=true};
            caja.Child=new Image{Source=Grupo.Icono,Width=38,Height=38,Opacity=.82};
            tarjeta.Lienzo=caja;Grid.SetRow(caja,1);grid.Children.Add(caja);
            contenedor.MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){e.Handled=true;contenedor.CaptureMouse();};
            contenedor.MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){
                e.Handled=true;var p=e.GetPosition(contenedor);
                bool ok=contenedor.IsMouseCaptured && new Rect(contenedor.RenderSize).Contains(p);
                contenedor.ReleaseMouseCapture();
                if(ok)seleccionar(tarjeta.Tarea,false);
            };
            contenedor.MouseUp+=delegate(object o,MouseButtonEventArgs e){
                if(e.ChangedButton==MouseButton.Middle){ e.Handled=true;seleccionar(tarjeta.Tarea,true); }
            };
            DateTime? entrada=null;contenedor.AllowDrop=true;
            contenedor.DragLeave+=delegate{entrada=null;};
            contenedor.DragOver+=delegate(object o,DragEventArgs e){
                if(!Barra.ArrastreCompatible(e.Data))return;
                if(!entrada.HasValue)entrada=DateTime.UtcNow;
                if((DateTime.UtcNow-entrada.Value).TotalMilliseconds>=540){entrada=null;seleccionar(tarjeta.Tarea,false);}
                e.Effects=DragDropEffects.None;e.Handled=true;
            };
            fila.Children.Add(contenedor);visibles.Add(tarjeta);
        }
        void Vincular(Tarjeta t,bool cambio)
        {
            if(!Aplicaciones.Vigente(t.Tarea)) {Liberar(t);return;}
            if(t.Thumb==IntPtr.Zero) {
                IntPtr handle;
                if(DwmRegisterThumbnail(hwnd,t.Tarea.H,out handle)!=0)return;
                t.Thumb=handle;cambio=true;
            }
            Dimensiones tam;
            if(DwmQueryThumbnailSourceSize(t.Thumb,out tam)!=0 || tam.W<1 || tam.H<1) { Liberar(t);return;}
            if(!cambio && t.W==tam.W && t.H==tam.H)return;
            var punto=t.Lienzo.TranslatePoint(new Point(),this);
            var fin=new Point(punto.X+t.Lienzo.ActualWidth,punto.Y+t.Lienzo.ActualHeight);
            var matriz=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
            punto=matriz.Transform(punto);fin=matriz.Transform(fin);
            var rect=new Caja{X=(int)Math.Round(punto.X),Y=(int)Math.Round(punto.Y),R=(int)Math.Round(fin.X),B=(int)Math.Round(fin.Y)};
            if(rect.Ancho<=0 || rect.Alto<=0)return;
            var datos=new Datos{Flags=1|4|8|16,Destino=Ajustar(rect,tam.W,tam.H),Opacidad=255,Visible=1,Cliente=0};
            if(DwmUpdateThumbnailProperties(t.Thumb,ref datos)!=0){Liberar(t);return;}
            t.Lienzo.Child.Visibility=Visibility.Hidden;
            t.W=tam.W;t.H=tam.H;
        }
        static void Liberar(Tarjeta t)
        {
            if(t.Thumb!=IntPtr.Zero){DwmUnregisterThumbnail(t.Thumb); t.Thumb=IntPtr.Zero;}
            t.Lienzo.Child.Visibility=Visibility.Visible;
        }
        void Soltar(){foreach(var t in visibles)Liberar(t);visibles.Clear();}
    }
}
