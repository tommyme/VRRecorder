using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Text;
using System.Runtime.InteropServices;
using System.Collections.Generic;
class Director {
 delegate bool EnumProc(IntPtr h,IntPtr p);
 [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb,IntPtr arg);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
 [DllImport("user32.dll")] static extern int GetWindowText(IntPtr h,StringBuilder title,int max);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int msg,int w,int l);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int cmd);
 static Dictionary<string,Process> slots=new Dictionary<string,Process>();
 static void Windows(bool close){
  EnumWindows((h,p)=>{
   int id;GetWindowThreadProcessId(h,out id);
   if(slots.Any(s=>s.Value.Id==id&&!s.Value.HasExited&&(!close||File.Exists(s.Key+".done")||File.Exists(s.Key+".idle")))){
    var t=new StringBuilder(256); GetWindowText(h,t,256);
    if(t.ToString().StartsWith("OBS ")){if(close)PostMessage(h,16,0,0);else ShowWindowAsync(h,0);}
   }
   return true;
  },IntPtr.Zero);
 }
 static void Log(string s){File.AppendAllText("Director.log",DateTime.Now+" "+s+Environment.NewLine);}
 static bool Busy(string name){
  foreach(var p in Process.GetProcessesByName(name))try{
   if(p.MainModule.FileName.StartsWith(Directory.GetParent(Environment.CurrentDirectory).FullName+"\\",StringComparison.OrdinalIgnoreCase))return true;
  }catch{}
  return false;
 }
 static void Flag(string s){File.WriteAllText(s,"1");}
 static int Main(string[] a){
  Environment.CurrentDirectory=AppDomain.CurrentDomain.BaseDirectory;
  bool owner;
  using(var mutex=new Mutex(true,"Local\\BSVRRecord",out owner)){
   if(!owner)return 2;
   try{
    if(Busy("obs64")||Busy("obs-ffmpeg-mux")){Log("Recorder in use");return 2;}
    string id=Guid.Parse(a[0]).ToString("N");
    var game=Process.GetProcessById(int.Parse(a[1]));
    var keys=a[2].Split(',');
    string stamp=DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss")+"-"+id.Substring(0,4);
    Log(stamp+" "+string.Join(" ",a));
    File.Delete("start.flag");File.Delete("stop.flag");
    bool live=false,ok=true;
    try{
     foreach(string k in keys){
      if(!"Main Front Back Left Right Top Director".Split(' ').Contains(k))throw new ArgumentException();
      foreach(string ext in new[]{".ready",".live",".done",".idle"}) File.Delete(k+ext);
      string ini=File.ReadAllText(k+"/base.ini").Replace("CX=1920","CX="+int.Parse(a[3])).Replace("CY=1080","CY="+int.Parse(a[4])).Replace("FPSCommon=60","FPSCommon="+int.Parse(a[5])).Replace("%CCYY-%MM-%DD_%hh-%mm-%ss",stamp);
      File.WriteAllText(k+"/config/obs-studio/basic/profiles/Dual/basic.ini",ini);
      string dir=Path.GetFullPath(k+"/bin/64bit");
      slots[k]=Process.Start(new ProcessStartInfo(dir+"/obs64.exe","--portable --multi --disable-shutdown-check"){WorkingDirectory=dir,UseShellExecute=false,WindowStyle=ProcessWindowStyle.Hidden});
     }
     var clock=Stopwatch.StartNew();bool sent=false;
     while(!game.HasExited&&!File.Exists(id+".stop")){
      if(slots.Any(s=>s.Value.HasExited||File.Exists(s.Key+".done")))throw new Exception("Unexpected stop");
      if(!live){
       Windows(false);
       if(!sent&&keys.All(k=>File.Exists(k+".ready"))){Flag("start.flag");sent=true;Log("ready");}
       if(sent&&keys.All(k=>File.Exists(k+".live"))){
        live=true;Flag(id+".live");Log("live");game.Refresh();SetForegroundWindow(game.MainWindowHandle);
       }
       if(clock.Elapsed.TotalSeconds>25)throw new Exception("Timeout: "+string.Join(",",keys.Where(k=>!File.Exists(k+".live"))));
      }
      Thread.Sleep(live?250:100);
     }
    }catch(Exception e){Log(e.ToString());ok=false;}
    finally{
     Flag("stop.flag");
     for(int i=0;i<200;i++){
      if(slots.All(s=>s.Value.HasExited||File.Exists(s.Key+".done")||File.Exists(s.Key+".idle"))&&!Busy("obs-ffmpeg-mux"))break;
      Thread.Sleep(150);
     }
     Thread.Sleep(1600);
     if(!Busy("obs-ffmpeg-mux"))Windows(true);
     foreach(var s in slots){
      if(!s.Value.WaitForExit(3500)||!File.Exists(s.Key+".done"))ok=false;
      string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"Beat Saber",s.Key,s.Key+"-"+stamp+".mp4");
      if(!File.Exists(file)||new FileInfo(file).Length<4096)ok=false;
     }
     Log("finished "+ok);File.Delete(id+".live");File.Delete(id+".stop");
    }
    return ok&&live?0:1;
   }catch(Exception e){Log(e.ToString());return 1;}
  }
 }
}
