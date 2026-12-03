using System;
using System.Linq;
using System.IO;
using UnityEngine;

namespace Irrigation {
 // Public module entry points. The session coordinates them through Sim.
 public static class WeatherCalculator {
  public static double SaturationPressure(double temperatureC){return .6108*Math.Exp(17.27*temperatureC/(temperatureC+237.3));}
  public static double WindAtTwoMetres(double speedMs,double measurementHeightM){if(67.8*measurementHeightM-5.42<=1)throw new ArgumentOutOfRangeException("measurementHeightM");return speedMs*4.87/Math.Log(67.8*measurementHeightM-5.42);}
  public static double ReferenceET(WeatherDay w){
   double t=(w.Tmax_C+w.Tmin_C)/2,es=(SaturationPressure(w.Tmax_C)+SaturationPressure(w.Tmin_C))/2;
   double ea=(SaturationPressure(w.Tmin_C)*w.RHmax_pct+SaturationPressure(w.Tmax_C)*w.RHmin_pct)/200;
   double delta=4098*SaturationPressure(t)/Math.Pow(t+237.3,2),pressure=101.3*Math.Pow((293-.0065*1581)/293,5.26),gamma=.000665*pressure;
   return Math.Max(0,(.408*delta*w.Rn_MJ_m2_d+gamma*900/(t+273)*w.u2_m_s*(es-ea))/(delta+gamma*(1+.34*w.u2_m_s)));
  }
  // F07—F11 optional radiation derivation. Teaching JSON supplies Rn directly.
  public static double EarthDistanceFactor(int julianDay){return 1+.033*Math.Cos(2*Math.PI*julianDay/365);}
  public static double SolarDeclination(int julianDay){return .409*Math.Sin(2*Math.PI*julianDay/365-1.39);}
  public static double SunsetAngle(double latitudeRad,int julianDay){double argument=-Math.Tan(latitudeRad)*Math.Tan(SolarDeclination(julianDay));if(argument < -1-1e-12 || argument > 1+1e-12)throw new ArgumentOutOfRangeException("latitudeRad","Polar day/night is outside this case.");return Math.Acos(Sim.Clamp(argument,-1,1));}
  public static double ExtraterrestrialRadiation(double latitudeRad,int julianDay){double declination=SolarDeclination(julianDay),angle=SunsetAngle(latitudeRad,julianDay);return 24*60/Math.PI*.0820*EarthDistanceFactor(julianDay)*(angle*Math.Sin(latitudeRad)*Math.Sin(declination)+Math.Cos(latitudeRad)*Math.Cos(declination)*Math.Sin(angle));}
  public static double ClearSkyRadiation(double extraterrestrialMj,double elevationM){return (.75+2e-5*elevationM)*extraterrestrialMj;}
  public static double NetRadiation(double solarMj,double clearSkyMj,double maxTempC,double minTempC,double actualVapourKpa){if(clearSkyMj<=0)throw new ArgumentOutOfRangeException("clearSkyMj");double ratio=Math.Min(1,solarMj/clearSkyMj);if(ratio<.3)throw new ArgumentOutOfRangeException("solarMj","Rs/Rso below 0.3 requires quality review.");double netShortwave=.77*solarMj;double longwave=4.903e-9*(Math.Pow(maxTempC+273.16,4)+Math.Pow(minTempC+273.16,4))/2*(.34-.14*Math.Sqrt(Math.Max(0,actualVapourKpa)))*(1.35*ratio-.35);return netShortwave-longwave;}
 }
 public static class CropCalendar { public static double Kc(int day){return Sim.CropKc(day);} public static double RootMetres(int day){return Sim.RootDepth(day);}public static string Stage(int day){return Sim.Stage(day);} }
 public struct WaterStep {public double drainageMm,wetDeficitMm,stressFactor,actualETMm,endDeficitMm;}
 public static class SoilWaterBalance {
  public static WaterStep Step(double initialDeficitMm,double incomingMm,double totalAvailableMm,double readilyAvailableMm,double potentialETMm){double wet=Math.Max(0,initialDeficitMm-incomingMm);double ks=Sim.Clamp((totalAvailableMm-wet)/(totalAvailableMm-readilyAvailableMm),0,1);double et=Math.Min(ks*potentialETMm,Math.Max(0,totalAvailableMm-wet));return new WaterStep{drainageMm=Math.Max(0,incomingMm-initialDeficitMm),wetDeficitMm=wet,stressFactor=ks,actualETMm=et,endDeficitMm=wet+et};}
  public static double StorageFromTheta(double theta,double rootM){return 1000*theta*rootM;}
  public static double StorageFromDeficit(double deficitMm,double rootM){return 1000*Sim.FC*rootM-deficitMm;}
 }
 public static class RecommendationEngine {
  public static double NetDepthMm(double estimatedDeficitMm,double rawMm){return Math.Max(0,estimatedDeficitMm-.5*rawMm);}
  public static double SourceVolumeM3(double netDepthMm,double areaM2){return netDepthMm*areaM2/(1000*Sim.E);}
 }
 public sealed class SingleValveScheduler {readonly Sim state;public SingleValveScheduler(Sim state){this.state=state;}public void Build(){state.Schedule();}public bool Validate(double[] dailyTotalM3){return state.ValidatePlan(dailyTotalM3);} }
 [Serializable] public class DeviceTelemetry {
  public string timestamp,zone_id,valve_command,valve_feedback,fault_code;public double flow_source_m3h,flow_zone_m3h,volume_total_m3;public int sequence_id,epoch;
 }
 public static class DeviceSimulator {
  public static DeviceTelemetry Read(Sim state){bool on=state.Running&&!state.Paused&&!state.HasFault&&state.ActiveZone>=0;return new DeviceTelemetry{timestamp=state.Today.date+"T"+TimeSpan.FromHours(6+state.ClockSeconds/3600).ToString(@"hh\:mm\:ss")+"+08:00",zone_id=on?state.Zones[state.ActiveZone].id:"",flow_source_m3h=on?state.PumpRate:0,flow_zone_m3h=on?state.PumpRate-(state.Leak?Sim.EventNumber("leak","leak_m3h"):0):0,volume_total_m3=state.SourceMeter,valve_command=state.ValveCommands.Any(x=>x)?"开":"关",valve_feedback=state.ValveFeedbacks.Any(x=>x)?"开":"关",fault_code=state.HasFault?state.EventKey:"none",sequence_id=state.CommandSeq,epoch=state.SessionEpoch};}
 }
 public static class EventEngine {public static void Arm(Sim state,string eventId){state.Inject(eventId);}public static void Repair(Sim state){state.ResetFault();}}
 public static class ReportExporter {public static string Export(Sim state,string directory){return state.Export(directory);}}
 public static class DayRecordRepository {public static string Save(Sim state,string directory){return state.Save(directory);}public static Sim Load(string path){return Sim.Restore(File.ReadAllText(path));}}
}

