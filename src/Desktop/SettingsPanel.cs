using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Bruma
{
    internal sealed partial class Estudio
    {
        FrameworkElement Opcion(string nombre,bool v,Action<bool> accion){
            var g=new DockPanel{Height=35};
            D.Add(g,D.Switch(v,accion,nombre),Dock.Right);g.Children.Add(D.Texto(nombre,13,D.Blanco));
            return g;
        }
        FrameworkElement Rango(string etiqueta,int v,int min,int max,int paso,Action<int> cambio){
            var fila=new DockPanel{Height=38};
            var texto=D.Texto(v+" %",12.5,D.Azul,true);texto.Width=54;texto.TextAlignment=TextAlignment.Right;
            D.Add(fila,texto,Dock.Right);
            var nombre=D.Texto(etiqueta);nombre.Width=128;
            D.Add(fila,nombre,Dock.Left);
            var s=D.Deslizador(min,max,paso,v,delegate(int n){texto.Text=n+" %";cambio(n);});
            AutomationProperties.SetName(s,etiqueta);fila.Children.Add(s);return fila;
        }
        FrameworkElement Colores(string titulo,string valor,string[] tonos,Action<string> elegir){
            var g=new DockPanel{Height=38};
            var fila=D.Fila();D.Add(g,fila,Dock.Right);
            for(int i=0;i<=tonos.Length;i++){
                bool personalizado=i==tonos.Length;
                string hex=personalizado?valor:tonos[i];
                bool elegido=personalizado?!tonos.Contains(valor):hex==valor;
                var b=new Border{CornerRadius=new CornerRadius(15),Width=26,Height=26,Padding=new Thickness(2),Margin=new Thickness(2,0,0,0),
                    BorderThickness=new Thickness(1.5),BorderBrush=elegido?D.Azul:Brushes.Transparent};
                var nombre=personalizado?Idioma.T("Elegir color")+" · #"+valor:"#"+hex;
                var fondo=personalizado&&!elegido?(Brush)new LinearGradientBrush(D.C("FFB752"),D.C("52B6FF"),55){GradientStops={new GradientStop(D.C("EC81CA"),.5)}}:D.B(hex);
                var muestra=new Border{CornerRadius=new CornerRadius(13),BorderBrush=D.B("43FFFFFF"),BorderThickness=new Thickness(1),Background=fondo};
                if(personalizado)muestra.Child=D.Icono("plus",14,Brushes.White);
                b.Child=muestra;b.ToolTip=nombre;
                D.Pulsable(b,nombre,delegate{
                    if(personalizado){PersonalizarColor(titulo,valor,elegir);return;}
                    elegir(hex);Cambiar(true);
                },Brushes.Transparent,D.Suave);
                fila.Children.Add(b);
            }
            g.Children.Add(D.Texto(titulo,12.5));
            return g;
        }
        sealed class Propietario : System.Windows.Forms.IWin32Window {public IntPtr Handle {get;set;}}
        void PersonalizarColor(string titulo,string valor,Action<string> elegir){
            var p=Modal(titulo,346);
            var bloque=new Border{Height=65,CornerRadius=new CornerRadius(9),Background=D.B(valor)};p.Children.Add(bloque);
            var caja=new TextBox{Text="#"+valor,MaxLength=7};
            var campo=D.CampoTexto(caja,"#RRGGBB");campo.Margin=new Thickness(0,10,0,9);p.Children.Add(campo);
            var aviso=D.Texto("Usá seis dígitos hexadecimales.",12,D.Sec);
            p.Children.Add(aviso);
            caja.TextChanged+=delegate{
                var v=Perfil.Hex(caja.Text);
                bloque.Background=v==null?D.Campo:D.B(v);
                aviso.Text=v==null?"Revisá el color. Ejemplo #86CCFF":"#"+v;
            };
            var selector=D.Boton("Abrir paleta de Windows",delegate{
                using(var dlg=new System.Windows.Forms.ColorDialog()){
                    dlg.FullOpen=true;dlg.Color=System.Drawing.ColorTranslator.FromHtml("#"+(Perfil.Hex(caja.Text)??valor));
                    var dueño=new Propietario{Handle=new System.Windows.Interop.WindowInteropHelper(this).Handle};
                    if(dlg.ShowDialog(dueño)==System.Windows.Forms.DialogResult.OK)caja.Text="#"+(dlg.Color.ToArgb() & 0xffffff).ToString("X6");
                }
            });
            selector.Margin=new Thickness(0,10,0,0);p.Children.Add(selector);
            Action guardar=delegate{
                var v=Perfil.Hex(caja.Text);if(v==null){aviso.Text="Revisá el color. Ejemplo #86CCFF";return;}
                elegir(v);CerrarModal();Cambiar(true);
            };
            caja.KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Enter){e.Handled=true;guardar();}};
            Accion(p,"Usar color",guardar);caja.Focus();caja.SelectAll();
        }
        FrameworkElement Elegir(string etiqueta,string valor,string[] opciones,Action<int> usar){
            var fila=new DockPanel{Height=39};
            var b=new Border{Padding=new Thickness(10,0,9,0),Height=28,VerticalAlignment=VerticalAlignment.Center,CornerRadius=new CornerRadius(6)};
            var interior=D.Fila();interior.Children.Add(D.Texto(valor,12.5,D.Blanco,true));
            var i=D.Icono("desplegar",15);i.Margin=new Thickness(9,0,0,0);interior.Children.Add(i);b.Child=interior;
            D.Pulsable(b,etiqueta,delegate{
                var m=UI.Menu();
                for(int k=0;k<opciones.Length;k++){
                    int indice=k;
                    UI.Item(m,(valor==opciones[k]?"✓   ":"     ")+Idioma.T(opciones[k]),delegate{usar(indice);Cambiar(true);});
                }
                m.PlacementTarget=b;m.Placement=PlacementMode.Bottom;m.IsOpen=true;
            },D.Campo,D.Suave);
            D.Add(fila,b,Dock.Right);fila.Children.Add(D.Texto(etiqueta));return fila;
        }
        internal void UsarModulo(int indice,bool valor){
            if(indice==7)actual.Mascota=valor;
            else if(indice>=4){
                var m=actual.Modulos[indice-4];m.Activo=valor;
                if(valor)actual.Anclar(indice-4,m.Sitio);
            }else if(indice==0){actual.Barra=valor;if(!valor)actual.Liberar(1);}
            else if(indice==1)actual.Widget=valor;
            else if(indice==2){actual.Isla=valor;if(!valor)actual.Liberar(2);}
            else actual.Notas=valor;
            pestana=indice;pendiente=true;Refrescar();scrollOpciones.ScrollToTop();
        }
        ScrollViewer scrollOpciones;
        Escena muestra;
        VistaNotas muestraNotas;
        void TiempoPersonal(){
            var p=Modal("Duración del temporizador",369);
            Explicar(p,"Indicá minutos y segundos, desde 00:01 hasta 180:00.");
            var campo=new TextBox{Text=Cuenta.Formato(actual.SegundosFoco),MaxLength=6};
            p.Children.Add(D.CampoTexto(campo,"MM:SS"));
            var opciones=D.Fila();opciones.Margin=new Thickness(0,13,0,9);
            foreach(var m in Cuenta.Preset){
                int n=m;
                var b=D.Boton(n+" min",delegate{campo.Text=Cuenta.Formato(n*60);},"",0,74,30);
                b.Margin=new Thickness(0,0,7,0);opciones.Children.Add(b);
            }
            p.Children.Add(opciones);var mensaje=D.Texto("",12,D.B("FFBB82"));p.Children.Add(mensaje);
            Action usar=delegate{
                int s=Cuenta.Leer(campo.Text);
                if(s==0){mensaje.Text="Probá con 07:30 para siete minutos y medio.";return;}
                actual.SegundosFoco=s;CerrarModal();Cambiar(true);
            };
            campo.KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Enter){e.Handled=true;usar();}};
            Accion(p,"Usar tiempo",usar);campo.Focus();campo.SelectAll();
        }
        void Propiedades(){
            double previo=scrollOpciones==null?0:scrollOpciones.VerticalOffset;
            panelDerecho.Children.Clear();
            var cuerpo=new StackPanel{Margin=new Thickness(28,23,28,23)};
            var cab=new DockPanel{Margin=new Thickness(0,0,0,16)};
            bool on=Activo(pestana);
            var estado=D.Texto(on?"Activado":"Desactivado",12,on?D.B("95E9D6"):D.Sec,true);
            D.Add(cab,new Border{Child=estado,Background=on?D.B("1B3B38"):D.Campo,Padding=new Thickness(11,4,11,4),CornerRadius=new CornerRadius(13)},Dock.Right);
            cab.Children.Add(D.Texto(nombres[pestana],23,D.Blanco,true));cuerpo.Children.Add(cab);
            muestra=null;muestraNotas=null;
            if(pestana>=4){
                if(pestana==7)ConfigurarGato(cuerpo);else ConfigurarTarjeta(cuerpo,pestana-4);
                scrollOpciones=D.Scroll(cuerpo);panelDerecho.Children.Add(scrollOpciones);
                if(previo>0)scrollOpciones.ScrollToVerticalOffset(previo);
                return;
            }
            if(pestana==3){
                muestraNotas=new VistaNotas(actual,Cuaderno.Ejemplo()){IsHitTestVisible=false,Focusable=false};
                KeyboardNavigation.SetTabNavigation(muestraNotas,KeyboardNavigationMode.None);
                var caja=new Viewbox{Child=muestraNotas,Stretch=Stretch.Uniform,Margin=new Thickness(12,9,12,9)};
                var fondo=new LinearGradientBrush(D.C("283D63"),D.C("524568"),58);
                fondo.GradientStops.Add(new GradientStop(D.C("A27E89"),.44));
                cuerpo.Children.Add(new Border{Height=267,Background=fondo,Child=caja,CornerRadius=new CornerRadius(12)});
            }else{
                muestra=new Escena(actual,pestana){Height=pestana==2?new double[]{153,214,180,245}[actual.ModoIsla]:141};
                cuerpo.Children.Add(muestra);
            }
            var grupo=new StackPanel{Margin=new Thickness(0,12,0,0)};
            var a=actual;var op=a.Opciones;bool barra=pestana==0;
            var ajustes=new StackPanel();
            if(barra){
                ajustes.Children.Add(Opcion("Ocultar automáticamente",op.Ocultar,delegate(bool v){op.Ocultar=v;Cambiar();}));
                ajustes.Children.Add(Opcion("Reproductor multimedia",a.Musica,delegate(bool v){a.Musica=v;Cambiar();}));
                ajustes.Children.Add(Opcion("Clima por hora",a.Clima,delegate(bool v){a.Clima=v;Cambiar();}));
                ajustes.Children.Add(Elegir("Alineación",op.Izquierda?"Izquierda":"Centro",new[]{"Centro","Izquierda"},delegate(int n){op.Izquierda=n==1;}));
                ajustes.Children.Add(Colores("Color de barra",a.ColorReal,Perfil.Tonos,v=>a.FondoBarra=v));
                ajustes.Children.Add(Rango("Opacidad",a.Opacidad,0,100,1,delegate(int n){a.Opacidad=n;Cambiar();}));
                var extra=D.Boton("Más opciones de la barra",Avanzado,"ajustes",0,0,33);extra.Margin=new Thickness(0,6,0,0);
                ajustes.Children.Add(extra);
            }else if(pestana==3){
                ajustes.Children.Add(Elegir("Apariencia",a.NotasClaras?"Claro":"Oscuro",new[]{"Oscuro","Claro"},n=>a.NotasClaras=n==1));
                ajustes.Children.Add(Rango("Opacidad",a.OpacidadNotas,35,100,1,n=>{a.OpacidadNotas=n;Cambiar();}));
                ajustes.Children.Add(Elegir("Posición",Perfil.Posiciones[a.PosicionNotas],Perfil.Posiciones.Take(a.PosicionNotas==4?5:4).ToArray(),n=>a.PosicionNotas=n));
                ajustes.Children.Add(Opcion("Siempre encima",a.NotasEncima,v=>{a.NotasEncima=v;Cambiar();}));
                Explicar(ajustes,"Arrastrá la cabecera para mover la nota. Los cambios de la vista previa se guardan al confirmar.");
            }else if(pestana==2){
                ajustes.Children.Add(Elegir("Vista inicial",Perfil.Modos[a.ModoIsla],Perfil.Modos,n=>a.ModoIsla=n));
                ajustes.Children.Add(Colores("Color de isla",a.FondoIsla,new[]{"090C12","112943","231832","39242A","133432","F5F7FA"},v=>a.FondoIsla=v));
                ajustes.Children.Add(Colores("Acento",a.Acento,Perfil.Acentos,v=>a.Acento=v));
                ajustes.Children.Add(Rango("Opacidad",a.OpacidadIsla,0,100,1,delegate(int n){a.OpacidadIsla=n;Cambiar();}));
                ajustes.Children.Add(Rango("Tamaño",a.EscalaIsla,75,150,5,delegate(int n){a.EscalaIsla=n;Cambiar();}));
                var tiempo=new DockPanel{Height=39};
                D.Add(tiempo,D.Boton(Cuenta.Formato(a.SegundosFoco),TiempoPersonal,"editar",0,101,30),Dock.Right);
                tiempo.Children.Add(D.Texto("Temporizador"));ajustes.Children.Add(tiempo);
                ajustes.Children.Add(Elegir("Posición",Perfil.Anclas[a.AnclaIsla],Perfil.Anclas,n=>a.AnclaIsla=n));
                ajustes.Children.Add(Opcion("Ver estado al pasar el puntero",a.Pasar,v=>{a.Pasar=v;Cambiar();}));
                ajustes.Children.Add(Opcion("Ocultar en pantalla completa",a.FueraDeJuegos,v=>{a.FueraDeJuegos=v;Cambiar();}));
                ajustes.Children.Add(Opcion("Visualizador de audio",a.Reaccion,v=>{a.Reaccion=v;Cambiar();}));
                ajustes.Children.Add(Opcion("Mostrar clima",a.ClimaIsla,v=>{a.ClimaIsla=v;Cambiar();}));
            }else{
                ajustes.Children.Add(Opcion("Mostrar canción y portada",!a.SoloHora,delegate(bool v){a.SoloHora=!v;Cambiar(true);}));
                ajustes.Children.Add(Rango("Tamaño",a.Tamano,75,175,5,delegate(int n){a.Tamano=n;Cambiar();}));
                ajustes.Children.Add(Colores("Color de texto",a.TextoReal,Perfil.Letras,v=>a.TintaWidget=v));
                ajustes.Children.Add(Rango("Opacidad",a.OpacidadWidget,5,100,1,delegate(int n){a.OpacidadWidget=n;Cambiar();}));
                ajustes.Children.Add(Elegir("Posición",Perfil.Posiciones[a.Posicion],Perfil.Posiciones.Take(a.Posicion==4?5:4).ToArray(),delegate(int n){a.Posicion=n;}));
                ajustes.Children.Add(Opcion("Siempre encima",a.Encima,delegate(bool v){a.Encima=v;Cambiar();}));
                ajustes.Children.Add(Opcion("Mostrar segundos",a.SegundosWidget,delegate(bool v){a.SegundosWidget=v;Cambiar();}));
                ajustes.Children.Add(Opcion("Bloquear posición",a.Bloqueado,delegate(bool v){a.Bloqueado=v;Cambiar();}));
                if(!a.SoloHora){
                    ajustes.Children.Add(Opcion("Animar cambios de portada",!a.SinAnimacion,delegate(bool v){a.SinAnimacion=!v;Cambiar();}));
                    ajustes.Children.Add(Opcion("Mantener portada en pausa",a.ConPausa,delegate(bool v){a.ConPausa=v;Cambiar();}));
                }
            }
            grupo.Children.Add(ajustes);cuerpo.Children.Add(grupo);
            scrollOpciones=D.Scroll(cuerpo);panelDerecho.Children.Add(scrollOpciones);
            if(previo>0)scrollOpciones.ScrollToVerticalOffset(previo);
        }
        void CerrarModal(){
            modal.Children.Clear();modal.Visibility=Visibility.Collapsed;
            foreach(UIElement c in raiz.Children)if(c!=modal)c.IsEnabled=true;
        }
        StackPanel Modal(string titulo,double ancho=394){
            modal.Children.Clear();modal.Visibility=Visibility.Visible;
            foreach(UIElement c in raiz.Children)if(c!=modal)c.IsEnabled=false;
            var cuerpo=new StackPanel();
            var box=new Border{Child=cuerpo,Padding=new Thickness(20,16,20,21),Width=ancho,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,
                Background=D.Panel,BorderBrush=D.B("434E60"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(14)};
            var cab=new DockPanel{Margin=new Thickness(0,0,0,12)};
            var b=D.Ico("x","Cerrar",CerrarModal);
            D.Add(cab,b,Dock.Right);cab.Children.Add(D.Texto(titulo,19,D.Blanco,true));cuerpo.Children.Add(cab);
            modal.Children.Add(box);b.Focus();D.Aparecer(box);return cuerpo;
        }
        void Accion(StackPanel cuerpo,string texto,Action aceptar){
            var fila=D.Fila();fila.HorizontalAlignment=HorizontalAlignment.Right;fila.Margin=new Thickness(0,14,0,0);
            fila.Children.Add(D.Boton("Cancelar",CerrarModal,"",3,94,35));fila.Children.Add(D.Boton(texto,aceptar,"",1,115,35));
            cuerpo.Children.Add(fila);
        }
        void Explicar(StackPanel p,string texto){
            var txt=D.Texto(texto,13,D.Sec);
            txt.TextWrapping=TextWrapping.Wrap;txt.LineHeight=19;txt.Margin=new Thickness(0,0,0,12);
            p.Children.Add(txt);
        }
        void Ajustes(){
            var p=Modal("Ajustes de Bruma",421);
            var l=D.Boton(Idioma.T("Idioma")+"   ·   "+Idioma.Nombres[Idioma.Actual],Idiomas);
            l.Margin=new Thickness(0,0,0,9);p.Children.Add(l);
            if(!motor.Prueba){
                var b=Opcion("Iniciar con Windows",InicioSesion.Activo,delegate(bool v){
                    InicioSesion.Set(v);
                    actual.SignIn=InicioSesion.Activo;
                    if(motor.Activo!=null){motor.Activo.SignIn=actual.SignIn;motor.GuardarActivo();}
                    else{motor.Catalogo.Elegido.SignIn=actual.SignIn;try{motor.Guardar();}catch(Exception error){Motor.Error(error);}}
                    Ajustes();
                });
                p.Children.Add(b);
                Explicar(p,"Al iniciar sesión se carga la última combinación confirmada. Mantené la carpeta de Bruma en su ubicación.");
            }else Explicar(p,"Modo de prueba. Los cambios de esta sesión son temporales.");
            p.Children.Add(D.LineaH());
            var instrucciones=D.Texto("Cómo volver al panel",14,D.Blanco,true);
            instrucciones.Margin=new Thickness(0,15,0,8);p.Children.Add(instrucciones);
            Explicar(p,"Abrí Bruma.exe otra vez o hacé clic derecho en la cabecera de Notas, la isla, el reloj o la barra y elegí «Abrir Bruma». Para salir usá Ctrl + Alt + F11.");
            p.Children.Add(D.LineaH());
            var version=D.Texto("Bruma 3.8.0   ·   Windows 11   ·   64 bits",12,D.Sec);
            version.Margin=new Thickness(0,14,0,0);p.Children.Add(version);
            if(motor.EnMarcha){var b=D.Boton("Restaurar Windows y salir",motor.Salir,"power");b.Margin=new Thickness(0,16,0,0);p.Children.Add(b);}
        }
        void Avanzado(){
            var opciones=actual.Opciones.Copia();
            var p=Modal("Opciones de la barra",411);
            var lista=new StackPanel();
            lista.Children.Add(Opcion("Buscar",opciones.Buscar,v=>opciones.Buscar=v));
            lista.Children.Add(Opcion("Vista de tareas",opciones.Vista,v=>opciones.Vista=v));
            lista.Children.Add(Opcion("Widgets de Windows",opciones.Widgets,v=>opciones.Widgets=v));
            lista.Children.Add(Opcion("Idioma del teclado",opciones.Idioma,v=>opciones.Idioma=v));
            lista.Children.Add(Opcion("Estado de red",opciones.Red,v=>opciones.Red=v));
            lista.Children.Add(Opcion("Batería si está disponible",!opciones.SinBateria,v=>opciones.SinBateria=!v));
            lista.Children.Add(Opcion("Segundos en el reloj",opciones.Segundos,v=>opciones.Segundos=v));
            lista.Children.Add(Opcion("Mostrar escritorio en la esquina",!opciones.SinEsquina,v=>opciones.SinEsquina=!v));
            lista.Children.Add(Opcion("Resaltar avisos de aplicaciones",!opciones.SinAvisos,v=>opciones.SinAvisos=!v));
            lista.Children.Add(Opcion("Archivos recientes",!opciones.SinRecientes,v=>opciones.SinRecientes=!v));
            var sv=D.Scroll(lista);sv.MaxHeight=Math.Max(100,ActualHeight-190);p.Children.Add(sv);
            Accion(p,"Aceptar",delegate{actual.Opciones=opciones;CerrarModal();Cambiar(true);});
        }
    }
}
