using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace Bruma {
    internal sealed class ConfirmationChoices {
        readonly Perfil preview;
        readonly bool installed;
        internal bool ApplyLogin{get;private set;}
        internal ConfirmationChoices(Perfil activePreview,bool installed){
            this.installed=installed;
            preview=activePreview;
            ApplyLogin=!preview.SignIn.HasValue&&!installed;
            preview.SignIn=InicioSesion.DefaultFor(preview.SignIn,installed);
        }
        internal void Login(bool on){preview.SignIn=on;ApplyLogin=on!=installed;}
        internal void Count(bool on){preview.DesktopCount=on;}
    }
    internal sealed class Confirmacion:Window {
        internal bool Terminada;
        readonly ConfirmationChoices choices;
        internal bool ApplyLogin{get{return choices!=null&&choices.ApplyLogin;}}
        IntPtr h;
        bool tecla;
        static FrameworkElement Check(string label,bool value,Action<bool> set){
            var row=new DockPanel{Margin=new Thickness(18,2,20,3),Height=34};
            D.Add(row,D.Switch(value,set,label),Dock.Right);
            var text=D.Texto(label,13,D.Blanco);text.TextWrapping=TextWrapping.Wrap;row.Children.Add(text);return row;
        }
        internal Confirmacion(Motor motor){
            // Confirmar copies the active preview. The editor's draft is separate.
            var p=motor.Activo;
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
            Background=Brushes.Transparent;AllowsTransparency=true;
            ShowInTaskbar=false;Topmost=true;Title="Bruma · Vista previa";
            Width=motor.Prueba?384:632;Height=motor.Prueba||!p.Alguno?70:p.Mascota?150:109;WindowStartupLocation=WindowStartupLocation.Manual;
            var area=SystemParameters.WorkArea;Left=area.Left+(area.Width-Width)/2;Top=area.Top+Math.Max(44,area.Height-170);
            var caja=new DockPanel{Margin=new Thickness(17,9,11,9)};
            if(!motor.Prueba)D.Add(caja,D.Boton("Confirmar",motor.Confirmar,"ok",1,126,39),Dock.Right);
            var volver=D.Boton(motor.Prueba?"Volver":"Cancelar",motor.Cancelar,"volver",0,116,39);
            volver.Margin=new Thickness(10,0,9,0);D.Add(caja,volver,Dock.Right);
            var titulos=new StackPanel{VerticalAlignment=VerticalAlignment.Center,MaxWidth=motor.Prueba?205:310};
            titulos.Children.Add(D.Texto(motor.Prueba?"Modo de prueba":"Vista previa",15,D.Blanco,true));
            titulos.Children.Add(D.Texto(p.Alguno?p.Resumen:"Solo Windows",12,D.Sec));caja.Children.Add(titulos);
            var rows=new StackPanel();rows.Children.Add(caja);
            if(!motor.Prueba&&p.Alguno){
                choices=new ConfirmationChoices(p,InicioSesion.Activo);
                rows.Children.Add(Check("Iniciar con Windows",p.SignIn==true,choices.Login));
                if(p.Mascota)rows.Children.Add(Check("Contar teclas y clics con la mascota visible. Solo se guardan totales.",p.DesktopCount,choices.Count));
            }
            Content=new Border{CornerRadius=new CornerRadius(16),Child=rows,BorderBrush=D.B("526174"),BorderThickness=new Thickness(1),Background=D.B("FA171E29")};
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
