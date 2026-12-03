using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Irrigation;

public static class AuditRegression {
 static void Check(bool ok,string message,List<string> rows){if(!ok)throw new Exception("AUDIT REGRESSION: "+message);rows.Add("PASS | "+message);Debug.Log("AUDIT PASS "+message);}
 public static void Run(){var rows=new List<string>();string schemaError;var raw=Resources.Load<TextAsset>("Weather137").text;Check(Sim.CheckInputSchema(raw,out schemaError),"original weather schema valid",rows);var broken=raw.Replace("Rn_MJ_m2_d","missing_radiation");Check(!Sim.CheckInputSchema(broken,out schemaError),"missing radiation field rejected",rows);var s=Sim.Load();s.Observe();for(int i=0;i<5;i++){s.NewSample();s.Observe();}Check(s.Sample.minute<=360+s.ClockSeconds/60,"repeated samples do not come from the future",rows);
  s.Offline=true;string id=s.Sample.id;s.Prepared=false;s.Observe();Check(!s.Prepared&&s.Sample.id==id,"offline observation does not publish new data",rows);
  s=Sim.Load();s.Inject("quota");s.AutoDay();s.NextDay();s.SetQuota(600);Check(s.Quota==240,"active quota cannot be bypassed",rows);for(int k=0;k<3;k++){s.AutoDay();s.NextDay();}Check(s.Quota==600,"quota event restores original baseline",rows);
  s=Sim.Load();s.Observe();s.SetManual(new double[]{30,0,0,0,0,0});s.Approve();s.Start();int seq=s.CommandSeq;Check(!s.AcceptDeviceCommand(s.SessionEpoch,seq,s.PlanVersion),"duplicate command rejected",rows);s.Tick(3600);Check(s.CloseDay(),"valid command still executes once",rows);Check(s.Approvals.Count==1&&s.Records[0].zones[0].approvedM3==30,"approved volume is versioned and recorded",rows);
  var saved=Sim.Restore(s.Snapshot());Check(saved.Approvals.Count==1&&saved.LastAcceptedSequence==seq,"protocol and approval checkpoint roundtrip",rows);
  s.SourceMeter+=1;Check(!s.ReconcileMeters(),"reconnect fails when cumulative meters disagree",rows);
  var a=Sim.Load();var b=Sim.Load();a.ObservationSigma=b.ObservationSigma=.005;a.RandomState=b.RandomState=7;a.Observe();b.Observe();Check(a.Sample.zones[0].readings.SequenceEqual(b.Sample.zones[0].readings),"fixed noise seed replays exactly",rows);Check(a.Sample.zones[0].readings.Distinct().Count()>1,"noise study has actual independent layer noise",rows);
  var baseCase=Sim.Load();var missCase=Sim.Load();ExperimentRunner.BeforeDay(baseCase,0);ExperimentRunner.BeforeDay(missCase,2);Check(baseCase.ForecastFor(71,71).rain_mm==0&&missCase.ForecastFor(71,71).rain_mm==10,"base and forecast-miss inputs are distinct",rows);
  var eval=s.Summary();Check(eval.stressDays.Length==6&&eval.dryStreak.Length==6,"six-zone fairness evaluation present",rows);
  var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../outputs/Unity任务调度与故障处置_v3.0"));Directory.CreateDirectory(dir);File.WriteAllLines(Path.Combine(dir,"缺漏修复回归验收.txt"),rows,System.Text.Encoding.UTF8);
 }
}

