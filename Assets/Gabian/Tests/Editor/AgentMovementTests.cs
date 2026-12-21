using System.Collections;
using System.Reflection;
using GabianStyle;
using NUnit.Framework;
using UnityEngine;

public class AgentMovementTests {
 GameObject owner,manager,prefab;GabianAgents agents;IDictionary residents;object resident;
 [SetUp]public void Setup(){
  owner=new GameObject("Inactive agent owner");owner.SetActive(false);var game=owner.AddComponent<GabianGame>();
  prefab=new GameObject("Inactive pedestrian fixture");prefab.SetActive(false);var prefabFoot=prefab.AddComponent<FootController>();prefabFoot.body=prefab.AddComponent<CharacterController>();prefabFoot.animations=prefab.AddComponent<Animation>();prefab.AddComponent<TierRider>();prefab.AddComponent<VespaRider>();game.humanPrefab=prefab;
  manager=new GameObject("Agent regression");agents=manager.AddComponent<GabianAgents>();agents.game=game;
  agents.Configure("{\"agents\":[{\"id\":\"a\",\"name\":\"Promeneur\"}]}");
  residents=(IDictionary)typeof(GabianAgents).GetField("residents",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(agents);resident=residents["a"];
 }
 object Get(string field)=>resident.GetType().GetField(field).GetValue(resident);
 void Set(string field,object value)=>resident.GetType().GetField(field).SetValue(resident,value);
 void Apply(int seq,string action,string target="")=>agents.Apply("{\"actions\":[{\"seq\":"+seq+",\"id\":\"a\",\"action\":\""+action+"\",\"target\":\""+target+"\",\"intention\":\"Essai\"}]}");
 [TearDown]public void Cleanup(){var foot=(FootController)Get("foot");residents.Clear();Object.DestroyImmediate(foot.gameObject);Object.DestroyImmediate(manager);Object.DestroyImmediate(prefab);Object.DestroyImmediate(owner);}
 [Test]public void SpeechPreservesTheCurrentWalkAndItsPath(){
  Set("mode","move");Set("target","quai");var corners=new[]{Vector3.zero,Vector3.forward*8};Set("corners",corners);
  Apply(1,"speak","other");Assert.That(Get("mode"),Is.EqualTo("move"));Assert.That(Get("target"),Is.EqualTo("quai"));Assert.That(Get("corners"),Is.SameAs(corners));
 }
 [Test]public void RepeatedDestinationDoesNotRestartTheWalk(){
  Set("mode","move");Set("target","quai");var corners=new[]{Vector3.zero,Vector3.forward*8};Set("corners",corners);Set("corner",1);
  Apply(1,"move","quai");Assert.That(Get("corners"),Is.SameAs(corners));Assert.That(Get("corner"),Is.EqualTo(1));
 }
 [Test]public void ExplicitWaitAndStopStillHaltExploration(){
  Apply(1,"wait");Assert.That(Get("mode"),Is.EqualTo("wait"));Apply(2,"explore");Assert.That(Get("mode"),Is.EqualTo("explore"));Apply(3,"stop");Assert.That(Get("mode"),Is.EqualTo("wait"));Assert.That(Get("stopped"),Is.True);
 }
 [Test]public void ALocalSequenceRunsWithoutAnotherModelCommandAndStopClearsIt(){
  agents.Apply("{\"actions\":[{\"seq\":1,\"id\":\"a\",\"action\":\"plan\",\"orders\":[{\"action\":\"run\",\"target\":\"\",\"seconds\":10},{\"action\":\"jump\",\"seconds\":2}]}]}");
  Assert.That(Get("mode"),Is.EqualTo("explore"));Assert.That(((ICollection)Get("orders")).Count,Is.EqualTo(1));Assert.That(((GabianAgents.Order)Get("order")).action,Is.EqualTo("run"));
  Apply(2,"cancel");Assert.That(Get("mode"),Is.EqualTo("wait"));Assert.That(Get("order"),Is.Null);Assert.That(((ICollection)Get("orders")).Count,Is.EqualTo(0));
 }
 [Test]public void ACarHasOneDriverAndEmergencyStopClearsItsPower(){
  var vehicle=new GameObject("Car fixture");var car=vehicle.AddComponent<CarVehicle>();car.deck=vehicle.transform;
  try{var enter=typeof(GabianAgents).GetMethod("EnterVehicle",BindingFlags.NonPublic|BindingFlags.Instance);Assert.That(enter.Invoke(agents,new object[]{resident,car}),Is.True);Assert.That(AgentVehicleOccupant.IsOccupied(car),Is.True);Assert.That(System.Linq.Enumerable.Contains(agents.game.OwnedCars,car),Is.True);Assert.That(enter.Invoke(agents,new object[]{resident,car}),Is.False);var state=(CarState)Get("car");state.speed=8;state.vx=4;state.throttle=1;agents.StopOne("a");Assert.That(state.speed,Is.Zero);Assert.That(state.vx,Is.Zero);Assert.That(state.throttle,Is.Zero);typeof(GabianAgents).GetMethod("ReleaseVehicle",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(agents,new[]{resident});Assert.That(AgentVehicleOccupant.IsOccupied(car),Is.False);}finally{Object.DestroyImmediate(vehicle);}
 }

}
