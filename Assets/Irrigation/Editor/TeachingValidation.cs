using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Irrigation;

public static class TeachingValidation {
 static List<string> results=new List<string>();
 static void Check(bool pass,string message){if(!pass)throw new Exception("VALIDATION FAILED: "+message);results.Add("PASS | "+message);UnityEngine.Debug.Log("PASS "+message);}
 static Sim At(int day){var s=Sim.Load();s.TeachingMode=false;while(s.Day<day){s.AutoDay();if(!s.Finished)throw new Exception("Could not advance "+s.Day);s.NextDay();}return s;}
 static void Plan(Sim s){s.Observe();s.Schedule();Check(s.Planned&&s.Approve(),"valid approved plan D"+s.Day);s.Start();}
 public static void Run(){
  results.Clear();var watch=Stopwatch.StartNew();var s=Sim.Load();
  Check(s.Data.weather.Length==137&&s.Data.forecasts.Length==408,"137 actual rows and 408 issued forecasts");
  Check(Sim.Catalog().events.Length==7,"seven event templates loaded from JSON");
  Check(Math.Abs(s.ET0-4.108)<.002&&Math.Abs(s.Zones[0].d0-10.5)<1e-9,"May1 reference ET and A initial deficit");
  s.Schedule();Check(!s.Planned,"cannot schedule before measurement");s.Observe();string id=s.Sample.id;double truth=s.Zones[0].truth;s.Observe();Check(s.Sample.id==id&&s.Zones[0].truth==truth,"same batch reread and truth isolation");
  Check(s.Sample.zones[0].weights[3]==0&&s.Sample.zones[0].weights[4]==0,"early root excludes outside layers");
  s.Schedule();Check(s.Zones.Sum(z=>z.allocated)==0,"May1 B2 zero irrigation");s.Approve();s.Start();s.CloseDay();Check(s.Finished&&Math.Abs(s.Zones[0].dend-11.732)<.003,"May1 A settles 11.732 mm");
  int count=s.Records.Count;s.CloseDay();Check(count==s.Records.Count,"repeated settlement is idempotent");
  var emptyBatch=Sim.Restore(At(40).Snapshot());Check(emptyBatch.Sample==null&&!emptyBatch.Prepared,"unmeasured day-start snapshot normalizes empty inline batch");emptyBatch.AutoDay();Check(emptyBatch.Finished,"unmeasured restored day can observe and close");
  s=At(63);s.Observe();Check(!s.SetManual(new double[]{601,0,0,0,0,0}),"manual upper bound enforced");
  Check(s.SetManual(new double[]{60,60,60,60,60,60})&&s.Approve(),"six-zone manual daily totals accepted");s.Start();s.Tick(1800);double delivered=s.Zones[0].delivered;
  Check(!s.SetManual(new double[]{delivered-1,60,60,60,60,60}),"cannot erase already delivered volume");
  s.SetQuota(240);Check(!s.Approved&&s.DailyZone==delivered,"quota edit invalidates approval preserves meters");
  foreach(string kind in new[]{"pump","leak","offline"}){
   s=At(87);s.Inject(kind);Plan(s);s.Tick(1800);Check(s.EventState=="armed","event armed until exact boundary "+kind);s.Tick(3);
   Check(s.HasFault,"event stops hardware "+kind);Check(!s.Running&&s.ActiveZone==-1,"fault closes pump and valve "+kind);
   Check(Math.Abs(s.DailySource-s.DailyZone-s.DailyLeak)<1e-6,"independent source balance "+kind);
   if(kind=="leak")Check(Math.Abs(s.DailyLeak-5*3.0/3600)<1e-7&&s.LeakSamples==3,"leak independent integral and three samples");
   double before=s.DailyZone;var saved=Sim.Restore(s.Snapshot());Check(saved.EventKey==kind&&saved.HasFault&&Math.Abs(saved.DailyZone-before)<1e-6,"full fault checkpoint roundtrip "+kind);
   s.ResetFault();s.Schedule();Check(s.Approve()&&s.DailyZone==before,"fault replan preserves supplied amount "+kind);s.Start();s.Tick(36000);Check(s.CloseDay(),"fault recovery settles "+kind);
  }
  s=At(63);s.Inject("valve");s.Observe();Check(s.SetManual(new double[]{0,0,60,0,0,0}),"C-only valve test plan");s.Approve();s.Start();s.Tick(1);Check(s.HasFault&&s.DailyZone==0,"valve feedback checked before C opens");s.ResetFault();s.Schedule();Check(s.Approve(),"valve reset can reapprove");
  s=At(1);s.Inject("probe");truth=s.Zones[0].truth;s.Observe();Check(!s.Sample.zones[0].valid&&s.Sample.zones[1].valid&&s.Zones[0].truth==truth,"probe bias A only and QC isolation");id=s.Sample.id;s.ResetFault();s.NewSample();s.Observe();Check(s.Sample.id!=id&&s.Sample.zones[0].valid,"probe repair creates valid new batch");
  foreach(string key in new[]{"hot","quota"}){
   s=At(40);s.Inject(key);Check(!s.Hot&&s.Quota==600,"next-day event does not modify current inputs "+key);s.AutoDay();s.NextDay();Check(s.EventState=="active","next-day activation "+key);
   if(key=="hot")Check(s.Today.Tmax_C==35&&s.DecisionWeather().Tmax_C!=35,"heat overrides actual not issued forecast");else Check(s.Quota==240,"quota template value applied");
   var round=Sim.Restore(s.Snapshot());Check(round.EventStart==s.EventStart&&round.HotUntil==s.HotUntil,"cross-day event snapshot "+key);
   for(int k=0;k<3;k++){s.AutoDay();s.NextDay();}Check(!s.Hot&&s.Quota==600&&s.EventState=="resolved","three-day baseline restored "+key);
  }
  s=At(71);Check(s.ForecastFor(71,71).rain_mm==10&&s.Today.rain_mm==0,"day71 forecast rain10 actual0");s.AutoDay();Check(s.RainMiss(),"forecast miss recognized after settlement");
  s=At(63);var data=s.Data;var backup=data.forecasts;data.forecasts=new Forecast[0];
  for(int strategy=0;strategy<3;strategy++){s.Strategy=strategy;s.Observe();s.Schedule();Check(s.ActualStrategy==(strategy==2?1:strategy)&&s.Strategy==strategy,"selected/actual fallback routing B"+strategy);}
  data.forecasts=backup;s.Schedule();Check(s.ActualStrategy==2,"B2 restored on new valid plan");
  s=At(87);Plan(s);s.Tick(1234.5);var restored=Sim.Restore(s.Snapshot());s.Tick(36000);restored.Tick(36000);Check(Math.Abs(s.DailyZone-restored.DailyZone)<1e-6,"mid-execution snapshot exact continuation");
  bool rejected=false;try{Sim.Restore(s.Snapshot().Replace(Sim.Algorithm,"wrong"));}catch(InvalidDataException){rejected=true;}Check(rejected,"hash/version mismatch rejected");
  double reference=-1;foreach(int speed in new[]{600,3600,14400}){s=At(63);Plan(s);while(s.Running)s.Tick(speed/30.0);s.CloseDay();if(reference<0)reference=s.DailyZone;Check(Math.Abs(reference-s.DailyZone)<1e-6,"speed independent integration x"+speed);}
  var comparison=new List<ComparisonResult>();
  for(int strategy=0;strategy<3;strategy++){
   s=Sim.Load();s.Strategy=strategy;for(int d=1;d<=137;d++){
    s.AutoDay();if(!s.Finished)throw new Exception("Season failed "+strategy+" day"+d);
    if(s.DailySource>s.Quota+1e-6||Math.Abs(s.DailySource-s.DailyZone-s.DailyLeak)>1e-6)throw new Exception("Source constraint");
    foreach(var z in s.Zones)if(Math.Abs(z.storageResidual)>1e-6||Math.Abs(s.SeasonResidual(z))>1e-6||z.executedSeconds>14400+1e-6||z.delivered*1000*Sim.E/z.area>20+1e-6)throw new Exception("Zone constraints "+z.id);
    if(d<137)s.NextDay();
   }
   Check(s.Completed&&!s.NextDay()&&s.Records.Count==137,"137 daily closures all balances B"+strategy);comparison.Add(s.Summary());
  }
  foreach(int node in Sim.Nodes){s=At(node);Check(!s.Prepared&&!s.Planned&&!s.Finished&&s.Records.Count==node-1,"standard node waits at day start "+node);}
  s=At(1);s.TeachingMode=true;s.Lesson=0;s.Observe();s.ViewSource();Check(s.Score==20,"lesson scoring requires source/QC view");
  var damaged=At(1);damaged.Zones[0].storage+=1;damaged.AutoDay();Check(Math.Abs(damaged.Zones[0].storageResidual)>.9,"independent storage path detects perturbed inventory");
  var timed=At(87);timed.Observe();var timings=new List<double>();for(int k=0;k<20;k++){var clock=Stopwatch.StartNew();timed.Schedule();clock.Stop();timings.Add(clock.Elapsed.TotalSeconds);}timings.Sort();double p95=timings[18];Check(p95<=2,"scheduler P95 seconds="+p95.ToString("F6"));
  var matrixLines=new List<string>{"scenario,strategy,water_m3,stress_fraction,pump_hours,fault_count"};
  for(int group=0;group<6;group++)for(int strategy=0;strategy<3;strategy++){
   var run=Sim.Load();run.Strategy=strategy;run.TeachingMode=false;int faults=0;
   for(int d=1;d<=137;d++){ExperimentRunner.BeforeDay(run,group);faults+=ExperimentRunner.CompleteDay(run);if(run.Zones.Any(z=>Math.Abs(z.storageResidual)>1e-6||Math.Abs(run.SeasonResidual(z))>1e-6)||Math.Abs(run.DailySource-run.Zones.Sum(z=>z.delivered)-run.DailyLeak)>1e-6)throw new Exception("Matrix balance");if(d<137)run.NextDay();}
   var rr=run.Summary();Check(run.Completed&&run.Records.Count==137,"matrix full-season group"+group+" B"+strategy);matrixLines.Add(ExperimentRunner.Cases[group]+",B"+strategy+","+rr.volume.ToString("G17",System.Globalization.CultureInfo.InvariantCulture)+","+rr.stress.ToString("G17",System.Globalization.CultureInfo.InvariantCulture)+","+rr.hours.ToString("G17",System.Globalization.CultureInfo.InvariantCulture)+","+faults);
  }
  var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../outputs/Unity任务调度与故障处置_v3.0"));Directory.CreateDirectory(dir);
  File.WriteAllLines(Path.Combine(dir,"18个全季算例.csv"),matrixLines,System.Text.Encoding.UTF8);
  results.Add("Elapsed seconds: "+watch.Elapsed.TotalSeconds.ToString("F2"));results.AddRange(comparison.Select(r=>r.strategy+" | water_m3="+r.volume.ToString("F2")+" | stress="+r.stress.ToString("F6")+" | pump_hours="+r.hours.ToString("F2")));
  File.WriteAllLines(Path.Combine(dir,"自动验收报告.txt"),results,System.Text.Encoding.UTF8);
 }
}



