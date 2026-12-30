// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;
namespace Bruma.Jardin {
internal sealed partial class Ficha {
 int paginaRopa;
 void Siguiente(int delta,int cant){
  int proxima=Math.Max(0,Math.Min(cant-1,paginaRopa+delta));
  if(proxima!=paginaRopa){paginaRopa=proxima;Cuerpo();}
 }
 static ScrollViewer Desplazar(UIElement pagina,double h){
  return new ScrollViewer{Content=pagina,Height=h,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,PanningMode=PanningMode.VerticalOnly,CanContentScroll=false};
 }
 void Lavar(){
  int i=Tina.Fase;
  string cual=new[]{"Primero, jabón","Ahora, agua","¡Listo el baño!"}[i];
  var grande=new Arte(86,83,b=>{b.Mover(0,0,1.48);if(i<2)Bano.Herramienta(b,i==1);else b.Estrella(0,0,1.45);b.Fin();});
  var t=U.Pila(Linea(U.Texto(cual,18,U.Tinta,true),U.Texto(i==2?"Completado":(i+1)+" / 2",14,U.Verde,true)),grande,
   U.Texto(durmiendo?Idioma.T("Despertar")+" · "+p.Apodo:new[]{"Arrastrá el jabón de la izquierda sobre su cuerpo.","Pasá la ducha de la derecha por toda la espuma.","¡Suave y con olorcito a limpio!"}[i],14,U.Sec,false,true),
   U.Margen(Barra(i==2?1:Tina.Porcentaje*.01,280),0,15,0,14));
  if(i==2||durmiendo)t.Children.Add(U.Boton(durmiendo?"Despertar":"Elegir ropa",()=>Ir(durmiendo?4:2)));
  else t.Children.Add(U.Texto(Tina.Porcentaje+" %",14,U.Verde,true,true));
  contenido.Children.Add(t);
 }
 internal void Vestir(){
  
  var categorias=new List<FrameworkElement>();var items=new List<FrameworkElement>();
  foreach(int pos in new[]{3,0,1,2,4}){
   int q=pos;var nombreCorto=Armario.Sitios[pos];
   var act=U.Boton(nombreCorto,()=>{paginaRopa=0;Sitio=q;Cuerpo();},pos==Sitio,32,12);
   act.ToolTip=Idioma.T(Armario.Sitios[pos]);categorias.Add(act);
  }
  var reparto=new Reparto(p);
  var ids=Enumerable.Range(0,Armario.Pieza.Length).Where(n=>Armario.Sitio(n)==Sitio).OrderByDescending(n=>p.Piezas.Contains(n)).ThenByDescending(n=>n>=50).ToList();
  if(Sitio==4)ids.Insert(0,-1);
  int paginas=(ids.Count+5)/6;
  paginaRopa=Math.Min(paginaRopa,paginas-1);
  foreach(int k in ids.Skip(paginaRopa*6).Take(6)){
   int id=k;bool propio=id==-1||p.Piezas.Contains(id),actual=p.Puestos[Sitio]==id;
   string nombrePieza=id<0?p.Nombre:Armario.Nombre(id);
   string caption=actual?(Sitio==4?"En casa":Sitio==2?"Con vos":"Puesto"):!propio?"Bloqueado":Armario.Conjunto(id)?"Conjunto":Sitio==4?"Elegir":"Usar";
   var insignia=U.Margen(U.Texto(caption,11,propio?U.Verde:"8D6A4C",true,true),0,0,0,4);
   var icono=U.Dibujo(id,79,53,.76);
   var nombreItem=U.Texto(nombrePieza,12,U.Tinta,true,true);nombreItem.TextWrapping=TextWrapping.NoWrap;
   var nombreVista=new Viewbox{StretchDirection=StretchDirection.DownOnly,MaxHeight=17,Child=nombreItem,Margin=new Thickness(4,0,4,0)};
   var dibujo=new Grid{Height=53};
   dibujo.Children.Add(icono);
   if(!propio){
    icono.Opacity=.21;
    dibujo.Children.Add(new Arte(36,35,b=>{
     b.Forma("M-7 -1 V-6 A7 7 0 1 1 7 -6 V-1",null,"605650",3);
     b.Caja(-11,-3,22,16,4,"FFE6A2","605650",2.6);
     b.E(0,3,2.6,2.6,"605650");b.Linea(0,4,0,8,"605650",2.5);
    }));
   }
   string detalle=propio?nombrePieza:Idioma.T(nombrePieza)+" · "+Idioma.F("{0} % por sobre",reparto.Prob(id).ToString("0.##"));
   var opcion=U.Pulso(U.Pila(dibujo,nombreVista,insignia),detalle,delegate{
    if(!propio){
     Mostrar(detalle);return;
    }
    if(Sala.Jugando){Mostrar("Esperá a que vuelva");return;}
    
    if(casa.Equipar(id)){Pet.Tocar();Cuerpo();}
   },actual?"D7F0DD":propio?miel:"F3EFE9","FFE2B7",16);
   opcion.Height=86;opcion.ClipToBounds=true;
   if(!propio)opcion.ToolTip=detalle;
   if(actual){opcion.BorderBrush=U.B("71AC8B");opcion.BorderThickness=new Thickness(1.5);opcion.ToolTip=Idioma.T(Sitio==4?"Tu mascota":"Tocá para quitar");}
   items.Add(opcion);
  }
  var ropa=U.Repartir(3,items.ToArray());ropa.Height=188;ropa.VerticalAlignment=VerticalAlignment.Top;
  var armario=U.Pila(U.Repartir(5,categorias.ToArray()),ropa);
  if(paginas>1){
   var puntos=U.Fila();puntos.HorizontalAlignment=HorizontalAlignment.Center;
   puntos.Children.Add(U.Margen(Chip("‹",()=>Siguiente(-1,paginas),U.Menta,U.Verde,27),0,0,10));
   for(int i=0;i<paginas;i++){
    int indice=i;bool activo=i==paginaRopa;
    var marca=U.Caja(null,activo?U.Verde:"D9D0BF",4);marca.Width=activo?18:7;marca.Height=7;
    puntos.Children.Add(U.Pulso(marca,"Página "+(i+1),()=>Siguiente(indice-paginaRopa,paginas),"FFFCF5",U.Menta,10,6));
   }
   puntos.Children.Add(U.Margen(Chip("›",()=>Siguiente(1,paginas),U.Menta,U.Verde,27),10));
   armario.Children.Add(puntos);
   armario.PreviewMouseWheel+=delegate(object o,System.Windows.Input.MouseWheelEventArgs e){e.Handled=true;Siguiente(e.Delta<0?1:-1,paginas);};
  }
  contenido.Children.Add(armario);
 }
 internal void Abrir(int lado,double desde){
  if(Sobre==null||Sobre.Premio>=0||p.Sobres<=0)return;
  int objeto=casa.Abrir();if(objeto<0)return;
  inicio=Pet.Tiempo;mostrado=probabilidades=false;
  Sobre.Desde=desde;Sobre.T=0;Sobre.Premio=objeto;Sobre.Lado=lado;Sobre.Disponible=false;Cuerpo();
 }
 void Sobres(){
  int n=Sobre.Premio;Sobre.Disponible=n<0&&p.Sobres>0;
  if(n>=0){
   if(!mostrado){contenido.Children.Add(Arriba(U.Texto("¿Qué habrá adentro?",18,U.Verde,true,true),52));return;}
   bool comida=n>=Armario.Comida;
   string premio=comida?Idioma.T(Rutina.Platos[n-Armario.Comida])+"  ×4":Armario.Pieza[n];
   string tipo=comida?"Ya está en tu despensa":Armario.Conjunto(n)?"Conjunto completo":Idioma.T(Armario.Sitios[Armario.Sitio(n)])+"  ·  "+Idioma.T(Armario.Rareza[Armario.Tipo[n]]);
   var t=U.Pila(U.Margen(U.Texto(tipo,14,U.Verde,true,true),0,12),U.Margen(U.Texto(premio,23,U.Tinta,true,true),0,3,0,20));
   t.Children.Add(U.Boton(comida?"Ir a comer":"Usar ahora",delegate{
    if(!comida){casa.Equipar(n);Sitio=Armario.Sitio(n);paginaRopa=0;}Ir(comida?0:2);
   }));
   t.Children.Add(U.Margen(U.Boton(p.Sobres>0?Idioma.T("Otro sobre")+"  ·  "+p.Sobres:"Volver",()=>Ir(p.Sobres>0?3:0),false),0,9));
   contenido.Children.Add(t);return;
  }
  var grupo=U.Pila(Linea(U.Texto("Picnic de abril",19,U.Tinta,true),U.Texto(Idioma.T("Sobres")+"  ×"+p.Sobres,14,U.Verde,true)));
  if(probabilidades){
   var r=new Reparto(p);var lineas=new List<FrameworkElement>();
   for(int j=0;j<6;j++)lineas.Add(U.Caja(Linea(U.Texto(Reparto.Grupos[j],12),U.Texto(r.GrupoPct(j).ToString("0.#")+" %",12,U.Verde,true)),miel,10,8));
   grupo.Children.Add(U.Margen(U.Repartir(2,lineas.ToArray()),0,10));
   grupo.Children.Add(U.Texto("Sin repetidos. Las chances se ajustan a tu colección.",12,U.Sec,false,true));
  }else{
   grupo.Children.Add(U.Margen(U.Texto(p.Sobres==0?"Ganás sobres al subir de nivel, al escribir y al hacer clic.":"Deslizá el dedo o el mouse por la línea de arriba para rasgar el sobre.",15,U.Sec),0,10,0,18));
   grupo.Children.Add(U.Boton(p.Sobres>0?"Abrir sobre":"Ver logros",delegate{if(p.Sobres>0)Abrir(1,0);else Ir(5);},true,41));
  }
  grupo.Children.Add(U.Margen(U.Boton(probabilidades?"Volver":"Ver probabilidades",delegate{probabilidades=!probabilidades;Cuerpo();},false,36),0,9));
  contenido.Children.Add(grupo);
 }
 static string HoraTexto(int t){return (t/60).ToString("00")+":"+(t%60).ToString("00");}
 FrameworkElement Reloj(bool cama){
  int t=cama?p.Cama:p.Alarma;
  Action<int> sumar=d=>{
   int s=(t+d+1440)%1440;
   if(s==(cama?p.Alarma:p.Cama))s=(s+d+1440)%1440;
   if(cama)p.Cama=s;else p.Alarma=s;
   p.Cafe=p.Despierto=0;casa.Cambiar();casa.Revisar(DateTime.Now);Cuerpo();
  };
  var linea=U.Fila(Chip("−",()=>sumar(-15)),U.Margen(U.Texto(HoraTexto(t),18,U.Tinta,true,true),8,0,8),Chip("+",()=>sumar(15)));
  linea.HorizontalAlignment=HorizontalAlignment.Center;
  return U.Caja(U.Pila(U.Margen(U.Texto(cama?"A la cama":"Alarma",13,U.Sec,true,true),0,0,0,6),linea),cama?lavanda:miel,17,9);
 }
 void Hora(){
  var cambio=U.Boton(p.Nocturno?"  Activado  ":"  Desactivado  ",delegate{
   p.Nocturno=!p.Nocturno;p.Cafe=p.Despierto=0;casa.Cambiar();casa.Revisar(DateTime.Now);Cuerpo();
  },p.Nocturno,32,12);
  var bloque=U.Pila(Linea(U.Texto("Horario de sueño",18,U.Tinta,true),cambio),U.Margen(U.Repartir(2,Reloj(true),Reloj(false)),0,12));
  if(durmiendo){
   Action<bool> levantar=cafe=>{casa.Despertar(DateTime.Now,cafe);Pet.Amanecer(cafe);Cuerpo();Mostrar(casa.Aviso);};
   bloque.Children.Add(U.Margen(U.Texto("¿Lo despertamos?",14,U.Sec,true,true),0,0,0,8));
   bloque.Children.Add(U.Repartir(2,U.Boton("Sonar alarma",()=>levantar(false)),U.Boton("Café  ·  30 min",()=>levantar(true),false)));
  }else bloque.Children.Add(U.Margen(U.Texto(p.Nocturno?"Se duerme y se despierta a la hora de tu PC. Podés despertarlo antes con una alarma o un café.":"Mientras esté desactivado, se queda despierto.",14,U.Sec,false,true),8,10,8));
  if(Ensayo&&!durmiendo)bloque.Children.Add(U.Margen(U.Boton("Probar siesta",delegate{
   casa.Dormido=true;Cuerpo();
  },false,33),0,8));
  contenido.Children.Add(bloque);
 }
 void Logros(){
  var listaLogros=new StackPanel();
  for(int i=0;i<Hogar.Id.Length;i++){
   bool listo=p.Logros.Contains(Hogar.Id[i]);
   var linea=U.Fila(U.Margen(U.Simbolo(listo?6:0,30),3,0,11),U.Pila(U.Texto(Hogar.Titulos[i],14,U.Tinta,true),U.Texto(Hogar.Logro[i],12,U.Sec)));
   listaLogros.Children.Add(U.Margen(U.Caja(linea,listo?U.Menta:"F6EFE2",15,9),0,0,0,7));
  }
  contenido.Children.Add(U.Pila(Linea(U.Texto(Idioma.T("Nivel")+" "+p.Nivel+"  ·  "+Idioma.T(p.Etapa),17,U.Tinta,true),U.Texto(p.Logros.Count+" / "+Hogar.Id.Length+" "+Idioma.T("Logros"),13,U.Verde,true)),
   U.Margen(U.Texto("Cada nivel te da 2 sobres y 6 porciones a elección.",13,U.Sec),0,4,0,10),Barra((p.Experiencia-p.Piso)/(double)(p.Meta-p.Piso),320),U.Margen(U.Texto(p.Experiencia+" / "+p.Meta+" XP",12,U.Verde,true,true),0,3,0,4),Desplazar(listaLogros,150)));
 }
}
}