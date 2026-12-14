using System;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace Irrigation {
 public partial class PrototypeUI {
  void VerifyKnowledgeQuiz(){
   string before=JsonUtility.ToJson(sim);if(menuLayer.Find("MenuKnowledgeQuiz")==null)throw new Exception("Quiz menu entry missing");
   if(knowledgeBank.Length!=30||knowledgeBank.Any(q=>q.choices.Length!=4||q.answer<0||q.answer>=4))throw new Exception("Quiz bank structure");
   var seeded=new System.Random(2026);var seen=new System.Collections.Generic.HashSet<int>();string first=null;bool varied=false;
   for(int trial=0;trial<60;trial++){var order=CreateQuizRoundOrder(seeded);if(order.Length!=10||order.Distinct().Count()!=10||order.Any(id=>id<0||id>=30))throw new Exception("Quiz random draw invalid");foreach(int id in order)seen.Add(id);string key=string.Join(",",order);if(first==null)first=key;else if(key!=first)varied=true;}
   if(seen.Count!=30||!varied)throw new Exception("Quiz sampling coverage");
   // Exercise every question and feedback with both a correct and incorrect choice.
   for(int id=0;id<knowledgeBank.Length;id++){quizOrder=new[]{id};quizPicks=new[]{-1};quizDone=new[]{false};quizCursor=0;quizComplete=quizReview=false;DrawQuizQuestion();foreach(int choice in new[]{knowledgeBank[id].answer,(knowledgeBank[id].answer+1)%4}){quizDone[0]=false;SelectQuizAnswer(choice);ConfirmQuizAnswer();foreach(var label in menuLayer.GetComponentsInChildren<Text>())if(!string.IsNullOrEmpty(label.text)&&label.preferredHeight>label.rectTransform.rect.height+4)throw new Exception("Quiz bank text clipped: "+label.text);}}
   BeginKnowledgeQuiz(false);int firstId=quizOrder[0];ConfirmQuizAnswer();if(QuizAnswered()!=0)throw new Exception("Blank answer accepted");
   SelectQuizAnswer((knowledgeBank[firstId].answer+1)%4);ConfirmQuizAnswer();ConfirmQuizAnswer();if(QuizAnswered()!=1||QuizCorrect()!=0)throw new Exception("Duplicate confirmation scored twice");
   foreach(var label in menuLayer.GetComponentsInChildren<Text>())if(!string.IsNullOrEmpty(label.text)&&label.preferredHeight>label.rectTransform.rect.height+4)throw new Exception("Quiz text clipped: "+label.text);
   AdvanceKnowledgeQuiz();DrawWelcomeMenu();OpenKnowledgeQuiz();if(quizCursor!=1||QuizAnswered()!=1)throw new Exception("Quiz resume lost progress");
   for(int i=1;i<quizOrder.Length;i++){SelectQuizAnswer(knowledgeBank[quizOrder[quizCursor]].answer);ConfirmQuizAnswer();AdvanceKnowledgeQuiz();}
   if(!quizComplete||QuizCorrect()!=9||QuizWrongPositions().Length!=1)throw new Exception("Quiz results incorrect");
   ReviewKnowledgeQuiz();if(!quizReview||quizCursor!=0)throw new Exception("Wrong-answer review missing");AdvanceKnowledgeQuiz();
   BeginKnowledgeQuiz(true);if(quizOrder.Length!=1||quizOrder[0]!=firstId||QuizAnswered()!=0)throw new Exception("Wrong-answer retry incorrect");SelectQuizAnswer(knowledgeBank[quizOrder[0]].answer);ConfirmQuizAnswer();AdvanceKnowledgeQuiz();if(!quizComplete||QuizCorrect()!=1||QuizWrongPositions().Length!=0)throw new Exception("Retry result incorrect");
   if(before!=JsonUtility.ToJson(sim))throw new Exception("Quiz modified irrigation session");
   quizOrder=quizPicks=null;quizDone=null;quizComplete=quizReview=false;quizCursor=0;DrawWelcomeMenu();Debug.Log("QUIZ_CHECK_PASS: 30 bank questions; 10 unique random questions per round; all bank feedback layout; seeded coverage 30/30; no-answer guard; duplicate confirmation; 90-point result; review; retry; menu resume; irrigation unchanged");
  }
  IEnumerator VerifyWelcomeMenu(){
   speed=0;
   if(GameObject.Find("RainCube_0")!=null)throw new Exception("Block rain remains");
   UpdateRainVisual(8);fieldRain.Simulate(.4f,true,false,true);if(fieldRain.particleCount<40||fieldRain.GetComponent<ParticleSystemRenderer>().renderMode!=ParticleSystemRenderMode.Stretch)throw new Exception("Rain streaks not generated");UpdateRainVisual(0);if(fieldRain.particleCount!=0)throw new Exception("Rain persists in dry weather");
   ShowStartMenu();VerifyKnowledgeQuiz();ShowProjectIntro();yield return new WaitForEndOfFrame();
   var picture=menuLayer.GetComponentsInChildren<RawImage>().FirstOrDefault(x=>x.name=="ProjectPicture");if(picture==null||picture.texture==null)throw new Exception("Project illustration missing");
   var old=RenderTexture.active;RenderTexture.active=introPicture;var pixels=new Texture2D(64,64);pixels.ReadPixels(new UnityEngine.Rect(0,0,64,64),0,0);pixels.Apply();RenderTexture.active=old;if(pixels.GetPixels().All(c=>c.maxColorComponent<.025f))throw new Exception("Project illustration blank");Destroy(pixels);
   foreach(var text in menuLayer.GetComponentsInChildren<Text>())if(!string.IsNullOrEmpty(text.text)&&text.preferredHeight>text.rectTransform.rect.height+4)throw new Exception("Info text clipped: "+text.text);
   ShowBackgroundProblem();if(menuLayer.GetComponentsInChildren<RawImage>().All(x=>x.name!="BackgroundPhoto"||x.texture==null))throw new Exception("Background photograph missing");CloseMenu();
   BeginGuide("基础");foreach(string title in new[]{"灌区运行情况","今日可用水量","田块缺水对比","总体概览入口","环境监测入口","任务调度入口","设备运行入口","故障处置入口","运行账本入口","生长阶段入口","周期与评估","更多操作入口"})if(!guideCards.Any(c=>c.title==title))throw new Exception("Guide missing "+title);
   if(guideCards.FindIndex(c=>c.title=="田块缺水对比")<guideCards.FindIndex(c=>c.title=="启动联合巡检"))throw new Exception("Guide order");CloseGuide();OpenView("更多");
   var options=detailContent.GetComponentsInChildren<Button>().Select(b=>b.GetComponentInChildren<Text>().text).ToArray();foreach(string obsolete in new[]{"参数与公式说明","任务派遣","故障处理演练","B0 / B1 / B2 讲解","导出完整报告与审批记录"})if(options.Contains(obsolete))throw new Exception("Duplicate option "+obsolete);
   foreach(var actor in new[]{robot,repairRobot,drone,surveyDrone}){var rs=actor.GetComponentsInChildren<Renderer>(true);if(rs.Length==0)throw new Exception("Missing equipment mesh");var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);if(Mathf.Max(b.size.x,b.size.z)>1.9f)throw new Exception("Oversized equipment "+actor.name+" "+b.size);}
   sim=new Sim(sim.Data);sim.TeachingMode=false;while(sim.Day<63){sim.AutoDay();sim.NextDay();}EnsureOperations();sim.Observe();if(!sim.SetManual(new double[]{60,0,0,0,0,0})||!sim.Approve()||!sim.Start())throw new Exception(sim.LastError);sim.Tick(900);WorldTeachingUpdate();
   if(Math.Abs(sim.Zones[0].delivered-15)>1e-5||!supplyAmount.text.Contains("15.00")||Math.Abs(supplyFill.sizeDelta.x-153)>1)throw new Exception("Progress not metered");if(!supplyLine.gameObject.activeSelf||GameObject.Find("FlowCube")!=null)throw new Exception("Water stream not replaced");
   sim.Pause();float phase=supplyPhase;WorldTeachingUpdate();if(supplyLine.gameObject.activeSelf||supplyPhase!=phase)throw new Exception("Pause animation mismatch");sim.Pause();sim.Tick(900);WorldTeachingUpdate();if(Math.Abs(sim.Zones[0].delivered-30)>1e-5)throw new Exception("Resume lost volume");sim.Pause();OpenView("泵站");WorldTeachingUpdate();
   Debug.Log("VISUAL_CHECK_PASS: streak rain and dry clearing; offline real photograph; illustrations; text bounds; device scale; guide sequence; options deduplication; metered 15/60 and 30/60 progress; pause/resume; no FlowCube");
   if(Environment.GetCommandLineArgs().Contains("--quiz-result-preview")){ShowStartMenu();BeginKnowledgeQuiz(false);for(int n=0;n<quizOrder.Length;n++){SelectQuizAnswer(n==0?(knowledgeBank[quizOrder[quizCursor]].answer+1)%4:knowledgeBank[quizOrder[quizCursor]].answer);ConfirmQuizAnswer();AdvanceKnowledgeQuiz();}}
   if(Environment.GetCommandLineArgs().Contains("--quiz-preview")){ShowStartMenu();BeginKnowledgeQuiz(false);}
   if(Environment.GetCommandLineArgs().Contains("--rain-preview")){sim=new Sim(sim.Data);sim.TeachingMode=false;while(sim.Day<9){sim.AutoDay();sim.NextDay();}EnsureOperations();OpenView("天气");WorldTeachingUpdate();yield return new WaitForSeconds(1);Debug.Log("RAIN_PREVIEW count="+fieldRain.particleCount+" bounds="+fieldRain.GetComponent<ParticleSystemRenderer>().bounds);}

  }
 }
}
