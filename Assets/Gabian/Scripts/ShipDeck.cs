using UnityEngine;
namespace GabianStyle {
// Walkable cells are baked from the imported ship, in ship-local coordinates.
public sealed class ShipDeck:MonoBehaviour {
 public string label;public Vector3[] cells;public float cellSize=3;public Mesh floorMesh;
 MeshCollider floor;BoxCollider hull;
 public void EnableFloor(bool enabled){if(!hull)hull=GetComponent<BoxCollider>();if(hull)hull.enabled=!enabled;if(!floor&&enabled){var go=new GameObject("Pont praticable");go.transform.SetParent(transform,false);floor=go.AddComponent<MeshCollider>();floor.sharedMesh=floorMesh;}if(floor)floor.enabled=enabled;}
 public Vector3 Nearest(Vector3 position){var p=transform.InverseTransformPoint(position);float best=float.PositiveInfinity;var point=cells[0];foreach(var c in cells){float d=(new Vector2(p.x,p.z)-new Vector2(c.x,c.z)).sqrMagnitude;if(d<best){best=d;point=c;}}return transform.TransformPoint(point+Vector3.up*.08f);}
 public void MoveFreely(FootController person,Vector3 travel,float dt){person.body.enabled=false;var p=transform.InverseTransformPoint(person.transform.position+travel);float minX=float.PositiveInfinity,maxX=float.NegativeInfinity,minZ=float.PositiveInfinity,maxZ=float.NegativeInfinity;foreach(var c in cells){minX=Mathf.Min(minX,c.x);maxX=Mathf.Max(maxX,c.x);minZ=Mathf.Min(minZ,c.z);maxZ=Mathf.Max(maxZ,c.z);}p.x=Mathf.Clamp(p.x,minX,maxX);p.z=Mathf.Clamp(p.z,minZ,maxZ);
 // Blend the nearest measured deck heights, including the gaps between baked cells.
 var distances=new float[]{float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity};var heights=new float[4];foreach(var c in cells){float d=(new Vector2(p.x,p.z)-new Vector2(c.x,c.z)).sqrMagnitude;for(int i=0;i<4;i++)if(d<distances[i]){for(int j=3;j>i;j--){distances[j]=distances[j-1];heights[j]=heights[j-1];}distances[i]=d;heights[i]=c.y;break;}}
 float weight=0,height=0;for(int i=0;i<4;i++){float w=1/Mathf.Max(.25f,distances[i]);weight+=w;height+=heights[i]*w;}float floor=height/Mathf.Max(.001f,weight)+.08f;if(person.airborne){person.vertical-=9.81f*dt;p.y+=person.vertical*dt;if(p.y<=floor&&person.vertical<=0){p.y=floor;person.airborne=false;person.vertical=-2;}}else p.y=Mathf.MoveTowards(p.y,floor,dt*5);var destination=transform.TransformPoint(p);if(!SceneryCollision.Box(person.transform.position,destination,Vector3.up*.95f,new Vector3(.25f,.8f,.25f),Quaternion.Euler(0,person.heading*Mathf.Rad2Deg,0),person.transform,out _,false))person.transform.position=destination;else person.speed=0;
 }
}
}
