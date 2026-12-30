// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
namespace Bruma {
 internal sealed class VentanaJuego {
  internal int Pid;
  internal string Nombre,Ruta;
  internal long Inicio,Ram;
  internal IntPtr Ventana;
  internal bool Elegida;
 }
 internal sealed class TemporalJuego {
  internal string Nombre;
  internal long Bytes,Modificado;
 }
 internal static class Limpieza {
  // Solo aplicaciones de usuario conocidas con ventana normal. La selección
  // vale para esa instancia, nunca para procesos abiertos posteriormente.
  static readonly string[] admitidas={"chrome","msedge","firefox","brave","opera","vivaldi","iexplore",
   "discord","discordptb","discordcanary","telegram","whatsapp","slack","teams","ms-teams","zoom",
   "spotify","applemusic","deezer","obsidian","notion","skype","signal","dropbox",
   "thunderbird","messenger","outlook","olk","msteams","skypeapp","opera_gx","tidal","line","audible"};
  internal static bool Permitida(string nombre,string ruta){
   if(string.IsNullOrWhiteSpace(ruta)||string.IsNullOrWhiteSpace(nombre)||!admitidas.Contains(nombre.ToLowerInvariant()))return false;
   string x=ruta.ToLowerInvariant();
   if(!Path.GetFileName(ruta).Equals(nombre+".exe",StringComparison.OrdinalIgnoreCase))return false;
   if(x.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows).ToLowerInvariant()+@"\"))return false;
   return !new[]{"wallpaper","lively","wepaper","rainmeter","wallhaven","deskscapes","dynamic theme","walloop","plastuer","wallper","bruma"}.Any(s=>x.Contains(s));
  }
  static VentanaJuego Leer(Process p,int sesion){
   try{
    if(p.SessionId!=sesion||!admitidas.Contains(p.ProcessName.ToLowerInvariant())||p.MainWindowHandle==IntPtr.Zero)return null;
    string ruta=p.MainModule.FileName;
    if(!Permitida(p.ProcessName,ruta))return null;
    return new VentanaJuego{Pid=p.Id,Inicio=p.StartTime.ToUniversalTime().Ticks,Nombre=p.ProcessName,Ruta=ruta,Ventana=p.MainWindowHandle,Ram=p.WorkingSet64};
   }catch{return null;}
  }
  internal static List<VentanaJuego> Candidatas(){
   var lista=new List<VentanaJuego>();int sesion;
   using(var app=Process.GetCurrentProcess())sesion=app.SessionId;
   foreach(var p in Process.GetProcesses())using(p){
    var dato=Leer(p,sesion);if(dato!=null)lista.Add(dato);
   }
   return lista.OrderByDescending(x=>x.Ram).ToList();
  }
  internal static bool Misma(VentanaJuego v,VentanaJuego ahora){
   return v.Elegida&&ahora!=null&&v.Pid==ahora.Pid&&v.Inicio==ahora.Inicio&&v.Ventana==ahora.Ventana&&
    string.Equals(v.Ruta,ahora.Ruta,StringComparison.OrdinalIgnoreCase)&&Permitida(ahora.Nombre,ahora.Ruta);
  }
  internal static async Task<int> Cerrar(List<VentanaJuego> seleccion){
   var solicitadas=new List<Process>();
   int sesion;using(var app=Process.GetCurrentProcess())sesion=app.SessionId;
   try{
    foreach(var v in seleccion.Where(x=>x.Elegida)){
     Process p=null;
     try{
      p=Process.GetProcessById(v.Pid);
      if(Misma(v,Leer(p,sesion))&&p.CloseMainWindow()){solicitadas.Add(p);p=null;}
     }catch{}finally{if(p!=null)p.Dispose();}
    }
    if(solicitadas.Count>0)await Task.Delay(2100).ConfigureAwait(false);
    int cerradas=0;
    foreach(var p in solicitadas)try{if(p.HasExited)cerradas++;}catch{}
    return cerradas;
   }finally{foreach(var p in solicitadas)p.Dispose();}
  }
  static string Carpeta{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Temp");}}
  internal static bool Elegible(FileInfo f,string raiz,DateTime utc){
   try{
    var dir=new DirectoryInfo(raiz);
    return string.Equals(dir.FullName,f.DirectoryName,StringComparison.OrdinalIgnoreCase)&&
     (dir.Attributes&FileAttributes.ReparsePoint)==0&&f.Exists&&
     (f.Attributes&(FileAttributes.ReparsePoint|FileAttributes.Directory|FileAttributes.Hidden|FileAttributes.System|FileAttributes.ReadOnly))==0&&
     f.Extension.Equals(".tmp",StringComparison.OrdinalIgnoreCase)&&f.LastWriteTimeUtc<utc.AddDays(-7)&&f.LastAccessTimeUtc<utc.AddDays(-7);
   }catch{return false;}
  }
  internal static List<TemporalJuego> Revisar(){
   var tmp=new List<TemporalJuego>();string raiz=Carpeta;var hoy=DateTime.UtcNow;
   try{
    foreach(var f in new DirectoryInfo(raiz).EnumerateFiles("*.tmp",SearchOption.TopDirectoryOnly)){
     try{if(Elegible(f,raiz,hoy))tmp.Add(new TemporalJuego{Nombre=f.Name,Bytes=f.Length,Modificado=f.LastWriteTimeUtc.Ticks});}catch{}
    }
   }catch{}
   return tmp;
  }
  internal static long Borrar(IEnumerable<TemporalJuego> lista){
   long bytes=0;var raiz=Carpeta;
   foreach(var elemento in lista)try{
    if(Path.GetFileName(elemento.Nombre)!=elemento.Nombre)continue;
    var f=new FileInfo(Path.Combine(raiz,elemento.Nombre));
    if(!Elegible(f,raiz,DateTime.UtcNow)||f.Length!=elemento.Bytes||f.LastWriteTimeUtc.Ticks!=elemento.Modificado)continue;
    using(var archivo=new FileStream(f.FullName,FileMode.Open,FileAccess.Read,FileShare.None,4096,FileOptions.DeleteOnClose)){bytes+=archivo.Length;}
   }catch{}
   return bytes;
  }
  internal static string Tam(long bytes){
   if(bytes<0)return "—";if(bytes==0)return "0 B";if(bytes<1048576)return Math.Ceiling(bytes/1024.0)+" KB";
   return bytes>=1073741824?(bytes/1073741824.0).ToString("0.0")+" GB":(bytes/1048576.0).ToString("0.##")+" MB";
  }
 }
 internal sealed partial class Estudio {
  bool limpiando;
  internal void CambioCabecera(){
   raiz.Children.RemoveAt(0);var cab=Cabecera();cab.IsEnabled=modal.Visibility!=Visibility.Visible;Grid.SetRow(cab,0);raiz.Children.Insert(0,cab);
  }
  async void VerGaming(){
   var p=Modal("Gaming",492);
   var espera=D.Texto("Revisando aplicaciones…",14,D.Sec);p.Children.Add(espera);
   try{
    if(motor.Prueba){p.Children.Clear();PanelJuego(p,new List<VentanaJuego>(),new List<TemporalJuego>(),-1);}
    else{
     var candidatos=await Task.Run(()=>Limpieza.Candidatas());var tmp=await Task.Run(()=>Limpieza.Revisar());
     p.Children.Clear();PanelJuego(p,candidatos,tmp,MuestreadorRendimiento.DisponibleAhora());
    }
   }catch{p.Children.Clear();p.Children.Add(D.Texto("No se pudo completar la revisión."));p.Children.Add(D.Boton("Cerrar",CerrarModal));}
  }
  internal void PanelJuego(StackPanel p,List<VentanaJuego> apps,List<TemporalJuego> archivos,long libre){
   var contenido=new StackPanel();
   var lienzo=D.Scroll(contenido);lienzo.MaxHeight=Math.Max(270,Math.Min(544,ActualHeight>100?ActualHeight-152:520));p.Children.Add(lienzo);
   var a=new DockPanel{Height=46};var titulo=D.Texto("Gaming",20,D.Blanco,true);
   D.Add(a,D.Boton("×",CerrarModal,"",0,32,30),Dock.Right);a.Children.Add(titulo);contenido.Children.Add(a);
   var area=D.Filas(23,34);D.Row(area,D.Texto("RAM disponible",13,D.Sec),0);
   var ram=D.Texto(Limpieza.Tam(libre),22,D.Azul,true);D.Row(area,ram,1);
   contenido.Children.Add(new Border{Background=D.Campo,Padding=new Thickness(14,9,14,10),CornerRadius=new CornerRadius(12),Child=area,Margin=new Thickness(0,0,0,12)});
   Explicar(contenido,"Gaming reduce la actividad de Bruma. Solo se pide cerrar las apps elegidas una vez. Windows y los fondos animados quedan fuera.");
   bool temporal=false;long total=archivos.Sum(x=>x.Bytes);
   var opciones=new StackPanel();contenido.Children.Add(opciones);
   int cantidad=0;var m=D.Texto("",12,D.Azul,true);
   Action actualizar=delegate{cantidad=apps.Count(x=>x.Elegida);m.Text=Idioma.T("Cerrar al activar")+"   ·   "+cantidad;};
   actualizar();var filaApps=new DockPanel();var lista=new StackPanel();
   Action llenar=delegate{
   lista.Children.Clear();
   foreach(var app in apps){
    var dato=app;var opcion=Opcion(app.Nombre+"    ·    "+Limpieza.Tam(app.Ram),dato.Elegida,v=>{dato.Elegida=v;actualizar();});
    opcion.ToolTip=app.Ruta;lista.Children.Add(opcion);
   }
   };
   llenar();
   if(apps.Count>0){
    var acciones=D.Fila();
    foreach(bool todas in new[]{true,false}){
     bool v=todas;
     var b=D.Boton(v?"Todas":"Ninguna",delegate{foreach(var app in apps)app.Elegida=v;llenar();actualizar();},"",3,85,28);
     acciones.Children.Add(b);
    }
    D.Add(filaApps,acciones,Dock.Right);
   }
   filaApps.Children.Add(m);opciones.Children.Add(filaApps);
   if(apps.Count==0)lista.Children.Add(D.Texto(motor.Prueba?"Modo de prueba":"Sin aplicaciones compatibles",13,D.Sec));
   var scroll=D.Scroll(lista);scroll.MaxHeight=124;scroll.Margin=new Thickness(0,6,0,7);opciones.Children.Add(scroll);
   opciones.Children.Add(D.LineaH());
   if(archivos.Count>0&&total>0){
    var fila=Opcion(Idioma.T("Borrar temporales")+"   ·   "+archivos.Count+"   ·   "+Limpieza.Tam(total),false,v=>temporal=v);
    opciones.Children.Add(fila);
    Explicar(opciones,"Solo archivos .tmp sin uso hace más de 7 días en la carpeta temporal local.");
   }
   var info=D.Texto("Se limpia la caché de Bruma. Guardá tu trabajo antes de cerrar apps.",12.5,D.Sec);
   info.TextWrapping=TextWrapping.Wrap;info.Margin=new Thickness(0,9,0,10);contenido.Children.Add(info);
   var botones=new Grid();contenido.Children.Add(botones);
   Action terminar=delegate{motor.ModoJuego(false);CambioCabecera();VerGaming();};
   Action pintar=null;
   pintar=delegate{
    botones.Children.Clear();
    var boton=D.Boton(motor.Gaming?"Salir de Gaming":"Limpiar y activar Gaming",async delegate{
     if(limpiando||motor.Prueba||motor.EnVista)return;
     if(motor.Gaming){terminar();return;}
     if((cantidad>0||temporal)&&MessageBox.Show(this,
       Idioma.F("Cerrar {0} apps y borrar {1} de temporales. ¿Continuar?",cantidad,Limpieza.Tam(temporal?total:0)),
       "Bruma · Gaming",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
     limpiando=true;opciones.IsEnabled=false;botones.IsEnabled=false;info.Text=Idioma.T("Limpiando…");
     try{
      var antes=MuestreadorRendimiento.DisponibleAhora();motor.ModoJuego(true);CambioCabecera();
      Pincel.Vaciar();Jardin.Pincel.Vaciar();
      var n=await Task.Run(()=>Limpieza.Cerrar(apps));
      var bytes=temporal?await Task.Run(()=>Limpieza.Borrar(archivos)):0;
      GC.Collect(1,GCCollectionMode.Optimized,false);
      var ahora=MuestreadorRendimiento.DisponibleAhora();
      ram.Text=Limpieza.Tam(antes)+"   →   "+Limpieza.Tam(ahora);
      info.Text=Idioma.F("Cerradas {0}/{1} · Temporales {2}",n,cantidad,Limpieza.Tam(bytes));
      if(n<cantidad)info.Text+="   "+Idioma.T("Algunas apps siguen abiertas.");
     }catch{info.Text=Idioma.T("No se pudo completar la revisión.");}
     finally{limpiando=false;botones.IsEnabled=true;pintar();}
    },"",1,0,40);
    opciones.IsEnabled=!motor.Gaming&&!motor.Prueba&&!limpiando;
    boton.IsEnabled=!motor.Prueba&&!limpiando;
    if(!boton.IsEnabled)boton.Opacity=.56;
    botones.Children.Add(boton);
   };
   pintar();
  }
 }
}
