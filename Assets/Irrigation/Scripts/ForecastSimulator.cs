using System;
using System.Collections.Generic;
using UnityEngine;

namespace Irrigation {
 public struct DayProjection {
  public int day;
  public double deficit,raw,risk,etMm,drainageMm;
  public bool breach,available;
 }
 // 三日只读推演：与 Sim.Risk 同一套顺序与公式，Risk 改为调用本类，保证"预测=原风险"
 public static class ForecastSimulator {
  static double Clamp(double v,double lo,double hi){return v<lo?lo:v>hi?hi:v;}
  public static List<DayProjection> Project(Sim sim,int zoneIndex,double volumeM3,int days=3){
   var list=new List<DayProjection>();
   if(sim==null||sim.Zones==null||zoneIndex<0||zoneIndex>=sim.Zones.Length)return list;
   var z=sim.Zones[zoneIndex];
   double d=z.est0,previous=sim.Root;
   for(int k=0;k<days&&sim.Day+k<=137;k++){
    int day=sim.Day+k;
    var w=sim.ForecastFor(sim.Day,day);
    if(w==null){list.Add(new DayProjection{day=day,available=false,risk=-1});continue;}
    double root=Sim.RootDepth(day);
    d+=1000*(Sim.FC-z.thetaInit)*Math.Max(0,root-previous);previous=root;
    double taw=1000*(Sim.FC-Sim.WP)*root,raw=Sim.Raw(day,w);
    double net=k==0?volumeM3*1000*Sim.E/z.area:0;
    double incoming=net+w.rain_mm;
    double wet=Math.Max(0,d-incoming),dp=Math.Max(0,incoming-d);
    double ks=Clamp((taw-wet)/(taw-raw),0,1);
    double et=Math.Min(ks*Sim.CropKc(day)*Sim.ReferenceET(w),Math.Max(0,taw-wet));
    d=wet+et;
    double v=Math.Max(0,d/raw-1);
    list.Add(new DayProjection{day=day,available=true,deficit=d,raw=raw,risk=v,breach=v>0,etMm=et,drainageMm=dp});
   }
   return list;
  }
  public static double MaxRisk(List<DayProjection> rows,out int first){
   int expected,available;
   return MaxRisk(rows,out expected,out available,out first);
  }
  // 同时返回窗口天数与有效预报天数，供界面区分“安全”与“预报缺失”
  public static double MaxRisk(List<DayProjection> rows,out int expected,out int available,out int first){
   expected=rows.Count;available=0;first=999;double risk=0;
   for(int k=0;k<rows.Count;k++){
    var p=rows[k];if(!p.available)continue;available++;
    if(p.breach&&first==999)first=k;risk=Math.Max(risk,p.risk);
   }
   return risk;
  }
 }
}
