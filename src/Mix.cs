using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
class Mix {
 class Entry {public float original,last; public int lastGain=-1;public bool touchedBefore;}
 Dictionary<string,Entry> seen=new Dictionary<string,Entry>();
 public string phone="";
 public int mobile=100,pc=100;
 public bool mobileTouched,pcTouched;
 public static int LevelAt(int y,int height)=>Math.Max(0,Math.Min(100,(int)Math.Round(100.0*(height-1-y)/Math.Max(1,height-1))));
 public static bool IsPhone(string name)=>Regex.IsMatch(name??"", @"A2DP[\s_-]*(SNK|Sink)\b",RegexOptions.IgnoreCase);
 public static string Short(string name){
  var s=Regex.Replace(name??"", @"[\s_-]*A2DP[\s_-]*(SNK|Sink)\b","",RegexOptions.IgnoreCase).Trim();
  s=Regex.Replace(s,@"^(麦克风|Microphone)\s*[（(](.*)[)）]$","$2",RegexOptions.IgnoreCase).Trim();
  return string.IsNullOrWhiteSpace(s)||s.StartsWith("Windows.Devices.")?"iPhone":s;
 }
 public float? Change(string id,float now,bool active,bool system,bool restore){
  bool exists=seen.TryGetValue(id,out Entry e);
  if(restore){
   if(!exists||Math.Abs(now-e.last)>.002)return null;
   seen.Remove(id);return e.original;
  }
  bool isPhone=phone==id;
  if(phone==""||system||(!isPhone&&!active&&!exists))return null;
  if(!exists){e=new Entry{original=now,last=now};seen[id]=e;}
  int gain=isPhone?mobile:pc;
  bool touched=isPhone?mobileTouched:pcTouched;
  if(Math.Abs(now-e.last)>.002){e.original=now;e.last=now;}
  if(e.lastGain==gain&&e.touchedBefore==touched)return null;e.touchedBefore=touched;
  e.lastGain=gain;
  float target=gain/100f;
  if(!touched)target=Math.Min(e.original,target);
  if(Math.Abs(now-target)<.0001)return null;
  e.last=target;return target;
 }
 public void Reset(){seen.Clear();phone="";mobileTouched=pcTouched=false;}
}
