using UnityEngine;
namespace GabianStyle {
public class CarVehicle:TierVehicle {
 public Transform[] wheels;public Vector3[] wheelContacts;public Vector3 bodyCenter,bodyExtents;public float track,wheelRadius;float spin;
 public void Animate(float signedSpeed,float steering,float dt){spin=Mathf.Repeat(spin+signedSpeed*dt/Mathf.Max(.1f,wheelRadius)*Mathf.Rad2Deg,360);if(wheels==null)return;for(int i=0;i<wheels.Length;i++){float angle=wheelContacts[i].z>0?steering:0;float degrees=angle*Mathf.Rad2Deg;if(Mathf.Abs(angle)>.001f&&wheelContacts[i].z>0){float radius=Wheelbase/Mathf.Tan(Mathf.Abs(angle));degrees=Mathf.Sign(angle)*Mathf.Atan(Wheelbase/Mathf.Max(.2f,radius-Mathf.Sign(angle)*wheelContacts[i].x))*Mathf.Rad2Deg;}wheels[i].localRotation=Quaternion.Euler(0,degrees,0)*Quaternion.Euler(spin,0,0);}}
}
}
