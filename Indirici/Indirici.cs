using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Drawing;
using System.Threading;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Web.Script.Serialization;
[assembly:System.Reflection.AssemblyTitle("Makam Studio İndirici")]
[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]
namespace SesStudio {
 // Makam Studio Web'in indirme yardımcısı. Yalnızca bu bilgisayardan (127.0.0.1) ve izinli siteden gelen isteği kabul eder.
 // Kayıt klasörünü site belirleyemez; klasör yalnızca bu programın penceresinden ya da açtığı Windows penceresinden seçilir.
 static class Indirici {
  public const int Port=47821;
  static readonly HashSet<string> Origins=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"https://ahmetserdardamili.github.io"};
  [STAThread] static int Main(string[] args){
   // Yalnızca geliştirme denemeleri için: --izin http://127.0.0.1:8790 ve --klasor <yol>
   string folder=null;
   for(int i=0;i+1<args.Length;i+=2){if(args[i]=="--izin")Origins.Add(args[i+1]);if(args[i]=="--klasor")folder=args[i+1];}
   bool first;using(var one=new Mutex(true,"MakamStudioIndirici",out first)){
    if(!first){MessageBox.Show("Makam Studio İndirici zaten açık.","Makam Studio İndirici",MessageBoxButtons.OK,MessageBoxIcon.Information);return 1;}
    Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
    TcpListener server;try{server=new TcpListener(IPAddress.Loopback,Port);server.ExclusiveAddressUse=true;server.Start();}
    catch(Exception ex){MessageBox.Show("İndirici başlatılamadı: "+ex.Message,"Makam Studio İndirici",MessageBoxButtons.OK,MessageBoxIcon.Error);return 2;}
    using(var window=new IndiriciWindow(folder)){
     var t=new Thread(()=>{while(true){TcpClient c;try{c=server.AcceptTcpClient();}catch{return;}ThreadPool.QueueUserWorkItem(x=>{using(c)try{new Request(c,window).Handle(Origins);}catch{}});}}){IsBackground=true};t.Start();
     Application.Run(window);server.Stop();
    }
   }
   return 0;
  }
 }
 sealed class Job {
  public string Id=Guid.NewGuid().ToString("N"),State="hazirlaniyor",Speed="",Left="",File,Message="";public double Percent;public Process Process;public bool Cancelled;public readonly List<string> Log=new List<string>();
  public object View(){string f=File;bool done=State=="bitti";return new{id=Id,durum=State,yuzde=Percent,hiz=Speed,kalan=Left,dosya=done?Path.GetFileName(f):"",yol=done?f:"",mb=done&&System.IO.File.Exists(f)?Math.Round(new FileInfo(f).Length/1048576.0,1):0,mesaj=Message};}
 }
 sealed class IndiriciWindow:StudioForm {
  readonly Label path=new Label(),state=new Label();readonly StudioButton change=new StudioButton(),open=new StudioButton();
  readonly object gate=new object();readonly bool temporary;string folder;Job job;
  static string SettingsFile{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"MakamStudioIndirici","klasor.txt");}}
  public string Folder{get{lock(gate)return folder;}}
  public Job Current{get{lock(gate)return job;}}
  static string DefaultFolder(){
   try{string s=File.ReadAllText(SettingsFile,Encoding.UTF8).Trim();if(Directory.Exists(s))return s;}catch{}
   string own=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Ahmet","ses dosyaları");if(Directory.Exists(own))return own;
   string music=Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);return Directory.Exists(music)?music:Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
  }
  public IndiriciWindow(string forced){
   temporary=forced!=null;folder=forced??DefaultFolder();
   Text="Makam Studio İndirici";try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}
   ClientSize=new Size(520,226);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;BackColor=UiInk.Base;ForeColor=UiInk.Text;Font=new Font("Segoe UI",10);
   Controls.Add(Text2("İndirilenlerin klasörü",20,16,480,22,UiInk.Sub,9.5f));
   path.SetBounds(20,40,480,44);path.Font=new Font("Segoe UI Semibold",10.5f);path.AutoEllipsis=true;Controls.Add(path);
   Button(change,"Klasörü değiştir",20,92,170);Button(open,"Klasörü aç",200,92,130);
   state.SetBounds(20,144,480,24);state.AutoEllipsis=true;Controls.Add(state);
   Controls.Add(Text2("Bu pencere açık kaldıkça Makam Studio Web buraya indirebilir. Bitince kapatabilirsin.",20,172,480,40,UiInk.Sub,9));
   change.Click+=(s,e)=>Pick();open.Click+=(s,e)=>OpenFolder();RefreshView();
  }
  static Label Text2(string t,int x,int y,int w,int h,Color c,float size){var l=new Label{Text=t,ForeColor=c,Font=new Font("Segoe UI",size)};l.SetBounds(x,y,w,h);return l;}
  void Button(StudioButton b,string t,int x,int y,int w){b.Text=t;b.FlatStyle=FlatStyle.Flat;b.BackColor=UiInk.Raised;b.ForeColor=UiInk.Text;b.SetBounds(x,y,w,38);Controls.Add(b);}
  void RefreshView(){
   if(InvokeRequired){try{BeginInvoke(new Action(RefreshView));}catch{}return;}
   path.Text=Folder;var j=Current;bool busy=j!=null&&(j.State=="hazirlaniyor"||j.State=="indiriliyor");change.Enabled=!busy;
   state.Text=j==null?"Hazır":j.State=="hazirlaniyor"?"Bağlantı hazırlanıyor…":j.State=="indiriliyor"?"İndiriliyor · %"+j.Percent.ToString("0"):j.State=="bitti"?"İndirildi: "+Path.GetFileName(j.File):j.State=="iptal"?"İptal edildi":j.Message;
   state.ForeColor=j!=null&&j.State=="hata"?UiInk.Amber:UiInk.Accent;
  }
  public void Pick(){
   if(InvokeRequired){Invoke(new Action(Pick));return;}
   if(!change.Enabled)return;change.Enabled=false;
   try{using(var d=new FolderBrowserDialog{Description="Makam Studio indirmeleri bu klasöre kaydedilecek.",SelectedPath=Folder}){
    if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;TopMost=true;Activate();TopMost=false;
    if(d.ShowDialog(this)==DialogResult.OK){lock(gate)folder=d.SelectedPath;if(!temporary)try{Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile));File.WriteAllText(SettingsFile,d.SelectedPath,Encoding.UTF8);}catch{}}
   }}finally{RefreshView();}
  }
  public void OpenFolder(){try{var j=Current;if(j!=null&&j.State=="bitti"&&File.Exists(j.File))Process.Start("explorer.exe","/select,\""+j.File+"\"");else if(Directory.Exists(Folder))Process.Start("explorer.exe","\""+Folder+"\"");}catch{}}

  public static string Tool(string name){
   string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
   var dirs=new[]{Path.Combine(local,"VideoIndirici","tools"),AppDomain.CurrentDomain.BaseDirectory,Path.Combine(local,"Microsoft","WinGet","Links")}.Concat((Environment.GetEnvironmentVariable("PATH")??"").Split(';'));
   foreach(string d in dirs)try{string p=Path.Combine(d.Trim('"'),name);if(File.Exists(p))return p;}catch{}return null;
  }
  static string Q(string a){return "\""+System.Text.RegularExpressions.Regex.Replace(a,@"(\\*)(""|$)",m=>m.Groups[1].Value+m.Groups[1].Value+(m.Groups[2].Value=="\""?"\\\"":""))+"\"";}
  // Hata varsa açıklamayı döndürür, başladıysa null.
  public string Start(string link,int format,int quality,out Job started){
   started=null;Uri u;if(!Uri.TryCreate((link??"").Trim(),UriKind.Absolute,out u)||(u.Scheme!="http"&&u.Scheme!="https"))return "Geçerli bir bağlantı gir.";
   if(format<0||format>3||quality<0||quality>3)return "Geçersiz biçim.";
   string engine=Tool("yt-dlp.exe"),ff=Tool("ffmpeg.exe"),den=Tool("deno.exe");
   if(engine==null)return "yt-dlp kurulu değil. PowerShell'de şunu çalıştır: winget install --id yt-dlp.yt-dlp -e";
   if(ff==null)return "FFmpeg kurulu değil. PowerShell'de şunu çalıştır: winget install --id Gyan.FFmpeg -e";
   Job j;string target;lock(gate){
    if(job!=null&&(job.State=="hazirlaniyor"||job.State=="indiriliyor"))return "Bir indirme zaten sürüyor.";
    if(!Directory.Exists(folder))return "Kayıt klasörü bulunamadı. Başka bir klasör seç.";
    job=j=new Job();target=folder;
   }
   var a=new List<string>{"--ignore-config","--no-playlist","--no-overwrites","--windows-filenames","--newline","--no-simulate","--print","after_move:VI_FILE|%(filepath)s","--progress","--progress-template","download:VI_PROGRESS|%(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s","--encoding","utf-8","-P",target,"-o","%(title).150B [%(id)s].%(ext)s","--ffmpeg-location",Path.GetDirectoryName(ff)};
   if(den!=null)a.AddRange(new[]{"--js-runtimes","deno:"+den});
   if(format<2)a.AddRange(new[]{"-f","bestaudio/best","-x","--audio-format",format==0?"mp3":"flac","--audio-quality","0"});
   else{string h=quality==0?"":"[height<=?"+new[]{"","1080","720","480"}[quality]+"]";a.AddRange(new[]{"-f","bv*"+h+"+ba/b"+h});if(format==2)a.AddRange(new[]{"--merge-output-format","mp4","--remux-video","mp4"});}
   a.Add("--");a.Add(u.AbsoluteUri);
   var info=new ProcessStartInfo{FileName=engine,Arguments=String.Join(" ",a.Select(Q)),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=target};
   started=j;new Thread(()=>Work(j,info)){IsBackground=true}.Start();RefreshView();return null;
  }
  void Work(Job j,ProcessStartInfo info){
   try{
    using(var p=new Process{StartInfo=info}){
     DataReceivedEventHandler line=(s,e)=>{if(e.Data!=null)Line(j,e.Data);};p.OutputDataReceived+=line;p.ErrorDataReceived+=line;
     p.Start();lock(gate)j.Process=p;if(j.Cancelled)Kill(p);p.BeginOutputReadLine();p.BeginErrorReadLine();p.WaitForExit();int code=p.ExitCode;lock(gate)j.Process=null;
     if(j.Cancelled)j.State="iptal";else if(code!=0||!File.Exists(j.File)){j.Message=Explain(j);j.State="hata";}else{j.Percent=100;j.State="bitti";}
    }
   }catch(Exception ex){j.Message=ex.Message;j.State="hata";}
   RefreshView();
  }
  static string Explain(Job j){string e;lock(j.Log)e=j.Log.LastOrDefault(x=>x.StartsWith("ERROR"));return "İndirme tamamlanamadı."+(e==null?"":" "+(e.Length>300?e.Substring(0,300)+"…":e));}
  static bool Empty(string s){s=s.Trim();return s==""||s=="NA"||s.Contains("N/A")||s.Contains("Unknown");}
  void Line(Job j,string s){
   if(s.StartsWith("VI_FILE|")){j.File=s.Substring(8).Trim();return;}
   if(!s.StartsWith("VI_PROGRESS|")){lock(j.Log){j.Log.Add(s);if(j.Log.Count>200)j.Log.RemoveAt(0);}return;}
   var a=s.Split('|');double v;if(a.Length<4)return;if(Double.TryParse(a[1].Trim().TrimEnd('%'),NumberStyles.Float,CultureInfo.InvariantCulture,out v))j.Percent=Math.Min(99,v);
   j.Speed=Empty(a[2])?"":a[2].Trim();j.Left=Empty(a[3])?"":a[3].Trim();if(!j.Cancelled)j.State="indiriliyor";RefreshView();
  }
  // yt-dlp kendi alt işlemini açar; ikisi birlikte durdurulur.
  static void Kill(Process p){try{using(var k=Process.Start(new ProcessStartInfo{FileName="taskkill.exe",Arguments="/T /F /PID "+p.Id,UseShellExecute=false,CreateNoWindow=true}))k.WaitForExit(5000);}catch{}}
  public void Cancel(){Job j=Current;if(j==null)return;Process p;lock(gate){j.Cancelled=true;p=j.Process;}if(p!=null)Kill(p);}
  protected override void OnFormClosing(FormClosingEventArgs e){
   var j=Current;if(j!=null&&(j.State=="hazirlaniyor"||j.State=="indiriliyor")){if(e.CloseReason==CloseReason.UserClosing&&MessageBox.Show(this,"İndirme sürüyor. Durdurulup kapatılsın mı?",Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes){e.Cancel=true;return;}Cancel();}
   base.OnFormClosing(e);
  }
 }
 sealed class Request {
  readonly TcpClient client;readonly NetworkStream stream;readonly IndiriciWindow app;string origin;
  static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
  public Request(TcpClient c,IndiriciWindow w){client=c;app=w;c.ReceiveTimeout=10000;c.SendTimeout=60000;stream=c.GetStream();}
  string ReadHead(){var b=new List<byte>();while(b.Count<16384){int x=stream.ReadByte();if(x<0)return null;b.Add((byte)x);int n=b.Count;if(n>=4&&b[n-1]==10&&b[n-2]==13&&b[n-3]==10&&b[n-4]==13)return Encoding.ASCII.GetString(b.ToArray());}return null;}
  void Head(int code,string type,long length){
   var h=new StringBuilder("HTTP/1.1 "+code+" "+(code<300?"OK":"Error")+"\r\nConnection: close\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nVary: Origin\r\nContent-Length: "+length+"\r\n");
   if(type!=null)h.Append("Content-Type: "+type+"\r\n");
   if(origin!=null)h.Append("Access-Control-Allow-Origin: "+origin+"\r\nAccess-Control-Allow-Methods: GET, POST\r\nAccess-Control-Allow-Headers: Content-Type\r\nAccess-Control-Allow-Private-Network: true\r\nAccess-Control-Max-Age: 600\r\n");
   var b=Encoding.ASCII.GetBytes(h+"\r\n");stream.Write(b,0,b.Length);
  }
  void Send(int code,object o){var b=Encoding.UTF8.GetBytes(Json.Serialize(o));Head(code,"application/json; charset=utf-8",b.Length);stream.Write(b,0,b.Length);}
  object Status(){return new{surum=1,klasor=app.Folder,hazir=IndiriciWindow.Tool("yt-dlp.exe")!=null&&IndiriciWindow.Tool("ffmpeg.exe")!=null};}
  public void Handle(HashSet<string> origins){
   string head=ReadHead();if(head==null)return;var lines=head.Split(new[]{"\r\n"},StringSplitOptions.None);var first=lines[0].Split(' ');if(first.Length<3)return;
   var h=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(string l in lines.Skip(1)){int i=l.IndexOf(':');if(i>0)h[l.Substring(0,i).Trim()]=l.Substring(i+1).Trim();}
   string host,from;h.TryGetValue("Host",out host);h.TryGetValue("Origin",out from);
   // Başka siteler ve adres yönlendirme (DNS rebinding) denemeleri burada geri çevrilir.
   if(host!="127.0.0.1:"+Indirici.Port||from==null||!origins.Contains(from)){Send(403,new{hata="İzin yok."});return;}
   origin=from;string method=first[0],path=first[1];
   if(method=="OPTIONS"){Head(204,null,0);return;}
   if(method=="GET"){
    if(path=="/durum"){Send(200,Status());return;}
    var j=app.Current;
    if(j!=null&&path=="/is/"+j.Id){Send(200,j.View());return;}
    if(j!=null&&path=="/dosya/"+j.Id&&j.State=="bitti"&&File.Exists(j.File)){using(var f=File.OpenRead(j.File)){Head(200,"application/octet-stream",f.Length);f.CopyTo(stream,1<<17);}return;}
    Send(404,new{hata="Bulunamadı."});return;
   }
   string type;if(method!="POST"||!h.TryGetValue("Content-Type",out type)||!type.StartsWith("application/json",StringComparison.OrdinalIgnoreCase)){Send(405,new{hata="Geçersiz istek."});return;}
   string size;int n;if(!h.TryGetValue("Content-Length",out size)||!Int32.TryParse(size,out n)||n<0||n>65536){Send(400,new{hata="Geçersiz istek."});return;}
   var body=new byte[n];int got=0;while(got<n){int r=stream.Read(body,got,n-got);if(r<=0)return;got+=r;}
   if(path=="/klasor"){app.Pick();Send(200,Status());return;}
   if(path=="/klasor-ac"){app.OpenFolder();Send(200,Status());return;}
   if(path=="/iptal"){app.Cancel();Send(200,Status());return;}
   if(path=="/indir"){
    string link="";int format=0,quality=0;try{var o=Json.Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(body));link=Convert.ToString(o["url"]);format=Convert.ToInt32(o["bicim"]);quality=Convert.ToInt32(o["cozunurluk"]);}catch{Send(400,new{hata="Geçersiz istek."});return;}
    Job j;string error=app.Start(link,format,quality,out j);if(error!=null)Send(409,new{hata=error});else Send(200,j.View());return;
   }
   Send(404,new{hata="Bulunamadı."});
  }
 }
}
