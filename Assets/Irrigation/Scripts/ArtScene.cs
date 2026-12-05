using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Irrigation {
 // 用美术资源（Assets/中文建模资产 的预制体副本 Assets/Resources/Art）搭建 3D 沙盘。
 // 布局沿用原来方块世界的位置与命名：Field_A..F / Valve_A..F / MainPipe / Pump / MobileStation /
 // Robot / Drone ... 这样拾取、派遣、开舱、灌溉动画都不需要改。
 public partial class PrototypeUI {
  int cornStage=-1;
  readonly List<Transform> corn=new List<Transform>();
  bool stationHasModel;Transform[] bayPivots=new Transform[2],roofPivots=new Transform[2];Quaternion[] bayHinge=new Quaternion[2],roofHinge=new Quaternion[2];
  Transform DeepFind(Transform root,string name){if(root.name==name)return root;for(int i=0;i<root.childCount;i++){var r=DeepFind(root.GetChild(i),name);if(r!=null)return r;}return null;}
  Renderer[] fieldState=new Renderer[6];

  Transform Node(string name,Vector3 pos,Transform parent){
   var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=pos;return go.transform;
  }
  Transform Solid(string name,Vector3 pos,Vector3 size,Transform parent,float centerY){
   var t=Node(name,pos,parent);
   var c=t.gameObject.AddComponent<BoxCollider>();c.size=size;c.center=new Vector3(0,centerY,0);
   return t;
  }
  void Model(Transform parent,string key,Vector3 center,Vector3 size,Fit fit=Fit.Footprint,float yaw=0f){
   if(!ArtModels.Exists(key))return;
   ArtModels.Place(parent,key,center,size,fit,yaw);
  }
  Material TransparentMat(Color c){
   var m=new Material(Shader.Find("Standard"));
   m.SetFloat("_Mode",3f);
   m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
   m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
   m.SetInt("_ZWrite",0);
   m.DisableKeyword("_ALPHATEST_ON");
   m.EnableKeyword("_ALPHABLEND_ON");
   m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
   m.renderQueue=3000;
   m.SetFloat("_Glossiness",0f);
   m.color=c;
   return m;
  }

  // 程序生成的草地贴图：低对比度噪声，Mirror 平铺无接缝，避免图集贴图被拉成棋盘
  Texture2D GrassTexture(){
   const int S=256;
   var t=new Texture2D(S,S,TextureFormat.RGBA32,true);
   t.wrapMode=TextureWrapMode.Mirror;t.filterMode=FilterMode.Trilinear;t.anisoLevel=4;
   var px=new Color[S*S];
   Color dark=new Color(.23f,.31f,.17f),mid=new Color(.30f,.40f,.21f),light=new Color(.39f,.46f,.25f);
   for(int y=0;y<S;y++)for(int x=0;x<S;x++){
    float n=Mathf.PerlinNoise(x*.055f,y*.055f)*.55f+Mathf.PerlinNoise(x*.17f+13f,y*.17f+7f)*.30f+Mathf.PerlinNoise(x*.42f+3f,y*.42f+29f)*.15f;
    Color c=n<.5f?Color.Lerp(dark,mid,n*2f):Color.Lerp(mid,light,(n-.5f)*2f);
    float speck=Mathf.PerlinNoise(x*.85f+41f,y*.85f+17f);
    if(speck>.74f)c*=Mathf.Lerp(.86f,1f,(speck-.74f)/.26f);
    px[y*S+x]=c;
   }
   t.SetPixels(px);t.Apply();
   return t;
  }
  // 沿两点铺一段圆柱管（模型管道只有 2 米长，直接拉伸会变成细长片，所以用圆柱体表达管径）
  Transform PipeRun(Transform parent,string name,Vector3 from,Vector3 to,float diameter,Color color){
   var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
   go.name=name;go.transform.SetParent(parent,false);
   Vector3 dir=to-from;float len=Mathf.Max(.01f,dir.magnitude);
   go.transform.position=(from+to)*.5f;
   go.transform.up=dir.normalized;
   go.transform.localScale=new Vector3(diameter,len*.5f,diameter);
   var m=new Material(Shader.Find("Standard"));
   m.color=color;m.SetFloat("_Glossiness",.5f);m.SetFloat("_Metallic",.45f);
   go.GetComponent<MeshRenderer>().material=m;
   var c=go.GetComponent<Collider>();if(c!=null)Destroy(c);
   return go.transform;
  }
 
  void BuildArtWorld(){
    // 天空盒 / 环境光 / 雾：与美术参考场景（完整灌区.unity）保持一致
    var skyMat=Resources.Load<Material>("Art/MAT_EnvironmentSky");
    if(skyMat!=null)RenderSettings.skybox=skyMat;
    RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
    RenderSettings.ambientSkyColor=new Color(.68f,.73f,.80f);
    RenderSettings.ambientEquatorColor=new Color(.42f,.46f,.40f);
    RenderSettings.ambientGroundColor=new Color(.24f,.22f,.17f);
    RenderSettings.ambientIntensity=1f;
    RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
    RenderSettings.fogStartDistance=90f;RenderSettings.fogEndDistance=290f;
    RenderSettings.fogColor=new Color(.66f,.73f,.74f);
   var light=new GameObject("Sun").AddComponent<Light>();
   light.type=LightType.Directional;light.intensity=.95f;light.color=new Color(1f,.96f,.9f);
   light.transform.rotation=Quaternion.Euler(46,-32,0);light.shadows=LightShadows.Soft;

   var world=new GameObject("World").transform;

   // 场地：均匀草地平面（贴图平铺），不再用地形模型拉伸——避免出现一条条斜向“空地”
   var ground=Node("Environment",new Vector3(0,0,0),world);
   var gcol=ground.gameObject.AddComponent<BoxCollider>();gcol.center=new Vector3(0,-.25f,0);gcol.size=new Vector3(56,.5f,40);
   var grass=GameObject.CreatePrimitive(PrimitiveType.Plane);
   grass.name="GrassGround";grass.transform.SetParent(ground,false);
   grass.transform.position=new Vector3(0,0,0);grass.transform.localScale=new Vector3(60f,1,60f);
   var gm=new Material(Shader.Find("Standard"));
   gm.mainTexture=GrassTexture();gm.mainTextureScale=new Vector2(42,42);
   gm.color=new Color(.92f,1f,.88f);gm.SetFloat("_Glossiness",0f);
   var gmr=grass.GetComponent<MeshRenderer>();gmr.material=gm;gmr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   // 远景用树带收边，避免一块发白的山体贴图
   // 田块之间的走廊铺成土路，避免出现长条空草地
   var roadRoot=Node("Roads",new Vector3(0,0,0),world);
   var road=GameObject.CreatePrimitive(PrimitiveType.Cube);
   road.name="FieldRoad";road.transform.SetParent(roadRoot,false);
   road.transform.position=new Vector3(-2,.03f,0);road.transform.localScale=new Vector3(41,.06f,2.6f);
   var rm=new Material(Shader.Find("Standard"));rm.color=new Color(.63f,.56f,.44f);rm.SetFloat("_Glossiness",0f);
   var rmr=road.GetComponent<MeshRenderer>();rmr.material=rm;rmr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   Destroy(road.GetComponent<Collider>());
   var roadWest=GameObject.CreatePrimitive(PrimitiveType.Cube);
   roadWest.name="PumpRoad";roadWest.transform.SetParent(roadRoot,false);
   roadWest.transform.position=new Vector3(-19.6f,.03f,-6f);roadWest.transform.localScale=new Vector3(2.6f,.06f,14f);
   roadWest.GetComponent<MeshRenderer>().material=rm;roadWest.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   Destroy(roadWest.GetComponent<Collider>());
   var fieldRoot=new GameObject("Fields").transform;
   var agents=new GameObject("Agents").transform;
   var network=new GameObject("Network").transform;

   for(int i=0;i<6;i++){
    Vector3 pos=new Vector3((i%3-1)*11,0,(i/3==0?1:-1)*6);
    var field=Solid("Field_"+(char)('A'+i),pos,new Vector3(9,.45f,8),fieldRoot,0);
    fields[i]=field;
    Model(field,"田地土壤与田垄",new Vector3(pos.x,0.22f,pos.z),new Vector3(9,0.44f,8),Fit.Stretch);
    ArtModels.Tint(field,new Color(.78f,.70f,.60f,1f));
    // 状态覆盖层：缺水偏橙、正常偏绿、未巡检灰绿（半透明，铺在垄面上方）
    var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
    quad.name="FieldState";
    quad.transform.SetParent(field,false);
    quad.transform.localPosition=new Vector3(0,0.45f,0);
    quad.transform.localRotation=Quaternion.Euler(90,0,0);
    quad.transform.localScale=new Vector3(9,8,1);
    var qc=quad.GetComponent<Collider>();if(qc!=null)Destroy(qc);
    var qr=quad.GetComponent<MeshRenderer>();
    qr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    qr.receiveShadows=false;
    qr.material=TransparentMat(new Color(.42f,.62f,.38f,.16f));
    fieldState[i]=qr;

    valves[i]=Solid("Valve_"+(char)('A'+i),new Vector3(pos.x+.1f,.8f,0),new Vector3(1.4f,1.6f,1.4f),network,0);
    Model(valves[i],"电动分区阀",new Vector3(pos.x+.1f,.8f,0),new Vector3(1.4f,1.6f,1.4f),Fit.Footprint,(i*37)%360);
    var branch=Solid("Branch_"+i,new Vector3(pos.x,.25f,pos.z*.5f),new Vector3(.4f,.4f,6),network,0);
    PipeRun(network,"BranchBody_"+i,new Vector3(pos.x,.24f,0),new Vector3(pos.x,.24f,pos.z>0?pos.z-3f:pos.z+3f),.26f,new Color(.40f,.44f,.47f));
   }

   var mainPipe=Solid("MainPipe",new Vector3(-2,.3f,0),new Vector3(38,.5f,.5f),network,0);
   PipeRun(network,"MainPipeBody",new Vector3(-21,.28f,0),new Vector3(17,.28f,0),.36f,new Color(.36f,.40f,.43f));

   // 泵站：井 + 泵 + 过滤器 + 控制柜 + 接入组件 + 两块表
   var pad=Solid("PumpPad",new Vector3(-20.5f,.05f,0),new Vector3(7,.1f,5.5f),network,0);
   Model(pad,"泵站维护地坪",new Vector3(-20.5f,0,0),new Vector3(7,.12f,5.5f),Fit.Stretch);
   var well=Solid("Well",new Vector3(-21.8f,.5f,1.6f),new Vector3(1.8f,1.6f,1.8f),network,0);
   Model(well,"取水井",new Vector3(-21.8f,.5f,1.6f),new Vector3(1.8f,1.6f,1.8f),Fit.Footprint);
   var pump=Solid("Pump",new Vector3(-19.6f,.85f,0),new Vector3(2.2f,1.9f,2.2f),network,0);
   Model(pump,"抽水泵",new Vector3(-19.6f,.85f,0),new Vector3(2.2f,1.9f,2.2f),Fit.Footprint);
   var filter=Solid("PumpFilter",new Vector3(-19.8f,.7f,-1.7f),new Vector3(1.2f,1.5f,1.2f),network,0);
   Model(filter,"在线滴灌过滤器",new Vector3(-19.8f,.7f,-1.7f),new Vector3(1.2f,1.5f,1.2f),Fit.Footprint);
   var cabinet=Solid("PumpCabinet",new Vector3(-22.2f,.85f,-1.5f),new Vector3(.9f,1.7f,.8f),network,0);
   Model(cabinet,"灌溉控制柜",new Vector3(-22.2f,.85f,-1.5f),new Vector3(.9f,1.7f,.8f),Fit.Footprint);
   var intake=Solid("WaterIntake",new Vector3(-22.4f,.4f,0),new Vector3(1.2f,.9f,1.2f),network,0);
   Model(intake,"水源接入组件",new Vector3(-22.4f,.4f,0),new Vector3(1.2f,.9f,1.2f),Fit.Footprint);
   var meter=Solid("SourceMeter",new Vector3(-17.7f,.6f,0),new Vector3(.8f,1.1f,.8f),network,0);
   Model(meter,"源端总流量计",new Vector3(-17.7f,.6f,0),new Vector3(.8f,1.1f,.8f),Fit.Footprint);
   var zoneMeter=Solid("ZoneMeter",new Vector3(-9.5f,.55f,0),new Vector3(.7f,1f,.7f),network,0);
   Model(zoneMeter,"分区流量计",new Vector3(-9.5f,.55f,0),new Vector3(.7f,1f,.7f),Fit.Footprint);

   // 移动监测站：外壳 + 停靠地坪（开舱门由 StationDock 另外生成）
   var stationPad=Solid("StationPad",new Vector3(19,.05f,4),new Vector3(8,.1f,6),agents,0);
   Model(stationPad,"移动站停靠地坪",new Vector3(19,0,4),new Vector3(8,.12f,6),Fit.Stretch);
   station=Solid("MobileStation",new Vector3(19,1.35f,4),new Vector3(4.6f,2.7f,2.9f),agents,0);
   if(ArtModels.Exists("移动监测站外壳")){
    var holder=ArtModels.Place(station,"移动监测站外壳",new Vector3(19,1.35f,4),new Vector3(4.6f,2.7f,2.9f),Fit.Stretch);
    if(holder!=null){
     bayPivots[0]=DeepFind(holder.transform,"BayDoor_L_Pivot");
     bayPivots[1]=DeepFind(holder.transform,"BayDoor_R_Pivot");
     roofPivots[0]=DeepFind(holder.transform,"RoofDoor_L_Pivot");
     roofPivots[1]=DeepFind(holder.transform,"RoofDoor_R_Pivot");
     for(int i=0;i<2;i++){
      if(bayPivots[i]!=null)bayHinge[i]=bayPivots[i].localRotation;
      if(roofPivots[i]!=null)roofHinge[i]=roofPivots[i].localRotation;
     }
     stationHasModel=true;
    }
   }

   // 四台设备：本体由 ApplyEquipmentModels/BuildEquipmentBody 生成，这里只放占位节点
   robot=Solid("Robot",new Vector3(16,.55f,-4),new Vector3(2.4f,1.6f,2.4f),agents,.8f);
   drone=Solid("Drone",new Vector3(14,5,-8),new Vector3(4f,.1f,4f),agents,0);

   // 气象站与田间监测点
   weatherStation=Solid("WeatherStation",new Vector3(-18,1.2f,-10),new Vector3(2.2f,2.4f,2.2f),world,0);
   Model(weatherStation,"小型气象观测房",new Vector3(-18,1.2f,-10),new Vector3(2.2f,2.4f,2.2f),Fit.Footprint);
   for(int i=0;i<3;i++){
    var p=new Vector3(-12+i*8,.35f,-6.5f);
    var probe=Solid("SoilProbe_"+i,p,new Vector3(.5f,.7f,.5f),world,0);
    Model(probe,"土壤监测点",p,new Vector3(.5f,.7f,.5f),Fit.Footprint);
   }
   accessPoint=Cube("MonitoringAccessPoint",Vector3.zero,new Vector3(2.5f,.1f,2.5f),teal);
   accessPoint.gameObject.SetActive(false);

   // 周边植被：树线 + 灌木 + 草丛，都放在田块外圈、镜头能看到的位置
   var flora=new GameObject("Flora").transform;
   Vector3[] trees=new Vector3[]{
    new Vector3(-22,15),new Vector3(-18,16.5f),new Vector3(-14,15.5f),new Vector3(-10,17),new Vector3(-6,15.5f),
    new Vector3(-2,16.5f),new Vector3(2,15.5f),new Vector3(6,17),new Vector3(10,15.5f),new Vector3(14,16.5f),
    new Vector3(18,15.5f),new Vector3(22,16),
    new Vector3(-23,8),new Vector3(-23,2),new Vector3(-22,-5),new Vector3(-23,-11),
    new Vector3(23,9),new Vector3(23,3),new Vector3(22,-4),new Vector3(23,-10),
    new Vector3(-16,12),new Vector3(16,12),
    new Vector3(-26,20),new Vector3(-20,21),new Vector3(-14,20.5f),new Vector3(-8,21.5f),new Vector3(-2,20),new Vector3(4,21.5f),new Vector3(10,20),new Vector3(16,21),new Vector3(22,20.5f),new Vector3(27,20)};
   for(int i=0;i<trees.Length;i++){
    var p=new Vector3(trees[i].x,.1f,trees[i].y);
    float h=3.6f+((i*37)%7)*.35f;
    var t=Solid("Tree_"+i,p,new Vector3(h*.62f,h,h*.62f),flora,0);
    Model(t,"落叶阔叶树",new Vector3(p.x,h*.5f,p.z),new Vector3(h*.62f,h,h*.62f),Fit.Height,(i*53)%360);
   }
   Vector3[] bushes=new Vector3[]{
    new Vector3(-14,12.5f),new Vector3(-4,13),new Vector3(6,12.8f),new Vector3(15,12.5f),new Vector3(21,5),
    new Vector3(-21,5),new Vector3(-21,-8),new Vector3(21,-8),new Vector3(12,-13),new Vector3(0,-13.5f),
    new Vector3(-11,-13),new Vector3(-19,-14)};
   for(int i=0;i<bushes.Length;i++){
    var p=new Vector3(bushes[i].x,.1f,bushes[i].y);
    var b=Solid("Bush_"+i,p,new Vector3(1.6f,1.2f,1.6f),flora,0);
   // 透视沙盘：约 53 米外、44° 垂直视场，机位与美术参考场景同侧
   }
   for(int i=0;i<12;i++){
    var p=new Vector3(-22+i*4f,.1f,-15.5f);
    var g=Solid("Grass_"+i,p,new Vector3(1.4f,.8f,1.4f),flora,0);
    Model(g,"细叶草丛",new Vector3(p.x,.4f,p.z),new Vector3(1.4f,.8f,1.4f),Fit.Height,(i*29)%360);
   }

   // 整体照搬美术“完整灌区总装”（Z-up→-90°X，再 180° 对齐田序，厘米→scale 100），
   // 并隐藏我们自己建的模型：只保留田块状态覆盖层、机器人/无人机与交互锚点。
   try{
    var prefab=Resources.Load<GameObject>("Art/完整灌区总装");
    if(prefab!=null){
     var root=Instantiate(prefab).transform;
     root.name="AssemblyBackdrop";root.SetParent(world,false);
     root.localPosition=new Vector3(.1f,-.2f,0f);
     root.localRotation=Quaternion.Euler(0,180,0)*Quaternion.Euler(-90,0,0);
     root.localScale=Vector3.one*100f;
     foreach(var c in root.GetComponentsInChildren<Collider>(true))Destroy(c);
     foreach(var r in world.GetComponentsInChildren<Renderer>(true)){
      if(r.transform.IsChildOf(root))continue;
      if(r.transform.name.StartsWith("FieldState"))continue;
      if(agents!=null&&r.transform.IsChildOf(agents))continue;
      r.enabled=false;
     }
     StaticBatchingUtility.Combine(root.gameObject);
     Debug.Log("[Art] 总装整体接入完成");
    }
   }catch(Exception e){Debug.Log("[Art] 总装接入失败: "+e.Message);}
   // 沙盘相机
   var go=new GameObject("FieldCamera");cam=go.AddComponent<Camera>();
   // 透视沙盘：45 米外、32° 垂直视场、俯角约 37°，与参考图的取景比例接近
   cam.orthographic=false;cam.fieldOfView=42f;
   cam.transform.position=new Vector3(24f,22f,32f);cam.transform.LookAt(new Vector3(0,0,0));
   cam.backgroundColor=new Color(.66f,.73f,.74f,1);cam.clearFlags=CameraClearFlags.Skybox;
   texture=new RenderTexture(1400,650,24);cam.targetTexture=texture;
   cam.nearClipPlane=.1f;cam.farClipPlane=220;
  }

  // 玉米按生育期整体换模型（阶段变化很少，重建成本可接受）
  void RebuildCorn(int stage){
   cornStage=stage;
   foreach(var c in corn)if(c!=null)Destroy(c.gameObject);
   corn.Clear();
   string[] keys={"玉米_苗期","玉米_拔节期","玉米_抽雄期","玉米_灌浆期","玉米_成熟期"};
   float[] heights={1.05f,1.75f,2.2f,2.4f,2.2f};
   string key=keys[Mathf.Clamp(stage,0,4)];
   float h=heights[Mathf.Clamp(stage,0,4)];
   if(!ArtModels.Exists(key))return;
   for(int i=0;i<6;i++){
    if(fields[i]==null)continue;
    Vector3 p=fields[i].position;
    for(int a=0;a<10;a++)for(int b=0;b<5;b++){
     Vector3 pos=new Vector3(p.x-3.8f+a*0.84f,.5f,p.z-3.0f+b*1.5f);
     var holder=ArtModels.Place(fields[i],key,new Vector3(pos.x,.5f+h*.5f,pos.z),new Vector3(1,h,1),Fit.Height,(a*37+b*61)%360);
     if(holder==null)continue;
     holder.name="Corn_"+i;
     var col=holder.AddComponent<BoxCollider>();
     col.size=new Vector3(.5f,h,.5f);col.center=new Vector3(0,h*.5f,0);
     corn.Add(holder.transform);
    }
   }
  }
 }
}
