using System;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using System.Threading;
using System.Linq;
using System.Web.Script.Serialization;
using System.Collections.Generic;

[assembly: AssemblyTitle("Bruma")]
[assembly: AssemblyDescription("Windows desktop widgets, taskbar and media island")]
[assembly: AssemblyProduct("Bruma")]
[assembly: AssemblyVersion("3.8.2.0")]
// Bruma también se ejecuta suelta. Sin esta marca el CLR puede usar las
// opciones de red heredadas al no encontrar Bruma.exe.config.
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace Bruma
{
    internal sealed class Preferencias
    {
        public List<string> Pines {get;set;}
        public bool Ocultar {get;set;}
        public bool Buscar {get;set;}
        public bool Vista {get;set;}
        public bool Widgets {get;set;}
        public bool Izquierda {get;set;}
        public bool Segundos {get;set;}
        public bool SinEsquina {get;set;}
        public bool Idioma {get;set;}
        public bool Red {get;set;}
        public bool SinBateria {get;set;}
        public bool SinAvisos {get;set;}
        public bool SinRecientes {get;set;}
        public Preferencias(){ Ocultar=true; }
        internal Action<Preferencias> Guardado;
        internal Preferencias Copia(){var p=(Preferencias)MemberwiseClone();p.Pines=null;p.Guardado=null;return p;}
        static string Archivo {get{return Path.Combine(Programa.Datos,"preferencias.json");}}
        internal static Preferencias Leer()
        {
            try { if(File.Exists(Archivo)) {
                var p=new JavaScriptSerializer().Deserialize<Preferencias>(File.ReadAllText(Archivo));
                if(p!=null && p.Pines!=null)return p;
            } } catch(Exception){}
            return new Preferencias{Pines=Aplicaciones.Iniciales()};
        }
        internal void Guardar()
        {
            try {
                string tmp=Archivo+".nuevo";
                File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(this));
                if(File.Exists(Archivo))File.Replace(tmp,Archivo,null);else File.Move(tmp,Archivo);
                if(Guardado!=null)Guardado(this);
            } catch(Exception e){MessageBox.Show("No se pudieron guardar los cambios.\n"+e.Message,"Bruma");}
        }
    }
    internal static class Programa
    {
        internal static readonly string Exe=Assembly.GetExecutingAssembly().Location;
        internal static readonly string Directorio=Path.GetDirectoryName(Exe);
        internal static readonly string Datos=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BarraBruma");
internal static object Recurso(string nombre)
        {
            using (var archivo=Assembly.GetExecutingAssembly().GetManifestResourceStream(nombre))
                return System.Windows.Markup.XamlReader.Load(archivo);
        }
        internal const string Abrir=@"Local\Bruma.Estudio.Abrir.v2";
        [STAThread]
        public static void Main(string[] args)
        {
            if(Puente.Procesar(args))return;
            if(args.Contains("--widget-demo") || args.Contains("--ejemplos")){Tarjeta.Demostrar();return;}
            if(args.Contains("--cuidar")){Relevo.Vigilar(args);return;}
            if(args.Contains("--restore") || args.Contains("--restaurar")){
                try{using(var e=EventWaitHandle.OpenExisting(Relevo.Salir)){e.Set();}}
                catch(WaitHandleCannotBeOpenedException){Relevo.Recuperar(true);}
                return;
            }
            bool prueba=args.Contains("--preview") || args.Contains("--prueba"),sesion=args.Contains("--sesion");
            bool primera;
            using(var unico=new Mutex(true,@"Local\Bruma.Barra.Unica.v1",out primera)){
                if(!primera){
                    if(sesion)return;
                    try{
                        using(var evento=EventWaitHandle.OpenExisting(Abrir))evento.Set();
                    }catch(WaitHandleCannotBeOpenedException){
                        MessageBox.Show("Cerrá la barra anterior con Ctrl + Alt + F11 y volvé a abrir Bruma.","Bruma");
                    }
                    return;
                }
                bool libre;
                using(var reloj=new Mutex(true,@"Local\Bruma.Widget.Reloj.1",out libre)){
                    if(!libre){MessageBox.Show("Cerrá el widget anterior desde su menú y volvé a abrir Bruma.","Bruma");return;}
                    using(var salir=new EventWaitHandle(false,EventResetMode.ManualReset,Relevo.Salir))
                    using(var abrir=new EventWaitHandle(false,EventResetMode.AutoReset,Abrir)){
                        try{
                            if(sesion && !prueba){
                                for(int i=0;i<120 && !Win.IsWindowVisible(Win.Original);i++)if(salir.WaitOne(250))return;
                            }
                            var app=new Application();
                            using(var motor=new Motor(app,salir,abrir,prueba)){
                                app.DispatcherUnhandledException+=delegate(object o,DispatcherUnhandledExceptionEventArgs e){
                                    e.Handled=true;
                                    motor.Dispose();
                                    Motor.Error(e.Exception);app.Shutdown();
                                };
                                app.Startup+=delegate{motor.Iniciar(sesion);};
                                app.Run();
                            }
                        }catch(Exception ex){Motor.Error(ex);}
                    }
                }
            }
        }
    }
}
