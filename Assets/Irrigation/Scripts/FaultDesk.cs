using System;
using System.Linq;
using System.Collections;
using UnityEngine;
namespace Irrigation {
 public partial class PrototypeUI {
  int selectedAgentKind,activeRobotKind=-1,activeDroneKind=-1;string dispatchPurpose="巡检";bool patrolDispatchApproved;Transform repairRobot,surveyDrone;
  void EnsureOperations(){if(sim==null)return;sim.OperationsEnabled=true;sim.UpgradeOperationsRoles();sim.CaptureWorkOrder();}
  void OpenFaultDesk(){OpenView("故障");}
  void DispatchPatrol(){if(sim.WorkOpen){OpenFaultDesk();return;}dispatchPurpose="巡检";OpenEquipment();}
  void DispatchFault(string task){dispatchPurpose=task;OpenEquipment();}
  void FaultDesk(){PTitle("故障处置中心");EnsureOperations();
   if(!sim.WorkOpen){PKV("当前工单","无待处理故障",teal);PNote("告警出现后，在这里派遣机器人完成排查、检修和复测。");if(sim.WorkOrder!=null){PKV("最近工单",sim.WorkOrder.target);PKV("处理结果",sim.WorkOrder.result);}PButton("查看任务调度",()=>OpenView("排程"));return;}
   var c=sim.WorkOrder;PKV("告警对象",c.target,red);PKV("工单状态",Sim.StageLabel(c.stage),c.stage==WorkStage.Verified?teal:orange);PKV("受影响数据",c.key=="probe"?"A田含水率":c.key=="offline"?"监测站实时数据":"供水反馈与实时流量");PKV("数据可用状态",c.trust,c.trust=="有效"?teal:red);
   PSeparator();string[] steps={"派遣排查","现场诊断","派遣检修","独立复测","恢复运行"};int stage=c.stage==WorkStage.Reported||c.stage==WorkStage.Inspecting?0:c.stage==WorkStage.Diagnosed?2:c.stage==WorkStage.Repairing?2:c.stage==WorkStage.AwaitingRetest||c.stage==WorkStage.Retesting?3:4;
   for(int i=0;i<steps.Length;i++){var col=i<stage?teal:i==stage?orange:muted;PKV((i+1)+"  "+steps[i],i<stage?"已完成":i==stage?"当前步骤":"等待",col);}PSeparator();
   if(c.stage==WorkStage.Reported){PNote("异常数据已停用。先派R1巡检机器人到现场排查。",red);PButton("选择机器人 · 派遣排查",()=>DispatchFault("排查"),true);}
   else if(c.stage==WorkStage.Inspecting||c.stage==WorkStage.Repairing||c.stage==WorkStage.Retesting)PNote("机器人正在执行任务，请观察场景中的移动与作业。",teal);
   else if(c.stage==WorkStage.Diagnosed){PTitle("现场诊断");PNote(c.diagnosis,orange);PKV("排查设备",Sim.RobotLabel(c.inspectionRobot));PKV("检修设备","R2 检修机器人");PButton("选择机器人 · 执行检修",()=>DispatchFault("检修"),true);}
   else if(c.stage==WorkStage.AwaitingRetest){PNote("检修已完成。受影响数据仍停用，需要R1重新测量。",orange);PButton("派遣R1 · 独立复测",()=>DispatchFault("复测"),true);}
   else if(c.stage==WorkStage.Verified){PNote(c.retestDetail,teal);PKV("复测结论",c.result,teal);if(c.batchAfter!=""){PKV(c.key=="probe"?"原异常读数 · 已隔离":"中断前历史读数",F(c.oldTheta*100)+" %",red);PKV("新测量批次",c.batchAfter);PKV("复测含水率",F(c.newTheta*100)+" %");}else PKV("计量核对差额",c.meterResidual.ToString("E2")+" m³");PButton("确认复测结果 · 恢复运行",()=>{if(sim.RestoreWork()){Notify("故障工单已完成，请重排剩余供水");Refresh();}else detailNote=sim.LastError;},true);}
   PKV("已保留的实供量",F(sim.DailyZone)+" m³");PSeparator();PTitle("本次派遣记录");foreach(var job in sim.Dispatches.Where(x=>x.orderId==c.id))PNote(job.robot+" · "+job.task+" · "+job.result);
  }
  IEnumerator RunFaultMission(string task,int kind){if(busy||!sim.BeginWork(task,kind)){Notify(sim.LastError);yield break;}busy=true;activeRobotKind=kind;OpenView("故障");Transform actor=kind==0?robot:repairRobot;yield return DeployFromStation(actor,null);Vector3 start=GroundLaunch;Vector3 target=sim.WorkOrder.key=="valve"?valves[2].position:sim.WorkOrder.key=="probe"?fields[0].position:sim.WorkOrder.key=="offline"?station.position:GameObject.Find(sim.WorkOrder.key=="leak"?"MainPipe":"Pump").transform.position;target.y=.55f;target.z=sim.WorkOrder.key=="offline"?GroundLaunch.z:sim.WorkOrder.key=="probe"||sim.WorkOrder.key=="valve"||sim.WorkOrder.key=="leak"?.9f:target.z+2;Vector3[] path={start,new Vector3(start.x,.55f,0),new Vector3(target.x,.55f,0),target,new Vector3(target.x,.55f,0),new Vector3(start.x,.55f,0),start};groundMission=path;float duration=task=="排查"?5:task=="检修"?6:5,elapsed=0;
   while(elapsed<duration){elapsed+=Time.unscaledDeltaTime;MovePatrol(actor,path,Mathf.Clamp01(elapsed/duration));Notify(Sim.RobotLabel(kind)+" · "+task+"中");yield return null;}yield return ReturnToStation(actor,null);
   groundMission=null;bool ok=task=="排查"?sim.FinishInspection():task=="检修"?sim.FinishRepair():sim.FinishRetest();busy=false;activeRobotKind=-1;Notify(ok?task+"完成":sim.LastError);Refresh();
  }
  void SelectFleet(bool air,int kind){selectedAgentKind=kind;OpenView(air?"无人机":"机器人");}
  void FleetTag(Transform actor,string title,bool air,int kind){if(actor==null||!actor.gameObject.activeInHierarchy)return;var point=cam.WorldToViewportPoint(actor.position+Vector3.up*1.5f);var b=Button(mapLabels,title,Mathf.Clamp(point.x*mapView.rect.width,360,1252)-26,(1-point.y)*mapView.rect.height-28,52,26,()=>SelectFleet(air,kind),(air?activeDroneKind:activeRobotKind)==kind);b.GetComponentInChildren<UnityEngine.UI.Text>().fontSize=14;}
  void FleetDetail(){bool air=view=="无人机";PTitle(EquipmentName(air,selectedAgentKind));PKV("当前状态",(air?activeDroneKind:activeRobotKind)==selectedAgentKind?"任务执行中":"移动站内待命");PNote(EquipmentRole(air,selectedAgentKind));PButton("进入任务派遣",()=>OpenView("排程"));if(sim.WorkOpen)PButton("前往故障处置",OpenFaultDesk);}
  void DrawMissionControls(){PTitle("巡检任务派遣");PKV("本次地面设备",EquipmentName(false,sim.RobotKind));PKV("本次空中设备",EquipmentName(true,sim.DroneKind));PButton("选择设备 · 派遣联合巡检",DispatchPatrol,true,!sim.Finished&&!sim.WorkOpen);PSeparator();}
 }
}
