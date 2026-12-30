// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading;
using System.Net.Http;
using System.Threading.Tasks;

namespace Bruma {
    // Los dos equipos conservan una copia. La comida se une por evento y los
    // accesorios se revelan en el mismo orden en ambos aunque se pierda la red.
    internal sealed class Bitacora {
        internal const long Minuto=60000,Dia=1440*Minuto;
        internal static long Ahora {get{return DateTime.UtcNow.Ticks/10000;}}
        internal long Inicio=Ahora,Bano,Juego;
        // Abiertos representa sólo el prefijo de la partida antigua. Guardamos
        // los premios nuevos por identidad para conservar el armario al migrar.
        internal int Abiertos,Sellos;
        internal ulong Hallazgos;
        internal long[] Traje=new long[Armario.Ranuras];
        internal long[] Comidas=new long[0];
        internal int[] Dias=new int[0];
        internal long[] Ultimo=new long[2];
        internal static int[] Mazo(byte[] clave){
            var r=new Random(BitConverter.ToInt32(clave,0));
            // Conserva el orden exacto de los 18 premios de 2.6 a 2.9.
            var orden=new List<int>();
            while(orden.Count<18){
                var libres=Enumerable.Range(0,18).Where(i=>!orden.Contains(i))
                    .SelectMany(i=>Enumerable.Repeat(i,Armario.Peso(i))).ToList();
                orden.Add(libres[r.Next(libres.Count)]);
            }
            orden.Add(r.Next());
            return orden.ToArray();
        }
        static long[] Unir(long[] a,long[] b){
            return a.Union(b).OrderByDescending(x=>x).Take(144).OrderBy(x=>x).ToArray();
        }
        internal void Sumar(Bitacora otra){
            if(otra.Inicio!=Inicio)throw new InvalidDataException();
            Hallazgos|=otra.Hallazgos;Abiertos=Math.Max(Abiertos,otra.Abiertos);Sellos|=otra.Sellos;
            Comidas=Unir(Comidas,otra.Comidas);
            Dias=Dias.Union(otra.Dias).OrderBy(x=>x).Take(18).ToArray();
            Bano=Math.Max(Bano,otra.Bano);Juego=Math.Max(Juego,otra.Juego);
            for(int i=0;i<Traje.Length;i++)Traje[i]=Math.Max(Traje[i],otra.Traje[i]);
            for(int i=0;i<2;i++)Ultimo[i]=Math.Max(Ultimo[i],otra.Ultimo[i]);
        }
        internal Crianza Ver(long ahora,int[] orden){
            long lapso=Math.Max(0,ahora-Inicio);
            var c=new Crianza{Compartida=true,Sellos=Sellos,Bano=Bano*10000,Juego=Juego*10000};
            c.Piezas=orden.Take(Abiertos).Union(Enumerable.Range(0,Armario.Pieza.Length)
                .Where(i=>(Hallazgos&(1UL<<i))!=0)).OrderBy(i=>i).ToList();
            int premios=2+(int)(lapso/(360*Minuto))+Dias.Length;
            c.Sobres=Math.Max(0,Math.Min(Armario.Pieza.Length,premios)-c.Piezas.Count);
            c.SobreUtc=(Inicio+lapso/(360*Minuto)*(360*Minuto))*10000;
            for(int i=0;i<Traje.Length;i++){
                int id=(int)(Traje[i]%100)-1;
                if(id>=0&&c.Piezas.Contains(id)&&Armario.Sitio(id)==i)c.Puestos[i]=id;
            }
            long tiempo=Inicio;
            foreach(long dato in Comidas){
                long t=dato/100;
                c.Saciedad=(int)Math.Max(0,c.Saciedad-Math.Max(0,t-tiempo)/(18*Minuto));
                c.Saciedad=Math.Min(100,c.Saciedad+Armario.Puntos[(int)(dato%10)]);
                tiempo=t;
            }
            c.Saciedad=(int)Math.Max(0,c.Saciedad-Math.Max(0,ahora-tiempo)/(18*Minuto));
            c.ComidaUtc=tiempo*10000;return c;
        }
        internal bool Hacer(int tipo,int id,long tiempo,int persona,int[] orden){
            var c=Ver(tiempo,orden);
            long t=Math.Max(Inicio,Math.Max(tiempo,Ultimo[persona]/100+1));
            int gesto;
            if(tipo==0&&id>=0&&id<3&&c.Saciedad<100){
                Comidas=Unir(Comidas,new[]{t*100+persona*10+id});
                Dias=Dias.Union(new[]{(int)(t/Dia)}).OrderBy(x=>x).Take(18).ToArray();
                gesto=id;
            }else if(tipo==1&&c.Sobres>0&&!c.Completa){ 
                // Con el mismo inventario ambos equipos obtienen el mismo premio,
                // aun cuando abren simultáneamente y sin conexión.
                int semilla=orden[18];
                foreach(int pieza in c.Piezas)semilla=unchecked(semilla*397+pieza+1);
                int nuevo=new Reparto(c).Sortear(new Random(semilla));
                Hallazgos|=1UL<<nuevo;gesto=3;}
            else if(tipo==2&&c.Piezas.Contains(id)){
                int i=Armario.Sitio(id);
                t=Math.Max(t,Traje[i]/100+1);
                Traje[i]=t*100+(c.Puestos[i]==id?0:id+1);gesto=4;
            }else if(tipo==3&&(id==0||id==1)){
                if(id==0)Bano=t;else Juego=t;gesto=5+id;
            }else if(tipo==4&&id>=0&&id<3){
                Sellos|=1<<id;Juego=t;gesto=7+id;
            }else return false;
            Ultimo[persona]=t*100+gesto;return true;
        }
        internal byte[] Bytes(){
            using(var s=new MemoryStream())using(var w=new BinaryWriter(s)){
                w.Write((byte)2);w.Write(Inicio);w.Write(Abiertos);w.Write(Hallazgos);w.Write(Bano);w.Write(Juego);
                foreach(long i in Traje)w.Write(i);foreach(long i in Ultimo)w.Write(i);
                w.Write((byte)Comidas.Length);foreach(long i in Comidas)w.Write(i);
                w.Write((byte)Dias.Length);foreach(int i in Dias)w.Write(i);
                // Las partidas 2.6 terminan aquí. El último byte es el álbum opcional.
                if(Sellos!=0)w.Write((byte)Sellos);
                return s.ToArray();
            }
        }
        internal static Bitacora Leer(byte[] datos){
            using(var s=new MemoryStream(datos))using(var r=new BinaryReader(s)){
                byte formato=r.ReadByte();if(formato!=1&&formato!=2)throw new InvalidDataException();
                var l=new Bitacora{Inicio=r.ReadInt64(),Abiertos=r.ReadInt32(),Hallazgos=formato==2?r.ReadUInt64():0,Bano=r.ReadInt64(),Juego=r.ReadInt64()};
                if((l.Hallazgos>>Armario.Pieza.Length)!=0)throw new InvalidDataException();
                for(int i=0;i<(formato==1?3:l.Traje.Length);i++)l.Traje[i]=r.ReadInt64();
                for(int i=0;i<2;i++)l.Ultimo[i]=r.ReadInt64();
                l.Comidas=Enumerable.Range(0,r.ReadByte()).Select(x=>r.ReadInt64()).ToArray();
                l.Dias=Enumerable.Range(0,r.ReadByte()).Select(x=>r.ReadInt32()).ToArray();
                if(s.Length-s.Position==1)l.Sellos=r.ReadByte();
                if(l.Sellos>7)throw new InvalidDataException();
                long max=Ahora+15*Minuto;
                if(l.Abiertos<0||l.Abiertos>18||l.Inicio<60000000000000L||l.Inicio>max||l.Comidas.Length>144||l.Dias.Length>18||
                    l.Bano<0||l.Juego<0||l.Bano>max||l.Juego>max||l.Traje.Concat(l.Ultimo).Any(x=>x<0||x/100>max)||
                    l.Comidas.Any(x=>x/100<l.Inicio||x/100>max||x%10>2)||l.Dias.Any(x=>x<l.Inicio/Dia||x>max/Dia)||
                    s.Position!=s.Length)throw new InvalidDataException();
                return l;
            }
        }
    }

    internal sealed class Dupla {
        readonly string ruta;
        Buzon transporte;
        Buzon red {get{return transporte??(transporte=new Buzon());}}
        CancellationTokenSource enlace,peticion;
        byte[] llave;
        int[] orden;
        bool creador,activo;
        Bitacora libro;
        internal bool Existe {get{return llave!=null;}}
        internal bool Activa {get{return Existe&&activo;}}
        internal bool Buscando {get{return peticion!=null;}}
        internal bool Fallo;
        internal string Codigo,Nota="";
        internal DateTime Vence;
        internal Crianza Estado {get;private set;}
        internal event Action<int> Evento;
        internal int Version;
        internal bool CanalListo {get;private set;}
        internal long Otro {get{return Existe?libro.Ultimo[creador?1:0]:0;}}
        internal string Actividad {
            get{
                long u=Otro; if(u==0)return "Todavía no hay cuidados de la otra persona.";
                string[] acciones={"le dio manzana","le dio una galletita","le dio pollo","abrió un sobre","cambió la ropa","le dio un baño","jugó con la mascota","fue a la sierra","visitó el faro","acampó en el bosque"};
                if(u%100>=acciones.Length)return "";
                var f=new DateTime(u/100*10000,DateTimeKind.Utc).ToLocalTime();
                return f.ToString("dd/MM  HH:mm")+"  ·  Tu compañero "+acciones[(int)(u%100)]+".";
            }
        }
        internal Dupla(string fichero,Buzon transporte=null){
            ruta=fichero;this.transporte=transporte;
            if(!File.Exists(ruta))return;
            try{
                byte[] b=ProtectedData.Unprotect(File.ReadAllBytes(ruta),null,DataProtectionScope.CurrentUser);
                if(b.Length<36||b[0]!=1)throw new InvalidDataException();
                libro=Bitacora.Leer(b.Skip(35).ToArray());llave=b.Skip(3).Take(32).ToArray();
                creador=b[1]==1;activo=b[2]==1;orden=Bitacora.Mazo(llave);Recalcular();
            }catch{llave=null;Avisar("No se pudo leer la partida compartida.");}
        }
        void Avisar(string s){if(Nota==s)return;Nota=s;Version++;}
        bool Guardar(){
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(ruta));
                var bytes=new byte[]{1,(byte)(creador?1:0),(byte)(activo?1:0)}.Concat(llave).Concat(libro.Bytes()).ToArray();
                File.WriteAllBytes(ruta+".tmp",ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser));
                if(File.Exists(ruta))File.Replace(ruta+".tmp",ruta,null);else File.Move(ruta+".tmp",ruta);
                Fallo=false;return true;
            }catch{Fallo=true;Avisar("No se pudo guardar en esta PC.");return false;}
        }
        internal void Recalcular(){if(Existe)Estado=libro.Ver(Bitacora.Ahora,orden);}
        internal bool Cambiar(int tipo,int id){
            Fallo=false;if(!Activa)return false;
            var previo=libro.Bytes();
            if(!libro.Hacer(tipo,id,Bitacora.Ahora,creador?0:1,orden))return false;
            if(!Guardar()){libro=Bitacora.Leer(previo);return false;}
            Recalcular();Version++;Programar();return true;
        }
        static void Parar(ref CancellationTokenSource c){
            var viejo=c;c=null;if(viejo!=null){viejo.Cancel();viejo.Dispose();}
        }
        internal void Cancelar(){
            Parar(ref peticion);Codigo=null;
            if(!Existe)Avisar("");Version++;
        }
        internal void Pausar(){
            Cancelar();Parar(ref enlace);CanalListo=false;enviando=false;
        }
        internal void Usar(bool juntos){
            if(!Existe)return;
            bool anterior=activo;activo=juntos;
            if(!Guardar()){activo=anterior;return;}
            Pausar();Version++;Avisar("");Reanudar();
        }
        internal void Olvidar(){
            try{if(File.Exists(ruta))File.Delete(ruta);}
            catch{Avisar("No se pudo borrar la pareja.");return;}
            Pausar();activo=false;llave=null;Estado=null;libro=null;orden=null;Version++;Avisar("");
        }
        bool Vincular(byte[] nueva,bool yo,long inicio){
            llave=nueva;creador=yo;activo=true;
            libro=new Bitacora{Inicio=inicio};orden=Bitacora.Mazo(llave);
            if(!Guardar()){llave=null;activo=false;return false;}
            Recalcular();Codigo=null;Version++;Reanudar();return true;
        }
        internal void Invitar(){if(!Existe&&!Buscando)Iniciar(Sello.Nuevo(),true);}
        internal void Entrar(string codigo){
            if(Existe||Buscando)return;
            if(Sello.Clave(codigo)==null){Avisar("Revisá el código de 25 caracteres.");return;}
            Iniciar(codigo,false);
        }
        static RSACryptoServiceProvider Rsa(){
            var r=new RSACryptoServiceProvider(2048,new CspParameters{Flags=CspProviderFlags.CreateEphemeralKey});
            r.PersistKeyInCsp=false;return r;
        }
        async void Iniciar(string codigo,bool doy){
            var k=Sello.Clave(codigo);Codigo=doy?codigo:null;Vence=DateTime.UtcNow.AddMinutes(doy?10:1);
            peticion=new CancellationTokenSource();var ct=peticion.Token;
            peticion.CancelAfter(Vence-DateTime.UtcNow);Avisar("Conectando…");Version++;
            byte[] elegido=null,respuesta=null;
            bool enviandoLlave=false;
            try{
                using(var rsa=doy?null:Rsa()){
                    var solicitud=doy?null:rsa.ExportParameters(false).Modulus;
                    Action<byte[]> enviar=async b=>{
                        try{await red.Enviar(Sello.Canal(k,doy),Sello.Cerrar(k,doy,b),ct);}
                        catch{if(!ct.IsCancellationRequested&&!Existe)Avisar("No se pudo enviar. Revisá internet.");}
                    };
                    Action<byte[]> aceptar=async b=>{
                        if(enviandoLlave||ct.IsCancellationRequested)return;
                        enviandoLlave=true;
                        try{
                            if(elegido==null){
                                using(var pub=Rsa()){
                                    pub.ImportParameters(new RSAParameters{Modulus=b,Exponent=new byte[]{1,0,1}});
                                    var nueva=Sello.Azar(32);long inicio=Bitacora.Ahora;
                                    var salida=pub.Encrypt(nueva.Concat(BitConverter.GetBytes(inicio)).ToArray(),true);
                                    if(!Vincular(nueva,true,inicio))return;
                                    elegido=b;respuesta=salida;
                                    if(!ct.IsCancellationRequested)peticion.CancelAfter(TimeSpan.FromSeconds(55));
                                }
                            }
                            if(elegido.SequenceEqual(b)){
                                var envuelto=Sello.Cerrar(k,true,respuesta);
                                for(int intento=0;intento<3&&!ct.IsCancellationRequested;intento++){
                                    if(intento>0)await Task.Delay(12000,ct);
                                    try{await red.Enviar(Sello.Canal(k,true),envuelto,ct);}
                                    catch(InvalidOperationException){break;}
                                    catch(HttpRequestException){}
                                }
                            }
                        }catch{if(!ct.IsCancellationRequested)Avisar("No se completó el enlace.");}
                        finally{enviandoLlave=false;}
                    };
                    await red.Escuchar(Sello.Canal(k,!doy),delegate{
                        if(ct.IsCancellationRequested)return;
                        Avisar(doy?"Esperando a la otra persona…":"Buscando la partida…");
                        if(!doy)enviar(solicitud);
                    },s=>{
                        if(ct.IsCancellationRequested)return;
                        var b=Sello.Abrir(k,!doy,s);if(b==null||b.Length!=256)return;
                        if(doy){aceptar(b);return;}
                        try{
                            var paquete=rsa.Decrypt(b,true);
                            if(paquete.Length!=40)return;
                            long inicio=BitConverter.ToInt64(paquete,32);
                            if(Math.Abs(inicio-Bitacora.Ahora)>15*Bitacora.Minuto)return;
                            if(Vincular(paquete.Take(32).ToArray(),false,inicio))Cancelar();
                        }catch(CryptographicException){}
                    },ct);
                }
            }catch(Exception ex){
                if(!ct.IsCancellationRequested&&!Existe)Avisar(ex is InvalidOperationException?"Límite temporal. Probá más tarde.":"No se pudo conectar con ntfy.sh.");
            }finally{
                if(peticion!=null&&peticion.Token==ct){
                    bool vencio=ct.IsCancellationRequested;Codigo=null;Parar(ref peticion);Version++;
                    if(vencio&&Existe)Avisar("Sin confirmación. Verificá con tu compañero.");
                    if(vencio&&!Existe)Avisar(doy?"El código venció. Creá otro.":"Código vencido o sin respuesta.");
                }
            }
        }
        bool enviando,pendiente,pedir;
        long ultimoPedido,ultimoEnviado;
        internal async void Reanudar(){
            if(!Activa||enlace!=null)return;
            enlace=new CancellationTokenSource();var ct=enlace.Token;
            int demora=5;Avisar("Conectando…");
            while(!ct.IsCancellationRequested){
                try{
                    await red.Escuchar(Sello.Canal(llave,!creador),delegate{
                        if(ct.IsCancellationRequested)return;
                        CanalListo=true;Version++;Avisar("Conectado al servicio");
                        if(Bitacora.Ahora-ultimoPedido>120000){pedir=true;ultimoPedido=Bitacora.Ahora;}
                        Programar();
                    },s=>{
                        if(ct.IsCancellationRequested)return;
                        try{
                            var bytes=Sello.Abrir(llave,!creador,s);if(bytes==null||bytes.Length<10)return;
                            var nuevo=Bitacora.Leer(bytes.Skip(9).ToArray());
                            if(nuevo.Inicio!=libro.Inicio)return;
                            long anterior=Otro;var copia=libro.Bytes();libro.Sumar(nuevo);
                            if(!libro.Bytes().SequenceEqual(copia)){
                                if(!Guardar()){libro=Bitacora.Leer(copia);return;}
                                Recalcular();Version++;
                                if(anterior<Otro&&Bitacora.Ahora-Otro/100<7000&&Evento!=null)Evento((int)(Otro%100));
                            }
                            if(creador&&Buscando)Cancelar();
                            long fecha=BitConverter.ToInt64(bytes,1);
                            if(bytes[0]==1&&fecha>Bitacora.Ahora-60000&&Bitacora.Ahora-ultimoEnviado>4000)Programar();
                        }catch(InvalidDataException){}catch(EndOfStreamException){}
                    },ct);
                }catch(Exception ex){
                    if(ct.IsCancellationRequested)return;
                    CanalListo=false;Version++;
                    bool limite=ex is InvalidOperationException;
                    Avisar(limite?"Límite temporal. Guardado en esta PC.":"Sin red. Guardado en esta PC.");
                    if(limite)demora=300;
                }
                try{await Task.Delay(demora*1000,ct);}catch(OperationCanceledException){return;}
                demora=Math.Min(300,demora*2);
            }
        }
        async void Programar(){
            if(enlace==null||!Activa)return;
            pendiente=true;if(enviando||!CanalListo)return;
            var ct=enlace.Token;enviando=true;
            try{
                while(pendiente&&!ct.IsCancellationRequested&&CanalListo){
                    await Task.Delay(620,ct);
                    var b=new byte[]{(byte)(pedir?1:0)}.Concat(BitConverter.GetBytes(Bitacora.Ahora)).Concat(libro.Bytes()).ToArray();
                    pendiente=false;int esperar=0;
                    try{
                        await red.Enviar(Sello.Canal(llave,creador),Sello.Cerrar(llave,creador,b),ct);
                        if(ct.IsCancellationRequested)return;
                        pedir=false;ultimoEnviado=Bitacora.Ahora;Avisar("Enviado a las "+DateTime.Now.ToString("HH:mm"));
                    }catch(Exception ex){
                        if(ct.IsCancellationRequested)return;
                        bool limite=ex is InvalidOperationException;
                        Avisar(limite?"Límite de ntfy. Guardado local.":"Guardado local. Reintentando…");
                        pendiente=true;esperar=limite?3600000:30000;
                    }
                    if(esperar>0)await Task.Delay(esperar,ct);
                }
            }catch(OperationCanceledException){}finally{if(!ct.IsCancellationRequested)enviando=false;}
        }
    }
}
