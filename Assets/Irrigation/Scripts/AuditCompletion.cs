using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace Irrigation {
 [Serializable] public class PlanApproval { public int day,version; public string who; public double atSeconds;public double[] totalM3;public int[] order; }
 [Serializable] public class DeviceMessage {public int epoch,sequence,version,day;public double source,zone,leak;public string result;}
 public partial class Sim {
  public bool BaselineNoMiss; public double QuotaRestore=600,ObservationSigma=0;public uint RandomState=1;public int LastAcceptedSequence;
  public List<PlanApproval> Approvals=new List<PlanApproval>();public List<DeviceMessage> Messages=new List<DeviceMessage>();
  public List<SampleBatch> SampleHistory=new List<SampleBatch>();
  public void KeepSample(){int i=SampleHistory.FindIndex(x=>x.id==Sample.id);if(i<0)SampleHistory.Add(Sample);else SampleHistory[i]=Sample;}
  public double NormalNoise(){if(ObservationSigma==0)return 0;return Math.Sqrt(-2*Math.Log(Uniform()))*Math.Cos(2*Math.PI*Uniform());}
  double Uniform(){if(RandomState==0)RandomState=1;RandomState^=RandomState<<13;RandomState^=RandomState>>17;RandomState^=RandomState<<5;return (RandomState+1.0)/(uint.MaxValue+2.0);}
  public static bool ValidWeather(WeatherDay w){return w!=null&&new[]{w.Tmax_C,w.Tmin_C,w.RHmax_pct,w.RHmin_pct,w.u2_m_s,w.Rn_MJ_m2_d,w.rain_mm}.All(x=>!double.IsNaN(x)&&!double.IsInfinity(x))&&!double.IsNaN(w.Tmax_C)&&!double.IsInfinity(w.Tmax_C)&&w.Tmax_C>=w.Tmin_C&&w.Tmin_C>=0&&w.Tmax_C<=45&&w.RHmin_pct>=0&&w.RHmax_pct<=100&&w.RHmax_pct>=w.RHmin_pct&&w.u2_m_s>=0&&w.u2_m_s<=10&&w.Rn_MJ_m2_d>=-5&&w.Rn_MJ_m2_d<=30&&w.rain_mm>=0&&!double.IsNaN(w.rain_mm)&&!double.IsNaN(w.Rn_MJ_m2_d)&&!double.IsNaN(w.u2_m_s);}
  public void CaptureApproval(string who){foreach(var z in Zones)z.approvedM3=z.allocated;Approvals.Add(new PlanApproval{day=Day,version=PlanVersion,who=who,atSeconds=ClockSeconds,totalM3=Zones.Select(z=>z.allocated).ToArray(),order=Order.ToArray()});}
  public bool AcceptDeviceCommand(int epoch,int sequence,int version){
   string result=epoch!=SessionEpoch?"拒绝旧会话":sequence<=LastAcceptedSequence?"拒绝重复或乱序命令":version!=ApprovedVersion?"拒绝失效版本":!Approved||HasFault||Offline?"拒绝未授权或离线命令":"已接收";
   Messages.Add(new DeviceMessage{epoch=epoch,sequence=sequence,version=version,day=Day,source=SourceMeter,zone=ZoneMeter,leak=LeakMeter,result=result});
   if(result!="已接收"){LastError=result;Log(result);return false;}LastAcceptedSequence=CommandSeq=sequence;return true;
  }
  public bool ReconcileMeters(){bool ok=Math.Abs(SourceMeter-ZoneMeter-LeakMeter)<=1e-6&&Math.Abs(DailyZone-Zones.Sum(z=>z.delivered))<=1e-6;
   Messages.Add(new DeviceMessage{epoch=SessionEpoch,sequence=CommandSeq,version=PlanVersion,day=Day,source=SourceMeter,zone=ZoneMeter,leak=LeakMeter,result=ok?"重连累计表量一致":"重连计量不一致"});return ok;
  }
  public void MoveTask(int index,int offset){if(Running&&!Paused||index<0||index>=Order.Count)return;if(Paused)Stop("编辑供水顺序");int target=index+offset;if(target<0||target>=Order.Count)return;int id=Order[index];Order.RemoveAt(index);Order.Insert(target,id);Approved=false;ApprovedVersion=-1;PlanVersion++;Log("人工调整分区顺序；需重新批准。");}
  public void ExplainUnmet(){
   double reserved=Zones.Sum(z=>Math.Max(0,z.allocated-z.delivered));
   foreach(var z in Zones){double action=DecisionVolume(z,ActualStrategy),gap=Math.Max(0,action-z.allocated);var why=new List<string>();
    if(action<=1e-7){z.unmetReason=DecisionReason(z,ActualStrategy);continue;}
    if(gap<=1e-6){z.unmetReason="本次建议供水已安排";continue;}
    if(Array.IndexOf(Zones,z)==ValveFault)why.Add("阀门故障，等待检修");
    if(HardRemaining(z)<=Math.Max(0,z.allocated-z.delivered)+1e-6)why.Add("已达单区供水上限");
    if(DailySource+reserved>=Quota-1e-6)why.Add("今日剩余额度不足");
    if(ClockSeconds+reserved/PumpRate*3600>=36000-1e-6)why.Add("今日供水时段不足");
    if(why.Count==0)why.Add("按缺水紧迫程度分配，剩余部分待补");z.unmetReason=string.Join("；",why.ToArray());
   }
  }
  public ComparisonResult CompleteSummary(ComparisonResult r){
   r.stressDays=new int[6];r.dryStreak=new int[6];int[] streak=new int[6];double[] severe=new double[6];
   foreach(var d in Records)for(int i=0;i<6;i++){var z=d.zones[i];if(z.dend>z.actualRaw)r.stressDays[i]++;severe[i]+=Areas[i]*Math.Max(0,z.dend/Math.Max(1e-9,z.actualRaw)-1);streak[i]=z.actualM3<=1e-8?streak[i]+1:0;r.dryStreak[i]=Math.Max(r.dryStreak[i],streak[i]);r.loss+=(1-E)*z.actualM3;r.drainage+=z.dp*Areas[i]/1000;r.maxExecutionError=Math.Max(r.maxExecutionError,z.executionError);}
   r.severity=severe.Sum()/Areas.Sum();r.worstZone=Enumerable.Range(0,6).OrderByDescending(i=>r.stressDays[i]).ThenByDescending(i=>severe[i]).First();return r;
  }
  public void ExportAudit(string dir){File.WriteAllText(Path.Combine(dir,"observation_history.json"),JsonUtility.ToJson(new ObservationFile{batches=SampleHistory.ToArray()},true));File.WriteAllText(Path.Combine(dir,"case_overrides.txt"),"BaselineNoMiss="+BaselineNoMiss+";ObservationSigma="+ObservationSigma+";Seed="+SampleSeed);File.WriteAllText(Path.Combine(dir,"approval_history.json"),JsonUtility.ToJson(new ApprovalFile{plans=Approvals.ToArray()},true));File.WriteAllText(Path.Combine(dir,"device_messages.json"),JsonUtility.ToJson(new MessageFile{messages=Messages.ToArray()},true));File.WriteAllText(Path.Combine(dir,"evaluation.json"),JsonUtility.ToJson(Summary(),true));}
 }
 [Serializable] public class ApprovalFile{public PlanApproval[] plans;}
 [Serializable] public class ObservationFile{public SampleBatch[] batches;}
 [Serializable] public class MessageFile{public DeviceMessage[] messages;}
 [Serializable] public class CompleteComparison{public ComparisonResult[] results;}
}


