using System;
using System.Linq;
using System.Collections;
using UnityEngine;
namespace Irrigation {
 public partial class PrototypeUI {
  int jumpStrategy=-1;
  int PhaseIndex(int day){for(int i=4;i>=0;i--)if(day>=Sim.Nodes[i])return i;return 0;}
  string PhaseRange(int index){return "第"+Sim.Nodes[index]+"—"+(index<4?Sim.Nodes[index+1]-1:137)+"天";}
  string[] phaseDescriptions={"幼苗生长，根系逐步建立。","茎秆伸长，植株逐渐长高。","植株顶部出现雄穗。","籽粒逐渐充实。","籽粒进入成熟阶段，植株逐渐变黄。"};
  void StageDetail(){PTitle("生长阶段与周期进度");StageScoreBlock();int phase=PhaseIndex(sim.Day);PKV("当前进度",DayText(sim.Day)+" / 共137天");PKV("当前生长阶段",Sim.Stage(sim.Day),teal);PKV("本阶段范围",PhaseRange(phase));PNote(phaseDescriptions[phase]);
   for(int i=0;i<5;i++){float x=22+i*110;Panel(detailContent,"PhaseSegment_"+i,x,cy,102,7,i==phase?teal:i<phase?blue:line);var label=Label(detailContent,Sim.Stage(Sim.Nodes[i]),x,cy+14,102,27,17,i==phase?teal:muted);label.alignment=UnityEngine.TextAnchor.MiddleCenter;var range=Label(detailContent,Sim.Nodes[i]+"—"+(i<4?Sim.Nodes[i+1]-1:137)+"天",x,cy+45,102,24,12,muted);range.alignment=UnityEngine.TextAnchor.MiddleCenter;}cy+=88;PSeparator();
   if(busy){PKV("快进目标",DayText(pendingTarget));PKV("已完成日结",sim.Records.Count+" 天");PNote("正在逐日计算天气、需水和供水结果。",teal);return;}
   if(!sim.FormalRun){PKV("练习历史起点","标准B2基线");PKV("后续使用策略","B"+sim.Strategy);PButton("返回正式运行",ReturnFormalRun,true);}
   PButton("快进7天",()=>WorkbenchAuthorizeJump(Math.Min(137,sim.Day+7)),true);
   if(pendingTarget>sim.Day)PButton("继续快进至第"+pendingTarget+"天",()=>WorkbenchAuthorizeJump(pendingTarget),true);
   dayInput=NumberInput(detailContent,sim.Day.ToString(),22,cy,360);Button(detailContent,"进入此日",400,cy,168,41,()=>{int target;if(int.TryParse(dayInput.text,out target))WorkbenchAuthorizeJump(target);else{detailNote="请输入1—137之间的整数天数";Notify(detailNote);}});cy+=56;
   PNote("快进会逐日计算中间各天，到目标日后交还给你操作。设备故障会暂停，并保留原目标。");
   if(sim.TeachingMode)PButton("重做当前教学任务",()=>{teacherResetPending=true;StartCoroutine(EnterStandard(Sim.Nodes[sim.Lesson],sim.Lesson));});
   if(!sim.FormalRun){PSeparator();PTitle("独立阶段练习");for(int i=0;i<5;i++){int node=Sim.Nodes[i],lesson=i;PButton(Sim.Stage(node)+" · "+PhaseRange(i),()=>StartCoroutine(EnterStandard(node,lesson)));}}
  }
  void WorkbenchAuthorizeJump(int target){if(busy)return;if(target<1||target>137){detailNote="目标天数应在1—137之间";Notify(detailNote);return;}if(target==sim.Day){detailNote="当前已经是第"+target+"天";Notify(detailNote);return;}if(target<sim.Day){BranchPast(target);OpenView("阶段");return;}
   if(pendingTarget!=target||jumpStrategy<0)jumpStrategy=sim.Strategy;pendingTarget=target;if(sim.WorkOpen||sim.HasFault){OpenFaultDesk();detailNote="原目标为第"+target+"天。请先处理故障，恢复后可继续快进。";Refresh();return;}OpenView("快进授权");
  }
  void JumpConsent(){PTitle("快进至第"+pendingTarget+"天");PKV("当前日期",DayText(sim.Day));PKV("到达后的生长阶段",Sim.Stage(pendingTarget));PNote("确认后，中间各天会按所选策略计算、供水并结算。当前已有计划会先完成，后续各天重新生成计划。");if(!sim.Finished&&sim.Planned)PKV("当前已有计划",sim.ManualPlan?"保留当天手动水量":"保留当天已生成计划");PNote("设备故障会暂停快进并保留目标。天气变化继续计入计算；到达目标日后，等待你开始当天操作。");
   PTitle("快进策略");
   string[] choices={"B0 · 轮换补水","B1 · 今日监测","B2 · 三日预测"};
   int selectedPolicy=jumpStrategy<0?sim.Strategy:jumpStrategy;
   for(int i=0;i<choices.Length;i++){
    int policy=i;
    Button(detailContent,choices[i],22+i*184,cy,178,37,()=>{jumpStrategy=policy;renderedView="";Refresh();},selectedPolicy==i);
   }
   cy+=49;
   PNote("当前计划先完成；后续各天按这里选择的策略生成计划。");
   PButton("重要情况暂停："+(attentionPause?"开 · 遇越线/阶段末暂停":"关"),()=>{attentionPause=!attentionPause;Refresh();});PButton("确认快进 · B"+selectedPolicy,()=>StartCoroutine(Jump(pendingTarget)),true);PButton("返回周期进度",()=>OpenView("阶段"));
   foreach(var control in detailContent.GetComponentsInChildren<UnityEngine.UI.Button>()){
    var label=control.GetComponentInChildren<UnityEngine.UI.Text>();
    if(label!=null)label.color=white;
   }
  }
  IEnumerator Jump(int target){if(busy)yield break;if(target<1||target>137){Notify("目标天数应在1—137之间");yield break;}if(target<=sim.Day){WorkbenchAuthorizeJump(target);yield break;}pendingTarget=target;if(sim.WorkOpen||sim.HasFault){OpenFaultDesk();detailNote="请先处理故障，再继续至第"+target+"天";Refresh();yield break;}
   if(sim.Running&&!sim.Paused)sim.Pause();busy=true;OpenView("阶段");string stopped="";Notify("正在逐日计算至第"+target+"天");yield return null;try{
   int selectedPolicy=jumpStrategy<0?sim.Strategy:jumpStrategy;
   while(sim.Day<target){
    if(!sim.Planned&&!sim.Finished)sim.Strategy=selectedPolicy;
    if(sim.WorkOpen||sim.HasFault){stopped="设备故障";break;}
    if(!sim.Finished)sim.AutoDay();
    if(sim.WorkOpen||sim.HasFault){stopped="设备故障";break;}
    if(!sim.Finished){stopped=string.IsNullOrEmpty(sim.LastError)?"当天任务尚未结算":sim.LastError;break;}
    if(attentionPause){string why=AttentionReason();if(why!=null){stopped=why;break;}}
int previousDay=sim.Day;
if(!sim.NextDay()){stopped=string.IsNullOrEmpty(sim.LastError)?"无法进入下一天":sim.LastError;break;}
if(sim.Day<=previousDay){stopped="日期未推进，已停止快进";break;}
sim.Strategy=selectedPolicy;RememberDay();
    if(sim.Day%4==0||sim.Day==target){Notify("已到第"+sim.Day+"天，目标第"+target+"天");Refresh();}yield return null;
   }
   }finally{busy=false;}bool arrived=sim.Day==target;if(arrived)pendingTarget=0;string message=arrived?"已到第"+target+"天 · "+Sim.Stage(sim.Day)+"，可以开始当天操作":"已暂停在第"+sim.Day+"天："+stopped+"。原目标第"+target+"天已保留。";
   if(!ExperienceCheckMode())Autosave();OpenView(sim.WorkOpen||sim.HasFault?"故障":"阶段");detailNote=message;Notify(message);Refresh();
  }
 }
}
