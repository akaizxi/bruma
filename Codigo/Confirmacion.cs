using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace Bruma {
    internal sealed class Confirmacion:Window {
        internal bool Terminada;
        IntPtr h;
        bool tecla;
        internal Confirmacion(Motor motor,Perfil p){
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
            Background=Brushes.Transparent;AllowsTransparency=true;
            ShowInTaskbar=false;Topmost=true;Title="Bruma · Vista previa";
            Width=motor.Prueba?384:552;Height=70;WindowStartupLocation=WindowStartupLocation.Manual;
            var area=SystemParameters.WorkArea;Left=area.Left+(area.Width-Width)/2;Top=area.Top+Math.Max(44,area.Height-170);
            var caja=new DockPanel{Margin=new Thickness(17,9,11,9)};
            if(!motor.Prueba)D.Add(caja,D.Boton("Confirmar",motor.Confirmar,"ok",1,126,39),Dock.Right);
            var volver=D.Boton(motor.Prueba?"Volver":"Cancelar",motor.Cancelar,"volver",0,116,39);
            volver.Margin=new Thickness(10,0,9,0);D.Add(caja,volver,Dock.Right);
            var titulos=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            titulos.Children.Add(D.Texto(motor.Prueba?"Modo de prueba":"Vista previa",15,D.Blanco,true));
            titulos.Children.Add(D.Texto(p.Alguno?p.Resumen:"Solo Windows",12,D.Sec));caja.Children.Add(titulos);
            Content=new Border{CornerRadius=new CornerRadius(16),Child=caja,BorderBrush=D.B("526174"),BorderThickness=new Thickness(1),Background=D.B("FA171E29")};
            titulos.MouseLeftButtonDown+=delegate{try{DragMove();}catch(InvalidOperationException){}};
            SourceInitialized+=delegate{
                h=new WindowInteropHelper(this).Handle;
                HwndSource.FromHwnd(h).AddHook(delegate(IntPtr hwnd,int msg,IntPtr w,IntPtr l,ref bool done){
                    if(msg==0x312 && w.ToInt32()==76){done=true;Dispatcher.BeginInvoke(new Action(motor.Cancelar));}
                    return IntPtr.Zero;
                });
                tecla=Win.RegisterHotKey(h,76,0x4000,27);
            };
            PreviewKeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Escape){e.Handled=true;motor.Cancelar();}};
            Closing+=delegate(object o,System.ComponentModel.CancelEventArgs e){
                if(!Terminada){e.Cancel=true;Dispatcher.BeginInvoke(new Action(motor.Cancelar));}
                else if(tecla)Win.UnregisterHotKey(h,76);
            };
        }
    }
}
