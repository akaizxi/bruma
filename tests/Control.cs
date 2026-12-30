using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;
namespace Bruma.Jardin {
class Control {
 static void Ok(bool v,string s){if(!v)throw new Exception(s);}
 static void Foto(FrameworkElement e,string nom,int w=398,int h=624,double z=1){
    e.Measure(new Size(w,h));e.Arrange(new Rect(0,0,w,h));e.UpdateLayout();
    var bm=new RenderTargetBitmap((int)(w*z),(int)(h*z),96*z,96*z,PixelFormats.Pbgra32);
    bm.Render(e);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bm));
    using(var d=File.Create(nom+".png"))png.Save(d);
 }
 static Ficha Pet(int pagina,int prenda=50,int animal=34,int lugar=0,int amigo=16){
   var c=new Hogar(9);var p=c.Datos;
   p.Teclas=900;p.Packs=1;p.Lugar=lugar;p.Version=36;
   foreach(int n in new[]{animal,amigo,prenda,51,52})if(n>=0&&!p.Piezas.Contains(n))p.Piezas.Add(n);
   c.Equipar(animal);c.Equipar(prenda);if(amigo!=16)c.Equipar(amigo);
   Ok(p.Valida(),"invalid pet "+prenda);
   var m=new Mochi(c){Tiempo=1.1};
   var f=new Ficha(m,delegate{},delegate{},pagina);f.Paso();return f;
 }
 static void Bateria(){
   var c=new Hogar(91);var p=c.Datos;p.Version=36;
   Ok(p.Valida()&&Armario.Tipo.Length==62&&Armario.Pieza.Length==62,"armario");
   for(int i=0;i<500;i++)c.Pulso(i%2==0);
   Ok(p.Total==500&&p.Packs==2&&p.Sobres==8&&p.Almacen.Sum()==27,"progress");
   for(int i=0;i<3;i++){
    int antes=p.Sobres;p.Teclas=Hogar.Metas[i]-p.Clics-1;c.Pulso(true);
    Ok(p.Sobres>=antes+1+Hogar.Regalo[i]&&p.Logros.Contains(Hogar.Id[i+5]),"premio");
   }
   int comida=p.Almacen.Sum();int packs=p.Packs;
   Ok(c.Canjear(1)&&p.Packs==packs-1&&p.Almacen.Sum()==comida+6&&p.Saciedad==52,"canje");
   Ok(c.Alimentar(1)&&p.Almacen.Sum()==comida+5&&p.Saciedad==68,"comer");
   p.Saciedad=100;Ok(!c.Alimentar(1)&&p.Almacen.Sum()==comida+5,"lleno");
   c.Revisar(new DateTime(2026,12,29,23,9,0));Ok(c.Dormido,"cama");
   c.Despertar(new DateTime(2026,12,29,23,15,0),true);Ok(!c.Dormido,"cafe");
   c.Revisar(new DateTime(2026,12,29,23,46,0));Ok(c.Dormido,"fin cafe");
   c.Despertar(new DateTime(2026,12,29,23,48,0),false);Ok(!c.Dormido,"alarma");
   p.Sobres=300;
   for(int i=0;i<300;i++){
    int stock=p.Almacen.Sum();int prev=p.Piezas.Count;var r=new Reparto(p);
    Ok(Math.Abs(Enumerable.Range(0,65).Sum(j=>r.Prob(j))-100)<.00001,"probabilidades");
    int id=c.Abrir();Ok(id>=100?p.Almacen.Sum()==stock+4:prev+1==p.Piezas.Distinct().Count()&&p.Piezas.Contains(id),"drop");
   }
   Ok(p.Piezas.Count==62&&p.Valida()&&c.Abrir()==-1,"complete");
   for(int n=0;n<62;n++){Ok(c.Equipar(n)&&p.Valida(),"equipar "+n);Ok(c.Equipar(n)&&p.Valida(),"quitar "+n);}
   Console.WriteLine("OK 300 sobres, premios, 62 items, turnos y comidas");
   var folder=Guid.NewGuid().ToString();Directory.CreateDirectory(folder);
   var a=new Archivo(Path.Combine(folder,"nuevo"));var viejo=Path.Combine(folder,"anterior.json");
   var anterior=new Partida{Version=34,Abiertos=3,Teclas=1500,Sobres=24,Piezas=new System.Collections.Generic.List<int>{16,34,26,13,40,29},Puestos=new[]{-1,-1,13,26,34}};
   string json=new JavaScriptSerializer().Serialize(anterior);File.WriteAllText(viejo,json);
   c=new Hogar();a.Cargar(c,null,viejo);Ok(c.Datos.Total==1500&&!c.Datos.Piezas.Contains(50)&&c.Datos.Version==36,"migrar");
   var prueba=a.Copiar(c);prueba.Abrir();prueba.Equipar(29);Ok(c.Datos.Sobres==24&&c.Datos.Puestos[3]==26,"copia");
   a.Guardar(c);c.Equipar(29);a.Guardar(c);var copia=new Hogar();a.Cargar(copia,null);
   Ok(copia.Datos.Puestos[3]==29&&File.ReadAllText(viejo)==json,"guardar");
   File.WriteAllText(a.Ruta,"fallo");a.Cargar(copia,null);Ok(copia.Datos.Puestos[3]==26&&a.Respaldo,"respaldo");
   Console.WriteLine("OK importar, ensayo aislado, guardado y respaldo");
 }
 static void Colecciones(){
  var lamina=new Grid{Background=U.B("FFFAF1")};
  var tabla=new System.Windows.Controls.Primitives.UniformGrid{Rows=3,Columns=4,Margin=new Thickness(13,12,13,12)};
  lamina.Children.Add(tabla);
  for(int i=0;i<12;i++){
   int id=50+i;
   var c=new Hogar(14);c.Datos.Piezas=Enumerable.Range(0,62).ToList();
   c.Equipar(new[]{34,32,35,33,-1,34,32,35,34,33,-1,32}[i]);c.Equipar(id);c.Equipar(16);
   var m=new Mochi(c){Tiempo=1.6};
   var dibujo=new Viewbox{Height=160,Child=m};
   var tarjeta=U.Pila(dibujo,U.Margen(U.Texto(Armario.Pieza[id],15,U.Tinta,true,true),0,2));
   tabla.Children.Add(U.Margen(U.Caja(tarjeta,new[]{"E2F2E4","FFE2DB","FEEDC8","E3ECFA","F7E2DC","E6E4F9","E1F1E4","FFEED1","E4EBFC","F9EDD4","FFE0DC","E0F3EB"}[i],19),5,5,5,5));
  }
  Foto(lamina,"Ropa-3.6",840,636,1.5);
  var g=new Grid{Background=U.B("1B2130")};var fila=U.Fila(Pet(0),U.Margen(Pet(2,51,32,1,40),16),U.Margen(Pet(3,54,33,2,42),16));
  fila.HorizontalAlignment=HorizontalAlignment.Center;fila.VerticalAlignment=VerticalAlignment.Center;
  g.Children.Add(fila);Foto(g,"Mascota-3.6",1270,668,1.5);
 }
 static void Visual(){
   var f=Pet(0);Foto(f,"platos");f.Dar(1);Ok(f.Pet.Casa.Datos.Saciedad==68,"UI comida");
   f.Ir(2);Foto(f,"ropa");f.Sitio=2;f.Ir(2);Foto(f,"amigos");
   f.Ir(1);Foto(f,"ducha");
   for(int i=0;i<2;i++){
    Ok(f.Tina.Empezar(Bano.Inicio(i)),"iniciar ducha");
    for(int y=75;y<=219;y+=17){f.Tina.Mover(new Point(117,y));f.Tina.Mover(new Point(242,y));}
    Ok(f.Tina.Fase==i+1,"lavar");if(i==0)Foto(f,"jabon");
   }
   f.Ir(3);f.Paso();Foto(f,"sobre");
   f.Abrir(-1,1);f.Abrir(1,0);Ok(f.Pet.Casa.Datos.Sobres==2,"sobre unico");
   f.Pet.Tiempo+=2.1;f.Paso();Foto(f,"abierto");
   f.Ir(4);Foto(f,"sueno");f.Ir(5);Foto(f,"logros");f.Ir(0);Foto(f,"vuelta");
   Console.WriteLine("OK navegacion, comida, bano y apertura unica");
 }
 static void VerificarDibujos(){
   var c=new Hogar(4);
   var p=c.Datos;p.Piezas=Enumerable.Range(0,62).ToList();
   var pet=new Mochi(c){Tiempo=15};
   int combos=0;
   foreach(int animal in Rutina.Animales){
    c.Equipar(animal);
    for(int i=0;i<62;i++){
     if(Armario.Sitio(i)==4)continue;
     c.Equipar(i);Ok(p.Valida(),"forma "+i);
     var prueba=new DrawingVisual();
     using(var dc=prueba.RenderOpen()){
      var b=new Pincel(dc);
      Sastreria.Icono(b,i,1.5);pet.Pintar(b);
      pet.Bailar();pet.Tiempo+=.09;pet.Pintar(b);pet.DetenerBaile();
     }
     Ok(!prueba.Drawing.Bounds.IsEmpty,"dibujo");combos++;
    }
   }
   Console.WriteLine("OK "+combos+" combinaciones y poses");
   var a=new Hogar(2);a.Datos.Nocturno=false;var f=new Ficha(new Mochi(a),null);Foto(f,"inicial");f.Ir(3);
   var izq=Envoltorio.Local(new Point(127,69));var der=Envoltorio.Local(new Point(271,69));
   Ok(Envoltorio.Cortar(izq.X,der.X,1)==1&&Envoltorio.Cortar(der.X,izq.X,-1)==1,"rasgado simetrico");
   int letras=0,clics=0;
   Contador.Contar(0,0,1,ref letras,ref clics);Contador.Contar(0,0,2,ref letras,ref clics);
   Contador.Contar(1,0,0,ref letras,ref clics);Contador.Contar(1,1,0,ref letras,ref clics);
   Ok(letras==1&&clics==1,"eventos sinteticos");
   Console.WriteLine("OK corte en ambas direcciones y conteo sintetico");
 }
 static void Juegos37(){
  Idioma.Iniciar(true);Ok(Idioma.Codigo=="en"&&Idioma.Cantidad>=206,"default");
  for(int n=0;n<8;n++){
   Ok(Idioma.Cambiar(n,true)&&Idioma.T("Jugar")!=""&&Idioma.F("Nivel {0} · +2 sobres y 1 pack",3).Contains("3"),"idioma");
   var f=Pet(6);f.recreo.Elegir(2);Foto(f,"cocina"+n);
  }
  Idioma.Cambiar(0,true);
  var fila=U.Fila();
  for(int i=0;i<3;i++){
   var f=Pet(6,50,i==0?34:i==1?35:36);var r=f.recreo;var p=f.Pet.Casa.Datos;
   p.Teclas=41;
   int a=p.Almacen.Sum(),s=p.Sobres,b=p.Packs;
   r.Elegir(i);
   if(i==2){r.Empezar();Ok(r.Estado==0,"sin ingredientes");r.Ingrediente(0);r.Ingrediente(1);}
   r.Empezar();Ok(r.Estado==1,"inicio");
   f.Pet.Tiempo+=new[]{.54,2.11,.66}[i];f.Paso();
   fila.Children.Add(U.Margen(f,i==0?0:16));
  }
  var g=new Grid{Background=U.B("20263C")};g.Children.Add(U.Margen(fila,16,16,16,16));Foto(g,"Minijuegos-Bruma",1258,656,1.25);
  Idioma.Cambiar(1,true);
  foreach(Ficha f in fila.Children){f.recreo.Cambio();f.Paso();}
  Foto(g,"Games",1258,656);
  Idioma.Cambiar(0,true);
  foreach(Ficha f in fila.Children){
   var r=f.recreo;int i=r.Tipo;var p=f.Pet.Casa.Datos;
   int a=p.Almacen.Sum(),s=p.Sobres,b=p.Packs;
   bool foto=false;for(int j=0;j<850&&r.Estado==1;j++){
    f.Pet.Tiempo+=i==1?.31:.025;r.Paso();
    if(i==1)r.Tocar(r.Pato(j%3));else if(Math.Abs(r.CursorX-r.Meta)<.05)r.Tocar(new Point());
    if(r.Intentos==1&&r.Estado==1&&!foto){f.Pet.Tiempo+=.11;r.Paso();Foto(g,"efecto"+i);foto=true;}
   }
   Ok(r.Estado==2&&r.Puntos==r.Maximo&&r.XP==60&&p.XPJuegos==60&&p.Partidas==1&&p.Total==41,"juego "+i+" puntaje "+r.Puntos);
   Ok(p.Nivel==2&&p.Sobres==s+2&&p.Packs==b+1&&p.Almacen.Sum()==a+1,"premios");
   r.Paso();r.Tocar(new Point());r.Empezar();Ok(p.Partidas==1&&p.XPJuegos==60,"sin duplicado");
   var json=new JavaScriptSerializer();var otro=json.Deserialize<Partida>(json.Serialize(p));Ok(otro.XPJuegos==60&&otro.Partidas==1&&otro.Valida(),"persistencia");
   r.Elegir(i);if(i==2){r.Ingrediente(1);r.Ingrediente(2);}r.Empezar();f.Pet.Tiempo+=22;r.Paso();Ok(r.Estado==2&&r.XP==0&&p.XPJuegos==60,"tiempo");
  }
  var c=new Hogar(2);c.Datos.Teclas=39;c.FinJuego(60,-1);int prev=c.Datos.Sobres;c.Pulso(true);
  Ok(c.Datos.Nivel==2&&c.Datos.Total==40&&c.Datos.Sobres==prev+2,"nivel entre centenas");
  Console.WriteLine("OK 8 idiomas, tres juegos, XP, comida, niveles, tiempo, guardado y no repetición");
 }
 static void Gaming37(){
  for(int i=0;i<16;i++)Ok(Compania.PuedeReanudar((i&1)>0,(i&2)>0,(i&4)>0,(i&8)>0)==(i==3),"reanudacion");
  foreach(string n in new[]{"explorer","svchost","winlogon","chrome_helper","wallpaper64","lively","rainmeter","steam","MsMpEng","bruma","dwm"})
   Ok(!Limpieza.Permitida(n,@"C:\apps\"+n+".exe"),n);
  foreach(string ruta in new[]{@"C:\apps\lively\chrome.exe",@"C:\wallpaper_engine\chrome.exe",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"chrome.exe"),@"C:\app\fake.exe"})Ok(!Limpieza.Permitida("chrome",ruta),"protegida");
  var x=new VentanaJuego{Nombre="firefox",Pid=2,Inicio=4,Ventana=new IntPtr(7),Ruta=@"C:\Apps\Firefox.exe"};
  var y=new VentanaJuego{Nombre="firefox",Pid=2,Inicio=4,Ventana=new IntPtr(7),Ruta=x.Ruta};
  Ok(!Limpieza.Misma(x,y),"no elegida");x.Elegida=true;Ok(Limpieza.Misma(x,y),"elegida");y.Inicio++;Ok(!Limpieza.Misma(x,y),"reabierta");
  string dir=Directory.CreateDirectory("PruebasGaming").FullName;
  foreach(var name in new[]{"viejo.tmp","nuevo.tmp","foto.png","datos.tmp.txt"}){
   var f=new FileInfo(Path.Combine(dir,name));File.WriteAllText(f.FullName,"test");
   var now=DateTime.UtcNow;var stamp=now.AddDays(name=="nuevo.tmp"?-1:-10);File.SetLastWriteTimeUtc(f.FullName,stamp);File.SetLastAccessTimeUtc(f.FullName,stamp);f.Refresh();
   Ok(Limpieza.Elegible(f,dir,now)==(name=="viejo.tmp")&&!Limpieza.Elegible(f,Directory.GetCurrentDirectory(),now),name);
  }
  Console.WriteLine("OK Gaming, protecciones, antigüedad, identidad de ventana y 16 estados del contador");
 }

 static void EstudioPrueba(Application app){
    var m=new Bruma.Motor(app,new EventWaitHandle(false,EventResetMode.ManualReset),new EventWaitHandle(false,EventResetMode.ManualReset),true);
    var editor=new Bruma.Estudio(m);editor.Seleccionar(7);var raiz=(FrameworkElement)editor.Content;
    for(int i=7;i>=0;i--){Idioma.Cambiar(i,true);editor.CambioCabecera();editor.Seleccionar(7);Foto(raiz,"editor"+i,1010,752);}
  Foto(raiz,"Bruma-3.7",1010,752);Foto(raiz,"angosto",810,600);
    var perfil=m.Catalogo.Elegido.Copiar();perfil.Mascota=true;
    var flotante=new Bruma.Compania(m,perfil,m.Gatos.Ensayo());
    var mini=(Viewbox)flotante.Content;Ok(mini.Child is Mochi&&!flotante.Global,"widget sin contador");
    var datos=((Mochi)mini.Child).Casa;datos.Pulso(true);Ok(m.Visita.Obtener(true).Datos.Total==0,"prueba aislada");
    Foto(mini,"solo",220,212);editor.MuestraGaming();Foto(raiz,"gaming",1010,752);
  editor.MuestraLista();Foto(raiz,"opciones",1010,752);
    Console.WriteLine("OK editor Bruma y Compania en modo prueba");
 }
 static void Siesta(){
  var grid=new System.Windows.Controls.Primitives.UniformGrid{Rows=3,Columns=5,Background=U.B("DADAF1")};
  for(int i=0;i<15;i++){
   var c=new Hogar(41);
   var p=c.Datos;p.Piezas=Enumerable.Range(0,62).ToList();p.Version=36;
   c.Equipar(i<10?34:Rutina.Animales[i-10]);
   c.Dormido=i<5||i>=10;
   var n=i<5?new[]{.01,.24,.45,.58,.69}[i]:i<10?new[]{.87,.62,.46,.24,.1}[i-5]:1;
   var pet=new Mochi(c){Sueno=n,Tiempo=1.3+i*.2};grid.Children.Add(pet);
  }
  Foto(grid,"tomas",1100,636);
  var food=new System.Windows.Controls.Primitives.UniformGrid{Rows=2,Columns=5,Background=U.B("FFEBD4")};
  for(int n=0;n<10;n++){
   var casa=new Hogar(12);if(n>4)casa.Equipar(-1);
   var pet=new Mochi(casa){Tiempo=3};pet.Comer(2);pet.Tiempo+=new[]{.08,.29,.54,.88,1.36}[n%5];food.Children.Add(pet);
  }
  Foto(food,"comer",1100,424);
  var a=new Hogar(78);a.Datos.Version=36;a.Dormido=true;
  var m=new Mochi(a){Tiempo=4.2,Sueno=1};
  Foto(new Ficha(m,delegate{},delegate{},4),"descanso");
  Foto(new Ficha(m,delegate{},delegate{},2),"cerrado");
  a.Dormido=false;m.Sueno=0;
  Foto(new Ficha(m,null,null,4,true),"prueba");
 }
 static void Llaves(){
    int[] prendas=Enumerable.Range(0,62).Where(j=>Armario.Sitio(j)==3).ToArray();
    var juego=new Hogar(76);
    Ok(prendas.Length==22&&prendas.All(id=>!juego.Datos.Piezas.Contains(id)&&!juego.Equipar(id))&&juego.Datos.Puestos[3]==-1,"22 cerradas");
    var partida=juego.Datos;var premios=new System.Collections.Generic.HashSet<int>();
    partida.Sobres=300;
    for(int paso=0;paso<300;paso++){
     int n=juego.Abrir();premios.Add(n);
     Ok(prendas.All(id=>partida.Piezas.Contains(id)==premios.Contains(id)),"sin regalo "+paso);
     if(n<Armario.Pieza.Length&&Armario.Sitio(n)==3)Ok(juego.Equipar(n)&&partida.Puestos[3]==n,"canje directo");
     if(!prendas.Any(id=>!premios.Contains(id)))break;
    }
    Ok(prendas.All(premios.Contains),"22 disponibles en sobres");
    string dir=Guid.NewGuid().ToString();Directory.CreateDirectory(dir);
    string previo=Path.Combine(dir,"partida35.json");
    var p=new Partida{Version=35,Piezas=new System.Collections.Generic.List<int>{16,34,50,51,36,57,28},Abiertos=3,Teclas=752,Sobres=10,Puestos=new[]{-1,-1,16,51,34}};
    var ser=new JavaScriptSerializer();
    string orig=ser.Serialize(p);File.WriteAllText(previo,orig);
    var a=new Archivo(Path.Combine(dir,"v36"));var otro=new Hogar();a.Cargar(otro,null,null,previo);
    var d=otro.Datos;Ok(d.Version==36&&d.Puestos[3]==-1&&d.Abiertos==3&&d.Total==752&&d.Sobres==10&&!d.Piezas.Contains(50)&&!d.Piezas.Contains(51)&&d.Piezas.Contains(57)&&d.Piezas.Contains(36)&&d.Piezas.Contains(28),"35 regalos");
    a.Guardar(otro);Ok(orig==File.ReadAllText(previo),"original intacto");
    d.Sobres=300;for(int j=0;j<300&&!d.Piezas.Contains(50);j++)otro.Abrir();
    Ok(otro.Equipar(50),"regalo recobrado");a.Guardar(otro);var vuelta=new Hogar();a.Cargar(vuelta,null,null,previo);
    Ok(vuelta.Datos.Puestos[3]==50&&vuelta.Datos.Piezas.Contains(50),"conserva premio nuevo");
    p.Abiertos=0;p.Puestos=new[]{36,-1,16,36,34};p.Piezas.AddRange(new[]{37,38,39});
    string mal=Path.Combine(dir,"cero.json");File.WriteAllText(mal,ser.Serialize(p));
    var limpio=new Hogar();new Archivo(Path.Combine(dir,"limpio")).Cargar(limpio,null,null,mal);
    Ok(limpio.Datos.Valida()&&!limpio.Datos.Piezas.Any(Armario.Conjunto)&&limpio.Datos.Puestos[3]==-1&&limpio.Datos.Puestos[0]==-1,"sin sobres");
    Console.WriteLine("OK 22 prendas bloqueadas, 22 sorteables, regalos 3.5, nuevas ganancias y originales");
    foreach(int fps in new int[]{15,25,30,60}){
     var c=new Hogar(4);var gato=new Mochi(c);c.Dormido=true;
     for(int i=1;i<=2*fps;i++)gato.Animar((double)i/fps,false);
     gato.Bailar();Ok(gato.Sueno==1&&!gato.Bailando,"descanso");
     c.Dormido=false;gato.Amanecer(false);
     for(int i=2*fps+1;i<=4*fps;i++)gato.Animar((double)i/fps,false);
     Ok(gato.Sueno==0&&gato.Bailando,"despertar");
    }
    Console.WriteLine("OK transiciones a 15, 25, 30 y 60 fps");
 }
 [STAThread] static void Main(){
  try{var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};Llaves();Bateria();Siesta();Visual();VerificarDibujos();Gaming37();Juegos37();EstudioPrueba(app);
  Idioma.Cambiar(1,true);
  var grupo=U.Fila(Pet(0,50,-1),U.Margen(Pet(2,51,-1),12),U.Margen(Pet(3,50,34),12));
  Foto(grupo,"pup",1218,624);
  var juegos=U.Fila();
  for(int i=0;i<3;i++){
   var f=Pet(6,50,i==0?-1:i==1?35:34);var r=f.recreo;r.Elegir(i);
   if(i==2){r.Ingrediente(1);r.Ingrediente(2);}
   r.Empezar();f.Pet.Tiempo+=new[]{.54,2.11,.66}[i];f.Paso();
   juegos.Children.Add(U.Margen(f,i==0?0:16));
  }
  var marco=new Grid{Background=U.B("20263C")};marco.Children.Add(U.Margen(juegos,16,16,16,16));
  Foto(marco,"games-en",1258,656);
  var transicion=new Bruma.Barrido();Ok(Bruma.Escena.Disco.IsFrozen,"cover");}
  catch(Exception ex){Console.WriteLine(ex);Environment.ExitCode=1;}
 }
}
}
namespace Bruma {internal sealed partial class Estudio {internal void MuestraGaming(){VerGaming();}
 internal void MuestraLista(){
  var p=Modal("Gaming",492);p.Children.Clear();
  PanelJuego(p,new System.Collections.Generic.List<VentanaJuego>{ new VentanaJuego{Nombre="firefox",Ram=123456789},new VentanaJuego{Nombre="spotify",Ram=532000000}},new System.Collections.Generic.List<TemporalJuego>{new TemporalJuego{Nombre="test.tmp",Bytes=4545600}},1240045060);
 }}}