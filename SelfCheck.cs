using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using System.Reflection;
namespace VRRecorder {
public partial class Recorder {
 bool checking,ran;
 string testFile;
 void StartChecks(){
  if(ran||!Environment.GetCommandLineArgs().Contains("--rec-six-check"))return;
  ran=true;StartCoroutine(Check());
 }
 IEnumerator Check(){
  var wait=new WaitForSecondsRealtime(.2f);yield return new WaitForSecondsRealtime(4);
  foreach(var o in FindObjectsOfType<Button>()){
   var c=o.GetComponentInParent(Type.GetType("MainMenuViewController, Main"));
   if(c!=null&&ReferenceEquals(c.GetType().GetField("_soloButton",BindingFlags.NonPublic|BindingFlags.Instance)?.GetValue(c),o)){o.onClick.Invoke();break;}
  }
  yield return new WaitForSecondsRealtime(3);
  if(preview!=0||proc!=null||panels.Count==0)yield break;
  checking=true;
  bool oldTablet=tablet;float oldWidth=tabletWidth;var orig=(Shot[])shots.Clone();int prevMode=mode,prevFocus=focus;var origTrack=track;
  testFile=System.IO.Path.Combine(Data,"test-"+Guid.NewGuid().ToString("N")+".json");
  try{
   Log("Testing six cameras");
   if(FeedIndex(65,0)!=0||FeedIndex(65,2)!=6||FeedIndex(6,6)!=1||FeedIndex(64,6)!=6)Log("FAIL feed pick");else Log("PASS feed pick");
   int obsolete=panels.Count(v=>!v.header);RefreshPanel();Log("Live panels "+panels.Count+" disposed "+obsolete);
   if(panels.Count==0)Log("FAIL no panel");
   foreach(var v in panels){
    var caption=v.captions[12];
    if(!caption||caption.font!=v.header.font||caption.text!="Director")Log("FAIL font");
    else Log("PASS native font "+caption.font.name+" / "+caption.text);
   }
   var front=OpeningShot(0);var rear=OpeningShot(9);
   bool correct=front.pos.z>1&&OpeningShot(1).pos==front.pos&&rear.pos.z< -2&&rear.pos.x>2&&rear.pos==OpeningShot(350).pos&&rear.rot==OpeningShot(350).rot;
   for(int n=0;n<=8;n++){
    var pos=OpeningShot(1+n).pos;
    if(Mathf.Abs(Mathf.DeltaAngle(16.875f*n,Mathf.Atan2(pos.x,pos.z)*Mathf.Rad2Deg))>.01f)correct=false;
   }
   Log(correct?"PASS Opening 1 + 8s rear quarter, 135deg / hold 350s":"FAIL Opening");
   if(lastView>=0||preview!=0)Log("FAIL unexpected camera");
   var sample=new Shot(new Vector3(0,1,2),Quaternion.identity,60);
   var start=Vector3.up;
   var a=Drag(sample,start,Quaternion.identity,start,Quaternion.identity,true,0,false);
   var b=Drag(sample,start,Quaternion.identity,start+Vector3.forward,Quaternion.Euler(0,90,0),true,0,false);
   if(a.pos!=sample.pos||(b.pos-new Vector3(2,1,1)).magnitude>.0001f||Hit(Vector3.forward*2,Vector3.forward)!=2||!float.IsInfinity(Hit(Vector3.back,Vector3.forward)))Log("FAIL grab");
   else Log("PASS grab pivot, no snap and aim");
   Press(20);Press(20);Press(21);BuildPanel(tabletWidth);Press(21);BuildPanel(tabletWidth);
   if(!tablet||tabletWidth!=oldWidth||tiles[13].action!=9||tiles[17].action!=20)Log("FAIL icons");else Log("PASS tablet size and home toggles");
   Press(7);if(page!=Page.Quality||tiles[5].action!=3)Log("FAIL quality");Press(8);
   
   for(int i=0;i<=5;i++){
    OpenManual(i);
    for(int j=0;j<30&&(!driven||!driven.targetTexture);j++)yield return wait;
    yield return wait;
    if(!driven||preview==0){Log("FAIL "+keys[i]);break;}
    Vector3 oldPos=draft.pos;Press(18);Press(19);if(Vector3.Distance(oldPos,draft.pos)>.00001f)Log("FAIL arrows");
    if((driven.cullingMask&NoteMask)!=NoteMask)Log("FAIL layers "+keys[i]);
    float before=driven.fieldOfView;
    Press(1);Press(2);yield return wait;
    Log("TEST "+keys[i]+" tex="+driven.targetTexture?.width+"x"+driven.targetTexture?.height+" FOV="+before+"->"+driven.fieldOfView+" pos="+driven.transform.localPosition+" screen="+(screen?screen.shader.name:"none"));
    if(Mathf.Abs(driven.fieldOfView-draft.fov)>.05f)Log("FAIL zoom");
    Press(9);yield return wait;
    if(shots[i].fov!=orig[i].fov||shots[i].pos!=orig[i].pos||!passive||lastView!=i||draft.pos!=orig[i].pos){Log("FAIL cancel");break;}
    OpenManual(i);yield return wait;Press(0);Press(4);yield return wait;Press(10);
    if(!passive||lastView!=i){Log("FAIL save");break;}
    LoadSlot();Log("RELOAD "+keys[i]+" "+shots[i].fov+" "+shots[i].pos);
    yield return wait;
   }
   directorDraws=0;Press(9);
   for(int j=0;j<24&&(!driven||!driven.targetTexture);j++)yield return wait;
   if(preview!=6||!driven||!driven.targetTexture)Log("FAIL Director");
   else {
    yield return wait;var d=driven.transform.position;yield return new WaitForSecondsRealtime(1.25f);
    if((driven.cullingMask&NoteMask)!=NoteMask)Log("FAIL layers Director");else Log("PASS layers Director");
    Log("Director live "+driven.targetTexture.width+" delta="+Vector3.Distance(d,driven.transform.position)+" mode="+CurrentMode());
    if(directorDraws==0||Vector3.Distance(lastDirectorPos,driven.transform.position)>.10f)Log("FAIL director marker");
    else Log("PASS Director marker frames="+directorDraws+" at="+lastDirectorPos+" camera="+driven.transform.position);
    if(Motion==opening&&Environment.GetCommandLineArgs().Contains("--check-long-opening")){
     yield return new WaitForSecondsRealtime(8.25f);
     var end=OpeningShot(9);
     Log("Rear quarter check "+driven.transform.localPosition+" t="+Timeline().ToString("F2"));
     if((driven.transform.localPosition-end.pos).sqrMagnitude>.0001f||Quaternion.Angle(driven.transform.localRotation,end.rot)>.1f)Log("FAIL final pose");
     else Log("PASS final pose");
     yield return new WaitForSecondsRealtime(3);
    }
    bool flag=songMarker;Press(8);if(flag==songMarker)Log("FAIL marker toggle");Press(8);
    Press(4);
    if(!passive||lastView!=6||preview!=6||page!=Page.Home)Log("FAIL home carry");
    Press(20);if(preview!=0||saved.Count!=0||driven||tablet)Log("FAIL off");
    Press(20);yield return wait;
    if(!passive||preview!=6||!tablet||proc!=null)Log("FAIL resume");else Log("PASS carry and tablet off/on");
    StopMonitor();
   }
   if(page==Page.Director)Press(4);
  }finally{
   if(preview!=0)EndEdit();
   Array.Copy(orig,shots,7);mode=prevMode;focus=prevFocus;track=origTrack;
   File.Delete(testFile);File.Delete(testFile+".bak");File.Delete(testFile+".tmp");testFile=null;
   lastView=-1;lastMotion=null;lastTitle=null;tablet=oldTablet;tabletWidth=oldWidth;Go(Page.Home);checking=false;Log("Six checks finished");
  }
 }
}
}

