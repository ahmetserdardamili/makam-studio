using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace SesStudio {
 // Shared look: warm greys, one accent, filled rounded shapes instead of outlines.
 static class UiTheme {
  [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int attribute,ref int value,int size);
  [DllImport("uxtheme.dll",CharSet=CharSet.Unicode)]static extern int SetWindowTheme(IntPtr h,string app,string ids);
  static int Rgb(Color c){return c.R|c.G<<8|c.B<<16;}
  // Unsupported attributes only return an error code on older Windows versions.
  public static void TitleBar(Form f){
   try{
    int on=1,caption=Rgb(UiInk.Side),text=Rgb(UiInk.Text);
    DwmSetWindowAttribute(f.Handle,20,ref on,4);DwmSetWindowAttribute(f.Handle,35,ref caption,4);DwmSetWindowAttribute(f.Handle,36,ref text,4);
   }catch(Exception){}
  }
  public static void ScrollBars(Control root){
   foreach(Control c in root.Controls){
    var box=c as TextBox;var area=c as ScrollableControl;
    if(c is ListBox||box!=null&&box.Multiline||area!=null&&area.AutoScroll){
     Control target=c;EventHandler apply=(s,e)=>{try{SetWindowTheme(target.Handle,"DarkMode_Explorer",null);}catch(Exception){}};
     if(c.IsHandleCreated)apply(c,EventArgs.Empty);c.HandleCreated+=apply;
    }
    ScrollBars(c);
   }
  }
  public static void Fill(Graphics g,RectangleF r,float radius,Color c){
   g.SmoothingMode=SmoothingMode.AntiAlias;using(var p=UiInk.Rounded(r,radius))using(var b=new SolidBrush(c))g.FillPath(b,p);
  }
  public static Color Behind(Control c){return c.Parent==null?UiInk.Base:c.Parent.BackColor;}
 }
 public class StudioForm:Form {
  protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);UiTheme.TitleBar(this);}
  protected override void OnLoad(EventArgs e){base.OnLoad(e);UiTheme.ScrollBars(this);}
 }
 sealed class CardPanel:TableLayoutPanel {
  public CardPanel(){SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);BackColor=UiInk.Surface;Dock=DockStyle.Fill;Margin=new Padding(0);}
  protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(UiTheme.Behind(this));UiTheme.Fill(e.Graphics,new RectangleF(0,0,Width-1,Height-1),12,BackColor);}
 }
 // Rounded background for a borderless text box.
 sealed class FieldPanel:Panel {
  public FieldPanel(TextBox box){
   SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);
   BackColor=UiInk.Raised;Dock=DockStyle.Fill;Padding=new Padding(11,8,11,0);Margin=new Padding(3);Cursor=Cursors.IBeam;
   box.BorderStyle=BorderStyle.None;box.BackColor=UiInk.Raised;box.ForeColor=UiInk.Text;box.Font=new Font("Segoe UI",10);box.Dock=DockStyle.Top;box.Margin=new Padding(0);Controls.Add(box);
   Click+=(s,e)=>box.Focus();
  }
  protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(UiTheme.Behind(this));UiTheme.Fill(e.Graphics,new RectangleF(0,0,Width-1,Height-1),8,BackColor);}
 }
 sealed class StudioCombo:ComboBox {
  bool hover;
  public StudioCombo(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);DropDownStyle=ComboBoxStyle.DropDownList;DrawMode=DrawMode.OwnerDrawFixed;FlatStyle=FlatStyle.Flat;ItemHeight=24;BackColor=UiInk.Raised;ForeColor=UiInk.Text;Cursor=Cursors.Hand;}
  protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnSelectedIndexChanged(EventArgs e){Invalidate();base.OnSelectedIndexChanged(e);}
  protected override void OnEnabledChanged(EventArgs e){Invalidate();base.OnEnabledChanged(e);}
  protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
  protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
  // The wheel should scroll the page, not silently change a setting.
  protected override void OnMouseWheel(MouseEventArgs e){var h=e as HandledMouseEventArgs;if(h!=null&&!DroppedDown)h.Handled=true;base.OnMouseWheel(e);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;Color behind=UiTheme.Behind(this);g.Clear(behind);
   Color fill=!Enabled?UiInk.Mix(behind,UiInk.Raised,.45f):hover||Focused?UiInk.Mix(UiInk.Raised,UiInk.Text,.07f):UiInk.Raised,ink=Enabled?UiInk.Text:UiInk.Disabled;
   UiTheme.Fill(g,new RectangleF(0,0,Width-1,Height-1),8,fill);
   TextRenderer.DrawText(g,SelectedIndex<0?"":Items[SelectedIndex].ToString(),Font,new Rectangle(9,0,Math.Max(1,Width-34),Height),ink,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
   float x=Width-19,y=Height/2f-2;using(var p=new Pen(Enabled?UiInk.Sub:UiInk.Disabled,1.6f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})g.DrawLines(p,new[]{new PointF(x,y),new PointF(x+4,y+4),new PointF(x+8,y)});
  }
  protected override void OnDrawItem(DrawItemEventArgs e){
   if(e.Index<0)return;bool on=(e.State&DrawItemState.Selected)!=0;
   using(var b=new SolidBrush(on?UiInk.Select:UiInk.Raised))e.Graphics.FillRectangle(b,e.Bounds);
   var r=e.Bounds;r.X+=8;r.Width-=10;TextRenderer.DrawText(e.Graphics,Items[e.Index].ToString(),Font,r,UiInk.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
  }
 }
 // Check box drawn as a small switch.
 sealed class StudioCheck:CheckBox {
  public StudioCheck(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);Cursor=Cursors.Hand;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(UiTheme.Behind(this));float y=Height/2f-8;
   Color track=!Enabled?UiInk.Mix(UiTheme.Behind(this),UiInk.Line,.6f):Checked?UiInk.Accent:UiInk.Line;UiTheme.Fill(g,new RectangleF(3,y,28,16),8,track);
   using(var b=new SolidBrush(Enabled?UiInk.Text:UiInk.Disabled))g.FillEllipse(b,Checked?17:5,y+2,12,12);
   if(Focused&&ShowFocusCues)using(var p=UiInk.Rounded(new RectangleF(1,y-2,32,20),10))using(var pen=new Pen(UiInk.Sub))g.DrawPath(pen,p);
   TextRenderer.DrawText(g,Text,Font,new Rectangle(37,0,Math.Max(1,Width-38),Height),Enabled?ForeColor:UiInk.Disabled,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
  }
 }
 sealed class StudioProgress:Control {
  readonly Timer clock=new Timer{Interval=30};ProgressBarStyle style=ProgressBarStyle.Blocks;int val;float phase;
  public StudioProgress(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);clock.Tick+=(s,e)=>{phase=(phase+.02f)%1.3f;Invalidate();};}
  public ProgressBarStyle Style{get{return style;}set{style=value;UpdateClock();Invalidate();}}
  public int Value{get{return val;}set{val=Math.Max(0,Math.Min(100,value));Invalidate();}}
  void UpdateClock(){clock.Enabled=Visible&&style==ProgressBarStyle.Marquee;}
  protected override void OnVisibleChanged(EventArgs e){UpdateClock();base.OnVisibleChanged(e);}
  protected override void Dispose(bool d){if(d)clock.Dispose();base.Dispose(d);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(UiTheme.Behind(this));float y=Height/2f-3,w=Width-1;UiTheme.Fill(g,new RectangleF(0,y,w,6),3,UiInk.Line);
   float a=style==ProgressBarStyle.Marquee?Math.Max(0,(phase-.3f)*w):0,b=style==ProgressBarStyle.Marquee?Math.Min(w,phase*w):w*val/100f;
   if(b-a>=6)UiTheme.Fill(g,new RectangleF(a,y,b-a,6),3,UiInk.Accent);
  }
 }
}
