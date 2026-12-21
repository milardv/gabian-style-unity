using System.Collections.Generic;
using System.IO;
using System.Linq;
using GabianStyle;
using NUnit.Framework;
using UnityEngine;
public class MajorTunnelTests {
 [Test]public void ActualMajorApproachesHaveMatchingVisibleFloorAndNoCrosswiseWall(){
  string dir=Path.Combine(Application.dataPath,"../ExternalData/Marseille");var manifest=JsonUtility.FromJson<WorldManifest>(File.ReadAllText(Path.Combine(dir,"manifest.json")));var sector=manifest.tiles.First(t=>t.id=="16872-12002");
  var root=new GameObject("Major tunnel regression");var chunk=new MarseilleWorld.Chunk{root=root,sector=sector,detailed=true};
  using(var r=new BinaryReader(File.OpenRead(Path.Combine(dir,sector.id+"-near.bin")))){chunk.size=r.ReadInt32();for(int i=0;i<4;i++)r.ReadSingle();chunk.ground=new float[chunk.size*chunk.size];for(int i=0;i<chunk.ground.Length;i++)chunk.ground[i]=r.ReadSingle();}
  var data=JsonUtility.FromJson<RoadSurfaceData>(File.ReadAllText(Path.Combine(dir,sector.id+"-roads.json")));
  try{CityRoadSurface.Build(chunk,data);var world=root.AddComponent<MarseilleWorld>();var terrain=(Mesh)typeof(MarseilleWorld).GetMethod("TerrainMesh",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(world,new object[]{chunk});chunk.meshes.Add(terrain);var ground=new GameObject("Sol IGN",typeof(MeshFilter),typeof(MeshRenderer));ground.transform.SetParent(root.transform);ground.GetComponent<MeshFilter>().sharedMesh=terrain;FlightCollision.AddMeshes(root,"tunnel");Physics.SyncTransforms();int checkedPoints=0;
   foreach(var p in data.pieces.Where(p=>p.entrance)){
    var direction=new Vector3(p.bx-p.ax,0,p.az-p.bz).normalized;if(direction.sqrMagnitude<.5f)continue;var rotation=Quaternion.LookRotation(direction);
    foreach(float offset in new[]{-3f,0,3f}){float x=(p.ax+p.bx)*.5f+(p.nax+p.nbx)*.5f*offset,z=(p.az+p.bz)*.5f+(p.naz+p.nbz)*.5f*offset;
     if(x<sector.w+3||x>sector.e-3||z<sector.n+3||z>sector.s-3)continue;
     float reference=(p.ay+p.by)*.5f+.1f;Assert.IsTrue(chunk.roads.TryLevel(x,z,reference,out float floor,out _),p.id);
     var from=new Vector3(x,floor+.1f,-z);Assert.IsTrue(Physics.Raycast(from+Vector3.up,Vector3.down,out var hit,2),p.id+" no floor");Assert.That(hit.point.y,Is.EqualTo(floor).Within(.02),p.id+" floor mismatch");
     Assert.IsFalse(SceneryCollision.Box(from,from+direction*.25f,new Vector3(0,.65f,0),new Vector3(.85f,.5f,1.8f),rotation,null,out _),p.id+" crosswise wall at "+from);checkedPoints++;
    }
   }Assert.Greater(checkedPoints,100);
  }finally{Object.DestroyImmediate(root);foreach(var mesh in chunk.meshes)Object.DestroyImmediate(mesh);foreach(var material in chunk.materials)Object.DestroyImmediate(material);}
 }
}
