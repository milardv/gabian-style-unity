using UnityEngine;using UnityEngine.Rendering;
namespace GabianStyle {
// NOAA approximate solar equations, Marseille 43.29648 N / 5.36978 E.
// Fixed summer solstice, civil time UTC+2. Moon is decorative, not an ephemeris.
public class MarseilleTime:MonoBehaviour {
 public float hour=14,daylight=1,night;Light sun;Camera view;Material sky;Color fog;Cubemap reflection;readonly Color[] face=new Color[ReflectionSize*ReflectionSize];const int ReflectionSize=16;
 public void Initialize(Light light,Camera camera,Material skyMaterial){sun=light;view=camera;sky=new Material(skyMaterial);RenderSettings.skybox=sky;RenderSettings.sun=sun;hour=PlayerPrefs.GetFloat("gabian-unity:hour",14);Apply();}
 public void SetHour(float value){hour=Mathf.Repeat(value,24);PlayerPrefs.SetFloat("gabian-unity:hour",hour);Apply();}
 void Apply(){
  float gamma=2*Mathf.PI/365*(172-1+(hour-12)/24);
  float eq=229.18f*(.000075f+.001868f*Mathf.Cos(gamma)-.032077f*Mathf.Sin(gamma)-.014615f*Mathf.Cos(2*gamma)-.040849f*Mathf.Sin(2*gamma));
  float decl=.006918f-.399912f*Mathf.Cos(gamma)+.070257f*Mathf.Sin(gamma)-.006758f*Mathf.Cos(2*gamma)+.000907f*Mathf.Sin(2*gamma)-.002697f*Mathf.Cos(3*gamma)+.00148f*Mathf.Sin(3*gamma);
  float ha=(hour*60+eq+4*5.36978f-120)/4*Mathf.Deg2Rad-Mathf.PI;float lat=43.29648f*Mathf.Deg2Rad;
  // Unity: +X east, +Z north (map Z points south).
  Vector3 direction=new Vector3(-Mathf.Cos(decl)*Mathf.Sin(ha),Mathf.Sin(lat)*Mathf.Sin(decl)+Mathf.Cos(lat)*Mathf.Cos(decl)*Mathf.Cos(ha),Mathf.Cos(lat)*Mathf.Sin(decl)-Mathf.Sin(lat)*Mathf.Cos(decl)*Mathf.Cos(ha)).normalized;
  float elevation=Mathf.Asin(direction.y)*Mathf.Rad2Deg;
  daylight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-8,8,elevation));night=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-6,2,elevation));
  sun.transform.rotation=Quaternion.LookRotation(-direction,Mathf.Abs(direction.y)>.999f?Vector3.forward:Vector3.up);
  // A dim moonlight replaces the solar main light at night, avoiding two shadow maps.
  if(elevation<-6)sun.transform.rotation=Quaternion.LookRotation(-new Vector3(-.4f,.65f,-.35f).normalized);
  sun.intensity=Mathf.Lerp(.065f,2.4f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-2,35,elevation)));
  sun.color=Color.Lerp(new Color(.42f,.55f,.85f),Color.Lerp(new Color(1,.39f,.13f),new Color(1,.91f,.78f),Mathf.InverseLerp(0,25,elevation)),daylight);
  sun.shadowStrength=Mathf.Lerp(.45f,.8f,daylight);sun.shadowBias=.035f;sun.shadowNormalBias=.2f;
  Color ambient=Color.Lerp(new Color(.018f,.028f,.055f),new Color(.36f,.44f,.52f),daylight);
  RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=ambient;
  var probe=new SphericalHarmonicsL2();probe.AddAmbientLight(ambient);RenderSettings.ambientProbe=probe;
  fog=Color.Lerp(new Color(.018f,.035f,.075f),new Color(.64f,.80f,.86f),daylight);fog=Color.Lerp(fog,new Color(.8f,.43f,.28f),daylight*(1-Mathf.InverseLerp(0,15,elevation))*.35f);
  RenderSettings.fogColor=fog;view.backgroundColor=fog;
  sky.SetFloat("_Day",daylight);sky.SetVector("_SunDirection",direction);sky.SetColor("_SunColor",sun.color);
  Shader.SetGlobalFloat("_GabianDay",daylight);Shader.SetGlobalFloat("_GabianNight",night);Shader.SetGlobalVector("_GabianSunDirection",direction);Shader.SetGlobalColor("_GabianSunColor",sun.color*sun.intensity);Reflect();
 }
 // Glossy paint, glass and hulls reflect the current sky gradient instead of an empty
 // environment. Sixteen texels per face, rebuilt only when the hour changes.
 void Reflect(){if(!reflection){reflection=new Cubemap(ReflectionSize,TextureFormat.RGBAHalf,true);RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflectionTexture=reflection;}
  Color zenith=Color.Lerp(new Color(.006f,.012f,.036f),new Color(.16f,.42f,.72f),daylight),horizon=fog.linear,ground=new Color(.22f,.21f,.19f)*Mathf.Lerp(.05f,1,daylight);
  for(int f=0;f<6;f++){for(int row=0;row<ReflectionSize;row++)for(int column=0;column<ReflectionSize;column++){float s=(column+.5f)/ReflectionSize*2-1,t=(row+.5f)/ReflectionSize*2-1;
    float y=(f==2?1:f==3?-1:-t)/Mathf.Sqrt(1+s*s+t*t);float blend=1-Mathf.Clamp01(y);var color=y>=0?Color.Lerp(zenith,horizon,blend*blend*blend):Color.Lerp(horizon,ground,Mathf.Clamp01(-y*4));color.a=1;face[row*ReflectionSize+column]=color;}
   reflection.SetPixels(face,(CubemapFace)f);}
  reflection.Apply(true);
 }
 void OnDestroy(){if(sky)Destroy(sky);if(reflection){if(RenderSettings.customReflectionTexture==reflection)RenderSettings.customReflectionTexture=null;Destroy(reflection);}}
}
}
