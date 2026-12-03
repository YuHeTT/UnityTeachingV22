using System;
using System.Linq;
using System.Collections;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Irrigation {
 public partial class PrototypeUI {
  Transform[] drops;Transform waterCube;
  void BuildWorldTeaching(){
   var weather=new GameObject("WeatherSymbols").transform;
   drops=new Transform[18];for(int i=0;i<drops.Length;i++)drops[i]=Cube("RainCube_"+i,new Vector3((i%6-2)*6,8,-7+i/6*7),new Vector3(.12f,.65f,.12f),blue,weather);
   waterCube=Cube("FlowCube",new Vector3(-20,.65f,0),new Vector3(.7f,.7f,.7f),teal);
   for(int i=0;i<6;i++)valves[i].position=new Vector3((i%3-1)*11,.6f,i<3?1.3f:-1.3f);
  }
  void WorldTeachingUpdate(){
   if(drops==null)return;var weather=sim.VisibleWeather();
   for(int i=0;i<drops.Length;i++){drops[i].gameObject.SetActive(weather.rain_mm>0);var pos=drops[i].position;pos.y=1+Mathf.Repeat(7-i*.31f-Time.unscaledTime*5,7);drops[i].position=pos;}
   waterCube.gameObject.SetActive(sim.Running&&!sim.Paused&&!sim.HasFault&&sim.ActiveZone>=0);
   if(sim.ActiveZone>=0){var end=fields[sim.ActiveZone].position;float t=Mathf.Repeat(Time.unscaledTime*.5f,1);waterCube.position=t<.7f?Vector3.Lerp(new Vector3(-20,.7f,0),new Vector3(end.x,.7f,0),t/.7f):Vector3.Lerp(new Vector3(end.x,.7f,0),new Vector3(end.x,.7f,end.z),(t-.7f)/.3f);}
  }
  void WorldLabels(RectTransform viewport){
   for(int i=0;i<6;i++){int j=i;Vector3 pos=cam.WorldToViewportPoint(fields[i].position+Vector3.up*2.8f);Button(viewport,sim.Zones[i].id+"区",pos.x*viewport.rect.width-23,(1-pos.y)*viewport.rect.height-14,50,26,()=>{selected=j;Refresh();},i==selected);}
   Label(viewport,"布局比例示意 / 天气为日尺度示意 / 计量使用配置面积",12,viewport.rect.height-27,690,23,13,white);
  }
  IEnumerator ReadyMarker(){yield return new WaitForEndOfFrame();string dir=Path.Combine(Application.dataPath,"..","SmokeOutput");Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"ReadyUTC.txt"),DateTime.UtcNow.ToString("O"));}
  IEnumerator TeachingSmoke(){
   sim.TeachingMode=true;
   yield return new WaitForSeconds(2);Clear(overlay);Refresh();Capture("01_日初总览");yield return new WaitForSeconds(.5f);
   yield return Collect(false);ShowSample();Refresh();Capture("02_五层采集与质检");yield return new WaitForSeconds(.5f);Clear(overlay);
   Primary();Primary();Primary();tab="日终与日志";Refresh();Capture("03_首日零灌溉结算");yield return new WaitForSeconds(.5f);
   StageMenu();Capture("04_五阶段任务入口");yield return new WaitForSeconds(.5f);Clear(overlay);
   yield return EnterStandard(40,1);sim.Observe();tab="灌溉建议";ShowReason();Refresh();Capture("05_推荐理由");yield return new WaitForSeconds(.5f);Clear(overlay);
   sim.Schedule();ManualMenu();Capture("06_手动水量编辑");yield return new WaitForSeconds(.5f);manualInputs[0].text="60.00";for(int i=1;i<6;i++)manualInputs[i].text="0.00";var submit=FindObjectsOfType<Button>().First(b=>b.GetComponentInChildren<Text>().text.Contains("检查并提交"));submit.onClick.Invoke();if(!sim.ManualPlan||Math.Abs(sim.Zones[0].allocated-60)>1e-6)throw new Exception("Manual UI submit failed");Primary();if(!sim.LessonDone[1])throw new Exception("Lesson1 not assessed");Clear(overlay);
   yield return EnterStandard(63,2);sim.SetQuota(240);sim.Observe();sim.Schedule();ShowGap();Refresh();Capture("07_限水缺口");yield return new WaitForSeconds(.5f);Clear(overlay);Primary();if(!sim.LessonDone[2])throw new Exception("Lesson2 not assessed");
   yield return EnterStandard(87,3);sim.Inject("pump");sim.Observe();sim.Schedule();sim.Approve();sim.Start();sim.Tick(1801);tab="设备执行";Refresh();Capture("08_泵故障停机");yield return new WaitForSeconds(.5f);
   sim.ResetFault();sim.Schedule();sim.Approve();sim.AssessApproval();sim.Start();sim.Tick(36000);sim.CloseDay();tab="日终与日志";Refresh();Capture("09_剩余量恢复日结");yield return new WaitForSeconds(.5f);
   yield return EnterStandard(71,3);sim.Observe();tab="监测与预报";Refresh();Capture("10_日初预报雨");yield return new WaitForSeconds(.5f);sim.AutoDay();tab="日终与日志";Refresh();Capture("11_预报落空日结");yield return new WaitForSeconds(.5f);
   yield return EnterStandard(116,4);tab="季末复盘";yield return CompareAll();Refresh();Capture("12_三策略复盘");ExportComparison();Refresh();if(sim.Score!=100)throw new Exception("Teaching score expected100, got "+sim.Score);Capture("13_五任务全部通过");yield return new WaitForSeconds(.5f);
   var originalRun=sim.RunId;BranchPast(40);if(sim.Day!=40||sim.RunId==originalRun||sim.Records.Count!=39)throw new Exception("Past branch restore failed");yield return Jump(42);if(sim.Day!=42||sim.Prepared||sim.Records.Count!=41)throw new Exception("Forward replay failed");
   sim.Export(Path.Combine(Application.dataPath,"..","SmokeOutput"));File.WriteAllText(Path.Combine(Application.dataPath,"..","SmokeOutput","UI验收完成.txt"),"Rendered all teaching screens, measurement coroutine, stage entry, manual dialog, quota, fault, forecast miss and comparison.\n",System.Text.Encoding.UTF8);
   if(Environment.GetCommandLineArgs().Contains("--matrix")){yield return RunMatrix();Capture("14_十八个全季算例");yield return new WaitForSeconds(.5f);}
   yield return PerfCheck();Application.Quit();
  }
  IEnumerator PerfCheck(){
   tab="场景总览";Clear(overlay);Refresh();yield return new WaitForSeconds(1);var frames=new List<float>();float elapsed=0;
   while(elapsed<4){float dt=Time.unscaledDeltaTime;elapsed+=dt;frames.Add(dt);yield return null;}
   frames.Sort();double p95=frames[(int)(frames.Count*.95)],fps=frames.Count/elapsed;
   string path=Path.Combine(Application.dataPath,"..","SmokeOutput","运行性能.txt");File.WriteAllText(path,"Average FPS="+fps.ToString("F2")+"\nFrame P95_ms="+(p95*1000).ToString("F2")+"\nUnity="+Application.unityVersion+"\nResolution="+Screen.width+"x"+Screen.height+"\nGPU="+SystemInfo.graphicsDeviceName+"\n",System.Text.Encoding.UTF8);
  }
 }
}



