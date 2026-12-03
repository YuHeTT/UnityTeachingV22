using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace Irrigation {
 public partial class PrototypeUI {
  IEnumerator VerifyWelcomeMenu(){
   if(menuLayer.Find("SceneOrbital")!=null||menuLayer.GetComponentsInChildren<Text>().Any(t=>t.text=="青禾基础教学"))throw new Exception("Obsolete menu decoration or duplicate tutorial entry");
   var text=string.Join("\n",menuLayer.GetComponentsInChildren<Text>().Select(t=>t.text));if(!text.Contains("共用一套供水设施")||!text.Contains("根据监测和天气给出建议")||!text.Contains("自行分配水量"))throw new Exception("Menu lacks context or user role");
   foreach(var t in menuLayer.GetComponentsInChildren<Text>())if(!string.IsNullOrEmpty(t.text)&&t.preferredHeight>t.rectTransform.rect.height+3)throw new Exception("Menu text clipped: "+t.text);
   menuLayer.Find("MenuPractice").GetComponent<Button>().onClick.Invoke();yield return new WaitForSeconds(.3f);if(!menuLayer.GetComponentsInChildren<Text>().Any(t=>t.text=="生长阶段练习"))throw new Exception("Practice menu failed");ShowStartMenu();
   ShowSettings();yield return new WaitForSeconds(.3f);ShowStartMenu();guideOnStart=true;menuLayer.Find("MenuNewCycle").GetComponent<Button>().onClick.Invoke();yield return new WaitForSeconds(.3f);if(!guideOpen||menuOpen)throw new Exception("New cycle tutorial not available");CloseGuide();ShowStartMenu();yield return new WaitForSeconds(.3f);
   string dir=Path.Combine(Application.dataPath,"..","Verification");Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"主菜单与背景介绍验收.txt"),"PASS project context and role visible; no decorative orbit; no duplicate tutorial entry; all visible menu text fits; practice and settings navigation; new cycle tutorial remains available.",System.Text.Encoding.UTF8);
  }
 }
}
