// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace Bruma {
    // El código es temporal. La clave de la habitación se entrega al primer
    // participante mediante su clave pública efímera. El servicio sólo transporta avisos.
    internal static class Sello {
        const string Letras="ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        internal static byte[] Azar(int n){
            byte[] b=new byte[n];using(var r=RandomNumberGenerator.Create())r.GetBytes(b);return b;
        }
        static byte[] Derivar(byte[] k,string uso){
            using(var h=new HMACSHA256(k))return h.ComputeHash(Encoding.ASCII.GetBytes("bruma-laguna-v1/"+uso));
        }
        static char Control(string s){
            using(var h=SHA256.Create())return Letras[h.ComputeHash(Encoding.ASCII.GetBytes(s))[0]&31];
        }
        internal static string Nuevo(){
            string s=new string(Azar(24).Select(v=>Letras[v&31]).ToArray());s+=Control(s);
            return string.Join("-",Enumerable.Range(0,5).Select(i=>s.Substring(5*i,5)));
        }
        internal static byte[] Clave(string codigo){
            if(string.IsNullOrWhiteSpace(codigo)||codigo.Length>80)return null;
            string s=codigo.Trim().ToUpperInvariant().Replace("-","").Replace(" ","");
            if(s.Length!=25||s.Any(c=>Letras.IndexOf(c)<0)||Control(s.Substring(0,24))!=s[24])return null;
            return Derivar(Encoding.ASCII.GetBytes(s),"invitacion");
        }
        internal static string Canal(byte[] k,bool anfitrion){
            return "bruma26_"+BitConverter.ToString(Derivar(k,anfitrion?"a":"b"),0,20).Replace("-","").ToLowerInvariant();
        }
        internal static string Cerrar(byte[] k,bool autor,byte[] datos){
            if(datos==null||datos.Length>2700)throw new InvalidDataException();
            byte[] clave=Derivar(k,autor?"autor":"visita");
            using(var aes=Aes.Create())
            using(var h=new HMACSHA256(Derivar(clave,"mac"))){
                aes.Key=Derivar(clave,"aes");aes.GenerateIV();
                using(var cifrar=aes.CreateEncryptor()){
                    byte[] mensaje=aes.IV.Concat(cifrar.TransformFinalBlock(datos,0,datos.Length)).ToArray();
                    return Convert.ToBase64String(mensaje.Concat(h.ComputeHash(mensaje)).ToArray());
                }
            }
        }
        internal static byte[] Abrir(byte[] k,bool autor,string texto){
            if(texto==null||texto.Length>4000)return null;
            try{
                byte[] b=Convert.FromBase64String(texto),clave=Derivar(k,autor?"autor":"visita");
                int largo=b.Length-32;if(largo<32||largo%16!=0)return null;
                using(var h=new HMACSHA256(Derivar(clave,"mac"))){
                    var m=h.ComputeHash(b,0,largo);int dif=0;
                    for(int i=0;i<32;i++)dif|=m[i]^b[largo+i];
                    if(dif!=0)return null;
                }
                using(var aes=Aes.Create()){
                    aes.Key=Derivar(clave,"aes");aes.IV=b.Take(16).ToArray();
                    using(var leer=aes.CreateDecryptor())return leer.TransformFinalBlock(b,16,largo-16);
                }
            }catch(FormatException){return null;}catch(CryptographicException){return null;}
        }
    }

    internal sealed class Buzon {
        readonly Uri baseUri;
        static readonly HttpClient publicar=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(14)};
        static readonly HttpClient escuchar=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(20)};
        internal Buzon(string raiz="https://ntfy.sh/"){
            baseUri=new Uri(raiz);
            if(baseUri.Scheme!="https"&&!baseUri.IsLoopback)throw new ArgumentException();
            var servicio=ServicePointManager.FindServicePoint(baseUri);
            servicio.ConnectionLimit=Math.Max(6,servicio.ConnectionLimit);
        }
        static void Validar(HttpResponseMessage r){
            if((int)r.StatusCode==429)throw new InvalidOperationException("Límite temporal del servicio");
            if(!r.IsSuccessStatusCode)throw new IOException();
        }
        internal async Task Enviar(string tema,string contenido,CancellationToken ct){
            using(var req=new HttpRequestMessage(HttpMethod.Post,new Uri(baseUri,tema))){
                req.Headers.TryAddWithoutValidation("X-Firebase","no");
                req.Content=new StringContent(contenido,Encoding.UTF8,"text/plain");
                using(var r=await publicar.SendAsync(req,ct).ConfigureAwait(false))Validar(r);
            }
        }
        // Una conexión de lectura. La caché recupera el último estado, nunca
        // el historial entero. El token corta la lectura incluso si está ociosa.
        internal async Task Escuchar(string tema,Action listo,Action<string> recibir,CancellationToken ct){
            using(var r=await escuchar.GetAsync(new Uri(baseUri,tema+"/json?since=latest"),HttpCompletionOption.ResponseHeadersRead,ct)){
                Validar(r);
                using(ct.Register(()=>r.Dispose()))
                using(var stream=await r.Content.ReadAsStreamAsync())
                using(var lector=new StreamReader(stream,Encoding.UTF8)){
                    var json=new JavaScriptSerializer{MaxJsonLength=8192,RecursionLimit=6};
                    bool abierto=false;
                    while(!ct.IsCancellationRequested){
                        var leer=lector.ReadLineAsync();
                        if(await Task.WhenAny(leer,Task.Delay(95000,ct))!=leer)throw new IOException();
                        var linea=await leer;
                        if(linea==null)throw new EndOfStreamException();
                        if(ct.IsCancellationRequested)return;
                        if(linea.Length>8192)continue;
                        Aviso aviso;
                        try{aviso=json.Deserialize<Aviso>(linea);}catch{continue;}
                        if(aviso==null)continue;
                        if(aviso.@event=="open"&&!abierto){abierto=true;listo();}
                        else if(aviso.@event=="message"&&aviso.message!=null)recibir(aviso.message);
                    }
                }
            }
        }
        sealed class Aviso {public string @event {get;set;}public string message {get;set;}}
    }
}
