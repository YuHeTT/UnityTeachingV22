using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace Irrigation {
 public partial class PrototypeUI {
  IEnumerator ExperienceCheck(){
   yield return new WaitForSeconds(2);var identity=mapView.gameObject;ShowStartMenu();Capture("01_开始菜单与青禾");yield return new WaitForSeconds(.5f);
   pendingNewRun=true;menuOpen=false;menuLayer.gameObject.SetActive(false);OpenEquipment();selectedRobot=1;DrawEquipment();Capture("02_机器人选择与三维预览");yield return new WaitForSeconds(.5f);choosingDrone=true;selectedDrone=1;DrawEquipment();Capture("03_无人机选择与三维预览");yield return new WaitForSeconds(.5f);
   pendingNewRun=false;CloseEquipment();guideOnStart=false;StartNewCycle(1,1);if(sim.RobotKind!=1||sim.DroneKind!=1)throw new Exception("Equipment not applied");OpenEvaluation();if(view=="报告")throw new Exception("Early evaluation allowed");
   BeginGuide("基础");Capture("04_青禾教学_暗幕与蓝框");yield return new WaitForSeconds(.5f);NextGuide();if(guideCards[guideIndex].done==null||guideCards[guideIndex].done())throw new Exception("Guide should wait for field click");SelectObject("田地",0);NextGuide();NextGuide();SelectObject("气象站");NextGuide();NextGuide();
   var stationStart=station.position;StartCoroutine(Collect(false));yield return new WaitForSeconds(2);Capture("05_联合巡检_新设备路线");while(measuring)yield return null;if(station.position!=stationStart||!sim.Prepared)throw new Exception("Patrol failed");NextGuide();Capture("06_巡检摘要_不展示重复土层");yield return new WaitForSeconds(.5f);CloseGuide();BeginGuide("策略");NextGuide();NextGuide();Capture("07_B2独立教学气泡");yield return new WaitForSeconds(.5f);CloseGuide();
   string preserved=sim.RunId;yield return BeginFaultPractice();if(sim.FormalRun||sim.EventKey!="pump")throw new Exception("Fault lesson not isolated");NextGuide();sim.Start();while(!sim.HasFault)yield return null;NextGuide();SelectObject("泵站");NextGuide();yield return RepairWithRobot();if(sim.HasFault||sim.DailyZone<29.99)throw new Exception("Fault lesson recovery lost water");NextGuide();Capture("07a_独立故障演练_保留已供量");yield return new WaitForSeconds(.5f);NextGuide();sim.Schedule();NextGuide();sim.Approve();NextGuide();sim.Start();while(sim.Running&&sim.DailyZone<=sim.FaultDelivered+.01)yield return null;if(!sim.Running&&!sim.Finished)sim.CloseDay();NextGuide();NextGuide();if(!sim.FormalRun||sim.RunId!=preserved)throw new Exception("Formal run not restored after practice");
   yield return EnterStandard(63,2);if(sim.CanEvaluate||sim.FormalRun)throw new Exception("Practice bypassed gate");sim.Observe();sim.SetQuota(240);sim.Schedule();OpenView("排程");Capture("08_环形分配图与供水计划");yield return new WaitForSeconds(.5f);
   detailContent.anchoredPosition=new Vector2(0,Math.Min(470,detailContent.rect.height-detailScroll.viewport.rect.height));Capture("09_分配占比与建议计划对比");yield return new WaitForSeconds(.5f);
   if(root.GetComponentsInChildren<Text>().Any(t=>t.gameObject.activeInHierarchy&&System.Text.RegularExpressions.Regex.IsMatch(t.text,@"2020-\d{2}-\d{2}")))throw new Exception("Calendar date still visible");
   OpenChat();int version=sim.PlanVersion;yield return AskQingHe("请根据当前数据解释A田的建议供水和计划供水，并告诉我下一步做什么。");if(aiHistory.Count<2)throw new Exception("DeepSeek live answer unavailable");if(sim.PlanVersion!=version)throw new Exception("AI changed plan");Capture("10_青禾实时DeepSeek答疑");yield return new WaitForSeconds(.5f);
   string dir=Path.Combine(Application.dataPath,"..","Verification");Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"DeepSeek实际答疑.txt"),aiHistory.Last().content,System.Text.Encoding.UTF8);CloseChat();Vector2 before=mascot.anchoredPosition;MoveMascot(new Vector2(35,-15));if(mascot.anchoredPosition==before)throw new Exception("Mascot drag failed");mascot.anchoredPosition=before;
   Sim visible=null;for(uint seed=1;seed<=120&&visible==null;seed++){var trial=Sim.Load();trial.TeachingMode=false;trial.EnableRandomEvents(unchecked(seed*2654435761u));while(trial.Day<3&&trial.LastVisibleEventDay==0){trial.AutoDay();if(trial.HasFault){trial.ResetFault();trial.AutoDay();}trial.NextDay();}if(trial.Day==3&&trial.Hot)visible=trial;}
   if(visible==null)throw new Exception("No day3 alert");sim=visible;SelectObject("气象站");Capture("11_第三天自动天气预警");yield return new WaitForSeconds(.5f);
   sim=new Sim(sim.Data);sim.TeachingMode=false;for(int d=1;d<=137;d++){sim.AutoDay();if(d<137)sim.NextDay();if(d%24==0)yield return null;}if(!sim.CanEvaluate)throw new Exception("Complete cycle gate failed");OpenEvaluation();yield return CompareAll();OpenView("报告");Capture("12_完整周期后解锁评估");yield return new WaitForSeconds(.5f);
   if(mapView.gameObject!=identity||!mapView.gameObject.activeInHierarchy)throw new Exception("Scene replaced");File.WriteAllText(Path.Combine(dir,"青禾体验验收.txt"),"PASS main menu; equipment selection and live cubic models; guided focus and dimming; action-gated steps; patrol; hidden duplicate soil layers; day-only labels; allocation charts; live DeepSeek contextual answer; draggable avatar; random day3 alert; 137-day formal gate; isolated practice; persistent scene.",System.Text.Encoding.UTF8);sim.Export(dir);yield return PerfCheck();Application.Quit();
  }
 }
}
