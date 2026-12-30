// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
namespace Bruma {
 internal static class Idioma {
  internal static readonly string[] Codigos={"es","en","ru","pl","pt","ko","ja","zh"};
  internal static readonly string[] Nombres={"Español","English","Русский","Polski","Português","한국어","日本語","简体中文"};
  static readonly Dictionary<string,string[]> textos=new Dictionary<string,string[]>(StringComparer.Ordinal);
  static readonly string archivo=Path.Combine(Programa.Datos,"idioma.txt");
  internal static int Actual=1;
  internal static string Codigo{get{return Codigos[Actual];}}
  internal static int Cantidad{get{return textos.Count;}}
  static Idioma(){
   using(var f=Assembly.GetExecutingAssembly().GetManifestResourceStream("Strings.txt"))
   using(var lector=new StreamReader(f)){
    string linea;
    while((linea=lector.ReadLine())!=null){
     if(string.IsNullOrWhiteSpace(linea))continue;
     string[] a=linea.Split('|');
     if(a.Length!=8||a.Any(x=>string.IsNullOrWhiteSpace(x)))throw new InvalidDataException(linea);
     textos.Add(a[0],a);
    }
   }
  }
  internal static void Iniciar(bool demo){
   Actual=1;
   if(demo)return;
   try{var n=Array.IndexOf(Codigos,File.ReadAllText(archivo).Trim());if(n>=0)Actual=n;}catch(IOException){}catch(UnauthorizedAccessException){}
  }
  internal static bool Cambiar(int n,bool demo){
   if(n<0||n>=Codigos.Length)return false;
   if(!demo)try{Directory.CreateDirectory(Programa.Datos);File.WriteAllText(archivo,Codigos[n]);}catch{return false;}
   Actual=n;return true;
  }
  internal static string T(string s){
   if(string.IsNullOrEmpty(s))return s;
   string[] fila;
   if(textos.TryGetValue(s,out fila))return fila[Actual];
   if(s=="Abrir Bruma…")return T("Abrir Bruma")+"…";
   int atajo=s.IndexOf("Win + ",StringComparison.Ordinal);
   if(atajo>0){
    var inicio=s.Substring(0,atajo).TrimEnd(' ','·');
    if(textos.TryGetValue(inicio,out fila))return fila[Actual]+"    "+s.Substring(atajo);
   }
   string limpio=s.Trim();
   if(limpio.Length!=s.Length&&textos.TryGetValue(limpio,out fila))return s.Replace(limpio,fila[Actual]);
   return s;
  }
  internal static string F(string s,params object[] a){return string.Format(CultureInfo.CurrentCulture,T(s),a);}
 }
 internal sealed partial class Estudio {
  void Idiomas(){
   var p=Modal("Idioma",432);
   var cuadro=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
   foreach(int n in new[]{1,0,2,3,4,5,6,7}){
    int i=n;
    var b=D.Boton(Idioma.Nombres[n],delegate{
     if(!Idioma.Cambiar(i,motor.Prueba)){MessageBox.Show(Idioma.T("No se pudo guardar."));return;}
     CerrarModal();CambioCabecera();Refrescar();
    },"",n==Idioma.Actual?1:0,0,45);
    b.Margin=new Thickness(4);cuadro.Children.Add(b);
   }
   p.Children.Add(cuadro);
  }
 }
}