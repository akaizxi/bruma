// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Input;
namespace Bruma{
    internal sealed class Malla:Grid{
        protected override void OnRender(DrawingContext dc){
            double w=ActualWidth,h=ActualHeight;
            var fondo=new LinearGradientBrush(D.C("1B364D"),D.C("302B4B"),24);
            fondo.GradientStops.Add(new GradientStop(D.C("253B53"),.48));
            dc.DrawRoundedRectangle(fondo,new Pen(D.B("33465A"),1),new Rect(RenderSize),17,17);
            var tono=D.B("24A7C3E8");
            for(double x=13;x<w-10;x+=19)for(double y=13;y<h-10;y+=19)dc.DrawEllipse(tono,null,new Point(x,y),.85,.85);
        }
    }
    internal sealed partial class Estudio{
        void ConfigurarTarjeta(StackPanel cuerpo,int indice){
            var m=actual.Modulos[indice];
            var t=new Tarjeta(indice,true);
            t.Fondo(m.Opacidad);
            var campo=new Malla{MinHeight=262,Margin=new Thickness(0,0,0,18)};
            var muestraNueva=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,15,0,15)};
            if(m.Sitio==2){
                var min=D.Fila();min.Children.Add(D.Texto("10:24",12,D.Blanco,true));
                var signo=D.Icono(Tarjeta.Signos[indice],16,D.B(Tarjeta.Acentos[indice]));signo.Margin=new Thickness(24,0,6,0);min.Children.Add(signo);
                min.Children.Add(D.Texto(new[]{"CPU 26 %","BT 12 %","7,8 MB/s"}[indice],12,D.Blanco,true));
                muestraNueva.Children.Add(new Border{Background=D.B("080B10"),CornerRadius=new CornerRadius(20),HorizontalAlignment=HorizontalAlignment.Center,Padding=new Thickness(18,8,18,8),Child=min,Margin=new Thickness(0,0,0,8)});
            }
            muestraNueva.Children.Add(t);
            if(m.Sitio==1){
                var barra=D.Fila();barra.Children.Add(D.Icono(Tarjeta.Signos[indice],17,D.B(Tarjeta.Acentos[indice])));
                barra.Children.Add(D.Texto(new[]{"  CPU 26 %","  BT 12 %","  7,8 MB/s"}[indice],12,D.Blanco,true));
                barra.Children.Add(new Border{Background=D.Linea,Width=1,Height=17,Margin=new Thickness(14,0,14,0)});
                barra.Children.Add(D.Texto("10:24",12,D.Sec));
                muestraNueva.Children.Add(new Border{Child=barra,Background=D.Base,CornerRadius=new CornerRadius(9),Padding=new Thickness(15,8,15,8),HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,8,0,0)});
            }
            campo.Children.Add(muestraNueva);cuerpo.Children.Add(campo);
            var leyenda=new DockPanel{Margin=new Thickness(0,0,0,9)};
            D.Add(leyenda,D.Texto("Mostrar en",15,D.Blanco,true),Dock.Left);
            var nota=D.Texto(m.Sitio==0?"Arrastrá el título en la vista previa":m.Sitio==1?"Clic en el indicador de la barra":"Pasá el mouse por la isla y hacé clic",12,D.Sec);
            nota.TextAlignment=TextAlignment.Right;leyenda.Children.Add(nota);cuerpo.Children.Add(leyenda);
            var fila=new UniformGrid{Columns=3};
            for(int i=0;i<3;i++){
                int lugar=i;bool marcado=i==m.Sitio;
                var contenido=D.Fila();contenido.HorizontalAlignment=HorizontalAlignment.Center;
                var icono=D.Icono(new[]{"pantalla","barra","isla"}[i],17,marcado?D.Azul:D.Sec);icono.Margin=new Thickness(0,0,7,0);
                contenido.Children.Add(icono);contenido.Children.Add(D.Texto(Widgets.Sitios[i],13,marcado?D.Azul:D.Sec,true));
                var boton=new Border{Height=37,CornerRadius=new CornerRadius(9),Child=contenido,BorderBrush=marcado?D.B("45678C"):Brushes.Transparent,BorderThickness=new Thickness(1)};
                if((i==1&&!actual.Barra)||(i==2&&!actual.Isla))boton.ToolTip="También activa "+Widgets.Sitios[i]+" al mostrar el widget";
                D.Pulsable(boton,Widgets.Sitios[i],delegate{actual.Anclar(indice,lugar);pendiente=true;Refrescar();},marcado?D.B("233D57"):Brushes.Transparent,D.Suave);
                fila.Children.Add(boton);
            }
            cuerpo.Children.Add(new Border{Child=fila,Background=D.B("101721"),Padding=new Thickness(4),CornerRadius=new CornerRadius(12),Margin=new Thickness(0,0,0,11)});
            cuerpo.Children.Add(Rango("Opacidad",m.Opacidad,15,100,1,v=>{m.Opacidad=v;t.Fondo(v);pendiente=true;}));
            if(m.Sitio==0){
                var opciones=new UniformGrid{Columns=2,Margin=new Thickness(0,0,0,4)};
                var encima=Opcion("Siempre encima",m.Encima,v=>{m.Encima=v;pendiente=true;});encima.Margin=new Thickness(0,0,18,0);
                opciones.Children.Add(encima);
                var fijo=Opcion("Bloquear posición",m.Fijo,v=>{m.Fijo=v;pendiente=true;});fijo.Margin=new Thickness(18,0,0,0);opciones.Children.Add(fijo);
                cuerpo.Children.Add(opciones);
                if(m.Movido)cuerpo.Children.Add(D.Boton("Restablecer posición",delegate{m.Movido=false;Cambiar(true);},"reiniciar",3));
            }
            if(indice==0)cuerpo.Children.Add(Opcion("Sensores adicionales de LibreHardwareMonitor",actual.SensoresExtra,v=>{actual.SensoresExtra=v;pendiente=true;}));
            if(indice==1)cuerpo.Children.Add(Opcion("Avisar al 20 % y al 10 % de batería",!actual.SinAvisos,v=>{actual.SinAvisos=!v;pendiente=true;}));
            if(indice==2){
                var pista=D.Texto("Pasá el mouse por «Usado hoy» para ver las categorías. Hacé clic para fijarlas.",12,D.Sec);pista.TextWrapping=TextWrapping.Wrap;pista.Margin=new Thickness(0,4,0,5);cuerpo.Children.Add(pista);
                var enlace=D.Boton("Desglose de Chrome y Edge",AyudaConsumo,"infoBT",3,215,31);enlace.HorizontalAlignment=HorizontalAlignment.Left;cuerpo.Children.Add(enlace);
            }
        }
        void AyudaConsumo(){
            var modal=Modal("Consumo de red",462);
            Explicar(modal,"Bruma usa el total diario de Windows y los contadores del equipo. Si Windows no entrega el historial, suma desde que activás el widget. Lo que no se puede identificar queda sin clasificar.");
            Explicar(modal,"El complemento opcional de Chrome y Edge estima las categorías con el tipo y el tamaño de las respuestas web. Solo comunica cuatro totales y la fecha a Bruma. Requiere permiso para observar solicitudes de los sitios que visites.");
            Explicar(modal,"Para activarlo, leé browser/README.txt y cargá la carpeta browser/extension. Después abrí browser/LinkBrowser.cmd y pegá el ID de la extensión.");
            Accion(modal,"Entendido",CerrarModal);
        }
    }
}
