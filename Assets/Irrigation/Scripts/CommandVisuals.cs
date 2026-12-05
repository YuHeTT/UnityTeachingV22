using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Irrigation {
 public partial class PrototypeUI {
  List<GameObject> menuHidden=new List<GameObject>();Vector3 menuCameraPosition;Quaternion menuCameraRotation;float menuCameraFov;bool menuCameraOrtho;bool commandMenuScene;RectTransform commandOverlay;float commandAt;Vector3[] groundMission,airMission;MissionRouteGraphic missionGraphic;
  void HideWorkbenchForMenu(){if(commandMenuScene)return;commandMenuScene=true;menuCameraPosition=cam.transform.position;menuCameraRotation=cam.transform.rotation;menuCameraSize=cam.orthographicSize;menuCameraFov=cam.fieldOfView;menuCameraOrtho=cam.orthographic;FrameWelcomeScene();menuHidden.Clear();foreach(Transform child in root){if(child==body||child==menuLayer||child==assistantLayer||child==guideLayer||child==experienceLayer||child==overlay||child==commandOverlay)continue;if(child.gameObject.activeSelf){menuHidden.Add(child.gameObject);child.gameObject.SetActive(false);}}if(mapLabels.gameObject.activeSelf){menuHidden.Add(mapLabels.gameObject);mapLabels.gameObject.SetActive(false);}}
  void RestoreWorkbenchFromMenu(){if(!commandMenuScene)return;commandMenuScene=false;foreach(var g in menuHidden)if(g)g.SetActive(true);menuHidden.Clear();cam.transform.position=menuCameraPosition;cam.transform.rotation=menuCameraRotation;cam.orthographicSize=menuCameraSize;cam.fieldOfView=menuCameraFov;cam.orthographic=menuCameraOrtho;}
  void DrawCommandMenu(){DrawWelcomeMenu();}
  void BuildCommandOverlay(){if(commandOverlay!=null)return;commandOverlay=Rect(root,"CommandEdgeOverlay",0,0,1920,1080);commandOverlay.SetSiblingIndex(2);var g=commandOverlay.gameObject.AddComponent<CommandGraphic>();g.mode=2;g.raycastTarget=false;var route=Rect(commandOverlay,"MissionRoutes",0,0,1920,1080);missionGraphic=route.gameObject.AddComponent<MissionRouteGraphic>();missionGraphic.raycastTarget=false;}
  Vector2[] ProjectMission(Vector3[] path){return path==null?new Vector2[0]:path.Select(p=>{var v=cam.WorldToViewportPoint(p);return new Vector2(v.x*1920,-(1-v.y)*1080);}).ToArray();}
  void UpdateCommandVisuals(){if(Time.unscaledTime>commandAt){commandAt=Time.unscaledTime+.1f;if(missionGraphic!=null){missionGraphic.ground=ProjectMission(groundMission);missionGraphic.air=ProjectMission(airMission);missionGraphic.SetVerticesDirty();}if(view=="故障"&&!busy&&sim.WorkOpen&&(sim.WorkOrder.stage==WorkStage.Inspecting||sim.WorkOrder.stage==WorkStage.Repairing||sim.WorkOrder.stage==WorkStage.Retesting))Refresh();}}
 }
 public class MissionRouteGraphic:SafeGraphic {
  public Vector2[] ground=new Vector2[0],air=new Vector2[0];protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();Draw(vh,ground,new Color(.25f,.95f,.8f,.65f));Draw(vh,air,new Color(.35f,.65f,1,.4f));}void Draw(VertexHelper vh,Vector2[] points,Color c){for(int i=1;i<points.Length;i++){HudFrame.Segment(vh,points[i-1],points[i],1.5f,c);var t=Mathf.Repeat(Time.unscaledTime*.24f,1);var p=Vector2.Lerp(points[i-1],points[i],t);HudFrame.Segment(vh,p-Vector2.one*2,p+Vector2.one*2,4,c);}}
 }
 public class SignalFrame:SafeGraphic {
  float next;void Update(){if(Time.unscaledTime>next){next=Time.unscaledTime+.08f;SetVerticesDirty();}}
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();float w=rectTransform.rect.width,h=rectTransform.rect.height;float phase=Mathf.Repeat(Time.unscaledTime*.07f,1);Color c=new Color(.2f,.8f,1,.42f);HudFrame.Segment(vh,new Vector2(w*phase,0),new Vector2(Mathf.Min(w,w*phase+42),0),2,c);HudFrame.Segment(vh,new Vector2(0,-Mathf.Clamp(h*.2f,15,45)),new Vector2(0,-4),2,new Color(.2f,.8f,1,.4f));HudFrame.Segment(vh,new Vector2(w-42,-h),new Vector2(w-8,-h),2,new Color(.2f,.8f,1,.4f));}
 }
 public class CommandGraphic:SafeGraphic {
  public int mode;float next;void Update(){if(Time.unscaledTime>next){next=Time.unscaledTime+.06f;SetVerticesDirty();}}
  void L(VertexHelper vh,float x,float y,float ex,float ey,float a=.2f,float width=1){HudFrame.Segment(vh,new Vector2(x,-y),new Vector2(ex,-ey),width,new Color(.19f,.75f,.95f,a));}
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();float w=rectTransform.rect.width,h=rectTransform.rect.height,t=Time.unscaledTime;
   L(vh,14,142,14,320,.55f,2);L(vh,14,142,115,142,.3f,1);L(vh,w-14,142,w-14,320,.55f,2);L(vh,w-14,142,w-115,142,.3f,1);L(vh,14,h-46,128,h-46,.35f,2);L(vh,w-14,h-46,w-128,h-46,.35f,2);float scan=Mathf.Repeat(t*35,w-100)+50;L(vh,scan,134,Mathf.Min(w-10,scan+90),134,.8f,2);
  }
 }
}
