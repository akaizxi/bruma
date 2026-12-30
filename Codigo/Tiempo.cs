using System;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Windows.Foundation;
using Windows.Devices.Geolocation;

namespace Bruma
{
    internal enum Cielo { Espera, Sol, Parcial, Nubes, Lluvia, Tormenta, Nieve, Niebla }
    internal sealed class Tiempo
    {
        internal Cielo Tipo;
        internal bool Noche;
        internal string Grados, Estado;
        internal bool Respaldo;
        internal Pronostico Prevision;
        internal DateTime Actualizado;
        internal static Tiempo Vacio()
        {
            return new Tiempo { Tipo=Cielo.Espera, Estado="Consultando el clima", Grados="–" };
        }
        internal static Tiempo Crear(int codigo, int dia, double temp)
        {
            if ((dia!=0 && dia!=1) || double.IsNaN(temp) || temp < -110 || temp > 80 || codigo<0 || codigo>99)
                throw new InvalidDataException();
            Cielo tipo=Cielo.Nubes;
            string nombre="Nublado";
            if (codigo==0 || codigo==1) { tipo=Cielo.Sol; nombre=codigo==0?"Despejado":"Mayormente despejado"; }
            else if (codigo==2) { tipo=Cielo.Parcial; nombre="Parcialmente nublado"; }
            else if (codigo==45 || codigo==48) { tipo=Cielo.Niebla; nombre="Niebla"; }
            else if ((codigo>=51 && codigo<=67)||(codigo>=80 && codigo<=82))
            { tipo=Cielo.Lluvia; nombre=codigo<61?"Llovizna":codigo>=80?"Chaparrones":"Lluvia"; }
            else if (codigo>=95) { tipo=Cielo.Tormenta; nombre=(codigo==96 || codigo==99)?"Tormenta con granizo":"Tormenta eléctrica"; }
            else if ((codigo>=71 && codigo<=77)||codigo==85||codigo==86) { tipo=Cielo.Nieve; nombre="Nieve"; }
            else if (codigo!=3) nombre="Estado sin identificar";
            return new Tiempo { Tipo=tipo, Estado=nombre, Noche=dia==0, Actualizado=DateTime.Now,
                Grados=Math.Round(temp,MidpointRounding.AwayFromZero).ToString("0",CultureInfo.InvariantCulture) };
        }
        internal static Tiempo Simular(string modo)
        {
            switch(modo) {
                case "sol": return Crear(0,1,26);
                case "nublado": return Crear(3,1,20);
                case "lluvia": return Crear(63,1,14);
                case "tormenta": return Crear(95,1,12);
                case "noche": return Crear(0,0,17);
                case "lluvia nocturna": return Crear(61,0,9);
                case "nieve": return Crear(73,1,-3);
                case "niebla": return Crear(45,1,8);
                default: throw new ArgumentException("Estado desconocido");
            }
        }
    }

    internal static class Meteo
    {
        internal const string Ciudad="London";
        internal const double Latitud=51.51, Longitud=-0.13;
        internal const int Minutos=20;
        internal static TimeSpan Espera(int errores)
        {
            if(errores<=0)return TimeSpan.FromMinutes(Minutos);
            if(errores==1)return TimeSpan.FromSeconds(40);
            return TimeSpan.FromMinutes(errores==2?2:5);
        }
        internal static string Motivo(Exception error)
        {
            for(var causa=error;causa!=null;causa=causa.InnerException){
                if(causa is OperationCanceledException || causa is TimeoutException)
                    return "La consulta tardó demasiado";
                if(causa is InvalidDataException || causa is ArgumentException || causa is FormatException)
                    return "Respuesta de clima incompleta";
                var web=causa as WebException;
                if(web!=null){
                    if(web.Status==WebExceptionStatus.SecureChannelFailure || web.Status==WebExceptionStatus.TrustFailure)
                        return "Falló la conexión segura";
                    if(web.Status==WebExceptionStatus.Timeout)return "La consulta tardó demasiado";
                }
                if(causa is System.Security.Authentication.AuthenticationException)return "Falló la conexión segura";
            }
            return "Sin conexión con Open-Meteo";
        }
        static readonly HttpClient cliente = new HttpClient { Timeout=TimeSpan.FromSeconds(12), MaxResponseContentBufferSize=65536 };
        static GeolocationAccessStatus? acceso;
        static async Task<T> Esperar<T>(IAsyncOperation<T> operacion, int segundos, CancellationToken token)
        {
            var fin=new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            operacion.Completed=(op,s)=>{
                try { fin.TrySetResult(op.GetResults()); } catch(Exception ex){fin.TrySetException(ex);}
            };
            if(await Task.WhenAny(fin.Task,Task.Delay(segundos*1000,token))!=fin.Task)
            {
                fin.TrySetCanceled();
                try { operacion.Cancel(); } catch(Exception) {}
                token.ThrowIfCancellationRequested();
                throw new TimeoutException();
            }
            return await fin.Task;
        }
        static async Task<BasicGeoposition> Localizar(CancellationToken token)
        {
            if(!acceso.HasValue || acceso.Value==GeolocationAccessStatus.Unspecified)
                acceso=await Esperar(Geolocator.RequestAccessAsync(),15,token);
            if(acceso.Value!=GeolocationAccessStatus.Allowed) throw new UnauthorizedAccessException();
            var geo=new Geolocator { DesiredAccuracy=PositionAccuracy.Default };
            var p=await Esperar(geo.GetGeopositionAsync(TimeSpan.FromMinutes(15), TimeSpan.FromSeconds(7)),8,token);
            return p.Coordinate.Point.Position;
        }
        internal static string Direccion(double lat,double lon)
        {
            if(!(Math.Abs(lat)<=90 && Math.Abs(lon)<=180)) throw new ArgumentOutOfRangeException();
            return string.Format(CultureInfo.InvariantCulture,
              "https://api.open-meteo.com/v1/forecast?latitude={0:0.00}&longitude={1:0.00}&current=weather_code,is_day,temperature_2m"+
              "&hourly=temperature_2m,weather_code,is_day,precipitation_probability&timezone=auto&forecast_days=2",lat,lon);
        }
        static double Numero(Dictionary<string,object> datos,string key)
        {
            object v;
            if (!datos.TryGetValue(key,out v) || !(v is int || v is long || v is decimal || v is double))
                throw new InvalidDataException();
            return Convert.ToDouble(v,CultureInfo.InvariantCulture);
        }
        internal static Tiempo Leer(string json)
        {
            var raiz=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
            object obj;
            if(raiz==null || !raiz.TryGetValue("current",out obj)) throw new InvalidDataException();
            var act=obj as Dictionary<string,object>;
            if(act==null) throw new InvalidDataException();
            double codigo=Numero(act,"weather_code"), dia=Numero(act,"is_day");
            if(codigo!=(int)codigo || dia!=(int)dia) throw new InvalidDataException();
            var t=Tiempo.Crear((int)codigo,(int)dia,Numero(act,"temperature_2m"));
            t.Prevision=Pronostico.Leer(raiz,act);
            return t;
        }
        internal static async Task<Tiempo> Consultar(CancellationToken token,bool pedir)
        {
            if(pedir) acceso=null;
            string url;
            bool fijo=false;
            try {
                var pos=await Localizar(token);
                url=Direccion(pos.Latitude,pos.Longitude);
            } catch(Exception) {
                token.ThrowIfCancellationRequested();
                fijo=true;
                url=Direccion(Latitud,Longitud);
            }
            token.ThrowIfCancellationRequested();
            return await Descargar(cliente,url,fijo,token);
        }
        internal static async Task<Tiempo> Descargar(HttpClient canal,string url,bool fijo,CancellationToken token)
        {
            using(var res=await canal.GetAsync(url,token)) {
                res.EnsureSuccessStatusCode();
                Tiempo t=Leer(await res.Content.ReadAsStringAsync());
                t.Respaldo=fijo;
                return t;
            }
        }
    }
}
