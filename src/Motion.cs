using System;
static class Motion {
 public static bool OnIcon(int x,int y,int w,int h)=>x*68>=14*w&&x*68<=54*w&&y*164>=111*h&&y*164<=151*h;
 public static bool IsDrag(int x,int y,int w,int h)=>Math.Abs(y)*164>5*h||Math.Abs(x)*68>5*w;
 public static bool MatchPlayer(string source,string process){
  if(string.IsNullOrWhiteSpace(source)||string.IsNullOrWhiteSpace(process)||process.Length<3)return false;
  string key=source.ToLowerInvariant(),p=process.ToLowerInvariant();
  return key==p||key==p+".exe"||key.StartsWith(p+".exe.")||key.EndsWith("!"+p)||key.EndsWith(@"\"+p+".exe")||
   (p=="chrome"&&key.StartsWith("chrome."))||(p=="msedge"&&key=="msedge")||(p=="spotify"&&key.StartsWith("spotifyab.spotifymusic_"));
 }

 public static int LoadTransparency(string[] a)=>a.Length>7&&int.TryParse(a[7],out int n)&&Array.IndexOf(new[]{0,15,30,45},n)>=0?n:15;
 public static double Alpha(int transparent)=>1.0-Math.Max(0,Math.Min(45,transparent))/100.0;
 public static float Ease(double t){t=Math.Min(1,Math.Max(0,t));return (float)(1-Math.Pow(1-t,3));}
 public static float Towards(float current,float target,float factor,float threshold=.006f){
  float x=current+(target-current)*factor;return Math.Abs(target-x)<threshold?target:x;
 }
}
