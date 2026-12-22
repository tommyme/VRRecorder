using UnityEngine;
using UnityEngine.XR;
namespace VRRecorder {
public partial class Recorder {
 VRController rightController;
 int aimed;bool lastGrip,rayHeld;float dolly;
 bool PanelActive(){foreach(var t in panels)if(t.header&&t.header.isActiveAndEnabled)return true;return false;}
 void LocatePointer(){
  if(rightController&&rightController.isActiveAndEnabled)return;
  foreach(var c in FindObjectsOfType<VRController>())if(c.node==XRNode.RightHand&&c.isActiveAndEnabled){rightController=c;break;}
 }
 bool Pointer(out Vector3 p,out Quaternion r,out bool down){
  p=default;r=Quaternion.identity;down=false;
  var d=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
  if(!d.isValid||!d.TryGetFeatureValue(CommonUsages.gripButton,out down)||
     (d.TryGetFeatureValue(CommonUsages.isTracked,out bool valid)&&!valid))return false;
  if(rightController&&rightController.isActiveAndEnabled&&rightController.poseValid){
   p=rightController.position;r=rightController.rotation;return true;
  }
  if(!d.TryGetFeatureValue(CommonUsages.devicePosition,out p)||!d.TryGetFeatureValue(CommonUsages.deviceRotation,out r))return false;
  if(viewer&&viewer.transform.parent){var t=viewer.transform.parent;p=t.TransformPoint(p);r=t.rotation*r;}
  return true;
 }
 static float Hit(Vector3 delta,Vector3 forward){
  float d=Vector3.Dot(delta,forward);
  if(delta.sqrMagnitude<.20f*.20f)return 0;
  float radius=.16f+Mathf.Clamp(d*.025f,0,.18f);
  return d>0&&(delta-forward*d).sqrMagnitude<=radius*radius?d:float.PositiveInfinity;
 }
 int Aim(Vector3 p,Quaternion r,int only){
  int pick=0;float best=float.PositiveInfinity;
  for(int i=1;i<=5;i++){
   if(only!=0&&i!=only)continue;
   var s=only!=0?draft:shots[i];
   var pos=origin?origin.TransformPoint(s.pos):s.pos;
   float score=Mathf.Min(Hit(pos-p,r*Vector3.forward),Hit(pos+Vector3.up*.34f-p,r*Vector3.forward));
   if(score<best){best=score;pick=i;}
  }
  return pick;
 }
 void PickUp(){
  aimed=0;
  if(checking||playing||proc!=null||page!=Page.Home||!PanelActive())return;
  if(!Pointer(out var p,out var r,out bool down)){lastGrip=false;return;}
  aimed=Aim(p,r,0);
  if(down&&!lastGrip&&aimed!=0){
   int pick=aimed;OpenManual(pick);
   if(preview==pick)BeginDrag(p,r,true);
  }
  lastGrip=down;
 }
 void BeginDrag(Vector3 p,Quaternion r,bool grab){
  initial=draft;hand=p;wrist=r;held=true;rayHeld=grab;dolly=0;
  Log((grab?"Picked ":"Grip ")+labels[focus]+" "+draft.pos);RefreshPanel();
 }
 static Shot Drag(Shot start,Vector3 first,Quaternion startRot,Vector3 now,Quaternion rotation,bool rigid,float travel,bool pov){
  Quaternion turn=rotation*Quaternion.Inverse(startRot);
  var next=turn*start.rot;
  var pos=rigid?now+turn*(start.pos-first):start.pos+(now-first)*(pov?1:2.5f);
  return new Shot(Vector3.ClampMagnitude(pos+next*Vector3.forward*travel,pov?2:30),next,start.fov);
 }
 void Controls(){
  aimed=0;
  if(checking)return;
  bool ok=Pointer(out var p,out var r,out bool down);
  if(ok&&preview!=7&&!held)aimed=Aim(p,r,focus);
  if(!ok||!down){
   if(held){Log("Released "+draft.pos+" "+draft.rot.eulerAngles);held=false;rayHeld=false;RefreshPanel();}
   return;
  }
  if(!held)BeginDrag(p,r,aimed==focus&&preview!=7);
  Quaternion basis=Quaternion.Inverse(preview==7&&viewer?viewer.transform.rotation:origin?origin.rotation:Quaternion.identity);
  Vector3 offset=preview!=7&&origin?origin.position:Vector3.zero;
  var d=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
  if(d.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 axis)&&Mathf.Abs(axis.y)>.2f)
   dolly+=axis.y*1.5f*Mathf.Min(Time.unscaledDeltaTime,.05f);
  initial.fov=draft.fov;
  draft=Drag(initial,basis*(hand-offset),basis*wrist,basis*(p-offset),basis*r,rayHeld,dolly,preview==7);
 }
}
}
