using UnityEngine;
namespace GabianStyle {
// Adaptation of Ship Builder 9000's CC BY 4.0 model; geometry/UVs retained by the baker.
public class HistoricSloop:MonoBehaviour {
 public Transform mainBoom,wheel;public MeshFilter[] cloth;public LineRenderer sheet;public Vector3 deckAnchor,boomTip;public string modelName="Low Poly Sloop Sailing Ship";
 Mesh[] meshes;Vector3[][] original,working;Bounds[] bounds;
 public void Initialize(){if(meshes!=null)return;meshes=new Mesh[cloth.Length];original=new Vector3[cloth.Length][];working=new Vector3[cloth.Length][];bounds=new Bounds[cloth.Length];for(int i=0;i<cloth.Length;i++){meshes[i]=Instantiate(cloth[i].sharedMesh);meshes[i].MarkDynamic();cloth[i].sharedMesh=meshes[i];original[i]=meshes[i].vertices;working[i]=(Vector3[])original[i].Clone();bounds[i]=meshes[i].bounds;}}
 public void Apply(SailState state,float time){Initialize();mainBoom.localRotation=Quaternion.Euler(0,-state.boom*Mathf.Rad2Deg,0);if(wheel)wheel.localRotation=Quaternion.AngleAxis(-state.rudder*150,Vector3.forward);float side=Mathf.Abs(state.boom)>.015f?Mathf.Sign(state.boom):1;
  for(int i=0;i<meshes.Length;i++){var b=bounds[i];for(int j=0;j<original[i].Length;j++){var v=original[i][j];float y=Mathf.InverseLerp(b.min.y,b.max.y,v.y),z=Mathf.InverseLerp(b.min.z,b.max.z,v.z);float weight=Mathf.Sin(y*Mathf.PI)*Mathf.Sin(z*Mathf.PI);float flutter=state.luffing?Mathf.Sin(time*11+j*.31f)*.032f:Mathf.Sin(time*4+j*.17f)*.006f;working[i][j]=new Vector3(-side*Mathf.Abs(v.x)+weight*(-side*.14f*state.power+flutter),v.y,v.z);}meshes[i].vertices=working[i];meshes[i].RecalculateNormals();meshes[i].RecalculateBounds();}
  if(sheet){sheet.SetPosition(0,deckAnchor);sheet.SetPosition(1,sheet.transform.InverseTransformPoint(mainBoom.TransformPoint(boomTip)));}
 }
 void OnDestroy(){if(meshes==null)return;foreach(var m in meshes)if(m){if(Application.isPlaying)Destroy(m);else DestroyImmediate(m);}}
}
}
