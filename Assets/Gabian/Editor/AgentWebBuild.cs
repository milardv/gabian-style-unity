using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

// Build the authored scene without regenerating it or rebaking unrelated assets.
public static class AgentWebBuild {
 public static void Build(){
  using(var settings=WebRenderSettings.ForProject()){
   AssetDatabase.SaveAssets();
   var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Gabian/Scenes/Marseille.unity"},locationPathName="Builds/Web",target=BuildTarget.WebGL,options=BuildOptions.None});
   if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Web build failed: "+report.summary.result);
   File.WriteAllText("Builds/Web/agents-build-report.json","{\"result\":\"Succeeded\",\"seconds\":"+report.summary.totalTime.TotalSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)+"}");
  }
  AssetDatabase.SaveAssets();
 }
}
