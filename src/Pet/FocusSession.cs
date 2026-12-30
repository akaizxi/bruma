// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Bruma.Jardin {
 internal sealed class FocusSession {
    readonly Stopwatch clock=new Stopwatch();
    TimeSpan length;
    TimeSpan next;
    bool notified;
    internal bool Active{get{return clock.IsRunning&&clock.Elapsed<length;}}
    internal string Label{get{
        var seconds=(int)Math.Max(0,Math.Ceiling((length-clock.Elapsed).TotalSeconds));
        return (seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
    }}
    internal void Start(int minutes){
        length=TimeSpan.FromMinutes(Math.Max(1,Math.Min(180,minutes)));
        clock.Restart();next=TimeSpan.Zero;notified=false;
    }
    internal void Stop(){clock.Reset();}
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
    // Inspect only the foreground application during a timed session. Discard the title immediately.
    internal string Check(){
        if(!clock.IsRunning)return null;
        if(!Active){Stop();return "¡Sesión completa!";}
        if(clock.Elapsed<next)return null;
        next=clock.Elapsed+TimeSpan.FromSeconds(2);
        try{
            int id;var window=Win.GetForegroundWindow();
            if(window==IntPtr.Zero||Win.GetWindowThreadProcessId(window,out id)==0)return null;
            using(var p=Process.GetProcessById(id)){
                var app=p.ProcessName.ToLowerInvariant();
                bool distracted=Distracted(app,IsBrowser(app)&&p.MainWindowHandle==window?p.MainWindowTitle:"");
                if(!distracted){notified=false;return null;}
                if(notified)return null;
                notified=true;next=clock.Elapsed+TimeSpan.FromSeconds(10);
                return "¡Ey, volvamos a lo nuestro!";
            }
        }catch{return null;}
    }
 }
}

namespace Bruma {
 internal sealed partial class Compania {
    Border bubble;
    double until,nextCheck;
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
        if(t<nextCheck)return;nextCheck=t+.5;
        string message=motor.Focus.Check();
        if(message==null)return;
        if(ficha!=null){ficha.Mostrar(message);return;}
        until=t+4.6;
        if(!IsVisible)Show();
        lifted=true;Topmost=true;
        gatito.RunAt=t;
        var text=Jardin.U.Texto(message,12,Jardin.U.Verde,true,true);
        bubble.Child=new Viewbox{Child=text,MaxHeight=18,StretchDirection=StretchDirection.DownOnly};
        bubble.Visibility=Visibility.Visible;
    }
 }
}
