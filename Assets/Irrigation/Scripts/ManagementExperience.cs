using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Irrigation {
 // 第二批：推荐快照 / 预算 / 即时预测；第三批：快进暂停；第四批：工单事实与成绩导出
 public partial class PrototypeUI {
  double[] recommendedM3;int recommendedDay=-1;double planBudget=-1;
  bool attentionPause=true;

  void CaptureRecommended(){
   recommendedM3=new double[6];
   for(int i=0;i<6;i++)recommendedM3[i]=sim.Zones[i].allocated;
   recommendedDay=sim.Day;planBudget=sim.Quota;
  }

  double[] DraftTotals(){
   var totals=new double[6];
   for(int i=0;i<6;i++){
    double v;
    if(!double.TryParse(draft[i],out v)||double.IsNaN(v)||double.IsInfinity(v)||v<0)return null;
    totals[i]=Math.Max(v,sim.Zones[i].delivered);
   }
   return totals;
  }

  void RestoreRecommended(){
   if(recommendedM3==null||recommendedDay!=sim.Day){detailNote="当天还没有推荐快照，先生成一次系统推荐。";return;}
   for(int i=0;i<6;i++)draft[i]=Math.Max(sim.Zones[i].delivered,recommendedM3[i]).ToString("F2");
   detailNote="已恢复系统推荐草稿（尚未提交）。";
  }

  // 对比“原建议”和“当前草稿”的三日缺水风险，供田块详情与手动编辑页使用
  void PreviewBlock(){
   if(!sim.Prepared||sim.Finished)return;
   var totals=DraftTotals();
   if(totals==null){PNote("草稿填写不完整，暂不能预测。",orange);return;}
   int i=selected;var z=sim.Zones[i];
   double rec=recommendedM3!=null&&recommendedDay==sim.Day?recommendedM3[i]:z.allocated;
   var a=ForecastSimulator.Project(sim,i,rec,3);
   var b=ForecastSimulator.Project(sim,i,totals[i],3);
   int firstA,firstB;double riskA=ForecastSimulator.MaxRisk(a,out firstA),riskB=ForecastSimulator.MaxRisk(b,out firstB);
   PNote("三日预测 · "+z.id+"田（原建议 "+F(rec)+" m³ / 草稿 "+F(totals[i])+" m³）",teal);
   float[] w={70,104,104,104};
   PTable(new[]{"日期","原建议缺水","草稿缺水","预警线"},w,muted);
   int n=Math.Max(a.Count,b.Count);
   for(int k=0;k<n;k++){
    string day=k<a.Count&&a[k].available?"第"+a[k].day+"天":"—";
    string da=k<a.Count&&a[k].available?F(a[k].deficit)+" mm":"预报暂缺";
    string db=k<b.Count&&b[k].available?F(b[k].deficit)+" mm":"预报暂缺";
    string raw=k<a.Count&&a[k].available?F(a[k].raw)+" mm":"—";
    PTable(new[]{day,da,db,raw},w,white);
   }
   if(riskB>riskA+1e-9)PNote("减少供水后，预计缺水风险上升"+(firstA!=999&&firstB!=999&&firstB<firstA?"；首次越线提前":"")+"。",orange);
   else if(riskB<=1e-9&&riskA<=1e-9)PNote("当前预报下，三日内均未越线。",muted);
   else PNote("最大风险：原建议 "+F(riskA)+" · 草稿 "+F(riskB),muted);
  }

  // 快进时的“重要情况”判定：日末越线 / 阶段结束
  string AttentionReason(){
   if(sim.Records.Count==0)return null;
   var last=sim.Records[sim.Records.Count-1];
   if(last==null||last.day!=sim.Day)return null;
   for(int i=0;i<6;i++){
    var z=last.zones[i];
    if(z.dend>z.actualRaw+1e-9)return "第"+last.day+"天 "+z.id+"田日末缺水超过预警线";
   }
   if(Array.IndexOf(Sim.Nodes,last.day)>=0&&last.day<137)return "第"+last.day+"天 阶段结束："+Sim.Stage(last.day);
   return null;
  }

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

  string ExportManagementReport(string dir){
   var s=ManagementScore.Evaluate(sim.Records,Sim.Areas,137,1);
   var sb=new StringBuilder();
   sb.AppendLine("{");
   sb.AppendLine("  \"schemaVersion\": 1,");
   sb.AppendLine("  \"runId\": "+Json(sim.RunId)+",");
   sb.AppendLine("  \"days\": "+s.days+",");
   sb.AppendLine("  \"score\": "+(double.IsNaN(s.score)?"null":s.score.ToString("F4"))+",");
   sb.AppendLine("  \"waterM3\": "+s.waterM3.ToString("F4")+",");
   sb.AppendLine("  \"leakM3\": "+s.leakM3.ToString("F4")+",");
   sb.AppendLine("  \"extraDrainM3\": "+s.extraDrainM3.ToString("F4")+",");
   sb.AppendLine("  \"lossM3\": "+s.lossM3.ToString("F4"));
   sb.AppendLine("}");
   Directory.CreateDirectory(dir);
   string path=Path.Combine(dir,"management_report.json");
   File.WriteAllText(path,sb.ToString(),Encoding.UTF8);
   return path;
  }
  static string Json(string v){return "\""+(v??"").Replace("\\","\\\\").Replace("\"","\\\"")+"\"";}
 }
}
