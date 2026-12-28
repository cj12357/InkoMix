using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using Windows.Media.Control;
using Windows.Devices.Enumeration;
using MediaSession=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using State=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;
partial class App {
 readonly HashSet<string> mutedHere=new HashSet<string>();
 readonly MediaSession[] pausedPlayer=new MediaSession[2];
 int transportVersion;
 DateTime feedbackEnd=DateTime.MaxValue;
 string feedback="";
 void Feedback(string msg){feedback=msg;feedbackEnd=DateTime.Now.AddSeconds(2);Say(msg);}
 void CheckFeedback(){
  if(DateTime.Now<feedbackEnd)return;
  feedbackEnd=DateTime.MaxValue;
  if(status.Text==feedback&&phones.SelectedItem is DeviceInformation d)status.Text=Mix.Short(d.Name);
 }
 void ClearTransport(){
  transportVersion++;pausedPlayer[0]=pausedPlayer[1]=null;
  mob.Mode=pc.Mode=0;
 }
 void UpdateMute(Audio.Row row,Audio.Volume volume,bool restore){
  if(row.system)return;
  bool phone=row.id==mix.phone;
  bool mute=!restore&&(phone?mob:pc).Mode==2;
  bool owned=mutedHere.Contains(row.id);
  if(!owned&&(!mute||(!phone&&!row.active)))return;
  try{
   volume.Muted(out int old);Guid g=Guid.Empty;
   if(mute&&old==0){volume.Mute(1,ref g);mutedHere.Add(row.id);}
   else if(!mute&&owned){if(old!=0)volume.Mute(0,ref g);mutedHere.Remove(row.id);}
  }catch(Exception ex){Note(ex.Message);status.Text=T("静音失败");}
 }
 MediaSession FindPlayer(Manager manager,bool phone){
  var playing=manager.GetSessions().Where(s=>s.GetPlaybackInfo().PlaybackStatus==State.Playing).ToList();
  if(phone){
   var device=phones.SelectedItem as DeviceInformation;
   if(device==null||string.IsNullOrWhiteSpace(device.Name))return null;
   return playing.SingleOrDefault(s=>string.Equals(s.SourceAppUserModelId,device.Name,StringComparison.OrdinalIgnoreCase));
  }
  var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var row in Rows().Where(x=>x.active&&!x.system&&x.id!=mix.phone&&x.pid!=self&&x.level>0)){
    using(var p=Process.GetProcessById(row.pid))names.Add(p.ProcessName);
  }
  if(names.Count!=1)return null;
  return playing.SingleOrDefault(s=>Motion.MatchPlayer(s.SourceAppUserModelId,names.First()));
 }
 async Task<bool> Request(MediaSession session,bool resume,int token){
  var op=resume?session.TryPlayAsync():session.TryPauseAsync();
  await AwaitOp(op,token);
  if(!op.GetResults())return false;
  for(int i=0;i<8;i++){
   if(session.GetPlaybackInfo().PlaybackStatus==(resume?State.Playing:State.Paused))return true;
   await Task.Delay(80);
  }
  return false;
 }
 async void ToggleMedia(bool phone){
  var bar=phone?mob:pc;int n=phone?0:1;
  if(exit||busy||link==null||!bar.Enabled||bar.Mode==3)return;
  string label=T(phone?"手机":"电脑")+" · ";
  if(bar.Mode==2){bar.Mode=0;Feedback(label+T("已恢复"));Apply();return;}
  int epoch=transportVersion,token=generation;
  var old=pausedPlayer[n];
  bar.Mode=3;
  try{
   if(old!=null){
    bool ok=old.GetPlaybackInfo().PlaybackStatus==State.Playing||await Request(old,true,token);
    if(epoch!=transportVersion)return;
    pausedPlayer[n]=null;bar.Mode=0;Feedback(ok?label+T("已恢复"):T("无法恢复，请在播放器继续"));return;
   }
   var request=Manager.RequestAsync();await AwaitOp(request,token);
   if(epoch!=transportVersion)return;
   var player=FindPlayer(request.GetResults(),phone);
   if(player!=null&&await Request(player,false,token)){
    if(epoch!=transportVersion)return;
    pausedPlayer[n]=player;bar.Mode=1;Feedback(label+T("已暂停"));return;
   }
  }catch(Exception ex){if(epoch!=transportVersion)return;Note(ex.Message);}
  if(epoch!=transportVersion)return;
  if(old!=null){bar.Mode=0;pausedPlayer[n]=null;Say(T("无法恢复，请在播放器继续"));return;}
  bar.Mode=2;Feedback(label+T("已静音"));Apply();
 }
}
