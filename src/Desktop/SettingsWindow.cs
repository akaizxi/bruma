using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;

namespace Bruma
{
    internal sealed partial class Estudio : Window
    {
        readonly Motor motor;
        readonly Grid raiz=D.Filas(56,-1,70);
        readonly Grid modal=new Grid{Background=D.B("B305090E"),Visibility=Visibility.Collapsed};
        readonly StackPanel lista=new StackPanel();
        readonly Grid panelDerecho=new Grid();
        readonly DockPanel estado=new DockPanel();
        Perfil actual;
        int pestana;
        bool pendiente;
        internal bool Saliendo;
        internal Perfil Editando{get{return actual;}}
        static readonly string[] nombres={"Barra de inicio","Multimedia","Isla dinámica","Notas","Rendimiento","Periféricos","Red y Wi-Fi","Mascota"};
        static readonly string[] descripcion={"Aplicaciones, clima y accesos","Reloj, canción y portada","Música, controles y tiempo","Texto y listas de tareas"};
        static readonly string[] simbolos={"barra","widget","isla","notas","pulso","carga","wifi","huella"};
        internal Estudio(Motor m){
            motor=m;actual=m.Catalogo.Elegido.Copiar();pestana=actual.Pestana;
            Title="Bruma · Escritorio";FontFamily=new FontFamily("Segoe UI");
            raiz.Background=D.Base;Background=D.Base;Foreground=D.Blanco;WindowStyle=WindowStyle.None;
            var zona=SystemParameters.WorkArea;
            MinWidth=Math.Min(810,zona.Width-10);MinHeight=Math.Min(520,zona.Height-10);
            Width=Math.Max(MinWidth,Math.Min(1010,zona.Width-35));Height=Math.Max(MinHeight,Math.Min(752,zona.Height-38));
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            ResizeMode=ResizeMode.CanResize;
            WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=0,GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),
                ResizeBorderThickness=new Thickness(6),UseAeroCaptionButtons=false});
            UseLayoutRounding=true;SnapsToDevicePixels=true;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            D.Row(raiz,Cabecera(),0);
            var cuerpo=new Grid();cuerpo.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(294)});
            cuerpo.ColumnDefinitions.Add(new ColumnDefinition());
            lista.Margin=new Thickness(16,20,16,16);
            D.Col(cuerpo,D.Scroll(lista),0);
            D.Col(cuerpo,new Border{Child=panelDerecho,Background=D.Panel,BorderThickness=new Thickness(1,0,0,0),BorderBrush=D.Linea},1);
            D.Row(raiz,cuerpo,1);
            D.Row(raiz,new Border{Background=D.B("161B24"),BorderBrush=D.Linea,BorderThickness=new Thickness(0,1,0,0),Child=estado,Padding=new Thickness(20,0,22,0)},2);
            Grid.SetRowSpan(modal,3);raiz.Children.Add(modal);Content=raiz;
            modal.MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){if(e.OriginalSource==modal)CerrarModal();};
            StateChanged+=delegate{raiz.Margin=WindowState==WindowState.Maximized?new Thickness(7):new Thickness(0);};
            PreviewKeyDown+=Tecla;
            Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
                if(Saliendo)return;
                e.Cancel=true;CerrarModal();motor.CerrarPanel();
            };

            Refrescar();
        }
        void Tecla(object sender,KeyEventArgs e){
            if(e.Key==Key.Escape){
                if(modal.Visibility==Visibility.Visible)CerrarModal();
                else if(motor.EnMarcha)motor.CerrarPanel();
                e.Handled=true;
            }
            if(modal.Visibility==Visibility.Visible)return;
            if(Keyboard.Modifiers==ModifierKeys.Control && e.Key==Key.Enter){Previsualizar();e.Handled=true;}
        }
        void Maximizar(){WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}
        FrameworkElement Cabecera(){
            var raizTitulo=new DockPanel{LastChildFill=true};
            var marca=D.Fila();marca.Margin=new Thickness(24,0,0,0);
            var logo=new Border{CornerRadius=new CornerRadius(9),Width=31,Height=31,
                Background=D.Azul,Child=D.Icono("logo",25,D.B("102740"))};
            marca.Children.Add(logo);
            var titulo=D.Texto("Bruma",20,D.Blanco,true);titulo.Margin=new Thickness(10,0,0,2);marca.Children.Add(titulo);
            var version=D.Texto(motor.Prueba?"Vista de prueba":"3.8.3",11.5,D.Sec,true);
            marca.Children.Add(new Border{Child=version,Background=D.Campo,CornerRadius=new CornerRadius(6),Margin=new Thickness(12,0,0,0),Padding=new Thickness(7,2,7,3),VerticalAlignment=VerticalAlignment.Center});
            D.Add(raizTitulo,marca,Dock.Left);
            var derecha=D.Fila();
            var gaming=D.Boton(motor.Gaming?"● Gaming":"Gaming",VerGaming,"pulso",motor.Gaming?1:0,111,33);
            gaming.Margin=new Thickness(0,0,9,0);derecha.Children.Add(gaming);
            var idioma=D.Boton(Idioma.Codigo.ToUpperInvariant()+" ▾",Idiomas,"",0,59,33);
            idioma.ToolTip=Idioma.T("Idioma");derecha.Children.Add(idioma);
            derecha.Children.Add(D.Boton("Ajustes",Ajustes,"ajustes",3,103,33));
            derecha.Children.Add(new Border{Width=1,Height=20,Margin=new Thickness(13,0,13,0),Background=D.Linea});
            derecha.Children.Add(D.Ico("min","Minimizar",delegate{WindowState=WindowState.Minimized;},39));
            derecha.Children.Add(D.Ico("max","Maximizar o restaurar",Maximizar,39));
            derecha.Children.Add(D.Ico("x","Cerrar",Close,39));
            derecha.Margin=new Thickness(0,0,12,0);
            D.Add(raizTitulo,derecha,Dock.Right);
            var mover=new Border{Background=Brushes.Transparent};
            mover.MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
                if(e.ClickCount==2)Maximizar();else if(e.LeftButton==MouseButtonState.Pressed)try{DragMove();}catch(InvalidOperationException){}
            };
            raizTitulo.Children.Add(mover);
            return new Border{Background=D.B("161B24"),BorderBrush=D.Linea,BorderThickness=new Thickness(0,0,0,1),Child=raizTitulo};
        }
        bool Activo(int j){return j==7?actual.Mascota:j>=4?actual.Modulos[j-4].Activo:j==0?actual.Barra:j==1?actual.Widget:j==2?actual.Isla:actual.Notas;}
        internal void Seleccionar(int j){pestana=j;Refrescar();scrollOpciones.ScrollToTop();D.Aparecer(panelDerecho);}
        void Componentes(){
            lista.Children.Clear();
            var encabezado=D.Texto("Mi escritorio",21,D.Blanco,true);encabezado.Margin=new Thickness(10,0,0,6);lista.Children.Add(encabezado);
            var tintas=new[]{"7DBEFF","ED9CCF","BAA4FF","FFCD79","B1AEFF","69E6B0","6FD4FF","FFAE94"};
            foreach(int j in new[]{2,0,1,3,7,4,5,6}){
                if(j==2||j==1){
                    var etiqueta=D.Texto(j==2?"SISTEMA":"WIDGETS",11,D.Tenue,true);
                    etiqueta.Margin=new Thickness(11,j==2?12:22,0,8);lista.Children.Add(etiqueta);
                }
                int n=j;bool seleccionado=pestana==j;
                var fila=new DockPanel{VerticalAlignment=VerticalAlignment.Center};
                D.Add(fila,D.Switch(Activo(j),v=>UsarModulo(n,v),nombres[j]),Dock.Right);
                var icono=new Border{Child=D.Icono(simbolos[j],21,D.B(tintas[j])),Background=D.B("16"+tintas[j]),CornerRadius=new CornerRadius(10),Height=35,Width=35,Margin=new Thickness(0,0,11,0)};
                D.Add(fila,icono,Dock.Left);
                var l=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
                l.Children.Add(D.Texto(nombres[j],14,D.Blanco,true));
                if(j>=4&&j<7)l.Children.Add(D.Texto(Widgets.Sitios[actual.Modulos[j-4].Sitio],11.5,seleccionado?D.Azul:D.Sec));
                fila.Children.Add(l);
                var boton=new Border{Child=fila,Height=j>=4&&j<7?57:49,Padding=new Thickness(10,0,9,0),CornerRadius=new CornerRadius(12),
                    BorderBrush=seleccionado?D.B("45638B"):Brushes.Transparent,BorderThickness=new Thickness(1),Margin=new Thickness(0,0,0,3)};
                D.Pulsable(boton,nombres[j],()=>Seleccionar(n),seleccionado?D.B("20334B"):D.Base,D.B("26394E"));
                lista.Children.Add(boton);
            }
        }
        void Pie(){
            estado.Children.Clear();
            var ver=D.Boton("Vista previa",Previsualizar,"expandir",1,151,38);
            ver.ToolTip="Ver en el escritorio · Ctrl + Intro";D.Add(estado,ver,Dock.Right);
            var revertir=D.Boton("Descartar cambios",Sincronizar,"reiniciar",3,163,36);
            revertir.Margin=new Thickness(0,0,14,0);D.Add(estado,revertir,Dock.Right);
            if(motor.EnMarcha){D.Add(estado,D.Boton("Restaurar Windows y salir",motor.Salir,"power",3,210,34),Dock.Left);}
            int c=Enumerable.Range(0,nombres.Length).Count(Activo);
            var info=D.Fila();
            info.Children.Add(new Border{CornerRadius=new CornerRadius(4),Width=8,Height=8,Background=c>0?D.Azul:D.Tenue,Margin=new Thickness(0,0,10,0)});
            info.Children.Add(D.Texto(c==0?"Todo desactivado":c==1?"1 componente":Idioma.F("{0} activos",c),13,D.Blanco,true));estado.Children.Add(info);
        }
        internal void Previsualizar(){
            if(modal.Visibility==Visibility.Visible)return;
            actual.UltimaFicha=pestana;motor.Probar(actual.Copiar());
        }
        internal void Sincronizar(){
            actual=(motor.Activo??motor.Catalogo.Elegido).Copiar();pestana=actual.Pestana;
            pendiente=false;CerrarModal();Refrescar();
        }
        internal void CambioExterno(){if(!pendiente)Sincronizar();}
        void Refrescar(){Componentes();Propiedades();Pie();}
        void Cambiar(bool redibujar=false){
            pendiente=true;
            if(redibujar)Propiedades();else if(muestraNotas!=null)muestraNotas.ActualizarFondo();else if(muestra!=null)muestra.InvalidateVisual();
        }
    }
}
