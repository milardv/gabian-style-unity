using System.Collections.Generic;
using System.Reflection;
using GabianStyle;
using NUnit.Framework;
using UnityEngine;
public class VehicleDriftTests {
 GameObject root;MarseilleWorld world;CarVehicle model;
 [SetUp] public void Setup(){root=new GameObject("Dérapages test");world=root.AddComponent<MarseilleWorld>();var heights=new float[]{10,10,10,10};var chunks=(Dictionary<string,MarseilleWorld.Chunk>)typeof(MarseilleWorld).GetField("chunks",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(world);chunks.Add("test",new MarseilleWorld.Chunk{size=2,ground=heights,surface=heights,sector=new Sector{w=-200,e=200,n=-200,s=200}});model=root.AddComponent<CarVehicle>();model.frontContact=new Vector3(0,0,1.4f);model.rearContact=new Vector3(0,0,-1.4f);model.track=1.5f;model.bodyExtents=new Vector3(.7f,.5f,2);model.wheelContacts=new[]{new Vector3(-.75f,0,1.4f),new Vector3(.75f,0,1.4f),new Vector3(-.75f,0,-1.4f),new Vector3(.75f,0,-1.4f)};}
 [TearDown] public void Cleanup(){Object.DestroyImmediate(root);}
 [Test] public void CarHandbrakeSlowsAndTurnsMoreEvenWithThrottle(){var normal=new CarState{speed=18,vz=-18,altitude=10.1f};var drift=new CarState{speed=18,vz=-18,altitude=10.1f};for(int i=0;i<36;i++){CarPhysics.Step(normal,model,1,0,1,false,false,1f/60,world);CarPhysics.Step(drift,model,1,0,1,true,false,1f/60,world);}Assert.That(drift.heading,Is.GreaterThan(normal.heading*1.5f));Assert.That(new Vector2(drift.vx,drift.vz).magnitude,Is.LessThan(new Vector2(normal.vx,normal.vz).magnitude-2));}
 [TestCase(1)] [TestCase(1.25f)] public void ScooterDriftSlowsAndTurnsMore(float gain){var normal=new ScooterState{speed=14,altitude=10.04f};var drift=new ScooterState{speed=14,altitude=10.04f};for(int i=0;i<36;i++){VehicleModels.Scooter(normal,1,0,1,false,false,1f/60,world,steeringGain:gain);VehicleModels.Scooter(drift,1,0,1,true,false,1f/60,world,steeringGain:gain);}Assert.That(drift.heading,Is.GreaterThan(normal.heading*1.5f));Assert.That(drift.speed,Is.LessThan(normal.speed-2));Assert.IsFalse(drift.airborne);}
 [Test]public void CarClimbsLowKerbAndCanEngageReverse(){
  var chunk=((Dictionary<string,MarseilleWorld.Chunk>)typeof(MarseilleWorld).GetField("chunks",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(world))["test"];
  chunk.roads=new CityRoadSurface(new RoadSurfaceData{pieces=new[]{new RoadPiece{ax=-100,az=0,bx=100,bz=0,naz=1,nbz=1,width=4,sidewalk=3,curbA=.15f,curbB=.15f}}});
  var s=new CarState{z=-1,heading=Mathf.PI,altitude=10.1f};for(int i=0;i<240;i++)CarPhysics.Step(s,model,1,0,0,false,false,1f/60,world);Assert.Greater(s.z,7,"Car must cross both kerbs from rest");
  s=new CarState{z=0,heading=0,altitude=10.1f};for(int i=0;i<180;i++)CarPhysics.Step(s,model,0,1,0,false,false,1f/60,world);Assert.Greater(s.z,2,"Brake held at rest must engage reverse");
 }
 [Test] public void TracesDoNotConnectAcrossStopsOrTeleportsAndStayBounded(){var effects=root.AddComponent<VehicleSkidEffects>();effects.Initialize();effects.Track(0,new Vector3(0,10,0),.2f,1,world);effects.Track(0,new Vector3(0,10,1),.2f,1,world);Assert.AreEqual(1,effects.MarkCount);effects.EndTrail();effects.Track(0,new Vector3(0,10,20),.2f,1,world);Assert.AreEqual(1,effects.MarkCount);effects.Track(0,new Vector3(0,10,50),.2f,1,world);Assert.AreEqual(1,effects.MarkCount);for(int i=0;i<1000;i++)effects.Track(0,new Vector3((i%300)*.1f,10,50),.2f,1,world);effects.Flush();Assert.AreEqual(768,effects.MarkCount);Assert.IsFalse(effects.SoundPlaying);}
}
