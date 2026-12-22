using System;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace VRRecorder {
public partial class Recorder {
 const string OpeningID="@Opening";
 bool passive,changedTablet;
 bool songMarker=true;
 static string MarkerPath=>System.IO.Path.Combine(Data,"director-marker.txt");
 void ReadMarker(){
  try{songMarker=!System.IO.File.Exists(MarkerPath)||System.IO.File.ReadAllText(MarkerPath).Trim()=="1";}catch(Exception e){Log(e.Message);}
 }
 void ToggleSongMarker(){
  bool value=!songMarker;
  if(!checking)Atomic(MarkerPath,value?"1":"0");
  songMarker=value;Tip("Director in song   /   "+(value?"On":"Off"));
  Log("Director marker preference "+value);
 }
 bool InGameMarker=>playing&&songMarker&&(Moving||(proc==null&&lastView==6));
 int bodyFrames;
 int lastView=-1,monitorFrames,samples;
 Track lastMotion;
 Shot lastPose;
 string lastTitle;
 float nextSample;
 Track Motion=>proc==null&&((preview==6&&passive)||(playing&&lastView==6))?lastMotion:track;
 void RememberView(){
  if(preview==0||passive)return;
  lastView=preview==7?0:preview;
  lastMotion=lastView==6?track:null;lastPose=draft;
  lastTitle=lastView==6?CurrentMode():labels[lastView];
 }
 void StopMonitor(){
  if(passive)ClosePreview("Monitor closed");
 }
 void ResumeMonitor(){
  if(preview!=0||proc!=null||lastView<0||!tablet)return;
  OpenPreview(lastView,true);
 }
 // Keep the same single scene preset across the transition. Never start OBS for preview.
 void KeepView(){
  if(preview==0)return;
  RememberView();passive=true;held=rayHeld=false;aimed=0;hideSince=0;
  if(!tablet)StopMonitor();
 }
 void StartSong(){
  playing=true;clock=null;nextSample=0;samples=monitorFrames=bodyFrames=0;
  if(preview!=0){
   bool directorEdit=page==Page.Director;
   KeepView();
   if(directorEdit){mode=originalMode;track=originalTrack;}
  }
  page=Page.Home;
  if(proc==null)ResumeMonitor();
  if(preview!=0||Moving||InGameMarker||proc!=null){
   recordingFeed=null;
   if(InGameMarker)Prepare();
   Release();origin=null;viewer=null;refresh=0;lastPov=false;
   lastA=true;seenTablet=false;hideSince=0;
   Log("Song camera "+(passive?lastTitle:proc!=null?"recording":"marker only")+" / preview="+preview+" recording="+(proc!=null)+" tablet="+tablet);
  }
 }
 void Loaded(Scene s,LoadSceneMode loadMode){
  refresh=0;findClock=0;
  if(s.name=="GameCore"){gameHandle=s.handle;StartSong();return;}
  if(s.name!="MainMenu")return;
  EndSong();
  StartCoroutine(Register());
 }
 int gameHandle;
 void Unloaded(Scene s){
  if(playing&&s.handle==gameHandle)EndSong();
 }
 void EndSong(){
  if(playing){
   playing=false;clock=null;page=Page.Home;refresh=0;findClock=0;
   if(changedTablet){SaveTablet();changedTablet=false;}
   if(passive||proc!=null){recordingFeed=null;Release();viewer=null;origin=null;epoch=Time.unscaledTime;seenTablet=false;lastA=true;}
   Log("Song ended / monitor="+lastTitle+" tablet="+tablet+" frames="+monitorFrames+" markerFrames="+bodyFrames);
   Go(Page.Home);
  }
 }
 // One second on the face, then eight seconds at constant angular speed to the rear quarter.
 static Shot OpeningShot(float time){
  float u=Mathf.Clamp01((time-1f)/8f);
  float yaw=Mathf.PI*.75f*u;
  float pull=1-(1-u)*(1-u);
  float radius=Mathf.Lerp(1.12f,3.12f,pull);
  Vector3 pos=new Vector3(Mathf.Sin(yaw)*radius,Mathf.Lerp(1.51f,1.76f,u)+.16f*Mathf.Sin(Mathf.PI*u),Mathf.Cos(yaw)*radius);
  Vector3 aim=new Vector3(0,Mathf.Lerp(1.40f,1.12f,pull),.75f*u);
  return new Shot(pos,Quaternion.LookRotation(aim-pos,Vector3.up),Mathf.Lerp(43,58,pull));
 }
 void MonitorSample(){
  if(!driven||!driven.targetTexture||samples>=9||Time.unscaledTime<nextSample)return;
  nextSample=Time.unscaledTime+1.5f;samples++;
  Log("Monitor "+driven.name+" "+driven.targetTexture.width+"x"+driven.targetTexture.height+" t="+(preview==6?Timeline():0).ToString("F2")+" position="+driven.transform.position+" frames="+monitorFrames+" head="+(viewer?viewer.name:"-"));
 }
}
}

