using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Globalization;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace SesStudio {
 public partial class Studio {
  readonly Panel homePage=new Panel(),scopeBody=new Panel(),emptyLibrary=new Panel();
  readonly StudioButton homeTab=new StudioButton(),globalOpen=new StudioButton(),libAnalyze=new StudioButton(),libRestore=new StudioButton(),libExport=new StudioButton(),libOpen=new StudioButton(),libDownload=new StudioButton(),playerMute=new StudioButton(),repeatButton=new StudioButton(),helpButton=new StudioButton();
  readonly ListBox sessionList=new ListBox();
  readonly Label sessionCount=new Label(),sessionEmpty=new Label(),libTitle=new Label(),libMeta=new Label(),libNote=new Label(),transportTitle=new Label(),transportStatus=new Label(),downloadState=new Label(),downloadFile=new Label(),downloadDetails=new Label();
  readonly WaveLane libraryWave=new WaveLane("Dalga formu",Blue);
  readonly ComboBox speedChoice=new StudioCombo();
  readonly ToolTip uiTips=new ToolTip();
  bool shellBuilt,selectionSync,repeat,webPlaying,webMono;int activePage=0,lastVolume=85;
  double webTime,webDuration,pendingSeek;bool pendingPlay;
  static TableLayoutPanel Table(int cols,int rows,Color color){var p=new TableLayoutPanel{ColumnCount=cols,RowCount=rows,Dock=DockStyle.Fill,BackColor=color,Margin=new Padding(0),Padding=new Padding(0)};if(cols==1)FlexCol(p);if(rows==1)FlexRow(p);return p;}
  static void AbsCol(TableLayoutPanel p,int n){p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,n));}
  static void FlexCol(TableLayoutPanel p,float n=100){p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,n));}
  static void AbsRow(TableLayoutPanel p,int n){p.RowStyles.Add(new RowStyle(SizeType.Absolute,n));}
  static void FlexRow(TableLayoutPanel p,float n=100){p.RowStyles.Add(new RowStyle(SizeType.Percent,n));}
  static void ModernIcon(Button b,string icon,bool iconOnly=false,bool borderless=false){var sb=b as StudioButton;if(sb!=null){sb.IconKey=icon;sb.IconOnly=iconOnly;sb.Borderless=borderless;sb.Invalidate();}}
  void IconButton(StudioButton b,string icon,string tip,bool primary=false){Style(b,"",primary);ModernIcon(b,icon,true,!primary);b.AccessibleName=tip;uiTips.SetToolTip(b,tip);}
  void Nav(StudioButton b,string text,string key){Style(b,text,false);b.Nav=true;b.IconKey=key;b.Font=new Font("Segoe UI Semibold",10);b.Margin=new Padding(4,1,4,1);}
  void BuildModernShell(){
   KeyPreview=true;DoubleBuffered=true;
   var root=Table(1,3,Bg);FlexRow(root);AbsRow(root,66);AbsRow(root,28);Controls.Add(root);
   var main=Table(2,1,Bg);AbsCol(main,224);FlexCol(main);root.Controls.Add(main,0,0);
   Color back0=UiInk.Side;var side=Table(1,13,back0);side.Padding=new Padding(8,10,8,4);AbsRow(side,46);AbsRow(side,42);for(int i=0;i<6;i++)AbsRow(side,38);AbsRow(side,16);AbsRow(side,24);FlexRow(side);AbsRow(side,34);AbsRow(side,34);main.Controls.Add(side,0,0);
   var brand=Table(2,1,back0);AbsCol(brand,42);FlexCol(brand);brand.Controls.Add(new BrandMarkControl{BackColor=back0,Dock=DockStyle.Fill,Margin=new Padding(0)},0,0);var name=Heading("Makam Studio",14);name.Margin=new Padding(2);brand.Controls.Add(name,1,0);side.Controls.Add(brand,0,0);
   Style(globalOpen,"Dosya aç",false);ModernIcon(globalOpen,"plus");globalOpen.Margin=new Padding(4,2,4,5);side.Controls.Add(globalOpen,0,1);
   Nav(homeTab,"Kayıtlar","library");Nav((StudioButton)tabD,"İndir","download");Nav((StudioButton)tabR,"Temizle","wave");Nav((StudioButton)tabK,"Perde ve nota","music");Nav((StudioButton)tabC,"Canlı dinle","mic");Nav((StudioButton)tabM,"Metronom","metro");side.Controls.Add(tabC,0,6);side.Controls.Add(tabM,0,7);side.Controls.Add(homeTab,0,2);side.Controls.Add(tabD,0,3);side.Controls.Add(tabR,0,4);side.Controls.Add(tabK,0,5);
   SetLabel(sessionCount,"Oturum",Muted,9);sessionCount.Margin=new Padding(12,0,2,0);side.Controls.Add(sessionCount,0,9);
   var listHost=new Panel{Dock=DockStyle.Fill,BackColor=back0,Margin=new Padding(0,2,0,4)};
   sessionList.Dock=DockStyle.Fill;sessionList.BackColor=back0;sessionList.ForeColor=Ink;sessionList.BorderStyle=BorderStyle.None;sessionList.IntegralHeight=false;sessionList.DrawMode=DrawMode.OwnerDrawFixed;sessionList.ItemHeight=48;sessionList.Font=new Font("Segoe UI",9.5f);sessionList.DrawItem+=DrawSession;listHost.Controls.Add(sessionList);
   sessionEmpty.Text="Henüz kayıt yok";sessionEmpty.ForeColor=UiInk.Disabled;sessionEmpty.Font=new Font("Segoe UI",9);sessionEmpty.Dock=DockStyle.Fill;sessionEmpty.Padding=new Padding(12,4,0,0);sessionEmpty.TextAlign=ContentAlignment.TopLeft;listHost.Controls.Add(sessionEmpty);side.Controls.Add(listHost,0,10);
   var results=new StudioButton();Nav(results,"Sonuç klasörü","folder");results.Font=new Font("Segoe UI",9.5f);uiTips.SetToolTip(results,"Temizlenen ve transpoze edilen her sonuç burada saklanır");side.Controls.Add(results,0,11);Nav(helpButton,"Kısayollar","info");helpButton.Font=new Font("Segoe UI",9.5f);side.Controls.Add(helpButton,0,12);
   results.Click+=(s,e)=>{try{Directory.CreateDirectory(ArchiveFolder());System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo{FileName=ArchiveFolder(),UseShellExecute=true});}catch(Exception ex){info.Text=ex.Message;}};
   scopeBody.Dock=DockStyle.Fill;scopeBody.Margin=new Padding(16,10,16,12);main.Controls.Add(scopeBody,1,0);
   foreach(var page in new[]{restoration,downloadPage,komaPage,homePage}){page.BackColor=Bg;page.Dock=DockStyle.Fill;page.Visible=false;scopeBody.Controls.Add(page);}
   BuildRestore();BuildDownload();BuildKoma();BuildLibrary();
   BuildGlobalPlayer(root);
   var status=Table(3,1,UiInk.Side);status.Padding=new Padding(18,0,12,3);FlexCol(status);AbsCol(status,200);AbsCol(status,84);
   info.Text="Hazır";info.Font=new Font("Segoe UI",9);info.ForeColor=Muted;info.Dock=DockStyle.Fill;info.TextAlign=ContentAlignment.MiddleLeft;info.AutoEllipsis=true;status.Controls.Add(info,0,0);
   progress.Dock=DockStyle.Fill;progress.Margin=new Padding(8,4,8,4);status.Controls.Add(progress,1,0);Style(cancel,"İptal",false);cancel.Margin=new Padding(2,0,2,0);status.Controls.Add(cancel,2,0);root.Controls.Add(status,0,2);
   globalOpen.Click+=async(s,e)=>await OpenLocalFiles();
   homeTab.Click+=async(s,e)=>await GoLibrary();
   tabR.Click+=async(s,e)=>await GoRestoration();
   tabD.Click+=(s,e)=>{if(!busy&&!analysisLoading)ViewPage(1);};
   tabK.Click+=async(s,e)=>{if(!busy&&!analysisLoading)await OpenKoma(true);};
   tabC.Click+=async(s,e)=>await OpenLive();
   tabM.Click+=async(s,e)=>await OpenMetronome();
   cancel.Click+=(s,e)=>{if(analysisLoading){CancelAnalysis();return;}cancelled=true;try{if(process!=null&&!process.HasExited)process.Kill();}catch{}};
   sessionList.SelectedIndexChanged+=async(s,e)=>{if(!selectionSync&&!busy&&!analysisLoading&&sessionList.SelectedItem is SessionTrack){var t=(SessionTrack)sessionList.SelectedItem;SelectSession(t);if(activePage==3){if(currentAnalysis!=t)await AnalyzeSelected();}else{await ActivateNative(t);if(activePage==1)ViewPage(0);RefreshUI();}}};
   helpButton.Click+=(s,e)=>ShowHelp();
   shellBuilt=true;ViewPage(0);RefreshShell();
  }
  void ShowHelp(){
   using(var f=new StudioForm{Text="Kısayollar",ClientSize=new Size(360,250),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,StartPosition=FormStartPosition.CenterParent,BackColor=Bg,ForeColor=Ink,KeyPreview=true}){
    var keys=new[]{"Ctrl + O","Dosya aç","Ctrl + L","Bağlantıdan indir","Boşluk","Oynat / duraklat","← / →","5 saniye geri / ileri"};
    var p=new CardPanel{ColumnCount=2,RowCount=5,Padding=new Padding(20,16,16,12)};AbsCol(p,110);FlexCol(p);for(int i=0;i<4;i++)AbsRow(p,42);FlexRow(p);
    for(int i=0;i<4;i++){p.Controls.Add(L(keys[i*2],10,Green),0,i);p.Controls.Add(L(keys[i*2+1]),1,i);}
    var pad=new Panel{Dock=DockStyle.Fill,Padding=new Padding(16)};pad.Controls.Add(p);f.Controls.Add(pad);f.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)f.Close();};f.ShowDialog(this);
   }
  }
  void DrawSession(object s,DrawItemEventArgs e){
   if(e.Index<0||e.Index>=sessionList.Items.Count)return;var t=sessionList.Items[e.Index] as SessionTrack;if(t==null)return;
   bool active=(e.State&DrawItemState.Selected)!=0;Color bg=active?UiInk.Raised:UiInk.Side;
   using(var b=new SolidBrush(UiInk.Side))e.Graphics.FillRectangle(b,e.Bounds);
   var r=new RectangleF(e.Bounds.X+4,e.Bounds.Y+2,e.Bounds.Width-8,e.Bounds.Height-4);UiTheme.Fill(e.Graphics,r,8,bg);
   Color tint=t.Kind=="Temizlenmiş"?Green:t.Kind=="Transpoze"?Amber:Blue;
   UiInk.Icon(e.Graphics,"music",new RectangleF(e.Bounds.X+12,e.Bounds.Y+14,15,15),tint);
   var tr=new Rectangle(e.Bounds.X+35,e.Bounds.Y+5,Math.Max(1,e.Bounds.Width-43),21);
   TextRenderer.DrawText(e.Graphics,t.Name,sessionList.Font,tr,active?Ink:UiInk.Text,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter);
   using(var small=new Font("Segoe UI",8.2f))TextRenderer.DrawText(e.Graphics,t.Kind+"  ·  "+Time(t.Seconds),small,new Rectangle(tr.X,e.Bounds.Y+26,tr.Width,17),Muted,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
  }
  void BuildLibrary(){
   var p=Table(1,4,Bg);AbsRow(p,44);AbsRow(p,26);FlexRow(p);AbsRow(p,48);homePage.Controls.Add(p);
   var top=Table(2,1,Bg);FlexCol(top);AbsCol(top,166);SetLabel(libTitle,"",Ink,18);libTitle.Font=new Font("Segoe UI Semibold",18);libTitle.Margin=new Padding(0);top.Controls.Add(libTitle,0,0);Style(libDownload,"Bağlantıdan indir",false);ModernIcon(libDownload,"download");top.Controls.Add(libDownload,1,0);p.Controls.Add(top,0,0);
   SetLabel(libMeta,"",Muted,10);libMeta.Margin=new Padding(2,0,4,0);p.Controls.Add(libMeta,0,1);
   libraryWave.Dock=DockStyle.Fill;libraryWave.Margin=new Padding(0);libraryWave.Seek=x=>Seek(x);var waveHost=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0,8,0,8)};waveHost.Controls.Add(libraryWave);emptyLibrary.Dock=DockStyle.Fill;emptyLibrary.BackColor=Bg;emptyLibrary.Cursor=Cursors.Hand;emptyLibrary.AllowDrop=true;waveHost.Controls.Add(emptyLibrary);p.Controls.Add(waveHost,0,2);emptyLibrary.Paint+=(s,e)=>DrawEmptyLibrary(e.Graphics);emptyLibrary.Resize+=(s,e)=>emptyLibrary.Invalidate();emptyLibrary.Click+=async(s,e)=>await OpenLocalFiles();emptyLibrary.DragEnter+=(s,e)=>{e.Effect=!busy&&!analysisLoading&&e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;};emptyLibrary.DragDrop+=async(s,e)=>{if(busy||analysisLoading)return;var files=e.Data.GetData(DataFormats.FileDrop) as string[];if(files==null)return;foreach(var file in files.Where(File.Exists)){await LoadSource(file,false);if(cancelled)break;}ViewPage(0);};
   var actions=Table(4,1,Bg);AbsCol(actions,150);AbsCol(actions,170);AbsCol(actions,150);FlexCol(actions);Style(libRestore,"Temizle",true);ModernIcon(libRestore,"wave");Style(libAnalyze,"Perde ve nota",false);ModernIcon(libAnalyze,"music");Style(libExport,"Dışa aktar",false);ModernIcon(libExport,"export");actions.Controls.Add(libRestore,0,0);actions.Controls.Add(libAnalyze,1,0);actions.Controls.Add(libExport,2,0);p.Controls.Add(actions,0,3);
   libOpen.Click+=async(s,e)=>await OpenLocalFiles();libDownload.Click+=(s,e)=>ViewPage(1);
   libAnalyze.Click+=async(s,e)=>await OpenKoma(true);
   libRestore.Click+=async(s,e)=>await OpenAsRestoration(ChosenTrack);
   libExport.Click+=async(s,e)=>await ExportSelectedAsset();
  }
  void DrawEmptyLibrary(Graphics g){UiTheme.Fill(g,new RectangleF(0,0,emptyLibrary.Width-1,emptyLibrary.Height-1),12,Card);int x=emptyLibrary.Width/2,y=emptyLibrary.Height/2;UiInk.Icon(g,"folder",new RectangleF(x-16,y-58,32,32),Muted);using(var f=new Font("Segoe UI Semibold",14))TextRenderer.DrawText(g,"Dosyayı buraya bırak ya da tıkla",f,new Rectangle(12,y-13,Math.Max(1,emptyLibrary.Width-24),32),Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);using(var f=new Font("Segoe UI",10))TextRenderer.DrawText(g,"Ses veya video",f,new Rectangle(12,y+22,Math.Max(1,emptyLibrary.Width-24),30),Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);}
  void BuildGlobalPlayer(TableLayoutPanel root){
   Color dark=UiInk.Side;var bar=Table(5,1,dark);bar.Padding=new Padding(12,8,16,4);AbsCol(bar,250);AbsCol(bar,196);FlexCol(bar);AbsCol(bar,88);AbsCol(bar,150);root.Controls.Add(bar,0,1);
   var title=Table(1,2,dark);title.Margin=new Padding(6,2,0,2);FlexRow(title,54);FlexRow(title,46);SetLabel(transportTitle,"Kayıt seçilmedi",Ink,10);transportTitle.Font=new Font("Segoe UI Semibold",10);title.Controls.Add(transportTitle,0,0);SetLabel(transportStatus,"",Muted,9);title.Controls.Add(transportStatus,0,1);bar.Controls.Add(title,0,0);
   var buttons=Table(5,1,dark);for(int i=0;i<5;i++)FlexCol(buttons,i==2?24:19);IconButton((StudioButton)back,"back","5 saniye geri");IconButton((StudioButton)play,"play","Oynat / duraklat",true);((StudioButton)play).Round=true;IconButton((StudioButton)stop,"stop","Durdur");IconButton((StudioButton)forward,"forward","5 saniye ileri");IconButton(repeatButton,"repeat","Tekrar çal");foreach(var btn in new[]{back,stop,forward,(Button)repeatButton})btn.Margin=new Padding(2,9,2,9);play.Margin=new Padding(0,5,0,5);buttons.Controls.Add(stop,0,0);buttons.Controls.Add(back,1,0);buttons.Controls.Add(play,2,0);buttons.Controls.Add(forward,3,0);buttons.Controls.Add(repeatButton,4,0);bar.Controls.Add(buttons,1,0);
   var seek=Table(2,1,dark);FlexCol(seek);AbsCol(seek,98);Bar(timeline,0,1000,0);timeline.Margin=new Padding(8,0,4,0);seek.Controls.Add(timeline,0,0);SetLabel(timeLabel,"00:00 / 00:00",Muted,9);seek.Controls.Add(timeLabel,1,0);bar.Controls.Add(seek,2,0);
   DarkCombo(speedChoice,new[]{"0,5×","0,75×","1×","1,25×","1,5×","2×"});speedChoice.SelectedIndex=2;speedChoice.Margin=new Padding(4,11,4,0);bar.Controls.Add(speedChoice,3,0);
   var vol=Table(2,1,dark);AbsCol(vol,38);FlexCol(vol);IconButton(playerMute,"volume","Sesi kapat / aç");playerMute.Margin=new Padding(2,9,2,9);vol.Controls.Add(playerMute,0,0);Bar(volume,0,100,85);volume.Margin=new Padding(0);vol.Controls.Add(volume,1,0);bar.Controls.Add(vol,4,0);
   back.Click+=(s,e)=>Transport("back");play.Click+=(s,e)=>Transport("toggle");stop.Click+=(s,e)=>Transport("stop");forward.Click+=(s,e)=>Transport("forward");
   repeatButton.Click+=(s,e)=>{repeat=!repeat;Transport("repeat",repeat?1:0);RefreshTransport();};
   timeline.Scroll+=(s,e)=>{if(!syncSeek)Transport("seek",timeline.Value/1000.0*(activePage==3?webDuration:(ad==null?0:ad.Seconds)));};
   volume.Scroll+=(s,e)=>{Transport("volume",volume.Value/100.0);RefreshTransport();};
   playerMute.Click+=(s,e)=>{if(volume.Value>0){lastVolume=volume.Value;volume.Value=0;}else volume.Value=Math.Max(1,lastVolume);Transport("volume",volume.Value/100.0);RefreshTransport();};
   speedChoice.SelectedIndexChanged+=(s,e)=>Transport("speed",SelectedSpeed());
   uiTips.SetToolTip(speedChoice,"Çalma hızı");
  }
  double SelectedSpeed(){return new[]{.5,.75,1,1.25,1.5,2}[Math.Max(0,speedChoice.SelectedIndex)];}
  async void Transport(string action,double value=0){
   if(closed)return;
   if(activePage==3){if(!webReady||web==null||currentAnalysis==null)return;try{await web.CoreWebView2.ExecuteScriptAsync("window.studioTransport("+json.Serialize(action)+","+value.ToString(CultureInfo.InvariantCulture)+");");}catch{}return;}
   if(action=="volume"){if(media!=null)media.Volume=PlaybackVolume();return;}if(action=="speed"){if(media!=null)try{media.SpeedRatio=value;}catch{}return;}if(action=="repeat")return;if(ad==null)return;
   if(action=="toggle")Toggle();else if(action=="stop"){Pause();Seek(0);}else if(action=="seek")Seek(value);else if(action=="back")Seek(cursor-5);else if(action=="forward")Seek(cursor+5);
  }
  void HandlePlayerMessage(string msg){
   var a=msg.Split('|');if(a.Length!=6||currentAnalysis==null||a[1]!=currentAnalysis.Id)return;
   double v,w;if(!Double.TryParse(a[2],NumberStyles.Float,CultureInfo.InvariantCulture,out v)||!Double.TryParse(a[3],NumberStyles.Float,CultureInfo.InvariantCulture,out w))return;
   webTime=Math.Max(0,Math.Min(w,v));webDuration=w;webPlaying=a[4]=="1";webMono=a[5]=="1";if(activePage==3)RefreshTransport();
  }
  void RefreshTransport(){
   if(!shellBuilt)return;
   bool inKoma=activePage==3;bool has=inKoma?currentAnalysis!=null&&!analysisLoading:ad!=null;bool isPlaying=inKoma?webPlaying:playing;bool isLoading=!inKoma&&loading;
   SessionTrack t=inKoma?currentAnalysis:NativeAsset();
   string title=t==null?(has&&currentBase!=null?currentBase.Name:"Kayıt seçilmedi"):t.Name;
   if(!inKoma&&selected==2&&has)title="Çıkarılan fark · "+(currentBase==null?"Kayıt":currentBase.Name);
   transportTitle.Text=title;transportStatus.Text=has?((inKoma&&webMono?"Mono transpoze ön dinleme":!inKoma&&selected==2?"C · Fark":t==null?"Orijinal":t.Kind)+(isLoading?"  · Hazırlanıyor":isPlaying?"  · Çalıyor":"  · Duraklatıldı")):analysisLoading?"Perde analizi yapılıyor":"";
   transportStatus.ForeColor=isPlaying?Green:Muted;transportTitle.ForeColor=has?Ink:Muted;
   foreach(var b in new[]{back,play,stop,forward,(Button)repeatButton})b.Enabled=has&&!isLoading;
   timeline.Enabled=has&&!isLoading;volume.Enabled=true;playerMute.Enabled=true;speedChoice.Enabled=has&&!isLoading;
   ModernIcon(play,isPlaying?"pause":"play",true);play.AccessibleName=isPlaying?"Duraklat":"Oynat";play.Invalidate();
   repeatButton.ForeColor=repeat?Green:Ink;repeatButton.BackColor=repeat?UiInk.Raised:UiInk.Side;repeatButton.Borderless=!repeat;repeatButton.Invalidate();
   ModernIcon(playerMute,volume.Value==0?"mute":"volume",true,true);volumeValue.Text=volume.Value+"%";
   double pos=inKoma?webTime:cursor,duration=inKoma?webDuration:ad==null?0:ad.Seconds;
   syncSeek=true;timeline.Value=duration>0?(int)Math.Max(0,Math.Min(1000,pos/duration*1000)):0;syncSeek=false;timeLabel.Text=Time(pos)+" / "+Time(duration);
  }
  SessionTrack NativeAsset(){SessionTrack t;if(selected==1&&clean!=null&&sessionByPcm.TryGetValue(clean,out t))return t;if(selected==0)return currentBase;return null;}
  void SyncNativeSession(){var t=NativeAsset();if(t!=null)SelectSession(t);}
  async Task ActivateNative(SessionTrack t){
   if(t==null||busy||analysisLoading)return;
   if(t==currentBase){SelectTrack(0);SelectSession(t);return;}
   int i=versions.FindIndex(v=>String.Equals(v.Clean,t.File,StringComparison.OrdinalIgnoreCase)||sessionByPcm.ContainsKey(v.Clean)&&sessionByPcm[v.Clean]==t);
   if(i>=0){if(resultList.SelectedIndex!=i)resultList.SelectedIndex=i;else SelectTrack(1);SelectSession(t);return;}
   await LoadSource(t.File,false);
  }
  async Task OpenAsRestoration(SessionTrack t){
   if(busy||analysisLoading)return;double target=activePage==3?webTime:cursor;var same=(activePage==3&&currentAnalysis==t)||NativeAsset()==t;
   if(t!=null&&currentBase!=t)await LoadSource(t.File,false);else if(t==currentBase&&t!=null)SelectTrack(0);
   ViewPage(2);if(t!=null&&same)Seek(target);
  }
  async Task GoRestoration(){
   if(busy||analysisLoading)return;
   if(activePage==3&&ChosenTrack!=null){double t=webTime;PauseKoma();await ActivateNative(ChosenTrack);Seek(t);}
   ViewPage(2);
  }
  async Task GoLibrary(){
   if(busy||analysisLoading)return;
   if(activePage==3&&ChosenTrack!=null){double t=webTime;PauseKoma();await ActivateNative(ChosenTrack);Seek(t);}
   else if(NativeAsset()==null&&currentBase!=null){await ActivateNative(currentBase);}
   ViewPage(0);
  }
  internal void ViewPage(int page){
   if(activePage==3&&page!=3)PauseKoma();if((activePage==4)!=(page==4))SetLive(page==4);if((activePage==5)!=(page==5))SetMetronome(page==5);
   activePage=page;homePage.Visible=page==0;downloadPage.Visible=page==1;restoration.Visible=page==2;komaPage.Visible=page>=3;
   komaTitle.Text=page==5?"Metronom":page==4?"Canlı dinle":"Perde ve nota";analyzeBtn.Visible=restoreAsset.Visible=exportAsset.Visible=page<4;
   (page==0?homePage:page==1?downloadPage:page==2?restoration:komaPage).BringToFront();
   var buttons=new[]{homeTab,(StudioButton)tabD,(StudioButton)tabR,(StudioButton)tabK,(StudioButton)tabC,(StudioButton)tabM};for(int i=0;i<buttons.Length;i++){buttons[i].ActiveNav=i==page;buttons[i].Invalidate();}
   if(page>=4)RefreshKoma();else RefreshShell();
  }
  void RefreshShell(){
   if(!shellBuilt)return;bool enabled=!busy&&!analysisLoading;progress.Visible=!enabled;cancel.Visible=!enabled;
   homeTab.Enabled=globalOpen.Enabled=libOpen.Enabled=libDownload.Enabled=sessionList.Enabled=enabled;
   tabD.Enabled=tabR.Enabled=tabK.Enabled=tabC.Enabled=tabM.Enabled=enabled;
   sessionCount.Text="Oturum"+(sessionTracks.Count>0?"  ·  "+sessionTracks.Count:"");
   sessionEmpty.Visible=sessionTracks.Count==0;sessionList.Visible=sessionTracks.Count>0;
   if(sessionEmpty.Visible)sessionEmpty.BringToFront();
   var asset=NativeAsset();bool has=ad!=null&&asset!=null;
   if(activePage==0){
    libTitle.Text=has?asset.Name:"Kayıtlar";libMeta.Text=has?asset.Kind+"  ·  "+Time(asset.Seconds):"Bir kayıt aç veya indir";
    emptyLibrary.Visible=!has;if(!has)emptyLibrary.BringToFront();libraryWave.Visible=has;libraryWave.Data=has?(selected==1?bd:ad):null;libraryWave.Tint=has&&selected==1?Green:Blue;libraryWave.Invalidate();
   }
   libAnalyze.Enabled=libRestore.Enabled=libExport.Enabled=enabled&&has;RefreshTransport();
  }
  async Task OpenLocalFiles(){
   EnsureStudioContext();if(busy||analysisLoading)return;int page=activePage;
   using(var d=new OpenFileDialog{Title="Makam Studio | Kayıt aç",Filter="Ses ve video|*.wav;*.mp3;*.flac;*.m4a;*.aac;*.ogg;*.mp4;*.mkv;*.webm;*.mov;*.avi|Tüm dosyalar|*.*",Multiselect=true}){
    if(d.ShowDialog(this)!=DialogResult.OK)return;foreach(string f in d.FileNames){await LoadSource(f,false);if(cancelled)break;}
    if(ad!=null&&page==3&&d.FileNames.Length==1)await OpenKoma(true);else if(page==2&&d.FileNames.Length==1)ViewPage(2);else ViewPage(0);
   }
  }
  protected override bool ProcessCmdKey(ref Message m,Keys key){
   if(key==(Keys.Control|Keys.O)){if(!busy&&!analysisLoading)BeginInvoke(new Action(async()=>await OpenLocalFiles()));return true;}
   if(key==(Keys.Control|Keys.L)){if(!busy&&!analysisLoading){ViewPage(1);url.Focus();}return true;}
   Control focused=this.ActiveControl;while(focused is ContainerControl&&((ContainerControl)focused).ActiveControl!=null)focused=((ContainerControl)focused).ActiveControl;
   if(!(focused is TextBoxBase)&&!(focused is ComboBox)&&!(focused is StudioSlider)&&!(focused is ButtonBase)&&!(focused is ListBox)&&activePage!=3){
    if(activePage==5){if(key==Keys.Space){ToggleMetronome();return true;}return base.ProcessCmdKey(ref m,key);}
    if(key==Keys.Space){Transport("toggle");return true;}if(key==Keys.Left){Transport("back");return true;}if(key==Keys.Right){Transport("forward");return true;}
   }return base.ProcessCmdKey(ref m,key);
  }
 }
}