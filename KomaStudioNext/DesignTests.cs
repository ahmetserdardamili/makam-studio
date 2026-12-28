using System;
using System.IO;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
namespace SesStudio {
 public partial class Studio {
  static void Screenshot(Studio f,string file,bool includeWeb=false){
   Application.DoEvents();using(var b=new Bitmap(f.Width,f.Height)){
    f.DrawToBitmap(b,new Rectangle(Point.Empty,f.Size));
    if(includeWeb&&f.web!=null&&f.webReady){using(var ms=new MemoryStream()){WaitTask(f.web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,ms),15000,"capture web");ms.Position=0;using(var im=Image.FromStream(ms))using(var g=Graphics.FromImage(b)){Point p=f.web.PointToScreen(Point.Empty);p.Offset(-f.Left,-f.Top);g.DrawImage(im,new Rectangle(p,f.web.Size));}}}
    b.Save(file,System.Drawing.Imaging.ImageFormat.Png);
   }
  }
  public static int DesignTest(string dir){
   dir=Path.GetFullPath(dir);Directory.CreateDirectory(dir);TestArchive=Path.Combine(dir,"arsiv");string report=Path.Combine(dir,"design-test.txt"),input=Path.Combine(dir,"isolated-tone.wav");
   try{
    WriteTestSignal(input);using(var f=new Studio()){
     f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-2800,-2800);f.ClientSize=new Size(1360,800);f.Show();Application.DoEvents();f.EnsureStudioContext();
     if(f.activePage!=0||!f.homePage.Visible)throw new IOException("Home page missing");
     Screenshot(f,Path.Combine(dir,"01_kayitlar_bos.png"));
     f.ViewPage(1);if(!String.Equals(f.folder.Text,DefaultAudioFolder(),StringComparison.OrdinalIgnoreCase)||!Directory.Exists(f.folder.Text))throw new IOException("Default audio folder does not exist or is not selected");if(f.format.SelectedIndex!=0||f.afterDownload.SelectedIndex!=0||f.quality.Enabled)throw new IOException("MP3 / direct analysis default incorrect");
     Screenshot(f,Path.Combine(dir,"02_indirme.png"));
     WaitTask(f.LoadSource(input,false),30000,"load test source");f.ViewPage(0);
     if(f.currentBase==null||f.currentBase.File!=f.orig||f.sessionTracks.Count!=1)throw new IOException("Shared single PCM source missing");
     Screenshot(f,Path.Combine(dir,"03_kayitlar_dolu.png"));
     f.ViewPage(2);f.methodList.SelectedIndex=0;if(f.Mode!=1||!f.GentleActive())throw new IOException("Gentle preset not selected");
     f.nr.Value=9;f.Labels();if(f.GentleActive()||f.methodList.SelectedIndex!=Methods.Length-1)throw new IOException("Gentle preset must end when a slider changes");f.methodList.SelectedIndex=1;if(f.Mode!=0||f.GentleActive())throw new IOException("Preset switch failed");f.methodList.SelectedIndex=4;if(f.Mode!=2)throw new IOException("AI method not selected");f.ShowFine(true);Screenshot(f,Path.Combine(dir,"13_ince_ayar_ai.png"));f.methodList.SelectedIndex=0;if(!f.GentleActive())throw new IOException("Return to gentle failed");Screenshot(f,Path.Combine(dir,"14_ince_ayar.png"));f.ShowFine(false);Screenshot(f,Path.Combine(dir,"15_yontem.png"));
     f.engineChoice.SelectedIndex=1;f.click.Value=0;f.nr.Value=5;f.cut.SelectedIndex=0;f.hum.Checked=false;
     WaitTask(f.Restore(),40000,"light restoration");if(f.bd==null||f.sessionTracks.Count!=2||f.ChosenTrack.File!=f.clean)throw new IOException("Restoration session missing");
     var keptTrack=f.ChosenTrack;if(keptTrack.SavedPath==null||!File.Exists(keptTrack.SavedPath)||f.UnsavedResults().Count!=0)throw new IOException("Result was not kept automatically");
     string check=Path.Combine(dir,"arsiv-kontrol.wav");if(Engine.Run(Engine.Tool("ffmpeg.exe"),Engine.Decode(keptTrack.SavedPath,check))!=0||QualityStats.Compare(f.clean,check,Path.Combine(dir,"arsiv-fark.wav"),0).DeltaRms>-120)throw new IOException("Kept file differs from result");
     // An unwritable archive must be reported as unsaved, not lost silently.
     string good=TestArchive,saved=keptTrack.SavedPath;TestArchive=input;keptTrack.SavedPath=null;var fail=f.KeepResult(keptTrack,"x","y");WaitTask(fail,10000,"archive failure");if(fail.Result||f.UnsavedResults().Count!=1)throw new IOException("Archive failure not detected");TestArchive=good;keptTrack.SavedPath=saved;
     Screenshot(f,Path.Combine(dir,"04_restorasyon.png"));
     using(var dialog=new PreviewSelectionDialog(f.ad,0,new[]{"Music DSP","FFmpeg","Aalto","Sony","Hi-Fi","BABE-2"},new[]{true,true,true,true,true,true},1)){ dialog.ShowInTaskbar=false;dialog.StartPosition=FormStartPosition.Manual;dialog.Location=new Point(-2800,-2800);dialog.Show();Application.DoEvents();if(dialog.Modes.Length!=1||dialog.Modes[0]!=1)throw new IOException("Preview selection failed");using(var bitmap=new Bitmap(dialog.Width,dialog.Height)){dialog.DrawToBitmap(bitmap,new Rectangle(Point.Empty,dialog.Size));bitmap.Save(Path.Combine(dir,"11_preview_selection.png"));}dialog.Close();}
     using(var dialog=new MultiPreviewWindow(new[]{new PreviewTrack("Orijinal",f.orig),new PreviewTrack("FFmpeg",f.clean)},0)){dialog.ShowInTaskbar=false;dialog.StartPosition=FormStartPosition.Manual;dialog.Location=new Point(-2800,-2800);dialog.Show();Application.DoEvents();using(var bitmap=new Bitmap(dialog.Width,dialog.Height)){dialog.DrawToBitmap(bitmap,new Rectangle(Point.Empty,dialog.Size));bitmap.Save(Path.Combine(dir,"12_preview_player.png"));}dialog.Close();}

     f.volume.Value=0;WaitTask(f.OpenKoma(true),30000,"analysis initialization");WaitFor(()=>f.currentAnalysis!=null&&!f.analysisLoading,60000,"analysis ready");
     if(f.currentAnalysis.Kind!="Temizlenmiş"||f.activePage!=3)throw new IOException("Wrong analysis session");
     f.Transport("volume",0);f.Transport("seek",0.6);f.speedChoice.SelectedIndex=1;
     WaitFor(()=>Math.Abs(f.webTime-.6)<.2,9000,"shared progress slider");
     Screenshot(f,Path.Combine(dir,"05_perde.png"),true);
     f.play.PerformClick();WaitFor(()=>f.webPlaying,8000,"shared player play");
     f.stop.PerformClick();WaitFor(()=>!f.webPlaying&&f.webTime<.1,8000,"shared stop");
     var js=f.web.CoreWebView2.ExecuteScriptAsync("document.querySelector('#studioViews button[data-v=nota]').click();");WaitTask(js,5000,"notes view");Screenshot(f,Path.Combine(dir,"06_nota.png"),true);
     js=f.web.CoreWebView2.ExecuteScriptAsync("document.querySelector('#studioViews button[data-v=transpoze]').click();document.getElementById('studioShiftMode').value='koma';document.getElementById('studioShiftMode').dispatchEvent(new Event('change'));document.getElementById('studioShift').value=2;document.getElementById('studioShift').dispatchEvent(new Event('change'));");WaitTask(js,5000,"transpose page");Screenshot(f,Path.Combine(dir,"07_transpoze.png"),true);
     js=f.web.CoreWebView2.ExecuteScriptAsync("document.querySelector('#studioViews button[data-v=ayarlar]').click();");WaitTask(js,5000,"settings page");Screenshot(f,Path.Combine(dir,"08_ayarlar.png"),true);
     // Live page: a synthetic 440 Hz microphone must show the perde in capitals; leaving the page must release it.
     WaitTask(f.OpenLive(),30000,"live page");if(f.activePage!=4||!f.komaPage.Visible||f.analyzeBtn.Visible)throw new IOException("Live page missing");
     js=f.web.CoreWebView2.ExecuteScriptAsync("navigator.mediaDevices.getUserMedia=async()=>{const c=new AudioContext(),o=c.createOscillator(),d=c.createMediaStreamDestination();o.type='triangle';o.frequency.value=440;o.connect(d);o.start();window.testStream=d.stream;return d.stream;};document.getElementById('canli').click();");WaitTask(js,5000,"live start");
     string live="";WaitFor(()=>{var q=f.web.CoreWebView2.ExecuteScriptAsync("document.getElementById('buyuk').className+'|'+document.getElementById('bAd').textContent+'|'+document.getElementById('bHz').textContent");WaitTask(q,5000,"live text");live=q.Result;return live.StartsWith("\"buyuk|")&&live.Contains("440,0 Hz");},15000,"live note");
     Screenshot(f,Path.Combine(dir,"14_canli.png"),true);
     f.ViewPage(2);js=f.web.CoreWebView2.ExecuteScriptAsync("testStream.getTracks()[0].readyState+'|'+document.body.dataset.studioView");WaitTask(js,5000,"live stop");if(!js.Result.Contains("ended")||js.Result.Contains("canli"))throw new IOException("Microphone left open: "+js.Result);
     // Metronome: all drums must sound, and leaving the page must stop it.
     WaitTask(f.OpenMetronome(),30000,"metronome page");string M="document.getElementById('studioMetro').contentWindow";
     WaitFor(()=>{var q=f.web.CoreWebView2.ExecuteScriptAsync("!!("+M+".metroDegistir)");WaitTask(q,5000,"metronome ready");return q.Result=="true";},15000,"metronome ready");
     js=f.web.CoreWebView2.ExecuteScriptAsync("window.testHits=0;(()=>{const p="+M+".AudioBufferSourceNode.prototype,s=p.start;p.start=function(...a){testHits++;return s.apply(this,a)};})();"+M+".document.getElementById('on').click();"+M+".metroDegistir();");WaitTask(js,5000,"metronome start");
     WaitFor(()=>{var q=f.web.CoreWebView2.ExecuteScriptAsync("testHits");WaitTask(q,5000,"metronome hits");int n;return int.TryParse(q.Result,out n)&&n>=3;},15000,"metronome sound");
     if(f.activePage!=5||f.analyzeBtn.Visible)throw new IOException("Metronome page missing");Screenshot(f,Path.Combine(dir,"15_metronom.png"),true);
     f.ViewPage(2);js=f.web.CoreWebView2.ExecuteScriptAsync(M+".document.getElementById('cal').textContent+getComputedStyle(document.getElementById('studioMetro')).display");WaitTask(js,5000,"metronome stop");if(!js.Result.Contains("Başlat")||!js.Result.Contains("none"))throw new IOException("Metronome left running: "+js.Result);
     f.ClientSize=new Size(1100,700);Application.DoEvents();f.ViewPage(2);Screenshot(f,Path.Combine(dir,"09_restorasyon_dar.png"));
     f.ViewPage(1);Screenshot(f,Path.Combine(dir,"10_indirme_dar.png"));
     File.WriteAllText(report,"PASS: empty/full library, default MP3/direct analysis, shared PCM assets, FFmpeg restore=>analysis, automatic FLAC archive and failure detection, seek/speed/play/stop bridge, note/transpose/settings views, two viewport sizes, preview selection/player windows.");
     f.Close();}return 0;
   }catch(Exception ex){File.WriteAllText(report,ex.ToString());return 9;}
  }
 }
}