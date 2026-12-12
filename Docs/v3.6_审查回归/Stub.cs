using System;
using System.Linq;
using System.Collections.Generic;
namespace UnityEngine { }
namespace Irrigation {
 public class Zone { public string id; public double area, thetaInit=.255, est0, allocated, delivered; }
 public class ZoneDay { public string id; public double d0, dp, et, dend, actualRaw=30, raw=30, actualM3, approvedM3, plannedM3, need; }
 public class DayRecord { public int day; public string runId="A"; public double et0=5, rain, sourceM3, leakM3, forecastET0; public ZoneDay[] zones; }
 public class WeatherDay { public double rain_mm, ET=5; }
 public partial class Sim {
  public const double FC=.29, WP=.13, E=.85;
  public static int[] Nodes={1,40,63,87,116};
  public static double[] Areas={10000,12000,8000,15000,11000,14000};
  public int Day=1, Mask=7;
  public double Root=.3;
  public Zone[] Zones=Enumerable.Range(0,6).Select(i=>new Zone{id=((char)('A'+i)).ToString(),area=Areas[i],est0=90}).ToArray();
  public static double Clamp(double v,double a,double b){ return Math.Min(b,Math.Max(a,v)); }
  public static double CropKc(int d){ return d<=39?.3:d<=62?.3+.9*(d-39)/23.0:d<=115?1.2:1.2-.85*(d-115)/22.0; }
  public static double RootDepth(int d){ return d<=39?.3:d<=62?.3+.7*(d-39)/23.0:1; }
  public static double ReferenceET(WeatherDay w){ return w.ET; }
  public static double Raw(int d,WeatherDay w){ return Clamp(.55+.04*(5-CropKc(d)*ReferenceET(w)),.1,.8)*1000*(FC-WP)*RootDepth(d); }
  public WeatherDay ForecastFor(int issue,int valid){ int k=valid-issue; return (Mask&(1<<k))==0?null:new WeatherDay{rain_mm=k==1?2:0,ET=5+k}; }
  public double OldRisk(Zone z,double volume,out int first){
   double d=z.est0,previous=Root,risk=0;first=999;
   for(int k=0;k<3&&Day+k<=137;k++){
    int day=Day+k;var w=ForecastFor(Day,day);if(w==null)continue;
    double root=RootDepth(day);d+=1000*(FC-z.thetaInit)*Math.Max(0,root-previous);previous=root;
    double taw=1000*(FC-WP)*root,raw=Raw(day,w),net=k==0?volume*1000*E/z.area:0;
    double wet=Math.Max(0,d-w.rain_mm-net),ks=Clamp((taw-wet)/(taw-raw),0,1);
    d=wet+Math.Min(ks*CropKc(day)*ReferenceET(w),Math.Max(0,taw-wet));
    double v=Math.Max(0,d/raw-1);if(v>0&&first==999)first=k;risk=Math.Max(risk,v);
   }
   return risk;
  }
 }
}
