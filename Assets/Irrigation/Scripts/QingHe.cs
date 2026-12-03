using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
namespace Irrigation {
 [Serializable] public class AiMessage {public string role,content;public AiMessage(string r,string c){role=r;content=c;}}
 [Serializable] public class AiRequest {public string question,context;public AiMessage[] history;}
 [Serializable] public class AiReply {public string answer,error,model;public bool configured;}
 public partial class PrototypeUI {
  RectTransform mascot,chatPanel,chatContent;Text chatText,chatStatus;InputField chatInput;ScrollRect chatScroll;bool aiPending;List<AiMessage> aiHistory=new List<AiMessage>();string chatDisplay="青禾：你好，我可以解释田块状态、灌溉计划和设备告警。";const string BridgeUrl="http://127.0.0.1:58931";
  RectTransform Portrait(Transform parent,float x,float y,float w,float h){var r=Rect(parent,"QingHePortrait",x,y,w,h);r.gameObject.AddComponent<QingHePortrait>().raycastTarget=false;return r;}
  void BuildMascot(){mascot=Panel(assistantLayer,"QingHeDraggable",PlayerPrefs.GetFloat("QingHeX",1120),PlayerPrefs.GetFloat("QingHeY",820),150,220,new Color(0,0,0,.01f));Portrait(mascot,0,0,150,210);var name=Label(mascot,"青禾 · 点击答疑",0,192,150,26,16,teal);name.alignment=TextAnchor.MiddleCenter;var drag=mascot.gameObject.AddComponent<QingHeDrag>();drag.owner=this;}
  public void MoveMascot(Vector2 delta){float scale=root.GetComponent<Canvas>().scaleFactor;mascot.anchoredPosition+=delta/Mathf.Max(.01f,scale);var p=mascot.anchoredPosition;p.x=Mathf.Clamp(p.x,10,1755);p.y=Mathf.Clamp(p.y,-840,-145);mascot.anchoredPosition=p;}
  public void RememberMascot(){PlayerPrefs.SetFloat("QingHeX",mascot.anchoredPosition.x);PlayerPrefs.SetFloat("QingHeY",-mascot.anchoredPosition.y);PlayerPrefs.Save();}
  public void OpenQingHe(){if(menuOpen||equipmentOpen||guideOpen||busy)return;OpenChat();}
  void OpenChat(){StartAiBridge();chatOpen=true;mascot.gameObject.SetActive(false);Clear(assistantLayer);var p=Panel(assistantLayer,"QingHeChat",848,162,1048,860,surface);Glass(p);chatPanel=p;Portrait(p,24,25,128,180);Label(p,"青禾 · 灌区助手",172,28,650,48,32,white);chatStatus=Label(p,"正在连接DeepSeek…",174,89,650,34,20,teal);Label(p,DayText(sim.Day)+" · 当前关注 "+sim.Zones[selected].id+"田",174,135,650,34,20,muted);Button(p,"关闭",900,30,120,40,CloseChat);
   var viewport=Rect(p,"ChatViewport",24,220,1000,400);viewport.gameObject.AddComponent<Image>().color=Alpha(card,.2f);viewport.gameObject.AddComponent<RectMask2D>();chatContent=Rect(viewport,"Conversation",18,12,964,600);chatText=Label(chatContent,chatDisplay,0,0,950,2000,22,white);chatScroll=viewport.gameObject.AddComponent<ScrollRect>();chatScroll.viewport=viewport;chatScroll.content=chatContent;chatScroll.horizontal=false;chatScroll.movementType=ScrollRect.MovementType.Clamped;chatScroll.scrollSensitivity=35;
   string[] questions={"为什么当前田块这样供水？","B0、B1、B2有什么区别？","现在下一步该做什么？"};for(int i=0;i<3;i++){string q=questions[i];Button(p,q,24+i*340,635,328,38,()=>{chatInput.text=q;SendQuestion();});}
   var input=Panel(p,"QuestionInput",24,693,820,120,card);chatInput=input.gameObject.AddComponent<InputField>();var text=Label(input,"",14,10,792,100,22,white);text.raycastTarget=true;chatInput.textComponent=text;var placeholder=Label(input,"输入问题，例如：为什么A田今天暂缓补水？",14,10,792,100,21,muted);chatInput.placeholder=placeholder;chatInput.lineType=InputField.LineType.MultiLineNewline;chatInput.characterLimit=2000;chatInput.customCaretColor=true;chatInput.caretColor=teal;chatInput.selectionColor=Alpha(teal,.25f);
   Button(p,"发送",864,693,160,56,SendQuestion,true);Button(p,"教学",864,758,160,55,()=>{CloseChat();BeginGuide("基础");});UpdateChatText();StartCoroutine(CheckAiHealth());
  }
  void CloseChat(){chatOpen=false;if(assistantLayer==null)return;Clear(assistantLayer);BuildMascot();mascot.gameObject.SetActive(!menuOpen&&!guideOpen);}
  void UpdateChatText(){if(!chatOpen||chatText==null)return;chatText.text=chatDisplay;float height=Mathf.Max(370,chatText.preferredHeight+30);chatText.rectTransform.sizeDelta=new Vector2(950,height);chatContent.sizeDelta=new Vector2(964,height);Canvas.ForceUpdateCanvases();chatScroll.verticalNormalizedPosition=0;}
  void SendQuestion(){if(aiPending||chatInput==null||string.IsNullOrWhiteSpace(chatInput.text))return;string q=chatInput.text.Trim();chatInput.text="";StartCoroutine(AskQingHe(q));}
  IEnumerator AskQingHe(string question){aiPending=true;chatDisplay+="\n\n你："+question;UpdateChatText();if(chatStatus)chatStatus.text="青禾正在查看当前数据…";
   var requestData=new AiRequest{question=question,context=BuildAiContext(),history=aiHistory.Skip(Math.Max(0,aiHistory.Count-8)).ToArray()};using(var request=new UnityWebRequest(BridgeUrl+"/chat","POST")){request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(requestData)));request.downloadHandler=new DownloadHandlerBuffer();request.SetRequestHeader("Content-Type","application/json");request.timeout=70;yield return request.SendWebRequest();AiReply reply=null;try{reply=JsonUtility.FromJson<AiReply>(request.downloadHandler.text);}catch{}string answer;
    if(request.result==UnityWebRequest.Result.Success&&reply!=null&&!string.IsNullOrWhiteSpace(reply.answer)){answer=reply.answer;aiHistory.Add(new AiMessage("user",question));aiHistory.Add(new AiMessage("assistant",answer));if(chatStatus)chatStatus.text="DeepSeek · 已连接";}
    else{answer=reply!=null&&!string.IsNullOrEmpty(reply.error)?reply.error:"答疑服务暂时无法连接。你仍可使用青禾教学。";if(chatStatus)chatStatus.text="连接暂不可用";}chatDisplay+="\n\n青禾："+answer;UpdateChatText();}
   aiPending=false;
  }
  string BuildAiContext(){var b=new StringBuilder();b.AppendLine("第"+sim.Day+"天，共137天；当前生长阶段"+Sim.Stage(sim.Day)+"；"+(sim.FormalRun?"正式周期":"阶段练习"));b.AppendLine("当前页面="+view+"；选择="+sim.Zones[selected].id+"田；策略=B"+sim.Strategy+"；实际执行=B"+sim.ActualStrategy);b.AppendLine("巡检完成="+sim.Prepared+"；计划生成="+sim.Planned+"；批准="+sim.Approved+"；供水中="+sim.Running+"；暂停="+sim.Paused+"；日结="+sim.Finished);b.AppendLine("额度="+F(sim.Quota)+"m³；已取水="+F(sim.DailySource)+"m³；已送田="+F(sim.DailyZone)+"m³；漏失="+F(sim.DailyLeak)+"m³");b.AppendLine("告警="+(sim.WorkOpen?(sim.WorkOrder.stage<WorkStage.Diagnosed?sim.WorkOrder.target+"告警，待机器人排查":sim.WorkOrder.diagnosis):sim.Hot?sim.FaultText:"无活动告警")+"；事件状态="+sim.EventState);b.AppendLine("设备="+EquipmentName(false,sim.RobotKind)+"、"+EquipmentName(true,sim.DroneKind));
   if(sim.WeatherReadingUsable&&sim.StationWeather!=null&&sim.StationWeather.day==sim.Day)b.AppendLine("气象站观测：气温="+F(sim.StationWeather.temperatureC)+"℃，湿度="+F(sim.StationWeather.humidityPercent)+"%，风速="+F(sim.StationWeather.windMs)+"m/s");if(sim.Finished)b.AppendLine("今日实际降雨="+F(sim.Today.rain_mm)+"mm；实际最高/最低气温="+F(sim.Today.Tmax_C)+"/"+F(sim.Today.Tmin_C)+"℃");b.AppendLine("故障工单="+(sim.WorkOpen?sim.WorkOrder.target+"；阶段="+Sim.StageLabel(sim.WorkOrder.stage)+"；数据="+sim.WorkOrder.trust:"无待处理工单"));foreach(var z in sim.Zones)b.AppendLine(z.id+"田：面积="+F(z.area/10000)+"公顷；"+(sim.Prepared&&sim.SoilReadingUsable(Array.IndexOf(sim.Zones,z))?"日初估计/日末缺水="+F(z.FiniteD())+"mm，预警线="+F(sim.Finished?z.actualRaw:z.raw)+"mm，目标补水="+F(sim.TargetVolume(z))+"m³，策略建议="+F(sim.DecisionVolume(z,sim.Planned?sim.ActualStrategy:sim.Strategy))+"m³，计划="+F(z.allocated)+"m³，已供="+F(z.delivered)+"m³，判断="+sim.DecisionReason(z,sim.Strategy)+"，分配说明="+z.unmetReason:"今日读数不可用，需巡检或完成故障复测"));
   for(int i=0;i<3&&sim.Day+i<=137;i++){var w=sim.ForecastFor(sim.Day,sim.Day+i);if(w!=null)b.AppendLine("第"+(sim.Day+i)+"天预报：最高/最低气温="+F(w.Tmax_C)+"/"+F(w.Tmin_C)+"℃，降雨="+F(w.rain_mm)+"mm");}b.AppendLine("正式周期评估解锁="+sim.CanEvaluate);return b.ToString();
  }
  IEnumerator CheckAiHealth(){using(var r=UnityWebRequest.Get(BridgeUrl+"/health")){r.timeout=5;yield return r.SendWebRequest();if(chatStatus==null||!chatOpen)yield break;AiReply reply=null;try{reply=JsonUtility.FromJson<AiReply>(r.downloadHandler.text);}catch{}if(!aiPending)chatStatus.text=reply!=null&&reply.configured?"DeepSeek · 本机连接已就绪":"DeepSeek尚未配置 · 教学可用";}}
  string AiBridgePath(){return Path.GetFullPath(Path.Combine(Application.dataPath,"..",Application.isEditor?"Tools/AI/FieldFlowAiBridge.exe":"AI/FieldFlowAiBridge.exe"));}
  void StartAiBridge(){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
   string path=AiBridgePath();if(!File.Exists(path))return;try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo{FileName=path,Arguments="--serve",UseShellExecute=false,CreateNoWindow=true,WindowStyle=System.Diagnostics.ProcessWindowStyle.Hidden});}catch{Notify("AI连接服务未启动，可在设置中配置");}
#endif
  }
  void OpenAiConfiguration(){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
   string path=AiBridgePath();if(File.Exists(path))System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo{FileName=path,Arguments="--configure",UseShellExecute=false,CreateNoWindow=true});
#endif
  }
 }
 public class QingHeDrag:MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler,IPointerClickHandler {
  public PrototypeUI owner;bool moved;float dragAt=-10;public void OnBeginDrag(PointerEventData e){moved=true;}public void OnDrag(PointerEventData e){owner.MoveMascot(e.delta);}public void OnEndDrag(PointerEventData e){owner.RememberMascot();moved=false;dragAt=Time.unscaledTime;}public void OnPointerClick(PointerEventData e){if(!moved&&Time.unscaledTime-dragAt>.15f)owner.OpenQingHe();moved=false;}
 }
}
