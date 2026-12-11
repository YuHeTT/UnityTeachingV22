using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Irrigation {
 public partial class PrototypeUI {
  RectTransform mapView,mapLabels,detail,detailContent;ScrollRect detailScroll;float cy;
  string view="田地",lastTab="",detailNote="";int readLayer=-1;string[] draft=new string[6];int draftDay=-1;InputField quotaInput,dayInput;
  UnityEngine.UI.Text fixedDetailTitle;bool hasDetailTitle;Transform accessPoint;int pendingTarget;
  Transform weatherStation;float keepScroll;string renderedView="";
  void WorkbenchBuild(){
   var canvas=new GameObject("SceneWorkbench",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
   var scale=canvas.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1600,1000);scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
   root=canvas.GetComponent<RectTransform>();Panel(root,"Background",0,0,1600,1000,bg);
   if(FindObjectOfType<EventSystem>()==null)new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
   Label(root,"FIELD / FLOW",24,23,230,32,24,teal,true);Label(root,"春玉米 · 移动监测与限水调度",275,23,920,40,28,white,true);
   Label(root,"校赛教学合成数据 · 日尺度模型",276,62,800,18,12,muted);Button(root,"生长阶段",1290,22,128,40,()=>OpenView("阶段"));Button(root,"更多",1438,22,142,40,()=>OpenView("更多"));
   metrics=Rect(root,"TopStatus",20,82,1560,68);bottom=Rect(root,"Status",20,963,1560,30);
   string[] nav={"总体概览","天气与预报","灌溉调度","设备运行","日结账本","策略评估"};string[] keys={"总体","天气","排程","设备","日结","报告"};
   for(int i=0;i<nav.Length;i++){string key=keys[i];Button(root,nav[i],20+i*160,166,148,35,()=>OpenView(key));}
   body=Panel(root,"PersistentFieldScene",20,214,950,730,surface);
   mapView=Rect(body,"FieldViewport",0,0,950,682);worldImage=mapView.gameObject.AddComponent<RawImage>();
   cam.targetTexture=null;texture.Release();texture=new RenderTexture(1120,804,24);cam.targetTexture=texture;worldImage.texture=texture;
   mapLabels=Rect(mapView,"ObjectLabels",0,0,950,682);
   var trigger=mapView.gameObject.AddComponent<EventTrigger>();var click=new EventTrigger.Entry{eventID=EventTriggerType.PointerClick};click.callback.AddListener(e=>PickWorkbench((PointerEventData)e));trigger.triggers.Add(click);
   Label(body,"布局示意 · 点击对象查看 / 滚轮缩放；采集后绿未越阈、棕越阈",18,697,914,25,15,muted);
   aside=Panel(root,"ObjectInspector",990,166,590,778,surface);
   var viewport=Rect(aside,"DetailViewport",0,60,590,718);viewport.gameObject.AddComponent<Image>().color=surface;viewport.gameObject.AddComponent<RectMask2D>();
   detailContent=Rect(viewport,"DetailContent",0,0,590,1200);detailScroll=aside.gameObject.AddComponent<ScrollRect>();detailScroll.viewport=viewport;detailScroll.content=detailContent;detailScroll.horizontal=false;detailScroll.movementType=ScrollRect.MovementType.Clamped;detailScroll.scrollSensitivity=28;
   fixedDetailTitle=Label(aside,"对象详情",22,17,546,36,25,white,true);Line(aside,22,58,546);
   var track=Panel(aside,"DetailScrollbar",578,70,5,694,line);var handle=Panel(track,"Handle",0,0,5,100,teal);handle.sizeDelta=Vector2.zero;var scrollbar=track.gameObject.AddComponent<Scrollbar>();scrollbar.handleRect=handle;scrollbar.targetGraphic=handle.GetComponent<Image>();scrollbar.direction=Scrollbar.Direction.BottomToTop;detailScroll.verticalScrollbar=scrollbar;detailScroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
   overlay=Rect(root,"LegacyDetailDock",0,0,1600,1000);
   // 保留总装的移动站接入点与气象房引用。
  }
  void OpenView(string key){if((key=="报告"||key=="算例")&&!sim.CanEvaluate&&!ExperienceCheckMode()){Notify("完成正式周期137天后解锁");return;}renderedView="";if(detailScroll!=null)detailScroll.StopMovement();if(key=="手动"&&sim.Running&&!sim.Paused)sim.Pause();view=key;tab="对象:"+key;lastTab=tab;detailNote="";Clear(overlay);Refresh();}
  void SelectObject(string kind,int index=-1){if(busy)return;if(index>=0)selected=index;if(kind=="气象站")sim.CaptureStationWeather();OpenView(kind);}
  void PickWorkbench(PointerEventData e){Vector2 p;if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(mapView,e.position,null,out p))return;
   var ray=cam.ViewportPointToRay(new Vector3(p.x/mapView.rect.width,1+p.y/mapView.rect.height,0));RaycastHit hit;
   if(!Physics.Raycast(ray,out hit,200))return;var t=hit.transform;string n=t.name;
   if(n.StartsWith("Field_"))SelectObject("田地",n.Last()-'A');else if(n.StartsWith("Corn_"))SelectObject("田地",int.Parse(n.Substring(5)));
   else if(n.StartsWith("Valve_"))SelectObject("阀门",n.Last()-'A');else if(n=="Pump"||n=="SourceMeter")SelectObject("泵站");
   else if(n=="MobileStation"||n=="StationWindow"||n=="MonitoringAccessPoint"||t.IsChildOf(station))SelectObject("移动站");else if(n=="WeatherStation"||n=="WeatherArm")SelectObject("气象站");else if(n=="MainPipe"||n.StartsWith("Branch_"))SelectObject("设备");else if(n=="Robot"||t.IsChildOf(robot)||n=="RepairRobot"||repairRobot!=null&&t.IsChildOf(repairRobot))SelectFleet(false,repairRobot!=null&&(t==repairRobot||t.IsChildOf(repairRobot))?1:0);else if(n=="Drone"||t.IsChildOf(drone)||n=="SurveyDrone"||surveyDrone!=null&&t.IsChildOf(surveyDrone))SelectFleet(true,surveyDrone!=null&&(t==surveyDrone||t.IsChildOf(surveyDrone))?1:0);
  }
  void WorldTag(Transform target,string title,string kind,int id=-1){var p=cam.WorldToViewportPoint(target.position+Vector3.up*1.8f);var b=Button(mapLabels,title,Mathf.Clamp(p.x*mapView.rect.width,360,1252)-48,(1-p.y)*mapView.rect.height-32,96,30,()=>SelectObject(kind,id),kind==view&&(id<0||id==selected));b.GetComponentInChildren<Text>().fontSize=16;}
  void WorkbenchRefresh(){
   if(mapView==null)return;UpdatePersistentSkip();if(ButtonPressGuard.DeferRebuild){refreshRequested=true;UpdateWorld();return;}bool editing=false;var focus=EventSystem.current==null?null:EventSystem.current.currentSelectedGameObject;if(focus!=null){var input=focus.GetComponent<InputField>();if(input!=null&&input.isFocused)editing=true;}
   if(tab!=lastTab){lastTab=tab;switch(tab){case "场景总览":view="田地";break;case "监测与预报":view="移动站";break;case "限水排程":view="排程";break;case "设备执行":view="设备";break;case "日终与日志":view="日结";break;case "季末复盘":view="报告";break;}}
   RefreshTechSummaries();
   Clear(bottom);Label(bottom,toast,2,4,1550,25,14,sim.HasFault?orange:muted);
   Clear(mapLabels);if(accessPoint.gameObject.activeSelf)WorldTag(accessPoint,"接入点","移动站");for(int i=0;i<6;i++)WorldTag(fields[i],sim.Zones[i].id+"田","田地",i);
   WorldTag(station,"移动站","移动站");WorldTag(weatherStation,"气象站","气象站");FleetTag(robot,"R1",false,0);FleetTag(drone,"D1",true,0);if(repairRobot!=null)FleetTag(repairRobot,"R2",false,1);if(surveyDrone!=null)FleetTag(surveyDrone,"D2",true,1);WorldTag(GameObject.Find("Pump").transform,"泵站","泵站");
   for(int i=0;i<6;i++){var v=valves[i];var pos=cam.WorldToViewportPoint(v.position);Button(mapLabels,sim.Zones[i].id+"阀",pos.x*mapView.rect.width-24,(1-pos.y)*mapView.rect.height-12,48,24,()=>SelectObject("阀门",Array.IndexOf(valves,v)),view=="阀门"&&i==selected).GetComponentInChildren<Text>().fontSize=12;}
   DrawAlarms();if(editing){UpdateWorld();return;}float old=view==renderedView?Math.Max(0,detailContent.anchoredPosition.y):0;Clear(detailContent);cy=14;hasDetailTitle=false;
   if(!string.IsNullOrEmpty(detailNote))PNote(detailNote,orange);
   if(sim.TeachingMode)PNote("教学 "+(sim.Lesson+1)+" / 5 · "+sim.Score+"分\n"+Sim.Goals[sim.Lesson],teal);switch(view){case "田地":FieldDetail();break;case "移动站":StationDetail();break;case "气象站":WeatherDetail(true);break;case "天气":WeatherDetail(false);break;case "排程":ScheduleDetail();break;case "设备":case "泵站":case "阀门":DeviceDetail();break;case "日结":LedgerDetail();break;case "报告":ReportDetail();break;case "算例":MatrixDetail();break;case "手动":ManualDetail();break;case "阶段":StageDetail();break;case "快进授权":JumpConsent();break;case "更多":OptionsDetail();break;case "事件":case "故障":FaultDesk();break;case "停止确认":StopConfirm();break;case "机器人":case "无人机":FleetDetail();break;default:OverviewDetail();break;}

   float visible=FitInspector();detailContent.sizeDelta=new Vector2(590,Math.Max(visible,cy+20));Canvas.ForceUpdateCanvases();detailScroll.StopMovement();detailContent.anchoredPosition=new Vector2(0,Mathf.Clamp(old,0,Mathf.Max(0,detailContent.rect.height-visible)));renderedView=view;UpdateWorld();
  }
  void PTitle(string title){if(!hasDetailTitle){fixedDetailTitle.text=title;hasDetailTitle=true;return;}Label(detailContent,title,22,cy,546,39,25,white,true);cy+=50;}
  void PNote(string text,Color? color=null){var t=Label(detailContent,text,22,cy,546,2000,18,color??muted);float h=Mathf.Max(27,Mathf.Ceil(t.preferredHeight)+6);t.rectTransform.sizeDelta=new Vector2(546,h);cy+=h+12;}
  void PKV(string name,string value,Color? color=null){Label(detailContent,name,22,cy+3,210,29,18,muted);var t=Label(detailContent,value,236,cy,332,32,21,color??white);if(numberFont!=null&&!value.Any(ch=>ch>='\u4e00'&&ch<='\u9fff'))t.font=numberFont;t.alignment=TextAnchor.MiddleRight;Panel(detailContent,"DataRule",22,cy+35,546,1,Alpha(line,.13f));cy+=43;}
  void PButton(string title,Action action,bool primary=false,bool enabled=true){Button(detailContent,title,22,cy,546,42,()=>{detailNote="";action();},primary,enabled&&!busy);cy+=54;}
  void PSeparator(){Line(detailContent,22,cy,546);cy+=20;}
  void MainAction(){ProductAction();}
  void FieldDetail(){var z=sim.Zones[selected];PTitle(z.id+"田 · 玉米地块");if(!sim.SoilReadingUsable(selected)){PKV("数据状态","异常 · 读数停用",red);PNote("该探头或通信通道正在处理故障，请先完成排查和独立复测。",red);PButton("查看故障工单",OpenFaultDesk,true);return;}
   if(!sim.Prepared){PKV("今日监测","待巡检");PKV("面积",F(z.area/10000)+" 公顷");PKV("生长阶段",Sim.Stage(sim.Day));MainAction();return;}
   sim.MarkReason();int strategy=sim.Planned?sim.ActualStrategy:sim.Strategy;
   PKV(sim.Finished?"日末缺水量":"日初估计缺水",F(z.FiniteD())+" mm",teal);PKV("缺水预警线",F(sim.Finished?z.actualRaw:z.raw)+" mm");PKV("补水启动线",F(.8*z.raw)+" mm");
   PNote(sim.DecisionReason(z,strategy),teal);
   PKV("本次建议供水",F(sim.DecisionVolume(z,strategy))+" m³");PKV("今日计划总量",sim.Planned?F(z.allocated)+" m³":"待生成");PKV("实际已供水量",F(z.delivered)+" m³");PKV("剩余待供水量",sim.Planned?F(Math.Max(0,z.allocated-z.delivered))+" m³":"待生成");MainAction();
   PSeparator();PTitle("土壤与作物");PKV("面积",F(z.area/10000)+" 公顷");PKV("生长阶段",Sim.Stage(sim.Day));PKV("当前根深",F(z.zr)+" m");PKV("补水目标缺水量",F(.5*z.raw)+" mm");PKV("补至目标所需净水",F(z.need)+" mm");PKV("补至目标源端水量",F(sim.TargetVolume(z))+" m³");
   if(sim.Sample!=null){PKV("根区平均含水率",F(sim.Sample.zones[selected].theta*100)+" %");PKV("监测状态",sim.Sample.zones[selected].valid?"正常":"需检修",sim.Sample.zones[selected].valid?teal:red);}
   PButton("查看巡检报告",()=>OpenView("移动站"));PButton("打开灌溉调度",()=>OpenView("排程"));
  }
  void StationDetail(){PTitle("移动监测站 · 巡检中心");StationFleetStatus();PKV("巡检任务",measuring?sampleProgress:sim.Prepared?"今日巡检已完成":"等待联合巡检");PKV("通信状态",sim.Offline?"连接中断":"在线",sim.Offline?red:teal);
   if(measuring){PlacePersistentSkip();}
   else if(!sim.Prepared)PButton("派遣联合巡检",DispatchPatrol,true,!sim.Finished&&(!sim.Running||sim.Paused)&&!sim.Offline);
   if(sim.Sample!=null&&(sim.Sample.published||measuring)){var q=sim.Sample.zones[selected];PKV("当前田块",sim.Zones[selected].id+"田");PKV("采集日期",DayText(sim.Sample.day));PKV("数据状态",q.valid?"正常":"探头告警",q.valid?teal:red);
    if(!q.valid)PNote(string.Join("；",q.checks??new string[0]),red);
    PKV("根区平均含水率",sim.SoilReadingUsable(selected)?F(q.theta*100)+" %":"异常 · 待复测",sim.SoilReadingUsable(selected)?teal:red);
    PButton("切换至下一块田",()=>{selected=(selected+1)%6;});
    if(!measuring&&!sim.Finished&&!sim.Running&&sim.DailyZone<=1e-8&&(sim.ClockSeconds>sim.Sample.minute*60-21600+1800||!q.valid))PButton("派遣更新巡检",DispatchPatrol,false,!sim.Offline&&!sim.ProbeDrift);
   }
   if(!measuring){if(sim.WorkOpen)PButton("查看故障工单",OpenFaultDesk);PButton("查看田块状态",()=>OpenView("田地"));}
  }
  void WeatherDetail(bool stationClicked){PTitle("气象站 · 天气监测");
   if(sim.Hot)PNote("干热预警 · 气温升高、空气干燥、风速增大",red);
   if(sim.RainMiss())PNote("降雨未达预期 · 请关注土壤缺水",orange);
   var sample=sim.StationWeather;if(sample==null&&!sim.Offline){sim.CaptureStationWeather();sample=sim.StationWeather;}
   PKV("通信状态",sim.Offline?"连接中断":"在线",sim.Offline?red:teal);
   if(!sim.WeatherReadingUsable){PKV("站点数据","通信异常 · 数据停用",red);PButton("查看故障工单",OpenFaultDesk);}else if(sample!=null){PTitle("站点观测");PKV("观测日期",DayText(sample.day));PKV("气温",F(sample.temperatureC)+" ℃");PKV("相对湿度",F(sample.humidityPercent)+" %");PKV("风速",F(sample.windMs)+" m/s");}
   if(sim.Finished){PSeparator();PTitle("今日天气实况");WeatherRows(sim.Today);}
   PSeparator();WeatherChart();PTitle("三日天气预报");for(int k=0;k<3&&sim.Day+k<=137;k++){var w=sim.ForecastFor(sim.Day,sim.Day+k);PTitle((k==0?"今天":k==1?"明天":"后天")+" · "+DayText(sim.Day+k));if(w==null){PKV("预报状态","暂无更新");continue;}WeatherRows(w);var issued=sim.Data.forecasts.Where(x=>x.valid_date==sim.Data.weather[sim.Day+k-1].date&&string.CompareOrdinal(x.issued_at,sim.Today.date)<=0).OrderByDescending(x=>x.issued_at).FirstOrDefault();PKV("预报发布日",issued==null?"暂无更新":DayOfDate(issued.issued_at));}
  }
  void WeatherRows(WeatherDay w){PKV("最高气温",F(w.Tmax_C)+" ℃");PKV("最低气温",F(w.Tmin_C)+" ℃");PKV("最高相对湿度",F(w.RHmax_pct)+" %");PKV("最低相对湿度",F(w.RHmin_pct)+" %");PKV("2米风速",F(w.u2_m_s)+" m/s");PKV("日净辐射",F(w.Rn_MJ_m2_d)+" MJ/m²/d");PKV("日降雨量",F(w.rain_mm)+" mm");}
  void OverviewDetail(){PTitle("灌区总体概览");PKV("分区数量","6 区");PKV("总面积","7.00 公顷");PKV("今日供水额度",F(sim.Quota)+" m³");PKV("今日已取水",F(sim.DailySource)+" m³");ManagementBlock();MainAction();PSeparator();
   float[] widths={54,134,134,224};PTable(new[]{"田块",sim.Finished?"日末缺水 mm":"巡检缺水 mm","预警线 mm","当前状态"},widths,muted);
   foreach(var z in sim.Zones){double raw=sim.Finished?z.actualRaw:z.raw;PTable(new[]{z.id+"田",sim.Prepared&&sim.SoilReadingUsable(Array.IndexOf(sim.Zones,z))?F(z.FiniteD()):"—",sim.Prepared?F(raw):"—",!sim.SoilReadingUsable(Array.IndexOf(sim.Zones,z))?"数据待复测":!sim.Prepared?"待巡检":z.FiniteD()>raw?"缺水告警":sim.NeedsAction(z,sim.Strategy)?"建议补水":"水分安全"},widths,sim.Prepared&&z.FiniteD()>raw?orange:white);}
  }
  void ScheduleDetail(){PTitle("任务与灌溉调度");if(sim.WorkOpen){PNote("当前故障工单未完成，受影响数据已停用。",red);PButton("前往故障处置",OpenFaultDesk,true);return;}DrawMissionControls();PKV("排程方式",sim.DailyZone>1e-8?"已供水保持不变，只安排剩余部分":"尚未供水，安排今天的用水");
   PKV("实际已供水",F(sim.DailyZone)+" m³");PKV("剩余水源额度",F(Math.Max(0,sim.Quota-sim.DailySource))+" m³");PKV("剩余供水窗口",F(Math.Max(0,10-sim.ClockSeconds/3600))+" h");
   string[] names={"B0 · 轮换补水","B1 · 今日监测","B2 · 三日预测"};for(int i=0;i<3;i++){int strategy=i;Button(detailContent,names[i],22+i*184,cy,178,37,()=>{sim.Strategy=strategy;sim.Invalidate("切换策略");},sim.Strategy==i,!sim.Finished&&(!sim.Running||sim.Paused));}cy+=49;
   PKV("当前策略",names[sim.Strategy]);if(sim.ForecastFallbackReason!="")PNote("预报暂缺，本次使用今日监测策略",orange);
   if(!sim.Prepared){MainAction();return;}
   if(sim.Planned){sim.MarkGap();PKV("计划状态",sim.Approved?"已批准":"等待批准");PKV("今日计划总量",F(sim.Zones.Sum(z=>z.allocated))+" m³");PKV("剩余待供水",F(sim.Zones.Sum(z=>Math.Max(0,z.allocated-z.delivered)))+" m³",teal);MainAction();}
   else MainAction();
   if(sim.Planned&&!sim.Finished)PButton(sim.DailyZone>1e-8?"重排剩余供水":"更新今日计划",()=>GeneratePlan(),false,(!sim.Running||sim.Paused)&&!sim.HasFault);
   if(!sim.Finished)PButton("手动调整供水量",()=>OpenView("手动"),false,(!sim.Running||sim.Paused)&&!sim.HasFault);
   PSeparator();if(sim.Planned){AllocationChart();SupplyComparison();}PTitle("各田供水计划");float[] widths={46,100,100,100,100,100};PTable(new[]{"田块","建议 m³","计划 m³","已供 m³","待供 m³","缺口 m³"},widths,muted);
   foreach(var z in sim.Zones){double action=sim.DecisionVolume(z,sim.Planned?sim.ActualStrategy:sim.Strategy);PTable(new[]{z.id+"田",F(action),sim.Planned?F(z.allocated):"—",F(z.delivered),sim.Planned?F(Math.Max(0,z.allocated-z.delivered)):"—",sim.Planned?F(Math.Max(0,action-z.allocated)):"—"},widths,white);PNote(z.id+"田 · "+(sim.Planned?z.unmetReason:sim.DecisionReason(z,sim.Strategy)),action>0?teal:muted);}
   if(sim.Planned&&sim.Order.Count>0){PSeparator();PTitle("剩余任务顺序");double at=6+sim.ClockSeconds/3600;for(int n=0;n<sim.Order.Count;n++){int row=n,id=sim.Order[n];var z=sim.Zones[id];double left=Math.Max(0,z.allocated-z.delivered);if(left<=1e-7)continue;double end=at+left/sim.PumpRate;PNote(z.id+"田 · 待供 "+F(left)+" m³ · "+"预计用时 "+F(left/sim.PumpRate)+" h",teal);Button(detailContent,"提前",22,cy,263,32,()=>sim.MoveTask(row,-1),false,(!sim.Running||sim.Paused));Button(detailContent,"后移",304,cy,264,32,()=>sim.MoveTask(row,1),false,(!sim.Running||sim.Paused));cy+=44;at=end;}}
   if(!sim.Finished){PSeparator();PTitle("供水额度");PKV("今日总额度",F(sim.Quota)+" m³");quotaInput=NumberInput(detailContent,sim.Quota.ToString("F2"),22,cy,360);Button(detailContent,"保存额度",400,cy,168,41,()=>{double value;if(double.TryParse(quotaInput.text,out value))sim.SetQuota(value);else sim.LastError="请输入有效水量";detailNote=sim.LastError;},false,(!sim.Running||sim.Paused));cy+=54;}
  }
  string Hour(double h){return ((int)h).ToString("00")+":"+((int)((h%1)*60)).ToString("00");}
  void ManualDetail(){PTitle("六区手动水量");PKV("编辑内容","各田今日计划总量");PKV("计划要求","新总量不低于实际已供量");if(!sim.Prepared||sim.Finished){PNote("请在今日采集完成且未日结时编辑。");return;}
   if(draftDay!=sim.Day){draftDay=sim.Day;for(int i=0;i<6;i++)draft[i]=sim.Zones[i].allocated.ToString("F2");}
   for(int i=0;i<6;i++){int id=i;var z=sim.Zones[i];PKV(z.id+"田 · 已供",F(z.delivered)+" m³");var input=NumberInput(detailContent,draft[i]??"0",22,cy,546);input.onValueChanged.AddListener(v=>draft[id]=v);cy+=53;}
   var budget=NumberInput(detailContent,planBudget>0?planBudget.ToString("F1"):sim.Quota.ToString("F1"),22,cy,546);budget.onValueChanged.AddListener(v=>{double b;if(double.TryParse(v,out b)&&b>=0)planBudget=b;});cy+=53;
PButton("恢复系统推荐",RestoreRecommended);PreviewBlock();PButton("校验并提交",()=>{var totals=new double[6];for(int i=0;i<6;i++){if(!double.TryParse(draft[i],out totals[i])){detailNote="请填写六区有效水量。";return;}if(totals[i]<0){detailNote="水量不能为负数。";return;}if(Math.Abs(totals[i]-sim.Zones[i].delivered)<.005)totals[i]=sim.Zones[i].delivered;}if(planBudget>0&&totals.Sum()>planBudget+1e-6){detailNote="超出本次计划用水上限 "+F(planBudget)+" m³，请调整后提交。";return;}if(sim.SetManual(totals))OpenView("排程");else detailNote=sim.LastError;},true);
  }
  void DeviceDetail(){var t=DeviceSimulator.Read(sim);PTitle(view=="阀门"?sim.Zones[selected].id+"田 · 分区阀门":view=="泵站"?"泵站 · 供水监控":"供水设备");
   if(sim.WorkOpen)PNote(sim.WorkOrder.target+"异常，正在故障处置中心处理。",red);else if(sim.HasFault)PNote("设备告警",red);else if(sim.EventKey=="quota"&&sim.EventState=="active")PNote("水源限供 · 今日额度240.00 m³",orange);
   PKV("设备状态",sim.HasFault?"故障停机":sim.Running?(sim.Paused?"已暂停":"正在供水"):"待机",sim.HasFault?red:teal);PKV("当前供水田块",sim.ActiveZone<0?"无":sim.Zones[sim.ActiveZone].id+"田");PKV("实际源端流量",sim.FlowReadingUsable?F(t.flow_source_m3h)+" m³/h":"异常 · 待复测",sim.FlowReadingUsable?white:red);PKV("配置供水能力",F(sim.PumpRate)+" m³/h");
   PKV("今日源端取水量",F(sim.DailySource)+" m³");PKV("各田实际供水合计",F(sim.DailyZone)+" m³");PKV("主管漏水量",F(sim.DailyLeak)+" m³");PKV("通信状态",sim.Offline?"离线":"在线");
   if(view=="阀门"){PKV("阀门指令",sim.ValveCommands[selected]?"开启":"关闭");PKV("阀门反馈",sim.ValveFeedbacks[selected]?"开启":"关闭");}
   DeliveryChart();if(sim.WorkOpen)PButton("查看故障工单",OpenFaultDesk);if(!sim.HasFault){MainAction();if(!sim.Finished)PButton("打开灌溉调度",()=>OpenView("排程"));}
   if(sim.Approved&&!sim.HasFault&&!sim.Finished&&sim.Zones.Any(z=>z.allocated-z.delivered>1e-7))PButton("提前结束今日供水",()=>OpenView("停止确认"));
   if(sim.Running){PSeparator();PKV("当前执行倍速","×"+speed.ToString("F0"));foreach(double value in new[]{600d,3600d,14400d}){double v=value;PButton("执行倍速 ×"+v,()=>speed=v);}}
  }
  void LedgerDetail(){PTitle("今日记录 · "+sim.Zones[selected].id+"田");if(!sim.Finished){PKV("日结状态","等待今日供水完成");MainAction();return;}DayScoreCard();var z=sim.Zones[selected];
   PKV("日初缺水量",F(z.d0)+" mm");PKV("缺水预警线",F(z.actualRaw)+" mm");PKV("今日降雨量",F(sim.Today.rain_mm)+" mm");PKV("灌溉进入根区水量",F(z.delivered*1000*Sim.E/z.area)+" mm");PKV("实际蒸散耗水",F(z.et)+" mm");PKV("深层排水量",F(z.dp)+" mm");PKV("日末缺水量",F(z.dend)+" mm",teal);PKV("批准供水量",F(z.approvedM3)+" m³");PKV("实际供水量",F(z.delivered)+" m³");PKV("水量核对",Math.Abs(z.storageResidual)<=1e-6&&Math.Abs(sim.DailySource-sim.DailyZone-sim.DailyLeak)<=1e-6&&Math.Abs(sim.SeasonResidual(z))<=1e-6?"通过":"异常");MainAction();PButton("查看下一块田",()=>selected=(selected+1)%6);PButton("导出完整运行记录",Export);
  }
  void ReportDetail(){if(!sim.CanEvaluate&&!ExperienceCheckMode()){PTitle("周期评估尚未解锁");return;}PTitle("策略与公平性评估");CycleResultCharts();BaselineCharts();PKV("对照场景","基准天气 · 独立全季运行");PButton("运行三策略全季比较",()=>StartCoroutine(CompareAll()),true,!sim.Running||sim.Paused);PButton("运行六组十八算例",()=>StartCoroutine(RunMatrix()),false,!sim.Running||sim.Paused);PButton("独立噪声评价（10种子）",()=>StartCoroutine(RunNoiseStudy()),false,!sim.Running||sim.Paused);if(sim.Running&&!sim.Paused)PNote("供水中，请先暂停或完成供水，再启动独立评估。");
   if(comparisons!=null){double baseline=comparisons[0].volume;foreach(var r in comparisons){PTitle(r.strategy);PKV("源端用水 / 泵时",F(r.volume)+" m³ / "+F(r.hours)+" h");PKV("面积加权越阈比例",F(r.stress*100)+" %");PKV("相对B0节水",baseline>0?F((baseline-r.volume)/baseline*100)+" %":"基准为零");PKV("累计风险严重程度",F(r.severity));PKV("输配损失 / 排水",F(r.loss)+" / "+F(r.drainage)+" m³");PKV("最差分区",((char)('A'+r.worstZone))+"田");for(int i=0;i<6;i++)PKV(((char)('A'+i))+"田 越阈 / 连续未供水",r.stressDays[i]+" / "+r.dryStreak[i]+" 日");PKV("最大计划执行误差",F(r.maxExecutionError*100)+" %");}sim.ComparisonViewed=true;sim.AssessReport();PButton("导出比较结果",ExportComparison);}
   if(!string.IsNullOrEmpty(noiseReport))PNote(noiseReport);
  }
  void EventsDetail(){FaultDesk();}
  void OptionsDetail(){PTitle("更多操作");PButton("返回开始菜单",ShowStartMenu);PButton("青禾教学",()=>BeginGuide("基础"));PButton("故障处理演练",()=>StartCoroutine(BeginFaultPractice()));PButton("任务派遣",DispatchPatrol);PButton("保存完整快照",()=>{detailNote=sim.Save(Path.Combine(Application.persistentDataPath,CheckpointSlot));});PButton("读取完整快照",LoadCheckpoint);PButton("导出完整报告与审批记录",Export);PButton("重置（原运行保存）",ConfirmReset);PButton("B0 / B1 / B2 讲解",()=>BeginGuide("策略"));PButton("参数与公式说明",Glossary);PButton("关于本系统",ProductAbout);}
 }
}




