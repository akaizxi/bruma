using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Bruma
{
    internal sealed partial class Barra
    {
        Miniaturas vistas;
        Acceso candidato,ignorar;
        double esperaHasta,salirEn;
        bool HayCarpetas {get{return fijas.Any(a=>a.EsCarpeta);}}
        Border BotonDe(Acceso a)
        {
            return centro.Children.OfType<Border>().FirstOrDefault(b=>b.Tag==a);
        }
        void OcultarVistas()
        {
            candidato=null;
            if(vistas!=null) {
                var anterior=vistas;vistas=null;
                anterior.Close();
            }
        }
        void AccionVista(Tarea t,bool cerrar)
        {
            tolerar=reloj.Elapsed.TotalSeconds+1;
            if(cerrar && t!=null){
                if(!Aplicaciones.CerrarSolo(t) && Aplicaciones.Vigente(t)){
                    OcultarVistas();
                    MessageBox.Show("Windows no permitió cerrar esa ventana. Podés hacerlo desde la aplicación.","Bruma");
                }
                proximo=0;
                return;
            }
            if(vistas!=null)ignorar=vistas.Grupo;
            OcultarVistas();
            if(Aplicaciones.Vigente(t)) Win.Frente(t.H,false);
        }
        void ColocarVistas()
        {
            if(vistas==null)return;
            var b=BotonDe(vistas.Grupo);
            if(b==null || !todas.Contains(vistas.Grupo) || vistas.Grupo.Ventanas.Count==0){OcultarVistas();return;}
            if(!b.IsArrangeValid)centro.UpdateLayout();
            double x=b.TranslatePoint(new Point(b.ActualWidth/2,0),this).X;
            try { vistas.Posicionar(x,baseY/escala,Width,escala); }
            catch(InvalidOperationException) {OcultarVistas();}
        }
        void VerVistas(Acceso a)
        {
            if(a==null||a.Ventanas.Count==0)return;
            if(BotonDe(a)==null){MenuApp(a);return;}
            if(vistas==null||vistas.Grupo!=a) {
                OcultarVistas();
                vistas=new Miniaturas(a,AccionVista){Owner=this};
            }
            salirEn=reloj.Elapsed.TotalSeconds+.50;
            ColocarVistas();
        }
        Acceso BajoPuntero(Punto p)
        {
            if(p.Y<pos || p.Y>=pos+alto)return null;
            var punto=new Point(p.X/escala,(p.Y-pos)/escala);
            foreach(var b in centro.Children.OfType<Border>()) {
                if(!(b.Tag is Acceso))continue;
                var origen=b.TranslatePoint(new Point(),this);
                if(new Rect(origen.X-1,0,b.ActualWidth+2,Height).Contains(punto))return (Acceso)b.Tag;
            }
            return null;
        }
        internal void SeguirPuntero(Punto p,double s)
        {
            if(enMenu || soltando || presionada!=null || oculto || animacion.IsEnabled){
                OcultarVistas();return;
            }
            if(vistas!=null && vistas.Contiene(p)){
                salirEn=s+.34;candidato=null;return;
            }
            var icono=BajoPuntero(p);
            if(icono!=ignorar)ignorar=null;
            if(icono!=null && icono!=ignorar && icono.Ventanas.Count>0) {
                if(vistas!=null && vistas.Grupo==icono) {salirEn=s+.36;candidato=null;return;}
                if(candidato!=icono) {
                    candidato=icono;
                    esperaHasta=s+(vistas==null?.26:.13);
                } else if(s>=esperaHasta) {
                    VerVistas(icono);salirEn=s+.36;candidato=null;
                }
            } else candidato=null;
            if(vistas!=null && candidato==null && s>salirEn)OcultarVistas();
        }
    }
}
