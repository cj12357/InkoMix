using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class Fader:Control {
 readonly bool phone;
 int level,previous=50;
 bool dragging,hover,iconTap;
 Point origin;
 public event Action Toggle;
 int mode;
 public int Mode{get=>mode;set{mode=value;Invalidate();}}
 bool Hit(MouseEventArgs e)=>Motion.OnIcon(e.X,e.Y,Width,Height);

 float fillLevel,hot,down;
 readonly Timer frame=new Timer{Interval=15};
 void Wake(){if(Visible&&Enabled&&!IsDisposed)frame.Start();}
 void Frame(){
  if(!Visible||!Enabled){frame.Stop();return;}
  float a=hover?1:0,b=dragging?1:0;
  hot=Motion.Towards(hot,a,.26f);down=Motion.Towards(down,b,.36f);
  fillLevel=Motion.Towards(fillLevel,level,dragging?.67f:.29f,.08f);
  Invalidate();if(hot==a&&down==b&&fillLevel==level)frame.Stop();
 }
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Wake();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Wake();}
 protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(!Visible){frame?.Stop();hot=down=0;hover=false;}else Wake();}
 protected override void Dispose(bool disposing){if(disposing)frame.Dispose();base.Dispose(disposing);}
 public event Action Changed,Committed;
 public int Value{get=>level;set{value=Math.Max(0,Math.Min(100,value));if(level==value)return;level=value;Wake();Changed?.Invoke();}}
 public Fader(bool mobile,int initial){
  phone=mobile;DoubleBuffered=true;ResizeRedraw=true;TabStop=true;Cursor=Cursors.Hand;
  AccessibleName=phone?"手机音量":"电脑音量";AccessibleRole=AccessibleRole.Slider;
  frame.Tick+=(s,e)=>Frame();Value=initial;fillLevel=initial;
 }
 public static GraphicsPath Round(float x,float y,float w,float h,float r){
  var p=new GraphicsPath();float d=Math.Min(Math.Min(w,h),r*2);
  p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
  p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
 }
 void MoveTo(int y){Value=Mix.LevelAt(y,Height);}
 protected override void OnMouseDown(MouseEventArgs e){
  base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;Focus();Capture=true;dragging=true;origin=e.Location;iconTap=Hit(e);Wake();if(!iconTap)MoveTo(e.Y);
 }
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(!dragging)return;
  if(iconTap&&Motion.IsDrag(e.X-origin.X,e.Y-origin.Y,Width,Height))iconTap=false;
  if(!iconTap)MoveTo(e.Y);}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(dragging&&e.Button==MouseButtons.Left){
  bool click=iconTap&&Hit(e)&&!Motion.IsDrag(e.X-origin.X,e.Y-origin.Y,Width,Height);
  if(!iconTap)MoveTo(e.Y);Finish();Capture=false;if(click)Toggle?.Invoke();}}
 void Finish(){if(!dragging)return;dragging=false;Wake();Committed?.Invoke();}
 protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture)Finish();}
 protected override void OnMouseWheel(MouseEventArgs e){base.OnMouseWheel(e);Value+=Math.Sign(e.Delta)*2;Committed?.Invoke();}
 protected override bool IsInputKey(Keys k)=>k==Keys.Up||k==Keys.Down||k==Keys.Enter||k==Keys.Home||k==Keys.End||base.IsInputKey(k);
 protected override void OnKeyDown(KeyEventArgs e){
  base.OnKeyDown(e);
  switch(e.KeyCode){
   case Keys.Up:Value++;break;case Keys.Down:Value--;break;
   case Keys.Home:Value=0;break;case Keys.End:Value=100;break;
   case Keys.Enter:Toggle?.Invoke();e.Handled=true;return;
   case Keys.Space:if(Value==0)Value=previous;else{previous=Value;Value=0;}break;
   default:return;
  }e.Handled=true;Committed?.Invoke();
 }
 protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);if(!Enabled){frame?.Stop();fillLevel=hot=down=0;hover=false;}else Wake();Invalidate();}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
 protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;Glass.Skin(g,this);g.SmoothingMode=SmoothingMode.AntiAlias;
  g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
  g.ScaleTransform(Width/68f,Height/164f);
  g.TranslateTransform(34,82);g.ScaleTransform(1+.022f*hot-.05f*down,1-.022f*down);g.TranslateTransform(-34,-82);
  using(var shell=Round(1,1,66,162,27))
  using(var rail=Glass.Wash(new RectangleF(0,0,68,164),64,Color.FromArgb(103,121,128),Color.FromArgb(59,71,83),Color.FromArgb(41,49,60),Color.FromArgb(78,90,104)))
  using(var fill=Glass.Wash(new RectangleF(0,0,68,164),78,
    phone?Color.FromArgb(236,255,173):Color.FromArgb(245,254,255),
    phone?Color.FromArgb(193,250,97):Color.FromArgb(197,233,255),
    phone?Color.FromArgb(157,228,66):Color.FromArgb(148,190,243),
    phone?Color.FromArgb(210,255,139):Color.FromArgb(207,219,255))){
   g.FillPath(rail,shell);
   float cut=163-162*fillLevel/100f;
   if(Enabled){
    var saved=g.Save();g.SetClip(shell);
    using(var liquid=new GraphicsPath()){
     float wave=Math.Min(1,Math.Min(fillLevel,100-fillLevel)/4)*(2.2f+down*5);
     liquid.AddBezier(0,cut,20,cut+wave,48,cut-wave,68,cut);
     liquid.AddLine(68,cut,68,166);liquid.AddLine(68,166,0,166);liquid.CloseFigure();
     g.FillPath(fill,liquid);
     if(fillLevel>0&&fillLevel<100)using(var pen=new Pen(Color.FromArgb(205,255,255,255),1.3f))g.DrawBezier(pen,0,cut,20,cut+wave,48,cut-wave,68,cut);
     var mask=g.Save();g.SetClip(liquid,CombineMode.Intersect);Symbols(g,Color.FromArgb(20,36,43));g.Restore(mask);
     g.SetClip(liquid,CombineMode.Exclude);Symbols(g,Color.White);
    }
    g.Restore(saved);
   }else Symbols(g,Color.FromArgb(177,190,201));
   using(var gloss=Glass.Wash(new RectangleF(0,0,68,164),0,Color.FromArgb(62,255,255,255),Color.Transparent,Color.Transparent,Color.Transparent,Color.FromArgb(35,255,255,255)))g.FillPath(gloss,shell);
   Glass.Edge(g,shell,new RectangleF(0,0,68,164),1.3f);
   if(hot>0)using(var edge=new Pen(Color.FromArgb((int)(95*hot),255,255,255),1.1f))g.DrawPath(edge,shell);
   if(Focused&&ShowFocusCues)using(var pen=new Pen(Color.SkyBlue,1.4f))g.DrawPath(pen,shell);
  }
 }
 void Symbols(Graphics g,Color c){
  using(var b=new SolidBrush(c))
  using(var f=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
  using(var pen=new Pen(c,1.9f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
   g.DrawString(Enabled?Value+"%":"—",f,b,new PointF(34,26),fmt);
   if(mode==1){g.FillPolygon(b,new[]{new PointF(28,121),new PointF(28,141),new PointF(44,131)});return;}
   if(mode==3){g.FillEllipse(b,26,129,4,4);g.FillEllipse(b,32,129,4,4);g.FillEllipse(b,38,129,4,4);return;}
   if(mode==2)g.DrawLine(pen,21,118,47,144);
   if(phone){using(var p=Round(27,119,14,24,3))g.DrawPath(pen,p);g.DrawLine(pen,32,140,36,140);}
   else{using(var p=Round(23,122,22,15,2))g.DrawPath(pen,p);g.DrawLine(pen,34,137,34,141);g.DrawLine(pen,29,141,39,141);}
  }
 }
}
