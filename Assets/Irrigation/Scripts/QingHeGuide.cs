using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Irrigation {
 public class GuideCard {public string title,body,view,target;public Func<bool> done;public bool clock;public GuideCard(string t,string b,string v,string focus,Func<bool> action=null,bool run=false){title=t;body=b;view=v;target=focus;done=action;clock=run;}}
 public partial class PrototypeUI {
  List<GuideCard> guideCards;int guideIndex;RectTransform[] guideMasks;RectTransform guideFocus,guideBubble;Button guideNext;Text guideTitle,guideBody,guideCount;float guideRefresh;
  bool GuideAllowsClock {get{return guideOpen&&guideCards!=null&&guideIndex<guideCards.Count&&guideCards[guideIndex].clock;}}
  void BeginGuide(string topic){if(busy)return;CloseChat();guideCards=new List<GuideCard>();guideIndex=0;
   if(topic=="故障"){AddFaultCards();}else if(topic=="策略"){
    guideCards.Add(new GuideCard("B0 · 固定轮换","B0按轮换次序安排补水。它适合作为基础对照策略。","排程","B0 · 轮换补水"));
    guideCards.Add(new GuideCard("B1 · 今日监测","B1关注今天的缺水状态。达到补水启动线后，才安排补水。","排程","B1 · 今日监测"));
    guideCards.Add(new GuideCard("B2 · 三日预测","B2同时查看今天、明天和后天。预计出现缺水时，会提前安排补水。","排程","B2 · 三日预测"));
    guideCards.Add(new GuideCard("目标补水与今日建议","系统结合当前缺水和三日预报安排供水。水分安全时，B2会暂缓补水。","田地","aside"));
   }else{
    guideCards.Add(new GuideCard("欢迎来到灌区","我是青禾。中央是田地，左侧显示总体状态，右侧显示你选中的对象。","总体","HUD_灌区运行情况"));
    guideCards.Add(new GuideCard("灌区运行情况","左上显示分区数量、总面积和当前工作状态。设备告警时，这里会出现工单入口。","总体","HUD_灌区运行情况"));
    guideCards.Add(new GuideCard("今日可用水量","左中圆环表示今天还剩多少水，旁边列出已取水和漏失量。每次实际取水都会扣减余额。","总体","HUD_今日可用水量"));
    guideCards.Add(new GuideCard("总体概览入口","顶部的总体概览汇总六块田与管理成绩。想回到全区信息时，从这里进入。","总体","总体概览"));
    guideCards.Add(new GuideCard("环境监测入口","顶部的环境监测用于查看站点观测和三日天气预报。","总体","环境监测"));
    guideCards.Add(new GuideCard("选择一块田","请点击场景里的A田，查看它的监测和供水状态。","总体","A田",()=>view=="田地"&&selected==0));
    guideCards.Add(new GuideCard("认识缺水量","缺水量表示土壤距离较湿状态还差多少水。数值越大，土壤越干。","田地","aside"));
    guideCards.Add(new GuideCard("读取天气","请点击场景里的气象站。站点观测和天气预报会在右侧出现。","田地","气象站",()=>view=="气象站"));
    guideCards.Add(new GuideCard("认识天气预报","今天、明天和后天的预报用于提前安排供水。实际天气会在日结记录中呈现。","气象站","aside"));
    guideCards.Add(new GuideCard("任务调度入口","顶部的任务调度负责设备派遣、策略选择、水量调整和计划批准。接下来先完成联合巡检。","排程","任务调度"));
    guideCards.Add(new GuideCard("启动联合巡检","请在任务调度中选择设备并派遣联合巡检。无人机和机器人出发，移动站汇总监测结果。","排程","aside",()=>sim.Prepared));
    guideCards.Add(new GuideCard("查看监测结果","根区平均含水率表示当前根系所在土层的湿润程度。监测状态用于提示读数是否正常。","移动站","aside"));
    guideCards.Add(new GuideCard("田块缺水对比","左下柱图比较六块田的缺水量与预警线之比。1.00为预警线；点击字母可以选田。","移动站","HUD_田块缺水与近期变化"));
    guideCards.Add(new GuideCard("近日缺水曲线","左下的历史曲线在日结后累积。青线表示缺水量，金线表示预警线，用来观察所选田块的变化。","移动站","HUD_田块缺水与近期变化"));
    guideCards.Add(new GuideCard("B0 · 固定轮换","B0按固定轮换方式安排补水，作为基础策略。","排程","B0 · 轮换补水"));
    guideCards.Add(new GuideCard("B1 · 今日监测","B1根据今天的缺水状态判断是否补水。","排程","B1 · 今日监测"));
    guideCards.Add(new GuideCard("B2 · 三日预测","B2把三日天气和缺水风险一起考虑，是默认策略。","排程","B2 · 三日预测"));
    guideCards.Add(new GuideCard("生成今日计划","请生成今日灌溉计划。系统会综合建议水量、水源额度和供水时间。","排程","生成今日灌溉计划",()=>sim.Planned));
    guideCards.Add(new GuideCard("读懂分配图","每种颜色对应一块田。环形图表示今日计划量的占比。没有供水任务时，总量显示为零。","排程","AllocationChart"));
    guideCards.Add(new GuideCard("批准计划","核对建议和分配结果后批准计划。今天无需供水时，按钮会提示确认零供水。","排程","aside",()=>sim.Approved));
    guideCards.Add(new GuideCard("设备运行入口","顶部的设备运行用于查看泵、阀门和实时计量，也可以暂停或继续已经批准的供水任务。","排程","设备运行"));
    guideCards.Add(new GuideCard("执行今日任务",sim.Zones.Any(z=>z.allocated>0)?"请开始供水，观察实际已供量增加。":"今天可能无需供水。请按当前按钮完成日结。","排程","aside",()=>sim.Finished||sim.Running||sim.DailyZone>0,true));
    guideCards.Add(new GuideCard("查看执行进度","场景上方显示当前田块的已供量、计划量和进度。水流沿管网进入对应田块，暂停时进度保留。","泵站","SupplyProgress",null,true));
    guideCards.Add(new GuideCard("故障处置入口","设备出现红色感叹号时，从顶部故障处置进入工单，依次派遣排查、检修和复测。","泵站","故障处置"));
    guideCards.Add(new GuideCard("运行账本入口","顶部的运行账本保存当天雨水、耗水、供水和日末缺水。请在这里完成今天的日结。","日结","运行账本",()=>sim.Finished,true));
    guideCards.Add(new GuideCard("查看今天的结果","日结后，对照计划与实际供水，查看土壤变化和管理成绩，再进入下一天。","日结","aside"));
    guideCards.Add(new GuideCard("生长阶段入口","顶部的生长阶段显示当前时期和周期进度，也可授权快进到指定天数。中间每天都会计算。","总体","生长阶段"));
    guideCards.Add(new GuideCard("快进策略选择","在快进确认页选择B0、B1或B2。当前计划先完成，后续各天按所选策略生成计划。","阶段","aside"));
    guideCards.Add(new GuideCard("管理得分怎么看","供水保障反映缺水影响。管理得分再按可避免损失率折减，漏水和过灌会降低得分。","总体","aside"));
    guideCards.Add(new GuideCard("周期与评估","正式周期共137天。完成最后一天的日结后，策略和公平性评估才会解锁。","总体","周期评估"));
    guideCards.Add(new GuideCard("更多操作入口","顶部的更多保留教学重看、进度保存与读取，以及重新开始等操作。日常管理从各自栏目进入。","总体","更多"));
    guideCards.Add(new GuideCard("随时向我提问","点击屏幕上的青禾即可答疑。你也可以拖动我，把我放在顺手的位置。","总体","HUD_灌区运行情况"));
   }
   guideOpen=true;mascot.gameObject.SetActive(false);guideLayer.gameObject.SetActive(true);DrawGuide();
  }
  void DrawGuide(){Clear(guideLayer);if(guideIndex>=guideCards.Count){PlayerPrefs.SetInt("GuideCompleted",1);bool back=faultLesson;faultLesson=false;CloseGuide();if(back)ReturnFormalRun();return;}var card=guideCards[guideIndex];if(!string.IsNullOrEmpty(card.view))OpenView(card.view);
   guideMasks=new RectTransform[4];for(int i=0;i<4;i++)guideMasks[i]=Panel(guideLayer,"GuideDim_"+i,0,0,0,0,new Color(.005f,.02f,.045f,.74f));
   guideFocus=Rect(guideLayer,"BlueFocus",0,0,100,100);var frame=Frame(guideFocus,false,1);frame.color=blue;
   Portrait(guideLayer,350,430,220,320);guideBubble=Panel(guideLayer,"OneBubble",575,390,610,345,surface);Glass(guideBubble);
   guideCount=Label(guideBubble,(guideIndex+1)+" / "+guideCards.Count,26,18,500,28,17,teal);guideTitle=Label(guideBubble,card.title,26,58,558,48,30,white);guideBody=Label(guideBubble,card.body,26,123,558,125,23,white);
   guideNext=Button(guideBubble,guideIndex==guideCards.Count-1?"完成教学":card.done==null?"下一条":"完成操作后继续",332,272,252,47,NextGuide,true);Button(guideBubble,"退出引导",26,272,180,47,CloseGuide);UpdateGuideFocus();
  }
  void NextGuide(){var card=guideCards[guideIndex];if(card.done!=null&&!card.done())return;guideIndex++;DrawGuide();}
  void CloseGuide(){bool returnFromPractice=faultLesson;faultLesson=false;guideOpen=false;if(guideLayer!=null){Clear(guideLayer);guideLayer.gameObject.SetActive(false);}if(mascot!=null)mascot.gameObject.SetActive(!menuOpen&&!chatOpen);if(returnFromPractice)ReturnFormalRun();}
  void UpdateGuide(){if(!guideOpen||guideNext==null||guideCards==null||guideIndex>=guideCards.Count||Time.unscaledTime<guideRefresh)return;guideRefresh=Time.unscaledTime+.12f;var card=guideCards[guideIndex];guideNext.interactable=card.done==null||card.done();UpdateGuideFocus();}
  RectTransform FindGuideTarget(string key){if(key=="aside")return aside;var exact=root.GetComponentsInChildren<RectTransform>().FirstOrDefault(x=>x.gameObject.activeInHierarchy&&x.name==key&&!x.IsChildOf(guideLayer));if(exact!=null)return exact;
   var b=root.GetComponentsInChildren<Button>().FirstOrDefault(x=>x.gameObject.activeInHierarchy&&!x.transform.IsChildOf(guideLayer)&&x.GetComponentInChildren<Text>()!=null&&x.GetComponentInChildren<Text>().text.Contains(key));return b==null?aside:b.transform as RectTransform;
  }
  void UpdateGuideFocus(){if(!guideOpen||guideFocus==null)return;var target=FindGuideTarget(guideCards[guideIndex].target);if(target==null)return;
   if(target.IsChildOf(detailContent)){float y=-target.anchoredPosition.y;if(y>detailContent.anchoredPosition.y+detailScroll.viewport.rect.height-100){detailContent.anchoredPosition=new Vector2(0,Mathf.Max(0,y-100));Canvas.ForceUpdateCanvases();}}
   var corners=new Vector3[4];target.GetWorldCorners(corners);var a=root.InverseTransformPoint(corners[1]);var b=root.InverseTransformPoint(corners[3]);float x=Mathf.Clamp(a.x-root.rect.xMin-8,4,1900),yTop=Mathf.Clamp(root.rect.yMax-a.y-8,4,1060),w=Mathf.Clamp(b.x-a.x+16,40,1916-x),h=Mathf.Clamp(a.y-b.y+16,40,1076-yTop);
   guideFocus.anchoredPosition=new Vector2(x,-yTop);guideFocus.sizeDelta=new Vector2(w,h);SetMask(guideMasks[0],0,0,1920,yTop);SetMask(guideMasks[1],0,yTop+h,1920,1080-yTop-h);SetMask(guideMasks[2],0,yTop,x,h);SetMask(guideMasks[3],x+w,yTop,1920-x-w,h);
  }
  void SetMask(RectTransform r,float x,float y,float w,float h){r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(Mathf.Max(0,w),Mathf.Max(0,h));}
 }
}
