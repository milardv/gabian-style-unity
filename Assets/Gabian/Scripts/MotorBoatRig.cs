using UnityEngine;using UnityEngine.Rendering;
namespace GabianStyle {
// Shared primitive meshes; the drive pivots in ship-local coordinates.
public sealed class MotorBoatRig:MonoBehaviour {
 Transform hinge,steering,propeller;Material casing,metal,boost;LineRenderer jet;
 public void Initialize(HarborModel model){
  if(hinge)return;casing=GabianArt.MakeLit(new Color(.08f,.13f,.17f));metal=GabianArt.MakeLit(new Color(.52f,.62f,.67f));
  boost=new Material(Shader.Find("Universal Render Pipeline/Unlit"));boost.color=new Color(.08f,.55f,1);
  if(model.HasAdjustableDrive){
   float size=Mathf.Clamp(model.width*.2f,.35f,.7f);float stern=-model.length*.49f;
   hinge=new GameObject("Trim et relevage — pivot du tableau arrière").transform;hinge.SetParent(transform,false);hinge.localPosition=new Vector3(0,.25f,stern);
   steering=new GameObject("Direction de l’embase").transform;steering.SetParent(hinge,false);
   Part("Capot de propulsion",steering,new Vector3(0,.18f,-size*.3f),new Vector3(size*.65f,size*.7f,size*.7f),casing);
   Part("Embase relevable",steering,new Vector3(0,-size*.7f,-size*.45f),new Vector3(size*.18f,size*1.4f,size*.22f),metal);
   Part("Pied d’hélice",steering,new Vector3(0,-size*1.3f,-size*.58f),new Vector3(size*.32f,size*.28f,size*.65f),casing);
   propeller=new GameObject("Hélice tournante").transform;propeller.SetParent(steering,false);propeller.localPosition=new Vector3(0,-size*1.3f,-size*.92f);
   for(int i=0;i<3;i++){var blade=new GameObject("Pale").transform;blade.SetParent(propeller,false);blade.localRotation=Quaternion.Euler(0,0,i*120);Part("Pale métallique",blade,new Vector3(0,size*.17f,0),new Vector3(size*.12f,size*.4f,size*.055f),metal);}
  }
  var go=new GameObject("Jet de nitro marin");go.transform.SetParent(transform,false);jet=go.AddComponent<LineRenderer>();jet.useWorldSpace=true;jet.positionCount=4;jet.sharedMaterial=boost;jet.shadowCastingMode=ShadowCastingMode.Off;jet.startWidth=Mathf.Clamp(model.width*.16f,.15f,1.5f);jet.endWidth=.04f;jet.enabled=false;
 }
 static void Part(string name,Transform parent,Vector3 p,Vector3 scale,Material material){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;var collider=go.GetComponent<Collider>();collider.enabled=false;Destroy(collider);}
 public void Animate(HarborModel model,MotorBoatState state,float steer,float dt){
  if(hinge){hinge.localRotation=Quaternion.Euler(state.trim+state.tilt,0,0);steering.localRotation=Quaternion.Euler(0,-steer*25,0);propeller.Rotate(0,0,state.rpm*2200*dt,Space.Self);}
  if(!jet)return;jet.enabled=state.nitro&&state.speed>.3f;if(jet.enabled){float length=1.5f+Mathf.Abs(state.speed)*.15f;var forward=Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;var right=Vector3.Cross(Vector3.up,forward);var stern=transform.position-forward*model.length*.5f;stern.y=transform.position.y-model.waterlineOffset-state.lift+.08f;for(int i=0;i<4;i++)jet.SetPosition(i,stern-forward*i*length/3+right*Mathf.Sin(state.time*28+i)*.035f);}
 }
 void OnDestroy(){if(casing)Destroy(casing);if(metal)Destroy(metal);if(boost)Destroy(boost);}
}
}
