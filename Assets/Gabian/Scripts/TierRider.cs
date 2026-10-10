using System.Linq;using UnityEngine;
namespace GabianStyle {
public class TierRider:MonoBehaviour {
 public TierVehicle vehicle;Transform lu,ll,lh,ru,rl,rh;Quaternion a,b,c,d,e,f;bool applied;
 void Awake(){var bones=GetComponentsInChildren<Transform>();lu=bones.FirstOrDefault(t=>t.name=="LeftArm");ll=bones.FirstOrDefault(t=>t.name=="LeftForeArm");lh=bones.FirstOrDefault(t=>t.name=="LeftHand");ru=bones.FirstOrDefault(t=>t.name=="RightArm");rl=bones.FirstOrDefault(t=>t.name=="RightForeArm");rh=bones.FirstOrDefault(t=>t.name=="RightHand");}
 void Restore(){if(!applied||!lu||!ru)return;lu.localRotation=a;ll.localRotation=b;lh.localRotation=c;ru.localRotation=d;rl.localRotation=e;rh.localRotation=f;applied=false;}
 void Update(){Restore();}
 void LateUpdate(){if(!vehicle||!lu||!ru)return;a=lu.localRotation;b=ll.localRotation;c=lh.localRotation;d=ru.localRotation;e=rl.localRotation;f=rh.localRotation;applied=true;Reach(lu,ll,lh,vehicle.leftGrip.position);Reach(ru,rl,rh,vehicle.rightGrip.position);}
 void Reach(Transform arm,Transform forearm,Transform hand,Vector3 target){float upper=Vector3.Distance(arm.position,forearm.position),lower=Vector3.Distance(forearm.position,hand.position);var delta=target-arm.position;float distance=Mathf.Clamp(delta.magnitude,.01f,upper+lower-.002f);var direction=delta.normalized;float along=(upper*upper-lower*lower+distance*distance)/(2*distance);var bend=Vector3.ProjectOnPlane(-transform.up+transform.right*(arm==lu?-.25f:.25f),direction).normalized;var elbow=arm.position+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));arm.rotation=Quaternion.FromToRotation(forearm.position-arm.position,elbow-arm.position)*arm.rotation;forearm.rotation=Quaternion.FromToRotation(hand.position-forearm.position,target-forearm.position)*forearm.rotation;}
 void OnDisable(){Restore();vehicle=null;}
}
}
