using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEditor;using UnityEngine;using GabianStyle;
public static class HarborBaker {
 const string Folder="Assets/Gabian/Models/Harbor";
 [Serializable]class Materials {public Item[] materials;}
 [Serializable]class Item {public string name,texture,normal;public float[] color;}
 static Bounds BoundsOf(GameObject go){var r=go.GetComponentsInChildren<Renderer>();var b=r[0].bounds;foreach(var x in r.Skip(1))b.Encapsulate(x.bounds);return b;}
 public static string Bake(){var specs=new[]{
  ("bateau-riva-boat","Riva",10.6f,.65f,false),("boat-03b","Grand trois-mâts",78f,3.4f,true),("boat-4d","Voilier traditionnel",14f,1.1f,false),("boat-a","Voilier de plaisance",8f,.75f,false),("boat-fishing","Chalutier",24f,2.2f,false),("boat","Pointu à cabine",8f,.65f,false),("fishing-boat","Bateau de pêche",15f,1.2f,false),("rowing-boat","Barque à rames",4.5f,.2f,false),("titanic","Titanic",269f,9.8f,true),("tow-boat","Remorqueur",22f,2f,false),("type-054a-class-frigate","Frégate Type 054A",135f,4.5f,true),("viking-drakkar-long-boat-low-poly","Drakkar",24f,1.2f,false)
 };var models=new List<HarborModel>();var report=new List<object>();
 foreach(var spec in specs){string path=Folder+"/"+spec.Item1;var data=JsonUtility.FromJson<Materials>(File.ReadAllText(path+"/materials.json"));var mats=new Dictionary<string,Material>();
  foreach(var item in data.materials){string mp=path+"/"+item.name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(mp);if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,mp);}mat.color=new Color(item.color[0],item.color[1],item.color[2],1);mat.SetFloat("_Smoothness",.22f);mat.SetFloat("_Cull",0);mat.enableInstancing=true;if(!string.IsNullOrEmpty(item.texture))mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path+"/"+item.texture);if(!string.IsNullOrEmpty(item.normal)){var tp=path+"/"+item.normal;var ti=(TextureImporter)AssetImporter.GetAtPath(tp);ti.textureType=TextureImporterType.NormalMap;ti.SaveAndReimport();mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(tp));mat.EnableKeyword("_NORMALMAP");}mats[item.name]=mat;EditorUtility.SetDirty(mat);}
  var root=new GameObject(spec.Item2);var groups=new List<LOD>();Bounds nearBounds=default;
  try{for(int level=0;level<2;level++){string fbx=path+"/"+(level==0?"Boat":"BoatFar")+".fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(fbx);importer.importCameras=false;importer.importLights=false;importer.importAnimation=false;importer.SaveAndReimport();var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbx),root.transform);model.name=level==0?"Proche":"Horizon";
    foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>()){renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>mats.TryGetValue(m.name.Split('.')[0],out var replacement)?replacement:m).ToArray();renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;}
    var b=BoundsOf(model);if(b.size.x>b.size.z){model.transform.localRotation=Quaternion.Euler(0,90,0);b=BoundsOf(model);}if(spec.Item1=="type-054a-class-frigate"){model.transform.Rotate(0,180,0,Space.Self);b=BoundsOf(model);}model.transform.localScale*=spec.Item3/b.size.z;b=BoundsOf(model);model.transform.localPosition-=new Vector3(b.center.x,b.min.y+spec.Item4,b.center.z);b=BoundsOf(model);if(level==0)nearBounds=b;
    groups.Add(new LOD(level==0?.018f:.001f,model.GetComponentsInChildren<Renderer>()));
   }
   if(spec.Item1=="type-054a-class-frigate")new GameObject("ProueAlignée").transform.SetParent(root.transform,false);var lod=root.AddComponent<LODGroup>();lod.fadeMode=LODFadeMode.CrossFade;lod.animateCrossFading=true;lod.SetLODs(groups.ToArray());lod.RecalculateBounds();
   // Approximate hull contact, measured renderer length/width; no giant invisible box around masts.
   var collider=root.AddComponent<BoxCollider>();collider.center=new Vector3(0,Mathf.Min(nearBounds.size.y,Mathf.Max(1,spec.Item3*.045f))*.5f,0);collider.size=new Vector3(Mathf.Min(nearBounds.size.x*.88f,spec.Item3*.25f),Mathf.Min(nearBounds.size.y,Mathf.Max(1,spec.Item3*.045f)),nearBounds.size.z*.94f);
   var obstacle=root.AddComponent<FlightObstacle>();obstacle.visual=root.transform.Find("Proche").GetComponentInChildren<Renderer>();obstacle.label=spec.Item2;
   var prefab=PrefabUtility.SaveAsPrefabAsset(root,path+"/Boat.prefab");models.Add(new HarborModel{id=spec.Item1,label=spec.Item2,prefab=prefab,length=nearBounds.size.z,width=nearBounds.size.x,draft=spec.Item4,large=spec.Item5});report.Add(new{id=spec.Item1,size=nearBounds.size.ToString("F2"),length=nearBounds.size.z,width=nearBounds.size.x});
  }finally{UnityEngine.Object.DestroyImmediate(root);}
 }
 var sloop=AssetDatabase.LoadAssetAtPath<GameObject>(HistoricSloopBaker.PrefabPath);models.Add(new HarborModel{id="historic-sloop",label="Voilier ancien",prefab=sloop,length=6,width=2.5f,draft=.35f});
 var catalog=AssetDatabase.LoadAssetAtPath<HarborCatalog>(Folder+"/HarborCatalog.asset");if(!catalog){catalog=ScriptableObject.CreateInstance<HarborCatalog>();AssetDatabase.CreateAsset(catalog,Folder+"/HarborCatalog.asset");}catalog.models=models.ToArray();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();var json=Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented);File.WriteAllText("ExternalModels/Harbor/unity-bounds.json",json);return json;
 }
}
