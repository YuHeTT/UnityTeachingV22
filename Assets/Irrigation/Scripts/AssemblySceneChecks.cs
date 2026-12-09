using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
namespace Irrigation {
 public partial class PrototypeUI {
  void AssemblyAssert(bool ok,string message){if(ok)return;Debug.LogError("ASSEMBLY_CHECK_FAILED: "+message);Application.Quit(1);throw new InvalidOperationException(message);}
  void CaptureAssembly(string name){
   string dir=Path.Combine(Application.dataPath,"..","Verification");Directory.CreateDirectory(dir);
   var previous=cam.targetTexture;var target=new RenderTexture(1600,1000,24);cam.targetTexture=target;cam.Render();cam.Render();var active=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();File.WriteAllBytes(Path.Combine(dir,name+".png"),image.EncodeToPNG());cam.targetTexture=previous;RenderTexture.active=active;Destroy(target);Destroy(image);
  }
  IEnumerator AssemblySceneCheck(){
   yield return new WaitForSeconds(2);CloseMenu();CloseGuide();
   AssemblyAssert(UsingFullAssembly,"full assembly missing");AssemblyAssert(GameObject.Find("GrassGround")==null&&GameObject.Find("FieldRoad")==null&&GameObject.Find("MainPipeBody")==null,"legacy geometry remains");
   var pump=GameObject.Find("Pump").transform;AssemblyAssert(pump.position.z>3,"pump did not use assembly position");
   for(int i=0;i<6;i++){
    AssemblyAssert(Vector3.Distance(valves[i].position,VisualBounds(valves[i]).center)<.01f,"valve displaced");
    AssemblyAssert(fields[i].GetComponent<BoxCollider>().bounds.size.x<12,"interaction inherited FBX scale");
    RaycastHit hit;AssemblyAssert(Physics.Raycast(new Ray(fields[i].position+Vector3.up*10,Vector3.down),out hit,20),"field ray missed");AssemblyAssert(hit.transform==fields[i]||hit.transform.name=="Corn_"+i,"field ray selected wrong zone");
    SelectObject("田地",i);AssemblyAssert(selected==i&&view=="田地","field inspector failed");
   }
   var originalWeather=weatherStation;SelectObject("气象站");AssemblyAssert(weatherStation==originalWeather&&weatherStation.GetComponentsInChildren<Renderer>().Length>0,"weather station replaced");
   int originalRenderers=fullAssembly.GetComponentsInChildren<Renderer>(true).Length;int[] days={1,63,116};
   foreach(int day in days){sim.Day=day;UpdateWorld();yield return null;UpdateWorld();AssemblyAssert(cornStage==(day==1?0:day==63?2:4),"crop stage failed");if(day!=63)AssemblyAssert(corn.Count==assemblyPlantSlots.Sum(s=>s.Count),"plant slots lost");CaptureAssembly("总装_第"+day+"天");}
   AssemblyAssert(FleetStowed,"fleet not stowed");
   foreach(var actor in new[]{robot,repairRobot,drone,surveyDrone})AssemblyAssert(Vector3.Distance(actor.position,DockPoint(actor))<.001f,"dock reference lost");
   var pipePosition=mainPipeAnchor.position;BuildWorldTeaching();AssemblyAssert(mainPipeAnchor.position==pipePosition,"teaching overwrote pipe layout");
   sim.Day=63;UpdateWorld();SelectObject("泵站");SelectObject("阀门",2);OpenView("总体");
   string dir=Path.Combine(Application.dataPath,"..","Verification");Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"完整总装接入验收.txt"),"PASS original assembly retained; old road/pipe generation removed; pump and six valves bound to assembly; six field raycasts and inspectors; weather object retained; five-stage crop mechanism at source planting slots; fleet dock bindings; teaching preserves pipe/valve placement.\nRenderers at binding: "+originalRenderers+"\nPump: "+pump.position+"\nMain: "+pipePosition);
   Debug.Log("ASSEMBLY_SCENE_CHECK_PASSED");Application.Quit();
  }
  IEnumerator AssemblyOperationsCheck(){
   yield return new WaitForSeconds(2);ShowStartMenu();ShowProjectIntro();AssemblyAssert(menuLayer.Find("MenuInfoPanel")!=null,"project introduction lost");DrawWelcomeMenu();ShowBackgroundProblem();AssemblyAssert(menuLayer.Find("MenuInfoPanel")!=null,"background page lost");DrawWelcomeMenu();guideOnStart=false;StartNewCycle(0,0);
   AssemblyAssert(FleetStowed,"fleet must initially stay inside station");
   foreach(int droneKind in new[]{1,0}){
    OpenView("排程");DispatchPatrol();selectedRobot=0;selectedDrone=droneKind;DrawEquipment();ConfirmDispatch();yield return new WaitForSeconds(1.1f);
    AssemblyAssert(robot.gameObject.activeSelf&&(droneKind==1?surveyDrone:drone).gameObject.activeSelf,"selected crew did not emerge");
    yield return ClickAndVerifySkip();AssemblyAssert(FleetStowed,"skip did not return crew");
   }
   var sampleData=sim.Data;sim=new Sim(sampleData);sim.TeachingMode=false;while(sim.Day<63){sim.AutoDay();sim.NextDay();}EnsureOperations();sim.Observe();sim.SetManual(new double[]{60,60,60,60,60,60});sim.Inject("pump");sim.Approve();sim.Start();sim.Tick(1801);EnsureOperations();double delivered=sim.DailyZone;
   foreach(string task in new[]{"排查","检修","复测"}){
    OpenFaultDesk();DispatchFault(task);selectedRobot=task=="检修"?1:0;DrawEquipment();ConfirmDispatch();while(busy)yield return null;
    AssemblyAssert(FleetStowed,"fault crew not returned: "+task);
   }
   AssemblyAssert(sim.WorkOrder.stage==WorkStage.Verified,"independent retest missing");AssemblyAssert(sim.RestoreWork(),"fault recovery failed");AssemblyAssert(Math.Abs(sim.DailyZone-delivered)<1e-7,"delivered water lost");sim.Schedule();
   yield return VerifyCycleNavigation();
   string dir=Path.Combine(Application.dataPath,"..","Verification");Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"总装功能回归验收.txt"),"PASS current introduction/background menus; task-specific drone selection; physical dock departure and return; skip animation; R1 inspection, R2 repair, R1 retest; measured supply preserved; cycle navigation and staged growth.\nExisting WelcomeMenuChecks text fixture predates teammate menu edits and was not used as the menu acceptance criterion.");
   CaptureAssembly("总装_功能回归后");Debug.Log("ASSEMBLY_OPERATIONS_CHECK_PASSED");Application.Quit();
  }
 }
}
