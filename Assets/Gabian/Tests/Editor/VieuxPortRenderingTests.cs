using NUnit.Framework;
using UnityEngine;
using GabianStyle;

public class VieuxPortRenderingTests {
 [Test]public void HalfOfVieuxPortBerthsRemainStableAndOtherPortsArePreserved(){int count=0;for(int i=0;i<1402;i++)if(MarinaDisplay.IncludeBerth(new MarineBerth{id="berth-"+i,port="Vieux-Port"}))count++;Assert.AreEqual(701,count);Assert.IsTrue(MarinaDisplay.IncludeBerth(new MarineBerth{id="berth-1",port="Frioul"}));}

 [TestCase(-200,-200)]
 [TestCase(320,-200)]
 [TestCase(330,-50)]
 [TestCase(320,-400)]
 public void WaterHidesPhotographedBoatsWhileQuaysAndOtherSectorsKeepTheirPhotos(float x,float z){
  var shader=Shader.Find("Gabian/MarseillePhoto");Assert.IsNotNull(shader);
  var material=new Material(shader);var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);var cameraObject=new GameObject("Port water render check");var camera=cameraObject.AddComponent<Camera>();var target=new RenderTexture(32,32,24);var pixel=new Texture2D(1,1,TextureFormat.RGB24,false);var previous=RenderTexture.active;float day=Shader.GetGlobalFloat("_GabianDay");
  try{
   quad.transform.position=new Vector3(x,0,z);quad.transform.rotation=Quaternion.Euler(90,0,0);quad.layer=31;quad.GetComponent<MeshRenderer>().sharedMaterial=material;
   camera.cullingMask=1<<31;camera.transform.SetPositionAndRotation(new Vector3(x,10,z),Quaternion.Euler(90,0,0));camera.orthographic=true;camera.orthographicSize=.4f;camera.targetTexture=target;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.magenta;
   Shader.SetGlobalFloat("_GabianDay",1);
   Color Sample(Texture photo,Texture mask){material.SetTexture("_MainTex",photo);material.SetTexture("_WaterMask",mask);camera.Render();RenderTexture.active=target;pixel.ReadPixels(new Rect(16,16,1,1),0,0);pixel.Apply();return pixel.GetPixel(0,0);}
   float Difference(Color a,Color b)=>Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b);
   var water=Sample(Texture2D.whiteTexture,Texture2D.whiteTexture);
   Assert.Less(Difference(water,Sample(Texture2D.blackTexture,Texture2D.whiteTexture)),.02f,"Water still shows the source photograph");
   Assert.Greater(Difference(Sample(Texture2D.whiteTexture,Texture2D.blackTexture),Sample(Texture2D.grayTexture,Texture2D.blackTexture)),.1f,"Land imagery was erased");
   quad.transform.position+=Vector3.right*2000;camera.transform.position+=Vector3.right*2000;
   Assert.Greater(Difference(Sample(Texture2D.whiteTexture,Texture2D.whiteTexture),Sample(Texture2D.grayTexture,Texture2D.whiteTexture)),.1f,"Replacement leaked outside the Vieux-Port");
  }finally{Shader.SetGlobalFloat("_GabianDay",day);RenderTexture.active=previous;Object.DestroyImmediate(quad);Object.DestroyImmediate(cameraObject);Object.DestroyImmediate(material);Object.DestroyImmediate(pixel);target.Release();Object.DestroyImmediate(target);}
 }
}
