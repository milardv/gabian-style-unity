using System.Collections.Generic;using System.IO;using UnityEngine;using UnityEditor;using Newtonsoft.Json.Linq;
// Boucle rapide du projet vieux-port-3d : cuisson d'un bâtiment photo puis rendus depuis ses caméras calibrées,
// sans préparation de secteur ni build. Appel MCP : VieuxPortOutils.CuireEtCapturer("QuaiDuPort002",1.3f,"commons-69084856").
// batiment "*" : tous les bâtiments photo plus le mobilier de Resources/MobilierVieuxPort.json (altitudes LiDAR « h »).
public static class VieuxPortOutils {
 public const string Projet="../vieux-port-3d";
 // Cuisson de tous les bâtiments du quartier (Q_*.json écrits par vieux-port-3d/scripts/quartier.py).
 public static string CuireQuartier(){
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);int n=0,t=0;
  foreach(var f in Directory.GetFiles(PhotoBuildingBaker.Folder,"Q_*.json")){var r=PhotoBuildingBaker.Bake(Path.GetFileNameWithoutExtension(f));n++;var m=System.Text.RegularExpressions.Regex.Match(r,@": (\d+) triangles");if(m.Success)t+=int.Parse(m.Groups[1].Value);}
  return n+" bâtiments, "+t+" triangles";
 }
 public static string CuireEtCapturer(string batiment,float sol,params string[] photos){
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  var tous=new[]{("QuaiDuPort002",1.3f),("HotelDeVille",1f),("QuaiDuPort42_66",1.2f)};
  var liste=batiment=="*"?tous:new[]{(batiment,sol)};
  string bilan="";foreach(var (nom,_) in liste)bilan+=PhotoBuildingBaker.Bake(nom)+" ; ";
  var m=JObject.Parse(File.ReadAllText(Projet+"/georeferencement.json"))["vers_gabian_style_unity"]["matrice_3x2"].ToObject<float[][]>();
  System.Func<Vector3,Vector3> unity=p=>new Vector3(p.x*m[0][0]+p.y*m[1][0]+m[2][0],p.z,-(p.x*m[0][1]+p.y*m[1][1]+m[2][1]));
  var temp=new List<Object>();
  try{
   GabianStyle.PhotoBuilding b=null;
   foreach(var (nom,s0) in liste){var prefab=Resources.Load<GabianStyle.PhotoBuilding>("PhotoBuildings/"+nom);b=Object.Instantiate(prefab);temp.Add(b.gameObject);b.transform.position=new Vector3(b.anchor.x,s0,-b.anchor.y);}
   if(batiment=="*")foreach(var q in Resources.LoadAll<GabianStyle.PhotoBuilding>("PhotoBuildings"))if(q.name.StartsWith("Q_")||q.name.StartsWith("O_")){var i=Object.Instantiate(q);temp.Add(i.gameObject);i.transform.position=new Vector3(q.anchor.x,q.sol,-q.anchor.y);}
   var plan=GameObject.CreatePrimitive(PrimitiveType.Plane);temp.Add(plan);plan.transform.position=new Vector3(b.anchor.x,sol-.02f,-b.anchor.y);plan.transform.localScale=new Vector3(batiment=="*"?200:30,1,batiment=="*"?200:30);
   if(batiment=="*"){var d=JObject.Parse(Resources.Load<TextAsset>("MobilierVieuxPort").text);var meshes=new Dictionary<string,(Mesh,Material)>();
    foreach(var mo in d["modeles"]){var sv=mo["sommets"].ToObject<float[]>();var v=new Vector3[sv.Length/3];for(int i=0;i<v.Length;i++)v[i]=new Vector3(sv[3*i],sv[3*i+1],sv[3*i+2]);
     var me=new Mesh{vertices=v,triangles=mo["triangles"].ToObject<int[]>()};me.RecalculateNormals();temp.Add(me);var c=mo["couleur"].ToObject<float[]>();var mat=GabianStyle.GabianArt.MakeLit(new Color(c[0],c[1],c[2]).gamma);temp.Add(mat);meshes[(string)mo["nom"]]=(me,mat);}
    var racine=new GameObject("Mobilier");temp.Add(racine);int n=0;
    foreach(var it in d["instances"]){var (me,mat)=meshes[(string)it["t"]];var g=new GameObject("m",typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(racine.transform,false);g.GetComponent<MeshFilter>().sharedMesh=me;g.GetComponent<MeshRenderer>().sharedMaterial=mat;
     var sc=it["s"].ToObject<float[]>();g.transform.SetPositionAndRotation(new Vector3((float)it["x"],(float)it["h"]+(float)it["dz"],-(float)it["z"]),Quaternion.Euler(0,(float)it["yaw"],0));g.transform.localScale=new Vector3(sc[0],sc[2],sc[1]);n++;}
    var bd=d["bandes"].ToObject<float[]>();var vb=new List<Vector3>();var tb=new List<int>();for(int k=0;k+7<bd.Length;k+=8){int s1=vb.Count;for(int j=0;j<4;j++)vb.Add(new Vector3(bd[k+2*j],sol+.03f,-bd[k+2*j+1]));tb.AddRange(new[]{s1,s1+2,s1+1,s1,s1+3,s1+2});}
    var mb=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mb.SetVertices(vb);mb.SetTriangles(tb,0);mb.RecalculateNormals();temp.Add(mb);var gb=new GameObject("Passages",typeof(MeshFilter),typeof(MeshRenderer));gb.transform.SetParent(racine.transform,false);gb.GetComponent<MeshFilter>().sharedMesh=mb;var mw=GabianStyle.GabianArt.MakeLit(Color.white);temp.Add(mw);gb.GetComponent<MeshRenderer>().sharedMaterial=mw;
    foreach(Transform t in racine.transform)t.gameObject.hideFlags=HideFlags.DontSave;bilan+=n+" objets de mobilier ; ";}
   var soleil=new GameObject("Soleil",typeof(Light));temp.Add(soleil);var l=soleil.GetComponent<Light>();l.type=LightType.Directional;l.intensity=1.6f;l.shadows=LightShadows.Soft;soleil.transform.rotation=Quaternion.Euler(30,345,0);
   foreach(var o in temp)o.hideFlags=HideFlags.DontSave;
   var ambiance=(RenderSettings.ambientMode,RenderSettings.ambientLight);var brouillard=RenderSettings.fog;RenderSettings.fog=false;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.55f,.57f,.6f);
   foreach(string entree in photos){string photo=entree;
    // "vue:nom,x,y,z,cap,tangage" : point de vue libre (repère scène vieux-port-3d), 1600 x 900, 50° vertical.
    JToken c;int[] taille;
    if(photo.StartsWith("vue:")){var v=photo.Substring(4).Split(',');var n=System.Globalization.CultureInfo.InvariantCulture;
     c=new JObject{["position"]=new JArray(float.Parse(v[1],n),float.Parse(v[2],n),float.Parse(v[3],n)),["cap"]=float.Parse(v[4],n),["tangage"]=float.Parse(v[5],n),["f"]=1800/2f/Mathf.Tan(25*Mathf.Deg2Rad)};
     taille=new[]{3200,1800};photo=v[0];}
    else{var calib=JObject.Parse(File.ReadAllText(Projet+"/travail/calibration-"+photo.Replace("commons-","")+".json"));c=calib["camera"];taille=calib["image"].ToObject<int[]>();}
    var pos=c["position"].ToObject<float[]>();float cap=(float)c["cap"]*Mathf.Deg2Rad,tan=(float)c["tangage"]*Mathf.Deg2Rad,rou=((float?)c["roulis"]??0)*Mathf.Deg2Rad,f=(float)c["f"];
    // Même base que scripts/camera.py (X est, Y nord, Z haut).
    var avant=new Vector3(Mathf.Sin(cap)*Mathf.Cos(tan),Mathf.Cos(cap)*Mathf.Cos(tan),Mathf.Sin(tan));var droite=new Vector3(Mathf.Cos(cap),-Mathf.Sin(cap),0);var haut=Vector3.Cross(droite,avant);
    haut=haut*Mathf.Cos(rou)-droite*Mathf.Sin(rou);
    var P=new Vector3(pos[0],pos[1],pos[2]);var U=unity(P);
    var go=new GameObject("Caméra "+photo,typeof(Camera));go.hideFlags=HideFlags.DontSave;temp.Add(go);var cam=go.GetComponent<Camera>();
    go.transform.SetPositionAndRotation(U,Quaternion.LookRotation(unity(P+avant)-U,unity(P+haut)-U));
    cam.fieldOfView=2*Mathf.Atan(taille[1]/2f/f)*Mathf.Rad2Deg;cam.nearClipPlane=.3f;cam.farClipPlane=3000;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.35f,.5f,.8f);
    int w=taille[0]/2,h=taille[1]/2;var rt=new RenderTexture(w,h,24);temp.Add(rt);cam.targetTexture=rt;cam.Render();
    RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);temp.Add(tex);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();RenderTexture.active=null;cam.targetTexture=null;
    string chemin=Projet+"/validation/unity-"+photo+".png";File.WriteAllBytes(chemin,tex.EncodeToPNG());bilan+=" · "+Path.GetFileName(chemin);
   }
   RenderSettings.ambientMode=ambiance.Item1;RenderSettings.ambientLight=ambiance.Item2;RenderSettings.fog=brouillard;
  }finally{foreach(var o in temp)if(o)Object.DestroyImmediate(o);}
  return bilan;
 }
}
