using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Input;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.Collections.Generic;
using Forms=System.Windows.Forms;

namespace Bruma
{
    internal sealed class Motor : IDisposable
    {
        readonly Application app;
        readonly EventWaitHandle fin,abrir;
        readonly DispatcherTimer ciclo=new DispatcherTimer();
        readonly Multimedia medios=new Multimedia();
        Forms.NotifyIcon icono;
        Estudio estudio;
        Barra barra;
        RelojFlotante widget;
        Isla isla;
        NotasFlotantes notas;
        Compania mascota;
        internal readonly Hogar Gatos;
        internal readonly Jardin.Vida Visita;
        internal bool EscritorioSolicitado;
        internal readonly Jardin.FocusSession Focus=new Jardin.FocusSession();
        internal void PetChanged(){
            if(Prueba||EnVista||Activo==null)return;
            if(estudio!=null){
                var e=estudio.Editando;
                e.PositiveNotes=Activo.PositiveNotes;e.IdleSteps=Activo.IdleSteps;
                e.DesktopCount=Activo.DesktopCount;e.MusicDance=Activo.MusicDance;
                e.DanceStyle=Activo.DanceStyle;e.Teclea=Activo.Teclea;e.PetMinutes=Activo.PetMinutes;
            }
            GuardarActivo();
        }
        internal bool Gaming;
        internal readonly PriorityControls Priorities=new PriorityControls();
        internal Multimedia Media{get{return medios;}}
        internal void ModoJuego(bool activo){
            if(Prueba||EnVista)return;
            Gaming=activo;Widgets.Ahorro(activo);
            if(!activo)Priorities.Restore();
            ciclo.Interval=TimeSpan.FromMilliseconds(activo?500:230);
            if(mascota!=null)mascota.RitmoJuego();
        }
        internal Compania MascotaActiva{get{return !EnVista&&!Prueba?mascota:null;}}
        internal void IndicarActividad(bool activa){
            if(icono!=null)icono.Text=activa?"Bruma · Contador activo en el escritorio":"Bruma · Configuraciones";
        }
        readonly ArchivoNotas archivoNotas;
        bool notasOcultasAntes;
        internal bool NotasVisibles{get{return notas!=null && notas.IsVisible;}}
        internal void AlternarNotas(){
            if(cerrado || cambiando || EnVista || notas==null)return;
            if(notas.IsVisible){archivoNotas.Guardar();notas.Hide();}
            else{notas.Show();notas.Activate();D.Aparecer(notas.Vista);}
            if(barra!=null)barra.Ordenar();
        }
        bool cerrado,cambiando,leyendo;
        DateTime proxima;
        internal readonly Catalogo Catalogo;
        internal readonly bool Prueba;
        internal Perfil Activo {get;private set;}
        internal bool EnMarcha {get{return barra!=null || widget!=null || isla!=null || notas!=null || mascota!=null || Widgets.HayEscritorio;}}
        internal Motor(Application a,EventWaitHandle cierre,EventWaitHandle mostrar,bool prueba){
            Idioma.Iniciar(prueba);app=a;fin=cierre;abrir=mostrar;Prueba=prueba;
            Visita=new Jardin.Vida(prueba);
            Gatos=new Hogar(prueba?null:Path.Combine(Programa.Datos,"mochi.json"));
            archivoNotas=new ArchivoNotas(prueba?null:Path.Combine(Programa.Datos,"notas.json")){Avisar=Error};
            Catalogo=prueba?Catalogo.Nuevo(false):Catalogo.Leer();
            if(prueba){
                var demo=Perfil.Base();demo.Isla=false;demo.UltimaFicha=6;
                foreach(var w in demo.Modulos)w.Activo=true;
                Catalogo=Catalogo.Unico(demo);
            }
            ciclo.Interval=TimeSpan.FromMilliseconds(230);ciclo.Tick+=Pulso;
        }
        internal void Iniciar(bool sesion){
            app.ShutdownMode=ShutdownMode.OnExplicitShutdown;
            app.SessionEnding+=delegate{Dispose();};
            app.Exit+=delegate{Dispose();};
            ciclo.Start();
            if(sesion && !Prueba)Aplicar(Catalogo.Elegido);else Mostrar();
        }
        internal void Mostrar(){
            if(cerrado)return;
            if(EnVista){Cancelar();return;}
            if(estudio==null){
                estudio=new Estudio(this);
                app.MainWindow=estudio;
            }
            if(!estudio.IsVisible){
                estudio.Sincronizar();estudio.Show();
            }
            if(estudio.WindowState==WindowState.Minimized)estudio.WindowState=WindowState.Normal;
            estudio.Activate();
        }
        internal void MostrarFicha(int w){Mostrar();if(estudio!=null)estudio.Seleccionar(4+w);}
        internal void PosicionGato(Lugar ficha){
            if(estudio!=null&&(EnVista||estudio.IsVisible))estudio.Editando.Gato=ficha.Copiar();
            if(!EnVista)GuardarActivo();
        }
        internal void ActualizarPosicion(int w,Lugar ficha){
            if(estudio!=null&&EnVista)estudio.Editando.Modulos[w]=ficha.Copiar();
        }
        internal void Guardar(){if(!Prueba)Catalogo.Guardar();}
        internal void GuardarActivo(){
            if(Activo==null || cerrado || cambiando || EnVista)return;
            try {
                Catalogo.Reemplazar(Activo,true);Guardar();
                if(estudio!=null && estudio.IsVisible)estudio.CambioExterno();
            }catch(Exception ex){Error(ex);}
        }
        void PreferenciasModificadas(Preferencias p)
        {
            if(Activo==null || cambiando || cerrado || barra==null)return;
            Activo.Opciones=p.Copia();
            GuardarActivo();
        }
        internal static void Error(Exception ex){
            MessageBox.Show(ex.GetBaseException().Message,"Bruma",MessageBoxButton.OK,MessageBoxImage.Warning);
        }
        internal void AvisarBateria(string mensaje){
            if(icono!=null&&!EnVista&&!Prueba&&!cerrado)icono.ShowBalloonTip(8000,"Bruma · Batería baja",mensaje,Forms.ToolTipIcon.Warning);
        }
        void Bandeja(){
            if(icono!=null || Prueba)return;
            try{
                icono=new Forms.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Programa.Exe),Text="Bruma · Configuraciones"};
                var menu=new Forms.ContextMenuStrip();
                menu.Items.Add("Abrir Bruma",null,delegate{Mostrar();});
                var cuidar=menu.Items.Add("Cuidar mascota",null,delegate{if(MascotaActiva!=null)MascotaActiva.Mostrar(0);});
                var pausar=menu.Items.Add("Detener contador de escritorio",null,delegate{if(MascotaActiva!=null)MascotaActiva.Alternar();});
                var botonNotas=menu.Items.Add("Mostrar Notas",null,delegate{AlternarNotas();});
                var salirGaming=menu.Items.Add("Salir de Gaming",null,delegate{ModoJuego(false);if(estudio!=null)estudio.CambioCabecera();});
                menu.Opening+=delegate{
                    salirGaming.Visible=Gaming;
                    salirGaming.Text=Idioma.T("Salir de Gaming");
                    menu.Items[0].Text=Idioma.T("Abrir Bruma");
                    cuidar.Text=Idioma.T("Cuidar mascota");
                    pausar.Text=Idioma.T(EscritorioSolicitado?"Detener contador de escritorio":"Contar también en el escritorio");
                    menu.Items[menu.Items.Count-1].Text=Idioma.T("Restaurar Windows y salir");
                    cuidar.Visible=MascotaActiva!=null;
                    pausar.Visible=MascotaActiva!=null&&(EscritorioSolicitado||MascotaActiva.IsVisible);
                    botonNotas.Visible=notas!=null && !EnVista;
                    botonNotas.Text=Idioma.T(NotasVisibles?"Ocultar Notas":"Mostrar Notas");
                };
                menu.Items.Add("Restaurar Windows y salir",null,delegate{Salir();});
                icono.ContextMenuStrip=menu;
                icono.MouseClick+=delegate(object sender,Forms.MouseEventArgs e){if(e.Button==Forms.MouseButtons.Left)Mostrar();};
                icono.Visible=true;IndicarActividad(mascota!=null&&mascota.Global);
            }catch(Exception){if(icono!=null){icono.Dispose();icono=null;}}
        }
        internal bool EnVista {get;private set;}
        internal Confirmacion Aviso;
        Perfil anterior;
        DatosIsla relojAnterior;
        internal void AbrirBandeja(){
            if(EnVista)return;
            if(barra!=null)barra.BandejaDesdeIsla();else Win.Tecla(0x42);
        }
        void Realizar(Perfil p,DatosIsla seguir){
            cambiando=true;
            try{
                p.Validar();
                EscritorioSolicitado=p.Mascota&&p.DesktopCount&&!Prueba&&!EnVista;
                if(!p.Mascota&&!EnVista)Focus.Stop();
                if(mascota!=null){mascota.Close();mascota=null;}
                if(notas!=null){var vieja=notas;notas=null;vieja.Terminar();}
                if(p.Notas)notas=new NotasFlotantes(this,p,archivoNotas);
                if(isla!=null){
                    isla.Atajo(false);
                    if(!p.Isla){var i=isla;isla=null;i.Close();}
                }
                if(barra!=null && (!p.Barra || barra.Superpuesta!=EnVista)){var b=barra;barra=null;b.Close();}
                if(!p.Widget && widget!=null){var r=widget;widget=null;r.Close();}
                Activo=p;Widgets.Configurar(this,p);
                if(widget!=null)widget.Atajo(!p.Barra && !Prueba);
                if(p.Barra){
                    if(barra==null){
                        var nueva=new Barra(EnVista?null:new Relevo(),fin,Prueba);
                        nueva.Superpuesta=EnVista;
                        if(EnVista){
                            nueva.IsHitTestVisible=false;nueva.ShowActivated=false;
                            nueva.Background=D.B("141A22");
                        }
                        barra=nueva;
                        nueva.Centro=Mostrar;
                        nueva.CambiarNotas=AlternarNotas;
                        nueva.VerNotas=delegate{return NotasVisibles;};
                        nueva.Cambios=PreferenciasModificadas;
                        nueva.musica.Fuente=medios;
                        nueva.Closed+=delegate{
                            if(barra==nueva){
                                barra=null;
                                if(!cerrado && !cambiando)app.Dispatcher.BeginInvoke(new Action(Salir));
                            }
                        };
                        nueva.Configurar(p);
                        nueva.Show();
                    }else barra.Configurar(p);
                }
                if(p.Widget){
                    if(widget==null)widget=new RelojFlotante(this);
                    widget.Configurar(p);if(EnVista)widget.Topmost=true;
                    if(!widget.IsVisible)widget.Show();
                    widget.Atajo(!p.Barra && !Prueba);
                }
                if(p.Isla){
                    if(isla==null){
                        var nuevaIsla=new Isla(this);isla=nuevaIsla;
                        nuevaIsla.Closed+=delegate{
                            if(isla==nuevaIsla){
                                isla=null;
                                if(!cerrado && !cambiando)app.Dispatcher.BeginInvoke(new Action(Salir));
                            }
                        };
                    }
                    Func<Tiempo> lectura=null;
                    if(p.Barra && p.Clima)lectura=delegate{return barra==null?null:barra.ClimaActual;};
                    isla.Preparar(p,medios,lectura);
                    if(!isla.IsVisible)isla.Show();
                    isla.Atajo(!p.Barra && !p.Widget && !Prueba);
                }
                if(isla!=null && seguir!=null){
                    var datos=isla.Vista.A;
                    if(seguir.Config.SegundosFoco==p.SegundosFoco)datos.Foco=seguir.Foco.Copia();
                    if(seguir.Config.ModoIsla==p.ModoIsla)datos.Modo=seguir.Modo;
                    datos.Pausa=seguir.Pausa;datos.Compacto=seguir.Compacto;datos.Pista=seguir.Pista;datos.Mes=seguir.Mes;
                }
                if(notas!=null){
                    notas.Show();notas.Atajo(!p.Barra && !p.Widget && !p.Isla && !Prueba && !EnVista);
                }
                if(p.Mascota){
                    
                    mascota=new Compania(this,p,EnVista||Prueba?Gatos.Ensayo():Gatos);
                    var presente=mascota;
                    presente.Closed+=delegate{
                        if(mascota!=presente||cambiando||cerrado)return;
                        mascota=null;
                        if(EnVista)app.Dispatcher.BeginInvoke(new Action(Cancelar));
                        else if(Activo!=null){Activo.Mascota=false;GuardarActivo();if(!EnMarcha)Mostrar();}
                    };
                    presente.Show();
                }
                if(barra!=null && barra.IsLoaded)barra.Ordenar();
                proxima=DateTime.MinValue;
            }finally{cambiando=false;}
        }
        internal void Aplicar(Perfil perfil){
            if(Prueba || cerrado || cambiando)return;
            try{
                if(!perfil.Alguno){Mostrar();return;}
                Directory.CreateDirectory(Programa.Datos);
                Realizar(perfil.Copiar(),null);Bandeja();
                if(estudio!=null)estudio.Hide();
            }catch(Exception ex){Desactivar();Error(ex);Mostrar();}
        }
        internal void Probar(Perfil p){
            if(EnVista || cambiando || cerrado)return;
            if(notas!=null)notas.GuardarApariencia();
            anterior=Activo==null?null:Activo.Copiar();
            notasOcultasAntes=notas!=null && !notas.IsVisible;
            relojAnterior=isla==null?null:isla.Vista.A;
            EnVista=true;
            try{
                if(p.Notas)archivoNotas.Probar();
                if(estudio!=null)estudio.Hide();
                Realizar(p.Copiar(),relojAnterior);
                Aviso=new Confirmacion(this);Aviso.Show();Aviso.Activate();
            }catch(Exception ex){Cancelar();Error(ex);}
        }
        void FinAviso(){
            EnVista=false;var a=Aviso;Aviso=null;
            if(a!=null){a.Terminada=true;a.Close();}
        }
        internal void Cancelar(){
            if(!EnVista)return;
            archivoNotas.Cancelar();
            FinAviso();
            try{
                if(anterior==null)Desactivar();else Realizar(anterior.Copiar(),relojAnterior);
                if(notasOcultasAntes && NotasVisibles)AlternarNotas();
            }catch(Exception ex){Desactivar();Error(ex);}
            anterior=null;relojAnterior=null;
            if(estudio==null)Mostrar();else{estudio.Show();estudio.Activate();}
        }
        internal void Confirmar(){
            if(!EnVista || Prueba || cerrado || Activo==null)return;
            var nuevo=Activo.Copiar();
            bool login=Aviso!=null && Aviso.ApplyLogin;
            var tiempo=isla==null?null:isla.Vista.A;
            FinAviso();
            try{
                Directory.CreateDirectory(Programa.Datos);
                Realizar(nuevo,tiempo);
                bool updateLogin=login && nuevo.Alguno;
                var copia=Catalogo.Unico(nuevo);copia.Guardar();
                archivoNotas.Confirmar();
                Catalogo.Reemplazar(nuevo,true);anterior=null;relojAnterior=null;
                if(updateLogin)InicioSesion.Set(nuevo.SignIn==true);
                if(nuevo.Alguno)Bandeja();else{Desactivar();Mostrar();}
            }catch(Exception ex){EnVista=true;Cancelar();Error(ex);}
        }
        async void Pulso(object o,EventArgs e)
        {
            if(cerrado)return;
            if(fin.WaitOne(0)){Salir();return;}
            if(abrir.WaitOne(0))Mostrar();
            if(widget!=null)widget.Hora(DateTime.Now);
            if(Prueba || Activo==null || leyendo || DateTime.UtcNow<proxima)return;
            bool escuchar=Activo.Barra && Activo.Musica || Activo.Widget && !Activo.SoloHora || Activo.Isla;
            var pet=MascotaActiva;
            bool dance=pet!=null&&Activo.MusicDance&&pet.IsVisible;
            if(!escuchar&&!dance)return;
            leyendo=true;
            proxima=DateTime.UtcNow.AddMilliseconds(Gaming?2600:630);
            try{
                medios.Lado=Math.Max(isla==null?80:180,widget==null?0:widget.Pixeles);
                if(dance){
                    bool playing=await Task.Run(()=>medios.MusicPlaying());
                    if(!cerrado&&pet==MascotaActiva)pet.OnMusic(playing);
                }
                if(!escuchar||cerrado||Activo==null)return;
                var pista=await Task.Run(()=>medios.Leer());
                if(cerrado || Activo==null)return;
                if(barra!=null && Activo.Musica)barra.Cancion(pista);
                if(widget!=null)widget.Cancion(pista);
                if(isla!=null)isla.Vista.Recibir(pista);
            }catch(Exception){
                if(pet!=null&&pet==MascotaActiva)pet.OnMusic(false);
                proxima=DateTime.UtcNow.AddSeconds(3);
                if(!cerrado && widget!=null)widget.Cancion(null);
                if(!cerrado && isla!=null)isla.Vista.Recibir(null);
            }finally{leyendo=false;}
        }
        void Desactivar(){
            if(!EnVista)EscritorioSolicitado=false;
            Widgets.Detener();Activo=null;
            if(mascota!=null){mascota.Close();mascota=null;}
            var n=notas;notas=null;if(n!=null)n.Terminar();
            var b=barra;barra=null;
            var r=widget;widget=null;
            var i=isla;isla=null;if(i!=null)i.Close();
            try{if(b!=null)b.CerrarConRespaldo();}finally{if(r!=null)r.Close();}
        }
        internal void Salir(){
            if(cerrado)return;
            Dispose();app.Shutdown();
        }
        internal void CerrarPanel(){
            if(EnMarcha||Widgets.HayEscritorio){Bandeja();estudio.Hide();}
            else app.Dispatcher.BeginInvoke(new Action(Salir));
        }
        public void Dispose(){
            if(cerrado)return;
            if(notas!=null)notas.GuardarApariencia();
            cerrado=true;Priorities.Restore();ciclo.Stop();FinAviso();
            if(estudio!=null)estudio.Saliendo=true;
            if(icono!=null){icono.Visible=false;icono.Dispose();icono=null;}
            try{Desactivar();}finally{archivoNotas.Dispose();}
        }
    }

    internal sealed partial class Barra
    {
        internal Action Centro;
        internal Action<Preferencias> Cambios;
        Perfil estilo;
        internal Tiempo ClimaActual {get{return clima.Lectura;}}
        internal void Configurar(Perfil p)
        {
            estilo=p;
            var pines=prefs.Pines;
            prefs=p.Opciones.Copia();
            prefs.Pines=pines??new List<string>();
            prefs.Guardado=Cambios;
            var baseColor=D.C(p.ColorReal);
            var arriba=System.Windows.Media.Color.FromRgb((byte)Math.Min(255,baseColor.R+5),(byte)Math.Min(255,baseColor.G+5),(byte)Math.Min(255,baseColor.B+6));
            fondo.Background=new System.Windows.Media.LinearGradientBrush(arriba,baseColor,90){Opacity=p.Opacidad/100.0};
            clima.Habilitar(p.Clima);
            if(!p.Musica)musica.Poner(null,true);
            if(IsLoaded){
                CerrarClima();OcultarVistas();MostrarHora(DateTime.Now);RefrescarSistema(true);
                tolerar=reloj.Elapsed.TotalSeconds+2.2;Medir();Deslizar(false,reloj.Elapsed.TotalSeconds);
            }
        }
        internal void Cancion(Pista p)
        {
            if(fin)return;
            bool hay=musica.Actual!=null;
            musica.Poner(p,false);
            if(hay!=(musica.Actual!=null))Ordenar();
        }
        internal void CerrarConRespaldo(){
            try{Close();}finally{if(relevo!=null)relevo.Dispose();}
        }
    }
}
