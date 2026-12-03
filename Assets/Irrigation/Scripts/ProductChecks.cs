using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
namespace Irrigation {
 public partial class PrototypeUI {
  IEnumerator ProductCheck(){
   yield return new WaitForSeconds(2);var fixedStation=station.position;var fixedScene=mapView.gameObject;
   StartCoroutine(Collect(false));yield return new WaitForSeconds(2);if(station.position!=fixedStation||robot.position==new Vector3(16,.55f,-4))throw new Exception("Patrol actors incorrect");Capture("01_联合巡检_移动站固定");while(measuring)yield return null;yield return new WaitForSeconds(.5f);Capture("02_土层巡检报告");
   if(sim.Sample.minute>360+sim.ClockSeconds/60)throw new Exception("Future sample");
   string batch=sim.Sample.id;yield return Collect(false);if(sim.Sample.id!=batch||detailNote!="已读取今日巡检报告")throw new Exception("Reread feedback missing");
   yield return EnterStandard(12,0);sim.Observe();OpenView("总体");Capture("03_缺水与预警线明确标注");yield return new WaitForSeconds(.5f);sim.Schedule();OpenView("排程");Capture("04_B2建议与暂缓原因");yield return new WaitForSeconds(.5f);
   yield return EnterStandard(63,2);sim.Observe();sim.SetQuota(240);sim.Schedule();if(sim.Zones.Sum(z=>z.allocated)<=0)throw new Exception("Expected live B2 allocations");OpenView("排程");Capture("05_B2补水分配");yield return new WaitForSeconds(.5f);
   if(!sim.SetManual(new double[]{60,0,0,0,0,0}))throw new Exception("Check plan invalid");sim.Approve();sim.Start();sim.Tick(900);sim.Pause();double before=sim.DailyZone;OpenView("排程");Capture("06_供水中途_已供与剩余");yield return new WaitForSeconds(.5f);sim.Schedule();if(Math.Abs(before-sim.DailyZone)>1e-7||sim.Zones.Any(z=>z.allocated+1e-7<z.delivered))throw new Exception("Replan lost delivered");OpenView("排程");Capture("07_重排剩余供水");yield return new WaitForSeconds(.5f);
   Sim random=null;for(uint seed=1;seed<200;seed++){var candidate=new Sim(sim.Data);candidate.TeachingMode=false;foreach(var z in candidate.Zones){z.est0=.9*z.raw;z.need=3;}candidate.EnableRandomEvents(unchecked(seed*2654435761u));if(candidate.EventKey=="pump"){random=candidate;break;}}if(random==null)throw new Exception("No random pump seed");sim=random;sim.Observe();sim.SetManual(new double[]{60,60,60,60,60,60});sim.Approve();sim.Start();sim.Tick(7200);if(!sim.HasFault)throw new Exception("Random fault did not fire");SelectObject("泵站");Capture("08_随机泵故障_对象红色告警");yield return new WaitForSeconds(.5f);sim.ResetFault();sim.Schedule();OpenView("排程");Capture("09_修复后保留已供水");yield return new WaitForSeconds(.5f);
   random=null;for(uint seed=1;seed<200;seed++){var candidate=new Sim(sim.Data);candidate.TeachingMode=false;foreach(var z in candidate.Zones){z.est0=.9*z.raw;z.need=3;}candidate.EnableRandomEvents(unchecked(seed*2654435761u));if(candidate.Hot){random=candidate;break;}}if(random==null)throw new Exception("No random weather seed");sim=random;SelectObject("气象站");Capture("10_随机干热_气象站预警");yield return new WaitForSeconds(.5f);
   foreach(string key in new[]{"田地","移动站","气象站","排程","设备","日结","报告","阶段","更多"}){OpenView(key);if(mapView.gameObject!=fixedScene||!mapView.gameObject.activeInHierarchy)throw new Exception("Scene replaced");}
   string dir=Path.Combine(Application.dataPath,"..","Verification");Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"产品交互验收.txt"),"PASS fixed station; moving drone/robot; same batch reread feedback; named deficit/threshold; B2 deferral and allocation; delivered preserved on replan; random pump alarm and recovery; random heat at weather station; persistent scene across 9 views.");
   sim.Export(dir);yield return PerfCheck();Application.Quit();
  }
 }
}
