using NUnit.Framework;
using UnityEngine;
using GabianStyle;

public class FlightPresentationTests {
 [TestCase(35)][TestCase(90)][TestCase(144)]
 public void ConstantTurnRemainsUniformBetweenPhysicsTicks(int renderRate){
  var state=new FlightState{heading=0};var presentation=new FlightPresentation();
  const float step=1f/60,rate=.6f;float accumulator=0,last=0,rawLast=0,error=0,rawError=0;
  for(int frame=0;frame<renderRate*3;frame++){
   accumulator+=1f/renderRate;
   while(accumulator>=step){presentation.BeforeStep(state);state.heading+=rate*step;state.x+=12*step;accumulator-=step;}
   var pose=presentation.Sample(state,accumulator/step);
   if(frame>3){error+=Mathf.Abs((pose.heading-last)*renderRate-rate);rawError+=Mathf.Abs((state.heading-rawLast)*renderRate-rate);}
   last=pose.heading;rawLast=state.heading;
  }
  Assert.Less(error,rawError*.01f);Assert.That(state.x,Is.InRange(35.7f,36.1f));
 }
 [Test]public void HeadingCrossesNorthWithoutTurningThroughSouthOrChangingPhysics(){
  var state=new FlightState{heading=359*Mathf.Deg2Rad,x=10};var presentation=new FlightPresentation();presentation.BeforeStep(state);
  state.heading=1*Mathf.Deg2Rad;state.x=12;
  var pose=presentation.Sample(state,.5f);
  Assert.That(Mathf.Abs(Mathf.DeltaAngle(0,pose.heading*Mathf.Rad2Deg)),Is.LessThan(.001));
  Assert.AreEqual(11,pose.position.x);Assert.AreEqual(12,state.x);Assert.AreEqual(1*Mathf.Deg2Rad,state.heading);
 }
 [Test]public void PauseRecoveryTeleportAndCollisionDoNotReuseAStalePose(){
  var presentation=new FlightPresentation();var state=new FlightState{x=10};presentation.BeforeStep(state);state.x=11;
  presentation.Reset();Assert.AreEqual(11,presentation.Sample(state,0).position.x);
  presentation.BeforeStep(state);state.x=100;Assert.AreEqual(100,presentation.Sample(state,0).position.x);
  var recovered=new FlightState{x=200};Assert.AreEqual(200,presentation.Sample(recovered,0).position.x);
  presentation.BeforeStep(state);state.x=101;state.collided=true;Assert.AreEqual(101,presentation.Sample(state,0).position.x);
 }
}
