using System;using System.IO;using UnityEngine;using UnityEditor;
public static class StreetLampBaker {
 public const string Folder="Assets/Gabian/Models/StreetLamp";
 public static string Bake(){
  string path=Folder+"/Lampadaire.fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.importAnimation=false;importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.SaveAndReimport();
  var root=new GameObject("Lampadaire des rues de Marseille");try{
   var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));model.transform.SetParent(root.transform,false);
   var renderers=model.GetComponentsInChildren<MeshRenderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);var original=bounds;
   bool first=true;var foot=new Bounds();var head=new Bounds();bool headFirst=true;
   foreach(var r in renderers){var f=r.GetComponent<MeshFilter>();foreach(var v in f.sharedMesh.vertices){var p=f.transform.TransformPoint(v);if(p.y<bounds.min.y+bounds.size.y*.04f){if(first){foot=new Bounds(p,Vector3.zero);first=false;}else foot.Encapsulate(p);}if(p.x>bounds.max.x-.8f&&p.y>bounds.min.y+bounds.size.y*.8f){if(headFirst){head=new Bounds(p,Vector3.zero);headFirst=false;}else head.Encapsulate(p);}}}
   if(first||headFirst)throw new Exception("Lamp base or luminaire could not be measured");
   float scale=6.5f/bounds.size.y;Vector3 basePoint=new Vector3(foot.center.x,bounds.min.y,foot.center.z);var rotation=Quaternion.Euler(0,-90,0);
   model.transform.localScale*=scale;model.transform.localRotation=rotation*model.transform.localRotation;model.transform.localPosition=rotation*((model.transform.localPosition-basePoint)*scale);
   var lamp=root.AddComponent<GabianStyle.StreetLamp>();lamp.bulb=rotation*((new Vector3(head.center.x,head.min.y+.05f,head.center.z)-basePoint)*scale);
   string matPath=Folder+"/Metal.mat";var metal=AssetDatabase.LoadAssetAtPath<Material>(matPath);if(!metal){metal=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(metal,matPath);}metal.color=new Color(.16f,.20f,.22f);metal.SetFloat("_Metallic",.55f);metal.SetFloat("_Smoothness",.35f);metal.enableInstancing=true;EditorUtility.SetDirty(metal);
   foreach(var r in renderers){var materials=new Material[r.GetComponent<MeshFilter>().sharedMesh.subMeshCount];for(int i=0;i<materials.Length;i++)materials[i]=metal;r.sharedMaterials=materials;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;}
   PrefabUtility.SaveAsPrefabAsset(root,Folder+"/Lampadaire.prefab");AssetDatabase.SaveAssets();string report="Original bounds "+original+"; height 6.5 m; measured bulb="+lamp.bulb;File.WriteAllText("ExternalModels/lampadaire-import.txt",report);return report;
  }finally{UnityEngine.Object.DestroyImmediate(root);}
 }
}
