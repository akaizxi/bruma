// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Threading;
using System.Security.Principal;
using System.Windows.Threading;

namespace Bruma {
    // Sólo un número de grupo y una respuesta. El identificador de cada consulta
    // evita que una respuesta atrasada se aplique a la pestaña siguiente.
    internal sealed class CanalFoco:IDisposable {
        static readonly string nombre=@"Local\Bruma.Focus.33."+WindowsIdentity.GetCurrent().User.Value+"."+Path.GetFileNameWithoutExtension(typeof(CanalFoco).Assembly.Location);
        const int Grupo=0,Pedido=8,Accion=16,Confirmacion=24;
        readonly Dispatcher dispatcher;
        readonly Action<int,Action<int>> consulta;
        MemoryMappedFile mapa;
        MemoryMappedViewAccessor datos;
        EventWaitHandle aviso,fin;
        RegisteredWaitHandle espera;
        internal volatile bool Listo;
        internal CanalFoco(Dispatcher ui,Action<int,Action<int>> atender){dispatcher=ui;consulta=atender;}
        internal void Iniciar(){
            try{
                mapa=MemoryMappedFile.CreateNew(nombre+".datos",64);
                datos=mapa.CreateViewAccessor();
                aviso=new EventWaitHandle(false,EventResetMode.AutoReset,nombre+".solicitud");
                fin=new EventWaitHandle(false,EventResetMode.AutoReset,nombre+".respuesta");
                Listo=true;
                espera=ThreadPool.RegisterWaitForSingleObject(aviso,(s,t)=>{
                    if(Listo&&!dispatcher.HasShutdownStarted)dispatcher.BeginInvoke(new Action(Atender));
                },null,Timeout.Infinite,false);
            }catch{Dispose();}
        }
        void Atender(){
            if(!Listo)return;
            long id=datos.ReadInt64(Pedido);
            int grupo=datos.ReadInt32(Grupo);
            if(id==0||grupo<1||grupo>4)return;
            consulta(grupo,v=>{
                if(!Listo||datos.ReadInt64(Pedido)!=id)return;
                datos.Write(Accion,v);datos.Write(Confirmacion,id);fin.Set();
            });
        }
        public void Dispose(){
            Listo=false;
            if(espera!=null)espera.Unregister(null);
            if(aviso!=null)aviso.Dispose();
            if(fin!=null)fin.Dispose();
            if(datos!=null)datos.Dispose();
            if(mapa!=null)mapa.Dispose();
        }
        internal static int Consultar(int grupo){
            if(grupo<1||grupo>4)return 0;
            try{
                using(var mapa=MemoryMappedFile.OpenExisting(nombre+".datos"))
                using(var datos=mapa.CreateViewAccessor())
                using(var aviso=EventWaitHandle.OpenExisting(nombre+".solicitud"))
                using(var fin=EventWaitHandle.OpenExisting(nombre+".respuesta"))
                using(var turno=new Mutex(false,nombre+".turno")){
                    try{if(!turno.WaitOne(70))return 0;}catch(AbandonedMutexException){}
                    try{
                        long id=BitConverter.ToInt64(Guid.NewGuid().ToByteArray(),0);
                        fin.Reset();
                        datos.Write(Confirmacion,0L);datos.Write(Accion,0);
                        datos.Write(Grupo,grupo);datos.Write(Pedido,id);aviso.Set();
                        if(!fin.WaitOne(2700)||datos.ReadInt64(Confirmacion)!=id)return 0;
                        int respuesta=datos.ReadInt32(Accion);
                        return respuesta==1||respuesta==2?respuesta:0;
                    }finally{datos.Write(Pedido,0L);turno.ReleaseMutex();}
                }
            }catch{return 0;}
        }
        internal static void Recibir(){
            using(var entrada=new BinaryReader(Console.OpenStandardInput()))
            using(var salida=new BinaryWriter(Console.OpenStandardOutput())){
                while(true){
                    int n=entrada.ReadInt32();if(n!=1)return;
                    int grupo=entrada.ReadByte()-48;
                    int valor=Consultar(grupo);
                    salida.Write(1);salida.Write((byte)(48+valor));salida.Flush();
                }
            }
        }
    }
}