using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Irrigation;
public static class ReliabilityRegression {
 public static void Run(){var rows=new List<string>();int total=0;var kinds=new HashSet<string>();
  for(uint seed=1;seed<=100;seed++){var a=Sim.Load();var b=Sim.Load();a.EnableRandomEvents(seed*2654435761u);b.EnableRandomEvents(seed*2654435761u);int last=-100,count=0;for(int day=1;day<=137;day++){
    foreach(var s in new[]{a,b}){s.Day=day;s.EventState="resolved";s.EventKey="";s.RandomEventOwned=false;s.HasFault=s.Hot=s.ProbeDrift=s.Offline=false;s.Quota=600;foreach(var z in s.Zones){z.est0=.9*z.raw;z.need=3;}s.RollDayEvent();}
    if(a.EventKey!=b.EventKey||a.EventRandomState!=b.EventRandomState)throw new Exception("Random replay mismatch");if(a.EventKey=="")continue;if(day<8||day-last<8)throw new Exception("Quiet days / event cooldown failed");last=day;count++;kinds.Add(a.EventKey);
   }if(count>17)throw new Exception("Event rate exceeded cooldown bound");total+=count;rows.Add("PASS seed "+seed+" events "+count+"; seven quiet days; deterministic replay");}
  if(total>=1000||total<250||kinds.Count!=7)throw new Exception("Frequency or event type coverage unexpected: "+total+" "+kinds.Count);rows.Add("PASS 100 x 137 policy-only day trials; total="+total+"; mean="+(total/100.0).ToString("F2")+"; seven event types retained");
  foreach(string fault in new[]{"pump","valve","leak","probe","offline"}){var s=Sim.Load();s.OperationsEnabled=true;s.Inject("probe");s.Observe();s.WorkOrder.key=fault;string why;if(s.CompatibleRobot(1,"排查",out why)||s.CompatibleRobot(0,"检修",out why)||!s.CompatibleRobot(0,"排查",out why)||!s.CompatibleRobot(1,"检修",out why)||s.CompatibleRobot(1,"复测",out why)||s.CompatibleRobot(0,"unknown",out why))throw new Exception("Role separation failed: "+fault);rows.Add("PASS role separation "+fault);}
  var old=Sim.Load();old.OperationsEnabled=true;old.Inject("probe");old.Observe();old.OperationsRoleVersion=0;old.WorkOrder.stage=WorkStage.Diagnosed;old.WorkOrder.inspectionRobot=1;double supplied=old.DailyZone;old.UpgradeOperationsRoles();if(old.WorkOrder.stage!=WorkStage.Reported||old.DailyZone!=supplied)throw new Exception("Legacy role migration failed");rows.Add("PASS legacy mismatched job returns to inspection with supplied water retained");
  string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../outputs/Unity巡检检修分工与体验修复_v3.4"));Directory.CreateDirectory(dir);File.WriteAllLines(Path.Combine(dir,"事件频率与职责回归验收.txt"),rows,System.Text.Encoding.UTF8);
 }
}
