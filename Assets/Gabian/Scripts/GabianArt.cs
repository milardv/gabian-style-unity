using UnityEngine;
namespace GabianStyle {
public class GabianArt:MonoBehaviour {
 public Transform[] shoulders=new Transform[2],hands=new Transform[2];public Transform beak;public float flap=1,flightTime;public bool perched;
 public Material white,grey,black,gold;
 // Modèle riggé (Resources/Goeland) ; les primitives restent en secours si le prefab manque.
 Animation wings;AnimationState beat,glide;bool rigSearched;
 public void Build(Material w,Material g,Material b,Material y){white=w;grey=g;black=b;gold=y;
  var prefab=Resources.Load<GameObject>("Goeland");if(prefab){Instantiate(prefab,transform,false).name="Goéland animé";return;}
  Ellipsoid("Corps",white,new Vector3(0,0,0),new Vector3(.17f,.20f,.50f));Ellipsoid("Dos",grey,new Vector3(0,.14f,-.03f),new Vector3(.16f,.11f,.40f));Ellipsoid("Tête",white,new Vector3(0,.14f,.53f),new Vector3(.11f,.13f,.164f));
  for(int k=0;k<2;k++){int side=k==0?-1:1;Ellipsoid("Œil",gold,new Vector3(side*.095f,.17f,.57f),new Vector3(.012f,.019f,.02f));Ellipsoid("Pupille",black,new Vector3(side*.106f,.17f,.576f),new Vector3(.009f,.01f,.01f));
   var shoulder=new GameObject("Aile articulée").transform;shoulder.SetParent(transform,false);shoulder.localPosition=new Vector3(side*.1f,.10f,.08f);shoulder.localScale=new Vector3(side,1,1);shoulders[k]=shoulder;
   Wing("Bras",shoulder,new Vector2[]{new Vector2(0,.23f),new Vector2(.36f,.20f),new Vector2(.64f,.06f),new Vector2(.68f,-.16f),new Vector2(.26f,-.24f),new Vector2(0,-.15f)},grey);
   var hand=new GameObject("Main").transform;hand.SetParent(shoulder,false);hand.localPosition=new Vector3(.6f,0,-.03f);hands[k]=hand;
   Wing("Plumes",hand,new Vector2[]{new Vector2(0,.1f),new Vector2(.32f,.024f),new Vector2(.66f,-.14f),new Vector2(.78f,-.4f),new Vector2(.48f,-.42f),new Vector2(.14f,-.28f),new Vector2(0,-.16f)},grey);
   for(int f=0;f<6;f++){float x=.32f+f*.07f,z=-.14f-f*.036f;Wing("Rémige",hand,new Vector2[]{new Vector2(x,z),new Vector2(x+.12f,z-.034f),new Vector2(x+.22f,z-.19f),new Vector2(x+.16f,z-.26f),new Vector2(x+.044f,z-.20f)},f>1?black:grey);}
   Ellipsoid("Patte",gold,new Vector3(side*.065f,-.15f,-.23f),new Vector3(.014f,.035f,.10f));
  }
  beak=Ellipsoid("Bec",gold,new Vector3(0,.11f,.72f),new Vector3(.039f,.036f,.13f)).transform;Ellipsoid("Tache rouge",MakeLit(new Color(.78f,.19f,.1f)),new Vector3(.02f,.10f,.79f),new Vector3(.014f,.015f,.024f));
  Wing("Queue",transform,new Vector2[]{new Vector2(-.12f,-.36f),new Vector2(.12f,-.36f),new Vector2(.22f,-.74f),new Vector2(-.22f,-.74f)},white);
 }
 public static Material MakeLit(Color color){var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=color;m.SetFloat("_Smoothness",.25f);m.SetFloat("_Cull",0);return m;}
 GameObject Ellipsoid(string name,Material m,Vector3 p,Vector3 s){var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name=name;go.transform.SetParent(transform,false);go.transform.localPosition=p;go.transform.localScale=s*2;go.GetComponent<MeshRenderer>().sharedMaterial=m;Destroy(go.GetComponent<Collider>());return go;}
 void Wing(string name,Transform parent,Vector2[] p,Material mat){var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);var v=new Vector3[p.Length];for(int i=0;i<p.Length;i++)v[i]=new Vector3(p[i].x,Mathf.Sin(p[i].x*2.5f)*.035f,p[i].y);var t=new int[(p.Length-2)*3];for(int i=1;i<p.Length-1;i++){t[(i-1)*3]=0;t[(i-1)*3+1]=i+1;t[(i-1)*3+2]=i;}var mesh=new Mesh();mesh.vertices=v;mesh.triangles=t;mesh.RecalculateNormals();go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;}
 bool Rig(){if(!rigSearched){rigSearched=true;wings=GetComponentInChildren<Animation>();if(wings){beat=wings["Battement"];glide=wings["Plane"];foreach(var state in new[]{beat,glide}){state.enabled=true;state.speed=0;state.layer=0;state.blendMode=AnimationBlendMode.Blend;}}}return wings&&beat!=null&&glide!=null;}
 void LateUpdate(){if(Rig()){float effort=Mathf.SmoothStep(0,1,Mathf.Clamp01(flap*1.5f));beat.normalizedTime=Mathf.Repeat(flightTime*3.4f,1);beat.weight=effort;glide.weight=1-effort;wings.Sample();return;}float phase=flightTime*Mathf.PI*2*3.4f;for(int k=0;k<2;k++){float side=k==0?-1:1;if(!shoulders[k])continue;shoulders[k].localRotation=Quaternion.Euler(0,0,side*(.065f+flap*Mathf.Sin(phase)*.62f)*Mathf.Rad2Deg);hands[k].localRotation=Quaternion.Euler(0,(-.04f-flap*(1+Mathf.Cos(phase))*.06f)*Mathf.Rad2Deg,side*flap*Mathf.Sin(phase-.6f)*.24f*Mathf.Rad2Deg);}if(perched&&beak)beak.localRotation=Quaternion.Euler(Mathf.Sin(Time.time*4)*12,0,0);}
}
}
