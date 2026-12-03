using UnityEngine;
using UnityEngine.UI;
namespace Irrigation {
 // Shared selected B-style floating chibi robot cutout for the menu, guide, chat and draggable mascot.
 public class QingHePortrait:MaskableGraphic {
  Texture2D portrait;float tick;
  public override Texture mainTexture {get{return portrait!=null?portrait:Texture2D.whiteTexture;}}
  protected override void Awake(){base.Awake();portrait=Resources.Load<Texture2D>("QingHeRobot");SetMaterialDirty();}
  protected override void OnEnable(){base.OnEnable();if(portrait==null)portrait=Resources.Load<Texture2D>("QingHeRobot");SetMaterialDirty();SetVerticesDirty();}
  void Update(){if(Time.unscaledTime>tick){tick=Time.unscaledTime+.05f;SetVerticesDirty();}}
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();if(portrait==null)return;var rect=rectTransform.rect;float scale=Mathf.Min(rect.width/portrait.width,rect.height/portrait.height),w=portrait.width*scale,h=portrait.height*scale;
   float x=rect.xMin+(rect.width-w)*.5f,y=rect.yMax-(rect.height-h)*.5f+Mathf.Sin(Time.unscaledTime*1.1f)*Mathf.Min(1.5f,rect.height*.004f);
   var points=new[]{new Vector2(x,y-h),new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y-h)};var uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};
   for(int i=0;i<4;i++){var v=UIVertex.simpleVert;v.position=points[i];v.uv0=uv[i];v.color=color;vh.AddVert(v);}vh.AddTriangle(0,1,2);vh.AddTriangle(2,3,0);
  }
 }
}
