using NUnit.Framework;using GabianStyle;
public class SceneryBudgetTests {
 [Test]public void SustainedSlowFramesReduceDecorationWithinTheMinimumBudget(){var model=new SceneryBudgetModel();Assert.AreEqual(.6f,model.Ratio);model.Sample(20,2);Assert.AreEqual(.6f,model.Ratio);model.Sample(20,1);Assert.That(model.Ratio,Is.EqualTo(.5f).Within(.001));for(int i=0;i<100;i++)model.Sample(20,1);Assert.AreEqual(.35f,model.Ratio);}
 [Test]public void IsolatedHitchesAndNormalFramesDoNotMakeDensityOscillate(){var model=new SceneryBudgetModel();for(int i=0;i<100;i++){model.Sample(20,1);model.Sample(40,1);}Assert.AreEqual(.6f,model.Ratio);model.Sample(20,2);model.ResetTimers();model.Sample(20,1);Assert.AreEqual(.6f,model.Ratio);}
 [Test]public void RecoveryRequiresSustainedHeadroomAndIgnoresUnavailableMetrics(){var model=new SceneryBudgetModel();model.Sample(0,100);model.Sample(float.NaN,100);Assert.AreEqual(.6f,model.Ratio);model.Sample(60,14);Assert.AreEqual(.6f,model.Ratio);model.Sample(60,1);Assert.That(model.Ratio,Is.EqualTo(.65f).Within(.001));for(int i=0;i<1000;i++)model.Sample(60,1);Assert.AreEqual(1,model.Ratio);}
}
