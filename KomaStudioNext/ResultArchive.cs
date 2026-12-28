using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace SesStudio {
 // Every finished result is kept as FLAC outside the temporary session folder.
 public partial class Studio {
  const string ArchiveFolderName="Makam Studio Sonuçları";
  // Set for command line tests: results go here and no close prompt is shown.
  internal static string TestArchive;
  static string ArchiveFolder(){return TestArchive??Path.Combine(DefaultAudioFolder(),ArchiveFolderName);}
  static string Shorten(string s,int max){s=SafeStem(s);return s.Length<=max?s:s.Substring(0,max).Trim(' ','.');}

  // Call while Busy. Never throws: a failure only leaves the track marked as unsaved.
  async Task<bool> KeepResult(SessionTrack t,string source,string label){
   if(t==null)return false;string tmp=null;
   try{
    info.Text="Sonuç saklanıyor…";
    string dir=ArchiveFolder();Directory.CreateDirectory(dir);
    string stem=Shorten(source,70)+" - "+Shorten(label,50)+" - "+DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss");
    tmp=Path.Combine(dir,".makam_"+Guid.NewGuid().ToString("N")+".flac");
    int exit=await Run(Engine.Tool("ffmpeg.exe"),Engine.Join("-hide_banner","-loglevel","error","-nostdin","-y","-i",t.File,"-c:a","flac",tmp));
    if(exit!=0)throw new IOException("FLAC yazılamadı.");
    string target=Path.Combine(dir,stem+".flac");for(int i=2;File.Exists(target);i++)target=Path.Combine(dir,stem+" ("+i+").flac");
    File.Move(tmp,target);t.SavedPath=target;Log("Saklandı: "+target);return true;
   }catch(Exception ex){Log("Otomatik saklama: "+ex.Message);return false;}
   finally{Delete(tmp);}
  }
  List<SessionTrack> UnsavedResults(){return sessionTracks.Where(t=>t.Kind!="Orijinal"&&t.SavedPath==null).ToList();}
  bool ConfirmClose(){
   var lost=UnsavedResults();if(lost.Count==0||TestArchive!=null)return true;
   string names=String.Join("\n",lost.Take(5).Select(t=>"•  "+t.Name))+(lost.Count>5?"\n•  …":"");
   return MessageBox.Show(this,lost.Count+" sonuç saklanamadı ve kapatınca silinecek:\n\n"+names+"\n\nSaklamak için Hayır'ı seçip kaydı dışa aktar. Yine de kapatılsın mı?","Makam Studio | Saklanmamış sonuç",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
  }
 }
}
