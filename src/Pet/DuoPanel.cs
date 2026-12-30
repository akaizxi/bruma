// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Bruma.Jardin {
 internal sealed partial class Ficha {
    string invite="";
    bool unlink;
    long seen;
    static string Status(Bruma.Dupla d){
        if(d.Activa)return Idioma.T(d.CanalListo?"En línea":"Sin conexión");
        if(d.Buscando&&d.Codigo!=null){
            int s=(int)Math.Max(0,(d.Vence-DateTime.UtcNow).TotalSeconds);
            return (s/60)+":"+(s%60).ToString("00");
        }
        return Idioma.T(d.Nota);
    }
    void Together(){
        var d=pair==null?null:pair.Dos;
        var body=U.Pila();
        lastVersion=d==null?0:d.Version;
        connection=U.Texto(d==null?"":Status(d),12,U.Verde,true);
        connection.MaxWidth=226;
        body.Children.Add(Linea(Heading("Dúo"),connection));
        if(d==null||!d.Existe){
            body.Children.Add(U.Margen(U.Texto("Compartan una mascota. Tu partida individual se guarda aparte.",13,U.Sec),1,3,1,10));
            if(d!=null&&d.Buscando){
                if(d.Codigo!=null){
                    body.Children.Add(U.Margen(U.Caja(U.Texto(d.Codigo,16,U.Verde,true,true),U.Menta,14,12),0,0,0,7));
                    body.Children.Add(U.Margen(U.Boton("Copiar código",delegate{
                        try{if(d.Codigo!=null){Clipboard.SetText(d.Codigo);Mostrar("Copiado");}}
                        catch{Mostrar("No se pudo copiar el código.");}
                    }),0,0,0,7));
                }
                body.Children.Add(U.Boton("Cancelar",delegate{d.Cancelar();Cuerpo();},false));
            }else{
                var create=U.Boton("Crear código",delegate{d.Invitar();Cuerpo();});
                create.IsEnabled=d!=null;body.Children.Add(U.Margen(create,0,0,0,9));
                var code=new TextBox{Text=invite,MaxLength=60,FontSize=14,BorderThickness=new Thickness(0),Background=Brushes.Transparent,
                    VerticalContentAlignment=VerticalAlignment.Center,Foreground=U.B(U.Tinta)};
                AutomationProperties.SetName(code,Idioma.T("Código de invitación"));
                code.TextChanged+=delegate{invite=code.Text;};
                Action join=delegate{
                    if(d==null||Pagina!=8)return;
                    if(Bruma.Sello.Clave(invite)==null){Mostrar("Revisá el código de 25 caracteres.");return;}
                    d.Entrar(invite);invite="";Cuerpo();
                };
                code.KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Enter){e.Handled=true;join();}};
                var row=new DockPanel();
                var enter=U.Boton("Unirme",join,false,38);enter.IsEnabled=d!=null;enter.Width=104;
                DockPanel.SetDock(enter,Dock.Right);row.Children.Add(enter);
                row.Children.Add(U.Margen(U.Caja(code,"FFFFFF",10,6,"DBCBB5"),0,0,6));
                body.Children.Add(U.Margen(U.Texto("Código de invitación",12,U.Sec),1,0,0,4));body.Children.Add(row);
            }
            body.Children.Add(U.Margen(U.Texto("Los cuidados viajan cifrados por ntfy.sh. Compartí el código en privado.",12,U.Sec),1,10));
        }else if(unlink){
            body.Children.Add(U.Margen(U.Texto("¿Desvincular este equipo y eliminar su partida compartida?",14,U.Tinta),0,12,0,15));
            body.Children.Add(U.Repartir(2,U.Boton("Cancelar",delegate{unlink=false;Cuerpo();}),
                U.Boton("Desvincular",delegate{unlink=false;d.Olvidar();Sala.SharedOutfit=null;Cuerpo();},false)));
        }else if(!d.Activa){
            body.Children.Add(U.Margen(U.Boton("Reanudar Dúo",delegate{d.Usar(true);Cuerpo();}),0,10,0,10));
            body.Children.Add(U.Boton("Desvincular",delegate{unlink=true;Cuerpo();},false));
        }else{
            pair.Actualizar();var state=pair.Datos;
            Sala.SharedOutfit=state.Puestos;
            nombre.Text=Bruma.Armario.Nombre(state.Puestos[4]);nivel.Text=Idioma.T("Dúo");
            if(seen!=d.Otro){Pet.Greet();seen=d.Otro;}
            body.Children.Add(Linea(U.Texto("Pancita",13,U.Sec,true),U.Fila(Barra(state.Saciedad/100.0,166),U.Margen(U.Texto(state.Saciedad+" %",13,U.Verde),9))));
            var feed=new FrameworkElement[3];
            for(int i=0;i<3;i++){
                int id=i;
                var food=Rutina.De(state.Puestos[4]).Menu[i];
                feed[i]=U.Pulso(U.Pila(U.Dibujo(Armario.Comida+food,74,52,.61),U.Texto(Rutina.Platos[food],12,U.Tinta,true,true)),Rutina.Platos[food],delegate{
                    if(Pagina==8&&pair.Juntos&&pair.Dar(id)){Pet.Greet();Cuerpo();}else Mostrar(pair.Fallo?"No se pudo guardar.":"¡Pancita llena!");
                },miel,"FCE3B8",13,4);
            }
            body.Children.Add(U.Repartir(3,feed));
            body.Children.Add(U.Repartir(3,
                U.Boton("Baño",delegate{if(pair.Cuidar(0))Pet.Agua=Pet.Tiempo;Cuerpo();},false,31,12),
                U.Boton("Jugar",delegate{if(pair.Cuidar(1))Pet.Greet();Cuerpo();},false,31,12),
                U.Boton(Idioma.T("Sobres")+" ×"+state.Sobres,delegate{
                    int piece=pair.Sobre();
                    if(piece>=0){Pet.Greet();Cuerpo();Mostrar(Bruma.Armario.Nombre(piece));}
                },state.Sobres>0,31,12)));
            if(state.Piezas.Count!=0){
                var items=state.Piezas.Select(id=>(FrameworkElement)U.Boton(Bruma.Armario.Nombre(id),delegate{pair.Equipar(id);Cuerpo();},state.Puestos.Contains(id),33,11)).ToArray();
                body.Children.Add(U.Repartir(3,items));
            }
            body.Children.Add(U.Repartir(3,Enumerable.Range(0,3).Select(id=>(FrameworkElement)U.Boton(Paseo.Rutas[id],delegate{
                if(pair.Pasear(id)){Sala.Viajar(id);Pet.Greet();}Cuerpo();
            },(state.Sellos&(1<<id))!=0,36,11)).ToArray()));
            body.Children.Add(U.Boton("Pausar Dúo",delegate{d.Usar(false);Sala.SharedOutfit=null;Cuerpo();},false,32,12));
        }
        Sheet(body);
    }
 }
}
