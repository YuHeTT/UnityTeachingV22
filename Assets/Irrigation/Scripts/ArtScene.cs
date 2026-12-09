using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Irrigation {
 // 保留现有资源入口；场景按完整总装绑定，交互辅助方法供设备预览继续使用。
 public partial class PrototypeUI {
  int cornStage=-1;
  readonly List<Transform> corn=new List<Transform>();
  bool stationHasModel;Transform[] bayPivots=new Transform[2],roofPivots=new Transform[2];Quaternion[] bayHinge=new Quaternion[2],roofHinge=new Quaternion[2];
  Transform DeepFind(Transform root,string name){if(root.name==name)return root;for(int i=0;i<root.childCount;i++){var r=DeepFind(root.GetChild(i),name);if(r!=null)return r;}return null;}
  Renderer[] fieldState=new Renderer[6];

  Transform Node(string name,Vector3 pos,Transform parent){
   var go=new GameObject(name);go.transform.SetParent(parent,true);go.transform.position=pos;return go.transform;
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
   BuildFullAssemblyWorld();
  }

  // 玉米按生育期整体换模型（阶段变化很少，重建成本可接受）
  void RebuildCorn(int stage){
   RebuildAssemblyCorn(stage);
  }
 }
}
