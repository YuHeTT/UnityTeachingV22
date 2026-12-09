#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class FullAssemblyTools {
 static string Output {get{var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../Builds/FullAssembly"));Directory.CreateDirectory(path);return path;}}
 public static void Inspect(){
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var lines=new List<string>();
  foreach(string path in new[]{"Assets/Resources/Art/完整灌区总装.prefab","Assets/中文建模资产/预制体/组合素材/完整灌区总装.prefab"}){
   var p=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(p==null)continue;var g=(GameObject)PrefabUtility.InstantiatePrefab(p);
   g.transform.position=new Vector3(.1f,-.2f,0);g.transform.rotation=Quaternion.Euler(0,180,0)*Quaternion.Euler(-90,0,0);g.transform.localScale=Vector3.one*100;
   lines.Add("PREFAB "+path+" corrected bounds "+Measure(g).ToString("F3"));
   foreach(var t in g.GetComponentsInChildren<Transform>(true))if(t.GetComponent<Renderer>()==null){lines.Add(PathOf(t,g.transform)+" | "+t.position.ToString("F3")+" | "+Measure(t.gameObject).ToString("F3"));}
   UnityEngine.Object.DestroyImmediate(g);
  }
  File.WriteAllLines(Output+"/总装节点检查.txt",lines);Debug.Log("ASSEMBLY_INSPECTED");
 }
 static string PathOf(Transform t,Transform r){return t==r?t.name:PathOf(t.parent,r)+"/"+t.name;}
 static Bounds Measure(GameObject g){var rs=g.GetComponentsInChildren<Renderer>(true);if(rs.Length==0)return new Bounds(g.transform.position,Vector3.zero);var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 public static void Build(){
  TeachingValidation.Run();AuditRegression.Run();ProductRegression.Run();ReliabilityRegression.Run();ExperienceRegression.Run();OperationsRegression.Run();
  Directory.CreateDirectory(Output+"/Windows");var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
  var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=Output+"/Windows/FieldFlow.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
  if(r.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed "+r.summary.result);
  File.WriteAllText(Output+"/编译与业务回归.txt","Unity "+Application.unityVersion+"\nTeachingValidation, AuditRegression, ProductRegression, ReliabilityRegression, ExperienceRegression, OperationsRegression 全部通过。\n");Debug.Log("FULL_ASSEMBLY_BUILD_PASSED");
 }
 [MenuItem("Irrigation/Build Full Assembly (Keep Project Settings)")]
 public static void BuildOnly(){Directory.CreateDirectory(Output+"/Windows");var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),locationPathName=Output+"/Windows/FieldFlow.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});if(r.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed "+r.summary.result);var bridge=Path.Combine(Application.dataPath,"../Tools/AI/FieldFlowAiBridge.exe");if(File.Exists(bridge)){Directory.CreateDirectory(Output+"/Windows/AI");File.Copy(bridge,Output+"/Windows/AI/FieldFlowAiBridge.exe",true);}Debug.Log("FULL_ASSEMBLY_REBUILD_PASSED");}
}
#endif
