// SPDX-License-Identifier: GPL-3.0-only
using System;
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
        body.Children.Add(Toggle("Bailar al escribir",settings.Teclea,delegate{settings.Teclea=!settings.Teclea;changed();}));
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
        body.Children.Add(U.Caja(U.Texto("El contador solo guarda totales. Se pausa al ocultar la mascota.",12,U.Verde),U.Menta,11,8));
        Sheet(body);
    }
    void UpdateSheet(){
        if(Pet.Tiempo<refresh)return;
        refresh=Pet.Tiempo+.3;
        if(Pagina==9){
            if(started!=focus.Active){Cuerpo();return;}
            if(started)countdown.Text=focus.Label;
        }
        if(Pagina!=8||pair==null||pair.Dos==null)return;
        var d=pair.Dos;
        if(lastVersion!=d.Version){Cuerpo();return;}
        if(connection!=null)connection.Text=Status(d);
    }
    void FocusPage(){
        started=focus.Active;
        var body=U.Pila(Heading("Concentración"));
        countdown=U.Texto(started?focus.Label:settings.PetMinutes+" min",25,U.Verde,true,true);
        body.Children.Add(U.Margen(U.Caja(countdown,U.Menta,16,8),0,2,0,8));
        if(!started){
            var durations=new FrameworkElement[4];int n=0;
            foreach(int minutes in new[]{15,25,45,60}){
                int value=minutes;
                durations[n++]=U.Boton(minutes+" min",delegate{settings.PetMinutes=value;save();Cuerpo();},settings.PetMinutes==minutes,30,13);
            }
            body.Children.Add(U.Repartir(4,durations));
        }
        body.Children.Add(U.Margen(U.Texto("Te aviso si abrís juegos, redes o YouTube. Solo reviso la ventana activa durante la sesión.",13,U.Sec),2,1,2,9));
        body.Children.Add(U.Boton(started?"Terminar sesión":"Empezar",delegate{
            if(started)focus.Stop();else focus.Start(settings.PetMinutes);
            Pet.Tocar();Cuerpo();
        },true,38));
        Sheet(body);
    }
 }
}
