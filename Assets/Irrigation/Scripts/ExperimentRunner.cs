using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using UnityEngine;

namespace Irrigation {
 [Serializable] public class ExperimentResult { public string scenario; public int strategy; public ComparisonResult result; public int faultCount; }
 public static class ExperimentRunner {
  public static readonly string[] Cases={"基础（校正D71预报）","干热三日 D40—42","预报落空 D71","限水三日 D63—65","泵降流量 D87","C阀故障 D87"};
  public static void BeforeDay(Sim s,int group){if(s.Day==1)s.BaselineNoMiss=group!=2;
   if(group==1&&s.Day==39)s.Inject("hot");
   if(group==3&&s.Day==62)s.Inject("quota");
   if(group==4&&s.Day==87)s.Inject("pump");
   if(group==5&&s.Day==87)s.Inject("valve");
  }
  public static int CompleteDay(Sim s){
   s.AutoDay();int faults=0;
   for(int tries=0;s.HasFault&&tries<2;tries++){faults++;s.ResetFault();s.Schedule();s.AutoDay();}
   if(!s.Finished)throw new InvalidDataException("算例在D"+s.Day+"未完成："+s.LastError);return faults;
  }
 }
 public partial class PrototypeUI {
  List<ExperimentResult> matrix;
  IEnumerator RunMatrix(){
   if(busy)yield break;busy=true;matrix=new List<ExperimentResult>();var timer=System.Diagnostics.Stopwatch.StartNew();
   string dir=Path.Combine(Application.persistentDataPath,"Experiment18",DateTime.Now.ToString("yyyyMMdd_HHmmss"));Directory.CreateDirectory(dir);
   for(int g=0;g<6;g++)for(int strategy=0;strategy<3;strategy++){
    var isolated=new Sim(sim.Data);isolated.Strategy=strategy;isolated.TeachingMode=false;int faults=0;
    while(true){ExperimentRunner.BeforeDay(isolated,g);faults+=ExperimentRunner.CompleteDay(isolated);if(isolated.Day==137)break;isolated.NextDay();if(isolated.Day%16==0){toast="全季算例 "+(g*3+strategy+1)+" / 18：B"+strategy+"，第"+isolated.Day+"日";Refresh();yield return null;}}
    isolated.Export(Path.Combine(dir,"G"+g+"_B"+strategy));matrix.Add(new ExperimentResult{scenario=ExperimentRunner.Cases[g],strategy=strategy,result=isolated.Summary(),faultCount=faults});
   }
   var rows=new List<string>{"scenario,strategy,water_m3,stress_fraction,pump_hours,fault_count"};rows.AddRange(matrix.Select(r=>r.scenario+",B"+r.strategy+","+r.result.volume.ToString("G17",CultureInfo.InvariantCulture)+","+r.result.stress.ToString("G17",CultureInfo.InvariantCulture)+","+r.result.hours.ToString("G17",CultureInfo.InvariantCulture)+","+r.faultCount));File.WriteAllLines(Path.Combine(dir,"18个全季算例.csv"),rows,System.Text.Encoding.UTF8);
   File.WriteAllText(Path.Combine(dir,"输入与解释.txt"),"三策略独立初态、同组相同事件模板与日期。泵/阀事件在规定执行条件触发；自动恢复后重排剩余量。\n基础与设备天气对照组校正D71预报为0；落空组保留原文件预报10、实际0。原始资源不改写，覆盖标记保存在case_overrides.txt。\n测量噪声标准差固定0，本矩阵不把确定性结果声称为随机噪声敏感性结果。\n算法="+Sim.Algorithm+"\n天气SHA256="+sim.WeatherHash()+"\n总耗时秒="+timer.Elapsed.TotalSeconds.ToString("F2"),System.Text.Encoding.UTF8);
   busy=false;Notify("18个全季算例已逐日完成并导出："+dir);OpenView("算例");Refresh();
  }
  void ShowMatrix(){
   if(matrix==null){StartCoroutine(RunMatrix());return;}
   var p=Modal("六组 × 三策略 · 18个全季算例",860);
   Label(p,"场景 / 策略                               用水 m³                 越阈 %         泵时 h",26,103,980,27,18,muted);
   for(int i=0;i<matrix.Count;i++){var r=matrix[i];float y=148+i*33;Label(p,r.scenario+" / B"+r.strategy,26,y,500,28,16);Label(p,F(r.result.volume),555,y,200,28,17,teal);Label(p,F(r.result.stress*100),765,y,120,28,17,orange);Label(p,F(r.result.hours),898,y,120,28,17);}
   Label(p,"基础组使用D71无误差预报；落空组保留原数据误差。各组记录已导出。",26,770,970,55,18,muted);
  }
 }
}


