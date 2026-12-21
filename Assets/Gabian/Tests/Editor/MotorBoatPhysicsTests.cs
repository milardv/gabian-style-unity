using NUnit.Framework;
namespace GabianStyle.Tests {
public class MotorBoatPhysicsTests {
 static HarborModel Riva()=>new HarborModel{id="bateau-riva-boat",length=10.6f,width=3.15f};
 static MotorBoatState Run(float seconds,float trim=0,bool nitro=false,float dt=1f/60){var s=new MotorBoatState{trim=trim,trimTarget=trim};for(int i=0;i<seconds/dt;i++)MotorBoatPhysics.Step(s,Riva(),1,0,nitro,dt);return s;}
 [Test]public void NitroMakesMotorBoatFaster(){Assert.Greater(Run(40,nitro:true).speed,Run(40).speed*1.5f);}
 [Test]public void NegativeTrimReachesPlaningSpeedSooner(){Assert.Greater(Run(3,-4).speed,Run(3,10).speed*1.25f);}
 [Test]public void PositiveTrimImprovesCruisingSpeed(){Assert.Greater(Run(40,8).speed,Run(40,-4).speed*1.1f);}
 [Test]public void ExcessiveTrimVentilatesAndLosesPerformance(){var high=Run(40,16);Assert.IsTrue(high.ventilating);Assert.Less(high.speed,Run(40,8).speed);}
 [Test]public void RaisedDriveCannotGenerateThrustOrNitro(){var s=new MotorBoatState{tilt=70,tiltTarget=70};for(int i=0;i<600;i++)MotorBoatPhysics.Step(s,Riva(),1,1,true,1f/60);Assert.That(s.speed,Is.EqualTo(0).Within(.001));Assert.IsFalse(s.nitro);Assert.That(s.rpm,Is.EqualTo(0).Within(.001));}
 [Test]public void RaisingDriveAtSpeedIsRefusedButLoweringIsAllowed(){var s=new MotorBoatState{speed=8};Assert.IsFalse(MotorBoatPhysics.SetTilt(s,70));Assert.AreEqual(0,s.tiltTarget);s.tilt=s.tiltTarget=30;Assert.IsTrue(MotorBoatPhysics.SetTilt(s,0));}
 [Test]public void ShallowWaterModeStaysSlowAndDisablesNitro(){var s=new MotorBoatState{tilt=30,tiltTarget=30};for(int i=0;i<1800;i++)MotorBoatPhysics.Step(s,Riva(),1,0,true,1f/60);Assert.LessOrEqual(s.speed,1.5f);Assert.Greater(s.speed,.4f);Assert.IsFalse(s.nitro);}
 [Test]public void MotorCanFinishRaisingWhileThrottleIsHeld(){var s=new MotorBoatState();MotorBoatPhysics.SetTilt(s,70);for(int i=0;i<600;i++)MotorBoatPhysics.Step(s,Riva(),1,0,true,1f/60);Assert.AreEqual(70,s.tilt);Assert.IsFalse(s.nitro);}
 [Test]public void ReleasingThrottleKeepsMomentumAndSteeringHasInertia(){var s=Run(12);float before=s.speed;MotorBoatPhysics.Step(s,Riva(),0,1,false,1f/60);Assert.Less(s.speed,before);Assert.Greater(s.speed,before*.95f);Assert.Greater(s.yawRate,0);Assert.Less(s.yawRate,10);float rate=s.yawRate;MotorBoatPhysics.Step(s,Riva(),0,0,false,1f/60);Assert.That(s.yawRate,Is.InRange(0,rate));}
 [Test]public void BoatClassesKeepAppropriateCapabilities(){Assert.IsTrue(Riva().HasAdjustableDrive);Assert.IsFalse(new HarborModel{id="boat-a"}.HasMotor);Assert.IsFalse(new HarborModel{id="rowing-boat"}.HasMotor);Assert.IsTrue(new HarborModel{id="titanic",large=true}.HasMotor);Assert.IsFalse(new HarborModel{id="titanic",large=true}.HasAdjustableDrive);}
 [Test]public void SpeedRemainsStableAcrossFrameRates(){Assert.That(Run(25,8,true,1f/30).speed,Is.EqualTo(Run(25,8,true,1f/120).speed).Within(.15f));}
}
}
