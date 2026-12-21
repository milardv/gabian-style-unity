using NUnit.Framework;using GabianStyle;using UnityEngine;
public class AircraftPhysicsTests {
 static void Step(AircraftState s,float seconds,float pull=0,bool brake=false){for(int i=0;i<(int)(seconds*60);i++)AircraftPhysics.Step(s,0,pull,brake,1f/60,0,false,2.3f);}
 [Test]public void NoVerticalTakeoff(){var s=new AircraftState{onGround=true,altitude=2.3f,throttle=1,gear=1,gearTarget=1,flaps=.33f,flapsTarget=.33f};Step(s,1,1);Assert.That(s.onGround,Is.True);}
 [Test]public void AccelerateRotateAndClimb(){var s=new AircraftState{onGround=true,altitude=2.3f,throttle=1,gear=1,gearTarget=1,flaps=.33f,flapsTarget=.33f};Step(s,35,1);Assert.That(s.crashed,Is.False);Assert.That(s.onGround,Is.False);Assert.That(s.altitude,Is.GreaterThan(15));}
 [Test]public void StallMakesAircraftSink(){var s=new AircraftState{speed=25,altitude=100,throttle=0};Step(s,1);Assert.That(s.stalled,Is.True);Assert.That(s.verticalSpeed,Is.LessThan(-5));}
 [Test]public void FlapsLowerStallSpeed(){Assert.That(AircraftPhysics.StallSpeed(new AircraftState{flaps=1}),Is.LessThan(AircraftPhysics.StallSpeed(new AircraftState())));}
 [Test]public void GearAndFlapsRespectExtensionSpeed(){var s=new AircraftState{speed=90};Assert.That(AircraftPhysics.SetGear(s,true),Is.False);Assert.That(AircraftPhysics.SetFlaps(s,1),Is.False);s.speed=60;Assert.That(AircraftPhysics.SetGear(s,true),Is.True);Assert.That(AircraftPhysics.SetFlaps(s,1),Is.True);}
 [Test]public void GearUpLandingFails(){var s=new AircraftState{altitude=2.2f,speed=45};Step(s,.1f);Assert.That(s.crashed,Is.True);}
 [Test]public void WaterIsNotRunway(){var s=new AircraftState{altitude=2.2f,speed=45,gear=1,gearTarget=1};AircraftPhysics.Step(s,0,0,false,1f/60,0,true,2.3f);Assert.That(s.crashed,Is.True);}
 [Test]public void LandStopBoardAndTakeoffAgain(){var s=new AircraftState{altitude=2.2f,speed=45,gear=1,gearTarget=1,flaps=1,flapsTarget=1,throttle=0};Step(s,.1f);Assert.That(s.onGround,Is.True);Assert.That(s.crashed,Is.False);Assert.That(AircraftPhysics.CanExit(s),Is.False);Step(s,10,0,true);Assert.That(AircraftPhysics.CanExit(s),Is.True);s.engineOn=false;Step(s,1);s.engineOn=true;s.throttle=1;s.flapsTarget=.33f;Step(s,35,1);Assert.That(s.onGround,Is.False);Assert.That(s.crashed,Is.False);}
 [Test]public void CannotRetractGearOnGround(){Assert.That(AircraftPhysics.SetGear(new AircraftState{onGround=true,gear=1},false),Is.False);}
 [Test]public void BankTurnsAircraft(){var s=new AircraftState{speed=90,altitude=300};for(int i=0;i<120;i++)AircraftPhysics.Step(s,1,0,false,1f/60,0,false,2.3f);Assert.That(s.heading,Is.GreaterThan(.05f));}
 [Test]public void EngineOffGlidesWithoutAccelerating(){var s=new AircraftState{speed=85,altitude=300,engineOn=false};Step(s,10);Assert.That(s.speed,Is.LessThan(85));Assert.That(s.rpm,Is.Zero);}
}
