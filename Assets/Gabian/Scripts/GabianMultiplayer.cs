using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
namespace GabianStyle {
[Serializable]public class MultiplayerState {
 public string vehicle="bird",model="",pose="Idle",sector="port";
 public float x,z,altitude,heading,pitch,roll,speed,flap,gear,flaps,power,trim,tilt,wheelie,steering;
 public bool playing,onGround,nitro;
 public Vector3 Position=>new Vector3(x,altitude,-z);
 public Quaternion Rotation=>Quaternion.Euler(-pitch*Mathf.Rad2Deg,heading*Mathf.Rad2Deg,-roll*Mathf.Rad2Deg);
 public bool Valid=>!float.IsNaN(x)&&!float.IsInfinity(x)&&Mathf.Abs(x)<30000&&!float.IsNaN(z)&&!float.IsInfinity(z)&&Mathf.Abs(z)<30000&&!float.IsNaN(altitude)&&!float.IsInfinity(altitude)&&altitude>=-30&&altitude<=6000&&!float.IsNaN(heading)&&!float.IsInfinity(heading);
}
[Serializable]public class MultiplayerPeer {public string id,name;public MultiplayerState state;}
[Serializable]public class MultiplayerPeers {public MultiplayerPeer[] players;}
[Serializable]public class MultiplayerLabel {public string id;public float x,y,distance;public bool visible;}
[Serializable]public class MultiplayerLabels {public float width,height;public MultiplayerLabel[] labels;}
public partial class GabianGame {
 public GabianMultiplayer multiplayer;
 public bool multiplayerInputBlocked;bool multiplayerWasPaused;
 public void SetMultiplayerUI(string value){bool blocked=value=="1";if(blocked==multiplayerInputBlocked)return;if(blocked){multiplayerWasPaused=paused;paused=true;touchTurn=touchClimb=0;nitro=boost=spray=wheelie=false;}else paused=multiplayerWasPaused;multiplayerInputBlocked=blocked;}
 void InitializeMultiplayer(){multiplayer=new GameObject("Joueurs du salon").AddComponent<GabianMultiplayer>();multiplayer.game=this;}
 public void SetMultiplayerPeers(string json){multiplayer?.Receive(json);}
 public void ClearMultiplayer(string unused){multiplayer?.Clear();}
 public void MeetMultiplayer(string json){if(sectorLoading||!world.Ready)return;MultiplayerState s;try{s=JsonUtility.FromJson<MultiplayerState>(json);}catch{return;}if(s==null||!s.Valid)return;StartCoroutine(MeetPlayer(s));}
 IEnumerator MeetPlayer(MultiplayerState s){
  if(transporter)transporter.ReleasePassenger();if(vehicle=="boat")marine.ReleaseBoat();if(aboard)DetachShip();ParkCar();ParkVespa();if(tierFleet.active)tierFleet.ParkForTransition();world.SetFootPhysics(false);
  float x=s.x-8,z=s.z+8;sectorLoading=true;vehicle="bird";firstPerson=false;lookYaw=lookPitch=0;touchTurn=touchClimb=0;nitro=boost=glide=spray=drifting=wheelie=false;accumulator=0;
  state=new FlightState{x=x,z=z,altitude=Mathf.Max(25,s.altitude+8),heading=s.heading};notice="On rejoint les amis…";
  yield return world.PrepareAt(x,z);sectorLoading=false;
  state.altitude=Mathf.Max(state.altitude,world.HasGround(x,z)?world.Height(x,z,true)+12:25);sector=s.sector;started=true;paused=multiplayerInputBlocked;if(multiplayerInputBlocked)multiplayerWasPaused=false;notice="";Pose(1);FollowCamera(10);
 }
}
public sealed class GabianMultiplayer:MonoBehaviour {
 public GabianGame game;
 readonly Dictionary<string,RemotePlayer> peers=new Dictionary<string,RemotePlayer>();
 float reportAt;public int Count=>peers.Count;
#if UNITY_WEBGL && !UNITY_EDITOR
 [DllImport("__Internal")]static extern void GabianMultiplayerState(string json);
 [DllImport("__Internal")]static extern void GabianMultiplayerLabels(string json);
#endif
 public void Receive(string json){
  MultiplayerPeers packet;try{packet=JsonUtility.FromJson<MultiplayerPeers>(json);}catch{return;}
  if(packet?.players==null||packet.players.Length>15)return;var keep=new HashSet<string>();
  foreach(var p in packet.players){if(p==null||string.IsNullOrEmpty(p.id)||p.id.Length>48||p.state==null||!p.state.Valid)continue;keep.Add(p.id);if(!peers.TryGetValue(p.id,out var remote)){remote=new RemotePlayer(game,p.id);peers[p.id]=remote;}remote.Set(p);}
  foreach(var id in new List<string>(peers.Keys))if(!keep.Contains(id)){peers[id].Dispose();peers.Remove(id);}
 }
 public MultiplayerLabel[] ScreenLabels(){var labels=new List<MultiplayerLabel>();foreach(var peer in peers.Values)labels.Add(peer.Label());return labels.ToArray();}
 public void Clear(){foreach(var p in peers.Values)p.Dispose();peers.Clear();}
 void OnDestroy(){Clear();}
 void LateUpdate(){
  if(!game||!game.world||!game.flightCamera)return;
  foreach(var p in peers.Values)p.Step(Time.unscaledDeltaTime);
  reportAt+=Time.unscaledDeltaTime;if(reportAt<.1f)return;reportAt=0;
#if UNITY_WEBGL && !UNITY_EDITOR
  if(game.started&&game.world.Ready&&!game.sectorLoading)GabianMultiplayerState(JsonUtility.ToJson(Sample()));
  var labels=new List<MultiplayerLabel>();foreach(var p in peers.Values)labels.Add(p.Label());GabianMultiplayerLabels(JsonUtility.ToJson(new MultiplayerLabels{width=Screen.width,height=Screen.height,labels=labels.ToArray()}));
#endif
 }
 public MultiplayerState Sample(){
  var s=game.state;var boat=game.vehicle=="boat"?game.marine.ActiveBoat:null;var position=boat?boat.transform.position:new Vector3(s.x,s.altitude,-s.z);var rotation=boat?boat.transform.rotation:Quaternion.Euler(-s.pitch*Mathf.Rad2Deg,s.heading*Mathf.Rad2Deg,-s.roll*Mathf.Rad2Deg);
  return new MultiplayerState{vehicle=game.vehicle,model=game.vehicle=="boat"?game.marine.ActiveModel.id:"",pose=game.foot?game.foot.pose:"Idle",sector=game.sector,x=position.x,z=-position.z,altitude=position.y,heading=rotation.eulerAngles.y*Mathf.Deg2Rad,pitch=-Mathf.DeltaAngle(0,rotation.eulerAngles.x)*Mathf.Deg2Rad,roll=-Mathf.DeltaAngle(0,rotation.eulerAngles.z)*Mathf.Deg2Rad,speed=s.speed*3.6f,flap=s.flap,playing=game.started&&!game.paused,onGround=game.aircraft?.onGround??false,gear=game.aircraft?.gear??1,flaps=game.aircraft?.flaps??0,power=game.vehicle=="plane"?(game.aircraft?.throttle??0)*100:0,trim=game.marine.MotorState?.trim??0,tilt=game.marine.MotorState?.tilt??0,nitro=s.nitro,wheelie=game.scooter?.wheelieAngle??0,steering=game.car?.steering??0};
 }
 sealed class RemotePlayer {
  readonly GabianGame game;readonly string id;GameObject root,art,human;MultiplayerPeer peer;string modelKey="";GabianArt bird;AircraftRig aircraft;CarVehicle car;TierVehicle ride;HistoricSloop sail;MotorBoatRig motor;HarborModel boatModel;Animation animation;
  public RemotePlayer(GabianGame owner,string playerId){game=owner;id=playerId;root=new GameObject("Joueur distant "+id);}
  public void Set(MultiplayerPeer p){bool first=peer==null;peer=p;if(first||Vector3.Distance(root.transform.position,p.state.Position)>80)root.transform.SetPositionAndRotation(p.state.Position,p.state.Rotation);}
  void Strip(GameObject go){foreach(var c in go.GetComponentsInChildren<Collider>(true))c.enabled=false;foreach(var r in go.GetComponentsInChildren<Rigidbody>(true)){r.isKinematic=true;r.detectCollisions=false;}foreach(var b in go.GetComponentsInChildren<MonoBehaviour>(true))b.enabled=b is GabianArt||b is TierRider||b is VespaRider;foreach(var r in go.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=false;}
  GameObject Clone(GameObject source){if(!source)return null;var go=UnityEngine.Object.Instantiate(source,root.transform);go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.identity;Strip(go);go.SetActive(true);return go;}
  void Model(MultiplayerState s){
   var key=s.vehicle+":"+s.model;if(key==modelKey)return;modelKey=key;if(art)Drop(art);if(human)Drop(human);bird=null;aircraft=null;car=null;ride=null;sail=null;motor=null;boatModel=null;animation=null;
   switch(s.vehicle){
    case "human":art=Clone(game.humanPrefab);animation=art?art.GetComponent<Animation>():null;break;
    case "tier":art=Clone(game.tierPrefab);break;
    case "scooter":art=Clone(game.vespaPrefab);break;
    case "car":art=Clone(game.mustangPrefab);car=art?art.GetComponent<CarVehicle>():null;break;
    case "plane":art=Clone(Resources.Load<GameObject>("AvionSaintExupery"));aircraft=art?art.GetComponent<AircraftRig>():null;aircraft?.Initialize();break;
    case "sailboat":art=Clone(game.historicSloopPrefab);sail=art?art.GetComponent<HistoricSloop>():null;break;
    case "boat":boatModel=Array.Find(game.harborCatalog.models,m=>m.id==s.model);art=Clone(boatModel?.prefab);if(art&&boatModel.HasMotor){motor=art.AddComponent<MotorBoatRig>();motor.Initialize(boatModel);}break;
    default:art=Clone(game.bird.gameObject);bird=art?art.GetComponent<GabianArt>():null;break;
   }
   if(art&&(s.vehicle=="tier"||s.vehicle=="scooter"||s.vehicle=="car")){ride=art.GetComponent<TierVehicle>();human=Clone(game.humanPrefab);animation=human?human.GetComponent<Animation>():null;if(human&&ride){if(s.vehicle=="tier")human.GetComponent<TierRider>().vehicle=ride;else{var rider=human.GetComponent<VespaRider>();rider.vehicle=ride;rider.inCar=s.vehicle=="car";}}}
  }
  public void Step(float dt){
   if(peer?.state==null)return;var s=peer.state;bool visible=game.started&&Vector3.Distance(s.Position,game.flightCamera.transform.position)<1600;root.SetActive(visible);if(!visible)return;Model(s);
   float blend=1-Mathf.Exp(-12*dt);root.transform.position=Vector3.Lerp(root.transform.position,s.Position,blend);root.transform.rotation=Quaternion.Slerp(root.transform.rotation,s.Rotation,blend);
   if(bird){bird.flightTime+=s.playing?dt:0;bird.flap=s.flap;}
   if(animation){var clip=s.vehicle=="human"?s.playing?s.pose:"Idle":"Idle";if(animation[clip]&&!animation.IsPlaying(clip))animation.CrossFade(clip,.13f);foreach(AnimationState a in animation)a.speed=s.playing?1:0;}
   if(human&&ride)human.transform.SetPositionAndRotation(ride.deck.position,ride.transform.rotation);
   if(car)car.Animate(s.speed/3.6f,s.steering,s.playing?dt:0);
   if(aircraft)aircraft.Apply(new AircraftState{gear=s.gear,flaps=s.flaps,roll=s.roll,pitch=s.pitch,onGround=s.onGround,speed=s.speed/3.6f,rpm=700+s.power*24},true,s.playing?dt:0);
   if(sail)sail.Apply(new SailState{boom=.65f,power=.55f,luffing=s.speed<1},Time.time);
   if(motor)motor.Animate(boatModel,new MotorBoatState{speed=s.speed/3.6f,trim=s.trim,tilt=s.tilt,nitro=s.nitro,rpm=s.speed>1?.7f:0,time=Time.time},0,s.playing?dt:0);
  }
  public MultiplayerLabel Label(){var s=peer.state;float height=s.vehicle=="human"?2.5f:s.vehicle=="plane"?5:s.vehicle=="sailboat"?12:3;var screen=game.flightCamera.WorldToScreenPoint(root.transform.position+Vector3.up*height);return new MultiplayerLabel{id=id,x=screen.x,y=Screen.height-screen.y,distance=Vector3.Distance(s.Position,game.bird.transform.position),visible=root.activeSelf&&screen.z>0&&screen.x>0&&screen.x<Screen.width&&screen.y>0&&screen.y<Screen.height};}
  static void Drop(GameObject go){if(Application.isPlaying)UnityEngine.Object.Destroy(go);else UnityEngine.Object.DestroyImmediate(go);}
  public void Dispose(){if(root)Drop(root);}
 }
}
}
