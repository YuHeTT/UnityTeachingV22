using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
namespace Irrigation {
 public partial class PrototypeUI {
  float menuCameraSize;
  Text WelcomeText(Transform parent,string text,float x,float y,float width,float height,int size,Color color){var label=Label(parent,text,x,y,width,height,size,color);label.lineSpacing=1.18f;return label;}
  void FrameWelcomeScene(){
   if(cam.orthographic)cam.orthographicSize=26;else cam.transform.position-=cam.transform.forward*4f;
   // 透视下平移相机与投影非线性，迭代几次把世界原点对到指定视口位置
   for(int k=0;k<4;k++){
    float dist=Mathf.Abs(Vector3.Dot(Vector3.zero-cam.transform.position,cam.transform.forward));
    float halfH=cam.orthographic?cam.orthographicSize:Mathf.Max(1f,dist)*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
    var focus=cam.WorldToViewportPoint(Vector3.zero);
    cam.transform.position-=cam.transform.right*((.66f-focus.x)*2*halfH*cam.aspect)+cam.transform.up*((.52f-focus.y)*2*halfH);
   }
  }
  Button WelcomeButton(string name,string title,string note,float x,float y,float width,float height,Action action,bool primary=false,bool enabled=true){var b=Button(menuLayer,"",x,y,width,height,action,primary,enabled);b.name=name;WelcomeText(b.transform,title,18,8,width-48,32,primary?25:21,white);WelcomeText(b.transform,note,19,43,width-42,23,15,muted);return b;}
  // 主菜单的两个信息页：项目简介 / 背景问题（文字取自《修改点》）
  void ShowMenuInfo(string title,string[] paragraphs){
   Clear(menuLayer);Panel(menuLayer,"Dim",0,0,1920,1080,new Color(.015f,.045f,.08f,.86f));
   var p=Panel(menuLayer,"MenuInfoPanel",430,140,1060,800,surface);Glass(p);
   Label(p,title,38,30,720,46,32,white,true);
   Button(p,"返回",860,34,110,42,()=>DrawWelcomeMenu());Line(p,38,96,984);
   float y=122;
   foreach(var text in paragraphs){
    var t=Label(p,text,38,y,984,420,21,white);float h=Mathf.Ceil(t.preferredHeight)+10;
    t.rectTransform.sizeDelta=new Vector2(984,h);y+=h+22;
   }
  }
  void ShowProjectIntro(){
   ShowMenuInfo("项目简介",new[]{
    "本项目面向春玉米灌区多个田块共用水源、泵站和管网的场景，解决各田需水不同、供水量与灌溉时间有限时，“先浇哪块田、各浇多少水，以及发生故障后如何继续供水”的工程调度问题。",
    "方案主要参考 Jamal 等于 2023 年发表的论文《Real-Time Irrigation Scheduling Based on Weather Forecasts, Field Observations, and Human-Machine Interactions》（中文译名《基于天气预报、田间观测与人机交互的实时灌溉调度》），借鉴其“利用田间观测更新状态、结合天气预报生成建议、由使用者确认或调整，再根据实际灌溉结果更新后续决策”的框架。",
    "在此基础上，本方案引入移动监测站、机器人与无人机巡检，以及多田块配水和故障恢复机制，通过 Unity 仿真呈现从监测、推荐、人工决策到供水执行与结果核对的完整过程。"
   });
  }
  void ShowBackgroundProblem(){
   ShowMenuInfo("背景问题",new[]{
    "农业灌溉面临的不仅是水源不足，还有供水时机与作物需求不匹配的问题。",
    "2024 年我国农业用水占全国用水总量的 61.6%；河西地区春玉米田间试验表明，部分处理耗水量增加 27.35%，产量仅增加 6.90%，说明增加用水并不一定获得相应的产量回报。",
    "针对这一问题，本项目围绕多田块共享水源的工程场景，结合田间监测、天气预报与设备运行约束，研究各田灌溉量、供水顺序及异常情况下的任务调整，并通过虚拟仿真展示不同调度决策带来的水量与缺水风险变化。"
   });
  }
  void WelcomeSceneLabel(Transform target,string title,float width=88){var p=cam.WorldToViewportPoint(target.position+Vector3.up*1.7f);var r=Panel(menuLayer,"SceneLabel_"+title,p.x*1920-width/2,(1-p.y)*1080-25,width,28,new Color(.025f,.12f,.16f,.73f));var label=Label(r,title,4,2,width-8,25,16,white);label.alignment=TextAnchor.MiddleCenter;}
  void WelcomeCard(float x,float width,string title,string body){var p=Panel(menuLayer,"ProjectPurpose",x,862,width,158,new Color(.025f,.10f,.15f,.94f));MaterialOverlay(p,"Tile",.7f);Panel(p,"Accent",0,19,3,29,teal);WelcomeText(p,title,23,17,width-46,36,24,white);WelcomeText(p,body,23,67,width-46,73,19,muted);}
  void DrawWelcomeMenu(){Clear(menuLayer);HideWorkbenchForMenu();Panel(menuLayer,"WelcomeShade",0,0,1920,1080,new Color(.005f,.025f,.045f,.16f));var fade=Rect(menuLayer,"ReadingBackdrop",0,0,1920,1080).gameObject.AddComponent<WelcomeFade>();fade.raycastTarget=false;
   MaterialHeader(menuLayer);Label(menuLayer,"FIELD / FLOW",64,25,600,28,21,teal);Label(menuLayer,"灌区运行仿真",64,70,300,28,17,muted);var menuTitle=Label(menuLayer,"春玉米灌区的限水灌溉与设备运维仿真系统",450,20,1020,43,32,white);menuTitle.alignment=TextAnchor.MiddleCenter;Line(menuLayer,64,134,1792);
   Button(menuLayer,"设置",1572,65,126,43,ShowSettings);Button(menuLayer,"退出",1720,65,136,43,()=>Application.Quit());
   WelcomeText(menuLayer,"春玉米灌区的\n限水灌溉与设备运维仿真系统",64,188,620,158,43,white);
   WelcomeText(menuLayer,"六块玉米田共用一套水源与泵站，按天安排灌溉与设备运维。",68,356,575,34,20,muted);
   WelcomeButton("MenuIntro","项目简介","系统做什么、解决什么问题",68,404,256,74,ShowProjectIntro);
   WelcomeButton("MenuBackground","背景问题","为什么需要限水调度",340,404,256,74,ShowBackgroundProblem);
   bool current=sim.FormalRun&&!sim.CaseId.StartsWith("标准")&&(sim.Prepared||sim.Records.Count>0||sim.WorkOpen),saved=false;string file=Path.Combine(Application.persistentDataPath,"LatestCheckpoint","session.json");if(File.Exists(file))try{saved=Sim.Restore(File.ReadAllText(file)).FormalRun;}catch{}
   WelcomeButton("MenuNewCycle","开始新周期",guideOnStart?"从第1天开始，青禾会带你熟悉操作。":"从第1天开始，管理整个灌溉周期。",68,496,510,84,()=>StartNewCycle(0,0),true);
   WelcomeButton("MenuContinue","继续上次进度",current||saved?"接着管理之前的灌区":"还没有可继续的进度",68,600,247,74,()=>{if(!current&&saved)sim=Sim.Restore(File.ReadAllText(file));CloseMenu();EnsureOperations();ApplyEquipmentModels();OpenView("总体");},false,current||saved);
   WelcomeButton("MenuPractice","选择阶段练习","单独练习某个生长阶段",331,600,247,74,ShowPracticeMenu);
   Label(menuLayer,"灌区全景",744,181,500,29,19,muted);Portrait(menuLayer,1734,163,120,134);WelcomeText(menuLayer,"我是青禾，\n操作时有疑问可以问我。",1438,200,280,66,19,muted);
   for(int i=0;i<6;i++)WelcomeSceneLabel(fields[i],((char)('A'+i))+"田",64);WelcomeSceneLabel(station,"移动监测站",154);WelcomeSceneLabel(GameObject.Find("Pump").transform,"共用泵站",130);
  }
 }
 public class WelcomeFade:SafeGraphic {
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();float[] xs={0,440,600,760,980,1920},a={.99f,.99f,.93f,.30f,.02f,.02f};for(int i=1;i<xs.Length;i++){int n=vh.currentVertCount;Color l=new Color(.018f,.052f,.075f,a[i-1]),r=new Color(.018f,.052f,.075f,a[i]);vh.AddVert(new Vector3(xs[i-1],0),l,Vector2.zero);vh.AddVert(new Vector3(xs[i],0),r,Vector2.zero);vh.AddVert(new Vector3(xs[i],-1080),r,Vector2.zero);vh.AddVert(new Vector3(xs[i-1],-1080),l,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}}
 }
}
