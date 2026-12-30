// SPDX-License-Identifier: GPL-3.0-only
// Solo se conservan cuatro sumas. Nunca se envían encabezados ni direcciones.
function categoria(t, mime, adjunto) {
  if (adjunto || /^(application\/(octet-stream|x-msdownload|zip|gzip|x-rar|x-7z|x-bittorrent))/.test(mime)) return 1;
  if (t === "media" || /^(audio|video)\/|^application\/(ogg|vnd.apple.mpegurl|dash\+xml)/.test(mime)) return 0;
  if (t === "image" || mime.startsWith("image/")) return 2;
  if (/^(text\/|application\/(pdf|json|javascript|x-javascript|xml|msword|vnd.openxmlformats))/.test(mime) ||
       ["main_frame","sub_frame","stylesheet","script","font"].includes(t)) return 3;
  return -1;
}
function leer(r) {
  if(r.incognito || r.fromCache || r.method==="HEAD" || r.statusCode<200 || r.statusCode>=300 || !r.responseHeaders) return;
  let n=0, mime="", adjunto=false;
  for(const h of r.responseHeaders){
    const k=h.name.toLowerCase();
    if(k==="content-length")n=Number(h.value);
    if(k==="content-type")mime=String(h.value).toLowerCase();
    if(k==="content-disposition")adjunto=/^\s*attachment/i.test(h.value);
  }
  if(!Number.isSafeInteger(n)||n<=0||n>1e12)return;
  const i=categoria(r.type,mime,adjunto);
  if(i>=0)return [i,n];
}
function hoy(){const d=new Date();return [d.getFullYear(),String(d.getMonth()+1).padStart(2,"0"),String(d.getDate()).padStart(2,"0")].join("-");}
let dia=hoy(), totales=[0,0,0,0], tarea, ocupado=false, ultimo=0;
const listo=chrome.storage.local.get("pendiente").then(({pendiente})=>{
  if (pendiente && pendiente.dia===dia) totales=totales.map((n,i)=>n+pendiente.bytes[i]);
});
function rotar(){if(hoy()!==dia){dia=hoy();totales=[0,0,0,0];}}
async function enviar(){
  await listo;rotar();if(ocupado||!totales.some(Boolean))return;
  ocupado=true;ultimo=Date.now();
  const lote={dia,bytes:totales.slice()};
  try {
    const respuesta=await chrome.runtime.sendNativeMessage("com.bruma.consumo",lote);
    if(respuesta && respuesta.ok && dia===lote.dia)totales=totales.map((n,i)=>Math.max(0,n-lote.bytes[i]));
  }catch(e){/* Conector pendiente de vincular. Se reintenta en el siguiente ciclo. */}
  finally{
    ocupado=false;
    await chrome.storage.local.set({pendiente:{dia,bytes:totales.slice()}});
  }
}
chrome.webRequest.onCompleted.addListener(r=>{
  const dato=leer(r);if(!dato)return;
  rotar();totales[dato[0]]+=dato[1];
  if(!tarea)tarea=setTimeout(()=>{tarea=null;enviar();},Math.max(3000,15000-(Date.now()-ultimo)));
},{urls:["https://*/*","http://*/*"],types:["media","image","main_frame","sub_frame","script","stylesheet","font","xmlhttprequest","other"]},["responseHeaders"]);
chrome.alarms.onAlarm.addListener(a=>{if(a.name==="bruma")enviar();});
chrome.alarms.create("bruma",{periodInMinutes:1});
