using System;
namespace Irrigation {
 [Serializable] public class StationWeatherSample {public int day;public string time,source;public double temperatureC,humidityPercent,windMs;}
 public partial class Sim {
  public StationWeatherSample StationWeather;
  public bool CaptureStationWeather(){
   if(!ValidWeather(Today)){LastError="天气环境字段无效，无法采集。";return false;}if(Offline){LastError="气象站连接失败，保留上次快照。";return false;}
   if(StationWeather!=null&&StationWeather.day==Day)return true;
   // Engineering approximation of a day-start station, separate from forecasts.
   // No intraday weather solver is introduced: daily minimum / maximum humidity
   // represent the early-morning baseline; rain and full-day extremes stay hidden.
   StationWeather=new StationWeatherSample{day=Day,time=Today.date+" 05:45",source="虚拟气象站 / 日初教学快照",temperatureC=Today.Tmin_C,humidityPercent=Today.RHmax_pct,windMs=Today.u2_m_s};
   Log("气象站发布日初环境快照；不提前公开全天实际雨量。");return true;
  }
 }
}
