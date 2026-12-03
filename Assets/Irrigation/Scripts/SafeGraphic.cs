using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace Irrigation {
 // 所有自绘 UI 图形的公共基类。
 //
 // 背景：本工程在运行时大量创建 / 销毁自绘 Graphic（面板边框、折线、环形图、
 // 路线动画、青禾立绘等），Editor 下这些组件偶尔会丢失原生 CanvasRenderer：
 // Graphic 把 CanvasRenderer 缓存在私有字段 m_CanvasRenderer 里，且只在“缓存为
 // null”时才补建；一旦缓存里留下的是失效引用，基类就再也拿不到可用的一个。
 // 之后所有访问都会抛
 //   MissingComponentException: There is no 'CanvasRenderer' attached to ...
 // 并且 RectMask2D.RemoveClippable 是“先 SetClipRect、后从列表移除”，抛异常时
 // 移除被跳过，同一个对象就永久留在裁剪列表里、每帧重复报错。
 //
 // 这里统一在启用与裁剪回调前检查并补建 CanvasRenderer，同时把基类的缓存字段
 // 指向新实例，让 Rebuild / UpdateCull 能恢复正常。
 public abstract class SafeGraphic : MaskableGraphic {
  static readonly FieldInfo CrCache=typeof(Graphic).GetField("m_CanvasRenderer",BindingFlags.Instance|BindingFlags.NonPublic);
  static int repairLogs;
  CanvasRenderer Repair(){
   var cr=GetComponent<CanvasRenderer>();
   if(cr==null)cr=gameObject.AddComponent<CanvasRenderer>();
   if(cr!=null&&CrCache!=null)CrCache.SetValue(this,cr);
   return cr;
  }
  bool Ready(){
   if(this==null)return false;
   if(GetComponent<CanvasRenderer>()!=null)return true;
   var cr=Repair();
   if(cr==null&&repairLogs<5){repairLogs++;Debug.LogWarning("[SafeGraphic] CanvasRenderer 无法补建: "+name);}
   return cr!=null;
  }
  protected override void OnEnable(){
   if(this!=null&&GetComponent<CanvasRenderer>()==null)Repair();
   base.OnEnable();
  }
  public override void SetClipRect(Rect clipRect,bool validRect){
   if(!Ready())return;
   base.SetClipRect(clipRect,validRect);
  }
  public override void SetClipSoftness(Vector2 softness){
   if(!Ready())return;
   base.SetClipSoftness(softness);
  }
  public override void Cull(Rect clipRect,bool validRect){
   if(!Ready())return;
   base.Cull(clipRect,validRect);
  }
 }
}
