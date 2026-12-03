using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Irrigation {
 public class HudFrame : MaskableGraphic {
  public bool quiet;public float thickness=1;
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();float w=rectTransform.rect.width,h=rectTransform.rect.height,c=quiet?5:12;
   Vector2[] p={new Vector2(0,0),new Vector2(w-c,0),new Vector2(w,-c),new Vector2(w,-h),new Vector2(c,-h),new Vector2(0,-h+c)};
   for(int i=0;i<p.Length;i++)Segment(vh,p[i],p[(i+1)%p.Length],thickness,color);
   if(!quiet){Segment(vh,new Vector2(0,-26),new Vector2(0,-4),3,new Color(color.r,color.g,color.b,Mathf.Min(1,color.a*2.4f)));Segment(vh,new Vector2(w-32,-h),new Vector2(w-8,-h),2,color);}
  }
  public static void Segment(VertexHelper vh,Vector2 a,Vector2 b,float width,Color tint){Vector2 d=(b-a).normalized;Vector2 n=new Vector2(-d.y,d.x)*width*.5f;int first=vh.currentVertCount;Vector2[] v={a-n,a+n,b+n,b-n};foreach(var p in v){var q=UIVertex.simpleVert;q.position=p;q.color=tint;vh.AddVert(q);}vh.AddTriangle(first,first+1,first+2);vh.AddTriangle(first,first+2,first+3);}
 }
 public class HudHover : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler {
  public HudFrame frame;public Color idle,hover;bool over;
  public void OnPointerEnter(PointerEventData e){over=true;}public void OnPointerExit(PointerEventData e){over=false;}
  void Update(){if(frame)frame.color=Color.Lerp(frame.color,over?hover:idle,Time.unscaledDeltaTime*12);}
 }
 public class HudVignette : MaskableGraphic {
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();float w=rectTransform.rect.width,h=rectTransform.rect.height;Strip(vh,new Vector2(0,0),new Vector2(w,0),new Vector2(w,-h*.18f),new Vector2(0,-h*.18f));Strip(vh,new Vector2(w,-h),new Vector2(0,-h),new Vector2(0,-h*.79f),new Vector2(w,-h*.79f));Strip(vh,new Vector2(0,-h),new Vector2(0,0),new Vector2(w*.23f,0),new Vector2(w*.23f,-h));Strip(vh,new Vector2(w,0),new Vector2(w,-h),new Vector2(w*.74f,-h),new Vector2(w*.74f,0));}
  void Strip(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d){int k=vh.currentVertCount;Vector2[] p={a,b,c,d};for(int i=0;i<4;i++){var v=UIVertex.simpleVert;v.position=p[i];v.color=new Color(.015f,.055f,.1f,i<2?.83f:0);vh.AddVert(v);}vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);}
 }
 public class HudPlot : MaskableGraphic {
  public bool showThreshold=true;public double[] values=new double[0],limits=new double[0];public int mode,selected=-1;public double maximum=2;public Color accent=new Color(.25f,.85f,1),warn=new Color(1,.66f,.32f);
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();float w=rectTransform.rect.width,h=rectTransform.rect.height;
   if(mode==1){Ring(vh,new Vector2(w*.5f,-h*.5f),Mathf.Min(w,h)*.44f,5,1,new Color(accent.r,accent.g,accent.b,.12f));Ring(vh,new Vector2(w*.5f,-h*.5f),Mathf.Min(w,h)*.44f,5,values.Length==0?0:(float)values[0],accent);return;}
   for(int i=0;i<4;i++)HudFrame.Segment(vh,new Vector2(0,-h*i/3),new Vector2(w,-h*i/3),1,new Color(.35f,.7f,.8f,.13f));
   if(mode==0){if(values.Length==0)return;for(int i=0;i<values.Length;i++){if(double.IsNaN(values[i])){float slot=w/values.Length;HudFrame.Segment(vh,new Vector2(i*slot+slot*.25f,-h+10),new Vector2(i*slot+slot*.75f,-h+30),2,warn);HudFrame.Segment(vh,new Vector2(i*slot+slot*.25f,-h+30),new Vector2(i*slot+slot*.75f,-h+10),2,warn);continue;}float bw=w/values.Length,bar=Mathf.Clamp01((float)(values[i]/maximum))*h;Color col=values[i]>1?warn:i==selected?accent:new Color(.25f,.57f,.85f,.85f);Quad(vh,i*bw+bw*.26f,-h,bw*.48f,bar,col);}float y=-h+(float)(h/maximum);if(showThreshold)for(float x=0;x<w;x+=9)HudFrame.Segment(vh,new Vector2(x,y),new Vector2(Math.Min(w,x+4),y),1,new Color(warn.r,warn.g,warn.b,.55f));return;}
   if(values.Length<2)return;double max=Math.Max(1,maximum);for(int i=1;i<values.Length;i++){Vector2 a=new Vector2((i-1)*w/(values.Length-1),-h+(float)(h*values[i-1]/max)),b=new Vector2(i*w/(values.Length-1),-h+(float)(h*values[i]/max));QuadArea(vh,a,b,h,new Color(accent.r,accent.g,accent.b,.10f));HudFrame.Segment(vh,a,b,2,accent);if(limits.Length==values.Length){var la=new Vector2(a.x,-h+(float)(h*limits[i-1]/max));var lb=new Vector2(b.x,-h+(float)(h*limits[i]/max));HudFrame.Segment(vh,la,lb,1,new Color(warn.r,warn.g,warn.b,.62f));}}
  }
  static void Quad(VertexHelper v,float x,float baseY,float w,float h,Color c){int n=v.currentVertCount;Vector2[] p={new Vector2(x,baseY),new Vector2(x+w,baseY),new Vector2(x+w,baseY+h),new Vector2(x,baseY+h)};foreach(var a in p){var q=UIVertex.simpleVert;q.position=a;q.color=c;v.AddVert(q);}v.AddTriangle(n,n+1,n+2);v.AddTriangle(n,n+2,n+3);}
  static void QuadArea(VertexHelper v,Vector2 a,Vector2 b,float h,Color c){int n=v.currentVertCount;foreach(var p in new[]{a,b,new Vector2(b.x,-h),new Vector2(a.x,-h)}){var q=UIVertex.simpleVert;q.position=p;q.color=c;v.AddVert(q);}v.AddTriangle(n,n+1,n+2);v.AddTriangle(n,n+2,n+3);}
  static void Ring(VertexHelper v,Vector2 center,float radius,float width,float fraction,Color c){int count=Mathf.CeilToInt(72*Mathf.Clamp01(fraction));for(int i=0;i<count;i++){float a=(90-i*5)*Mathf.Deg2Rad,b=(90-Math.Min(i+1,fraction*72)*5)*Mathf.Deg2Rad;HudFrame.Segment(v,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius,width,c);}}
 }
}
