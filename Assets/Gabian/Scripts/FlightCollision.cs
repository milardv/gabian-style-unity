using UnityEngine;
namespace GabianStyle {
// Only meshes actually drawn in the scene participate in bird collision queries.
public static class FlightCollision {
 const float BodyRadius=.45f;
 static readonly RaycastHit[] hits=new RaycastHit[32];
 public static void AddMeshes(GameObject root,string label){foreach(var mesh in root.GetComponentsInChildren<MeshFilter>(true)){var visual=mesh.GetComponent<MeshRenderer>();if(!visual||!mesh.sharedMesh||mesh.sharedMesh.vertexCount==0)continue;var collider=mesh.GetComponent<MeshCollider>();if(!collider){collider=mesh.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=mesh.sharedMesh;}collider.enabled=true;var obstacle=mesh.GetComponent<FlightObstacle>();if(!obstacle)obstacle=mesh.gameObject.AddComponent<FlightObstacle>();obstacle.visual=visual;obstacle.label=mesh.name=="Sol IGN"?"le sol":label;}}
 public static bool Sweep(FlightState state,Vector3 from,out string obstacleName){obstacleName=null;var to=new Vector3(state.x,state.altitude,-state.z);var delta=to-from;float distance=delta.magnitude;if(distance<.00001f)return false;var direction=delta/distance;int count=Physics.SphereCastNonAlloc(from,BodyRadius,direction,hits,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);float closest=float.PositiveInfinity;FlightObstacle obstacle=null;for(int i=0;i<count;i++){var candidate=hits[i].collider.GetComponent<FlightObstacle>();if(!candidate||!candidate.visual||!candidate.visual.enabled||!candidate.visual.gameObject.activeInHierarchy||hits[i].distance>=closest)continue;closest=hits[i].distance;obstacle=candidate;}if(!obstacle)return false;var stop=from+direction*Mathf.Max(0,closest-.02f);state.x=stop.x;state.z=-stop.z;state.altitude=stop.y;state.speed=0;state.collided=true;obstacleName=obstacle.label;return true;}
}
}
