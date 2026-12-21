using System.Collections.Generic;using UnityEngine;
namespace GabianStyle {
public partial class GabianGame {
 const float PlaceCell=500;
 Place[] indexedPlaces;
 readonly Dictionary<Vector2Int,List<Place>> placeGrid=new Dictionary<Vector2Int,List<Place>>();
 readonly List<Place> visitCandidates=new List<Place>(),labelCandidates=new List<Place>();
 readonly HashSet<string> labelKeep=new HashSet<string>();
 readonly List<Vector2> labelPositions=new List<Vector2>(8);
 Vector2 labelsCenter;float labelsRefreshAt;
 void EnsurePlaceIndex(){var places=world.manifest.landmarks;if(ReferenceEquals(indexedPlaces,places))return;indexedPlaces=places;placeGrid.Clear();labelsRefreshAt=0;foreach(var place in places){var cell=new Vector2Int(Mathf.FloorToInt(place.x/PlaceCell),Mathf.FloorToInt(place.z/PlaceCell));if(!placeGrid.TryGetValue(cell,out var list))placeGrid[cell]=list=new List<Place>();list.Add(place);}}
 void QueryPlaces(float x,float z,float radius,List<Place> result){result.Clear();for(int cx=Mathf.FloorToInt((x-radius)/PlaceCell);cx<=Mathf.FloorToInt((x+radius)/PlaceCell);cx++)for(int cz=Mathf.FloorToInt((z-radius)/PlaceCell);cz<=Mathf.FloorToInt((z+radius)/PlaceCell);cz++)if(placeGrid.TryGetValue(new Vector2Int(cx,cz),out var list))result.AddRange(list);}
}
}
