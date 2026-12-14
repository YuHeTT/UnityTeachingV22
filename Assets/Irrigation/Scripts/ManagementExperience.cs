using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Irrigation {
 // 第二批：推荐快照 / 预算 / 即时预测；第三批：快进暂停（去重）；第四批：工单事实与成绩导出
 public partial class PrototypeUI {
  // ---- 推荐快照（带运行身份） ----
  double[] recommendedM3;int recommendedDay=-1;string recommendedRun="";int recommendedVersion=-1;
  bool planBudgetSet;double planBudget=-1;
  bool attentionPause=true;
  readonly HashSet<string> acknowledgedAttention=new HashSet<string>();
  string attentionRun="";
  readonly bool[] breachActive=new bool[6];
  readonly int[] breachStart=new int[6];

  void ResetManagementContext(){
   jumpStrategy=-1;
   recommendedM3=null;recommendedDay=-1;recommendedRun="";recommendedVersion=-1;
   planBudgetSet=false;planBudget=-1;
   ResetAttentionState();
  }
  void ResetAttentionState(){
   acknowledgedAttention.Clear();attentionRun=sim==null?"":sim.RunId;
   for(int i=0;i<6;i++){breachActive[i]=false;breachStart[i]=0;}
  }

  void CaptureRecommended(){
   recommendedM3=new double[6];
   for(int i=0;i<6;i++)recommendedM3[i]=sim.Zones[i].allocated;
   recommendedDay=sim.Day;recommendedRun=sim.RunId;recommendedVersion=sim.PlanVersion;
   planBudgetSet=true;planBudget=sim.Quota;
  }
  bool RecommendedValid{get{return recommendedM3!=null&&recommendedDay==sim.Day&&recommendedRun==sim.RunId;}}

  // 统一草稿口径：不静默抬高；返回 null 时 detailNote 已写好原因
  double[] DraftTotals(bool silent=false){
   var totals=new double[6];
   for(int i=0;i<6;i++){
    double v;
    if(!double.TryParse(draft[i],NumberStyles.Float,CultureInfo.InvariantCulture,out v)){
     if(!silent)detailNote="请填写六区有效水量。";return null;
    }
    if(double.IsNaN(v)||double.IsInfinity(v)||v<0){if(!silent)detailNote="水量必须是非负有限数。";return null;}
    if(v<sim.Zones[i].delivered-1e-6){if(!silent)detailNote=sim.Zones[i].id+"田不能低于实际已供 "+F(sim.Zones[i].delivered)+" m³。";return null;}
    totals[i]=v;
   }
   return totals;
  }
  double PlannedSource(double[] totals){double extra=0;for(int i=0;i<6;i++)extra+=Math.Max(0,totals[i]-sim.Zones[i].delivered);return sim.DailySource+extra;}
  bool BudgetValid(double[] totals,out string error){
   error="";
   if(!planBudgetSet)return true;
   if(double.IsNaN(planBudget)||double.IsInfinity(planBudget)||planBudget<0){error="计划用水上限必须是有限的非负数。";return false;}
   if(planBudget<sim.DailySource-1e-6){error="计划上限不能低于今日已取水 "+F(sim.DailySource)+" m³。";return false;}
   if(planBudget>sim.Quota+1e-6){error="计划上限不能超过当前额度 "+F(sim.Quota)+" m³。";return false;}
   double planned=PlannedSource(totals);
   if(planned>planBudget+1e-6){error="预计源端占用 "+F(planned)+" m³ 超过本次上限 "+F(planBudget)+" m³。";return false;}
   return true;
  }
  void RestoreRecommended(){
   if(!RecommendedValid){detailNote="当天没有可用的推荐快照，请先生成系统推荐。";return;}
   for(int i=0;i<6;i++)draft[i]=Math.Max(sim.Zones[i].delivered,recommendedM3[i]).ToString("F2",CultureInfo.InvariantCulture);
   detailNote="已恢复系统推荐草稿（尚未提交）。";
  }

  // ---- 预测 ----
  void PreviewBlock(){
   if(!sim.Prepared||sim.Finished)return;
   var totals=DraftTotals(silent:true);
   if(totals==null){
    PNote("请检查供水量，填写有效数值且不低于已供量。",orange);
    return;
   }
   int i=selected;var z=sim.Zones[i];
   double rec=RecommendedValid?recommendedM3[i]:z.allocated;
   var a=ForecastSimulator.Project(sim,i,rec,3);
   var b=ForecastSimulator.Project(sim,i,totals[i],3);
   int expA,avA,expB,avB;
   double riskA=ForecastSimulator.MaxRisk(a,out expA,out avA,out _);
   double riskB=ForecastSimulator.MaxRisk(b,out expB,out avB,out _);
   PNote("三日预测 · "+z.id+"田（原建议 "+F(rec)+" / 草稿 "+F(totals[i])+" m³）",teal);
   float[] w={70,104,104,104};
   PTable(new[]{"日期","原建议缺水","草稿缺水","预警线"},w,muted);
   int n=Math.Max(a.Count,b.Count);
   for(int k=0;k<n;k++){
    string day=k<a.Count?"第"+a[k].day+"天":"—";
    string da=k<a.Count&&a[k].available?F(a[k].deficit)+" mm":"预报暂缺";
    string db=k<b.Count&&b[k].available?F(b[k].deficit)+" mm":"预报暂缺";
    string raw=k<a.Count&&a[k].available?F(a[k].raw)+" mm":"—";
    PTable(new[]{day,da,db,raw},w,white);
   }
   if(avA==0&&avB==0){PNote("暂无可用预报，无法判断三日风险。",orange);ZoneRiskList();return;}
   if(avA<expA||avB<expB)PNote("预报不完整：有效 "+Math.Min(avA,avB)+" / "+Math.Max(expA,expB)+" 天。",orange);
   if(riskB>riskA+1e-9)PNote("减少供水后，预计缺水风险上升。",orange);
   else if(avA>0&&avB>0&&riskB<=1e-9&&riskA<=1e-9)PNote("当前预报下，三日内均未越线。",muted);
   else PNote("最大风险：原建议 "+F(riskA)+" · 草稿 "+F(riskB),muted);
   ZoneRiskList();
  }

  // 六田风险列表：供预测页与成绩页复用
  void ZoneRiskList(){
   PNote("六田三日风险（当前草稿）",teal);
   float[] w={54,96,96,110,110};
   PTable(new[]{"田块","原建议","当前","首次越线","风险变化"},w,muted);
   var totals=DraftTotals(silent:true);
   for(int i=0;i<6;i++){
    double rec=RecommendedValid?recommendedM3[i]:sim.Zones[i].allocated;
    double now=totals!=null?totals[i]:rec;
    var a=ForecastSimulator.Project(sim,i,rec,3);
    var b=ForecastSimulator.Project(sim,i,now,3);
    int expA,avA,expB,avB;
    double ra=ForecastSimulator.MaxRisk(a,out expA,out avA,out _);
    double rb=ForecastSimulator.MaxRisk(b,out expB,out avB,out int firstB);
    string first=avB==0?"预报缺":(firstB==999?"未越线":"第"+Math.Min(sim.Day+firstB,137)+"天");
    string delta=avB==0?"—":(rb>ra+1e-9?"上升":rb<ra-1e-9?"下降":"持平");
    PTable(new[]{sim.Zones[i].id+"田",F(ra),F(rb),first,delta},w,delta=="上升"?orange:white);
   }
  }

  // ---- 快进暂停（阶段末 + 新越线片段，一次确认后不再重复） ----
  string AttentionReason(){
   if(sim==null)return null;
   if(attentionRun!=sim.RunId)ResetAttentionState();
   if(sim.Records.Count==0)return null;
   var last=sim.Records[sim.Records.Count-1];
   if(last==null||last.day!=sim.Day)return null;
   var reasons=new List<string>();
   for(int i=0;i<6;i++){
    var z=last.zones[i];
    bool breach=z.dend>z.actualRaw+1e-9;
    if(breach&&!breachActive[i]){breachActive[i]=true;breachStart[i]=last.day;}
    if(!breach){breachActive[i]=false;continue;}
    string key=sim.RunId+"|breach|"+i+"|"+breachStart[i];
    if(!acknowledgedAttention.Contains(key))reasons.Add(key+"|第"+last.day+"天 "+z.id+"田日末缺水超过预警线");
   }
   int stage=ManagementScore.StageIndex(last.day);
   if(last.day==ManagementScore.StageEnd(stage)&&last.day<137){
    string key=sim.RunId+"|stage|"+last.day;
    if(!acknowledgedAttention.Contains(key))reasons.Add(key+"|第"+last.day+"天 阶段结束："+Sim.Stage(last.day));
   }
   if(reasons.Count==0)return null;
   var text=new List<string>();
   foreach(var r in reasons){int bar=r.IndexOf('|');acknowledgedAttention.Add(r.Substring(0,bar));text.Add(r.Substring(bar+1));}
   return string.Join("；",text);
  }

  // ---- 工单事实 ----
  void FaultFacts(){
   if(!sim.HasFault&&!sim.WorkOpen)return;
   var w=sim.WorkOrder;
   PNote("工单事实",teal);
   if(w==null){PNote("设备告警未登记工单。"+sim.FaultText,muted);return;}
   PKV("受影响对象",string.IsNullOrEmpty(w.target)?sim.FaultText:w.target);
   PKV("故障前已供",F(w.deliveredBefore)+" m³");
   PKV("剩余待供",F(sim.Zones.Sum(z=>Math.Max(0,z.allocated-z.delivered)))+" m³");
   PKV("复测批次",string.IsNullOrEmpty(w.batchAfter)?(string.IsNullOrEmpty(w.batchBefore)?"—":w.batchBefore):w.batchAfter);
  }

  // ---- 导出（InvariantCulture，字段含范围与质量） ----
  string ExportManagementReport(string dir,string sessionPath=null){
   var s=ManagementScore.Evaluate(sim.Records,Sim.Areas,137,1);
   var ci=CultureInfo.InvariantCulture;
   var sb=new StringBuilder();
   sb.AppendLine("{");
   sb.AppendLine("  \"schemaVersion\": 1,");
   sb.AppendLine("  \"scoreRuleVersion\": 2,");
   sb.AppendLine("  \"runId\": "+Json(sim.RunId)+",");
   sb.AppendLine("  \"caseId\": "+Json(sim.CaseId)+",");
   sb.AppendLine("  \"sessionPath\": "+Json(sessionPath??"")+",");
   sb.AppendLine("  \"requestedFrom\": 1,");
   sb.AppendLine("  \"requestedTo\": 137,");
   sb.AppendLine("  \"actualFrom\": "+s.fromDay+",");
   sb.AppendLine("  \"actualTo\": "+s.toDay+",");
   sb.AppendLine("  \"uniqueDays\": "+s.days+",");
   sb.AppendLine("  \"missingDays\": "+s.missingDays+",");
   sb.AppendLine("  \"duplicateDays\": "+s.duplicateDays+",");
   sb.AppendLine("  \"potentialM3\": "+Num(s.potentialM3,ci)+",");
   sb.AppendLine("  \"actualM3\": "+Num(s.actualM3,ci)+",");
   sb.AppendLine("  \"score\": "+Num(double.IsNaN(s.score)?double.NaN:s.score,ci)+",");
   sb.AppendLine("  \"managementScore\": "+Num(s.ManagementValue,ci)+",");
   sb.AppendLine("  \"lossFraction\": "+Num(s.LossFraction,ci)+",");
   sb.AppendLine("  \"waterM3\": "+Num(s.waterM3,ci)+",");
   sb.AppendLine("  \"leakM3\": "+Num(s.leakM3,ci)+",");
   sb.AppendLine("  \"extraDrainM3\": "+Num(s.extraDrainM3,ci)+",");
   sb.AppendLine("  \"lossM3\": "+Num(s.lossM3,ci)+",");
   sb.AppendLine("  \"status\": "+Json(s.status)+",");
   sb.AppendLine("  \"errors\": ["+string.Join(",",s.errors.Select(Json).ToArray())+"]");
   sb.AppendLine("}");
   Directory.CreateDirectory(dir);
   string path=Path.Combine(dir,"management_report.json");
   File.WriteAllText(path,sb.ToString(),Encoding.UTF8);
   return path;
  }
  static string Num(double v,CultureInfo ci){return double.IsNaN(v)||double.IsInfinity(v)?"null":v.ToString("R",ci);}
  static string Json(string v){
   if(v==null)return "\"\"";
   var sb=new StringBuilder("\"");
   foreach(char c in v){
    switch(c){
     case '\"':sb.Append("\\\"");break;
     case '\\':sb.Append("\\\\");break;
     case '\n':sb.Append("\\n");break;
     case '\r':sb.Append("\\r");break;
     case '\t':sb.Append("\\t");break;
     default:if(c<0x20)sb.Append("\\u").Append(((int)c).ToString("x4"));else sb.Append(c);break;
    }
   }
   return sb.Append('\"').ToString();
  }
 }
}
