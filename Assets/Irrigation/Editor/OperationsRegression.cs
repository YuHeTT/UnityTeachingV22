using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Irrigation;
public static class OperationsRegression {
 static List<string> rows;
 static void Check(bool ok,string text){if(!ok)throw new Exception("OPERATIONS REGRESSION: "+text);rows.Add("PASS | "+text);Debug.Log("OPERATIONS PASS "+text);}
 static Sim At63(){var s=Sim.Load();while(s.Day<63){s.AutoDay();s.NextDay();}s.OperationsEnabled=true;return s;}
 public static void Run(){rows=new List<string>();
  foreach(string key in new[]{"pump","valve","leak","offline","probe"}){
   var s=At63();s.Observe();if(key=="probe"){s.Inject(key);s.Observe();}else{s.Inject(key);Check(s.SetManual(new double[]{60,60,60,60,60,60})&&s.Approve()&&s.Start(),"fault fixture legal "+key);s.Tick(36000);}
   Check(s.WorkOpen&&s.HasFault&&s.WorkOrder.stage==WorkStage.Reported,"fault first creates undiagnosed work order "+key);
   double supplied=s.DailyZone;s.ResetFault();Check(s.HasFault&&s.WorkOrder.stage==WorkStage.Reported,"direct reset cannot bypass work order "+key);s.Schedule();Check(!s.Planned,"unsafe data cannot generate plan "+key);
   Check(!s.BeginWork("检修",key=="probe"||key=="offline"?0:1),"repair before inspection rejected "+key);
   int robot=0;Check(!s.BeginWork("排查",1-robot),"wrong robot rejected "+key);Check(s.BeginWork("排查",robot),"compatible robot dispatched "+key);
   var restored=Sim.Restore(s.Snapshot());Check(restored.WorkOrder.stage==WorkStage.Reported&&restored.HasFault,"interrupted inspection reloads safely "+key);
   Check(s.FinishInspection()&&s.WorkOrder.stage==WorkStage.Diagnosed,"diagnosis appears after arrival "+key);
   Check(!s.BeginWork("检修",0)&&s.BeginWork("检修",1)&&s.FinishRepair(),"repair completes "+key);Check(s.HasFault&&s.WorkOrder.stage==WorkStage.AwaitingRetest&&!s.RestoreWork(),"repair alone cannot restore service "+key);
   if(key=="probe"||key=="offline")Check(!s.SoilReadingUsable(0),"affected soil data stays disabled "+key);else Check(!s.FlowReadingUsable,"affected flow data stays disabled "+key);
   Check(!s.BeginWork("复测",1),"repair robot cannot substitute independent retest "+key);
   s.SourceMeter+=1;Check(s.BeginWork("复测",0)&&!s.FinishRetest()&&s.WorkOrder.stage==WorkStage.AwaitingRetest,"independent retest catches meter discrepancy "+key);s.SourceMeter-=1;
   Check(s.BeginWork("复测",0)&&s.FinishRetest()&&s.WorkOrder.stage==WorkStage.Verified,"fresh independent retest succeeds "+key);
   if(key=="probe"||key=="offline")Check(s.WorkOrder.batchAfter!=s.WorkOrder.batchBefore&&s.Sample.zones.All(x=>x.valid),"new trusted measurement batch created "+key);
   Check(Math.Abs(s.DailyZone-supplied)<1e-7&&s.RestoreWork(),"historical delivered water survives full recovery "+key);s.AutoDay();Check(s.Finished&&s.Zones.All(z=>Math.Abs(s.SeasonResidual(z))<=1e-6),"recovered day closes with water conservation "+key);
  }
  var sample=At63();sample.Observe();double prior=sample.Zones[0].est0;sample.SetManual(new double[]{60,0,0,0,0,0});sample.Approve();sample.Start();sample.Tick(900);sample.Stop("measurement check");sample.NewSample();sample.Observe();Check(Math.Abs(sample.Zones[0].est0-prior)<1e-6,"post-irrigation measurement is translated to planning basis without counting water twice");
  Check(Math.Abs(sample.Sample.zones[0].theta-(sample.Zones[0].storage+sample.Zones[0].delivered*1000*Sim.E/sample.Zones[0].area)/(1000*sample.Root))<1e-8,"new sensor batch includes water already delivered");
  var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../outputs/Unity巡检检修分工与体验修复_v3.4"));Directory.CreateDirectory(dir);File.WriteAllLines(Path.Combine(dir,"故障工单与数据可信验收.txt"),rows,System.Text.Encoding.UTF8);
 }
}
