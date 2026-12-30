using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Threading;
using System.Web.Script.Serialization;

namespace Bruma {
    internal sealed class Pendiente {
        public string Texto{get;set;}
        public bool Hecho{get;set;}
        public Pendiente(){Texto="";}
    }
    internal sealed class Nota {
        public string Id{get;set;}
        public string Titulo{get;set;}
        public string Texto{get;set;}
        public List<Pendiente> Tareas{get;set;}
        public long Modificada{get;set;}
        public Nota(){
            Id=Guid.NewGuid().ToString("N");Titulo=Texto="";
            Tareas=new List<Pendiente>();Modificada=DateTime.UtcNow.Ticks;
        }
    }
    internal sealed class Cuaderno {
        public List<Nota> Notas{get;set;}
        public string Elegida{get;set;}
        internal Nota Actual {get{return Notas.FirstOrDefault(n=>n.Id==Elegida)??Notas.FirstOrDefault();}}
        internal Nota Nueva(){
            var n=new Nota();Notas.Insert(0,n);Elegida=n.Id;return n;
        }
        internal static Cuaderno Vacio(){
            var datos=new Cuaderno{Notas=new List<Nota>()};datos.Nueva();return datos;
        }
        internal static Cuaderno Ejemplo(){
            var datos=Vacio();var n=datos.Actual;
            n.Titulo="Picnic";n.Texto="Sunday, 11 AM";
            foreach(string t in new[]{"Blanket","Sandwiches","Lemonade","Frisbee"})
                n.Tareas.Add(new Pendiente{Texto=t,Hecho=n.Tareas.Count==0});
            return datos;
        }
        static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=64*1024*1024};}
        internal string Serializar(){return Json().Serialize(this);}
        internal Cuaderno Copia(){return Leer(Serializar());}
        internal static Cuaderno Leer(string s){
            var c=Json().Deserialize<Cuaderno>(s);
            if(c==null || c.Notas==null)throw new InvalidDataException();
            var ids=new HashSet<string>();
            foreach(var n in c.Notas){
                if(n==null || string.IsNullOrEmpty(n.Id) || !ids.Add(n.Id) || n.Tareas==null ||
                    n.Titulo==null || n.Texto==null || n.Tareas.Any(t=>t==null || t.Texto==null) ||
                    n.Modificada<0 || n.Modificada>DateTime.MaxValue.Ticks)throw new InvalidDataException();
            }
            return c;
        }
    }

    // La vista previa trabaja sobre una copia. Cancelar no modifica el archivo ni la nota en uso.
    internal sealed class ArchivoNotas:IDisposable {
        readonly string ruta;
        readonly DispatcherTimer demora=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(450)};
        Cuaderno real,ensayo;
        bool pendiente,cambioEnsayo,recuperado,advertido;
        internal Action<Exception> Avisar;
        internal ArchivoNotas(string archivo){
            ruta=archivo;
            demora.Tick+=delegate{Guardar();};
        }
        internal Cuaderno Datos{
            get{
                if(real==null)real=Cargar();
                return ensayo??real;
            }
        }
        Cuaderno Cargar(){
            if(ruta==null)return Cuaderno.Ejemplo();
            foreach(string f in new[]{ruta,ruta+".bak"}){
                if(!File.Exists(f))continue;
                try{
                    var datos=Cuaderno.Leer(File.ReadAllText(f));
                    recuperado=f!=ruta;
                    return datos;
                }catch(Exception){ }
            }
            if(File.Exists(ruta)||File.Exists(ruta+".bak"))
                throw new IOException("No se pudo abrir el archivo de notas ni su copia. Se conservaron ambos archivos en "+Path.GetDirectoryName(ruta)+".");
            return Cuaderno.Vacio();
        }
        internal void Probar(){
            if(ensayo!=null)throw new InvalidOperationException();
            Guardar();ensayo=Datos.Copia();cambioEnsayo=false;
        }
        internal void Cancelar(){ensayo=null;cambioEnsayo=false;}
        internal void Confirmar(){
            if(ensayo==null)return;
            real=ensayo;ensayo=null;
            if(cambioEnsayo)pendiente=true;
            cambioEnsayo=false;
            Guardar();
        }
        internal void Cambio(){
            if(ensayo!=null){cambioEnsayo=true;return;}
            pendiente=true;
            demora.Stop();demora.Start();
        }
        internal void Guardar(){
            demora.Stop();
            if(!pendiente||ruta==null||real==null)return;
            try{
                var json=real.Serializar();
                Directory.CreateDirectory(Path.GetDirectoryName(ruta));
                var tmp=ruta+".nuevo";
                File.WriteAllText(tmp,json);
                if(File.Exists(ruta))File.Replace(tmp,ruta,recuperado?null:ruta+".bak");
                else File.Move(tmp,ruta);
                pendiente=recuperado=advertido=false;
                demora.Interval=TimeSpan.FromMilliseconds(450);
            }catch(Exception ex){
                demora.Interval=TimeSpan.FromSeconds(5);demora.Start();
                if(!advertido && Avisar!=null){
                    advertido=true;
                    Avisar(new IOException("No se pudieron guardar las notas. Dejá Bruma abierto mientras se reintenta.\n"+ex.Message));
                }
            }
        }
        public void Dispose(){Cancelar();Guardar();demora.Stop();}
    }
}
