using System;using System.Collections;using System.Collections.Generic;using System.IO;using System.Linq;using UnityEditor;using UnityEditor.Build;using UnityEditor.Build.Reporting;using UnityEngine;using GabianStyle;
public static class GabianLinuxBuild {
 const string Generated="Assets/Gabian/Generated/NativeTerrain";const string TerrainOutput="Builds/NativeTerrain/NativeTerrain";
 static void RunCoroutine(IEnumerator e){while(e.MoveNext())if(e.Current is IEnumerator child)RunCoroutine(child);}
 public static string PrepareTerrain(){
  if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before baking");PhotoBuildings.Reload();Directory.CreateDirectory(Generated);Directory.CreateDirectory(TerrainOutput);AssetDatabase.Refresh();PlayerSettings.bakeCollisionMeshes=true;PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64,new[]{UnityEngine.Rendering.GraphicsDeviceType.OpenGLCore,UnityEngine.Rendering.GraphicsDeviceType.Vulkan});
  var source=JsonUtility.FromJson<WorldManifest>(File.ReadAllText("ExternalData/Marseille/manifest.json"));var sceneGame=UnityEngine.Object.FindFirstObjectByType<GabianGame>();if(!sceneGame)throw new Exception("Open the saved Marseille scene first");
  var previousMode=EditorSettings.serializationMode;EditorSettings.serializationMode=SerializationMode.ForceBinary;var go=new GameObject("Préparation du décor Linux");go.hideFlags=HideFlags.HideAndDontSave;go.SetActive(false);var world=go.AddComponent<MarseilleWorld>();world.BakingNative=true;world.GroundMaterial=sceneGame.photo;world.WallMaterial=sceneGame.wall;world.WaterMaterial=sceneGame.ocean;var monument=AssetDatabase.LoadAssetAtPath<Material>(Generated+"/Monuments.mat");if(!monument){monument=GabianArt.MakeLit(new Color(.75f,.70f,.61f));AssetDatabase.CreateAsset(monument,Generated+"/Monuments.mat");}world.MonumentMaterial=monument;
  var far=new List<string>();var builds=new List<AssetBundleBuild>();int count=0;var clock=System.Diagnostics.Stopwatch.StartNew();
  try{foreach(var sector in source.tiles){if(File.Exists("Builds/cancel-native-bake"))throw new OperationCanceledException("Native bake canceled");foreach(bool detailed in new[]{false,true}){
    string name=sector.id+(detailed?"-near":"-far"),assetPath=Generated+"/"+name+".asset",prefabPath=Generated+"/"+name+".prefab";
    if(!File.Exists(assetPath)){
     RunCoroutine(world.BakeSector(sector,detailed));var c=world.BakedChunk(sector.id);var data=ScriptableObject.CreateInstance<NativeTerrainSector>();data.name=name;data.sector=sector;data.size=c.size;data.ground=c.ground;data.surface=c.surface;data.waterPixels=c.waterPixels;data.waterSize=c.waterSize;data.trees=c.trees;data.detailed=detailed;AssetDatabase.CreateAsset(data,assetPath);
     EditorUtility.CompressTexture(c.texture,TextureFormat.DXT1,TextureCompressionQuality.Fast);c.texture.Apply(true,true);c.texture.name="Orthophoto GPU "+name;AssetDatabase.AddObjectToAsset(c.texture,data);
     if(c.waterMask){c.waterMask.name="Masque mer "+name;AssetDatabase.AddObjectToAsset(c.waterMask,data);}
     foreach(var mesh in c.meshes){mesh.name=name+" mesh "+mesh.GetEntityId();AssetDatabase.AddObjectToAsset(mesh,data);}
     foreach(var mat in c.materials){mat.name=name+" material "+mat.GetEntityId();AssetDatabase.AddObjectToAsset(mat,data);}
     data.prefab=PrefabUtility.SaveAsPrefabAsset(c.root,prefabPath);EditorUtility.SetDirty(data);AssetDatabase.SaveAssetIfDirty(data);c.native=true;world.ForgetBakedChunk(sector.id);UnityEngine.Object.DestroyImmediate(c.root);
    }
    if(detailed)builds.Add(new AssetBundleBuild{assetBundleName=sector.id,assetNames=new[]{assetPath}});else far.Add(assetPath);
   }count++;if(count%4==0)File.WriteAllText("Builds/native-terrain-progress.json",JsonUtility.ToJson(new Progress{done=count,total=source.tiles.Length,seconds=clock.Elapsed.TotalSeconds},true));}
   builds.Add(new AssetBundleBuild{assetBundleName="horizon",assetNames=far.ToArray()});builds.Add(SharedTerrainBuild());AssetDatabase.SaveAssets();
   var result=BuildPipeline.BuildAssetBundles(TerrainOutput,builds.ToArray(),BuildAssetBundleOptions.ChunkBasedCompression|BuildAssetBundleOptions.StrictMode,BuildTarget.StandaloneLinux64);if(!result)throw new Exception("Terrain bundle build failed");
   File.WriteAllText("Builds/native-terrain-progress.json",JsonUtility.ToJson(new Progress{done=count,total=source.tiles.Length,seconds=clock.Elapsed.TotalSeconds},true));return "Prepared "+count+" sectors in "+clock.Elapsed.TotalSeconds+" seconds";
  }finally{UnityEngine.Object.DestroyImmediate(go);EditorSettings.serializationMode=previousMode;}
 }
 public static AssetBundleBuild SharedTerrainBuild()=>new AssetBundleBuild{assetBundleName="shared",assetNames=new[]{Generated+"/Monuments.mat","Assets/Gabian/Materials/Facades.mat","Assets/Gabian/Resources/QuaiPortFacade.png","Assets/Gabian/Resources/FacadeEtageRelief.png","Assets/Gabian/Resources/FacadeBoutiqueRelief.png","Assets/Gabian/Resources/FacadeBoutiqueCouleur.png","Assets/Gabian/Shaders/MarseillePhoto.shader","Assets/Gabian/Shaders/MarseilleFacade.shader","Assets/Gabian/Shaders/Sea.shader","Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader"}};
 public static string Build(){
  Directory.CreateDirectory("Builds/Linux");Directory.CreateDirectory("Builds/NativeData/Marseille");foreach(var name in new[]{"manifest.json","sports-osm.json","dive-scenes.json"})File.Copy("ExternalData/Marseille/"+name,"Builds/NativeData/Marseille/"+name,true);
  PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Standalone,ManagedStrippingLevel.Low);PlayerSettings.bakeCollisionMeshes=true;PlayerSettings.companyName="Gabian Style";PlayerSettings.productName="Gabian Style";PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=true;PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=900;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64,new[]{UnityEngine.Rendering.GraphicsDeviceType.OpenGLCore,UnityEngine.Rendering.GraphicsDeviceType.Vulkan});
  var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Gabian/Scenes/Marseille.unity"},locationPathName="Builds/Linux/GabianStyle.x86_64",target=BuildTarget.StandaloneLinux64,options=BuildOptions.None});
  if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Linux build failed: "+report.summary.result);string json=JsonUtility.ToJson(new Summary{bytes=(long)report.summary.totalSize,seconds=report.summary.totalTime.TotalSeconds,result=report.summary.result.ToString()},true);File.WriteAllText("Builds/Linux/build-report.json",json);return json;
 }
 [Serializable]class Progress {public int done,total;public double seconds;}[Serializable]class Summary {public long bytes;public double seconds;public string result;}
}
public sealed class GabianLinuxStreamingAssets:BuildPlayerProcessor {
 public override void PrepareForBuild(BuildPlayerContext context){if(context.BuildPlayerOptions.target!=BuildTarget.StandaloneLinux64)return;if(!File.Exists("Builds/NativeTerrain/NativeTerrain/horizon"))throw new Exception("Run GabianLinuxBuild.PrepareTerrain before building Linux");context.AddAdditionalPathToStreamingAssets(Path.GetFullPath("Builds/NativeTerrain/NativeTerrain"),"NativeTerrain");context.AddAdditionalPathToStreamingAssets(Path.GetFullPath("Builds/NativeData/Marseille"),"Marseille");}
}
