using System.Collections.Generic;
using System.Reflection;
using GabianStyle;
using NUnit.Framework;
using UnityEngine;

public class ScooterReverseTests {
 GameObject root;
 MarseilleWorld world;

 [SetUp]public void Flat(){
  root=new GameObject("Scooter reverse test");
  world=root.AddComponent<MarseilleWorld>();
  const int size=401;
  var heights=new float[size*size];
  for(int i=0;i<heights.Length;i++)heights[i]=10;
  var chunks=(Dictionary<string,MarseilleWorld.Chunk>)typeof(MarseilleWorld)
   .GetField("chunks",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(world);
  chunks.Add("test",new MarseilleWorld.Chunk{size=size,ground=heights,surface=heights,sector=new Sector{id="test",w=-20,e=20,n=-20,s=20}});
 }
 [TearDown]public void Cleanup(){if(root)Object.DestroyImmediate(root);}

 [Test]public void BrakeHeldAtRestBacksUpSlowly(){
  var s=new ScooterState{x=0,z=0,heading=Mathf.PI/2,altitude=10.04f};
  for(int i=0;i<180;i++)VehicleModels.Scooter(s,0,1,0,false,false,1f/60,world);
  Assert.That(s.reversing,Is.True);
  Assert.That(s.speed,Is.LessThan(-1.5f).And.GreaterThanOrEqualTo(-2.4f),"Walking-pace reverse");
  Assert.That(s.x,Is.LessThan(-1f),"Heading east, reversing moves west");
 }

 [Test]public void BrakingWhileMovingStopsBeforeReversing(){
  var s=new ScooterState{x=-10,z=0,heading=Mathf.PI/2,altitude=10.04f,speed=6};
  for(int i=0;i<20;i++)VehicleModels.Scooter(s,0,1,0,false,false,1f/60,world);
  Assert.That(s.speed,Is.GreaterThanOrEqualTo(0),"No reverse while still rolling forward");
 }

 [Test]public void ReleasingBrakeStopsTheReverse(){
  var s=new ScooterState{x=0,z=0,heading=Mathf.PI/2,altitude=10.04f};
  for(int i=0;i<180;i++)VehicleModels.Scooter(s,0,1,0,false,false,1f/60,world);
  for(int i=0;i<60;i++)VehicleModels.Scooter(s,0,0,0,false,false,1f/60,world);
  Assert.That(s.speed,Is.EqualTo(0).Within(.01f));
 }
}
