using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Automation;
using System.IO;

namespace Bruma
{
    internal sealed partial class Barra
    {
        int extrasInicio=1;
        IntPtr ultimoCambio;
        string ultimoGrupo;
        double momentoCambio=-5;
        internal static Tarea Siguiente(List<Tarea> tareas,IntPtr activa)
        {
            if(tareas.Count==0)return null;
            return tareas[(tareas.FindIndex(t=>t.H==activa)+1)%tareas.Count];
        }
        void CambiarVentana(Acceso a)
        {
            if(a.Ventanas.Count==0)return;
            OcultarVistas();
            var ahora=reloj.Elapsed.TotalSeconds;
            IntPtr desde=ultimoGrupo==a.Id && ahora-momentoCambio<.95?ultimoCambio:foco;
            var t=Siguiente(a.Ventanas,desde);
            ultimoCambio=t.H;ultimoGrupo=a.Id;momentoCambio=ahora;
            acciones.Activar(t);proximo=0;
        }
        void VentanaNueva(Acceso a)
        {
            if(string.IsNullOrEmpty(a.Ruta))return;
            ignorar=a;OcultarVistas();acciones.Otra(a);
        }
        void MenuVentana(Acceso a)
        {
            OcultarVistas();
            if(a.Ventanas.Count==1) {
                var t=a.Ventanas[0];
                if(Aplicaciones.Vigente(t) && !Win.IsIconic(t.H)){
                    Win.SetForegroundWindow(t.H);
                    Win.PostMessage(t.H,0x0112,new IntPtr(0xF100),new IntPtr(0x20));
                    return;
                }
            }
            MenuApp(a);
        }
        void MasAcciones(ContextMenu m,Acceso a)
        {
            if(a.Ventanas.Count==0)return;
            Tarea[] grupo=a.Ventanas.ToArray();
            bool varias=grupo.Length>1;
            UI.Separar(m);
            if(grupo.Any(t=>!Win.IsIconic(t.H)))
                UI.Item(m,varias?"Minimizar todas":"Minimizar",delegate{
                    foreach(var t in grupo)if(Aplicaciones.Vigente(t)&&!Win.IsIconic(t.H))Win.ShowWindowAsync(t.H,6);
                });
            if(grupo.Any(t=>Win.IsIconic(t.H)))
                UI.Item(m,varias?"Restaurar todas":"Restaurar",delegate{
                    foreach(var t in grupo)if(Aplicaciones.Vigente(t)&&Win.IsIconic(t.H))Win.ShowWindowAsync(t.H,9);
                });
            if(varias)UI.Item(m,"Cerrar todas las ventanas",delegate{
                foreach(var t in grupo)Aplicaciones.CerrarSolo(t);
                proximo=0;
            });
        }
        void TeclasApp(Border b,Acceso a)
        {
            b.Focusable=true;
            AutomationProperties.SetName(b,a.Nombre);
            b.KeyDown+=delegate(object o,KeyEventArgs e){
                var tecla=e.Key==Key.System?e.SystemKey:e.Key;
                var mods=Keyboard.Modifiers;
                if(tecla==Key.Enter || tecla==Key.Space){e.Handled=true;Ejecutar(a);}
                else if(tecla==Key.Apps || (tecla==Key.F10 && mods==ModifierKeys.Shift)){
                    e.Handled=true;MenuApp(a);
                }else if(tecla==Key.Left||tecla==Key.Right){
                    int paso=tecla==Key.Left?-1:1;
                    e.Handled=true;
                    if(mods==(ModifierKeys.Shift|ModifierKeys.Alt)&&a.Fijo){
                        int actual=fijas.IndexOf(a),indice=actual+paso;
                        if(actual>=0 && indice>=0 && indice<fijas.Count){
                            fijas.RemoveAt(actual);fijas.Insert(indice,a);Guardar();
                            var nuevo=BotonDe(a);if(nuevo!=null)nuevo.Focus();
                        }
                    }else b.MoveFocus(new TraversalRequest(paso==1?FocusNavigationDirection.Next:FocusNavigationDirection.Previous));
                }
            };
            b.MouseUp+=delegate(object o,MouseButtonEventArgs e){
                if(e.ChangedButton==MouseButton.Middle) {e.Handled=true;VentanaNueva(a);}
            };
        }
    }
}
