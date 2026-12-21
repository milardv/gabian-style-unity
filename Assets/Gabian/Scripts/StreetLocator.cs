using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
namespace GabianStyle {
// Coordinates use the same cartographic z convention as GabianGame.state.
public sealed class StreetLocator {
 [Serializable] public sealed class Data {public string[] names;public float[] segments;}
 readonly Data data;readonly Dictionary<Vector2Int,List<int>> cells=new Dictionary<Vector2Int,List<int>>();int previous=-1;
 const float Cell=80;
 public StreetLocator():this(Load()){}
 static Data Load(){var asset=Resources.Load<TextAsset>("StreetNames");return asset?JsonUtility.FromJson<Data>(asset.text):null;}
 public StreetLocator(Data source){data=source;if(data?.segments==null)return;for(int k=0;k+5<data.segments.Length;k+=6){var a=data.segments;for(int x=Mathf.FloorToInt(Mathf.Min(a[k],a[k+2])/Cell);x<=Mathf.FloorToInt(Mathf.Max(a[k],a[k+2])/Cell);x++)for(int z=Mathf.FloorToInt(Mathf.Min(a[k+1],a[k+3])/Cell);z<=Mathf.FloorToInt(Mathf.Max(a[k+1],a[k+3])/Cell);z++){var key=new Vector2Int(x,z);if(!cells.TryGetValue(key,out var list))cells[key]=list=new List<int>();list.Add(k);}}}
 public void Reset(){previous=-1;}
 public string Locate(float x,float z){if(data?.segments==null||data.names==null)return "Nom de rue indisponible";int best=-1;float distance=float.PositiveInfinity;int gx=Mathf.FloorToInt(x/Cell),gz=Mathf.FloorToInt(z/Cell);for(int i=gx-1;i<=gx+1;i++)for(int j=gz-1;j<=gz+1;j++)if(cells.TryGetValue(new Vector2Int(i,j),out var list))foreach(int k in list){float d=Distance(k,x,z);if(d<=Limit(k)&&d<distance){best=k;distance=d;}}
  if(previous>=0){float d=Distance(previous,x,z);if(d<=Limit(previous)&&d<=distance+2)best=previous;}previous=best;if(best<0)return "Hors des rues cartographiées";int name=(int)data.segments[best+4];string label=name>=0&&name<data.names.Length?data.names[name]:null;return string.IsNullOrWhiteSpace(label)?"Rue sans nom renseigné":char.ToUpper(label[0],CultureInfo.GetCultureInfo("fr-FR"))+label.Substring(1);
 }
 float Limit(int k)=>Mathf.Max(18,data.segments[k+5]/2+6);
 float Distance(int k,float x,float z){var a=data.segments;float dx=a[k+2]-a[k],dz=a[k+3]-a[k+1],length=dx*dx+dz*dz;float t=length>0?Mathf.Clamp01(((x-a[k])*dx+(z-a[k+1])*dz)/length):0;return Vector2.Distance(new Vector2(x,z),new Vector2(a[k]+t*dx,a[k+1]+t*dz));}
}
}
