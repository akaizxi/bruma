using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using LibreHardwareMonitor.Hardware;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Power;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace Bruma
{
    internal sealed class MuestraRendimiento
    {
        internal int? Cpu,Memoria,Gpu,TemperaturaDisco;
        internal int? TemperaturaCpu,TemperaturaGpu,UsoDisco;
        internal double? VramUsadaMb,VramTotalMb;
        internal long? EspacioLibreBytes,EspacioTotalBytes;
        internal string UnidadDisco;
        internal double? Bajada,Subida;
        internal string Error;
    }

    internal sealed class MuestreadorRendimiento : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct TiempoArchivo { internal uint Bajo,Alto; }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Auto)]
        struct EstadoMemoria
        {
            internal uint Tamano,Carga;
            internal ulong Total,Disponible,TotalSwap,DisponibleSwap,TotalVirtual,DisponibleVirtual,DisponibleExtendida;
        }
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool GetSystemTimes(out TiempoArchivo inactivo,out TiempoArchivo nucleo,out TiempoArchivo usuario);
        [DllImport("kernel32.dll",CharSet=CharSet.Auto,SetLastError=true)]
        static extern bool GlobalMemoryStatusEx(ref EstadoMemoria memoria);

        internal static long DisponibleAhora(){
            var m=new EstadoMemoria{Tamano=(uint)Marshal.SizeOf(typeof(EstadoMemoria))};
            return GlobalMemoryStatusEx(ref m)?(long)m.Disponible:-1;
        }
        ulong anteriorInactivo,anteriorNucleo,anteriorUsuario;
        bool tieneCpu,tieneRed;
        long anteriorRx,anteriorTx;
        DateTime anteriorRed;
        readonly object sincronizacion=new object();
        internal bool Avanzado;
        DateTime consultaDisco,consultaGpu;
        int? disco,gpu;
        Computer sensores;
        DateTime reintentarSensores;

        static ulong Valor(TiempoArchivo t){return ((ulong)t.Alto<<32)|t.Bajo;}
        int? Cpu()
        {
            TiempoArchivo inactivo,nucleo,usuario;
            if(!GetSystemTimes(out inactivo,out nucleo,out usuario))return null;
            ulong i=Valor(inactivo),k=Valor(nucleo),u=Valor(usuario);
            int? resultado=null;
            if(tieneCpu && k>=anteriorNucleo && u>=anteriorUsuario && i>=anteriorInactivo){
                ulong total=(k-anteriorNucleo)+(u-anteriorUsuario),libre=i-anteriorInactivo;
                if(total>0 && libre<=total)resultado=(int)Math.Round(100.0*(total-libre)/total);
            }
            anteriorInactivo=i;anteriorNucleo=k;anteriorUsuario=u;tieneCpu=true;
            return resultado;
        }
        static int? Memoria()
        {
            var m=new EstadoMemoria{Tamano=(uint)Marshal.SizeOf(typeof(EstadoMemoria))};
            if(!GlobalMemoryStatusEx(ref m) || m.Total==0)return null;
            return (int)Math.Max(0,Math.Min(100,m.Carga));
        }
        static int? Gpu()
        {
            try{
                int? maximo=null;
                var suma=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
                using(var consulta=new ManagementObjectSearcher("root\\cimv2",
                    "SELECT Name,UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine"))
                using(var objetos=consulta.Get())
                foreach(ManagementObject o in objetos)using(o){
                    object valor=o["UtilizationPercentage"];
                    if(valor==null)continue;
                    int n=Convert.ToInt32(valor);
                    if(n<0||n>100)continue;
                    string nombre=Convert.ToString(o["Name"]);
                    int pos=nombre.IndexOf("luid_",StringComparison.OrdinalIgnoreCase);
                    string llave=pos<0?nombre:nombre.Substring(pos).Split('#')[0];double previo;
                    suma.TryGetValue(llave,out previo);suma[llave]=previo+n;
                    if(!maximo.HasValue||suma[llave]>maximo.Value)maximo=Math.Min(100,(int)suma[llave]);
                }
                return maximo;
            }catch(ManagementException){return null;}
             catch(UnauthorizedAccessException){return null;}
        }
        static int? Temperatura()
        {
            try{
                int? maximo=null;
                var suma=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
                using(var consulta=new ManagementObjectSearcher("root\\Microsoft\\Windows\\Storage",
                    "SELECT Temperature FROM MSFT_StorageReliabilityCounter"))
                using(var objetos=consulta.Get())
                foreach(ManagementObject o in objetos)using(o){
                    object valor=o["Temperature"];
                    if(valor==null)continue;
                    int n=Convert.ToInt32(valor);
                    if(n<5 || n>125)continue;
                    if(!maximo.HasValue || n>maximo.Value)maximo=n;
                }
                return maximo;
            }catch(ManagementException){return null;}
             catch(UnauthorizedAccessException){return null;}
        }
        static int? TemperaturaValida(float? valor)
        {
            if(!valor.HasValue || valor.Value<5 || valor.Value>125)return null;
            return (int)Math.Round(valor.Value);
        }
        static bool EsGpu(HardwareType tipo)
        {
            return tipo==HardwareType.GpuNvidia || tipo==HardwareType.GpuAmd || tipo==HardwareType.GpuIntel;
        }
        static float? Mayor(float? actual,float? candidato)
        {
            return candidato.HasValue && (!actual.HasValue || candidato.Value>actual.Value)?candidato:actual;
        }
        void AbrirSensores(MuestraRendimiento muestra)
        {
            if(sensores!=null || DateTime.UtcNow<reintentarSensores)return;
            var nuevo=new Computer{IsCpuEnabled=true,IsGpuEnabled=true,IsStorageEnabled=true};
            try{
                nuevo.Open();
                sensores=nuevo;
            }catch(Exception ex){
                try{nuevo.Close();}catch(Exception cierre){Trace.TraceWarning(cierre.ToString());}
                reintentarSensores=DateTime.UtcNow.AddSeconds(30);
                muestra.Error="Sensores avanzados no disponibles; lecturas básicas activas.";
                Trace.TraceWarning("No se pudo iniciar LibreHardwareMonitor: "+ex);
            }
        }
        static void Actualizar(IHardware hardware)
        {
            try{hardware.Update();}
            catch(Exception ex){Trace.TraceWarning("No se pudo actualizar "+hardware.Name+": "+ex);}
            foreach(IHardware hijo in hardware.SubHardware)Actualizar(hijo);
        }
        void Sensores(MuestraRendimiento muestra)
        {
            AbrirSensores(muestra);
            if(sensores==null)return;
            try{
                foreach(IHardware hardware in sensores.Hardware)Actualizar(hardware);
                float? temperaturaCpu=null,temperaturaDisco=null,cargaGpu=null,temperaturaGpu=null;
                float? temperaturaGpuRespaldo=null,usoVram=null,totalVram=null;
                foreach(IHardware hardware in sensores.Hardware){
                    var todos=new List<IHardware>{hardware};
                    todos.AddRange(hardware.SubHardware);
                    for(int i=0;i<todos.Count;i++){
                        IHardware equipo=todos[i];
                        if(equipo!=hardware)todos.AddRange(equipo.SubHardware);
                        float? cargaGpuEquipo=null,cargaGpuMaxima=null;
                        float? tempGpuEquipo=null,tempGpuMaxima=null,usoVramEquipo=null,totalVramEquipo=null;
                        foreach(ISensor sensor in equipo.Sensors){
                            if(!sensor.Value.HasValue)continue;
                            string nombre=sensor.Name??"";
                            if(equipo.HardwareType==HardwareType.Cpu && sensor.SensorType==SensorType.Temperature)
                                temperaturaCpu=Mayor(temperaturaCpu,sensor.Value);
                            else if(equipo.HardwareType==HardwareType.Storage && sensor.SensorType==SensorType.Temperature)
                                temperaturaDisco=Mayor(temperaturaDisco,sensor.Value);
                            else if(EsGpu(equipo.HardwareType)){
                                if(sensor.SensorType==SensorType.Load){
                                    cargaGpuMaxima=Mayor(cargaGpuMaxima,sensor.Value);
                                    if(nombre.IndexOf("GPU Core",StringComparison.OrdinalIgnoreCase)>=0)
                                        cargaGpuEquipo=sensor.Value;
                                }else if(sensor.SensorType==SensorType.Temperature){
                                    tempGpuMaxima=Mayor(tempGpuMaxima,sensor.Value);
                                    if(nombre.IndexOf("GPU Core",StringComparison.OrdinalIgnoreCase)>=0)
                                        tempGpuEquipo=sensor.Value;
                                }else if(sensor.SensorType==SensorType.SmallData){
                                    if(nombre.IndexOf("GPU Memory Used",StringComparison.OrdinalIgnoreCase)>=0)
                                        usoVramEquipo=sensor.Value;
                                    else if(nombre.IndexOf("GPU Memory Total",StringComparison.OrdinalIgnoreCase)>=0)
                                        totalVramEquipo=sensor.Value;
                                }
                            }
                        }
                        if(EsGpu(equipo.HardwareType)){
                            float? carga=cargaGpuEquipo??cargaGpuMaxima;
                            float? temp=tempGpuEquipo??tempGpuMaxima;
                            temperaturaGpuRespaldo=Mayor(temperaturaGpuRespaldo,temp);
                            if(carga.HasValue && (!cargaGpu.HasValue || carga.Value>cargaGpu.Value)){
                                cargaGpu=carga;
                                temperaturaGpu=temp;
                                usoVram=usoVramEquipo;totalVram=totalVramEquipo;
                            }else if(!cargaGpu.HasValue && temp.HasValue){
                                temperaturaGpu=temp;usoVram=usoVramEquipo;totalVram=totalVramEquipo;
                            }
                        }
                    }
                }
                if(cargaGpu.HasValue)muestra.Gpu=(int)Math.Max(0,Math.Min(100,Math.Round(cargaGpu.Value)));
                muestra.TemperaturaCpu=TemperaturaValida(temperaturaCpu);
                muestra.TemperaturaGpu=TemperaturaValida(temperaturaGpu??temperaturaGpuRespaldo);
                if(usoVram.HasValue)muestra.VramUsadaMb=usoVram.Value;
                if(totalVram.HasValue)muestra.VramTotalMb=totalVram.Value;
                muestra.TemperaturaDisco=TemperaturaValida(temperaturaDisco)??muestra.TemperaturaDisco;
            }catch(Exception ex){
                muestra.Error="No se pudieron actualizar algunos sensores de hardware.";
                Trace.TraceWarning("Error al consultar sensores locales: "+ex);
            }
        }
        static void EspacioSistema(MuestraRendimiento muestra)
        {
            try{
                string raiz=Path.GetPathRoot(Environment.SystemDirectory);
                if(string.IsNullOrEmpty(raiz))return;
                var volumen=new DriveInfo(raiz);
                if(!volumen.IsReady || volumen.TotalSize<=0)return;
                long total=volumen.TotalSize,libre=volumen.AvailableFreeSpace;
                muestra.UnidadDisco=volumen.Name.TrimEnd('\\');
                muestra.EspacioLibreBytes=libre;muestra.EspacioTotalBytes=total;
                muestra.UsoDisco=(int)Math.Max(0,Math.Min(100,Math.Round(100.0*(total-libre)/total)));
            }catch(Exception ex){
                Trace.TraceWarning("No se pudo consultar el espacio del volumen del sistema: "+ex);
            }
        }
        static void Red(out long rx,out long tx)
        {
            rx=tx=0;
            foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()){
                if(nic.OperationalStatus!=OperationalStatus.Up || nic.NetworkInterfaceType==NetworkInterfaceType.Loopback
                    || nic.NetworkInterfaceType==NetworkInterfaceType.Tunnel)continue;
                try{
                    var estadistica=nic.GetIPv4Statistics();
                    rx+=Math.Max(0,estadistica.BytesReceived);tx+=Math.Max(0,estadistica.BytesSent);
                }catch(NetworkInformationException){}
            }
        }
        internal MuestraRendimiento Leer()
        {
            lock(sincronizacion){
                var muestra=new MuestraRendimiento();
                try{muestra.Cpu=Cpu();}catch(Exception ex){Trace.TraceWarning("No se pudo consultar CPU: "+ex);}
                try{muestra.Memoria=Memoria();}catch(Exception ex){Trace.TraceWarning("No se pudo consultar RAM: "+ex);}
                try{if(DateTime.UtcNow>=consultaGpu){consultaGpu=DateTime.UtcNow.AddSeconds(2);gpu=Gpu();}muestra.Gpu=gpu;}catch(Exception ex){Trace.TraceWarning("No se pudo consultar carga de GPU: "+ex);}
                try{if(DateTime.UtcNow>=consultaDisco){consultaDisco=DateTime.UtcNow.AddSeconds(20);disco=Temperatura();}muestra.TemperaturaDisco=disco;}catch(Exception ex){Trace.TraceWarning("No se pudo consultar temperatura de disco: "+ex);}
                if(Avanzado)try{Sensores(muestra);}catch(Exception){muestra.Error="Sensor no disponible";}
                EspacioSistema(muestra);
                try{
                    long rx,tx;Red(out rx,out tx);
                    DateTime ahora=DateTime.UtcNow;
                    if(tieneRed && rx>=anteriorRx && tx>=anteriorTx){
                        double segundos=(ahora-anteriorRed).TotalSeconds;
                        if(segundos>.1){
                            muestra.Bajada=(rx-anteriorRx)/segundos;
                            muestra.Subida=(tx-anteriorTx)/segundos;
                        }
                    }
                    anteriorRx=rx;anteriorTx=tx;anteriorRed=ahora;tieneRed=true;
                }catch(NetworkInformationException ex){Trace.TraceWarning("No se pudo consultar tráfico de red: "+ex);}
                return muestra;
            }
        }
        public void Dispose()
        {
            lock(sincronizacion){
                if(sensores==null)return;
                try{sensores.Close();}
                catch(Exception ex){Trace.TraceWarning("No se pudieron cerrar los sensores: "+ex);}
                sensores=null;
            }
        }
    }

    internal sealed class BateriaAccesorio
    {
        internal string Id,Nombre,Grupo,Mac,Le;
        internal int? Porcentaje;
    }

    internal static class BateriasBluetooth
    {
        static readonly Guid ServicioBateria=new Guid("0000180F-0000-1000-8000-00805F9B34FB");
        static readonly Guid NivelBateria=new Guid("00002A19-0000-1000-8000-00805F9B34FB");
        internal static async Task<T> Esperar<T>(IAsyncOperation<T> operacion,int segundos)
        {
            var fin=new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            operacion.Completed=delegate(IAsyncOperation<T> op,AsyncStatus estado){
                try{
                    if(estado==AsyncStatus.Completed)fin.TrySetResult(op.GetResults());
                    else if(estado==AsyncStatus.Error)fin.TrySetException(op.ErrorCode);
                    else fin.TrySetCanceled();
                }catch(Exception e){fin.TrySetException(e);}
            };
            if(await Task.WhenAny(fin.Task,Task.Delay(segundos*1000))!=fin.Task){
                try{operacion.Cancel();}catch(Exception){}
                throw new TimeoutException("Windows tardó demasiado en enumerar las baterías Bluetooth.");
            }
            return await fin.Task;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Clave{public Guid G;public uint P;public Clave(string g,uint p){G=new Guid(g);P=p;}}
        [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern uint CM_Get_Device_ID_List_SizeW(out uint n,string filtro,uint f);
        [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern uint CM_Get_Device_ID_ListW(string filtro,[Out]char[] ids,uint n,uint f);
        [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern uint CM_Locate_DevNodeW(out uint d,string id,uint f);
        [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern uint CM_Get_DevNode_PropertyW(uint d,ref Clave c,out uint tipo,[Out]byte[] b,ref uint n,uint f);
        static string Campo(DeviceInformation d,string key){object valor;return d.Properties.TryGetValue(key,out valor)&&valor!=null?valor.ToString():"";}
        static string Grupo(string s){Guid g;return Guid.TryParse(s,out g)&&g!=Guid.Empty?g.ToString("N"):"";}
        static async Task Agregar(List<BateriaAccesorio> lista,bool le){
            string filtro=le?BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected):BluetoothDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected);
            string[] props={"System.Devices.Aep.DeviceAddress","System.Devices.Aep.ContainerId","System.Devices.ContainerId","System.Devices.Aep.IsConnected"};
            var equipos=await Esperar(DeviceInformation.FindAllAsync(filtro,props,DeviceInformationKind.AssociationEndpoint),5);
            foreach(var d in equipos){
                if(Campo(d,props[3]).Equals("False",StringComparison.OrdinalIgnoreCase))continue;
                string mac=new string(Campo(d,props[0]).Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();
                if(mac.Length!=12||mac=="000000000000")mac="";
                string g=Grupo(Campo(d,props[1]));if(g=="")g=Grupo(Campo(d,props[2]));
                var item=lista.FirstOrDefault(x=>(mac!=""&&x.Mac==mac)||(g!=""&&x.Grupo==g)||x.Id==d.Id);
                if(item==null){
                    item=new BateriaAccesorio{Id=g!=""?g:mac!=""?mac:d.Id,Nombre=string.IsNullOrWhiteSpace(d.Name)?"Accesorio Bluetooth":d.Name,Mac=mac,Grupo=g};
                    lista.Add(item);
                }
                if(le)item.Le=d.Id;if(item.Mac=="")item.Mac=mac;if(item.Grupo=="")item.Grupo=g;
            }
        }
        static void NivelesWindows(List<BateriaAccesorio> lista){
            uint n;
            if(CM_Get_Device_ID_List_SizeW(out n,null,256)!=0||n<2||n>8388608)return;
            var ids=new char[n];if(CM_Get_Device_ID_ListW(null,ids,n,256)!=0)return;
            var carga=new Clave("104EA319-6EE2-4701-BD47-8DDBF425BBE5",2);
            var grupo=new Clave("8C7ED206-3F8A-4827-B3AB-AE9E1FAEFC6C",2);
            foreach(string id in new string(ids).Split(new char[]{'\0'},StringSplitOptions.RemoveEmptyEntries)){
                uint d,t; if(CM_Locate_DevNodeW(out d,id,0)!=0)continue;
                var b=new byte[16];n=16;
                if(CM_Get_DevNode_PropertyW(d,ref carga,out t,b,ref n,0)!=0)continue;
                int valor=t==3&&n==1?b[0]:t==5&&n==2?BitConverter.ToUInt16(b,0):(t==6||t==7)&&n==4?BitConverter.ToInt32(b,0):-1;
                if(valor<0||valor>100)continue;
                n=16;string g="";
                if(CM_Get_DevNode_PropertyW(d,ref grupo,out t,b,ref n,0)==0&&n==16)g=Grupo(new Guid(b).ToString());
                var a=lista.FirstOrDefault(x=>g!=""&&x.Grupo==g)??lista.FirstOrDefault(x=>x.Mac!=""&&id.IndexOf(x.Mac,StringComparison.OrdinalIgnoreCase)>=0);
                if(a!=null)a.Porcentaje=Math.Min(valor,a.Porcentaje??100);
            }
        }
        static async Task NivelLE(BateriaAccesorio a){
            try{
                if(DeviceAccessInformation.CreateFromId(a.Le).CurrentStatus!=DeviceAccessStatus.Allowed)return;
                using(var d=await Esperar(BluetoothLEDevice.FromIdAsync(a.Le),3)){
                    if(d==null||d.ConnectionStatus!=BluetoothConnectionStatus.Connected)return;
                    var r=await Esperar(d.GetGattServicesForUuidAsync(ServicioBateria,BluetoothCacheMode.Cached),3);
                    if(r.Status!=GattCommunicationStatus.Success)return;
                    try{
                        foreach(var servicio in r.Services){
                            var cs=await Esperar(servicio.GetCharacteristicsForUuidAsync(NivelBateria,BluetoothCacheMode.Cached),3);
                            if(cs.Status!=GattCommunicationStatus.Success)continue;
                            foreach(var c in cs.Characteristics){
                                if((c.CharacteristicProperties&GattCharacteristicProperties.Read)==0)continue;
                                var l=await Esperar(c.ReadValueAsync(BluetoothCacheMode.Uncached),3);
                                if(l.Status!=GattCommunicationStatus.Success||l.Value==null||l.Value.Length!=1)continue;
                                using(var datos=DataReader.FromBuffer(l.Value)){byte p=datos.ReadByte();if(p<=100){a.Porcentaje=p;return;}}
                            }
                        }
                    }finally{foreach(var s in r.Services)s.Dispose();}
                }
            }catch(Exception){}
        }
        internal static async Task<List<BateriaAccesorio>> Leer(){
            var r=new List<BateriaAccesorio>();bool fallo=false;
            try{await Agregar(r,false);}catch(Exception){fallo=true;}
            try{await Agregar(r,true);}catch(Exception){fallo=true;}
            if(r.Count==0){if(fallo)throw new InvalidOperationException("Bluetooth no disponible");return r;}
            try{NivelesWindows(r);}catch(Exception){}
            await Task.WhenAll(r.Where(a=>a.Le!=null&&!a.Porcentaje.HasValue).Select(a=>NivelLE(a)));
            return r.OrderBy(a=>!a.Porcentaje.HasValue).ThenBy(a=>a.Nombre).ToList();
        }
    }
}
