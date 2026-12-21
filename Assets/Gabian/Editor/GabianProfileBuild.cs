using UnityEditor;
// Build Web avec les noms de fonctions embarqués : le profileur du navigateur affiche alors les méthodes C#.
// Le build normal (GabianBuild.BuildWeb) les remet toujours à Off.
public static class GabianProfileBuild {
 public static void BuildWeb(){GabianBuild.ProfileSymbols=true;try{GabianBuild.BuildWeb();}finally{GabianBuild.ProfileSymbols=false;PlayerSettings.WebGL.debugSymbolMode=WebGLDebugSymbolMode.Off;AssetDatabase.SaveAssets();}}
}
