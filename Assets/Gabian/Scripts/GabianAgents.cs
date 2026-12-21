using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.AI;

namespace GabianStyle {
public partial class GabianGame {
 public GabianAgents agents;
 public void ConfigureAgents(string json){if(!agents){agents=new GameObject("Habitants IA").AddComponent<GabianAgents>();agents.game=this;}agents.Configure(json);}
 public void ApplyAgentActions(string json){agents?.Apply(json);}
 public void StopAgents(string unused){agents?.StopAll();}
 public void StopAgent(string id){agents?.StopOne(id);}
 public void WatchAgent(string id){if(agents)agents.watching=id;}
 public void SetAgentInput(string blocked){agentInputBlocked=blocked=="1";touchTurn=touchClimb=0;}
 public bool agentInputBlocked;
}

// Navigation and movement stay in the game; Codex chooses destinations and social actions.
public sealed partial class GabianAgents:MonoBehaviour {
 public GabianGame game; public string watching="";
 [Serializable]public class Config {public string id,name;}
 [Serializable]public class Configs {public Config[] agents;}
 [Serializable]public class Action {public int seq;public string id,action,target,speech,intention;public Order[] orders;}
 [Serializable]public class Order {public string action,target;public float seconds=10,turn;}
 [Serializable]public class VehicleOption {public string id,name,kind;public float distance;public bool occupied;}
 [Serializable]public class Actions {public Action[] actions;}
 [Serializable]public class Destination {public string id,name;public float x,y,z,distance;public bool visited;public Vector3 Position=>new Vector3(x,y,-z);}
 [Serializable]public class Person {public string id,name;public float distance;}
 [Serializable]public class Observation {public string id,status,location;public Destination[] destinations;public Person[] people;public float x,y,z,screenX,screenY;public bool visible,available,moving;public string mode,result,vehicle;public string[] capabilities;public VehicleOption[] vehicles;public int queue;public int actionSeq,resultSeq,steps;public float distanceTravelled,speed;public bool nitro,drifting,running,airborne;public string order;}
 [Serializable]public class Report {public bool playing;public string navigation;public Observation[] agents;public float width,height;}
 sealed class Resident {
  public Queue<Order> orders=new Queue<Order>();public Order order;public float orderElapsed;public string rideKind="human";public TierVehicle ride;public HarborVessel boat;public CarState car;public ScooterState scooter;public Component claimed;public bool wasJumping;
  public Config config;public FootController foot;public bool spawned,stopped;public string status="Préparation des chemins",target="",mode="explore";public Destination goal;public string result="";public int actionSeq,resultSeq,steps;public float distanceTravelled,motorAccumulator;public Dictionary<Vector2Int,int> visits=new Dictionary<Vector2Int,int>();public Dictionary<string,Destination> known=new Dictionary<string,Destination>();
  public float repathAt,stuckAt;public Vector3 last;public Vector3[] corners=new Vector3[0];public int corner;
  public List<Destination> destinations=new List<Destination>();public HashSet<string> visited=new HashSet<string>();
 }
 readonly Dictionary<string,Resident> residents=new Dictionary<string,Resident>();
 NavMeshData data;NavMeshDataInstance instance;AsyncOperation building;Mesh navigationMesh;Vector3 center;float buildAt,reportAt;int lastSeq,navRevision=-1;bool halted;
 string navigation="Préparation des chemins";StreetLocator streets;
#if UNITY_WEBGL && !UNITY_EDITOR
 [DllImport("__Internal")]static extern void GabianAgentsReport(string json);
#endif
 public void Configure(string json){
  Configs packet;try{packet=JsonUtility.FromJson<Configs>(json);}catch{return;}if(packet?.agents==null||packet.agents.Length>12||!game.humanPrefab)return;
  Clear();halted=false;lastSeq=0;
  foreach(var c in packet.agents){if(string.IsNullOrEmpty(c.id)||residents.ContainsKey(c.id))continue;var model=Instantiate(game.humanPrefab);model.name="Agent IA · "+c.name;var foot=model.GetComponent<FootController>();if(!foot){Destroy(model);continue;}model.SetActive(false);if(!foot.aimCamera){var eye=new GameObject("Regard de l’habitant").AddComponent<Camera>();eye.enabled=false;eye.transform.SetParent(model.transform,false);eye.transform.localPosition=Vector3.up*1.6f;foot.aimCamera=eye;}residents[c.id]=new Resident{config=c,foot=foot};}
  buildAt=0;
 }
 public void Apply(string json){
  Actions packet;try{packet=JsonUtility.FromJson<Actions>(json);}catch{return;}if(packet?.actions==null)return;
  foreach(var action in packet.actions){if(action.seq<=lastSeq)continue;lastSeq=action.seq;if(!residents.TryGetValue(action.id,out var r))continue;
   if(action.action=="stop"){r.stopped=true;r.mode="wait";r.status=action.intention;r.orders.Clear();r.order=null;HaltVehicle(r);r.foot.Pause(true);continue;}
   if(halted||r.stopped)continue;
   if(action.action=="cancel"){r.orders.Clear();r.order=null;r.mode="wait";r.corners=new Vector3[0];HaltVehicle(r);continue;}
   if(action.action=="plan"){if(action.orders==null||action.orders.Length==0)continue;r.orders.Clear();foreach(var order in action.orders.Take(6))r.orders.Enqueue(order);r.order=null;NextOrder(r);continue;}

   // Speech is independent of locomotion: a reply must not cancel a walk.
   if(action.action=="speak")continue;
   if(action.action=="move"&&r.mode=="move"&&r.target==action.target)continue;
   r.mode=action.action;r.target=action.target;r.status=action.intention;r.repathAt=0;r.corners=new Vector3[0];r.actionSeq=action.seq;r.result="";r.goal=null;
   if(action.action=="move"&&r.known.TryGetValue(action.target,out var goal))r.goal=goal;
   if(action.action=="move"&&r.goal==null){r.mode="explore";r.status="Choix périmé : nouvel essai local";}
  }
 }
 public void StopAll(){halted=true;watching="";foreach(var r in residents.Values){r.stopped=true;r.mode="wait";r.orders.Clear();r.order=null;HaltVehicle(r);r.foot.Pause(true);}}
 public void StopOne(string id){if(residents.TryGetValue(id,out var r)){r.stopped=true;r.mode="wait";r.orders.Clear();r.order=null;HaltVehicle(r);r.foot.Pause(true);}}
 void Clear(){watching="";foreach(var r in residents.Values){ReleaseVehicle(r);if(r.foot)Destroy(r.foot.gameObject);}residents.Clear();}
 void OnDestroy(){Clear();if(building!=null&&!building.isDone)NavMeshBuilder.Cancel(data);instance.Remove();if(data)Destroy(data);if(navigationMesh)Destroy(navigationMesh);}
 void BuildNavigation(){
  if(building!=null&&!building.isDone)return;
  var player=new Vector3(game.state.x,game.world.GroundHeight(game.state.x,game.state.z),-game.state.z);
  if(data&&(player-center).sqrMagnitude<70*70&&(game.world.Revision==navRevision||Time.unscaledTime<buildAt))return;
  center=player;navRevision=game.world.Revision;buildAt=Time.unscaledTime+25;
  var sources=new List<NavMeshBuildSource>();
  var bounds=new Bounds(center,new Vector3(340,250,340));
  NavMeshBuilder.CollectSources(bounds,~0,NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
  sources.RemoveAll(s=>(s.sourceObject is Mesh mesh&&!mesh.isReadable)||(s.component&&(s.component is CharacterController||s.component.GetComponentInParent<FootController>()||s.component.GetComponentInParent<TierVehicle>()||s.component.GetComponentInParent<GabianArt>()||(s.component is Collider c&&SceneryCollision.IsSea(c)))));
  // Streamed display meshes release their CPU vertices. Build a bounded readable
  // height mesh from retained IGN heights instead of retaining the entire city's meshes.
  if(navigationMesh)Destroy(navigationMesh);navigationMesh=WalkMesh(center);
  sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Mesh,sourceObject=navigationMesh,transform=Matrix4x4.identity,area=0});
  if(!data)data=new NavMeshData(0);
  var settings=NavMesh.GetSettingsByID(0);settings.agentRadius=.4f;settings.agentHeight=1.8f;settings.agentClimb=.4f;settings.agentSlope=40;settings.overrideVoxelSize=true;settings.voxelSize=.2f;
  building=NavMeshBuilder.UpdateNavMeshDataAsync(data,settings,sources,bounds);navigation="Préparation des chemins";
 }
 Mesh WalkMesh(Vector3 origin){
  const int n=133;const float spacing=2.5f;var vertices=new Vector3[n*n];var valid=new bool[n*n];var triangles=new List<int>();
  for(int z=0;z<n;z++)for(int x=0;x<n;x++){int k=z*n+x;float px=origin.x+(x-(n-1)*.5f)*spacing,pz=origin.z+(z-(n-1)*.5f)*spacing;float y=game.world.GroundHeight(px,-pz);vertices[k]=new Vector3(px,y,pz);valid[k]=game.world.HasGround(px,-pz)&&game.world.Contains(px,-pz)&&game.world.Driveable(px,-pz,y)&&game.world.Height(px,-pz,true)-y<1.6f;}
  for(int z=0;z<n-1;z++)for(int x=0;x<n-1;x++){int a=z*n+x,b=a+1,c=a+n,d=c+1;if(valid[a]&&valid[b]&&valid[c])triangles.AddRange(new[]{a,c,b});if(valid[b]&&valid[c]&&valid[d])triangles.AddRange(new[]{b,c,d});}
  var mesh=new Mesh{name="Chemins IA locaux"};mesh.vertices=vertices;mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();return mesh;
 }
 bool Sample(Vector3 desired,float radius,out Vector3 position){position=Vector3.zero;if(!NavMesh.SamplePosition(desired,out var hit,radius,NavMesh.AllAreas))return false;
  var p=hit.position;if(!game.world.HasGround(p.x,-p.z)||!game.world.Driveable(p.x,-p.z,p.y)||Mathf.Abs(p.y-game.world.GroundHeight(p.x,-p.z,p.y))>2)return false;position=p;return true;}
 bool Spawn(Resident r,int index){
  var origin=new Vector3(game.state.x,game.world.GroundHeight(game.state.x,game.state.z),-game.state.z);
  for(int i=0;i<40;i++){float angle=(i*137.5f+index*47)*Mathf.Deg2Rad;float radius=5+Mathf.Floor(i/8f)*25;var p=origin+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*radius;p.y=game.world.GroundHeight(p.x,-p.z);
   if(!Sample(p,8,out var spawn))continue;r.foot.gameObject.SetActive(true);r.foot.Spawn(spawn.x,-spawn.z,spawn.y+.15f,angle);r.spawned=true;r.last=spawn;r.stuckAt=Time.time;r.status="Observe les environs";return true;
  }return false;
 }
 void Update(){
  if(!game||!game.world||!game.world.Ready||residents.Count==0)return;
  if(!halted&&game.started&&!game.sectorLoading){BuildNavigation();if(building!=null&&building.isDone){if(!instance.valid)instance=NavMesh.AddNavMeshData(data);navigation="Chemins locaux prêts";}}
  int i=0;foreach(var r in residents.Values){if(!r.spawned&&!halted&&building!=null&&building.isDone)Spawn(r,i++);if(!r.spawned)continue;
   bool paused=halted||r.stopped||!game.started||game.paused||game.sectorLoading;r.foot.Pause(paused);if(paused){HaltVehicle(r);continue;}
   var p=r.foot.transform.position;if(!game.world.HasGround(p.x,-p.z)||Vector2.Distance(new Vector2(p.x,p.z),new Vector2(game.state.x,-game.state.z))>150){r.status="Attend le retour du joueur et du terrain";HaltVehicle(r);continue;}
   var before=r.foot.transform.position;r.motorAccumulator+=Mathf.Min(Time.deltaTime,.25f);
   while(r.motorAccumulator>=1f/60){Execute(r,1f/60);r.motorAccumulator-=1f/60;}r.distanceTravelled+=Vector2.Distance(new Vector2(before.x,before.z),new Vector2(r.foot.transform.position.x,r.foot.transform.position.z));
  }
  if(Time.unscaledTime>=reportAt){reportAt=Time.unscaledTime+1;ReportNow();}
 }
 void Result(Resident r,string value){r.result=value;r.resultSeq++;r.status=value;}
 void Move(Resident r,float dt){
  if(r.mode!="move"&&r.mode!="follow"&&r.mode!="explore"){r.foot.Step(0,0,false,false,dt,game.world);return;}
  var p=r.foot.transform.position;Vector3 target=p;bool directed=false;
  if(r.mode=="follow"){
   if(r.target=="player")target=new Vector3(game.state.x,game.state.altitude,-game.state.z);
   else if(residents.TryGetValue(r.target,out var other)&&other.spawned)target=other.foot.transform.position;
   else{r.mode="explore";Result(r,"Personne perdue de vue : explorer à proximité");}
   if(r.mode=="follow"&&Vector3.Distance(p,target)<3){r.foot.Step(0,0,false,false,dt,game.world);return;}directed=r.mode=="follow";
  }else if(r.mode=="move"&&r.goal!=null){target=r.goal.Position;directed=true;
   if(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(target.x,target.z))<1.6f){r.visited.Add(r.target);r.mode="wait";Result(r,"Arrivée confirmée : "+r.goal.name);return;}
  }
  while(r.corner<r.corners.Length&&Vector2.Distance(new Vector2(p.x,p.z),new Vector2(r.corners[r.corner].x,r.corners[r.corner].z))<.65f)r.corner++;
  if(r.corner>=r.corners.Length){
   if(r.corners.Length>0){r.steps++;var cell=new Vector2Int(Mathf.RoundToInt(p.x/5),Mathf.RoundToInt(p.z/5));r.visits.TryGetValue(cell,out int visits);r.visits[cell]=visits+1;}
   if(Time.time<r.repathAt){r.foot.Step(0,0,false,false,dt,game.world);return;}
   if(!NextStep(r,p,target,directed)){r.repathAt=Time.time+5;r.corners=new Vector3[0];r.corner=0;if(r.result!="Aucun passage local : nouvel essai")Result(r,"Aucun passage local : nouvel essai");r.foot.Step(0,0,false,false,dt,game.world);return;}
   r.stuckAt=Time.time;r.last=p;
  }
  var delta=r.corners[r.corner]-p;float wanted=Mathf.Atan2(delta.x,delta.z);float angle=Mathf.DeltaAngle(r.foot.heading*Mathf.Rad2Deg,wanted*Mathf.Rad2Deg)*Mathf.Deg2Rad;
  r.foot.Step(Mathf.Abs(angle)<.9f?1:0,Mathf.Clamp(angle*3,-1,1),r.order?.action=="run",false,dt,game.world);
  if(Mathf.Abs(angle)>.9f){r.stuckAt=Time.time;r.last=p;}
  if((p-r.last).sqrMagnitude>.5f){r.last=p;r.stuckAt=Time.time;}else if(Time.time-r.stuckAt>8){if(r.corners.Length>0){var end=r.corners[r.corners.Length-1];var failed=new Vector2Int(Mathf.RoundToInt(end.x/5),Mathf.RoundToInt(end.z/5));r.visits.TryGetValue(failed,out int attempts);r.visits[failed]=attempts+3;}r.corners=new Vector3[0];r.corner=0;r.repathAt=Time.time+1;Result(r,"Obstacle rencontré : changer d'angle localement");}
 }
 bool NextStep(Resident r,Vector3 p,Vector3 target,bool directed){
  if(!Sample(p,3,out var start))return false;Vector3[] best=null;float bestScore=float.PositiveInfinity;
  float heading=directed?Mathf.Atan2(target.x-p.x,target.z-p.z):r.foot.heading;
  foreach(float offset in new[]{0f,45f,-45f,90f,-90f,135f,-135f,180f}){
   float angle=heading+offset*Mathf.Deg2Rad;float distance=directed?Mathf.Min(8,Vector2.Distance(new Vector2(p.x,p.z),new Vector2(target.x,target.z))):8;
   var desired=p+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*distance;desired.y=game.world.GroundHeight(desired.x,-desired.z);
   if(!Sample(desired,2.5f,out var end))continue;var path=new NavMeshPath();if(!NavMesh.CalculatePath(start,end,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete||path.corners.Length<2)continue;
   float length=0;for(int k=1;k<path.corners.Length;k++)length+=Vector3.Distance(path.corners[k-1],path.corners[k]);if(length>16||length<1)continue;
   var cell=new Vector2Int(Mathf.RoundToInt(end.x/5),Mathf.RoundToInt(end.z/5));r.visits.TryGetValue(cell,out int visits);
   float score=visits*12+Mathf.Abs(offset)*.015f+(directed?Vector2.Distance(new Vector2(end.x,end.z),new Vector2(target.x,target.z)):UnityEngine.Random.value*.5f);
   if(score>=bestScore)continue;bestScore=score;best=path.corners;
  }
  if(best==null)return false;r.corners=best;r.corner=1;r.repathAt=Time.time;r.result="";r.status=directed?"Petit pas vers la cible":"Exploration locale · essai "+(r.steps+1);return true;
 }
 void Destinations(Resident r){
  var p=r.foot.transform.position;var candidates=new List<Destination>();
  if(game.world.manifest?.landmarks!=null)foreach(var place in game.world.manifest.landmarks){var point=new Vector3(place.x,0,-place.z);if(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(point.x,point.z))>110)continue;point.y=game.world.GroundHeight(place.x,place.z);if(Sample(point,10,out var found))candidates.Add(new Destination{id=place.key,name=place.name,x=found.x,y=found.y,z=-found.z});if(candidates.Count>=6)break;}
  for(int i=0;i<8;i++){float angle=i*Mathf.PI/4;var point=p+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*8;point.y=game.world.GroundHeight(point.x,-point.z);if(Sample(point,7,out var found))candidates.Add(new Destination{id="walk-"+Mathf.RoundToInt(found.x/5)+"-"+Mathf.RoundToInt(found.z/5),name="Essai local · direction "+(i+1),x=found.x,y=found.y,z=-found.z});}
  // Keep the active destination stable while new observations arrive.
  var active=r.destinations.Find(d=>d.id==r.target);if(active!=null&&!candidates.Exists(d=>d.id==active.id))candidates.Insert(0,active);
  r.destinations=candidates.Take(12).ToList();if(r.known.Count>128)r.known.Clear();foreach(var d in r.destinations)r.known[d.id]=d;
 }
 public void ReportNow(){
  var observations=new List<Observation>();foreach(var r in residents.Values){if(!r.spawned||r.stopped)continue;Destinations(r);var vehicles=VehicleOptions(r);var p=r.foot.transform.position;var people=new List<Person>();
   var player=new Vector3(game.state.x,game.state.altitude,-game.state.z);float distance=Vector3.Distance(p,player);if(distance<=35)people.Add(new Person{id="player",name="Toi",distance=distance});
   foreach(var other in residents.Values)if(other!=r&&other.spawned){distance=Vector3.Distance(p,other.foot.transform.position);if(distance<=35)people.Add(new Person{id=other.config.id,name=other.config.name,distance=distance});}
   if(streets==null)streets=new StreetLocator();var screen=game.flightCamera.WorldToScreenPoint(p+Vector3.up*2.1f);observations.Add(new Observation{id=r.config.id,status=r.status,mode=r.mode,order=r.order?.action??"",speed=r.car?.speed??r.scooter?.speed??r.foot.speed,nitro=r.order?.action=="nitro",drifting=r.order?.action=="drift",running=r.foot.running,airborne=r.foot.airborne,vehicle=r.rideKind,capabilities=Capabilities(r),vehicles=vehicles,queue=r.orders.Count+(r.order!=null?1:0),moving=r.mode=="explore"||r.mode=="move"||r.mode=="follow",result=r.result,actionSeq=r.actionSeq,resultSeq=r.resultSeq,steps=r.steps,distanceTravelled=r.distanceTravelled,location=streets.Locate(p.x,-p.z),x=p.x,y=p.y,z=-p.z,available=game.world.HasGround(p.x,-p.z)&&Vector2.Distance(new Vector2(p.x,p.z),new Vector2(game.state.x,-game.state.z))<=150,destinations=r.destinations.Select(d=>new Destination{id=d.id,name=d.name,visited=r.visited.Contains(d.id),distance=Vector3.Distance(p,d.Position),x=d.x,y=d.y,z=d.z}).ToArray(),people=people.ToArray(),screenX=screen.x,screenY=Screen.height-screen.y,visible=screen.z>0&&screen.x>0&&screen.x<Screen.width&&screen.y>0&&screen.y<Screen.height});
  }
#if UNITY_WEBGL && !UNITY_EDITOR
  GabianAgentsReport(JsonUtility.ToJson(new Report{playing=!halted&&game.started&&!game.paused&&!game.sectorLoading,navigation=navigation,agents=observations.ToArray(),width=Screen.width,height=Screen.height}));
#endif
 }
 void LateUpdate(){if(string.IsNullOrEmpty(watching)||!residents.TryGetValue(watching,out var r)||!r.spawned)return;var pivot=r.foot.transform.position+Vector3.up*1.6f;var desired=pivot-r.foot.transform.forward*5+Vector3.up*2;if(Physics.Linecast(pivot,desired,out var hit)&&!hit.transform.IsChildOf(r.foot.transform))desired=hit.point+hit.normal*.3f;game.flightCamera.transform.position=desired;game.flightCamera.transform.LookAt(pivot);game.flightCamera.fieldOfView=65;}
}
}
