using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Irrigation {
 public partial class PrototypeUI {
  Material glassMaterial;Sprite hudSprite;Font numberFont;RectTransform overviewValues,waterValues,riskValues;Text hudDate,hudState;List<HudFrame> navFrames=new List<HudFrame>();
  static Color Alpha(Color c,float a){c.a=a;return c;}
  void InitTech(){
   font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Segoe UI","SimHei"},20);if(font==null)font=Resources.Load<Font>("Chinese");numberFont=Font.CreateDynamicFontFromOSFont(new[]{"Bahnschrift","Segoe UI","Microsoft YaHei"},24);
   bg=C("061624");surface=Alpha(C("082238"),.88f);card=Alpha(C("153E56"),.38f);line=Alpha(C("60C7E9"),.22f);white=C("DDECF5");muted=C("94B3C7");teal=C("53DDF5");blue=C("68AFFF");orange=C("F5BA69");red=C("F18088");
   var t=new Texture2D(64,64,TextureFormat.RGBA32,false);var px=new Color[4096];for(int y=0;y<64;y++)for(int x=0;x<64;x++)px[y*64+x]=new Color(1,1,1,(x+y<11||(63-x)+(63-y)<11)?0:1);t.SetPixels(px);t.Apply();t.wrapMode=TextureWrapMode.Clamp;hudSprite=Sprite.Create(t,new UnityEngine.Rect(0,0,64,64),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(14,14,14,14));
   glassMaterial=new Material(Resources.Load<Shader>("HudGlass"));glassMaterial.SetFloat("_BlurSize",3.5f);glassMaterial.SetFloat("_TintMix",.72f);
  }
  HudFrame Frame(RectTransform r,bool quiet=false,float opacity=.28f){var border=Rect(r,"HudBorder",0,0,r.rect.width,r.rect.height);if(border.GetComponent<CanvasRenderer>()==null)border.gameObject.AddComponent<CanvasRenderer>();border.anchorMin=Vector2.zero;border.anchorMax=Vector2.one;border.offsetMin=Vector2.zero;border.offsetMax=Vector2.zero;var f=border.gameObject.AddComponent<HudFrame>();f.color=Alpha(teal,opacity);f.raycastTarget=false;f.quiet=quiet;return f;}
  void Glass(RectTransform r){var image=r.GetComponent<Image>();image.color=Alpha(image.color,1);image.sprite=hudSprite;image.type=Image.Type.Sliced;image.material=glassMaterial;MaterialPanel(r);Frame(r,true,.12f);var signal=Rect(r,"PanelSignal",0,0,r.rect.width,r.rect.height);signal.anchorMin=Vector2.zero;signal.anchorMax=Vector2.one;signal.offsetMin=signal.offsetMax=Vector2.zero;signal.gameObject.AddComponent<SignalFrame>().raycastTarget=false;}
  void StyleButton(RectTransform r,bool primary){var image=r.GetComponent<Image>();image.sprite=hudSprite;image.type=Image.Type.Sliced;image.color=Alpha(primary?C("177092"):C("1C4359"),primary?.48f:.21f);MaterialButton(r,primary);var f=Frame(r,true,primary?.6f:.12f);var hover=r.gameObject.AddComponent<HudHover>();hover.frame=f;hover.idle=f.color;hover.hover=Alpha(teal,.95f);}
  void TechWorkbenchBuild(){
   InitTech();var canvas=new GameObject("TechTwinHUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
   root=canvas.GetComponent<RectTransform>();if(FindObjectOfType<EventSystem>()==null)new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
   body=Rect(root,"PersistentFieldScene",0,0,1920,1080);mapView=Rect(body,"FieldViewport",0,0,1920,1080);worldImage=mapView.gameObject.AddComponent<RawImage>();cam.targetTexture=null;texture.Release();texture=new RenderTexture(1920,1080,24);cam.targetTexture=texture;cam.orthographic=false;cam.fieldOfView=36f;cam.transform.position+=cam.transform.right*1;worldImage.texture=texture;glassMaterial.SetTexture("_WorldTex",texture);
   var vignette=Rect(root,"EdgeVignette",0,0,1920,1080).gameObject.AddComponent<HudVignette>();vignette.raycastTarget=false;
   mapLabels=Rect(body,"ObjectLabels",0,0,1920,1080);
   var trigger=mapView.gameObject.AddComponent<EventTrigger>();var entry=new EventTrigger.Entry{eventID=EventTriggerType.PointerClick};entry.callback.AddListener(e=>PickWorkbench((PointerEventData)e));trigger.triggers.Add(entry);
   var header=Panel(root,"HUD_Header",0,0,1920,134,Alpha(C("071E32"),.90f));Glass(header);MaterialHeader(header);Label(header,"FIELD / FLOW",28,23,290,35,24,teal);Label(header,"灌区用水管理",30,65,290,23,14,muted);
   var title=Label(header,"春玉米灌区的限水灌溉与设备运维仿真系统",420,17,1080,43,30,white);title.alignment=TextAnchor.MiddleCenter;
   var caption=Label(header,"查看田块、安排灌溉，并处理设备故障",570,64,780,21,13,muted);caption.alignment=TextAnchor.MiddleCenter;
   Panel(header,"TitleAccent",790,7,340,2,Alpha(teal,.65f));Panel(header,"TitleAccentL",438,65,104,1,line);Panel(header,"TitleAccentR",1378,65,104,1,line);
   hudDate=Label(header,"",1584,24,312,28,19,white);hudDate.alignment=TextAnchor.MiddleRight;hudState=Label(header,"",1540,59,356,23,13,muted);hudState.alignment=TextAnchor.MiddleRight;
   string[] names={"总体概览","环境监测","任务调度","设备运行","故障处置","运行账本","周期评估"};string[] keys={"总体","天气","排程","设备","故障","日结","报告"};
   for(int i=0;i<7;i++){string key=keys[i];var b=Button(header,names[i],338+i*148,94,136,31,()=>{if(key=="报告")OpenEvaluation();else OpenView(key);});if(key=="报告")evaluationButton=b;b.GetComponentInChildren<Text>().fontSize=16;navFrames.Add(b.GetComponentInChildren<HudFrame>());}
   Button(header,"生长阶段",1550,94,144,31,()=>OpenView("阶段"));Button(header,"更多",1720,94,176,31,()=>OpenView("更多"));
   overviewValues=HudCard("灌区运行情况",24,156,292,198);waterValues=HudCard("今日可用水量",24,374,292,252);riskValues=HudCard("田块缺水与近期变化",24,646,292,364);metrics=Rect(root,"LegacyMetrics",0,0,0,0);
   aside=Panel(root,"ObjectInspector",1306,152,590,878,surface);Glass(aside);MaterialImage(aside,"Section",12,34,566,45,.65f);Label(aside,"对象详情",22,15,546,19,11,muted);fixedDetailTitle=Label(aside,"对象详情",22,40,546,38,28,white);Line(aside,22,91,546);
   var viewport=Rect(aside,"DetailViewport",0,106,590,756);viewport.gameObject.AddComponent<Image>().color=Color.clear;viewport.gameObject.AddComponent<RectMask2D>();detailContent=Rect(viewport,"DetailContent",0,0,590,1200);detailScroll=aside.gameObject.AddComponent<ScrollRect>();detailScroll.viewport=viewport;detailScroll.content=detailContent;detailScroll.horizontal=false;detailScroll.movementType=ScrollRect.MovementType.Clamped;detailScroll.scrollSensitivity=30;
   var track=Panel(aside,"DetailScrollbar",579,108,3,740,Alpha(teal,.09f));var handle=Panel(track,"Handle",0,0,3,100,Alpha(teal,.6f));handle.sizeDelta=Vector2.zero;var scroll=track.gameObject.AddComponent<Scrollbar>();scroll.handleRect=handle;scroll.targetGraphic=handle.GetComponent<Image>();scroll.direction=Scrollbar.Direction.BottomToTop;detailScroll.verticalScrollbar=scroll;detailScroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
   BuildPersistentSkip();accessPoint=Cube("MonitoringAccessPoint",Vector3.zero,new Vector3(2.5f,.1f,2.5f),teal);accessPoint.gameObject.SetActive(false);weatherStation=Cube("WeatherStation",new Vector3(-18,1.7f,-10),new Vector3(1.8f,3.4f,1.8f),C("69AFF4"));Cube("WeatherArm",new Vector3(-18,3.2f,-10),new Vector3(3.4f,.25f,.25f),white,weatherStation);
   bottom=Rect(root,"Status",24,1042,1872,26);Label(root,"点击田块与设备查看状态 · 滚轮缩放",360,1007,890,23,13,muted);overlay=Rect(root,"DetailDock",0,0,1920,1080);
  }
  float FitInspector(){float height=Mathf.Clamp(cy+142,420,878);aside.sizeDelta=new Vector2(590,height);float visible=height-122;detailScroll.viewport.sizeDelta=new Vector2(590,visible);var track=aside.Find("DetailScrollbar") as RectTransform;if(track!=null)track.sizeDelta=new Vector2(3,visible-16);return visible;}
  RectTransform HudCard(string name,float x,float y,float w,float h){var p=Panel(root,"HUD_"+name,x,y,w,h,surface);Glass(p);MaterialImage(p,"Section",10,10,w-20,36,.78f);Label(p,name,18,15,w-36,27,18,white);return Rect(p,"Values",0,60,w,h-60);}
  Text Number(Transform p,string value,float x,float y,float w,float h,int size=28,Color? c=null){var t=Label(p,value,x,y,w,h,size,c??white);if(!value.Any(ch=>ch>='\u4e00'&&ch<='\u9fff'))t.font=numberFont;return t;}
  HudPlot Plot(Transform parent,float x,float y,float w,float h,int mode,double[] values,double max=2){var r=Rect(parent,"LivePlot",x,y,w,h);var p=r.gameObject.AddComponent<HudPlot>();p.mode=mode;p.values=values;p.maximum=max;p.accent=teal;p.warn=orange;p.raycastTarget=false;return p;}
  void RefreshTechSummaries(){
   hudDate.text=DayText(sim.Day)+(sim.Finished?" · 已日结":"");hudState.text=(sim.FormalRun?"正式周期":"阶段练习")+" · "+Sim.Stage(sim.Day)+(sim.Offline?"  /  通信中断":"  /  灌区在线");
   string active=view=="故障"||view=="事件"?"故障":view=="田地"||view=="总体"?"总体":view=="气象站"||view=="移动站"||view=="天气"?"天气":view=="泵站"||view=="阀门"||view=="设备"||view=="事件"?"设备":view=="日结"?"日结":view=="报告"||view=="算例"?"报告":"排程";string[] order={"总体","天气","排程","设备","故障","日结","报告"};for(int i=0;i<navFrames.Count;i++){var c=Alpha(teal,order[i]==active?.95f:.15f);navFrames[i].color=c;navFrames[i].GetComponentInParent<HudHover>(true).idle=c;}
   Clear(overviewValues);Number(overviewValues,"06",18,4,112,47,42,teal);Label(overviewValues,"管理分区",20,53,116,22,13,muted);Number(overviewValues,F(Sim.Areas.Sum()/10000),157,4,118,47,42);Label(overviewValues,"总面积 / 公顷",159,53,118,22,13,muted);
   string status=sim.WorkOpen?new[]{"待派遣排查","排查中","待检修","检修中","待复测","复测中","待确认恢复","已恢复"}[(int)sim.WorkOrder.stage]:busy?(measuring?"正在采集":"正在计算"):sim.Status;Label(overviewValues,status,18,92,sim.WorkOpen?135:256,27,16,sim.HasFault?orange:teal);if(sim.WorkOpen)Button(overviewValues,"工单 · 1",157,90,115,29,OpenFaultDesk,true);Panel(overviewValues,"StatusDot",18,126,4,4,sim.HasFault?orange:teal);
   Clear(waterValues);double remaining=Math.Max(0,sim.Quota-sim.DailySource),fraction=sim.Quota>0?remaining/sim.Quota:0;Plot(waterValues,12,4,126,126,1,new[]{fraction},1);var percentage=Number(waterValues,sim.Quota>0?Math.Round(fraction*100)+"%":"—",27,45,97,36,28,teal);percentage.alignment=TextAnchor.MiddleCenter;
   Label(waterValues,"剩余 / m³",151,12,124,23,13,muted);Number(waterValues,F(remaining),151,40,124,39,27,teal);Label(waterValues,"今日额度  "+F(sim.Quota),151,88,124,23,12,muted);Label(waterValues,"已取水",18,137,112,24,14,muted);Number(waterValues,F(sim.DailySource)+" m³",135,133,140,28,21);Label(waterValues,"故障漏失",18,167,112,24,14,muted);Number(waterValues,F(sim.DailyLeak)+" m³",135,163,140,28,21,sim.DailyLeak>0?orange:white);
   Clear(riskValues);double[] ratios=sim.Prepared?sim.Zones.Select((z,i)=>sim.SoilReadingUsable(i)?z.FiniteD()/Math.Max(1e-9,sim.Finished?z.actualRaw:z.raw):double.NaN).ToArray():new double[0];var bars=Plot(riskValues,18,10,256,85,0,ratios,Math.Max(1.4,ratios.Length==0?1.4:ratios.Where(x=>!double.IsNaN(x)).DefaultIfEmpty(1.4).Max()*1.12));bars.selected=selected;
   for(int i=0;i<6;i++){int id=i;var b=Button(riskValues,((char)('A'+i)).ToString(),15+i*43,99,39,24,()=>SelectObject("田地",id));b.GetComponentInChildren<Text>().fontSize=13;}
   Label(riskValues,sim.Prepared?"缺水量 ÷ 预警线 · 1.00为预警线":"巡检后显示各田缺水程度",18,130,256,23,12,sim.Prepared?muted:orange);Panel(riskValues,"Divide",18,162,256,1,line);Label(riskValues,sim.Zones[selected].id+"田 · 近日缺水",18,173,256,23,13,muted);
   var history=sim.Records.Skip(Math.Max(0,sim.Records.Count-12)).Select(r=>r.zones[selected]).ToArray();if(history.Length<2){Label(riskValues,"日结后生成历史曲线",18,220,256,30,13,muted);}else{double max=Math.Max(history.Max(z=>z.dend),history.Max(z=>z.actualRaw))*1.15;var trend=Plot(riskValues,18,209,256,66,2,history.Select(z=>z.dend).ToArray(),max);trend.limits=history.Select(z=>z.actualRaw).ToArray();}Label(riskValues,"青线：缺水量  金线：预警线",18,284,256,18,11,muted);
  }
 }
}

