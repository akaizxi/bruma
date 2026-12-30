// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Bruma {
 internal sealed class PriorityControls {
    readonly List<VentanaJuego> reduced=new List<VentanaJuego>();
    internal bool Reduced(VentanaJuego app){
        return reduced.Any(x=>Limpieza.SameInstance(x,app));
    }
    internal bool Change(VentanaJuego target){
        if(!target.CanManage)return false;
        try{
            using(var current=Process.GetCurrentProcess())
            using(var p=Process.GetProcessById(target.Pid)){
                if(!Limpieza.SameInstance(target,Limpieza.Leer(p,current.SessionId)))return false;
                bool undo=Reduced(target);
                if(undo){
                    if(p.PriorityClass==ProcessPriorityClass.BelowNormal)p.PriorityClass=ProcessPriorityClass.Normal;
                    reduced.RemoveAll(x=>Limpieza.SameInstance(x,target));
                }else{
                    if(p.PriorityClass!=ProcessPriorityClass.Normal)return false;
                    p.PriorityClass=ProcessPriorityClass.BelowNormal;
                    reduced.Add(target);
                }
                return true;
            }
        }catch{return false;}
    }
    internal void Restore(){
        foreach(var target in reduced.ToArray())Change(target);
    }
 }
 internal sealed partial class Estudio {
    internal static void MergeSnapshot(List<VentanaJuego> previous,List<VentanaJuego> current){
        var selected=previous.Where(x=>x.Elegida&&x.CanManage).ToArray();
        foreach(var item in current)item.Elegida=selected.Any(x=>Limpieza.Misma(x,item));
        previous.Clear();previous.AddRange(current);
    }
    void ProcessPanel(StackPanel body,List<VentanaJuego> apps,TextBlock ram,TextBlock selection,Action count){
        var find=new TextBox{MaxLength=64};
        var top=new DockPanel{Margin=new Thickness(0,0,0,5)};
        bool onlyApps=false;
        var filter=new ContentControl{Width=135,Margin=new Thickness(8,0,0,0)};
        D.Add(top,filter,Dock.Right);top.Children.Add(D.CampoTexto(find,"Buscar proceso o PID"));body.Children.Add(top);
        var rows=new StackPanel();
        var pager=new DockPanel{Height=29};
        var position=D.Texto("",12,D.Sec);var note=D.Texto("",12,D.Sec);
        note.TextWrapping=TextWrapping.Wrap;note.Margin=new Thickness(0,3,0,3);
        int start=0;const int size=5;
        bool reading=false,busy=false;
        Action show=null;
        Func<bool> enabled=()=>!motor.Prueba&&!motor.EnVista&&!limpiando&&!busy;
        show=delegate{
            string q=find.Text.Trim();
            var visible=apps.Where(x=>(!onlyApps||x.CanManage)&&(x.Nombre.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0||x.Pid.ToString().Contains(q))).ToList();
            start=Math.Min(start,Math.Max(0,(visible.Count-1)/size)*size);
            position.Text=visible.Count==0?"0":(start+1)+"–"+Math.Min(start+size,visible.Count)+" / "+visible.Count;
            rows.Children.Clear();
            foreach(var data in visible.Skip(start).Take(size)){
                var item=data;
                var row=new DockPanel{Height=34};
                var title=D.Texto(item.Nombre,13,D.Blanco,true);
                title.TextTrimming=TextTrimming.CharacterEllipsis;
                title.ToolTip=item.Nombre+"  ·  PID "+item.Pid;
                var id=D.Texto(item.Pid.ToString(),12,D.Sec);id.Width=58;
                var usage=D.Texto(Limpieza.Tam(item.Ram),12,D.Azul,true);usage.Width=88;
                var actions=D.Fila();actions.Width=235;
                if(item.CanManage){
                    bool reduced=motor.Priorities.Reduced(item);
                    var priority=D.Boton(reduced?"Restaurar":"Bajar prioridad",delegate{
                        if(!enabled())return;
                        note.Text=Idioma.T(motor.Priorities.Change(item)?"Prioridad actualizada":"No se pudo cambiar la prioridad.");
                        show();
                    },"",0,95,26);
                    priority.ToolTip=Idioma.T("Cambiar prioridad de CPU");
                    actions.Children.Add(priority);
                    var close=D.Boton("Cerrar",async delegate{
                        if(!enabled())return;
                        busy=true;
                        try{
                            if(MessageBox.Show(this,Idioma.F("¿Pedir a {0} que se cierre?",item.Nombre+" · "+item.Pid),"Bruma",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                            bool selected=item.Elegida;item.Elegida=true;rows.IsEnabled=false;
                            int closed=await Task.Run(()=>Limpieza.Cerrar(new List<VentanaJuego>{item}));
                            item.Elegida=selected;
                            if(closed>0)apps.Remove(item);
                            note.Text=Idioma.T(closed>0?"Ventana cerrada":"La aplicación sigue abierta.");
                            show();
                        }finally{busy=false;rows.IsEnabled=true;show();}
                    },"",3,81,25);
                    actions.Children.Add(close);
                    if(!motor.Gaming){
                        var toggle=D.Switch(item.Elegida,v=>{if(!limpiando&&!motor.Gaming){item.Elegida=v;count();}},"Cerrar al activar");
                        toggle.ToolTip=Idioma.T("Cerrar al activar");actions.Children.Add(toggle);
                    }
                    actions.IsEnabled=enabled();
                }else actions.Children.Add(D.Texto("Solo lectura",12,D.Tenue));
                D.Add(row,actions,Dock.Right);D.Add(row,usage,Dock.Right);D.Add(row,id,Dock.Right);
                row.Children.Add(title);rows.Children.Add(row);
            }
            if(visible.Count==0)rows.Children.Add(D.Texto("Sin resultados",13,D.Sec));
            count();
        };
        Action paintFilter=null;
        paintFilter=delegate{
            filter.Content=D.Boton(onlyApps?"Solo apps":"Todos los procesos",delegate{
                onlyApps=!onlyApps;start=0;paintFilter();show();
            },"",onlyApps?1:0,135,32);
        };
        paintFilter();find.TextChanged+=delegate{start=0;show();};
        D.Add(pager,D.Boton("›",delegate{start+=size;show();},"",3,32,26),Dock.Right);
        D.Add(pager,D.Boton("‹",delegate{start=Math.Max(0,start-size);show();},"",3,32,26),Dock.Right);
        D.Add(pager,position,Dock.Right);pager.Children.Add(selection);
        var labels=new DockPanel{Height=21};
        foreach(var header in new[]{"Acciones","RAM","PID"}){
            var text=D.Texto(header,11,D.Sec,true);
            text.Width=header=="PID"?58:header=="RAM"?88:235;
            D.Add(labels,text,Dock.Right);
        }
        labels.Children.Add(D.Texto("Proceso",11,D.Sec,true));
        body.Children.Add(labels);body.Children.Add(rows);body.Children.Add(pager);
        var buttons=D.Fila();
        foreach(bool pause in new[]{true,false}){
            bool action=pause;
            var b=D.Boton(pause?"Pausar multimedia":"Reanudar multimedia",async delegate{
                if(!enabled())return;
                busy=true;
                try{
                    note.Text=Idioma.T(await motor.Media.Playback(action)?(action?"En pausa":"Reproduciendo"):"Sin reproductor compatible");
                }finally{busy=false;}
            },"",0,169,30);
            b.Margin=new Thickness(0,0,7,0);buttons.Children.Add(b);
        }
        buttons.Children.Add(D.Boton("Monitor de recursos",delegate{
            if(!enabled())return;
            try{Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"resmon.exe")){UseShellExecute=true});}
            catch{note.Text=Idioma.T("No se pudo abrir el monitor.");}
        },"",0,169,30));
        buttons.IsEnabled=!motor.Prueba;body.Children.Add(buttons);
        note.Text=Idioma.T("Para suspender, usá el Monitor de recursos. La RAM puede seguir ocupada.");
        body.Children.Add(note);show();
        if(motor.Prueba)return;
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(4)};
        rows.Loaded+=delegate{timer.Start();};rows.Unloaded+=delegate{timer.Stop();};
        timer.Tick+=async delegate{
            if(reading||!rows.IsVisible||!enabled()||rows.IsKeyboardFocusWithin)return;
            reading=true;
            try{
                var snapshot=await Task.Run(()=>Limpieza.Candidatas());
                if(!rows.IsVisible||!enabled()||rows.IsKeyboardFocusWithin)return;
                ram.Text=Limpieza.Tam(MuestreadorRendimiento.DisponibleAhora());
                if(rows.IsMouseOver||pager.IsMouseOver)return;
                MergeSnapshot(apps,snapshot);show();
            }catch{note.Text=Idioma.T("No se pudo completar la revisión.");}
            finally{reading=false;}
        };
    }
 }
}
