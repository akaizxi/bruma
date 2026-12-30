// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
#if STEAMWORKS
using Steamworks;
#endif
namespace Bruma.Jardin{
 internal sealed class LogrosSteam:IDisposable{
    internal string Estado="Logros locales";
#if STEAMWORKS
    // La edición Steam se construye con Steamworks.NET y la constante
    // SteamConfig.AppId del proyecto propietario. No se usa un ID de ejemplo.
    bool activo;
    Callback<UserStatsStored_t> confirmado;
    readonly HashSet<string> enSteam=new HashSet<string>();
    readonly List<string> lote=new List<string>();
    DateTime revisar=DateTime.MinValue;
    internal void Iniciar(){
        try{
            if(SteamConfig.AppId==0||!SteamAPI.Init())return;
            if(SteamUtils.GetAppID().m_AppId!=SteamConfig.AppId){SteamAPI.Shutdown();return;}
            activo=true;confirmado=Callback<UserStatsStored_t>.Create(Respuesta);
            Estado="Steam conectado";
        }catch{Dispose();}
    }
    void Respuesta(UserStatsStored_t e){
        if(e.m_nGameID!=SteamConfig.AppId)return;
        if(e.m_eResult==EResult.k_EResultOK){
            foreach(var x in lote)enSteam.Add(x);
            Estado="Logros en Steam";
        }else Estado="Pendiente de sincronizar";
        lote.Clear();
    }
    internal void Paso(List<string> locales){
        if(!activo)return;
        try{
            SteamAPI.RunCallbacks();
            if(DateTime.UtcNow<revisar)return;
            revisar=DateTime.UtcNow.AddSeconds(15);
            if(lote.Count!=0){SteamUserStats.StoreStats();return;}
            foreach(string id in Hogar.Id){
                if(!locales.Contains(id)||enSteam.Contains(id))continue;
                bool ya;
                if(!SteamUserStats.GetAchievement(id,out ya)){Estado="Steam pendiente";continue;}
                if(ya){enSteam.Add(id);continue;}
                if(SteamUserStats.SetAchievement(id))lote.Add(id);
            }
            if(lote.Count>0){Estado="Pendiente de sincronizar";SteamUserStats.StoreStats();}
        }catch{Dispose();}
    }
    public void Dispose(){
        try{if(confirmado!=null)confirmado.Dispose();if(activo)SteamAPI.Shutdown();}catch{}
        activo=false;Estado="Logros locales";
    }
#else
    internal void Iniciar(){}
    internal void Paso(List<string> locales){}
    public void Dispose(){}
#endif
 }
}