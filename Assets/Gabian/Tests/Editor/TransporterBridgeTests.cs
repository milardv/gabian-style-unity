using System.Collections.Generic;
using System.Reflection;
using GabianStyle;
using NUnit.Framework;
using UnityEngine;

public class TransporterBridgeTests {
 GameObject root,owner;
 GabianGame game;TransporterBridge bridge;FootController person;MarseilleWorld world;
 [SetUp]public void Setup(){
  root=new GameObject("Transporter regression");owner=new GameObject("Inactive game owner");owner.SetActive(false);game=owner.AddComponent<GabianGame>();game.vehicle="human";game.started=true;game.paused=false;
  world=root.AddComponent<MarseilleWorld>();world.manifest=new WorldManifest{bounds=new[]{-2000f,-2000f,2000f,2000f},water=new GeoRing{points=new[]{new GeoPoint{x=-2000,z=-2000},new GeoPoint{x=2000,z=-2000},new GeoPoint{x=2000,z=2000},new GeoPoint{x=-2000,z=2000}}},polygons=new GeoPolygon[0]};
  var chunks=(Dictionary<string,MarseilleWorld.Chunk>)typeof(MarseilleWorld).GetField("chunks",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(world);chunks.Add("sea",new MarseilleWorld.Chunk{size=2,ground=new float[4],surface=new float[4],sector=new Sector{w=-2000,e=2000,n=-2000,s=2000}});
  var human=new GameObject("Passenger");human.transform.SetParent(root.transform);var body=human.AddComponent<CharacterController>();body.height=1.8f;body.center=Vector3.up*.9f;body.radius=.26f;body.stepOffset=.3f;body.minMoveDistance=0;human.AddComponent<TierRider>();human.AddComponent<VespaRider>();person=human.AddComponent<FootController>();person.body=body;person.animations=human.AddComponent<Animation>();game.foot=person;game.world=world;
  bridge=new GameObject("Bridge").AddComponent<TransporterBridge>();bridge.transform.SetParent(root.transform);bridge.Initialize(game);game.transporter=bridge;Physics.SyncTransforms();
 }
 void Spawn(Vector3 local){var p=bridge.transform.TransformPoint(local);person.Spawn(p.x,-p.z,p.y,bridge.transform.eulerAngles.y*Mathf.Deg2Rad);Physics.SyncTransforms();}
 [TearDown]public void Cleanup(){if(root)Object.DestroyImmediate(root);if(owner)Object.DestroyImmediate(owner);}
 [Test]public void ElevatorCarriesPassengerAndReleasesAtWalkableUpperLanding(){Spawn(new Vector3(-8,TransporterBridge.Quay+.06f,-3));Assert.IsTrue(bridge.Interact());Assert.IsTrue(person.transportLocked);for(int i=0;i<1800;i++)bridge.Step(1f/60,true);Physics.SyncTransforms();Assert.IsFalse(person.transportLocked);Assert.That(bridge.lift.localPosition.y,Is.EqualTo(TransporterBridge.Deck).Within(.01));Assert.That(bridge.transform.InverseTransformPoint(person.transform.position).y,Is.EqualTo(TransporterBridge.Deck+.06f).Within(.02));Assert.IsTrue(WalkablePier.TryHeight(person.transform.position,.6f,out _));}
 [Test]public void PedestrianCanCrossUpperPasserelleAboveWater(){Spawn(new Vector3(-3.2f,TransporterBridge.Deck+.06f,0));for(int i=0;i<5100;i++)person.Step(1,0,false,false,1f/60,world);var p=bridge.transform.InverseTransformPoint(person.transform.position);Assert.That(p.z,Is.GreaterThan(TransporterBridge.Span));Assert.That(p.y,Is.EqualTo(TransporterBridge.Deck+.06f).Within(.15));Assert.IsTrue(world.IsWater(person.transform.position.x,-person.transform.position.z));}
 [Test]public void SouthStaircaseAllowsReturningFromPasserelleToQuay(){
  Spawn(new Vector3(8.65f,TransporterBridge.Deck+.06f,TransporterBridge.Span));
  for(int i=249;i>=0;i--){float t=(i+.5f)/250,angle=(i+.5f)*Mathf.PI*20/250;var target=bridge.transform.TransformPoint(new Vector3(Mathf.Lerp(9,7.5f,t)+Mathf.Cos(angle)*1.15f,Mathf.Lerp(TransporterBridge.Quay,TransporterBridge.Deck,t)+.06f,TransporterBridge.Span+Mathf.Sin(angle)*1.15f));for(int k=0;k<80;k++){var delta=target-person.transform.position;delta.y=0;if(delta.magnitude<.1f)break;person.heading=Mathf.Atan2(delta.x,delta.z);person.Step(1,0,false,false,1f/60,world);}Assert.That(Vector2.Distance(new Vector2(person.transform.position.x,person.transform.position.z),new Vector2(target.x,target.z)),Is.LessThan(.2f),"Stair "+i);}
  for(int i=0;i<120;i++)person.Step(0,0,false,false,1f/60,world);Assert.That(bridge.transform.InverseTransformPoint(person.transform.position).y,Is.LessThan(TransporterBridge.Quay+.6f));
 }
 [TestCase(0)] [TestCase(1)]public void StaircaseReachesUpperLandingAndPasserelle(int tower){
  float z=tower*TransporterBridge.Span;
  float a=238.5f*Mathf.PI*20/250,t=238.5f/250;
  Spawn(new Vector3(Mathf.Lerp(9,7.5f,t)+Mathf.Cos(a)*1.15f,Mathf.Lerp(TransporterBridge.Quay,TransporterBridge.Deck,(239f)/250)+.06f,z+Mathf.Sin(a)*1.15f));
  for(int i=239;i<250;i++){float angle=(i+.5f)*Mathf.PI*20/250,f=(i+.5f)/250;WalkTo(new Vector3(Mathf.Lerp(9,7.5f,f)+Mathf.Cos(angle)*1.15f,TransporterBridge.Deck,z+Mathf.Sin(angle)*1.15f));}
  for(int i=0;i<=8;i++){float angle=i*Mathf.PI/16;WalkTo(new Vector3(7.5f+Mathf.Cos(angle)*1.15f,TransporterBridge.Deck,z+Mathf.Sin(angle)*1.15f));}
  WalkTo(new Vector3(7.5f,TransporterBridge.Deck,z+2.8f));
  WalkTo(new Vector3(7.5f,TransporterBridge.Deck,z+5));
  WalkTo(new Vector3(3.2f,TransporterBridge.Deck,z+5));
  WalkTo(new Vector3(3.2f,TransporterBridge.Deck,z+7));
  Assert.That(bridge.transform.InverseTransformPoint(person.transform.position).y,Is.EqualTo(TransporterBridge.Deck+.06f).Within(.15));
 }
 void WalkTo(Vector3 local){var target=bridge.transform.TransformPoint(local);for(int i=0;i<220;i++){var delta=target-person.transform.position;delta.y=0;if(delta.magnitude<.08f)break;person.heading=Mathf.Atan2(delta.x,delta.z);person.Step(1,0,false,false,1f/60,world);}var p=bridge.transform.InverseTransformPoint(person.transform.position);Assert.That(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(local.x,local.z)),Is.LessThan(.15f),"Walk to "+local+" from "+p);}
 [Test]public void NacelleCarriesPassengerAcrossInNinetySeconds(){Spawn(new Vector3(0,TransporterBridge.Quay+.06f,0));Assert.IsTrue(bridge.OnGondola(person));Assert.IsTrue(bridge.Interact());for(int i=0;i<5465;i++){bridge.Step(1f/60,true);Physics.SyncTransforms();}Assert.IsFalse(bridge.ferryMoving);Assert.That(bridge.gondola.localPosition.z,Is.EqualTo(TransporterBridge.Span).Within(.01));Assert.That(bridge.transform.InverseTransformPoint(person.transform.position).z,Is.EqualTo(TransporterBridge.Span).Within(.1));}
}
