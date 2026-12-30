using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;

namespace Bruma
{
    // El Explorador dibuja los iconos y atiende sus clics. Bruma solo activa la flecha.
    internal class BandejaWindows
    {
        internal enum Respuesta { Hecho, SinFlecha, SinAcceso, Cancelado }
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr padre,IntPtr anterior,string clase,string titulo);
        internal virtual IntPtr BarraNativa { get {return Win.Original;} }
        static readonly string[] clasesPanel={"TopLevelWindowForOverflowXamlIsland","NotifyIconOverflowWindow"};
        internal static bool DelMismoProceso(IntPtr a,IntPtr b)
        {
            if(a==IntPtr.Zero||b==IntPtr.Zero)return false;
            int x,y;
            return Win.GetWindowThreadProcessId(a,out x)!=0 && Win.GetWindowThreadProcessId(b,out y)!=0 && x!=0 && x==y;
        }
        internal static bool Visible(IntPtr h)
        {
            if(h==IntPtr.Zero || !Win.IsWindowVisible(h) || Win.IsIconic(h))return false;
            int oculto;Caja c;
            return (Win.DwmGetWindowAttribute(h,14,out oculto,4)!=0 || oculto==0)
                && Win.GetWindowRect(h,out c) && c.Ancho>0 && c.Alto>0;
        }
        internal virtual IntPtr PanelActual()
        {
            var raiz=BarraNativa;
            if(raiz!=IntPtr.Zero)foreach(var clase in clasesPanel) {
                IntPtr h=IntPtr.Zero;
                while((h=FindWindowEx(IntPtr.Zero,h,clase,null))!=IntPtr.Zero)
                    if(DelMismoProceso(raiz,h) && Visible(h))return h;
            }
            return IntPtr.Zero;
        }
        static string Simple(string texto)
        {
            var s=new StringBuilder();
            foreach(char c in (texto??"").Normalize(NormalizationForm.FormD).ToLowerInvariant())
                if(CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)s.Append(c);
            return s.ToString().Trim().TrimEnd('.','…',':');
        }
        internal static bool EsFlecha(string clase,string id,string nombre)
        {
            // SystemTrayIcon es compartido con el reloj y el volumen, nunca alcanza por sí solo.
            if(clase=="SystemTray.ChevronIcon" || id=="SystemTray.ChevronIcon" ||
               id=="ShowHiddenIconsButton" || id=="SystemTrayChevron" || id=="OverflowChevronButton")return true;
            if((clase??"").StartsWith("Taskbar.",StringComparison.OrdinalIgnoreCase))return false;
            string n=Simple(nombre);
            switch(n) {
                case "mostrar iconos ocultos": case "mostrar los iconos ocultos":
                case "mostrar el menu de iconos ocultos": case "mostrar menu de iconos ocultos": case "iconos ocultos": case "menu de iconos ocultos": case "ocultar iconos":
                case "mostrar iconos escondidos": case "show hidden icons": case "hidden icons":
                case "show hidden icon menu": case "hidden icon menu": case "hidden icons menu": case "hide icons":
                case "show hidden notification icons": case "show hidden system tray icons":
                case "mostrar icones ocultos": case "mostrar os icones ocultos":
                case "exibir icones ocultos": case "afficher les icones cachees":
                case "afficher les icones masquees": case "ausgeblendete symbole einblenden":
                case "mostra icone nascoste":case "mostra icone nascoste nella barra delle applicazioni":
                case "pokaz ukryte ikony":case "показать скрытые значки":case "显示隐藏的图标":
                case "隠れているインジケーターを表示します":return true;
            }
            return (id=="SystemTrayIcon" || (clase??"").StartsWith("SystemTray.")) &&
                (n.StartsWith("mostrar iconos ocultos (")||n.StartsWith("show hidden icons (")||
                 n.StartsWith("menu de iconos ocultos (")||n.StartsWith("hidden icon menu ("));
        }
        static AutomationElement Buscar(IntPtr raiz,CancellationToken token)
        {
            var host=AutomationElement.FromHandle(raiz);
            if(host==null)return null;
            Condition posibles=new OrCondition(
                new PropertyCondition(AutomationElement.AutomationIdProperty,"SystemTrayIcon"),
                new PropertyCondition(AutomationElement.ClassNameProperty,"SystemTray.ChevronIcon"),
                new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
                new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.CheckBox),
                new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.MenuItem));
            var cache=new CacheRequest();
            cache.Add(AutomationElement.NameProperty);cache.Add(AutomationElement.ClassNameProperty);
            cache.Add(AutomationElement.AutomationIdProperty);cache.Add(AutomationElement.IsEnabledProperty);
            cache.Add(AutomationElement.ProcessIdProperty);
            int pid;
            if(Win.GetWindowThreadProcessId(raiz,out pid)==0)return null;
            using(cache.Activate()) {
                foreach(AutomationElement a in host.FindAll(TreeScope.Descendants,posibles)){
                    token.ThrowIfCancellationRequested();
                    var c=a.Cached;
                    if(c.ProcessId==pid && c.IsEnabled && EsFlecha(c.ClassName,c.AutomationId,c.Name))return a;
                }
            }
            return null;
        }
        internal Respuesta Invocar(IntPtr raiz,bool abrir,CancellationToken token)
        {
            // Este método se ejecuta siempre en un hilo MTA, fuera del hilo gráfico de Bruma.
            try {
                token.ThrowIfCancellationRequested();
                if(raiz==IntPtr.Zero || raiz!=BarraNativa)return Respuesta.SinAcceso;
                var elemento=Buscar(raiz,token);
                if(elemento==null){
                    var puente=FindWindowEx(raiz,IntPtr.Zero,"Windows.UI.Composition.DesktopWindowContentBridge",null);
                    if(DelMismoProceso(raiz,puente))elemento=Buscar(puente,token);
                }
                if(elemento==null)return Respuesta.SinFlecha;
                object patron;
                if(elemento.TryGetCurrentPattern(ExpandCollapsePattern.Pattern,out patron)) {
                    var exp=(ExpandCollapsePattern)patron;
                    token.ThrowIfCancellationRequested();
                    if(raiz!=BarraNativa)return Respuesta.Cancelado;
                    if(abrir)exp.Expand();else exp.Collapse();
                    return Respuesta.Hecho;
                }
                bool invoke=elemento.TryGetCurrentPattern(InvokePattern.Pattern,out patron);
                if(!invoke && !elemento.TryGetCurrentPattern(TogglePattern.Pattern,out patron)){
                    var h=new IntPtr(elemento.Current.NativeWindowHandle);
                    if(Win.Clase(h)!="Button" || !DelMismoProceso(raiz,h))return Respuesta.SinAcceso;
                    token.ThrowIfCancellationRequested();
                    if(raiz!=BarraNativa || (PanelActual()!=IntPtr.Zero)==abrir)return Respuesta.Cancelado;
                    return Win.PostMessage(h,0x00F5,IntPtr.Zero,IntPtr.Zero)?Respuesta.Hecho:Respuesta.SinAcceso;
                }
                token.ThrowIfCancellationRequested();
                if(raiz!=BarraNativa)return Respuesta.Cancelado;
                if((PanelActual()!=IntPtr.Zero)==abrir)return Respuesta.Hecho;
                if(invoke)((InvokePattern)patron).Invoke();else ((TogglePattern)patron).Toggle();
                return Respuesta.Hecho;
            } catch(OperationCanceledException){return Respuesta.Cancelado;}
              catch(ElementNotAvailableException){return Respuesta.SinFlecha;}
              catch(Exception){return Respuesta.SinAcceso;}
        }
        internal static Punto Ubicar(int centro,int yBarra,int anchoPantalla,int margen,Caja ventana)
        {
            int x=Math.Max(margen,Math.Min(centro-ventana.Ancho/2,anchoPantalla-ventana.Ancho-margen));
            int y=Math.Max(margen,yBarra-ventana.Alto-margen);
            return new Punto{X=x,Y=y};
        }
        internal void Colocar(IntPtr h,int centroX,int yBarra,int ancho,int margen)
        {
            Caja rect;
            if(h==IntPtr.Zero || PanelActual()!=h || !Win.GetWindowRect(h,out rect) || rect.Ancho<=0 || rect.Alto<=0)return;
            var pos=Ubicar(centroX,yBarra,ancho,margen,rect);
            if(Math.Abs(rect.X-pos.X)>1 || Math.Abs(rect.Y-pos.Y)>1)
                Win.SetWindowPos(h,IntPtr.Zero,pos.X,pos.Y,0,0,0x4000|0x0010|0x0004|0x0001);
        }
    }
}


