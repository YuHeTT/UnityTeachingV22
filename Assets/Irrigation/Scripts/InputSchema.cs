using System;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace Irrigation {
 public partial class Sim {
  public static bool CheckInputSchema(string json,out string reason){
   string[] weatherFields={"Tmax_C","Tmin_C","RHmax_pct","RHmin_pct","u2_m_s","Rn_MJ_m2_d","rain_mm"};
   foreach(string collection in new[]{"weather","forecasts"}){
    var list=Regex.Match(json,"\""+collection+"\"\\s*:\\s*\\[([\\s\\S]*?)\\]");if(!list.Success){reason="缺少"+collection+"数组";return false;}
    var rows=Regex.Matches(list.Groups[1].Value,"\\{[^{}]*\\}");if(rows.Count!=(collection=="weather"?137:408)){reason=collection+"记录数错误";return false;}
    foreach(Match row in rows){foreach(var field in weatherFields)if(!Regex.IsMatch(row.Value,"\""+field+"\"\\s*:")){reason=collection+"缺少字段"+field;return false;}
     if(!ValidWeather(JsonUtility.FromJson<WeatherDay>(row.Value))){reason=collection+"存在越界或非有限数";return false;}
     if(collection=="forecasts"){var f=JsonUtility.FromJson<Forecast>(row.Value);if(string.IsNullOrEmpty(f.issued_at)||string.IsNullOrEmpty(f.valid_date)||f.lead_day<0||f.lead_day>2){reason="预报签发/有效日/提前量无效";return false;}}
    }
   }
   reason="";return true;
  }
 }
 public partial class PrototypeUI {
  void InputFailureScreen(Exception error){
   Debug.LogError("输入验证失败："+error.Message);
   var canvas=new GameObject("InputFailure",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,1000);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
   root=canvas.GetComponent<RectTransform>();Panel(root,"Background",0,0,1600,1000,bg);var field=Rect(root,"PreservedField",20,120,950,760).gameObject.AddComponent<RawImage>();field.texture=texture;
   Label(root,"输入数据异常 · 仿真已停止",990,150,580,90,29,orange,true);Label(root,"田地场景已保留，当前不生成灌溉建议。\n请联系数据负责人检查天气输入。\n\n"+error.Message,990,280,580,320,22,white);
   if(FindObjectOfType<EventSystem>()==null)new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));Button(root,"退出",990,650,560,50,()=>Application.Quit());
  }
 }
}
