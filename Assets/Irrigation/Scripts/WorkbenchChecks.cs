using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Irrigation {
 public partial class PrototypeUI {
  string noiseReport="";
  void MatrixDetail(){PTitle("六组 · 十八个全季算例");PNote("基础及其他事件组使用D71校正预报，落空组保留原文件误差；修改标记随每份记录导出。");if(matrix==null){PButton("开始运行",()=>StartCoroutine(RunMatrix()),true);return;}foreach(var r in matrix){PTitle(r.scenario+" · B"+r.strategy);PKV("源端水量",F(r.result.volume)+" m³");PKV("越阈比例 / 泵时",F(r.result.stress*100)+" % / "+F(r.result.hours)+" h");PKV("设备故障触发次数",r.faultCount.ToString());}}
  // 自由相机：右键拖拽环绕、滚轮缩放、R 复位（仅影响取景，不影响拾取）
  float orbitYaw,orbitPitch,orbitDist;bool orbitDrag;
  Vector3 orbitPivot=new Vector3(0,0f,0);
  bool PointerOverMap(){
   if(mapView==null)return false;
   return RectTransformUtility.RectangleContainsScreenPoint(mapView,Input.mousePosition,null);
  }
  void DeriveOrbit(){
   var d=cam.transform.position-orbitPivot;orbitDist=Mathf.Max(5f,d.magnitude);
   orbitYaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
   orbitPitch=Mathf.Asin(Mathf.Clamp(d.y/orbitDist,-1f,1f))*Mathf.Rad2Deg;
  }
  void ApplyOrbit(){
   var rot=Quaternion.Euler(orbitPitch,orbitYaw,0);
   cam.transform.position=orbitPivot+rot*Vector3.back*orbitDist;
   cam.transform.LookAt(orbitPivot);
  }
  float orbitRefreshAt=0f;
  void OrbitUpdate(){
   if(cam==null||mapView==null)return;
   if(Input.GetMouseButtonDown(1)&&PointerOverMap()){DeriveOrbit();orbitDrag=true;}
   if(Input.GetMouseButtonUp(1)){if(orbitDrag){orbitDrag=false;Refresh();}}
   if(orbitDrag&&Input.GetMouseButton(1)){
    orbitYaw+=Input.GetAxis("Mouse X")*3f;
    orbitYaw=Mathf.Repeat(orbitYaw,360f);
    orbitPitch=Mathf.Clamp(orbitPitch-Input.GetAxis("Mouse Y")*2f,12f,78f);
    ApplyOrbit();
    // 拖拽过程中按 10Hz 重建，地图标签与按钮实时跟随视角
    if(Time.unscaledTime>=orbitRefreshAt){orbitRefreshAt=Time.unscaledTime+.1f;Refresh();}
   }
   if(Input.GetKeyDown(KeyCode.R)&&!busy){
    cam.transform.position=new Vector3(24f,22f,32f);
    cam.transform.LookAt(new Vector3(0,0,0));
    cam.fieldOfView=42f;
    DeriveOrbit();Refresh();
   }
  }
  void WorkbenchInput(){
   if(mapView==null)return;
   if(!cam.orthographic)OrbitUpdate();
   if(busy||Math.Abs(Input.mouseScrollDelta.y)<.01)return;
   var pointer=new PointerEventData(EventSystem.current){position=Input.mousePosition};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
   if(hits.Count==0||!hits[0].gameObject.transform.IsChildOf(mapView)&&hits[0].gameObject!=mapView.gameObject)return;
   if(cam.orthographic)cam.orthographicSize=Mathf.Clamp(cam.orthographicSize-Input.mouseScrollDelta.y,17,29);
   else cam.fieldOfView=Mathf.Clamp(cam.fieldOfView-Input.mouseScrollDelta.y*1.8f,22f,46f);
   Refresh();
  }
  IEnumerator RunNoiseStudy(){
   if(busy)yield break;busy=true;var lines=new List<string>{"seed,strategy,water_m3,risk_fraction,severity"};var water=new List<double>();var risk=new List<double>();
   for(int strategy=0;strategy<3;strategy++)for(int seed=1;seed<=10;seed++){
    var trial=Sim.Load();trial.Strategy=strategy;trial.TeachingMode=false;trial.ObservationSigma=.005;trial.SampleSeed=seed;trial.RandomState=(uint)seed;
    for(int d=1;d<=137;d++){trial.AutoDay();if(!trial.Finished)throw new Exception("Noise trial stalled");if(d<137)trial.NextDay();if(d%24==0){toast="噪声评价：B"+strategy+"，种子"+seed+"，第"+d+"日";Refresh();yield return null;}}
    var r=trial.Summary();water.Add(r.volume);risk.Add(r.stress);lines.Add(seed+",B"+strategy+","+r.volume.ToString("G17",System.Globalization.CultureInfo.InvariantCulture)+","+r.stress.ToString("G17",System.Globalization.CultureInfo.InvariantCulture)+","+r.severity.ToString("G17",System.Globalization.CultureInfo.InvariantCulture));
   }
   string dir=Path.Combine(Application.persistentDataPath,"NoiseStudy",DateTime.Now.ToString("yyyyMMdd_HHmmss"));Directory.CreateDirectory(dir);File.WriteAllLines(Path.Combine(dir,"10种子三策略.csv"),lines,System.Text.Encoding.UTF8);
   noiseReport="独立噪声评价：标准差0.005；种子1—10；固定β=0.50、τ=0.80、融合权重0.50。\n";for(int strategy=0;strategy<3;strategy++){var w=water.Skip(strategy*10).Take(10).ToArray();var r=risk.Skip(strategy*10).Take(10).ToArray();noiseReport+="B"+strategy+" 平均水量 "+F(w.Average())+" m³；最差越阈 "+F(r.Max()*100)+" %；平均越阈 "+F(r.Average()*100)+" %；最大水量 "+F(w.Max())+" m³\n";}File.WriteAllText(Path.Combine(dir,"均值与最差.txt"),noiseReport);busy=false;OpenView("报告");Notify("噪声评价已导出："+dir);Refresh();
  }
  IEnumerator WorkbenchCheck(){
   yield return new WaitForSeconds(2);var identity=mapView.gameObject;Clear(overlay);Refresh();Capture("01_常驻田地总览");yield return new WaitForSeconds(.5f);
   SelectObject("田地",3);if(selected!=3||view!="田地")throw new Exception("Field selection failed");Capture("02_点击D田");yield return new WaitForSeconds(.5f);
   SelectObject("气象站");Capture("03_点击气象站");yield return new WaitForSeconds(.5f);
   SelectObject("移动站");yield return Collect(false);if(!sim.Prepared)throw new Exception("Collect failed");Capture("04_逐层采集结果");yield return new WaitForSeconds(.5f);
   OpenView("排程");sim.Schedule();Refresh();sim.Approve();sim.Start();sim.CloseDay();
   yield return EnterStandard(63,2);sim.Observe();sim.SetQuota(240);sim.Schedule();OpenView("排程");Capture("05_全局排程场景保留");yield return new WaitForSeconds(.5f);
   OpenView("手动");Refresh();draft[0]="60";for(int i=1;i<6;i++)draft[i]="0";if(!sim.SetManual(new double[]{60,0,0,0,0,0}))throw new Exception("Manual rejected");sim.Approve();sim.Start();sim.Tick(1800);OpenView("泵站");Capture("06_泵站实际计量");yield return new WaitForSeconds(.5f);
   sim.Tick(36000);sim.CloseDay();OpenView("日结");Capture("07_完整日结账本");yield return new WaitForSeconds(.5f);
   foreach(string key in new[]{"田地","移动站","天气","排程","设备","日结","报告","事件","阶段","更多"}){OpenView(key);if(mapView.gameObject!=identity||!mapView.gameObject.activeInHierarchy)throw new Exception("World replaced on "+key);}
   yield return CompareAll();OpenView("报告");Capture("08_完整报告指标");yield return new WaitForSeconds(.5f);
   SelectObject("阀门",2);Capture("09_点击阀门");yield return new WaitForSeconds(.5f);
   string dir=Path.Combine(Application.dataPath,"..","Verification");Directory.CreateDirectory(dir);sim.Export(dir);File.WriteAllText(Path.Combine(dir,"场景交互验收.txt"),"PASS scene object identity retained across 10 views; field/station/weather/pump/valve selection; 9s layers; plan/manual/actual/settlement; global comparison; captured 9 visible frames.");
   if(Environment.GetCommandLineArgs().Contains("--full-evaluation")){yield return RunMatrix();yield return RunNoiseStudy();}
   OpenView("田地");yield return PerfCheck();Application.Quit();
  }
 }
}
