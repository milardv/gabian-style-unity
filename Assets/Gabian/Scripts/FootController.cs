using UnityEngine;using UnityEngine.InputSystem;
namespace GabianStyle {
public class FootController:MonoBehaviour {
 public Camera aimCamera;public bool spraying;bool frozen;void Awake(){gameObject.AddComponent<SprayArm>();gameObject.AddComponent<TierRider>();gameObject.AddComponent<VespaRider>();}
 public Animation animations;public CharacterController body;public GraffitiPainter painter;public float speed,vertical,heading;public bool running,airborne;public string pose="Idle";float jumpAt=-10;
 public void RideCar(CarVehicle car){RideVespa(car);GetComponent<VespaRider>().inCar=true;}
 public void RideVespa(TierVehicle vespa){GetComponent<VespaRider>().inCar=false;Ride(vespa);GetComponent<TierRider>().vehicle=null;GetComponent<VespaRider>().vehicle=vespa;}
 public void Ride(TierVehicle tier){GetComponent<VespaRider>().vehicle=null;body.enabled=false;spraying=false;speed=0;airborne=false;Play("Idle");GetComponent<TierRider>().vehicle=tier;}
 public void Spawn(float x,float z,float y,float direction){GetComponent<VespaRider>().vehicle=null;GetComponent<TierRider>().vehicle=null;body.enabled=false;transform.position=new Vector3(x,y,-z);heading=direction;transform.rotation=Quaternion.Euler(0,heading*Mathf.Rad2Deg,0);body.enabled=true;vertical=-2;speed=0;airborne=false;}
 public void Jump(){if(!gameObject.activeInHierarchy||airborne)return;vertical=5.1f;airborne=true;jumpAt=Time.time;Play("Jump");}
 void Play(string value){if(pose==value&&animations.IsPlaying(value))return;pose=value;if(animations[value])animations.CrossFade(value,.13f);}
 public void Step(float move,float turn,bool run,bool spray,float dt,MarseilleWorld world){heading+=turn*dt*1.9f;transform.rotation=Quaternion.Euler(0,heading*Mathf.Rad2Deg,0);running=run&&Mathf.Abs(move)>.01f;speed=Mathf.MoveTowards(speed,Mathf.Abs(move)*(run?5.8f:2.1f),dt*12);var travel=transform.forward*speed*Mathf.Sign(move)*dt;var next=transform.position+travel;if(!world.HasGround(next.x,-next.z)||!world.Contains(next.x,-next.z)||world.IsWater(next.x,-next.z)){travel=Vector3.zero;speed=0;}
  if(body.isGrounded&&vertical<=0){vertical=-2;airborne=false;}else vertical-=9.81f*dt;body.Move(travel+Vector3.up*vertical*dt);if(body.isGrounded&&Time.time-jumpAt>.18f){airborne=false;vertical=-2;}Play(airborne?"Jump":speed>.2f?running?"Run":"Walk":"Idle");spraying=spray&&!frozen;}
 public void Pause(bool paused){frozen=paused;if(paused)spraying=false;if(animations)foreach(AnimationState a in animations)a.speed=paused?0:1;}
}
}
