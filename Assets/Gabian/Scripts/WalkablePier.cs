using UnityEngine;
using UnityEngine.Rendering;

namespace GabianStyle {
// Continuous, solid walking surface. The water remains water everywhere else.
public sealed class WalkablePier:MonoBehaviour {
 public MarinePontoon data;
 Mesh mesh;
 MeshCollider floor;
 float[] previous;
 static readonly RaycastHit[] hits=new RaycastHit[24];

 public void Initialize(MarinePontoon pontoon,Material material){
  data=pontoon;
  mesh=new Mesh{name=pontoon.access?"Accès au quai":"Ponton praticable"};
  gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
  var renderer=gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
  floor=gameObject.AddComponent<MeshCollider>();
  var obstacle=gameObject.AddComponent<FlightObstacle>();obstacle.visual=renderer;obstacle.label=pontoon.access?"une passerelle":"un ponton";
 }
 public void Rebuild(MarseilleWorld world){
  if(!world.HasGround(data.ax,data.az)||!world.HasGround(data.bx,data.bz)){gameObject.SetActive(false);return;}
  var a=new Vector3(data.ax,0,-data.az);var b=new Vector3(data.bx,0,-data.bz);
  float length=Vector3.Distance(a,b);int segments=Mathf.Max(1,Mathf.CeilToInt(length/2));float step=length/segments;
  var height=new float[segments+1];
  float start=DeckHeight(world,a),end=data.access?world.GroundHeight(b.x,-b.z)+.08f:DeckHeight(world,b);
  for(int i=0;i<=segments;i++){
   var p=Vector3.Lerp(a,b,(float)i/segments);
   height[i]=Mathf.Max(Mathf.Lerp(start,end,(float)i/segments),world.GroundHeight(p.x,-p.z)+(data.access?.08f:.3f));
   if(data.access&&i>0){
    var from=Vector3.Lerp(a,b,(float)(i-1)/segments);from.y=height[i-1]+.9f;
    int count=Physics.BoxCastNonAlloc(from,new Vector3(.28f,.8f,.28f),(b-a).normalized,hits,Quaternion.identity,step,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    for(int hit=0;hit<count;hit++){
     var obstacle=hits[hit].collider.GetComponent<FlightObstacle>();
     if(!obstacle||obstacle.label!="un bâtiment"||Mathf.Abs(hits[hit].normal.y)>.5f)continue;
     // Retaining faces on the quay have to be crossed above their measured top.
     // Ordinary unobstructed ramps keep their road-height landing.
     float clearance=Mathf.Max(world.Height(p.x,-p.z,true),world.Height(from.x,-from.z,true))+.15f;
     height[i]=Mathf.Max(height[i],clearance);height[i-1]=Mathf.Max(height[i-1],clearance);
    }
   }
  }
  // A shallow ramp clears relief defects without steps above controller.stepOffset.
  for(int i=segments-1;i>=0;i--)height[i]=Mathf.Max(height[i],height[i+1]-step*.35f);
  for(int i=1;i<=segments;i++)height[i]=Mathf.Max(height[i],height[i-1]-step*.35f);
  bool changed=previous==null||previous.Length!=height.Length;
  if(!changed)for(int i=0;i<height.Length;i++)if(Mathf.Abs(previous[i]-height[i])>.02f){changed=true;break;}
  if(!changed)return;previous=height;
  var right=Vector3.Cross(Vector3.up,(b-a).normalized)*data.width*.5f;
  var vertices=new Vector3[(segments+1)*4];var uv=new Vector2[vertices.Length];var triangles=new int[segments*24+12];int t=0;
  for(int i=0;i<=segments;i++){
   var p=Vector3.Lerp(a,b,(float)i/segments);p.y=height[i];int k=i*4;
   uv[k]=uv[k+2]=new Vector2(0,(float)i/segments);uv[k+1]=uv[k+3]=new Vector2(1,(float)i/segments);
   vertices[k]=p-right;vertices[k+1]=p+right;vertices[k+2]=p-right-Vector3.up*.32f;vertices[k+3]=p+right-Vector3.up*.32f;
   if(i==segments)continue;
   int n=k+4;
   foreach(int index in new[]{k,n,k+1,k+1,n,n+1,k,k+2,n,n,k+2,n+2,k+1,n+1,k+3,k+3,n+1,n+3,k+2,k+3,n+2,n+2,k+3,n+3})triangles[t++]=index;
  }
  int last=segments*4;
  foreach(int index in new[]{0,1,2,2,1,3,last,last+2,last+1,last+1,last+2,last+3})triangles[t++]=index;
  floor.sharedMesh=null;mesh.Clear();mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();floor.sharedMesh=mesh;
 }
 static float DeckHeight(MarseilleWorld world,Vector3 p)=>Mathf.Max(MarineWater.Ocean+.5f,world.GroundHeight(p.x,-p.z)+.3f);

 public static bool TryHeight(Vector3 feet,float rise,out float height){
  height=float.NegativeInfinity;
  int count=Physics.RaycastNonAlloc(feet+Vector3.up*rise,Vector3.down,hits,rise+1.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
  for(int i=0;i<count;i++)if(hits[i].normal.y>.8f&&(hits[i].collider.GetComponent<WalkablePier>()||hits[i].collider.GetComponent<TransporterSurface>()))height=Mathf.Max(height,hits[i].point.y);
  return !float.IsNegativeInfinity(height);
 }
 void OnDestroy(){if(mesh)Destroy(mesh);}
}
}
