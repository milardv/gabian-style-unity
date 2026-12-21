using System.Collections.Generic;using UnityEngine;
namespace GabianStyle {
// Mobilier urbain et marquages réels du Vieux-Port (projet vieux-port-3d, positions OpenStreetMap ODbL, hauteurs LiDAR) :
// bornes, lampadaires, bancs, arbres, feux, bornes à incendie… dessinés par instanciation GPU, passages piétons et
// bordures construits par tuiles de 100 m sur la chaussée du jeu autour du joueur.
public sealed class MobilierVieuxPort:MonoBehaviour {
 [System.Serializable] class Modele{public string nom;public float[] sommets;public int[] triangles;public float[] couleur;}
 [System.Serializable] class Instance{public string t;public float x,z,yaw,dz;public float[] s;}
 [System.Serializable] class Bordure{public float[] pts;}
 [System.Serializable] class Donnees{public Modele[] modeles;public Instance[] instances;public float[] bandes;public Bordure[] bordures;public float[] perimetre;}
 static Vector2[] perimetre;
 // Périmètre (x, z jeu) où le mobilier relevé remplace les lampadaires générés le long des routes.
 public static bool DansPerimetre(float x,float z){
  if(perimetre==null){var t=Resources.Load<TextAsset>("MobilierVieuxPort");var p=t?JsonUtility.FromJson<Donnees>(t.text).perimetre:null;perimetre=new Vector2[p==null?0:p.Length/2];for(int i=0;i<perimetre.Length;i++)perimetre[i]=new Vector2(p[2*i],p[2*i+1]);}
  bool dedans=false;for(int i=0,j=perimetre.Length-1;i<perimetre.Length;j=i++){var a=perimetre[i];var b=perimetre[j];if((a.y>z)!=(b.y>z)&&x<(b.x-a.x)*(z-a.y)/(b.y-a.y)+a.x)dedans=!dedans;}return dedans;
 }
 public MarseilleWorld world;public Transform viewer;
 const float Portee=450,Tuile=100;
 class Lot{public Mesh mesh;public Material mat;public List<Instance> items=new List<Instance>();public Matrix4x4[] visibles=new Matrix4x4[0];public int n;}
 readonly Dictionary<string,Lot> lots=new Dictionary<string,Lot>();
 readonly Dictionary<Vector2Int,GameObject> tuiles=new Dictionary<Vector2Int,GameObject>();
 readonly Dictionary<Vector2Int,List<Vector2[]>> segments=new Dictionary<Vector2Int,List<Vector2[]>>();   // [a,b,épaisseur/hauteur]
 Material blanc,granit;float prochain;
 void Start(){
  var texte=Resources.Load<TextAsset>("MobilierVieuxPort");if(!texte){enabled=false;return;}
  var d=JsonUtility.FromJson<Donnees>(texte.text);
  foreach(var m in d.modeles){var v=new Vector3[m.sommets.Length/3];for(int i=0;i<v.Length;i++)v[i]=new Vector3(m.sommets[3*i],m.sommets[3*i+1],m.sommets[3*i+2]);
   var mesh=new Mesh{name=m.nom,vertices=v,triangles=m.triangles};mesh.RecalculateNormals();mesh.RecalculateBounds();
   var mat=GabianArt.MakeLit(new Color(m.couleur[0],m.couleur[1],m.couleur[2]).gamma);mat.enableInstancing=true;lots[m.nom]=new Lot{mesh=mesh,mat=mat};}
  foreach(var i in d.instances)if(lots.TryGetValue(i.t,out var lot))lot.items.Add(i);
  blanc=GabianArt.MakeLit(new Color(.82f,.82f,.80f));granit=GabianArt.MakeLit(new Color(.62f,.61f,.58f));
  // Bandes de passage : 4 coins (x,z) par bande ; bordures : polylignes. Rangées par tuile.
  for(int k=0;k+7<d.bandes.Length;k+=8){var c=new Vector2[4];for(int j=0;j<4;j++)c[j]=new Vector2(d.bandes[k+2*j],d.bandes[k+2*j+1]);Ajouter(c[0],new[]{c[0],c[1],c[2],c[3],Vector2.zero});}
  foreach(var b in d.bordures)for(int k=0;k+3<b.pts.Length;k+=2){var a=new Vector2(b.pts[k],b.pts[k+1]);var e=new Vector2(b.pts[k+2],b.pts[k+3]);if((e-a).sqrMagnitude>.04f)Ajouter(a,new[]{a,e,Vector2.one});}
 }
 void Ajouter(Vector2 p,Vector2[] forme){var cle=new Vector2Int(Mathf.FloorToInt(p.x/Tuile),Mathf.FloorToInt(p.y/Tuile));if(!segments.TryGetValue(cle,out var l))segments[cle]=l=new List<Vector2[]>();l.Add(forme);}
 float Sol(float x,float z)=>world.GroundHeight(x,z);
 void Update(){
  if(!world||!viewer)return;var ici=new Vector2(viewer.position.x,-viewer.position.z);
  if(Time.time>=prochain){prochain=Time.time+.5f;
   foreach(var lot in lots.Values){var liste=new List<Matrix4x4>();foreach(var i in lot.items){var p=new Vector2(i.x,i.z);if((p-ici).sqrMagnitude>Portee*Portee||!world.HasGround(i.x,i.z))continue;
     liste.Add(Matrix4x4.TRS(new Vector3(i.x,Sol(i.x,i.z)+i.dz,-i.z),Quaternion.Euler(0,i.yaw,0),new Vector3(i.s[0],i.s[2],i.s[1])));}lot.visibles=liste.ToArray();lot.n=liste.Count;}
   var proche=new Vector2Int(Mathf.FloorToInt(ici.x/Tuile),Mathf.FloorToInt(ici.y/Tuile));
   foreach(var cle in new List<Vector2Int>(segments.Keys)){bool voulu=Mathf.Abs(cle.x-proche.x)<=2&&Mathf.Abs(cle.y-proche.y)<=2;
    if(voulu&&!tuiles.ContainsKey(cle)&&world.HasGround((cle.x+.5f)*Tuile,(cle.y+.5f)*Tuile))tuiles[cle]=Construire(cle);
    else if(!voulu&&tuiles.TryGetValue(cle,out var go)){if(go){Destroy(go.GetComponent<MeshFilter>().sharedMesh);Destroy(go);}tuiles.Remove(cle);}}}
  foreach(var lot in lots.Values)for(int k=0;k<lot.n;k+=1023){int n=Mathf.Min(1023,lot.n-k);var rp=new RenderParams(lot.mat){shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On,receiveShadows=true};
   if(k==0&&n==lot.n)Graphics.RenderMeshInstanced(rp,lot.mesh,0,lot.visibles,n);else{var part=new Matrix4x4[n];System.Array.Copy(lot.visibles,k,part,0,n);Graphics.RenderMeshInstanced(rp,lot.mesh,0,part,n);}}
 }
 // Quadrilatère à sommets propres, orienté vers `vers` (normales explicites : pas de faces doublées qui s'annulent).
 static void Quad(List<Vector3> v,List<Vector3> n,List<int> t,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 vers){
  var nn=Vector3.Cross(b-a,d-a);if(Vector3.Dot(nn,vers)<0){var x=b;b=d;d=x;nn=-nn;}nn=nn.sqrMagnitude>1e-10f?nn.normalized:vers.normalized;
  int s=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);for(int k=0;k<4;k++)n.Add(nn);t.AddRange(new[]{s,s+3,s+2,s,s+2,s+1});
 }
 GameObject Construire(Vector2Int cle){
  var vb=new List<Vector3>();var nb_=new List<Vector3>();var tb=new List<int>();var vg=new List<Vector3>();var ng=new List<Vector3>();var tg=new List<int>();
  foreach(var f in segments[cle]){
   if(f.Length==5){var c=new Vector3[4];for(int j=0;j<4;j++)c[j]=new Vector3(f[j].x,Sol(f[j].x,f[j].y)+.03f,-f[j].y);Quad(vb,nb_,tb,c[0],c[1],c[2],c[3],Vector3.up);}
   else{var a=f[0];var b=f[1];var u=(b-a).normalized;var w=new Vector2(-u.y,u.x)*.1f;
    Vector3 H(Vector2 q,float dz)=>new Vector3(q.x,Sol(q.x,q.y)+dz,-q.y);
    Quad(vg,ng,tg,H(a-w,.15f),H(b-w,.15f),H(b+w,.15f),H(a+w,.15f),Vector3.up);
    var wo=new Vector3(w.x,0,-w.y);
    Quad(vg,ng,tg,H(a-w,-.05f),H(b-w,-.05f),H(b-w,.15f),H(a-w,.15f),-wo);
    Quad(vg,ng,tg,H(a+w,-.05f),H(b+w,-.05f),H(b+w,.15f),H(a+w,.15f),wo);}}
  // Sens des triangles : Quad produit l'ordre horaire vu depuis `vers` (convention Unity des faces avant).
  var go=new GameObject("Rue "+cle);go.transform.SetParent(transform,false);
  var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};int nb=vb.Count;var v=new List<Vector3>(vb);v.AddRange(vg);var n=new List<Vector3>(nb_);n.AddRange(ng);mesh.SetVertices(v);mesh.SetNormals(n);mesh.subMeshCount=2;
  mesh.SetTriangles(tb,0);var t2=new List<int>();foreach(var i in tg)t2.Add(i+nb);mesh.SetTriangles(t2,1);mesh.RecalculateBounds();
  go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=new[]{blanc,granit};return go;
 }
}
}
