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
   Ok(p.Valida()&&Armario.Tipo.Length==63&&Armario.Pieza.Length==63,"armario");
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
    Ok(Math.Abs(Enumerable.Range(0,Armario.Pieza.Length+3).Sum(j=>r.Prob(j))-100)<.00001,"probabilidades");
    int id=c.Abrir();Ok(id>=100?p.Almacen.Sum()==stock+4:prev+1==p.Piezas.Distinct().Count()&&p.Piezas.Contains(id),"drop");
   }
   Ok(p.Piezas.Count==63&&p.Valida()&&c.Abrir()==-1,"complete");
   for(int n=0;n<Armario.Pieza.Length;n++){Ok(c.Equipar(n)&&p.Valida(),"equipar "+n);Ok(c.Equipar(n)&&p.Valida(),"quitar "+n);}
   Console.WriteLine("OK 300 packs, rewards, 63 items, turns and meals");
   var folder=Guid.NewGuid().ToString();Directory.CreateDirectory(folder);
   var a=new Archivo(Path.Combine(folder,"nuevo"));var viejo=Path.Combine(folder,"anterior.json");
   var anterior=new Partida{Version=34,Abiertos=3,Teclas=1500,Sobres=24,Piezas=new System.Collections.Generic.List<int>{16,34,26,13,40,29},Puestos=new[]{-1,-1,13,26,34}};
   string json=new JavaScriptSerializer().Serialize(anterior);File.WriteAllText(viejo,json);
   c=new Hogar();a.Cargar(c,null,viejo);Ok(c.Datos.Total==1500&&!c.Datos.Piezas.Contains(50)&&c.Datos.Version==36,"migrar");
   var prueba=a.Copiar(c);prueba.Abrir();prueba.Equipar(29);Ok(c.Datos.Sobres==24&&c.Datos.Puestos[3]==26,"copia");
   a.Guardar(c);c.Equipar(29);a.Guardar(c);var copia=new Hogar();a.Cargar(copia,null);
   Ok(copia.Datos.Puestos[3]==29&&File.ReadAllText(viejo)==json,"guardar");
   File.WriteAllText(a.Ruta,"fallo");a.Cargar(copia,null);Ok(copia.Datos.Puestos[3]==26&&a.Respaldo,"respaldo");
   Console.WriteLine("OK Save import, preview isolation and backups");
 }
 static void Colecciones(){
  var lamina=new Grid{Background=U.B("FFFAF1")};
  var tabla=new System.Windows.Controls.Primitives.UniformGrid{Rows=3,Columns=4,Margin=new Thickness(13,12,13,12)};
  lamina.Children.Add(tabla);
  for(int i=0;i<12;i++){
   int id=50+i;
   var c=new Hogar(14);c.Datos.Piezas=Enumerable.Range(0,Armario.Pieza.Length).ToList();
   c.Equipar(new[]{34,32,35,33,-1,34,32,35,34,33,-1,32}[i]);c.Equipar(id);c.Equipar(16);
   var m=new Mochi(c){Tiempo=1.6};
   var dibujo=new Viewbox{Height=160,Child=m};
   var tarjeta=U.Pila(dibujo,U.Margen(U.Texto(Armario.Pieza[id],15,U.Tinta,true,true),0,2));
   tabla.Children.Add(U.Margen(U.Caja(tarjeta,new[]{"E2F2E4","FFE2DB","FEEDC8","E3ECFA","F7E2DC","E6E4F9","E1F1E4","FFEED1","E4EBFC","F9EDD4","FFE0DC","E0F3EB"}[i],19),5,5,5,5));
  }
  Foto(lamina,"Outfits",840,636,1.5);
  var g=new Grid{Background=U.B("1B2130")};var fila=U.Fila(Pet(0),U.Margen(Pet(2,51,32,1,40),16),U.Margen(Pet(3,54,33,2,42),16));
  fila.HorizontalAlignment=HorizontalAlignment.Center;fila.VerticalAlignment=VerticalAlignment.Center;
  g.Children.Add(fila);Foto(g,"Pet",1270,668,1.5);
 }
 static void Visual(){
   var f=Pet(0);Foto(f,"meals");f.Dar(1);Ok(f.Pet.Casa.Datos.Saciedad==68,"UI comida");
   f.Ir(2);Foto(f,"wardrobe");f.Sitio=2;f.Ir(2);Foto(f,"friends");
   f.Ir(1);Foto(f,"shower");
   for(int i=0;i<2;i++){
    Ok(f.Tina.Empezar(Bano.Inicio(i)),"iniciar ducha");
    for(int y=75;y<=219;y+=17){f.Tina.Mover(new Point(117,y));f.Tina.Mover(new Point(242,y));}
    Ok(f.Tina.Fase==i+1,"lavar");if(i==0)Foto(f,"soap");
   }
   f.Ir(3);f.Paso();Foto(f,"pack");
   f.Abrir(-1,1);f.Abrir(1,0);Ok(f.Pet.Casa.Datos.Sobres==2,"sobre unico");
   f.Pet.Tiempo+=2.1;f.Paso();Foto(f,"opened");
   f.Ir(4);Foto(f,"sleep");f.Ir(5);Foto(f,"achievements");f.Ir(0);Foto(f,"return");
   Console.WriteLine("OK Navigation, feeding, bathing and single-use packs");
 }
 static void VerificarDibujos(){
   var c=new Hogar(4);
   var p=c.Datos;p.Piezas=Enumerable.Range(0,Armario.Pieza.Length).ToList();
   var pet=new Mochi(c){Tiempo=15};
   int combos=0;
   foreach(int animal in Rutina.Animales){
    c.Equipar(animal);
    for(int i=0;i<Armario.Pieza.Length;i++){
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
   Console.WriteLine("OK "+combos+" outfit and pose combinations");
   var a=new Hogar(2);a.Datos.Nocturno=false;var f=new Ficha(new Mochi(a),null);Foto(f,"initial");f.Ir(3);
   var izq=Envoltorio.Local(new Point(127,69));var der=Envoltorio.Local(new Point(271,69));
   Ok(Envoltorio.Cortar(izq.X,der.X,1)==1&&Envoltorio.Cortar(der.X,izq.X,-1)==1,"rasgado simetrico");
   var batch=new Contador.Lote();
   batch.Sumar(0,0,1);batch.Sumar(0,0,2);
   batch.Sumar(1,0,0);batch.Sumar(1,1,0);
   Ok(batch.Teclas==1&&batch.Inicios==1&&batch.Clics==1,"eventos sinteticos");
   Console.WriteLine("OK Pack opening in both directions and simulated activity");
 }
 static void Juegos37(){
  Idioma.Iniciar(true);Ok(Idioma.Codigo=="en"&&Idioma.Cantidad>=206,"default");
  for(int n=0;n<8;n++){
   Ok(Idioma.Cambiar(n,true)&&Idioma.T("Jugar")!=""&&Idioma.F("Nivel {0} · +2 sobres y 1 pack",3).Contains("3"),"idioma");
   var f=Pet(6);f.recreo.Elegir(2);Foto(f,"cooking"+n);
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
  var g=new Grid{Background=U.B("20263C")};g.Children.Add(U.Margen(fila,16,16,16,16));Foto(g,"MiniGames",1258,656,1.25);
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
    if(r.Intentos==1&&r.Estado==1&&!foto){f.Pet.Tiempo+=.11;r.Paso();Foto(g,"effect"+i);foto=true;}
   }
   Ok(r.Estado==2&&r.Puntos==r.Maximo&&r.XP==60&&p.XPJuegos==60&&p.Partidas==1&&p.Total==41,"juego "+i+" puntaje "+r.Puntos);
   Ok(p.Nivel==2&&p.Sobres==s+2&&p.Packs==b+1&&p.Almacen.Sum()==a+1,"premios");
   r.Paso();r.Tocar(new Point());r.Empezar();Ok(p.Partidas==1&&p.XPJuegos==60,"sin duplicado");
   var json=new JavaScriptSerializer();var otro=json.Deserialize<Partida>(json.Serialize(p));Ok(otro.XPJuegos==60&&otro.Partidas==1&&otro.Valida(),"persistencia");
   r.Elegir(i);if(i==2){r.Ingrediente(1);r.Ingrediente(2);}r.Empezar();f.Pet.Tiempo+=22;r.Paso();Ok(r.Estado==2&&r.XP==0&&p.XPJuegos==60,"tiempo");
  }
  var c=new Hogar(2);c.Datos.Teclas=39;c.FinJuego(60,-1);int prev=c.Datos.Sobres;c.Pulso(true);
  Ok(c.Datos.Nivel==2&&c.Datos.Total==40&&c.Datos.Sobres==prev+2,"nivel entre centenas");
  Console.WriteLine("OK 8 languages, 3 mini-games, XP, food, timing and persistence");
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
  Console.WriteLine("OK Gaming safeguards, file age, window identity and 16 input states");
 }

 static byte[] PetPixels(Mochi pet){
    var drawing=new DrawingVisual();
    using(var dc=drawing.RenderOpen())pet.Pintar(new Pincel(dc));
    var frame=new RenderTargetBitmap(220,212,96,96,PixelFormats.Pbgra32);
    frame.Render(drawing);
    var pixels=new byte[220*212*4];frame.CopyPixels(pixels,220*4,0);return pixels;
 }
 static void DesktopInput(Bruma.Compania window,Perfil profile,Mochi pet){
    var data=pet.Casa.Datos;
    pet.Casa.Dormido=false;pet.Sueno=0;profile.Teclea=true;
    var down=new Contador.Lote();down.Sumar(1,0,0);
    var up=new Contador.Lote();up.Sumar(1,1,0);
    var click=new Contador.Lote();click.Sumar(0,0,1);
    var nothing=new Contador.Lote();nothing.Sumar(0,0,0);nothing.Sumar(0,0,0xC00|0x2AA);
    var repeat=new Contador.Lote();repeat.Sumar(1,2,0);repeat.Sumar(1,2,0);repeat.Sumar(1,3,0);
    Ok(repeat.Teclas==1&&repeat.Clics==0,"one reward for a held key");
    var buttons=new Contador.Lote();buttons.Sumar(0,0,0x155);
    Ok(buttons.Clics==5,"five mouse buttons");
    pet.Animar(1,false);long before=data.Total;
    window.Procesar(nothing);Ok(!pet.Bailando&&data.Total==before,"ignore movement, wheel and releases");
    window.Procesar(down);
    Ok(pet.Bailando&&data.Total==before&&pet.Danza.Corte==1000+Ritmo.Aporte,"respond before key-up");
    long end=pet.Danza.Fin;
    window.Procesar(up);
    Ok(data.Total==before+1&&pet.Danza.Fin==end,"key-up awards without restarting");
    pet.Animar(1.5,false);Ok(!pet.Bailando,"single tap ends");
    window.Procesar(click);
    Ok(pet.Bailando&&data.Total==before+2,"mouse starts dance");
    end=pet.Danza.Fin;pet.Animar(1.605,false);window.Procesar(down);window.Procesar(up);
    Ok(pet.Danza.Fin>end&&pet.Danza.Inicio==1500,"mixed sequence continues");
    pet.Animar(2.2,false);profile.Teclea=false;
    window.Procesar(click);window.Procesar(down);window.Procesar(up);
    Ok(!pet.Bailando&&data.Total==before+5,"dance opt-out keeps counting");
    profile.Teclea=true;pet.Casa.Dormido=true;
    window.Procesar(click);Ok(!pet.Bailando,"keep sleeping");
    pet.Casa.Dormido=false;pet.Busy=true;window.Procesar(down);window.Procesar(up);
    Ok(!pet.Bailando,"do not interrupt care or games");pet.Busy=false;
    pet.Comer(1);window.Procesar(click);Ok(!pet.Bailando,"do not interrupt feeding");
    double t=8;
    foreach(int animal in Rutina.Animales){
        data.Puestos=new[]{-1,-1,-1,-1,animal};
        for(int style=0;style<3;style++){
            t+=2;pet.Quiet();pet.Playing=true;pet.DanceStyle=style;
            pet.Animar(t,false);pet.Animar(t+.1,false);
            window.Procesar(style==1?click:down);
            pet.Animar(t+.21,false);var dancing=PetPixels(pet);
            if(style!=1)window.Procesar(up);
            pet.DetenerBaile();var music=PetPixels(pet);
            Ok(!dancing.SequenceEqual(music),"gesture visible over music "+animal+"/"+style);
            window.Procesar(click);pet.Animar(t+.7,false);
            Ok(!pet.Bailando&&pet.Playing&&pet.Beat==1,"resume music");
            pet.Preview(style);pet.Animar(t+.81,false);
            var preview=PetPixels(pet);window.Procesar(click);
            Ok(preview.SequenceEqual(PetPixels(pet)),"keep manual preview");
        }
    }
    pet.Quiet();pet.DetenerBaile();pet.Greet();
    var heart=PetPixels(pet);window.Procesar(click);
    Ok(heart.SequenceEqual(PetPixels(pet)),"keep greeting");
    Console.WriteLine("OK Desktop key-down, clicks, mixed dance, rewards and music on six pets");
 }
 static void EstudioPrueba(Application app){
    var m=new Bruma.Motor(app,new EventWaitHandle(false,EventResetMode.ManualReset),new EventWaitHandle(false,EventResetMode.ManualReset),true);
    var editor=new Bruma.Estudio(m);editor.Seleccionar(7);var raiz=(FrameworkElement)editor.Content;
    for(int i=7;i>=0;i--){Idioma.Cambiar(i,true);editor.CambioCabecera();editor.Seleccionar(7);Foto(raiz,"editor"+i,1010,752);}
  Foto(raiz,"Bruma-3.8.3",1010,752);Foto(raiz,"narrow",810,600);
    var perfil=m.Catalogo.Elegido.Copiar();perfil.Mascota=true;
    var flotante=new Bruma.Compania(m,perfil,m.Gatos.Ensayo());
    var mini=(Viewbox)flotante.Content;Ok(mini.Child is Mochi&&!flotante.Global,"widget sin contador");
    var datos=((Mochi)mini.Child).Casa;datos.Pulso(true);Ok(m.Visita.Obtener(true).Datos.Total==0,"prueba aislada");
    Foto(mini,"single",220,212);editor.MuestraGaming();Foto(raiz,"gaming",1010,752);
  editor.MuestraLista();Foto(raiz,"gaming-es",1010,752);
  Idioma.Cambiar(1,true);editor.CambioCabecera();editor.Seleccionar(7);editor.MuestraLista();Foto(raiz,"options",1010,752);
    DesktopInput(flotante,perfil,(Mochi)mini.Child);
    Console.WriteLine("OK Desktop editor and pet preview");
 }
 static void Siesta(){
  var grid=new System.Windows.Controls.Primitives.UniformGrid{Rows=3,Columns=5,Background=U.B("DADAF1")};
  for(int i=0;i<15;i++){
   var c=new Hogar(41);
   var p=c.Datos;p.Piezas=Enumerable.Range(0,Armario.Pieza.Length).ToList();p.Version=36;
   c.Equipar(i<10?34:Rutina.Animales[i-10]);
   c.Dormido=i<5||i>=10;
   var n=i<5?new[]{.01,.24,.45,.58,.69}[i]:i<10?new[]{.87,.62,.46,.24,.1}[i-5]:1;
   var pet=new Mochi(c){Sueno=n,Tiempo=1.3+i*.2};grid.Children.Add(pet);
  }
  Foto(grid,"poses",1100,636);
  var food=new System.Windows.Controls.Primitives.UniformGrid{Rows=2,Columns=5,Background=U.B("FFEBD4")};
  for(int n=0;n<10;n++){
   var casa=new Hogar(12);if(n>4)casa.Equipar(-1);
   var pet=new Mochi(casa){Tiempo=3};pet.Comer(2);pet.Tiempo+=new[]{.08,.29,.54,.88,1.36}[n%5];food.Children.Add(pet);
  }
  Foto(food,"feeding",1100,424);
  var a=new Hogar(78);a.Datos.Version=36;a.Dormido=true;
  var m=new Mochi(a){Tiempo=4.2,Sueno=1};
  Foto(new Ficha(m,delegate{},delegate{},4),"rest");
  Foto(new Ficha(m,delegate{},delegate{},2),"locked");
  a.Dormido=false;m.Sueno=0;
  Foto(new Ficha(m,null,null,4,true),"preview");
 }
 static void Llaves(){
    int[] prendas=Enumerable.Range(0,Armario.Pieza.Length).Where(j=>Armario.Sitio(j)==3).ToArray();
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
    Console.WriteLine("OK 22 locked outfits, reward pool and save migration");
    foreach(int fps in new int[]{15,25,30,60}){
     var c=new Hogar(4);var gato=new Mochi(c);c.Dormido=true;
     for(int i=1;i<=2*fps;i++)gato.Animar((double)i/fps,false);
     gato.Bailar();Ok(gato.Sueno==1&&!gato.Bailando,"descanso");
     c.Dormido=false;gato.Amanecer(false);
     for(int i=2*fps+1;i<=4*fps;i++)gato.Animar((double)i/fps,false);
     Ok(gato.Sueno==0&&gato.Bailando,"despertar");
    }
    Console.WriteLine("OK Animation transitions at 15, 25, 30 and 60 FPS");
 }

 static void Desktop38(){
    var js=new JavaScriptSerializer();
    var profile=js.Deserialize<Bruma.Perfil>("{\"Mascota\":true}");
    Ok(profile.DesktopCount&&!profile.MusicDance&&profile.PetMinutes==25,"upgrade defaults");
    profile.DesktopCount=false;profile.MusicDance=true;profile.DanceStyle=2;profile.PetMinutes=45;profile.SignIn=false;
    var saved=js.Deserialize<Bruma.Catalogo>(js.Serialize(Bruma.Catalogo.Unico(profile))).Elegido;
    Ok(!saved.DesktopCount&&saved.MusicDance&&saved.DanceStyle==2&&saved.PetMinutes==45&&saved.SignIn==false,"saved choices");
    Ok(InicioSesion.DefaultFor(null,false)&&!InicioSesion.DefaultFor(false,false)&&!InicioSesion.DefaultFor(true,false)&&InicioSesion.DefaultFor(null,true),"startup and external opt-out");
    var draft=Perfil.Base();draft.Mascota=true;
    var preview=draft.Copiar();
    var choices=new ConfirmationChoices(preview,false);
    Ok(choices.ApplyLogin&&preview.SignIn==true&&preview.DesktopCount,"preview defaults");
    choices.Login(false);choices.Count(false);
    var confirmed=Catalogo.Unico(preview.Copiar()).Elegido;
    Ok(!choices.ApplyLogin&&confirmed.SignIn==false&&!confirmed.DesktopCount&&draft.SignIn==null&&draft.DesktopCount,"preview opt-outs and cancel isolation");
    choices=new ConfirmationChoices(confirmed,true);choices.Login(false);
    Ok(choices.ApplyLogin&&confirmed.SignIn==false,"explicit removal");
    var timer=new FocusSession();
    timer.Start(25);Ok(timer.Active&&timer.Label=="25:00","timer");timer.Stop();Ok(!timer.Active,"stopped");
    Ok(FocusSession.Distracted("chrome","video - YouTube - Google Chrome")&&FocusSession.Distracted("rocketleague","")&&
       !FocusSession.Distracted("notepad","YouTube - file")&&!FocusSession.Distracted("firefox","example.com"),"foreground only");
    for(int style=0;style<3;style++){
        var pet=new Mochi(new Hogar(4)){Playing=true,DanceStyle=style};
        pet.Casa.Dormido=false;
        for(int i=0;i<120;i++){
            pet.Animar((i+1)/30.0,false);
            var pose=Mochi.Loop(style,pet.Tiempo);
            Ok(pose.Y>40&&pose.Y<100&&pose.cuerpo.Max(x=>x.Y)<=160,"contact");
        }
        Ok(pet.Beat==1,"dance");
        pet.Playing=false;for(int i=0;i<10;i++)pet.Animar(pet.Tiempo+.04,false);
        Ok(pet.Beat==0,"rest");pet.Playing=true;pet.Animar(5,true);Ok(pet.Beat==0,"fetch first");
        pet.Casa.Dormido=true;pet.Animar(6,false);Ok(pet.Beat==0,"sleep first");
    }
    var snapshot=new System.Collections.Generic.List<VentanaJuego>();
    Func<long,VentanaJuego> make=t=>new VentanaJuego{Pid=41,Inicio=t,Ventana=new IntPtr(42),Nombre="firefox",Ruta=@"C:\apps\firefox.exe"};
    snapshot.Add(make(1));snapshot[0].Elegida=true;
    Estudio.MergeSnapshot(snapshot,new System.Collections.Generic.List<VentanaJuego>{make(1)});
    Ok(snapshot[0].Elegida,"current window");
    Estudio.MergeSnapshot(snapshot,new System.Collections.Generic.List<VentanaJuego>{make(2)});
    Ok(!snapshot[0].Elegida,"reused PID");
    var first=new Bruma.Bitacora();
    long now=Bruma.Bitacora.Ahora;
    var deck=Bruma.Bitacora.Mazo(new byte[32]);
    var second=Bruma.Bitacora.Leer(first.Bytes());
    Ok(first.Hacer(3,1,now,0,deck)&&second.Hacer(3,0,now+1,1,deck),"shared care");
    first.Sumar(second);second.Sumar(first);
    Ok(first.Ver(now+2,deck).Juego!=0&&second.Ver(now+2,deck).Bano!=0&&first.Bytes().SequenceEqual(second.Bytes()),"offline sync");
    for(int lang=0;lang<8;lang++){
        Idioma.Cambiar(lang,true);
        var row=U.Fila(Pet(7,50,-1),U.Margen(Pet(9,51,34),10),U.Margen(Pet(8,52,32),10));
        Foto(row,"pet-settings-"+lang,1214,624);
    }
    Idioma.Cambiar(1,true);
    var frames=new System.Windows.Controls.Primitives.UniformGrid{Columns=6,Rows=4,Background=U.B("F8E9D8")};
    for(int style=0;style<4;style++)for(int i=0;i<6;i++){
        var pet=new Mochi(new Hogar(4)){Playing=style!=3,DanceStyle=style%3};
        pet.Casa.Dormido=false;pet.Casa.Datos.Puestos=new[]{-1,-1,-1,28,-1};
        if(style==3)pet.Greet();
        for(int j=0;j<=i*7+(style==3?0:6);j++)pet.Animar(j/30.0,false);
        frames.Children.Add(pet);
    }
    Foto(frames,"movement",1320,848,.7);
    Console.WriteLine("OK 3.8 profile, opt-out, timer, music, activity conflicts, process identity and pet sheets");
 }
 static ImageDrawing FirstBitmap(Drawing root){
    if(root is ImageDrawing)return (ImageDrawing)root;
    if(root is DrawingGroup)foreach(var item in ((DrawingGroup)root).Children){
        var found=FirstBitmap(item);
        if(found!=null)return found;
    }
    return null;
 }
 static void CompareMotions(){
    MotionStrip.Prepare().Wait();
    var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Rows=2};
    var actors=new Mochi[Rutina.Animales.Length];
    string[] backgrounds={"E0F1F3","FFE5DA","FFF0CA","EDE7FC","FADFE6","E4F1DD"};
    for(int i=0;i<actors.Length;i++){
        var pet=actors[i]=new Mochi(new Hogar(44));
        pet.Casa.Dormido=false;
        pet.Casa.Datos.Puestos=new[]{-1,-1,-1,-1,Rutina.Animales[i]};
        grid.Children.Add(new Border{Child=pet,Background=U.B(backgrounds[i])});
    }
    double start=0;
    var timing=new System.Collections.Generic.List<string>();
    foreach(int number in new[]{2,1,0,3}){
        int style=number==0?3:number==1?1:0;
        var clip=number==3?Flipbook.Heart:Mochi.Track(style);
        foreach(var actor in actors){
            actor.Quiet();actor.Tiempo=start;
            if(number==3)actor.Greet();else actor.Preview(style);
        }
        for(int f=0;f<clip.Count;f++){
            double t=start+clip.Start(f)*.001;
            foreach(var actor in actors){actor.Animar(t,false);actor.InvalidateVisual();}
            string name="compare-"+timing.Count.ToString("000");
            Foto(grid,name,660,424,.85);
            timing.Add(name+" "+((f+1==clip.Count?clip.Duration:clip.Start(f+1))-clip.Start(f)));
        }
        start+=clip.Duration*.001;
    }
    File.WriteAllLines("compare.txt",timing);
 }
 static void Motion382(){
    MotionStrip.Prepare().Wait();
    if(!Directory.Exists(MotionStrip.DirectoryName)){
        Ok(MotionStrip.All.All(v=>!v.Ready),"optional set absent");return;
    }
    for(int c=0;c<4;c++)Ok(MotionStrip.All[c].Ready,"cannot load clip "+c);
    var clips=new[]{Flipbook.Hungry,Flipbook.Steps,Flipbook.Music,Flipbook.Heart};
    for(int c=0;c<4;c++){
        var strip=MotionStrip.All[c];var track=clips[c];
        var dog=new Mochi(new Hogar(77));dog.Casa.Dormido=false;
        dog.Casa.Datos.Puestos=new[]{-1,-1,-1,-1,-1};
        if(c==3)dog.Greet();else dog.Preview(c==0?3:c==1?1:0);
        for(int i=0;i<track.Count;i++){
            dog.Animar(track.Start(i)*.001,false);
            var drawing=new DrawingGroup();
            using(var dc=drawing.Open())dog.Pintar(new Pincel(dc),null,null,false);
            var image=FirstBitmap(drawing);
            Ok(image!=null&&image.ImageSource==strip.Frame(i).Original,"direct frame "+c+"/"+i);
        }
        int[] order;
        if(c==0)order=new[]{0,2,4,6,16,18,20,22};
        else if(c==1)order=new[]{0,4,16,20,28,40,44,56};
        else if(c==2)order=new[]{0,3,5,8,10,12,14,16};
        else order=new[]{0,1,2,3,4,11,12,13};
        var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=8,Rows=7};
        for(int row=0;row<7;row++)foreach(int j in order){
            var actor=new Mochi(new Hogar(32));actor.Casa.Dormido=false;
            actor.Casa.Datos.Puestos=new[]{row==6?1:-1,row==6?9:-1,-1,row==6?50:-1,Rutina.Animales[row%6]};
            if(c==3)actor.Greet();else actor.Preview(c==0?3:c==1?1:0);
            actor.Animar(track.Start(j)/1000.0,false);
            grid.Children.Add(new Border{Child=actor,Background=U.B(row%2==0?"C1DBE3":"F5E5DA")});
        }
        Foto(grid,"strip-"+c,1760,1484,.66);
    }
    Console.WriteLine("OK local GIF pack and wardrobe");
 }
 static void Restored381(){
    var home=new Hogar(22);
    Ok(home.Datos.Animal==-1&&Baile.Duracion==1710&&Baile.Quieto.X==91,"original Mochi");
    Ok(!home.Equipar(62)&&Math.Abs(new Reparto(home.Datos).Prob(62)-2)<.0001,"pack-only variant");
    home.Datos.Piezas.Add(62);
    Ok(home.Equipar(62)&&home.Datos.Animal==62&&home.Datos.Valida()&&new Reparto(home.Datos).Prob(62)==0,"variant slot");
    Ok(home.Equipar(-1)&&home.Datos.Animal==-1,"restore original");
    var tracks=new[]{Flipbook.Music,Flipbook.Steps,Flipbook.Hungry,Flipbook.Heart};
    int frames=0;
    for(int i=0;i<tracks.Length;i++){
        var clip=tracks[i];
        Ok(clip.Count==new[]{20,127,127,16}[i]&&clip.Duration==new[]{1600,6440,7200,1870}[i],"timeline "+i);
        foreach(int animal in Rutina.Animales){
            var pet=new Mochi(new Hogar(4));
            pet.Casa.Dormido=false;pet.Casa.Datos.Puestos[4]=animal;
            if(i==3)pet.Greet();else pet.Preview(i==2?3:i);
            for(int k=0;k<clip.Count;k++){
                double t=clip.Start(k)/1000.0;
                Ok(clip.Index(t)==k&&clip.Index(t+clip.Duration*.001)==k,"hold "+k);
                pet.Animar(t,false);
                Ok(pet.Acting,"missing frame "+i+" / "+k);
                using(var dc=new DrawingVisual().RenderOpen())pet.Pintar(new Pincel(dc));
                frames++;
            }
        }
    }
    var actor=new Mochi(home);home.Dormido=false;home.Datos.Saciedad=20;
    var moments=new Moments(new Random(42));
    actor.Animar(19,false);
    Ok(moments.Check(actor,true,true)=="¿Comemos algo?"&&moments.Check(actor,true,true)==null,"food cues");
    home.Datos.Saciedad=80;actor.Quiet();actor.Animar(1900,false);
    Ok(moments.Check(actor,false,false)==null&&moments.Check(actor,true,false)!=null&&actor.Greeting,"notes");
    var rules=new OpcionesFoco();
    Ok(rules.Buscar("discord",()=>null)==4&&rules.Buscar("DiscordPTB",()=>null)==4&&rules.Buscar("chrome",()=>null)<0,"focus groups");
    var a=new Objetivo{H=new IntPtr(42),Pid=43,Nombre="discord",App=4,Started=41};
    var b=new Objetivo{H=a.H,Pid=a.Pid,Nombre=a.Nombre,App=a.App,Started=45};
    var browser=new Objetivo{H=new IntPtr(80),Pid=81,Nombre="chrome",Started=44};
    var session=new SesionFoco(rules,false);
    int closes=0,reply=-1;
    session.Cerrar=o=>{Ok(o==a,"only the matching window");closes++;return true;};
    session.Iniciar(0);session.Paso(.1,a);session.Paso(1.5,a);
    Ok(session.Actual==a&&closes==0,"run before close");
    session.Paso(1.66,a);session.Paso(3.2,a);session.Paso(3.5,a);
    Ok(session.Actual==null&&closes==1,"one close request");
    session.Iniciar(0);session.Paso(.1,a);session.Paso(1.65,b);
    Ok(session.Actual==null&&closes==1,"same handle reused");
    session.Iniciar(0);session.Paso(.1,a);session.Paso(.5,null);session.Paso(1.65,null);
    Ok(session.Actual==null&&closes==1,"switch away");
    session.Prueba=true;session.Iniciar(0);session.Paso(.1,a);session.Paso(1.65,a);
    session.Prueba=false;rules.Estricto=false;session.Iniciar(0);session.Paso(.1,a);session.Paso(1.65,a);
    Ok(closes==1,"preview and reminders");
    session.Iniciar(0);session.Web(2,browser,.1,n=>reply=n);session.Paso(1.65,browser);Ok(reply==1,"browser reminder");
    rules.Estricto=true;session.Iniciar(0);session.Web(2,browser,.1,n=>reply=n);session.Paso(1.65,browser);
    Ok(reply==2&&closes==1,"tab only");
    session.Iniciar(0);session.Web(2,browser,.1,n=>reply=n);session.Parar();Ok(reply==0,"cancel tab");
    rules.Grupos=0;session.Iniciar(0);session.Paso(.1,a);Ok(session.Actual==null,"excluded app");
    session.Paso(1500,a);Ok(session.Termino&&!session.Activa,"time limit");
    var row=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Rows=1};
    foreach(double t in new[]{.52,1.54,1.94}){
        var runner=new CarreraFoco(actor){T=t,Suave=t>1.8};
        row.Children.Add(new Border{Child=runner,Background=U.B("F5EFDA")});
    }
    Foto(row,"focus-run",942,188);
    var portraits=new System.Windows.Controls.Primitives.UniformGrid{Columns=4,Rows=6};
    foreach(int animal in Rutina.Animales)for(int i=0;i<4;i++){
        var m=new Mochi(new Hogar(22));m.Casa.Dormido=false;m.Casa.Datos.Puestos=new[]{-1,-1,-1,-1,animal};
        if(i==3)m.Greet();else m.Preview(i==2?3:i);
        m.Animar(new[]{.64,1.25,.15,1.21}[i],false);
        portraits.Children.Add(new Border{Child=m,Background=U.B(new[]{"E5F2F2","FDEADA","FFF1C9","F8E4ED"}[i])});
    }
    Foto(portraits,"all-pets",880,1272,.7);
    Console.WriteLine("OK Focus run, cancellation, reminders, window and tab requests, alerts and "+frames+" pet frames");
 }
 static void MotionPreview(){
    MotionStrip.Prepare().Wait();
    var strip=new System.Windows.Controls.Primitives.UniformGrid{Columns=4,Rows=1};
    var pets=new Mochi[4];
    for(int index=0;index<4;index++){
        var actor=pets[index]=new Mochi(new Hogar(4)){Playing=index<2,DanceStyle=index%3};
        actor.Casa.Dormido=false;
        actor.Casa.Datos.Puestos=new[]{-1,-1,-1,-1,-1};
        strip.Children.Add(new Border{Child=actor,Background=U.B(new[]{"E5F2F2","FDEADA","FFF1C9","F8E4ED"}[index])});
        if(index==2)actor.Preview(3);
        if(index==3)actor.Greet();
    }
    for(int i=0;i<32;i++){
        foreach(var pet in pets){
            if(i==28)pet.Playing=false;
            pet.Animar(i*.06,false);pet.InvalidateVisual();
        }
        Foto(strip,"dance-"+i.ToString("00"),880,212,.6);
    }
 }
 static void Measure(Application app,string view){
    var pet=new Mochi(new Hogar(1)){Playing=view=="dance"};
    pet.Casa.Dormido=false;
    FrameworkElement panel=pet;
    if(view=="editor"){
        var engine=new Bruma.Motor(app,new EventWaitHandle(false,EventResetMode.ManualReset),new EventWaitHandle(false,EventResetMode.ManualReset),true);
        var window=new Bruma.Estudio(engine);window.Seleccionar(7);panel=(FrameworkElement)window.Content;
    }else if(view=="settings")panel=new Ficha(pet,null,delegate{},7);
    var size=view=="editor"?new Size(1010,752):view=="settings"?new Size(398,624):new Size(220,212);
    var target=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);
    panel.Measure(size);panel.Arrange(new Rect(size));panel.UpdateLayout();target.Render(panel);
    using(var process=System.Diagnostics.Process.GetCurrentProcess()){
        var watch=System.Diagnostics.Stopwatch.StartNew();
        var cpu=process.TotalProcessorTime;
        long peak=0,ws=0,priv=0;
        for(int i=1;i<=180;i++){
            pet.Animar(i/30.0,false);
            if(panel is Ficha)((Ficha)panel).Paso();else panel.InvalidateVisual();
            panel.UpdateLayout();target.Clear();target.Render(panel);
            int wait=(int)(i*1000.0/30-watch.ElapsedMilliseconds);
            if(wait>0)Thread.Sleep(wait);
            process.Refresh();peak=Math.Max(peak,process.WorkingSet64);
            if(i>30){ws+=process.WorkingSet64;priv+=process.PrivateMemorySize64;}
        }
        double seconds=watch.Elapsed.TotalSeconds;
        Console.WriteLine("{0}: {1:0.0} MiB WS, {2:0.0} MiB private, {3:0.0} MiB peak, {4:0.00} CPU seconds in {5:0.00} seconds",
            view,ws/150.0/1048576,priv/150.0/1048576,peak/1048576.0,(process.TotalProcessorTime-cpu).TotalSeconds,seconds);
        GC.KeepAlive(panel);
    }
 }
 [STAThread] static void Main(string[] args){
  try{var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};if(args.Length==1&&args[0]=="--compare"){CompareMotions();return;}if(args.Length==1&&args[0]=="--motion"){MotionPreview();return;}if(args.Length==2&&args[0]=="--measure"){Measure(app,args[1]);return;}
  Motion382();Restored381();Desktop38();Llaves();Bateria();Siesta();Visual();VerificarDibujos();Gaming37();Juegos37();EstudioPrueba(app);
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
  var p=Modal("Gaming",608);p.Children.Clear();
  PanelJuego(p,new System.Collections.Generic.List<VentanaJuego>{ new VentanaJuego{Pid=1264,Nombre="spotify",Ram=532000000,Ventana=new IntPtr(2),Ruta=@"C:\apps\spotify.exe"},
   new VentanaJuego{Pid=872,Nombre="firefox",Ram=323456789,Ventana=new IntPtr(1),Ruta=@"C:\apps\firefox.exe"},
   new VentanaJuego{Pid=6176,Nombre="wallpaper64",Ram=173817600},new VentanaJuego{Pid=5844,Nombre="explorer",Ram=154329600},
   new VentanaJuego{Pid=9080,Nombre="Bruma",Ram=91257856}},new System.Collections.Generic.List<TemporalJuego>{new TemporalJuego{Nombre="test.tmp",Bytes=4545600}},1240045060);
 }}}