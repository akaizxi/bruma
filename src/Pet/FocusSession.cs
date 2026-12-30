// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Bruma.Jardin {
 internal sealed class FocusSession {
    readonly Stopwatch clock=new Stopwatch();
    internal SesionFoco session=new SesionFoco(new OpcionesFoco(),true);
    internal OpcionesFoco Rules{get{return session.Config;}}
    internal bool Active{get{return session.Activa;}}
    internal string Label{get{return session.Reloj(Now);}}
    internal double Now{get{return clock.Elapsed.TotalSeconds;}}
    internal Action Trial;
    internal Action Link;
    internal Func<bool> Free;
    CanalFoco channel;
    bool loaded;
    internal bool Picking;
    double due;
    string last;
    internal void Attach(Perfil profile){
        if(!loaded){
            var rules=OpcionesFoco.Leer();
            if(!System.IO.File.Exists(OpcionesFoco.Ruta))rules.Minutos=profile.PetMinutes;
            session=new SesionFoco(rules,false);loaded=true;
        }
        ResumeChannel();
    }
    void ResumeChannel(){
        if(!Active||session.Prueba||channel!=null||(Rules.Grupos&30)==0)return;
        channel=new CanalFoco(System.Windows.Threading.Dispatcher.CurrentDispatcher,delegate(int group,Action<int> answer){
            if(Free==null||!Free()){answer(0);return;}
            session.Web(group,Objetivo.Ver(Rules),Now,answer);
        });
        channel.Iniciar();
    }
    internal void Detach(){
        Trial=Link=null;Free=null;
        if(channel!=null){channel.Dispose();channel=null;}
        if(session.Activa){double start=session.Inicio;session.Parar();session.Iniciar(start);}
    }
    internal void Start(int minutes){
        if(Active||Rules.Grupos==0)return;
        Rules.Minutos=minutes;clock.Restart();due=0;last=null;
        session.Iniciar(0);
        if(!session.Prueba&&!Rules.Guardar())session.Nota="No se pudo guardar.";
        ResumeChannel();
    }
    internal void Stop(){
        session.Parar();clock.Reset();last=null;
        if(channel!=null){channel.Dispose();channel=null;}
    }
    internal static bool IsBrowser(string app){
        switch(app){
            case "chrome":case "msedge":case "firefox":case "brave":case "opera":case "vivaldi":return true;
            default:return false;
        }
    }
    internal static bool Distracted(string app,string title){
        if(IsBrowser(app)){
            foreach(string site in new[]{"YouTube","Twitch","Instagram","TikTok","Facebook","Reddit"})
                if(title.StartsWith(site+" ",StringComparison.OrdinalIgnoreCase)||
                    title.IndexOf(" - "+site,StringComparison.OrdinalIgnoreCase)>=0||
                    title.IndexOf(" / "+site,StringComparison.OrdinalIgnoreCase)>=0||
                    title.IndexOf(" • "+site,StringComparison.OrdinalIgnoreCase)>=0)return true;
            return false;
        }
        switch(app){
            case "discord":case "discordptb":case "discordcanary":case "telegram":case "whatsapp":
            case "instagram":case "tiktok":case "robloxplayerbeta":case "rocketleague":case "cs2":
            case "valorant-win64-shipping":case "league of legends":case "fortniteclient-win64-shipping":return true;
            default:return false;
        }
    }
    // Browsers without a linked extension receive reminders only.
    string BrowserReminder(){
        try{
            int id;var h=Win.GetForegroundWindow();
            if(h==IntPtr.Zero||Win.GetWindowThreadProcessId(h,out id)==0)return null;
            using(var p=Process.GetProcessById(id)){
                var name=p.ProcessName.ToLowerInvariant();
                if(!IsBrowser(name)||p.MainWindowHandle!=h)return null;
                var title=p.MainWindowTitle;
                if(!Distracted(name,title))return null;
                int group=title.IndexOf("YouTube",StringComparison.OrdinalIgnoreCase)>=0?2:
                    title.IndexOf("Twitch",StringComparison.OrdinalIgnoreCase)>=0?3:1;
                return Rules.Grupo(group)?name+group:null;
            }
        }catch{return null;}
    }
    internal string Check(){
        if(!Active||session.Prueba)return null;
        double now=Now;
        if(session.Actual==null&&now<due)return null;
        bool ready=Free!=null&&Free();
        Objetivo target=null;
        if(session.EnRegreso)target=session.Actual;
        else if(ready){
            if(session.Actual==null||now-session.Desde>=SesionFoco.Contacto)target=Objetivo.Ver(Rules);
            else if(session.Actual.H==Win.GetForegroundWindow())target=session.Actual;
        }
        session.Paso(now,target);
        if(!Active){Stop();return "¡Sesión completa!";}
        if(now<due)return null;
        due=now+.22;
        if(session.Actual!=null||!ready){last=null;return null;}
        string key=BrowserReminder();
        bool notify=key!=null&&key!=last;last=key;
        return notify?"¡Ey, volvamos a lo nuestro!":null;
    }
 }
}

namespace Bruma {
 internal sealed partial class Compania {
    Jardin.AvisoFoco runner;
    bool linking;
    double trialAt=-10;
    internal bool FreeForFocus{get{return !linking&&menu==null&&!IsMouseCaptured&&!motor.EnVista&&!motor.Prueba;}}
    void AttachFocus(){
        motor.Focus.Free=()=>FreeForFocus;
        motor.Focus.Trial=delegate{trialAt=reloj.Elapsed.TotalSeconds;};
        motor.Focus.Link=delegate{
            linking=true;
            try{Puente.Procesar(new[]{"--link-focus"});}
            finally{linking=false;}
        };
        motor.Focus.Attach(perfil);
    }
    void ReturnHome(){
        if(runner==null)return;
        runner.Close();runner=null;
        if(menu==null)gatito.Opacity=perfil.Gato.Opacidad/100.0;
    }
    void RunFocus(double t){
        var session=motor.Focus.session;
        bool demo=t-trialAt<SesionFoco.Final&&menu!=null&&!session.Activa;
        if(!demo&&session.Actual==null){ReturnHome();return;}
        Caja rect;
        if(demo){
            if(!Win.GetWindowRect(new System.Windows.Interop.WindowInteropHelper(menu).Handle,out rect))return;
        }else rect=session.Actual.Pos;
        if(runner==null)runner=new Jardin.AvisoFoco(gatito);
        var source=PresentationSource.FromVisual(this);
        var matrix=source==null||source.CompositionTarget==null?Matrix.Identity:source.CompositionTarget.TransformToDevice;
        var origin=matrix.Transform(new Point(Left+Width*.5,Top+Height*.94));
        gatito.Opacity=0;
        runner.Mover(demo?t-trialAt:motor.Focus.Now-session.Desde,rect,origin,!session.Config.Estricto);
    }
    readonly Jardin.Moments moments=new Jardin.Moments(new Random());
    Border bubble;
    double until;
    bool lifted;
    void BuildReminder(){
        var child=(UIElement)Content;Content=null;
        var layers=new Grid();layers.Children.Add(child);
        bubble=Jardin.U.Caja(null,"FCFFF9E9",13,6,"DAC9AF");
        bubble.HorizontalAlignment=HorizontalAlignment.Center;
        bubble.VerticalAlignment=VerticalAlignment.Top;bubble.Visibility=Visibility.Hidden;
        layers.Children.Add(bubble);Content=layers;
    }
    void FocusTick(double t){
        if(t>=until||menu!=null||!IsVisible){
            bubble.Visibility=Visibility.Hidden;
            if(lifted){Topmost=perfil.Gato.Encima;lifted=false;}
        }

        string message=motor.Focus.Check();
        RunFocus(t);
        if(runner!=null){bubble.Visibility=Visibility.Hidden;return;}
        bool focusMessage=message!=null;
        if(!focusMessage&&menu==null&&!motor.Gaming&&!motor.Focus.Active&&IsVisible&&!IsMouseCaptured&&t>=until)
            message=moments.Check(gatito,perfil.PositiveNotes,perfil.IdleSteps);
        if(message==null)return;
        if(ficha!=null){ficha.Mostrar(message);return;}
        until=t+4.6;
        if(!IsVisible)Show();
        if(focusMessage){lifted=true;Topmost=true;gatito.RunAt=t;}
        var text=Jardin.U.Texto(message,12,Jardin.U.Verde,true,true);
        bubble.Child=new Viewbox{Child=text,MaxHeight=18,StretchDirection=StretchDirection.DownOnly};
        bubble.Visibility=Visibility.Visible;
    }
 }
}
