using System;using System.Linq;using UnityEngine;using UnityEditor;
// Goéland animé : « Seagull » de Dayvable (Sketchfab, CC BY 4.0), voir Models/Goeland/LICENCE.txt.
public static class GoelandBaker {
 public const string Folder="Assets/Gabian/Models/Goeland";
 // Envergure du goéland de jeu en plané, à l'échelle 1 du prefab (GabianGame applique ensuite 1,65).
 const float Wingspan=2.9f;
 public static string Bake(){
  string path=Folder+"/Goeland.fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(path);
  importer.animationType=ModelImporterAnimationType.Legacy;importer.importAnimation=true;importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.importBlendShapes=false;importer.importCameras=false;importer.importLights=false;
  var take=importer.defaultClipAnimations.First();float start=take.firstFrame;
  // Dans la prise source : battement en boucle sur 29 images, pose de plané tenue ensuite.
  importer.clipAnimations=new[]{Clip(take,"Battement",start,start+29,true),Clip(take,"Plane",start+98,start+99,false)};
  importer.SaveAndReimport();
  var texture=(TextureImporter)AssetImporter.GetAtPath(Folder+"/GoelandCouleur.png");texture.maxTextureSize=1024;texture.SaveAndReimport();
  string materialPath=Folder+"/Goeland.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
  if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,materialPath);}
  material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/GoelandCouleur.png"));material.color=Color.white;material.SetFloat("_Smoothness",.18f);material.SetFloat("_Metallic",0);material.SetFloat("_Cull",0);material.doubleSidedGI=true;EditorUtility.SetDirty(material);
  var root=new GameObject("Goéland animé");
  try{
   var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));model.name="Modèle";model.transform.SetParent(root.transform,false);
   var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();skin.sharedMaterial=material;skin.updateWhenOffscreen=true;skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
   var animation=model.GetComponent<Animation>();if(!animation)animation=model.AddComponent<Animation>();animation.playAutomatically=false;animation.cullingType=AnimationCullingType.AlwaysAnimate;
   var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
   foreach(var clip in clips)animation.AddClip(clip,clip.name);animation.clip=clips.First(c=>c.name=="Plane");
   // Bec vers +Z, dos vers +Y, centré sur le corps, envergure normalisée sur la pose de plané.
   animation.clip.SampleAnimation(model,0);
   var bones=skin.bones;Transform head=bones.First(b=>b.name.Contains("Head")),tail=bones.First(b=>b.name.Contains("Tail")),left=bones.First(b=>b.name.Contains("L-Wing-4")),right=bones.First(b=>b.name.Contains("R-Wing-4")),back=bones.First(b=>b.name.Contains("Back-2"));
   var forward=(head.position-tail.position).normalized;var side=(right.position-left.position).normalized;var up=Vector3.Cross(forward,side).normalized;if(Vector3.Dot(up,back.up)<0&&Vector3.Dot(up,Vector3.up)<0)up=-up;
   model.transform.rotation=Quaternion.Inverse(Quaternion.LookRotation(forward,up))*model.transform.rotation;
   var baked=new Mesh();skin.BakeMesh(baked,true);var bounds=new Bounds();bool first=true;foreach(var v in baked.vertices){var p=skin.transform.TransformPoint(v);if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);}UnityEngine.Object.DestroyImmediate(baked);
   float scale=Wingspan/bounds.size.x;model.transform.localScale*=scale;model.transform.position-=bounds.center*scale;
   PrefabUtility.SaveAsPrefabAsset(root,"Assets/Gabian/Resources/Goeland.prefab");AssetDatabase.SaveAssets();
   return "Goéland : "+skin.sharedMesh.triangles.Length/3+" triangles, clips "+string.Join(", ",clips.Select(c=>c.name+" "+c.length.ToString("0.00")+" s"))+", prise "+take.firstFrame+"–"+take.lastFrame+", dimensions sources "+bounds.size+", échelle "+scale.ToString("0.000")+", avant "+forward+", haut "+up;
  }finally{UnityEngine.Object.DestroyImmediate(root);}
 }
 static ModelImporterClipAnimation Clip(ModelImporterClipAnimation take,string name,float first,float last,bool loop)=>new ModelImporterClipAnimation{name=name,takeName=take.takeName,firstFrame=first,lastFrame=last,loopTime=loop,loop=loop,wrapMode=loop?WrapMode.Loop:WrapMode.ClampForever};
}
