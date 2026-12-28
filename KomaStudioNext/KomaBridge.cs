using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Globalization;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace SesStudio {
 public partial class Studio {
  sealed class SessionTrack {
   public string Id,Name,File,Kind,OriginalPath,SavedPath;public WaveData Data;
   public double Seconds;
   public override string ToString(){return Kind+"  |  "+Name+"  ·  "+Time(Seconds);}
  }
  readonly Panel komaPage=new Panel();
  readonly Label komaTitle=Heading("Perde ve nota",18);
  readonly Button tabK=new StudioButton(),tabC=new StudioButton(),tabM=new StudioButton(),analyzeBtn=new StudioButton(),restoreAsset=new StudioButton(),exportAsset=new StudioButton(),openAsset=new StudioButton();
  readonly ComboBox sessionChoice=new StudioCombo(),afterDownload=new StudioCombo();
  readonly Label komaState=new Label(),webPlaceholder=new Label();
  readonly Panel webHost=new Panel();
  readonly List<SessionTrack> sessionTracks=new List<SessionTrack>();
  readonly Dictionary<string,SessionTrack> sessionByPcm=new Dictionary<string,SessionTrack>(StringComparer.OrdinalIgnoreCase);
  readonly JavaScriptSerializer json=new JavaScriptSerializer();
  SessionTrack currentBase,currentAnalysis,pendingTrack;
  WebView2 web;
  bool analysisLoading,webReady,webStarting,autoAnalyzeOnReady,komaBuilt,reloadForAnalysis;
  string requestedId;
  static string testTrace; static void TraceTest(string s){if(testTrace!=null)try{File.AppendAllText(testTrace,DateTime.Now.ToString("HH:mm:ss.fff")+" "+s+Environment.NewLine);}catch{}}
  readonly int uiThread=System.Threading.Thread.CurrentThread.ManagedThreadId;
  void EnsureStudioContext(){if(System.Threading.Thread.CurrentThread.ManagedThreadId!=uiThread)throw new InvalidOperationException("Makam Studio UI thread required.");if(!(System.Threading.SynchronizationContext.Current is WindowsFormsSynchronizationContext))System.Threading.SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());}
  const string LocalOrigin="https://makam.local/";
  SessionTrack ChosenTrack {get{return sessionChoice.SelectedItem as SessionTrack;}}
  static string SafeStem(string s){foreach(char c in Path.GetInvalidFileNameChars())s=s.Replace(c,'_');s=s.Trim(' ','.');if(s.Length>90)s=s.Substring(0,90);return s.Length==0?"Kayit":s;}
  void BuildKoma(){
   var layout=Table(1,3,Bg);AbsRow(layout,44);AbsRow(layout,26);FlexRow(layout);komaPage.Controls.Add(layout);
   var toolbar=Table(4,1,Bg);FlexCol(toolbar);AbsCol(toolbar,136);AbsCol(toolbar,106);AbsCol(toolbar,116);
   toolbar.Controls.Add(komaTitle,0,0);
   Style(analyzeBtn,"Analiz et",false);ModernIcon(analyzeBtn,"refresh");
   Style(restoreAsset,"Temizle",false);ModernIcon(restoreAsset,"wave");
   Style(exportAsset,"Dışa aktar",false);ModernIcon(exportAsset,"export");
   toolbar.Controls.Add(analyzeBtn,1,0);toolbar.Controls.Add(restoreAsset,2,0);toolbar.Controls.Add(exportAsset,3,0);layout.Controls.Add(toolbar,0,0);
   komaState.Dock=DockStyle.Fill;komaState.TextAlign=ContentAlignment.MiddleLeft;komaState.ForeColor=Muted;komaState.Padding=new Padding(0);komaState.Text="Bir kayıt seç.";komaState.AutoEllipsis=true;layout.Controls.Add(komaState,0,1);
   webHost.Dock=DockStyle.Fill;webHost.BackColor=Bg;layout.Controls.Add(webHost,0,2);
   webPlaceholder.Text="Perde çalışma alanı hazırlanıyor…";webPlaceholder.ForeColor=Muted;webPlaceholder.Dock=DockStyle.Fill;webPlaceholder.TextAlign=ContentAlignment.MiddleCenter;webHost.Controls.Add(webPlaceholder);
   sessionChoice.SelectedIndexChanged+=(a,b)=>RefreshKoma();
   analyzeBtn.Click+=async(a,b)=>await AnalyzeSelected();
   restoreAsset.Click+=async(a,b)=>await OpenAsRestoration(ChosenTrack);
   exportAsset.Click+=async(a,b)=>await ExportSelectedAsset();
   komaBuilt=true;RefreshKoma();
  }
  void RefreshKoma(){
   if(!komaBuilt)return;bool enabled=!busy&&!analysisLoading;
   analyzeBtn.Enabled=enabled&&webReady&&ChosenTrack!=null;restoreAsset.Enabled=enabled&&ChosenTrack!=null;exportAsset.Enabled=enabled&&ChosenTrack!=null;
   afterDownload.Enabled=enabled;cancel.Enabled=busy||analysisLoading;
   if(activePage==4&&(webReady||webStarting))komaState.Text=webReady?"Çaldığın ya da söylediğin perde büyük harflerle görünür.":"Canlı dinleme hazırlanıyor…";
   if(activePage==5)komaState.Text=webReady||!webStarting?"":"Metronom hazırlanıyor…";
   if(!analysisLoading&&!busy&&activePage==3){
    if(!webReady)komaState.Text=webStarting?"Perde çalışma alanı hazırlanıyor…":komaState.Text;
    else if(ChosenTrack==null)komaState.Text="Oturumdan bir kayıt seç.";
    else if(currentAnalysis==ChosenTrack)komaState.Text=ChosenTrack.Kind+"  ·  "+ChosenTrack.Name;
    else komaState.Text=ChosenTrack.Name+"  ·  Analiz bekliyor";
   }RefreshShell();UpdateDownloadActions();
  }
  SessionTrack AddSession(string pcm,string name,string kind,double seconds,bool move=false){
   SessionTrack existing;if(sessionByPcm.TryGetValue(pcm,out existing)){SelectSession(existing);return existing;}
   // Working PCM already lives in the isolated session folder. Register that file instead of copying it.
   string dest=pcm;string root=Path.GetFullPath(scratch).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
   if(!Path.GetFullPath(pcm).StartsWith(root,StringComparison.OrdinalIgnoreCase)){dest=Path.Combine(scratch,"asset_"+Guid.NewGuid().ToString("N")+".wav");File.Copy(pcm,dest);}
   var t=new SessionTrack{Id=Guid.NewGuid().ToString("N"),File=dest,Name=name,Kind=kind,Seconds=seconds};
   sessionTracks.Add(t);sessionByPcm[dest]=t;sessionByPcm[pcm]=t;
   sessionChoice.Items.Add(t);sessionList.Items.Add(t);SelectSession(t);return t;
  }
  void SelectSession(SessionTrack t){
   if(t==null||!sessionChoice.Items.Contains(t))return;
   selectionSync=true;try{sessionChoice.SelectedItem=t;sessionList.SelectedItem=t;pendingTrack=t;}finally{selectionSync=false;}
  }
  void RegisterSource(string input){
   SessionTrack t;if(sessionByPcm.TryGetValue(input,out t)){sessionByPcm[orig]=t;currentBase=t;t.Data=ad;SelectSession(t);return;}
   currentBase=AddSession(orig,Path.GetFileNameWithoutExtension(input),"Orijinal",ad.Seconds);currentBase.Data=ad;currentBase.OriginalPath=input;
  }
  SessionTrack RegisterClean(string path,string model){
   try{var t=AddSession(path,(currentBase==null?"Kayıt":currentBase.Name)+" · "+model,"Temizlenmiş",bd.Seconds);t.Data=bd;return t;}
   catch(Exception ex){Log("Oturum kaydı: "+ex.Message);info.Text="Sonuç hazır, analiz kaydı eklenemedi.";return null;}
  }
  async Task KomaPick(){await OpenLocalFiles();}
  async Task OpenKoma(bool autoAnalyze){EnsureStudioContext();
   if(busy||analysisLoading)return;bool fromNative=activePage==0||activePage==2||activePage>=4;
   if(fromNative){var asset=NativeAsset();if(asset!=null)SelectSession(asset);else if(currentBase!=null)SelectSession(currentBase);CapturePosition();pendingSeek=cursor;pendingPlay=playing;}
   else {pendingSeek=0;pendingPlay=false;}
   Pause();ViewPage(3);
   if(ChosenTrack==null&&sessionTracks.Count>0)SelectSession(sessionTracks.Last());
   if(web==null||(!webReady&&!webStarting)){autoAnalyzeOnReady=autoAnalyze;await InitializeKoma();}
   else if(webReady&&autoAnalyze&&ChosenTrack!=null&&currentAnalysis!=ChosenTrack)await AnalyzeSelected();
   else if(!webReady&&autoAnalyze)autoAnalyzeOnReady=true;
   else if(webReady&&currentAnalysis==ChosenTrack&&fromNative&&currentAnalysis!=null){Transport("seek",pendingSeek);if(pendingPlay)Transport("play");pendingSeek=0;pendingPlay=false;}
   RefreshKoma();
  }
  /// <summary>Canlı dinleme, perde sayfasının ayrı bir görünümüdür; aynı WebView kullanılır.</summary>
  async Task OpenLive(){EnsureStudioContext();
   if(busy||analysisLoading)return;Pause();ViewPage(4);
   if(web==null||(!webReady&&!webStarting)){autoAnalyzeOnReady=false;await InitializeKoma();}
  }
  async Task OpenMetronome(){EnsureStudioContext();
   if(busy||analysisLoading)return;Pause();ViewPage(5);
   if(web==null||(!webReady&&!webStarting)){autoAnalyzeOnReady=false;await InitializeKoma();}
  }
  async void SetMetronome(bool on){if(webReady&&web!=null&&!closed)try{await web.CoreWebView2.ExecuteScriptAsync("window.studioMetro("+(on?"true":"false")+");");}catch{}}
  async void ToggleMetronome(){if(webReady&&web!=null&&!closed)try{await web.CoreWebView2.ExecuteScriptAsync("document.getElementById('studioMetro').contentWindow.metroDegistir();");}catch{}}
  async void SetLive(bool on){if(webReady&&web!=null&&!closed)try{await web.CoreWebView2.ExecuteScriptAsync("window.studioLive("+(on?"true":"false")+");");}catch{}}
  async Task InitializeKoma(){EnsureStudioContext();
   if(webStarting||closed)return;webStarting=true;webReady=false;RefreshKoma();
   try{
    string package=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"KomaStudioNext"),html=Path.Combine(package,"koma","desktop.html");
    if(!File.Exists(html))throw new IOException("KomaStudio/koma/desktop.html bulunamadı.");
    File.Copy(html,Path.Combine(scratch,"index.html"),true);string metro=Path.Combine(package,"koma","metronom.html");if(File.Exists(metro))File.Copy(metro,Path.Combine(scratch,"metronom.html"),true);
    if(web!=null){web.Dispose();web=null;}
    web=new WebView2{Dock=DockStyle.Fill,DefaultBackgroundColor=Bg};webHost.Controls.Add(web);web.BringToFront();
    var options=new CoreWebView2EnvironmentOptions("--disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows --autoplay-policy=no-user-gesture-required");var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(package,"WebViewProfile"),options);
    if(closed)return;await web.EnsureCoreWebView2Async(env);if(closed)return;
    var core=web.CoreWebView2;
    core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.IsStatusBarEnabled=false;core.Settings.IsWebMessageEnabled=true;
    core.SetVirtualHostNameToFolderMapping("makam.local",scratch,CoreWebView2HostResourceAccessKind.DenyCors);
    core.NavigationStarting+=(s,e)=>{if(!e.Uri.StartsWith(LocalOrigin,StringComparison.OrdinalIgnoreCase)&&e.Uri!="about:blank")e.Cancel=true;};
    core.NewWindowRequested+=(s,e)=>e.Handled=true;
    core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
    core.WebResourceRequested+=(s,e)=>{string u=e.Request.Uri;if((u.StartsWith("https://",StringComparison.OrdinalIgnoreCase)||u.StartsWith("http://",StringComparison.OrdinalIgnoreCase))&&!u.StartsWith(LocalOrigin,StringComparison.OrdinalIgnoreCase))e.Response=env.CreateWebResourceResponse(new MemoryStream(new byte[0]),403,"Offline","Content-Type: text/plain");};
    core.WebMessageReceived+=OnStudioMessage;
    core.NavigationCompleted+=(s,e)=>{if(!e.IsSuccess){analysisLoading=false;webStarting=false;webReady=false;progress.Style=ProgressBarStyle.Blocks;webPlaceholder.Text="Koma Ölçer yüklenemedi: "+e.WebErrorStatus;webPlaceholder.BringToFront();komaState.Text=webPlaceholder.Text;RefreshKoma();}};
    core.DownloadStarting+=OnKomaDownload;
    core.Navigate(LocalOrigin+"index.html?session="+Guid.NewGuid().ToString("N"));
   }catch(Exception ex){webReady=webStarting=false;webPlaceholder.Text="Koma Ölçer açılamadı: "+ex.Message;webPlaceholder.BringToFront();komaState.Text=webPlaceholder.Text;Log(ex.ToString());RefreshKoma();}
  }
  void OnStudioMessage(object sender,CoreWebView2WebMessageReceivedEventArgs e){
   if(closed||!e.Source.StartsWith(LocalOrigin,StringComparison.OrdinalIgnoreCase))return;
   string msg;try{msg=e.TryGetWebMessageAsString();}catch{return;}TraceTest("Web message "+msg);
   try{BeginInvoke(new Action(async ()=>await HandleStudioMessage(msg)));}catch{}
  }
  async Task HandleStudioMessage(string msg){EnsureStudioContext();try{
    if(msg=="ready"){webReady=true;webStarting=false;if(reloadForAnalysis){reloadForAnalysis=false;analysisLoading=false;currentAnalysis=null;}web.BringToFront();RefreshKoma();if(activePage==4)SetLive(true);if(activePage==5)SetMetronome(true);if(autoAnalyzeOnReady&&activePage==3){autoAnalyzeOnReady=false;await AnalyzeSelected();}return;}
    if(msg=="pick"){if(komaPage.Visible)await KomaPick();return;}if(msg.StartsWith("player|")){HandlePlayerMessage(msg);return;}
    if(msg.StartsWith("loaded|")){string id=msg.Substring(7);if(id!=requestedId)return;currentAnalysis=sessionTracks.FirstOrDefault(t=>t.Id==id);analysisLoading=false;requestedId=null;webTime=0;webDuration=currentAnalysis==null?0:Math.Min(600,currentAnalysis.Seconds);webPlaying=webMono=false;progress.Style=ProgressBarStyle.Blocks;progress.Value=0;info.Text="Perde ve nota analizi hazır.";RefreshKoma();if(currentAnalysis!=null){await web.CoreWebView2.ExecuteScriptAsync("window.studioTransport(\"volume\","+ (volume.Value/100.0).ToString(CultureInfo.InvariantCulture)+");window.studioTransport(\"speed\","+SelectedSpeed().ToString(CultureInfo.InvariantCulture)+");window.studioTransport(\"repeat\","+(repeat?"1":"0")+");window.studioTransport(\"seek\","+pendingSeek.ToString(CultureInfo.InvariantCulture)+");"+(pendingPlay?"window.studioTransport(\"play\",0);":""));}pendingSeek=0;pendingPlay=false;return;}
    if(msg.StartsWith("error|")){analysisLoading=false;requestedId=null;progress.Style=ProgressBarStyle.Blocks;progress.Value=0;currentAnalysis=null;pendingSeek=0;pendingPlay=false;webPlaying=webMono=false;RefreshKoma();komaState.Text=info.Text=msg.Substring(6);return;}
    if(msg.StartsWith("transpose|")){
     var p=msg.Split('|');double cent;var t=p.Length==3?sessionTracks.FirstOrDefault(x=>x.Id==p[1]):null;
     if(t!=null&&t==currentAnalysis&&ChosenTrack==t&&Double.TryParse(p[2],NumberStyles.Float,CultureInfo.InvariantCulture,out cent))await TransposeAsset(t,cent,true);
     else await WebStatus("Önce seçilen kaydı analiz et.");
    }
   }catch(Exception ex){info.Text=ex.Message;Log(ex.ToString());}
  }
  async Task AnalyzeSelected(){EnsureStudioContext();
   var t=ChosenTrack;TraceTest("AnalyzeSelected "+(t==null?"null":t.Name)+" busy="+busy+" loading="+analysisLoading+" ready="+webReady+" closed="+closed);if(t==null||busy||analysisLoading||!webReady||closed)return;
   analysisLoading=true;requestedId=t.Id;currentAnalysis=null;webPlaying=webMono=false;webTime=0;webDuration=0;info.Text="Perde ve nota analizi yapılıyor…";komaState.Text="Analiz ediliyor: "+t.Name;progress.Style=ProgressBarStyle.Marquee;RefreshKoma();
   try{TraceTest("Calling studioOpen");await web.CoreWebView2.ExecuteScriptAsync("window.studioOpen("+json.Serialize(LocalOrigin+Uri.EscapeDataString(Path.GetFileName(t.File)))+","+json.Serialize(t.Name)+","+json.Serialize(t.Id)+");");TraceTest("Returned from studioOpen call");}
   catch(Exception ex){analysisLoading=false;requestedId=null;progress.Style=ProgressBarStyle.Blocks;info.Text=ex.Message;RefreshKoma();}
  }
  void CancelAnalysis(){
   if(!analysisLoading)return;analysisLoading=false;requestedId=null;currentAnalysis=null;pendingSeek=0;pendingPlay=false;webPlaying=webMono=false;autoAnalyzeOnReady=false;reloadForAnalysis=false;webReady=false;webStarting=true;progress.Style=ProgressBarStyle.Blocks;progress.Value=0;info.Text="Analiz iptal edildi.";try{if(web!=null&&web.CoreWebView2!=null)web.CoreWebView2.Reload();}catch{webStarting=false;}RefreshKoma();
  }
  async void PauseKoma(){EnsureStudioContext();if(webReady&&web!=null&&!closed)try{await web.CoreWebView2.ExecuteScriptAsync("window.studioPause();");}catch{}}
  async Task WebStatus(string s){EnsureStudioContext();if(webReady&&web!=null&&!closed)try{await web.CoreWebView2.ExecuteScriptAsync("window.studioStatus("+json.Serialize(s)+");");}catch{}}
  void DisposeKoma(){if(web!=null){try{web.Dispose();}catch{}web=null;}}
  async Task ExportSelectedAsset(){EnsureStudioContext();
   var t=ChosenTrack;if(t==null||busy||analysisLoading)return;
   using(var d=new SaveFileDialog{Title="Oturum kaydını sakla",InitialDirectory=DefaultAudioFolder(),Filter="WAV (PCM, kayıpsız)|*.wav|FLAC (kayıpsız)|*.flac|MP3|*.mp3",FileName=SafeStem(t.Name)+".wav",OverwritePrompt=true}){
    if(d.ShowDialog(this)!=DialogResult.OK)return;string dst=d.FileName,ext=Path.GetExtension(dst).ToLowerInvariant(),tmp=Path.Combine(Path.GetDirectoryName(dst),".makam_"+Guid.NewGuid().ToString("N")+ext);
    Busy(true,"Kayıt dışa aktarılıyor…");try{if(ext==".wav")await Task.Run(()=>File.Copy(t.File,tmp));else if(await Run(Engine.Tool("ffmpeg.exe"),Engine.Join("-hide_banner","-loglevel","error","-nostdin","-y","-i",t.File,"-c:a",ext==".flac"?"flac":"libmp3lame",tmp))!=0)throw new IOException("Dışa aktarım başarısız.");if(cancelled)throw new OperationCanceledException();if(File.Exists(dst))File.Replace(tmp,dst,null);else File.Move(tmp,dst);t.SavedPath=dst;info.Text="Kaydedildi: "+dst;}catch(Exception ex){info.Text=cancelled?"İptal edildi":ex.Message;}finally{Delete(tmp);Busy(false,info.Text);}
   }
  }
  void OnKomaDownload(object sender,CoreWebView2DownloadStartingEventArgs e){
   if(closed){e.Cancel=true;return;}
   var def=e.GetDeferral();e.Handled=true;BeginInvoke(new Action(()=>{try{
    string name=Path.GetFileName(e.ResultFilePath),ext=Path.GetExtension(name);
    using(var dlg=new SaveFileDialog{Title="Koma Ölçer | Dosyayı kaydet",InitialDirectory=IsAudioExtension(ext)?DefaultAudioFolder():String.Empty,FileName=name,Filter="Dosya (*"+ext+")|*"+ext+"|Tüm dosyalar|*.*",OverwritePrompt=true}){
     if(dlg.ShowDialog(this)==DialogResult.OK){e.ResultFilePath=dlg.FileName;info.Text="Dışa aktarılıyor: "+dlg.FileName;}else e.Cancel=true;
    }
   }catch{e.Cancel=true;}finally{def.Complete();}}));
  }
  async Task<SessionTrack> TransposeAsset(SessionTrack t,double cent,bool analyze){EnsureStudioContext();
   if(t==null||busy||analysisLoading||Double.IsNaN(cent)||Double.IsInfinity(cent)||Math.Abs(cent)>3600)return null;
   PauseKoma();Busy(true,"Tam stereo kayıt transpoze ediliyor…");string output=NewWav();SessionTrack result=null;
   try{
    long frames;using(var p=new Pcm16(t.File))frames=p.Frames;
    string ratio=Math.Pow(2,cent/1200.0).ToString("0.0000000000",CultureInfo.InvariantCulture);
    if(Math.Abs(cent)<0.0001)await Task.Run(()=>File.Copy(t.File,output));
    else{
     string filter="rubberband=tempo=1:pitch="+ratio+":formant=preserved:channels=together,apad,atrim=end_sample="+frames.ToString(CultureInfo.InvariantCulture);
     string args=Engine.Join("-hide_banner","-loglevel","error","-nostdin","-y","-progress","pipe:1","-nostats","-i",t.File,"-af",filter,"-ac","2","-ar","48000","-c:a","pcm_s16le",output);
     if(await Run(Engine.Tool("ffmpeg.exe"),args,line=>{long us;if(line.StartsWith("out_time_us=")&&Int64.TryParse(line.Substring(12),out us))ShowProgress((int)(us/1000000.0/Math.Max(.01,t.Seconds)*100));})!=0)throw new IOException("Transpoze tamamlanamadı. FFmpeg rubberband filtresini kontrol et.");
    }
    if(cancelled)throw new OperationCanceledException();
    using(var p=new Pcm16(output)){if(p.Frames!=frames||p.Rate!=48000)throw new IOException("Transpoze edilen kaydın süresi kaynakla uyuşmuyor.");}
    var wave=await Task.Run(()=>WaveData.Read(output));result=AddSession(output,t.Name+" · "+cent.ToString("+0.0;-0.0;0.0",CultureInfo.InvariantCulture)+" cent","Transpoze",t.Seconds,true);result.Data=wave;output=null;
    bool kept=await KeepResult(result,t.Name,"Transpoze "+cent.ToString("+0.0;-0.0;0.0",CultureInfo.InvariantCulture)+" cent");
    info.Text="Transpoze tamamlandı; yeni kayıt oturuma eklendi."+(kept?" Saklandı: "+ArchiveFolderName:" Otomatik saklanamadı; dışa aktar.");
    await WebStatus("Tam stereo kayıt oturuma eklendi. Orijinal ve önceki temiz kayıtlar korunuyor.");
   }catch(Exception ex){info.Text=cancelled?"İptal edildi":ex.Message;Log(ex.ToString());}
   finally{Delete(output);Busy(false,info.Text);}
   EnsureStudioContext();TraceTest("Transpose done: "+(result==null?"null":result.Name)+" page="+komaPage.Visible+" analyze="+analyze);if(result!=null&&analyze&&activePage==3){SelectSession(result);await AnalyzeSelected();}
   return result;
  }
  // Test only on generated isolated tones; no network and no AI inference.
  static void WriteTestSignal(string path){const int r=48000,n=144000;using(var w=new BinaryWriter(File.Create(path))){
    w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(36+n*4);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)2);w.Write(r);w.Write(r*4);w.Write((short)4);w.Write((short)16);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(n*4);
    for(int i=0;i<n;i++){double f=i<96000?440:493.883;short x=(short)(Math.Sin(2*Math.PI*f*i/r)*10000);w.Write(x);w.Write(x);}
   }}
  static void WaitFor(Func<bool> done,int ms,string label){var sw=Stopwatch.StartNew();while(!done()&&sw.ElapsedMilliseconds<ms){Application.DoEvents();System.Threading.Thread.Sleep(30);}if(!done())throw new IOException("Test timeout: "+label);}
  static void WaitTask(Task t,int ms,string label){WaitFor(()=>t.IsCompleted,ms,label);t.GetAwaiter().GetResult();}
  static double Frequency(string path){using(var p=new Pcm16(path)){using(var b=new BinaryReader(File.OpenRead(path))){var st=b.BaseStream;st.Position=12;while(st.Position+8<st.Length){string tag=new string(b.ReadChars(4));uint len=b.ReadUInt32();if(tag=="data"){st.Position+=24000*4;int n=48000,k=0;short last=0;for(int i=0;i<n;i++){short x=b.ReadInt16();b.ReadInt16();if(i>0&&last<=0&&x>0)k++;last=x;}return k;}st.Position+=len+(len%2);}}}return 0;}
  public static int DownloadTest(string dir,string testUrl){
   dir=Path.GetFullPath(dir);Directory.CreateDirectory(dir);string report=Path.Combine(dir,"download-test.txt");
   try{using(var f=new Studio()){
    f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-3000,-3000);f.Show();Application.DoEvents();f.EnsureStudioContext();f.Page(false);
    f.folder.Text=dir;f.url.Text=testUrl;if(f.format.SelectedIndex!=0||f.afterDownload.SelectedIndex!=0)throw new IOException("Default format and routing incorrect");f.quality.SelectedIndex=0;
    WaitTask(f.Download(),45000,"download");if(f.downloaded==null||!File.Exists(f.downloaded)||Path.GetExtension(f.downloaded).ToLowerInvariant()!=".mp3"||f.sessionTracks.Count!=1)throw new IOException("Download failed: "+f.info.Text+" | "+f.log.Text);
    WaitFor(()=>f.currentAnalysis!=null&&!f.analysisLoading,30000,"automatic analysis");
    File.WriteAllText(report,"PASS: URL -> default MP3 -> decoded source -> automatic Koma analysis, duration "+f.currentAnalysis.Seconds+" s",Encoding.UTF8);f.Close();
   }return 0;}catch(Exception ex){File.WriteAllText(report,ex.ToString(),Encoding.UTF8);return 9;}
  }
  public static int IntegrationTest(string dir){
   Directory.CreateDirectory(dir);dir=Path.GetFullPath(dir);string report=Path.Combine(dir,"integration-test.txt"),input=Path.Combine(dir,"isolated-tone.wav");
   try{testTrace=Path.Combine(dir,"trace.txt");File.WriteAllText(testTrace,"");WriteTestSignal(input);using(var f=new Studio()){
    f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-3000,-3000);f.Show();Application.DoEvents();System.Threading.SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
    WaitTask(f.LoadSource(input),30000,"load");if(f.currentBase==null||f.sessionTracks.Count!=1)throw new IOException("Shared input missing");
    f.engineChoice.SelectedIndex=1;f.click.Value=0;f.nr.Value=6;f.cut.SelectedIndex=0;f.hum.Checked=false;
    WaitTask(f.Restore(),45000,"FFmpeg restoration");if(f.bd==null||f.sessionTracks.Count!=2||f.ChosenTrack.Kind!="Temizlenmiş")throw new IOException("Clean asset missing: "+f.info.Text);
    using(var b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,new Rectangle(Point.Empty,f.Size));b.Save(Path.Combine(dir,"Restorasyon.png"));}
    WaitTask(f.OpenKoma(true),30000,"webview init");WaitFor(()=>f.webReady&&f.currentAnalysis!=null&&!f.analysisLoading,60000,"analysis: "+f.komaState.Text);
    if(f.currentAnalysis.Kind!="Temizlenmiş")throw new IOException("Wrong analysis asset");
    var state=f.web.CoreWebView2.ExecuteScriptAsync("JSON.stringify(window.studioState())");WaitTask(state,5000,"analysis state");string stats=state.Result;if(!stats.Contains("tracked")||!stats.Contains("true"))throw new IOException("No pitch analysis: "+stats);
    using(var stream=File.Create(Path.Combine(dir,"KomaAnalizi.png"))){WaitTask(f.web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,stream),10000,"WebView screenshot");}
    var cleanTrack=f.currentAnalysis;f.EnsureStudioContext();var request=f.web.CoreWebView2.ExecuteScriptAsync("document.getElementById(\"studioShiftMode\").value=\"cent\";document.getElementById(\"studioShiftMode\").dispatchEvent(new Event(\"change\"));document.getElementById(\"studioShift\").value=100;document.getElementById(\"studioRender\").click();");WaitTask(request,5000,"transpose bridge");WaitFor(()=>f.sessionTracks.Count==3&&!f.busy,30000,"transpose render");var result=f.sessionTracks.Last();if(result==null||result.Kind!="Transpoze")throw new IOException("Transposed asset missing: "+f.info.Text);
    WaitFor(()=>f.currentAnalysis==result&&!f.analysisLoading,30000,"transposed analysis");
    double hz=Frequency(result.File);if(Math.Abs(hz-466.16)>5)throw new IOException("Transposition frequency: "+hz);
    if(Math.Abs(result.Seconds-cleanTrack.Seconds)>0.0001)throw new IOException("Duration mismatch");
    WaitTask(f.LoadSource(result.File),30000,"return to restoration");if(f.currentBase!=result||f.sessionTracks.Count!=3)throw new IOException("Reopened asset incorrect");
    File.WriteAllText(report,"PASS: source, FFmpeg restoration, clean asset analysis, "+stats+", stereo transposition +100 cents, measured "+hz+" Hz, duration "+result.Seconds+" s, analysis of transposed asset, reopen in restoration.\r\n",Encoding.UTF8);
    f.Close();}return 0;
   }catch(Exception ex){File.WriteAllText(report,ex.ToString(),Encoding.UTF8);return 9;}
  }
 }
}