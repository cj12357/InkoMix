using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using Windows.Media.Audio;
using Windows.Devices.Enumeration;
using Windows.Foundation;
using System.Runtime.InteropServices;

partial class App:Form{
 protected override void OnPaintBackground(PaintEventArgs e){Glass.Skin(e.Graphics,this);}
 static string T(string s)=>Lang.Get(s);
 void RefreshLanguage(){
  foreach(var run in translate)run();
  action.AccessibleName=T(action.Text);tip.SetToolTip(action,T(action.Text+"手机音频")+(headset!=""?"\n"+T("右键释放耳机"):""));
  mob.AccessibleName=T("手机音量");pc.AccessibleName=T("电脑音量");
  ReadOutput();Say((phones.SelectedItem is DeviceInformation chosen)?Mix.Short(chosen.Name):T("准备连接"));
 }
 List<Action> translate=new List<Action>();
 static readonly Color ink=Color.FromArgb(26,34,33),lime=Color.FromArgb(184,244,63),muted=Color.FromArgb(94,107,104);
 static string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"InkoMix");
 string file=Path.Combine(dir,"prefs.txt");
 string trusted="",headset="",headName="",output="",outputName="";
 bool automatic,busy,paused,locked,exit,refreshing,writing;
 int generation=0,tries=0;
 int self=Process.GetCurrentProcess().Id;
 DateTime retry=DateTime.MaxValue;
 AudioPlaybackConnection link;
 Mix mix=new Mix();
 List<string> notes=new List<string>();
 bool syncing=false; bool awaitingOutput=false; int idleTicks;
 ComboBox phones=new ComboBox();
 Label status; ToolStripMenuItem route=new ToolStripMenuItem(); ToolTip tip=new ToolTip();
 Fader mob,pc;
 Button action,settings;
 ToolStripMenuItem auto=new ToolStripMenuItem(T("自动切换")){CheckOnClick=true};
 NotifyIcon tray=new NotifyIcon();
 ContextMenuStrip menu=new ContextMenuStrip();
 Timer clock=new Timer();
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("kernel32.dll")]static extern int WTSGetActiveConsoleSessionId();
 [DllImport("user32.dll")]static extern IntPtr OpenInputDesktop(int flags,bool inherit,int access);
 [DllImport("user32.dll")]static extern bool CloseDesktop(IntPtr desktop);
 static bool LocalConsole(){
  using(var p=Process.GetCurrentProcess())if(p.SessionId!=WTSGetActiveConsoleSessionId())return false;
  IntPtr desk=OpenInputDesktop(0,false,0x100);
  if(desk==IntPtr.Zero)return false;
  CloseDesktop(desk);return true;
 }
 [STAThread]static void Main(){
  using(var gate=new System.Threading.Mutex(true,@"Local\InkoMix02",out bool first)){
   if(!first){MessageBox.Show(T("Inko Mix 已运行，请点击任务栏托盘图标。"));return;}
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   Application.Run(new App());
  }
 }
 Label TextAt(string s,int x,int y,int w,int h,Color c,float size=9,bool bold=false){
  var a=new Label{Text=s,Bounds=new Rectangle(x,y,w,h),Font=new Font(Font.FontFamily,size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=c,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false};
  Controls.Add(a);return a;
 }
 Button MakeChip(int kind,int x,string name,Action fn){
  var b=new Chip(kind){Text=name,Bounds=new Rectangle(x,7,kind==0?44:30,30),BackColor=BackColor,Cursor=Cursors.Hand};
  b.Click+=(o,e)=>fn();Controls.Add(b);return b;
 }
 readonly Timer fade=new Timer{Interval=15};
 readonly Stopwatch elapsed=new Stopwatch();
 double startAlpha,targetAlpha;
 int transparency=15;
 double PanelOpacity=>Motion.Alpha(transparency);
 void OutputTip(){tip.SetToolTip(status,status.Text+(string.IsNullOrEmpty(outputName)?"":"\n"+T("输出   /   ")+outputName));}
 void Fade(bool show){
  if(exit||IsDisposed)return;
  startAlpha=Opacity;targetAlpha=show?PanelOpacity:0;elapsed.Restart();fade.Start();
 }
 void FadeStep(){
  double t=elapsed.Elapsed.TotalMilliseconds/(targetAlpha>0?155:120);
  Opacity=startAlpha+(targetAlpha-startAlpha)*Motion.Ease(t);
  if(t<1)return;
  fade.Stop();if(targetAlpha==0)Hide();
 }
 Fader Bar(int x,int value,bool phone){
  var b=new Fader(phone,value){Bounds=new Rectangle(x,43,68,164),Enabled=false,BackColor=BackColor};
  b.Changed+=()=>{if(syncing)return;if(phone){mix.mobile=b.Value;mix.mobileTouched=true;}else{mix.pc=b.Value;mix.pcTouched=true;}Apply();};
  b.Toggle+=()=>ToggleMedia(phone);b.Committed+=Save;Controls.Add(b);return b;
 }
 [DllImport("user32.dll")]static extern bool ReleaseCapture();
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 void Drag(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left){ReleaseCapture();SendMessage(Handle,0xA1,(IntPtr)2,IntPtr.Zero);}}
 void Shape(){
  if(Width<10||Height<10)return;
  var old=Region;
  using(var path=Fader.Round(0,0,Width,Height,24f*Width/176))Region=new Region(path);
  old?.Dispose();
 }
 App(){
  LoadPrefs();Opacity=PanelOpacity;DoubleBuffered=true;
  SuspendLayout();AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
  Font=new Font("Microsoft YaHei UI",9);BackColor=Color.FromArgb(26,29,32);ForeColor=Color.White;
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.CenterScreen;
  Text="Inko Mix";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);ClientSize=new Size(176,238);
  KeyPreview=true;KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape){e.Handled=true;Fade(false);}};
  MouseDown+=Drag;SizeChanged+=(s,e)=>Shape();
  var handle=new System.Windows.Forms.Panel{Bounds=new Rectangle(61,6,40,32),Cursor=Cursors.SizeAll};
  handle.Paint+=(s,e)=>{
   var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   g.ScaleTransform(handle.Width/40f,handle.Height/32f);
   using(var grip=Fader.Round(9,14.5f,22,3,1.5f))
   using(var brush=new SolidBrush(Color.FromArgb(112,119,123)))g.FillPath(brush,grip);
  };
  handle.BackColor=Color.Transparent;Controls.Add(handle);handle.MouseDown+=Drag;translate.Add(()=>tip.SetToolTip(handle,T("拖动面板")));
  auto.Checked=automatic;
  action=MakeChip(0,14,"连接",()=>{if(link!=null||busy){paused=true;Stop(T("已暂停，点击连接可恢复"));}else _=Connect(false);});
  action.TextChanged+=(s,e)=>{action.AccessibleName=T(action.Text);tip.SetToolTip(action,T(action.Text+"手机音频")+(headset!=""?"\n"+T("右键释放耳机"):""));};
  
  settings=MakeChip(1,101,T("更多"),()=>menu.Show(this,new Point(pc.Right,settings.Bottom+Math.Max(3,Height/50)),ToolStripDropDownDirection.BelowLeft));
  translate.Add(()=>{settings.AccessibleName=T("更多");tip.SetToolTip(settings,T("更多"));});
  var hide=MakeChip(2,133,T("收起"),()=>Fade(false));
  translate.Add(()=>{hide.AccessibleName=T("收起");tip.SetToolTip(hide,T("收起到托盘"));});
  fade.Tick+=(s,e)=>FadeStep();
  route.Click+=(s,e)=>OpenSetting("sound");
  mob=Bar(15,mix.mobile,true);pc=Bar(93,mix.pc,false);
  status=TextAt(T("准备连接"),11,207,154,26,Color.FromArgb(186,193,197),8);
  status.BackColor=Color.Transparent;status.TextAlign=ContentAlignment.MiddleCenter;status.MouseDown+=Drag;
  status.TextChanged+=(s,e)=>OutputTip();
  translate.Add(()=>{tip.SetToolTip(mob,T("点击手机图标暂停或静音"));tip.SetToolTip(pc,T("点击电脑图标暂停或静音"));});
  GlassMenu.Style(menu);
  var more=new ToolStripMenuItem();
  var devices=new ToolStripMenuItem();
  var startup=new ToolStripMenuItem(){CheckOnClick=true};
  var language=new ToolStripMenuItem();
  var quit=new ToolStripMenuItem();
  var rescan=new ToolStripMenuItem();

  var copy=new ToolStripMenuItem();
  var opacityMenu=new ToolStripMenuItem();
  foreach(var group in new[]{more,devices,opacityMenu})GlassMenu.Style(group.DropDown);
  menu.Items.AddRange(new ToolStripItem[]{auto,more,quit});
  more.DropDownItems.AddRange(new ToolStripItem[]{language,opacityMenu,startup,devices,rescan,route,copy});
  foreach(int percent in new[]{0,15,30,45}){
   var option=new ToolStripMenuItem(percent+"%"){Tag=percent};
   option.Click+=(sender,args)=>{
    transparency=percent;
    if(Visible)Fade(true);
    Save();
   };
   opacityMenu.DropDownItems.Add(option);
  }
  opacityMenu.DropDownOpening+=(sender,args)=>{
   foreach(ToolStripMenuItem opt in opacityMenu.DropDownItems)opt.Checked=(int)opt.Tag==transparency;
  };
  translate.Add(()=>{
   auto.Text=T("自动切换");more.Text=T("设置");quit.Text=T("退出");
   language.Text=Lang.English?"Language   /   中文":"语言   /   English";
   startup.Text=T("登录时启动");devices.Text=T("选择手机");opacityMenu.Text=T("透明度");
   rescan.Text=T("刷新设备");route.Text=T("系统声音设置");
   copy.Text=T("复制诊断记录");
   tip.SetToolTip(action,T(action.Text+"手机音频")+(headset!=""?"\n"+T("右键释放耳机"):""));
  });
  language.Click+=(s,e)=>{Lang.English=!Lang.English;Save();RefreshLanguage();};
  menu.Opening+=(s,e)=>{
   ReadOutput();
   while(devices.DropDownItems.Count>0){var old=devices.DropDownItems[0];devices.DropDownItems.RemoveAt(0);old.Dispose();}
   devices.Available=phones.Enabled&&phones.Items.Count>1;

   rescan.Available=link==null&&!busy&&!refreshing;
   foreach(DeviceInformation d in phones.Items){
    var item=new ToolStripMenuItem(Mix.Short(d.Name).Replace("&","&&")){Checked=d==phones.SelectedItem};
    item.Click+=(o,a)=>{if(!phones.Enabled||!phones.Items.Contains(d)||phones.SelectedItem==d)return;
     phones.SelectedItem=d;auto.Checked=false;Say(Mix.Short(d.Name));};
    devices.DropDownItems.Add(item);
   }
  };
  rescan.Click+=async(s,e)=>await Scan();
  action.MouseUp+=(sender,e)=>{if(e.Button==MouseButtons.Right&&headset!="")Release();};

  try{using(var k=Registry.CurrentUser.OpenSubKey(runKey))startup.Checked=k?.GetValue("InkoMix")!=null;}catch{}
  startup.Click+=(s,e)=>{try{using(var k=Registry.CurrentUser.CreateSubKey(runKey)){
   if(startup.Checked)k.SetValue("InkoMix","\""+Application.ExecutablePath+"\" /tray");else k.DeleteValue("InkoMix",false);
  }}catch(Exception ex){startup.Checked=!startup.Checked;Say(ex.Message);}};
  copy.Click+=(s,e)=>{try{Clipboard.SetText("Inko Mix 0.8 / "+Environment.OSVersion+"\r\n"+string.Join("\r\n",notes));Say(T("记录已复制"));}catch{Say(T("剪贴板忙，请重试"));}};

  quit.Click+=(s,e)=>{exit=true;Close();};
  RefreshLanguage();
  tray.Icon=Icon;tray.Text="Inko Mix";tray.ContextMenuStrip=menu;tray.Visible=true;
  tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)ShowPanel();};
  auto.CheckedChanged+=(s,e)=>{
   automatic=auto.Checked;paused=false;
   if(automatic&&!Remember()){auto.Checked=false;return;}
   Save();if(automatic&&link==null&&!busy)_=Connect(true);
   if(!automatic){retry=DateTime.MaxValue;awaitingOutput=false;if(busy)Stop(T("已取消"));}
  };

  Resize+=(s,e)=>{if(WindowState==FormWindowState.Minimized)Hide();};
  FormClosing+=(s,e)=>{if(!exit&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Fade(false);return;}
   exit=true;fade.Dispose();clock.Stop();SystemEvents.SessionSwitch-=Session;SystemEvents.PowerModeChanged-=Power;Stop("");Save();tray.Visible=false;tray.Dispose();tip.Dispose();phones.Dispose();};
  ResumeLayout(true);Shape();clock.Interval=1800;clock.Tick+=(s,e)=>Tick();clock.Start();
  Shown+=async(s,e)=>{
   SystemEvents.SessionSwitch+=Session;SystemEvents.PowerModeChanged+=Power;
   if(Environment.GetCommandLineArgs().Contains("/tray"))Hide();
   ReadOutput();await Scan();if(automatic&&!locked&&LocalConsole())await Connect(true);
  };
 }
 const string runKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 void ShowPanel(){
  var box=Screen.FromRectangle(Bounds).WorkingArea;
  Location=new Point(Math.Max(box.Left,Math.Min(box.Right-Width,Left)),Math.Max(box.Top,Math.Min(box.Bottom-Height,Top)));
  if(!Visible)Opacity=0;Show();Fade(true);WindowState=FormWindowState.Normal;Activate();SetForegroundWindow(Handle);ReadOutput();}
 void OpenSetting(string s){try{Process.Start("ms-settings:"+s);}catch(Exception ex){Say(ex.Message);}}
 void Say(string s){status.Text=s;Note(s);}
 void Note(string s){notes.Add(DateTime.Now.ToString("HH:mm:ss")+" "+s);if(notes.Count>60)notes.RemoveAt(0);}
 void LoadPrefs(){
  try{var a=File.ReadAllLines(file);if(a.Length<6)return;
   transparency=Motion.LoadTransparency(a);
   if(a.Length>6)Lang.English=a[6]=="en";trusted=a[0];headset=a[1];headName=a[2];automatic=a[3]=="1"&&trusted!=""&&headset!="";
   mix.mobile=Math.Max(0,Math.Min(100,int.Parse(a[4])));mix.pc=Math.Max(0,Math.Min(100,int.Parse(a[5])));
  }catch{}
 }
 void Save(){try{Directory.CreateDirectory(dir);File.WriteAllLines(file,new[]{trusted,headset,headName.Replace("\r"," ").Replace("\n"," "),automatic?"1":"0",mix.mobile.ToString(),mix.pc.ToString(),Lang.English?"en":"zh",transparency.ToString()});}catch{Note(T("偏好保存失败"));}}
 string ReadOutput(){
  try{string id=Audio.Output(out outputName);OutputTip();return id;}
  catch{outputName="";OutputTip();return "";}
 }
 bool Remember(){
  if(busy||refreshing)return false;
  var d=phones.SelectedItem as DeviceInformation;
  if(d==null){Say(T("请先选择已配对的手机"));return false;}
  string id=ReadOutput();if(id=="")return false;
  if(MessageBox.Show(this,T("手机   ")+d.Name+T("\n耳机   ")+outputName+T("\n\n请确认当前输出是你的蓝牙耳机。自动模式会在登录启动或本机解锁时请求连接，锁屏时释放。"),T("记住这组设备"),MessageBoxButtons.OKCancel)!=DialogResult.OK)return false;
  trusted=d.Id;headset=id;headName=outputName;tip.SetToolTip(action,T(action.Text+"手机音频")+"\n"+T("右键释放耳机"));Save();Say(T("已记住这组设备"));return true;
 }
 async Task AwaitOp(IAsyncInfo op,int token){
  var sw=Stopwatch.StartNew();
  while(op.Status==AsyncStatus.Started){
   if(token!=generation||sw.ElapsedMilliseconds>20000){try{op.Cancel();}catch{}if(token!=generation)throw new OperationCanceledException();throw new TimeoutException(T("蓝牙响应超时"));}
   await Task.Delay(150);
  }
  if(token!=generation)throw new OperationCanceledException();
  if(op.Status==AsyncStatus.Error)throw op.ErrorCode??new Exception(T("蓝牙接口错误"));
  if(op.Status==AsyncStatus.Canceled)throw new OperationCanceledException();
 }
 async Task Scan(){
  if(busy||link!=null||refreshing)return;
  refreshing=true;action.Enabled=phones.Enabled=false;
  try{var q=DeviceInformation.FindAllAsync(AudioPlaybackConnection.GetDeviceSelector());await AwaitOp(q,generation);
   var sources=q.GetResults().ToList();phones.Items.Clear();
   foreach(var d in sources)phones.Items.Add(d);
   phones.SelectedItem=sources.FirstOrDefault(x=>x.Id==trusted)??sources.FirstOrDefault(x=>x.Name.IndexOf("iphone",StringComparison.OrdinalIgnoreCase)>=0)??sources.FirstOrDefault();
   Say(sources.Count==0?T("未找到手机，请检查配对后刷新"):Mix.Short((phones.SelectedItem as DeviceInformation)?.Name));
  }catch(Exception e){if(!exit)Say(e.Message);}
  finally{refreshing=false;if(!exit)action.Enabled=phones.Enabled=true;}
 }
 void Stop(string msg){
  generation++;Restore();busy=false;tries=0;retry=DateTime.MaxValue;
  var l=link;link=null;try{l?.Dispose();}catch{}
  action.Text="连接";phones.Enabled=!refreshing;output="";
  if(msg!="")Say(msg);
 }
 async Task Connect(bool unattended){
  if(exit||locked||refreshing||busy||link!=null)return;
  var d=phones.SelectedItem as DeviceInformation;
  if(unattended&&(d==null||d.Id!=trusted)){Say(T("未发现已记住的手机，请刷新"));return;}if(d==null){Say(T("请先选择手机"));return;}
  if(!unattended){paused=false;if(automatic&&d.Id!=trusted){auto.Checked=false;}}
  if(unattended&&(paused||!automatic||!LocalConsole()))return;
  busy=true;phones.Enabled=false;action.Text="取消";int token=++generation;
  try{
   string id=ReadOutput();
   if(automatic&&id!=headset){
    awaitingOutput=true;
    Say(T("等待耳机成为默认输出…"));string goal=headset;
    bool ok=await Task.Run(()=>Audio.Switch(goal,true));
    if(token!=generation)return;
    for(int i=0;ok&&i<12&&id!=goal;i++){await Task.Delay(750);if(token!=generation)return;id=ReadOutput();}
    if(id!=goal)throw new Exception(T("请把 ")+headName+T(" 设为默认输出"));
   }
   if(id=="")throw new Exception(T("请检查默认输出"));
   output=id;awaitingOutput=false;
   Say(T("正在连接手机…"));link=AudioPlaybackConnection.TryCreateFromId(d.Id);
   if(link==null)throw new Exception(T("创建失败，请刷新"));
   var a=link.StartAsync();await AwaitOp(a,token);a.GetResults();
   var o=link.OpenAsync();await AwaitOp(o,token);var result=o.GetResults();
   if(result.Status!=AudioPlaybackConnectionOpenResultStatus.Success)throw new Exception(result.Status.ToString());
   if(ReadOutput()!=id)throw new Exception(T("输出已变化，请重新连接"));
   busy=false;action.Text="断开";Say(T("已连接，请播放手机音频"));Detect();
  }catch(Exception ex){if(token==generation){Stop(T("连接未完成 · ")+ex.Message);Note(ex.HResult.ToString("X"));}}
 }
 void Restore(){
  ClearTransport();if(output!=""&&mix.phone!="")try{Apply(true);}catch{}
  mutedHere.Clear();mix.Reset();mob.Enabled=pc.Enabled=false;
 }
 void Apply(bool restore=false){
  if(writing||mix.phone==""||output=="")return;
  writing=true;
  try{bool found=false;
   Audio.Visit(output,(r,v)=>{
    if(r.id==mix.phone)found=true;
    UpdateMute(r,v,restore);
    var target=mix.Change(r.id,r.level,r.active,r.system,restore);
    if(target.HasValue){Guid g=Guid.Empty;try{v.Set(target.Value,ref g);v.Get(out float actual);
     if(!restore){Note((r.id==mix.phone?T("手机"):T("电脑"))+" "+r.pid+T(" 目标 ")+Math.Round(target.Value*100)+T("% 读回 ")+Math.Round(actual*100)+"%");
     if(Math.Abs(actual-target.Value)>.015)status.Text=T("系统未接受音量变化，请复制诊断记录");}}catch(Exception ex){Note(T("音量写入失败 ")+ex.Message);status.Text=T("音量写入失败，请重新连接");}}
   });
   if(!found&&!restore&&mob.Mode!=1&&mob.Mode!=3){writing=false;Restore();tries=0;Say(T("正在识别手机音源"));}
  }catch(Exception e){Note(e.Message);}finally{writing=false;}
 }
 List<Audio.Row> Rows(){var rows=new List<Audio.Row>();Audio.Visit(output,(r,v)=>rows.Add(r),true);return rows;}
 void Bind(Audio.Row r){
  Restore();mix.phone=r.id;mob.Enabled=true;pc.Enabled=true;
  syncing=true;
  try{
   var group=Rows().Where(x=>x.id!=r.id&&!x.system&&x.active).ToList();
   mob.Value=Math.Min(mix.mobile,(int)Math.Round(r.level*100));
   pc.Value=group.Count==0?mix.pc:Math.Min(mix.pc,(int)Math.Round(group.Max(x=>x.level)*100));
  }finally{syncing=false;}
  Say(Mix.Short((phones.SelectedItem as DeviceInformation)?.Name??r.name));Apply();
 }
 void Detect(){
  try{
   var rows=Rows().Where(x=>!x.system).OrderByDescending(x=>x.active).ThenByDescending(x=>x.peak).ToList();
   var phone=phones.SelectedItem as DeviceInformation;
   string name=Mix.Short(phone?.Name);
   var sinks=rows.Where(x=>Mix.IsPhone(x.name)).ToList();
   var r=sinks.FirstOrDefault(x=>string.Equals(Mix.Short(x.name),name,StringComparison.OrdinalIgnoreCase));
   if(r==null&&sinks.Count==1&&phones.Items.Count==1)r=sinks[0];
   if(r==null&&sinks.Count==0&&tries>=3)r=rows.FirstOrDefault(x=>x.active&&string.Equals(Mix.Short(x.name),name,StringComparison.OrdinalIgnoreCase)&&!string.Equals(x.name,"Audio Session",StringComparison.OrdinalIgnoreCase));
   if(r!=null){Bind(r);return;}
   if(++tries==3)Say(T("请在手机播放音频"));
  }catch(Exception e){Note(e.Message);}
 }
 void Tick(){
  if(locked||busy||exit||refreshing)return;CheckFeedback();
  if(link==null){
   if(automatic&&!paused&&awaitingOutput&&++idleTicks%3==0&&ReadOutput()==headset){awaitingOutput=false;_=Resume();return;}
   if(DateTime.Now>=retry){retry=DateTime.MaxValue;_=Resume();}return;}
  try{
   if(Audio.Output(out _,false)!=output){Stop(T("输出变化，已停止接收"));awaitingOutput=automatic;return;}
   if(link.State==AudioPlaybackConnectionState.Closed){Stop(T("手机已断开"));return;}
   if(mix.phone!="")Apply();
   else if(tries<12||++idleTicks%4==0)Detect();
  }catch{Stop(T("设备已断开"));}
 }
 async Task Resume(){if(!automatic||paused||locked||busy||link!=null||!LocalConsole())return;await Scan();if(!exit)await Connect(true);}
 void Release(){
  paused=true;Stop(T("已释放手机音频"));
  if(headset==""){Say(T("请先开启自动切换"));return;}
  string target=headset;
  _=Task.Run(()=>{try{Audio.Switch(target,false);}catch{}});
 }
 void Session(object sender,SessionSwitchEventArgs e){
  if(exit||!IsHandleCreated)return;
  BeginInvoke((Action)(()=>{
   if(e.Reason==SessionSwitchReason.SessionLock||e.Reason==SessionSwitchReason.ConsoleDisconnect||e.Reason==SessionSwitchReason.RemoteConnect){
    locked=true;if(automatic&&!paused)Release();
   }else if(e.Reason==SessionSwitchReason.SessionUnlock||e.Reason==SessionSwitchReason.ConsoleConnect){
    locked=false;paused=false;if(automatic)retry=DateTime.Now.AddSeconds(2);
   }
  }));
 }
 void Power(object sender,PowerModeChangedEventArgs e){
  if(exit||!IsHandleCreated)return;
  BeginInvoke((Action)(()=>{if(!automatic||locked||paused)return;
   if(e.Mode==PowerModes.Suspend)Stop(T("电脑休眠"));
   if(e.Mode==PowerModes.Resume)retry=DateTime.Now.AddSeconds(4);
  }));
 }
}
