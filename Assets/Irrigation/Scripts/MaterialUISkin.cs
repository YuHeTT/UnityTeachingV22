using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Irrigation {
 public partial class PrototypeUI {
  readonly Dictionary<string,Sprite> materialSprites=new Dictionary<string,Sprite>();
  Sprite MaterialSprite(string name){Sprite sprite;if(materialSprites.TryGetValue(name,out sprite))return sprite;var texture=Resources.Load<Texture2D>("UISkin/"+name);if(texture==null)throw new InvalidOperationException("Missing UI material: "+name);Vector4 border=name=="Panel"?new Vector4(88,88,88,88):name=="Detail"?new Vector4(27,25,27,25):name=="Button"?new Vector4(14,10,14,10):name=="Tile"?new Vector4(22,18,22,18):Vector4.zero;sprite=Sprite.Create(texture,new UnityEngine.Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,border);materialSprites.Add(name,sprite);return sprite;}
  Image MaterialImage(Transform parent,string name,float x,float y,float width,float height,float opacity=1){var r=Rect(parent,"Material_"+name,x,y,width,height);var image=r.gameObject.AddComponent<Image>();image.sprite=MaterialSprite(name);image.type=image.sprite.border==Vector4.zero?Image.Type.Simple:Image.Type.Sliced;image.color=new Color(1,1,1,opacity);image.raycastTarget=false;if(name=="Panel")image.pixelsPerUnitMultiplier=1.8f;return image;}
  void MaterialOverlay(RectTransform panel,string name,float opacity=.8f){var image=MaterialImage(panel,name,0,0,panel.rect.width,panel.rect.height,opacity);var r=image.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
  void MaterialHeader(Transform parent){MaterialImage(parent,"Header",0,0,1920,82,.95f);}
  void ApplyAlertStyle(Button button,Color color){var image=button.GetComponent<Image>();image.sprite=null;image.type=Image.Type.Simple;image.color=color;foreach(Transform child in button.transform)if(child.name.StartsWith("Material_"))child.gameObject.SetActive(false);}
  void MaterialPanel(RectTransform panel){MaterialOverlay(panel,panel.name=="ObjectInspector"||panel.name=="EquipmentChooser"||panel.name=="SideDetailDock"?"Detail":"Panel",panel.name=="HUD_Header"?.15f:.66f);}
  void MaterialButton(RectTransform panel,bool primary){var image=panel.GetComponent<Image>();image.sprite=MaterialSprite("Button");image.type=Image.Type.Sliced;image.color=primary?new Color(.65f,1,1,.98f):new Color(.7f,.9f,1,.8f);if(primary){var r=Rect(panel,"Material_ButtonFill",7,6,panel.rect.width-14,panel.rect.height-12);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(7,6);r.offsetMax=new Vector2(-7,-6);var fill=r.gameObject.AddComponent<Image>();fill.color=new Color(.04f,.48f,.64f,.37f);fill.raycastTarget=false;var state=r.gameObject.AddComponent<SkinButtonFill>();state.owner=panel.GetComponent<Button>();state.image=fill;}}
 }
 public class SkinButtonFill:MonoBehaviour {public Button owner;public Image image;void Update(){if(owner!=null)image.color=new Color(.04f,.48f,.64f,owner.IsInteractable()?.37f:.06f);}}
}
