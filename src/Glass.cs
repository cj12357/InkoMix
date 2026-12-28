using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
static class Glass{
 public static LinearGradientBrush Wash(RectangleF area,float angle,params Color[] colors){
  var brush=new LinearGradientBrush(area,colors[0],colors[colors.Length-1],angle);
  var stops=new float[colors.Length];for(int i=0;i<stops.Length;i++)stops[i]=i/(stops.Length-1f);
  brush.InterpolationColors=new ColorBlend{Colors=colors,Positions=stops};return brush;
 }
 public static void Skin(Graphics g,Control c){
  var parent=c is Form?c:c.Parent;if(parent==null||parent.Width<2)return;
  var save=g.Save();if(c!=parent)g.TranslateTransform(-c.Left,-c.Top);
  float w=parent.Width,h=parent.Height;
  g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var wash=Wash(new RectangleF(0,0,w,h),52,Color.FromArgb(62,78,78),Color.FromArgb(32,41,49),Color.FromArgb(19,25,35),Color.FromArgb(41,49,71)))g.FillRectangle(wash,0,0,w,h);
  using(var rim=Fader.Round(1,1,w-2,h-2,w*23/176))Edge(g,rim,new RectangleF(0,0,w,h),w/176);
  g.Restore(save);
 }
 public static void Edge(Graphics g,GraphicsPath p,RectangleF rect,float width){
  using(var b=Wash(rect,66,Color.FromArgb(188,255,255,255),Color.FromArgb(20,255,255,255),Color.FromArgb(8,255,255,255),Color.FromArgb(112,205,232,255)))
  using(var pen=new Pen(b,width))g.DrawPath(pen,p);
 }
}
class GlassMenu:ToolStripProfessionalRenderer{
 static Color paper=Color.FromArgb(29,36,45);
 public GlassMenu(){RoundedEdges=false;}
 public static void Style(ToolStripDropDown strip){
  strip.Renderer=new GlassMenu();strip.BackColor=paper;strip.ForeColor=Color.White;
  strip.Padding=new Padding(5,6,5,6);
  strip.SizeChanged+=(s,e)=>{
   if(strip.Width<14||strip.Height<14)return;
   var old=strip.Region;using(var path=Fader.Round(0,0,strip.Width,strip.Height,14))strip.Region=new Region(path);old?.Dispose();
  };
  strip.ItemAdded+=(s,e)=>{e.Item.Padding=new Padding(3,6,6,6);e.Item.ForeColor=Color.White;};
 }
 protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){
  var r=e.ToolStrip.ClientRectangle;if(r.Width<1||r.Height<1)return;
  using(var b=Glass.Wash(r,65,Color.FromArgb(52,64,71),paper,Color.FromArgb(30,35,48)))e.Graphics.FillRectangle(b,r);
 }
 protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
 protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
  var r=e.ToolStrip.ClientRectangle;if(r.Width<5||r.Height<5)return;
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  using(var path=Fader.Round(1,1,r.Width-2,r.Height-2,13))Glass.Edge(e.Graphics,path,r,1);
 }
 protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
  if(!e.Item.Selected||!e.Item.Enabled)return;
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var p=Fader.Round(1,1,e.Item.Width-3,e.Item.Height-2,8))
  using(var b=new SolidBrush(Color.FromArgb(31,255,255,255)))g.FillPath(b,p);
 }
 protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
  var r=e.TextRectangle;
  var textBox=new Rectangle(r.Left,0,Math.Max(1,e.Item.Width-r.Left-20),e.Item.Height);
  TextRenderer.DrawText(e.Graphics,e.Text,e.TextFont,textBox,e.Item.Enabled?Color.White:Color.Silver,
   TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.HidePrefix);
 }
 protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;var r=e.ImageRectangle;
  using(var b=new SolidBrush(Color.FromArgb(190,247,99)))e.Graphics.FillEllipse(b,r.X+r.Width/2-4,e.Item.Height/2-4,8,8);
 }
 protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  float y=e.Item.Height/2f,x=e.ArrowRectangle.Left+e.ArrowRectangle.Width/2f;
  float a=Math.Max(3,e.Item.Height*.095f);
  using(var pen=new Pen(Color.LightGray,1.55f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
   g.DrawLines(pen,new[]{new PointF(x-a/2,y-a),new PointF(x+a/2,y),new PointF(x-a/2,y+a)});}
}
