"use strict";
// Makam Studio Web ses işleyicisi. Bütün işlemler bu cihazda yapılır; ses hiçbir yere gönderilmez.
// Çalışma biçimi masaüstü uygulamasıyla aynıdır: 48 kHz, stereo, 16 bit.
const RATE=48000;
// Kitaplıklar sabit sürümden iner ve kullanılmadan önce özetleri doğrulanır.
const LIBS={
 ffJs:["https://cdn.jsdelivr.net/npm/@ffmpeg/core@0.12.10/dist/umd/ffmpeg-core.js","b266ab5b952555881dd6310663986994a182acb2b7ff25cf10a25f7a37ac2b21"],
 ffWasm:["https://cdn.jsdelivr.net/npm/@ffmpeg/core@0.12.10/dist/umd/ffmpeg-core.wasm","9f57947a5bd530d8f00c5b3f2cb2a3492faa7e5d823315342d6a8656d0a6b7b7"],
 rbJs:["https://cdn.jsdelivr.net/npm/rubberband-wasm@3.3.0/dist/index.umd.min.js","e8dfa43b660c09c6671e72e6e222d37679c7e39e664586c3dcb5b4000f98e12f"],
 rbWasm:["https://cdn.jsdelivr.net/npm/rubberband-wasm@3.3.0/dist/rubberband.wasm","496d880b4b585e2afb67be56cf8e14f14d8e1c911f732af0be60b826f07c04dc"]
};
let job=0;
const report=(value,text)=>postMessage({id:job,type:"progress",value,text});

// Bağlantı yarıda kopabilir; yeniden denenir, ikinci denemede yedek adres kullanılır.
async function library(key){
 const [url,hash]=LIBS[key];let why="";
 for(const [i,from] of [url,url.replace("cdn.jsdelivr.net/npm","unpkg.com"),url,url].entries()){
  if(i>1)await new Promise(r=>setTimeout(r,1500*(i-1)));
  try{
   const r=await fetch(from,{credentials:"omit",referrerPolicy:"no-referrer"});if(!r.ok){why=" ("+r.status+")";continue;}
   const data=await r.arrayBuffer(),got=[...new Uint8Array(await crypto.subtle.digest("SHA-256",data))].map(x=>x.toString(16).padStart(2,"0")).join("");
   if(got===hash)return data;why=" (dosya doğrulanamadı)";
  }catch{why="";}
 }
 throw Error("Ses motoru indirilemedi"+why+". İnternet bağlantını kontrol edip yeniden dene.");
}
async function loadScript(key){const u=URL.createObjectURL(new Blob([await library(key)],{type:"text/javascript"}));try{importScripts(u);}finally{URL.revokeObjectURL(u);}}

// ---------- FFmpeg ----------
let ffReady=null,ffLog=[],ffSeconds=0,ffSpan=[0,100];
function ffmpeg(){
 return ffReady||(ffReady=(async()=>{
  report(0,"Ses motoru hazırlanıyor (ilk seferde yaklaşık 10 MB iner)");
  const [,wasm]=await Promise.all([loadScript("ffJs"),library("ffWasm")]);
  const core=await createFFmpegCore({wasmBinary:wasm});
  core.setLogger(({message})=>{
   ffLog.push(message);if(ffLog.length>400)ffLog.shift();
   const t=/time=(\d+):(\d+):([\d.]+)/.exec(message);
   if(t&&ffSeconds>0)report(ffSpan[0]+(ffSpan[1]-ffSpan[0])*Math.min(1,(t[1]*3600+t[2]*60+ +t[3])/ffSeconds));
  });
  return core;
 })().catch(e=>{ffReady=null;throw e;}));
}
async function run(args,seconds=0,span=[0,100]){
 const core=await ffmpeg();ffLog=[];ffSeconds=seconds;ffSpan=span;
 core.setTimeout(-1);
 try{core.exec("-nostdin","-y",...args);const code=core.ret;core.reset();return code;}catch(e){ffReady=null;throw e;}
}
const drop=(core,...names)=>{for(const n of names)try{core.FS.unlink(n);}catch{}};
const rawIn=name=>["-f","s16le","-ar",String(RATE),"-ac","2","-i",name];
function take(core,name){const u=core.FS.readFile(name);drop(core,name);return new Int16Array(u.buffer,u.byteOffset,u.byteLength>>1);}
const bytes=pcm=>new Uint8Array(pcm.buffer,pcm.byteOffset,pcm.byteLength);

async function decode(file,limit=3600){
 const core=await ffmpeg();report(2,"Kayıt açılıyor");
 const dir="/giris";try{core.FS.mkdir(dir);}catch{}
 core.FS.mount(core.FS.filesystems.WORKERFS,{blobs:[{name:"kaynak",data:file}]},dir);
 try{
  const src=dir+"/kaynak";
  await run(["-hide_banner","-i",src]);
  const info=ffLog.join("\n"),stream=/Stream #0:\d+.*Audio:.*/.exec(info);
  if(!stream)throw Error("Bu dosyada ses bulunamadı.");
  const d=/Duration: (\d+):(\d+):([\d.]+)/.exec(info),seconds=d?d[1]*3600+d[2]*60+ +d[3]:0;
  if(seconds>limit)throw Error("Kayıt çok uzun. Burada en fazla "+limit/60+" dakikalık kayıt açılır; daha uzunu için Windows uygulamasını kullan.");
  // "-ac 2" tek kanallı kaydı 3 dB kısar; bunun yerine kanal aynı seviyede kopyalanır.
  const mono=/, mono,|, 1 channels/.test(stream[0]);
  const code=await run(["-hide_banner","-i",src,"-map","0:a:0","-vn",...(mono?["-af","pan=stereo|c0=c0|c1=c0"]:["-ac","2"]),"-ar",String(RATE),"-c:a","pcm_s16le","-f","s16le","ses.raw"],seconds,[5,90]);
  if(code!==0){drop(core,"ses.raw");throw Error("Bu dosya açılamadı.");}
  const pcm=take(core,"ses.raw");if(pcm.length<2)throw Error("Kayıt boş.");
  return pcm;
 }finally{core.FS.unmount(dir);}
}
async function filter(pcm,graph,span){
 const core=await ffmpeg();core.FS.writeFile("a.raw",bytes(pcm));
 const code=await run(["-hide_banner",...rawIn("a.raw"),"-filter_complex",graph,"-map","[out]","-c:a","pcm_s16le","-f","s16le","b.raw"],pcm.length/2/RATE,span);
 drop(core,"a.raw");if(code!==0){const why=ffLog.slice(-3).join(" ");drop(core,"b.raw");throw Error("Filtre tamamlanamadı. "+why);}
 return take(core,"b.raw");
}
async function encode(pcm,format){
 if(format==="wav")return wav(pcm);
 const core=await ffmpeg(),name="cikti."+format;core.FS.writeFile("a.raw",bytes(pcm));
 const code=await run(["-hide_banner",...rawIn("a.raw"),"-c:a",format==="mp3"?"libmp3lame":"flac",...(format==="mp3"?["-q:a","0"]:[]),name],pcm.length/2/RATE);
 drop(core,"a.raw");if(code!==0){drop(core,name);throw Error("Dışa aktarma tamamlanamadı.");}
 const u=core.FS.readFile(name);drop(core,name);return u;
}
function wav(pcm){
 const out=new Uint8Array(44+pcm.byteLength),v=new DataView(out.buffer),t=(at,s)=>{for(let i=0;i<4;i++)out[at+i]=s.charCodeAt(i);};
 t(0,"RIFF");v.setUint32(4,36+pcm.byteLength,true);t(8,"WAVE");t(12,"fmt ");v.setUint32(16,16,true);v.setUint16(20,1,true);v.setUint16(22,2,true);v.setUint32(24,RATE,true);v.setUint32(28,RATE*4,true);v.setUint16(32,4,true);v.setUint16(34,16,true);t(36,"data");v.setUint32(40,pcm.byteLength,true);
 out.set(bytes(pcm),44);return out;
}
const N3=x=>x.toFixed(3);
// StudioEngine.cs içindeki filtrelerin aynısı.
const GENTLE="[0:a]adeclick=w=35:o=80:a=2:t=4:b=2:m=s,afftdn=nr=8:nf=-45:tn=1:gs=12,apad=pad_len=4800[out]";
function classic(o,useProfile,start,sample){
 const pre=[];
 if(o.declip)pre.push("adeclip=w=55:o=75:a=8:t=10:m=s");if(o.rumble>0)pre.push("highpass=f="+o.rumble+":p=2");if(o.hum)pre.push("bandreject=f=50:t=h:w=3,bandreject=f=100:t=h:w=4");
 if(o.click>0)pre.push("adeclick=w=35:o=80:a=2:t="+N3(6-4.8*o.click/100)+":b="+N3(1+3*o.click/100)+":m=s");
 const p=pre.length?pre.join(","):"anull",den=o.nr>0?"afftdn=nr="+o.nr+":nf="+o.floor+":nt=white:tn="+(useProfile?0:1)+":gs=12:ad=0.7":"anull",post=o.cut>0?",lowpass=f="+o.cut+":p=2":"";
 if(useProfile&&o.nr>0)return "[0:a]"+p+",asplit=2[full][sample];[sample]atrim=start="+N3(start)+":duration="+N3(sample)+",asetpts=PTS-STARTPTS[n];[full]asetpts=PTS-STARTPTS[m];[n][m]concat=n=2:v=0:a=1,asendcmd=0 afftdn sn start,asendcmd="+N3(sample)+" afftdn sn stop,"+den+",atrim=start="+N3(sample)+",asetpts=PTS-STARTPTS"+post+"[out]";
 return "[0:a]"+p+","+den+post+"[out]";
}

// ---------- Müzik korumalı temizleme (MusicDsp.cs'nin karşılığı) ----------
class Fft{
 constructor(n){this.N=n;this.rev=new Int32Array(n);this.c=new Float64Array(n/2);this.p=new Float64Array(n/2);
  for(let i=1,j=0;i<n;i++){let bit=n>>1;for(;j&bit;bit>>=1)j^=bit;j^=bit;this.rev[i]=j;}
  for(let k=0;k<n/2;k++){const a=2*Math.PI*k/n;this.c[k]=Math.cos(a);this.p[k]=-Math.sin(a);}}
 run(re,im,inverse=false){const {N,rev,c,p}=this;
  for(let i=0;i<N;i++){const j=rev[i];if(j>i){let a=re[i];re[i]=re[j];re[j]=a;a=im[i];im[i]=im[j];im[j]=a;}}
  for(let l=2;l<=N;l*=2){const step=N/l,h=l/2;for(let a=0;a<N;a+=l)for(let j=0;j<h;j++){const u=a+j,v=u+h,k=j*step,wr=c[k],wi=inverse?-p[k]:p[k],r=re[v]*wr-im[v]*wi,s=re[v]*wi+im[v]*wr;re[v]=re[u]-r;im[v]=im[u]-s;re[u]+=r;im[u]+=s;}}
  if(inverse)for(let i=0;i<N;i++){re[i]/=N;im[i]/=N;}}
}
const N=2048,HOP=1024,PAD=HOP*16,CHUNK=HOP*640,BINS=N/2+1;
const WIN=Float64Array.from({length:N},(_,i)=>.5-.5*Math.cos(2*Math.PI*i/N));
const clamp=(x,a,b)=>Math.max(a,Math.min(b,x));
const db=x=>10*Math.log10(Math.max(1e-14,x));
function sample16(x){let v=x*32768,r=Math.round(v);if(r-v===.5&&r%2!==0)r--;return r<-32768?-32768:r>32767?32767:r;}
function read(pcm,start,frames){const out=new Float32Array(frames*2),total=pcm.length/2,at=Math.max(0,start),end=Math.min(total,start+frames);for(let i=at*2,d=(at-start)*2;i<end*2;i++,d++)out[d]=pcm[i]/32768;return out;}
function spectrum(x,pos,fft,re,im,power){
 const len=x.length/2;for(let i=0;i<N;i++){const f=pos+i;if(f>=0&&f<len){re[i]=x[2*f]*WIN[i];im[i]=x[2*f+1]*WIN[i];}else re[i]=im[i]=0;}
 fft.run(re,im);
 for(let k=0;k<=N/2;k++){const j=(N-k)%N,lr=(re[k]+re[j])*.5,li=(im[k]-im[j])*.5,rr=(im[k]+im[j])*.5,ri=(re[j]-re[k])*.5;power[k]=.5*(lr*lr+li*li+rr*rr+ri*ri);}
}
function noiseProfile(pcm,o,fft){
 const frames=pcm.length/2,count=o.adaptive?120:36,bins=Array.from({length:BINS},()=>new Float64Array(count)),re=new Float64Array(N),im=new Float64Array(N),p=new Float64Array(BINS),start=Math.max(0,Math.min(frames/RATE-.8,o.profileStart));
 for(let f=0;f<count;f++){const center=Math.trunc(o.adaptive?(f+.5)*frames/count:(start+.8*(f+.5)/count)*RATE);spectrum(read(pcm,center-N/2,N),0,fft,re,im,p);for(let k=0;k<BINS;k++)bins[k][f]=p[k];}
 let result=new Float64Array(BINS);const cap=Math.pow(10,o.floor/10)*N*N/16;
 for(let k=0;k<BINS;k++){bins[k].sort();result[k]=Math.min(cap,bins[k][Math.trunc((count-1)*(o.adaptive?.18:.5))]*(o.adaptive?1.8:1.35));}
 if(o.protect){const safe=result.slice(),near=new Float64Array(13);for(let k=6;k<BINS-6;k++){for(let j=-6;j<=6;j++)near[j+6]=result[k+j];near.sort();safe[k]=Math.min(result[k],Math.max(1e-10,near[6]*3));}result=safe;}
 return result;
}
function ar(x,ch,lo,hi,a){
 const r=[0,0,0,0,0],next=[0,0,0,0];a.fill(0);
 for(let i=lo+4;i<hi;i++){const y=x[i*2+ch];for(let j=0;j<=4;j++)r[j]+=y*x[(i-j)*2+ch];}
 let e=r[0]*1.005+1e-9;
 for(let order=1;order<=4;order++){let z=r[order];for(let j=1;j<order;j++)z-=a[j-1]*r[order-j];const k=clamp(z/e,-.94,.94);for(let j=1;j<order;j++)next[j-1]=a[j-1]-k*a[order-j-1];next[order-1]=k;for(let j=0;j<order;j++)a[j]=next[j];e=Math.max(1e-10,e*(1-k*k));}
}
function repair(x,strength,fine,first,count){
 if(strength<=0)return 0;
 const frames=x.length/2,stride=1024,err=new Float64Array(stride),coeff=new Float64Array(4),marks=new Uint8Array(frames);let total=0;
 for(let ch=0;ch<2;ch++){
  marks.fill(0);
  for(let lo=4;lo<frames-4;lo+=stride){
   const hi=Math.min(frames-4,lo+stride),n=hi-lo;ar(x,ch,Math.max(0,lo-128),Math.min(frames,hi+128),coeff);
   for(let i=lo;i<hi;i++){let f=0,b=0;for(let j=1;j<=4;j++){f+=coeff[j-1]*x[(i-j)*2+ch];b+=coeff[j-1]*x[(i+j)*2+ch];}const v=x[i*2+ch];err[i-lo]=Math.min(Math.abs(v-f),Math.abs(v-b));}
   const mad=err.slice(0,n).sort()[n>>1],limit=Math.max(fine?.00085:.002,Math.max(1e-6,mad)*(fine?8.5-4*strength/100:14-8*strength/100));
   for(let i=lo;i<hi;i++)if(err[i-lo]>limit)marks[i]=1;
  }
  for(let i=4;i<frames-4;){
   if(!marks[i]){i++;continue;}
   const a=i;let b=i;while(b+1<frames-4&&(marks[b+1]||(b+2<frames-4&&marks[b+2])))b++;i=b+1;
   const width=b-a+1;if(width>(fine?5:16))continue;if(fine&&width>3&&!(marks[a]&&marks[b]))continue;
   const l=a-1,r=b+1,y0=x[l*2+ch],y1=x[r*2+ch],span=r-l,m0=Math.fround(y0-x[(l-1)*2+ch]),m1=Math.fround(x[(r+1)*2+ch]-y1);
   let peak=Math.max(Math.abs(y0),Math.abs(y1));for(let k=1;k<=3;k++)peak=Math.max(peak,Math.abs(x[(l-k)*2+ch]),Math.abs(x[(r+k)*2+ch]));
   const bound=peak*1.2+.0001;if(Math.abs(y1-y0)>Math.max(.025,peak*.85)&&width>2)continue;
   for(let k=a;k<=b;k++){const t=(k-l)/span,t2=t*t,t3=t2*t,v=(2*t3-3*t2+1)*y0+(t3-2*t2+t)*span*m0+(-2*t3+3*t2)*y1+(t3-t2)*span*m1;x[k*2+ch]=clamp(v,-bound,bound);}
   if(a>=first&&a<first+count)total++;
  }
 }
 return total;
}
function reduce(x,fft,noise,o){
 if(o.nr<=0)return x;
 const len=x.length/2,out=new Float32Array(x.length),norm=new Float32Array(len),re=new Float64Array(N),im=new Float64Array(N),p=new Float64Array(BINS),prev=new Float64Array(BINS).fill(1),target=new Float64Array(BINS),gains=new Float64Array(BINS),gmin=Math.pow(10,-o.nr/20),fr=Math.fround;let prevEnergy=0;
 for(let at=-N+HOP;at<len;at+=HOP){
  spectrum(x,at,fft,re,im,p);let energy=0;for(let k=1;k<BINS;k++)energy+=p[k];
  const attack=o.protect&&prevEnergy>1e-10&&energy>2.3*prevEnergy;prevEnergy=energy;
  for(let k=0;k<BINS;k++){
   const q=p[k],f=k*RATE/N;let g=Math.sqrt(Math.max(gmin*gmin,1-1.25*noise[k]/Math.max(1e-18,q)));
   if(o.band>0)g=1-(1-g)*clamp((f-o.band+250)/500,0,1);
   if(o.protect){const side=(p[Math.max(0,k-3)]+p[Math.min(BINS-1,k+3)])*.5;if(q>side*5&&q>noise[k]*2)g=Math.max(g,.92);if(attack&&q>noise[k]*2)g=Math.max(g,.78);}
   target[k]=g;
  }
  for(let k=0;k<BINS;k++){let g=target[k];if(k>0&&k<BINS-1)g=Math.max(g*.92,(target[k-1]+2*g+target[k+1])*.25);g=prev[k]+(g-prev[k])*(g>prev[k]?.85:.38);prev[k]=g;gains[k]=g;}
  for(let k=0;k<N;k++){const g=gains[Math.min(k,N-k)];re[k]*=g;im[k]*=g;}
  fft.run(re,im,true);
  for(let i=0;i<N;i++){const z=at+i;if(z<0||z>=len)continue;const w=WIN[i];out[z*2]+=fr(re[i]*w);out[z*2+1]+=fr(im[i]*w);norm[z]+=fr(w*w);}
 }
 for(let i=0;i<len;i++){const w=norm[i];if(w>1e-8){out[2*i]/=w;out[2*i+1]/=w;}}
 return out;
}
function musicClean(pcm,o,profile,span){
 const frames=pcm.length/2,out=new Int16Array(pcm.length),fft=new Fft(N),noise=o.nr>0?noiseProfile(profile,o,fft):null;let clicks=0,crackles=0;
 for(let i=0;i<frames;i+=CHUNK){
  const n=Math.min(CHUNK,frames-i);let x=read(pcm,i-PAD,n+2*PAD);
  clicks+=repair(x,o.click,false,PAD,n);crackles+=repair(x,o.crackle,true,PAD,n);x=reduce(x,fft,noise,o);
  for(let j=0;j<n*2;j++)out[i*2+j]=sample16(x[PAD*2+j]);
  report(span[0]+(span[1]-span[0])*(i+n)/frames);
 }
 return {pcm:out,clicks,crackles};
}

// ---------- Hizalama ve ölçüm ----------
function lagOf(a,b){
 const duration=a.length/2/RATE,pad=9600,n=Math.trunc(Math.min(96000,Math.max(0,(duration-.65)*RATE))),start=Math.trunc(Math.min(RATE*12,Math.max(pad,(duration*RATE-n)/2)));
 if(n<12000||duration*RATE<start+n+pad)return 0;
 const seg=(p,s,c)=>{const o=new Float32Array(c);for(let i=0;i<c;i++){const k=(s+i)*2;if(k>=0&&k+1<p.length)o[i]=(p[k]+p[k+1])/65536;}return o;};
 const x=seg(a,start,n),y=seg(b,start-pad,n+2*pad);let best=0,score=-1;
 const rate=(lag,step)=>{let xy=0,xx=0,yy=0;for(let i=0;i<n;i+=step){const u=x[i],v=y[i+pad+lag];xy+=u*v;xx+=u*u;yy+=v*v;}const z=xy/Math.sqrt(Math.max(1e-20,xx*yy));if(z>score){score=z;best=lag;}};
 for(let lag=-pad;lag<=pad;lag+=8)rate(lag,12);
 const c=best;for(let lag=Math.max(-pad,c-8);lag<=Math.min(pad,c+8);lag++)rate(lag,2);
 return score>.35?best:0;
}
function shift(pcm,lag,frames){const out=new Int16Array(frames*2),from=lag*2;for(let i=Math.max(0,-from);i<out.length&&i+from<pcm.length;i++)out[i]=pcm[i+from];return out;}
function compare(a,b,quiet){
 const size=a.length,d=new Int16Array(size),from=Math.trunc(quiet*RATE)*2,to=from+Math.trunc(.8*RATE)*2;let xx=0,yy=0,dd=0,xy=0,qx=0,qy=0,pa=0,pb=0,pd=0,clipped=0;
 for(let i=0;i<size;i++){const p=a[i],q=b[i],r=p-q;d[i]=r<-32768?-32768:r>32767?32767:r;xx+=p*p;yy+=q*q;dd+=r*r;xy+=p*q;const u=Math.abs(p),v=Math.abs(q),w=Math.abs(r);if(u>pa)pa=u;if(v>pb)pb=v;if(w>pd)pd=w;if(v>=32767)clipped++;if(i>=from&&i<to){qx+=p*p;qy+=q*q;}}
 const s=32768*32768,s1={rmsA:db(xx/s/size),rmsB:db(yy/s/size),rmsD:db(dd/s/size),quiet:db(qx/s)-db(qy/s),corr:xy/Math.sqrt(Math.max(1e-30,xx*yy)),peakA:db(pa*pa/s),peakB:db(pb*pb/s),peakD:db(pd*pd/s),clipped};
 const fft=new Fft(N),re=new Float64Array(N),im=new Float64Array(N),e=[new Float64Array(5),new Float64Array(5)];
 for(let t=0;t<64;t++){const at=Math.trunc((t+.5)*size/2/64)-1024;[a,b].forEach((src,m)=>{const v=read(src,at,N);for(let j=0;j<N;j++){re[j]=WIN[j]*v[j*2];im[j]=WIN[j]*v[j*2+1];}fft.run(re,im);for(let k=1;k<1024;k++){const hz=k*RATE/N,z=hz<200?0:hz<1000?1:hz<3000?2:hz<6000?3:4;e[m][z]+=re[k]*re[k]+im[k]*im[k]+re[N-k]*re[N-k]+im[N-k]*im[N-k];}});}
 s1.bands=Array.from(e[1],(v,i)=>db(v)-db(e[0][i]));
 return {diff:d,stats:s1};
}
function inspect(pcm){
 const frames=pcm.length/2,peaks=new Float32Array(1500),window=Math.trunc(RATE*.8);let min=Infinity,quiet=0,sum=0,win=0,count=0;
 for(let f=0;f<frames;f++){const l=pcm[f*2]/32768,r=pcm[f*2+1]/32768,m=Math.max(Math.abs(l),Math.abs(r)),e=(l*l+r*r)/2,k=Math.min(1499,Math.trunc(f*1500/frames));if(m>peaks[k])peaks[k]=m;sum+=e;win+=e;
  if(++count>=window){const rms=win/count,t=(f+1-count)/RATE;if(rms>1e-7&&t>.15&&t+.8<frames/RATE-.15&&rms<min){min=rms;quiet=t;}count=0;win=0;}}
 return {peaks,quiet,rms:10*Math.log10(Math.max(1e-12,sum/frames)),seconds:frames/RATE};
}
// Kayda göre öneri: sessiz bölümün seviyesi ve tiz ağırlığı.
function advise(pcm,quiet,whole){
 const total=pcm.length/2,frames=Math.trunc(Math.min(total,RATE*.8)),start=Math.max(0,Math.min(total-frames,Math.trunc(quiet*RATE))),x=read(pcm,start,frames),fft=new Fft(N),re=new Float64Array(N),im=new Float64Array(N);let power=0,hi=0,all=0;
 for(const v of x)power+=v*v;const q=db(power/x.length);
 for(let pos=0;pos+N<=frames;pos+=HOP){for(let j=0;j<N;j++){re[j]=x[(pos+j)*2]*WIN[j];im[j]=x[(pos+j)*2+1]*WIN[j];}fft.run(re,im);for(let k=1;k<1024;k++){const e=re[k]*re[k]+im[k]*im[k]+re[N-k]*re[N-k]+im[N-k]*im[N-k];all+=e;if(k*RATE/N>=3000)hi+=e;}}
 return {quietRms:q,strong:whole-q>25||q<-72||whole-q<10||hi/Math.max(1e-20,all)>.55};
}
function spectrogram(pcm,from,to,width,height,maxHz){
 const fft=new Fft(N),re=new Float64Array(N),im=new Float64Array(N),out=new Uint8Array(width*height),a=from*RATE,span=(to-from)*RATE;
 for(let x=0;x<width;x++){const v=read(pcm,Math.trunc(a+(x+.5)*span/width)-N/2,N);for(let j=0;j<N;j++){re[j]=(v[j*2]+v[j*2+1])*.5*WIN[j];im[j]=0;}fft.run(re,im);
  for(let y=0;y<height;y++){const lo=(height-1-y)*maxHz/height*N/RATE,hi=Math.max(lo+1,(height-y)*maxHz/height*N/RATE);let m=0;for(let k=Math.trunc(lo);k<hi&&k<N/2;k++)m=Math.max(m,re[k]*re[k]+im[k]*im[k]);out[y*width+x]=clamp((db(m*16/N/N)+100)/90*255,0,255);}
  if(x%64===0)report(100*x/width);}
 return out;
}

async function clean(pcm,o,source,quiet){
 // source: 3 saniyelik denemede gürültü örneğinin alındığı tam kayıt.
 const frames=pcm.length/2,len=frames/RATE,local=source?inspect(pcm).quiet:quiet;let result,lag=0,extra={};
 if(o.engine==="music"){
  let input=pcm;const external=o.cut>0||o.hum||o.rumble>0||o.declip;
  if(external){report(0,"Ek filtreler uygulanıyor");input=await filter(pcm,classic({...o,click:0,nr:0},false,0,0),[0,35]);}
  report(external?35:0,"Müzik korunarak temizleniyor");
  extra=musicClean(input,{...o,profileStart:quiet},source||input,[external?35:0,88]);result=extra.pcm;lag=external?lagOf(pcm,result):0;
 }else{
  report(0,"Temizleniyor");const st=source?local:quiet,sample=Math.max(0,Math.min(.8,len-st));
  result=await filter(pcm,o.engine==="gentle"?GENTLE:classic(o,!o.adaptive&&sample>.15,st,sample),[2,88]);lag=lagOf(pcm,result);
 }
 report(90,"Sonuç ölçülüyor");
 const out=shift(result,lag,frames),q=compare(pcm,out,local);
 return {pcm:out,diff:q.diff,stats:{...q.stats,lag,clicks:extra.clicks,crackles:extra.crackles}};
}

// ---------- Transpoze ----------
let rbReady=null;
function rubber(){return rbReady||(rbReady=(async()=>{report(0,"Transpoze motoru hazırlanıyor");const [,w]=await Promise.all([loadScript("rbJs"),library("rbWasm")]);return rubberband.RubberBandInterface.initialize(await WebAssembly.compile(w));})().catch(e=>{rbReady=null;throw e;}));}
async function transpose(pcm,cent){
 if(Math.abs(cent)<1e-4)return pcm.slice();
 const rb=await rubber(),frames=pcm.length/2,out=new Int16Array(pcm.length),opts=16777216|33554432|268435456;
 const st=rb.rubberband_new(RATE,2,opts,1,Math.pow(2,cent/1200)),block=4096,big=65536,ptr=rb.malloc(8),ch=[rb.malloc(big*4),rb.malloc(big*4)];
 try{
  ch.forEach((p,i)=>rb.memWritePtr(ptr+i*4,p));rb.rubberband_set_max_process_size(st,block);rb.rubberband_set_expected_input_duration(st,frames);
  const feed=(i,n)=>{const l=new Float32Array(n),r=new Float32Array(n);for(let j=0;j<n;j++){l[j]=pcm[(i+j)*2]/32768;r[j]=pcm[(i+j)*2+1]/32768;}rb.memWrite(ch[0],l);rb.memWrite(ch[1],r);};
  report(0,"Kayıt inceleniyor");
  for(let i=0;i<frames;i+=block){const n=Math.min(block,frames-i);feed(i,n);rb.rubberband_study(st,ptr,n,i+n>=frames?1:0);if(i%(block*64)===0)report(30*i/frames);}
  report(30,"Transpoze ediliyor");let w=0;
  for(let i=0;i<frames;i+=block){const n=Math.min(block,frames-i);feed(i,n);rb.rubberband_process(st,ptr,n,i+n>=frames?1:0);
   for(;;){const have=rb.rubberband_available(st);if(have<1)break;const got=rb.rubberband_retrieve(st,ptr,Math.min(have,big));if(got<1)break;const l=rb.memReadF32(ch[0],got),r=rb.memReadF32(ch[1],got);for(let j=0;j<got&&w<frames;j++,w++){out[w*2]=sample16(l[j]);out[w*2+1]=sample16(r[j]);}}
   if(i%(block*16)===0)report(30+70*i/frames);}
 }finally{ch.forEach(p=>rb.free(p));rb.free(ptr);rb.rubberband_delete(st);}
 return out;
}

const OPS={
 async open({file,limit}){const pcm=await decode(file,limit);report(95,"Dalga formu çiziliyor");return {pcm,info:inspect(pcm)};},
 async clean({pcm,options,source,quiet}){const r=await clean(pcm,options,source,quiet);return {...r,info:inspect(r.pcm),diffInfo:inspect(r.diff)};},
 async transpose({pcm,cent}){const r=await transpose(pcm,cent);return {pcm:r,info:inspect(r)};},
 async encode({pcm,format}){return {data:await encode(pcm,format)};},
 async spectrogram({pcm,from,to,width,height,maxHz}){return {image:spectrogram(pcm,from,to,width,height,maxHz)};},
 async inspect({pcm}){return {info:inspect(pcm)};},
 async advise({pcm,quiet,rms}){return advise(pcm,quiet,rms);}
};
onmessage=async({data})=>{
 job=data.id;
 try{const r=await OPS[data.op](data),move=new Set();for(const v of Object.values(r))if(ArrayBuffer.isView(v)&&v.buffer!==data.pcm?.buffer)move.add(v.buffer);postMessage({id:data.id,type:"done",result:r},[...move]);}
 catch(e){const text=String(e&&e.message||e);postMessage({id:data.id,type:"error",message:/out of memory|allocation|memory access|cannot enlarge|array length/i.test(text)?"Bellek yetmedi. Daha kısa bir kayıtla ya da Windows uygulamasıyla dene.":text});}
};
