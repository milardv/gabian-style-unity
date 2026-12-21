using System.Collections;using System.Collections.Generic;using UnityEngine;using UnityEngine.Rendering;
namespace GabianStyle {
public sealed partial class CityRoadSurface {
 static float Projection(RoadPiece p,float x,float z){float dx=p.bx-p.ax,dz=p.bz-p.az;return Mathf.Clamp01(((x-p.ax)*dx+(z-p.az)*dz)/Mathf.Max(.001f,dx*dx+dz*dz));}
 static float DistanceSquared(RoadPiece p,float x,float z,float t){float dx=x-Mathf.Lerp(p.ax,p.bx,t),dz=z-Mathf.Lerp(p.az,p.bz,t);return dx*dx+dz*dz;}
 // Height queries use the very same two triangles as the road mesh, including
 // mitred corners. A capsule around a segment falsely claimed ground beyond its ends.
 static bool TriangleHeight(Vector3 q,Vector3 a,Vector3 b,Vector3 c,out float height){
  float det=PortalSide(a,b,c);height=0;if(Mathf.Abs(det)<.00001f)return false;
  float u=PortalSide(a,q,c)/det,v=PortalSide(a,b,q)/det;
  if(u<-.0001f||v<-.0001f||u+v>1.0001f)return false; height=a.y+u*(b.y-a.y)+v*(c.y-a.y);return true;
 }
 static bool RoadHeight(RoadPiece p,float x,float z,out float height,float margin=0){
  float half=p.width*.5f+p.sidewalk+margin;var a=LevelPoint(p,0,-half);var b=LevelPoint(p,0,half);var c=LevelPoint(p,1,-half);var d=LevelPoint(p,1,half);var q=new Vector3(x,0,-z);
  return TriangleHeight(q,a,b,c,out height)||TriangleHeight(q,b,d,c,out height);
 }
 public bool TryLevel(float x,float z,float referenceY,out float height,out int level){height=0;level=0;if(!grid.TryGetValue(new Vector2Int(Mathf.FloorToInt(x/50),Mathf.FloorToInt(z/50)),out var list))return false;float best=10;bool found=false;foreach(int i in list){var p=pieces[i];if(p.level==0||!RoadHeight(p,x,z,out float h))continue;float error=Mathf.Abs(referenceY-h);if(h>referenceY+1.2f||error>=best)continue;best=error;height=h;level=p.level;found=true;}return found;}
 public bool OpenPortal(float x,float z){if(!grid.TryGetValue(new Vector2Int(Mathf.FloorToInt(x/50),Mathf.FloorToInt(z/50)),out var list))return false;foreach(int i in list){var p=pieces[i];if(p.level<0&&p.entrance&&RoadHeight(p,x,z,out _,.05f))return true;}return false;}
 public static void PrepareApproaches(MarseilleWorld.Chunk c,RoadSurfaceData data){
  if(data.prepared)return;data.prepared=true;var pieces=new List<RoadPiece>(data.pieces);
  var portals=new List<Vector3>();foreach(var p in data.pieces)if(p.level<0){if(p.portalStart)portals.Add(new Vector3(p.ax,p.ay,p.az));if(p.portalEnd)portals.Add(new Vector3(p.bx,p.by,p.bz));}
  // Flatten the forecourt itself, not just a floating strip over an uneven hillside.
  // The surrounding terrain eases back to its original height over 20 metres.
  for(int iz=0;iz<c.size;iz++)for(int ix=0;ix<c.size;ix++){
   float x=Mathf.Lerp(c.sector.w,c.sector.e,(float)ix/(c.size-1)),z=Mathf.Lerp(c.sector.n,c.sector.s,(float)iz/(c.size-1)),best=48*48,target=0;
   foreach(var portal in portals){float d=(x-portal.x)*(x-portal.x)+(z-portal.z)*(z-portal.z);if(d<best){best=d;target=portal.y;}}
   if(best<48*48){float blend=1-Mathf.SmoothStep(0,1,(Mathf.Sqrt(best)-28)/20);int i=iz*c.size+ix;c.ground[i]=Mathf.Lerp(c.ground[i],target,blend);}
  }
  // Short flared aprons replace the abrupt lip at the actual network endpoints.
  foreach(var p in data.pieces){if(p.level>=0)continue;for(int end=0;end<2;end++){
   if(end==0?!p.portalStart:!p.portalEnd)continue;float t=end;var origin=LevelPoint(p,t,0);var outward=new Vector2(p.bx-p.ax,p.bz-p.az).normalized*(end==0?-1:1);
   float nx=end==0?p.nax:p.nbx,nz=end==0?p.naz:p.nbz,half=p.width*.5f+p.sidewalk;
   var a=new RoadPiece{id=p.id+"-apron-"+end,level=-1,entrance=true,width=p.width,sidewalk=p.sidewalk,ax=origin.x+outward.x*12,az=-origin.z+outward.y*12,bx=origin.x,bz=-origin.z,nax=nx*1.25f,naz=nz*1.25f,nbx=nx,nbz=nz,by=origin.y-.035f};
   a.ay=MarseilleWorld.ChunkGroundHeight(c,a.ax,a.az);
   a.edgeAL=MarseilleWorld.ChunkGroundHeight(c,a.ax-a.nax*half,a.az-a.naz*half)-a.ay;
   a.edgeAR=MarseilleWorld.ChunkGroundHeight(c,a.ax+a.nax*half,a.az+a.naz*half)-a.ay;
   pieces.Add(a);
  }}data.pieces=pieces.ToArray();
 }
 // Subtract only portal approach polygons; keep the entire terrain above covered tunnels.
 // Clip individual triangles rather than discarding a full terrain cell around an entrance.
 public void CarvePortals(MarseilleWorld.Chunk c,List<Vector3> vertices,List<Vector2> uv,List<int> triangles,bool terrainUV=true){
  var result=new List<int>(triangles.Count);var candidates=new HashSet<int>();
  for(int tri=0;tri<triangles.Count;tri+=3){var a=vertices[triangles[tri]];var b=vertices[triangles[tri+1]];var d=vertices[triangles[tri+2]];candidates.Clear();
   int x0=Mathf.FloorToInt(Mathf.Min(a.x,Mathf.Min(b.x,d.x))/50),x1=Mathf.FloorToInt(Mathf.Max(a.x,Mathf.Max(b.x,d.x))/50),z0=Mathf.FloorToInt(-Mathf.Max(a.z,Mathf.Max(b.z,d.z))/50),z1=Mathf.FloorToInt(-Mathf.Min(a.z,Mathf.Min(b.z,d.z))/50);
   for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++)if(grid.TryGetValue(new Vector2Int(x,z),out var ids))foreach(int id in ids)if(pieces[id].level<0&&pieces[id].entrance)candidates.Add(id);
   if(candidates.Count==0){result.Add(triangles[tri]);result.Add(triangles[tri+1]);result.Add(triangles[tri+2]);continue;}
   var fragments=new List<List<Vector3>>{new List<Vector3>{a,b,d}};
   foreach(int id in candidates){var p=pieces[id];float half=p.width*.5f+p.sidewalk+.05f;var corners=new[]{LevelPoint(p,0,-half),LevelPoint(p,1,-half),LevelPoint(p,1,half),LevelPoint(p,0,half)};float sign=Mathf.Sign((corners[1].x-corners[0].x)*(corners[2].z-corners[0].z)-(corners[1].z-corners[0].z)*(corners[2].x-corners[0].x));var remaining=new List<List<Vector3>>();
    foreach(var fragment in fragments){var inside=fragment;for(int edge=0;edge<4&&inside.Count>=3;edge++){SplitPortal(inside,corners[edge],corners[(edge+1)%4],sign,out var next,out var outside);if(outside.Count>=3)remaining.Add(outside);inside=next;}}
    fragments=remaining;if(fragments.Count==0)break;
   }
   foreach(var polygon in fragments){int first=vertices.Count;foreach(var v in polygon){vertices.Add(v);uv.Add(terrainUV?new Vector2((v.x-c.sector.w)/(c.sector.e-c.sector.w),1-(-v.z-c.sector.n)/(c.sector.s-c.sector.n)):new Vector2(v.x,v.z));}for(int i=1;i<polygon.Count-1;i++){result.Add(first);result.Add(first+i);result.Add(first+i+1);}}
  }
  triangles.Clear();triangles.AddRange(result);
 }
 static void SplitPortal(List<Vector3> input,Vector3 a,Vector3 b,float sign,out List<Vector3> inside,out List<Vector3> outside){inside=new List<Vector3>();outside=new List<Vector3>();var previous=input[input.Count-1];float pd=PortalSide(a,b,previous)*sign;foreach(var current in input){float cd=PortalSide(a,b,current)*sign;if((pd>=0)!=(cd>=0)){var crossing=Vector3.LerpUnclamped(previous,current,pd/(pd-cd));inside.Add(crossing);outside.Add(crossing);}if(cd>=0)inside.Add(current);else outside.Add(current);previous=current;pd=cd;}}
 static float PortalSide(Vector3 a,Vector3 b,Vector3 p)=>(b.x-a.x)*(p.z-a.z)-(b.z-a.z)*(p.x-a.x);
 static Vector3 LevelPoint(RoadPiece p,float t,float offset,float up=0){return new Vector3(Mathf.Lerp(p.ax,p.bx,t)+Mathf.Lerp(p.nax,p.nbx,t)*offset,Mathf.Lerp(p.ay,p.by,t)+Mathf.Lerp(Mathf.Lerp(p.edgeAL,p.edgeAR,offset/(p.width+2*p.sidewalk)+.5f),Mathf.Lerp(p.edgeBL,p.edgeBR,offset/(p.width+2*p.sidewalk)+.5f),t)+.035f+up,-Mathf.Lerp(p.az,p.bz,t)-Mathf.Lerp(p.naz,p.nbz,t)*offset);}
 static void FacingQuad(Geometry g,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal,float u0,float u1,float v0,float v1){int first=g.triangles.Count;g.Quad(a,b,c,d,u0,u1,v0,v1);if(Vector3.Dot(Vector3.Cross(c-a,b-a),normal)<0)for(int i=first;i<g.triangles.Count;i+=3){int swap=g.triangles[i+1];g.triangles[i+1]=g.triangles[i+2];g.triangles[i+2]=swap;}}
 static void LevelStrip(Geometry g,RoadPiece p,float a,float b,float low,float high,float up=0){FacingQuad(g,LevelPoint(p,a,low,up),LevelPoint(p,a,high,up),LevelPoint(p,b,low,up),LevelPoint(p,b,high,up),up>5?Vector3.down:Vector3.up,low,high,p.distance+a*Length(p),p.distance+b*Length(p));}
 static void LevelWall(Geometry g,RoadPiece p,float a,float b,float offset,float low,float high){FacingQuad(g,LevelPoint(p,a,offset,low),LevelPoint(p,a,offset,high),LevelPoint(p,b,offset,low),LevelPoint(p,b,offset,high),LevelPoint(p,a,0)-LevelPoint(p,a,offset),low,high,p.distance+a*Length(p),p.distance+b*Length(p));}
 static void ApproachWall(Geometry g,MarseilleWorld.Chunk c,RoadPiece p,float a,float b,float offset){var lowA=LevelPoint(p,a,offset);var lowB=LevelPoint(p,b,offset);var highA=lowA;var highB=lowB;highA.y=Mathf.Max(lowA.y,MarseilleWorld.ChunkGroundHeight(c,lowA.x,-lowA.z))+.08f;highB.y=Mathf.Max(lowB.y,MarseilleWorld.ChunkGroundHeight(c,lowB.x,-lowB.z))+.08f;FacingQuad(g,lowA,highA,lowB,highB,LevelPoint(p,a,0)-lowA,0,1,p.distance+a*Length(p),p.distance+b*Length(p));}
 static IEnumerator BuildStructures(MarseilleWorld.Chunk c,RoadSurfaceData data){var bridge=new Geometry();var tunnel=new Geometry();var approach=new Geometry();var concrete=new Geometry();var lining=new Geometry();var retaining=new Geometry();var lamps=new Geometry();var speedMarks=new Geometry();var centerline=new Geometry();var portals=new Geometry();var portalPoints=new HashSet<Vector2>();int work=0;foreach(var p in data.pieces){if(p.level==0)continue;float first=0,last=1;if(!Clip(p,c.sector,ref first,ref last))continue;float half=p.width*.5f+p.sidewalk,length=Length(p);
 if(p.level<0){if(p.portalStart)PortalSign(c,p,0,half,portalPoints,portals);if(p.portalEnd)PortalSign(c,p,1,half,portalPoints,portals);}
 int steps=p.id!=null&&p.id.Contains("-apron-")?1:Mathf.Max(1,Mathf.CeilToInt(length*(last-first)/8));for(int i=0;i<steps;i++){float a=Mathf.Lerp(first,last,(float)i/steps),b=Mathf.Lerp(first,last,(float)(i+1)/steps);LevelStrip(p.level<0?(p.entrance?approach:tunnel):bridge,p,a,b,-half,half);
 if(p.level<0){if(p.entrance){ApproachWall(retaining,c,p,a,b,-half);ApproachWall(retaining,c,p,a,b,half);}else{LevelWall(lining,p,a,b,-half,0,5.4f);LevelWall(lining,p,b,a,half,0,5.4f);LevelStrip(lining,p,b,a,-half,half,5.4f);
 // Cyan wall guides and ceiling rails make the tunnel readable at speed.
 LevelWall(lamps,p,a,b,-half+.035f,1.02f,1.12f);LevelWall(lamps,p,a,b,half-.035f,1.02f,1.12f);
 LevelStrip(lamps,p,a,b,-half+.35f,-half+.55f,5.32f);LevelStrip(lamps,p,a,b,half-.55f,half-.35f,5.32f);
 // Short transverse bars create a visible cadence without extra scene objects.
 float marker=Mathf.Ceil((p.distance+a*length)/18f)*18f;for(;marker<(p.distance+b*length);marker+=18f){float t=(marker-p.distance)/length,span=.12f/length;LevelStrip(speedMarks,p,t-span,t+span,-half+.3f,half-.3f,.065f);}float centerMarker=Mathf.Ceil((p.distance+a*length)/12f)*12f;for(;centerMarker<(p.distance+b*length);centerMarker+=12f){float t=(centerMarker-p.distance)/length,span=.32f/length;LevelStrip(centerline,p,t-span,t+span,-.07f,.07f,.075f);}}
 }else{LevelStrip(concrete,p,a,b,-half,half,-.65f);LevelWall(concrete,p,a,b,-half,-.65f,.95f);LevelWall(concrete,p,a,b,half,-.65f,.95f);
 if(Mathf.FloorToInt((p.distance+a*length)/40)!=Mathf.FloorToInt((p.distance+b*length)/40)){float t=(a+b)*.5f;foreach(float side in new[]{-half+.5f,half-.5f}){var top=LevelPoint(p,t,side,-.65f);float bottom=MarseilleWorld.ChunkGroundHeight(c,top.x,-top.z);if(top.y-bottom>2){float r=.45f;var q=new Vector3(top.x-r,bottom,top.z-r);var u=new Vector3(top.x+r,bottom,top.z-r);var v=new Vector3(top.x-r,bottom,top.z+r);var w=new Vector3(top.x+r,bottom,top.z+r);var up=Vector3.up*(top.y-bottom);concrete.Quad(q,u,q+up,u+up,0,1,0,top.y-bottom);concrete.Quad(v,w,v+up,w+up,0,1,0,top.y-bottom);concrete.Quad(q,v,q+up,v+up,0,1,0,top.y-bottom);concrete.Quad(u,w,u+up,w+up,0,1,0,top.y-bottom);}}}
 }
 if(++work%64==0)yield return null;
 }}
 AddStructureMesh(c,bridge,"Tablier routier","RoadAsphalt",Color.white,0);yield return null;
 AddStructureMesh(c,tunnel,"Chaussée souterraine","RoadAsphalt",Color.white,4);yield return null;
 AddStructureMesh(c,approach,"Chaussée d’approche du tunnel","RoadAsphalt",Color.white,0);yield return null;
 AddStructureMesh(c,retaining,"Murets clairs des accès",null,new Color(.62f,.60f,.55f),0);
 AddStructureMesh(c,lining,"Parois et plafond du tunnel",null,new Color(.025f,.035f,.14f),1);
 AddStructureMesh(c,concrete,"Structure et garde-corps du pont",null,new Color(.55f,.53f,.49f),0);
 AddStructureMesh(c,lamps,"Néons cyan du tunnel",null,new Color(.04f,.82f,1),2);
 AddStructureMesh(c,speedMarks,"Repères de vitesse du tunnel",null,new Color(.38f,.95f,1),3);
 AddStructureMesh(c,centerline,"Filets magenta du tunnel",null,new Color(1,.035f,.55f),2);
 AddStructureMesh(c,portals,"Entrées signalées des tunnels",null,new Color(.1f,.3f,.65f),0);
 }
 static bool OwnsPortal(MarseilleWorld.Chunk c,Vector3 p)=>p.x>=c.sector.w&&p.x<c.sector.e&&-p.z>=c.sector.n&&-p.z<c.sector.s;
 static void PortalBox(Geometry g,Vector3 center,Vector3 right,Vector3 forward,Vector3 size){var x=right*size.x*.5f;var y=Vector3.up*size.y*.5f;var z=forward*size.z*.5f;var a=center-x-y-z;var b=center+x-y-z;var c=center-x+y-z;var d=center+x+y-z;var e=center-x-y+z;var f=center+x-y+z;var h=center-x+y+z;var i=center+x+y+z;g.Quad(a,b,c,d,0,1,0,1);g.Quad(e,f,h,i,0,1,0,1);g.Quad(a,e,c,h,0,1,0,1);g.Quad(b,f,d,i,0,1,0,1);g.Quad(a,b,e,f,0,1,0,1);g.Quad(c,d,h,i,0,1,0,1);}
 static void PortalSign(MarseilleWorld.Chunk c,RoadPiece p,float t,float half,HashSet<Vector2> seen,Geometry geometry){var point=LevelPoint(p,t,0);if(!OwnsPortal(c,point)||!seen.Add(new Vector2(point.x,point.z)))return;var forward=new Vector3(p.bx-p.ax,0,-p.bz+p.az).normalized;var right=Vector3.Cross(Vector3.up,forward);var basePoint=point+right*(half+1.7f);basePoint.y=MarseilleWorld.ChunkGroundHeight(c,basePoint.x,-basePoint.z);PortalBox(geometry,basePoint+Vector3.up*1.5f,right,forward,new Vector3(.12f,3,.12f));PortalBox(geometry,basePoint+Vector3.up*3.2f,right,forward,new Vector3(3,1.25f,.12f));string name=point.x>1500&&point.z< -1350&&point.z> -1750?"PRADO-CARÉNAGE":point.x>1400&&point.z< -1750&&point.z> -4500?"PRADO SUD":"TUNNEL";var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");for(int side=0;side<2;side++){var label=new GameObject("Entrée du tunnel").AddComponent<TextMesh>();label.transform.SetParent(c.root.transform,false);label.transform.SetPositionAndRotation(basePoint+Vector3.up*3.2f+forward*(side==0?-.08f:.08f),Quaternion.LookRotation(side==0?forward:-forward));label.text=name+"\nENTRÉE · PHARES";label.font=font;label.fontSize=42;label.characterSize=.06f;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.color=Color.white;label.GetComponent<Renderer>().sharedMaterial=font.material;}}
 static void AddStructureMesh(MarseilleWorld.Chunk c,Geometry g,string name,string texture,Color color,float tunnel){if(g.vertices.Count==0)return;var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(g.vertices);mesh.SetUVs(0,g.uv);mesh.SetTriangles(g.triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();c.meshes.Add(mesh);var material=new Material(Resources.Load<Shader>("RoadInfrastructure"));material.SetColor("_BaseColor",color);material.SetFloat("_Tunnel",tunnel);if(texture!=null)material.mainTexture=Resources.Load<Texture2D>(texture);c.materials.Add(material);var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(c.root.transform,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;}
}
}
