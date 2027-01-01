// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows.Interop;
using System.Runtime.InteropServices;
namespace Bruma.Jardin {
 // Se cuenta únicamente con la mascota visible y la opción habilitada.
 // El juego recibe cantidades acumuladas. No expone identidad de teclas,
 // botones, dispositivos, texto, coordenadas, aplicaciones ni títulos de ventana.
 internal sealed class Contador : IDisposable {
    [StructLayout(LayoutKind.Sequential)]
    struct Dispositivo {internal ushort Pagina,Uso;internal uint Opciones;internal IntPtr Ventana;}
    // RAWINPUT de Windows x64. Sólo se consultan el tipo y las banderas.
    [StructLayout(LayoutKind.Explicit,Size=48)]
    struct Pulso {
        [FieldOffset(0)] internal uint Tipo;
        [FieldOffset(26)] internal ushort Transicion;
        [FieldOffset(28)] internal ushort Botones;
    }
    [DllImport("user32.dll")]static extern bool RegisterRawInputDevices(Dispositivo[] dispositivos,uint n,uint tamano);
    [DllImport("user32.dll")]static extern uint GetRawInputData(IntPtr id,uint accion,out Pulso dato,ref uint n,uint cabecera);
    readonly HwndSource fuente;
    // Animate on key-down, but award progress once on release. Windows
    // can repeat key-down messages while the same key is held.
    internal struct Lote {
        internal int Teclas,Clics,Inicios;
        internal void Sumar(uint tipo,ushort transicion,ushort botones){
            if(tipo==1){
                if((transicion&1)==0)Inicios++;
                else Teclas++;
            }else if(tipo==0){
                // Button down flags only. Ignore releases, movement and scrolling.
                for(int mask=1;mask<=256;mask*=4)if((botones&mask)!=0)Clics++;
            }
        }
    }
    Lote pendientes;
    internal bool Activo{get;private set;}
    static bool Alta(IntPtr h,bool activar){
        uint opciones=activar?0x100u:1u;
        var teclado=new Dispositivo{Pagina=1,Uso=6,Opciones=opciones,Ventana=h};
        var raton=new Dispositivo{Pagina=1,Uso=2,Opciones=opciones,Ventana=h};
        return RegisterRawInputDevices(new[]{teclado,raton},2,(uint)Marshal.SizeOf(typeof(Dispositivo)));
    }
    internal Contador(HwndSource w){
        fuente=w;
        if(w==null||w.IsDisposed||IntPtr.Size!=8)return;
        if(!Alta(w.Handle,true))return;
        fuente.AddHook(Sumar);Activo=true;
    }
    IntPtr Sumar(IntPtr h,int mensaje,IntPtr w,IntPtr l,ref bool usado){
        if(Activo&&mensaje==0xFF){
            uint n=48;Pulso p;
            uint leidos=GetRawInputData(l,0x10000003,out p,ref n,24);
            if(leidos>=40&&leidos<=48)pendientes.Sumar(p.Tipo,p.Transicion,p.Botones);
        }
        return IntPtr.Zero;
    }
    internal Lote Recoger(){
        var lote=pendientes;pendientes=new Lote();return lote;
    }
    public void Dispose(){
        if(!Activo)return;Activo=false;
        if(!fuente.IsDisposed)fuente.RemoveHook(Sumar);
        Alta(IntPtr.Zero,false);
    }
 }
}
