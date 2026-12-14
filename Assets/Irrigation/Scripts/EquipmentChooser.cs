using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace Irrigation {
 public partial class PrototypeUI {
  Camera equipmentCamera;RenderTexture equipmentTexture;Transform equipmentPreview;int selectedRobot,selectedDrone;bool choosingDrone;
  string[] RobotNames={"巡检机器人 R1","检修机器人 R2"},DroneNames={"巡田无人机 D1","冠层巡查无人机 D2"};
  string EquipmentName(bool air,int type){return (air?DroneNames:RobotNames)[type];}
  string EquipmentRole(bool air,int type){return air?(type==0?"围绕田区巡查，快速查看全区状态。":"逐田悬停巡查，重点查看作物外观与异常位置。"):(type==0?"负责田间巡检、故障排查和维修后的复测，不执行维修。":"根据诊断维修泵、阀、管道及传感通信模块，不负责故障排查。");}
  void OpenEquipment(){if(busy||sim.Running&&!sim.Paused){Notify("请先暂停供水再更换设备");return;}equipmentOpen=true;if(mascot!=null)mascot.gameObject.SetActive(false);if(guideOpen)guideLayer.gameObject.SetActive(false);selectedRobot=dispatchPurpose=="巡检"?0:sim.RobotKind;if(dispatchPurpose!="巡检"){string reason;if(!sim.CompatibleRobot(selectedRobot,dispatchPurpose,out reason))selectedRobot=dispatchPurpose=="检修"?1:0;}selectedDrone=sim.DroneKind;choosingDrone=false;experienceLayer.gameObject.SetActive(true);DrawEquipment();}
  void DrawEquipment(){Clear(experienceLayer);Panel(experienceLayer,"EquipmentShade",0,0,1920,1080,new Color(.015f,.04f,.07f,.69f));var p=Panel(experienceLayer,"EquipmentChooser",260,140,1400,800,surface);Glass(p);MaterialImage(p,"Banner",26,18,1160,66,.6f);Label(p,dispatchPurpose=="巡检"?"任务派遣 · 联合巡检":"故障派遣 · "+dispatchPurpose,38,26,1100,50,34,white);
   Button(p,"地面机器人",38,108,257,46,()=>{choosingDrone=false;DrawEquipment();},!choosingDrone);Button(p,"无人机",310,108,257,46,()=>{choosingDrone=true;DrawEquipment();},choosingDrone,dispatchPurpose=="巡检");
   for(int i=0;i<2;i++){int type=i;bool selectedType=(choosingDrone?selectedDrone:selectedRobot)==i;var c=Panel(p,"Choice_"+i,38,185+i*185,530,162,Alpha(card,.42f));MaterialOverlay(c,"Tile",selectedType?.85f:.4f);Label(c,EquipmentName(choosingDrone,i),18,15,490,37,25,selectedType?teal:white);Label(c,EquipmentRole(choosingDrone,i),18,61,490,60,20,muted);Button(c,selectedType?"已选择":"选择此设备",314,112,196,35,()=>{if(choosingDrone)selectedDrone=type;else selectedRobot=type;DrawEquipment();},selectedType);}
   Label(p,"本次任务",40,590,500,30,22,muted);Label(p,dispatchPurpose=="巡检"?RobotNames[selectedRobot]+"  +  "+DroneNames[selectedDrone]:RobotNames[selectedRobot],40,637,570,45,23,white);
   var previewFrame=Panel(p,"PreviewFrame",625,96,745,590,new Color(.025f,.08f,.12f,.5f));MaterialOverlay(previewFrame,"Detail",.8f);var preview=Rect(p,"EquipmentPreview",640,108,720,565);var raw=preview.gameObject.AddComponent<RawImage>();raw.texture=GetEquipmentTexture();var drag=preview.gameObject.AddComponent<PreviewDrag>();drag.owner=this;Label(p,"拖动模型旋转查看",820,693,420,30,19,muted);
   string why="";bool eligible=dispatchPurpose=="巡检"?selectedRobot==0:sim.CompatibleRobot(selectedRobot,dispatchPurpose,out why);if(!eligible&&dispatchPurpose=="巡检")why="联合巡检由R1执行；R2在诊断完成后出动检修";if(!eligible)Label(p,why,640,740,700,32,20,orange);
   Button(p,"确认派遣 · "+dispatchPurpose,38,715,530,54,()=>{int robotType=selectedRobot,droneType=selectedDrone;string task=dispatchPurpose;CloseEquipment();sim.RobotKind=robotType;sim.DroneKind=droneType;ApplyEquipmentModels();if(task=="巡检"){sim.Dispatches.Add(new DispatchRecord{id="J"+(sim.Dispatches.Count+1),task="联合巡检",robot=RobotNames[robotType],drone=DroneNames[droneType],day=sim.Day,atSeconds=sim.ClockSeconds,result="已派遣"});patrolDispatchApproved=true;StartCoroutine(Collect(true));}else StartCoroutine(RunFaultMission(task,robotType));},true,eligible);
   Button(p,"取消",1160,32,195,42,()=>{bool back=pendingNewRun;pendingNewRun=false;CloseEquipment();if(back)ShowStartMenu();});BuildEquipmentPreview();
  }
  RenderTexture GetEquipmentTexture(){if(equipmentTexture==null){equipmentTexture=new RenderTexture(720,565,24);var cameraObject=new GameObject("EquipmentPreviewCamera");equipmentCamera=cameraObject.AddComponent<Camera>();equipmentCamera.targetTexture=equipmentTexture;equipmentCamera.cullingMask=1<<30;equipmentCamera.clearFlags=CameraClearFlags.SolidColor;equipmentCamera.backgroundColor=new Color(.025f,.08f,.12f,.12f);equipmentCamera.transform.position=new Vector3(307,6,292);equipmentCamera.transform.LookAt(new Vector3(300,1.5f,300));equipmentCamera.orthographic=true;equipmentCamera.orthographicSize=4.5f;equipmentCamera.farClipPlane=40;cam.cullingMask&=~(1<<30);var l=new GameObject("PreviewLight").AddComponent<Light>();l.type=LightType.Directional;l.intensity=1.2f;l.cullingMask=1<<30;l.transform.rotation=Quaternion.Euler(45,-30,0);}equipmentCamera.enabled=true;return equipmentTexture;}
  void BuildEquipmentPreview(){if(equipmentPreview!=null)Destroy(equipmentPreview.gameObject);equipmentPreview=new GameObject("PreviewEquipment").transform;equipmentPreview.position=new Vector3(300,1,300);BuildEquipmentBody(equipmentPreview,choosingDrone,choosingDrone?selectedDrone:selectedRobot,true);equipmentPreview.rotation=Quaternion.Euler(0,25,0);var rs=equipmentPreview.GetComponentsInChildren<Renderer>();if(rs.Length>0){var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);equipmentCamera.transform.position=b.center+new Vector3(5,3,-6);equipmentCamera.transform.LookAt(b.center);equipmentCamera.orthographicSize=Mathf.Max(.85f,b.extents.magnitude*.95f);}}
  void CloseEquipment(){equipmentOpen=false;if(mascot!=null&&!menuOpen&&!guideOpen)mascot.gameObject.SetActive(true);if(guideOpen&&guideLayer!=null)guideLayer.gameObject.SetActive(true);if(equipmentCamera!=null)equipmentCamera.enabled=false;if(experienceLayer!=null){Clear(experienceLayer);experienceLayer.gameObject.SetActive(false);}if(equipmentPreview!=null)Destroy(equipmentPreview.gameObject);}
  void UpdateEquipmentPreview(){if(equipmentOpen&&equipmentPreview!=null)equipmentPreview.Rotate(0,Time.unscaledDeltaTime*8,0);}
  void Part(Transform parent,string name,Vector3 pos,Vector3 scale,Color color,bool preview){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=pos;o.transform.localScale=scale;o.GetComponent<Renderer>().material=Mat(color);if(preview){o.layer=30;Destroy(o.GetComponent<Collider>());}}
  void SetLayerDeep(Transform t,int layer){t.gameObject.layer=layer;for(int i=0;i<t.childCount;i++)SetLayerDeep(t.GetChild(i),layer);}
  void BuildEquipmentBody(Transform parent,bool air,int type,bool preview){
   string key=air?(type==0?"巡田无人机":"冠层巡查无人机"):(type==0?"巡检机器人":"检修机器人");
   if(ArtModels.Exists(key)){
    float w=air?1.65f:1.05f,h=air?.60f:.90f,d=air?1.65f:1.30f;
    Vector3 center=parent.position+(air?new Vector3(0,.05f,0):new Vector3(0,h*.5f-.5f,0));
    var holder=ArtModels.Place(parent,key,center,new Vector3(w,h,d),Fit.Footprint);
    if(holder!=null){
     holder.name="Body";
     if(preview)SetLayerDeep(holder.transform,30);
     return;
    }
   }
   if(air){Part(parent,"DroneBody",Vector3.zero,new Vector3(type==0?1.8f:2.5f,.45f,1.2f),white,preview);Part(parent,"Sensor",new Vector3(0,-.4f,-.4f),new Vector3(.55f,.45f,.6f),teal,preview);for(int i=0;i<4;i++){float x=i%2==0?-1.6f:1.6f,z=i/2==0?-1.4f:1.4f;Part(parent,"RotorArm_"+i,new Vector3(x*.5f,0,z*.5f),new Vector3(1.7f,.18f,.25f),blue,preview);Part(parent,"Rotor_"+i,new Vector3(x,.2f,z),new Vector3(1.25f,.12f,.35f),muted,preview);}if(type==1)Part(parent,"SurveyWing",new Vector3(0,.3f,0),new Vector3(5.1f,.15f,.9f),teal,preview);}
   else{Part(parent,"RobotBody",new Vector3(0,.2f,0),new Vector3(2,1.1f,2.4f),type==0?blue:orange,preview);Part(parent,"Head",new Vector3(0,.95f,-.5f),new Vector3(1.2f,.55f,.8f),white,preview);Part(parent,"ScanBar",new Vector3(0,1,-.94f),new Vector3(.85f,.17f,.08f),teal,preview);for(int i=0;i<4;i++)Part(parent,"Wheel_"+i,new Vector3(i%2==0?-1.1f:1.1f,-.25f,i/2==0?-.75f:.75f),new Vector3(.45f,.7f,.65f),bg,preview);if(type==1){Part(parent,"ModuleKit",new Vector3(0,.85f,.8f),new Vector3(1.1f,.45f,.6f),teal,preview);Part(parent,"ServiceArm",new Vector3(1.2f,1.1f,.35f),new Vector3(.28f,1.7f,.28f),white,preview);Part(parent,"ServiceTool",new Vector3(1.2f,1.9f,-.1f),new Vector3(.65f,.25f,1),teal,preview);}}
  }
  void ApplyEquipmentModels(){if(robot==null||drone==null)return;
   if(repairRobot==null)repairRobot=Solid("RepairRobot",new Vector3(18,.55f,-6),new Vector3(2.2f,1.8f,2.2f),robot.parent,.9f);
   if(surveyDrone==null)surveyDrone=Solid("SurveyDrone",new Vector3(19,5,-10),new Vector3(4.2f,1.4f,4.2f),drone.parent,0);
   foreach(var actor in new[]{robot,repairRobot,drone,surveyDrone}){
    for(int i=actor.childCount-1;i>=0;i--)Destroy(actor.GetChild(i).gameObject);
    actor.localScale=Vector3.one;
    bool air=actor==drone||actor==surveyDrone;int kind=actor==repairRobot||actor==surveyDrone?1:0;
    var col=actor.GetComponent<BoxCollider>();
    if(col!=null){col.size=air?new Vector3(1.65f,.65f,1.65f):new Vector3(1.05f,.95f,1.30f);col.center=new Vector3(0,air?0:-.025f,0);}
    BuildEquipmentBody(actor,air,kind,false);
   }
   if(!busy)StowFleet();
  }
  IEnumerator RepairWithRobot(){OpenFaultDesk();yield break;}

 }
 public class PreviewDrag:MonoBehaviour,IDragHandler {public PrototypeUI owner;public void OnDrag(PointerEventData data){owner.RotateEquipment(data.delta.x);}}
 public partial class PrototypeUI {public void RotateEquipment(float delta){if(equipmentPreview!=null)equipmentPreview.Rotate(0,-delta*.4f,0);}}
}
