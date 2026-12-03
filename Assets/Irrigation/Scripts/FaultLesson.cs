using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace Irrigation {
 public partial class PrototypeUI {
  bool startingFaultPractice,faultLesson;
  IEnumerator BeginFaultPractice(){
   if(busy)yield break;
   if(sim.FormalRun){formalReturn=sim.Snapshot();if(!ExperienceCheckMode())sim.Save(Path.Combine(Application.persistentDataPath,"LatestCheckpoint"));}
   startingFaultPractice=true;yield return EnterStandard(87,3);startingFaultPractice=false;
   sim.RandomEventsEnabled=false;sim.FormalRun=false;sim.CaseId="标准故障演练";sim.Observe();
   if(!sim.SetManual(new double[]{90,0,0,0,0,0}))throw new InvalidOperationException(sim.LastError);
   sim.Inject("pump");sim.Approve();faultLesson=true;BeginGuide("故障");
  }
  void AddFaultCards(){
   guideCards.Add(new GuideCard("独立故障演练","这是独立的运维练习，正式周期进度已保留。","泵站","aside"));
   guideCards.Add(new GuideCard("启动供水","请启动供水，观察已供量并留意设备告警。","泵站","aside",()=>sim.WorkOpen,true));
   guideCards.Add(new GuideCard("进入故障处置","点击前往故障处置，查看待处理工单。","总体","aside",()=>view=="故障"));
   guideCards.Add(new GuideCard("派遣排查","请选择R1巡检机器人到泵站排查。机器人未完成检查前，故障原因尚未确认。","故障","aside",()=>sim.WorkOpen&&sim.WorkOrder.stage==WorkStage.Diagnosed));
   guideCards.Add(new GuideCard("派遣检修","查看现场诊断，再派R2执行检修。","故障","aside",()=>sim.WorkOrder.stage==WorkStage.AwaitingRetest));
   guideCards.Add(new GuideCard("独立复测","检修后数据仍停用。派R1使用独立测量设备复测。","故障","aside",()=>sim.WorkOrder.stage==WorkStage.Verified));
   guideCards.Add(new GuideCard("确认恢复","核对复测结果，再确认恢复运行。已供水量会保留。","故障","aside",()=>!sim.WorkOpen));
   guideCards.Add(new GuideCard("重排剩余供水","请生成恢复后的剩余供水计划。","排程","重排剩余供水",()=>sim.Planned));
   guideCards.Add(new GuideCard("批准新计划","核对新计划后重新批准。","排程","aside",()=>sim.Approved));
   guideCards.Add(new GuideCard("继续执行","继续剩余供水；没有剩余任务时完成日结。","泵站","aside",()=>sim.DailyZone>sim.FaultDelivered+.01||sim.Finished,true));
   guideCards.Add(new GuideCard("演练完成","你已完成排查、检修、复测和恢复。结束后返回正式运行。","总体","HUD_灌区态势"));
  }
 }
}
