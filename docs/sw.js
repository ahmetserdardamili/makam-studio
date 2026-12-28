"use strict";
// Site bir kez açıldıktan sonra internetsiz de çalışsın diye dosyaları saklar.
// SURUM ve V değerlerini nota_hazirla.py yazar; elle değiştirme.
const V="11",SURUM="d63e6247fb65";
const SITE="makam-site-"+SURUM,MOTOR="makam-motor";
const FILES=["./","studio.css?v="+V,"studio.js?v="+V,"isleyici.js?v="+V,"nota.html?v="+V,"metronom.html?v="+V,"manifest.webmanifest","logo.png","simge-180.png","simge-192.png"];
addEventListener("install",e=>e.waitUntil(caches.open(SITE).then(c=>c.addAll(FILES.map(f=>new Request(f,{cache:"reload"}))))));
addEventListener("activate",e=>e.waitUntil((async()=>{for(const k of await caches.keys())if(k.startsWith("makam-site-")&&k!==SITE)await caches.delete(k);await clients.claim();})()));
const HOME=new URL("./",location).pathname;
// Ana sayfada önce internet denenir; yanıt gecikirse saklanan sayfa açılır.
async function home(req){const saved=await caches.open(SITE).then(c=>c.match("./"));if(!saved)return fetch(req);
 return Promise.race([fetch(req).then(r=>r.ok?r:saved,()=>saved),new Promise(ok=>setTimeout(ok,3000,saved))]);}
async function site(req){return await caches.open(SITE).then(c=>c.match(req))||fetch(req);}
// Ses motorunun adresleri sabit sürümlüdür; bir kez inince internet gerekmez.
async function motor(req,e){const c=await caches.open(MOTOR).catch(()=>null),old=await c?.match(req.url);if(old)return old;
 const r=await fetch(req);if(c&&r.ok&&r.type==="cors")e.waitUntil(c.put(req.url,r.clone()).catch(()=>{}));return r;}
addEventListener("fetch",e=>{const u=new URL(e.request.url);if(e.request.method!=="GET")return;
 if(u.hostname==="cdn.jsdelivr.net"||u.hostname==="unpkg.com")e.respondWith(motor(e.request,e));
 else if(u.origin===location.origin)e.respondWith(u.pathname===HOME||u.pathname===HOME+"index.html"?home(e.request):site(e.request));});
