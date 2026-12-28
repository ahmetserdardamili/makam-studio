using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace SesStudio {
 public partial class Studio {
  readonly StudioButton downloadAnalyze=new StudioButton(),downloadRestore=new StudioButton(),downloadFolder=new StudioButton();
  SessionTrack latestDownloadTrack;bool downloadPageBuilt;
  static string DefaultAudioFolder(){
   string folderName="ses dosyaları";
   string root=AppDomain.CurrentDomain.BaseDirectory;
   string relative=Path.GetFullPath(Path.Combine(root,"..","..",folderName));
   string desktop=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Ahmet",folderName);
   if(Directory.Exists(relative))return relative;
   if(Directory.Exists(desktop))return desktop;
   string music=Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
   return Directory.Exists(music)?music:Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
  }
  static bool IsAudioExtension(string ext){return new[]{".wav",".flac",".mp3",".m4a",".aac",".ogg",".opus",".wma",".aiff"}.Contains(ext,StringComparer.OrdinalIgnoreCase);}

  void BuildDownloadPage(){
   var page=Table(3,1,Bg);FlexCol(page,50);AbsCol(page,740);FlexCol(page,50);downloadPage.Controls.Add(page);
   var layout=Table(1,5,Bg);AbsRow(layout,50);AbsRow(layout,296);AbsRow(layout,12);AbsRow(layout,150);FlexRow(layout);page.Controls.Add(layout,1,0);layout.Controls.Add(Heading("Bağlantıdan indir",18),0,0);
   var form=Grid(1,9);form.Margin=new Padding(0);form.Padding=new Padding(18,12,18,12);FlexCol(form);foreach(int h in new[]{22,42,30,42,30,42,14,46})AbsRow(form,h);FlexRow(form);layout.Controls.Add(form,0,1);
   form.Controls.Add(Caption("Bağlantı"),0,0);
   var linkRow=Table(2,1,Card);FlexCol(linkRow);AbsCol(linkRow,112);var paste=new StudioButton();Style(paste,"Yapıştır",false);ModernIcon(paste,"clipboard");linkRow.Controls.Add(new FieldPanel(url),0,0);linkRow.Controls.Add(paste,1,0);form.Controls.Add(linkRow,0,1);
   var labels=Split(34,28,38);labels.Controls.Add(Caption("Biçim"),0,0);labels.Controls.Add(Caption("Video çözünürlüğü"),1,0);labels.Controls.Add(Caption("Bitince"),2,0);form.Controls.Add(labels,0,2);
   var formats=Split(34,28,38);DarkCombo(format,new[]{"MP3","FLAC","MP4 video","Özgün video"});DarkCombo(quality,new[]{"En iyi","1080p","720p","480p"});DarkCombo(afterDownload,new[]{"Perde ve notayı aç","Temizlemeye geç","Kayıtlara ekle"});quality.Enabled=false;format.SelectedIndexChanged+=(a,b)=>quality.Enabled=format.SelectedIndex>=2;foreach(var c in new[]{format,quality,afterDownload})c.Margin=new Padding(3,5,3,0);formats.Controls.Add(format,0,0);formats.Controls.Add(quality,1,0);formats.Controls.Add(afterDownload,2,0);form.Controls.Add(formats,0,3);
   form.Controls.Add(Caption("Klasör"),0,4);var folderRow=Table(2,1,Card);FlexCol(folderRow);AbsCol(folderRow,112);folder.Text=DefaultAudioFolder();Style(outPick,"Gözat",false);ModernIcon(outPick,"folder");folderRow.Controls.Add(new FieldPanel(folder),0,0);folderRow.Controls.Add(outPick,1,0);form.Controls.Add(folderRow,0,5);
   Style(get,"İndir",true);ModernIcon(get,"download");get.Font=new Font("Segoe UI Semibold",11);form.Controls.Add(get,0,7);
   paste.Click+=(a,b)=>{try{if(Clipboard.ContainsText())url.Text=Clipboard.GetText().Trim();}catch{}};
   outPick.Click+=(a,b)=>{using(var dlg=new FolderBrowserDialog()){if(Directory.Exists(folder.Text))dlg.SelectedPath=folder.Text;if(dlg.ShowDialog(this)==DialogResult.OK)folder.Text=dlg.SelectedPath;}};
   get.Click+=async(a,b)=>await Download();
   url.KeyDown+=async(s,e)=>{if(e.KeyCode==Keys.Enter&&!busy){e.SuppressKeyPress=true;await Download();}};
   var state=Grid(1,4);state.Margin=new Padding(0);state.Padding=new Padding(18,12,18,12);FlexCol(state);foreach(int h in new[]{26,28,24})AbsRow(state,h);FlexRow(state);layout.Controls.Add(state,0,3);
   SetLabel(downloadState,"Hazır",Green,10);downloadState.Font=new Font("Segoe UI Semibold",10);state.Controls.Add(downloadState,0,0);SetLabel(downloadFile,"Henüz indirme yok",Ink,10);state.Controls.Add(downloadFile,0,1);SetLabel(downloadDetails,"",Muted,9);state.Controls.Add(downloadDetails,0,2);
   var after=Split(28,22,25,25);Style(downloadAnalyze,"Perde ve nota",false);ModernIcon(downloadAnalyze,"music");Style(downloadRestore,"Temizle",false);ModernIcon(downloadRestore,"wave");Style(downloadFolder,"Klasör",false);ModernIcon(downloadFolder,"folder");var journal=new StudioButton();Style(journal,"Günlük",false);ModernIcon(journal,"info");journal.Click+=(s,e)=>ShowLog();after.Controls.Add(downloadAnalyze,0,0);after.Controls.Add(downloadRestore,1,0);after.Controls.Add(downloadFolder,2,0);after.Controls.Add(journal,3,0);state.Controls.Add(after,0,3);
   downloadAnalyze.Click+=async(s,e)=>{if(latestDownloadTrack!=null&&!busy&&!analysisLoading){SelectSession(latestDownloadTrack);await OpenKoma(true);}};
   downloadRestore.Click+=async(s,e)=>{if(latestDownloadTrack!=null)await OpenAsRestoration(latestDownloadTrack);};
   downloadFolder.Click+=(s,e)=>{try{string p=File.Exists(downloaded)?Path.GetDirectoryName(downloaded):folder.Text;if(Directory.Exists(p))Process.Start(new ProcessStartInfo{FileName=p,UseShellExecute=true});}catch(Exception ex){info.Text=ex.Message;}};
   downloadPageBuilt=true;UpdateDownloadActions();
  }
  void UpdateDownloadActions(){if(!downloadPageBuilt)return;bool ok=!busy&&!analysisLoading;downloadAnalyze.Enabled=downloadRestore.Enabled=ok&&latestDownloadTrack!=null;downloadFolder.Enabled=ok;url.Enabled=folder.Enabled=format.Enabled=outPick.Enabled=ok;quality.Enabled=ok&&format.SelectedIndex>=2;}
  void DownloadProgress(string line){
   if(closed||IsDisposed)return;
   if(InvokeRequired){try{BeginInvoke(new Action<string>(DownloadProgress),line);}catch{}return;}
   if(!busy||!line.StartsWith("VI_PROGRESS|"))return;var a=line.Split('|');if(a.Length<4)return;
   double pct;string p=a[1].Trim().TrimEnd('%');if(Double.TryParse(p,NumberStyles.Float,CultureInfo.InvariantCulture,out pct)){ShowProgress((int)Math.Round(Math.Min(99,pct)));downloadState.Text="İndiriliyor · "+pct.ToString("0")+"%";}
   string details="";if(!String.IsNullOrWhiteSpace(a[2])&&a[2]!="Unknown")details=a[2].Trim();if(!String.IsNullOrWhiteSpace(a[3])&&a[3]!="Unknown")details+=(details.Length>0?"  ·  ":"")+"Kalan "+a[3].Trim();downloadDetails.Text=details;
  }
  async Task DownloadModern(){
   EnsureStudioContext();if(busy||analysisLoading)return;Uri u;if(!Uri.TryCreate(url.Text.Trim(),UriKind.Absolute,out u)||(u.Scheme!="http"&&u.Scheme!="https")){info.Text="Geçerli bir bağlantı gir.";downloadState.Text="Bağlantıyı kontrol et";url.Focus();return;}
   if(!Directory.Exists(folder.Text)){info.Text="Geçerli bir kayıt klasörü seç.";downloadState.Text="Klasör bulunamadı";return;}
   string engine=Engine.Tool("yt-dlp.exe");if(engine==null){info.Text="İndirme motoru bulunamadı.";downloadState.Text="yt-dlp bulunamadı";return;}
   int choice=format.SelectedIndex,next=afterDownload.SelectedIndex,res=quality.SelectedIndex;
   downloaded=null;latestDownloadTrack=null;downloadFile.Text=u.Host;downloadState.Text="Bağlantı hazırlanıyor…";downloadDetails.Text="";Busy(true,"İndirme başlatılıyor…");UpdateDownloadActions();
   if(next==0&&!webReady&&!webStarting){var warmUp=InitializeKoma();}
   bool success=false;
   try{
    var a=new List<string>{"--ignore-config","--no-playlist","--no-overwrites","--windows-filenames","--newline","--no-simulate","--print","after_move:VI_FILE|%(filepath)s","--progress","--progress-template","download:VI_PROGRESS|%(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s","--encoding","utf-8","-P",folder.Text,"-o","%(title)s [%(id)s].%(ext)s"};
    string ff=Engine.Tool("ffmpeg.exe");if(ff!=null)a.AddRange(new[]{"--ffmpeg-location",Path.GetDirectoryName(ff)});string den=Engine.Tool("deno.exe");if(den!=null)a.AddRange(new[]{"--js-runtimes","deno:"+den});
    if(choice==0||choice==1)a.AddRange(new[]{"-f","bestaudio/best","-x","--audio-format",choice==0?"mp3":"flac","--audio-quality","0"});
    else{string h=res==0?"":"[height<=?"+new[]{"","1080","720","480"}[res]+"]";a.AddRange(new[]{"-f","bv*"+h+"+ba/b"+h});if(choice==2)a.AddRange(new[]{"--merge-output-format","mp4","--remux-video","mp4"});}
    a.Add("--");a.Add(u.AbsoluteUri);
    int ret=await Run(engine,String.Join(" ",a.Select(Engine.Q)),line=>{if(line.StartsWith("VI_FILE|"))downloaded=line.Substring(8).Trim();else if(line.StartsWith("VI_PROGRESS|"))DownloadProgress(line);else Log(line);});
    if(cancelled)throw new OperationCanceledException();if(ret!=0||!File.Exists(downloaded))throw new IOException("İndirme tamamlanamadı. İşlem ayrıntılarına bak.");
    success=true;downloadFile.Text=Path.GetFileName(downloaded);downloadDetails.Text=(new FileInfo(downloaded).Length/1024.0/1024).ToString("0.0")+" MB  ·  "+Path.GetExtension(downloaded).TrimStart('.').ToUpperInvariant();downloadState.Text="İndirildi";info.Text="İndirildi · kayıt hazırlanıyor…";
   }catch(Exception ex){downloadState.Text=cancelled?"İptal edildi":"İndirme başarısız";downloadDetails.Text=cancelled?"":ex.Message;info.Text=downloadState.Text;}
   finally{Busy(false,info.Text);UpdateDownloadActions();}
   if(!success)return;
   // No intermediate restoration screen: decode once, then open the selected workspace.
   await LoadSource(downloaded,false);
   if(ad==null||source!=downloaded){downloadState.Text="İndirildi · ses açılamadı";return;}
   latestDownloadTrack=currentBase;UpdateDownloadActions();downloadState.Text="İndirildi ve oturuma eklendi";
   if(next==0)await OpenKoma(true);else if(next==1)ViewPage(2);else ViewPage(0);
  }
 }
}