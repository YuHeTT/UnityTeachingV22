using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Irrigation;

public static class PrototypeBuild {
 static bool uiOnly,portraitOnly;public static void BuildReliability(){uiOnly=true;portraitOnly=true;ReliabilityRegression.Run();OperationsRegression.Run();Build();}public static void BuildUIOnly(){uiOnly=true;portraitOnly=true;Build();}public static void BuildPortrait(){uiOnly=true;portraitOnly=true;Build();}public static void BuildExperience(){uiOnly=true;Build();}
 [MenuItem("Irrigation/Build Windows Prototype")]
 public static void Build(){
  try{
   var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   new GameObject("IrrigationPrototype").AddComponent<PrototypeUI>();
   if(!Directory.Exists("Assets/Scenes"))Directory.CreateDirectory("Assets/Scenes");
   EditorSceneManager.SaveScene(scene,"Assets/Scenes/Irrigation.unity");
   EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Irrigation.unity",true)};
   PlayerSettings.companyName="FieldFlowTeam";PlayerSettings.productName="Spring Corn Interactive v23";
   PlayerSettings.insecureHttpOption=InsecureHttpOption.AlwaysAllowed;PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=true;
   PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
   var standard=Shader.Find("Standard");var serialized=new SerializedObject(UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset").First());
   var shaders=serialized.FindProperty("m_AlwaysIncludedShaders");if(standard&&shaders!=null){int size=shaders.arraySize;shaders.InsertArrayElementAtIndex(size);shaders.GetArrayElementAtIndex(size).objectReferenceValue=standard;serialized.ApplyModifiedProperties();}
   AssetDatabase.SaveAssets();AssetDatabase.Refresh();foreach(string path in Directory.GetFiles("Assets/Resources/UISkin","*.png")){var importer=AssetImporter.GetAtPath(path) as TextureImporter;importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();}var portrait=AssetImporter.GetAtPath("Assets/Resources/QingHeRobot.png") as TextureImporter;if(portrait!=null){portrait.textureType=TextureImporterType.Default;portrait.alphaSource=TextureImporterAlphaSource.FromInput;portrait.alphaIsTransparency=true;portrait.mipmapEnabled=false;portrait.npotScale=TextureImporterNPOTScale.None;portrait.maxTextureSize=2048;portrait.textureCompression=TextureImporterCompression.Uncompressed;portrait.isReadable=false;portrait.filterMode=FilterMode.Bilinear;portrait.wrapMode=TextureWrapMode.Clamp;portrait.SaveAndReimport();}if(!uiOnly){Validate();AuditRegression.Run();ProductRegression.Run();ReliabilityRegression.Run();}if(!portraitOnly){ExperienceRegression.Run();OperationsRegression.Run();}
   string outDir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../outputs/Unity周期快进与生长阶段_v3.5/Windows"));Directory.CreateDirectory(outDir);
   var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Irrigation.unity"},locationPathName=Path.Combine(outDir,"FieldFlowTeaching.exe"),target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
   if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed: "+report.summary.result);
   string aiDir=Path.Combine(outDir,"AI");Directory.CreateDirectory(aiDir);string bridgeSource=Path.Combine(Application.dataPath,"../Tools/AI/FieldFlowAiBridge.exe"),bridgeTarget=Path.Combine(aiDir,"FieldFlowAiBridge.exe");if(!File.Exists(bridgeTarget)||!File.ReadAllBytes(bridgeSource).SequenceEqual(File.ReadAllBytes(bridgeTarget)))File.Copy(bridgeSource,bridgeTarget,true);Debug.Log("PROTOTYPE_BUILD_OK "+outDir);if(Application.isBatchMode)EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogException(e);if(Application.isBatchMode)EditorApplication.Exit(1);else throw;}
 }
 [MenuItem("Irrigation/Validate Teaching v2.2")]
 public static void Validate(){TeachingValidation.Run();}
}
