using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Automation;

namespace Bruma
{
    internal sealed partial class Barra
    {
        Popup desplegable;
        PanelHoras panelClima;
        double cierreClima=-1;
        bool ViendoClima {get{return desplegable!=null && desplegable.IsOpen;}}
        void PrepararClima()
        {
            clima.Focusable=true;
            clima.Cursor=Cursors.Hand;
            AutomationProperties.SetAutomationId(clima,"Bruma.Clima");
            clima.MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){
                e.Handled=true;
                if(reloj.Elapsed.TotalSeconds-cierreClima>.22)AlternarClima();
            };
            clima.KeyDown+=delegate(object o,KeyEventArgs e){
                if(e.Key==Key.Enter||e.Key==Key.Space){e.Handled=true;AlternarClima();}
            };
            clima.Actualizado+=delegate{if(ViendoClima)panelClima.Actualizar();};
        }
        void CerrarClima()
        {
            if(desplegable!=null)desplegable.IsOpen=false;
        }
        internal static double PosicionPanel(double centro,double ancho,double pantalla)
        {
            return Math.Max(8,Math.Min(centro-ancho/2,pantalla-ancho-10));
        }
        internal void AlternarClima()
        {
            if(ViendoClima){CerrarClima();return;}
            if(fin || enMenu || !IsLoaded || ViendoIconos)return;
            OcultarVistas();
            double w=Math.Min(410,ActualWidth-20);
            UpdateLayout();
            var origen=clima.TranslatePoint(new Point(),this);
            var centro=origen.X+clima.ActualWidth/2;
            var x=PosicionPanel(centro,w,ActualWidth);
            var vista=panelClima=new PanelHoras(clima,w,CerrarClima);
            var capa=new Grid{Background=Brushes.Transparent,Width=w,Height=PanelHoras.Alto};
            capa.Children.Add(vista);
            var pop=desplegable=new Popup{AllowsTransparency=true,StaysOpen=false,PlacementTarget=clima,
                Placement=PlacementMode.Custom,Child=capa,PopupAnimation=PopupAnimation.None};
            pop.CustomPopupPlacementCallback=delegate(Size panel,Size boton,Point offset){
                return new[]{new CustomPopupPlacement(new Point(x-origen.X,-panel.Height-origen.Y-8),PopupPrimaryAxis.Horizontal)};
            };
            double pivote=Math.Max(.05,Math.Min(.97,(centro-x)/w));
            ToolTipService.SetIsEnabled(clima,false);
            pop.Closed+=delegate{
                if(desplegable!=pop)return;
                desplegable=null;panelClima=null;cierreClima=reloj.Elapsed.TotalSeconds;
                ToolTipService.SetIsEnabled(clima,true);tolerar=cierreClima+.7;
            };
            pop.IsOpen=true;
            vista.Focus();
            if(SystemParameters.ClientAreaAnimation){
                var escalaPanel=new ScaleTransform(1,1);
                var movimiento=new TranslateTransform();
                var grupo=new TransformGroup();grupo.Children.Add(escalaPanel);grupo.Children.Add(movimiento);
                vista.RenderTransformOrigin=new Point(pivote,1);vista.RenderTransform=grupo;
                var suave=new CubicEase{EasingMode=EasingMode.EaseOut};
                var tiempo=TimeSpan.FromMilliseconds(260);
                escalaPanel.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(.85,1,tiempo){EasingFunction=suave});
                escalaPanel.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(.74,1,tiempo){EasingFunction=suave});
                movimiento.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(12,0,tiempo){EasingFunction=suave});
                vista.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(180)));
            }
            tolerar=reloj.Elapsed.TotalSeconds+1;
        }
    }
}
