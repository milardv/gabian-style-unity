using System.Collections.Generic;
using System.Reflection;
using GabianStyle;
using NUnit.Framework;
using UnityEngine;

public class PierWalkingTests {
 GameObject root;
 MarseilleWorld world;
 FootController person;
 static GeoRing Ring(float west,float east)=>new GeoRing{points=new[]{new GeoPoint{x=west,z=-20},new GeoPoint{x=east,z=-20},new GeoPoint{x=east,z=20},new GeoPoint{x=west,z=20}}};
 void Setup(){
  root=new GameObject("Pier walking regression");world=root.AddComponent<MarseilleWorld>();
  world.manifest=new WorldManifest{bounds=new[]{-20f,-20f,20f,20f},water=Ring(-20,20),polygons=new[]{new GeoPolygon{rings=new[]{Ring(-20,0)}}}};
  const int n=41;var heights=new float[n*n];for(int j=0;j<n;j++)for(int i=0;i<n;i++)heights[j*n+i]=Mathf.Clamp(-(-20+i),0,1)*1.2f;
  var chunks=(Dictionary<string,MarseilleWorld.Chunk>)typeof(MarseilleWorld).GetField("chunks",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(world);
  chunks.Add("test",new MarseilleWorld.Chunk{size=n,ground=heights,surface=heights,sector=new Sector{w=-20,e=20,n=-20,s=20}});
  Add(new MarinePontoon{ax=4,bx=-8,width=2.2f,access=true});Add(new MarinePontoon{ax=4,bx=12,width=2.2f});
  var human=new GameObject("Pedestrian");human.transform.SetParent(root.transform);
  var animation=human.AddComponent<Animation>();var body=human.AddComponent<CharacterController>();body.height=1.8f;body.center=Vector3.up*.9f;body.radius=.26f;body.stepOffset=.3f;body.minMoveDistance=0;
  human.AddComponent<TierRider>();human.AddComponent<VespaRider>();person=human.AddComponent<FootController>();person.animations=animation;person.body=body;
  Physics.SyncTransforms();
 }
 void Add(MarinePontoon data){var go=new GameObject("Test pier");go.transform.SetParent(root.transform);var p=go.AddComponent<WalkablePier>();p.Initialize(data,null);p.Rebuild(world);}
 [TearDown]public void Cleanup(){if(root)Object.DestroyImmediate(root);}
 void MoveTo(float x){person.heading=x>person.transform.position.x?Mathf.PI/2:-Mathf.PI/2;for(int i=0;i<900&&Mathf.Abs(person.transform.position.x-x)>.1f;i++)person.Step(1,0,false,false,1f/60,world);Assert.That(person.transform.position.x,Is.EqualTo(x).Within(.15f));}
 [Test]public void CanWalkFromRoadToPierAndBackOverWater(){
  Setup();person.Spawn(-10,0,1.26f,Mathf.PI/2);MoveTo(10);
  Assert.IsTrue(world.IsWater(person.transform.position.x,0));Assert.IsTrue(WalkablePier.TryHeight(person.transform.position,.6f,out var height));Assert.That(person.transform.position.y,Is.EqualTo(height+.06f).Within(.1f));
  MoveTo(-10);Assert.IsFalse(world.IsWater(person.transform.position.x,0));
 }
 [Test]public void PierAccessDoesNotAllowWalkingOnOpenWater(){
  Setup();person.Spawn(8,0,.36f,0);
  for(int i=0;i<300;i++)person.Step(1,0,false,false,1f/60,world);
  Assert.That(Mathf.Abs(person.transform.position.z),Is.LessThanOrEqualTo(1.1f));Assert.IsTrue(WalkablePier.TryHeight(person.transform.position,.6f,out _));
 }
 [Test]public void PierSupportsColliderHeightAndJumpLanding(){
  Setup();person.Spawn(8,0,.36f,0);person.Jump();float peak=person.transform.position.y;
  for(int i=0;i<180;i++){person.Step(0,0,false,false,1f/60,world);peak=Mathf.Max(peak,person.transform.position.y);}
  Assert.That(peak,Is.GreaterThan(1f));Assert.IsFalse(person.airborne);Assert.That(person.transform.position.y,Is.EqualTo(.36f).Within(.1f));
 }
}
