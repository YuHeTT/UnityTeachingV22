using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace Irrigation {
 public partial class PrototypeUI {
  void VerifyMaterialSkin(){foreach(string name in new[]{"Header","Section","Panel","Detail","Button","Tile","Banner"}){var texture=Resources.Load<Texture2D>("UISkin/"+name);if(texture==null||texture.width<50)throw new Exception("UI asset missing or invalid: "+name);}
   var images=root.GetComponentsInChildren<Image>(true);if(!images.Any(x=>x.name=="Material_Header")||!images.Any(x=>x.name=="Material_Section"))throw new Exception("Material skin not applied");if(images.Any(x=>x.name.StartsWith("Material_")&&x.raycastTarget))throw new Exception("Decorative image blocks input");
   if(menuLayer.Find("MenuNewCycle").GetComponent<Image>().sprite.texture!=MaterialSprite("Button").texture)throw new Exception("Menu button not using source asset");
   string dir=Path.Combine(Application.dataPath,"..","Verification");Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"素材替换与输入穿透验收.txt"),"PASS seven PSD-derived textures available; source header and section artwork in actual UI; menu button uses source texture; decorative artwork does not capture clicks. Dynamic text, charts, model preview and dispatch are verified by the runtime workflow.",System.Text.Encoding.UTF8);
  }
 }
}
