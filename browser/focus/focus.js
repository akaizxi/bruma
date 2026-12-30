// SPDX-License-Identifier: GPL-3.0-only
// Los datos de navegación se quedan en esta función. El único mensaje es 1, 2, 3 o 4.
const grupos=[[],["instagram.com","tiktok.com","facebook.com","x.com","twitter.com","reddit.com","threads.com","threads.net"],["youtube.com","youtu.be"],["netflix.com","twitch.tv","disneyplus.com","primevideo.com","max.com"],["discord.com","discord.gg"]];
function grupo(url) {
  try {
    const u = new URL(url);
    if (u.protocol !== "https:") return -1;
    const nombre = u.hostname.toLowerCase().replace(/\.$/, "");
    return grupos.findIndex(lista => lista.some(d => nombre === d || nombre.endsWith("." + d)));
  } catch { return -1; }
}
let anterior, puerto, espera, reintento, serie=0, evitarHasta=0, consulta=0;
function soltar() {
  clearTimeout(espera);
  clearTimeout(reintento);
  if (puerto) { const p=puerto; puerto=null; p.disconnect(); }
}
function revisar() {
  ++serie;
  soltar();
  espera=setTimeout(()=>detectar(serie),250);
}
async function detectar(id) {
  try {
    const w=await chrome.windows.getLastFocused();
    if (id!==serie || !w.focused || w.incognito || w.type!=="normal") return;
    const [t]=await chrome.tabs.query({windowId:w.id, active:true});
    if (id!==serie || !t || t.incognito || t.pinned || t.pendingUrl) return;
    anterior=t.id;
    const g=grupo(t.url);
    if (g<1 || Date.now()<evitarHasta) return;
    const p=chrome.runtime.connectNative("com.bruma.focus");
    puerto=p;
    p.onDisconnect.addListener(()=>{void chrome.runtime.lastError;if(puerto===p)puerto=null;});
    function preguntar(){
      if (id===serie && p===puerto) { consulta=Date.now(); p.postMessage(g); }
    }
    p.onMessage.addListener(async accion=>{
      if(id!==serie || p!==puerto)return;
      if(accion===0){reintento=setTimeout(preguntar,3200);return;}
      if(accion!==2){soltar();return;}
      try {
        const [ahora, ventana]=await Promise.all([chrome.tabs.get(t.id),chrome.windows.get(w.id)]);
        if(id!==serie || p!==puerto || !ventana.focused || ventana.incognito ||
           Date.now()-consulta>3100 || !ahora.active || ahora.incognito || ahora.pinned || ahora.pendingUrl ||
           ahora.windowId!==w.id || ahora.url!==t.url || grupo(ahora.url)!==g)return;
        evitarHasta=Date.now()+1200;
        await chrome.tabs.remove(t.id);
      } catch { /* Ya se cambió o cerró la pestaña. */ }
      finally { if(id===serie)soltar(); }
    });
    preguntar();
  } catch { if(id===serie)soltar(); }
}
chrome.tabs.onActivated.addListener(revisar);
chrome.tabs.onUpdated.addListener((id,cambio,tab)=>{
  if(tab.active && (cambio.url!==undefined || cambio.pinned!==undefined || cambio.status==="loading" || (cambio.status==="complete" && (!puerto || id!==anterior))))revisar();
});
chrome.tabs.onRemoved.addListener(id=>{if(id===anterior){++serie;soltar();}});
chrome.windows.onFocusChanged.addListener(revisar);
chrome.runtime.onInstalled.addListener(revisar);
chrome.runtime.onStartup.addListener(revisar);
