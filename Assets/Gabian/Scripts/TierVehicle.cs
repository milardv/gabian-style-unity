using UnityEngine;
namespace GabianStyle {
public class TierVehicle:MonoBehaviour {public Transform deck,leftGrip,rightGrip;public Vector3 rearContact,frontContact;public float Wheelbase=>Mathf.Max(.3f,frontContact.z-rearContact.z);public string stationId;}
}
