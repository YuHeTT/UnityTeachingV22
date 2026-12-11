using System;
using System.Collections.Generic;

namespace Irrigation {
 // 评分汇总（纯数据，可从 Records 反复重建）
 [Serializable] public class ScoreSummary {
  public int days,fromDay,toDay;
  public double potentialM3,actualM3,waterM3,leakM3,extraDrainM3,lossM3;
  public bool hasDemand;
  public double score=double.NaN;
  public string status="等待首次日结";
  public double[] zoneScore=new double[6],zonePotential=new double[6],zoneActual=new double[6],zoneLoss=new double[6];
  public int worstZone=-1;
  public bool Ok{get{return days>0&&hasDemand;}}
  public string ScoreText{get{return hasDemand?score.ToString("F2")+" 分":"本期无有效耗水需求";}}
 }

 // 管理成绩：供水保障 = 100 × Σ实际耗水体积 ÷ Σ潜在耗水体积；
 // 可避免损失 = 主管漏水 + Σ各田(实际排水深 − 无灌溉排水深)⁺ × 面积 ÷ 1000。
 // 只读计算，不修改 Sim 任何状态。
 public static class ManagementScore {
  public static ScoreSummary Evaluate(IList<DayRecord> records,double[] areas,int throughDay=137,int fromDay=1){
   var s=new ScoreSummary{fromDay=fromDay,toDay=throughDay};
   for(int i=0;i<6;i++){s.zoneScore[i]=double.NaN;}
   if(records==null||areas==null)return s;
   foreach(var r in records){
    if(r==null||r.zones==null||r.zones.Length<6)continue;
    if(r.day<fromDay||r.day>throughDay)continue;
    s.days++;
    s.waterM3+=r.sourceM3;
    s.leakM3+=r.leakM3;
    double kc=Sim.CropKc(r.day);
    for(int i=0;i<6;i++){
     var z=r.zones[i];
     double area=areas[i];
     double potential=r.et0*kc*area/1000.0;              // m³
     double actual=z.et*area/1000.0;                      // m³
     double noIrrigation=Math.Max(0.0,r.rain-z.d0);       // 无灌溉时的自然排水深 mm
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
   s.status=s.days==0?"等待首次日结":(s.hasDemand?"正常":"本期无有效耗水需求");
   double worst=double.MaxValue;
   for(int i=0;i<6;i++){
    s.zoneScore[i]=s.zonePotential[i]>1e-9?Math.Min(100.0,100.0*s.zoneActual[i]/s.zonePotential[i]):double.NaN;
    s.zoneLoss[i]+=0; // 漏水按全区分摊，不重复计入单田
    if(!double.IsNaN(s.zoneScore[i])&&s.zoneScore[i]<worst){worst=s.zoneScore[i];s.worstZone=i;}
   }
   return s;
  }
  public static int StageIndex(int day){for(int i=4;i>=0;i--)if(day>=Sim.Nodes[i])return i;return 0;}
  public static int StageEnd(int index){return index<4?Sim.Nodes[index+1]-1:137;}
  public static int StageStart(int index){return Sim.Nodes[index];}
 }
}
