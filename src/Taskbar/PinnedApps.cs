using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Shapes;

namespace Bruma
{
    internal sealed partial class Barra
    {
        internal List<Acceso> fijas=new List<Acceso>(),todas=new List<Acceso>();
        string firma;
        Point inicio;
        Acceso presionada,arrastrada;
        IntPtr foco;
        internal Action CambiarNotas;
        internal Func<bool> VerNotas;
        Border IconoNotas(){
            var panel=new Grid();
            var dibujo=new Grid{Height=24,Width=24,Margin=new Thickness(0,0,0,2)};
            dibujo.Children.Add(new Border{Background=D.B("FFFCF4"),CornerRadius=new CornerRadius(5)});
            dibujo.Children.Add(new Border{Background=new LinearGradientBrush(D.C("FFE681"),D.C("FFBB2B"),90),
                Height=7,VerticalAlignment=VerticalAlignment.Top,CornerRadius=new CornerRadius(5,5,0,0)});
            for(int j=0;j<3;j++)dibujo.Children.Add(new Border{Background=D.B("C2BEC0"),Height=.7,
                VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(2,11+4*j,2,0)});
            panel.Children.Add(dibujo);
            bool visible=VerNotas!=null && VerNotas();
            panel.Children.Add(new Border{Height=3,Width=visible?16:5,CornerRadius=new CornerRadius(1.5),
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,
                Background=visible?UI.Azul:UI.Suave,Margin=new Thickness(0,0,0,1)});
            var b=UI.Boton(42,visible?"Ocultar Notas":"Mostrar Notas",panel,CambiarNotas);
            System.Windows.Automation.AutomationProperties.SetAutomationId(b,"Bruma.Notas");
            return b;
        }
        internal bool Agregar(string ruta,int indice)
        {
            if(!Aplicaciones.Valida(ruta) || Aplicaciones.Clave(ruta)==Aplicaciones.Clave(Programa.Exe))return false;
            var a=Aplicaciones.Crear(ruta,true);
            if(fijas.Any(b=>Aplicaciones.Equivalentes(a,b) || Aplicaciones.Clave(b.Ruta)==Aplicaciones.Clave(ruta)))return false;
            fijas.Insert(indice<0?fijas.Count:Math.Min(fijas.Count,indice),a);
            return true;
        }
        void Guardar()
        {
            prefs.Pines=fijas.Select(p=>p.Ruta).ToList();
            if(!prueba)prefs.Guardar();
            firma=null;
            Actualizar(Aplicaciones.Abiertas(HayCarpetas));
            tolerar=reloj.Elapsed.TotalSeconds+1.2;
        }
        void Actualizar(List<Tarea> tareas)
        {
            var h=Win.GetForegroundWindow();
            if(h!=hwnd && (vistas==null || h!=new System.Windows.Interop.WindowInteropHelper(vistas).Handle)) foco=h;
            todas=Aplicaciones.Agrupar(fijas,todas,tareas);
            if(avisos.Count>0)foreach(var id in avisos.Keys.ToArray()){
                if(id==foco || !tareas.Any(t=>t.H==id && t.Pid==avisos[id])){avisos.Remove(id);firma=null;}
            }
            string nueva=string.Join("|",todas.Select(a=>a.Id+"-"+a.Fijo+"-"+string.Join(",",a.Ventanas.Select(v=>v.H.ToString()+(v.H==foco?"*":"")))));
            if(nueva!=firma && presionada==null) {firma=nueva;Ordenar();}
            if(vistas!=null)ColocarVistas();
        }
        internal void Ordenar()
        {
            var marcado=Keyboard.FocusedElement as Border;
            var antes=marcado==null?null:marcado.Tag as Acceso;
            centro.Children.Clear();
            bool conMusica=musica.Actual!=null;
            double reserva=Reserva(), espacio=Math.Max(0,Width-reserva);
            int huecos=Math.Max(2,(int)Math.Floor((espacio-8)/44));
            extrasInicio=AccesosPrevios(huecos);
            bool conNotas=estilo!=null && estilo.Notas && CambiarNotas!=null && huecos>extrasInicio+1;
            int max=Math.Max(1,huecos-extrasInicio-(conNotas?1:0));
            bool mas=todas.Count>max;
            int cant=Math.Min(todas.Count,mas?max-1:max);
            double largo=44*(extrasInicio+cant+(mas?1:0)+(conNotas?1:0));
            double x=prefs.Izquierda?8:Math.Max(6,Math.Min((Width-largo)/2,espacio-largo-4));
            double derecha=Math.Max(0,espacio-x-largo-10);
            double izquierda=Math.Max(0,x-20);
            bool aIzquierda=derecha<156 && izquierda>derecha;
            double cabida=aIzquierda?izquierda:derecha;
            double anchoMusica=cabida>=118?Math.Min(226,cabida):cabida>=48?44:0;
            centro.HorizontalAlignment=HorizontalAlignment.Left;
            centro.Margin=new Thickness(Math.Round(x),0,0,0);
            musica.HorizontalAlignment=aIzquierda?HorizontalAlignment.Left:HorizontalAlignment.Right;
            musica.Margin=aIzquierda?new Thickness(10,0,0,0):new Thickness(0,0,reserva,0);
            musica.Width=conMusica?anchoMusica:0;
            PonerInicio(extrasInicio);
            foreach(var a in todas.Take(cant)) centro.Children.Add(BotonApp(a));
            if(conNotas)centro.Children.Add(IconoNotas());
            if(mas) {
                var icono=UI.Texto("•••",14,UI.Blanco,true);icono.HorizontalAlignment=HorizontalAlignment.Center;
                centro.Children.Add(UI.Boton(42,"Más aplicaciones",icono,delegate{
                    var m=UI.Menu();
                    foreach(var a in todas.Skip(cant)) {
                        var item=a;
                        UI.Item(m,item.Nombre,delegate{Ejecutar(item);});
                        UI.Item(m,item.Fijo?"   Desanclar "+item.Nombre:"   Anclar "+item.Nombre,delegate{Fijar(item);});
                    }
                    Mostrar(m);
                }));
            }
            if(antes!=null && BotonDe(antes)!=null)BotonDe(antes).Focus();
        }
        Border BotonApp(Acceso a)
        {
            var panel=new Grid();
            bool activa=a.Ventanas.Any(w=>w.H==foco);
            if(!activa && Pendiente(a))MostrarAviso(panel);
            FrameworkElement img;
            if(a.Icono!=null) {
                img=new Image{Source=a.Icono,Width=24,Height=24,Stretch=Stretch.Uniform};
                RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
            } else {
                var t=UI.Texto(string.IsNullOrEmpty(a.Nombre)?"·":a.Nombre.Substring(0,1).ToUpperInvariant(),15,UI.Blanco,true);
                t.HorizontalAlignment=HorizontalAlignment.Center;
                img=new Border{Child=t,Width=24,Height=24,Background=UI.Color("476481"),CornerRadius=new CornerRadius(6),HorizontalAlignment=HorizontalAlignment.Center};
            }
            var mover=new TranslateTransform(0,-1);
            img.RenderTransform=mover;
            panel.Children.Add(img);
            if(a.Ventanas.Count>0) panel.Children.Add(new Border{Height=3,Width=activa?17:(a.Ventanas.Count>1?10:6),
              Background=activa?UI.Azul:UI.Color("889BAFC1"),CornerRadius=new CornerRadius(1.5),
              HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,1)});
            Brush baseApp=activa?UI.Activo:Brushes.Transparent;
            var b=new Border{Width=42,Height=40,VerticalAlignment=VerticalAlignment.Center,Background=baseApp,Margin=new Thickness(1,0,1,0),
                CornerRadius=new CornerRadius(7),Child=panel,Cursor=Cursors.Hand,Tag=a,ToolTip=a.Ventanas.Count==0?a.Nombre:null};
            ToolTipService.SetInitialShowDelay(b,440);
            b.MouseEnter+=delegate{b.Background=UI.Encima; mover.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-3,TimeSpan.FromSeconds(.14)));};
            b.MouseLeave+=delegate{b.Background=baseApp;mover.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-1,TimeSpan.FromSeconds(.17)));};
            b.PreviewMouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e) {
                ignorar=a;OcultarVistas();inicio=e.GetPosition(this);presionada=a;b.CaptureMouse();e.Handled=true;
            };
            b.LostMouseCapture+=delegate{ if(presionada==a)presionada=null; };
            b.PreviewMouseLeftButtonUp+=delegate(object s,MouseButtonEventArgs e) {
                bool abrir=presionada==a && b.IsMouseOver;
                presionada=null;b.ReleaseMouseCapture();e.Handled=true;
                if(abrir)Ejecutar(a);
            };
            b.MouseMove+=delegate(object s,MouseEventArgs e) {
                if(presionada!=a || e.LeftButton!=MouseButtonState.Pressed || (e.GetPosition(this)-inicio).Length<6)return;
                presionada=null; b.ReleaseMouseCapture();
                arrastrada=a;soltando=true;
                try {DragDrop.DoDragDrop(b,new DataObject("Bruma.Pin",a.Id),DragDropEffects.Move);}
                finally {soltando=false;arrastrada=null;}
            };
            b.MouseRightButtonUp+=delegate(object s,MouseButtonEventArgs e){e.Handled=true;if(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))MenuVentana(a);else MenuApp(a);};
            TeclasApp(b,a);
            return b;
        }
        static string Cortar(string s,int max){return s.Length<=max?s:s.Substring(0,max-1)+"…";}
        void Ejecutar(Acceso a)
        {
            if(Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift) && AdmiteAdministrador(a)){
                ComoAdministrador(a);return;
            }
            if(a.Ventanas.Count==0 || (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) && !string.IsNullOrEmpty(a.Ruta)))
                VentanaNueva(a);
            else if(a.Ventanas.Count>1 && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))CambiarVentana(a);
            else if(a.Ventanas.Count==1) {
                var h=a.Ventanas[0].H;
                if(Aplicaciones.Vigente(a.Ventanas[0]))Win.Frente(h,foco==h);
            } else {ignorar=null;VerVistas(a);}
        }
        void Fijar(Acceso a)
        {
            if(a.Fijo)fijas.Remove(a);
            else if(!string.IsNullOrEmpty(a.Ruta))Agregar(a.Ruta,-1);
            Guardar();
        }
        void MenuApp(Acceso a)
        {
            var m=UI.Menu();
            AgregarRecientes(m,a);
            foreach(var v in a.Ventanas) {
                var t=v;var h=v.H;
                UI.Item(m,(foco==h?"•  ":"")+Cortar(v.Titulo,66),delegate{if(Aplicaciones.Vigente(t))Win.Frente(h,false);});
            }
            if(a.Ventanas.Count>0) UI.Separar(m);
            if(!string.IsNullOrEmpty(a.Ruta)) {
                UI.Item(m,"Abrir "+a.Nombre,delegate{Aplicaciones.Abrir(a.Ruta);});
                UI.Item(m,a.Fijo?"Desanclar de la barra":"Anclar a la barra",delegate{ Fijar(a); });
            }
            MasAcciones(m,a);
            if(a.Ventanas.Count==1){
                var t=a.Ventanas[0];
                UI.Item(m,"Cerrar ventana",delegate{AccionVista(t,true);});
            }
            Mostrar(m);
        }
        void AlArrastrar(object s,DragEventArgs e)
        {
            e.Effects=arrastrada!=null?DragDropEffects.Move:e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;
            e.Handled=true;tolerar=reloj.Elapsed.TotalSeconds+1;
        }
        internal static int Indice(double x,int n)
        {
            return Math.Max(0,Math.Min(n,(int)Math.Floor((x-44)/44)));
        }
        void AlSoltar(object s,DragEventArgs e)
        {
            int donde=Indice(e.GetPosition(centro).X-44*(extrasInicio-1),fijas.Count);
            if(arrastrada!=null) {
                if(arrastrada.Fijo) {
                    fijas.Remove(arrastrada);fijas.Insert(Math.Min(donde,fijas.Count),arrastrada);
                } else if(!string.IsNullOrEmpty(arrastrada.Ruta))Agregar(arrastrada.Ruta,donde);
                e.Effects=DragDropEffects.Move;
            } else if(e.Data.GetDataPresent(DataFormats.FileDrop)){
                var rutas=e.Data.GetData(DataFormats.FileDrop) as string[];
                if(rutas!=null)foreach(string r in rutas) if(Agregar(r,donde))donde++;
                e.Effects=DragDropEffects.Copy;
            }
            e.Handled=true;Guardar();
        }
    }
}
