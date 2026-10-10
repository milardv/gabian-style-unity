using System.Linq;using UnityEngine;
namespace GabianStyle {
public class VespaRider:MonoBehaviour {
 public bool inCar;public TierVehicle vehicle;Transform[] bones;Quaternion[] rotations;Vector3[] positions;bool applied;
 readonly string[] names={"Hips","LeftArm","LeftForeArm","LeftHand","RightArm","RightForeArm","RightHand","LeftUpLeg","LeftLeg","LeftFoot","RightUpLeg","RightLeg","RightFoot"};
 void Awake(){var all=GetComponentsInChildren<Transform>();bones=names.Select(n=>all.FirstOrDefault(t=>t.name==n)).ToArray();rotations=new Quaternion[bones.Length];positions=new Vector3[bones.Length];}
 void Restore(){if(!applied)return;for(int i=0;i<bones.Length;i++)if(bones[i]){bones[i].localRotation=rotations[i];bones[i].localPosition=positions[i];}applied=false;}
 void Update(){Restore();}
 void LateUpdate(){if(!vehicle)return;for(int i=0;i<bones.Length;i++)if(bones[i]){rotations[i]=bones[i].localRotation;positions[i]=bones[i].localPosition;}applied=true;float driverX=inCar?vehicle.deck.localPosition.x:0;if(bones[0])bones[0].position=vehicle.transform.TransformPoint(inCar?new Vector3(driverX,.55f,-.25f):new Vector3(0,.82f,-.28f));Reach(1,vehicle.leftGrip.position,-vehicle.transform.up);Reach(4,vehicle.rightGrip.position,-vehicle.transform.up);Reach(7,vehicle.transform.TransformPoint(inCar?new Vector3(driverX-.1f,.16f,.55f):new Vector3(-.18f,.22f,.18f)),vehicle.transform.forward);Reach(10,vehicle.transform.TransformPoint(inCar?new Vector3(driverX+.1f,.16f,.55f):new Vector3(.18f,.22f,.18f)),vehicle.transform.forward);}
 void Reach(int i,Vector3 target,Vector3 bend){var upper=bones[i];var lower=bones[i+1];var end=bones[i+2];if(!upper||!lower||!end)return;float a=Vector3.Distance(upper.position,lower.position),b=Vector3.Distance(lower.position,end.position);var delta=target-upper.position;float length=Mathf.Clamp(delta.magnitude,.01f,a+b-.002f);var dir=delta.normalized;float along=(a*a-b*b+length*length)/(2*length);var middle=upper.position+dir*along+Vector3.ProjectOnPlane(bend,dir).normalized*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,middle-upper.position)*upper.rotation;lower.rotation=Quaternion.FromToRotation(end.position-lower.position,target-lower.position)*lower.rotation;}
 void OnDisable(){Restore();vehicle=null;}
}
}
