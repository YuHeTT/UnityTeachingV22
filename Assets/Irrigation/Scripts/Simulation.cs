using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Globalization;
using UnityEngine;

namespace Irrigation {
 [Serializable] public class WeatherDay {
  public string date, source; public double Tmax_C,Tmin_C,RHmax_pct,RHmin_pct,u2_m_s,Rn_MJ_m2_d,rain_mm;
  public WeatherDay Copy(){ return (WeatherDay)MemberwiseClone(); }
 }
 [Serializable] public class Forecast : WeatherDay { public string issued_at,valid_date; public int lead_day; }
 [Serializable] public class WeatherFile { public WeatherDay[] weather; public Forecast[] forecasts; }
 [Serializable] public class Zone {
  public bool settled; public string id; public double area,thetaInit,truth,estimate,storage,zr=.3,d0,est0,thetaObs,need,allocated,delivered,et,dp,dend,raw,taw,ks;
  public string unmetReason="";public double obsCorrection,wetDeficit,approvedM3; public double thetaTruth,executedSeconds,actualRaw; public double storageResidual,seasonIn,seasonET,seasonDP,rootWater,initialStorage; public int lastWater=-1;
  public Zone Copy(){return (Zone)MemberwiseClone();}
 }
 [Serializable] public class ZoneDay {
  public string id;public double approvedM3,executionError,wetDeficit,ks,obsCorrection; public double actualRaw; public double d0,raw,need,plannedM3,actualM3,et,dp,dend,storageResidual;
 }
 [Serializable] public class DayRecord {
  public int day,planVersion; public string selectedStrategy,fallbackReason,sampleBatch,runId;public bool manualPlan;public double forecastET0; public string date,stage,strategy,approval,events;
  public double et0,rain,forecastRain,sourceM3,zoneM3,leakM3,meterResidual,pumpHours,quota;
  public ZoneDay[] zones;
 }
 [Serializable] public class SessionArchive {
  public string identity="synthetic_teaching_design",algorithm,algorithmHash,weatherHash,forecastHash,eventHash,configHash,createdAt; public Sim state;
 }
 [Serializable] public class ComparisonResult { public string strategy;public int worstZone;public int[] stressDays,dryStreak;public double severity,loss,drainage,maxExecutionError; public double volume,stress,hours,maxStorageResidual; }

 [Serializable] public partial class Sim {
  public const double FC=.29,WP=.13,E=.85; public static readonly double[] Areas={10000,12000,8000,15000,11000,14000};
  public static readonly double[] Initial={.255,.260,.270,.245,.265,.250};
  [NonSerialized] public WeatherFile Data; public Zone[] Zones; public List<DayRecord> Records=new List<DayRecord>();
  public List<string> Logs=new List<string>(); public List<int> Order=new List<int>();
  public int Day=1,Strategy=2,PlanVersion,ApprovedVersion=-1,Rotation,ValveFault=-1,ActiveZone=-1;
  public double Quota=600,PumpRate=60,SourceMeter,ZoneMeter,LeakMeter,PumpSeconds,ClockSeconds;
  public double DailySource,DailyZone,DailyLeak,DailySeconds,QuotaBaseline=600;
  public bool Prepared,Planned,Approved,Running,Finished,Paused,Completed,Hot,DryForecast,ProbeDrift,Leak,Offline,HasFault;
  public string Status="待监测",Approval="人工",FaultText="",LastError="",ForecastFallbackReason="";public int ActualStrategy=2;
  public WeatherDay Today; public double ET0,Kc,Root,RawP; public bool ForecastAvailable=true;
  public int HotUntil=-1,QuotaUntil=-1; public string PendingNextEvent="";
  public static Sim Load(){var text=Resources.Load<TextAsset>("Weather137");string issue;if(text==null)throw new InvalidDataException("缺少教学天气资源");if(!CheckInputSchema(text.text,out issue))throw new InvalidDataException(issue);return new Sim(JsonUtility.FromJson<WeatherFile>(text.text));}
  public Sim(WeatherFile data){Data=data;Reset();}
  public void Reset(){
   Zones=Enumerable.Range(0,6).Select(i=>new Zone{id=((char)('A'+i)).ToString(),area=Areas[i],thetaInit=Initial[i],truth=1000*(FC-Initial[i])*.3,estimate=1000*(FC-Initial[i])*.3,storage=1000*Initial[i]*.3,initialStorage=1000*Initial[i]*.3}).ToArray();
   WorkOrder=null;WorkOrders.Clear();Dispatches.Clear();CloseValves();StationWeather=null;SampleHistory.Clear();Approvals.Clear();Messages.Clear();LastAcceptedSequence=0;ObservationSigma=0;RandomState=1;BaselineNoMiss=false;TeachingMode=true;Lesson=0;LessonDone=new bool[5];SourceViewed=ReasonViewed=GapViewed=ComparisonViewed=ComparisonExported=TeachingFaultReapproved=EventAcknowledged=false;ParentRunId="";CaseId="自由运行";RunId=Guid.NewGuid().ToString("N");RandomRollDay=-1;NextRandomEventDay=8;OperationsRoleVersion=2;RandomEventOwned=false;LastVisibleEventDay=0;EventKey="";EventState="";Sample=null;SampleSerial=0;CommandSeq=0;SessionEpoch=1;FaultDelivered=0; Day=1;Records.Clear();Logs.Clear();Order.Clear();Strategy=2;Rotation=0;Quota=QuotaBaseline=600;PumpRate=60;SourceMeter=ZoneMeter=LeakMeter=PumpSeconds=ClockSeconds=0;
   Prepared=Planned=Approved=Running=Finished=Paused=Completed=Hot=DryForecast=ProbeDrift=Leak=Offline=HasFault=false;ValveFault=-1;HotUntil=QuotaUntil=-1;PendingNextEvent="";PlanVersion=0;ApprovedVersion=-1;FaultText="";Status="待监测";Approval="人工";
   BeginDay();Log("载入六区案例；天气与预报均为合成测试输入。");
  }
  public static double Clamp(double x,double min,double max){return Math.Min(max,Math.Max(min,x));}
  public static double CropKc(int day){if(day<=39)return .3;if(day<=62)return .3+.9*(day-39)/23.0;if(day<=115)return 1.2;return 1.2-.85*(day-115)/22.0;}
  public static double RootDepth(int day){return day<=39?.3:day<=62?.3+.7*(day-39)/23.0:1;}
  public static string Stage(int day){return day<=39?"苗期":day<=62?"拔节期":day<=86?"抽雄期":day<=115?"灌浆期":"成熟期";}
  public static double ReferenceET(WeatherDay w){return WeatherCalculator.ReferenceET(w);}
  public static double Raw(int day,WeatherDay w){return Clamp(.55+.04*(5-CropKc(day)*ReferenceET(w)),.1,.8)*1000*(FC-WP)*RootDepth(day);}
  public WeatherDay Actual(int day){var w=Data.weather[day-1].Copy();if(Hot&&day<=HotUntil){var f=Catalog().events.First(e=>e.id=="hot").fields;w.Tmax_C=f.Tmax_C;w.Tmin_C=f.Tmin_C;w.RHmax_pct=f.RHmax_pct;w.RHmin_pct=f.RHmin_pct;w.u2_m_s=f.u2_m_s;w.Rn_MJ_m2_d=f.Rn_MJ_m2_d;}return w;}
  public WeatherDay ForecastFor(int day,int valid){
   if(Data==null||Data.weather==null||Data.forecasts==null)return null;
   if(day<1||valid<1||day>Data.weather.Length||valid>Data.weather.Length)return null;
   string issued=Data.weather[day-1].date,target=Data.weather[valid-1].date;
   var f=Data.forecasts.Where(x=>x.valid_date==target&&String.CompareOrdinal(x.issued_at,issued)<=0).OrderByDescending(x=>x.issued_at).FirstOrDefault();
   if(f==null||!ValidWeather(f))return null;var w=f.Copy();if(BaselineNoMiss&&valid==71)w.rain_mm=0;if(DryForecast&&valid==day)w.rain_mm=10;return w;
  }
  public void Log(string s){Logs.Add("D"+Day.ToString("000")+" · "+s);}
  public void BeginDay(){
   if(Day>137){Completed=true;Status="全季完成";return;}
   if(EventState=="armed"&&Day>EventArmedDay&&EventKey!="hot"&&EventKey!="quota"&&EventKey!="probe"){EventState="resolved";Log("上一日未达到设备事件触发点，事件结束。");}
   if(Day>HotUntil){Hot=false;if(EventKey=="hot"&&EventState=="active")EventState="resolved";}
   if(Day>QuotaUntil&&QuotaUntil>=0){Quota=QuotaRestore;QuotaBaseline=QuotaRestore;QuotaUntil=-1;if(EventKey=="quota")EventState="resolved";}
   if(EventState=="armed"&&(EventKey=="hot"||EventKey=="quota")&&Day>=EventStart){EventState="active";if(EventKey=="hot"){Hot=true;HotUntil=Day+2;}else{QuotaRestore=Quota;QuotaBaseline=Quota;Quota=EventNumber("quota","daily_quota_m3");QuotaUntil=Day+2;}Log("事件生效："+EventKey);}
   if(EventState=="active"&&EventKey=="pump"){EventState="resolved";}
   Today=Actual(Day);Root=RootDepth(Day);Kc=CropKc(Day);
   var decision=DecisionWeather();ET0=ReferenceET(decision);RawP=Raw(Day,decision);
   LastError="";CloseValves();DailySource=DailyZone=DailyLeak=DailySeconds=ClockSeconds=0;PumpRate=60;ValveFault=-1;Leak=Offline=HasFault=false;FaultText="";ActiveZone=-1;LeakSamples=0;
   foreach(var z in Zones){double delta=Math.Max(0,Root-z.zr);z.truth+=1000*(FC-z.thetaInit)*delta;z.estimate+=1000*(FC-z.thetaInit)*delta;double added=1000*z.thetaInit*delta;z.storage+=added;z.rootWater+=added;z.zr=Root;z.d0=z.truth;z.est0=z.estimate;z.taw=1000*(FC-WP)*Root;z.obsCorrection=0;z.approvedM3=0;z.unmetReason="尚未生成计划";z.settled=false;z.raw=RawP;z.actualRaw=0;z.thetaTruth=z.storage/(1000*Root);z.thetaObs=FC-z.truth/(1000*Root);z.need=Math.Max(0,z.est0-.5*z.raw);z.allocated=z.delivered=z.et=z.dp=z.executedSeconds=0;z.dend=z.truth;}
   Prepared=Planned=Approved=Running=Finished=Paused=false;Approval="人工";Status="待监测";Order.Clear();Sample=null;SampleMinute=345;ManualPlan=false;RollDayEvent();
  }
  public void Observe(){
   if(Finished)return;if(Offline){Prepared=false;LastError="通信中断，无法取得完整采样批次。";return;}if(!HasValidSample()){Sample=null;NewSample();}
   foreach(var z in Zones){int i=Array.IndexOf(Zones,z);var q=Sample.zones[i];if(Sample.minute>360+ClockSeconds/60+1e-6||360+ClockSeconds/60-Sample.minute>30){q.valid=false;q.quality="隔离 / 批次过期";}z.thetaObs=q.theta;double obsD=1000*(FC-z.thetaObs)*Root;double supplied=z.delivered*1000*E/z.area;obsD+=obsD>1e-7?supplied:Math.Min(supplied,z.estimate);z.est0=q.valid?.5*z.estimate+.5*obsD:z.estimate;z.obsCorrection=z.est0-z.estimate;z.need=Math.Max(0,z.est0-.5*z.raw);}
   Prepared=true;Sample.published=true;KeepSample();Status="监测完成 · 可计算";Log("发布批次 "+Sample.id+"；观测只修正估计，环境库存不变。");
  }
  public double Risk(Zone z,double volume,out int first){
   double d=z.est0,previous=Root,risk=0;first=999;
   for(int k=0;k<3&&Day+k<=137;k++){
    int day=Day+k;var w=ForecastFor(Day,day);if(w==null)continue;double root=RootDepth(day);d+=1000*(FC-z.thetaInit)*Math.Max(0,root-previous);previous=root;
    double taw=1000*(FC-WP)*root,raw=Raw(day,w),net=k==0?volume*1000*E/z.area:0;
    double wet=Math.Max(0,d-w.rain_mm-net),ks=Clamp((taw-wet)/(taw-raw),0,1);d=wet+Math.Min(ks*CropKc(day)*ReferenceET(w),Math.Max(0,taw-wet));
    double v=Math.Max(0,d/raw-1);if(v>0&&first==999)first=k; risk=Math.Max(risk,v);
   }return risk;
  }
  public void Invalidate(string reason){CloseValves();PlanVersion++;Approved=Planned=false;ApprovedVersion=-1;Running=false;ActiveZone=-1;Status="计划待重算";Log(reason+"；原计划失效，已供水保留。");}
  public void SetQuota(double value){if(Finished)return;if(double.IsNaN(value)||double.IsInfinity(value)||value<0||value>600||value<DailySource){LastError="额度必须在已耗量至600之间。";return;}if(EventKey=="quota"&&EventState=="active"){LastError="三日限水事件生效，当前额度固定240；结束后恢复原额度。";return;}LastError="";Quota=Clamp(Math.Max(value,DailySource),0,600);QuotaBaseline=Quota;Invalidate("修改源端额度为"+Quota.ToString("F2")+" m³");}
  public void Schedule(){
   if(WorkOpen){LastError="故障工单尚未完成，请先排查、检修并复测";return;}
   if(Finished)return;LastError="";Stop("重新计算");if(!Prepared){LastError="请先完成移动站采集。";return;}if(!ValidWeather(DecisionWeather())){LastError="天气数据无效，计划已停止。";return;}ManualPlan=false;double remaining=Math.Max(0,Quota-DailySource),hours=Math.Max(0,Math.Min(10-DailySeconds/3600,10-ClockSeconds/3600));
   ForecastAvailable=Enumerable.Range(0,Math.Min(3,138-Day)).All(k=>ForecastFor(Day,Day+k)!=null);
   int strategy=Strategy==2&&!ForecastAvailable?1:Strategy;ActualStrategy=strategy;ForecastFallbackReason=Strategy==2&&!ForecastAvailable?"有效预报不足，本次采用B1":"";
   if(ForecastFallbackReason!="")Log(ForecastFallbackReason+"；保留选择B2，等待下一次生成时复核。");
   foreach(var z in Zones)z.allocated=z.delivered;Order.Clear();
   Func<int,double> cap=i=>Math.Max(0,Math.Min(20,Zones[i].need)*Zones[i].area/(1000*E)-Zones[i].delivered);
   double[] extra=new double[6];double used=0;
   if(strategy==0||strategy==1){
    var ids=strategy==0?Enumerable.Range(0,6).Select(k=>(Rotation+k)%6):Enumerable.Range(0,6).OrderByDescending(i=>Zones[i].est0/Zones[i].raw);
    foreach(int i in ids){if(i==ValveFault)continue;var z=Zones[i];if(strategy==1&&z.est0<.8*z.raw)continue;
     double want=strategy==0?Math.Max(0,10*z.area/(1000*E)-z.delivered):cap(i);want=Math.Min(want,20*z.area/(1000*E)-z.delivered);
     double give=Math.Max(0,Math.Min(want,Math.Min(remaining-used,Math.Min(hours*PumpRate,Math.Max(0,(14400-z.executedSeconds)*PumpRate/3600)))));
     extra[i]=give;used+=give;hours-=give/PumpRate;
    }
   }else{
    for(int iter=0;iter<200;iter++){
     int best=-1;double bestScore=1e-12,bestVolume=0;
     for(int i=0;i<6;i++){if(i==ValveFault)continue;double v=Math.Max(0,Math.Min(PumpRate*(extra[i]>1e-8?10:30)/60.0,Math.Min(cap(i)-extra[i],Math.Min(remaining-used,Math.Min(hours*PumpRate,HardRemaining(Zones[i])-extra[i])))));if(v<=1e-7)continue;
      if(v>cap(i)-extra[i]+1e-8||v>remaining-used+1e-8||v/PumpRate>hours+1e-8||(extra[i]+v)/PumpRate*3600+Zones[i].executedSeconds>14400+1e-8)continue;
      int first;double score=Zones[i].area*(Risk(Zones[i],Zones[i].delivered+extra[i],out first)-Risk(Zones[i],Zones[i].delivered+extra[i]+v,out first));
      if(score>bestScore+1e-10||(score>1e-12&&Math.Abs(score-bestScore)<1e-10&&best>=0&&Zones[i].lastWater<Zones[best].lastWater)){best=i;bestScore=score;bestVolume=v;}
     }
     if(best<0){
      for(int i=0;i<6;i++){if(i==ValveFault||!NeedsAction(Zones[i],2))continue;double v=Math.Max(0,Math.Min(PumpRate*(extra[i]>1e-8?10:30)/60.0,Math.Min(cap(i)-extra[i],Math.Min(remaining-used,Math.Min(hours*PumpRate,HardRemaining(Zones[i])-extra[i])))));if(v<=1e-7)continue;
       if(v<=cap(i)-extra[i]+1e-8&&v<=remaining-used+1e-8&&v/PumpRate<=hours+1e-8&&(extra[i]+v)/PumpRate*3600+Zones[i].executedSeconds<=14400+1e-8){best=i;bestVolume=v;break;}}
     }
     if(best<0)break;extra[best]+=bestVolume;used+=bestVolume;hours-=bestVolume/PumpRate;
    }
   }
   for(int i=0;i<6;i++){Zones[i].allocated=Zones[i].delivered+extra[i];if(extra[i]>1e-8)Order.Add(i);}
   if(strategy!=0)Order=Order.OrderBy(i=>{int first;Risk(Zones[i],0,out first);return first;}).ThenByDescending(i=>Zones[i].est0/Zones[i].raw).ThenBy(i=>i).ToList();
   ExplainUnmet();Planned=true;Approved=false;PlanVersion++;Status=used>0?"排程完成 · 等待批准":"今日暂无供水任务";
   Log("生成B"+strategy+"计划 v"+PlanVersion+"：新增"+used.ToString("F2")+" m³，预计泵时"+(used/PumpRate).ToString("F2")+" h。");
  }
  public bool Reorder(){if(!Planned||Running||Order.Count<2)return false;Order.Reverse();Approved=false;PlanVersion++;Log("人工反转任务顺序；需重新批准。");return true;}
  public bool Approve(string who="人工"){
   if(!Planned||HasFault||Offline){LastError="请先生成有效计划并复位故障。";return false;}
   double future=Zones.Sum(z=>Math.Max(0,z.allocated-z.delivered));if(DailySource+future>Quota+1e-6){LastError="计划超出剩余源端额度。";return false;}
   if(!ValidatePlan(Zones.Select(z=>z.allocated).ToArray()))return false;CaptureApproval(who);Approved=true;ApprovedVersion=PlanVersion;Approval=who;Status="已批准 · 可执行";Log(who+"批准 v"+PlanVersion);return true;
  }
  public bool Start(){if(Running&&!Paused){LastError="正在执行，拒绝重复启动。";return false;}if(!Approved||ApprovedVersion!=PlanVersion||HasFault){LastError="请先批准当前版本。";return false;}if(!AcceptDeviceCommand(SessionEpoch,CommandSeq+1,PlanVersion))return false;Running=true;Paused=false;Status="正在执行";if(Order.Count==0){Running=false;Status="零灌溉 · 可日结";}return true;}
  public void Tick(double seconds){
   if(!Running||Paused||HasFault||Offline||seconds<=0)return;
   while(seconds>1e-9&&Running){
    if(!Order.Any(i=>Zones[i].allocated-Zones[i].delivered>1e-7)){Stop("执行完成 · 可日结");break;}
    int id=Order.First(i=>Zones[i].allocated-Zones[i].delivered>1e-7);
    if(EventState=="armed"&&EventKey=="valve"&&id==2){EventState="active";ValveFault=2;RequestValve(2);Trip("C区阀反馈关闭；开阀前校验失败");break;}
    if(EventState=="armed"&&DailySeconds>=EventAt()-1e-8&&(EventKey=="pump"||EventKey=="leak"||EventKey=="offline")){
     EventState="active";FaultDelivered=DailyZone;
     if(EventKey=="pump"){PumpRate=EventNumber("pump","actual_flow_m3h");Trip("泵降流量 60 → 42 m³/h；请按剩余量重排");break;}
     if(EventKey=="offline"){Offline=true;Trip("通信中断：本地停泵关阀；重连须核对序号与表量");break;}
     Leak=true;Log("主管开始漏水，等待连续三次差额采样。");
    }
    if(ActiveZone!=id&&!RequestValve(id)){Trip("阀门反馈关闭，停止供水。");break;}ActiveZone=id;var z=Zones[id];double leak=Leak?EventNumber("leak","leak_m3h"):0,rate=PumpRate-leak;
    double dt=Math.Min(1,seconds);dt=Math.Min(dt,(z.allocated-z.delivered)/rate*3600);dt=Math.Min(dt,Math.Max(0,Quota-DailySource)/PumpRate*3600);dt=Math.Min(dt,Math.Max(0,36000-ClockSeconds));dt=Math.Min(dt,Math.Max(0,14400-z.executedSeconds));
    if(EventState=="armed"&&(EventKey=="pump"||EventKey=="leak"||EventKey=="offline")&&DailySeconds<EventAt())dt=Math.Min(dt,EventAt()-DailySeconds);
    if(dt<1e-8){Stop("额度、单区泵时或执行窗口已耗尽");break;}
    double source=PumpRate*dt/3600,zone=rate*dt/3600,lost=leak*dt/3600;
    z.delivered+=zone;z.executedSeconds+=dt;ZoneMeter+=zone;SourceMeter+=source;LeakMeter+=lost;DailyZone+=zone;DailySource+=source;DailyLeak+=lost;DailySeconds+=dt;PumpSeconds+=dt;ClockSeconds+=dt;seconds-=dt;
    if(Leak){LeakSampleSeconds+=dt;if(LeakSampleSeconds>=1-1e-9){LeakSampleSeconds-=1;LeakSamples=leak>EventNumber("leak","alarm_delta_m3h")?LeakSamples+1:0;if(LeakSamples>=EventNumber("leak","samples")){Trip("主管差额超过2 m³/h，连续3次采样：停泵并锁住已供量");break;}}}
    if(TeachingFaultReapproved&&DailyZone>FaultDelivered+1e-6){LessonDone[3]=true;}
   }
   if(Running&&!Order.Any(i=>Zones[i].allocated-Zones[i].delivered>1e-7))Stop("执行完成 · 可日结");
  }
  public void Inject(string kind){
   if(Finished){LastError="请在下一日处理。";return;}
   if(EventState=="armed"||EventState=="active"){LastError="先处理当前事件，再注入下一类。";return;}
   if(!Catalog().events.Any(e=>e.id==kind)){LastError="第71日预报落空由天气文件决定，请从阶段菜单进入。";return;}
   LastError="";RandomEventOwned=false;EventAcknowledged=false;TeachingFaultReapproved=false;EventKey=kind;EventState="armed";EventArmedDay=Day;EventStart=Day+1;LeakSamples=0;LeakSampleSeconds=0;FaultText="已布置 "+EventName()+"，等待规定触发点";Log(FaultText);
   if(kind=="probe"){Sample=null;Prepared=false;Invalidate("等待新批次探头观测");}
  }
  public void ResetFault(){
   if(OperationsEnabled&&WorkOpen&&!authorizedReset){LastError="请在故障处置栏目完成工单";return;}
   if(EventState!="active"){LastError="当前没有待复位设备故障。";return;}
   if(EventKey=="hot"||EventKey=="quota"){LastError="三日事件在规定结束日自动恢复。";return;}
   if(!ReconcileMeters()){LastError="累计表量不一致，重连核对未通过。";return;}LastError="";bool probe=EventKey=="probe";HasFault=Offline=Leak=false;ValveFault=-1;LeakSamples=0;LeakSampleSeconds=0;SessionEpoch++;EventState="resolved";
   if(EventKey=="pump")EventAcknowledged=true;
   FaultText="复位完成：会话/命令序号与累计表量一致";Invalidate(FaultText);
   if(probe){ProbeDrift=false;Sample=null;Prepared=false;}Log("实际已供 "+DailyZone.ToString("F2")+" m³ 保留；下一计划只排剩余量。");
  }
  public bool CanClose(){return Planned&&Approved&&!Running&&!HasFault;}
  public bool CloseDay(){
   if(Finished)return true;if(!CanClose()){LastError="日结前请批准计划、完成执行或确认实际缺口，并排除故障。";return false;}
   if(!ValidWeather(Today)){LastError="日终实际天气无效，暂停结算。";Stop(LastError);return false;}double actualET0=ReferenceET(Today);double actualRaw=Raw(Day,Today);double etpot=actualET0*Kc;
   foreach(var z in Zones){
    double incoming=Today.rain_mm+z.delivered*1000*E/z.area,wet=Math.Max(0,z.d0-incoming);z.wetDeficit=wet;z.dp=Math.Max(0,incoming-z.d0);z.actualRaw=actualRaw;z.ks=Clamp((z.taw-wet)/(z.taw-actualRaw),0,1);z.et=Math.Min(z.ks*etpot,Math.Max(0,z.taw-wet));z.dend=wet+z.et;
    z.storage+=incoming-z.dp-z.et;z.thetaTruth=z.storage/(1000*Root);z.storageResidual=SoilWaterBalance.StorageFromTheta(z.thetaTruth,Root)-SoilWaterBalance.StorageFromDeficit(z.dend,Root);z.seasonIn+=incoming;z.seasonET+=z.et;z.seasonDP+=z.dp;
    double ew=Math.Max(0,z.est0-incoming),eks=Clamp((z.taw-ew)/(z.taw-actualRaw),0,1);z.estimate=ew+Math.Min(eks*etpot,Math.Max(0,z.taw-ew));z.truth=z.dend;z.settled=true;if(z.delivered>0)z.lastWater=Day;
   }
   var forecast=ForecastFor(Day,Day);Records.Add(new DayRecord{selectedStrategy="B"+Strategy,fallbackReason=ForecastFallbackReason,sampleBatch=Sample==null?"":Sample.id,runId=RunId,manualPlan=ManualPlan,forecastET0=ET0,day=Day,date=Today.date,stage=Stage(Day),strategy="B"+ActualStrategy,approval=Approval,events=FaultText,planVersion=PlanVersion,et0=actualET0,rain=Today.rain_mm,forecastRain=forecast==null?0:forecast.rain_mm,sourceM3=DailySource,zoneM3=DailyZone,leakM3=DailyLeak,meterResidual=DailySource-Zones.Sum(z=>z.delivered)-DailyLeak,pumpHours=DailySeconds/3600,quota=Quota,zones=Zones.Select(z=>new ZoneDay{id=z.id,approvedM3=z.approvedM3,executionError=z.approvedM3>1e-9?Math.Abs(z.delivered-z.approvedM3)/z.approvedM3:0,wetDeficit=z.wetDeficit,ks=z.ks,obsCorrection=z.obsCorrection,d0=z.d0,raw=z.raw,actualRaw=z.actualRaw,need=z.need,plannedM3=z.allocated,actualM3=z.delivered,et=z.et,dp=z.dp,dend=z.dend,storageResidual=z.storageResidual}).ToArray()});
   if(Order.Count>0)Rotation=(Order.Last()+1)%6;Finished=true;Running=false;ActiveZone=-1;Completed=Day==137;Status=Completed?"137日全季完成":"当日已结算";Log("日结保存：实供"+DailySource.ToString("F2")+" m³；根区储水对账 "+Zones.Max(z=>Math.Abs(z.storageResidual)).ToString("E2")+" mm。");return true;
  }
  public bool NextDay(){if(!Finished)return false;if(Day==137){Completed=true;Status="137日全季完成";return false;}Day++;BeginDay();return true;}
  public void AutoDay(){if(HasFault)return;if(!Prepared)Observe();if(!Prepared)return;if(!Planned)Schedule();if(!Approved)Approve("批量授权/B"+Strategy);Start();Tick(36000);if(!HasFault)CloseDay();}
  public static ComparisonResult Compare(WeatherFile data,int strategy){var sim=new Sim(data);sim.Strategy=strategy;for(int d=1;d<=137;d++){sim.AutoDay();if(d<137)sim.NextDay();}return sim.Summary();}
  public ComparisonResult Summary(){double totalArea=Areas.Sum();return CompleteSummary(new ComparisonResult{strategy="B"+ActualStrategy,volume=Records.Sum(r=>r.sourceM3),hours=Records.Sum(r=>r.pumpHours),stress=Records.Count==0?0:Records.Sum(r=>r.zones.Select((z,i)=>z.dend>z.actualRaw?Areas[i]:0).Sum())/(Records.Count*totalArea),maxStorageResidual=Records.Count==0?0:Records.Max(r=>r.zones.Max(z=>Math.Abs(z.storageResidual)))});}
  public string Save(string directory){Directory.CreateDirectory(directory);string p=Path.Combine(directory,"session.json");File.WriteAllText(p,Snapshot(),System.Text.Encoding.UTF8);return p;}
  public string Export(string directory){
   Directory.CreateDirectory(directory);File.WriteAllText(Path.Combine(directory,"weather_input.json"),Resources.Load<TextAsset>("Weather137").text,System.Text.Encoding.UTF8);Save(directory);
   var lines=new List<string>{"date,day,zone,strategy,d0_mm,raw_mm,need_mm,planned_m3,actual_m3,et_mm,dp_mm,dend_mm,storage_residual_mm,source_m3,leak_m3,approval,raw_actual_mm,forecast_et0_mm,actual_et0_mm,selected_strategy,fallback_reason,sample_batch,run_id,manual_plan,approved_m3,execution_error,wet_deficit_mm,ks,observation_correction_mm"};
   foreach(var r in Records)foreach(var z in r.zones)lines.Add(string.Join(",",new[]{r.date,r.day.ToString(),z.id,r.strategy,N(z.d0),N(z.raw),N(z.need),N(z.plannedM3),N(z.actualM3),N(z.et),N(z.dp),N(z.dend),z.storageResidual.ToString("G17",CultureInfo.InvariantCulture),N(r.sourceM3),N(r.leakM3),r.approval,N(z.actualRaw),N(r.forecastET0),N(r.et0),r.selectedStrategy,r.fallbackReason,r.sampleBatch,r.runId,r.manualPlan.ToString(),N(z.approvedM3),N(z.executionError),N(z.wetDeficit),N(z.ks),N(z.obsCorrection)}));
   File.WriteAllLines(Path.Combine(directory,"daily.csv"),lines,System.Text.Encoding.UTF8);File.WriteAllLines(Path.Combine(directory,"events.txt"),Logs,System.Text.Encoding.UTF8);File.WriteAllText(Path.Combine(directory,"device_snapshot.json"),JsonUtility.ToJson(DeviceSimulator.Read(this),true),System.Text.Encoding.UTF8);ExportAudit(directory);ExportOperations(directory);return directory;
  }
  static string N(double v){return v.ToString("G17",CultureInfo.InvariantCulture);}
 }
}





