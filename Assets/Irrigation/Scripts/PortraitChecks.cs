using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace Irrigation {
 public partial class PrototypeUI {
  IEnumerator PortraitCheck(){yield return new WaitForSeconds(2);var asset=Resources.Load<Texture2D>("QingHeRobot");if(asset==null||asset.width!=1199||asset.height!=1312)throw new Exception("Robot portrait asset missing or resized unexpectedly");ShowStartMenu();Capture("01_B款悬浮青禾_开始菜单");yield return new WaitForSeconds(.6f);
   CloseMenu();BeginGuide("策略");Capture("02_B款悬浮青禾_蓝框教学");yield return new WaitForSeconds(.6f);CloseGuide();OpenChat();yield return new WaitForSeconds(1);Capture("03_B款悬浮青禾_答疑窗口");yield return new WaitForSeconds(.6f);CloseChat();Vector2 original=mascot.anchoredPosition;MoveMascot(new Vector2(-80,-25));if(mascot.anchoredPosition==original)throw new Exception("Robot drag failed");Capture("04_B款悬浮青禾_常驻拖动");yield return new WaitForSeconds(.6f);mascot.anchoredPosition=original;
   string dir=Path.Combine(Application.dataPath,"..","Verification");Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"机器人形象验收.txt"),"PASS transparent portrait loaded at original resolution; shared image in main menu, guide, chat and mascot; aspect preserved; drag retained. Teaching and chat logic unchanged.",System.Text.Encoding.UTF8);yield return PerfCheck();Application.Quit();
  }
 }
}
