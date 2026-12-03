using System;
using System.Linq;
using System.Collections.Generic;
namespace Irrigation {
 public enum WorkStage { Reported, Inspecting, Diagnosed, Repairing, AwaitingRetest, Retesting, Verified, Closed }
 [Serializable] public class FaultWorkOrder {
  public string id,key,target,diagnosis="",result="",batchBefore="",batchAfter="",trust="停用",retestDetail="";
  public int day,inspectionRobot=-1,repairRobot=-1,retestRobot=-1;public WorkStage stage;public double deliveredBefore,oldTheta,newTheta,meterResidual;
 }
 [Serializable] public class DispatchRecord {public string id,task,orderId,robot,drone,result;public int day;public double atSeconds;}
 [Serializable] public class WorkOrderExport {public FaultWorkOrder[] orders;public DispatchRecord[] dispatches;}
 public partial class Sim {
  public bool OperationsEnabled;public FaultWorkOrder WorkOrder;public List<FaultWorkOrder> WorkOrders=new List<FaultWorkOrder>();public List<DispatchRecord> Dispatches=new List<DispatchRecord>();
  bool authorizedReset;public int OperationsRoleVersion;
  public bool WorkOpen {get{return OperationsEnabled&&WorkOrder!=null&&WorkOrder.stage!=WorkStage.Closed;}}
  public bool SoilReadingUsable(int zone){return !WorkOpen||!(WorkOrder.key=="offline"||WorkOrder.key=="probe"&&zone==0)||WorkOrder.stage==WorkStage.Verified;}
  public bool WeatherReadingUsable {get{return !WorkOpen||WorkOrder.key!="offline"||WorkOrder.stage==WorkStage.Verified;}}
  public bool FlowReadingUsable {get{return !WorkOpen||WorkOrder.key=="probe"||WorkOrder.stage==WorkStage.Verified;}}
  public static string FaultTarget(string key){return key=="pump"?"泵站":key=="valve"?"C田阀门":key=="leak"?"主管管道":key=="probe"?"A田探头":"移动监测站通信";}
  public static string StageLabel(WorkStage s){return new[]{"待派遣排查","排查中","已诊断 · 待检修","检修中","待重新测量","复测中","复测通过 · 待恢复","已恢复"}[(int)s];}
  public static string RobotLabel(int kind){return kind==0?"R1 巡检机器人":"R2 检修机器人";}
  public void CaptureWorkOrder(){if(!OperationsEnabled||!(HasFault||ProbeDrift&&EventState=="active")||EventKey=="hot"||EventKey=="quota")return;if(WorkOpen)return;
   WorkOrder=new FaultWorkOrder{id=RunId.Substring(0,8)+"-W"+(WorkOrders.Count+1).ToString("000"),key=EventKey,target=FaultTarget(EventKey),day=Day,stage=WorkStage.Reported,deliveredBefore=DailyZone,batchBefore=Sample==null?"":Sample.id,oldTheta=Sample!=null&&Sample.zones!=null?Sample.zones[0].theta:0};WorkOrders.Add(WorkOrder);Stop("设备告警 · 等待派遣排查");HasFault=true;Invalidate("故障工单创建；受影响数据停用");Status="故障待排查";
  }
  public bool CompatibleRobot(int kind,string task,out string reason){reason="";if(!WorkOpen){reason="当前没有待处理工单";return false;}if(kind<0||kind>1){reason="请选择地面检修机器人";return false;}
   if(task!="排查"&&task!="检修"&&task!="复测"){reason="请选择排查、检修或复测任务";return false;}int needed=task=="检修"?1:0;if(kind==needed)return true;reason=task=="检修"?"检修需要R2，R1只负责检查和测量":"排查和复测需要R1，R2只负责维修";return false;
  }
  public bool BeginWork(string task,int robot){LastError="";string why;if(!CompatibleRobot(robot,task,out why)){LastError=why;return false;}var expected=task=="排查"?WorkStage.Reported:task=="检修"?WorkStage.Diagnosed:WorkStage.AwaitingRetest;if(task=="检修"&&robot==WorkOrder.inspectionRobot){LastError="排查与检修必须由不同设备完成";return false;}if(WorkOrder.stage!=expected){LastError="请按工单步骤完成上一项任务";return false;}
   WorkOrder.stage=task=="排查"?WorkStage.Inspecting:task=="检修"?WorkStage.Repairing:WorkStage.Retesting;if(task=="排查")WorkOrder.inspectionRobot=robot;else if(task=="检修")WorkOrder.repairRobot=robot;else WorkOrder.retestRobot=robot;
   Dispatches.Add(new DispatchRecord{id="J"+(Dispatches.Count+1).ToString("000"),task=task,orderId=WorkOrder.id,robot=RobotLabel(robot),day=Day,atSeconds=ClockSeconds,result="执行中"});Log("派遣 "+RobotLabel(robot)+" 执行"+task);return true;
  }
  void EndDispatch(string result){if(Dispatches.Count>0)Dispatches.Last().result=result;}
  public bool FinishInspection(){if(!WorkOpen||WorkOrder.stage!=WorkStage.Inspecting)return false;WorkOrder.diagnosis=WorkOrder.key=="pump"?"泵组出力下降，供水反馈异常":WorkOrder.key=="valve"?"C田阀门指令与反馈不一致":WorkOrder.key=="leak"?"主管流量差额异常，存在漏水":WorkOrder.key=="probe"?"A田探头漂移，异常读数已隔离":"监测站通信中断，实时数据不可用";WorkOrder.stage=WorkStage.Diagnosed;EndDispatch("排查完成");return true;}
  public bool FinishRepair(){if(!WorkOpen||WorkOrder.stage!=WorkStage.Repairing)return false;authorizedReset=true;try{ResetFault();}finally{authorizedReset=false;}if(LastError!=""){WorkOrder.stage=WorkStage.Diagnosed;EndDispatch("检修核对失败");return false;}
   if(WorkOrder.key=="pump")PumpRate=60;HasFault=true;WorkOrder.stage=WorkStage.AwaitingRetest;WorkOrder.trust="待复测";WorkOrder.result="检修完成，受影响数据尚未恢复使用";EndDispatch("检修完成，待复测");Status="检修完成 · 待重新测量";return true;
  }
  public bool FinishRetest(){if(!WorkOpen||WorkOrder.stage!=WorkStage.Retesting)return false;LastError="";WorkOrder.meterResidual=DailySource-Zones.Sum(z=>z.delivered)-DailyLeak;bool ok=ReconcileMeters()&&Math.Abs(WorkOrder.meterResidual)<=1e-6;
   if(WorkOrder.key=="probe"||WorkOrder.key=="offline"){NewSample();Observe();bool valid=Sample!=null&&(WorkOrder.key=="probe"?Sample.zones[0].valid:Sample.zones.All(x=>x.valid));ok&=valid;WorkOrder.batchAfter=Sample==null?"":Sample.id;WorkOrder.newTheta=Sample==null?0:Sample.zones[0].theta;if(WorkOrder.key=="offline"){StationWeather=null;ok&=CaptureStationWeather();}WorkOrder.retestDetail="R1独立采集新批次，检查读数有效性、通信与累计水量";}
   else{var reading=DeviceSimulator.Read(this);ok&=Math.Abs(reading.flow_source_m3h)<=1e-9&&ValveCommands.All(v=>!v)&&ValveFeedbacks.All(v=>!v);WorkOrder.retestDetail="R1复测停机流量、阀门反馈及总表/分表累计水量";}
   if(!ok){WorkOrder.stage=WorkStage.AwaitingRetest;WorkOrder.result="复测未通过，数据继续停用";EndDispatch("复测未通过");LastError=WorkOrder.result;return false;}WorkOrder.stage=WorkStage.Verified;WorkOrder.trust="有效";WorkOrder.result="复测通过";EndDispatch("复测通过");Status="复测通过 · 待确认恢复";return true;
  }
  public void NormalizeWorkAfterLoad(){if(WorkOrder!=null&&string.IsNullOrEmpty(WorkOrder.id))WorkOrder=null;UpgradeOperationsRoles();if(!WorkOpen)return;int index=WorkOrders.FindIndex(x=>x.id==WorkOrder.id);if(index>=0)WorkOrders[index]=WorkOrder;if(WorkOrder.stage==WorkStage.Inspecting)WorkOrder.stage=WorkStage.Reported;else if(WorkOrder.stage==WorkStage.Repairing)WorkOrder.stage=WorkStage.Diagnosed;else if(WorkOrder.stage==WorkStage.Retesting)WorkOrder.stage=WorkStage.AwaitingRetest;foreach(var job in Dispatches.Where(x=>x.orderId==WorkOrder.id&&x.result=="执行中"))job.result="中断，待重新派遣";HasFault=true;Stop("故障工单待继续处理");}
  public void ExportOperations(string directory){System.IO.File.WriteAllText(System.IO.Path.Combine(directory,"work_orders.json"),UnityEngine.JsonUtility.ToJson(new WorkOrderExport{orders=WorkOrders.ToArray(),dispatches=Dispatches.ToArray()},true),System.Text.Encoding.UTF8);}
  public bool RestoreWork(){if(!WorkOpen||WorkOrder.stage!=WorkStage.Verified){LastError="完成复测后才能恢复运行";return false;}HasFault=false;NextRandomEventDay=Math.Max(NextRandomEventDay,Day+8);WorkOrder.stage=WorkStage.Closed;WorkOrder.result="工单完成，已供水量保留";Invalidate("故障闭环完成，重新安排剩余任务");LastError="";return true;}
 }
}
