using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace GabianStyle {
// Original meshes reconstructed from the 1906 dimensions, without archival image textures.
public sealed class TransporterGeometry {
 readonly List<Vector3> vertices=new List<Vector3>();readonly List<int> triangles=new List<int>();
 public void Box(Vector3 p,Vector3 size,Quaternion rotation){var corners=new[]{new Vector3(-1,-1,-1),new Vector3(1,-1,-1),new Vector3(1,1,-1),new Vector3(-1,1,-1),new Vector3(-1,-1,1),new Vector3(1,-1,1),new Vector3(1,1,1),new Vector3(-1,1,1)};int[] faces={0,3,2,1,4,5,6,7,0,4,7,3,1,2,6,5,3,7,6,2,0,1,5,4};for(int f=0;f<6;f++){int start=vertices.Count;for(int i=0;i<4;i++)vertices.Add(p+rotation*Vector3.Scale(corners[faces[f*4+i]],size*.5f));triangles.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});}}
 public void Box(Vector3 p,Vector3 size)=>Box(p,size,Quaternion.identity);
 public void Beam(Vector3 a,Vector3 b,float width,float depth=0){var d=b-a;Box((a+b)*.5f,new Vector3(width,depth==0?width:depth,d.magnitude),Quaternion.LookRotation(d));}
 public void Step(Vector3 center,float inside,float outside,float a,float b,float height,float thickness){int start=vertices.Count;foreach(float y in new[]{height,height-thickness})foreach(var p in new[]{new Vector2(inside,a),new Vector2(outside,a),new Vector2(outside,b),new Vector2(inside,b)})vertices.Add(center+new Vector3(Mathf.Cos(p.y)*p.x,y,Mathf.Sin(p.y)*p.x));int[] indices={0,3,1,1,3,2,4,5,7,5,6,7,0,1,4,1,5,4,1,2,5,2,6,5,2,3,6,3,7,6,3,0,7,0,4,7};foreach(int i in indices)triangles.Add(start+i);}
 public GameObject Finish(string name,Transform parent,Material material,bool solid=false,bool walkable=false){var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();go.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;if(solid){go.AddComponent<MeshCollider>().sharedMesh=mesh;var o=go.AddComponent<FlightObstacle>();o.visual=renderer;o.label="le pont transbordeur";}if(walkable)go.AddComponent<TransporterSurface>();return go;}
}
public sealed class TransporterSurface:MonoBehaviour {}
}
