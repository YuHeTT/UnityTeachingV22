using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Irrigation {
 // 管理成绩的界面挂接：总体摘要、日结结果卡、阶段复盘
 public partial class PrototypeUI {
  ScoreSummary OverallScore(){return ManagementScore.Evaluate(sim.Records,Sim.Areas,137,Math.Max(1,evaluationStartDay));}
  void ManagementBlock(){
   var s=OverallScore();
   PSeparator();
   PNote("管理成绩 · 统计至 "+s.days+" 个已结算日",teal);
   PKV("管理得分",s.ManagementText,s.Ok?teal:orange);
   PKV("供水保障",s.ScoreText,s.Ok?teal:orange);
   PKV("累计用水",F(s.waterM3)+" m³");
   PKV("可避免损失",F(s.lossM3)+" m³");
   PNote("其中主管漏水 "+F(s.leakM3)+" m³ · 灌溉额外排水 "+F(s.extraDrainM3)+" m³",muted);
   PNote("状态："+s.status+(s.duplicateDays>0?" · 已忽略重复 "+s.duplicateDays+" 天":"")+(s.missingDays>0?" · 缺 "+s.missingDays+" 天":""),s.errors.Count>0?orange:muted);
   if(s.errors.Count>0)PNote("数据问题："+s.errors[0],orange);
   PButton("查看管理成绩",()=>OpenView("成绩"));
   if(s.Ok&&s.worstZone>=0&&s.worstZone<sim.Zones.Length&&s.worstZone<s.zoneScore.Length)
    PNote("当前保障最低："+sim.Zones[s.worstZone].id+"田 "+F(s.zoneScore[s.worstZone])+" 分",orange);
  }
  void DayScoreCard(){
   if(!sim.Finished||sim.Records.Count==0)return;
   var r=sim.Records[sim.Records.Count-1];
   if(r==null||r.day!=sim.Day)return;
   var s=ManagementScore.Evaluate(new List<DayRecord>{r},Sim.Areas,137,1);
   PNote("今日结果：管理 "+s.ManagementText+" · 保障 "+s.ScoreText+" · 取水 "+F(s.waterM3)+" m³ · 可避免损失 "+F(s.lossM3)+" m³",teal);
   if(s.extraDrainM3>1e-9||s.leakM3>1e-9)
    PNote("损失构成：漏水 "+F(s.leakM3)+" m³ · 额外排水 "+F(s.extraDrainM3)+" m³",muted);
  }
  void StageScoreBlock(){
   bool any=false;
   float[] w={70,90,90,105,105};
   var rows=new List<string[]>();
   for(int i=0;i<5;i++){
    int from=ManagementScore.StageStart(i),to=ManagementScore.StageEnd(i);
    bool done=sim.Records.Any(x=>x.day==to)||(to==137&&sim.Completed);
    if(!done)continue;
    var s=ManagementScore.Evaluate(sim.Records,Sim.Areas,to,from);
    if(s.days>0&&s.missingDays>0&&!rows.Any()){rows.Add(new[]{"阶段","管理","保障","用水 m³","损失 m³"});rows.Add(new[]{Sim.Stage(from),"记录缺失 "+s.missingDays+" 天","—","—","—"});continue;}
    if(!any){rows.Add(new[]{"阶段","管理","保障","用水 m³","损失 m³"});any=true;}
    rows.Add(new[]{Sim.Stage(from),s.ManagementText,s.ScoreText,F(s.waterM3),F(s.lossM3)});
   }
   if(!any)return;
   PNote("阶段复盘 · 按已完成阶段汇总当前运行",teal);
   for(int i=0;i<rows.Count;i++)PTable(rows[i],w,i==0?muted:white);
   PSeparator();
  }
 }
}
