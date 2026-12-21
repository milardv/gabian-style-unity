using System.Collections.Generic;using UnityEngine;using UnityEngine.Rendering;
namespace GabianStyle {
// Préchauffage des shaders pendant l'écran titre. WebGL compile chaque variante à sa première utilisation et le
// navigateur attend le GPU (jusqu'à une seconde par pic mesurée en vol) : chaque combinaison shader + mots-clés des
// matériaux chargés est dessinée une fois, en minuscule devant la caméra, avec l'éclairage réel de la scène.
public sealed class ShaderWarmup:MonoBehaviour {
 public GabianGame game;public bool Done{get;private set;}
 const int PerFrame=24;const float MaxSeconds=25;
 readonly Queue<Material> queue=new Queue<Material>();readonly HashSet<string> seen=new HashSet<string>();
 Mesh quad;float elapsed;int scans,settle=2;
 void Update(){if(Done)return;if(game==null||game.world==null||!game.world.Ready||!game.flightCamera)return;
  elapsed+=Time.unscaledDeltaTime;if(!quad)quad=Quad();
  // Deux relevés : les matériaux créés par les premiers secteurs arrivent juste après le monde.
  if(queue.Count==0&&scans<2){scans++;Scan();}
  var camera=game.flightCamera.transform;var pose=Matrix4x4.TRS(camera.position+camera.forward*(game.flightCamera.nearClipPlane+.6f),camera.rotation,Vector3.one*.002f);
  for(int i=0;i<PerFrame&&queue.Count>0;i++){var material=queue.Dequeue();if(!material||!material.shader)continue;
   var draw=new RenderParams(material){camera=game.flightCamera,layer=0,shadowCastingMode=ShadowCastingMode.On,receiveShadows=true};
   Graphics.RenderMesh(draw,quad,0,pose);}
  if(queue.Count==0&&scans>=2&&--settle<=0||elapsed>MaxSeconds){Done=true;Debug.Log($"Shaders préchauffés : {seen.Count} variantes en {elapsed:0.0} s");}}
 void Scan(){foreach(var material in Resources.FindObjectsOfTypeAll<Material>()){var shader=material.shader;if(!shader||!shader.isSupported||shader.name.StartsWith("Hidden/"))continue;
  var keywords=material.shaderKeywords;System.Array.Sort(keywords);
  if(seen.Add(shader.name+"|"+material.renderQueue+"|"+string.Join(" ",keywords)))queue.Enqueue(material);}}
 static Mesh Quad(){var mesh=new Mesh{name="Préchauffage"};mesh.SetVertices(new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0)});
  mesh.SetNormals(new[]{Vector3.back,Vector3.back,Vector3.back,Vector3.back});mesh.SetTangents(new[]{new Vector4(1,0,0,1),new Vector4(1,0,0,1),new Vector4(1,0,0,1),new Vector4(1,0,0,1)});
  mesh.SetUVs(0,new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one});mesh.SetUVs(1,new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one});
  mesh.SetColors(new[]{Color.white,Color.white,Color.white,Color.white});mesh.SetTriangles(new[]{0,2,1,2,3,1},0);mesh.bounds=new Bounds(Vector3.zero,Vector3.one);return mesh;}
 void OnDestroy(){if(quad)Destroy(quad);}
}
}
