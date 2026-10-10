using UnityEngine;using UnityEditor;using System.IO;using System.Collections.Generic;
public static class InspectSloop {
 [System.Serializable] public class Part{public string name;public float[] xyz;public int[] triangles;}
 [System.Serializable] public class Parts{public List<Part> parts=new List<Part>();}
 public static object Run(){var importer=(ModelImporter)AssetImporter.GetAtPath("Assets/Gabian/Models/HistoricSloop/LowPolySloop.fbx");importer.isReadable=true;importer.SaveAndReimport();var go=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(importer.assetPath));var result=new Parts();foreach(var f in go.GetComponentsInChildren<MeshFilter>()){var v=f.sharedMesh.vertices;var xyz=new float[v.Length*3];for(int i=0;i<v.Length;i++){var p=f.transform.TransformPoint(v[i]);xyz[i*3]=p.x;xyz[i*3+1]=p.y;xyz[i*3+2]=p.z;}result.parts.Add(new Part{name=f.name,xyz=xyz,triangles=f.sharedMesh.triangles});}Object.DestroyImmediate(go);File.WriteAllText("ExternalModels/HistoricSloop/mesh-inspection.json",Newtonsoft.Json.JsonConvert.SerializeObject(result));return "inspected";}
}
