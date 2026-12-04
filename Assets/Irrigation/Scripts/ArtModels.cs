using System;
using System.Collections.Generic;
using UnityEngine;

namespace Irrigation {
 // 美术资源（Assets/中文建模资产）在运行时的加载与摆放。
 //
 // 模型来自美术给的 FBX/预制体，比例是真实米制；本工程的世界是沙盘（一块田 9×8 单位），
 // 所以这里统一按“目标尺寸”自动缩放：先用渲染器包围盒量出模型原始大小，再按 Fit 规则
 // 缩放并把底面中心对齐到给定位置，避免每个模型单独手调比例。
 public enum Fit { Stretch, Height, Footprint }

 public static class ArtModels {
  static readonly Dictionary<string,GameObject> cache=new Dictionary<string,GameObject>();
  public static GameObject Prefab(string key){
   if(cache.TryGetValue(key,out var g))return g;
   g=Resources.Load<GameObject>("Art/"+key);
   cache[key]=g;
   return g;
  }
  public static bool Exists(string key){return Prefab(key)!=null;}

  public static Bounds Measure(GameObject go){
   var renderers=go.GetComponentsInChildren<Renderer>(true);
   bool any=false;var b=new Bounds();
   foreach(var r in renderers){
    if(r==null)continue;
    if(!any){b=r.bounds;any=true;}else b.Encapsulate(r.bounds);
   }
   return b;
  }

  // 在 parent 下摆放一个模型：center 为目标中心（y 取目标尺寸的底面），size 为目标尺寸
  public static GameObject Place(Transform parent,string key,Vector3 center,Vector3 size,Fit fit=Fit.Footprint,float yaw=0f,string name=null){
   var prefab=Prefab(key);
   if(prefab==null)return null;
   var holder=new GameObject(name??("Art_"+key));
   holder.transform.SetParent(parent,false);
   holder.transform.position=center;
   holder.transform.rotation=Quaternion.Euler(0,yaw,0);
   var inst=UnityEngine.Object.Instantiate(prefab,holder.transform,false);
   inst.name="Mesh";
   inst.transform.localPosition=Vector3.zero;
   // 保留预制体根节点自带的 FBX 坐标轴修正（-90°X），这里不再覆盖旋转
   inst.transform.localScale=Vector3.one;
   var b=Measure(inst);
   if(b.size.sqrMagnitude<1e-8f)return holder;
   float fx=size.x/Mathf.Max(b.size.x,1e-4f),fy=size.y/Mathf.Max(b.size.y,1e-4f),fz=size.z/Mathf.Max(b.size.z,1e-4f);
   Vector3 scale;
   if(fit==Fit.Stretch)scale=new Vector3(fx,fy,fz);
   else if(fit==Fit.Height)scale=Vector3.one*fy;
   else scale=Vector3.one*Mathf.Min(fx,fz);
   inst.transform.localScale=Vector3.Scale(inst.transform.localScale,scale);
   var b2=Measure(inst);
   inst.transform.position+=new Vector3(center.x-b2.center.x,center.y-size.y*.5f-b2.min.y,center.z-b2.center.z);
   // 模型自带细分网格碰撞体会拖慢射线拾取；拾取统一交给外层的 BoxCollider
   foreach(var c in inst.GetComponentsInChildren<Collider>(true))UnityEngine.Object.Destroy(c);
   foreach(var r in inst.GetComponentsInChildren<Renderer>(true))r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
   return holder;
  }

  // 统一给一棵模型的所有渲染器打颜色（MaterialPropertyBlock，不复制材质）
  public static void Tint(Transform root,Color color){
   if(root==null)return;
   foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
    if(r==null)continue;
    var mpb=new MaterialPropertyBlock();
    r.GetPropertyBlock(mpb);
    mpb.SetColor("_Color",color);
    r.SetPropertyBlock(mpb);
   }
  }
  public static void ClearTint(Transform root){
   if(root==null)return;
   foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
    if(r==null)continue;
    var mpb=new MaterialPropertyBlock();
    r.GetPropertyBlock(mpb);
    mpb.Clear();
    r.SetPropertyBlock(mpb);
   }
  }
 }
}
