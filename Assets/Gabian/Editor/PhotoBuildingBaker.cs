using System.Collections.Generic;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using Newtonsoft.Json.Linq;
// Importe les bâtiments reconstruits d'après photo (vieux-port-3d/scripts/exporter_gabian.py).
public static class PhotoBuildingBaker {
 public const string Folder="Assets/Gabian/Models/VieuxPort",Output="Assets/Gabian/Resources/PhotoBuildings";
 public static string Bake(string name){
  var data=JObject.Parse(File.ReadAllText(Folder+"/"+name+".json"));if(!AssetDatabase.IsValidFolder(Output))AssetDatabase.CreateFolder("Assets/Gabian/Resources","PhotoBuildings");
  string meshPath=Folder+"/"+name+".asset";AssetDatabase.DeleteAsset(meshPath);var root=new GameObject(name);int triangles=0;
  try{
   var building=root.AddComponent<GabianStyle.PhotoBuilding>();building.address=(string)data["adresse"];var anchor=data["ancre_jeu"].ToObject<float[]>();building.anchor=new Vector2(anchor[0],anchor[1]);
   building.sol=(float?)data["sol"]??0;building.marge=(float?)data["marge"]??1.5f;building.footprint=data["emprise_jeu"].Select(p=>new Vector2((float)p[0],(float)p[1])).ToArray();
   Mesh first=null;
   foreach(var group in data["parties"].GroupBy(p=>(string)p["materiau"])){
    var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();var colors=new List<Color>();bool colored=group.Any(pt=>pt["couleurs"]!=null);
    foreach(var part in group){int start=vertices.Count;var v=part["sommets"].ToObject<float[]>();var t=part["uv"].ToObject<float[]>();for(int i=0;i<v.Length;i+=3)vertices.Add(new Vector3(v[i],v[i+1],v[i+2]));for(int i=0;i<t.Length;i+=2)uv.Add(new Vector2(t[i],t[i+1]));if(colored){var c=part["couleurs"]?.ToObject<float[]>();int nv=v.Length/3;for(int i=0;i<nv;i++)colors.Add(c!=null&&3*i+2<c.Length?new Color(c[3*i],c[3*i+1],c[3*i+2]):Color.white);}indices.AddRange(part["triangles"].ToObject<int[]>().Select(i=>i+start));}
    var mesh=new Mesh{name=group.Key,indexFormat=vertices.Count>65000?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);if(colored)mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();triangles+=indices.Count/3;
    if(first==null){AssetDatabase.CreateAsset(mesh,meshPath);first=mesh;}else AssetDatabase.AddObjectToAsset(mesh,first);
    var sample=group.First();string materialPath=Folder+"/"+name+" — "+group.Key.Replace('/','-')+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
    if(!material){material=new Material(Shader.Find("Gabian/PhotoFacade"));AssetDatabase.CreateAsset(material,materialPath);}
    material.shader=Shader.Find(colored?"Gabian/KitFacade":"Gabian/PhotoFacade");   // éclairage cohérent avec les façades générées (Gabian/MarseilleFacade)
    var special=(string)sample["shader"];if(!string.IsNullOrEmpty(special)&&special!="URP/Lit-decoupe"){material.shader=Shader.Find(special);var zone=sample["zone"]?.ToObject<float[]>();if(zone!=null)material.SetVector("_Zone",new Vector4(zone[0],zone[1],zone[2],zone[3]));}   // ex. miroir de l'ombrière
    var color=sample["couleur"].ToObject<float[]>();string texture=(string)sample["texture"];
    if(texture!=""){var importer=(TextureImporter)AssetImporter.GetAtPath(Folder+"/"+texture);importer.maxTextureSize=2048;importer.anisoLevel=8;importer.wrapMode=TextureWrapMode.Clamp;importer.sRGBTexture=true;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/"+texture));material.color=Color.white;}
    else material.color=colored?Color.white:new Color(color[0],color[1],color[2]).gamma;
    material.SetFloat("_Smoothness",(float?)sample["lissage"]??.12f);material.SetFloat("_Metallic",0);material.SetFloat("_Cull",0);material.doubleSidedGI=true;
    if(texture!=""&&(bool?)sample["repeter"]==true){var importer=(TextureImporter)AssetImporter.GetAtPath(Folder+"/"+texture);importer.wrapMode=TextureWrapMode.Repeat;importer.SaveAndReimport();}
    // Propriétés supplémentaires : texte = texture du dossier, tableau de 4 = vecteur, nombre = flottant, tableau de 3 = couleur sRVB.
    if(sample["proprietes"] is JObject props)foreach(var kv in props){var v=kv.Value;if(v.Type==JTokenType.String){string t=Folder+"/"+(string)v;var imp=(TextureImporter)AssetImporter.GetAtPath(t);if(imp){imp.wrapMode=TextureWrapMode.Repeat;imp.maxTextureSize=2048;imp.SaveAndReimport();}material.SetTexture(kv.Key,AssetDatabase.LoadAssetAtPath<Texture2D>(t));}else if(v.Type==JTokenType.Array&&v.Count()==4){var f=v.ToObject<float[]>();material.SetVector(kv.Key,new Vector4(f[0],f[1],f[2],f[3]));}else if(v.Type==JTokenType.Array&&v.Count()==3){var f=v.ToObject<float[]>();material.SetColor(kv.Key,new Color(f[0],f[1],f[2]));}else material.SetFloat(kv.Key,(float)v);}
    // Découpe (résille du MuCEM) : URP/Lit à seuil alpha, ombres découpées comprises.
    if(special=="URP/Lit-decoupe"){material.shader=Shader.Find("Universal Render Pipeline/Lit");material.SetFloat("_AlphaClip",1);material.SetFloat("_Cutoff",.5f);material.EnableKeyword("_ALPHATEST_ON");material.SetFloat("_Cull",0);material.SetFloat("_Smoothness",.08f);var col=sample["couleur"].ToObject<float[]>();material.SetColor("_BaseColor",new Color(col[0],col[1],col[2]));material.renderQueue=2450;}
    EditorUtility.SetDirty(material);
    var child=new GameObject(group.Key,typeof(MeshFilter),typeof(MeshRenderer));child.transform.SetParent(root.transform,false);child.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=child.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;renderer.receiveShadows=true;
   }
   AssetDatabase.SaveAssets();PrefabUtility.SaveAsPrefabAsset(root,Output+"/"+name+".prefab");AssetDatabase.SaveAssets();GabianStyle.PhotoBuildings.Reload();
   return name+" : "+triangles+" triangles, ancre "+building.anchor+", emprise "+building.footprint.Length+" points";
  }finally{Object.DestroyImmediate(root);}
 }
}
