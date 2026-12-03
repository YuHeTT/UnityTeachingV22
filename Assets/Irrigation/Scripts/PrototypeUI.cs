using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Irrigation {
 public partial class PrototypeUI : MonoBehaviour {
  public Sim sim; RectTransform root,body,aside,metrics,bottom,overlay,rail; Font font; Camera cam; RenderTexture texture;
  Transform[] fields=new Transform[6],valves=new Transform[6]; List<Transform> plants=new List<Transform>();Transform station,drone,robot; Material groundMat;
  Color bg=C("0D1720"),surface=C("15232F"),card=C("1B2E3B"),line=C("2C4351"),muted=C("8CA4B4"),white=C("E9F1F5"),teal=C("46D4BB"),orange=C("F3B66C"),blue=C("69AFF4"),red=C("F17879");
  string[] Tabs={"场景总览","监测与预报","计算详情","灌溉建议","限水排程","设备执行","日终与日志","季末复盘"};
  string[] Steps={"读取任务","认识场景","查看监测","三日计算","独立建议","生成排程","审核批准","执行供水","故障恢复","日终结算","快进复盘","导出重置"};
  string tab="场景总览",toast="系统就绪",exportPath="";int selected,step;double speed=600;bool busy,pausedWall;
  float refreshAt;List<ComparisonResult> comparisons; RawImage worldImage;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot(){if(FindObjectOfType<PrototypeUI>()==null)new GameObject("IrrigationPrototype").AddComponent<PrototypeUI>();}
  void Awake(){
   Application.targetFrameRate=60;QualitySettings.vSyncCount=0;Application.runInBackground=true;
   font=Resources.Load<Font>("Chinese");if(font==null)font=Font.CreateDynamicFontFromOSFont("Microsoft YaHei",20);
   BuildWorld();BuildWorldTeaching();try{sim=Sim.Load();}catch(Exception error){InputFailureScreen(error);return;}sim.TeachingMode=false;EnsureOperations();EnableLiveEvents();BuildShell();BuildExperience();ApplyEquipmentModels();Refresh();StartCoroutine(ReadyMarker());
   if(Environment.GetCommandLineArgs().Contains("--operations-check"))StartCoroutine(OperationsCheck());else if(Environment.GetCommandLineArgs().Contains("--portrait-check"))StartCoroutine(PortraitCheck());else if(Environment.GetCommandLineArgs().Contains("--experience-check"))StartCoroutine(ExperienceCheck());else if(Environment.GetCommandLineArgs().Contains("--product-check"))StartCoroutine(ProductCheck());else if(Environment.GetCommandLineArgs().Contains("--workbench-check"))StartCoroutine(WorkbenchCheck());else if(Environment.GetCommandLineArgs().Contains("--smoke"))StartCoroutine(TeachingSmoke());else if(Environment.GetCommandLineArgs().Contains("--presentation-check"))StartCoroutine(PresentationCheck()); RememberDay();
  }
  static Color C(string hex){Color c;ColorUtility.TryParseHtmlString("#"+hex,out c);return c;}
  RectTransform Rect(Transform parent,string name,float x,float y,float w,float h){var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
  RectTransform Panel(Transform p,string name,float x,float y,float w,float h,Color color){var r=Rect(p,name,x,y,w,h);r.gameObject.AddComponent<Image>().color=color;return r;}
  Text Label(Transform p,string text,float x,float y,float w,float h,int size=18,Color? color=null,bool bold=false){
   var r=Rect(p,"Text",x,y,w,h);var t=r.gameObject.AddComponent<Text>();t.font=font;t.text=VisibleText(text);t.fontSize=size;t.color=color??white;t.fontStyle=FontStyle.Normal;t.alignment=TextAnchor.UpperLeft;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.raycastTarget=false;return t;
  }
  Button Button(Transform p,string title,float x,float y,float w,float h,Action action,bool primary=false,bool enabled=true,bool allowWhileBusy=false){
   var r=Panel(p,"Button_"+title,x,y,w,h,primary?teal:card);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();b.interactable=enabled;r.gameObject.AddComponent<ButtonPressGuard>();
   if(hudSprite!=null)StyleButton(r,primary);var colors=b.colors;colors.highlightedColor=new Color(1.18f,1.18f,1.18f,1);colors.pressedColor=new Color(.7f,.9f,1,1);colors.disabledColor=new Color(.5f,.55f,.6f,.5f);colors.fadeDuration=.13f;b.colors=colors;
   var t=Label(r,title,6,0,w-12,h,17,white,primary);t.alignment=TextAnchor.MiddleCenter;
   b.onClick.AddListener(()=>{if(busy&&!allowWhileBusy)return;action();Refresh();});return b;
  }
  readonly List<MaskableGraphic> clearBuffer=new List<MaskableGraphic>(64);
  void Clear(RectTransform p){
   for(int i=p.childCount-1;i>=0;i--){
    var child=p.GetChild(i).gameObject;
    // 先把子层级里的 MaskableGraphic 主动从 RectMask2D 的裁剪列表里摘出来，再销毁。
    // 直接 SetActive(false)+Destroy 时，ugui 可能把已失效的实例留在
    // RectMask2D.m_MaskableTargets 里（移除动作要先访问 CanvasRenderer，
    // 一旦它已被回收就会抛异常、移除被跳过），之后每次 Canvas 刷新都重复抛
    // MissingComponentException——“HudBorder”那道刷屏就是这个。
    // 注意：maskable 的 setter 只改字段、不会摘列表，必须显式 RecalculateClipping()。
    clearBuffer.Clear();child.GetComponentsInChildren(true,clearBuffer);
    for(int k=0;k<clearBuffer.Count;k++){
     var g=clearBuffer[k];if(g==null)continue;
     g.maskable=false;
     try{g.RecalculateClipping();}catch(Exception){/* 裁剪回调异常不应中断重建 */}
    }
    try{child.SetActive(false);}catch(Exception){/* 同上 */}
    Destroy(child);
   }
  }
  void Line(Transform p,float x,float y,float w){Panel(p,"Divider",x,y,w,1,line);}
  void Header(Transform p,string title,string desc){Label(p,title,24,20,940,38,26,white,true);Label(p,desc,24,67,940,43,16,muted);Line(p,24,115,952);}
  string F(double v){return v.ToString("F2");} string DateLabel(){return DayText(sim.Day)+(sim.Finished?" · 已日结":"");}
  void Notify(string s){toast=s;}
  void BuildShell(){TechWorkbenchBuild();}
  void Metric(float x,string label,string value,string hint,Color accent){var p=Panel(metrics,"Metric",x,0,326,78,card);Panel(p,"Accent",0,0,3,78,accent);Label(p,label,15,10,300,20,13,muted);Label(p,value,15,35,300,29,23,white,true);Label(p,hint,193,12,120,22,12,accent);}
  void Refresh(){WorkbenchRefresh();}
  void ZonesSelector(Transform p,float y){for(int i=0;i<6;i++){int id=i;Button(p,(i==selected?"● ":"")+sim.Zones[i].id+" 区",24+i*159,y,147,37,()=>{selected=id;step=1;},i==selected);}}
  void ScenePage(){
   Header(body,"场景总览","点击地块查看状态。所有场景物体使用方块，植物外观按五个日历阶段变化。");
   var viewport=Rect(body,"CubeViewport",24,135,952,406);worldImage=viewport.gameObject.AddComponent<RawImage>();worldImage.texture=texture;WorldLabels(viewport);
   var ev=viewport.gameObject.AddComponent<EventTrigger>();var entry=new EventTrigger.Entry{eventID=EventTriggerType.PointerClick};entry.callback.AddListener(e=>PickField((PointerEventData)e,viewport));ev.triggers.Add(entry);
   Label(body,"源端泵站  →  共用主管  →  A—F独立支路     移动站负责汇集监测与下发命令",32,555,940,24,15,muted);
   ZonesSelector(body,594);Label(body,"分区缺水 / 阈值",25,649,220,25,15,muted);
   for(int i=0;i<6;i++){var z=sim.Zones[i];Label(body,z.id+"  "+(sim.Prepared?F(z.FiniteD())+" / "+F(z.raw):"未采集"),220+i*125,650,123,24,14,z.FiniteD()>z.raw?orange:teal);}
  }
  void PickField(PointerEventData e,RectTransform viewport){Vector2 point;if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport,e.position,null,out point))return;
   var ray=cam.ViewportPointToRay(new Vector3(point.x/viewport.rect.width,1+point.y/viewport.rect.height,0));RaycastHit hit;
   if(Physics.Raycast(ray,out hit,200)){string n=hit.collider.name;if(n.StartsWith("Field_")){selected=n.Last()-'A';Refresh();}else if(n.StartsWith("Corn_")){selected=int.Parse(n.Substring(5));Refresh();}}
  }
  void MonitorPage(){
   Header(body,"监测与天气预报","预报 = 做灌溉决定时对未来天气的提前估计。预报参与排程；实际天气参与日结。");
   var w=sim.VisibleWeather();string[,] values={{"最高 / 最低气温",F(w.Tmax_C)+" / "+F(w.Tmin_C)+" ℃"},{"最高 / 最低湿度",F(w.RHmax_pct)+" / "+F(w.RHmin_pct)+" %"},{"2米风速",F(w.u2_m_s)+" m/s"},{"日净辐射",F(w.Rn_MJ_m2_d)+" MJ/(m²·d)"},{sim.Finished?"日终实际降雨":"预计日降雨",F(w.rain_mm)+" mm"},{"观测质量",!sim.Prepared?"今日未采集":sim.Sample.zones[selected].valid?"模拟读数 · 质检通过":"偏差超阈 · 隔离"}};
   for(int i=0;i<6;i++){int col=i%3,row=i/3;var p=Panel(body,"WeatherCard",24+col*320,137+row*84,304,72,card);Label(p,values[i,0],12,8,280,20,13,muted);Label(p,values[i,1],12,34,280,26,21,i==5&&sim.ProbeDrift?orange:white,true);}
   Label(body,"当时可取得的三日预报",24,315,500,30,21,white,true);
   for(int k=0;k<3&&sim.Day+k<=137;k++){var f=sim.ForecastFor(sim.Day,sim.Day+k);var p=Panel(body,"Forecast",24+k*320,356,304,112,card);
    Label(p,sim.Data.weather[sim.Day+k-1].date+(k==0?" 今天":k==1?" 明天":" 后天"),12,12,280,25,18,teal,true);
    Label(p,f==null?"无有效预报":F(f.Tmax_C)+" / "+F(f.Tmin_C)+" ℃    雨 "+F(f.rain_mm)+" mm",12,49,280,25,16);
    Label(p,"05:30签发，日期 "+sim.Today.date,12,83,280,20,12,muted);
   }
   
   Button(body,"五层读数 / 来源 / 质检",24,495,298,40,ShowSample,true);Button(body,"开始 / 复用批次",340,495,298,40,()=>StartCoroutine(Collect(false)));Button(body,"重新采样 / 新批次",655,495,321,40,()=>StartCoroutine(Collect(true)));
   Label(body,measuring?sampleProgress:!sim.Prepared?"今日未采集：画面只提供预报，土壤读数等待发布。":"批次 "+sim.Sample.id+" · "+(sim.SampleMinute/60).ToString("00")+":"+(sim.SampleMinute%60).ToString("00")+" · 虚拟探头",24,552,940,56,18,teal);
   Label(body,"每日先采集，再决策。采集动画不推进农业模型。",24,611,940,20,13,muted);
  }
  void CalcCard(float x,float y,string title,string value,string formula){var p=Panel(body,"Calculation",x,y,464,123,card);Label(p,title,14,12,435,22,15,muted);Label(p,value,14,42,435,33,25,teal,true);Label(p,formula,14,88,435,24,14);}
  void CalculationPage(){
   Header(body,"把天气和土壤接到缺水上","选择分区后，查看同一条计算链。单位保留在数值旁；完整公式见随附计算说明。");ZonesSelector(body,132);var z=sim.Zones[selected];
   if(!sim.Prepared){Label(body,"请先完成今日采集，随后显示估计与推荐。",24,220,900,80,24,orange);return;}
   CalcCard(24,188,"① 天气需求 → 参考蒸散 ET0",F(sim.ET0)+" mm/d","F01—F06：温度、湿度、风速、净辐射");
   CalcCard(512,188,"② 作物需求 → 潜在蒸散 ETpot",F(sim.ET0*sim.Kc)+" mm/d","F12：Kc "+F(sim.Kc)+" × ET0 "+F(sim.ET0));
   CalcCard(24,329,"③ 当前根区 → 总可用水 TAW",F(z.taw)+" mm","F13：1000 × (0.29 − 0.13) × "+F(sim.Root)+" m");
   CalcCard(512,329,"④ 水分预警 → 易利用水 RAW",F(z.raw)+" mm","F14：p = "+F(z.raw/z.taw)+"； RAW = p × TAW");
   Label(body,"⑤ "+z.id+"区灌前估计缺水 D0 = "+F(z.est0)+" mm",24,490,945,31,23,white,true);
   Label(body,"目标缺水 = 0.50 × RAW = "+F(.5*z.raw)+" mm    →    理论净建议 = "+F(z.need)+" mm",24,539,945,28,19,teal);
   Label(body,"缺水比 Dr / RAW = "+F(z.est0/z.raw)+"。超过1表示日模型越阈；图像颜色据此变化。",24,587,945,25,15,muted);
  }
  void TableHeader(Transform p,string[] titles,float[] xs,float y){Panel(p,"TableHead",24,y,952,35,card);for(int i=0;i<titles.Length;i++)Label(p,titles[i],xs[i],y+9,180,24,14,muted);}
  void AdvicePage(){
   Header(body,"各区独立灌溉建议","建议回答“这块田想补多少水”。排程会进一步考虑共享额度、泵时、阀门与未来风险。");
   if(!sim.Prepared){Label(body,"请先完成今日采集。",24,180,900,80,24,orange);return;}
   float[] xs={38,120,263,410,555,715,856};TableHeader(body,new[]{"分区","灌前缺水 mm","RAW mm","目标 mm","净需水 mm","源端需求 m³","泵时 h"},xs,139);
   for(int i=0;i<6;i++){var z=sim.Zones[i];double volume=z.need*z.area/(1000*Sim.E);float y=185+i*51;if(i==selected)Panel(body,"SelectedRow",24,y-3,952,43,card);
    string[] cols={z.id+" 区",F(z.est0),F(z.raw),F(.5*z.raw),F(z.need),F(volume),F(volume/sim.PumpRate)};for(int k=0;k<cols.Length;k++)Label(body,cols[k],xs[k],y+6,160,28,18,k==4?teal:white);}
   var a=sim.Zones[selected];Label(body,a.need<1e-8?"所选"+a.id+"区：当前缺水低于目标，理论建议为0，当天该区不排灌。":"所选"+a.id+"区：根区缺水超过目标，建议补 "+F(a.need)+" mm。",24,511,950,42,19,teal,true);
   Button(body,"查看这项推荐的理由",24,565,300,43,ShowReason,true);Label(body,"净需水 = max(0, D0 − 0.50 × RAW)\n源端需求 = 净需水 × 面积 ÷ (1000 × 0.85)；泵时 = 源端需求 ÷ 当前流量。",345,564,630,60,16,muted);
  }
  void SchedulePage(){
   Header(body,"限水排程 · 共享泵时间线","已选择 B"+sim.Strategy+"；本次计划 "+(sim.Planned?"B"+sim.ActualStrategy:"待生成")+"。"+(sim.ForecastFallbackReason!=""?sim.ForecastFallbackReason:"B0固定轮换 / B1当前缺水 / B2三日预报。"));
   for(int i=0;i<3;i++){int s=i;Button(body,new[]{"B0 固定轮换","B1 当前阈值","B2 三日风险"}[i],24+i*320,135,304,39,()=>{sim.Strategy=s;sim.Invalidate("修改策略为B"+s);},sim.Strategy==i);}
   double total=sim.Zones.Sum(z=>z.allocated),hours=total/sim.PumpRate;Label(body,"源端计划 "+F(total)+" / "+F(sim.Quota)+" m³    泵时 "+F(hours)+" / 10.00 h    同时开启阀门 ≤ 1",24,191,945,30,18,teal);
   Label(body,"共用泵",24,260,110,26,17,muted);Panel(body,"Track",135,251,829,58,card);
   float at=135;foreach(int i in sim.Order){var z=sim.Zones[i];float width=(float)(z.allocated/sim.PumpRate/10*829);if(width<1)continue;
    Panel(body,"Task_"+z.id,at,255,width,50,teal);if(z.delivered>0)Panel(body,"Delivered",at,255,width*(float)(z.delivered/z.allocated),50,blue);Label(body,z.id+"区",at+5,269,Math.Max(0,width-4),23,14,bg,true);at+=width+1;}
   Label(body,"0 h",135,319,80,24,13,muted);Label(body,"10 h",906,319,70,24,13,muted);
   TableHeader(body,new[]{"分区","分配总量 m³","已供量 m³","余下任务 m³","未满足理论需求 m³"},new float[]{38,200,380,560,745},365);
   for(int i=0;i<6;i++){var z=sim.Zones[i];string[] v={z.id+" 区",F(z.allocated),F(z.delivered),F(Math.Max(0,z.allocated-z.delivered)),F(Math.Max(0,z.need*z.area/(1000*Sim.E)-z.allocated))};float[] xx={38,200,380,560,745};for(int k=0;k<5;k++)Label(body,v[k],xx[k],410+i*29,220,24,16,k==4?orange:white);}
   Button(body,"额度 600 m³",24,577,172,29,()=>sim.SetQuota(600));Button(body,"额度 480 m³",208,577,172,29,()=>sim.SetQuota(480));Button(body,"额度 240 m³",392,577,172,29,()=>sim.SetQuota(240));Button(body,"反转供水顺序",583,577,190,29,()=>{if(!sim.Reorder())Notify("请先生成至少两个任务，停止执行后再修改顺序。");});
   Button(body,"手动水量",790,577,186,29,ManualMenu);Button(body,"查看缺口",790,330,186,29,ShowGap);Label(body,"未满足原因：额度 / 窗口 / 单区上限 / 时间片 / 暂无正风险。改额度与顺序后须重新批准。",24,612,960,22,13,muted);
  }
  void ExecutionPage(){
   Header(body,"设备执行与异常恢复","只执行批准版本。泵流量按仿真秒累计成过表量，渲染帧率与数值计算分开。");
   var w=Rect(body,"DeviceViewport",24,135,952,235);worldImage=w.gameObject.AddComponent<RawImage>();worldImage.texture=texture;
   string[,] vals={{"泵可用流量",F(sim.PumpRate)+" m³/h"},{"源端累计",F(sim.DailySource)+" m³"},{"分区累计",F(sim.DailyZone)+" m³"},{"主管漏量",F(sim.DailyLeak)+" m³"}};
   for(int i=0;i<4;i++){var p=Panel(body,"Meter",24+i*241,390,229,85,card);Label(p,vals[i,0],12,10,210,24,14,muted);Label(p,vals[i,1],12,43,210,29,22,i==3?orange:teal,true);}
   Label(body,"运行阀："+(sim.ActiveZone<0?"全部关闭":sim.Zones[sim.ActiveZone].id+" 区")+"    泵时："+F(sim.DailySeconds/3600)+" h    计划版本：v"+sim.PlanVersion,24,501,940,29,19);
   Label(body,sim.FaultText==""?"通信在线 · 会话 "+sim.SessionEpoch+" · 命令序号 "+sim.CommandSeq+"；事件入口在右侧。":sim.FaultText,24,548,940,40,18,sim.FaultText==""?muted:orange);
   Button(body,sim.Paused?"继续执行":"暂停执行",24,593,170,33,()=>{sim.Pause();Notify(sim.Paused?"仿真时钟已暂停。":"继续累计实际供水。");});
   Button(body,"速度 ×600",205,593,150,33,()=>speed=600);Button(body,"速度 ×3600",367,593,169,33,()=>speed=3600);Button(body,"速度 ×14400",548,593,170,33,()=>speed=14400);
   Button(body,"确认缺口并日结",730,593,246,33,()=>{sim.Running=false;sim.ActiveZone=-1;if(sim.CloseDay()){tab="日终与日志";Autosave();Notify("已按实供量结算；未完成量保留在日记录。");}else Notify(sim.LastError);},false,sim.Approved&&!sim.HasFault);
  }
  void DailyPage(){
   Header(body,"日终结算与可追溯日志","当天实际天气 + 实际供水 → 日末缺水。计划量不替代实际过表，预报雨不提前进入库存。");
   var f=sim.ForecastFor(sim.Day,sim.Day);Label(body,"预报雨量 "+(f==null?"缺测":F(f.rain_mm))+" mm     实际雨量 "+(sim.Finished?F(sim.Today.rain_mm):"日结后公开")+" mm     实供 "+F(sim.DailyZone)+" m³",24,139,940,30,20,teal);
   TableHeader(body,new[]{"分区","日初 mm","实供 m³","蒸散 mm","排水 mm","日末 mm","对账 mm"},new float[]{38,150,282,420,555,690,830},190);
   for(int i=0;i<6;i++){var z=sim.Zones[i];string[] v={z.id,F(z.d0),F(z.delivered),sim.Finished?F(z.et):"待结算",sim.Finished?F(z.dp):"待结算",sim.Finished?F(z.dend):"待结算",sim.Finished?z.storageResidual.ToString("E1"):"待结算"};float[] xx={38,150,282,420,555,690,830};for(int k=0;k<7;k++)Label(body,v[k],xx[k],238+i*33,160,26,16,k==6?teal:white);}
   Line(body,24,447,952);Label(body,"最近事件记录",24,466,940,28,20,white,true);
   var tail=sim.Logs.Skip(Math.Max(0,sim.Logs.Count-5)).ToArray();Label(body,string.Join("\n",tail),24,508,940,114,14,muted);
  }
  void ReportPage(){
   Header(body,"全季复盘 · 同输入策略比较","三策略从相同初始状态独立运行137日。图表显示实际跑出的结果，运行期间显示进度。");
   if(comparisons==null){Label(body,"还没有三策略批量结果",24,154,930,36,26,teal,true);Label(body,"点击“运行三策略对照”，后台逐日计算6区的137日记录。\n当前人工体验的土壤、设备和事件不会被对照运行改写。",24,213,935,75,19,muted);Button(body,"运行 B0 / B1 / B2 全季对照",24,330,620,51,()=>StartCoroutine(CompareAll()),true);Button(body,"将当前体验推进到第137天",24,404,620,47,()=>AuthorizeJump(137));}
   else{
    double max=comparisons.Max(c=>c.volume);for(int i=0;i<3;i++){var c=comparisons[i];float y=145+i*123;Label(body,c.strategy+"  "+new[]{"固定轮换","当前阈值","三日风险"}[i],24,y,400,28,21,white,true);Panel(body,"BarTrack",24,y+43,500,23,card);Panel(body,"Bar",24,y+43,(float)(500*c.volume/Math.Max(1,max)),23,i==2?teal:blue);Label(body,F(c.volume)+" m³",540,y+38,220,30,23,teal,true);Label(body,"越阈比例 "+F(c.stress*100)+" %    泵时 "+F(c.hours)+" h",24,y+80,900,27,16,muted);}
    Label(body,"显示用水与缺水风险的权衡；当前模型不计算产量或经济收益。",24,526,940,30,17,orange);
    Button(body,"重新计算三策略",24,575,300,38,()=>StartCoroutine(CompareAll()));Button(body,"导出对照结果",345,575,300,38,ExportComparison);Button(body,"六组 / 18个全季算例",667,575,309,38,ShowMatrix);
   }
   if(comparisons!=null){sim.ComparisonViewed=true;sim.AssessReport();}var summary=sim.Summary();Label(body,"当前体验已结算 "+sim.Records.Count+" 日  /  用水 "+F(summary.volume)+" m³",24,619,950,18,12,muted);
  }
  void Inspector(){
   if(!sim.TeachingMode){PresentationInspector();return;}
   var z=sim.Zones[selected];Label(aside,sim.TeachingMode?"教学任务 "+(sim.Lesson+1)+" / 5":"自由实验模式",20,16,300,28,20,teal,true);
   Label(aside,sim.TeachingMode?Sim.LessonTitles[sim.Lesson]:"选择地块，比较方案",20,54,296,27,19,white,true);
   Label(aside,sim.TeachingMode?Sim.Goals[sim.Lesson]:"自由修改额度、策略和手动水量。硬约束保持生效。",20,95,296,81,17,muted);
   Label(aside,"进度 "+sim.Score+" / 100   "+(sim.LessonDone[sim.Lesson]?"本任务已完成":"等待完成条件"),20,180,296,25,16,sim.LessonDone[sim.Lesson]?teal:orange);Line(aside,20,219,296);
   Label(aside,z.id+"区  /  当前对象",20,235,296,25,20,white,true);
   string missing=!sim.Prepared?"今日未采集":F(sim.Finished?z.dend:z.est0)+" mm";
   Label(aside,"当前缺水       "+missing+"\n系统推荐       "+(sim.Prepared?F(z.need)+" mm":"待采集")+"\n用户计划       "+(sim.Planned?F(z.allocated)+" m³":"待计算")+"\n实际已供       "+F(z.delivered)+" m³",20,280,296,131,17);
   string action=sim.HasFault?"修复 / 重连并核对":sim.Finished?"进入下一日":!sim.Prepared?"采集与质检（9秒）":!sim.Planned?"生成今日排程":!sim.Approved?"批准当前版本":sim.Running?"正在执行供水":sim.Zones.Any(a=>a.allocated-a.delivered>1e-6)?"开始 / 继续供水":"完成当日日结";
   Button(aside,action,20,426,296,48,Primary,true,!busy&&!sim.Running);
   Button(aside,"五阶段入口",20,490,142,35,StageMenu);Button(aside,"快进7天",174,490,142,35,()=>AuthorizeJump(Math.Min(137,sim.Day+7)));
   Button(aside,"事件控制台",20,537,296,36,EventMenu);Button(aside,"中文变量与计算",20,585,296,35,Glossary);
  }
  void Primary(){
   if(sim.HasFault){sim.ResetFault();Notify(sim.FaultText);return;}
   if(sim.Finished){if(sim.Day>=137){tab="季末复盘";Notify("全季完成：可以对照与导出。");}else{sim.NextDay();RememberDay();tab="场景总览";Notify("新的一天，等待采集。");}}
   else if(!sim.Prepared){StartCoroutine(Collect(false));}
   else if(!sim.Planned){sim.Schedule();tab="限水排程";Notify(sim.Planned?"查看总量、缺口和约束，再批准。":sim.LastError);}
   else if(!sim.Approved){if(sim.Approve()){sim.AssessApproval();Notify("已批准 v"+sim.PlanVersion);}else Notify(sim.LastError);}
   else if(sim.Zones.Any(z=>z.allocated-z.delivered>1e-6)){if(sim.Start()){tab="设备执行";Notify("按仿真秒执行，实际表量独立累计。");}else Notify(sim.LastError);}
   else if(sim.CloseDay()){tab="日终与日志";Autosave();Notify("已用实际天气和实供量结算；当日不重复计账。");}else Notify(sim.LastError);
  }
  void Bottom(){
   Label(bottom,toast,14,9,1328,23,14,sim.HasFault?orange:muted);
  }
  void GoStep(int i){step=i;switch(i){case 0:StageMenu();break;case 1:tab="场景总览";break;case 2:tab="监测与预报";if(!sim.Prepared)StartCoroutine(Collect(false));break;case 3:tab="计算详情";break;case 4:tab="灌溉建议";break;case 5:tab="限水排程";if(!sim.Planned)sim.Schedule();break;case 6:tab="限水排程";if(sim.Approve()){sim.AssessApproval();Notify("当前版本已批准。");}else Notify(sim.LastError);break;case 7:tab="设备执行";if(!sim.Start())Notify(sim.LastError);break;case 8:EventMenu();break;case 9:tab="日终与日志";if(sim.Zones.Any(z=>z.allocated-z.delivered>1e-6))Notify("尚有供水未完成，请在设备页明确确认缺口。");else if(sim.CloseDay())Autosave();else Notify(sim.LastError);break;case 10:tab="季末复盘";break;case 11:Export();break;}}
  void ShowWelcome(){
   var p=Modal("系统说明",520);
   Label(p,"春玉米灌区 · 移动监测与限水灌溉",26,110,970,45,27,teal,true);
   Label(p,"六个分区共享水源与灌溉设备。移动监测站采集土壤状态。\n系统结合天气预报计算需水，并在额度内安排灌溉。\n执行计量、异常恢复与日终结算保留完整记录。",26,183,970,142,22,white);
   Label(p,"左侧切换页面，右侧查看分区和执行当前操作。\n五个生长阶段可从左侧“阶段场景”进入。\n存档、导出、重置和可选教学模式位于“更多操作”。",26,355,970,122,20,muted);
  }
  void ConfirmReset(){Clear(overlay);var p=Panel(overlay,"Reset",470,340,660,265,surface);Label(p,"重新载入案例？",26,24,600,38,27,white,true);Label(p,"已导出的文件会保留，当前未导出体验将重新开始。",26,90,600,60,19,muted);Button(p,"先导出",26,190,185,43,()=>{Export();Clear(overlay);});Button(p,"重置案例",230,190,185,43,()=>{sim.Save(Path.Combine(Application.persistentDataPath,"History",sim.RunId));bool teaching=sim.TeachingMode;sim.Reset();sim.TeachingMode=teaching;selected=0;draftDay=-1;pendingTarget=0;OpenView("田地");RememberDay();Clear(overlay);tab="场景总览";comparisons=null;step=0;},true);Button(p,"取消",434,190,185,43,()=>Clear(overlay));}
  void Export(){exportPath=sim.Export(Path.Combine(Application.persistentDataPath,"Exports",DateTime.Now.ToString("yyyyMMdd_HHmmss")));Notify("已导出CSV、输入快照与日志："+exportPath);Application.OpenURL(exportPath);}
  void Autosave(){sim.Save(Path.Combine(Application.persistentDataPath,sim.FormalRun?"Autosave":"PracticeAutosave"));sim.Save(Path.Combine(Application.persistentDataPath,CheckpointSlot));}
  void ExportComparison(){if(comparisons==null)return;string dir=Path.Combine(Application.persistentDataPath,"Comparison");Directory.CreateDirectory(dir);var l=new List<string>{"strategy,source_m3,stress_fraction,pump_hours,max_storage_residual_mm"};l.AddRange(comparisons.Select(c=>c.strategy+","+F(c.volume)+","+c.stress.ToString("G17",System.Globalization.CultureInfo.InvariantCulture)+","+F(c.hours)+","+c.maxStorageResidual.ToString("G17",System.Globalization.CultureInfo.InvariantCulture)));File.WriteAllLines(Path.Combine(dir,"comparison.csv"),l,System.Text.Encoding.UTF8);File.WriteAllText(Path.Combine(dir,"comparison_complete.json"),JsonUtility.ToJson(new CompleteComparison{results=comparisons.ToArray()},true),System.Text.Encoding.UTF8);sim.ComparisonExported=true;sim.AssessReport();Notify("已导出："+dir);}
  void LoadCheckpoint(){
   string path=Path.Combine(Application.persistentDataPath,CheckpointSlot,"session.json");if(!File.Exists(path)){Notify("请先保存完整快照。");return;}
   try{sim=Sim.Restore(File.ReadAllText(path));comparisons=null;RememberDay();Notify("已恢复完整状态，包括已供量、事件、批次和审批版本。");}catch(Exception e){Notify("读取失败："+e.Message);}
  }
  IEnumerator CompareAll(){
   if(!sim.CanEvaluate&&!ExperienceCheckMode()){Notify("完成正式周期后解锁评估");yield break;}if(busy)yield break;busy=true;comparisons=null;var results=new List<ComparisonResult>();
   for(int s=0;s<3;s++){var isolated=new Sim(sim.Data);isolated.Strategy=s;for(int d=1;d<=137;d++){isolated.AutoDay();if(d<137)isolated.NextDay();if(d%12==0){toast="独立对照 B"+s+"：第"+d+" / 137日";Refresh();yield return null;}}results.Add(isolated.Summary());}
   comparisons=results;busy=false;tab="季末复盘";Notify("三策略已完成，使用相同原始天气、初始土壤和额度。结果由逐日计算产生。");Refresh();
  }
  void Update(){
   if(sim==null)return;EnsureOperations();bool wasRunning=sim.Running;string oldEvent=sim.EventState;if(sim.Running&&!busy&&!OverlayStopsClock)sim.Tick(Time.unscaledDeltaTime*speed);if(wasRunning&&!sim.Running||oldEvent!=sim.EventState){if(sim.HasFault)Notify("设备告警 · "+sim.EventName());Refresh();}
   if(Time.unscaledTime>refreshAt){refreshAt=Time.unscaledTime+.35f;if((sim.Running&&!sim.Paused)||tab=="设备执行"||measuring)Refresh();}
   FlushDeferredRefresh();UpdatePersistentSkip();UpdateExperience();UpdateCommandVisuals();UpdateWorld();WorldTeachingUpdate();if(!OverlayStopsClock)WorkbenchInput();if(Input.GetKeyDown(KeyCode.F1)&&!busy)ProductAbout();if(Input.GetKeyDown(KeyCode.Escape)){if(measuring)RequestSkipAnimation();else if(!busy)Clear(overlay);}
  }
  Material Mat(Color c){var m=new Material(Shader.Find("Standard"));m.color=c;return m;}
  Transform Cube(string name,Vector3 pos,Vector3 scale,Color color,Transform parent=null){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.position=pos;o.transform.localScale=scale;o.GetComponent<Renderer>().material=Mat(color);if(parent)o.transform.SetParent(parent,true);return o.transform;}
  void BuildWorld(){
   RenderSettings.ambientLight=new Color(.66f,.75f,.78f);RenderSettings.fog=false;
   var light=new GameObject("Sun").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.1f;light.transform.rotation=Quaternion.Euler(48,-28,0);light.shadows=LightShadows.Soft;
   Cube("Environment",new Vector3(0,-.5f,0),new Vector3(47,.8f,32),C("718477"));
   var fieldRoot=new GameObject("Fields").transform;var agents=new GameObject("Agents").transform;var network=new GameObject("Network").transform;
   for(int i=0;i<6;i++){
    Vector3 pos=new Vector3((i%3-1)*11,0,(i/3==0?1:-1)*6);fields[i]=Cube("Field_"+(char)('A'+i),pos,new Vector3(9,.35f,8),C("577A51"),fieldRoot);
    for(int a=0;a<7;a++)for(int b=0;b<4;b++){var plant=Cube("Corn_"+i,new Vector3(pos.x-3.5f+a*1.15f,.55f,pos.z-2.8f+b*1.7f),new Vector3(.28f,.7f,.28f),C("ABD082"),fieldRoot);plants.Add(plant);}
    valves[i]=Cube("Valve_"+(char)('A'+i),new Vector3(pos.x+.1f,.6f,0),new Vector3(.8f,.8f,.8f),C("90ADB5"),network);
    Cube("Branch_"+i,new Vector3(pos.x,.2f,pos.z*.5f),new Vector3(.23f,.23f,6),C("A7C6D2"),network);
   }
   Cube("MainPipe",new Vector3(-2,.25f,0),new Vector3(38,.35f,.35f),C("A7C6D2"),network);
   Cube("Pump",new Vector3(-20,.85f,0),new Vector3(2,1.7f,2),C("4799BC"),network);Cube("SourceMeter",new Vector3(-17.7f,.8f,0),new Vector3(.8f,1,.8f),C("F5D69B"),network);
   station=Cube("MobileStation",new Vector3(19,1.2f,4),new Vector3(4.5f,2.4f,2.7f),C("DCE5E3"),agents);Cube("StationWindow",new Vector3(19,1.8f,2.61f),new Vector3(2.7f,.7f,.1f),C("3D8F9E"),station);
   robot=Cube("Robot",new Vector3(16,.55f,-4),new Vector3(1.7f,1.1f,1.5f),C("F4BB71"),agents);
   drone=Cube("Drone",new Vector3(14,5,-8),new Vector3(2,.3f,1),C("A6D4ED"),agents);
   // 场景里另有一台 Main Camera 常驻输出到屏幕，保证 Game 视图里始终有相机在渲染；
   // 这里再创建一台 FieldCamera 专门渲染沙盘到 RenderTexture（显示在右侧/中央的图里）。
   var go=new GameObject("FieldCamera");cam=go.AddComponent<Camera>();cam.transform.position=new Vector3(30,35,-35);cam.transform.LookAt(new Vector3(-1,0,0));cam.orthographic=true;cam.orthographicSize=18;cam.backgroundColor=C("233B43");cam.clearFlags=CameraClearFlags.SolidColor;texture=new RenderTexture(1400,650,24);cam.targetTexture=texture;
   cam.nearClipPlane=.1f;cam.farClipPlane=150;
  }
  void UpdateWorld(){if(sim==null||fields[0]==null)return;
   for(int i=0;i<6;i++){var z=sim.Zones[i];double alert=sim.Finished?z.actualRaw:z.raw;Color c=sim.Prepared&&z.FiniteD()>alert?C("AB8555"):C("577A51");if(i==selected)c=Color.Lerp(c,C("A6D9A8"),.28f);fields[i].GetComponent<Renderer>().material.color=c;
    valves[i].GetComponent<Renderer>().material.color=sim.ActiveZone==i&&sim.Running&&!sim.Paused?teal:i==sim.ValveFault?red:C("90ADB5");}
   float growth=sim.Day<=39?.6f:sim.Day<=62?1.2f:sim.Day<=86?1.8f:sim.Day<=115?2.1f:2.0f;
   foreach(var p in plants){p.localScale=new Vector3(.28f,growth,.28f);var pos=p.position;pos.y=.18f+growth/2;p.position=pos;p.GetComponent<Renderer>().material.color=sim.Day>115?C("D5BB6D"):C("A3C97B");}
  }
  IEnumerator Smoke(){
   yield return new WaitForSeconds(2);Clear(overlay);Capture("01_overview");yield return new WaitForSeconds(1);
   sim.Observe();tab="监测与预报";Refresh();Capture("02_monitor");yield return new WaitForSeconds(1);tab="计算详情";Refresh();Capture("02_calculation");yield return new WaitForSeconds(1);
   yield return StartCoroutine(Jump(63));tab="灌溉建议";Refresh();Capture("03_advice");yield return new WaitForSeconds(1);
   sim.Observe();sim.Schedule();tab="限水排程";Refresh();Capture("04_schedule");yield return new WaitForSeconds(1);
   sim.Approve();sim.Start();sim.Tick(1800);sim.Inject("pump");sim.ResetFault();sim.Schedule();tab="设备执行";Refresh();Capture("05_fault");yield return new WaitForSeconds(1);
   sim.Approve();sim.Start();sim.Tick(36000);sim.CloseDay();tab="日终与日志";Refresh();Capture("06_settlement");yield return new WaitForSeconds(1);
   yield return StartCoroutine(CompareAll());Capture("07_report");sim.Export(Path.Combine(Application.dataPath,"..","SmokeOutput"));yield return new WaitForSeconds(2);Application.Quit();
  }
  void Capture(string name){string dir=Path.Combine(Application.dataPath,"..","Screenshots");Directory.CreateDirectory(dir);ScreenCapture.CaptureScreenshot(Path.Combine(dir,name+".png"));}
 }
 public static class ZoneDisplay {public static double FiniteD(this Zone z){return z.settled?z.dend:z.est0;}}
}






