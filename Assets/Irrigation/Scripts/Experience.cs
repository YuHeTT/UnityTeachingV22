using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Irrigation {
 public partial class Sim {
  public bool FormalRun=true;
  public int RobotKind,DroneKind,LastVisibleEventDay;
  public bool CanEvaluate {get{return FormalRun&&!CaseId.StartsWith("标准")&&Day==137&&Finished&&Records.Count==137&&Records.Select(x=>x.day).Distinct().Count()==137&&Records.All(x=>x.day>=1&&x.day<=137);}}
  public void MarkRandomEventVisible(){if(RandomEventsEnabled&&RandomEventOwned)LastVisibleEventDay=Day;}
 }
 public partial class PrototypeUI {
  RectTransform menuLayer,experienceLayer,guideLayer,assistantLayer;bool menuOpen,equipmentOpen,chatOpen,guideOpen,pendingNewRun;
  bool guideOnStart=true;string formalReturn="";Button evaluationButton;
  bool OverlayStopsClock {get{return menuOpen||equipmentOpen||chatOpen||guideOpen&&!GuideAllowsClock;}}
  string DayText(int day){return "第"+day+"天";}
  string DayOfDate(string date){int i=Array.FindIndex(sim.Data.weather,x=>x.date==date);return i>=0?DayText(i+1):"当日";}
  string VisibleText(string text){if(sim==null||string.IsNullOrEmpty(text))return text;return System.Text.RegularExpressions.Regex.Replace(text,@"2020-\d{2}-\d{2}",m=>DayOfDate(m.Value));}
  bool ExperienceCheckMode(){return Environment.GetCommandLineArgs().Any(x=>x.StartsWith("--")&&x.EndsWith("check")||x=="--smoke");}
  void PreserveLegacyCheckpoint(){string path=Path.Combine(Application.persistentDataPath,"LatestCheckpoint","session.json");if(!File.Exists(path))return;try{string raw=File.ReadAllText(path);if(raw.Contains(Sim.Algorithm))return;string dir=Path.Combine(Application.persistentDataPath,"History","LegacyBeforeV30");Directory.CreateDirectory(dir);string backup=Path.Combine(dir,"session.json");if(!File.Exists(backup))File.Copy(path,backup);}catch{}}
  string CheckpointSlot {get{return sim.FormalRun?"LatestCheckpoint":"LatestPractice";}}
  void OnApplicationQuit(){if(sim!=null&&!ExperienceCheckMode()&&(sim.Prepared||sim.Records.Count>0||sim.WorkOpen)){try{sim.Save(Path.Combine(Application.persistentDataPath,CheckpointSlot));}catch{}}}
  void BuildExperience(){
   PreserveLegacyCheckpoint();guideOnStart=PlayerPrefs.GetInt("GuideOnStart",1)==1;
   experienceLayer=Rect(root,"ExperienceDialogs",0,0,1920,1080);menuLayer=Rect(root,"StartMenu",0,0,1920,1080);assistantLayer=Rect(root,"QingHeLayer",0,0,1920,1080);guideLayer=Rect(root,"GuideLayer",0,0,1920,1080);
   BuildMascot();BuildCommandOverlay();if(!ExperienceCheckMode())ShowStartMenu();
  }
  void ShowStartMenu(){if(busy)return;if(sim.FormalRun&&(sim.Prepared||sim.Records.Count>0||sim.WorkOpen)&&!ExperienceCheckMode())sim.Save(Path.Combine(Application.persistentDataPath,"LatestCheckpoint"));CloseEquipment();CloseChat();CloseGuide();menuOpen=true;Clear(menuLayer);menuLayer.gameObject.SetActive(true);mascot.gameObject.SetActive(false);
   DrawCommandMenu();
  }
  void CloseMenu(){RestoreWorkbenchFromMenu();menuOpen=false;menuLayer.gameObject.SetActive(false);mascot.gameObject.SetActive(true);}
  void ShowPracticeMenu(){Clear(menuLayer);Panel(menuLayer,"Dim",0,0,1920,1080,new Color(.015f,.045f,.08f,.78f));var p=Panel(menuLayer,"PracticeMenu",480,150,960,780,surface);Glass(p);Label(p,"生长阶段练习",40,30,840,60,36,white);Label(p,"练习记录独立保存，正式周期进度不变",42,103,830,38,22,muted);for(int i=0;i<5;i++){int day=Sim.Nodes[i],lesson=i;Button(p,Sim.Stage(day)+" · "+DayText(day),42,180+i*90,876,62,()=>{if(sim.FormalRun){formalReturn=sim.Snapshot();sim.Save(Path.Combine(Application.persistentDataPath,"LatestCheckpoint"));}CloseMenu();StartCoroutine(EnterStandard(day,lesson));},i==0);}Button(p,"故障处理演练",42,612,876,43,()=>{CloseMenu();StartCoroutine(BeginFaultPractice());});Button(p,"返回主菜单",42,667,876,55,ShowStartMenu);}
  void ShowSettings(){Clear(menuLayer);Panel(menuLayer,"Dim",0,0,1920,1080,new Color(.015f,.045f,.08f,.8f));var p=Panel(menuLayer,"Settings",560,250,800,580,surface);Glass(p);Label(p,"设置",38,28,720,50,36,white);Label(p,"画面：窗口模式 · 60帧目标\n操作：滚轮缩放 · 点击田块与设备\n助手：拖动青禾调整位置 · 点击打开答疑",40,110,720,150,23,white);Button(p,guideOnStart?"新周期教学：开启":"新周期教学：关闭",40,300,720,55,()=>{guideOnStart=!guideOnStart;PlayerPrefs.SetInt("GuideOnStart",guideOnStart?1:0);PlayerPrefs.Save();ShowSettings();});Button(p,"DeepSeek 直连设置",40,378,720,55,ShowAiSettings);Button(p,"返回主菜单",40,462,720,55,ShowStartMenu);}
  void StartNewCycle(int robotType,int droneType){ResetManagementContext();evaluationStartDay=1;if(sim.Records.Count>0||sim.Prepared||sim.WorkOpen)sim.Save(Path.Combine(Application.persistentDataPath,"History",sim.RunId));sim=new Sim(sim.Data);sim.TeachingMode=false;EnsureOperations();sim.FormalRun=true;sim.RobotKind=robotType;sim.DroneKind=droneType;formalReturn="";comparisons=null;draftDay=-1;pendingTarget=0;selected=0;EnableLiveEvents();RememberDay();ApplyEquipmentModels();CloseMenu();OpenView("总体");if(guideOnStart)BeginGuide("基础");}
  void OpenEvaluation(){if(!sim.CanEvaluate){Notify("完成正式周期137天并结算后解锁");return;}OpenView("报告");}
  void UpdateExperience(){if(evaluationButton!=null){evaluationButton.interactable=sim.CanEvaluate;evaluationButton.GetComponentInChildren<Text>(true).color=sim.CanEvaluate?white:muted;evaluationButton.GetComponentInChildren<Text>(true).text=sim.CanEvaluate?"周期评估":"周期评估 · 未解锁";}if(guideOpen&&!faultLesson&&sim.WorkOpen){CloseGuide();OpenFaultDesk();Notify("监测发现告警，请先完成故障工单");}UpdateGuide();UpdateEquipmentPreview();}
  void ReturnFormalRun(){if(!string.IsNullOrEmpty(formalReturn)){sim=Sim.Restore(formalReturn);formalReturn="";comparisons=null;ApplyEquipmentModels();OpenView("总体");}else {LoadFormalCheckpoint();}}
  void LoadFormalCheckpoint(){try{sim=Sim.Restore(File.ReadAllText(Path.Combine(Application.persistentDataPath,"LatestCheckpoint","session.json")));if(!sim.FormalRun){ShowStartMenu();return;}comparisons=null;ApplyEquipmentModels();OpenView("总体");}catch{ShowStartMenu();}}
  Color[] zoneColors={new Color(.25f,.85f,.96f),new Color(.38f,.6f,1),new Color(.52f,.85f,.61f),new Color(.98f,.72f,.38f),new Color(.77f,.57f,.96f),new Color(.98f,.48f,.6f)};
  void AllocationChart(){PTitle("计划供水分布");double[] amounts=sim.Zones.Select(z=>Math.Max(0,z.allocated)).ToArray();double total=amounts.Sum();var plot=Rect(detailContent,"AllocationChart",22,cy,220,220).gameObject.AddComponent<AllocationGraphic>();plot.values=amounts;plot.colors=zoneColors;plot.raycastTarget=false;
   var center=Number(detailContent,total>0?F(total):"0.00",53,cy+80,158,45,31,teal);center.alignment=TextAnchor.MiddleCenter;var unit=Label(detailContent,"计划总量 m³",53,cy+129,158,26,15,muted);unit.alignment=TextAnchor.MiddleCenter;
   if(total<=1e-8)Label(detailContent,"今日暂无供水计划",268,cy+40,286,64,23,muted);
   else for(int i=0;i<6;i++){Panel(detailContent,"Legend_"+i,266,cy+i*35+6,9,9,zoneColors[i]);Label(detailContent,sim.Zones[i].id+"田",286,cy+i*35,52,26,17,white);var v=Label(detailContent,F(amounts[i])+" m³  · "+F(amounts[i]/total*100)+"%",338,cy+i*35,226,26,17,zoneColors[i]);v.alignment=TextAnchor.MiddleRight;}cy+=240;
  }
  void SupplyComparison(){PTitle("建议与计划对比");double maximum=Math.Max(1,sim.Zones.Max(z=>Math.Max(sim.DecisionVolume(z,sim.ActualStrategy),z.allocated)));for(int i=0;i<6;i++){var z=sim.Zones[i];Label(detailContent,z.id+"田",22,cy,45,42,17,white);Panel(detailContent,"Demand",78,cy+2,(float)(365*sim.DecisionVolume(z,sim.ActualStrategy)/maximum),9,Alpha(zoneColors[i],.35f));Panel(detailContent,"Planned",78,cy+17,(float)(365*z.allocated/maximum),9,zoneColors[i]);var t=Label(detailContent,F(z.allocated)+" m³",446,cy,122,35,17,white);t.alignment=TextAnchor.MiddleRight;cy+=40;}PNote("浅色：建议量　实色：计划量");}
  void DeliveryChart(){PTitle("分区供水进度");foreach(var z in sim.Zones){double f=z.allocated>1e-8?Math.Min(1,z.delivered/z.allocated):0;Label(detailContent,z.id+"田",22,cy,45,30,17,white);Panel(detailContent,"Track",79,cy+6,292,10,line);Panel(detailContent,"Fill",79,cy+6,(float)(292*f),10,teal);var t=Label(detailContent,F(z.delivered)+" / "+F(z.allocated)+" m³",380,cy,188,30,17,white);t.alignment=TextAnchor.MiddleRight;cy+=38;}}
  void CycleResultCharts(){var summary=sim.Summary();PTitle("当前周期结果");PKV("累计用水",F(summary.volume)+" m³");PKV("缺水越阈占比",F(summary.stress*100)+" %");PTitle("各田缺水天数");int max=Math.Max(1,summary.stressDays.Max());for(int i=0;i<6;i++){Label(detailContent,sim.Zones[i].id+"田",22,cy,45,29,17,white);Panel(detailContent,"RiskDays",80,cy+5,365f*summary.stressDays[i]/max,12,zoneColors[i]);Label(detailContent,summary.stressDays[i]+" 天",466,cy,100,29,17,white);cy+=35;}PSeparator();}
  void BaselineCharts(){if(comparisons==null)return;PTitle("基准策略用水对比");double max=Math.Max(1,comparisons.Max(x=>x.volume));for(int i=0;i<comparisons.Count;i++){var c=comparisons[i];Label(detailContent,c.strategy,22,cy,45,31,18,white);Panel(detailContent,"StrategyWater",80,cy+7,(float)(320*c.volume/max),13,zoneColors[i]);var t=Label(detailContent,F(c.volume)+" m³",406,cy,160,31,17,white);t.alignment=TextAnchor.MiddleRight;cy+=42;}PSeparator();}
  void WeatherChart(){PTitle("三日降雨预报");var data=Enumerable.Range(0,Math.Min(3,138-sim.Day)).Select(k=>sim.ForecastFor(sim.Day,sim.Day+k)).ToArray();double max=Math.Max(1,data.Where(x=>x!=null).Select(x=>x.rain_mm).DefaultIfEmpty(0).Max()*1.2);Plot(detailContent,40,cy+30,500,100,0,data.Select(x=>x==null?0:x.rain_mm).ToArray(),max).showThreshold=false;for(int i=0;i<data.Length;i++){Label(detailContent,(i==0?"今天":i==1?"明天":"后天")+" · "+(data[i]==null?"暂无":F(data[i].rain_mm)+" mm"),40+i*168,cy+141,163,29,16,white);}cy+=190;}
 }
 public class AllocationGraphic:SafeGraphic {
  public double[] values=new double[0];public Color[] colors=new Color[0];
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();float size=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height);Vector2 center=new Vector2(size/2,-size/2);float outer=size*.46f,inner=outer*.73f;double sum=values.Sum();if(sum<=1e-8){Arc(vh,center,inner,outer,0,360,new Color(.2f,.5f,.65f,.17f));return;}float angle=0;for(int i=0;i<values.Length;i++){float span=(float)(360*values[i]/sum);if(span>0)Arc(vh,center,inner,outer,angle+.6f,Math.Max(0,span-1.2f),colors[i%colors.Length]);angle+=span;}}
  static void Arc(VertexHelper vh,Vector2 c,float inner,float outer,float start,float span,Color color){for(float a=0;a<span;a+=3){float x=(90-start-a)*Mathf.Deg2Rad,y=(90-start-Math.Min(a+3,span))*Mathf.Deg2Rad;int n=vh.currentVertCount;foreach(var p in new[]{c+new Vector2(Mathf.Cos(x),Mathf.Sin(x))*inner,c+new Vector2(Mathf.Cos(x),Mathf.Sin(x))*outer,c+new Vector2(Mathf.Cos(y),Mathf.Sin(y))*outer,c+new Vector2(Mathf.Cos(y),Mathf.Sin(y))*inner}){var v=UIVertex.simpleVert;v.position=p;v.color=color;vh.AddVert(v);}vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}}
 }
}
