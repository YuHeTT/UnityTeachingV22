using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Irrigation;
public static class ExperienceRegression {
 static List<string> rows;
 static void Check(bool ok,string name){if(!ok)throw new Exception("EXPERIENCE REGRESSION: "+name);rows.Add("PASS | "+name);Debug.Log("EXPERIENCE PASS "+name);}
 public static void Run(){rows=new List<string>();var s=Sim.Load();Check(!s.CanEvaluate,"evaluation locked at start");
  for(int d=1;d<=137;d++){if(d==137)Check(!s.CanEvaluate,"reaching day137 before settlement does not unlock");s.AutoDay();if(d<137)s.NextDay();}
  Check(s.CanEvaluate,"137 real daily settlements unlock formal evaluation");s.FormalRun=false;Check(!s.CanEvaluate,"practice never unlocks formal evaluation");s.FormalRun=true;var saved=s.Records[0];s.Records.RemoveAt(0);Check(!s.CanEvaluate,"missing a daily record prevents unlocking");s.Records.Insert(0,saved);s.CaseId="标准练习-D137";Check(!s.CanEvaluate,"standard stage baseline cannot unlock");s.CaseId="自由运行";s.RobotKind=s.DroneKind=1;var restored=Sim.Restore(s.Snapshot());Check(restored.CanEvaluate&&restored.RobotKind==1&&restored.DroneKind==1,"cycle identity and chosen equipment persist");
  for(uint seed=1;seed<=20;seed++){var quiet=Sim.Load();quiet.EnableRandomEvents(seed*2654435761u);for(int day=1;day<=7;day++){Check(quiet.EventKey==""&&!quiet.HasFault&&!quiet.Hot,"first seven days quiet seed "+seed+" day "+day);quiet.AutoDay();quiet.NextDay();}var reload=Sim.Restore(quiet.Snapshot());Check(reload.NextRandomEventDay==quiet.NextRandomEventDay&&reload.EventRandomState==quiet.EventRandomState,"cooldown and RNG persisted "+seed);}
  var dry=Sim.Load();dry.EnableRandomEvents(2654435761u);Check(!new[]{"pump","valve","leak","offline"}.Contains(dry.EventKey),"zero-demand day does not arm work-dependent equipment faults");
  var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../outputs/Unity巡检检修分工与体验修复_v3.4"));Directory.CreateDirectory(dir);File.WriteAllLines(Path.Combine(dir,"周期与体验逻辑验收.txt"),rows,System.Text.Encoding.UTF8);
 }
}
