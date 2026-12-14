using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Irrigation {
 [Serializable] public class ManagementContext {
  public string runId="";
  public int recommendedDay=-1,recommendedVersion=-1,evaluationStartDay=1;
  public double[] recommendedM3;
  public bool planBudgetSet;public double planBudget=-1;public bool attentionPause=true;
  public string[] acknowledged=new string[0];
 }

 // 成绩页 / 日结后对照 / 上下文与决策历史 / 练习起点
 public partial class PrototypeUI {
  int evaluationStartDay=1;

  int ScoreFromDay{get{return Math.Max(1,Math.Min(evaluationStartDay,sim.Day));}}
  ScoreSummary CurrentScore(){return ManagementScore.Evaluate(sim.Records,Sim.Areas,sim.Finished?sim.Day:sim.Day-1,ScoreFromDay);}

  // ---------- 成绩页 ----------
  void ScoreDetail(){
   var s=CurrentScore();
   PTitle("管理成绩");
   PKV("统计范围","第"+ScoreFromDay+"—"+(sim.Finished?sim.Day:sim.Day-1)+"天");
   PKV("管理得分",s.ManagementText,s.Ok?teal:orange);
   PKV("可避免损失率",F(s.LossFraction*100)+" %");
   PNote("管理得分 = 供水保障 ×（1 − 可避免损失率）");
   PNote("可避免损失率 =（主管漏水 + 灌溉额外排水）÷ 源端取水量。结果限定在0%至100%。");
   PNote("没有取水且没有损失时，损失率记为0%。缺水会降低保障分。");
   PKV("供水保障",s.ScoreText,s.Ok?teal:orange);
   PKV("累计用水",F(s.waterM3)+" m³");
   PKV("可避免损失",F(s.lossM3)+" m³");
   PNote("损失构成：主管漏水 "+F(s.leakM3)+" m³ · 额外排水 "+F(s.extraDrainM3)+" m³；状态 "+s.status,s.errors.Count>0?orange:muted);
   if(s.errors.Count>0)PNote("数据问题："+s.errors[0],orange);
   PSeparator();
   PNote("每日管理得分（近 10 个已结算日）",teal);
   var recent=sim.Records.Where(r=>r.day>=ScoreFromDay).OrderBy(r=>r.day).ToList();
   int from=Math.Max(0,recent.Count-10);
   for(int i=from;i<recent.Count;i++){
    var one=ManagementScore.Evaluate(new List<DayRecord>{recent[i]},Sim.Areas,recent[i].day,recent[i].day);
    float frac=one.hasDemand?(float)Mathf.Clamp01((float)(one.ManagementValue/100.0)):0f;
    var row=Rect(detailContent,"ScoreBar_"+i,22,cy,546,33);
    Panel(row,"Bg",0,24,546,5,line);
    Panel(row,"Fill",0,24,Mathf.Max(2,546*frac),5,one.Ok?teal:orange);
    Label(row,"D"+recent[i].day+"  "+one.ManagementText,0,0,500,22,14,muted);
    cy+=38;
   }
   PSeparator();
   PNote("各田保障",teal);
   float[] w={54,96,120,120};
   PTable(new[]{"田块","保障","供水 m³","损失 m³"},w,muted);
   for(int i=0;i<6;i++)PTable(new[]{sim.Zones[i].id+"田",double.IsNaN(s.zoneScore[i])?"—":F(s.zoneScore[i]),F(s.zoneActual[i]),F(s.zoneLoss[i])},w,white);
   if(s.missingDays>0)PNote("缺 "+s.missingDays+" 天记录，阶段结果按实际记录汇总。",orange);
   PSeparator();
   PButton("导出管理成绩",()=>{
    try{string dir=Path.Combine(Application.persistentDataPath,"Exports");string path=ExportManagementReport(dir);
     Notify("已导出 "+path);detailNote="已导出："+path;}
    catch(Exception e){detailNote="导出失败："+e.Message;}
   });
   PButton("返回总体",()=>OpenView("总体"));
  }

  // ---------- 日结后同状态对照 ----------
  void PostDayCompare(){
   if(!sim.Finished||sim.Records.Count==0)return;
   var r=sim.Records[sim.Records.Count-1];
   if(r==null||r.day!=sim.Day||r.zones==null||r.zones.Length<6)return;
   int i=selected;var z=r.zones[i];
   double refM3=RecommendedValid?recommendedM3[i]:z.actualM3;
   double taw=1000*(Sim.FC-Sim.WP)*Sim.RootDepth(r.day);
   double potential=r.et0*Sim.CropKc(r.day);
   double area=Sim.Areas[i];
   double inActual=r.rain+z.actualM3*1000*Sim.E/area;
   double inRef=r.rain+refM3*1000*Sim.E/area;
   var a=SoilWaterBalance.Step(z.d0,inActual,taw,z.actualRaw,potential);
   var b=SoilWaterBalance.Step(z.d0,inRef,taw,z.actualRaw,potential);
   PNote("同状态对照 · "+sim.Zones[i].id+"田（实供 "+F(z.actualM3)+" / 参考 "+F(refM3)+" m³）",teal);
   float[] w={150,150,150};
   PTable(new[]{"指标","实际","参考"},w,muted);
   PTable(new[]{"日末缺水 mm",F(a.endDeficitMm),F(b.endDeficitMm)},w,white);
   PTable(new[]{"实际耗水 mm",F(a.actualETMm),F(b.actualETMm)},w,white);
   PTable(new[]{"排水 mm",F(a.drainageMm),F(b.drainageMm)},w,white);
   double dDet=a.endDeficitMm-b.endDeficitMm,dDrain=(a.drainageMm-b.drainageMm)*area/1000.0;
   PNote("差异：日末缺水 "+(dDet>=0?"+":"")+F(dDet)+" mm · 额外排水 "+(dDrain>=0?"+":"")+F(dDrain)+" m³",Math.Abs(dDet)>1e-6?orange:muted);
  }

  // ---------- 上下文 / 决策历史 ----------
  string ContextPath{get{return Path.Combine(Application.persistentDataPath,"management_context.json");}}
  string HistoryPath{get{return Path.Combine(Application.persistentDataPath,"decision_history.json");}}

  void SaveManagementContext(){
   try{
    var c=new ManagementContext{runId=sim.RunId,recommendedDay=recommendedDay,recommendedVersion=recommendedVersion,
     evaluationStartDay=evaluationStartDay,recommendedM3=recommendedM3,planBudgetSet=planBudgetSet,planBudget=planBudget,
     attentionPause=attentionPause,acknowledged=acknowledgedAttention.ToArray()};
    File.WriteAllText(ContextPath,JsonUtility.ToJson(c),Encoding.UTF8);
   }catch{}
  }
  void LoadManagementContext(){
   try{
    if(!File.Exists(ContextPath))return;
    var c=JsonUtility.FromJson<ManagementContext>(File.ReadAllText(ContextPath));
    if(c==null||c.runId!=sim.RunId)return;
    recommendedDay=c.recommendedDay;recommendedVersion=c.recommendedVersion;recommendedM3=c.recommendedM3;
    planBudgetSet=c.planBudgetSet;planBudget=c.planBudget;attentionPause=c.attentionPause;
    evaluationStartDay=Math.Max(1,c.evaluationStartDay);
    acknowledgedAttention.Clear();
    if(c.acknowledged!=null)foreach(var k in c.acknowledged)acknowledgedAttention.Add(k);
   }catch{}
  }
  void RecordDecision(double[] totals){
   try{
    var ci=CultureInfo.InvariantCulture;
    var sb=new StringBuilder();
    sb.Append("{\"runId\":").Append(Json(sim.RunId)).Append(",\"day\":").Append(sim.Day)
      .Append(",\"version\":").Append(sim.PlanVersion)
      .Append(",\"totals\":[").Append(string.Join(",",totals.Select(v=>v.ToString("R",ci)).ToArray())).Append("]")
      .Append(",\"delivered\":[").Append(string.Join(",",sim.Zones.Select(z=>z.delivered.ToString("R",ci)).ToArray())).Append("]}\n");
    File.AppendAllText(HistoryPath,sb.ToString(),Encoding.UTF8);
   }catch{}
  }
 }
}
