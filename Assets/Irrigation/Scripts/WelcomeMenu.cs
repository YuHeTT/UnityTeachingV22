using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
namespace Irrigation {
 public partial class PrototypeUI {
  float menuCameraSize;
  Text WelcomeText(Transform parent,string text,float x,float y,float width,float height,int size,Color color){var label=Label(parent,text,x,y,width,height,size,color);label.lineSpacing=1.18f;return label;}
  void FrameWelcomeScene(){cam.orthographicSize=26;var focus=cam.WorldToViewportPoint(Vector3.zero);cam.transform.position-=cam.transform.right*((.67f-focus.x)*2*cam.orthographicSize*cam.aspect)+cam.transform.up*((.54f-focus.y)*2*cam.orthographicSize);}
  Button WelcomeButton(string name,string title,string note,float x,float y,float width,float height,Action action,bool primary=false,bool enabled=true){var b=Button(menuLayer,"",x,y,width,height,action,primary,enabled);b.name=name;WelcomeText(b.transform,title,18,8,width-48,32,primary?25:21,white);WelcomeText(b.transform,note,19,43,width-42,23,15,muted);return b;}
  void WelcomeSceneLabel(Transform target,string title,float width=88){var p=cam.WorldToViewportPoint(target.position+Vector3.up*1.7f);var r=Panel(menuLayer,"SceneLabel_"+title,p.x*1920-width/2,(1-p.y)*1080-25,width,28,new Color(.025f,.12f,.16f,.73f));var label=Label(r,title,4,2,width-8,25,16,white);label.alignment=TextAnchor.MiddleCenter;}
  void WelcomeCard(float x,float width,string title,string body){var p=Panel(menuLayer,"ProjectPurpose",x,862,width,158,new Color(.025f,.10f,.15f,.94f));MaterialOverlay(p,"Tile",.7f);Panel(p,"Accent",0,19,3,29,teal);WelcomeText(p,title,23,17,width-46,36,24,white);WelcomeText(p,body,23,67,width-46,73,19,muted);}
  void DrawWelcomeMenu(){HideWorkbenchForMenu();Panel(menuLayer,"WelcomeShade",0,0,1920,1080,new Color(.005f,.025f,.045f,.16f));var fade=Rect(menuLayer,"ReadingBackdrop",0,0,1920,1080).gameObject.AddComponent<WelcomeFade>();fade.raycastTarget=false;
   MaterialHeader(menuLayer);Label(menuLayer,"FIELD / FLOW",64,25,600,28,21,teal);Label(menuLayer,"灌区运行仿真",64,70,300,28,17,muted);var menuTitle=Label(menuLayer,"春玉米灌区 · 移动监测与灌溉调度",450,20,1020,43,32,white);menuTitle.alignment=TextAnchor.MiddleCenter;Line(menuLayer,64,134,1792);
   Button(menuLayer,"设置",1572,65,126,43,ShowSettings);Button(menuLayer,"退出",1720,65,136,43,()=>Application.Quit());
   WelcomeText(menuLayer,"水量有限，\n今天先浇哪块田？",64,205,560,148,53,white);
   WelcomeText(menuLayer,"六块玉米田共用一套供水设施。\n天气和土壤水分每天都在变化，\n各块田需要的水也不一样。",68,389,530,124,23,muted);
   WelcomeText(menuLayer,"你来决定今天怎么浇。\n系统会根据监测和天气给出建议，\n你可以审核计划，也可以自行分配水量。",68,530,535,102,21,white);
   bool current=sim.FormalRun&&!sim.CaseId.StartsWith("标准")&&(sim.Prepared||sim.Records.Count>0||sim.WorkOpen),saved=false;string file=Path.Combine(Application.persistentDataPath,"LatestCheckpoint","session.json");if(File.Exists(file))try{saved=Sim.Restore(File.ReadAllText(file)).FormalRun;}catch{}
   WelcomeButton("MenuNewCycle","开始新周期",guideOnStart?"从第1天开始，青禾会带你熟悉操作。":"从第1天开始，管理整个灌溉周期。",68,665,510,78,()=>StartNewCycle(0,0),true);
   WelcomeButton("MenuContinue","继续上次进度",current||saved?"接着管理之前的灌区":"还没有可继续的进度",68,762,247,72,()=>{if(!current&&saved)sim=Sim.Restore(File.ReadAllText(file));CloseMenu();EnsureOperations();ApplyEquipmentModels();OpenView("总体");},false,current||saved);
   WelcomeButton("MenuPractice","选择阶段练习","单独练习某个生长阶段",331,762,247,72,ShowPracticeMenu);
   Label(menuLayer,"灌区全景",744,181,500,29,19,muted);Portrait(menuLayer,1734,163,120,134);WelcomeText(menuLayer,"我是青禾，\n操作时有疑问可以问我。",1438,200,280,66,19,muted);
   for(int i=0;i<6;i++)WelcomeSceneLabel(fields[i],((char)('A'+i))+"田",64);WelcomeSceneLabel(station,"移动监测站",154);WelcomeSceneLabel(GameObject.Find("Pump").transform,"共用泵站",130);
   WelcomeCard(64,568,"看清每块田的缺水情况","派设备巡检，查看土壤水分和天气变化。\n先掌握田里的情况，再决定要不要浇水。");
   WelcomeCard(656,568,"把当天能用的水安排好","六块田共用供水额度和泵站。\n比较不同方案，再批准今天的灌溉计划。");
   WelcomeCard(1248,608,"出故障后有序恢复供水","派机器人排查和检修，重新测量确认。\n修好后保留已供水量，接着安排剩余任务。");
  }
 }
 public class WelcomeFade:MaskableGraphic {
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();float[] xs={0,440,600,760,980,1920},a={.99f,.99f,.93f,.30f,.02f,.02f};for(int i=1;i<xs.Length;i++){int n=vh.currentVertCount;Color l=new Color(.018f,.052f,.075f,a[i-1]),r=new Color(.018f,.052f,.075f,a[i]);vh.AddVert(new Vector3(xs[i-1],0),l,Vector2.zero);vh.AddVert(new Vector3(xs[i],0),r,Vector2.zero);vh.AddVert(new Vector3(xs[i],-1080),r,Vector2.zero);vh.AddVert(new Vector3(xs[i-1],-1080),l,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}}
 }
}
