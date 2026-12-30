using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.IO;

namespace Bruma
{
    internal sealed class HoraClima
    {
        internal DateTime Fecha;
        internal Tiempo Estado;
        internal int? Probabilidad;
        internal double Valor;
        internal string TextoLluvia {get{return Probabilidad.HasValue?Probabilidad.Value+"%":"–";}}
    }

    internal sealed class Pronostico
    {
        internal readonly List<HoraClima> Horas=new List<HoraClima>();
        internal DateTime HoraBase;
        internal DateTime Recibido=DateTime.UtcNow;
        internal bool Ejemplo;
        internal DateTime Ahora { get{return Ejemplo?HoraBase:HoraBase+(DateTime.UtcNow-Recibido);} }
        internal List<HoraClima> Dia(DateTime fecha)
        {
            return Horas.Where(h=>h.Fecha.Date==fecha.Date).OrderBy(h=>h.Fecha).ToList();
        }
        internal static int Inicio(List<HoraClima> horas,DateTime fecha,int cantidad)
        {
            int i=horas.FindIndex(h=>h.Fecha.Date==fecha.Date && h.Fecha.Hour>=fecha.Hour);
            return Math.Max(0,Math.Min(i,horas.Count-cantidad));
        }
        static IList Lista(Dictionary<string,object> datos,string campo)
        {
            object obj;return datos.TryGetValue(campo,out obj)?obj as IList:null;
        }
        static double? Valor(IList lista,int i)
        {
            if(lista==null || i>=lista.Count)return null;
            object v=lista[i];
            if(!(v is double||v is decimal||v is int||v is long))return null;
            return Convert.ToDouble(v,CultureInfo.InvariantCulture);
        }
        static bool Fecha(string s,out DateTime n)
        {
            return DateTime.TryParseExact(s,new[]{"yyyy-MM-dd'T'HH:mm","yyyy-MM-dd'T'HH:mm:ss"},
                CultureInfo.InvariantCulture,DateTimeStyles.None,out n);
        }
        internal static Pronostico Leer(Dictionary<string,object> raiz, Dictionary<string,object> actual)
        {
            object v;
            if(!raiz.TryGetValue("hourly",out v))return null;
            var datos=v as Dictionary<string,object>;
            if(datos==null)return null;
            var fechas=Lista(datos,"time");if(fechas==null)return null;
            var temps=Lista(datos,"temperature_2m");var cielos=Lista(datos,"weather_code");
            var luz=Lista(datos,"is_day");var lluvia=Lista(datos,"precipitation_probability");
            var resultado=new Pronostico();
            if(!actual.TryGetValue("time",out v) || !Fecha(v as string,out resultado.HoraBase))return null;
            // La hora de referencia pertenece a las coordenadas consultadas.
            // Evitar desplazar el marcador al minuto del último parte meteorológico.
            if(raiz.TryGetValue("utc_offset_seconds",out v) && v is int && Math.Abs((double)(int)v)<=14*3600) {
                var local=DateTime.UtcNow.AddSeconds((int)v);
                if(Math.Abs((local-resultado.HoraBase).TotalMinutes)<40)resultado.HoraBase=DateTime.SpecifyKind(local,DateTimeKind.Unspecified);
            }
            for(int i=0;i<Math.Min(fechas.Count,72);i++){
                DateTime fecha;
                if(!Fecha(fechas[i] as string,out fecha))continue;
                var t=Valor(temps,i);var c=Valor(cielos,i);var dia=Valor(luz,i);var p=Valor(lluvia,i);
                if(!t.HasValue||!c.HasValue||!dia.HasValue||c.Value!=Math.Truncate(c.Value)||(dia!=0 && dia!=1))continue;
                try{
                    var tiempo=Tiempo.Crear((int)c.Value,(int)dia.Value,t.Value);
                    resultado.Horas.Add(new HoraClima{Fecha=fecha,Valor=t.Value,Estado=tiempo,
                        Probabilidad=p.HasValue && p>=0 && p<=100?(int?)Math.Round(p.Value):null});
                }catch(InvalidDataException){}
            }
            return resultado.Horas.Count==0?null:resultado;
        }
        internal static Pronostico Muestra(Tiempo actual,DateTime ahora)
        {
            var r=new Pronostico{HoraBase=ahora,Ejemplo=true};
            int baseTemp=int.Parse(actual.Grados,CultureInfo.InvariantCulture);
            for(int i=0;i<48;i++){
                int h=i%24;
                bool dia=h>=6 && h<21;
                int dif=(i-ahora.Hour+24)%24;
                int p=new[]{5,8,15,28,46,72,64,38,21,12,6,5}[dif%12];
                int codigo=p>=60?61:p>=40?80:p>=24?3:p>=10?2:0;
                double t=baseTemp+4.5*(Math.Sin((h-9)*Math.PI/12)-Math.Sin((ahora.Hour-9)*Math.PI/12));
                Tiempo estado=Tiempo.Crear(codigo,dia?1:0,t);
                if(i==ahora.Hour){
                    estado=actual;
                    if(actual.Tipo==Cielo.Lluvia || actual.Tipo==Cielo.Tormenta || actual.Tipo==Cielo.Nieve)p=90;
                }
                r.Horas.Add(new HoraClima{Fecha=ahora.Date.AddHours(i),Estado=estado,Valor=t,Probabilidad=p});
            }
            return r;
        }
    }
}
