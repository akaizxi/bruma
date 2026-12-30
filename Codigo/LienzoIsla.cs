// Bruma 2.2 · Adaptación WPF de los diseños y medidas de Bloom 3.11.0.
// Fuentes de little-systems/bloom: src/App.tsx, App.css y CompactMediaPlayer.tsx.
// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Media;
using System.Globalization;
using System.Linq;

namespace Bruma
{
    internal sealed class DatosIsla {
        internal Perfil Config;
        internal int Modo,Mes,Volumen=-1,Brillo=-1;
        internal bool Demo,Silencio,Abierta,Estado,Compacto,VerVolumen,EnRed;
        internal string Energia="Corriente",Aviso;
        internal DateTime Ahora=DateTime.Now;
        internal Cuenta Foco;
        internal Conexion Red=new Conexion{Nombre="Consultando…"};
        internal Pista Pista,Previa;
        internal Tiempo Tiempo;
        internal double Segundos,ProgresoDemo=.36,Giro=1;
        internal double[] Niveles=new double[5];
        internal int Sobre;
        internal string Reloj {get{return Ahora.ToString("HH:mm");}}
        internal DateTime? Pausa;
        internal bool Actividad{get{return Pista!=null && (Pista.Suena || !Pausa.HasValue || (DateTime.UtcNow-Pausa.Value).TotalSeconds<5);}}
        internal bool Burbuja{get{return !Abierta && Foco.Lista && Actividad;}}
        internal bool Musica{get{return !Abierta && !Foco.Lista && (Actividad || Estado && Pista!=null);}}
        internal DateTime MesActual{get{return new DateTime(Ahora.Year,Ahora.Month,1).AddMonths(Mes);}}
        internal int Semanas{get{return (((int)MesActual.DayOfWeek+6)%7+DateTime.DaysInMonth(MesActual.Year,MesActual.Month)+6)/7;}}
        internal bool Adjuntos{get{return Config.Hay(2)&&((!Abierta&&Estado)||(Abierta&&Modo==2));}}
        internal double Ancho{get{
            if(!Abierta&&Adjuntos)return 364;
            if(!Abierta)return Estado && !Musica?364:Musica && !Actividad?(Config.Reaccion?200:170):Musica?(Config.Reaccion && Pista.Suena?184:154):124;
            return Modo==3?480:Modo==1?375:Modo==2?360:Compacto?300:340;
        }}
        internal double Alto{get{
            if(!Abierta)return Adjuntos?77:36;
            if(Modo==3)return 112+Semanas*30;
            if(Modo==1)return EnRed?300:230;
            if(Modo==2)return Adjuntos?202:161;
            if(!Compacto)return 120;
            return (Pista!=null && Pista.Duracion>0?132:116)+(VerVolumen?36:0);
        }}
        internal DatosIsla(Perfil p,bool demo){
            Config=p;Modo=p.ModoIsla;Demo=demo;Foco=new Cuenta(p.SegundosFoco);
            if(demo){
                Pista=new Pista("Dusk","Bruma",Escena.Disco){Suena=true,Anterior=true,Siguiente=true,Buscar=true,Reproducir=true,Duracion=212};
                Niveles=new[]{.24,.69,.93,.41,.68};Volumen=62;Energia="86 %";Red=new Conexion{Wifi=true,Conectado=true,Nombre="Casa 5G",Barras=4,Internet=true};Brillo=74;
                Tiempo=Bruma.Tiempo.Simular("sol");Ahora=new DateTime(2026,12,22,17,38,0);
            }
        }
    }

    internal sealed class LienzoIsla
    {
        static readonly CultureInfo Es=CultureInfo.GetCultureInfo("es-AR");
        static readonly Typeface Normal=new Typeface("Segoe UI");
        static readonly Typeface Fuerte=new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal);
        static readonly Typeface Simbolo=new Typeface("Segoe Fluent Icons, Segoe MDL2 Assets");
        readonly DatosIsla a;
        readonly DrawingContext d;
        readonly Brush texto,sec,placa,acento,inverso;
        readonly Perfil p;
        static bool Claro(Color c){return c.R*.299+c.G*.587+c.B*.114>160;}
        internal LienzoIsla(DrawingContext dc,DatosIsla datos){
            a=datos;p=a.Config;d=dc;
            bool claro=Claro(D.C(p.FondoIsla)) && p.OpacidadIsla>=46;
            texto=D.B(claro?"101722":"F4F7FC");sec=D.B(claro?"38485D":"AFBDCF");
            placa=D.B(claro?"18000000":"1BFFFFFF");
            acento=D.B(p.Acento);inverso=D.B(Claro(D.C(p.Acento))?"091623":"FFFFFF");
        }
        void Caja(double x,double y,double w,double h,double r,Brush b){
            d.DrawRoundedRectangle(b,null,new Rect(x,y,w,h),r,r);
        }
        void T(string s,double x,double y,double size,Brush b,bool fuerte=false,double max=0,bool centro=false,bool icono=false){
            if(string.IsNullOrEmpty(s))return;
            var t=new FormattedText(s,Es,FlowDirection.LeftToRight,icono?Simbolo:fuerte?Fuerte:Normal,size,b,1.5);
            if(max>0){t.MaxTextWidth=max;t.MaxLineCount=1;t.Trimming=TextTrimming.CharacterEllipsis;}
            d.DrawText(t,new Point(x-(centro?t.Width*.5:0),y-t.Height*.5));
        }
        void I(string s,double x,double y,double tam,Brush b){T(s,x,y,tam,b,false,0,true,true);}
        void Icono(int id,string s,double x,double y,double tam,bool marcado=false,bool activo=true){
            if(marcado || a.Sobre==id && activo)Caja(x-16,y-13,32,26,13,marcado?acento:placa);
            d.PushOpacity(activo?1:.35);I(s,x,y,tam,marcado?inverso:texto);d.Pop();
        }
        void Caratula(double x,double y,double lado,double radio){
            var rect=new Rect(x,y,lado,lado);
            d.PushClip(new RectangleGeometry(rect,radio,radio));
            var foto=a.Giro<.5?a.Previa:a.Pista;
            if(foto!=null && foto.Portada!=null){
                double k=Math.Abs(Math.Cos(a.Giro*Math.PI));d.PushOpacity(k);
                d.DrawImage(foto.Portada,new Rect(x+lado*(1-k)/2,y,lado*k,lado));d.Pop();
            }
            else{d.DrawRectangle(placa,null,rect);I("\uE8D6",x+lado/2,y+lado/2,lado*.46,acento);}
            d.Pop();
        }
        void Onda(double x,double y){
            if(!p.Reaccion || a.Pista==null || !a.Pista.Suena){
                I(a.Pista!=null && !a.Pista.Suena?"\uE769":"\uE8D6",x,y,14,acento);return;
            }
            for(int i=0;i<5;i++){
                double h=3+15*a.Niveles[i];Caja(x-10+4.5*i,y-h/2,2.6,h,1.3,acento);
            }
        }
        internal static string Minutos(double s){
            var t=TimeSpan.FromSeconds(Math.Max(0,s));
            return (t.TotalHours>=1?(int)t.TotalHours+":"+t.Minutes.ToString("00"):t.Minutes.ToString("0"))+":"+t.Seconds.ToString("00");
        }

        void Progreso(double x,double y,double w,double k,bool punto=false){
            k=Math.Min(1,Math.Max(0,k));Caja(x,y-2,w,4,2,placa);
            if(k>0)Caja(x,y-2,w*k,4,2,acento);
            if(punto)d.DrawEllipse(acento,null,new Point(x+w*k,y),4.5,4.5);
        }
        void Cabecera(double ancho){
            double c=ancho/2;
            bool timer=a.Foco.Lista && a.Modo!=3 || a.Foco.Lista && !a.Abierta;
            string reloj=timer?(a.Foco.Terminada?"00:00":Cuenta.Formato(a.Foco.Restante)):a.Reloj;
            T(reloj,c,18,13,a.Foco.Terminada?D.B("FFBC70"):texto,true,0,true);
            if(a.Abierta){
                Icono(10,"\uE76B",c-52,18,11);Icono(11,"\uE76C",c+52,18,11);
            }
            if(a.Musica){
                if(p.Reaccion && a.Pista.Suena)Onda(25,18);
                Caratula(ancho-36,6,24,6);
            }else if(a.Abierta || a.Estado){
                if(p.ClimaIsla && a.Tiempo!=null && a.Tiempo.Tipo!=Cielo.Espera){
                    Clima.Icono(d,a.Tiempo,23,18,.71,a.Segundos);
                    T(a.Tiempo.Grados+"°",40,18,12,texto,true);
                }else{
                    I("\uE787",22,18,13,sec);T(a.Ahora.ToString("dd MMM",Es),35,18,12,texto,true);
                }
                if(a.Pista!=null && a.Abierta)Caratula(85,7,22,6);
                I(a.Red.Conectado?"\uE701":"\uE774",ancho-95,18,14,texto);
                I(a.Energia.EndsWith("%")?"\uE83F":"\uE7F8",ancho-68,18,14,sec);
                T(a.Energia=="Corriente"?"CA":a.Energia,ancho-34,18,11,texto,true,53,true);
            }
        }
        void Reproductor(){
            var s=a.Pista;
            bool comp=a.Compacto;
            bool con=s!=null && s.Duracion>0;
            double xx=comp?62:130;
            if(comp)Caratula(14,11,38,8);else Caratula(12,12,96,12);
            T(s==null?"Sin reproducción":s.Titulo,xx,comp?20:25,14.5,texto,true,comp?185:158);
            T(s==null?"Iniciá música o un video":string.IsNullOrEmpty(s.Artista)?"Sesión multimedia":s.Artista,xx,comp?38:43,12,sec,false,comp?204:190);
            if(p.Reaccion)Onda(comp?272:310,comp?30:30);
            double y=comp?(con?99:82):68;
            double cx=comp?150:228;
            Icono(1,"\uE892",cx-50,y,17,false,s!=null && s.Anterior);
            Icono(2,s!=null && s.Suena?"\uE769":"\uE768",cx,y,22,false,s!=null && s.Reproducir);
            Icono(3,"\uE893",cx+50,y,17,false,s!=null && s.Siguiente);
            if(comp){Icono(7,"\uE767",268,y,15,a.VerVolumen);Icono(8,"\uE73F",31,y,15);}
            double k=con?(a.Demo?a.ProgresoDemo:s.Progreso):0;
            if(con){
                if(comp){
                    Progreso(52,63,195,k,s.Buscar && a.Sobre==4);
                    T(Minutos(k*s.Duracion),14,63,10,sec);T("−"+Minutos((1-k)*s.Duracion),254,63,10,sec);
                }else{
                    Progreso(130,92,196,k,s.Buscar && a.Sobre==4);
                    T(Minutos(k*s.Duracion),130,104,10,sec);T("−"+Minutos((1-k)*s.Duracion),306,104,10,sec,false,0,true);
                }
            }
            if(comp && a.VerVolumen){
                Icono(20,a.Silencio?"\uE74F":"\uE767",26,a.Alto-24,15);
                Progreso(50,a.Alto-24,190,a.Volumen/100.0,true);
                T(a.Volumen<0?"—":a.Volumen+" %",265,a.Alto-24,12,texto,false,0,true);
            }
        }
        void Control(int id,double x,double y,string icono,string nombre,string estado,bool activo){
            Caja(x,y,163,34,17,a.Sobre==id?D.B("406E9ABF"):placa);
            d.DrawEllipse(activo?acento:placa,null,new Point(x+20,y+17),12,12);
            I(icono,x+20,y+17,13,activo?inverso:texto);
            T(nombre,x+40,y+10.4,11.7,texto,true,108);T(estado,x+40,y+23.5,10.6,sec,false,102);
            I("\uE76C",x+149,y+17,10,sec);
        }
        void Controles(){
            Control(21,19,41,"\uE701","Red",a.Red.Nombre,a.Red.Conectado);
            Control(22,192,41,"\uE7F4","Barra de inicio",p.Barra?(p.Opciones.Ocultar?"Automática":"Fija"):"Windows",p.Barra);
            Control(23,19,85,"\uE702","Bluetooth","Dispositivos",false);
            Control(24,192,85,"\uE91B","Isla dinámica",p.FueraDeJuegos?"Inteligente":"Fija",true);
            var iconos=new[]{"\uE708","\uEBA4","\uE971","\uEA8F","\uE713","\uE72C"};
            for(int i=0;i<6;i++){
                double x=43+58*i;
                d.DrawEllipse(a.Sobre==40+i?acento:placa,null,new Point(x,144),16,16);
                I(iconos[i],x,144,15,a.Sobre==40+i?inverso:texto);
            }
            for(int i=0;i<2;i++){
                double y=179+28*i;
                int v=i==0?a.Volumen:a.Brillo;
                Icono(i==0?20:28,i==0?(a.Silencio?"\uE74F":"\uE767"):"\uE706",30,y,15);
                Progreso(53,y,255,v<0||i==0&&a.Silencio?0:v/100.0,true);
                T(v<0?(i==0?"Abrir":"…"):v+" %",337,y,11,texto,true,0,true);
            }
        }
        void PanelWifi(){
            Icono(47,"\uE72B",28,26,15);
            T("Red",55,26,15,texto,true);Icono(45,"\uE72C",343,26,14);
            var r=a.Red;
            Caja(17,56,341,59,17,placa);
            I(r.Conectado?"\uE701":"\uE774",44,85,21,acento);
            T(r.Nombre,70,76,14,texto,true,273);
            T(r.Wifi?"Wi-Fi conectado":r.Conectado?"Conectado por cable o adaptador":"Estado de la conexión",70,95,12,sec,false,267);
            T("Acceso a Internet",26,146,13,sec);
            T(r.Internet?"Conectado":r.Conectado?"Limitado":"Sin conexión",205,146,13,texto,true);
            T("Señal Wi-Fi",26,186,13,sec);
            if(r.Barras>=0){
                for(int u=0;u<5;u++)Caja(205+u*7,190-u*3,4,4+u*3,2,r.Barras>u?acento:placa);
                T(r.Barras+" de 5",254,186,12,texto);
            }else T(r.Conectado&&!r.Wifi?"Por cable":"No disponible",205,186,13,sec);
            Caja(17,238,341,44,16,a.Sobre==48?D.B("446E9ABF"):placa);
            I("\uE713",39,260,16,texto);T("Configuración de red de Windows",59,260,13,texto,true);
            I("\uE8A7",333,260,14,sec);
        }
        void Estado(){
            T(a.Reloj,22,69,28,texto,true);
            T(a.Ahora.ToString("dddd d MMM",Es),23,96,12.5,sec,false,145);
            if(a.Tiempo!=null && p.ClimaIsla && a.Tiempo.Tipo!=Cielo.Espera){
                Clima.Icono(d,a.Tiempo,206,67,1.25,a.Segundos);
                T(a.Tiempo.Grados+" °C",235,67,21,texto,true);
                T(a.Tiempo.Respaldo?Meteo.Ciudad:a.Tiempo.Estado,188,96,12,sec,false,146);
            }else{
                I("\uE823",202,70,19,acento);T(a.Ahora.ToString("yyyy"),222,70,16,texto,true);
                T(a.Ahora.ToString("MMMM",Es),202,96,12,sec);
            }
            Caja(18,114,324,31,12,placa);I(a.Red.Conectado?"\uE701":"\uE774",36,130,14,acento);
            T(a.Red.Nombre,52,129,12.3,texto,true,275);
        }
        void Agenda(){
            var primero=a.MesActual;
            T(Es.TextInfo.ToTitleCase(primero.ToString("MMMM yyyy",Es)),28,61,14,texto,true);
            Icono(31,"\uE76B",193,61,11);Icono(35,"\uE787",220,61,12);Icono(32,"\uE76C",247,61,11);
            for(int i=0;i<7;i++)T("LMXJVSD".Substring(i,1),43+33*i,88,10.8,sec,true,0,true);
            int salto=((int)primero.DayOfWeek+6)%7;
            for(int i=0;i<DateTime.DaysInMonth(primero.Year,primero.Month);i++){
                int n=i+salto;double x=43+(n%7)*33,y=112+(n/7)*30;
                bool hoy=primero.AddDays(i)==a.Ahora.Date;
                if(hoy)Caja(x-14,y-13,28,26,9,acento);
                T((i+1).ToString(),x,y,12,hoy?inverso:texto,hoy,0,true);
            }
            Caja(271,51,1,a.Alto-68,.5,placa);
            var f=a.Foco;double cy=a.Alto/2+18;
            bool editar=f.Entrada!=null;
            T(editar?"Minutos y segundos":f.Terminada?"Tiempo cumplido":f.EnMarcha?"En curso":f.Lista?"En pausa":"Temporizador",370,cy-70,11,sec,true,0,true);
            T(editar?(f.Entrada==""?"00:00":f.Entrada):Cuenta.Formato(f.Restante),370,cy-37,36,
                editar && Cuenta.Leer(f.Entrada)==0?D.B("FFA28A"):texto,true,0,true);
            if(editar || a.Sobre==30)Caja(303,cy-13,134,1,1,acento);
            Caja(298,cy,110,42,21,acento);
            I(editar?"\uE73E":f.EnMarcha?"\uE769":"\uE768",319,cy+21,15,inverso);
            T(editar?"Aceptar":f.EnMarcha?"Pausar":f.Restante==f.Total||f.Terminada?"Iniciar":"Seguir",364,cy+20,12,inverso,true,0,true);
            Icono(34,"\uE72C",432,cy+21,16);
            Caja(290,cy+53,163,28,14,placa);
            for(int i=0;i<4;i++){
                double x=311+i*40;
                if(Cuenta.Preset[i]*60==f.Total || a.Sobre==36+i)Caja(x-19,cy+55,38,24,12,placa);
                T(Cuenta.Preset[i]+"m",x,cy+67,11,texto,true,0,true);
            }
        }
        internal void Dibujar(double ancho,double alto,double radio,double op,double y){
            double x=-ancho/2;var r=new Rect(x,y,ancho,alto);
            var fondo=D.C(p.FondoIsla);fondo.A=(byte)Math.Max(1,Math.Round(p.OpacidadIsla*2.55));
            var bg=new SolidColorBrush(fondo);
            d.DrawRoundedRectangle(bg,new Pen(D.B("27DCEDFF"),.85),r,radio,radio);
            d.PushClip(new RectangleGeometry(r,radio,radio));
            d.PushTransform(new TranslateTransform(-a.Ancho/2,y));
            if(!a.Abierta || a.Modo!=0 && !a.EnRed)Cabecera(a.Ancho);
            if(a.Abierta){
                d.PushOpacity(op);d.PushTransform(new TranslateTransform(0,6*(1-op)));
                if(a.Modo==0)Reproductor();else if(a.EnRed)PanelWifi();else if(a.Modo==1)Controles();else if(a.Modo==2)Estado();else Agenda();
                d.Pop();d.Pop();
            }
            if(a.Adjuntos){
                var lista=p.Anclados(2);
                double anchoFicha=(a.Ancho-30)/lista.Length;
                for(int i=0;i<lista.Length;i++){
                    int w=lista[i];double izq=15+i*anchoFicha;
                    double arriba=a.Abierta?155:37;
                    Caja(izq+2,arriba,anchoFicha-4,31,12,a.Sobre==70+w?D.B("46BADAFD"):placa);
                    string lectura=a.Demo?new[]{"CPU 26 %","BT 12 %","↓ 7,8 MB/s"}[w]:Widgets.Texto(w);
                    T(lectura,izq+anchoFicha/2,arriba+15.5,11.6,Claro(D.C(p.FondoIsla))?texto:a.Demo&&w==1?D.B("FF6473"):Widgets.Tinta(w),true,anchoFicha-9,true);
                }
            }
            if(!string.IsNullOrEmpty(a.Aviso)){
                double m=a.Ancho/2;Caja(m-60,4,120,28,14,D.B("252D3A"));T(a.Aviso,m,18,11,Brushes.White,true,0,true);
            }
            d.Pop();d.Pop();
            if(a.Burbuja){
                Caja(ancho/2+8,y+3,30,30,10,bg);
                Caratula(ancho/2+11,y+6,24,7);
            }
        }
    }
}
