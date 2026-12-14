using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Linq;
using System.Globalization;
using UnityEngine;

namespace Irrigation {
 // 评分自检：文档表 5 的四个分支 + 真实运行的可重建性
 public partial class PrototypeUI {
  // 六田统一耗水（用于 100 分案例）；zone 参数只影响 d0/dp
  DayRecord SyntheticRecord(int day,double et0,double rain,double leak,double d0,double dp,double allEt,int zone=0){
   var zones=new ZoneDay[6];
   for(int i=0;i<6;i++)zones[i]=new ZoneDay{id=((char)('A'+i)).ToString(),d0=i==zone?d0:0,dp=i==zone?dp:0,et=allEt,actualRaw=30,raw=30};
   return new DayRecord{day=day,et0=et0,rain=rain,leakM3=leak,sourceM3=0,forecastET0=et0,zones=zones};
  }
  IEnumerator ScoreReport(){
   yield return null;
   string session=null;var args=Environment.GetCommandLineArgs();
   for(int i=0;i<args.Length-1;i++)if(args[i]=="--session")session=args[i+1];
   string note=null;
   if(!string.IsNullOrEmpty(session)&&File.Exists(session)){
    try{sim=Sim.Restore(File.ReadAllText(session));note="已读取会话 "+session;}catch(Exception e){note="会话读取失败："+e.Message;}
   }else if(sim.Records.Count==0){
    note="未指定运行：请用 --session <session.json> 指定要导出的会话。";
   }
   string path=ExportManagementReport(Path.Combine(Application.dataPath,"..","Verification"),session);
   if(note!=null){Debug.Log("[Score] "+note);File.AppendAllText(path,"\n// "+note+"\n",Encoding.UTF8);}
   Debug.Log("[Score] report "+path);
   yield return new WaitForSeconds(.2f);
   Application.Quit();
  }
  IEnumerator ManagementScoreCheck(){
   yield return null;
   var lines=new List<string>();int fails=0;
   string dir0=Path.Combine(Application.dataPath,"..","Verification");Directory.CreateDirectory(dir0);
   string file0=Path.Combine(dir0,"评分验收.txt");
   File.WriteAllText(file0,"STARTED "+DateTime.Now.ToString("HH:mm:ss")+"\n",Encoding.UTF8);
   Action Flush=()=>{try{File.WriteAllText(file0,string.Join("\n",lines)+"\nRESULT "+(fails==0?"PASS":"FAIL "+fails)+"\n",Encoding.UTF8);}catch{}};
   Action<bool,string> A=(ok,msg)=>{lines.Add((ok?"PASS  ":"FAIL  ")+msg);if(!ok)fails++;Flush();};
   try{
   var r1=SyntheticRecord(1,5,0,0,10.5,0,1.5);
   var s1=ManagementScore.Evaluate(new List<DayRecord>{r1},Sim.Areas);
   A(Math.Abs(s1.score-100)<1e-6,"第1天无灌溉仍为 100.00（实际 "+s1.score.ToString("F2")+"）");
   A(Math.Abs(s1.waterM3)<1e-9,"第1天用水 0.00");
   var r2=SyntheticRecord(2,5,0,0,10.5,4.8,1.5);
   var s2=ManagementScore.Evaluate(new List<DayRecord>{r2},Sim.Areas);
   A(Math.Abs(s2.extraDrainM3-48.0)<1e-6,"过灌额外排水 48.00（实际 "+s2.extraDrainM3.ToString("F2")+"）");
   var r3=SyntheticRecord(3,5,20,0,10.5,9.5,1.5);
   var s3=ManagementScore.Evaluate(new List<DayRecord>{r3},Sim.Areas);
   A(Math.Abs(s3.extraDrainM3)<1e-9,"纯降雨额外排水 0.00（实际 "+s3.extraDrainM3.ToString("F2")+"）");
   var r4=SyntheticRecord(4,5,0,12,10.5,4.8,1.5);
   var s4=ManagementScore.Evaluate(new List<DayRecord>{r4},Sim.Areas);
   A(Math.Abs(s4.lossM3-(12+48))<1e-6,"漏水与排水不重复（损失 "+s4.lossM3.ToString("F2")+"）");
   var lossCase=SyntheticRecord(5,5,0,20,10.5,0,1.5);lossCase.sourceM3=100;
   var lossScore=ManagementScore.Evaluate(new[]{lossCase},Sim.Areas,5,5);
   A(Math.Abs(lossScore.score-100)<1e-6&&Math.Abs(lossScore.ManagementValue-80)<1e-6,"保障100、损失20%时管理得分80");
   A(Math.Abs(s1.ManagementValue-100)<1e-6,"无取水且无损失，管理得分保留保障值");
   var sAll=ManagementScore.Evaluate(new List<DayRecord>{r1,r2,r3,r4},Sim.Areas);
   A(sAll.days==4&&Math.Abs(sAll.lossM3-(12+48+48))<1e-6,"多日汇总：漏水一次 + 两天排水（"+sAll.lossM3.ToString("F2")+"）");
   try{
    sim=new Sim(sim.Data);sim.TeachingMode=false;
    for(int d=0;d<3;d++){sim.AutoDay();if(sim.Finished)sim.NextDay();}
    var sa=ManagementScore.Evaluate(sim.Records,Sim.Areas);
    var sb=ManagementScore.Evaluate(sim.Records,Sim.Areas);
    A(sa.days==sim.Records.Count&&sa.days>0,"真实记录天数 "+sa.days);
    A(Math.Abs(sa.score-sb.score)<1e-12&&Math.Abs(sa.lossM3-sb.lossM3)<1e-12,"重复计算结果一致");
    A(sa.score>=0&&sa.score<=100.0001,"分数范围 0—100（"+sa.score.ToString("F2")+"）");
    lines.Add("真实运行：保障="+sa.score.ToString("F2")+" 用水="+sa.waterM3.ToString("F2")+" 损失="+sa.lossM3.ToString("F2")+" 漏水="+sa.leakM3.ToString("F2")+" 额外排水="+sa.extraDrainM3.ToString("F2"));
   }catch(Exception e){A(false,"真实运行异常："+e.Message);}
   // 第二批：预测与 Risk 同源、风险随供水量单调、推荐快照可恢复、成绩可导出
   if(sim.Records.Count>0){
    var row0=ForecastSimulator.Project(sim,0,0,3);int fa0;double riskZero=ForecastSimulator.MaxRisk(row0,out fa0);
    var row1=ForecastSimulator.Project(sim,0,300,3);int fb0;double riskFull=ForecastSimulator.MaxRisk(row1,out fb0);
    int firstRef;double riskRef=sim.Risk(sim.Zones[0],0,out firstRef);
    A(Math.Abs(riskZero-riskRef)<1e-12,"预测与 Risk 同源一致（"+riskZero.ToString("F6")+"）");
    A(riskFull<=riskZero+1e-12,"供水量增加后风险不上升（"+riskFull.ToString("F6")+" ≤ "+riskZero.ToString("F6")+"）");
    CaptureRecommended();draft[0]="0";RestoreRecommended();
    A(draft[0]==sim.Zones[0].allocated.ToString("F2")||Math.Abs(double.Parse(draft[0])-sim.Zones[0].allocated)<1e-6,"推荐快照可恢复草稿");
    var last=sim.Records[sim.Records.Count-1];var probeZones=last.zones.Select(z=>new ZoneDay{id=z.id,d0=z.d0,dp=z.dp,et=z.et,dend=z.dend,actualRaw=z.actualRaw,raw=z.raw,actualM3=z.actualM3,approvedM3=z.approvedM3,plannedM3=z.plannedM3,need=z.need}).ToArray();var probe=new DayRecord{day=sim.Day,et0=last.et0,rain=0,leakM3=0,sourceM3=0,zones=probeZones};
    probe.zones[0].dend=probe.zones[0].actualRaw+1;sim.Records.Add(probe);
    A(!string.IsNullOrEmpty(AttentionReason()),"越线可触发快进暂停（"+AttentionReason()+"）");
    sim.Records.Remove(probe);
    try{string rep=ExportManagementReport(Path.Combine(Application.dataPath,"..","Verification"));A(File.Exists(rep)&&File.ReadAllText(rep).Contains("\"score\""),"成绩导出 management_report.json");}catch(Exception e){A(false,"导出异常："+e.Message);}
   }   // 数据质量：重复、换序、NaN、零预算、漏量预算、跨运行快照、区域化 JSON
   {
    var dupBase=SyntheticRecord(9,5,0,0,10.5,0,1.5);
    var a1=ManagementScore.Evaluate(new List<DayRecord>{dupBase,dupBase},Sim.Areas);
    A(a1.days==1&&a1.duplicateDays==1,"重复记录只计一次（"+a1.days+" 天）");
    var swapped=(ZoneDay[])dupBase.zones.Clone();
    var tmp=swapped[0];swapped[0]=swapped[3];swapped[3]=tmp;
    var rSwap=new DayRecord{day=9,et0=dupBase.et0,rain=0,leakM3=0,sourceM3=0,zones=swapped};
    var a2=ManagementScore.Evaluate(new List<DayRecord>{rSwap},Sim.Areas);
    A(Math.Abs(a2.score-100)<1e-6,"田块换序不影响分数（"+a2.score.ToString("F2")+"）");
    var bad=SyntheticRecord(10,double.NaN,0,0,0,0,1.5);
    var a3=ManagementScore.Evaluate(new List<DayRecord>{bad},Sim.Areas);
    A(a3.errors.Count>0&&a3.ScoreText.Contains("待核对"),"NaN 输入被识别为数据异常");
    planBudgetSet=true;planBudget=0;string be;
    var zeroTotals=new double[6];sim.DailySource=0;
    A(!BudgetValid(zeroTotals,out be)==false,"零预算且无占用时应通过");
    var over=new double[6];for(int i=0;i<6;i++)over[i]=sim.Zones[i].delivered;
    sim.DailySource=20;over[0]=25;
    A(!BudgetValid(over,out be),"已有漏量时预算按源端占用拦截（"+be+"）");
    sim.DailySource=0;planBudgetSet=false;
    CaptureRecommended();sim.RunId="other-run";
    A(!RecommendedValid,"跨运行的旧推荐不再可用");
    sim.RunId=recommendedRun;
    var oldC=CultureInfo.CurrentCulture;CultureInfo.CurrentCulture=new CultureInfo("fr-FR");
    try{string rep=ExportManagementReport(Path.Combine(Application.dataPath,"..","Verification"));string txt=File.ReadAllText(rep);
     A(txt.Contains("\"score\":")&&!txt.Contains("\"score\": 100,0"),"导出使用不变区域的小数点");}finally{CultureInfo.CurrentCulture=oldC;}
   }   // UI 冒烟：进入周期 → 打开总览（管理成绩块）→ 结算一天 → 打开日结页（结果卡）
   try{
    CloseMenu();StartNewCycle(0,0);OpenView("总体");
    ManagementBlock();DayScoreCard();StageScoreBlock();
    sim.AutoDay();if(sim.Finished)sim.NextDay();OpenView("日结");DayScoreCard();
    lines.Add("PASS  UI 路径：总览管理成绩块 / 日结结果卡 / 阶段复盘均可渲染");
   }catch(Exception e){A(false,"UI 路径异常："+e.Message);}
   }catch(Exception ex){lines.Add("EXCEPTION "+ex.GetType().Name+": "+ex.Message+"\n"+ex.StackTrace);fails++;} 
   lines.Add(fails==0?"RESULT PASS":"RESULT FAIL "+fails);
   string dir=Path.Combine(Application.dataPath,"..","Verification");Directory.CreateDirectory(dir);
   File.WriteAllText(Path.Combine(dir,"评分验收.txt"),string.Join("\n",lines),System.Text.Encoding.UTF8);
   Debug.Log("[Score]\n"+string.Join("\n",lines));
   yield return new WaitForSeconds(.2f);
   if(fails>0)Application.Quit(1);else Application.Quit();
  }
 }
}
