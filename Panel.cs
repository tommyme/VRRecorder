using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using BeatSaberMarkupLanguage.Attributes;
namespace VRRecorder {
public class RecHover:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler {
 internal Recorder owner;internal string hint;
 public void OnPointerEnter(PointerEventData e){if(owner)owner.Hover(this);}
 public void OnPointerExit(PointerEventData e){if(owner)owner.Unhover(this);}
 void OnDisable(){if(owner)owner.Unhover(this);}
}
public partial class Recorder {
 enum Page { Home,Manual,Director,Quality }
 Page page;
 [UIComponent("heading")] TMP_Text heading=null;
 readonly List<RecView> panels=new List<RecView>();
 static readonly string[] labels={"POV","Front","Back","Left","Right","Top","Director"};
 string tip,title;float tipUntil;
 Texture2D atlas; readonly Sprite[] glyphs=new Sprite[52];RecHover hot;
 class RecView{
  public TMP_Text header;public Button[] buttons;
  public TMP_Text[] captions=new TMP_Text[24];
  public Image[] art=new Image[24];public LayoutElement[] sizes=new LayoutElement[24];public GameObject[] rows=new GameObject[6];public RecHover[] hints=new RecHover[24];
 }
 void InitArt(){
  if(atlas)return;
  atlas=new Texture2D(2,2,TextureFormat.RGBA32,true);
  using(var s=typeof(Recorder).Assembly.GetManifestResourceStream("VRRecorder.controls.png"))
  using(var bytes=new System.IO.MemoryStream()){s.CopyTo(bytes);if(!atlas.LoadImage(bytes.ToArray(),true))throw new Exception("Icon atlas missing");}
  atlas.wrapMode=TextureWrapMode.Clamp;atlas.filterMode=FilterMode.Trilinear;
  atlas.mipMapBias=-.55f;
  for(int k=0;k<glyphs.Length;k++){
   var area=new Rect(k%6*96,atlas.height-(k/6+1)*96,96,96);
   glyphs[k]=Sprite.Create(atlas,area,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
  }
 }
 [UIAction("#post-parse")]public void Parsed(){
  try{
   var box=heading.transform.parent;
   while(box&&box.GetComponentsInChildren<Button>(true).Length<24)box=box.parent;
   if(!box)throw new Exception("Panel root not found");
   var buttons=box.GetComponentsInChildren<Button>(true);
   if(buttons.Length!=24)throw new Exception("Layout buttons="+buttons.Length);
   InitArt();
   var v=new RecView{header=heading,buttons=buttons};
   heading.enableWordWrapping=false;heading.enableAutoSizing=true;heading.fontSizeMin=2.1f;heading.fontSizeMax=3.7f;
   for(int i=0;i<24;i++){
    var b=buttons[i];if(i%4==0)v.rows[i/4]=b.transform.parent.gameObject;
    var txt=b.GetComponentInChildren<TMP_Text>(true);if(txt)txt.text="";
    v.sizes[i]=b.GetComponent<LayoutElement>()??b.gameObject.AddComponent<LayoutElement>();
    var g=new BeatSaberMarkupLanguage.Tags.ImageTag().CreateObject(b.transform);
    g.name="REC icon";
    g.GetComponent<LayoutElement>().ignoreLayout=true;
    var im=v.art[i]=g.GetComponent<Image>();im.raycastTarget=false;im.type=Image.Type.Simple;im.preserveAspect=true;
    var rt=im.rectTransform;rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,.5f);rt.anchoredPosition=Vector2.zero;
    var h=v.hints[i]=b.gameObject.AddComponent<RecHover>();h.owner=this;
   }
   panels.Add(v);RefreshPanel();Log("REC icon panel ready: "+buttons.Length);
  }catch(Exception e){Log(e.ToString());}
 }
 internal void Hover(RecHover h){hot=h;SetHeader();if(!seenHover){Log("Hover "+h.hint);seenHover=true;}}
 bool seenHover;
 internal void Unhover(RecHover h){if(hot==h){hot=null;SetHeader();}}
 void SetHeader(){
  string s=Time.unscaledTime<tipUntil?tip:hot&&hot.isActiveAndEnabled?hot.hint:title;
  foreach(var v in panels)if(v.header&&v.header.text!=s)v.header.text=s;
 }
 void Tip(string s){tip=s;tipUntil=Time.unscaledTime+1.8f;RefreshPanel();}
 string CurrentMode(){
  if(mode==0)return "Auto Cuts";
  if(files[mode-1]==OpeningID)return "Opening";
  string name=System.IO.Path.GetFileNameWithoutExtension(files[mode-1]);
  return name=="REC-Arc"?"Arc":name=="REC-Orbit"?"Orbit":name.Replace("<","").Replace(">","");
 }
 struct Tile{public Glyph glyph;public string hint;public int action;public float width;}
 readonly Tile[] tiles=new Tile[24];
 void Put(int i,int action,Glyph icon,string hint,float width=17){
  tiles[i]=new Tile{action=action,glyph=icon,hint=hint,width=width};
 }
 void TabletKey(int i,int action)=>Put(i,action,tablet?Glyph.Tab1:Glyph.Tab0,"Toggle Preview Tablet   /   "+(tablet?"On":"Off"));
 void SizeKey(int i,int action)=>Put(i,action,tabletWidth<.4f?Glyph.Size0:Glyph.Size1,tabletWidth<.4f?"Larger tablet":"Smaller tablet");
 void MarkerKey(int i,int action)=>Put(i,action,visible?Glyph.Cams1:Glyph.Cams0,visible?"Hide cameras":"Show cameras   /   Aim + right grip to grab");
 void Layout(){
  Array.Clear(tiles,0,tiles.Length);
  if(proc!=null){
   title=stopping?"Saving...":since<0?"Starting OBS...":Status;
   MarkerKey(0,0);Put(2,2,FeedOn?Glyph.Tab1:Glyph.Tab0,FeedOn?"Tablet   /   "+feedName:"Show recording on tablet",16);Put(1,1,Glyph.Stop,stopping?"Saving...":since<0?"Cancel recording":"Stop recording",36);return;
  }
  if(page==Page.Manual){
   title=labels[focus]+"   "+draft.fov.ToString("F0")+"°   /   "+(held?"Release to place":"Hold right grip to move");
   Put(0,1,Glyph.Zoom0,"Zoom out   /   Wider view");Put(1,0,Glyph.Zoom1,"Zoom in   /   Narrower view");
   Put(4,4,Glyph.Up,"Raise camera   /   3 cm");
   Put(8,18,Glyph.Left,"Slide left   /   3 cm");TabletKey(9,6);Put(10,19,Glyph.Right,"Slide right   /   3 cm");
   Put(12,5,Glyph.Down,"Lower camera   /   3 cm");
   Put(16,2,Glyph.Push0,"Move closer   /   3 cm");Put(17,3,Glyph.Push1,"Move back   /   3 cm");SizeKey(18,7);
   Put(20,9,Glyph.Close,"Cancel changes");Put(21,8,Glyph.Reset,"Reset this camera to default");
   Put(22,10,Glyph.Save,"Save camera");Put(23,11,Glyph.Use,"Save and select for recording");return;
  }
  if(page==Page.Director){
   title="Director   /   "+CurrentMode();
   Put(0,0,Glyph.Prev,"Previous motion");Put(1,2,preview==6?Glyph.Pause:Glyph.Play,preview==6?"Stop preview":"Preview Director");Put(2,1,Glyph.Next,"Next motion");
   Put(4,3,Glyph.Reload,"Reload motion scripts");TabletKey(5,6);SizeKey(6,7);
   Put(8,4,Glyph.Return,"Back without saving");Put(9,5,Glyph.Use,"Save motion and select Director");
   Put(10,8,songMarker?Glyph.Cams1:Glyph.Cams0,"Show Director in Song   /   "+(songMarker?"On":"Off"));return;
  }
  if(page==Page.Quality){
   title="Quality   /   "+Quality;
   for(int j=0;j<8;j++)Put(j/2*4+j%2,j,(Glyph)(14+j),"Set "+heights[j/2]+"p   /   "+(j%2==0?30:60)+" FPS",35);
   Put(16,8,Glyph.Return,"Back to REC");return;
  }
  title="REC   /   "+Selected().Length+" selected   /   "+(passive?"Tablet: "+lastTitle:"Preset "+(slot+1));
  for(int j=0;j<=6;j++){
   bool on=(mask&(1<<j))!=0;
   Put(2*j,j,(Glyph)(j*2+(on?1:0)),(on?"Deselect ":"Record ")+labels[j],23.5f);
   if(j<6)Put(2*j+1,12+j,Glyph.Edit,"Edit and preview "+labels[j],11);
  }
  Put(13,9,Glyph.Play,"Preview Director   /   Choose motion",11);
  Put(14,7,(Glyph)(14+q),"Recording quality   /   "+Quality,23.5f);
  Put(15,8,(Glyph)((int)Glyph.Slot1+slot),"Switch preset   /   "+(slot+1)+" of 3",11);
  MarkerKey(16,10);TabletKey(17,20);SizeKey(18,21);
  Put(20,11,Glyph.Rec,"Start recording   /   "+Selected().Length+" selected",36);
 }
 static readonly string[] videoLabels={"720 / 30","720 / 60","1080 / 30","1080 / 60","1440 / 30","1440 / 60","4K / 30","4K / 60"};
 static readonly Color selectedTint=new Color32(91,246,223,255);
 static TMP_Text NativeCaption(Button b,TMP_Text header){
  var g=new BeatSaberMarkupLanguage.Tags.TextTag().CreateObject(b.transform);
  g.name="REC native label";
  var l=g.GetComponent<LayoutElement>()??g.AddComponent<LayoutElement>();l.ignoreLayout=true;
  var text=g.GetComponent<TMP_Text>();text.raycastTarget=false;
  text.font=header.font;text.fontSharedMaterial=header.fontSharedMaterial;
  text.richText=false;text.enableWordWrapping=false;text.alignment=TextAlignmentOptions.Left;
  text.fontSize=3.55f;text.fontSizeMin=2.7f;text.fontSizeMax=3.55f;text.enableAutoSizing=true;
  var r=text.rectTransform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
  r.anchoredPosition=new Vector2(2.55f,.2f);
  return text;
 }
 void RefreshPanel(){
  if(panels.Count==0)return;
  Layout();
  for(int i=panels.Count-1;i>=0;i--){
   var v=panels[i];if(!v.header){panels.RemoveAt(i);continue;}
   for(int j=0;j<24;j++){
    var t=tiles[j];bool on=t.width>0;
    if(j%4==0&&v.rows[j/4].activeSelf!=on)v.rows[j/4].SetActive(on);
    if(v.buttons[j].gameObject.activeSelf!=on)v.buttons[j].gameObject.SetActive(on);
    if(!on)continue;
    v.hints[j].hint=t.hint;
    var l=v.sizes[j];l.minWidth=l.preferredWidth=t.width;l.flexibleWidth=0;
    var im=v.art[j];int k=(int)t.glyph;bool wide=k<22;
    if(im.sprite!=glyphs[k])im.sprite=glyphs[k];
    im.rectTransform.sizeDelta=wide?new Vector2(5.2f,5.2f):new Vector2(5.8f,5.8f);
    im.rectTransform.anchoredPosition=wide?new Vector2(-t.width*.5f+3.1f,.2f):Vector2.zero;
    var label=v.captions[j];
    if(wide){
     if(!label)label=v.captions[j]=NativeCaption(v.buttons[j],v.header);
     label.rectTransform.sizeDelta=new Vector2(t.width-6.9f,6.3f);
     label.color=k<14&&(k&1)!=0?selectedTint:Color.white;
     string name=k<14?labels[k/2]:videoLabels[k-14];
     if(label.text!=name)label.text=name;
    }
    if(label&&label.gameObject.activeSelf!=wide)label.gameObject.SetActive(wide);
   }
  }
  SetHeader();
 }
 void Go(Page next){hot=null;tipUntil=0;page=next;RefreshPanel();}
 int originalMode;Track originalTrack;
 void OpenManual(int i){
  if(proc!=null||playing||i<0||i>5)return;
  StopMonitor();if(preview!=0)return;
  focus=i;Edit();
  if(preview!=0)Go(Page.Manual);else Tip("Camera unavailable - check OBS");
 }
 void ClickTile(int j){
  if(tiles[j].width<=0||checking)return;
  int k=tiles[j].action;hot=null;
  if(k>=12&&k<18){OpenManual(k-12);return;}
  Press(k);
 }
 void DirectorPreview(){
  Demo();
  if(preview!=6)Tip(Message=="Recorder busy"?"Recorder busy":"Preview unavailable");
  else if(!tablet)Tip("Tablet off   /   Press A to show");
 }
 void Press(int i){
  try{
   tipUntil=0;
   if(proc!=null){if(i==0)ToggleMarkers();else if(i==1)Record();else if(i==2)SetTablet(!FeedOn);RefreshPanel();return;}
   switch(page){
    case Page.Home:
     if(i<7)Change(1<<i,0);else if(i==7)Go(Page.Quality);else if(i==8){
      StopMonitor();CycleSlot();
      if(lastView>=0){lastPose=shots[lastView];if(lastView==6){lastMotion=track;lastTitle=CurrentMode();}ResumeMonitor();}
     }
     else if(i==9){StopMonitor();originalMode=mode;originalTrack=track;Go(Page.Director);DirectorPreview();}
     else if(i==10)ToggleMarkers();else if(i==11)Record();
     else if(i==20)SetTablet(!tablet);else if(i==21)ResizeTablet();
     break;
    case Page.Quality:
     if(i!=8)Change(0,i-q);Go(Page.Home);break;
    case Page.Manual:
     if(i<2)Zoom(i==0?-2:2);
     else if(i<4)draft.pos+=draft.rot*Vector3.forward*(i==2?.03f:-.03f);
     else if(i<6)draft.pos+=Vector3.up*(i==4?.03f:-.03f);
     else if(i==6)SetTablet(!tablet);
     else if(i==7)ResizeTablet();
     else if(i==18||i==19)draft.pos+=draft.rot*Vector3.right*(i==18?-.03f:.03f);
     else if(i==8){ResetView();Tip("Reset draft - Save to keep");}
     else if(i==9){draft=shots[focus];KeepView();Go(Page.Home);Tip("Cancelled - unchanged");}
     else{Edit();if(preview!=0&&!passive){Tip("Save failed - try again");break;}
      if(i==11&&(mask&(1<<focus))==0)Change(1<<focus,0);
      Go(Page.Home);Tip(labels[focus]+(i==11?" saved and selected":" saved"));}
     if(preview!=0)draft.pos=Vector3.ClampMagnitude(draft.pos,focus==0?2:30);
     break;
    case Page.Director:
     if(i==8){ToggleSongMarker();break;}
     if(i==6){SetTablet(!tablet);break;}if(i==7){ResizeTablet();break;}
     if(i==2){if(preview==6){EndEdit();lastView=-1;lastMotion=null;}else DirectorPreview();break;}
     bool resume=preview==6;if(resume&&i!=4&&i!=5)EndEdit();
     if(i==4||i==5){
      if(i==5)SaveSlot();
      if(resume)KeepView();
      if(i==5){if((mask&64)==0)Change(64,0);}
      else{mode=originalMode;track=originalTrack;}
      Go(Page.Home);if(i==5)Tip("Director selected  /  "+CurrentMode());
     }else{if(i==3){Reload();originalMode=mode;originalTrack=track;}else ModeChange(i==0?-1:1);if(resume)DirectorPreview();}
     break;
   }
   RefreshPanel();Log("REC "+page+" key="+i+" preview="+preview+" pos="+draft.pos+" fov="+draft.fov);
  }catch(Exception e){Log(e.ToString());Tip("Action failed - check log");}
 }
 [UIAction("b0")]public void B0()=>ClickTile(0);
 [UIAction("b1")]public void B1()=>ClickTile(1);
 [UIAction("b2")]public void B2()=>ClickTile(2);
 [UIAction("b3")]public void B3()=>ClickTile(3);
 [UIAction("b4")]public void B4()=>ClickTile(4);
 [UIAction("b5")]public void B5()=>ClickTile(5);
 [UIAction("b6")]public void B6()=>ClickTile(6);
 [UIAction("b7")]public void B7()=>ClickTile(7);
 [UIAction("b8")]public void B8()=>ClickTile(8);
 [UIAction("b9")]public void B9()=>ClickTile(9);
 [UIAction("b10")]public void B10()=>ClickTile(10);
 [UIAction("b11")]public void B11()=>ClickTile(11);
 [UIAction("b12")]public void B12()=>ClickTile(12);
 [UIAction("b13")]public void B13()=>ClickTile(13);
 [UIAction("b14")]public void B14()=>ClickTile(14);
 [UIAction("b15")]public void B15()=>ClickTile(15);
 [UIAction("b16")]public void B16()=>ClickTile(16);
 [UIAction("b17")]public void B17()=>ClickTile(17);
 [UIAction("b18")]public void B18()=>ClickTile(18);
 [UIAction("b19")]public void B19()=>ClickTile(19);
 [UIAction("b20")]public void B20()=>ClickTile(20);
 [UIAction("b21")]public void B21()=>ClickTile(21);
 [UIAction("b22")]public void B22()=>ClickTile(22);
 [UIAction("b23")]public void B23()=>ClickTile(23);
}
}

