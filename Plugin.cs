using System;
using System.Linq;
using System.IO;
using System.ComponentModel;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using IPA;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.GameplaySetup;
using Newtonsoft.Json.Linq;
using Process=System.Diagnostics.Process;
namespace VRRecorder {
[Plugin(RuntimeOptions.SingleStartInit)] public class Entry {
 [OnStart] public void Start(){
  var go=new GameObject("VRRecorder");UnityEngine.Object.DontDestroyOnLoad(go);go.AddComponent<Recorder>();
 }
}
public partial class Recorder:MonoBehaviour,INotifyPropertyChanged {
 const string root=@"D:\games\BeatSaber-MultiCam\VR\";
 static readonly string[] keys={"Main","Front","Back","Left","Right","Top","Director"};
 static readonly int[] heights={720,1080,1440,2160};
 readonly Dictionary<ReeCamera.AbstractSceneConfig,ReeCamera.ScenePresetV1> saved=new Dictionary<ReeCamera.AbstractSceneConfig,ReeCamera.ScenePresetV1>();
 int mask=3,q=3; int H=>heights[q/2]; int W=>H*16/9; int F=>q%2==0?30:60;
 GameplaySetup registered;
 Process proc; string id; bool stopping; float since;
 public event PropertyChangedEventHandler PropertyChanged;
 void Notify(string name)=>PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(name));
 static void Log(string s)=>Debug.Log("[VRRecorder] "+s);
 [UIValue("status")] public string Status{get;private set;}="Ready";
 [UIValue("quality")] public string Quality=>H+"p  "+F+" FPS";
 [UIValue("action")] public string ActionText=>proc==null?"START REC":stopping?"Saving...":since<0?"Cancel":"STOP REC";
 string Label(int i)=>((mask&(1<<i))!=0?"[x] ":"[  ] ")+(i==0?"POV":keys[i]);
 [UIValue("Main")] public string Main=>Label(0); [UIAction("toggleMain")] public void ToggleMain()=>Change(1<<0,0);
 [UIValue("Front")] public string Front=>Label(1); [UIAction("toggleFront")] public void ToggleFront()=>Change(1<<1,0);
 [UIValue("Back")] public string Back=>Label(2); [UIAction("toggleBack")] public void ToggleBack()=>Change(1<<2,0);
 [UIValue("Left")] public string Left=>Label(3); [UIAction("toggleLeft")] public void ToggleLeft()=>Change(1<<3,0);
 [UIValue("Right")] public string Right=>Label(4); [UIAction("toggleRight")] public void ToggleRight()=>Change(1<<4,0);
 [UIValue("Top")] public string Top=>Label(5); [UIAction("toggleTop")] public void ToggleTop()=>Change(1<<5,0);
 [UIValue("Director")] public string Director=>Label(6); [UIAction("toggleDirector")] public void ToggleDirector()=>Change(64,0);
 [UIAction("prev")] public void Prev()=>Change(0,-1);
 [UIAction("next")] public void Next()=>Change(0,1);
 string[] Selected()=>keys.Where((k,i)=>(mask&(1<<i))!=0).ToArray();
 void Show(string s){Status=s;Notify(nameof(Status));Notify(nameof(ActionText));
  if(s.StartsWith("Saved"))Tip("Saved "+Selected().Length+" MP4");
  else if(s.StartsWith("Select at least"))Tip("Select at least one camera");
  else if(s.Contains("High GPU"))Tip("High GPU load");
  else if(s.Contains("busy"))Tip("Recorder busy");
  else if(s.Contains("failed")||s.Contains("Invalid")||s.Contains("log"))Tip("Check OBS / script");
  else RefreshPanel();
 }
 void Change(int bit,int delta){
  if(proc!=null)return;
  if(preview!=0&&!passive)ClosePreview("Preview closed");
  if(mask==bit){Show("Select at least one view");return;}
  mask^=bit;q=(q+delta+8)%8;
  foreach(var k in keys)Notify(k);Notify(nameof(Quality));
  var n=Selected().Length;
  Show(n+" selected"+(n*W*(long)H*F>300000000?"  |  High GPU load":""));
  if(visible&&n*W*(long)H*F<=300000000)MarkerStatus();
  try{File.WriteAllText(root+"selection.txt",mask+","+q);}catch(Exception e){Log(e.Message);}
 }
 void Awake(){

  try{var a=File.ReadAllText(root+"selection.txt").Split(',');int x=int.Parse(a[0]),y=int.Parse(a[1]);if(x>0&&x<128&&y>=0&&y<8){mask=x;q=y;}}catch{}
  try{InitShots();ReadStudio();}catch(Exception e){Log(e.ToString());}
  SceneManager.sceneLoaded+=Loaded;SceneManager.sceneUnloaded+=Unloaded; Log("Initialized");
 }

 IEnumerator Register(){
  yield return null;
  for(int i=0;i<15;i++){
   try{
    var setup=GameplaySetup.Instance;
    if(setup!=null){
     if(!ReferenceEquals(setup,registered)){
      setup.AddTab("REC","VRRecorder.Menu.bsml",this,MenuType.Solo);registered=setup;Log("Registered");StartChecks();

     }
     yield break;
    }
   }catch(Exception e){if(i==14)Log(e.ToString());}
   yield return new WaitForSecondsRealtime(.3f);
  }
 }
 // Beat Saber 1.40.8 spectator template masks out these gameplay layers.
 const int NoteMask=(1<<8)|(1<<9)|(1<<11)|(1<<16);
 Camera recordingFeed;
 string feedName;
 bool FeedOn=>proc!=null&&tablet&&feedName!=null;
 static int FeedIndex(int selected,int prior){
  if(prior>=0&&(selected&(1<<prior))!=0)return prior;
  if((selected&64)!=0)return 6;
  for(int i=0;i<7;i++)if((selected&(1<<i))!=0)return i;
  return -1;
 }
 void SelectFeed(){
  var index=FeedIndex(mask,lastView);
  feedName=index<0?null:"BS-"+keys[index];
  recordingFeed=null;seenTablet=false;lastA=true;refresh=0;
 }
 void Cameras(string[] views){
  JObject json=JObject.Parse(File.ReadAllText(root+"base.json"));
  var layouts=new JArray();
  foreach(string key in views){
   var l=json["Layouts"][key=="Main"?0:1].DeepClone();
   l["IsVisible"]=layouts.Count==0;
   var c=l["MainCamera"];var sp=c["SpoutSettings"];
   c["Name"]="BS-"+key;sp["ChannelName"]="BS-"+key;sp["Width"]=preview==0?W:960;sp["Height"]=preview==0?H:540;
   var filter=c["LayerFilter"]??throw new InvalidDataException("Missing camera filters");
   filter["Layer8"]=true; // Note
   filter["Layer9"]=true; // NoteDebris
   filter["Layer11"]=true; // Obstacle
   filter["Layer16"]=true; // CutEffectParticles
   ApplyPresetPose(key,c);
   layouts.Add(l);
  }
  json["Layouts"]=layouts;
  foreach(var scene in ReeCamera.MainPluginConfig.Instance.AllConfigs){
   if(!ReeCamera.ScenePresetV1.TryDeserialize(json,out var preset,out var error))throw new Exception(error);
   saved.Add(scene,new ReeCamera.ScenePresetV1(scene.CreatePreset().LayoutConfigs.ToArray()));
   scene.ApplyPreset(preset);
  }
 }
 void Restore(){
  Release();recordingFeed=null;feedName=null;
  foreach(var kv in saved)try{kv.Key.ApplyPreset(kv.Value);}catch(Exception e){Log(e.ToString());}
  saved.Clear();refresh=0;
 }
 [UIAction("record")] public void Record(){
  if(stopping)return;
  if(preview!=0)ClosePreview("Preview closed");
  if(proc!=null){
   try{File.WriteAllText(root+id+".stop","1");stopping=true;Show("Saving...");}
   catch(Exception e){Log(e.ToString());Show("Stop failed - retry");}
   return;
  }
  try{
   foreach(var obs in Process.GetProcessesByName("obs64")){
    using(obs)try{
     if(obs.MainModule.FileName.StartsWith(@"D:\games\BeatSaber-MultiCam\",StringComparison.OrdinalIgnoreCase)){Show("Recorder busy");return;}
    }catch{}
   }
   var views=Selected();id=Guid.NewGuid().ToString("N");since=-1;
   Log("Start "+string.Join(",",views)+" "+Quality);
   if((mask&64)!=0){try{ReadTrack();}catch(Exception e){Log(e.Message);Show("Invalid Director script");return;}}
   Prepare();epoch=Time.unscaledTime;Cameras(views);refresh=0;
   if(lastView>=0)SelectFeed();
   proc=Process.Start(new System.Diagnostics.ProcessStartInfo(root+"DirectorV2.exe",id+" "+Process.GetCurrentProcess().Id+" "+string.Join(",",views)+" "+W+" "+H+" "+F){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root});
   Show("Starting "+views.Length+" views...");StartCoroutine(Watch());
  }catch(Exception e){Restore();Log(e.ToString());Show("Start failed - check log");}
 }
 IEnumerator Watch(){
  var wait=new WaitForSecondsRealtime(.5f);
  while(!proc.HasExited){
   if(!stopping){
    if(since<0&&File.Exists(root+id+".live")){since=Time.realtimeSinceStartup;epoch=Time.unscaledTime;Log("LIVE");}
    if(since>=0&&SceneManager.GetActiveScene().name!="GameCore"){
     int sec=(int)(Time.realtimeSinceStartup-since);
     Show("REC   "+(sec/60).ToString("00")+":"+(sec%60).ToString("00"));
    }
   }
   yield return wait;
  }
  int code=proc.ExitCode;proc.Dispose();proc=null;stopping=false;Restore();if(!playing)ResumeMonitor();
  Show(code==0?"Saved  |  "+Selected().Length+" MP4":code==2?"Recorder busy":since<0?"No recording - check log":"Check files / Director.log");Log(Status);
 }
 void OnApplicationQuit(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneUnloaded-=Unloaded;if(changedTablet)SaveTablet();if(preview!=0)ClosePreview("Closing");if(proc!=null){try{File.WriteAllText(root+id+".stop","1");}catch{}Restore();}}
}
}

