using System.Linq;
using UnityEngine;
namespace GabianStyle {
// A procedural overlay leaves the imported walking/running clips intact.
public class SprayArm : MonoBehaviour {
 FootController foot; Transform upper,lower,hand,can,nozzle; float blend; Material shell,metal,cap; Quaternion upperPose,lowerPose,handPose; bool applied;
 void Awake(){foot=GetComponent<FootController>();var bones=GetComponentsInChildren<Transform>();upper=bones.FirstOrDefault(t=>t.name=="RightArm");lower=bones.FirstOrDefault(t=>t.name=="RightForeArm");hand=bones.FirstOrDefault(t=>t.name=="RightHand");if(!upper||!lower||!hand)return;
  shell=GabianArt.MakeLit(new Color(.08f,.24f,.65f));metal=GabianArt.MakeLit(new Color(.72f,.75f,.78f));cap=GabianArt.MakeLit(new Color(.08f,.1f,.13f));
  can=new GameObject("Bombe de peinture — main droite").transform;can.SetParent(hand,false);can.rotation=Quaternion.LookRotation(transform.forward,transform.up);var s=hand.lossyScale;can.localScale=new Vector3(1/Mathf.Abs(s.x),1/Mathf.Abs(s.y),1/Mathf.Abs(s.z));
  Part("Corps",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.065f,.09f,.065f),shell);Part("Fond métallique",PrimitiveType.Cylinder,new Vector3(0,-.085f,0),new Vector3(.068f,.008f,.068f),metal);Part("Col",PrimitiveType.Cylinder,new Vector3(0,.085f,0),new Vector3(.06f,.012f,.06f),metal);Part("Bouton",PrimitiveType.Cylinder,new Vector3(0,.108f,0),new Vector3(.027f,.012f,.027f),cap);
  nozzle=Part("Buse",PrimitiveType.Cube,new Vector3(0,.107f,.019f),new Vector3(.013f,.01f,.018f),cap);can.gameObject.SetActive(false);
 }
 Transform Part(string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material){var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(can,false);go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;Destroy(go.GetComponent<Collider>());return go.transform;}
 void Update(){if(!applied)return;upper.localRotation=upperPose;lower.localRotation=lowerPose;hand.localRotation=handPose;applied=false;}
 void LateUpdate(){if(!hand||!foot.aimCamera)return;if(foot.GetComponent<TierRider>().vehicle){blend=0;can.gameObject.SetActive(false);return;}blend=Mathf.MoveTowards(blend,foot.spraying?1:0,Time.deltaTime*7);can.gameObject.SetActive(blend>.01f);if(blend<=0)return;
  upperPose=upper.localRotation;lowerPose=lower.localRotation;handPose=hand.localRotation;applied=true;
  var ray=foot.aimCamera.ViewportPointToRay(new Vector3(.5f,.5f,0));Vector3 target=ray.GetPoint(12);foreach(var hit in Physics.RaycastAll(ray,25).OrderBy(h=>h.distance)){if(hit.collider.transform.IsChildOf(transform))continue;target=hit.point;break;}
  var direction=(target-upper.position).normalized;float reach=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,hand.position);var wrist=upper.position+direction*(reach*.87f)+transform.right*.025f+transform.up*(Mathf.Sin(Time.time*11)*.015f);var elbow=upper.position+direction*(reach*.46f)-transform.up*(reach*.22f)+transform.right*(reach*.13f);
  var desired=Quaternion.FromToRotation(lower.position-upper.position,elbow-upper.position)*upper.rotation;upper.rotation=Quaternion.Slerp(upper.rotation,desired,blend);
  desired=Quaternion.FromToRotation(hand.position-lower.position,wrist-lower.position)*lower.rotation;lower.rotation=Quaternion.Slerp(lower.rotation,desired,blend);
  // Align the hand and its can towards the point beneath the reticle.
  desired=Quaternion.FromToRotation(can.forward,(target-hand.position).normalized)*hand.rotation;hand.rotation=Quaternion.Slerp(hand.rotation,desired,blend);
  if(foot.spraying&&blend>.7f){ColorUtility.TryParseHtmlString(foot.painter.color,out var color);shell.color=color;foot.painter.Spray(nozzle.position,(target-nozzle.position).normalized);}
 }
 void OnDisable(){if(applied&&upper&&lower&&hand){upper.localRotation=upperPose;lower.localRotation=lowerPose;hand.localRotation=handPose;}applied=false;blend=0;if(can)can.gameObject.SetActive(false);}
 void OnDestroy(){if(shell)Destroy(shell);if(metal)Destroy(metal);if(cap)Destroy(cap);}
}
}
