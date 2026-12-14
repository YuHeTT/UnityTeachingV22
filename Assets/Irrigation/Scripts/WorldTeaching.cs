using System;
using System.Linq;
using System.Collections;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Irrigation {
 public partial class PrototypeUI {
  ParticleSystem fieldRain;float rainIntensity=-1;
  void BuildRain(){
   var g=new GameObject("FieldRain");g.transform.position=new Vector3(0,15,0);g.transform.rotation=Quaternion.Euler(90,0,0);fieldRain=g.AddComponent<ParticleSystem>();fieldRain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var m=fieldRain.main;m.loop=true;m.prewarm=false;m.simulationSpace=ParticleSystemSimulationSpace.World;m.maxParticles=4000;m.startLifetime=new ParticleSystem.MinMaxCurve(.76f,.96f);m.startSpeed=new ParticleSystem.MinMaxCurve(17f,22f);m.startSize=new ParticleSystem.MinMaxCurve(.16f,.24f);m.startColor=new ParticleSystem.MinMaxGradient(new Color(.72f,.83f,.91f,.60f),new Color(.87f,.93f,1f,.80f));m.playOnAwake=false;
   var e=fieldRain.emission;e.rateOverTime=0;var shape=fieldRain.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(54,46,.1f);
   var velocity=fieldRain.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=new ParticleSystem.MinMaxCurve(.7f,1.25f);velocity.y=new ParticleSystem.MinMaxCurve(0f,0f);velocity.z=new ParticleSystem.MinMaxCurve(.15f,.4f);
   var fade=fieldRain.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.7f,.12f),new GradientAlphaKey(.65f,.82f),new GradientAlphaKey(0,1)});fade.color=gradient;
   var tex=new Texture2D(32,64,TextureFormat.RGBA32,false);var pixels=new Color[32*64];for(int y=0;y<64;y++)for(int x=0;x<32;x++){float dx=(x-15.5f)/6f,dy=(y-31.5f)/32f;float alpha=Mathf.Exp(-dx*dx*1.2f)*Mathf.Pow(Mathf.Max(0,1-dy*dy),1.4f);pixels[y*32+x]=new Color(1,1,1,alpha);}tex.SetPixels(pixels);tex.Apply();tex.wrapMode=TextureWrapMode.Clamp;
   var r=fieldRain.GetComponent<ParticleSystemRenderer>();r.material=new Material(Shader.Find("Sprites/Default"));r.material.mainTexture=tex;r.renderMode=ParticleSystemRenderMode.Stretch;r.velocityScale=.018f;r.lengthScale=4;r.cameraVelocityScale=0;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;fieldRain.useAutoRandomSeed=false;fieldRain.randomSeed=8417;
  }
  void UpdateRainVisual(double rainMm){
   if(fieldRain==null)return;float amount=Mathf.Clamp((float)rainMm,0,30);if(Mathf.Abs(amount-rainIntensity)<.001f)return;rainIntensity=amount;
   if(amount<=0){fieldRain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);return;}
   if(UsingFullAssembly){var b=FarmBounds();fieldRain.transform.position=new Vector3(b.center.x,15,b.center.z);var shape=fieldRain.shape;shape.scale=new Vector3(b.size.x+12,b.size.z+12,.1f);}
   var emission=fieldRain.emission;emission.rateOverTime=Mathf.Clamp(900+amount*100,900,2800);if(!fieldRain.isPlaying)fieldRain.Play(true);
  }
  LineRenderer supplyLine,supplyHalo;LineRenderer[] supplyPulses;Material supplyMaterial;float supplyPhase;int supplyDay=-1,lastSupplyZone=-1;
  RectTransform supplyProgress,supplyFill;Text supplyTitle,supplyAmount,supplyTotal,supplyPercent;
  LineRenderer FlowLine(string name,float width,Color color){var go=new GameObject(name);var line=go.AddComponent<LineRenderer>();line.useWorldSpace=true;line.material=supplyMaterial;line.startWidth=line.endWidth=width;line.startColor=line.endColor=color;line.numCapVertices=5;line.numCornerVertices=5;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;return line;}
  void BuildSupplyVisuals(){supplyMaterial=new Material(Shader.Find("Sprites/Default"));supplyLine=FlowLine("SupplyWaterStream",.085f,new Color(.15f,.73f,.95f,.7f));supplyHalo=FlowLine("SupplyWaterGlow",.22f,new Color(.1f,.65f,1f,.18f));supplyPulses=new LineRenderer[9];for(int i=0;i<supplyPulses.Length;i++)supplyPulses[i]=FlowLine("SupplyWaterPulse_"+i,.13f,new Color(.75f,.96f,1f,.95f));}
  Vector3 WaterPathPoint(Vector3[] path,float distance){for(int i=1;i<path.Length;i++){float length=Vector3.Distance(path[i-1],path[i]);if(distance<=length)return Vector3.Lerp(path[i-1],path[i],length>.0001f?distance/length:0);distance-=length;}return path[path.Length-1];}
  void UpdateSupplyProgress(){
   if(root==null)return;if(supplyProgress==null){supplyProgress=Panel(root,"SupplyProgress",536,154,648,102,Alpha(surface,.9f));Frame(supplyProgress,true,.35f);supplyTitle=Label(supplyProgress,"",18,10,390,28,20,white,true);supplyPercent=Label(supplyProgress,"",466,10,164,28,21,teal);supplyPercent.alignment=TextAnchor.MiddleRight;supplyAmount=Label(supplyProgress,"",18,43,612,25,17,white);supplyTotal=Label(supplyProgress,"",18,73,612,22,13,muted);Panel(supplyProgress,"ProgressTrack",18,67,612,4,Alpha(teal,.15f));supplyFill=Panel(supplyProgress,"ProgressFill",18,67,0,4,teal);}
   double total=sim.Zones.Sum(z=>z.allocated);bool show=total>1e-7&&(sim.Approved||sim.DailyZone>0||sim.Running||sim.HasFault)&&!menuOpen&&!equipmentOpen;
   supplyProgress.gameObject.SetActive(show);if(!show)return;int zone=sim.ActiveZone>=0?sim.ActiveZone:lastSupplyZone;if(zone<0)zone=sim.Order.FirstOrDefault();zone=Mathf.Clamp(zone,0,5);var z=sim.Zones[zone];
   double fraction=z.allocated>1e-7?Math.Min(1,z.delivered/z.allocated):0;string state=sim.HasFault||sim.WorkOpen?"故障暂停":sim.Paused?"已暂停":sim.Running?"正在供水":sim.DailyZone+1e-6>=total?"供水完成":"等待供水";
   supplyTitle.text=z.id+"田 · "+state;supplyPercent.text=(fraction*100).ToString("F1")+"%";supplyAmount.text="已供 "+F(z.delivered)+" / 计划 "+F(z.allocated)+" m³";supplyTotal.text="今日各田已供 "+F(sim.DailyZone)+" / 当前计划 "+F(total)+" m³";supplyFill.sizeDelta=new Vector2((float)(612*fraction),4);
  }

  void BuildWorldTeaching(){
   BuildRain();
   BuildSupplyVisuals();
   // 阀门坐标来自总装，不再覆盖其位置。
  }
  void WorldTeachingUpdate(){
   if(fieldRain==null||sim==null)return;UpdateRainVisual(sim.VisibleWeather().rain_mm);
   if(supplyDay!=sim.Day){supplyDay=sim.Day;lastSupplyZone=-1;supplyPhase=0;}
   bool active=sim.Running&&!sim.Paused&&!sim.HasFault&&!sim.Offline&&sim.ActiveZone>=0;if(sim.ActiveZone>=0)lastSupplyZone=sim.ActiveZone;
   supplyLine.gameObject.SetActive(active);supplyHalo.gameObject.SetActive(active);foreach(var pulse in supplyPulses)pulse.gameObject.SetActive(active);
   if(active){var path=UsingFullAssembly?AssemblyFlowPath(sim.ActiveZone):new[]{GameObject.Find("Pump").transform.position+Vector3.up*.25f,valves[sim.ActiveZone].position+Vector3.up*.3f,fields[sim.ActiveZone].position+Vector3.up*.2f};
    supplyLine.positionCount=supplyHalo.positionCount=path.Length;supplyLine.SetPositions(path);supplyHalo.SetPositions(path);float length=0;for(int k=1;k<path.Length;k++)length+=Vector3.Distance(path[k-1],path[k]);supplyPhase+=Time.unscaledDeltaTime*5f;
    for(int i=0;i<supplyPulses.Length;i++){float at=Mathf.Repeat(supplyPhase+i*length/supplyPulses.Length,Mathf.Max(.1f,length));var pulse=supplyPulses[i];pulse.positionCount=7;for(int k=0;k<7;k++)pulse.SetPosition(k,WaterPathPoint(path,Mathf.Min(length,at+k*.12f)));}
   }
   UpdateSupplyProgress();
  }
  void WorldLabels(RectTransform viewport){
   for(int i=0;i<6;i++){int j=i;Vector3 pos=cam.WorldToViewportPoint(fields[i].position+Vector3.up*2.8f);Button(viewport,sim.Zones[i].id+"区",pos.x*viewport.rect.width-23,(1-pos.y)*viewport.rect.height-14,50,26,()=>{selected=j;Refresh();},i==selected);}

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



