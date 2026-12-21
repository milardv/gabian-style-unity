using GabianStyle;using NUnit.Framework;using UnityEngine;
public class SceneryCollisionEscapeTests {
 GameObject wall,vehicle;
 [SetUp]public void SetUp(){wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=new Vector3(0,1,1);wall.transform.localScale=new Vector3(3,2,1);vehicle=new GameObject("Vehicle collision probe");Physics.SyncTransforms();}
 [TearDown]public void TearDown(){Object.DestroyImmediate(wall);Object.DestroyImmediate(vehicle);}
 [Test]public void AllowsVehicleToReverseOutOfOverlappingScenery(){var rotation=Quaternion.identity;var center=new Vector3(0,.5f,.45f);var half=new Vector3(.6f,.5f,.8f);var args=new object[]{wall.GetComponent<Collider>(),center,half,rotation,null,null};var penetrate=typeof(SceneryCollision).GetMethod("Penetration",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);var overlapped=penetrate.Invoke(null,args);Assert.IsFalse(SceneryCollision.Box(Vector3.zero,new Vector3(0,0,-.2f),center,half,rotation,vehicle.transform,out _),$"overlap={overlapped} normal={args[4]} depth={args[5]}");}
 [Test]public void StillBlocksVehicleMovingDeeperIntoOverlappingScenery(){var rotation=Quaternion.identity;var center=new Vector3(0,.5f,.45f);var half=new Vector3(.6f,.5f,.8f);Assert.IsTrue(SceneryCollision.Box(Vector3.zero,new Vector3(0,0,.2f),center,half,rotation,vehicle.transform,out _));}
 [Test]public void ReversingOutUsesContactNormalNotTheCentreOfABatchedMesh(){
  var distant=GameObject.CreatePrimitive(PrimitiveType.Cube);distant.transform.position=new Vector3(0,1,-100);distant.transform.localScale=new Vector3(3,2,1);
  var combined=new Mesh();combined.CombineMeshes(new[]{new CombineInstance{mesh=wall.GetComponent<MeshFilter>().sharedMesh,transform=wall.transform.localToWorldMatrix},new CombineInstance{mesh=distant.GetComponent<MeshFilter>().sharedMesh,transform=distant.transform.localToWorldMatrix}});
  Object.DestroyImmediate(wall.GetComponent<BoxCollider>());wall.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);wall.transform.localScale=Vector3.one;wall.AddComponent<MeshCollider>().sharedMesh=combined;Object.DestroyImmediate(distant);Physics.SyncTransforms();
  try{Assert.IsFalse(SceneryCollision.Box(Vector3.zero,new Vector3(0,0,-.2f),new Vector3(0,.7f,.45f),new Vector3(.6f,.6f,.8f),Quaternion.identity,vehicle.transform,out _));Assert.IsTrue(SceneryCollision.Box(Vector3.zero,new Vector3(0,0,.2f),new Vector3(0,.7f,.45f),new Vector3(.6f,.6f,.8f),Quaternion.identity,vehicle.transform,out _));}finally{Object.DestroyImmediate(combined);}
 }

}
