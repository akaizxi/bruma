using System;
using System.Globalization;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;
using System.Windows.Threading;

namespace Bruma
{
    // Componente autónomo. Todas las medidas son unidades lógicas de WPF.
    public sealed class Clima : FrameworkElement
    {
        Tiempo actual=Tiempo.Vacio(), anterior;
        readonly Stopwatch reloj=Stopwatch.StartNew();
        double inicio=-2;
        string modo;
        Tiempo ultimo;
        CancellationTokenSource solicitud;
        DateTime siguiente=DateTime.MinValue;
        int fallos;
        readonly DispatcherTimer pulso=new DispatcherTimer();
        readonly DispatcherTimer revision=new DispatcherTimer();
        internal bool Animar=true;
        bool habilitado=true;
        internal void Habilitar(bool valor){
            habilitado=valor;Visibility=valor?Visibility.Visible:Visibility.Collapsed;
            if(!valor){revision.Stop();pulso.Stop();Cancelar();}
            else if(IsLoaded){revision.Start();ActualizarAnimacion();if(DateTime.UtcNow>=siguiente)Consultar(false);}
        }
        public Clima()
        {
            Width=92; Height=34;
            VerticalAlignment=VerticalAlignment.Center;
            pulso.Interval=TimeSpan.FromMilliseconds(40);
            pulso.Tick+=delegate { InvalidateVisual(); };
            revision.Interval=TimeSpan.FromSeconds(20);
            revision.Tick+=delegate{ if(DateTime.UtcNow>=siguiente) Consultar(false); };
            Loaded+=delegate { if(!habilitado)return;revision.Start(); ActualizarAnimacion(); if(DateTime.UtcNow>=siguiente) Consultar(false); };
            Unloaded+=delegate { revision.Stop(); pulso.Stop(); Cancelar(); };
            IsVisibleChanged+=delegate{ActualizarAnimacion();};
            ToolTipService.SetInitialShowDelay(this,320);
            ToolTipService.SetShowDuration(this,15000);
            Describir(null);
        }
        internal void ActualizarAnimacion()
        {
            pulso.IsEnabled=Animar && IsLoaded && IsVisible;
            if (pulso.IsEnabled) InvalidateVisual();
        }
        internal string Modo {get{return modo;}}
        internal Tiempo Lectura {get{return actual;}}
        internal string Error {get;private set;}
        internal event Action Actualizado;
        internal bool Consultando {get{return solicitud!=null;}}
        internal void Refrescar(){if(modo==null && !Consultando)Consultar(true);}
        public void Simular(string estado)
        {
            if (string.IsNullOrWhiteSpace(estado) || estado=="real") {
                Cancelar(); modo=null;
                Cambiar(ultimo??Tiempo.Vacio()); siguiente=DateTime.MinValue;
                if(IsLoaded) Consultar(true);
                return;
            }
            var t=Tiempo.Simular(estado);
            t.Prevision=Pronostico.Muestra(t,DateTime.Now);
            Cancelar(); modo=estado; Cambiar(t);
        }
        void Cancelar()
        {
            var tarea=solicitud; solicitud=null;
            if(tarea!=null) tarea.Cancel();
        }
        async void Consultar(bool pedir)
        {
            if (!habilitado || modo!=null || solicitud!=null) return;
            var ctrl=solicitud=new CancellationTokenSource();
            if(Actualizado!=null)Actualizado();
            try {
                var lectura=await Meteo.Consultar(ctrl.Token,pedir);
                if (ctrl!=solicitud) return;
                fallos=0;
                ultimo=lectura;
                Cambiar(lectura);
            }
            catch (Exception ex) {
                if (ctrl==solicitud) {
                    fallos=Math.Min(3,fallos+1);
                    Describir(Meteo.Motivo(ex)+(ultimo==null?"":" · Última lectura disponible"));
                }
            }
            finally {
                if (ctrl==solicitud) {
                    solicitud=null;
                    siguiente=DateTime.UtcNow+Meteo.Espera(fallos);
                    if(Actualizado!=null)Actualizado();
                }
                ctrl.Dispose();
            }
        }
        void Describir(string error)
        {
            Error=error;
            string linea=actual.Tipo==Cielo.Espera?(error??actual.Estado):
                actual.Estado+(actual.Noche?" de noche":"")+" · "+actual.Grados+" °C";
            if (modo!=null) linea="Simulación · "+linea;
            else if(actual.Tipo!=Cielo.Espera) {
                linea+="\n"+(actual.Respaldo?Meteo.Ciudad+" (respaldo)":"Ubicación de Windows")+" · "+actual.Actualizado.ToString("HH:mm");
                if(error!=null) linea+="\n"+error;
            }
            AutomationProperties.SetName(this,linea);
            ToolTip=linea+"\nClic para ver el pronóstico por hora\nOpen-Meteo.com · CC BY 4.0";
            if(Actualizado!=null)Actualizado();
        }
        void Cambiar(Tiempo t)
        {
            bool distinto=actual.Tipo!=t.Tipo || actual.Noche!=t.Noche || actual.Grados!=t.Grados;
            if (distinto) {
                anterior=actual;
                inicio=reloj.Elapsed.TotalSeconds;
            }
            actual=t;
            Describir(null);
            InvalidateVisual();
        }
        protected override void OnRender(DrawingContext dc)
        {
            double t=reloj.Elapsed.TotalSeconds;
            Pintar(dc,anterior,actual,t-inicio,t,VisualTreeHelper.GetDpi(this).PixelsPerDip);
            if(t-inicio>=1) anterior=null;
        }

        static Brush Solido(string color)
        {
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+color)); b.Freeze(); return b;
        }
        static LinearGradientBrush Degrade(string a,string b,double angulo)
        {
            var grad=new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#"+a),
                (Color)ColorConverter.ConvertFromString("#"+b),angulo);
            grad.Freeze(); return grad;
        }
        static readonly Brush[] fondos={
            Degrade("343C46","282F39",20),Degrade("664522","342E27",20),Degrade("435265","2B333C",20),
            Degrade("435064","2B333D",20),Degrade("245278","203447",20),Degrade("494573","292D4A",20),
            Degrade("476980","2D4359",20),Degrade("495664","333C45",20)};
        static readonly Brush noite=Degrade("26375E","1D233C",16), sol=Degrade("FFFFB6","FF981D",75),
          luna=Degrade("FFFCDE","BEDFFF",64), nube=Degrade("FCFFFF","A8C5E4",90),
          nubeB=Degrade("C4D5EE","6888AF",90), brillo=Solido("FFF4BC"), blanco=Solido("FAFCFF"),
          hielo=Solido("BAF1FF"), amarillo=Solido("FFE487"), azul=Solido("77C9FF");
        static readonly Pen borde=new Pen(Solido("18FFFFFF"),0.8);
        static readonly Geometry capa=new RectangleGeometry(new Rect(.5,.5,91,33),9,9);
        static readonly Geometry nubecita=Geometry.Parse("M -7.3,6 C -14,6 -14, -3 -7.7,-3.4 C -6.2,-11 4.4,-11 5.9,-4.5 C 13.8,-5.4 14,6 7.4,6 Z");
        static readonly Geometry creciente=Geometry.Parse("M 2,-10.5 C -11,-11.7 -15,5.5 -3.8,10 C 2,12 8.7,9.5 10.7,3.5 C 0.5,6.5 -4,-3.8 2,-10.5 Z");
        static readonly Geometry rayo=Geometry.Parse("M 0,-1 L 4,-1 L 1,3 L 4,3 L -3,11 L -1,5 L -4,5 Z");
        static readonly Geometry estrella=Geometry.Parse("M 0,-2.8 L .7,-.7 L 2.3,0 L .7,.7 L 0,2.8 L -.7,.7 L -2.3,0 L -.7,-.7 Z");
        static Brush Halo(byte r,byte g,byte b)
        {
            var h=new RadialGradientBrush(Color.FromArgb(155,r,g,b),Color.FromArgb(0,r,g,b)); h.Freeze(); return h;
        }
        static readonly Brush calido=Halo(255,169,26),frio=Halo(115,190,255),electrico=Halo(177,148,255);
        static readonly Pen rayos=Trazo(brillo,1.5),gota=Trazo(azul,1.5),agua=Trazo(hielo,1.15),fino=Trazo(hielo,.8);
        static Pen Trazo(Brush b,double w)
        {
            var p=new Pen(b,w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};p.Freeze();return p;
        }
        static void Forma(DrawingContext d,Geometry g,Brush b,double x,double y,double k)
        {
            d.PushTransform(new MatrixTransform(k,0,0,k,x,y));
            d.DrawGeometry(b,null,g);
            d.Pop();
        }
        static void Solar(DrawingContext d,double x,double y,double s,double t)
        {
            d.PushTransform(new MatrixTransform(s,0,0,s,x,y));
            d.DrawEllipse(calido,null,new Point(),20,20);
            double k=6.45+.20*Math.Sin(2*t);
            d.DrawEllipse(sol,null,new Point(),k,k);
            d.PushTransform(new RotateTransform((t*8)%360));
            for(int i=0;i<10;i++) {
                double a=Math.PI*i/5,x1=Math.Cos(a),y1=Math.Sin(a);
                double l=11.6+.52*Math.Sin(2*t+i*1.26);
                d.DrawLine(rayos,new Point(x1*9,y1*9),new Point(x1*l,y1*l));
            }
            d.Pop(); d.Pop();
        }
        static void Campo(DrawingContext d,Tiempo e,double t,bool soloIcono=false)
        {
            if(e.Tipo==Cielo.Espera && soloIcono)return;
            bool lluvia=e.Tipo==Cielo.Lluvia || e.Tipo==Cielo.Tormenta;
            bool tormenta=e.Tipo==Cielo.Tormenta, nieve=e.Tipo==Cielo.Nieve;
            double destello=tormenta?Math.Pow(Math.Max(0,Math.Cos(t*1.98)),22):0;
            if(!soloIcono)d.DrawGeometry(e.Noche?noite:fondos[(int)e.Tipo],null,capa);
            if(!soloIcono && (lluvia || nieve)) {
                if(tormenta) {d.PushOpacity(destello*.34); d.DrawGeometry(electrico,null,capa); d.Pop();}
                for(int i=0;i<17;i++) {
                    double y=(i*13.87+t*(nieve?10+i%5:38+i%5*6))%44-5;
                    double x=(i*37.6)%103-(nieve?Math.Sin(t+i)*2:y*.28);
                    d.PushOpacity((x>38?.15:.25)+(i%3)*.045);
                    if(nieve) d.DrawEllipse(blanco,null,new Point(x,y),.9,.9);
                    else d.DrawLine(fino,new Point(x,y),new Point(x-1.3,y+4.3));
                    d.Pop();
                }
            }
            if(e.Noche) {
                if(!soloIcono)for(int i=0;i<8;i++) {
                    d.PushOpacity(.48+.39*Math.Sin(t*2+i*4.8));
                    Forma(d,estrella,hielo,6+i*11,(i%2==0?6:28)+2*Math.Sin(i*8),.32+(i%3)*.15);
                    d.Pop();
                }
                bool libre=e.Tipo==Cielo.Sol;
                double x=libre?19:15,y=libre?17:10;
                d.DrawEllipse(frio,null,new Point(x,y),18,18);
                Forma(d,creciente,luna,x,y+.48*Math.Sin(t*1.8),libre?.95:.70);
                Forma(d,estrella,brillo,x+6,y-6,.83+.18*Math.Cos(t*2));
                Forma(d,estrella,hielo,x+11,y-2,.52);
            }
            if(e.Tipo==Cielo.Sol) { if(!e.Noche) Solar(d,20,17,1,t); return; }
            double u=Math.Sin(t*1.4)*1.35;
            bool baja=lluvia||nieve||e.Tipo==Cielo.Niebla;
            double cy=baja?13:19;
            if(e.Tipo==Cielo.Parcial && !e.Noche) Solar(d,14,12,.68,t);
            if(!e.Noche && e.Tipo!=Cielo.Parcial)
                Forma(d,nubecita,nubeB,17-u,cy-3,.78);
            Forma(d,nubecita,nube,21.4+u,cy+(e.Noche?1.8:0),.96);
            if(lluvia||nieve) for(int i=0;i<4;i++) {
                double fase=(t*(nieve?.68:1.48)+i*.37)%1;
                double x=14+i*5.1-fase*2, y=18.8+fase*7.6;
                if(tormenta && (i==1 || i==2)) continue;
                d.PushOpacity(Math.Sin(fase*Math.PI));
                if(nieve) Forma(d,estrella,blanco,x,y,.6);
                else d.DrawLine(i%2==0?gota:agua,new Point(x,y),new Point(x-1.2,y+3.5));
                d.Pop();
            }
            if(tormenta) {
                d.PushOpacity(.12+destello*.85);
                d.DrawEllipse(calido,null,new Point(20,23),11,11);d.Pop();
                Forma(d,rayo,amarillo,20,18,1+.15*destello);
            }
            if(e.Tipo==Cielo.Niebla) {
                d.DrawLine(agua,new Point(9+u,22),new Point(30+u,22));
                d.DrawLine(agua,new Point(14-u,26),new Point(28-u,26));
            }
        }
        internal static void Icono(DrawingContext d,Tiempo e,double x,double y,double escala,double t)
        {
            d.PushTransform(new MatrixTransform(escala,0,0,escala,x-20*escala,y-17*escala));
            Campo(d,e,t,true);
            d.Pop();
        }
        static readonly Typeface letra=new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal);
        static readonly Typeface unidad=new Typeface("Segoe UI");
        static void Temperatura(DrawingContext d,Tiempo e,double dpi)
        {
            var valor=new FormattedText(e.Grados,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,letra,e.Grados.Length>2?15:17,blanco,dpi);
            var sufijo=new FormattedText("°C",CultureInfo.InvariantCulture,FlowDirection.LeftToRight,unidad,13.5,blanco,dpi);
            double x=62.4-(valor.Width+sufijo.Width+1)/2;
            d.DrawText(valor,new Point(x,17-valor.Height/2-.5));
            d.DrawText(sufijo,new Point(x+valor.Width+1,17-sufijo.Height/2));
        }
        internal static double Progreso(double x)
        {
            x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);
        }
        internal static void Pintar(DrawingContext d,Tiempo previo,Tiempo nuevo,double transcurrido,double t,double dpi=1)
        {
            double f=previo==null?1:Progreso(transcurrido); // Duración exacta de un segundo.
            d.PushClip(capa);
            if(f<1) Campo(d,previo,t);
            if(f>0) { d.PushOpacity(f);Campo(d,nuevo,t);d.Pop(); }
            if(f<1 && previo.Grados!=nuevo.Grados) {
                d.PushOpacity(1-f); d.PushTransform(new TranslateTransform(0,-6*f));
                Temperatura(d,previo,dpi); d.Pop();d.Pop();
                d.PushOpacity(f);d.PushTransform(new TranslateTransform(0,6*(1-f)));
                Temperatura(d,nuevo,dpi); d.Pop();d.Pop();
            } else Temperatura(d,nuevo,dpi);
            d.Pop();
            d.DrawGeometry(null,borde,capa);
        }
    }
}
