using GabianStyle;
using NUnit.Framework;
using UnityEngine;
public class AutomaticTunnelGateTests {
 GameObject root;AutomaticTunnelGate gate;
 [SetUp]public void Setup(){root=new GameObject("Toll test");gate=root.AddComponent<AutomaticTunnelGate>();gate.blocker=root.AddComponent<BoxCollider>();gate.left=new GameObject("Left").transform;gate.left.SetParent(root.transform);gate.right=new GameObject("Right").transform;gate.right.SetParent(root.transform);gate.Advance(false,0);}
 [TearDown]public void Cleanup()=>Object.DestroyImmediate(root);
 [Test]public void OpensFromEitherDirectionBeforeVehicleReachesArm(){foreach(float side in new[]{-1f,1f}){Assert.IsTrue(gate.Detects(new Vector3(0,1,side*50),30));gate.Advance(true,.01f);Assert.IsFalse(gate.blocker.enabled);gate.Advance(true,1);Assert.AreEqual(1,gate.OpenFraction);Assert.IsFalse(gate.left.gameObject.activeSelf);Assert.IsFalse(gate.right.gameObject.activeSelf);}}
 [Test]public void CannotCloseOnStoppedVehicleAndWaitsAfterItLeaves(){for(int i=0;i<100;i++)gate.Advance(true,.1f);Assert.AreEqual(1,gate.OpenFraction);gate.Advance(false,3);Assert.IsFalse(gate.blocker.enabled);gate.Advance(false,1.1f);Assert.IsTrue(gate.blocker.enabled);}
 [Test]public void SurfaceTrafficAboveTunnelDoesNotOpenGate(){Assert.IsFalse(gate.Detects(new Vector3(0,8,0),20));Assert.IsTrue(gate.Detects(new Vector3(0,3,0),12));Assert.IsFalse(gate.Detects(new Vector3(20,1,0),20));}
 [Test]public void RetractingArmsStayBelowCeilingAndOutOfCentreWhenOpen(){gate.Advance(true,.3f);Assert.Less(gate.left.position.y+gate.left.localScale.y*.5f,5.4f);Assert.Less(gate.left.position.x+gate.left.localScale.x*.5f,-1);Assert.Greater(gate.right.position.x-gate.right.localScale.x*.5f,1);}
}
