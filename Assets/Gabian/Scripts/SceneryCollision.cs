using UnityEngine;
namespace GabianStyle {
// Shared swept queries for transform-driven controllers. Rendering/instancing and
// optional FlightObstacle captions never determine whether scenery is solid.
public static class SceneryCollision {
 static readonly RaycastHit[] hits=new RaycastHit[64];
 static readonly Collider[] overlaps=new Collider[64];
 public static bool IsSea(Collider c){var marker=c.GetComponent<FlightObstacle>();return c.gameObject.name=="Méditerranée"||marker&&marker.label=="la mer";}
 public static bool IsSelf(Collider c,Transform self)=>self&&(c.transform==self||c.transform.IsChildOf(self));
 public static bool Blocking(RaycastHit hit,Transform self,bool ignoreVehicles=true,bool support=true){return Blocking(hit.collider,hit.normal,self,ignoreVehicles,support);}
 static bool Blocking(Collider c,Vector3 normal,Transform self,bool ignoreVehicles,bool support){if(!c||c.isTrigger||IsSelf(c,self)||IsSea(c))return false;if(ignoreVehicles&&c.GetComponentInParent<TierVehicle>())return false;if(support){var marker=c.GetComponent<FlightObstacle>();if(marker&&marker.label=="le sol")return false;if(c.bounds.size.y<=.7f)return false;if(normal.y>.55f)return false;}return true;}
 // Trigger query shape isolated far below the world, on Ignore Raycast.
 static BoxCollider probe;
 static bool Penetration(Collider obstacle,Vector3 center,Vector3 half,Quaternion rotation,out Vector3 normal,out float depth){
  if(!probe){var go=new GameObject("Scenery query shape"){hideFlags=HideFlags.HideAndDontSave};go.layer=2;go.transform.position=Vector3.down*100000;probe=go.AddComponent<BoxCollider>();probe.isTrigger=true;}
  probe.size=half*2;
  return Physics.ComputePenetration(probe,center,rotation,obstacle,obstacle.transform.position,obstacle.transform.rotation,out normal,out depth)&&depth>.001f;
 }
 public static bool RecoverBox(ref Vector3 position,Vector3 localCenter,Vector3 half,Quaternion rotation,Transform self,MarseilleWorld world){
  if(!world)return false;var candidate=position;bool moved=false;
  // Resolve actual contact normals, with a small fixed budget instead of hundreds of radial probes.
  for(int pass=0;pass<4;pass++){
   var center=candidate+rotation*localCenter;int count=Physics.OverlapBoxNonAlloc(center,half,overlaps,rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
   var contacts=count==overlaps.Length?Physics.OverlapBox(center,half,rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore):overlaps;
   int length=count==overlaps.Length?contacts.Length:count;Vector3 push=Vector3.zero;float deepest=0;
   for(int i=0;i<length;i++){var c=contacts[i];if(!Blocking(c,Vector3.zero,self,true,true)||!Penetration(c,center,half,rotation,out var normal,out float depth)||normal.y>.55f)continue;
    var horizontal=new Vector3(normal.x,0,normal.z);if(horizontal.sqrMagnitude<.05f)continue;
    float distance=(depth+.025f)/horizontal.magnitude;if(distance>deepest){deepest=distance;push=horizontal.normalized*distance;}
   }
   if(deepest==0){if(moved)position=candidate;return moved;}
   if(deepest>2.5f)return false;candidate+=push;
   if(!world.Contains(candidate.x,-candidate.z)||!world.HasGround(candidate.x,-candidate.z)||!world.Driveable(candidate.x,-candidate.z,position.y))return false;
   float ground=world.GroundHeight(candidate.x,-candidate.z,position.y);if(Mathf.Abs(ground-position.y)>1.25f)return false;candidate.y=ground+.1f;moved=true;
  }
  return false;
 }
 static bool MovingOutOfOverlap(Collider obstacle,Vector3 position,Vector3 localCenter,Vector3 half,Quaternion rotation,Transform self,Vector3 delta,bool ignoreVehicles){
  return obstacle&&Penetration(obstacle,position+rotation*localCenter,half,rotation,out var normal,out _)&&Vector3.Dot(delta,normal)>.00001f;
 }
 public static bool Box(Vector3 from,Vector3 to,Vector3 localCenter,Vector3 half,Quaternion rotation,Transform self,out float distance,bool ignoreVehicles=true){var delta=to-from;distance=delta.magnitude;if(distance<.00001f)return false;var origin=from+rotation*localCenter;var direction=delta/distance;int count=Physics.BoxCastNonAlloc(origin,half,direction,hits,rotation,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);bool blocked=false;for(int i=0;i<count;i++)if(Blocking(hits[i],self,ignoreVehicles)&&hits[i].distance<distance&&!MovingOutOfOverlap(hits[i].collider,from,localCenter,half,rotation,self,delta,ignoreVehicles)){distance=hits[i].distance;blocked=true;}
 // Dense intersections must not silently drop a wall because the reusable buffer filled.
 if(count==hits.Length)foreach(var hit in Physics.BoxCastAll(origin,half,direction,rotation,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(Blocking(hit,self,ignoreVehicles)&&hit.distance<distance&&!MovingOutOfOverlap(hit.collider,from,localCenter,half,rotation,self,delta,ignoreVehicles)){distance=hit.distance;blocked=true;}return blocked;}
 public static Bounds LocalBounds(Transform root,Bounds fallback){bool found=false;var result=fallback;foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true)){if(!filter.sharedMesh)continue;var b=MarinaDisplay.TransformedBounds(filter.sharedMesh.bounds,root.worldToLocalMatrix*filter.transform.localToWorldMatrix);if(!found){result=b;found=true;}else result.Encapsulate(b);}return result;}
 public static void BoatHull(Bounds bounds,out Vector3 center,out Vector3 half){float bottom=Mathf.Max(.2f,bounds.min.y);float top=Mathf.Max(bottom+.8f,bounds.max.y);center=new Vector3(bounds.center.x,(bottom+top)*.5f,bounds.center.z);half=new Vector3(Mathf.Max(.3f,bounds.extents.x),(top-bottom)*.5f,Mathf.Max(.5f,bounds.extents.z));}
}
}
