"use strict";
const RATE=48000,$=id=>document.getElementById(id),all=(q,r=document)=>[...r.querySelectorAll(q)];
// Android uygulamasında aynı sayfa çalışır; APP dosya kaydetme ve ekran için Android köprüsüdür.
const IOS=/iPhone|iPad|iPod/.test(navigator.userAgent)||/Mac/.test(navigator.userAgent)&&navigator.maxTouchPoints>1,TEL=!window.MakamAndroid&&(IOS||/Android/.test(navigator.userAgent));
const SURUM=new URL(document.currentScript.src).search,KURULU=navigator.standalone||matchMedia("(display-mode:standalone)").matches;
const APP=window.MakamAndroid||null,WHERE=APP||TEL&&KURULU?"telefonda":"tarayıcıda";
// Uzun kayıt telefonun belleğini doldurur; sınır belleğe göre konur (4 GB ve altı 15, üstü 30 dakika).
const LIMIT=!APP&&!TEL?3600:IOS?900:(navigator.deviceMemory||2)>4?1800:900;
const METHODS=[
 {key:"hafif",name:"Hafif temizlik",note:"Sesin tonunu değiştirmez",o:{engine:"gentle",click:42,crackle:0,nr:8,floor:-45,band:0,cut:0,profil:"degisken"}},
 {key:"nazik",name:"Nazik müzik",note:"Müziği koruyarak gürültüyü azaltır",o:{engine:"music",click:40,crackle:15,nr:12,floor:-45,band:0,cut:0,profil:"sessiz"}},
 {key:"dengeli",name:"Dengeli cızırtı",note:"Belirgin cızırtı için",o:{engine:"music",click:50,crackle:25,nr:18,floor:-38,band:2000,cut:0,profil:"degisken"}},
 {key:"guclu",name:"Klasik güçlü",note:"Çok gürültülü kayıtlar; tizleri keser",o:{engine:"classic",click:72,crackle:0,nr:24,floor:-32,band:0,cut:7000,profil:"sessiz"}},
 {key:"ozel",name:"Özel",note:"İnce ayardaki değerler"}
];
const REST={rumble:0,hum:false,declip:false,protect:true};
let tracks=[],selected=null,page="kayitlar",method=METHODS[0],custom={...METHODS[0].o,...REST,engine:"classic"},busy=false,current="a";
const time=s=>{s=Math.max(0,Math.floor(s||0));return String(Math.floor(s/60)).padStart(2,"0")+":"+String(s%60).padStart(2,"0");};
const dB=v=>(Math.abs(v)<.05?0:v).toLocaleString("tr-TR",{minimumFractionDigits:1,maximumFractionDigits:1})+" dB";
const say=t=>{$("durum").textContent=t;document.body.classList.toggle("bosta",t==="Hazır"||t==="Analiz hazır");};
const byId=id=>tracks.find(t=>t.id===id);

// ---------- Ses işleyicisi ----------
let worker=null,seq=0,pending=null,stopped=false;
function startWorker(){worker=new Worker("isleyici.js"+SURUM);
 worker.onmessage=({data:d})=>{const p=pending;if(!p||d.id!==p.id)return;
  if(d.type==="progress"){if(d.text)p.text=d.text;say(p.text);$("ilerleme").value=p.from+(p.to-p.from)*d.value/100;return;}
  pending=null;d.type==="done"?p.resolve(d.result):p.reject(Error(d.message));};
 worker.onerror=e=>{const p=pending;pending=null;worker.terminate();worker=null;p?.reject(Error("Ses işleyicisi durdu. Yeniden dene."+(e.message?" ("+e.message+")":"")));};}
function call(op,data,from=0,to=100){if(stopped)return Promise.reject(new Cancelled());if(!worker)startWorker();return new Promise((resolve,reject)=>{const id=++seq;pending={id,resolve,reject,from,to,text:"Hazırlanıyor…"};
 const move=[data.pcm,data.source].filter(Boolean).map(x=>x.buffer);worker.postMessage({id,op,...data},[...new Set(move)]);});}
class Cancelled extends Error{}
async function work(text,fn){if(busy)return;busy=true;stopped=false;say(text);$("ilerleme").value=0;$("ilerleme").hidden=$("iptal").hidden=false;refresh();
 try{return await fn();}catch(e){say(e instanceof Cancelled?"İptal edildi":e.message);}
 finally{busy=false;$("ilerleme").hidden=$("iptal").hidden=true;refresh();}}
const cancel=()=>{if(!busy)return;stopped=true;const p=pending;pending=null;worker?.terminate();worker=null;p?.reject(new Cancelled());};$("iptal").onclick=cancel;

// ---------- Kayıtlar ----------
function wavBlob(pcm){const h=new DataView(new ArrayBuffer(44)),t=(a,s)=>{for(let i=0;i<4;i++)h.setUint8(a+i,s.charCodeAt(i));},n=pcm.byteLength;
 t(0,"RIFF");h.setUint32(4,36+n,true);t(8,"WAVE");t(12,"fmt ");h.setUint32(16,16,true);h.setUint16(20,1,true);h.setUint16(22,2,true);h.setUint32(24,RATE,true);h.setUint32(28,RATE*4,true);h.setUint16(32,4,true);h.setUint16(34,16,true);t(36,"data");h.setUint32(40,n,true);
 return new Blob([h,pcm],{type:"audio/wav"});}
const pcmOf=async(blob,from=0,to=Infinity)=>new Int16Array(await blob.slice(44+from*4,Math.min(blob.size,44+to*4)).arrayBuffer());
const urls=new WeakMap(),urlOf=b=>{let u=urls.get(b);if(!u)urls.set(b,u=URL.createObjectURL(b));return u;};
const DB=new Promise(res=>{try{const r=indexedDB.open("makam-studio-web",1);r.onupgradeneeded=()=>r.result.createObjectStore("kayitlar",{keyPath:"id"});r.onsuccess=()=>res(r.result);r.onerror=()=>res(null);}catch{res(null);}});
async function store(mode,fn){const db=await DB;if(!db)throw Error("Tarayıcı deposu kapalı");return new Promise((res,rej)=>{const t=db.transaction("kayitlar",mode,{durability:"strict"}),q=fn(t.objectStore("kayitlar"));t.oncomplete=()=>res(q.result);t.onerror=t.onabort=()=>rej(t.error||Error("Depo hatası"));});}
// Saklanan kaydın sesi bellekte değil depoda tutulur; uzun kayıtlarda telefonun belleği dolmaz.
async function add(t){t.id=crypto.randomUUID();t.time=Date.now();let kept=true;
 try{await store("readwrite",s=>s.put(t));navigator.storage?.persist?.();}catch{kept=false;t.unsaved=true;}
 if(kept)try{const s=await store("readonly",s=>s.get(t.id));t.blob=s.blob;if(t.diff)t.diff=s.diff;}catch{}
 tracks.push(t);select(t);return kept;}
const base=t=>t&&t.kind==="Temizlenmiş"&&byId(t.parent)||t;
const sourceName=t=>!t||t.kind==="Orijinal"?"Orijinal":"Kaynak";
const result=t=>!t?null:t.kind==="Temizlenmiş"&&byId(t.parent)?t:tracks.filter(x=>x.parent===t.id&&x.kind==="Temizlenmiş").at(-1)||null;
function select(t){selected=t;refresh();}
async function openFiles(files,after){files=[...files];if(!files.length)return;let last,lost=0;
 await work("Kayıt açılıyor…",async()=>{for(const [i,f] of files.entries()){const r=await call("open",{file:f,limit:LIMIT},100*i/files.length,100*(i+1)/files.length);
  const kept=await add(last={name:f.name.replace(/\.[^.]+$/,""),kind:"Orijinal",seconds:r.info.seconds,info:r.info,blob:wavBlob(r.pcm)});if(!kept)lost++;}say(lost?"Açıldı, ama "+WHERE+" saklanamadı. Kapatmadan dışa aktar.":"Hazır");});
 if(last)go(after||(page==="indir"?"kayitlar":page));}
$("dosya").onchange=e=>{openFiles(e.target.files);e.target.value="";};
$("ac").onclick=$("ac2").onclick=$("bos").onclick=()=>{if(!busy)$("dosya").click();};
$("sil").onclick=async()=>{const t=selected;if(!t||busy)return;const kids=tracks.filter(x=>x.parent===t.id&&x.kind==="Temizlenmiş").length;
 if(!confirm("“"+t.name+"” bu "+WHERE+"n silinsin mi?"+(kids?" Temizlenmiş sürümleri kalır.":"")))return;
 if(await DB)try{await store("readwrite",s=>s.delete(t.id));}catch{say("Silinemedi. Yeniden dene.");return;}
 player.unload();tracks=tracks.filter(x=>x!==t);if(selected===t)selected=tracks.at(-1)||null;say("Silindi");refresh();};

// ---------- Çalar ----------
// iPhone ses düzeyini koddan değiştirtmez; eşit ses için kaydın kısılmış kopyası çalınır.
const FIXED=(()=>{const a=new Audio();a.volume=.5;return IOS||a.volume!==.5;})(),quiet=new WeakMap();
async function softer(b,gain){const old=quiet.get(b);if(old?.gain===gain)return old.blob;const parts=[],step=RATE*20,n=(b.size-44)/4;
 for(let i=0;i<n;i+=step){const p=await pcmOf(b,i,i+step);for(let k=0;k<p.length;k++)p[k]=Math.round(p[k]*gain);parts.push(p);}
 const blob=new Blob([b.slice(0,44),...parts],{type:"audio/wav"});if(old)URL.revokeObjectURL(urls.get(old.blob));quiet.set(b,{gain,blob});return blob;}
const player={els:[new Audio(),new Audio()],i:0,blob:null,gain:1,loop:false,ticket:0,
 get el(){return this.els[this.i];},
 volume(){return Math.min(1,$("ses").value/100*this.gain);},
 async load(blob,gain=1){if(FIXED&&gain<.995){const my=++this.ticket;blob=await softer(blob,gain);if(my!==this.ticket)return;gain=1;}this.gain=gain;if(blob===this.blob){this.el.volume=this.volume();return;}
  const old=this.el,next=this.els[1-this.i],my=++this.ticket,at=old.src?old.currentTime:0,url=urlOf(blob);
  next.src=url;next.playbackRate=+$("hiz").value;next.volume=0;next.load();await new Promise(r=>{next.onloadedmetadata=next.onerror=r;if(IOS)setTimeout(r,4000);});if(my!==this.ticket)return;
  const playing=!old.paused;const seek=t=>new Promise(r=>{next.onseeked=r;next.currentTime=Math.min(t,Math.max(0,next.duration-.02));setTimeout(r,1500);});
  if(playing||at>0)await seek(playing?old.currentTime+.03:at);if(my!==this.ticket)return;
  if(playing){try{await next.play();}catch{}}
  if(my!==this.ticket){next.pause();return;}
  this.i=1-this.i;this.blob=blob;next.volume=this.volume();old.pause();tick();},
 unload(){this.ticket++;for(const e of this.els){e.pause();e.removeAttribute("src");e.load();}this.blob=null;}
};
for(const e of player.els){e.preload="auto";e.onended=()=>{if(e!==player.el)return;if(player.loop){e.currentTime=0;e.play();}tick();};e.onplay=e.onpause=()=>tick();}
// iPhone, sesi yalnızca dokunuşla açılan çalarda başlatır; ilk dokunuşta iki çalar da açılır.
if(IOS)addEventListener("click",()=>{for(const e of player.els)if(e.paused&&!(e.currentTime>0))e.load();},{once:true,capture:true});
const web={id:null,time:0,duration:0,playing:false,ready:false,wanted:null};
const onNota=()=>page==="nota";
function transport(a,v){
 if(onNota()){if(web.id)$("notaCerceve").contentWindow.studioTransport(a,v);return;}
 const e=player.el;if(!player.blob)return;
 if(a==="toggle")e.paused?e.play():e.pause();else if(a==="stop"){e.pause();e.currentTime=0;}else if(a==="seek")e.currentTime=v;else if(a==="back")e.currentTime=Math.max(0,e.currentTime-5);else if(a==="forward")e.currentTime=Math.min(e.duration||0,e.currentTime+5);
 tick();}
$("cal").onclick=()=>transport("toggle");$("dur").onclick=()=>transport("stop");$("geri").onclick=()=>transport("back");$("ileri").onclick=()=>transport("forward");
$("tekrar").onclick=()=>{player.loop=!player.loop;$("tekrar").setAttribute("aria-pressed",player.loop);if(onNota())transport("repeat",player.loop?1:0);};
$("hiz").onchange=()=>{for(const e of player.els)e.playbackRate=+$("hiz").value;if(onNota())transport("speed",+$("hiz").value);};
$("ses").oninput=()=>{player.el.volume=player.volume();if(onNota())transport("volume",$("ses").value/100);};
let awake=false,dragging=false,metro=false;$("konum").oninput=()=>{dragging=true;};$("konum").onchange=()=>{dragging=false;const d=onNota()?web.duration:player.el.duration||0;transport("seek",$("konum").value/1000*d);};
function tick(){const n=onNota(),t=n?web.time:player.el.currentTime||0,d=n?web.duration:player.blob?player.el.duration||0:0,play=n?web.playing:!player.el.paused&&!!player.blob;
 $("sure").textContent=time(t)+" / "+time(d);if(!dragging)$("konum").value=d?t/d*1000:0;
 $("cal").querySelector("use").setAttribute("href",play?"#i-pause":"#i-play");$("cal").setAttribute("aria-label",play?"Duraklat":"Oynat");drawWaves();const on=play||busy||metro||!!downloading;if(APP&&awake!==on)APP.mesgul(awake=on);if(TEL)keepAwake(on||page==="canli");return play;}
// Telefon tarayıcısında ekran kararınca işlem ve mikrofon durur; çalışırken ekran açık tutulur.
let lock=null,lockWanted=false;
async function keepAwake(on){if(on===lockWanted)return;lockWanted=on;if(!on){lock?.release();lock=null;return;}if(!navigator.wakeLock||document.hidden)return;try{const l=await navigator.wakeLock.request("screen");if(lockWanted&&!lock)lock=l;else l.release();}catch{}}
(function loop(){if(!player.el.paused||web.playing)tick();requestAnimationFrame(loop);})();

// ---------- Dalga formları ----------
function wave(c,info,color,scale=1){const w=c.clientWidth,h=c.clientHeight,r=devicePixelRatio||1;if(!w||!h)return;if(c.width!==Math.round(w*r)||c.height!==Math.round(h*r)){c.width=Math.round(w*r);c.height=Math.round(h*r);}
 const g=c.getContext("2d");g.setTransform(r,0,0,r,0,0);g.clearRect(0,0,w,h);const foot=16,m=(h-foot)/2;g.fillStyle="#76808a";g.font="11px Segoe UI,system-ui,sans-serif";
 if(!info){return;}
 const steps=w>500?4:2;for(let i=0;i<=steps;i++){g.textAlign=i===0?"left":i===steps?"right":"center";g.fillText(time(info.seconds*i/steps),w*i/steps,h-3);}
 const n=Math.floor(w/3),pos=player.blob&&player.el.duration?player.el.currentTime/player.el.duration*w:0;g.fillStyle=color;
 for(let i=0;i<n;i++){let p=0;const a=Math.floor(i*1500/n),b=Math.max(a+1,Math.floor((i+1)*1500/n));for(let k=a;k<b;k++)p=Math.max(p,info.peaks[k]);const y=Math.max(.7,Math.min(1,p*scale)*m*.95);g.globalAlpha=i*3<pos?1:.62;g.fillRect(i*3,m-y,2,y*2);}
 g.globalAlpha=1;g.fillStyle="#e2e6ea";g.fillRect(Math.max(0,Math.min(w-2,pos)),0,2,h-foot);}
function drawWaves(){if(page==="kayitlar"&&selected)wave($("kDalga"),selected.info,selected.kind==="Orijinal"?"#a3c4a8":selected.kind==="Transpoze"?"#d6ba78":"#86b3d9");
 if(page==="temizle"){const a=base(selected),b=result(selected);const cs=all(".waves canvas");wave(cs[0],a?.info,"#a3c4a8");wave(cs[1],b?.info,"#86b3d9");let s=1;if(b){let m=0;for(const p of b.diffInfo.peaks)m=Math.max(m,p);s=Math.max(1,Math.min(50,.8/Math.max(m,.001)));}wave(cs[2],b?.diffInfo,"#d6ba78",s);}}
new ResizeObserver(drawWaves).observe(document.querySelector("main"));
for(const c of all(".wave canvas"))c.onclick=e=>{const src=c.closest("[data-src]");if(src&&!srcReady(src.dataset.src))return;const d=player.el.duration;if(d){const r=c.getBoundingClientRect();transport("seek",(e.clientX-r.left)/r.width*d);}if(src)hear(src.dataset.src);};

// ---------- Orijinal / Temizlenmiş / Fark ----------
const srcReady=k=>k==="a"?!!selected:!!result(selected);
const loud=new WeakMap();
async function boosted(b){if(loud.has(b))return loud.get(b);const p=await pcmOf(b);for(let i=0;i<p.length;i++){const v=p[i]*3.1622777;p[i]=v>32767?32767:v<-32768?-32768:v;}const o=wavBlob(p);loud.set(b,o);return o;}
async function hear(k){current=srcReady(k)?k:"a";const a=base(selected),b=result(selected);refreshSource();if(!a)return player.unload();
 if(current==="c"){const d=b.diff;return player.load($("guclu").checked?await boosted(d):d);}
 const t=current==="a"?a:b;let gain=1;if(b&&$("esit").checked)gain=Math.pow(10,(Math.min(b.stats.rmsA,b.stats.rmsB)-(current==="a"?b.stats.rmsA:b.stats.rmsB))/20);
 return player.load(t.blob,gain);}
function refreshSource(){for(const b of all(".abc button")){b.setAttribute("aria-pressed",b.dataset.src===current);b.disabled=!srcReady(b.dataset.src);}for(const w of all(".waves .wave"))w.classList.toggle("on",w.dataset.src===current);
 const t=page!=="temizle"?selected:current==="a"?base(selected):result(selected);$("caDurum").textContent=!t?"":page==="temizle"&&current==="c"?"Fark":t.method||t.kind;}
for(const b of all(".abc button"))b.onclick=()=>hear(b.dataset.src);
$("esit").onchange=$("guclu").onchange=()=>hear(current);

// ---------- Yöntemler ----------
const inputs=all("[data-o]");let edited=false;
function showOptions(){const o=method.o?{...method.o,...REST}:custom;for(const i of inputs){const v=o[i.dataset.o];if(i.type==="checkbox")i.checked=!!v;else i.value=i.dataset.o==="engine"&&v==="gentle"?"classic":v;outputOf(i);}for(const x of all("[data-music]"))x.hidden=o.engine!=="music";
 $("yontemler").replaceChildren(...METHODS.map(m=>{const b=document.createElement("button"),n=document.createElement("b"),s=document.createElement("span");n.textContent=m.name;s.textContent=m.note;b.append(n,s);b.setAttribute("role","option");b.setAttribute("aria-selected",m===method);b.onclick=()=>{if(m.key==="ozel"){if(!edited)custom=readOptions();fine(true);}method=m;showOptions();};return b;}));}
const outputOf=i=>{const o=i.parentElement.querySelector("output");if(o)o.textContent=i.dataset.unit?i.value.replace("-","−")+i.dataset.unit:"%"+i.value;};
const readOptions=()=>Object.fromEntries(inputs.map(i=>[i.dataset.o,i.type==="checkbox"?i.checked:["engine","profil"].includes(i.dataset.o)?i.value:+i.value]));
for(const i of inputs)i.oninput=()=>{custom=readOptions();edited=true;method=METHODS.at(-1);outputOf(i);if(i.tagName==="SELECT"||i.type==="checkbox")showOptions();else for(const b of $("yontemler").children)b.setAttribute("aria-selected",b===$("yontemler").lastChild);};
function fine(on){$("ince").hidden=!on;$("yontemler").hidden=on;$("mInce").setAttribute("aria-pressed",on);$("mYontem").setAttribute("aria-pressed",!on);}
$("mYontem").onclick=()=>fine(false);$("mInce").onclick=()=>fine(true);
function job(m){const o=m.o?{...m.o,...REST}:{...custom};o.adaptive=o.profil==="degisken";return o;}
const quietOf=(t,o)=>o.profil==="konum"?Math.max(0,Math.min(player.el.currentTime||0,t.seconds-.8)):t.info.quiet;
$("temizleBtn").onclick=()=>work("Temizleniyor…",async()=>{const t=base(selected),m=method,o=job(m);
 const r=await call("clean",{pcm:await pcmOf(t.blob),options:o,quiet:quietOf(t,o)});
 const kept=await add({name:t.name,method:m.name,kind:"Temizlenmiş",parent:t.id,seconds:t.seconds,info:r.info,blob:wavBlob(r.pcm),diff:wavBlob(r.diff),diffInfo:r.diffInfo,stats:r.stats});
 await hear("b");say(kept?"Hazır. Sonuç bu "+WHERE+" saklandı.":"Hazır, ama "+WHERE+" saklanamadı. Dışa aktar.");});
$("oneri").onclick=()=>work("Kayıt inceleniyor…",async()=>{const t=base(selected),r=await call("advise",{pcm:await pcmOf(t.blob),quiet:t.info.quiet,rms:t.info.rms});method=METHODS[r.strong?2:1];showOptions();say("Öneri: "+method.name+". Önce 3 saniyelik deneme yap.");});

// ---------- 3 saniyelik deneme ----------
let trialAudio=new Audio(),trialUrls=[];
$("dene").onclick=()=>{const t=base(selected);if(!t||busy)return;player.el.pause();const k=$("deneKonum");k.max=Math.max(0,t.seconds-3);k.value=player.el.currentTime||0;k.oninput=()=>{$("deneYer").textContent=time(k.value);};k.oninput();
 $("deneYontem").replaceChildren(...METHODS.map(m=>{const l=document.createElement("label"),i=document.createElement("input");i.type="checkbox";i.value=m.key;i.checked=m===method||m.key==="hafif";l.append(i,m.name);return l;}));$("deneSonuc").replaceChildren();$("dDene").showModal();};
$("deneBtn").onclick=async()=>{const t=base(selected),from=Math.round($("deneKonum").value*RATE),picks=METHODS.filter(m=>$("deneYontem").querySelector("[value="+m.key+"]").checked);if(!picks.length)return;
 clearTrial();const b=$("deneBtn");b.disabled=true;b.textContent="Hazırlanıyor…";$("deneIptal").hidden=false;let ok=false;
 await work("Deneme hazırlanıyor…",async()=>{const cut=()=>pcmOf(t.blob,from,from+3*RATE);addTrial(sourceName(t),wavBlob(await cut()));
  for(const [i,m] of picks.entries()){const o=job(m),source=o.engine==="music"?await pcmOf(t.blob):new Int16Array(2);const r=await call("clean",{pcm:await cut(),options:o,source,quiet:quietOf(t,o)},100*i/picks.length,100*(i+1)/picks.length);addTrial(m.name,wavBlob(r.pcm));}ok=true;say("Deneme hazır");});
 if(!ok)$("deneSonuc").append($("durum").textContent);b.disabled=false;b.textContent="Dene";$("deneIptal").hidden=true;};
$("deneIptal").onclick=cancel;
function addTrial(name,blob){const b=document.createElement("button"),u=URL.createObjectURL(blob);trialUrls.push(u);b.className="btn";b.textContent="▶ "+name;b.onclick=()=>{for(const x of $("deneSonuc").children)x.setAttribute("aria-pressed",x===b);trialAudio.src=u;trialAudio.volume=$("ses").value/100;trialAudio.play();};$("deneSonuc").append(b);}
function clearTrial(){trialAudio.pause();for(const u of trialUrls)URL.revokeObjectURL(u);trialUrls=[];$("deneSonuc").replaceChildren();}
$("dDene").onclose=()=>{cancel();clearTrial();};

// ---------- Tayf ve ölçüm ----------
$("ayrinti").onclick=()=>work("Tayf hazırlanıyor…",async()=>{const a=base(selected),b=result(selected),len=Math.min(12,a.seconds),from=Math.max(0,Math.min(a.seconds-len,(player.el.currentTime||0)-len/2));
 $("tayfYer").textContent=time(from)+" – "+time(from+len)+" · 0–12 kHz";const f0=Math.floor(from*RATE),f1=Math.floor((from+len)*RATE);
 for(const [i,t] of [a,b].entries()){const c=$(i?"tayfB":"tayfA"),g=c.getContext("2d");g.clearRect(0,0,c.width,c.height);if(!t)continue;const {image}=await call("spectrogram",{pcm:await pcmOf(t.blob,f0,f1),from:0,to:len,width:c.width,height:c.height,maxHz:12000},i*50,i*50+50),d=g.createImageData(c.width,c.height);
  image.forEach((v,k)=>{const x=v/255;d.data[k*4]=Math.min(255,26+x*300);d.data[k*4+1]=Math.min(255,25+x*x*215);d.data[k*4+2]=24+x*x*x*170;d.data[k*4+3]=255;});g.putImageData(d,0,0);}
 const s=b?.stats,rows=s?[["Yöntem",b.method],["Seviye",dB(s.rmsA)+" → "+dB(s.rmsB)],["Farkın seviyesi",dB(s.rmsD)],["Sakin bölümde azalma",dB(s.quiet)],["Benzerlik",s.corr.toLocaleString("tr-TR",{minimumFractionDigits:4,maximumFractionDigits:4})],["Tepe",dB(s.peakA)+" → "+dB(s.peakB)],["Kırpılan örnek",String(s.clipped)],...["0–200 Hz","200 Hz–1 kHz","1–3 kHz","3–6 kHz","6 kHz üstü"].map((n,i)=>[n,(s.bands[i]>0?"+":"")+dB(s.bands[i])])]:[["Seviye",dB(a.info.rms)],["En sessiz bölüm",time(a.info.quiet)]];
 $("olcum").replaceChildren(...rows.map(r=>{const tr=document.createElement("tr");tr.append(...r.map(x=>{const td=document.createElement("td");td.textContent=x;return td;}));return tr;}));say("Hazır");$("dAyrinti").showModal();$("dAyrinti").scrollTop=0;});

// ---------- Dışa aktar ----------
const fileName=t=>(t.name+(t.method?" - "+t.method:"")).replace(/[\\/:*?"<>|\u0000-\u001f]/g,"_").slice(0,120).trim();
const exportTrack=()=>page==="temizle"&&current==="c"&&result(selected)?{name:result(selected).name,method:result(selected).method+" - Fark",blob:result(selected).diff}:page==="temizle"&&current==="b"&&result(selected)||page==="temizle"&&current==="a"&&base(selected)||selected;
for(const b of all("[data-export]"))b.onclick=()=>{const t=exportTrack();if(!t||busy)return;$("dAktarAd").textContent=fileName(t);$("dAktar").returnValue="";$("dAktar").showModal();$("dAktar").onclose=()=>{if($("dAktar").returnValue==="ok")save(t,$("aktarBicim").value);};};
async function save(t,ext){const name=fileName(t)+"."+ext,mime={wav:"audio/wav",flac:"audio/flac",mp3:"audio/mpeg"}[ext];let target=null;
 if(!APP&&window.showSaveFilePicker)try{target=await showSaveFilePicker({suggestedName:name,types:[{description:ext.toUpperCase(),accept:{[mime]:["."+ext]}}]});}catch(e){if(e.name==="AbortError")return;}
 await work("Dışa aktarılıyor…",async()=>{const blob=ext==="wav"?t.blob:new Blob([(await call("encode",{pcm:await pcmOf(t.blob),format:ext})).data],{type:mime});
  if(APP){say("Kaydedildi: İndirilenler › Makam Studio › "+await saveApp(name,mime,blob));return;}
  if(window.dosyaHazir(blob,name,mime)){say("Hazır");return;}
  if(target){const w=await target.createWritable();await w.write(blob);await w.close();say("Kaydedildi: "+target.name);}
  else{const a=document.createElement("a"),u=URL.createObjectURL(blob);a.href=u;a.download=name;a.click();setTimeout(()=>URL.revokeObjectURL(u),60000);say("İndirilenler klasörüne kaydedildi: "+name);}});}

// iPhone'da ana ekrandan açılan sayfa dosya indiremez; dosya paylaşma penceresiyle kaydedilir. Pencere dokunuş ister.
let readyFile=null;
window.dosyaHazir=(blob,name,mime)=>{if(!IOS||!navigator.canShare)return false;const f=new File([blob],name,{type:mime||blob.type||"application/octet-stream"});if(!navigator.canShare({files:[f]}))return false;
 readyFile=f;$("hazirAd").textContent=name;$("dHazir").showModal();return true;};
$("paylas").onclick=async()=>{try{await navigator.share({files:[readyFile]});$("dHazir").close();}catch(e){if(e.name!=="AbortError")say("Paylaşma penceresi açılamadı.");}};
$("dHazir").onclose=()=>{readyFile=null;};
async function saveApp(name,mime,blob){const step=3<<19,check=r=>{if(!r.startsWith("ok"))throw Error(r);return r;};check(APP.ac(name,mime));
 for(let i=0;i<blob.size;i+=step){if(stopped){APP.iptal();throw new Cancelled();}
  const text=await new Promise((ok,no)=>{const r=new FileReader();r.onload=()=>ok(r.result);r.onerror=()=>no(Error("Kayıt okunamadı."));r.readAsDataURL(blob.slice(i,i+step));});check(APP.yaz(text.slice(text.indexOf(",")+1)));$("ilerleme").value=100*i/blob.size;}
 return check(APP.bitir()).slice(3);}

// ---------- Perde ve nota ----------
function openNota(force){const f=$("notaCerceve");if(!f.src){f.src="nota.html"+SURUM;return;}if(!web.ready||!selected)return;if(!force&&(web.id===selected.id||web.wanted===selected.id))return;
 web.wanted=selected.id;web.id=null;web.playing=false;web.time=web.duration=0;say("Perde ve nota analizi yapılıyor…");tick();f.contentWindow.studioOpen(urlOf(selected.blob),selected.name,selected.id);}
$("yenile").onclick=()=>openNota(true);
addEventListener("message",async e=>{const f=$("notaCerceve");if(e.origin===location.origin&&e.source===$("metroCerceve").contentWindow){metro=e.data==="metronom|1";tick();return;}if(e.origin!==location.origin||e.source!==f.contentWindow||typeof e.data!=="string")return;const [k,...a]=e.data.split("|");
 if(k==="ready"){web.ready=true;refresh();if(onNota())openNota();if(page==="canli")f.contentWindow.studioLive(true);}
 else if(k==="pick")$("ac").onclick();
 else if(k==="loaded"&&a[0]===web.wanted){web.id=a[0];web.wanted=null;web.duration=Math.min(600,byId(a[0])?.seconds||0);const w=f.contentWindow;w.studioTransport("volume",$("ses").value/100);w.studioTransport("speed",+$("hiz").value);w.studioTransport("repeat",player.loop?1:0);say(byId(a[0])?.seconds>600?"Analiz hazır. İlk 10 dakika incelendi.":"Analiz hazır");tick();}
 else if(k==="error"){web.wanted=null;say(a.join("|"));}
 else if(k==="player"&&a[0]===web.id){web.time=+a[1];web.duration=+a[2];web.playing=a[3]==="1";tick();}
 else if(k==="transpose"){const t=byId(a[0]),cent=+a[1];if(!t||busy||!Number.isFinite(cent)||Math.abs(cent)>3600)return;f.contentWindow.studioPause();let done,kept;
  await work("Transpoze ediliyor…",async()=>{const r=await call("transpose",{pcm:await pcmOf(t.blob),cent});const label=(cent>0?"+":"")+cent.toFixed(1).replace(".",",")+" cent";kept=await add(done={name:t.name+" · "+label,kind:"Transpoze",parent:t.id,seconds:t.seconds,info:r.info,blob:wavBlob(r.pcm)});});
  f.contentWindow.studioStatus(done?(kept?"Hazır. Yeni kayıt listeye eklendi.":"Hazır, ama "+WHERE+" saklanamadı. Dışa aktar."):$("durum").textContent);if(done){if(onNota())openNota();say(kept?"Transpoze hazır":"Transpoze hazır, ama "+WHERE+" saklanamadı. Dışa aktar.");}}});

// ---------- Bağlantıdan indirme (Makam Studio İndirici) ----------
const HELPER="http://127.0.0.1:47821";let helper=null,downloading=null;
async function blocked(){for(const name of ["loopback-network","local-network-access"])try{return (await navigator.permissions.query({name})).state==="denied";}catch{}return false;}
async function ask(path,body){let r;try{r=await fetch(HELPER+path,body===undefined?{}:{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify(body)});}catch{setHelper(null);throw Error(await blocked()?"Tarayıcı bu siteye yerel ağ izni vermiyor. Adres çubuğunun solundaki simgeden izni aç, sonra yeniden dene.":"İndiriciye ulaşılamadı. Penceresi açık mı?");}
 const j=await r.json();if(!r.ok)throw Error(j.hata||"İndirici isteği kabul etmedi.");return j;}
function setHelper(s){helper=s;$("baglan").hidden=!!s;$("klasor").textContent=s?s.klasor:"İndirici bağlanınca burada yazar";refresh();}
async function connect(quiet){if(APP)return;try{const s=await ask("/durum");setHelper(s);localStorage.setItem("makam.indirici","1");$("baglanDurum").textContent="";if(!s.hazir)showDownload("Eksik program var","yt-dlp ya da FFmpeg kurulu değil. Kurulum komutları GitHub sayfasında.");const old=JSON.parse(sessionStorage.getItem("makam.is")||"null");if(old&&!downloading)follow({id:old.id,durum:"hazirlaniyor"},old.after);}catch(e){if(!quiet)$("baglanDurum").textContent=e.message;}}
$("baglanBtn").onclick=()=>{$("baglanDurum").textContent="Bağlanıyor…";connect();};
$("bicim").onchange=()=>refresh();
$("yapistir").onclick=async()=>{if(APP){$("url").value=(/https?:\/\/\S+/i.exec(APP.pano())||[""])[0];if(!$("url").value)say("Panoda bağlantı yok.");return;}try{$("url").value=(await navigator.clipboard.readText()).trim();}catch{$("url").focus();say("Yapıştırmak için Ctrl + V kullan.");}};
$("klasorSec").onclick=async()=>{say("Klasörü açılan Windows penceresinden seç.");try{setHelper(await ask("/klasor",{}));say("Hazır");}catch(e){say(e.message);}};
// Klasör, indiricinin kendi penceresinden de değişebilir.
async function checkFolder(){if(page!=="indir"||!helper||downloading||document.hidden)return;try{const s=await ask("/durum");if(helper&&(s.klasor!==helper.klasor||s.hazir!==helper.hazir))setHelper(s);}catch{}}
setInterval(checkFolder,2000);addEventListener("focus",checkFolder);
$("klasorAc").onclick=()=>ask("/klasor-ac",{}).catch(e=>say(e.message));
$("indirIptal").onclick=()=>APP?APP.indirIptal():ask("/iptal",{}).catch(e=>say(e.message));
function showDownload(title,detail="",file="",pct=null){$("indirDurum").hidden=false;$("iDurum").textContent=title;$("iAyrinti").textContent=detail;$("iDosya").textContent=file;$("iYuzde").hidden=pct===null;if(pct!==null)$("iYuzde").value=pct;}
$("indirForm").onsubmit=async e=>{e.preventDefault();if(downloading||!(helper||APP))return;const link=$("url").value.trim(),after=$("bitince").value;if(!/^https?:\/\/\S+$/i.test(link)){showDownload("Bağlantıyı kontrol et");$("url").focus();return;}
 if(APP)return appDownload(link,after);
 downloading="…";refresh();showDownload("Bağlantı hazırlanıyor…","","",0);let j;
 try{const s=await ask("/durum");if(s.klasor!==helper?.klasor){setHelper(s);throw Error("Klasör değişmiş. Yeni klasöre bakıp yeniden İndir'e bas.");}
  j=await ask("/indir",{url:link,bicim:+$("bicim").value,cozunurluk:+$("cozunurluk").value});
 }catch(x){downloading=null;refresh();showDownload("İndirme başlamadı",x.message);return;}
 sessionStorage.setItem("makam.is",JSON.stringify({id:j.id,after}));follow(j,after);};
// Android uygulaması: yt-dlp telefonda çalışır. MP3 ve FLAC burada dönüştürülür, diğerleri indiği gibi kaydedilir.
const FOLDER="İndirilenler › Makam Studio";
async function appDownload(link,after){const kind=$("bicim").value,convert=kind==="mp3"||kind==="flac",sleep=ms=>new Promise(r=>setTimeout(r,ms));$("motor").hidden=true;
 downloading="…";refresh();showDownload("Bağlantı hazırlanıyor…","","",0);let j;
 try{await sleep(50);const r=APP.indirBasla(link,convert?"ses":kind);if(r!=="ok")throw Error(r);
  do{await sleep(500);j=JSON.parse(APP.indirDurum());if(j.durum==="indiriliyor")showDownload("İndiriliyor · %"+Math.round(j.yuzde),[j.hiz,j.kalan&&"Kalan "+j.kalan].filter(Boolean).join(" · "),"",j.yuzde);}while(j.durum==="hazirlaniyor"||j.durum==="indiriliyor");
  if(j.durum==="iptal"){showDownload("İptal edildi");return;}if(j.durum!=="bitti"){$("motor").hidden=false;throw Error(j.mesaj);}
  const original=()=>{const r=APP.indirKaydet();if(!r.startsWith("ok|"))throw Error(r);return FOLDER+" › "+r.slice(3);};
  let place=convert?"":original(),note="";showDownload(convert?"Dönüştürülüyor…":"İndirildi",convert?"":"Kayıt açılıyor",place);
  const f=new File([await(await fetch("/indirilen")).blob()],j.dosya);while(busy)await sleep(300);const before=selected;await openFiles([f],"indir");const t=selected!==before?selected:null;if(!t)note=$("durum").textContent;
  if(convert&&t)place=await work("Dönüştürülüyor…",async()=>{const type=kind==="mp3"?"audio/mpeg":"audio/flac",d=(await call("encode",{pcm:await pcmOf(t.blob),format:kind})).data;return FOLDER+" › "+await saveApp(fileName(t)+"."+kind,type,new Blob([d],{type}));})||"";
  if(convert&&!place){place=original();note=(note||$("durum").textContent)+" Dosya dönüştürülmeden kaydedildi.";}
  showDownload("İndirildi",note,place);say(note||"Kaydedildi: "+place);if(t&&after!=="indir")go(after);
 }catch(x){showDownload("İndirilemedi",x.message);}finally{downloading=null;refresh();listFiles();}}
// İndirilenler › Makam Studio klasöründe bu uygulamanın kaydettiği dosyalar
function listFiles(){if(!APP?.dosyalar)return;const files=JSON.parse(APP.dosyalar());$("dosyalar").hidden=!files.length;
 $("dosyaListe").replaceChildren(...files.map(f=>{const li=document.createElement("li"),d=document.createElement("div"),s=document.createElement("p"),b=document.createElement("button");
  d.textContent=f.ad;s.className="sub";s.textContent=(f.boyut/1048576).toLocaleString("tr-TR",{maximumFractionDigits:1,minimumFractionDigits:1})+" MB · "+new Date(f.tarih*1000).toLocaleDateString("tr-TR");d.append(s);
  b.className="btn";b.innerHTML='<svg><use href="#i-trash"/></svg>';b.setAttribute("aria-label",f.ad+" dosyasını sil");
  b.onclick=()=>{if(!confirm("“"+f.ad+"” telefondan kalıcı olarak silinsin mi?"))return;say(APP.dosyaSil(String(f.id))?"Silindi: "+f.ad:"Dosya silinemedi.");if($("iDosya").textContent.endsWith("› "+f.ad)&&!downloading)$("indirDurum").hidden=true;listFiles();};
  li.append(d,b);return li;}));}
if(APP)document.addEventListener("visibilitychange",()=>{if(!document.hidden&&page==="indir")listFiles();});
$("motor").onclick=()=>{$("motor").disabled=true;$("iAyrinti").textContent="Güncelleniyor…";APP.indirGuncelle();};
window.appGuncellendi=text=>{$("motor").disabled=false;$("iAyrinti").textContent=text;};
// İndirmeyi izler; sayfa yenilenirse kaldığı yerden sürdürür.
async function follow(j,after){downloading=j.id;refresh();showDownload("Bağlantı hazırlanıyor…","","",0);
 try{for(let first=true;first||j.durum==="hazirlaniyor"||j.durum==="indiriliyor";first=false){j=await ask("/is/"+j.id);if(j.durum==="indiriliyor")showDownload("İndiriliyor · %"+Math.round(j.yuzde),[j.hiz,j.kalan&&"Kalan "+j.kalan].filter(Boolean).join(" · "),"",j.yuzde);if(j.durum==="hazirlaniyor"||j.durum==="indiriliyor")await new Promise(r=>setTimeout(r,500));}
  if(j.durum==="iptal")showDownload("İptal edildi");else if(j.durum==="hata")showDownload("İndirilemedi",j.mesaj);
  else showDownload("İndirildi",j.mb.toLocaleString("tr-TR")+" MB",j.yol);
 }catch(x){showDownload("İndirme izlenemiyor",x.message);j=null;}finally{downloading=null;sessionStorage.removeItem("makam.is");refresh();}
 if(j?.durum==="bitti")try{const r=await fetch(HELPER+"/dosya/"+j.id);if(!r.ok)throw 0;const f=new File([await r.blob()],j.dosya);while(busy)await new Promise(r=>setTimeout(r,300));await openFiles([f],after);}catch{say("Dosya klasöre indi, ama burada açılamadı.");}}

// ---------- Sayfalar ----------
// Canlı dinleme, nota sayfasının ayrı bir görünümüdür; iki sekme aynı çerçeveyi kullanır.
const metroStop=()=>$("metroCerceve").contentWindow?.metroDurdur?.();
function go(p){const live=p==="canli",f=$("notaCerceve");if(onNota()&&p!=="nota"&&web.ready){f.contentWindow.studioPause();web.playing=false;}if(p==="nota"||live)player.el.pause();
 if(web.ready&&(live||page==="canli"))f.contentWindow.studioLive(live);else if(live&&!f.src)f.src="nota.html"+SURUM;
 if(p==="metronom"){player.el.pause();const m=$("metroCerceve");if(!m.src)m.src="metronom.html"+SURUM;}else metroStop();
 page=p;document.body.dataset.page=p;$("canliBaslik").hidden=!live;$("notaBaslik").hidden=live;for(const s of all("main>section"))s.hidden=s.id!=="p-"+(live?"nota":p);document.querySelector("main").scrollTop=0;
 if(p==="indir")listFiles();if(p==="indir"&&!helper&&localStorage.getItem("makam.indirici"))connect(true);refresh();}
for(const b of all("[data-go]"))b.onclick=()=>go(b.dataset.go);
let shown="";
function refresh(){
 for(const b of all("nav [data-go]"))b.toggleAttribute("aria-current",b.dataset.go===page);
 // Dar ekranda bu üç sayfa Kayıtlar'ın altındadır.
 document.querySelector("nav [data-go=kayitlar]").classList.toggle("ust",["indir","temizle","nota"].includes(page));document.body.classList.toggle("kayitsiz",!selected);
 $("sayi").textContent=tracks.length?tracks.length+" kayıt":"Henüz kayıt yok";
 for(const id of ["liste","listeMobil"])$(id).replaceChildren(...tracks.map(t=>{const li=document.createElement("li"),b=document.createElement("button");b.innerHTML='<svg><use href="#i-music"/></svg><b></b><span></span>';b.querySelector("svg").setAttribute("class",t.kind==="Orijinal"?"blue":t.kind==="Transpoze"?"amber":"acc");b.children[1].textContent=t.name;b.children[2].textContent=(t.unsaved?"Saklanamadı · ":"")+(t.method||t.kind)+" · "+time(t.seconds);b.title=t.name;if(t===selected)b.setAttribute("aria-current","true");b.disabled=busy;b.onclick=()=>{select(t);if(page==="indir")go("kayitlar");};li.append(b);return li;}));
 const a=base(selected),b=result(selected);$("bos").hidden=!!selected;$("kDolu").hidden=!selected;
 $("kBaslik").textContent=selected?selected.name:"Kayıtlar";$("kMeta").textContent=selected?(selected.method||selected.kind)+" · "+time(selected.seconds)+" · "+dB(selected.info.rms):"Kayıtların cihazından çıkmaz.";
 $("tBaslik").textContent=a?a.name:"Temizle";for(const x of all("[data-source]"))x.textContent=sourceName(a);$("aBilgi").textContent=a?(a.kind==="Orijinal"?"":(a.method||a.kind)+" · ")+time(a.seconds)+" · "+dB(a.info.rms):"Kayıt seçilmedi";$("bBilgi").textContent=b?b.method+" · "+dB(b.stats.rmsB):"Henüz temizlenmedi";$("cBilgi").textContent=b?"Çıkarılan ses · "+dB(b.stats.rmsD):"";
 for(const id of ["temizleBtn","dene","oneri","ayrinti"])$(id).disabled=busy||!a;for(const x of all("[data-export]"))x.disabled=busy||!selected;$("yenile").disabled=!selected||!web.ready;$("sil").disabled=busy;
 const dl=!!downloading||busy;$("indirBtn").disabled=!(helper||APP)||dl;$("klasorSec").disabled=!helper||dl;$("cozunurluk").disabled=!(+$("bicim").value>=2);$("klasorAc").hidden=!helper;$("indirIptal").hidden=!downloading;
 $("caBaslik").textContent=selected?selected.name:"Kayıt seçilmedi";
 const key=page+"|"+(selected?.id||"")+"|"+(b?.id||"");
 if(key!==shown){shown=key;if(page==="nota")openNota();else if(page==="temizle")hear(selected?.kind==="Temizlenmiş"?"b":"a");else if(selected)player.load(selected.blob);else player.unload();}
 refreshSource();tick();}

// ---------- Kısayollar ve sürükle bırak ----------
$("yardim").onclick=$("yardim2").onclick=()=>$("dYardim").showModal();for(const b of all("[data-close]"))b.onclick=()=>b.closest("dialog").close();
addEventListener("keydown",e=>{if(document.querySelector("dialog[open]"))return;if(e.ctrlKey&&e.key.toLowerCase()==="o"){e.preventDefault();$("ac").onclick();return;}if(!APP&&e.ctrlKey&&e.key.toLowerCase()==="l"){e.preventDefault();go("indir");$("url").focus();return;}
 if(e.ctrlKey||e.altKey||e.metaKey||/INPUT|SELECT|TEXTAREA/.test(e.target.tagName))return;if(e.key===" "){if(e.target.tagName==="BUTTON")return;e.preventDefault();if(page==="metronom")$("metroCerceve").contentWindow.metroDegistir?.();else transport("toggle");}else if(page==="metronom")return;else if(e.key==="ArrowLeft")transport("back");else if(e.key==="ArrowRight")transport("forward");});
addEventListener("dragover",e=>{if([...e.dataTransfer.types].includes("Files")){e.preventDefault();document.body.classList.add("dragging");}});
addEventListener("dragleave",e=>{if(!e.relatedTarget)document.body.classList.remove("dragging");});
addEventListener("drop",e=>{e.preventDefault();document.body.classList.remove("dragging");if(!busy)openFiles(e.dataTransfer.files);});
addEventListener("beforeunload",e=>{if(busy)e.preventDefault();});
if(APP){document.body.classList.add("app");
 // Android çağırır: uygulama arka plana geçince sesi durdurur, geri tuşunda önce açık pencereyi kapatır.
 window.appDuraklat=()=>{metroStop();player.el.pause();trialAudio.pause();if(web.ready)$("notaCerceve").contentWindow.studioPause();};
 window.appGeri=()=>{const d=document.querySelector("dialog[open]");if(d){d.close();return true;}if(page!=="kayitlar"){go("kayitlar");return true;}return false;};
 $("klasor").textContent=FOLDER;$("bicim").replaceChildren(...[["ozgun","Özgün ses (en hızlı)"],["mp3","MP3"],["flac","FLAC"],["video","Video (düşük çözünürlük)"]].map(([v,n])=>new Option(n,v)));
 $("bos").querySelector("b").textContent="Kayıt seç";$("yardimBaslik").textContent="Makam Studio "+APP.surum();}
else if(TEL){document.body.classList.add("tel");document.body.classList.toggle("ios",IOS);$("bos").querySelector("b").textContent="Kayıt seç";
 if(IOS)$("dosya").removeAttribute("accept");if(!KURULU)$(IOS?"kurIos":"apk").hidden=false;
 document.addEventListener("visibilitychange",()=>{if(document.hidden){lock=null;lockWanted=false;metroStop();if(page==="canli"&&web.ready)$("notaCerceve").contentWindow.studioPause();}else tick();});}
let install=null;addEventListener("beforeinstallprompt",e=>{if(!TEL)return;e.preventDefault();install=e;$("kur").hidden=false;});addEventListener("appinstalled",()=>{$("kur").hidden=$("apk").hidden=true;});
$("kur").onclick=async()=>{await install?.prompt();install=null;$("kur").hidden=true;};
if(!APP&&navigator.serviceWorker&&isSecureContext)addEventListener("load",()=>navigator.serviceWorker.register("sw.js").catch(()=>{}));
showOptions();refresh();if(!APP&&sessionStorage.getItem("makam.is"))go("indir");
store("readonly",s=>s.getAll()).then(r=>{const old=r.sort((a,b)=>a.time-b.time);tracks=[...old,...tracks];selected=selected||tracks.at(-1)||null;refresh();}).catch(()=>say("Bu "+WHERE+" kayıtlar saklanamıyor; kapatmadan dışa aktar."));
