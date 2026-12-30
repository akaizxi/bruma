using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Bruma
{
    internal sealed class Lugar
    {
        public bool Activo{get;set;}
        public int Sitio{get;set;}
        public int Opacidad{get;set;}
        public bool Encima{get;set;}
        public bool Fijo{get;set;}
        public bool Movido{get;set;}
        public double X{get;set;}
        public double Y{get;set;}
        public Lugar(){Opacidad=94;}
        internal Lugar Copiar(){return (Lugar)MemberwiseClone();}
    }
    internal sealed class Perfil
    {
        public Lugar[] Modulos{get;set;}
        public bool Mascota{get;set;}
        public string Apodo{get;set;}
        public Lugar Gato{get;set;}
        public int TamanoGato{get;set;}
        public bool DesktopCount{get;set;}
        public bool PositiveNotes{get;set;}
        public bool IdleSteps{get;set;}
        public bool MusicDance{get;set;}
        public int DanceStyle{get;set;}
        public int PetMinutes{get;set;}
        public bool? SignIn{get;set;}
        public bool Teclea{get;set;}
        public bool OcultarGato{get;set;}
        public bool SinAvisos{get;set;}
        public bool SensoresExtra{get;set;}
        public bool UbicacionNueva{get;set;}
        public int UltimaFicha{get;set;}
        internal bool Hay(int sitio){return Modulos.Any(x=>x.Activo&&x.Sitio==sitio);}
        internal int[] Anclados(int sitio){return Enumerable.Range(0,3).Where(i=>Modulos[i].Activo&&Modulos[i].Sitio==sitio).ToArray();}
        internal void Anclar(int w,int destino){
            var m=Modulos[w];m.Sitio=destino;
            if(m.Activo){if(destino==1)Barra=true;if(destino==2)Isla=true;}
        }
        internal void Liberar(int sitio){foreach(var m in Modulos)if(m.Activo&&m.Sitio==sitio)m.Sitio=0;}
        internal void ImportarMini(){
            if(UbicacionNueva)return;
            UbicacionNueva=true;
            try{
                var l=File.ReadAllLines(Path.Combine(Programa.Datos,"widgets.txt"));
                for(int i=0;i<Math.Min(2,l.Length);i++){
                    var v=l[i].Split(';');int n;
                    if(!int.TryParse(v[0],out n)||n<1||n>7)continue;
                    Modulos[i].Activo=true;
                    Modulos[i].Sitio=(n&1)!=0?0:(n&2)!=0&&Barra?1:(n&4)!=0&&Isla?2:0;
                    int x,y;
                    if(v.Length==3&&int.TryParse(v[1],out x)&&int.TryParse(v[2],out y)){
                        Modulos[i].Movido=true;Modulos[i].X=x;Modulos[i].Y=y;
                    }
                }
            }catch(Exception){}
        }
        public string Id{get;set;}
        public string Nombre{get;set;}
        public int Escena{get;set;}
        public bool Favorito{get;set;}
        public bool Barra{get;set;}
        public bool Widget{get;set;}
        public bool Notas{get;set;}
        public bool NotasClaras{get;set;}
        public bool NotasEncima{get;set;}
        public int OpacidadNotas{get;set;}
        public int PosicionNotas{get;set;}
        public double NotasX{get;set;}
        public double NotasY{get;set;}
        public bool Clima{get;set;}
        public bool Musica{get;set;}
        public int ColorBarra{get;set;}
        public int Opacidad{get;set;}
        public Preferencias Opciones{get;set;}
        public int Tamano{get;set;}
        public int Tinta{get;set;}
        public int Posicion{get;set;}
        public double X{get;set;}
        public double Y{get;set;}
        public bool Encima{get;set;}
        public bool SoloHora{get;set;}
        public bool ConPausa{get;set;}
        public bool SinAnimacion{get;set;}
        public bool SegundosWidget{get;set;}
        public bool Bloqueado{get;set;}
        internal bool Propio {get{return Id!=null && Id.StartsWith("p-");}}
        public bool Isla{get;set;}
        public int SegundosFoco{get;set;}
        public bool Pasar{get;set;}
        public bool FueraDeJuegos{get;set;}
        public bool ClimaIsla{get;set;}
        public bool Reaccion{get;set;}
        public int ModoIsla{get;set;}
        public int EscalaIsla{get;set;}
        public int OpacidadIsla{get;set;}
        public int OpacidadWidget{get;set;}
        public int AnclaIsla{get;set;}
        public string FondoIsla{get;set;}
        public string Acento{get;set;}
        public string FondoBarra{get;set;}
        public string TintaWidget{get;set;}
        internal static readonly string[] Modos={"Música","Controles","Estado","Calendario"};
        internal static readonly string[] Anclas={"Arriba, centro","Arriba, izquierda","Arriba, derecha"};
        internal static readonly string[] Acentos={"86CCFF","8CE6C3","FFAE87","CAB1FF","FF99C5","FFDA79"};
        internal string ColorReal{get{return FondoBarra??Tonos[ColorBarra];}}
        internal string TextoReal{get{return TintaWidget??Letras[Tinta];}}
        internal int Pestana {get{return UltimaFicha>=0&&UltimaFicha<=7?UltimaFicha:Mascota?7:Hay(0)?4+Array.FindIndex(Modulos,x=>x.Activo):Notas?3:Isla?2:Barra?0:1;}}
        internal static string Hex(string v){
            string s=(v??"").Trim().TrimStart('#').ToUpperInvariant();
            return s.Length==6 && s.All(c=>Uri.IsHexDigit(c))?s:null;
        }
        internal bool Alguno{get{return Mascota||Barra||Widget||Isla||Notas||Hay(0);}}
        internal string Resumen{get{
            if(!Alguno)return Idioma.T("Solo Windows");
            if(Idioma.Actual!=0||Mascota||Notas||Modulos.Any(x=>x.Activo)){
                var partes=new List<string>();
                if(Barra)partes.Add("Barra");
                if(Widget)partes.Add("Widget");
                if(Isla)partes.Add("Isla");
                if(Notas)partes.Add("Notas");
                if(Mascota)partes.Add("Mascota");
                for(int i=0;i<3;i++)if(Modulos[i].Activo)partes.Add(Widgets.Nombres[i]);
                return string.Join(" · ",partes.Select(Idioma.T));
            }
            if(Isla)return Barra?(Widget?"Barra, widget e isla":"Barra e isla"):(Widget?"Widget e isla":"Solo isla");
            return Barra?(Widget?"Barra y widget":"Solo barra"):"Solo widget";
        }}
        internal static readonly string[] Tonos={"191E27","122B4F","2D2145","39242A","133432","101114"};
        internal static readonly string[] Letras={"ADE0FF","F8FBFF","D6C4FF","FFDCAD","A5F1DE","122038"};
        internal static readonly string[] Colores={"Grafito","Azul","Violeta","Cobre","Bosque","Negro"};
        internal static readonly string[] Tintas={"Celeste","Blanco","Lavanda","Arena","Menta","Oscuro"};
        internal static readonly string[] Posiciones={"Arriba a la derecha","Arriba a la izquierda","Abajo a la derecha","Abajo a la izquierda","Personalizada"};
        public Perfil(){
            Modulos=new[]{new Lugar(),new Lugar(),new Lugar()};UltimaFicha=-1;
            Gato=new Lugar{Encima=true,Opacidad=100};TamanoGato=100;PositiveNotes=IdleSteps=DesktopCount=Teclea=OcultarGato=true;PetMinutes=25;Apodo="Mochi";
            Barra=Widget=Clima=Musica=true;
            OpacidadNotas=89;PosicionNotas=1;
            Opciones=new Preferencias();Opacidad=96;Tamano=100;
            OpacidadWidget=100;FondoIsla="000000";Acento="FFFFFF";SegundosFoco=1500;ModoIsla=3;
            EscalaIsla=100;OpacidadIsla=90;Pasar=true;FueraDeJuegos=true;Reaccion=true;
        }
        internal Perfil Copiar(){
            var p=(Perfil)MemberwiseClone();p.Gato=(Gato??new Lugar()).Copiar();p.Opciones=Opciones.Copia();p.Modulos=Modulos.Select(x=>x.Copiar()).ToArray();return p;
        }
        internal static int Limite(int n,int a,int b){return Math.Max(a,Math.Min(b,n));}
        internal void Validar(){
            DanceStyle=Limite(DanceStyle,0,2);
            if(PetMinutes<0||PetMinutes>180)PetMinutes=25;
            if(Gato==null)Gato=new Lugar{Encima=true,Opacidad=100};
            if(!(Math.Abs(Gato.X)<100000&&Math.Abs(Gato.Y)<100000))Gato.Movido=false;
            Gato.Opacidad=Limite(Gato.Opacidad,30,100);TamanoGato=Limite(TamanoGato,65,175);
            Apodo=string.IsNullOrWhiteSpace(Apodo)?"Mochi":Apodo.Trim();
            if(Apodo.Length>16)Apodo=Apodo.Substring(0,16);
            if(Modulos==null||Modulos.Length!=3)Modulos=new[]{new Lugar(),new Lugar(),new Lugar()};
            for(int i=0;i<3;i++){
                var m=Modulos[i]=Modulos[i]??new Lugar();
                m.Opacidad=Limite(m.Opacidad,15,100);m.Sitio=Limite(m.Sitio,0,2);
                if(!(Math.Abs(m.X)<100000&&Math.Abs(m.Y)<100000)){m.X=m.Y=0;m.Movido=false;}
            }
            if(!Barra)Liberar(1);if(!Isla)Liberar(2);
            OpacidadNotas=Limite(OpacidadNotas,35,100);
            PosicionNotas=Limite(PosicionNotas,0,4);
            if(!(Math.Abs(NotasX)<100000 && Math.Abs(NotasY)<100000)){
                NotasX=NotasY=0;PosicionNotas=1;
            }
            if(SegundosFoco<1 || SegundosFoco>10800)SegundosFoco=1500;
            ModoIsla=Limite(ModoIsla,0,3);AnclaIsla=Limite(AnclaIsla,0,2);EscalaIsla=Limite(EscalaIsla,75,150);
            OpacidadWidget=Limite(OpacidadWidget,5,100);OpacidadIsla=Limite(OpacidadIsla,0,100);
            TintaWidget=Hex(TintaWidget);FondoBarra=Hex(FondoBarra);
            FondoIsla=Hex(FondoIsla)??"090C12";Acento=Hex(Acento)??Acentos[0];
            if(Opciones==null)Opciones=new Preferencias();
            Opciones.Pines=null;
            if(string.IsNullOrWhiteSpace(Nombre))Nombre="Mi perfil";
            Nombre=Nombre.Trim();if(Nombre.Length>32)Nombre=Nombre.Substring(0,32);
            Escena=Limite(Escena,0,8);ColorBarra=Limite(ColorBarra,0,5);
            Opacidad=Limite(Opacidad,0,100);Tamano=Limite(Tamano,75,175);
            Posicion=Limite(Posicion,0,4);Tinta=Limite(Tinta,0,5);
            if(!(Math.Abs(X)<100000 && Math.Abs(Y)<100000)){X=Y=0;Posicion=0;}
        }
        internal static Perfil Base(){
            return new Perfil{Id="escritorio",Nombre="Escritorio",Isla=true,Widget=false,Barra=false};
        }
    }

    // Un solo escritorio. La lista anterior se lee únicamente para recuperar la última selección.
    internal sealed class Catalogo
    {
        public System.Collections.Generic.List<Perfil> Perfiles{get;set;}
        public string Seleccion{get;set;}
        internal static string Ruta{get{return Path.Combine(Programa.Datos,"escritorio-2.3.1.json");}}
        internal Perfil Elegido{get{return Perfiles.FirstOrDefault(p=>p!=null && p.Id==Seleccion)??Perfiles.First(p=>p!=null);}}
        internal static Catalogo Unico(Perfil p){
            p=p.Copiar();p.Id="escritorio";p.Nombre="Escritorio";p.Favorito=false;p.Validar();
            return new Catalogo{Perfiles=new List<Perfil>{p},Seleccion=p.Id};
        }
        internal static Catalogo Nuevo(bool importar){
            var p=Perfil.Base();
            if(importar){
                if(File.Exists(Path.Combine(Programa.Datos,"preferencias.json")))p.Opciones=Preferencias.Leer().Copia();
                try{
                    string anterior=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BrumaWidget","ajustes.txt");
                    if(File.Exists(anterior))Importar(p,File.ReadAllLines(anterior));
                }catch(Exception){}
            }
            return Unico(p);
        }
        internal static void Importar(Perfil p,string[] valores){
            if(valores.Length<5)return;
            double x,y,t;
            if(!double.TryParse(valores[0],NumberStyles.Float,CultureInfo.InvariantCulture,out x)||
               !double.TryParse(valores[1],NumberStyles.Float,CultureInfo.InvariantCulture,out y)||
               !double.TryParse(valores[2],NumberStyles.Float,CultureInfo.InvariantCulture,out t)||
               !(t>=.75 && t<=1.75 && Math.Abs(x)<100000 && Math.Abs(y)<100000))return;
            p.Posicion=4;p.X=x;p.Y=y;p.Tamano=(int)Math.Round(t*100);p.Tinta=valores[3]=="True"?5:0;p.Encima=valores[4]=="True";
        }
        internal static Catalogo Leer(){
            var js=new JavaScriptSerializer();
            foreach(var archivo in new[]{Ruta,Ruta+".bak",Path.Combine(Programa.Datos,"escritorio-2.2.json"),Path.Combine(Programa.Datos,"escritorio-2.2.json.bak"),Path.Combine(Programa.Datos,"perfiles-2.1.json"),Path.Combine(Programa.Datos,"perfiles-2.json")}){
                if(!File.Exists(archivo))continue;
                try{
                    var c=js.Deserialize<Catalogo>(File.ReadAllText(archivo));
                    var p=c.Elegido;p.Validar();p.ImportarMini();return Unico(p);
                }catch(Exception){}
            }
            var inicial=Nuevo(true);inicial.Elegido.ImportarMini();return inicial;
        }
        internal void Guardar(){
            Directory.CreateDirectory(Programa.Datos);
            string tmp=Ruta+".nuevo";
            File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(this));
            if(File.Exists(Ruta))File.Replace(tmp,Ruta,Ruta+".bak");else File.Move(tmp,Ruta);
        }
        internal void Reemplazar(Perfil p,bool elegir){
            var c=Unico(p);Perfiles=c.Perfiles;Seleccion=c.Seleccion;
        }
    }
}
