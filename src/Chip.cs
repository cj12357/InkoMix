using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class Chip:Button{
 readonly Timer frame=new Timer{Interval=15};
 readonly int kind;
 bool hover,pressed;
 float hot,down,active;
 public Chip(int type){
  kind=type;DoubleBuffered=true;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
  frame.Tick+=(s,e)=>{
   float h=hover?1:0,d=pressed?1:0,a=Text=="断开"?1:0;
   hot=Motion.Towards(hot,h,.32f);down=Motion.Towards(down,d,.39f);active=Motion.Towards(active,a,.24f);
   Invalidate();if(!Visible||(hot==h&&down==d&&active==a&&Text!="取消"))frame.Stop();
  };
 }
 void Wake(){if(Visible&&!IsDisposed&&frame!=null)frame.Start();}
 protected override void OnTextChanged(EventArgs e){base.OnTextChanged(e);AccessibleName=Text;Wake();}
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Wake();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Wake();}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){pressed=true;down=.48f;Invalidate();Wake();}}
 protected override void OnMouseUp(MouseEventArgs e){pressed=false;Wake();base.OnMouseUp(e);}
 protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture){pressed=false;Wake();}}
 protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(Visible)Wake();else{frame?.Stop();pressed=hover=false;down=hot=0;}}
 protected override void Dispose(bool disposing){if(disposing)frame.Dispose();base.Dispose(disposing);}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;Glass.Skin(g,this);g.SmoothingMode=SmoothingMode.AntiAlias;
  float w=kind==0?44:30;
  g.ScaleTransform(Width/w,Height/30f);
  g.TranslateTransform(w/2,15);
  float scale=1+hot*.045f-down*.115f;g.ScaleTransform(scale,scale);
  int bg=(int)(48+hot*19-down*8);
  using(var pill=Fader.Round(-w/2+2,-13,w-4,26,13))
  using(var b=Glass.Wash(new RectangleF(-w/2,-14,w,28),70,Color.FromArgb(bg+36,bg+49,bg+58),Color.FromArgb(bg+3,bg+14,bg+23)))
  using(var accent=new SolidBrush(Color.FromArgb((int)(255*active),184,244,63))){
   g.FillPath(b,pill);g.FillPath(accent,pill);Glass.Edge(g,pill,new RectangleF(-w/2,-13,w,26),.85f);
   if(Focused&&ShowFocusCues)g.DrawPath(Pens.White,pill);
  }
  var c=active>.5?Color.FromArgb(22,29,22):Enabled?Color.FromArgb(237,240,243):Color.Gray;
  using(var p=new Pen(c,1.65f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
  using(var b=new SolidBrush(c)){
   if(kind==0){
    if(Text=="取消"){g.DrawArc(p,-7,-7,14,14,(Environment.TickCount&0x7fffffff)%900*.4f,250);return;}
    g.DrawLines(p,new PointF[]{new PointF(-5,-4),new PointF(4.5f,4),new PointF(0,8),new PointF(0,-8),new PointF(4.5f,-4),new PointF(-5,4)});
   }else if(kind==1){
    for(int i=-1;i<=1;i++)g.FillEllipse(b,i*(5+hot)-1.35f,-1.35f,2.7f,2.7f);
   }else{
    g.TranslateTransform(0,hot*1.5f);
    g.DrawLines(p,new PointF[]{new PointF(-4.5f,-2),new PointF(0,2.5f),new PointF(4.5f,-2)});
   }
  }
 }
}
