using System;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Markup;
using System.Windows.Threading;

namespace Bruma {
    internal sealed class VistaNotas:Grid {
        internal readonly Perfil Config;
        internal readonly Cuaderno Datos;
        internal Action Editada,Aspecto,Mover,Menu;
        readonly Border tarjeta=new Border{CornerRadius=new CornerRadius(26),BorderThickness=new Thickness(1)};
        readonly Grid pagina=new Grid();
        readonly DispatcherTimer deshacer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(6)};
        readonly Border aviso=new Border{Visibility=Visibility.Collapsed,HorizontalAlignment=HorizontalAlignment.Center,
            VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,12),CornerRadius=new CornerRadius(13)};
        Border opciones;
        TextBlock fecha,cuenta;
        Border progreso,relleno;
        StackPanel filas;
        internal TextBox Titulo,Cuerpo;
        internal bool EnLista;
        Nota borrada;
        int indiceBorrado;
        Brush texto,sub,gris,oro,linea,hover,baseSolida;
        bool Claro{get{return Config.NotasClaras;}}
        static readonly CultureInfo idioma=CultureInfo.GetCultureInfo("es-AR");
        static readonly ControlTemplate plantilla=(ControlTemplate)XamlReader.Parse(
          @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='TextBox'>
          <Border Background='Transparent'><ScrollViewer Name='PART_ContentHost' Focusable='False' Padding='0' HorizontalScrollBarVisibility='Hidden' VerticalScrollBarVisibility='Hidden'/></Border></ControlTemplate>");
        internal VistaNotas(Perfil perfil,Cuaderno datos){
            Config=perfil;Datos=datos;
            Width=365;Height=366;Tipografia();
            Children.Add(tarjeta);Children.Add(aviso);
            EnLista=Datos.Actual==null;
            deshacer.Tick+=delegate{Olvidar();};
            Unloaded+=delegate{Olvidar();};
            PreviewKeyDown+=delegate(object o,KeyEventArgs e){
                if(e.Key==Key.Escape){
                    if(opciones!=null)CerrarOpciones();
                    else if(EnLista && Datos.Actual!=null){EnLista=false;Dibujar();}
                    else Keyboard.ClearFocus();
                    e.Handled=true;
                }else if(Keyboard.Modifiers==ModifierKeys.Control && e.Key==Key.N){Nueva();e.Handled=true;}
            };
            Dibujar();
        }
        void Tipografia(){
            System.Windows.Documents.TextElement.SetFontFamily(this,new FontFamily("Segoe UI"));
            UseLayoutRounding=true;SnapsToDevicePixels=true;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);
        }
        void Paleta(){
            texto=D.B(Claro?"25242A":"FCFBFE");sub=D.B(Claro?"414048":"E1DFE6");
            gris=D.B(Claro?"756F75":"A3A2AB");oro=D.B(Claro?"A56B00":"FFD04B");
            linea=D.B(Claro?"1F211D2A":"1CFFFFFF");hover=D.B(Claro?"10191020":"15FFFFFF");
            baseSolida=D.B(Claro?"FFFDF8":"19191F");
            tarjeta.BorderBrush=D.B(Claro?"9CFFFFFF":"35FFFFFF");ActualizarFondo();
        }
        internal void ActualizarFondo(){
            var b=baseSolida.Clone();b.Opacity=Config.OpacidadNotas/100.0;tarjeta.Background=b;
        }
        Border Boton(FrameworkElement contenido,string etiqueta,Action accion,double ancho=34,double alto=34){
            var b=new Border{Child=contenido,Height=alto,CornerRadius=new CornerRadius(9),VerticalAlignment=VerticalAlignment.Center};
            if(ancho>0)b.Width=ancho;
            D.Pulsable(b,etiqueta,accion,Brushes.Transparent,hover);
            b.ToolTip=etiqueta;ToolTipService.SetInitialShowDelay(b,650);
            contenido.HorizontalAlignment=HorizontalAlignment.Center;
            return b;
        }
        Border Icono(string icono,string nombre,Action accion,double tam=22){
            return Boton(D.Icono(icono,tam,oro),nombre,accion);
        }
        static string Fecha(Nota n){
            return new DateTime(n.Modificada,DateTimeKind.Utc).ToLocalTime().ToString("d 'de' MMMM · HH:mm",idioma);
        }
        void Cambio(bool actualizar=true){
            if(actualizar && Datos.Actual!=null){
                Datos.Actual.Modificada=DateTime.UtcNow.Ticks;
                if(fecha!=null)fecha.Text=Fecha(Datos.Actual);
            }
            if(Editada!=null)Editada();
        }
        void Dibujar(){
            CerrarOpciones();Paleta();
            var contenedor=D.Filas(52,-1);
            tarjeta.Child=null;tarjeta.Child=contenedor;
            D.Row(contenedor,Cabecera(),0);
            var anterior=pagina.Parent as Panel;if(anterior!=null)anterior.Children.Remove(pagina);
            pagina.Children.Clear();D.Row(contenedor,pagina,1);
            if(EnLista)Lista();else Editor();
        }
        FrameworkElement Cabecera(){
            var g=new DockPanel{Margin=new Thickness(12,5,13,0)};
            if(!EnLista){
                var fila=D.Fila();
                fila.Children.Add(D.Icono("regresar",21,oro));fila.Children.Add(D.Texto("Notas",16,oro));
                D.Add(g,Boton(fila,"Mis notas",MostrarLista,75),Dock.Left);
            }
            D.Add(g,Icono("escribir","Nueva nota · Ctrl + N",Nueva,23),Dock.Right);
            var puntos=new Border{Width=20,Height=20,CornerRadius=new CornerRadius(10),BorderBrush=oro,BorderThickness=new Thickness(1.6),Child=D.Icono("opciones",15,oro)};
            var mas=Boton(puntos,"Apariencia y opciones",Opciones);mas.Margin=new Thickness(0,0,5,0);
            D.Add(g,mas,Dock.Right);
            var arrastre=new Border{Background=Brushes.Transparent,Cursor=Cursors.SizeAll,ToolTip="Arrastrá para mover la nota"};
            var marca=new Border{Height=3,Width=32,CornerRadius=new CornerRadius(2),Margin=new Thickness(0,4,0,0),
                Background=gris,VerticalAlignment=VerticalAlignment.Top,Opacity=0};
            arrastre.Child=marca;
            arrastre.MouseEnter+=delegate{marca.Opacity=.38;};
            arrastre.MouseLeave+=delegate{marca.Opacity=0;};
            arrastre.MouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){
                e.Handled=true;if(Mover!=null && e.LeftButton==MouseButtonState.Pressed)Mover();
            };
            g.MouseRightButtonUp+=delegate(object s,MouseButtonEventArgs e){e.Handled=true;if(Menu!=null)Menu();};
            g.Children.Add(arrastre);return g;
        }
        internal void MostrarLista(){
            EnLista=true;Dibujar();D.Aparecer(pagina);
        }
        internal void Abrir(Nota n){
            if(!Datos.Notas.Contains(n))return;
            Datos.Elegida=n.Id;EnLista=false;Cambio(false);Dibujar();D.Aparecer(pagina);
        }
        internal void Nueva(){
            var n=Datos.Nueva();Abrir(n);Enfocar(Titulo);
        }
        static void Enfocar(TextBox t){
            t.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(delegate{
                if(!t.IsVisible)return;
                t.Focus();t.CaretIndex=t.Text.Length;t.BringIntoView();
            }));
        }
        void Lista(){
            var panel=new StackPanel{Margin=new Thickness(20,0,19,12)};
            var titulo=D.Texto("Mis notas",28,texto,true);
            titulo.FontWeight=FontWeights.Bold;titulo.Margin=new Thickness(2,0,0,10);panel.Children.Add(titulo);
            if(Datos.Notas.Count==0)panel.Children.Add(Boton(D.Texto("+ Crear una nota",15,oro),"Crear una nota",Nueva,0));
            foreach(var n in Datos.Notas.OrderByDescending(x=>x.Modificada)){
                var nota=n;
                var fila=new DockPanel{Margin=new Thickness(6,0,6,0)};
                var simbolo=D.Icono("notas",21,oro);simbolo.Margin=new Thickness(0,0,11,0);D.Add(fila,simbolo,Dock.Left);
                D.Add(fila,D.Icono("siguiente",15,gris),Dock.Right);
                var box=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,6,0)};
                var nombre=string.IsNullOrWhiteSpace(n.Titulo)?"Nueva nota":n.Titulo;
                box.Children.Add(D.Texto(nombre,15.5,texto,true));
                var resumen=n.Texto.Trim();
                if(resumen=="")resumen=string.Join(" · ",n.Tareas.Take(3).Select(t=>t.Texto));
                var segunda=D.Texto(string.IsNullOrWhiteSpace(resumen)?"Sin contenido":resumen.Replace('\r',' ').Replace('\n',' '),12.5,gris);
                segunda.Margin=new Thickness(0,4,0,0);box.Children.Add(segunda);
                fila.Children.Add(box);
                var item=Boton(fila,nombre,delegate{Abrir(nota);},0,62);fila.HorizontalAlignment=HorizontalAlignment.Stretch;
                panel.Children.Add(item);panel.Children.Add(new Border{Height=1,Background=linea});
            }
            pagina.Children.Add(D.Scroll(panel));
        }
        Grid Campo(TextBox caja,string valor,string ejemplo,double tam,Brush color,bool varias,Action<string> aplicar){
            caja.Text=valor;caja.Template=plantilla;
            caja.IsUndoEnabled=true;caja.FontSize=tam;caja.Foreground=color;caja.CaretBrush=oro;
            caja.Background=Brushes.Transparent;caja.BorderThickness=new Thickness(0);
            caja.Padding=new Thickness(0);caja.AcceptsReturn=varias;
            caja.TextWrapping=varias?TextWrapping.Wrap:TextWrapping.NoWrap;
            caja.VerticalContentAlignment=VerticalAlignment.Center;
            caja.VerticalAlignment=VerticalAlignment.Center;
            caja.SelectionBrush=oro;caja.SelectionOpacity=.38;
            caja.MinHeight=tam*1.4;
            AutomationProperties.SetName(caja,ejemplo);
            var guia=D.Texto(ejemplo,tam,gris);guia.Margin=new Thickness(2,0,0,0);
            guia.FontWeight=caja.FontWeight;guia.IsHitTestVisible=false;
            guia.Visibility=valor.Length==0?Visibility.Visible:Visibility.Collapsed;
            caja.TextChanged+=delegate{
                guia.Visibility=caja.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
                aplicar(caja.Text);Cambio();
            };
            var g=new Grid();g.Children.Add(caja);g.Children.Add(guia);return g;
        }
        void Editor(){
            var n=Datos.Actual;
            var contenido=D.Filas(24,-1,51);
            fecha=D.Texto(Fecha(n),11.8,gris);fecha.HorizontalAlignment=HorizontalAlignment.Center;
            fecha.Margin=new Thickness(0,0,0,8);D.Row(contenido,fecha,0);
            var caja=new StackPanel{Margin=new Thickness(20,0,18,6)};
            Titulo=new TextBox{FontWeight=FontWeights.Bold,MaxLength=90};
            caja.Children.Add(Campo(Titulo,n.Titulo,"Nueva nota",25.5,texto,false,v=>n.Titulo=v));
            Cuerpo=new TextBox{Margin=new Thickness(0,2,0,2)};
            caja.Children.Add(Campo(Cuerpo,n.Texto,"Escribí algo…",15,sub,true,v=>n.Texto=v));
            Titulo.PreviewKeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Enter){e.Handled=true;Cuerpo.Focus();}};
            filas=new StackPanel{Margin=new Thickness(2,9,0,0)};caja.Children.Add(filas);
            D.Row(contenido,D.Scroll(caja),1);
            var pie=new DockPanel{Margin=new Thickness(15,0,19,0)};
            var info=D.Fila();cuenta=D.Texto("",12,gris);
            relleno=new Border{Background=oro,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(2),Width=0};
            progreso=new Border{Height=4,Width=43,Background=linea,Child=relleno,CornerRadius=new CornerRadius(2),Margin=new Thickness(0,0,8,0)};
            info.Children.Add(progreso);info.Children.Add(cuenta);D.Add(pie,info,Dock.Right);
            var nueva=D.Fila();nueva.Children.Add(D.Icono("agregar",20,oro));
            var textoNuevo=D.Texto("Agregar tarea",14,oro);textoNuevo.Margin=new Thickness(6,0,0,0);nueva.Children.Add(textoNuevo);
            var boton=Boton(nueva,"Agregar tarea",delegate{Agregar(n.Tareas.Count);},124);
            boton.HorizontalAlignment=HorizontalAlignment.Left;pie.Children.Add(boton);
            D.Row(contenido,new Border{BorderBrush=linea,BorderThickness=new Thickness(0,1,0,0),Child=pie},2);
            pagina.Children.Add(contenido);Tareas();
        }
        internal void Agregar(int i){
            var tareas=Datos.Actual.Tareas;
            i=Math.Max(0,Math.Min(i,tareas.Count));tareas.Insert(i,new Pendiente());
            Cambio();Tareas(i);
        }
        internal void Quitar(int i){
            var tareas=Datos.Actual.Tareas;
            if(i<0||i>=tareas.Count)return;
            tareas.RemoveAt(i);Cambio();Tareas(Math.Max(0,i-1));
            if(tareas.Count==0)Enfocar(Cuerpo);
        }
        void Avance(){
            var tareas=Datos.Actual.Tareas;
            int k=tareas.Count(t=>t.Hecho),total=tareas.Count;
            cuenta.Text=total==0?"":k+" de "+total;
            progreso.Visibility=total==0?Visibility.Collapsed:Visibility.Visible;
            double ancho=total==0?0:43.0*k/total,desde=relleno.Width;
            relleno.Width=ancho;
            if(SystemParameters.ClientAreaAnimation && desde!=0)
                relleno.BeginAnimation(WidthProperty,new DoubleAnimation(desde,ancho,TimeSpan.FromMilliseconds(220)){FillBehavior=FillBehavior.Stop});
        }
        void Tareas(int enfocar=-1){
            filas.Children.Clear();
            var tareas=Datos.Actual.Tareas;
            for(int i=0;i<tareas.Count;i++){
                int num=i;var tarea=tareas[i];
                var fila=new DockPanel{MinHeight=36};
                var circulo=new Border{Width=21,Height=21,CornerRadius=new CornerRadius(11),BorderThickness=new Thickness(1.55)};
                var marca=D.Icono("ok",16,Claro?Brushes.White:D.B("292726"));circulo.Child=marca;
                var editar=new TextBox();
                Action pintar=delegate{
                    circulo.BorderBrush=tarea.Hecho?oro:gris;circulo.Background=tarea.Hecho?oro:Brushes.Transparent;
                    marca.Visibility=tarea.Hecho?Visibility.Visible:Visibility.Hidden;
                    editar.Foreground=tarea.Hecho?gris:texto;
                    editar.TextDecorations=tarea.Hecho?TextDecorations.Strikethrough:null;
                };
                var boton=Boton(circulo,"Marcar tarea",delegate{
                    tarea.Hecho=!tarea.Hecho;pintar();Avance();Cambio();D.Aparecer(circulo);
                },25,30);
                boton.Margin=new Thickness(-2,0,7,0);D.Add(fila,boton,Dock.Left);
                var quitar=Boton(D.Icono("x",14,gris),"Quitar tarea",delegate{Quitar(num);},21,23);
                quitar.Opacity=0;
                Action mostrar=delegate{quitar.Opacity=fila.IsMouseOver||fila.IsKeyboardFocusWithin?1:0;};
                fila.MouseEnter+=delegate{mostrar();};fila.MouseLeave+=delegate{mostrar();};
                fila.IsKeyboardFocusWithinChanged+=delegate{mostrar();};D.Add(fila,quitar,Dock.Right);
                editar.PreviewKeyDown+=delegate(object o,KeyEventArgs e){
                    if(e.Key==Key.Enter){e.Handled=true;Agregar(num+1);}
                    if(e.Key==Key.Back && editar.Text.Length==0){e.Handled=true;Quitar(num);}
                };
                var caja=Campo(editar,tarea.Texto,"Nueva tarea",15.5,texto,false,v=>tarea.Texto=v);
                editar.TextWrapping=TextWrapping.Wrap;
                fila.Children.Add(caja);filas.Children.Add(fila);pintar();
                if(num==enfocar)Enfocar(editar);
            }
            Avance();
        }
        internal void ActualizarOpacidad(int n){
            Config.OpacidadNotas=Perfil.Limite(n,35,100);ActualizarFondo();
            if(Aspecto!=null)Aspecto();
        }
        internal void Tema(bool claro){
            if(Config.NotasClaras==claro)return;
            Config.NotasClaras=claro;
            Dibujar();Opciones();
            if(Aspecto!=null)Aspecto();
        }
        void CerrarOpciones(){
            if(opciones==null)return;
            Children.Remove(opciones);opciones=null;
        }
        internal void Opciones(){
            if(opciones!=null){CerrarOpciones();return;}
            var fondo=new Grid{Background=Brushes.Transparent};
            var panel=new StackPanel{Margin=new Thickness(14,10,14,13)};
            var cab=new DockPanel();
            D.Add(cab,Boton(D.Icono("x",14,gris),"Cerrar",CerrarOpciones,24,24),Dock.Right);
            cab.Children.Add(D.Texto("Apariencia",14,texto,true));panel.Children.Add(cab);
            var modos=D.Fila();modos.Margin=new Thickness(0,11,0,16);
            for(int i=0;i<2;i++){
                bool claro=i==1;var nombre=claro?"Claro":"Oscuro";
                var elegir=Boton(D.Texto(nombre,13,claro==Claro?oro:sub,claro==Claro),nombre,delegate{Tema(claro);},99,31);
                modos.Children.Add(new Border{CornerRadius=new CornerRadius(8),Background=claro==Claro?linea:Brushes.Transparent,Child=elegir});
            }
            panel.Children.Add(modos);
            var porcentaje=D.Texto(Config.OpacidadNotas+" %",13,oro);
            var fila=new DockPanel();D.Add(fila,porcentaje,Dock.Right);
            fila.Children.Add(D.Texto("Opacidad",13,texto));panel.Children.Add(fila);
            var slider=D.Deslizador(35,100,1,Config.OpacidadNotas,delegate(int n){
                porcentaje.Text=n+" %";ActualizarOpacidad(n);
            });
            AutomationProperties.SetName(slider,"Opacidad de Notas");
            slider.Margin=new Thickness(0,6,0,1);panel.Children.Add(slider);
            if(!EnLista){
                var separador=new Border{Background=linea,Height=1,Margin=new Thickness(0,10,0,5)};
                panel.Children.Add(separador);
                var filaBorrar=D.Fila();var rojo=D.B(Claro?"B62827":"FF817A");
                filaBorrar.Children.Add(D.Icono("borrar",18,rojo));
                var leyenda=D.Texto("Eliminar nota",13,rojo);leyenda.Margin=new Thickness(8,0,0,0);filaBorrar.Children.Add(leyenda);
                panel.Children.Add(Boton(filaBorrar,"Eliminar nota",Eliminar,0,28));
            }
            var caja=new Border{Background=baseSolida,CornerRadius=new CornerRadius(18),BorderThickness=new Thickness(1),
                BorderBrush=linea,Width=232,Child=panel,VerticalAlignment=VerticalAlignment.Top,HorizontalAlignment=HorizontalAlignment.Right,
                Margin=new Thickness(0,48,14,0),Effect=new DropShadowEffect{BlurRadius=17,Opacity=.28,ShadowDepth=4}};
            fondo.Children.Add(caja);
            fondo.MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
                if(e.OriginalSource==fondo){e.Handled=true;CerrarOpciones();}
            };
            opciones=new Border{Child=fondo};
            Children.Add(opciones);D.Aparecer(caja);
        }
        internal void Eliminar(){
            var n=Datos.Actual;if(n==null)return;
            indiceBorrado=Datos.Notas.IndexOf(n);borrada=n;Datos.Notas.Remove(n);
            Datos.Elegida=Datos.Notas.Count>0?Datos.Notas[0].Id:null;
            Cambio(false);MostrarLista();
            var fila=D.Fila();fila.Margin=new Thickness(14,4,5,4);
            var mensaje=D.Texto("Nota eliminada",13,texto);mensaje.Margin=new Thickness(0,0,10,0);fila.Children.Add(mensaje);
            fila.Children.Add(Boton(D.Texto("Deshacer",13,oro,true),"Deshacer",Deshacer,79,30));
            aviso.Background=Claro?D.B("F3EBDF"):D.B("38373D");aviso.Child=fila;aviso.Visibility=Visibility.Visible;
            deshacer.Stop();deshacer.Start();D.Aparecer(aviso);
        }
        void Olvidar(){deshacer.Stop();borrada=null;aviso.Visibility=Visibility.Collapsed;}
        internal void Deshacer(){
            if(borrada==null)return;
            var n=borrada;Olvidar();
            Datos.Notas.Insert(Math.Min(indiceBorrado,Datos.Notas.Count),n);Abrir(n);
        }
    }
}
