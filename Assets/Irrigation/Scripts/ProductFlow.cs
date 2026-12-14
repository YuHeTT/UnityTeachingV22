using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace Irrigation {
 public partial class Sim {
  // Session-owned RNG; independent of observation noise and saved with the session.
  public bool RandomEventsEnabled,RandomEventOwned;
  public uint EventRandomState=1;
  public int RandomRollDay=-1,NextRandomEventDay=8;
  public double RandomFaultAtSeconds=1800;
  public void EnableRandomEvents(uint seed){RandomEventsEnabled=true;EventRandomState=seed==0?1:seed;RollDayEvent();}
  double EventUniform(){uint x=EventRandomState;if(x==0)x=1;x^=x<<13;x^=x>>17;x^=x<<5;EventRandomState=x;return (x+1.0)/(uint.MaxValue+2.0);}
  public void RollDayEvent(){
   if(!RandomEventsEnabled||RandomRollDay==Day||Finished)return;RandomRollDay=Day;
   if(HasFault||EventState=="armed"||EventState=="active"){if(EventState=="active")MarkRandomEventVisible();return;}
   if(Day<Math.Max(8,NextRandomEventDay))return;double roll=EventUniform();string kind=roll<.025?"hot":roll<.04?"quota":null;
   if(kind==null&&roll<.10){bool waterExpected=Zones.Any(z=>DecisionVolume(z,Strategy)>1e-7);string[] devices=waterExpected?new[]{"pump","valve","leak","probe","offline"}:new[]{"probe"};kind=devices[(int)(EventUniform()*devices.Length)];}
   if(kind==null)return;Inject(kind);if(LastError!="")return;RandomEventOwned=true;NextRandomEventDay=Day+8;
   RandomFaultAtSeconds=Math.Floor(900+EventUniform()*2700);
   if(kind=="hot"||kind=="quota"){
    EventState="active";EventStart=Day;if(kind=="hot"){Hot=true;HotUntil=Day+2;Today=Actual(Day);}else{QuotaRestore=Quota;QuotaBaseline=Quota;Quota=EventNumber("quota","daily_quota_m3");QuotaUntil=Day+2;}
    MarkRandomEventVisible();StationWeather=null;FaultText=kind=="hot"?"气象站：持续干热预警":"水源调度：今日供水额度调整为240.00 m³";Log(FaultText);
   }
  }
  public double TargetVolume(Zone z){return z.need*z.area/(1000*E);}
  public bool NeedsAction(Zone z,int strategy){
   if(strategy==0)return true;if(z.est0>=.8*z.raw-1e-9)return true;
   int first;return strategy==2&&Risk(z,0,out first)>1e-9;
  }
  public double DecisionVolume(Zone z,int strategy){return strategy==0?10*z.area/(1000*E):NeedsAction(z,strategy)?TargetVolume(z):0;}
  public string DecisionReason(Zone z,int strategy){
   if(strategy==0)return "按轮换次序补水";
   if(z.need<=1e-9)return "水分充足，今日无需补水";
   int first;double risk=Risk(z,0,out first);
   if(strategy==2&&risk>1e-9)return "未来三日有缺水预警，提前补水";
   if(z.est0>=.8*z.raw-1e-9)return "已达到补水启动线";
   if(strategy==2)return "未来三日水分安全，今日暂缓补水";
   return "尚未达到补水启动线，今日暂缓补水";
  }
 }
 public partial class PrototypeUI {
  void EnableLiveEvents(){if(startingFaultPractice)return;if(Environment.GetCommandLineArgs().Any(x=>x=="--workbench-check"||x=="--smoke"||x=="--presentation-check"||x=="--product-check"||x=="--experience-check"||x=="--operations-check"))return;sim.EnableRandomEvents(BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(),0));}
  string GenerateLabel(){return sim.DailyZone>1e-8?"重排剩余供水":"生成今日灌溉计划";}
  void GeneratePlan(){sim.Schedule();detailNote=sim.LastError;if(sim.Planned)CaptureRecommended();}
  void ProductAction(){
   if(measuring){PNote(sampleProgress,teal);return;}
   if(sim.WorkOpen||sim.HasFault){PButton("前往故障处置",OpenFaultDesk,true);return;}
   if(sim.Finished){PButton(sim.Day>=137?"查看全季报告":"进入下一日",()=>Primary(),true);return;}
   if(!sim.Prepared){PButton("派遣联合巡检",DispatchPatrol,true,!busy);return;}
   if(!sim.Planned){PButton(GenerateLabel(),()=>{GeneratePlan();OpenView("排程");},true);return;}
   if(!sim.Approved){PButton(sim.Zones.Sum(z=>Math.Max(0,z.allocated-z.delivered))>1e-8?"批准此计划":"确认今日无需供水",()=>{if(sim.Approve()){sim.AssessApproval();detailNote="计划已批准";}else detailNote=sim.LastError;},true);return;}
   if(sim.Running){PButton(sim.Paused?"继续供水":"暂停供水",()=>sim.Pause(),true);return;}
   if(sim.Zones.Any(z=>z.allocated-z.delivered>1e-6)){PButton(sim.DailyZone>0?"继续剩余供水":"开始供水",()=>{if(sim.Start())OpenView("泵站");else detailNote=sim.LastError;},true);return;}
   PButton("结算今日记录",()=>{if(sim.CloseDay()){Autosave();OpenView("日结");}else detailNote=sim.LastError;},true);
  }
  void AlarmTag(Transform target,string kind,int zone=-1){var p=cam.WorldToViewportPoint(target.position+Vector3.up*3);var b=Button(mapLabels,"!",Mathf.Clamp(p.x*mapView.rect.width,360,1252)+26,(1-p.y)*mapView.rect.height-72,34,38,()=>{if(sim.WorkOpen&&kind!="气象站")OpenFaultDesk();else SelectObject(kind,zone);},true);ApplyAlertStyle(b,new Color(.7f,.06f,.1f,.85f));var t=b.GetComponentInChildren<Text>();t.fontSize=27;t.color=Color.white;b.gameObject.AddComponent<HudAlarmPulse>();}
  void WarningTag(Transform target,string kind){var p=cam.WorldToViewportPoint(target.position+Vector3.up*3);var b=Button(mapLabels,"△",Mathf.Clamp(p.x*mapView.rect.width,360,1252)+26,(1-p.y)*mapView.rect.height-72,34,38,()=>SelectObject(kind),true);ApplyAlertStyle(b,new Color(.65f,.36f,.04f,.9f));var t=b.GetComponentInChildren<Text>();t.fontSize=27;t.color=new Color(1,.79f,.3f);}
  void DrawAlarms(){
   if(sim.Hot||sim.RainMiss())WarningTag(weatherStation,"气象站");
   if(sim.EventKey=="quota"&&sim.EventState=="active")WarningTag(GameObject.Find("Pump").transform,"泵站");
   if(sim.HasFault||sim.EventState=="active"&&sim.ProbeDrift){
    if(sim.EventKey=="pump")AlarmTag(GameObject.Find("Pump").transform,"泵站");
    else if(sim.EventKey=="valve")AlarmTag(valves[2],"阀门",2);
    else if(sim.EventKey=="leak")AlarmTag(GameObject.Find("MainPipe").transform,"设备");
    else if(sim.EventKey=="probe")AlarmTag(fields[0],"移动站",0);
    else if(sim.EventKey=="offline")AlarmTag(station,"移动站");
   }
  }
  void RecoveryAction(){if(sim.WorkOpen)PButton("查看故障工单",OpenFaultDesk);}
  void ProductAbout(){var p=Modal("关于 FIELD / FLOW",500);Label(p,"春玉米灌区限水灌溉与设备运维系统\n\n田块监测  ·  用水调度  ·  设备运维\n\n结合田块监测与天气预报，安排六区灌溉，跟踪实际供水，并处理设备故障。",26,110,980,240,22,white);}
  void StopConfirm(){PTitle("提前结束供水");PKV("实际已供水",F(sim.DailyZone)+" m³");PKV("未完成供水",F(sim.Zones.Sum(z=>Math.Max(0,z.allocated-z.delivered)))+" m³");PButton("停止供水并按实际量日结",()=>{sim.Stop("人工提前结束供水");if(sim.CloseDay()){Autosave();OpenView("日结");}else detailNote=sim.LastError;},true);PButton("返回供水监控",()=>OpenView("泵站"));}
  void PTable(string[] cells,float[] widths,Color color){float x=22;for(int i=0;i<cells.Length;i++){var t=Label(detailContent,cells[i],x,cy,widths[i]-6,32,16,color);t.alignment=i==0?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;x+=widths[i];}cy+=37;}
 }
 public class HudAlarmPulse:MonoBehaviour {CanvasGroup group;void Awake(){group=gameObject.AddComponent<CanvasGroup>();}void Update(){group.alpha=.72f+.28f*Mathf.Sin(Time.unscaledTime*4)*Mathf.Sin(Time.unscaledTime*4);}}
}
