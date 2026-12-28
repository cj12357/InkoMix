using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Linq;
using System.Threading.Tasks;
using Windows.Media.Audio;
using Windows.Devices.Enumeration;
using Windows.Foundation;

class Audio {
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Devices {void Skip();void Default(int flow,int role,out Device dev);void Get([MarshalAs(UnmanagedType.LPWStr)]string id,out Device dev);}
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Device {void Activate(ref Guid id,int ctx,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object result);void Properties(int mode,out Store store);void Id([MarshalAs(UnmanagedType.LPWStr)]out string id);void State(out int state);}
 [StructLayout(LayoutKind.Sequential)] struct Key {public Guid g; public int n;}
 [StructLayout(LayoutKind.Explicit,Size=24)] struct Value {[FieldOffset(0)]public short type;[FieldOffset(8)]public IntPtr p;}
 [DllImport("ole32.dll")]static extern int PropVariantClear(ref Value v);
 [ComImport,Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Store {void A();void B();void Read(ref Key k,out Value v);}
 [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Manager {void A();void B();void List(out Sessions list);}
 [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Sessions {void Count(out int n);void At(int n,[MarshalAs(UnmanagedType.IUnknown)]out object obj);}
 [ComImport,Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Session {void State(out int state);void Name([MarshalAs(UnmanagedType.LPWStr)]out string name);void C();void D();void E();void F();void G();void H();void I();void J();void Id([MarshalAs(UnmanagedType.LPWStr)]out string id);void Pid(out int pid);[PreserveSig]int SystemSound();}
 [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 public interface Volume {void Set(float val,ref Guid context);void Get(out float val);void Mute(int state,ref Guid context);void Muted(out int state);}
 [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Meter {void Peak(out float val);}
 [ComImport,Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Topology {void Count(out int n);void At(int i,out Connector c);}
 [ComImport,Guid("9c2c4058-23f5-41de-877a-df3af236a09e"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Connector {void A();void B();void C();void D();void E();void F();void G();void DeviceId([MarshalAs(UnmanagedType.LPWStr)]out string id);}
 [StructLayout(LayoutKind.Sequential)]struct Request {public Guid set;public int id,flags;}
 [ComImport,Guid("28F54685-06FD-11D2-B27A-00A0C9223196"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface KS {void Property(ref Request data,int size,IntPtr p,int n,out int used);}
 static Devices New()=> (Devices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
 static T Use<T>(Device d){Guid g=typeof(T).GUID;d.Activate(ref g,23,IntPtr.Zero,out object o);return (T)o;}
 static void Free(object o){if(o!=null)Marshal.ReleaseComObject(o);}
 public static string Output(out string name,bool read=true){
  name="";var all=New();Device d=null;Store store=null;
  try{all.Default(0,1,out d);d.Id(out string id);
   if(read){d.Properties(0,out store);var k=new Key{g=new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),n=14};
    store.Read(ref k,out Value v);try{if(v.type==31)name=Marshal.PtrToStringUni(v.p);}finally{PropVariantClear(ref v);}}
   return id;
  }finally{Free(store);Free(d);Free(all);}
 }
 public static bool Switch(string id,bool connect){
  var all=New();Device d=null;Topology top=null;
  try{all.Get(id,out d);d.State(out int state);if((state==1)==connect)return true;
   top=Use<Topology>(d);top.Count(out int count);
   for(int i=0;i<count;i++){Connector c=null;Device filter=null;KS ks=null;
    try{top.At(i,out c);c.DeviceId(out string path);if(path.IndexOf("BTH",StringComparison.OrdinalIgnoreCase)<0)continue;
     all.Get(path,out filter);ks=Use<KS>(filter);
     var req=new Request{set=new Guid("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D"),id=connect?0:1,flags=1};
     ks.Property(ref req,24,IntPtr.Zero,0,out int used);return true;
    }catch(COMException){}finally{Free(ks);Free(filter);Free(c);}
   }return false;
  }finally{Free(top);Free(d);Free(all);}
 }
 public class Row {
  public string id,name; public int pid;public bool active,system; public float peak,level;
  public override string ToString()=> (peak>.001?"▶  ":active?"●  ":"○  ")+name+"   ·   "+Math.Round(level*100)+"%";
 }
 public static void Visit(string id,Action<Row,Volume> fn,bool detail=false){
  var all=New(); Device d=null; Manager m=null; Sessions ss=null;
  try{all.Get(id,out d);m=Use<Manager>(d);m.List(out ss);ss.Count(out int n);
   for(int i=0;i<n;i++){object o=null;
    try{ss.At(i,out o);var s=(Session)o;var v=(Volume)o;var row=new Row();
     s.State(out int state);if(state==2)continue;row.active=state==1;
     s.Id(out row.id);s.Pid(out row.pid);row.system=s.SystemSound()==0;v.Get(out row.level);
     if(detail){
      try{((Meter)o).Peak(out row.peak);}catch{}
      try{s.Name(out row.name);}catch{}
      if(row.system)row.name="系统声音";
      else if(string.IsNullOrEmpty(row.name)||row.name.StartsWith("@")){try{using(var p=Process.GetProcessById(row.pid))row.name=p.ProcessName;}catch{row.name="PID "+row.pid;}}
     }
     fn(row,v);
    }catch(COMException){}finally{Free(o);}
   }
  }finally{Free(ss);Free(m);Free(d);Free(all);}
 }
}
