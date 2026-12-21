using System.Reflection;using NUnit.Framework;using UnityEngine;
namespace GabianStyle.Tests {
public class GraffitiTests {
 GameObject painterObject,wall,blocker;GraffitiPainter painter;GameObject[] before;
 [SetUp]public void Setup(){before=Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);painterObject=new GameObject("Spray regression");painter=painterObject.AddComponent<GraffitiPainter>();painter.paintMaterial=new Material(Shader.Find("Gabian/Graffiti"));typeof(GraffitiPainter).GetField("saveAt",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(painter,float.PositiveInfinity);wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=new Vector3(300,1,3);wall.transform.localScale=new Vector3(4,3,.1f);Physics.SyncTransforms();}
 [TearDown]public void Cleanup(){Object.DestroyImmediate(painter.paintMaterial);Object.DestroyImmediate(painterObject);Object.DestroyImmediate(wall);if(blocker)Object.DestroyImmediate(blocker);foreach(var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))if(go.name=="Graffiti"&&System.Array.IndexOf(before,go)<0)Object.DestroyImmediate(go);}
 [Test]public void OwnBodyDoesNotHideWall(){var body=new GameObject("Own body");body.transform.SetParent(painterObject.transform);var collider=body.AddComponent<BoxCollider>();body.transform.position=new Vector3(300,1,1);Physics.SyncTransforms();int count=painter.count;Assert.IsTrue(painter.Spray(new Vector3(300,1,0),Vector3.forward));Assert.AreEqual(count+1,painter.count);}
 [Test]public void SprayCannotCrossOtherObstacle(){blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.transform.position=new Vector3(300,1,1);Physics.SyncTransforms();Assert.IsTrue(painter.Spray(new Vector3(300,1,0),Vector3.forward));var marks=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);Assert.IsTrue(System.Array.Exists(marks,r=>r.name=="Graffiti"&&r.transform.position.z<1));}
 [Test]public void DistantWallCannotBePainted(){Assert.IsFalse(painter.Spray(new Vector3(300,1,-3),Vector3.forward));}
}
}
