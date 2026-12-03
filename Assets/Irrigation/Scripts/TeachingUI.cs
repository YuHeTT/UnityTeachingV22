using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Irrigation {
 public partial class PrototypeUI {
  bool measuring,skipMeasurement,teacherResetPending;
  string sampleProgress="";
  InputField[] manualInputs;
  double[] manualDraft;
  readonly Dictionary<string,string> daySnapshots=new Dictionary<string,string>();
  string DayKey(int day){return sim.RunId+"_"+day.ToString("000");}
  void RememberDay(){RememberState(sim);}
  void RememberState(Sim targetState){
   if(targetState.ClockSeconds>0||targetState.Finished)return;
   string key=targetState.RunId+"_"+targetState.Day.ToString("000");if(daySnapshots.ContainsKey(key))return;
   string json=targetState.Snapshot();daySnapshots[key]=json;
   string dir=Path.Combine(Application.persistentDataPath,"DayStarts",targetState.RunId);Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"D"+targetState.Day.ToString("000")+".json"),json);
  }
  void BranchPast(int target){
   string key=DayKey(target),json=null;
   if(daySnapshots.ContainsKey(key))json=daySnapshots[key];else{string path=Path.Combine(Application.persistentDataPath,"DayStarts",sim.RunId,"D"+target.ToString("000")+".json");if(File.Exists(path))json=File.ReadAllText(path);}
   if(json==null&&sim.CaseId.StartsWith("分支")){string path=Path.Combine(Application.persistentDataPath,"DayStarts",sim.ParentRunId,"D"+target.ToString("000")+".json");if(File.Exists(path))json=File.ReadAllText(path);}
   if(json==null){Notify("此运行没有该日快照；请选择标准案例或已走过的日期。");return;}
   sim.Save(Path.Combine(Application.persistentDataPath,"History",sim.RunId));string parent=sim.RunId;int lesson=sim.Lesson;bool teaching=sim.TeachingMode;bool[] done=sim.LessonDone;sim=Sim.Restore(json);sim.ParentRunId=parent;sim.CaseId="分支-D"+target;sim.RunId=Guid.NewGuid().ToString("N");sim.LessonDone=done;sim.Lesson=lesson;sim.TeachingMode=teaching;comparisons=null;sim.Running=false;RememberDay();Notify("已从匹配日初快照建立分支；原运行保留。");
  }
  RectTransform Modal(string title,int height=650){
   Clear(overlay);var panel=Panel(overlay,"SideDetailDock",1044,152,852,878,surface);if(glassMaterial!=null)Glass(panel);panel.gameObject.AddComponent<RectMask2D>();
   var scroll=panel.gameObject.AddComponent<ScrollRect>();scroll.viewport=panel;
   var content=Rect(panel,"DockContent",0,0,1040,height);content.localScale=Vector3.one*(852f/1040);scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;
   Label(content,title,26,22,900,43,27,white,true);Button(content,"关闭",930,23,84,35,()=>Clear(overlay));Line(content,26,78,988);return content;
  }
  public IEnumerator Collect(bool fresh){
   if(busy)yield break;if(sim.OperationsEnabled&&!patrolDispatchApproved){DispatchPatrol();yield break;}patrolDispatchApproved=false;if(sim.OperationsEnabled&&sim.RobotKind!=0){detailNote="联合巡检由R1执行，请重新选择巡检设备";Refresh();yield break;}if(sim.WorkOpen){OpenFaultDesk();yield break;}if(sim.Running||sim.Finished){detailNote=sim.Finished?"今日已结算":"请先暂停供水";Refresh();yield break;}
   if(sim.Offline){detailNote="巡检连接中断，请恢复通信";Refresh();yield break;}
   if(fresh||!sim.HasValidSample()||sim.ClockSeconds/60+360-sim.Sample.minute>30)sim.NewSample();
   if(!sim.HasValidSample()){detailNote=sim.LastError;Refresh();yield break;}
   OpenView("移动站");if(sim.Sample.published&&!fresh){sim.Observe();detailNote="已读取今日巡检报告";Notify(detailNote);Refresh();yield break;}
   activeRobotKind=sim.RobotKind;activeDroneKind=sim.DroneKind;busy=measuring=true;skipMeasurement=false;readLayer=-1;
   Transform patrolRobot=sim.RobotKind==1?repairRobot:robot,patrolDrone=sim.DroneKind==1?surveyDrone:drone;yield return DeployFromStation(patrolRobot,patrolDrone);Vector3 robotStart=GroundLaunch,droneStart=AirLaunch(patrolDrone);
   Vector3[] ground={robotStart,new Vector3(19,.55f,-13),new Vector3(-19,.55f,-13),new Vector3(-19,.55f,13),new Vector3(19,.55f,13),new Vector3(19,.55f,-13),robotStart};
   Vector3[] air={droneStart,new Vector3(17,6,-12),new Vector3(-17,6,-12),new Vector3(-17,6,12),new Vector3(17,6,12),droneStart};
   if(sim.RobotKind==1)ground=new[]{robotStart,new Vector3(17,.55f,0),new Vector3(-17,.55f,0),new Vector3(-17,.55f,12),new Vector3(17,.55f,12),new Vector3(17,.55f,-12),new Vector3(-17,.55f,-12),new Vector3(-17,.55f,0),new Vector3(17,.55f,0),new Vector3(17,.55f,robotStart.z),robotStart};if(sim.DroneKind==1)air=new[]{droneStart,new Vector3(-11,6,-6),new Vector3(0,6,-6),new Vector3(11,6,-6),new Vector3(11,6,6),new Vector3(0,6,6),new Vector3(-11,6,6),droneStart};groundMission=ground;airMission=air;float elapsed=0;int prior=-1;while(elapsed<12&&!skipMeasurement){elapsed+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(elapsed/9);MovePatrol(patrolRobot,ground,t);MovePatrol(patrolDrone,air,t);
    int phase;if(elapsed<6){phase=(int)elapsed;sampleProgress="联合巡检 · "+Math.Min(6,phase+1)+" / 6 田块";}
    else if(elapsed<8.5){phase=6+(int)((elapsed-6)/.5f);readLayer=Math.Min(4,phase-6);sampleProgress="同步田块监测数据";}
    else if(elapsed<10.5){phase=12;sampleProgress="正在检查监测数据";}else{phase=13;sampleProgress="汇总巡检报告";}
    if(phase!=prior){Refresh();prior=phase;}yield return null;
   }
   if(skipMeasurement){float from=Mathf.Clamp01(elapsed/9),back=0;sampleProgress="结束巡检 · 返回移动站";while(back<1.2f){back+=AnimationDelta;float t=Mathf.Lerp(from,1,Mathf.Clamp01(back/1.2f));MovePatrol(patrolRobot,ground,t);MovePatrol(patrolDrone,air,t);yield return null;}}yield return ReturnToStation(patrolRobot,patrolDrone);groundMission=airMission=null;accessPoint.gameObject.SetActive(false);readLayer=4;sim.CaptureStationWeather();sim.Observe();sim.ViewSource();busy=measuring=false;activeRobotKind=activeDroneKind=-1;sampleProgress="";if(sim.Dispatches.Count>0&&sim.Dispatches.Last().task=="联合巡检")sim.Dispatches.Last().result="已完成";Notify(sim.Sample.zones.Any(q=>!q.valid)?"巡检完成 · 发现探头告警":"联合巡检完成");Refresh();
  }
  void MovePatrol(Transform actor,Vector3[] points,float t){float total=0;for(int i=1;i<points.Length;i++)total+=Vector3.Distance(points[i-1],points[i]);float distance=t*total;for(int i=1;i<points.Length;i++){float length=Vector3.Distance(points[i-1],points[i]);if(distance<=length||i==points.Length-1){actor.position=Vector3.Lerp(points[i-1],points[i],length>0?distance/length:1);Vector3 forward=points[i]-points[i-1];forward.y=0;if(forward.sqrMagnitude>.001f)actor.rotation=Quaternion.LookRotation(forward);return;}distance-=length;}}
  void ShowSample(){
   if(!sim.Prepared||sim.Sample==null){Notify("请先采集完整批次。");return;}
   sim.ViewSource();var q=sim.Sample.zones[selected];var p=Modal(sim.Zones[selected].id+"区 · 五层观测与来源",720);
   Label(p,"来源："+sim.Sample.source+"\n批次："+sim.Sample.id+"  /  "+sim.Today.date+"  "+((int)sim.SampleMinute/60).ToString("00")+":"+((int)sim.SampleMinute%60).ToString("00"),26,101,970,75,19,teal);
   string[] depth={"0.10","0.20","0.30","0.50","0.80"};
   Label(p,"探头深度 m           体积含水率 %         根区权重             有效性",26,199,970,36,19,muted);
   for(int i=0;i<5;i++){
    Label(p,depth[i],26,254+i*49,200,35,22);Label(p,F(q.readings[i]*100),275,254+i*49,230,35,22,q.weights[i]>0?teal:muted);Label(p,F(q.weights[i]),526,254+i*49,200,35,22);Label(p,q.weights[i]>0?"有效根区":"根区外 / 不参与",730,254+i*49,270,35,19,q.weights[i]>0?teal:muted);
   }
   Label(p,"根区加权含水率 "+F(q.theta*100)+" %   /   "+q.quality,26,529,970,36,23,q.valid?teal:orange);
   Label(p,"QC：物理范围0.13—0.29；与模型偏差≤0.03；覆盖完整；批次≤30分钟。\n正常五层由同一均匀根区模型生成，深层不构造额外剖面。",26,589,970,70,18,muted);
  }
  void ShowReason(){
   if(!sim.Prepared){Notify("先完成采集。");return;}sim.MarkReason();var z=sim.Zones[selected];var p=Modal("为什么推荐给 "+z.id+"区这些水？",560);
   Label(p,"① 当前估计缺水 "+F(z.est0)+" mm\n② 预警线 RAW "+F(z.raw)+" mm，补水目标为它的一半\n③ 目标缺水 = 0.50 × "+F(z.raw)+" = "+F(.5*z.raw)+" mm\n④ 净建议 = max(0, "+F(z.est0)+" − "+F(.5*z.raw)+") = "+F(z.need)+" mm\n⑤ 源端需水 = "+F(z.need)+" × "+F(z.area)+" ÷ (1000 × 0.85)\n     = "+F(z.need*z.area/(1000*Sim.E))+" m³",26,109,970,275,22,teal);
   Label(p,"建议是单块田的需求。排程还要让六块田共享额度、泵和时间。\n建议为0也可完成当天流程，无须为了动画强行灌溉。",26,417,970,85,20,muted);
  }
  void ShowGap(){
   if(!sim.Planned){Notify("先生成计划。");return;}sim.MarkGap();var p=Modal("需求、安排与未满足量",610);
   Label(p,"分区          理论源端需求 m³          今日安排 m³            未满足 m³",26,110,970,35,19,muted);
   for(int i=0;i<6;i++){var z=sim.Zones[i];double need=z.need*z.area/(1000*Sim.E);Label(p,z.id+"区",26,169+i*49,120,35,22);Label(p,F(need),230,169+i*49,250,35,22);Label(p,F(z.allocated),540,169+i*49,240,35,22,teal);Label(p,F(Math.Max(0,need-z.allocated)),820,169+i*49,190,35,22,orange);}
   Label(p,"额度不足、单区上限、执行窗口和时间片均可能留下需求缺口。",26,506,970,60,20,muted);
  }
  InputField NumberInput(Transform parent,string value,float x,float y,float width){
   var r=Panel(parent,"Input_Volume",x,y,width,41,card);var f=r.gameObject.AddComponent<InputField>();f.targetGraphic=r.GetComponent<Image>();var t=Label(r,value,12,7,width-24,31,22,white);t.supportRichText=false;f.textComponent=t;f.contentType=InputField.ContentType.DecimalNumber;f.text=value;return f;
  }
  void ManualMenu(){
   if(sim.Running){sim.Pause();Notify("已暂停；实际已供量被锁定。");}
   if(!sim.Prepared||sim.Finished){Notify("先完成今日采集，日结后不修改当日。");return;}
   var p=Modal("手动灌溉 · 填当天源端总水量",740);manualInputs=new InputField[6];manualDraft=new double[6];
   Label(p,"填写的是当天总量，已供部分计在其中。允许填0；不可扣掉已经供出的水。",26,102,970,57,20,teal);
   Label(p,"分区     计划总量 m³           已供 m³            本次剩余上限 m³",26,168,970,35,18,muted);
   for(int i=0;i<6;i++){
    int j=i;var z=sim.Zones[i];float y=217+i*58;manualDraft[i]=z.allocated;Label(p,z.id,26,y+5,90,35,22);manualInputs[i]=NumberInput(p,z.allocated.ToString("F2",System.Globalization.CultureInfo.InvariantCulture),145,y,230);
    manualInputs[i].onValueChanged.AddListener(v=>{double a;manualDraft[j]=double.TryParse(v,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out a)?a:double.NaN;});
    Label(p,F(z.delivered),448,y+5,220,35,22,muted);Label(p,F(sim.HardRemaining(z)),735,y+5,220,35,22,orange);
   }
   Label(p,"手动超过推荐量会提示排水风险。超过额度、20毫米或4小时会阻止提交。",26,586,970,60,19,muted);
   var error=Label(p,"",26,642,620,62,18,orange);
   Button(p,"检查并提交 → 重新批准",650,659,363,48,()=>{if(sim.SetManual(manualDraft)){Clear(overlay);Notify("手动总量已生效，原审批失效。请批准当前版本。");}else error.text=sim.LastError;},true);
  }
  void AuthorizeJump(int target){WorkbenchAuthorizeJump(target);}
  void StageMenu(){
   var p=Modal(sim.TeachingMode?"五阶段 · 教学任务":"五个生长阶段",800);Label(p,"标准案例从独立B2基线逐日生成。原运行自动存入历史。",26,105,970,45,20,muted);
   for(int i=0;i<5;i++){
    int lesson=i,day=Sim.Nodes[i];float y=171+i*99;
    Label(p,(sim.TeachingMode?(sim.LessonDone[i]?"✓ ":"○ ")+Sim.LessonTitles[i]:Sim.Stage(day))+"  /  第"+day+"日",26,y,520,31,21,sim.LessonDone[i]?teal:white,true);
    Label(p,sim.TeachingMode?Sim.Goals[i]:"根深 "+F(Sim.RootDepth(day))+" m    作物系数 "+F(Sim.CropKc(day)),26,y+39,575,43,16,muted);
    Button(p,"标准案例",620,y,176,46,()=>{Clear(overlay);StartCoroutine(EnterStandard(day,lesson));},true);
    Button(p,"我的运行",814,y,199,46,()=>{sim.Lesson=lesson;Clear(overlay);AuthorizeJump(day);});
   }
   if(sim.TeachingMode)Label(p,"教学进度 "+sim.Score+" / 100（内部进度分）",26,692,600,31,21,teal,true);
   Button(p,"进入第71日预报落空",620,693,393,47,()=>{Clear(overlay);StartCoroutine(EnterStandard(71,sim.Lesson));});
   if(sim.TeachingMode)Button(p,"重做当前任务",26,743,260,36,()=>{sim.LessonDone[sim.Lesson]=false;Clear(overlay);StartCoroutine(EnterStandard(Sim.Nodes[sim.Lesson],sim.Lesson));});
  }
  IEnumerator EnterStandard(int day,int lesson){
   if(busy)yield break;busy=true;if(sim.Running&&!sim.Paused)sim.Pause();sim.Save(Path.Combine(Application.persistentDataPath,"History",sim.RunId));
   var old=sim;var fresh=new Sim(sim.Data);fresh.TeachingMode=false;
   RememberState(fresh);while(fresh.Day<day){fresh.AutoDay();fresh.NextDay();RememberState(fresh);if(fresh.Day%5==0){toast="标准B2基线生成到第"+fresh.Day+"日";Refresh();yield return null;}}
   fresh.ParentRunId=old.RunId;fresh.TeachingMode=old.TeachingMode;fresh.Lesson=lesson;fresh.LessonDone=(bool[])old.LessonDone.Clone();if(teacherResetPending){fresh.LessonDone[lesson]=false;teacherResetPending=false;}fresh.CaseId="标准练习-D"+day;fresh.FormalRun=false;fresh.RobotKind=old.RobotKind;fresh.DroneKind=old.DroneKind;sim=fresh;EnsureOperations();ApplyEquipmentModels();EnableLiveEvents();comparisons=null;busy=false;tab="场景总览";RememberDay();Notify("已进入第"+day+"天，请从采集开始。");Refresh();
  }
  void EventMenu(){
   var p=Modal("事件控制台 · 规定触发点",760);
   Label(p,"当前："+sim.EventName()+" / "+sim.EventState+"\n"+sim.FaultText,26,102,970,75,20,orange);
   string[] keys={"hot","quota","pump","valve","leak","probe","offline"};string[] trigger={"下一日日初，持续3日","下一日日初，持续3日","累计泵时1800秒","C区任务开阀前","累计泵时1800秒，连续3秒检出","下一次完整采样，仅A区","累计泵时1800秒，本地关阀"};
   for(int i=0;i<7;i++){string key=keys[i];float y=196+i*61;Button(p,Sim.Catalog().events.First(e=>e.id==key).name,26,y,287,44,()=>{sim.Inject(key);Notify(sim.LastError==""?sim.FaultText:sim.LastError);Clear(overlay);},false,!sim.Finished);Label(p,trigger[i],340,y+6,645,42,19,muted);}
   Button(p,"修复 / 重连并保留表量",26,657,470,48,()=>{sim.ResetFault();Notify(sim.LastError==""?sim.FaultText:sim.LastError);Clear(overlay);},true);
   Button(p,"修复后采集新批次",517,657,496,48,()=>{sim.ResetFault();Clear(overlay);StartCoroutine(Collect(true));});
  }
  void Glossary(){
   var p=Modal("中文变量与完整计算链",750);
   Label(p,"日初实际库存 → 五层模拟观测 → 质检 → 估计缺水\n签发预报 → 预计ET0 → Kc × ET0 → 预计RAW\n估计缺水 − 0.50 × RAW → 每区净建议\n净建议 × 面积 ÷ (1000 × 0.85) → 源端需水\nB0 / B1 / B2 + 额度 + 时间 + 单区上限 → 今日计划\n批准版本 → 泵阀执行 → 总表 / 分表 / 漏量\n实际天气 + 实际分区表量 → 入水、排水、实际蒸散\n独立储水路径与缺水路径核对 → 日末状态 → 下一日",26,110,970,330,22,teal);
   Label(p,"ET0：标准作物在当天气条件下的参考耗水，毫米/日。\nKc：玉米阶段系数；Dr：根区距离田间持水量还差多少毫米。\nTAW：根区总可用水；RAW：开始出现水分压力的预警线。\nTruth / Observation / Estimated：环境状态 / 探头读数 / 模型估计。\nB0固定轮换；B1当前阈值；B2三日风险，缺预报时仅本次回退B1。",26,477,970,205,19,muted);Button(p,"参数目录（106行）",26,700,465,35,()=>ShowParameters());Button(p,"打开完整方案",514,700,499,35,OpenSpecification);
  }
 }
}





