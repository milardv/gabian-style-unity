using System;using System.Collections.Generic;using System.Linq;using UnityEngine;using UnityEngine.Rendering;
namespace GabianStyle {
public class StreetLighting:MonoBehaviour {
 [Serializable]class Position {public string id;public float x,z,heading;}
 [Serializable]class Data {public Position[] lamps;}
 class Fixture {public Transform root;public GameObject model;public MeshRenderer bulb,pool;public Mesh poolMesh;public Position position;public bool groundVisible;}
 public GabianGame game;public GameObject prefab;public Material haloMaterial,poolMaterial;
 Position[] positions;Vector3 bulbOffset;Mesh quad;readonly Dictionary<string,Fixture> fixtures=new Dictionary<string,Fixture>();Light[] lights;float refresh=2,lastNight=-1;
 void Start(){
  var data=Resources.Load<TextAsset>("StreetLamps");positions=data?JsonUtility.FromJson<Data>(data.text).lamps:new Position[0];positions=System.Array.FindAll(positions,p=>!MobilierVieuxPort.DansPerimetre(p.x,p.z));bulbOffset=prefab.GetComponent<StreetLamp>().bulb;
  quad=new Mesh{name="Halo de lampadaire"};quad.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0)};quad.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};quad.triangles=new[]{0,2,1,1,2,3};quad.RecalculateBounds();
  // Billboards expand in the shader at distance. Keep conservative CPU culling bounds.
  quad.bounds=new Bounds(Vector3.zero,Vector3.one*15);
  lights=new Light[Application.isMobilePlatform?4:8];for(int i=0;i<lights.Length;i++){var light=new GameObject("Éclairage de rue proche").AddComponent<Light>();light.transform.SetParent(transform);light.type=LightType.Spot;light.color=new Color(1,.79f,.51f);light.range=36;light.spotAngle=125;light.innerSpotAngle=95;light.shadows=LightShadows.None;light.transform.rotation=Quaternion.Euler(90,0,0);light.enabled=false;lights[i]=light;}
 }
 Vector2 lastCenter=new Vector2(float.MaxValue,0);int lastRevision=-1;
 void Update(){if(!game.world.Ready||positions==null||!prefab)return;refresh+=Time.unscaledDeltaTime;if(refresh>1.5f){refresh=0;var center=new Vector2(game.state.x,game.state.z);
  // Même sélection tant que le joueur reste à moins de 30 m et que le terrain est inchangé.
  if((center-lastCenter).sqrMagnitude>=30*30||lastRevision!=game.world.Revision){lastCenter=center;lastRevision=game.world.Revision;Refresh();}}float night=game.timeOfDay.night;if(Mathf.Abs(night-lastNight)>.001f){lastNight=night;foreach(var f in fixtures.Values)Visibility(f);}foreach(var l in lights){l.intensity=85f*night;l.enabled=night>.01f&&l.transform.position.y>-9000;}}
 MeshRenderer MeshObject(string name,Transform parent,Mesh mesh,Material material){var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return r;}
 void Refresh(){
  Vector2 center=new Vector2(game.state.x,game.state.z);int limit=Application.isMobilePlatform?192:384;
  var wanted=positions.Where(p=>Mathf.Abs(p.x-center.x)<1100&&Mathf.Abs(p.z-center.y)<1100).OrderBy(p=>(new Vector2(p.x,p.z)-center).sqrMagnitude).Where(Valid).Take(limit).ToArray();var keep=new HashSet<string>(wanted.Select(p=>p.id));
  foreach(var id in fixtures.Keys.Where(id=>!keep.Contains(id)).ToArray()){var f=fixtures[id];Destroy(f.root.gameObject);Destroy(f.poolMesh);fixtures.Remove(id);}
  int models=0,maxModels=Application.isMobilePlatform?24:48,pools=0,maxPools=Application.isMobilePlatform?64:128;
  foreach(var p in wanted){if(!fixtures.TryGetValue(p.id,out var f)){
    var root=new GameObject("Lampadaire — "+p.id).transform;root.SetParent(transform);f=new Fixture{root=root,position=p};
    f.bulb=MeshObject("Ampoule et halo",root,quad,haloMaterial);f.bulb.transform.localPosition=bulbOffset;
    f.poolMesh=new Mesh{name="Lumière sur la chaussée"};f.pool=MeshObject("Halo au sol",root,f.poolMesh,poolMaterial);fixtures[p.id]=f;
   }
   f.root.SetPositionAndRotation(new Vector3(p.x,game.world.Height(p.x,p.z)+.025f,-p.z),Quaternion.Euler(0,p.heading,0));
   bool close=Vector2.Distance(new Vector2(p.x,p.z),center)<220&&models<maxModels;
   if(close){models++;if(!f.model)f.model=Instantiate(prefab,f.root);}else if(f.model){Destroy(f.model);f.model=null;}
   f.groundVisible=Vector2.Distance(new Vector2(p.x,p.z),center)<450&&pools<maxPools;if(f.groundVisible){pools++;GroundPool(f);}Visibility(f);
  }
  var nearby=fixtures.Values.Select(f=>f.bulb.transform.position).Where(p=>new Vector2(p.x-game.state.x,p.z+game.state.z).sqrMagnitude<180*180).OrderBy(p=>new Vector2(p.x-game.state.x,p.z+game.state.z).sqrMagnitude).Take(lights.Length).ToArray();
  for(int i=0;i<lights.Length;i++)lights[i].transform.position=i<nearby.Length?nearby[i]:Vector3.down*10000;
 }
 bool Valid(Position p){var w=game.world;return !w.TunnelAccess(p.x,p.z)&&w.HasGround(p.x,p.z)&&w.Contains(p.x,p.z)&&!w.IsWater(p.x,p.z)&&w.Height(p.x,p.z,true)-w.Height(p.x,p.z)<1&&Mathf.Abs(w.Height(p.x+.35f,p.z)-w.Height(p.x-.35f,p.z))<.5f&&Mathf.Abs(w.Height(p.x,p.z+.35f)-w.Height(p.x,p.z-.35f))<.5f;}
 void Visibility(Fixture f){bool on=game.timeOfDay.night>.01f;f.bulb.enabled=on;f.pool.enabled=on&&f.groundVisible;}
 void GroundPool(Fixture f){
  const int sides=20;var v=new Vector3[sides+1];var uv=new Vector2[v.Length];var indices=new int[sides*3];Vector3 center=bulbOffset;center.y=0;
  for(int i=0;i<v.Length;i++){float angle=i==0?0:(i-1)*Mathf.PI*2/sides;Vector3 local=center+(i==0?Vector3.zero:new Vector3(Mathf.Cos(angle)*14,0,Mathf.Sin(angle)*14));Vector3 world=f.root.TransformPoint(local);world.y=(game.world.HasGround(world.x,-world.z)?game.world.Height(world.x,-world.z):f.root.position.y)+.04f;v[i]=f.root.InverseTransformPoint(world);uv[i]=i==0?Vector2.one*.5f:new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*.5f+Vector2.one*.5f;if(i>0){int k=(i-1)*3;indices[k]=0;indices[k+1]=i==sides?1:i+1;indices[k+2]=i;}}
  f.poolMesh.Clear();f.poolMesh.vertices=v;f.poolMesh.uv=uv;f.poolMesh.triangles=indices;f.poolMesh.RecalculateBounds();
 }
 void OnDestroy(){if(quad)Destroy(quad);foreach(var f in fixtures.Values)if(f.poolMesh)Destroy(f.poolMesh);}
}
}
