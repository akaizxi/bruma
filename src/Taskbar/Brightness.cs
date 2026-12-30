// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Management;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Forms=System.Windows.Forms;
namespace Bruma {
    // Pantalla principal. No se escribe en otros monitores ni se modifica la gamma.
    internal static class BrilloBarra {
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct Fisico {
            public IntPtr h;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string nombre;
        }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct InfoMonitor {
            public int bytes;
            public System.Drawing.Rectangle marco,area;
            public uint flags;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string pantalla;
        }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct DatosPantalla {
            public int bytes;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string nombre;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string texto;
            public uint flags;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string id;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string clave;
        }
        [DllImport("user32.dll")]static extern IntPtr MonitorFromPoint(System.Drawing.Point p,uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetMonitorInfoW(IntPtr m,ref InfoMonitor info);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplayDevicesW(string display,uint indice,ref DatosPantalla datos,uint flags);
        [DllImport("user32.dll")]static extern int GetSystemMetrics(int indice);
        [DllImport("dxva2.dll")]static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr m,out uint n);
        [DllImport("dxva2.dll",CharSet=CharSet.Unicode)]static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr m,uint n,[Out] Fisico[] fisicos);
        [DllImport("dxva2.dll")]static extern bool GetMonitorBrightness(IntPtr h,out uint min,out uint actual,out uint max);
        [DllImport("dxva2.dll")]static extern bool SetMonitorBrightness(IntPtr h,uint brillo);
        [DllImport("dxva2.dll")]static extern bool DestroyPhysicalMonitor(IntPtr h);
        [DllImport("dxva2.dll")]static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr h,byte codigo,IntPtr tipo,out uint actual,out uint max);
        [DllImport("dxva2.dll")]static extern bool SetVCPFeature(IntPtr h,byte codigo,uint valor);
        // Muchos monitores fallan con la función simple pero responden al código de brillo 0x10.
        static bool Leer(IntPtr h,out uint min,out uint actual,out uint max){
            if(GetMonitorBrightness(h,out min,out actual,out max))return true;
            min=0;return GetVCPFeatureAndVCPFeatureReply(h,0x10,IntPtr.Zero,out actual,out max);
        }
        static bool Poner(IntPtr h,uint valor){return SetMonitorBrightness(h,valor)||SetVCPFeature(h,0x10,valor);}
        static bool conHardware;
        internal static int Consultar(int delta,int pedido=-1){
            int n=Hardware(delta,pedido);
            if(n>=0){conHardware=true;return n;}
            return conHardware?-1:Atenuador.Consultar(delta,pedido);
        }
        internal static int Porcentaje(uint min,uint n,uint max){
            if(max<=min||n<min||n>max)return -1;
            return (int)Math.Round(100d*(n-min)/(max-min));
        }
        internal static uint Valor(uint min,uint max,int porcentaje){
            if(max<=min)throw new ArgumentException();
            return min+(uint)Math.Round((max-min)*(Perfil.Limite(porcentaje,0,100)/100.0));
        }
        static string IdPrincipal(IntPtr monitor){
            var i=new InfoMonitor{bytes=Marshal.SizeOf(typeof(InfoMonitor))};
            var d=new DatosPantalla{bytes=Marshal.SizeOf(typeof(DatosPantalla))};
            if(!GetMonitorInfoW(monitor,ref i)||!EnumDisplayDevicesW(i.pantalla,0,ref d,1))return "";
            string[] campos=(d.id??"").Split('#');
            return campos.Length>=3?campos[1]+"\\"+campos[2]:"";
        }
        internal static bool Coincide(string instancia,string id,bool unica){
            if(string.IsNullOrEmpty(instancia))return false;
            if(unica)return true;
            if(string.IsNullOrEmpty(id))return false;
            string prefijo=@"DISPLAY\"+id;
            return instancia.Equals(prefijo,StringComparison.OrdinalIgnoreCase)||instancia.StartsWith(prefijo+"_",StringComparison.OrdinalIgnoreCase);
        }
        // En equipos con niveles espaciados, un giro siempre llega al
        // menos al siguiente nivel disponible en la dirección elegida.
        internal static int Destino(int actual,int delta,int pedido,byte[] pasos) {
            int n=Perfil.Limite(pedido>=0?pedido:actual+delta*5,0,100);
            if(pasos==null||pasos.Length==0||n==actual)return n;
            var validos=pasos.Where(x=>x<=100).Select(x=>(int)x);
            if(pedido<0)validos=validos.Where(x=>delta>0?x>actual:x<actual);
            return validos.OrderBy(x=>Math.Abs(x-n)).DefaultIfEmpty(actual).First();
        }
        internal static uint Objetivo(uint min,uint actual,uint max,int delta,int pedido){
            int porcentaje=Porcentaje(min,actual,max);
            if(porcentaje<0)throw new ArgumentException();
            uint n=Valor(min,max,Destino(porcentaje,delta,pedido,null));
            if(pedido>=0)return n;
            if(delta>0&&n<=actual&&actual<max)return actual+1;
            if(delta<0&&n>=actual&&actual>min)return actual-1;
            return n;
        }
        static int Interna(IntPtr monitor,int delta,int pedido){
            string id=IdPrincipal(monitor);bool unica=GetSystemMetrics(80)==1;
            var opciones=new EnumerationOptions{ReturnImmediately=true,Timeout=TimeSpan.FromSeconds(2)};
            using(var buscar=new ManagementObjectSearcher(@"root\WMI","SELECT * FROM WmiMonitorBrightness WHERE Active=TRUE",opciones))
            using(var datos=buscar.Get())
            foreach(ManagementObject brillo in datos)using(brillo){
                string instancia=Convert.ToString(brillo["InstanceName"]);
                if(!Coincide(instancia,id,unica)||brillo["CurrentBrightness"]==null)continue;
                int actual=Convert.ToInt32(brillo["CurrentBrightness"]);
                if(actual<0||actual>100)continue;
                if(pedido>=0||delta!=0){
                    int elegido=Destino(actual,delta,pedido,brillo["Level"] as byte[]);
                    if(elegido==actual)return actual;
                    bool aplicado=false;
                    using(var metodos=new ManagementObjectSearcher(@"root\WMI","SELECT * FROM WmiMonitorBrightnessMethods WHERE Active=TRUE",opciones))
                    using(var filas=metodos.Get())
                    foreach(ManagementObject o in filas)using(o){
                        if(!string.Equals(Convert.ToString(o["InstanceName"]),instancia,StringComparison.OrdinalIgnoreCase))continue;
                        using(var entrada=o.GetMethodParameters("WmiSetBrightness")){
                            entrada["Timeout"]=(uint)0;entrada["Brightness"]=(byte)elegido;
                            using(var resultado=o.InvokeMethod("WmiSetBrightness",entrada,null)){
                                aplicado=resultado!=null&&resultado["ReturnValue"]!=null&&Convert.ToUInt32(resultado["ReturnValue"])==0;
                            }
                        }
                        break;
                    }
                    if(!aplicado)return -1;
                    for(int j=0;j<3;j++){
                        Thread.Sleep(60);brillo.Get();
                        actual=Convert.ToInt32(brillo["CurrentBrightness"]);
                        if(actual==elegido)break;
                    }
                }
                return actual>=0&&actual<=100?actual:-1;
            }
            return -1;
        }
        static int Hardware(int delta,int pedido){
            try{
                var monitor=MonitorFromPoint(new System.Drawing.Point(0,0),1);
                if(monitor==IntPtr.Zero)return -1;
                uint n;
                if(GetNumberOfPhysicalMonitorsFromHMONITOR(monitor,out n)&&n==1){
                    var lista=new Fisico[1];
                    if(GetPhysicalMonitorsFromHMONITOR(monitor,n,lista)){
                        IntPtr h=lista[0].h;
                        try{
                            uint min,actual,max;
                            if(Leer(h,out min,out actual,out max)&&Porcentaje(min,actual,max)>=0){
                                if(pedido>=0||delta!=0){
                                    uint destino=Objetivo(min,actual,max,delta,pedido);
                                    if(destino!=actual){
                                        if(!Poner(h,destino))return -1;
                                        Thread.Sleep(45);
                                        if(!Leer(h,out min,out actual,out max))return -1;
                                        if(actual!=destino){
                                            Thread.Sleep(95);
                                            if(!Leer(h,out min,out actual,out max))return -1;
                                        }
                                    }
                                }
                                int nivel=Porcentaje(min,actual,max);
                                return nivel;
                            }
                        }finally{if(h!=IntPtr.Zero)DestroyPhysicalMonitor(h);}
                    }
                }
                return Interna(monitor,delta,pedido);
            }catch(Exception){return -1;}
        }
    }
    // Último recurso si el monitor no deja cambiar su luz: oscurece la imagen con un velo que no bloquea los clics.
    internal static class Atenuador {
        sealed class Velo:Forms.Form {
            protected override bool ShowWithoutActivation{get{return true;}}
            protected override Forms.CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80000|0x80|0x20|0x8;return p;}}
        }
        static readonly object llave=new object();
        static Velo velo;
        static int nivel=100;
        internal static int Consultar(int delta,int pedido){
            lock(llave){
                if(pedido<0&&delta==0)return nivel;
                nivel=Perfil.Limite(pedido>=0?pedido:nivel+delta*5,0,100);
                if(velo==null)Crear();
                int n=nivel;
                velo.BeginInvoke(new Action(delegate{
                    if(n>=100){velo.Hide();return;}
                    velo.Bounds=Forms.Screen.PrimaryScreen.Bounds;
                    velo.Opacity=(100-n)*.008;
                    velo.Show();
                }));
                return nivel;
            }
        }
        static void Crear(){
            var listo=new ManualResetEvent(false);
            var hilo=new Thread(delegate(){
                velo=new Velo{FormBorderStyle=Forms.FormBorderStyle.None,ShowInTaskbar=false,BackColor=System.Drawing.Color.Black,StartPosition=Forms.FormStartPosition.Manual,Opacity=0};
                IntPtr h=velo.Handle;
                listo.Set();Forms.Application.Run();
            });
            hilo.IsBackground=true;hilo.SetApartmentState(ApartmentState.STA);hilo.Start();
            listo.WaitOne();
        }
    }
}
