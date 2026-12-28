using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
namespace SesStudio {
 public static class BrandMark {
  public static void Draw(Graphics g, RectangleF bounds) {
   if(bounds.Width<=0||bounds.Height<=0)return;
   var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
   float s=Math.Min(bounds.Width,bounds.Height)/64f;
   g.TranslateTransform(bounds.X+(bounds.Width-64*s)/2,bounds.Y+(bounds.Height-64*s)/2);g.ScaleTransform(s,s);
   using(var tile=new GraphicsPath()){
    tile.AddArc(1,1,26,26,180,90);tile.AddArc(37,1,26,26,270,90);tile.AddArc(37,37,26,26,0,90);tile.AddArc(1,37,26,26,90,90);tile.CloseFigure();
    using(var fill=new SolidBrush(Color.FromArgb(43,48,54)))g.FillPath(fill,tile);
    using(var border=new Pen(Color.FromArgb(67,75,85),1.4f))g.DrawPath(border,tile);
   }
   using(var mark=new GraphicsPath()){
    // A rounded, asymmetric M-shaped waveform. The right crest rises to suggest pitch.
    mark.StartFigure();mark.AddLine(13,42,13,33);
    mark.AddBezier(13,33,13,20,22,17,27,31);
    mark.AddBezier(27,31,30,40,32,44,35,38);
    mark.AddBezier(35,38,39,31,40,15,48,18);
    mark.AddBezier(48,18,54,20,52,34,52,42);
    using(var pen=new Pen(Color.FromArgb(134,179,217),5.8f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})g.DrawPath(pen,mark);
   }
   g.Restore(state);
  }
  public static Bitmap Render(int size){
   using(var large=new Bitmap(256,256,PixelFormat.Format32bppArgb)){
    using(var g=Graphics.FromImage(large)){g.Clear(Color.Transparent);Draw(g,new RectangleF(0,0,256,256));}
    var result=new Bitmap(size,size,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(result)){g.Clear(Color.Transparent);g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.DrawImage(large,new Rectangle(0,0,size,size));}return result;
   }
  }
 }
 sealed class BrandMarkControl:Control {
  public BrandMarkControl(){SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);}
  protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(BackColor);int s=Math.Min(32,Math.Min(Width,Height)-4);BrandMark.Draw(e.Graphics,new RectangleF((Width-s)/2f,(Height-s)/2f,s,s));}
 }
}
