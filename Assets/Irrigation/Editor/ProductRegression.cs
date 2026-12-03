using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Irrigation;
public static class ProductRegression {
 static List<string> rows;
 static void Check(bool ok,string name){if(!ok)throw new Exception("PRODUCT REGRESSION: "+name);rows.Add("PASS | "+name);Debug.Log("PRODUCT PASS "+name);}
 public static void Run(){rows=new List<string>();var s=Sim.Load();s.Observe();s.Zones[0].raw=35.06;s.Zones[0].est0=19.95;s.Zones[0].need=Math.Max(0,19.95-.5*35.06);Check(s.TargetVolume(s.Zones[0])>0&&s.DecisionVolume(s.Zones[0],2)==0,"positive target volume is distinct from immediate B2 recommendation");
  s=Sim.Load();s.Observe();s.Zones[0].est0=30;s.Zones[0].need=2*1000*Sim.E/s.Zones[0].area;s.Schedule();Check(s.Zones[0].allocated>1.99&&s.Zones[0].allocated<2.01,"urgent 2 m3 allocation is not blocked by 30-minute start slot");
  Check(s.Approve()&&s.Start(),"small task executable");s.Tick(15);s.Stop("replan test");double used=s.DailyZone;s.Schedule();Check(Math.Abs(s.DailyZone-used)<1e-9&&s.Zones[0].allocated>=s.Zones[0].delivered,"replan preserves delivered and only schedules remaining");s.Approve();s.Start();s.Tick(36000);Check(s.CloseDay()&&Math.Abs(s.SeasonResidual(s.Zones[0]))<1e-6,"fractional task closes with independent water balance");
  var seen=new HashSet<string>();for(uint k=1;k<=100;k++){uint seed=unchecked(k*2654435761u);var a=Sim.Load();var b=Sim.Load();while(a.Day<8){a.AutoDay();a.NextDay();b.AutoDay();b.NextDay();}foreach(var z in a.Zones){z.est0=.9*z.raw;z.need=3;}foreach(var z in b.Zones){z.est0=.9*z.raw;z.need=3;}a.EnableRandomEvents(seed);b.EnableRandomEvents(seed);Check(a.EventKey==b.EventKey&&a.RandomFaultAtSeconds==b.RandomFaultAtSeconds,"seeded event replay "+k);if(a.EventKey=="")continue;seen.Add(a.EventKey);
   int eventDay=a.RandomRollDay;string kind=a.EventKey;double at=a.RandomFaultAtSeconds;a.RollDayEvent();Check(a.RandomRollDay==eventDay&&a.EventKey==kind&&a.RandomFaultAtSeconds==at,"one random draw per day "+k);
   if(a.Hot)Check(a.Today.Tmax_C==35&&a.ForecastFor(1,1).Tmax_C!=35,"heat reaches station weather but preserves issued forecast "+k);
   a.Observe();if(a.EventKey=="probe")Check(!a.Sample.zones[0].valid&&a.Sample.zones[1].valid,"random probe drift isolated to A "+k);
   var restored=Sim.Restore(a.Snapshot());Check(restored.EventRandomState==a.EventRandomState&&restored.RandomRollDay==a.RandomRollDay&&restored.RandomFaultAtSeconds==a.RandomFaultAtSeconds,"random state checkpoint "+k);
   Check(a.SetManual(new double[]{30,30,30,30,30,30})&&a.Approve()&&a.Start(),"random event plan legal "+k);a.Tick(36000);
   if(new[]{"pump","valve","leak","offline"}.Contains(kind))Check(a.HasFault,"armed random fault activates during actual task "+kind+" "+k);
   if(a.HasFault||kind=="probe"){double delivered=a.DailyZone;a.ResetFault();Check(!a.HasFault&&Math.Abs(delivered-a.DailyZone)<1e-9,"random repair keeps actual delivery "+k);a.AutoDay();}
   if(!a.Finished)a.CloseDay();Check(a.Finished&&Math.Abs(a.DailySource-a.DailyZone-a.DailyLeak)<1e-6,"random event meter balance "+k);
  }
  Check(seen.Count>0,"eligible-day seed fixtures include random events; all seven types covered by ReliabilityRegression");
  var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../outputs/Unity巡检检修分工与体验修复_v3.4/产品逻辑回归验收.txt"));Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllLines(path,rows,System.Text.Encoding.UTF8);
 }
}
