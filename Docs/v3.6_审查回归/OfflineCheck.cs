using System;
using System.Linq;
using System.Collections.Generic;
namespace Irrigation {
 static class OfflineCheck {
  static DayRecord Rec(int day,double et=1.5){
   return new DayRecord{day=day,sourceM3=20,zones=Enumerable.Range(0,6).Select(i=>new ZoneDay{id=((char)('A'+i)).ToString(),et=et}).ToArray()};
  }
  static int Main(){
   int fails=0;
   Action<bool,string> A=(ok,m)=>{ Console.WriteLine((ok?"PASS ":"FAIL ")+m); if(!ok)fails++; };
   var r=Rec(1);
   var s=ManagementScore.Evaluate(new List<DayRecord>{r},Sim.Areas);
   A(Math.Abs(s.score-100)<1e-6 && s.days==1,"BASE score=100 days=1");
   var dup=ManagementScore.Evaluate(new List<DayRecord>{r,r},Sim.Areas);
   A(dup.days==1 && dup.duplicateDays==1,"DUPLICATE 只计一次");
   var od=Rec(1);
   foreach(var z in od.zones)z.et=0;
   od.zones[0].et=1.5;
   double before=ManagementScore.Evaluate(new List<DayRecord>{od},Sim.Areas).score;
   var tmp=od.zones[0];od.zones[0]=od.zones[3];od.zones[3]=tmp;
   double after=ManagementScore.Evaluate(new List<DayRecord>{od},Sim.Areas).score;
   A(Math.Abs(before-after)<1e-9,"REORDER 换序不变 ("+before.ToString("F4")+")");
   var nan=Rec(1);nan.zones[0].et=double.NaN;
   var ns=ManagementScore.Evaluate(new List<DayRecord>{nan},Sim.Areas);
   A(ns.errors.Count>0 && !ns.Ok,"NAN 被识别");
   try{
    var se=ManagementScore.Evaluate(new List<DayRecord>{Rec(1)},new double[]{10000});
    A(se.errors.Count>0,"SHORT_AREAS 不抛异常");
   }catch(Exception e){ A(false,"SHORT_AREAS 抛 "+e.GetType().Name); }
   var partial=ManagementScore.Evaluate(new List<DayRecord>{Rec(39)},Sim.Areas,39,1);
   A(partial.missingDays==38 && partial.status.Contains("缺"),"PARTIAL_STAGE 缺 38 天");
   var sim=new Sim{Day=39,Mask=0};
   var miss=ForecastSimulator.Project(sim,0,0);
   int e1,a1,f1;
   double mr=ForecastSimulator.MaxRisk(miss,out e1,out a1,out f1);
   A(a1==0 && e1==3,"MISSING_FORECAST 全缺 ("+a1+"/"+e1+")");
   int count=0;double max=0;bool bad=false;
   foreach(int day in new[]{1,39,40,62,63,115,116,136,137})
   foreach(int mask in Enumerable.Range(0,8))
   foreach(int zone in Enumerable.Range(0,6))
   foreach(double vol in new double[]{0,30,90,180}){
    var sm=new Sim{Day=day,Root=Sim.RootDepth(day),Mask=mask};
    int oa,nb;
    double old=sm.OldRisk(sm.Zones[zone],vol,out oa);
    var rows=ForecastSimulator.Project(sm,zone,vol);
    double fresh=ForecastSimulator.MaxRisk(rows,out nb);
    if(oa!=nb || Math.Abs(old-fresh)>1e-12)bad=true;
    max=Math.Max(max,Math.Abs(old-fresh));count++;
   }
   A(!bad && count==1728,"RISK_PARITY "+count+" 组 maxΔ="+max.ToString("E2"));
   var s39=new Sim{Day=39,Mask=7};
   A(ForecastSimulator.Project(s39,0,0).Count==3,"PROJECT 长度 3");
   Console.WriteLine("RESULT "+(fails==0?"PASS":"FAIL "+fails));
   return fails==0?0:1;
  }
 }
}
