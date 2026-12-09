using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace Irrigation {
 public partial class PrototypeUI {
  Transform fullAssembly;
  readonly Bounds[] assemblyFields=new Bounds[6];
  readonly List<Transform>[] assemblyPlantSlots=new List<Transform>[6];
  readonly List<Renderer>[] assemblyCropRenderers=new List<Renderer>[6];
  readonly List<Transform> groundDocks=new List<Transform>(),airDocks=new List<Transform>(),airExits=new List<Transform>();
  Transform sourceMeterAnchor,mainPipeAnchor;
  bool UsingFullAssembly {get{return fullAssembly!=null;}}
  Transform AssemblyNode(string path){var node=fullAssembly.Find("M_01_DistrictLayout/"+path);if(node==null)throw new InvalidOperationException("总装缺少绑定节点："+path);return node;}
  Bounds VisualBounds(Transform node,Transform excluded=null){var rs=node.GetComponentsInChildren<Renderer>(true).Where(r=>excluded==null||!r.transform.IsChildOf(excluded)).ToArray();if(rs.Length==0)throw new InvalidOperationException("总装节点没有网格："+node.name);var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
  // Only runtime interaction wrappers are added. Imported geometry and its world placement remain intact.
  Transform BindAssemblyObject(Transform visual,string name,Vector3 position,Bounds bounds){
   var holder=Node(name,position,fullAssembly);visual.SetParent(holder,true);visual.name="Visual_"+name;
   var box=holder.gameObject.AddComponent<BoxCollider>();box.center=bounds.center-position;box.size=Vector3.Max(bounds.size,new Vector3(.35f,.35f,.35f));return holder;
  }
  Transform BindEquipment(string path,string name){var v=AssemblyNode(path);var b=VisualBounds(v);return BindAssemblyObject(v,name,b.center,b);}
  Transform FindPrefix(Transform root,string key){return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==key||t.name.StartsWith(key+".",StringComparison.Ordinal));}
  void BuildFullAssemblyWorld(){
   var prefab=Resources.Load<GameObject>("Art/完整灌区总装");if(prefab==null)throw new InvalidOperationException("缺少 Resources/Art/完整灌区总装。");
   fullAssembly=Instantiate(prefab).transform;fullAssembly.name="FullAssemblyWorld";
   // The existing imported FBX uses centimetres and Blender axes. Normalize the instance only.
   fullAssembly.position=Vector3.zero;fullAssembly.rotation=Quaternion.Euler(0,180,0)*Quaternion.Euler(-90,0,0);fullAssembly.localScale=Vector3.one;
   float width=VisualBounds(AssemblyNode("Environment")).size.x;if(width<=0)throw new InvalidOperationException("总装单位无效。");fullAssembly.localScale=Vector3.one*(47f/width);
   foreach(var collider in fullAssembly.GetComponentsInChildren<Collider>(true)){collider.enabled=false;Destroy(collider);}
   var sky=Resources.Load<Material>("Art/MAT_EnvironmentSky");if(sky)RenderSettings.skybox=sky;
   RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.68f,.73f,.8f);RenderSettings.ambientEquatorColor=new Color(.42f,.46f,.4f);RenderSettings.ambientGroundColor=new Color(.24f,.22f,.17f);
   RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=90;RenderSettings.fogEndDistance=290;RenderSettings.fogColor=new Color(.66f,.73f,.74f);
   var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.15f;sun.color=new Color(1,.95f,.86f);sun.shadows=LightShadows.Soft;sun.shadowBias=.025f;sun.shadowNormalBias=.2f;sun.transform.rotation=Quaternion.Euler(45,-30,0);RenderSettings.sun=sun;
   QualitySettings.shadowDistance=130;
   for(int i=0;i<6;i++){
    string id=((char)('A'+i)).ToString();var visual=AssemblyNode("Fields/Field_"+id);var crop=visual.Find("Crop_"+id);if(!crop)throw new InvalidOperationException("缺少作物分区 "+id);
    assemblyFields[i]=VisualBounds(visual,crop);var b=assemblyFields[i];var p=new Vector3(b.center.x,b.max.y,b.center.z);
    assemblyPlantSlots[i]=crop.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Corn_"+id+"_",StringComparison.Ordinal)).ToList();
    assemblyCropRenderers[i]=crop.GetComponentsInChildren<Renderer>(true).ToList();
    fields[i]=BindAssemblyObject(visual,"Field_"+id,p,new Bounds(new Vector3(b.center.x,b.max.y+.15f,b.center.z),new Vector3(b.size.x,.4f,b.size.z)));
    var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.name="FieldState";quad.transform.SetParent(fields[i],false);quad.transform.localPosition=new Vector3(0,.025f,0);quad.transform.localRotation=Quaternion.Euler(90,0,0);quad.transform.localScale=new Vector3(b.size.x,b.size.z,1);var c=quad.GetComponent<Collider>();c.enabled=false;Destroy(c);fieldState[i]=quad.GetComponent<Renderer>();fieldState[i].material=TransparentMat(new Color(.42f,.62f,.38f,.12f));fieldState[i].shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;fieldState[i].receiveShadows=false;
    valves[i]=BindEquipment("Network/Zone_"+id+"/Valve_"+id,"Valve_"+id);
    BindEquipment("Network/Zone_"+id+"/ZoneMeter_"+id,i==0?"ZoneMeter":"ZoneMeter_"+id);
    BindEquipment("Network/Zone_"+id+"/Branch_"+id,"Branch_"+i);
   }
   BindEquipment("Network/Headworks/Pump","Pump");sourceMeterAnchor=BindEquipment("Network/Headworks/SourceMeter","SourceMeter");
   BindEquipment("Network/Headworks/Filter","PumpFilter");BindEquipment("Network/Headworks/ControlCabinet","PumpCabinet");BindEquipment("Network/Headworks/SourceConnection","WaterIntake");
   BindEquipment("FarmOperations/WaterSource/IntakeWell","Well");
   var marker=AssemblyNode("Network/MainPipeAlarmAnchor");mainPipeAnchor=Solid("MainPipe",marker.position,new Vector3(31,.45f,.45f),fullAssembly,0);
   weatherStation=BindEquipment("Environment/WeatherHouse","WeatherStation");
   var shell=AssemblyNode("Agents/MobileStation");var shellBounds=VisualBounds(shell);station=BindAssemblyObject(shell,"MobileStation",shell.position,shellBounds);
   groundDocks.Clear();airDocks.Clear();airExits.Clear();
   for(int i=0;i<2;i++){
    bayPivots[i]=FindPrefix(shell,"BayDoor_"+(i==0?"L":"R")+"_Pivot");roofPivots[i]=FindPrefix(shell,"RoofDoor_"+(i==0?"L":"R")+"_Pivot");
    if(!bayPivots[i]||!roofPivots[i])throw new InvalidOperationException("移动站缺少舱门转轴。");
    bayHinge[i]=bayPivots[i].localRotation;roofHinge[i]=roofPivots[i].localRotation;
    groundDocks.Add(FindPrefix(shell,"RobotDock_"+i));airDocks.Add(FindPrefix(shell,"DroneDock_"+i));airExits.Add(FindPrefix(shell,"AirExit_"+i));
   }
   stationHasModel=true;
   var agents=Node("DynamicAgents",Vector3.zero,fullAssembly);robot=Solid("Robot",groundDocks[0].position,new Vector3(2.2f,1.8f,2.2f),agents,.9f);drone=Solid("Drone",airDocks[0].position,new Vector3(4.2f,1.4f,4.2f),agents,0);
   accessPoint=Cube("MonitoringAccessPoint",Vector3.zero,new Vector3(2.5f,.1f,2.5f),teal);accessPoint.gameObject.SetActive(false);
   var cameraObject=new GameObject("FieldCamera");cam=cameraObject.AddComponent<Camera>();cam.orthographic=false;cam.fieldOfView=42;cam.transform.position=new Vector3(32,29,42);cam.transform.LookAt(new Vector3(0,1.5f,0));cam.clearFlags=CameraClearFlags.Skybox;cam.nearClipPlane=.1f;cam.farClipPlane=800;texture=new RenderTexture(1400,650,24);cam.targetTexture=texture;
   Debug.Log("[Assembly] 完整总装已接入；原管网、泵站、环境均保留；六区交互绑定完成。");
  }
  void RebuildAssemblyCorn(int stage){
   cornStage=stage;foreach(var t in corn)if(t){t.gameObject.SetActive(false);Destroy(t.gameObject);}corn.Clear();
   string[] keys={"玉米_苗期","玉米_拔节期","玉米_抽雄期","玉米_灌浆期","玉米_成熟期"};
   for(int i=0;i<6;i++){
    foreach(var renderer in assemblyCropRenderers[i])renderer.enabled=stage==2;
    if(stage==2)continue;
    var prefab=ArtModels.Prefab(keys[stage]);if(!prefab)throw new InvalidOperationException("缺少作物模型 "+keys[stage]);
    // Preserve the existing five-stage presentation heights; prefab asset bounds are in FBX import units.
    float height=new[]{1.05f,1.75f,2.2f,2.4f,2.2f}[stage];
    foreach(var slot in assemblyPlantSlots[i]){var p=slot.position;var g=ArtModels.Place(fields[i],keys[stage],p+Vector3.up*(height*.5f),new Vector3(1,height,1),Fit.Height);if(!g)continue;g.name="Corn_"+i;var col=g.AddComponent<BoxCollider>();col.center=new Vector3(0,height*.5f,0);col.size=new Vector3(.35f,height,.35f);corn.Add(g.transform);}
   }
  }
  Vector3[] AssemblyFlowPath(int zone){var meter=sourceMeterAnchor.position;var valve=valves[zone].position;float lineZ=mainPipeAnchor.position.z;return new[]{meter,new Vector3(meter.x,.65f,lineZ),new Vector3(valve.x,.65f,lineZ),valve+Vector3.up*.2f,fields[zone].position+Vector3.up*.35f};}
  Bounds FarmBounds(){var b=assemblyFields[0];for(int i=1;i<6;i++)b.Encapsulate(assemblyFields[i]);return b;}
  Vector3[] AssemblyPatrol(Vector3 start,bool air,int kind){
   var b=FarmBounds();float y=air?6:.55f;var route=new List<Vector3>{start};
   if(air&&kind==1){foreach(int i in new[]{0,1,2,5,4,3})route.Add(new Vector3(fields[i].position.x,y,fields[i].position.z));}
   else{float x0=b.min.x-2,x1=b.max.x+2,z0=b.min.z-2,z1=b.max.z+2;route.Add(new Vector3(x1,y,start.z));route.Add(new Vector3(x1,y,z0));route.Add(new Vector3(x0,y,z0));route.Add(new Vector3(x0,y,z1));route.Add(new Vector3(x1,y,z1));route.Add(new Vector3(x1,y,start.z));}
   route.Add(start);return route.ToArray();
  }
  Vector3[] AssemblyFaultRoute(Vector3 start,Vector3 target){target.y=.55f;target.z+=target.z>=0?1:-1;return new[]{start,new Vector3(start.x,.55f,0),new Vector3(target.x,.55f,0),target,new Vector3(target.x,.55f,0),new Vector3(start.x,.55f,0),start};}
  Vector3[] AssemblyDeparture(Transform actor){var dock=DockPoint(actor);int i=actor==repairRobot?1:0;var door=bayPivots[i].position;return new[]{dock,new Vector3(dock.x,dock.y,door.z),new Vector3(dock.x,.55f,door.z-1.3f),GroundLaunch};}
  Vector3[] AssemblyReturn(Transform actor){var exit=AssemblyDeparture(actor);return new[]{actor.position,exit[3],exit[2],exit[1],exit[0]};}
 }
}
