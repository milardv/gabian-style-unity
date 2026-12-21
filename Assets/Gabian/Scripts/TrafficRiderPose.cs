using System.Collections.Generic;using UnityEngine;
namespace GabianStyle {
// NPC limbs keep a driving posture. Bake once per vehicle type, after the arm IK.
// Player riders retain their animated skeletons.
[DefaultExecutionOrder(1000)]
public sealed class TrafficRiderPose:MonoBehaviour {
 public string mode;
 sealed class Pose {public Mesh[] meshes;public Material[] materials;}
 static readonly Dictionary<string,Pose> poses=new Dictionary<string,Pose>();
 void LateUpdate(){Freeze(mode);enabled=false;}
 public void Freeze(string key){
  var skins=GetComponentsInChildren<SkinnedMeshRenderer>();if(skins.Length==0)return;
  if(!poses.TryGetValue(key,out var pose)){
   var groups=new Dictionary<Material,List<CombineInstance>>();var baked=new List<Mesh>();
   foreach(var skin in skins){if(!skin.enabled)continue;var mesh=new Mesh{name="Posture NPC temporaire"};skin.BakeMesh(mesh);baked.Add(mesh);var materials=skin.sharedMaterials;for(int i=0;i<mesh.subMeshCount;i++){var material=materials[Mathf.Min(i,materials.Length-1)];if(!material)continue;if(!groups.TryGetValue(material,out var list))groups[material]=list=new List<CombineInstance>();list.Add(new CombineInstance{mesh=mesh,subMeshIndex=i,transform=transform.worldToLocalMatrix*skin.transform.localToWorldMatrix});}}
   var meshes=new List<Mesh>();var palette=new List<Material>();foreach(var group in groups){var mesh=new Mesh{name="Conducteur du trafic — "+key,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(group.Value.ToArray(),true,true);mesh.UploadMeshData(true);meshes.Add(mesh);palette.Add(group.Key);}foreach(var mesh in baked){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}
   pose=new Pose{meshes=meshes.ToArray(),materials=palette.ToArray()};poses[key]=pose;
  }
  foreach(var skin in skins)skin.enabled=false;
  foreach(var animation in GetComponentsInChildren<Animation>())animation.enabled=false;
  foreach(var rider in GetComponentsInChildren<TierRider>())rider.enabled=false;
  foreach(var rider in GetComponentsInChildren<VespaRider>())rider.enabled=false;
  for(int i=0;i<pose.meshes.Length;i++){var go=new GameObject("Posture de conduite",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(transform,false);go.GetComponent<MeshFilter>().sharedMesh=pose.meshes[i];var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=pose.materials[i];renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
 }
}
}
