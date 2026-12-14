using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Irrigation {
 // 评分汇总（纯数据，可从 Records 反复重建；带数据质量信息）
 [Serializable] public class ScoreSummary {
  public int days,fromDay,toDay,expectedDays,missingDays,duplicateDays;
  public double potentialM3,actualM3,waterM3,leakM3,extraDrainM3,lossM3;
  public bool hasDemand;
  public double score=double.NaN;
  public string status="等待首次日结";
  public double[] zoneScore=new double[6],zonePotential=new double[6],zoneActual=new double[6],zoneLoss=new double[6];
  public int worstZone=-1;
  public List<string> errors=new List<string>();
  public bool Ok{get{return days>0&&hasDemand&&errors.Count==0;}}
  public double LossFraction {
   get {
    if(waterM3>1e-9)return Math.Min(1.0,Math.Max(0.0,lossM3/waterM3));
    return lossM3>1e-9?1.0:0.0;
   }
  }
  public double ManagementValue {get{return hasDemand?score*(1.0-LossFraction):double.NaN;}}
  public string ManagementText {get{return Ok?ManagementValue.ToString("F2")+" 分":ScoreText;}}
  public string ScoreText{get{
   if(days==0)return "等待首次日结";
   if(errors.Count>0)return "成绩数据待核对";
   return hasDemand?score.ToString("F2")+" 分":"本期无有效耗水需求";
  }}
 }

 // 管理成绩：保障 = 100×Σ(et×面积)÷Σ(et0×Kc×面积)；损失 = 漏水 + Σ(实际排水−无灌溉排水)⁺×面积。
 // 只读；对重复、冲突、缺日、非有限值、id 换序做显式校验。
 public static class ManagementScore {
  static bool Finite(double v){return !double.IsNaN(v)&&!double.IsInfinity(v);}

  public static ScoreSummary Evaluate(IList<DayRecord> records,double[] areas,int throughDay=137,int fromDay=1){
   var s=new ScoreSummary{fromDay=fromDay,toDay=throughDay};
   for(int i=0;i<6;i++)s.zoneScore[i]=double.NaN;
   if(records==null||areas==null||areas.Length<6){s.errors.Add("田块面积参数缺失。");s.status="成绩数据待核对";return s;}
   var idArea=new Dictionary<string,double>();
   for(int i=0;i<6;i++){
    string id=((char)('A'+i)).ToString();
    if(!Finite(areas[i])||areas[i]<=0){s.errors.Add(id+"田面积无效。");continue;}
    idArea[id]=areas[i];
   }
   if(idArea.Count<6){s.status="成绩数据待核对";}
   var seenDay=new Dictionary<int,string>();
   s.expectedDays=Math.Max(0,throughDay-fromDay+1);
   foreach(var r in records){
    if(r==null||r.zones==null)continue;
    if(r.day<fromDay||r.day>throughDay)continue;
    if(r.zones.Length!=6){s.errors.Add("第"+r.day+"天记录田块数量不是 6。");continue;}
    if(!Finite(r.et0)||!Finite(r.rain)||!Finite(r.leakM3)||!Finite(r.sourceM3)){
     s.errors.Add("第"+r.day+"天存在非有限数值。");continue;
    }
    var ids=new HashSet<string>();bool badZone=false;
    for(int i=0;i<6;i++){
     var z=r.zones[i];
     if(z==null||string.IsNullOrEmpty(z.id)||!idArea.ContainsKey(z.id)||!ids.Add(z.id)){badZone=true;break;}
     if(!Finite(z.et)||!Finite(z.dp)||!Finite(z.d0)||!Finite(z.actualM3)){badZone=true;break;}
     if(z.et<0||z.dp<0||z.d0<0){badZone=true;break;}
    }
    if(badZone){s.errors.Add("第"+r.day+"天田块数据无效（id/数值）。");continue;}
    string sig=Signature(r);
    string prev;
    if(seenDay.TryGetValue(r.day,out prev)){
     if(prev==sig){s.duplicateDays++;continue;}
     s.errors.Add("第"+r.day+"天存在两份不同记录，已停止计入。");continue;
    }
    seenDay[r.day]=sig;
    s.days++;
    s.waterM3+=r.sourceM3;s.leakM3+=r.leakM3;
    double kc=Sim.CropKc(r.day);
    for(int i=0;i<6;i++){
     var z=r.zones[i];double area=idArea[z.id];
     double potential=r.et0*kc*area/1000.0;
     double actual=z.et*area/1000.0;
     if(actual>potential+1e-6&&potential>0)s.errors.Add("第"+r.day+"天 "+z.id+"田实际耗水超过潜在耗水。");
     double noIrrigation=Math.Max(0.0,r.rain-z.d0);
     double extra=Math.Max(0.0,z.dp-noIrrigation)*area/1000.0;
     if(potential<0)potential=0;
     if(actual<0)actual=0;
     s.potentialM3+=potential;s.actualM3+=actual;s.extraDrainM3+=extra;
     s.zonePotential[i]+=potential;s.zoneActual[i]+=actual;s.zoneLoss[i]+=extra;
    }
   }
   s.lossM3=s.leakM3+s.extraDrainM3;
   s.hasDemand=s.potentialM3>1e-9;
   s.score=s.hasDemand?Math.Min(100.0,100.0*s.actualM3/s.potentialM3):double.NaN;
   s.missingDays=Math.Max(0,s.expectedDays-s.days);
   double worst=double.MaxValue;
   for(int i=0;i<6;i++){
    s.zoneScore[i]=s.zonePotential[i]>1e-9?Math.Min(100.0,100.0*s.zoneActual[i]/s.zonePotential[i]):double.NaN;
    if(!double.IsNaN(s.zoneScore[i])&&s.zoneScore[i]<worst){worst=s.zoneScore[i];s.worstZone=i;}
   }
   s.status=s.days==0?"等待首次日结":
            s.errors.Count>0?"成绩数据待核对":
            !s.hasDemand?"本期无有效耗水需求":
            s.missingDays>0?"部分完成（缺 "+s.missingDays+" 天）":"正常";
   return s;
  }

  static string Signature(DayRecord r){
   var sb=new StringBuilder();
   var ci=CultureInfo.InvariantCulture;
   sb.Append(r.et0.ToString("R",ci)).Append('|').Append(r.rain.ToString("R",ci)).Append('|')
     .Append(r.leakM3.ToString("R",ci)).Append('|').Append(r.sourceM3.ToString("R",ci));
   for(int i=0;i<r.zones.Length;i++){
    var z=r.zones[i];
    sb.Append('|').Append(z.id).Append(':').Append(z.et.ToString("R",ci)).Append(',')
      .Append(z.dp.ToString("R",ci)).Append(',').Append(z.d0.ToString("R",ci)).Append(',')
      .Append(z.actualM3.ToString("R",ci));
   }
   return sb.ToString();
  }

  public static int StageIndex(int day){for(int i=4;i>=0;i--)if(day>=Sim.Nodes[i])return i;return 0;}
  public static int StageEnd(int index){return index<4?Sim.Nodes[index+1]-1:137;}
  public static int StageStart(int index){return Sim.Nodes[index];}
 }
}
