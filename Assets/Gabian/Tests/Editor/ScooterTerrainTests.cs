using System.Collections.Generic;
using System.Reflection;
using GabianStyle;
using NUnit.Framework;
using UnityEngine;

public class ScooterTerrainTests {
 GameObject root;
 MarseilleWorld world;

 void Terrain(float depth=0,float halfWidth=1.5f){
  root=new GameObject("Scooter terrain test");
  world=root.AddComponent<MarseilleWorld>();
  const int size=401;
  var heights=new float[size*size];
  for(int z=0;z<size;z++)for(int x=0;x<size;x++)
   heights[z*size+x]=10-depth*Mathf.Max(0,1-Mathf.Abs(-20+x*.1f)/halfWidth);
  var chunks=(Dictionary<string,MarseilleWorld.Chunk>)typeof(MarseilleWorld)
   .GetField("chunks",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(world);
  chunks.Add("test",new MarseilleWorld.Chunk{size=size,ground=heights,surface=heights,
   sector=new Sector{id="test",w=-20,e=20,n=-20,s=20}});
 }
 [TearDown]public void Cleanup(){if(root)Object.DestroyImmediate(root);}

 [TestCase(1.05f,.4f,.2f)]
 [TestCase(1.41f,.4f,.2f)]
 [TestCase(1.05f,.4f,1.5f)]
 [TestCase(1.41f,.4f,1.5f)]
 [TestCase(1.05f,2f,1.5f)]
 [TestCase(1.41f,2f,1.5f)]
 public void RestartsAndLeavesPothole(float wheelbase,float depth,float halfWidth){
  Terrain(depth,halfWidth);
  var s=new ScooterState{x=.6f,heading=Mathf.PI/2,altitude=world.Height(.6f,0)+.04f};
  for(int i=0;i<150;i++)VehicleModels.Scooter(s,1,0,0,false,false,1f/60,world,wheelbase);
  Assert.That(s.x,Is.GreaterThan(3f),"Must clear the uphill lip from rest");
  Assert.That(s.speed,Is.GreaterThan(3f),"Must regain speed after the hole");
  Assert.That(s.altitude,Is.EqualTo(10.04f).Within(.1f));
  Assert.IsFalse(s.boundaryHit);
 }
 [Test]public void RearWheelOnlyCanLeavePothole(){
  Terrain(2);
  var s=new ScooterState{x=.6f,heading=Mathf.PI/2,altitude=9};
  for(int i=0;i<150;i++)VehicleModels.Scooter(s,1,0,0,false,false,1f/60,world,1.05f,-.525f,true,8.829f,1.8f,1.25f);
  Assert.That(s.x,Is.GreaterThan(3f));
  Assert.That(s.speed,Is.GreaterThan(3f));
 }
 [Test]public void FlatRoadBrakingStillStops(){
  Terrain();var s=new ScooterState{speed=6,altitude=10.04f,heading=Mathf.PI/2};
  // Frein relâché à l'arrêt : maintenu plus longtemps, il passe en marche arrière (ScooterReverseTests).
  for(int i=0;i<120&&s.speed>0;i++)VehicleModels.Scooter(s,0,1,0,false,false,1f/60,world);
  Assert.Zero(s.speed);Assert.That(s.x,Is.InRange(0f,4f));
 }
 [Test]public void UnloadedGroundStillBlocksWithoutDroppingWheelHeight(){
  Terrain();var s=new ScooterState{x=19.9f,heading=Mathf.PI/2,altitude=10.04f,speed=6};
  for(int i=0;i<60;i++)VehicleModels.Scooter(s,1,0,0,false,false,1f/60,world);
  Assert.IsTrue(s.boundaryHit);Assert.LessOrEqual(s.x,20f);
  Assert.That(s.altitude,Is.EqualTo(10.04f).Within(.01f));
 }
}
