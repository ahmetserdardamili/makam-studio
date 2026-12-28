using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
namespace SesStudio {
 static class UiInk {
  public static readonly Color Base=Color.FromArgb(33,37,41), Side=Color.FromArgb(26,29,33), Surface=Color.FromArgb(43,48,54), Raised=Color.FromArgb(56,62,70), Select=Color.FromArgb(67,75,85), Line=Color.FromArgb(74,83,93), Text=Color.FromArgb(226,230,234), Sub=Color.FromArgb(157,166,175), Accent=Color.FromArgb(134,179,217), Blue=Color.FromArgb(163,196,168), Amber=Color.FromArgb(214,186,120), Disabled=Color.FromArgb(104,113,123);
  public static GraphicsPath Rounded(RectangleF r,float radius){var p=new GraphicsPath();float d=Math.Min(radius*2,Math.Min(r.Width,r.Height));if(d<=0){p.AddRectangle(r);return p;}p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
  public static Color Mix(Color a,Color b,float f){return Color.FromArgb((int)(a.R+(b.R-a.R)*f),(int)(a.G+(b.G-a.G)*f),(int)(a.B+(b.B-a.B)*f));}
  public static void Icon(Graphics g,string name,RectangleF r,Color c){
   if(String.IsNullOrEmpty(name))return;var state=g.Save();g.TranslateTransform(r.X,r.Y);g.ScaleTransform(r.Width/24f,r.Height/24f);g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var pen=new Pen(c,1.7f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})using(var br=new SolidBrush(c)){
    Action<float,float,float,float> l=(x1,y1,x2,y2)=>g.DrawLine(pen,x1,y1,x2,y2);
    Action<PointF[]> path=pts=>g.DrawLines(pen,pts);Action<float,float,float,float> rect=(x,y,w,h)=>g.DrawRectangle(pen,x,y,w,h);
    switch(name){
     case "play":g.FillPolygon(br,new[]{new PointF(8,4),new PointF(20,12),new PointF(8,20)});break;
     case "pause":g.FillRectangle(br,7,5,4,14);g.FillRectangle(br,14,5,4,14);break;
     case "stop":g.FillRectangle(br,6,6,12,12);break;
     case "back":case "forward":if(name=="forward"){g.TranslateTransform(24,0);g.ScaleTransform(-1,1);}path(new[]{new PointF(10,4),new PointF(2,12),new PointF(10,20)});path(new[]{new PointF(20,4),new PointF(12,12),new PointF(20,20)});break;
     case "volume":path(new[]{new PointF(3,9),new PointF(7,9),new PointF(12,5),new PointF(12,19),new PointF(7,15),new PointF(3,15),new PointF(3,9)});g.DrawArc(pen,11,6,9,12,-62,124);g.DrawArc(pen,12,3,11,18,-65,130);break;
     case "mute":path(new[]{new PointF(3,9),new PointF(7,9),new PointF(12,5),new PointF(12,19),new PointF(7,15),new PointF(3,15),new PointF(3,9)});l(16,9,21,15);l(21,9,16,15);break;
     case "repeat":path(new[]{new PointF(4,10),new PointF(4,6),new PointF(19,6),new PointF(19,3)});path(new[]{new PointF(16,3),new PointF(19,6),new PointF(22,3)});path(new[]{new PointF(20,14),new PointF(20,18),new PointF(5,18),new PointF(5,21)});path(new[]{new PointF(2,21),new PointF(5,18),new PointF(8,21)});break;
     case "download":l(12,3,12,15);path(new[]{new PointF(7,10),new PointF(12,15),new PointF(17,10)});path(new[]{new PointF(4,16),new PointF(4,21),new PointF(20,21),new PointF(20,16)});break;
     case "export":l(12,16,12,3);path(new[]{new PointF(7,8),new PointF(12,3),new PointF(17,8)});path(new[]{new PointF(5,13),new PointF(5,21),new PointF(19,21),new PointF(19,13)});break;
     case "folder":path(new[]{new PointF(3,6),new PointF(10,6),new PointF(12,9),new PointF(22,9),new PointF(20,20),new PointF(3,20),new PointF(3,6)});break;
     case "file":path(new[]{new PointF(5,3),new PointF(14,3),new PointF(19,8),new PointF(19,21),new PointF(5,21),new PointF(5,3)});path(new[]{new PointF(14,3),new PointF(14,8),new PointF(19,8)});l(8,13,16,13);l(8,17,14,17);break;
     case "plus":l(12,4,12,20);l(4,12,20,12);break;
     case "music":l(10,17,10,4);l(18,14,18,2);l(10,4,18,2);g.DrawEllipse(pen,4,16,6,4);g.DrawEllipse(pen,12,13,6,4);break;
     case "metro":l(9,3,15,3);l(15,3,19,21);l(19,21,5,21);l(5,21,9,3);l(7,15,17,15);l(12,15,18,6);break;
     case "mic":rect(9,3,6,11);g.DrawArc(pen,5,4,14,14,0,180);l(12,18,12,22);l(8,22,16,22);break;
     case "library":l(4,4,4,20);l(9,4,9,20);l(14,5,19,20);l(2,21,22,21);break;
     case "wave":foreach(var a in new[]{new[]{3f,10f,14f},new[]{7f,6f,18f},new[]{12f,2f,22f},new[]{17f,7f,17f},new[]{21f,10f,14f}})l(a[0],a[1],a[0],a[2]);break;
     case "sliders":l(5,3,5,21);l(12,3,12,21);l(19,3,19,21);g.FillEllipse(br,2,7,6,6);g.FillEllipse(br,9,13,6,6);g.FillEllipse(br,16,5,6,6);break;
     case "chart":path(new[]{new PointF(3,4),new PointF(3,21),new PointF(21,21)});path(new[]{new PointF(6,16),new PointF(10,12),new PointF(14,15),new PointF(21,6)});break;
     case "spectrum":foreach(var a in new[]{new[]{4f,14f},new[]{8f,7f},new[]{12f,3f},new[]{16f,10f},new[]{20f,5f}})l(a[0],a[1],a[0],21);break;
     case "link":g.DrawArc(pen,3,7,11,10,50,270);g.DrawArc(pen,10,7,11,10,230,270);l(9,12,15,12);break;
     case "clipboard":rect(5,5,14,16);using(var fill=new SolidBrush(UiInk.Surface))g.FillRectangle(fill,8,3,8,5);rect(8,3,8,5);l(8,12,16,12);l(8,16,15,16);break;
     case "settings":g.DrawEllipse(pen,8,8,8,8);for(int i=0;i<8;i++){double a=Math.PI*i/4;l((float)(12+8*Math.Cos(a)),(float)(12+8*Math.Sin(a)),(float)(12+11*Math.Cos(a)),(float)(12+11*Math.Sin(a)));}break;
     case "check":path(new[]{new PointF(4,12),new PointF(9,17),new PointF(20,6)});break;
     case "close":l(6,6,18,18);l(18,6,6,18);break;
     case "external":path(new[]{new PointF(12,4),new PointF(4,4),new PointF(4,20),new PointF(20,20),new PointF(20,12)});path(new[]{new PointF(14,4),new PointF(20,4),new PointF(20,10)});l(10,14,20,4);break;
     case "refresh":g.DrawArc(pen,4,4,16,16,-10,300);path(new[]{new PointF(16,3),new PointF(20,5),new PointF(20,10)});break;
     case "clock":g.DrawEllipse(pen,3,3,18,18);l(12,6,12,12);l(12,12,16,15);break;
     case "info":g.DrawEllipse(pen,3,3,18,18);l(12,10,12,17);g.FillEllipse(br,11,6,2,2);break;
     case "arrow":l(4,12,20,12);path(new[]{new PointF(14,6),new PointF(20,12),new PointF(14,18)});break;
     default:g.DrawEllipse(pen,6,6,12,12);break;
    }
   }g.Restore(state);
  }
 }
 sealed class StudioButton:Button{
  public string IconKey="";public bool Nav,ActiveNav,IconOnly,Borderless,Round;bool hover,down;
  public StudioButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);FlatStyle=FlatStyle.Flat;TextAlign=ContentAlignment.MiddleCenter;Cursor=Cursors.Hand;}
  protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){hover=down=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
  protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
  protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
  protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
  protected override void OnTextChanged(EventArgs e){Invalidate();base.OnTextChanged(e);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;Color parent=Parent!=null?Parent.BackColor:UiInk.Base;g.Clear(parent);g.SmoothingMode=SmoothingMode.AntiAlias;
   var b=BackColor;var f=ForeColor;
   if(Nav){b=ActiveNav?UiInk.Raised:parent;f=ActiveNav?UiInk.Text:UiInk.Mix(UiInk.Sub,UiInk.Text,.45f);}
   if(!Enabled){b=Nav?parent:UiInk.Mix(parent,UiInk.Raised,.45f);f=UiInk.Disabled;}
   else if(hover)b=UiInk.Mix(b,UiInk.Text,down?.13f:.065f);
   if(Borderless&&!hover&&!ActiveNav)b=parent;
   var rc=new RectangleF(.6f,.6f,Math.Max(1,Width-1.2f),Math.Max(1,Height-1.2f));
   if(Round){float d=Math.Min(rc.Width,rc.Height);rc=new RectangleF((Width-d)/2,(Height-d)/2,d,d);}
   using(var p=UiInk.Rounded(rc,Round?rc.Width/2:8))using(var fill=new SolidBrush(b))g.FillPath(fill,p);
   if(Text.IndexOf('\n')>=0&&!IconOnly){TextRenderer.DrawText(g,Text,Font,ClientRectangle,f,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);return;}
   int sz=IconOnly?17:15;bool hasIcon=!String.IsNullOrEmpty(IconKey);int gap=hasIcon&&!IconOnly?8:0;
   if(IconOnly){UiInk.Icon(g,IconKey,new RectangleF((Width-sz)/2f,(Height-sz)/2f,sz,sz),f);}
   else{
    int textWidth=TextRenderer.MeasureText(Text,Font,new Size(Int32.MaxValue,Height),TextFormatFlags.SingleLine|TextFormatFlags.NoPadding).Width;
    int total=textWidth+(hasIcon?sz+gap:0);int x=Nav?13:Math.Max(8,(Width-total)/2);if(hasIcon){UiInk.Icon(g,IconKey,new RectangleF(x,(Height-sz)/2f,sz,sz),Nav&&ActiveNav&&Enabled?UiInk.Accent:f);x+=sz+gap;}
    TextRenderer.DrawText(g,Text,Font,new Rectangle(x,0,Math.Max(1,Width-x-8),Height),f,TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding|TextFormatFlags.Left);
   }
   if(Focused&&ShowFocusCues){using(var p=UiInk.Rounded(new RectangleF(2,2,Math.Max(1,Width-4),Math.Max(1,Height-4)),4))using(var focus=new Pen(UiInk.Accent)){focus.DashStyle=DashStyle.Dot;g.DrawPath(focus,p);}}
  }
 }
 sealed class StudioSlider:Control {
  int min=0,max=100,val=0;bool dragging;public event EventHandler Scroll,ValueChanged;
  public int Minimum{get{return min;}set{min=value;if(max<min)max=min;Value=val;Invalidate();}}
  public int Maximum{get{return max;}set{max=Math.Max(min,value);Value=val;Invalidate();}}
  public int Value{get{return val;}set{int v=Math.Max(min,Math.Min(max,value));if(v==val)return;val=v;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}}
  public TickStyle TickStyle{get;set;}
  public StudioSlider(){SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.Selectable,true);TabStop=true;Height=28;Cursor=Cursors.Hand;}
  void UserValue(int v){int old=val;Value=v;if(old!=val&&Scroll!=null)Scroll(this,EventArgs.Empty);}
  void SetFromX(int x){UserValue(min+(int)Math.Round((max-min)*Math.Max(0,Math.Min(1,(x-9.0)/Math.Max(1,Width-18)))));}
  protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||k==Keys.Up||k==Keys.Down||k==Keys.Home||k==Keys.End||base.IsInputKey(k);}
  protected override void OnKeyDown(KeyEventArgs e){int step=Math.Max(1,(max-min)/100);if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Down){UserValue(val-step);e.Handled=true;}if(e.KeyCode==Keys.Right||e.KeyCode==Keys.Up){UserValue(val+step);e.Handled=true;}if(e.KeyCode==Keys.Home){UserValue(min);e.Handled=true;}if(e.KeyCode==Keys.End){UserValue(max);e.Handled=true;}base.OnKeyDown(e);}
  protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){Focus();Capture=true;dragging=true;SetFromX(e.X);}base.OnMouseDown(e);}
  protected override void OnMouseMove(MouseEventArgs e){if(dragging)SetFromX(e.X);base.OnMouseMove(e);}
  protected override void OnMouseUp(MouseEventArgs e){dragging=false;Capture=false;base.OnMouseUp(e);}
  protected override void OnMouseWheel(MouseEventArgs e){UserValue(val+Math.Sign(e.Delta)*Math.Max(1,(max-min)/20));base.OnMouseWheel(e);}
  protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
  protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
  protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(Parent==null?BackColor:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;float y=Height/2f,x=9+(Width-18)*(val-min)/(float)Math.Max(1,max-min);
   using(var p=new Pen(UiInk.Line,3.5f)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,9,y,Math.Max(9,Width-9),y);}
   Color c=Enabled?UiInk.Accent:UiInk.Disabled;using(var p=new Pen(c,3.5f)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,9,y,Math.Max(9,x),y);}
   using(var b=new SolidBrush(c))g.FillEllipse(b,x-5,y-5,10,10);if(Focused&&Enabled)using(var p=new Pen(UiInk.Text))g.DrawEllipse(p,x-7,y-7,14,14);
  }
 }
 sealed class GlyphControl:Control {public string Glyph="wave";public Color Tint=UiInk.Accent;public int GlyphSize=20;public GlyphControl(){SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);}protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(BackColor);UiInk.Icon(e.Graphics,Glyph,new RectangleF((Width-GlyphSize)/2f,(Height-GlyphSize)/2f,GlyphSize,GlyphSize),Tint);}}
}