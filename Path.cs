using System;
using System.IO;
using UnityEngine;
using Newtonsoft.Json.Linq;
namespace VRRecorder {
internal struct Shot {
 public Vector3 pos;public Quaternion rot;public float fov;
 public Shot(Vector3 p,Quaternion r,float f){pos=p;rot=r;fov=f;}
 public static Shot Mix(Shot a,Shot b,float t)=>new Shot(Vector3.LerpUnclamped(a.pos,b.pos,t),Quaternion.LerpUnclamped(a.rot,b.rot,t),Mathf.LerpUnclamped(a.fov,b.fov,t));
 public static Shot Auto(float time){
  // Eight-second takes, alternating a front arc, high rear, side dolly and low front.
  float phase=Mathf.Repeat(time,32);int section=(int)(phase/8);
  float t=(1-Mathf.Cos(Mathf.PI*(phase-section*8)/8))*.5f;
  float yaw=section==0?-38+76*t:section==1?152+56*t:section==2?108-61*t:34-54*t;
  float h=section==0?1.23f:section==1?2.48f-t*.95f:section==2?1.45f+t*.4f:.85f+.6f*t;
  float d=section==1?3.65f:3.2f-.58f*t;
  Vector3 p=Quaternion.Euler(0,yaw,0)*new Vector3(0,h,d);
  return new Shot(p,Quaternion.LookRotation(new Vector3(0,1.03f,0)-p),section==1?59:55);
 }
}
internal class Track {
 struct Frame {internal float start,duration;internal Shot target;internal bool ease;}
 Frame[] frames;float length;bool loop;internal bool sync;
 static JToken Get(JObject o,string key)=>o.GetValue(key,StringComparison.OrdinalIgnoreCase);
 static float Num(JObject o,string k,float fallback=0){
  var v=Get(o,k);if(v==null||v.Type==JTokenType.Null)return fallback;
  var f=(float)v;if(!(Mathf.Abs(f)<100000))throw new FormatException(k);return f;
 }
 static Vector3 Vec(JObject o,string k,Vector3 fallback){
  var v=Get(o,k);if(v==null)return fallback;
  var a=v as JObject;if(a==null)throw new FormatException(k);
  return new Vector3(Num(a,"x"),Num(a,"y"),Num(a,"z"));
 }
 internal static Track Load(string file){
  if(new FileInfo(file).Length>4194304)throw new FormatException("Script too large");
  var root=JObject.Parse(File.ReadAllText(file));var list=Get(root,"frames") as JArray;
  if(list==null||list.Count==0||list.Count>20000)throw new FormatException("Expected Camera2 frames");
  var track=new Track{loop=(bool?)Get(root,"loop")??true,sync=(bool?)Get(root,"syncToSong")??false,frames=new Frame[list.Count]};
  var prev=new Shot(new Vector3(0,1.05f,2.65f),Quaternion.Euler(2,180,0),54);
  for(int i=0;i<list.Count;i++){
   var item=(JObject)list[i];if(i==0&&Get(item,"position")==null)throw new FormatException("Missing position");
   var p=Vec(item,"position",prev.pos);
   var r=Get(item,"rotation")==null?prev.rot:Quaternion.Euler(Vec(item,"rotation",Vector3.zero));
   float f=Num(item,"FOV"),d=Num(item,"duration"),h=Num(item,"holdTime");
   if(d<0||h<0||f>=180)throw new FormatException("Time or FOV");
   var mode=((string)Get(item,"transition")??"Linear").ToLowerInvariant();
   if(mode!="linear"&&mode!="eased"&&mode!="0"&&mode!="1")throw new FormatException("Unsupported transition");
   prev=new Shot(p,r,f>0?f:prev.fov);
   track.frames[i]=new Frame{start=track.length,target=prev,duration=d,ease=mode=="eased"||mode=="1"};
   track.length+=d+h;
  }
  return track;
 }
 internal Shot Sample(float time){
  if(length<=0)return frames[frames.Length-1].target;
  time=Mathf.Max(time,0);
  if(time>length){if(!loop)return frames[frames.Length-1].target;time%=length;}
  int a=0,b=frames.Length;
  while(b-a>1){int m=(a+b)/2;if(frames[m].start<=time)a=m;else b=m;}
  var f=frames[a];if(f.duration==0||time-f.start>=f.duration)return f.target;
  float t=(time-f.start)/f.duration;
  if(f.ease){float u=1-t;t=t<.5f?4*t*t*t:1-4*u*u*u;}
  return Shot.Mix(a==0?new Shot(new Vector3(0,1.05f,2.65f),Quaternion.Euler(2,180,0),54):frames[a-1].target,f.target,t);
 }
}
}
