using NUnit.Framework;using UnityEngine;
namespace GabianStyle.Tests {
public class BoatDrivingTests {
 [Test]public void DifferentModelsHaveDifferentSpeeds(){Assert.AreEqual(2,new HarborModel{id="rowing-boat"}.PilotSpeed);Assert.AreEqual(20,new HarborModel{id="bateau-riva-boat"}.PilotSpeed);Assert.Greater(new HarborModel{id="type-054a-class-frigate"}.PilotSpeed,new HarborModel{id="boat-a"}.PilotSpeed);}
 [Test]public void CustomSpeedOverridesDefault(){Assert.AreEqual(8,new HarborModel{id="rowing-boat",pilotSpeed=8}.PilotSpeed);}
 [Test]public void BoardingUsesHullInsteadOfDistantCentre(){var model=new HarborModel{width=20,length=200};Assert.AreEqual(3,MarineFleet.BoardingDistance(Vector3.zero,0,model,new Vector3(13,3,90)),.01);Assert.Greater(MarineFleet.BoardingDistance(Vector3.zero,0,model,new Vector3(15,0,110)),4.5f);}
 [Test]public void BoardingUsesRotatedHull(){var model=new HarborModel{width=4,length=20};Assert.AreEqual(3,MarineFleet.BoardingDistance(Vector3.zero,90,model,new Vector3(9,1,5)),.01);}
}
}
