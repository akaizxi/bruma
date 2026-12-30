// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Bruma
{
    // Una sola operación por dispositivo. Los movimientos que llegan mientras
    // responde el hardware se acumulan sin bloquear la barra ni perder el último.
    internal sealed class AjusteBarra
    {
        readonly Func<int,bool,int,Lectura> ejecutar;
        readonly int paso,espera;
        int pasos,destino=-1;
        bool alternar,pendiente,cerrado;
        internal sealed class Lectura { internal int Valor; internal bool Silencio; }
        internal bool Ocupado {get;private set;}
        internal bool Consultado {get;private set;}
        internal Lectura Actual {get;private set;}
        internal event Action<bool> Resultado;
        internal AjusteBarra(int salto,int esperaMs,Func<int,bool,int,Lectura> aplicar)
        {
            paso=salto;espera=esperaMs;ejecutar=aplicar;
        }
        internal void Leer(){if(!Ocupado&&!cerrado)Procesar();}
        internal void Girar(int n)
        {
            if(n==0||cerrado)return;
            if(destino>=0){Fijar(destino+paso*n);return;}
            pasos=Perfil.Limite(pasos+n,-100,100);
            if(n>0)alternar=false;
            Programar();
        }
        internal void Fijar(int n)
        {
            if(cerrado)return;
            destino=Perfil.Limite(n,0,100);
            pasos=0;
            if(destino>0)alternar=false;
            Programar();
        }
        internal void Silenciar(){if(!cerrado){alternar=!alternar;Programar();}}
        internal void Cerrar(){cerrado=true;Resultado=null;}
        void Programar(){pendiente=true;if(!Ocupado)Procesar();}
        async void Procesar()
        {
            Ocupado=true;
            try{
                do {
                    if(pendiente)await Task.Delay(espera);
                    if(cerrado)return;
                    int delta=pasos,n=destino;
                    bool invertir=alternar;
                    pasos=0;destino=-1;alternar=pendiente=false;
                    Lectura dato=null;
                    try{dato=await Task.Run(()=>ejecutar(delta,invertir,n));}
                    catch(Exception){dato=null;}
                    if(cerrado)return;
                    if(pendiente)continue;
                    Consultado=true;
                    Actual=dato!=null&&dato.Valor>=0&&dato.Valor<=100?dato:null;
                    var aviso=Resultado;
                    if(aviso!=null)aviso(delta!=0||invertir||n>=0);
                }while(pendiente);
            }finally{Ocupado=false;}
        }
    }

    internal sealed partial class Barra
    {
        readonly AjusteBarra volumenBarra=new AjusteBarra(2,16,(delta,invertir,n)=>{
            var dato=Mezclador.Consultar(delta,invertir,n,true);
            return dato==null?null:new AjusteBarra.Lectura{Valor=dato.Volumen,Silencio=dato.Silencio};
        });
        readonly AjusteBarra luzBarra=new AjusteBarra(5,60,(delta,invertir,n)=>
            new AjusteBarra.Lectura{Valor=BrilloBarra.Consultar(delta,n)});

        // Se reutiliza el menú contextual del parlante. Sin ventana adicional.
        internal static void FilaNivel(ContextMenu menu,string nombre,AjusteBarra canal,string ayuda)
        {
            bool leyendo=false;
            var fila=new StackPanel{Orientation=Orientation.Horizontal};
            var titulo=UI.Texto(nombre,12.5,UI.Blanco,false);
            titulo.Width=66;
            var nivel=UI.Texto("…",12,UI.Suave,false);
            nivel.Width=52;nivel.TextAlignment=TextAlignment.Right;
            var barra=D.Deslizador(0,100,1,0,delegate(int n){
                if(leyendo)return;
                nivel.Text=n+" %";
                canal.Fijar(n);
            });
            barra.Width=144;
            AutomationProperties.SetName(barra,nombre);
            int resto=0;
            barra.PreviewMouseWheel+=delegate(object sender,MouseWheelEventArgs e){
                e.Handled=true;
                canal.Girar(AcumularRueda(e.Delta,ref resto));
            };
            fila.Children.Add(titulo);fila.Children.Add(barra);fila.Children.Add(nivel);
            UI.Item(menu,nombre,delegate{});
            var item=(MenuItem)menu.Items[menu.Items.Count-1];
            item.Header=fila;item.StaysOpenOnClick=true;
            item.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
                if(e.Key==Key.Left||e.Key==Key.Right){
                    e.Handled=true;
                    if(barra.IsEnabled)canal.Girar(e.Key==Key.Left?-1:1);
                }
            };
            Action<bool> actualizar=delegate(bool cambio){
                var dato=canal.Actual;
                barra.IsEnabled=dato!=null;
                barra.Opacity=dato==null?.4:1;
                item.ToolTip=dato==null&&canal.Consultado?ayuda:null;
                if(barra.IsMouseCaptureWithin)return;
                leyendo=true;
                try{
                    barra.Value=dato==null?0:dato.Valor;
                    nivel.Text=dato==null?(canal.Consultado?"N/D":"…"):dato.Valor+" %";
                }finally{leyendo=false;}
            };
            barra.LostMouseCapture+=delegate{if(!canal.Ocupado)actualizar(false);};
            canal.Resultado+=actualizar;
            menu.Closed+=delegate{canal.Resultado-=actualizar;};
            actualizar(false);
            canal.Leer();
        }
    }
}
