using NUnit.Framework;
using GabianStyle;
public class StreetLocatorTests {
 StreetLocator Locator()=>new StreetLocator(new StreetLocator.Data{names=new[]{"","rue du Port","rue du Panier"},segments=new float[]{0,0,100,0,1,4,0,20,100,20,2,4,200,0,300,0,0,4}});
 [Test] public void TracksRoadChangesAndClearsOutsideTheNetwork(){var locator=Locator();Assert.AreEqual("Rue du Port",locator.Locate(50,0));Assert.AreEqual("Rue du Panier",locator.Locate(50,20));Assert.AreEqual("Hors des rues cartographiées",locator.Locate(50,100));Assert.AreEqual("Rue sans nom renseigné",locator.Locate(250,0));}
 [Test] public void KeepsTheCurrentStreetAtAnAmbiguousJunctionButResetsAfterFlight(){var locator=Locator();locator.Locate(50,0);Assert.AreEqual("Rue du Port",locator.Locate(50,10.5f));locator.Reset();Assert.AreEqual("Rue du Panier",locator.Locate(50,10.5f));}
 [Test] public void PreparedNamesAndGeometryAreAvailableInNativeBuilds(){var locator=new StreetLocator();Assert.AreNotEqual("Nom de rue indisponible",locator.Locate(0,0));}
}
