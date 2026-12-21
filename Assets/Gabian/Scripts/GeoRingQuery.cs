using System.Collections.Generic;using UnityEngine;
namespace GabianStyle {
// Exact point-in-ring queries. Coastlines are immutable prepared data, not moving meshes.
// Bound rejection and horizontal bands avoid rescanning an entire coastline per wheel/boat.
public sealed class GeoRingQuery {
 const float Band=100;
 public readonly GeoPoint[] points;
 readonly float west,east,north,south;
 readonly Dictionary<int,List<int>> rows;
 public GeoRingQuery(GeoPoint[] points){this.points=points;west=north=float.PositiveInfinity;east=south=float.NegativeInfinity;foreach(var p in points){west=Mathf.Min(west,p.x);east=Mathf.Max(east,p.x);north=Mathf.Min(north,p.z);south=Mathf.Max(south,p.z);}if(points.Length<=64)return;rows=new Dictionary<int,List<int>>();for(int i=0,j=points.Length-1;i<points.Length;j=i++){var a=points[i];var b=points[j];if(a.z==b.z)continue;int first=Mathf.FloorToInt(Mathf.Min(a.z,b.z)/Band),last=Mathf.FloorToInt(Mathf.Max(a.z,b.z)/Band);for(int row=first;row<=last;row++){if(!rows.TryGetValue(row,out var list))rows[row]=list=new List<int>();list.Add(i);}}}
 public bool Contains(float x,float z){if(x<west||x>east||z<north||z>south||float.IsNaN(x)||float.IsNaN(z))return false;bool inside=false;if(rows==null){for(int i=0,j=points.Length-1;i<points.Length;j=i++)if(Crosses(points[i],points[j],x,z))inside=!inside;}else if(rows.TryGetValue(Mathf.FloorToInt(z/Band),out var list)){foreach(int i in list)if(Crosses(points[i],points[i==0?points.Length-1:i-1],x,z))inside=!inside;}return inside;}
 static bool Crosses(GeoPoint a,GeoPoint b,float x,float z)=>(a.z>z)!=(b.z>z)&&x<(b.x-a.x)*(z-a.z)/(b.z-a.z)+a.x;
}
}
