using System;
using System.IO;
using UnityEngine;
namespace VRRecorder {
public partial class Recorder {
 Mesh rim; float builtWidth;
 static string TabletFile=>Path.Combine(Data,"tablet.txt");
 void ReadTablet(){
  try{if(File.Exists(TabletFile)){
   string t=File.ReadAllText(TabletFile).Trim();
   tablet=!t.StartsWith("0");tabletWidth=t.EndsWith("L")?.48f:.34f;
  }}catch(Exception e){Log(e.Message);}
 }
 void SetTablet(bool on){
  tablet=on;
  if(proc!=null){
   if(on&&feedName==null)SelectFeed();
   if(!on)seenTablet=false;
   refresh=0;
  }
  else if(!on)StopMonitor();
  else if(playing||page==Page.Home||page==Page.Quality)ResumeMonitor();
  if(playing){changedTablet=true;Log("Song tablet "+on+" preview="+preview);return;}
  RefreshPanel();
  if(!checking)SaveTablet();
  if(proc!=null){Tip(on?"Tablet   /   "+feedName:"Tablet off");return;}
  if(page==Page.Home)Tip(!on?"Tablet off":lastView<0?"Tablet on   /   Pick a camera":"Tablet   /   "+lastTitle);
 }
 void SaveTablet(){
  try{Atomic(TabletFile,(tablet?"1":"0")+(tabletWidth>.4f?"L":"S"));}
  catch(Exception e){Log(e.Message);Tip("Tablet preference not saved");}

 }
 void ResizeTablet(){tabletWidth=tabletWidth<.4f?.48f:.34f;SetTablet(true);}
 // Project both outlines on the same plane. The material queue draws the rim first.
 static Mesh RoundPanel(float w,float h,float radius){
  const int steps=8,count=4*(steps+1);
  var v=new Vector3[count+1];var uv=new Vector2[count+1];var colors=new Color32[count+1];var idx=new int[count*3];
  uv[0]=new Vector2(.5f,.5f);colors[0]=Color.white;
  for(int k=0;k<count;k++){
   int side=k/(steps+1);
   float a=(side+(k%(steps+1))/(float)steps)*Mathf.PI*.5f;
   float x=(side==0||side==3?1:-1)*(w*.5f-radius)+Mathf.Cos(a)*radius;
   float y=(side<2?1:-1)*(h*.5f-radius)+Mathf.Sin(a)*radius;
   v[k+1]=new Vector3(x,y,0);uv[k+1]=new Vector2(.5f+x/w,.5f+y/h);colors[k+1]=Color.white;
   idx[k*3]=0;idx[k*3+1]=(k+1)%count+1;idx[k*3+2]=k+1;
  }
  var m=new Mesh{name="REC rounded panel",vertices=v,uv=uv,colors32=colors,triangles=idx};m.UploadMeshData(true);return m;
 }
 void BuildPanel(float width){
  if(quad&&rim&&builtWidth==width)return;
  if(quad)Destroy(quad);if(rim)Destroy(rim);
  builtWidth=width;float h=width*9/16;
  quad=RoundPanel(width,h,.006f);rim=RoundPanel(width+.006f,h+.006f,.009f);
  Log("Tablet panel "+width+" m / rim 3 mm");
 }
}
}

