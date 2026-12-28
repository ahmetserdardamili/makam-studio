using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SesStudio {
 static class Program {
  [STAThread] static void Main(string[] args){
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);if(args.Length>0)Studio.TestArchive=Path.Combine(Path.GetTempPath(),"MakamStudio_test");if(args.Length==2&&args[0]=="--design-test"){Environment.Exit(Studio.DesignTest(args[1]));return;}if(args.Length==2&&args[0]=="--integration-test"){Environment.Exit(Studio.IntegrationTest(args[1]));return;}if(args.Length==3&&args[0]=="--download-test"){Environment.Exit(Studio.DownloadTest(args[1],args[2]));return;}
   if(args.Length==2&&args[0]=="--babe-menu-test"){using(var f=new Studio()){f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-3000,-3000);f.Show();Application.DoEvents();try{f.ViewPage(2);f.TestBabeMenu();using(var b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,new Rectangle(Point.Empty,f.Size));b.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);}}catch(Exception ex){File.WriteAllText(args[1]+".error.txt",ex.ToString());Environment.Exit(9);return;}f.Close();}return;}
   if(args.Length==2&&args[0]=="--review-test"){Environment.Exit(OfflineTests.Reviews(args[1]));return;}
   if(args.Length==2&&args[0]=="--adaptive-test"){Environment.Exit(OfflineTests.Adaptive(args[1]));return;}
   if(args.Length==3&&args[0]=="--real-test"){Environment.Exit(OfflineTests.Real(args[1],args[2]));return;}
   if(args.Length==2&&args[0]=="--offline-test"){Environment.Exit(OfflineTests.Run(args[1]));return;}
   if(args.Length==3&&args[0]=="--test-clean"){Environment.Exit(Engine.Test(args[1],args[2]));return;}
   if(args.Length==4&&args[0]=="--spectral-ui-test"){string a=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Guid.NewGuid()+".wav"),b=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Guid.NewGuid()+".wav");try{if(Engine.Run(Engine.Tool("ffmpeg.exe"),Engine.Decode(args[1],a))!=0||Engine.Run(Engine.Tool("ffmpeg.exe"),Engine.Decode(args[2],b))!=0){Environment.Exit(2);return;}using(var f=new SpectralWindow(a,b,null,WaveData.Read(a).Seconds,20)){f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-3000,-3000);f.Show();var sw=Stopwatch.StartNew();while(!f.TestReady&&sw.ElapsedMilliseconds<20000){Application.DoEvents();System.Threading.Thread.Sleep(20);}if(!f.TestReady){Environment.Exit(3);return;}using(var im=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(im,new Rectangle(Point.Empty,f.Size));im.Save(args[3],System.Drawing.Imaging.ImageFormat.Png);}f.Close();}}finally{if(File.Exists(a))File.Delete(a);if(File.Exists(b))File.Delete(b);}return;}
   if(args.Length==3&&args[0]=="--spectral-test"){string p=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Guid.NewGuid()+".wav");try{if(Engine.Run(Engine.Tool("ffmpeg.exe"),Engine.Decode(args[1],p))!=0){Environment.Exit(2);return;}var w=WaveData.Read(p);using(var d=SpectralData.Read(p,0,w.Seconds,12000))d.Image.Save(args[2],System.Drawing.Imaging.ImageFormat.Png);}finally{if(File.Exists(p))File.Delete(p);}return;}
   if(args.Length==2&&args[0]=="--play-test"){Environment.Exit(PlaybackTest(args[1]));return;}
   if((args.Length==2||args.Length==3)&&args[0]=="--ui-test"||args.Length==3&&(args[0]=="--ai-ui-test"||args[0]=="--sony-ui-test"||args[0]=="--hifi-ui-test"||args[0]=="--gentle-ui-test")||args.Length==2&&args[0]=="--download-ui-test"){using(var f=new Studio()){f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-3000,-3000);f.Show();if(args[0]=="--download-ui-test")f.ShowDownloadForTest();Application.DoEvents();System.Threading.SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());if(args.Length==3){var t=f.TestLoad(args[2],args[0]=="--ai-ui-test"?2:args[0]=="--sony-ui-test"?3:args[0]=="--hifi-ui-test"?4:args[0]=="--gentle-ui-test"?-1:0);while(!t.IsCompleted){Application.DoEvents();System.Threading.Thread.Sleep(20);}try{t.GetAwaiter().GetResult();}catch(Exception ex){File.WriteAllText(args[1]+".error.txt",ex.ToString());Environment.Exit(9);return;}}using(var b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,new Rectangle(Point.Empty,f.Size));b.Save(args[1]);}f.Close();}return;}
   if(args.Length==4&&args[0]=="--hifi-render-test"){using(var f=new Studio()){f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-3000,-3000);f.Show();Application.DoEvents();System.Threading.SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());var t=f.TestHiFi(args[1],args[2]);while(!t.IsCompleted){Application.DoEvents();System.Threading.Thread.Sleep(20);}try{t.GetAwaiter().GetResult();}catch(Exception ex){File.WriteAllText(args[2]+".error.txt",ex.ToString());Environment.Exit(9);return;}using(var b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,new Rectangle(Point.Empty,f.Size));b.Save(args[3]);}f.Close();}return;}
   using(var form=new Studio()){System.Threading.SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());Application.Run(form);}
  }
  static int PlaybackTest(string p){
   int state=0;var m=new System.Windows.Media.MediaPlayer();m.Volume=0;m.MediaOpened+=(s,e)=>{state=1;m.Play();};m.MediaFailed+=(s,e)=>{state=-1;File.WriteAllText(p+".err",e.ErrorException.ToString());};m.Open(new Uri(p));var sw=Stopwatch.StartNew();while(sw.ElapsedMilliseconds<3500&&state>=0){Application.DoEvents();System.Threading.Thread.Sleep(20);if(state==1&&m.Position.TotalMilliseconds>100){m.Pause();m.Position=TimeSpan.FromMilliseconds(400);m.Close();return 0;}}m.Close();return state==0?12:11;
  }
 }
 sealed class WaveLane:Control {
  public WaveData Data;public double Position,ProfileStart=-1;public bool Active,AutoScaleWave;public Color Tint;public string Title,Sub;public Action<double> Seek;
  public string Empty="Kayıt bekleniyor";
  readonly Font titleFont=new Font("Segoe UI Semibold",10),subFont=new Font("Segoe UI",8.5f);
  public WaveLane(string title,Color tint){Title=title;Tint=tint;SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);BackColor=UiInk.Surface;Cursor=Cursors.Hand;}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(Data!=null&&Seek!=null)Seek(Math.Max(0,Math.Min(Data.Seconds,(e.X-14.0)/Math.Max(1,Width-28)*Data.Seconds)));}
  protected override void Dispose(bool d){if(d){titleFont.Dispose();subFont.Dispose();}base.Dispose(d);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(UiTheme.Behind(this));Color card=Active?UiInk.Mix(UiInk.Surface,UiInk.Raised,.55f):UiInk.Surface;UiTheme.Fill(g,new RectangleF(0,0,Width-1,Height-1),12,card);
   float zoom=1;if(AutoScaleWave&&Data!=null){float max=Data.Peaks.Max();if(max>0)zoom=Math.Min(16,Math.Max(1,.55f/max));}
   var flags=TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix;
   int tw=TextRenderer.MeasureText(g,Title,titleFont,new Size(Int32.MaxValue,20),flags).Width;TextRenderer.DrawText(g,Title,titleFont,new Rectangle(14,8,tw+4,20),Data==null?UiInk.Sub:Tint,flags);
   string sub=Sub??"";if(zoom>1.1f)sub+="  ·  görünüm ×"+zoom.ToString("0.0");TextRenderer.DrawText(g,sub,subFont,new Rectangle(tw+28,9,Math.Max(1,Width-tw-42),20),UiInk.Sub,flags);
   int x0=14,x1=Width-14,top=34,bot=Height-24,mid=(top+bot)/2;if(bot<=top)return;
   if(Data==null){TextRenderer.DrawText(g,Empty,subFont,new Rectangle(x0,top,x1-x0,bot-top),UiInk.Disabled,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);return;}
   if(ProfileStart>=0){float a=x0+(float)(ProfileStart/Data.Seconds*(x1-x0)),b=x0+(float)((ProfileStart+.8)/Data.Seconds*(x1-x0));UiTheme.Fill(g,new RectangleF(a,top,Math.Max(3,b-a),bot-top),3,Color.FromArgb(40,UiInk.Text));}
   float px=x0+(float)(Math.Max(0,Math.Min(1,Position/Data.Seconds))*(x1-x0));Color rest=UiInk.Mix(card,Tint,.55f);int n=Data.Peaks.Length;double span=n/(double)Math.Max(1,x1-x0);
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.None;
   using(var done=new SolidBrush(Tint))using(var ahead=new SolidBrush(rest))for(int x=x0;x<x1;x+=3){
    int k0=Math.Min(n-1,(int)((x-x0)*span)),k1=Math.Min(n,Math.Max(k0+1,(int)((x-x0+3)*span)));float peak=0;for(int k=k0;k<k1;k++)peak=Math.Max(peak,Data.Peaks[k]);
    int h=Math.Max(1,(int)(Math.Min(1,peak*zoom)*(bot-top)*.48f));g.FillRectangle(x<px?done:ahead,x,mid-h,2,h*2);
   }
   using(var b=new SolidBrush(UiInk.Text))g.FillRectangle(b,px-1,top-2,2,bot-top+4);
   for(int i=0;i<=4;i++){double t=Data.Seconds*i/4;string label=((int)t/60).ToString("00")+":"+((int)t%60).ToString("00");int w=TextRenderer.MeasureText(g,label,subFont,new Size(200,20),flags).Width,x=x0+(x1-x0)*i/4-(i==0?0:i==4?w:w/2);TextRenderer.DrawText(g,label,subFont,new Rectangle(x,bot+4,w+2,16),UiInk.Disabled,flags);}
  }
 }
 public partial class Studio:StudioForm {
  static readonly Color Bg=UiInk.Base,Card=UiInk.Surface,Soft=UiInk.Raised,Ink=UiInk.Text,Muted=UiInk.Sub,Blue=UiInk.Blue,Green=UiInk.Accent,Amber=UiInk.Amber;
  readonly string scratch=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".SesStudio_"+Guid.NewGuid().ToString("N"));
  readonly Button tabR=new StudioButton(),tabD=new StudioButton(),pick=new StudioButton(),apply=new StudioButton(),save=new StudioButton(),outside=new StudioButton(),cancel=new StudioButton(),profileSet=new StudioButton(),autoProfile=new StudioButton(),aBtn=new StudioButton(),bBtn=new StudioButton(),nBtn=new StudioButton(),play=new StudioButton(),stop=new StudioButton(),back=new StudioButton(),forward=new StudioButton(),get=new StudioButton(),outPick=new StudioButton();
  readonly Button spectrum=new StudioButton(),advanced=new StudioButton(),preview=new StudioButton(),qualityView=new StudioButton(); readonly RestorationSettings settings=new RestorationSettings();
  readonly Label engineLabel=new Label(),sourceLabel=new Label(),profileLabel=new Label(),playingLabel=new Label(),timeLabel=new Label(),info=new Label(),clickValue=new Label(),nrValue=new Label(),floorValue=new Label(),volumeValue=new Label();
  readonly StudioSlider click=new StudioSlider(),nr=new StudioSlider(),floor=new StudioSlider(),timeline=new StudioSlider(),volume=new StudioSlider();
  readonly ComboBox cut=new StudioCombo(),profile=new StudioCombo(),format=new StudioCombo(),quality=new StudioCombo();
  readonly CheckBox hum=new StudioCheck(), match=new StudioCheck(), boostC=new StudioCheck();readonly TextBox url=new TextBox(),folder=new TextBox(),log=new TextBox();readonly StudioProgress progress=new StudioProgress();
  readonly WaveLane waveA=new WaveLane("Orijinal",Blue),waveB=new WaveLane("Temizlenmiş",Green){Empty="Temizlenen ses burada görünür"},waveN=new WaveLane("Fark",Amber){Empty="Çıkarılan ses burada görünür"};
  readonly Panel restoration=new Panel(),downloadPage=new Panel();readonly Timer timer=new Timer();
  System.Windows.Media.MediaPlayer media;string source,orig,clean,residue,residueAudition,downloaded;WaveData ad,bd,nd;int selected=0;double cursor,manualProfile;bool busy,playing,ready,loading,closed,syncSeek;volatile bool cancelled;Process process;QualityStats qualityStats;int previewBatchIndex=0,previewBatchCount=0;
  public Studio(){
   Text="Makam Studio";try{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}BackColor=Bg;ForeColor=Ink;Font=new Font("Segoe UI",9.5f);var wa=Screen.PrimaryScreen.WorkingArea;ClientSize=new Size(Math.Min(1500,Math.Max(1040,wa.Width-40)),Math.Min(870,Math.Max(670,wa.Height-65)));MinimumSize=new Size(1050,680);StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.Dpi;Directory.CreateDirectory(scratch);
   BuildModernShell();
   timer.Interval=180;timer.Tick+=(s,e)=>{if(activePage!=3&&playing){CapturePosition();UpdatePosition();}};timer.Start();
   FormClosing+=(s,e)=>{if(busy){e.Cancel=true;info.Text="Önce işlemi iptal edin veya tamamlanmasını bekleyin.";return;}if(!ConfirmClose()){e.Cancel=true;return;}closed=true;timer.Stop();CloseMedia();DisposeKoma();};FormClosed+=(s,e)=>{try{foreach(string f in Directory.GetFiles(scratch))File.Delete(f);Directory.Delete(scratch);}catch{}};
   RefreshUI();
  }
  static Label L(string t,int size=10,Color? c=null){return new Label{Text=t,Font=new Font("Segoe UI",size),ForeColor=c??Ink,Dock=DockStyle.Fill,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft};}
  static void Style(Button b,string t,bool primary){b.Text=t.TrimStart('↓','▶','+',' ').Trim();b.Dock=DockStyle.Fill;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=primary?Green:Soft;b.ForeColor=primary?Bg:Ink;b.Font=new Font("Segoe UI Semibold",9.5f);b.Margin=new Padding(3);b.Cursor=Cursors.Hand;}
  static void Combo(ComboBox c,string[] items){c.Dock=DockStyle.Fill;c.DropDownStyle=ComboBoxStyle.DropDownList;c.BackColor=Soft;c.ForeColor=Ink;c.FlatStyle=FlatStyle.Flat;c.Items.AddRange(items);c.SelectedIndex=0;}
  static void Bar(StudioSlider t,int min,int max,int val){t.Dock=DockStyle.Fill;t.Minimum=min;t.Maximum=max;t.Value=val;t.AutoSize=false;t.TickStyle=TickStyle.None;t.BackColor=Card;t.Margin=new Padding(0,1,0,1);}
  static TableLayoutPanel Grid(int c,int r){return new CardPanel{ColumnCount=c,RowCount=r,Padding=new Padding(14,10,14,10)};}
  void Page(bool r){ViewPage(r?2:1);}
  void BuildRestore(){
   BuildWorkspace();
   var tips=new ToolTip();tips.SetToolTip(play,"Oynat / duraklat");tips.SetToolTip(stop,"Durdur ve başa dön");tips.SetToolTip(back,"5 saniye geri");tips.SetToolTip(forward,"5 saniye ileri");tips.SetToolTip(volume,"Ses seviyesi");
   pick.Click+=async(s,e)=>{using(var d=new OpenFileDialog{Title="Restorasyon için dosya aç",Filter="Ses ve video|*.wav;*.mp3;*.flac;*.m4a;*.aac;*.ogg;*.mp4;*.mkv;*.webm;*.mov;*.avi|Tüm dosyalar|*.*"})if(d.ShowDialog(this)==DialogResult.OK)await LoadSource(d.FileName);};apply.Click+=async(s,e)=>await Restore();save.Click+=async(s,e)=>await Export();outside.Click+=(s,e)=>OpenExternal(); spectrum.Click+=(s,e)=>{if(busy||ad==null)return;Pause();using(var f=new SpectralWindow(orig,clean,residue,ad.Seconds,cursor))if(f.ShowDialog(this)==DialogResult.OK){SelectTrack(0);Seek(f.Marker);if(f.UseProfile){manualProfile=Math.Max(0,Math.Min(f.Marker,ad.Seconds-.8));profile.SelectedIndex=1;Labels();}}};advanced.Click+=(s,e)=>{using(var f=new RestorationDialog(settings))if(f.ShowDialog(this)==DialogResult.OK){f.CopyTo(settings);if(f.Preset>0)ApplyPreset(f.Preset);else SelectDspMode();Labels();info.Text="Gelişmiş ayarlar kaydedildi. Temizle ile uygula.";}};
   aBtn.Click+=(s,e)=>SelectTrack(0);bBtn.Click+=(s,e)=>SelectTrack(1);nBtn.Click+=(s,e)=>SelectTrack(2);
   click.Scroll+=(s,e)=>Labels();nr.Scroll+=(s,e)=>Labels();floor.Scroll+=(s,e)=>Labels();profile.SelectedIndexChanged+=(s,e)=>Labels();cut.SelectedIndexChanged+=(s,e)=>Labels();hum.CheckedChanged+=(s,e)=>Labels();profileSet.Click+=(s,e)=>{if(ad!=null){manualProfile=Math.Max(0,Math.Min(cursor,ad.Seconds-.8));profile.SelectedIndex=1;Labels();}};autoProfile.Click+=(s,e)=>SmartSettings();preview.Click+=async(s,e)=>await Preview();qualityView.Click+=(s,e)=>{if(qualityStats!=null){Pause();using(var q=new QualityWindow(qualityStats))q.ShowDialog(this);}};Labels();
  }
  void BuildDownload(){BuildDownloadPage();}
  public void ShowDownloadForTest(){Page(false);}
  void ShowLog(){using(var f=new StudioForm{Text="İşlem günlüğü",Size=new Size(850,530),StartPosition=FormStartPosition.CenterParent,BackColor=Card,ForeColor=Ink}){var box=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,BackColor=Bg,ForeColor=Ink,Font=new Font("Consolas",10),Text=log.Text};f.Controls.Add(box);f.ShowDialog(this);}}
  void Labels(){engineLabel.Text=settings.Music?"Müzik korumalı motor":"Klasik FFmpeg motoru";clickValue.Text="Çıtırtı giderme     "+click.Value+"%";nrValue.Text="Dip gürültüsü "+(settings.Music&&settings.BandStart>0?"("+settings.BandStart/1000+" kHz+)":"(tümü)")+"     "+nr.Value+" dB";floorValue.Text=(settings.Music?"Profil tavanı     ":"Gürültü eşiği     ")+floor.Value+" dBFS";volumeValue.Text=volume.Value+"%";profileLabel.Text="Örnek: kayıt yüklenince hesaplanır";if(ad!=null){double st=profile.SelectedIndex==1?manualProfile:ad.QuietStart;profileLabel.Text=profile.SelectedIndex==2?"Kayıt genelinden gürültü tahmini":String.Format(CultureInfo.InvariantCulture,"Örnek: {0:0.0} – {1:0.0} sn",st,Math.Min(ad.Seconds,st+.8));waveA.ProfileStart=profile.SelectedIndex==2||Mode>=2?-1:st;waveA.Invalidate();}SyncMethod();}
  void RefreshUI(){bool has=ad!=null;bool ai=Mode>=2;bool modelOk=ModelReady(Mode);engineChoice.Enabled=!busy;resultList.Enabled=!busy;rescanModels.Enabled=!busy;aiStrength.Enabled=!busy&&modelOk&&(Mode!=4||ModelReady(3));hybridNoise.Enabled=!busy&&Mode==4;preview.Enabled=!busy&&has;babeMix.Enabled=babeProfile.Enabled=!busy&&Mode==5;qualityView.Enabled=!busy&&qualityStats!=null;boostC.Enabled=!busy&&residueAudition!=null;boostC.Text=qualityStats!=null&&qualityStats.AuditionGain>0?"Fark +"+qualityStats.AuditionGain.ToString("0")+" dB":"Farkı yükselt";click.Enabled=nr.Enabled=floor.Enabled=cut.Enabled=hum.Enabled=profile.Enabled=!busy; spectrum.Enabled=!busy&&has;advanced.Enabled=!busy&&!ai;pick.Enabled=!busy;apply.Enabled=!busy&&has&&modelOk;save.Enabled=!busy&&bd!=null;get.Enabled=!busy;cancel.Enabled=busy;profileSet.Enabled=autoProfile.Enabled=has&&!busy&&!ai;aBtn.Enabled=has;bBtn.Enabled=bd!=null;nBtn.Enabled=nd!=null;outside.Enabled=PathFor(selected)!=null;
   Color c=selected==0?Blue:selected==1?Green:Amber;playingLabel.ForeColor=c;playingLabel.Text=has?(selected==0?"Orijinal":selected==1?"B  TEMİZLENMİŞ":"C  FARK"+(boostC.Checked&&residueAudition!=null?" (+"+qualityStats.AuditionGain.ToString("0")+" dB)":""))+(loading?"   |   HAZIRLANIYOR":playing?"   |   ÇALIYOR":"   |   DURAKLATILDI"):"KAYIT YÜKLENMEDİ";
   foreach(var x in new[]{aBtn,bBtn,nBtn}){int i=x==aBtn?0:x==bBtn?1:2;x.BackColor=i==selected?UiInk.Select:Card;x.ForeColor=i==selected?c:Muted;}waveA.Active=selected==0&&has;waveB.Active=selected==1&&bd!=null;waveN.Active=selected==2&&nd!=null;Labels();DisplayMeasurements();UpdatePosition();RefreshKoma();RefreshShell();
  }
  void Busy(bool state,string text){busy=state;if(state)cancelled=false;info.Text=text;progress.Style=state?ProgressBarStyle.Marquee:ProgressBarStyle.Blocks;if(!state)progress.Value=0;RefreshUI();}
  void Log(string s){if(closed||IsDisposed)return;if(InvokeRequired){try{BeginInvoke(new Action<string>(Log),s);}catch{}return;}if(log.TextLength>50000)log.Clear();log.AppendText(s+Environment.NewLine);}
  async Task<int> Run(string f,string a,Action<string> cb=null){if(f==null)throw new IOException("Gerekli araç bulunamadı.");var si=new ProcessStartInfo{FileName=f,Arguments=a,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};using(var p=new Process{StartInfo=si}){p.OutputDataReceived+=(s,e)=>{if(e.Data!=null){if(cb!=null)cb(e.Data);else Log(e.Data);}};p.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)Log(e.Data);};p.Start();process=p;p.BeginOutputReadLine();p.BeginErrorReadLine();int ret=await Task.Run(()=>{p.WaitForExit();return p.ExitCode;});process=null;return ret;}}
  string NewWav(){return Path.Combine(scratch,Guid.NewGuid().ToString("N")+".wav");}void Delete(string p){if(p!=null)try{if(sessionTracks.Any(t=>String.Equals(t.File,p,StringComparison.OrdinalIgnoreCase)))return;if(File.Exists(p))File.Delete(p);}catch{}}
  async Task LoadSource(string input,bool showRestore=true){
   EnsureStudioContext();if(busy||analysisLoading)return;bool first=ad==null;PauseKoma();Pause();Busy(true,"Kayıt hazırlanıyor…");
   string output=null;try{
    SessionTrack cached=null;sessionByPcm.TryGetValue(input,out cached);if(cached!=null&&!File.Exists(cached.File))cached=null;
    if(cached==null){output=NewWav();if(await Run(Engine.Tool("ffmpeg.exe"),Engine.Decode(input,output))!=0||cancelled)throw new IOException("Ses akışı okunamadı.");}
    else output=cached.File;
    var data=cached!=null&&cached.Data!=null?cached.Data:await Task.Run(()=>WaveData.Read(output));
    CloseMedia();ClearVersions();Delete(orig);Delete(clean);Delete(residue);Delete(residueAudition);residueAudition=null;
    orig=output;output=null;clean=residue=null;source=cached!=null&&!String.IsNullOrEmpty(cached.OriginalPath)?cached.OriginalPath:input;ad=data;bd=nd=null;qualityStats=null;cursor=0;selected=0;manualProfile=ad.QuietStart;
    RegisterSource(input);sourceLabel.Text=currentBase==null?Path.GetFileName(input):currentBase.Name;
    waveA.Data=ad;waveA.Sub=Time(ad.Seconds)+"  ·  RMS "+ad.Rms.ToString("0.0")+" dBFS";waveB.Data=waveN.Data=null;waveB.Sub=waveN.Sub=null;profile.SelectedIndex=0;
    if(showRestore)ViewPage(2);info.Text="Kayıt hazır.";
   }catch(Exception ex){info.Text=cancelled?"İptal edildi":ex.Message;}
   finally{Delete(output);Busy(false,info.Text);if(first&&ad!=null&&Mode<2&&showRestore)SmartSettings();UpdateBabeEstimate();RefreshShell();}
  }
  // True while the classic engine still holds the untouched "Hafif temizlik" values.
  bool GentleActive(){return Mode==1&&click.Value==Engine.GentleClick&&nr.Value==Engine.GentleNoise&&floor.Value==Engine.GentleFloor&&profile.SelectedIndex==2&&cut.SelectedIndex==0&&!hum.Checked&&settings.Rumble==0&&settings.Wavelet==0&&!settings.Declip;}
  void ApplyPreset(int preset){applyingPreset=true;settings.Wavelet=0;settings.Declip=false;settings.Rumble=0;hum.Checked=false;settings.Protect=true;settings.Music=preset!=3&&preset!=4;settings.Crackle=preset==2?25:preset==1?15:0;settings.BandStart=preset==2?2000:0;click.Value=preset==4?Engine.GentleClick:preset==3?72:preset==2?50:40;nr.Value=preset==4?Engine.GentleNoise:preset==3?24:preset==2?18:12;floor.Value=preset==3?-32:preset==2?-38:-45;cut.SelectedIndex=preset==3?3:0;profile.SelectedIndex=preset==2||preset==4?2:0;switchingMode=true;presetChoice.SelectedIndex=preset;switchingMode=false;SelectDspMode();presetState=PresetState();applyingPreset=false;Labels();}
  void SmartSettings(){if(ad==null||busy||Mode>=2)return;try{var d=NoiseDiagnosis.Inspect(orig,ad.QuietStart,ad.Rms);bool lowProfile=ad.Rms-d.QuietRms>25;ApplyPreset(lowProfile||d.Adaptive||d.HighRatio>.55?2:1);info.Text="Öneri: "+(settings.BandStart==0?"nazik müzik":"dengeli / 2 kHz üstü")+"; önce 3 sn dene. Örnek RMS "+d.QuietRms.ToString("0.0")+" dBFS.";}catch(Exception ex){info.Text=ex.Message;}}
  void ShowProgress(int v){if(closed||IsDisposed)return;if(InvokeRequired){try{BeginInvoke(new Action<int>(ShowProgress),v);}catch{}return;}if(busy){progress.Style=ProgressBarStyle.Blocks;progress.Value=Math.Min(99,Math.Max(0,previewBatchCount>0?(100*previewBatchIndex+v)/previewBatchCount:v));}}
  async Task<int> FilterFile(string input,string output,string filter){Log(filter);return await Run(Engine.Tool("ffmpeg.exe"),Engine.Restore(input,output,filter),line=>{if(line.StartsWith("out_time_us=")){long us;if(Int64.TryParse(line.Substring(12),out us)&&ad.Seconds>0)ShowProgress((int)(us/1e6/ad.Seconds*80));}});}
  async Task<QualityStats> Pipeline(string input,string profileSource,string output,string delta,double profileTime,double localQuiet,bool partial,int? explicitMode=null,int? explicitStrength=null,double previewOffset=0,string[] babeComparisons=null){
   string tmp=NewWav(),raw=NewWav(),preAligned=NewWav(),context=NewWav();try{int mode=explicitMode??Mode;int modelStrength=explicitStrength??aiStrength.Value;bool custom=mode==0,gentle=mode==1&&GentleActive();int cutoff=new[]{0,12000,9000,7000,5000}[cut.SelectedIndex];int clicks=click.Value,noise=nr.Value,limit=floor.Value;bool doHum=hum.Checked,adaptive=profile.SelectedIndex==2;int rumble=settings.Rumble,wt=settings.Wavelet;bool dc=settings.Declip;var opts=new DspOptions{Click=clicks,Crackle=settings.Crackle,Reduction=noise,Floor=limit,BandStart=settings.BandStart,Protect=settings.Protect,Adaptive=adaptive,ProfileStart=profileTime};double len;long frames;using(var w=new Pcm16(input)){frames=w.Frames;len=frames/(double)w.Rate;}
    DspResult dsp=null;string hybridNote="";bool external=!custom||cutoff>0||doHum||rumble>0||dc||wt>0;string filtered=input;int lag=0;
    if(mode==5){
     if(!ModelReady(5))throw new IOException("BABE-2 veya Aalto ön temizleme modeli kurulu değil.");
     hybridNote=BabeLabel(modelStrength);
     // The original successful browser experiment separated vocals from a 20-second context.
     // Only the chosen three-second target is diffused; the context is used for precleaning and separation.
     string babeInput=input;long targetStart=0,contextFrames=frames;
     if(partial){long total;using(var whole=new Pcm16(profileSource))total=whole.Frames;
      long selectedStart=(long)Math.Round(previewOffset*48000);long desiredStart=(long)Math.Round((previewOffset-14.486)*48000);
      long contextStart=Math.Max(0,Math.Min(Math.Min(desiredStart,total-960000),selectedStart));contextFrames=Math.Min(960000,total-contextStart);
      targetStart=selectedStart-contextStart;if(targetStart<0||targetStart+frames>contextFrames)throw new IOException("Invalid preview context range");
      await Task.Run(()=>Pcm16.Slice(profileSource,context,contextStart,contextFrames));babeInput=context;
      Log("BABE-2 context: "+Engine.N(contextStart/48000.0)+" s / "+Engine.N(contextFrames/48000.0)+" s; selected target "+Engine.N(targetStart/48000.0)+" s");
     }
     string aa=Engine.Join(ModelScript(2),"--input",babeInput,"--output",tmp,"--strength","1.00","--offline");
     info.Text="1/2  Aalto ön temizleme (stereo farkı korunur)";
     int ac=await Run(ModelPython(2),aa,line=>{Log(line);if(line.StartsWith("PROGRESS ")){int pr;if(Int32.TryParse(line.Substring(9),out pr))ShowProgress(pr*12/100);}});
     if(ac!=0||cancelled)throw new IOException("Aalto ön temizleme tamamlanamadı.");
     using(var check=new Pcm16(tmp)){if(check.Frames!=contextFrames||check.Rate!=48000)throw new IOException("Aalto ön temizleme süresi değişti.");}
     if(babeComparisons!=null)await Task.Run(()=>Pcm16.Slice(tmp,babeComparisons[3],targetStart,frames));
     if(modelStrength==0&&babeComparisons==null){await Task.Run(()=>Pcm16.Slice(tmp,raw,targetStart,frames));}
     else{
      info.Text="2/2  HT-Demucs + BABE-2 (CUDA)";
      string ba=Engine.Join(ModelScript(5),"--input",tmp,"--output",raw,"--strength",(modelStrength/100.0).ToString("0.00",CultureInfo.InvariantCulture),"--mix",BabeMixKey,"--profile",BabeProfileKey,"--target-start",targetStart.ToString(CultureInfo.InvariantCulture),"--target-frames",frames.ToString(CultureInfo.InvariantCulture),"--offline");
      if(babeComparisons!=null)ba+=" "+Engine.Join("--compare-full",babeComparisons[0],"--compare-half",babeComparisons[1],"--compare-detail",babeComparisons[2]);
      int bc=await Run(ModelPython(5),ba,line=>{Log(line);if(line.StartsWith("PROGRESS ")){int pr;if(Int32.TryParse(line.Substring(9),out pr))ShowProgress(12+pr*71/100);}else if(line.StartsWith("STATUS "))try{BeginInvoke(new Action(()=>{if(busy)info.Text="BABE-2 · "+line.Substring(7);}));}catch{}});
      if(bc!=0||cancelled)throw new IOException("BABE-2 işlemi tamamlanamadı. İşlem günlüğünü kontrol et.");
     }
     using(var check=new Pcm16(raw)){if(check.Frames!=frames||check.Rate!=48000)throw new IOException("BABE-2 çıktısı kaynak ile aynı uzunlukta değil.");}
     if(babeComparisons!=null)foreach(string bp in babeComparisons)using(var ccheck=new Pcm16(bp)){if(ccheck.Frames!=frames||ccheck.Rate!=48000)throw new IOException("BABE-2 comparison length mismatch");}
     external=false;lag=0;
    }else if(mode==4){
     if(modelStrength>0&&!ModelReady(3))throw new IOException("Sony AI modeli hazır değil.");
     int requested=hybridNoise.Value;double profileLen=ad.Seconds;
     double st=Math.Max(0,Math.Min(profileTime,Math.Max(0,profileLen-.8))),sample=Math.Min(.8,profileLen-st);
     var diagnosis=await Task.Run(()=>NoiseDiagnosis.Inspect(profileSource,st,ad.Rms));
     bool useProfile=sample>.15&&!diagnosis.Adaptive;
     int effective=useProfile?requested:Math.Min(requested,8);
     int noiseFloor=(int)Math.Max(-60,Math.Min(-30,Math.Round(diagnosis.QuietRms+3)));
     hybridNote=effective+" dB"+(useProfile?" profil":" adaptif")+" / AI "+modelStrength+"%";
     Log("Hi-Fi: "+hybridNote+"; profil "+Engine.N(st)+" s; noise floor "+noiseFloor+" dBFS; frekans kesimi yok");
     info.Text="1/2  Profil temizliği (frekans kesimi yok)";
     string f=Engine.HiFiRestore(input,profileSource,tmp,effective,noiseFloor,st,sample,useProfile);
     if(await Run(Engine.Tool("ffmpeg.exe"),f,line=>{if(line.StartsWith("out_time_us=")){long us;if(Int64.TryParse(line.Substring(12),out us)&&len>0)ShowProgress(Math.Min(30,(int)(us/1e6/len*30)));}})!=0||cancelled)throw new IOException("Hi-Fi profil temizliği tamamlanamadı.");
     int preLag=effective>0?await Task.Run(()=>Engine.Lag(input,tmp,len)):0;
     await Task.Run(()=>Pcm16.Slice(tmp,preAligned,preLag,frames));ShowProgress(31);
     if(modelStrength==0){await Task.Run(()=>Pcm16.Slice(preAligned,raw,0,frames));}
     else{
      info.Text="2/2  Sony AI ayrıntı restorasyonu";
      string args=Engine.Join(ModelScript(3),"--input",preAligned,"--output",raw,"--strength",(modelStrength/100.0).ToString("0.00",CultureInfo.InvariantCulture),"--offline","--detail");
      int exit=await Run(ModelPython(3),args,line=>{Log(line);if(line.StartsWith("PROGRESS ")){int pr;if(Int32.TryParse(line.Substring(9),out pr))ShowProgress(31+pr*52/100);}});
      if(exit!=0||cancelled)throw new IOException("Hi-Fi AI ayrıntı restorasyonu tamamlanamadı.");
     }
     using(var check=new Pcm16(raw)){if(check.Frames!=frames||check.Rate!=48000)throw new IOException("Hi-Fi çıktı süresi kaynak ile eşleşmiyor.");}
     external=false;lag=0;
    }else if(mode>=2){
     if(!ModelReady(mode))throw new IOException("AI modeli henüz kurulu ve doğrulanmış değil.");info.Text=ModeName(mode)+" yükleniyor…";external=false;string args=Engine.Join(ModelScript(mode),"--input",input,"--output",raw,"--strength",(modelStrength/100.0).ToString("0.00",CultureInfo.InvariantCulture),"--offline")+(mode==2?" --proposed":"");int exit=await Run(ModelPython(mode),args,line=>{Log(line);if(line.StartsWith("PROGRESS ")){int pr;if(Int32.TryParse(line.Substring(9),out pr))ShowProgress(pr*83/100);}else if(line.StartsWith("STATUS "))try{BeginInvoke(new Action(()=>{if(busy)info.Text=ModeName(mode)+" · "+line.Substring(7);}));}catch{}});if(exit!=0||cancelled)throw new IOException("AI motoru tamamlanamadı. İşlem günlüğünü kontrol et.");using(var check=new Pcm16(raw)){if(check.Frames!=frames||check.Rate!=48000)throw new IOException("AI çıkışı kaynak ile aynı uzunlukta değil.");}
    }else if(custom){
     if(external){info.Text="İsteğe bağlı filtreler uygulanıyor…";string pre=Engine.Filter(0,0,limit,cutoff,doHum,false,0,0,false,rumble,dc,wt);if(await FilterFile(input,tmp,pre)!=0||cancelled)throw new IOException("Ön filtre tamamlanamadı.");filtered=tmp;}
     info.Text="Müzik korumalı AR / STFT motoru çalışıyor…";string prof=partial?profileSource:filtered;dsp=await Task.Run(()=>MusicDsp.Process(filtered,raw,opts,()=>cancelled,v=>ShowProgress(v*80/100),prof));
    }else{
     double st=partial?localQuiet:profileTime;double sample=Math.Max(0,Math.Min(.8,len-st));string f=gentle?Engine.GentleFilter:Engine.Filter(clicks,noise,limit,cutoff,doHum,!adaptive&&sample>.15,st,sample,false,rumble,dc,wt);if(await FilterFile(input,raw,f)!=0||cancelled)throw new IOException("Klasik filtre tamamlanamadı.");
    }
    if(cancelled)throw new OperationCanceledException();info.Text="A/B örnek hizalaması ve kalite ölçümü…";
    if(external)lag=await Task.Run(()=>Engine.Lag(input,raw,len));
    await Task.Run(()=>Pcm16.Slice(raw,output,lag,frames));ShowProgress(86);
    var q=await Task.Run(()=>QualityStats.Compare(input,output,delta,localQuiet,()=>cancelled));q.Dsp=dsp;q.Lag=lag;q.EngineName=gentle?"Hafif temizlik":mode==5?hybridNote:ModeName(mode)+(mode==4?" · "+hybridNote:mode>=2?" · "+modelStrength+"%":"");ShowProgress(99);return q;
   }finally{Delete(tmp);Delete(raw);Delete(preAligned);Delete(context);}
  }
  async Task Restore(){EnsureStudioContext();if(busy||ad==null)return;if(Mode==5&&aiStrength.Value>0&&ad.Seconds>12){double m=BabeMinutes(ad.Seconds);string estimate=m>=60?(m/60).ToString("0.0")+" saat":m.ToString("0.0")+" dakika";if(MessageBox.Show(this,"BABE-2 tam kayıt işlemi yaklaşık "+estimate+" sürebilir. Önce 3 saniyelik deneme yapman önerilir. İşlem boyunca iptal edilebilir. Devam edilsin mi?","BABE-2 | Uzun işlem",MessageBoxButtons.YesNo,MessageBoxIcon.Information)!=DialogResult.Yes)return;}Pause();Busy(true,"Temizleniyor…");string c=NewWav(),n=NewWav(),listen=NewWav();try{double st=profile.SelectedIndex==1?manualProfile:ad.QuietStart;
    QualityStats q=await Pipeline(orig,orig,c,n,st,st,false);var b=await Task.Run(()=>WaveData.Read(c));var d=await Task.Run(()=>WaveData.Read(n));if(q.AuditionGain>0)await Task.Run(()=>Pcm16.GainCopy(n,listen,q.AuditionGain));if(cancelled)throw new OperationCanceledException();CommitVersion(c,n,q.AuditionGain>0?listen:null,b,d,q,q.EngineName);var track=RegisterClean(c,q.EngineName);c=null;n=null;if(q.AuditionGain>0)listen=null;bool kept=await KeepResult(track,currentBase==null?"Kayıt":currentBase.Name,q.EngineName);info.Text="Hazır. "+(kept?"Saklandı: "+ArchiveFolderName:"Otomatik saklanamadı; sonucu dışa aktar.");
   }catch(Exception ex){info.Text=cancelled?"İptal edildi":ex.Message+" (Ayrıntı: İnce ayar › Günlük)";}finally{Delete(c);Delete(n);Delete(listen);Busy(false,info.Text);}}
  async Task Preview(){
   if(busy||ad==null)return;Pause();double offset;int[] modes;
   string[] names=Enumerable.Range(0,6).Select(i=>i==5?"BABE-2 (3 sürüm)":i==1&&GentleActive()?"Hafif temizlik":ModeName(i)).ToArray();bool[] ready=Enumerable.Range(0,6).Select(ModelReady).ToArray();
   using(var choice=new PreviewSelectionDialog(ad,cursor,names,ready,Mode)){if(choice.ShowDialog(this)!=DialogResult.OK)return;offset=choice.Offset;modes=choice.Modes;}
   long frames=(long)Math.Round(Math.Min(3,ad.Seconds-offset)*48000);if(frames<1)return;
   string a=NewWav();var tracks=new List<PreviewTrack>();var scratchFiles=new List<string>{a};var errors=new List<string>();previewBatchCount=modes.Length;previewBatchIndex=0;Busy(true,"3 saniyelik bölüm hazırlanıyor");
   try{
    await Task.Run(()=>Pcm16.Slice(orig,a,(long)Math.Round(offset*48000),frames));tracks.Add(new PreviewTrack("A · Orijinal",a));double st=profile.SelectedIndex==1?manualProfile:ad.QuietStart;double local=st>=offset&&st+.8<=offset+frames/48000.0?st-offset:WaveData.Read(a).QuietStart;
    for(int i=0;i<modes.Length;i++){
     if(cancelled)break;previewBatchIndex=i;int m=modes[i];string b=NewWav(),c=NewWav();scratchFiles.Add(b);scratchFiles.Add(c);int strength=m==4&&!ModelReady(3)?0:m>=2?aiStrengthValues[m-2]:0;
     info.Text="Deneme "+(i+1)+"/"+modes.Length+" · "+ModeName(m);
     try{string[] comps=null;if(m==5){comps=new[]{NewWav(),NewWav(),NewWav(),NewWav()};scratchFiles.AddRange(comps);}var q=await Pipeline(a,orig,b,c,st,local,true,m,strength,offset,comps);if(cancelled)break;if(comps==null)tracks.Add(new PreviewTrack(q.EngineName,b));else{tracks.Add(new PreviewTrack("Aalto (BABE-2 ön temizlik)",comps[3]));tracks.Add(new PreviewTrack("BABE-2 Tam %100",comps[0]));tracks.Add(new PreviewTrack("BABE-2 Karışım %50",comps[1]));tracks.Add(new PreviewTrack("BABE-2 Detay %80",comps[2]));}}
     catch(Exception ex){if(cancelled)break;errors.Add(ModeName(m)+": "+ex.Message);Log("Deneme hatası: "+errors[errors.Count-1]);}
    }
    previewBatchCount=0;string status=cancelled?"İptal edildi; tamamlanan denemeler korunuyor.":errors.Count>0?"Bazı denemeler başarısız; günlükte ayrıntı var.":"Çoklu denemeler hazır. Tam kayıt değişmedi.";Busy(false,status);
    if(tracks.Count>1){using(var f=new MultiPreviewWindow(tracks,offset))f.ShowDialog(this);}else if(errors.Count>0)info.Text=errors[0];
   }catch(Exception ex){info.Text=cancelled?"İptal edildi":ex.Message;}finally{previewBatchCount=0;foreach(string p in scratchFiles)Delete(p);Busy(false,info.Text);}
  }
  async Task Export(){if(busy||bd==null)return;using(var d=new SaveFileDialog{Title="Temiz kaydı kaydet",InitialDirectory=DefaultAudioFolder(),Filter="FLAC (kayıpsız)|*.flac|WAV (PCM)|*.wav|MP3|*.mp3|MP4 video (görüntü kopyası)|*.mp4",FileName=SafeStem(currentBase==null?Path.GetFileNameWithoutExtension(source):currentBase.Name)+"_temiz.flac",OverwritePrompt=true}){if(d.ShowDialog(this)!=DialogResult.OK)return;string dst=d.FileName,ext=Path.GetExtension(dst).ToLowerInvariant(),tmp=Path.Combine(Path.GetDirectoryName(dst),".sesstudio_"+Guid.NewGuid().ToString("N")+ext);Busy(true,"Dışa aktarılıyor…");try{string a=ext==".mp4"?Engine.Join("-hide_banner","-loglevel","error","-y","-i",source,"-i",clean,"-map","0:V:0","-map","1:a:0","-c:v","copy","-c:a","aac","-b:a","320k",tmp):Engine.Join("-hide_banner","-loglevel","error","-y","-i",clean,"-c:a",ext==".mp3"?"libmp3lame":ext==".wav"?"pcm_s16le":"flac",tmp);if(await Run(Engine.Tool("ffmpeg.exe"),a)!=0||cancelled)throw new IOException("Dışa aktarma başarısız.");if(File.Exists(dst))File.Replace(tmp,dst,null);else File.Move(tmp,dst);SessionTrack saved;if(sessionByPcm.TryGetValue(clean,out saved))saved.SavedPath=dst;info.Text="Kaydedildi: "+dst;}catch(Exception ex){info.Text=ex.Message;}finally{Delete(tmp);Busy(false,info.Text);}}}
  double PlaybackVolume(){double v=volume.Value/100.0;if(match.Checked&&ad!=null&&bd!=null&&selected<2){double rms=selected==0?ad.Rms:bd.Rms;v*=Math.Pow(10,(Math.Min(ad.Rms,bd.Rms)-rms)/20);}return v;}
  public async Task TestLoad(string path,int aiMode=0){await LoadSource(path);if(aiMode==-1)ApplyPreset(4);await Restore();if(aiMode==-1&&(qualityStats==null||qualityStats.EngineName!="Hafif temizlik"||presetChoice.SelectedIndex!=4))throw new IOException("Gentle preset not applied: "+info.Text);if(bd==null||nd==null)throw new IOException("Restoration test failed: "+info.Text);if(aiMode>=2){ShowFine(true);engineChoice.SelectedIndex=aiMode;Application.DoEvents();if(!aiFilters.Visible||!aiStrength.Visible||aiStrength.Value!=(aiMode==2?100:aiMode==4?35:65))throw new IOException("AI settings state invalid: "+aiStrength.Value+" panel "+aiFilters.Visible+" slider "+aiStrength.Visible+" parent "+(aiFilters.Parent==filterHost)+" bounds "+aiFilters.Bounds+" slider bounds "+aiStrength.Bounds);await Restore();if(versions.Count!=2||qualityStats==null||!qualityStats.EngineName.StartsWith(aiMode==2?"Aalto":aiMode==4?"Hi-Fi":"Sony")||!qualityStats.EngineName.EndsWith(aiMode==2?"100%":aiMode==4?"35%":"65%"))throw new IOException("AI restoration test failed: "+info.Text);resultList.SelectedIndex=0;if(!qualityStats.EngineName.StartsWith("Müzik"))throw new IOException("History switch failed");resultList.SelectedIndex=1;}}
  public async Task TestHiFi(string path,string target){await LoadSource(path);if(ad==null)throw new IOException("Source failed");ShowFine(true);engineChoice.SelectedIndex=4;Application.DoEvents();if(aiStrength.Value!=35||!hybridNoise.Visible||hybridNoise.Value!=18)throw new IOException("Hi-Fi controls not initialized");await Restore();if(bd==null||qualityStats==null||!qualityStats.EngineName.StartsWith("Hi-Fi")||!qualityStats.EngineName.EndsWith("35%"))throw new IOException("Hi-Fi failed: "+info.Text);File.Copy(clean,target,false);File.WriteAllText(target+".report.txt",qualityStats.EngineName+Environment.NewLine+qualityStats.Report());}
  string PathFor(int n){return n==0?orig:n==1?clean:boostC.Checked&&residueAudition!=null?residueAudition:residue;}
  void CloseMedia(){if(media!=null){try{media.Close();}catch{}media=null;}ready=playing=loading=false;}
  void LoadPlayer(bool start){string p=PathFor(selected);if(p==null)return;CloseMedia();var m=new System.Windows.Media.MediaPlayer();media=m;loading=true;m.Volume=PlaybackVolume();m.SpeedRatio=SelectedSpeed();m.MediaOpened+=(s,e)=>{if(media!=m)return;ready=true;loading=false;try{m.Position=TimeSpan.FromSeconds(Math.Max(0,cursor));m.SpeedRatio=SelectedSpeed();if(start){m.Play();playing=true;}else m.Pause();}catch(Exception ex){info.Text=ex.Message;}RefreshUI();};m.MediaFailed+=(s,e)=>{if(media!=m)return;CloseMedia();info.Text="Dahili oynatma açılamadı: Haricî aç düğmesini kullan.";RefreshUI();};m.MediaEnded+=(s,e)=>{if(media!=m)return;if(repeat){try{m.Position=TimeSpan.Zero;m.Play();cursor=0;playing=true;}catch{playing=false;}}else{playing=false;cursor=ad==null?0:ad.Seconds;}RefreshUI();};try{m.Open(new Uri(p));}catch(Exception ex){CloseMedia();info.Text=ex.Message;}RefreshUI();}
  void SelectTrack(int n){if(PathFor(n)==null)return;if(n==selected){SyncNativeSession();return;}bool was=playing;CapturePosition();CloseMedia();selected=n;SyncNativeSession();if(was)LoadPlayer(true);else RefreshUI();}
  void SeekLane(int n,double p){SelectTrack(n);Seek(p);}void Seek(double p){if(ad==null)return;cursor=Math.Max(0,Math.Min(ad.Seconds,p));if(ready&&media!=null)try{media.Position=TimeSpan.FromSeconds(cursor);}catch{}UpdatePosition();}
  void CapturePosition(){if(ready&&media!=null)try{cursor=media.Position.TotalSeconds;}catch{}}void Pause(){if(loading){CloseMedia();}if(media!=null)try{media.Pause();}catch{}playing=false;RefreshUI();}
  void Toggle(){if(PathFor(selected)==null)return;if(playing){Pause();return;}if(ad!=null&&cursor>=ad.Seconds-.05)cursor=0;if(!ready||media==null){LoadPlayer(true);return;}try{media.Position=TimeSpan.FromSeconds(cursor);media.Play();playing=true;}catch(Exception ex){info.Text=ex.Message;}RefreshUI();}
  void OpenExternal(){string p=PathFor(selected);if(p==null)return;Pause();try{Process.Start(new ProcessStartInfo{FileName=p,UseShellExecute=true});}catch(Exception ex){info.Text=ex.Message;}}
  static string Time(double d){var t=TimeSpan.FromSeconds(Math.Max(0,d));return ((int)t.TotalMinutes).ToString("00")+":"+t.Seconds.ToString("00");}
  void UpdatePosition(){waveA.Position=waveB.Position=waveN.Position=libraryWave.Position=cursor;if(activePage==2){waveA.Invalidate();waveB.Invalidate();waveN.Invalidate();}else if(activePage==0)libraryWave.Invalidate();RefreshTransport();}
  async Task Download(){await DownloadModern();}
 }
}
