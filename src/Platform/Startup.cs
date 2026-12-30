using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;

namespace Bruma
{
    // Opción voluntaria del menú. Un acceso directo del usuario, sin servicio ni elevación.
    internal static class InicioSesion
    {
        const string Nombre="Bruma - Barra de tareas.lnk";
        const string Firma="Bruma · Barra de tareas de inicio de sesión";
        static string Carpeta{get{return Environment.GetFolderPath(Environment.SpecialFolder.Startup);}}
        internal static bool Activo { get{try{return Estado(Carpeta)==1;}catch(Exception){return false;}} }
        static object Leer(object enlace,string campo)
        {
            return enlace.GetType().InvokeMember(campo,BindingFlags.GetProperty,null,enlace,null);
        }
        static void Escribir(object enlace,string campo,string dato)
        {
            enlace.GetType().InvokeMember(campo,BindingFlags.SetProperty,null,enlace,new object[]{dato});
        }
        static int Enlace(string ruta,bool crear)
        {
            object shell=null,enlace=null;
            try {
                var tipo=Type.GetTypeFromProgID("WScript.Shell",true);
                shell=Activator.CreateInstance(tipo);
                enlace=tipo.InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{ruta});
                if(crear){
                    Escribir(enlace,"TargetPath",Programa.Exe);
                    Escribir(enlace,"WorkingDirectory",Programa.Directorio);
                    Escribir(enlace,"Arguments","--sesion");
                    Escribir(enlace,"Description",Firma);
                    enlace.GetType().InvokeMember("Save",BindingFlags.InvokeMethod,null,enlace,null);
                    return 1;
                }
                if(Convert.ToString(Leer(enlace,"Description"))!=Firma ||
                   Convert.ToString(Leer(enlace,"Arguments"))!="--sesion")return -1;
                return string.Equals(Programa.Exe,Convert.ToString(Leer(enlace,"TargetPath")),StringComparison.OrdinalIgnoreCase)?1:2;
            }finally{
                if(enlace!=null)Marshal.ReleaseComObject(enlace);
                if(shell!=null)Marshal.ReleaseComObject(shell);
            }
        }
        internal static int Estado(string carpeta)
        {
            if(string.IsNullOrWhiteSpace(carpeta))return -1;
            string ruta=Path.Combine(carpeta,Nombre);
            return File.Exists(ruta)?Enlace(ruta,false):0;
        }
        internal static void Configurar(string carpeta,bool activar)
        {
            int estado=Estado(carpeta);
            if(estado<0)throw new IOException("La carpeta de Inicio no está disponible o contiene otro acceso con ese nombre.");
            string ruta=Path.Combine(carpeta,Nombre);
            if(activar) {
                if(!Directory.Exists(carpeta))throw new IOException("No se encontró la carpeta de Inicio.");
                Enlace(ruta,true);
                if(Estado(carpeta)!=1)throw new IOException("No se pudo verificar el acceso de inicio.");
            }else if(estado==1)File.Delete(ruta);
        }
        internal static void Alternar(){Set(!Activo);}
        internal static bool DefaultFor(bool? previous,bool installed){
            return installed||!previous.HasValue;
        }
        internal static void Set(bool active)
        {
            try {Configurar(Carpeta,active);}
            catch(Exception e){MessageBox.Show("No se pudo cambiar el inicio automático.\n"+e.GetBaseException().Message,"Bruma");}
        }
    }
}
