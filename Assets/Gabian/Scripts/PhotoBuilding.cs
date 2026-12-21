using System.Collections.Generic;using UnityEngine;
namespace GabianStyle {
// Bâtiment reconstruit d'après photo (projet vieux-port-3d), posé à la place du volume IGN générique.
public sealed class PhotoBuilding:MonoBehaviour {
 public string address;public Vector2 anchor;public Vector2[] footprint;
 // Altitude du pied (NGF, = relief du jeu) quand elle est connue ; sinon le relief sous l'ancre.
 public float sol;
 // Marge de coupe des volumes génériques (m) : plus large pour un îlot isolé dont le volume IGN déborde (galerie).
 public float marge=1.5f;
 // Coordonnées de jeu : x est, z sud. Marge de 1,5 m : les volumes IGN du jeu débordent parfois de l'emprise BD TOPO (galeries).
 public bool Covers(float x,float z,float margin=1.5f){
  if(footprint==null||footprint.Length<3)return false;bool inside=false;float nearest=float.MaxValue;var p=new Vector2(x,z);
  for(int i=0,j=footprint.Length-1;i<footprint.Length;j=i++){var a=footprint[i];var b=footprint[j];
   if((a.y>z)!=(b.y>z)&&x<(b.x-a.x)*(z-a.y)/(b.y-a.y)+a.x)inside=!inside;
   var d=b-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(1e-6f,d.sqrMagnitude));nearest=Mathf.Min(nearest,(p-(a+d*t)).sqrMagnitude);}
  return inside||nearest<=margin*margin;
 }
}
public static class PhotoBuildings {
 static PhotoBuilding[] prefabs;
 // Le cache survit entre deux cuissons dans l'éditeur : à vider quand un prefab est ajouté ou modifié.
 public static void Reload(){prefabs=null;}
 public static PhotoBuilding[] Prefabs=>prefabs??(prefabs=Resources.LoadAll<PhotoBuilding>("PhotoBuildings"));
 public static bool Replaced(Vector3 worldPoint){foreach(var building in Prefabs)if(Mathf.Abs(worldPoint.x-building.anchor.x)<80&&Mathf.Abs(-worldPoint.z-building.anchor.y)<80&&building.Covers(worldPoint.x,-worldPoint.z,building.marge))return true;return false;}
 public static List<PhotoBuilding> Spawn(){var list=new List<PhotoBuilding>();foreach(var prefab in Prefabs){var building=Object.Instantiate(prefab);building.name=prefab.address;building.gameObject.SetActive(false);FlightCollision.AddMeshes(building.gameObject,"un immeuble");list.Add(building);}return list;}
}
}
