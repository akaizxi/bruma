// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Automation;

namespace Bruma.Jardin {
 internal sealed partial class Ficha {
    readonly Perfil settings;
    readonly FocusSession focus;
    readonly Action save;
    readonly Bruma.Hogar pair;
    TextBlock countdown,connection;
    double refresh;
    int lastVersion;
    bool started;
    internal void RefreshOptions(){if(Pagina==7)Cuerpo();}
    void HeaderButton(int page,string label,int offset){
        var icon=new Arte(32,32,b=>{
            const string ink="34554E";
            if(page==7){
                for(int i=0;i<8;i++){
                    b.Mover(0,0,1,i*45);b.Caja(-1.5,-10,3,5,1,ink);b.Fin();
                }
                b.E(0,0,6.7,6.7,"FFFDF7",ink,2.4);b.E(0,0,2.8,2.8,ink);
            }else if(page==8){
                b.E(-4,1,5.7,5.7,"F4998C",ink,1.9);b.E(4,-1,5.7,5.7,"FCE6B6",ink,1.9);
                b.E(-5,1,1,1,ink);b.E(5,-1,1,1,ink);
            }else{
                b.E(0,1,8.1,8.1,"FFF9E6",ink,2);
                b.Linea(0,1,0,-4,ink,2);b.Linea(0,1,3,3,ink,2);b.Linea(-2,-10,2,-10,ink,2);
            }
        });
        var button=U.Pulso(icon,label,()=>Ir(Pagina==page?0:page),"FAFFFDF7","FFE5BB",16);
        button.ToolTip=Idioma.T(label);Children.Add(Arriba(button,15,HorizontalAlignment.Right,0,offset));
    }
    static FrameworkElement Toggle(string label,bool on,Action click){
        var track=U.Caja(null,on?U.Verde:"DAD7CD",11);
        track.Width=39;track.Height=22;track.HorizontalAlignment=HorizontalAlignment.Right;
        track.Child=new Border{Width=16,Height=16,Margin=new Thickness(3),CornerRadius=new CornerRadius(8),
            HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left,Background=Brushes.White};
        var title=U.Texto(label,13,U.Tinta,true);title.Margin=new Thickness(0,0,46,0);
        var item=U.Pulso(Linea(title,track),label,click,papel,"F3EDDC",10,4);
        item.MinHeight=33;AutomationProperties.SetItemStatus(item,on?"On":"Off");return item;
    }
    void Sheet(StackPanel body){
        contenido.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
    }
    static TextBlock Heading(string s){return U.Margen(U.Texto(s,18,U.Tinta,true),2,0,0,4);}
    void Options(){
        var body=U.Pila(Linea(Heading("Ajustes de mascota"),U.Boton("  Concentración  ",()=>Ir(9),false,26,12)));
        Action changed=delegate{save();Cuerpo();};
        body.Children.Add(Toggle("Contador de escritorio",settings.DesktopCount,delegate{settings.DesktopCount=!settings.DesktopCount;changed();}));
        body.Children.Add(Toggle("Baile con teclas y clics",settings.Teclea,delegate{
            settings.Teclea=!settings.Teclea;changed();
            if(settings.Teclea&&settings.DesktopCount)Pet.Bailar();
        }));
        body.Children.Add(Toggle("Bailar con música",settings.MusicDance,delegate{
            settings.MusicDance=!settings.MusicDance;Pet.DemoUntil=-1;changed();
        }));
        body.Children.Add(U.Margen(U.Texto("Elegí un baile para probarlo",12,U.Sec),3,4,0,6));
        var choices=new FrameworkElement[3];
        for(int n=0;n<3;n++){
            int i=n;
            choices[n]=U.Boton(new[]{"Balanceo","Saltitos","Maracas"}[i],delegate{
                settings.DanceStyle=Pet.DanceStyle=i;save();Cuerpo();
                if(casa.Dormido)Mostrar("Está durmiendo");else Pet.TryDance();
            },i==settings.DanceStyle,35,13);
        }
        body.Children.Add(U.Repartir(3,choices));
        string hint="El contador solo guarda totales. Se pausa al ocultar la mascota.";
        if(settings.DesktopCount&&!settings.Teclea)hint="El contador está activo. El baile con teclas y clics está apagado.";
        else if(settings.Teclea&&!settings.DesktopCount)hint="Para bailar fuera de Bruma, activá el contador de escritorio.";
        else if(settings.Teclea&&casa.Dormido)hint="Despertalo con café o alarma";
        body.Children.Add(U.Caja(U.Texto(hint,12,U.Verde),U.Menta,11,8));
        body.Children.Add(Toggle("Mensajes de cariño",settings.PositiveNotes,delegate{settings.PositiveNotes=!settings.PositiveNotes;changed();}));
        body.Children.Add(Toggle("Baile ocasional",settings.IdleSteps,delegate{settings.IdleSteps=!settings.IdleSteps;changed();}));
        body.Children.Add(U.Repartir(2,U.Boton("Pedir comida",delegate{
            if(!Pet.Free){Mostrar("Un segundito…");return;}Pet.Preview(3);Mostrar("¿Comemos algo?");
        },false,32,13),U.Boton("Mandar cariño",delegate{
            if(!Pet.Free){Mostrar("Un segundito…");return;}Pet.Greet();Mostrar("Que tengas un lindo día");
        },false,32,13)));
        Sheet(body);
    }
    void UpdateSheet(){
        if(Pet.Tiempo<refresh)return;
        refresh=Pet.Tiempo+.3;
        if(Pagina==7&&durmiendo!=casa.Dormido){Cuerpo();return;}
        if(Pagina==9){
            if(started!=focus.Active){Cuerpo();return;}
            if(started)countdown.Text=focus.Label;
        }
        if(Pagina!=8||pair==null||pair.Dos==null)return;
        var d=pair.Dos;
        if(lastVersion!=d.Version){Cuerpo();return;}
        if(connection!=null)connection.Text=Status(d);
    }
    bool editGames;
    void SaveRules(){
        var panel=contenido.Children.OfType<ScrollViewer>().FirstOrDefault();
        double y=panel==null?0:panel.VerticalOffset;
        if(!focus.session.Prueba&&!focus.Rules.Guardar())Mostrar("No se pudo guardar.");
        Cuerpo();
        panel=contenido.Children.OfType<ScrollViewer>().FirstOrDefault();
        if(panel!=null&&y>0)panel.ScrollToVerticalOffset(y);
    }
    void FocusPage(){
        started=focus.Active;
        var config=focus.Rules;
        var body=U.Pila(Heading("Concentración"));
        if(!started&&editGames){
            body.Children.Add(U.Repartir(2,U.Boton("Volver",delegate{editGames=false;Cuerpo();},false,32),
                U.Boton("Agregar juego",delegate{
                    var picker=new Microsoft.Win32.OpenFileDialog{Filter="Windows (*.exe)|*.exe",CheckFileExists=true};
                    focus.Picking=true;
                    try{
                        if(picker.ShowDialog()!=true)return;
                        if(!OpcionesFoco.Seguro(picker.FileName)||config.Juegos.Count>=80){Mostrar("No disponible");return;}
                        if(!config.Juegos.Contains(picker.FileName,StringComparer.OrdinalIgnoreCase))config.Juegos.Add(picker.FileName);
                        config.Omitir.RemoveAll(n=>string.Equals(n,System.IO.Path.GetFileNameWithoutExtension(picker.FileName),StringComparison.OrdinalIgnoreCase));
                        config.Grupos|=1;SaveRules();
                    }finally{focus.Picking=false;}
                },true,32)));
            foreach(var entry in config.Juegos.ToArray()){
                string file=entry;
                var remove=U.Boton(System.IO.Path.GetFileNameWithoutExtension(file)+"   ×",delegate{config.Juegos.Remove(file);SaveRules();},false,30);
                remove.ToolTip=file;body.Children.Add(remove);
            }
            foreach(string game in OpcionesFoco.Lista[0]){
                string item=game;
                bool on=!config.Omitir.Contains(item,StringComparer.OrdinalIgnoreCase);
                body.Children.Add(Toggle(item,on,delegate{
                    if(on)config.Omitir.Add(item);else config.Omitir.RemoveAll(n=>string.Equals(n,item,StringComparison.OrdinalIgnoreCase));
                    SaveRules();
                }));
            }
            Sheet(body);return;
        }
        int minutes=config.Minutos;
        countdown=U.Texto(started?focus.Label:minutes==0?Idioma.T("Manual"):minutes+" min",21,U.Verde,true,true);
        if(started){
            body.Children.Add(U.Margen(U.Caja(countdown,U.Menta,16,9),0,4,0,10));
            body.Children.Add(U.Texto(config.Estricto?"Avisar y cerrar":"Solo avisar",15,U.Verde,true));
            body.Children.Add(U.Margen(U.Texto(string.Join(" · ",Enumerable.Range(0,5).Where(config.Grupo).Select(i=>Idioma.T(OpcionesFoco.GruposWeb[i]))),13,U.Sec),0,4,0,9));
            body.Children.Add(U.Boton("Terminar sesión",delegate{focus.Stop();Cuerpo();}));
            if(!string.IsNullOrEmpty(focus.session.Nota))body.Children.Add(U.Texto(focus.session.Nota,12,U.Sec));
        }else{
            body.Children.Add(U.Repartir(4,new[]{15,25,45,50,60,90,0}.Select(n=>(FrameworkElement)U.Boton(n==0?"Manual":n+" min",delegate{
                config.Minutos=settings.PetMinutes=n;save();SaveRules();
            },minutes==n,27,12)).Concat(new FrameworkElement[]{U.Boton("Ver regaño",delegate{if(focus.Trial!=null)focus.Trial();},false,27,11)}).ToArray()));
            body.Children.Add(U.Repartir(2,U.Boton("Solo avisar",delegate{config.Estricto=false;SaveRules();},!config.Estricto,29,12),
                U.Boton("Avisar y cerrar",delegate{config.Estricto=true;SaveRules();},config.Estricto,29,12)));
            body.Children.Add(U.Margen(U.Texto(config.Estricto?"Guardá tu progreso. Se pedirá cerrar la ventana o pestaña activa elegida.":"Te aviso si abrís juegos, redes o YouTube. Solo reviso la ventana activa durante la sesión.",12,U.Sec),1,0,0,6));
            body.Children.Add(U.Boton("Empezar",delegate{
                if(config.Grupos==0){Mostrar("Elegí una categoría");return;}
                settings.PetMinutes=config.Minutos;save();focus.Start(config.Minutos);Pet.Tocar();Cuerpo();
            },true,33));
            var fields=Enumerable.Range(0,5).Select(i=>(FrameworkElement)Toggle(OpcionesFoco.GruposWeb[i],config.Grupo(i),delegate{config.Grupos^=1<<i;SaveRules();})).ToList();
            fields.Add(U.Boton("Elegir juegos",delegate{editGames=true;Cuerpo();},false,30,12));
            body.Children.Add(U.Repartir(2,fields.ToArray()));
            body.Children.Add(U.Boton("Vincular Bruma Focus",delegate{if(focus.Link!=null)focus.Link();},false,32,13));
            body.Children.Add(U.Margen(U.Texto("Chrome y Edge requieren la extensión para cerrar pestañas.",12,U.Sec),0,5));
        }
        Sheet(body);
    }
 }
}
