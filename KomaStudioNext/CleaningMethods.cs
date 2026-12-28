using System;
using System.Drawing;
using System.Windows.Forms;
namespace SesStudio {
 // One list for every way of cleaning a recording. The engine and preset boxes stay the source of truth.
 public partial class Studio {
  sealed class CleaningMethod {public string Name,Note;public int Engine,Preset;}
  static readonly CleaningMethod[] Methods={
   new CleaningMethod{Name="Hafif temizlik",Note="Sesin tonunu değiştirmez",Engine=1,Preset=4},
   new CleaningMethod{Name="Nazik müzik",Note="Müziği koruyarak azaltır",Engine=0,Preset=1},
   new CleaningMethod{Name="Dengeli cızırtı",Note="Belirgin cızırtı için",Engine=0,Preset=2},
   new CleaningMethod{Name="Klasik güçlü",Note="Çok gürültülü kayıtlar; tizleri keser",Engine=1,Preset=3},
   new CleaningMethod{Name="Aalto",Note="Yapay zekâ · eski kayıt hışırtısı",Engine=2},
   new CleaningMethod{Name="Hi-Fi",Note="Yapay zekâ · temizlik ve ayrıntı",Engine=4},
   new CleaningMethod{Name="Sony",Note="Yapay zekâ · deneysel",Engine=3},
   new CleaningMethod{Name="BABE-2",Note="Yapay zekâ · tiz üretir, çok yavaş",Engine=5},
   new CleaningMethod{Name="Özel",Note="İnce ayardaki değerler",Engine=-1}
  };
  readonly ListBox methodList=new ListBox();readonly StudioButton methodTab=new StudioButton(),fineTab=new StudioButton();readonly Panel methodHost=new Panel(),finePage=new Panel();
  bool methodSync,applyingPreset;string presetState;
  // Every value a preset controls; a preset is only shown as active while these are untouched.
  string PresetState(){return String.Join("|",new object[]{click.Value,nr.Value,floor.Value,cut.SelectedIndex,profile.SelectedIndex,hum.Checked,settings.Music,settings.Crackle,settings.BandStart,settings.Protect,settings.Rumble,settings.Wavelet,settings.Declip});}
  int ActiveMethod(){
   if(Mode>=2)return Array.FindIndex(Methods,m=>m.Engine==Mode);
   int i=presetChoice.SelectedIndex>0&&presetState==PresetState()?Array.FindIndex(Methods,m=>m.Preset==presetChoice.SelectedIndex):-1;
   return i>=0?i:Methods.Length-1;
  }
  void SyncMethod(){
   if(applyingPreset||methodList.Items.Count==0)return;int i=ActiveMethod();
   if(Mode<2&&Methods[i].Engine<0&&presetChoice.SelectedIndex>0){bool old=switchingMode;switchingMode=true;presetChoice.SelectedIndex=0;switchingMode=old;}
   if(methodList.SelectedIndex!=i){methodSync=true;methodList.SelectedIndex=i;methodSync=false;}
   methodList.Enabled=!busy;
  }
  void ChooseMethod(CleaningMethod m){
   if(m.Preset>0)ApplyPreset(m.Preset);
   else if(m.Engine>=2)engineChoice.SelectedIndex=m.Engine;
   else{if(Mode>=2)SelectDspMode();ShowFine(true);presetState=null;SyncMethod();}
  }
  void ShowFine(bool fine){
   finePage.Visible=fine;methodHost.Visible=!fine;
   foreach(var b in new[]{methodTab,fineTab}){bool on=(b==fineTab)==fine;b.BackColor=on?UiInk.Select:Card;b.ForeColor=on?Ink:Muted;b.Invalidate();}
  }
  void BuildMethodList(){
   methodList.Dock=DockStyle.Fill;methodList.BackColor=Card;methodList.ForeColor=Ink;methodList.BorderStyle=BorderStyle.None;methodList.IntegralHeight=false;methodList.DrawMode=DrawMode.OwnerDrawFixed;methodList.ItemHeight=45;methodList.Font=new Font("Segoe UI Semibold",10);methodList.DrawItem+=DrawMethod;
   methodList.Items.AddRange(Methods);methodHost.Dock=DockStyle.Fill;methodHost.Margin=new Padding(0);methodHost.Controls.Add(methodList);
   methodList.SelectedIndexChanged+=(s,e)=>{if(methodSync||methodList.SelectedIndex<0)return;ChooseMethod(Methods[methodList.SelectedIndex]);};
  }
  void DrawMethod(object s,DrawItemEventArgs e){
   if(e.Index<0||e.Index>=Methods.Length)return;var m=Methods[e.Index];bool on=(e.State&DrawItemState.Selected)!=0,ready=m.Engine<0||ModelReady(m.Engine);
   using(var b=new SolidBrush(Card))e.Graphics.FillRectangle(b,e.Bounds);
   if(on)UiTheme.Fill(e.Graphics,new RectangleF(e.Bounds.X+2,e.Bounds.Y+2,e.Bounds.Width-5,e.Bounds.Height-4),8,UiInk.Select);
   UiInk.Icon(e.Graphics,m.Engine<0?"sliders":m.Engine>=2?"spectrum":"wave",new RectangleF(e.Bounds.X+13,e.Bounds.Y+14,16,16),on?Green:Muted);
   var r=new Rectangle(e.Bounds.X+40,e.Bounds.Y+4,Math.Max(1,e.Bounds.Width-48),20);var flags=TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter;
   TextRenderer.DrawText(e.Graphics,m.Name,methodList.Font,r,ready?Ink:UiInk.Disabled,flags);
   using(var small=new Font("Segoe UI",8.5f))TextRenderer.DrawText(e.Graphics,ready?m.Note:"Kurulu değil",small,new Rectangle(r.X,e.Bounds.Y+23,r.Width,17),Muted,flags);
  }
 }
}
