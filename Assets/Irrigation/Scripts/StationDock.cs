using System;
using System.Collections;
using UnityEngine;
namespace Irrigation {
 public partial class PrototypeUI {
  Transform[] bayDoors,roofDoors;Vector3[] bayClosed,roofClosed;
  bool stationBayBuilt;
  Vector3 DockPoint(Transform actor){bool air=actor==drone||actor==surveyDrone;bool second=actor==repairRobot||actor==surveyDrone;if(UsingFullAssembly){int i=second?1:0;return (air?airDocks[i].position:groundDocks[i].position+Vector3.up*.55f);}return new Vector3(station.position.x+(second?1f:-1f),air?1.65f:.55f,station.position.z);}
  Vector3 GroundLaunch {get{if(UsingFullAssembly){var p=groundDocks[0].position;return new Vector3(p.x,.55f,0);}return new Vector3(station.position.x,.55f,.6f);}}
  Vector3 AirLaunch(Transform actor){var p=DockPoint(actor);if(UsingFullAssembly)p=airExits[actor==surveyDrone?1:0].position;p.y=6;return p;}
  Transform BayPart(string name,Vector3 offset,Vector3 size,Color color){return Cube(name,station.position+offset,size,color,station);}
  void BuildStationBay(){if(stationBayBuilt)return;stationBayBuilt=true;
   var sr=station.GetComponent<Renderer>();if(sr!=null)sr.enabled=false;
   var sc=station.GetComponent<Collider>();if(sc!=null)sc.enabled=true;
   var old=station.Find("StationWindow");if(old!=null){old.gameObject.SetActive(false);Destroy(old.gameObject);}
   if(stationHasModel)return;
   BayPart("BayFloor",new Vector3(0,-1.15f,0),new Vector3(4.5f,.16f,2.7f),bg);
   BayPart("BayBack",new Vector3(0,0,1.27f),new Vector3(4.5f,2.4f,.16f),white);
   BayPart("BayLeft",new Vector3(-2.17f,0,0),new Vector3(.16f,2.4f,2.7f),white);
   BayPart("BayRight",new Vector3(2.17f,0,0),new Vector3(.16f,2.4f,2.7f),white);
   BayPart("BayDoorHeader",new Vector3(0,1.08f,-1.27f),new Vector3(4.5f,.24f,.16f),muted);
   BayPart("StationWindow",new Vector3(-2.26f,.35f,0),new Vector3(.06f,.55f,1.6f),teal);
   BayPart("BayThreshold",new Vector3(0,-1.16f,-1.72f),new Vector3(3.4f,.08f,.9f),muted);
   bayDoors=new[]{BayPart("BayDoorL",new Vector3(-1.08f,-.1f,-1.29f),new Vector3(2.16f,2.1f,.12f),C("AFC7CE")),BayPart("BayDoorR",new Vector3(1.08f,-.1f,-1.29f),new Vector3(2.16f,2.1f,.12f),C("AFC7CE"))};
   roofDoors=new[]{BayPart("RoofDoorL",new Vector3(-1.125f,1.25f,0),new Vector3(2.25f,.16f,2.7f),C("C9D8DC")),BayPart("RoofDoorR",new Vector3(1.125f,1.25f,0),new Vector3(2.25f,.16f,2.7f),C("C9D8DC"))};
   bayClosed=new[]{bayDoors[0].position,bayDoors[1].position};roofClosed=new[]{roofDoors[0].position,roofDoors[1].position};
  }
  void HatchPose(float t,bool ground,bool air){
   if(stationHasModel){
    if(ground)for(int i=0;i<2;i++)if(bayPivots[i]!=null)bayPivots[i].localRotation=bayHinge[i]*(UsingFullAssembly?Quaternion.Euler(0,0,(i==0?1:-1)*100f*t):Quaternion.Euler(0,(i==0?1:-1)*100f*t,0));
    if(air)for(int i=0;i<2;i++)if(roofPivots[i]!=null)roofPivots[i].localRotation=roofHinge[i]*Quaternion.Euler((i==0?1:-1)*95f*t,0,0);
    return;
   }
   for(int i=0;i<2;i++){float sign=i==0?-1:1;if(ground)bayDoors[i].position=bayClosed[i]+Vector3.right*sign*2.05f*t;if(air)roofDoors[i].position=roofClosed[i]+Vector3.right*sign*2.05f*t;}}
  IEnumerator Hatch(bool open,bool ground,bool air){float elapsed=0;while(elapsed<.45f){elapsed+=AnimationDelta;float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.45f));HatchPose(open?t:1-t,ground,air);yield return null;}HatchPose(open?1:0,ground,air);}
  void Stow(Transform actor){if(actor==null)return;actor.position=DockPoint(actor);actor.rotation=Quaternion.identity;actor.gameObject.SetActive(false);}
  void StowFleet(){BuildStationBay();foreach(var actor in new[]{robot,repairRobot,drone,surveyDrone})Stow(actor);HatchPose(0,true,true);groundMission=airMission=null;activeRobotKind=activeDroneKind=-1;}
  bool FleetStowed {get{foreach(var actor in new[]{robot,repairRobot,drone,surveyDrone})if(actor==null||actor.gameObject.activeSelf||Vector3.Distance(actor.position,DockPoint(actor))>.001f||Quaternion.Angle(actor.rotation,Quaternion.identity)>.001f)return false;return true;}}
  IEnumerator DeployFromStation(Transform ground,Transform air){BuildStationBay();sampleProgress="移动站开舱 · 设备出动";Notify(sampleProgress);Refresh();yield return Hatch(true,ground!=null,air!=null);
   if(ground!=null){ground.position=DockPoint(ground);ground.gameObject.SetActive(true);}if(air!=null){air.position=DockPoint(air);air.gameObject.SetActive(true);}Refresh();
   Vector3[] g=ground==null?null:new[]{DockPoint(ground),new Vector3(DockPoint(ground).x,.55f,DockPoint(ground).z),GroundLaunch};Vector3[] a=air==null?null:new[]{DockPoint(air),AirLaunch(air)};if(UsingFullAssembly&&ground!=null)g=AssemblyDeparture(ground);groundMission=g;airMission=a;float elapsed=0;while(elapsed<1.5f){elapsed+=AnimationDelta;float t=Mathf.Clamp01(elapsed/1.5f);if(ground!=null)MovePatrol(ground,g,t);if(air!=null)MovePatrol(air,a,t);yield return null;}yield return Hatch(false,ground!=null,air!=null);groundMission=airMission=null;
  }
  IEnumerator ReturnToStation(Transform ground,Transform air){sampleProgress="任务完成 · 设备返舱";Notify(sampleProgress);Refresh();yield return Hatch(true,ground!=null,air!=null);
   Vector3[] g=ground==null?null:new[]{ground.position,GroundLaunch,new Vector3(DockPoint(ground).x,.55f,DockPoint(ground).z),DockPoint(ground)};Vector3[] a=air==null?null:new[]{air.position,AirLaunch(air),DockPoint(air)};if(UsingFullAssembly&&ground!=null)g=AssemblyReturn(ground);groundMission=g;airMission=a;float elapsed=0;while(elapsed<1.5f){elapsed+=AnimationDelta;float t=Mathf.Clamp01(elapsed/1.5f);if(ground!=null)MovePatrol(ground,g,t);if(air!=null)MovePatrol(air,a,t);yield return null;}Stow(ground);Stow(air);yield return Hatch(false,ground!=null,air!=null);groundMission=airMission=null;
  }
  void StationFleetStatus(){int ground=(robot.gameObject.activeSelf?1:0)+(repairRobot.gameObject.activeSelf?1:0),air=(drone.gameObject.activeSelf?1:0)+(surveyDrone.gameObject.activeSelf?1:0);PKV("机器人舱",(2-ground)+" 台在舱 / "+ground+" 台出动");PKV("无人机舱",(2-air)+" 架在舱 / "+air+" 架出动");}
 }
}
