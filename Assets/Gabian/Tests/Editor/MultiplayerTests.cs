using System.Reflection;
using GabianStyle;
using NUnit.Framework;
using UnityEngine;
public class MultiplayerTests {
 GameObject root,owner,bird,human,cameraObject;GabianGame game;GabianMultiplayer multi;
 [SetUp]public void Setup(){owner=new GameObject("Inactive multiplayer owner");owner.SetActive(false);game=owner.AddComponent<GabianGame>();game.started=true;root=new GameObject("Remote regression");multi=root.AddComponent<GabianMultiplayer>();multi.game=game;game.world=owner.AddComponent<MarseilleWorld>();cameraObject=new GameObject("Camera");game.flightCamera=cameraObject.AddComponent<Camera>();game.flightCamera.enabled=false;bird=GameObject.CreatePrimitive(PrimitiveType.Sphere);game.bird=bird.AddComponent<GabianArt>();human=GameObject.CreatePrimitive(PrimitiveType.Capsule);human.SetActive(false);human.AddComponent<Animation>();game.humanPrefab=human;}
 [TearDown]public void Cleanup(){Object.DestroyImmediate(root);Object.DestroyImmediate(owner);Object.DestroyImmediate(bird);Object.DestroyImmediate(human);Object.DestroyImmediate(cameraObject);}
 void Receive(string vehicle,float x=3){multi.Receive(JsonUtility.ToJson(new MultiplayerPeers{players=new[]{new MultiplayerPeer{id="peer",name="Ami",state=new MultiplayerState{vehicle=vehicle,x=x,z=4,altitude=10,heading=1}}}}));typeof(GabianMultiplayer).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(multi,null);}
 [Test]public void RemotePlayerRendersAndChangesVehicleWithoutLocalCollision(){Receive("bird");Assert.That(multi.Count,Is.EqualTo(1));var player=GameObject.Find("Joueur distant peer");Assert.That(player.transform.position.x,Is.EqualTo(3).Within(.1));Assert.IsNotEmpty(player.GetComponentsInChildren<Renderer>());foreach(var c in player.GetComponentsInChildren<Collider>())Assert.IsFalse(c.enabled);Receive("human");Assert.IsNotEmpty(player.GetComponentsInChildren<Animation>());foreach(var c in player.GetComponentsInChildren<Collider>())Assert.IsFalse(c.enabled);multi.Receive("{\"players\":[]}");Assert.That(multi.Count,Is.Zero);}
 [Test]public void InvalidCoordinatesCannotSpawnRemotePlayers(){var s=new MultiplayerState{x=float.PositiveInfinity};Assert.IsFalse(s.Valid);multi.Receive("{\"players\":[{\"id\":\"peer\",\"state\":{\"x\":40000,\"z\":0,\"altitude\":10}}]}");Assert.That(multi.Count,Is.Zero);}
}
