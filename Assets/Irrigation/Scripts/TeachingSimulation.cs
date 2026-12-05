using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;

namespace Irrigation {
 [Serializable] public class EventFields { public double Tmax_C,Tmin_C,RHmax_pct,RHmin_pct,u2_m_s,Rn_MJ_m2_d,daily_quota_m3,actual_flow_m3h,leak_m3h,alarm_delta_m3h,samples,bias,noise_std; public string zone,feedback; public bool fault,online; }
 [Serializable] public class EventTemplate { public string id,name,trigger; public int duration_days; public double at; public EventFields fields; }
 [Serializable] public class EventCatalog { public string identity,concurrency; public EventTemplate[] events; }
 [Serializable] public class SampleZone { public string id,quality; public string[] checks; public double theta,deliveredAtSampleM3; public double[] readings,weights; public bool valid; }
 [Serializable] public class SampleBatch { public string id,source="虚拟五层探头 / 固定批次"; public int day; public double minute; public bool published; public SampleZone[] zones; }

 public partial class Sim {
  public const string Algorithm="FAO56-operations-v3.0";
  public const string Config="six-zones|FC=.29|WP=.13|eff=.85|elevation=1581|source=60|window=36000|zone=14400|depth=20|fusion=.5|QC=.03|ages=30|integration=1s|fractional-tasks|random-events-v2|work-orders-v1|post-water-sample-v1";
  public string RunId,ParentRunId="",EventKey="",EventState="",CaseId="自由运行";
  public int EventArmedDay,SampleSeed=0,EventStart,LeakSamples,SessionEpoch=1,CommandSeq,SampleSerial,Lesson;
  public double SampleMinute=345,LeakSampleSeconds,FaultDelivered;
  public bool EventAcknowledged,ManualPlan,TeachingMode=true,SourceViewed,ReasonViewed,GapViewed,ComparisonViewed,ComparisonExported,TeachingFaultReapproved;
  public bool[] LessonDone=new bool[5];
  public SampleBatch Sample;
  public bool HasValidSample(){return Sample!=null&&Sample.day==Day&&!string.IsNullOrEmpty(Sample.id)&&Sample.zones!=null&&Sample.zones.Length==6;}
  public int Score {get{return LessonDone.Count(x=>x)*20;}}
  public static readonly int[] Nodes={1,40,63,87,116};
  public static readonly string[] LessonTitles={"苗期 · 认识监测","拔节 · 理解需水","抽雄 · 限水分配","灌浆 · 故障恢复","成熟 · 策略复盘"};
  public static readonly string[] Goals={"完成采集，查看数据来源和质检。","查看推荐理由，批准一个合法方案。","将额度设为240，查看未满足量并批准。","泵运行30分钟后降流量，保留已供量重排并继续。","同输入比较三策略，查看用水和风险，导出记录。"};
  static EventCatalog catalog;
  public static EventCatalog Catalog(){if(catalog==null)catalog=JsonUtility.FromJson<EventCatalog>(Resources.Load<TextAsset>("EventTemplates").text);return catalog;}
  public static string Hash(string s){using(var sha=SHA256.Create())return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(s)).Select(x=>x.ToString("x2")));}
  public string WeatherHash(){return Hash(Resources.Load<TextAsset>("Weather137").text+"|BaselineNoMiss="+BaselineNoMiss);}
  public static string EventHash(){return Hash(Resources.Load<TextAsset>("EventTemplates").text);}
  public string EventName(){var e=Catalog().events.FirstOrDefault(x=>x.id==EventKey);return e==null?"无事件":e.name;}
  public double EventAt(){var e=Catalog().events.FirstOrDefault(x=>x.id==EventKey);return e==null?double.PositiveInfinity:RandomEventOwned?RandomFaultAtSeconds:e.at;}
  public static double EventNumber(string key,string field){var e=Catalog().events.First(x=>x.id==key);return (double)typeof(EventFields).GetField(field).GetValue(e.fields);}
  public WeatherDay DecisionWeather(){var f=ForecastFor(Day,Day);if(f!=null)return f;if(Day==1)return new WeatherDay{date=(Data!=null&&Data.weather!=null&&Data.weather.Length>0)?Data.weather[0].date:"",source="设计启动参考，非今日实际",Tmax_C=24,Tmin_C=10,RHmax_pct=70,RHmin_pct=35,u2_m_s=2.32,Rn_MJ_m2_d=9,rain_mm=0};return (Data!=null&&Data.weather!=null&&Data.weather.Length>0)?Data.weather[Math.Max(0,Day-2)].Copy():null;}
  public WeatherDay VisibleWeather(){return Finished?Today:DecisionWeather();}
  public void Stop(string reason){CloseValves();Running=false;ActiveZone=-1;Status=reason;}
  public void Pause(){Paused=!Paused;if(Paused){CloseValves();ActiveZone=-1;}Status=Paused?"执行暂停 · 泵阀关闭":"正在执行";}
  public void Trip(string reason){MarkRandomEventVisible();HasFault=true;FaultText=reason;Invalidate(reason);Status="设备停机 · 等待恢复";CaptureWorkOrder();}
  public void NewSample(){
   if(Finished)return;if(Offline){LastError="通信中断，连接失败；修复后才能采集。";return;}
   if(EventKey=="probe"&&EventState=="armed"){EventState="active";ProbeDrift=true;MarkRandomEventVisible();Log("A区观测叠加0.04，环境库存保持原值。");}
   SampleMinute=360+ClockSeconds/60;var previous=Sample;
   double[] edges={0,.15,.25,.4,.65,1};
   var weights=Enumerable.Range(0,5).Select(i=>Math.Max(0,Math.Min(Root,edges[i+1])-edges[i])/Root).ToArray();
   Sample=new SampleBatch{id=RunId.Substring(0,8)+"-D"+Day.ToString("000")+"-S"+(++SampleSerial),day=Day,minute=SampleMinute,zones=new SampleZone[6]};
   for(int i=0;i<6;i++){
    var z=Zones[i];double theta=Math.Min(1000*FC*Root,z.storage+z.delivered*1000*E/z.area)/(1000*Root),bias=ProbeDrift&&i==0?EventNumber("probe","bias"):0;
    double[] readings=Enumerable.Range(0,5).Select(k=>theta+bias+NormalNoise()*ObservationSigma).ToArray();
    double obs=Enumerable.Range(0,5).Sum(k=>readings[k]*weights[k]);
    var reasons=new System.Collections.Generic.List<string>();
    if(obs<WP||obs>FC)reasons.Add("物理范围异常");
    if(Math.Abs(obs-(FC-Math.Max(0,z.estimate-z.delivered*1000*E/z.area)/(1000*Root)))>.03)reasons.Add("与模型偏差超过0.03");
    if(Math.Abs(weights.Sum()-1)>1e-6)reasons.Add("根区覆盖不足");
    if(previous!=null&&previous.zones!=null&&previous.zones.Length==6&&Math.Abs(obs-Clamp(previous.zones[i].theta+(z.delivered-previous.zones[i].deliveredAtSampleM3)*E/(z.area*Root),WP,FC))>.05)reasons.Add("相邻批次跳变超过0.05");
    Sample.zones[i]=new SampleZone{id=z.id,theta=obs,deliveredAtSampleM3=z.delivered,readings=readings,weights=(double[])weights.Clone(),valid=reasons.Count==0,checks=reasons.ToArray(),quality=reasons.Count==0?"数据正常":"隔离："+string.Join("、",reasons.ToArray())};
   }
   Prepared=false;Invalidate("创建采样批次 "+Sample.id);CaptureWorkOrder();
  }
  public void ViewSource(){SourceViewed=true;if(TeachingMode&&Lesson==0&&Prepared&&Sample!=null&&Sample.published)LessonDone[0]=true;}
  public void MarkReason(){ReasonViewed=true;}
  public void MarkGap(){GapViewed=true;}
  public void AssessApproval(){
   if(!TeachingMode||!Approved)return;
   if(Lesson==1&&ReasonViewed)LessonDone[1]=true;
   if(Lesson==2&&Math.Abs(Quota-240)<1e-6&&GapViewed)LessonDone[2]=true;
   if(Lesson==3&&EventKey=="pump"&&EventState=="resolved"&&EventAcknowledged&&DailyZone>=FaultDelivered-1e-8)TeachingFaultReapproved=true;
  }
  public void AssessReport(){if(TeachingMode&&Lesson==4&&ComparisonViewed&&ComparisonExported)LessonDone[4]=true;}
  public double HardRemaining(Zone z){return Math.Max(0,Math.Min(20*z.area/(1000*E)-z.delivered,(14400-z.executedSeconds)*PumpRate/3600));}
  public bool ValidatePlan(double[] totals){
   if(totals==null||totals.Length!=6){LastError="需要填写六区的当日源端总水量。";return false;}
   double future=0,hours=DailySeconds/3600;
   for(int i=0;i<6;i++){
    var z=Zones[i];double v=totals[i];
    if(double.IsNaN(v)||double.IsInfinity(v)||v<z.delivered-1e-7){LastError=z.id+"区不能低于实际已供量。";return false;}
    double remain=Math.Max(0,v-z.delivered);
    if(remain>HardRemaining(z)+1e-6){LastError=z.id+"区超过20毫米或4小时硬上限。";return false;}
    if(i==ValveFault&&remain>1e-8){LastError="C区阀故障尚未解除。";return false;}
    future+=remain;hours+=remain/PumpRate;
   }
   if(DailySource+future>Quota+1e-6){LastError="源端额度不足：包含已供与计划剩余量。";return false;}
   if(hours>10+1e-7||ClockSeconds+future/PumpRate*3600>36000+1e-6){LastError="总计划超过06:00—16:00窗口。";return false;}
   LastError="";return true;
  }
  public bool SetManual(double[] totals){
   if(Finished||!Prepared){LastError="先采集；日结后不能改当日方案。";return false;}
   Stop("手动编辑");if(!ValidatePlan(totals))return false;
   Invalidate("提交手动当日总水量");for(int i=0;i<6;i++)Zones[i].allocated=totals[i];Order=Enumerable.Range(0,6).Where(i=>totals[i]-Zones[i].delivered>1e-7).ToList();
   ExplainUnmet();Planned=true;ManualPlan=true;Status="手动计划 · 等待批准";
   if(Zones.Any(z=>z.allocated>z.need*z.area/(1000*E)+1e-6))Log("人工水量超过理论建议：可能发生额外排水，请查看日结。");return true;
  }
  public string Snapshot(){return JsonUtility.ToJson(new SessionArchive{algorithm=Algorithm,algorithmHash=Hash(Algorithm),forecastHash=WeatherHash(),weatherHash=WeatherHash(),eventHash=EventHash(),configHash=Hash(Config+string.Join(",",Areas.Select(x=>x.ToString("G17",System.Globalization.CultureInfo.InvariantCulture)))+string.Join(",",Initial.Select(x=>x.ToString("G17",System.Globalization.CultureInfo.InvariantCulture)))),createdAt=DateTime.Now.ToString("s"),state=this},true);}
  public static Sim Restore(string json){
   var archive=JsonUtility.FromJson<SessionArchive>(json);
   var fresh=Load();
   if(archive==null||archive.state==null||archive.algorithm!=Algorithm||archive.algorithmHash!=Hash(Algorithm)||archive.forecastHash!=archive.state.WeatherHash()||archive.weatherHash!=archive.state.WeatherHash()||archive.eventHash!=EventHash()||archive.configHash!=Hash(Config+string.Join(",",Areas.Select(x=>x.ToString("G17",System.Globalization.CultureInfo.InvariantCulture)))+string.Join(",",Initial.Select(x=>x.ToString("G17",System.Globalization.CultureInfo.InvariantCulture)))))throw new InvalidDataException("检查点版本或输入校验不匹配。");
   var data=fresh.Data;JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(archive.state),fresh);fresh.Data=data;
   if(fresh.Day<1||fresh.Day>137||fresh.Zones==null||fresh.Zones.Length!=6)throw new InvalidDataException("检查点结构无效。");
   // JsonUtility materializes null inline classes as empty objects. Normalize an
   // absent day-start batch before any observation or forward replay consumes it.
   if(!fresh.HasValidSample()){fresh.Sample=null;fresh.Prepared=false;}
   fresh.NormalizeWorkAfterLoad();return fresh;
  }
  public Sim Standard(int day,int lesson){
   var fresh=new Sim(Data);fresh.TeachingMode=false;while(fresh.Day<day){fresh.AutoDay();if(!fresh.Finished)throw new InvalidDataException("标准案例生成失败。");fresh.NextDay();}
   fresh.ParentRunId=RunId;fresh.TeachingMode=TeachingMode;fresh.Lesson=lesson;fresh.LessonDone=(bool[])LessonDone.Clone();fresh.CaseId="标准教学案例-D"+day;fresh.Log("独立B2基线；目标日06:00等待采集。");return fresh;
  }
  public double SeasonResidual(Zone z){return z.seasonIn+z.rootWater-z.seasonET-z.seasonDP-(z.storage-z.initialStorage);}
  public bool RainMiss(){return Finished&&Records.Count>0&&Math.Abs(Records.Last().rain-Records.Last().forecastRain)>5;}
 }
}


