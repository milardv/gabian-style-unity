using UnityEngine;
namespace GabianStyle {
// Imported monuments have their own base: a stylised plinth rarely matches the IGN
// terrain model. Before a sector mesh is built, its ground is clamped between the
// monument underside (no floating slab) and its lowest floors (no terrain poking
// through terraces), then eased back to the IGN height around the footprint.
// Roads drape on this ground (CityRoadSurface.Conform) and physics samples it too.
public static class MonumentGround {
 const float Cell=2f,Blend=10f,Below=.35f;
 sealed class Footprint {public Vector3 origin;public Quaternion inverse;public float foot,scaleY,x0,z0,radius;public int nx,nz;public float[] under,floor;}
 static Footprint bonneMere;static bool loaded;

 static Footprint BonneMere(){
  if(loaded)return bonneMere;loaded=true;var prefab=Resources.Load<GameObject>("BonneMere");if(!prefab)return null;
  MeshFilter detail=null;foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>())if(filter.sharedMesh&&filter.sharedMesh.isReadable&&(!detail||filter.sharedMesh.vertexCount>detail.sharedMesh.vertexCount))detail=filter;
  if(!detail)return null;
  var tower=CommunityLandmarks.BonneMereTower;
  bonneMere=Build(detail.sharedMesh,detail.transform.localToWorldMatrix,new Vector3(tower.x,CommunityLandmarks.BonneMereFoot,-tower.y),CommunityLandmarks.BonneMereYaw,CommunityLandmarks.BonneMereHeightScale);
  return bonneMere;
 }

 // Rasterises the model in its own horizontal frame: lowest downward face (underside)
 // and lowest upward face (floor) at the centre of each cell.
 static Footprint Build(Mesh mesh,Matrix4x4 toModel,Vector3 origin,float yaw,float scaleY){
  var vertices=mesh.vertices;var triangles=mesh.triangles;var points=new Vector3[vertices.Length];
  float minX=float.MaxValue,minZ=float.MaxValue,maxX=float.MinValue,maxZ=float.MinValue;
  for(int i=0;i<vertices.Length;i++){var p=toModel.MultiplyPoint3x4(vertices[i]);points[i]=p;minX=Mathf.Min(minX,p.x);maxX=Mathf.Max(maxX,p.x);minZ=Mathf.Min(minZ,p.z);maxZ=Mathf.Max(maxZ,p.z);}
  var f=new Footprint{origin=origin,inverse=Quaternion.Euler(0,-yaw,0),foot=origin.y,scaleY=scaleY,x0=minX,z0=minZ,nx=Mathf.CeilToInt((maxX-minX)/Cell)+1,nz=Mathf.CeilToInt((maxZ-minZ)/Cell)+1};
  f.radius=Mathf.Sqrt(Mathf.Max(minX*minX,maxX*maxX)+Mathf.Max(minZ*minZ,maxZ*maxZ));
  f.under=new float[f.nx*f.nz];f.floor=new float[f.under.Length];for(int i=0;i<f.under.Length;i++){f.under[i]=float.PositiveInfinity;f.floor[i]=float.PositiveInfinity;}
  for(int t=0;t<triangles.Length;t+=3){
   var a=points[triangles[t]];var b=points[triangles[t+1]];var c=points[triangles[t+2]];var normal=Vector3.Cross(b-a,c-a);float length=normal.magnitude;if(length<1e-6f)continue;float ny=normal.y/length;
   bool down=ny<-.3f,up=ny>.7f;if(!down&&!up)continue;
   int i0=Mathf.Max(0,Mathf.CeilToInt((Mathf.Min(a.x,Mathf.Min(b.x,c.x))-minX)/Cell-.5f)),i1=Mathf.Min(f.nx-1,Mathf.FloorToInt((Mathf.Max(a.x,Mathf.Max(b.x,c.x))-minX)/Cell-.5f));
   int j0=Mathf.Max(0,Mathf.CeilToInt((Mathf.Min(a.z,Mathf.Min(b.z,c.z))-minZ)/Cell-.5f)),j1=Mathf.Min(f.nz-1,Mathf.FloorToInt((Mathf.Max(a.z,Mathf.Max(b.z,c.z))-minZ)/Cell-.5f));
   float det=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);if(Mathf.Abs(det)<1e-6f)continue;
   for(int j=j0;j<=j1;j++)for(int i=i0;i<=i1;i++){
    float x=minX+(i+.5f)*Cell,z=minZ+(j+.5f)*Cell,u=((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/det,v=((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/det,w=1-u-v;
    if(u<-1e-4f||v<-1e-4f||w<-1e-4f)continue;float h=u*a.y+v*b.y+w*c.y;int k=j*f.nx+i;
    if(down)f.under[k]=Mathf.Min(f.under[k],h);else f.floor[k]=Mathf.Min(f.floor[k],h);
   }
  }
  // A stray inner face must not dig a pit: keep the median floor of each 3x3 block.
  var floors=(float[])f.floor.Clone();var block=new System.Collections.Generic.List<float>(9);
  for(int j=0;j<f.nz;j++)for(int i=0;i<f.nx;i++){if(float.IsInfinity(floors[j*f.nx+i]))continue;block.Clear();
   for(int dj=-1;dj<=1;dj++)for(int di=-1;di<=1;di++){int x=i+di,z=j+dj;if(x>=0&&z>=0&&x<f.nx&&z<f.nz&&!float.IsInfinity(floors[z*f.nx+x]))block.Add(floors[z*f.nx+x]);}
   block.Sort();f.floor[j*f.nx+i]=block[block.Count/2];}
  return f;
 }

 public static void Conform(MarseilleWorld.Chunk c){var f=BonneMere();if(f!=null)Conform(c,f);}

 static void Conform(MarseilleWorld.Chunk c,Footprint f){
  var s=c.sector;float reach=f.radius+Blend;
  if(f.origin.x+reach<Mathf.Min(s.w,s.e)||f.origin.x-reach>Mathf.Max(s.w,s.e)||-f.origin.z+reach<Mathf.Min(s.n,s.s)||-f.origin.z-reach>Mathf.Max(s.n,s.s))return;
  int search=Mathf.CeilToInt(Blend/Cell);
  for(int iz=0;iz<c.size;iz++)for(int ix=0;ix<c.size;ix++){
   float x=Mathf.Lerp(s.w,s.e,(float)ix/(c.size-1)),z=Mathf.Lerp(s.n,s.s,(float)iz/(c.size-1));
   var local=f.inverse*(new Vector3(x,0,-z)-new Vector3(f.origin.x,0,f.origin.z));if(local.x*local.x+local.z*local.z>reach*reach)continue;
   int ci=Mathf.FloorToInt((local.x-f.x0)/Cell),cj=Mathf.FloorToInt((local.z-f.z0)/Cell);
   int k=c.size*iz+ix;float ground=c.ground[k],best=float.MaxValue,target=ground;
   for(int dj=-search;dj<=search;dj++)for(int di=-search;di<=search;di++){
    int i=ci+di,j=cj+dj;if(i<0||j<0||i>=f.nx||j>=f.nz)continue;int cell=j*f.nx+i;if(float.IsInfinity(f.under[cell]))continue;
    float cx=f.x0+(i+.5f)*Cell,cz=f.z0+(j+.5f)*Cell,dx=Mathf.Max(0,Mathf.Abs(local.x-cx)-Cell*.5f),dz=Mathf.Max(0,Mathf.Abs(local.z-cz)-Cell*.5f),d=dx*dx+dz*dz;
    if(d>=best)continue;best=d;
    float low=f.foot+f.scaleY*f.under[cell]-Below,high=float.IsInfinity(f.floor[cell])?float.PositiveInfinity:Mathf.Max(low,f.foot+f.scaleY*f.floor[cell]-Below);
    target=Mathf.Clamp(ground,low,high);
   }
   if(best==float.MaxValue)continue;float distance=Mathf.Sqrt(best);
   c.ground[k]=Mathf.Lerp(ground,target,1-Mathf.SmoothStep(0,1,distance/Blend));
  }
 }
}
}
