using System.IO;using System.Linq;using UnityEditor;using UnityEngine;using Newtonsoft.Json.Linq;using GabianStyle;
// Bateaux du Vieux-Port modélisés par vieux-port-3d/scripts/navettes.py (couleurs par sommet, shader Gabian/KitFacade) :
// prefabs dans Models/Navettes et modèles ajoutés (ou remplacés) dans le catalogue du port.
public static class NavettesBaker {
 const string Folder="Assets/Gabian/Models/Navettes";
 public static string Bake(){
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  var catalog=AssetDatabase.LoadAssetAtPath<HarborCatalog>("Assets/Gabian/Models/Harbor/HarborCatalog.asset");var models=catalog.models.ToList();string bilan="";
  string matPath=Folder+"/Navettes.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(matPath);if(!material){material=new Material(Shader.Find("Gabian/KitFacade"));AssetDatabase.CreateAsset(material,matPath);}material.SetFloat("_Cull",0);material.enableInstancing=true;
  foreach(var file in Directory.GetFiles(Folder,"*.json")){
   var d=JObject.Parse(File.ReadAllText(file));string id=(string)d["id"];var v=d["sommets"].ToObject<float[]>();var c=d["couleurs"].ToObject<float[]>();
   var mesh=new Mesh{name=id};var verts=new Vector3[v.Length/3];var cols=new Color[verts.Length];for(int i=0;i<verts.Length;i++){verts[i]=new Vector3(v[3*i],v[3*i+1],v[3*i+2]);cols[i]=new Color(c[3*i],c[3*i+1],c[3*i+2]);}
   mesh.vertices=verts;mesh.colors=cols;mesh.triangles=d["triangles"].ToObject<int[]>();mesh.RecalculateNormals();mesh.RecalculateBounds();
   string meshPath=Folder+"/"+id+".asset";AssetDatabase.DeleteAsset(meshPath);AssetDatabase.CreateAsset(mesh,meshPath);
   var root=new GameObject((string)d["label"]);
   try{
    var body=new GameObject("Proche",typeof(MeshFilter),typeof(MeshRenderer));body.transform.SetParent(root.transform,false);body.GetComponent<MeshFilter>().sharedMesh=mesh;var r=body.GetComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
    float length=(float)d["longueur"],width=(float)d["largeur"],draft=(float)d["tirant"];var b=mesh.bounds;
    var collider=root.AddComponent<BoxCollider>();collider.center=new Vector3(0,Mathf.Min(b.max.y,2.5f)*.5f,0);collider.size=new Vector3(width*.9f,Mathf.Min(b.max.y,2.5f),length*.94f);
    var obstacle=root.AddComponent<FlightObstacle>();obstacle.visual=r;obstacle.label=(string)d["label"];
    var prefab=PrefabUtility.SaveAsPrefabAsset(root,Folder+"/"+id+".prefab");
    models.RemoveAll(m=>m.id==id);models.Add(new HarborModel{id=id,label=(string)d["label"],prefab=prefab,length=length,width=width,draft=draft,waterlineOffset=0,pilotSpeed=(float)d["vitesse"],large=length>20});
    bilan+=id+" "+mesh.vertexCount+" sommets ; ";
   }finally{Object.DestroyImmediate(root);}
  }
  catalog.models=models.ToArray();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();return bilan;
 }
}
