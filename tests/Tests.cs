using System;
class Tests {
 static int n;
 static void Assert(bool x){if(!x)throw new Exception("Test failure "+n);n++;}
 static void Check(float? got,float? want){Assert(got.HasValue==want.HasValue&&Math.Abs(got.GetValueOrDefault()-want.GetValueOrDefault())<.0001);}
 static void Main(){
 foreach(int height in new[]{164,205,246,328}){
  Assert(Mix.LevelAt(-10,height)==100&&Mix.LevelAt(0,height)==100);
  Assert(Mix.LevelAt(height+30,height)==0&&Mix.LevelAt(height-1,height)==0);
  Assert(Mix.LevelAt(height/2,height)==50);
  for(int i=1;i<height;i++)Assert(Mix.LevelAt(i,height)<=Mix.LevelAt(i-1,height));
 }
 string label="麦克风 (Test iPhone A2DP SNK)";
 Assert(Mix.IsPhone(label));Assert(Mix.Short(label)=="Test iPhone");
 Assert(Mix.IsPhone("iPhone A2DP_SINK"));Assert(!Mix.IsPhone("Audio Session"));Assert(!Mix.IsPhone("AirPods"));
 var m=new Mix();
 Check(m.Change("pc",1,true,false,false),null);
 m.phone="a2dp";
 Check(m.Change("a2dp",1,true,false,false),null);
 Check(m.Change("pc",0,true,false,false),null);
 Check(m.Change("system",0,true,true,false),null);
 m.mobileTouched=true;m.mobile=36;
 Check(m.Change("a2dp",1,true,false,false),.36f);
 Check(m.Change("pc",0,true,false,false),null);
 m.pcTouched=true;m.pc=52;
 Check(m.Change("pc",0,true,false,false),.52f);
 Check(m.Change("a2dp",.36f,true,false,false),null);
 Check(m.Change("system",0,true,true,false),null);
 Check(m.Change("inactive",0,false,false,false),null);
 m.mobile=0;Check(m.Change("a2dp",.36f,true,false,false),0);
 m.mobile=45;Check(m.Change("a2dp",0,true,false,false),.45f);
 Check(m.Change("pc",.52f,true,false,true),0);
 Check(m.Change("a2dp",.45f,true,false,true),1);
 m.Reset();Assert(!m.pcTouched&&!m.mobileTouched);
 Assert(Motion.Ease(-1)==0&&Motion.Ease(2)==1);
 foreach(float factor in new[]{.24f,.32f,.39f,.26f,.36f,.67f,.29f}){
  float x=0;
  for(int i=0;i<60;i++){float y=Motion.Towards(x,100,factor);Assert(y>=x&&y<=100);x=y;}
  Assert(x==100);
  for(int i=0;i<60;i++)x=Motion.Towards(x,0,factor);
  Assert(x==0);
 }
 foreach(var key in new[]{"自动切换","设置","退出","正在连接手机…","连接手机音频","断开手机音频","手机音量","电脑音量"}){
  Lang.English=true; Assert(Lang.Get(key)!=key);Lang.English=false;Assert(Lang.Get(key)==key);
 }
 Assert(Motion.LoadTransparency(new string[7])==15);
 foreach(int pct in new[]{0,15,30,45}){
  var a=new string[8];a[7]=pct.ToString();Assert(Motion.LoadTransparency(a)==pct);
  double alpha=Motion.Alpha(pct);Assert(Math.Abs(alpha*100-(100-pct))<.00001);
  Assert(alpha*Motion.Ease(1)==alpha);
 }
 foreach(int scale in new[]{100,125,150,175,200}){
  int w=68*scale/100,h=164*scale/100;
  Assert(Motion.OnIcon(w/2,131*scale/100,w,h));
  Assert(!Motion.OnIcon(w/2,h/2,w,h));
  Assert(!Motion.OnIcon(0,131*scale/100,w,h));
  Assert(!Motion.IsDrag(2,1,w,h));Assert(Motion.IsDrag(0,10*scale/100,w,h));
 }
 Assert(Motion.MatchPlayer("chrome.exe","Chrome"));
 Assert(Motion.MatchPlayer("SpotifyAB.SpotifyMusic_123!Spotify","Spotify"));
 Assert(!Motion.MatchPlayer("Audio Session","chrome"));
 Assert(!Motion.MatchPlayer("chrome.exe","htm"));
 Assert(!Motion.MatchPlayer(null,"chrome"));
 Console.WriteLine(n+" passed");
 }
}
