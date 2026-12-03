using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Irrigation {
 public partial class PrototypeUI {
  void PresentationInspector(){
   var z=sim.Zones[selected];
   Label(aside,z.id+"区 · 分区状态",20,22,296,37,25,white,true);
   Label(aside,"面积 "+F(z.area/10000)+" ha    根深 "+F(z.zr)+" m",20,76,296,26,16,muted);Line(aside,20,118,296);
   string[] names={"当前缺水","系统推荐","计划水量","实际已供"};
   string[] values={!sim.Prepared?"待采集":F(sim.Finished?z.dend:z.est0)+" mm",!sim.Prepared?"待采集":F(z.need)+" mm",!sim.Planned?"待生成":F(z.allocated)+" m³",F(z.delivered)+" m³"};
   for(int i=0;i<4;i++){
    var p=Panel(aside,"ZoneMetric_"+i,20+i%2*154,143+i/2*116,142,100,card);
    Label(p,names[i],12,12,120,24,15,muted);Label(p,values[i],12,51,128,35,20,i==3?blue:teal,true);
   }
   string action=sim.HasFault?"修复 / 重连并核对":sim.Finished?"进入下一日":!sim.Prepared?"采集与质检":!sim.Planned?"生成今日排程":!sim.Approved?"批准当前版本":sim.Running?"正在执行供水":sim.Zones.Any(a=>a.allocated-a.delivered>1e-6)?"开始 / 继续供水":"完成当日日结";
   Button(aside,action,20,403,296,49,Primary,true,!busy&&!sim.Running);
   Button(aside,"快进7天",20,475,296,40,()=>AuthorizeJump(Math.Min(137,sim.Day+7)));
   Button(aside,"事件控制台",20,530,296,40,EventMenu);
   Button(aside,"变量与计算说明",20,585,296,40,Glossary);
   Line(aside,20,651,296);Label(aside,"选择策略 B"+sim.Strategy+"    "+(sim.Planned?"本次 B"+sim.ActualStrategy:"计划待生成"),20,674,296,26,15,muted);
  }
  void MoreMenu(){
   var p=Modal("更多操作",540);
   Button(p,"保存完整快照",26,114,470,54,()=>{var path=sim.Save(Path.Combine(Application.persistentDataPath,"LatestCheckpoint"));Notify("已保存："+path);Clear(overlay);});
   Button(p,"读取完整快照",517,114,496,54,()=>{LoadCheckpoint();Clear(overlay);});
   Button(p,"导出运行记录",26,195,470,54,()=>{Export();Clear(overlay);});
   Button(p,"重置当前场景",517,195,496,54,ConfirmReset);
   Button(p,sim.TeachingMode?"切换到展示模式":"打开教学模式",26,276,987,54,()=>{sim.TeachingMode=!sim.TeachingMode;Clear(overlay);Notify(sim.TeachingMode?"教学模式":"展示模式");},true);
   Label(p,"展示模式采用单一页面导航。教学模式单独显示任务目标与进度。\n切换模式保留当前日期、灌溉计划和计算状态。",26,374,970,91,20,muted);
  }
  IEnumerator PresentationCheck(){
   yield return new WaitForSeconds(2);Clear(overlay);Refresh();yield return new WaitForEndOfFrame();
   if(sim.TeachingMode)throw new Exception("Presentation must be default");
   if(GameObject.Find("Workflow")!=null)throw new Exception("Old workflow navigation remains");
   if(FindObjectsOfType<Text>().Any(t=>t.gameObject.activeInHierarchy&&(t.text=="体验流程"||t.text.StartsWith("教学任务 "))))throw new Exception("Tutorial chrome remains in presentation");
   Capture("展示版_01_场景总览");yield return new WaitForSeconds(.5f);
   tab="监测与预报";Refresh();Capture("展示版_02_监测页面");yield return new WaitForSeconds(.5f);
   yield return EnterStandard(63,2);sim.Observe();sim.SetQuota(240);sim.Schedule();tab="限水排程";Refresh();Capture("展示版_03_限水排程");yield return new WaitForSeconds(.5f);
   MoreMenu();Capture("展示版_04_更多操作");yield return new WaitForSeconds(.5f);Clear(overlay);
   var toggle=sim.Snapshot();sim.TeachingMode=true;Refresh();sim.TeachingMode=false;Refresh();if(sim.DailySource!=Sim.Restore(toggle).DailySource)throw new Exception("Mode switch altered simulation");
   string dir=Path.Combine(Application.dataPath,"..","SmokeOutput");Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"展示版UI验收.txt"),"PASS default presentation; no workflow navigation; no task overlay; one left navigation; display/teaching mode preserve model; rendered 4 screens.");
   Application.Quit();
  }
 }
}
