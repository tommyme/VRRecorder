using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using BeatSaberMarkupLanguage.Attributes;
using Newtonsoft.Json.Linq;
namespace VRRecorder {
public partial class Recorder {
 static string Data=>System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"UserData","VRRecorder");
 static string Scripts=>System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"UserData","Camera2","MovementScripts");
 readonly Shot[] baseline=new Shot[7],shots=new Shot[7];
 bool playing;
 int slot,focus=1,mode,preview;bool held;
 Shot draft,initial;Vector3 hand;Quaternion wrist;
 static readonly Track opening=new Track{sync=true};
 string[] files=Array.Empty<string>();Track track;
 float epoch,nextUI,findClock;AudioTimeSyncController clock;
 Camera driven;ReeCamera.CameraMovementController mover;
 Material screen;Mesh quad;
 RenderTexture rgb;
 void DropTexture(){
  if(rgb){rgb.Release();Destroy(rgb);rgb=null;}
 }
 bool Moving=>preview==6||(preview==0&&proc!=null&&(mask&64)!=0);
 string FileName=>testFile??System.IO.Path.Combine(Data,"preset-"+(slot+1)+".json");
 [UIValue("message")]public string Message{get;private set;}="Choose camera, then Edit";
 [UIValue("slot")]public string Slot=>"Preset "+(slot+1);
 [UIValue("subject")]public string Subject=>keys[focus]+"   >";
 [UIValue("angle")]public string Angle=>(preview>0&&preview!=6?draft:shots[focus]).fov.ToString("F0")+" deg";
 [UIValue("edit")]public string EditLabel=>preview>0&&preview!=6?"Save":"Edit";
 [UIValue("end")]public string EndLabel=>preview>0?"Cancel":"Reload";
 [UIValue("demo")]public string DemoLabel=>preview==6?"Stop":"Preview";
 [UIValue("mode")]public string Mode{
  get{string s=mode==0?"Auto cuts":System.IO.Path.GetFileNameWithoutExtension(files[mode-1]);return "Director   /   "+(s.Length>21?s.Substring(0,20)+"...":s);}
 }
 void Info(string msg){
  Message=msg;
  foreach(string n in new[]{"Message","Slot","Subject","Angle","EditLabel","EndLabel","DemoLabel","Mode"})Notify(n);
 }
 void ReadStudio(){
  baseline[0]=shots[0]=new Shot(Vector3.zero,Quaternion.identity,90);
  for(int i=1;i<7;i++)baseline[i]=shots[i]=new Shot(positions[i],turns[i],i==1?54:58);
  try{
   Directory.CreateDirectory(Data);Directory.CreateDirectory(Scripts);ReadTablet();ReadMarker();
   var f=System.IO.Path.Combine(Data,"active.txt");
   if(File.Exists(f)&&int.TryParse(File.ReadAllText(f),out int v)&&v>=0&&v<3)slot=v;
   LoadSlot();
  }catch(Exception e){Log(e.Message);Info("Preset read error");}
 }
 static JObject JsonVec(Vector3 v)=>new JObject{{"x",v.x},{"y",v.y},{"z",v.z}};
 static void Atomic(string f,string data){
  File.WriteAllText(f+".tmp",data);
  if(File.Exists(f))File.Replace(f+".tmp",f,f+".bak");else File.Move(f+".tmp",f);
 }
 void LoadSlot(){
  files=new[]{OpeningID}.Concat(Directory.GetFiles(Scripts,"*.json").OrderBy(x=>x,StringComparer.OrdinalIgnoreCase)).ToArray();
  Array.Copy(baseline,shots,7);mode=1;track=opening;
  if(File.Exists(FileName)){
   var obj=JObject.Parse(File.ReadAllText(FileName));
   for(int i=0;i<=5;i++){
    var t=obj[keys[i]];if(t==null)continue;
    var s=new Shot(V(t["pos"]),Quaternion.Euler(V(t["rot"])),(float)t["fov"]);
    if(s.pos.sqrMagnitude<=2500&&s.fov>=20&&s.fov<=120&&Quaternion.Dot(s.rot,s.rot)>.9f)shots[i]=s;
   }
   string name=(string)obj["director"];
   mode=Array.FindIndex(files,x=>System.IO.Path.GetFileName(x)==name)+1;
  }
  if(mode!=0)try{ReadTrack();}catch(Exception e){Log(e.Message);mode=0;}
  Info("Preset loaded   |   "+(files.Length-1)+" scripts");
 }
 void SaveSlot(){

  var obj=new JObject{{"director",mode==0?"":System.IO.Path.GetFileName(files[mode-1])}};
  for(int i=0;i<=5;i++)obj[keys[i]]=new JObject{{"pos",JsonVec(shots[i].pos)},{"rot",JsonVec(shots[i].rot.eulerAngles)},{"fov",shots[i].fov}};
  Atomic(FileName,obj.ToString());
 }
 bool Free(){
  if(proc!=null){Info("Stop REC before editing");return false;}
  if(preview!=0){Info("Save or cancel preview first");return false;}
  return true;
 }
 [UIAction("slot")]public void CycleSlot(){
  if(!Free())return;
  int old=slot;
  try{slot=(slot+1)%3;LoadSlot();Atomic(System.IO.Path.Combine(Data,"active.txt"),slot.ToString());}
  catch(Exception e){Log(e.Message);slot=old;Reload();}
 }
 [UIAction("subject")]public void CycleFocus(){if(Free()){focus=focus%5+1;Info("Edit "+keys[focus]+" camera");}}
 void Reload(){try{LoadSlot();}catch(Exception e){Log(e.Message);Info("Preset read error");}}
 [UIAction("end")]public void EndEdit(){if(preview!=0)ClosePreview("Preview closed");else if(Free())Reload();}
 [UIAction("reset")]public void ResetView(){
  if(preview==0||preview==6){Info("Edit a camera first");return;}
  draft=baseline[focus];held=false;Info("Default pose   |   Save to keep");
 }
 [UIAction("narrow")]public void Narrow()=>Zoom(-5);
 [UIAction("wide")]public void Wide()=>Zoom(5);
 void Zoom(int delta){
  if(preview==0||preview==6){Info("Edit a camera first");return;}
  draft.fov=Mathf.Clamp(draft.fov+delta,20,120);Notify(nameof(Angle));
 }
 [UIAction("edit")]public void Edit(){
  if(preview>0&&preview!=6){
   Shot old=shots[focus];
   try{shots[focus]=draft;SaveSlot();KeepView();}
   catch(Exception e){shots[focus]=old;Log(e.Message);Info("Save failed");}return;
  }
  if(Free())OpenPreview(focus);
 }
 [UIAction("demo")]public void Demo(){if(preview==6)ClosePreview("Preview closed");else if(Free())OpenPreview(6);}
 [UIAction("older")]public void Older()=>ModeChange(-1);
 [UIAction("newer")]public void Newer()=>ModeChange(1);
 void ModeChange(int delta){
  if(!Free())return;
  int old=mode;
  var prior=track;
  for(int step=0;step<=files.Length;step++){
   mode=(mode+delta+files.Length+1)%(files.Length+1);
   try{ReadTrack();}catch(Exception e){Log("Skipped "+files[mode-1]+" "+e.Message);continue;}
   try{Info(mode==old?"No other valid tracks":"Use REC > Director to record");}
   catch(Exception e){Log(e.Message);mode=old;track=prior;Info("Could not save mode");}
   return;
  }
 }
 void ReadTrack(){track=mode==0?null:files[mode-1]==OpeningID?opening:Track.Load(files[mode-1]);}
 void OpenPreview(int index,bool resume=false){
  try{
   if(index==6&&!resume)ReadTrack();
   if(System.Diagnostics.Process.GetProcessesByName("obs64").Any(x=>{using(x){try{return x.MainModule.FileName.StartsWith(@"D:\games\BeatSaber-MultiCam\",StringComparison.OrdinalIgnoreCase);}catch{return false;}}})){Info("Recorder busy");return;}
   Prepare();passive=resume;draft=resume?lastPose:shots[index];preview=index==0?7:index;held=false;lastA=true;seenTablet=false;lastPov=false;
   Cameras(new[]{keys[index]});refresh=0;epoch=Time.unscaledTime;RememberView();
   Info(index==6?"Director preview   |   No REC":"Right grip: move + rotate");
  }catch(Exception e){Log(e.ToString());ClosePreview("Preview failed - check log");}
 }
 void ClosePreview(string msg){passive=false;preview=0;held=false;rayHeld=false;Restore();Info(msg);}
 void Release(){
  if(mover)mover.enabled=true;
  mover=null;driven=null;
  if(screen)screen.mainTexture=null;DropTexture();
 }
 void ApplyPresetPose(string key,JToken c){
  int i=Array.IndexOf(keys,key);if(i<0)return;
  Shot s=i==6?DirectorShot(0):preview>0?draft:shots[i];
  var m=c["MovementConfig"];
  m["PositionOffset"]=JsonVec(s.pos);m["RotationOffset"]=JsonVec(s.rot.eulerAngles);
  c["CameraSettings"]["FieldOfView"]=s.fov;
 }
 Shot DirectorShot(float time){
  var motion=Motion;
  if(motion==opening)return OpeningShot(time);
  return motion==null?Shot.Auto(time):motion.Sample(time);
 }
 float Timeline(){
  float t=Time.unscaledTime-epoch;
  var motion=Motion;
  if(!playing)return preview!=0||motion==null||!motion.sync?t:0;
  if(motion!=null&&!motion.sync&&preview==0)return t;
  if(!clock&&Time.unscaledTime>=findClock){
   clock=FindObjectOfType<AudioTimeSyncController>();findClock=Time.unscaledTime+1;
  }
  if(clock&&clock.isReady)return Mathf.Max(0,clock.songTime);
  return 0;
 }
 void Attach(ReeCamera.MainCameraController ctrl,int i){
  if(i!=(preview==7?0:preview>0?preview:6)||(!Moving&&preview==0)||driven==ctrl.Camera)return;
  Release();mover=ctrl.CameraMovementController;driven=ctrl.Camera;if(preview!=7)mover.enabled=false;lastPov=false;
  Log("Controlled "+keys[i]+" | "+driven.name+" | "+mover.name);
 }
 void StudioFrame(){
  if(!driven||!mover)return;
  
  if(!passive&&preview>0&&preview!=6)Controls();
  var s=Moving?DirectorShot(Timeline()):draft;
  if(preview==7){
   if(!lastPov||prior.pos!=s.pos||prior.rot!=s.rot){
    var field=mover.Config.MovementConfigOV;
    var cfg=field.Value;cfg.PositionOffset=s.pos;cfg.RotationOffset=s.rot.eulerAngles;
    field.SetValue(cfg,this);prior=s;lastPov=true;
   }
  }else mover.transform.SetLocalPositionAndRotation(s.pos,s.rot);
  if(Mathf.Abs(driven.fieldOfView-s.fov)>.001f){driven.fieldOfView=s.fov;driven.ResetProjectionMatrix();}
  if(!passive&&preview>0&&Time.unscaledTime>=nextUI){
   nextUI=Time.unscaledTime+.25f;
   if(preview!=6&&shownFov!=Mathf.RoundToInt(s.fov)){shownFov=Mathf.RoundToInt(s.fov);RefreshPanel();}
   Message=preview==6?"Director preview   |   No REC":held?"Stick Y: dolly   |   Release to set":"Right grip: move + rotate";
   Notify(nameof(Message));
  }
 }
 void Screen(Vector3 pos,Quaternion rot,float width,Texture texture){
  if(!texture)return;
  if(!screen)screen=Rgb(3995);
  BuildPanel(width);
  // The game uses alpha for bloom, not opacity. Copy RGB on GPU without the glow channel.
  int tw=Mathf.Min(960,texture.width),th=Mathf.Min(540,texture.height);
  if(!rgb||rgb.width!=tw||rgb.height!=th){
   DropTexture();
   var fmt=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float)?RenderTextureFormat.RGB111110Float:RenderTextureFormat.RGB565;
   rgb=new RenderTexture(tw,th,0,fmt,RenderTextureReadWrite.Linear){name="REC Tablet RGB",wrapMode=TextureWrapMode.Clamp};
   rgb.Create();screen.mainTexture=rgb;Log("Tablet RGB "+rgb.graphicsFormat);
  }
  var active=RenderTexture.active;
  try{Graphics.Blit(texture,rgb);}finally{RenderTexture.active=active;}
  Graphics.DrawMesh(rim,Matrix4x4.TRS(pos,rot,Vector3.one),border,layer,viewer,0,null,ShadowCastingMode.Off,false,null,LightProbeUsage.Off,null);
  Graphics.DrawMesh(quad,Matrix4x4.TRS(pos,rot,Vector3.one),screen,layer,viewer,0,null,ShadowCastingMode.Off,false,null,LightProbeUsage.Off,null);
 }
 bool tablet=true,lastA,lastPov,seenTablet;
 int shownFov;Shot prior;float tabletWidth=.34f;
 void PreviewInput(){
  var right=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
  bool now=right.isValid&&right.TryGetFeatureValue(CommonUsages.primaryButton,out var state)&&state;
  if(now&&!lastA){SetTablet(proc!=null?!FeedOn:!tablet);}
  lastA=now;
  if(!passive&&preview!=0&&preview!=6&&right.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 axis)&&Mathf.Abs(axis.x)>.25f)
   draft.fov=Mathf.Clamp(draft.fov+axis.x*35*Mathf.Min(.05f,Time.unscaledDeltaTime),20,120);
 }
 void Monitor(){
  var source=proc!=null?recordingFeed:driven;
  if(!tablet||!source||!viewer||!source.targetTexture)return;
  var left=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
  if(!left.isValid||!left.TryGetFeatureValue(CommonUsages.isTracked,out bool valid)||!valid||
    !left.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 local))return;
  var h=viewer.transform;
  Vector3 grip=h.parent?h.parent.TransformPoint(local):local;
  var d=grip-h.position;
  if(d.sqrMagnitude<.035f||d.sqrMagnitude>4)return;
  var up=Vector3.ProjectOnPlane(Vector3.up,d);
  if(up.sqrMagnitude<.0025f)up=Vector3.ProjectOnPlane(h.up,d);
  Vector3 p=grip+up.normalized*(tabletWidth*.28125f+.048f);
  Vector3 forward=p-h.position;
  if(forward.sqrMagnitude<.035f)return;
  var rot=Quaternion.LookRotation(forward,Mathf.Abs(forward.normalized.y)>.995f?h.up:Vector3.up);
  if(!seenTablet){Log("Tablet live "+source.name+" "+source.targetTexture.width+"x"+source.targetTexture.height+" recording="+(proc!=null)+" gameplayLayers="+((source.cullingMask&NoteMask)==NoteMask));seenTablet=true;}
  Screen(p,rot,tabletWidth,source.targetTexture);
  if(playing)monitorFrames++;
 }
}
}

