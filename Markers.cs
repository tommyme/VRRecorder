using System.Collections;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using BeatSaberMarkupLanguage.Attributes;
using Newtonsoft.Json.Linq;
namespace VRRecorder {
public partial class Recorder {
 Material border;
 Mesh directorFrame;
 int directorDraws;
 Vector3 lastDirectorPos;
 static Material Rgb(int order){
  var shader=Shader.Find("UI/Default");
  Material mat=new Material(shader){renderQueue=order};
  if(!mat.HasProperty("_ColorMask"))Log("Missing ColorMask");
  mat.SetInt("_ColorMask",(int)ColorWriteMask.Red|(int)ColorWriteMask.Green|(int)ColorWriteMask.Blue);
  mat.color=Color.white;mat.mainTexture=Texture2D.whiteTexture;
  return mat;
 }
 bool visible;Camera viewer;Material ink;Transform origin;
 readonly Transform[] live=new Transform[7];
 readonly Mesh[] icons=new Mesh[7];readonly Material[] tags=new Material[7];Mesh tagQuad;
 readonly Vector3[] positions=new Vector3[7];
 readonly Quaternion[] turns=new Quaternion[7];
 float refresh;int layer;
 [UIValue("markers")] public string MarkerText=>visible?"Hide Cams":"Show Cams";
 [UIAction("showcams")] public void ToggleMarkers(){
  if(!visible){
   try{Prepare();Locate();}catch(Exception e){Log(e.ToString());Show("Preview unavailable");return;}
  }
  visible=!visible;Notify(nameof(MarkerText));
  if(proc==null)MarkerStatus();
  Log("Markers "+visible);
 }
 void MarkerStatus(){
  Show(!visible?"Ready":!viewer?"Waiting for headset":mask==1?"POV = headset":(mask&1)!=0?"Cams on  |  POV = headset":"Camera positions on");
 }
 static void FixedPose(string key,JToken camera){
  if(key=="Main"||key=="Front"||key=="Director")return;
  var move=camera["MovementConfig"];
  float x=key=="Left"?-2.8f:key=="Right"?2.8f:0;
  float y=key=="Top"?3.6f:1.25f,z=key=="Top"?-.3f:key=="Back"?-3:0;
  move["PositionOffset"]=new JObject{{"x",x},{"y",y},{"z",z}};
  move["RotationOffset"]=new JObject{{"x",key=="Top"?84f:4f},{"y",x<0?90f:x>0?-90f:0f},{"z",0f}};
  camera["CameraSettings"]["FieldOfView"]=58f;
 }
 static Vector3 V(JToken t)=>new Vector3((float)t["x"],(float)t["y"],(float)t["z"]);
 void InitShots(){
  var preset=JObject.Parse(System.IO.File.ReadAllText(root+"base.json"));
  for(int i=1;i<7;i++){
   var c=preset["Layouts"][1]["MainCamera"].DeepClone();FixedPose(keys[i],c);
   var move=c["MovementConfig"];
   positions[i]=V(move["PositionOffset"]);turns[i]=Quaternion.Euler(V(move["RotationOffset"]));
  }
 }
 Color32[] colors;readonly float[] iconFov=new float[7];
 void Prepare(){
  if(ink)return;
  var shader=Shader.Find("UI/Default")??Shader.Find("Sprites/Default");
  if(!shader)throw new Exception("No marker shader");
  var preset=JObject.Parse(System.IO.File.ReadAllText(root+"base.json"));
  colors=new Color32[]{default,new Color32(45,245,240,255),new Color32(255,178,58,255),new Color32(255,96,125,255),new Color32(89,177,255,255),new Color32(206,150,255,255),new Color32(135,255,114,255)};
  for(int i=1;i<7;i++){
   var c=preset["Layouts"][1]["MainCamera"].DeepClone();FixedPose(keys[i],c);
   var move=c["MovementConfig"];
   positions[i]=V(move["PositionOffset"]);turns[i]=Quaternion.Euler(V(move["RotationOffset"]));
   icons[i]=Shape.Icon(colors[i],iconFov[i]=(float)c["CameraSettings"]["FieldOfView"],i==6);
   if(i==6)directorFrame=Shape.Frame(colors[i]);

  }
  ink=Rgb(3990);border=Rgb(3994);border.color=new Color(.009f,.015f,.021f,1);
  tagQuad=new Mesh();
  tagQuad.vertices=new[]{new Vector3(-.34f,-.10f,0),new Vector3(-.34f,.10f,0),new Vector3(.34f,.10f,0),new Vector3(.34f,-.10f,0)};
  tagQuad.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
  tagQuad.colors=new[]{Color.white,Color.white,Color.white,Color.white};tagQuad.triangles=new[]{0,1,2,0,2,3};tagQuad.UploadMeshData(true);
  var texShader=shader;
  for(int i=1;i<=6;i++){
   var tex=new Texture2D(2,2,TextureFormat.RGBA32,true);
   using(var stream=typeof(Recorder).Assembly.GetManifestResourceStream("VRRecorder.tag"+i+".png"))
   using(var bytes=new System.IO.MemoryStream()){stream.CopyTo(bytes);tex.LoadImage(bytes.ToArray(),true);}
   tex.wrapMode=TextureWrapMode.Clamp;
   tags[i]=Rgb(3992);tags[i].mainTexture=tex;
  }
  Log("Labels "+texShader.name);
  if(ink.HasProperty("_Color"))ink.color=new Color(.45f,.45f,.45f,1);
  if(ink.HasProperty("_ZTest"))ink.SetInt("_ZTest",(int)CompareFunction.Always);
 }
 static bool Headset(Camera c)=>c&&c.isActiveAndEnabled&&c.stereoEnabled&&!c.targetTexture&&!c.GetComponentInParent<ReeCamera.MainCameraController>();
 void Locate(){
  LocatePointer();
  viewer=Camera.main;
  if(!Headset(viewer)){
   viewer=null;foreach(var c in Camera.allCameras)if(Headset(c)){viewer=c;break;}
  }
  layer=0;if(viewer)while(layer<31&&(viewer.cullingMask&(1<<layer))==0)layer++;
  Array.Clear(live,0,live.Length);origin=null;recordingFeed=null;
  foreach(var ctrl in FindObjectsOfType<ReeCamera.MainCameraController>()){
   if(ctrl.Config==null||!ctrl.Camera||!ctrl.CameraMovementController)continue;
   origin=ctrl.CameraMovementController.transform.parent;
   string n=ctrl.Config.NameOV.Value;
   if(proc!=null&&feedName==n)recordingFeed=ctrl.Camera;
   if(n=="BS-Main"&&preview==7)Attach(ctrl,0);
   for(int i=1;i<7;i++)if(n=="BS-"+keys[i]){live[i]=ctrl.Camera.transform;Attach(ctrl,i);}
  }
  refresh=Time.unscaledTime+2;
 }
 float hideSince;
 void LateUpdate(){
  if(tipUntil>0&&Time.unscaledTime>=tipUntil){tipUntil=0;RefreshPanel();}
  if(!checking&&(proc!=null||preview!=0||(lastView>=0&&(playing||PanelActive()))))PreviewInput();
  if(!passive&&preview!=0&&!checking){
   bool shown=false;foreach(var t in panels)if(t.header&&t.header.isActiveAndEnabled){shown=true;break;}
   if(shown)hideSince=0;
   else if(hideSince==0)hideSince=Time.unscaledTime;
   else if(Time.unscaledTime-hideSince>.4f){KeepView();if(page==Page.Director){mode=originalMode;track=originalTrack;}Go(Page.Home);hideSince=0;}
  }
  if(playing&&preview==0&&!Moving&&!InGameMarker&&!FeedOn)return;
  if(!visible&&preview==0&&!Moving&&!InGameMarker&&!FeedOn)return;
  bool needFeed=FeedOn&&(!recordingFeed||!viewer||!viewer.isActiveAndEnabled);
  if(Time.unscaledTime>=refresh&&(needFeed|| (playing?(!viewer||!viewer.isActiveAndEnabled||((preview!=0||Moving)&&(!driven||!mover))):(visible||(!driven&&Moving)||preview!=0)))){
   Locate();if((FeedOn&&!recordingFeed)||((!viewer||!driven||!mover)&&(Moving||preview!=0)))refresh=Time.unscaledTime+.35f;
  }
  if(!playing&&visible&&(preview==0||passive))PickUp();
  if(Moving||preview!=0)StudioFrame();
  if(playing&&passive)MonitorSample();
  if(!visible&&preview==0&&!InGameMarker&&!FeedOn)return;
  if(!viewer||!viewer.isActiveAndEnabled||!viewer.stereoEnabled||viewer.targetTexture)return;
  for(int i=playing?6:1;i<7;i++){
   if(playing){if(!InGameMarker)continue;}
   else if(preview>0&&!passive){if(preview!=i)continue;}
   else if(!visible||((proc!=null||i==6||playing)&&(mask&(1<<i))==0))continue;
   bool director=i==6&&(Moving||InGameMarker);
   var tr=director&&driven?driven.transform:(preview>0||proc!=null)?live[i]:null;
   Shot plan=preview==i?draft:shots[i];
   if(i==6&&(!director||!driven))plan=DirectorShot(director?Timeline():0);
   var pos=tr?tr.position:origin?origin.TransformPoint(plan.pos):plan.pos;
   var rot=tr?tr.rotation:origin?origin.rotation*plan.rot:plan.rot;
   float fov=director&&driven?driven.fieldOfView:plan.fov;
   if(i!=6&&icons[i]&&Mathf.Abs(iconFov[i]-fov)>.25f){
    Destroy(icons[i]);icons[i]=Shape.Icon(colors[i],fov);iconFov[i]=fov;
   }
   bool active=proc==null&&((aimed==i&&!held)||(held&&focus==i));
   Draw(icons[i],pos,rot,active?1.22f:1f);
   if(i==6){
    // Scale a cached frustum instead of rebuilding the mesh on animated zoom.
    float xy=Mathf.Tan(Mathf.Clamp(fov,1,179)*Mathf.Deg2Rad*.5f);
    Graphics.DrawMesh(directorFrame,Matrix4x4.TRS(pos,rot,new Vector3(xy,xy,1)),ink,layer,viewer,0,null,ShadowCastingMode.Off,false,null,LightProbeUsage.Off,null);
    if(checking&&preview==6){directorDraws++;lastDirectorPos=pos;}
    if(playing&&bodyFrames++==0)Log("Director marker on "+viewer.name+" at "+pos);
   }
   var label=pos+viewer.transform.up*.34f;
   float scale=Mathf.Clamp(Vector3.Distance(viewer.transform.position,pos)/2.7f,.45f,2f);
   Graphics.DrawMesh(tagQuad,Matrix4x4.TRS(label,viewer.transform.rotation,Vector3.one*scale),tags[i],layer,viewer,0,null,ShadowCastingMode.Off,false,null,LightProbeUsage.Off,null);
  }
  if(preview>0||FeedOn)Monitor();
 }
 void Draw(Mesh m,Vector3 p,Quaternion q,float scale){
  Graphics.DrawMesh(m,Matrix4x4.TRS(p,q,Vector3.one*scale),ink,layer,viewer,0,null,ShadowCastingMode.Off,false,null,LightProbeUsage.Off,null);
 }
 void OnDestroy(){
  if(directorFrame)Destroy(directorFrame);
  DropTexture();if(rim)Destroy(rim);if(atlas)Destroy(atlas);foreach(var sprite in glyphs)if(sprite)Destroy(sprite);if(border)Destroy(border);
  if(tagQuad)Destroy(tagQuad);if(ink)Destroy(ink);if(screen)Destroy(screen);if(quad)Destroy(quad);
  for(int i=1;i<7;i++){if(icons[i])Destroy(icons[i]);if(tags[i]){Destroy(tags[i].mainTexture);Destroy(tags[i]);}}
 }
 class Shape {
  readonly List<Vector3> v=new List<Vector3>();
  readonly List<Color32> colors=new List<Color32>();
  readonly List<int> triangles=new List<int>();
  void Box(Vector3 p,Vector3 size,Color32 color,Quaternion q){
   int k=v.Count;
   for(int j=0;j<8;j++){
    v.Add(p+q*new Vector3((j&1)==0?-size.x:size.x,(j&2)==0?-size.y:size.y,(j&4)==0?-size.z:size.z)*.5f);
    colors.Add(color);
   }
   foreach(int j in indices)triangles.Add(k+j);
  }
  static readonly int[] indices={0,2,3,0,3,1,4,5,7,4,7,6,0,4,6,0,6,2,1,3,7,1,7,5,2,6,7,2,7,3,0,1,5,0,5,4};
  void Line(Vector3 a,Vector3 b,Color32 c)=>Box((a+b)*.5f,new Vector3(.009f,.009f,(a-b).magnitude),c,Quaternion.LookRotation(b-a,Mathf.Abs((b-a).normalized.y)>.99f?Vector3.right:Vector3.up));
  Mesh Build(){var m=new Mesh();m.SetVertices(v);m.SetColors(colors);m.SetTriangles(triangles,0);m.UploadMeshData(true);return m;}
  static Color32 dark=new Color32(12,20,32,255);
  public static Mesh Icon(Color32 c,float fov,bool onlyBody=false){
   var s=new Shape();var q=Quaternion.identity;
   s.Box(new Vector3(0,0,-.09f),new Vector3(.24f,.15f,.12f),c,q);
   s.Box(new Vector3(0,0,-.016f),new Vector3(.13f,.118f,.038f),dark,q);
   s.Box(new Vector3(0,0,.006f),new Vector3(.085f,.085f,.009f),Color.white,q);
   s.Box(new Vector3(-.05f,.093f,-.1f),new Vector3(.09f,.04f,.07f),c,q);
   if(!onlyBody)AddFrame(s,c,fov);
   return s.Build();
  }
  public static Mesh Frame(Color32 c){var s=new Shape();AddFrame(s,c,90);return s.Build();}
  static void AddFrame(Shape s,Color32 c,float fov){
   float y=.32f*Mathf.Tan(fov*Mathf.Deg2Rad*.5f),x=y*16/9;
   Vector3[] frame={new Vector3(-x,-y,.32f),new Vector3(x,-y,.32f),new Vector3(x,y,.32f),new Vector3(-x,y,.32f)};
   for(int j=0;j<4;j++){s.Line(frame[j]*.26f,frame[j],c);s.Line(frame[j],frame[(j+1)%4],c);}
  }
 }
}
}

