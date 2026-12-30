// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
namespace Bruma{
    // Prueba manual y acotada. Las solicitudes HTTPS solo contienen bytes sintéticos.
    internal sealed class PruebaRed:IDisposable{
        internal double? Bajada,Subida,Ping;
        internal string Paso="",Ultima="";
        internal Action Cambio;
        internal Action<long> Contar;
        internal bool Activa{get{return cancelar!=null;}}
        internal long Datos;
        CancellationTokenSource cancelar;
        bool fin;
        readonly HttpClient cliente;
        internal PruebaRed(HttpMessageHandler handler=null){
            cliente=new HttpClient(handler??new HttpClientHandler{UseCookies=false,AllowAutoRedirect=false}){
                BaseAddress=new Uri("https://speed.cloudflare.com/"),Timeout=TimeSpan.FromSeconds(16)};
            cliente.DefaultRequestHeaders.ExpectContinue=false;
            cliente.DefaultRequestHeaders.CacheControl=new System.Net.Http.Headers.CacheControlHeaderValue{NoCache=true};
        }
        void Mostrar(string texto){Paso=texto;if(!fin&&Cambio!=null)Cambio();}
        internal static double Mbps(long n,double segundos){return 8.0*n/1000000/Math.Max(.001,segundos);}
        async Task<double> Descargar(int n,CancellationToken ct){
            var reloj=Stopwatch.StartNew();long recibidos=0;
            using(var r=await cliente.GetAsync("__down?bytes="+n+"&t="+Guid.NewGuid().ToString("N"),HttpCompletionOption.ResponseHeadersRead,ct)){
                r.EnsureSuccessStatusCode();
                if(n==0)return reloj.Elapsed.TotalMilliseconds;
                using(var s=await r.Content.ReadAsStreamAsync())
                using(ct.Register(s.Dispose)){
                    byte[] b=new byte[65536];
                    while(recibidos<n){
                        int leidos=await s.ReadAsync(b,0,(int)Math.Min(b.Length,n-recibidos),ct).ConfigureAwait(false);
                        if(leidos==0)break;
                        recibidos+=leidos;Datos+=leidos;
                    }
                }
            }
            if(recibidos!=n)throw new IOException("Transferencia incompleta");
            return Mbps(recibidos,reloj.Elapsed.TotalSeconds);
        }
        async Task<double> Subir(int n,CancellationToken ct){
            using(var contenido=new ByteArrayContent(new byte[n])){
                contenido.Headers.ContentType=new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
                var reloj=Stopwatch.StartNew();
                using(var r=await cliente.PostAsync("__up",contenido,ct)){r.EnsureSuccessStatusCode();Datos+=n;}
                return Mbps(n,reloj.Elapsed.TotalSeconds);
            }
        }
        internal async Task Ejecutar(){
            if(Activa){Cancelar();return;}if(fin)return;
            cancelar=new CancellationTokenSource(TimeSpan.FromSeconds(50));var ct=cancelar.Token;
            Datos=0;Bajada=Subida=Ping=null;Ultima="";
            try{
                Mostrar("Midiendo ping…");
                await Descargar(0,ct);var ms=new List<double>();
                for(int i=0;i<5;i++)ms.Add(await Descargar(0,ct));
                ms.Sort();Ping=ms[2];Mostrar("Midiendo descarga…");
                double d=await Descargar(1000000,ct);
                Bajada=d>5?await Descargar(10000000,ct):d;
                Mostrar("Midiendo subida…");
                double u=await Subir(500000,ct);
                Subida=u>3?await Subir(4000000,ct):u;
                Ultima="Prueba de las "+DateTime.Now.ToString("HH:mm");
            }catch(Exception){
                Ultima=manual?"Prueba cancelada":ct.IsCancellationRequested?"Tiempo agotado":"No se pudo completar";
            }finally{
                if(Datos>0&&!fin&&Contar!=null)Contar(Datos);
                cancelar.Dispose();cancelar=null;manual=false;Mostrar("");
            }
        }
        bool manual;
        internal void Cancelar(){if(cancelar!=null){manual=true;cancelar.Cancel();}}
        public void Dispose(){fin=true;Cancelar();cliente.Dispose();}
    }
}
