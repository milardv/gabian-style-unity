Shader "Gabian/MarseilleFacade" {
 Properties { [MainColor] _BaseColor("Enduit",Color)=(.88,.79,.65,1) _BaseMap("Base",2D)="white"{} _QuaiFacade("Quai du Port — Panoramax",2D)="white"{} _QuaiPhotoReady("Photo disponible",Float)=0 [NoScaleOffset]_EtageRelief("Relief d'étage (cuit dans Blender)",2D)="bump"{} [NoScaleOffset]_BoutiqueRelief("Relief de devanture",2D)="bump"{} [NoScaleOffset]_BoutiqueCouleur("Devanture (A = teinte)",2D)="white"{} _ReliefReady("Relief disponible",Float)=0 _Parallax("Profondeur du relief",Range(0,1.5))=1 _ReliefLight("Éclairage du relief",Range(0,1))=1 _WindowEmission("Lumière des appartements",Float)=3.4 }
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseColor;float4 _BaseMap_ST;float _WindowEmission;float _QuaiPhotoReady;float _ReliefReady,_Parallax,_ReliefLight;
 CBUFFER_END
 ENDHLSL
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Cull Off
 Pass {Name "Facade" Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 float _GabianNight,_GabianDay;float4 _GabianSunDirection,_GabianSunColor;
 TEXTURE2D(_QuaiFacade);SAMPLER(sampler_QuaiFacade);
 TEXTURE2D(_EtageRelief);SAMPLER(sampler_EtageRelief);TEXTURE2D(_BoutiqueRelief);TEXTURE2D(_BoutiqueCouleur);SAMPLER(sampler_BoutiqueCouleur);
 // Hauteur codée du nu du mur : 0 m dans la plage -0,35 m (fond d'embrasure) … +0,25 m (saillies).
 #define WALL_HEIGHT .584
 // RG : normale tangente, B : hauteur, A : occlusion et matière. Une travée par unité de grille.
 float4 Relief(float2 g,float shop,float2 dx,float2 dy){
  float4 storey=SAMPLE_TEXTURE2D_GRAD(_EtageRelief,sampler_EtageRelief,g,dx,dy);
  if(shop>.5&&g.y>0&&g.y<1)storey=SAMPLE_TEXTURE2D_GRAD(_BoutiqueRelief,sampler_EtageRelief,g,dx,dy);
  return storey;
 }
 struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;float2 facade:TEXCOORD1;};
 struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;float2 facade:TEXCOORD3;float fog:TEXCOORD4;};
 V vert(A i){V o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.normalOS);o.uv=i.uv;o.facade=i.facade;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 c=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(c),hash(c+float2(1,0)),f.x),lerp(hash(c+float2(0,1)),hash(c+1),f.x),f.y);}
 float box(float2 p,float2 extent,float2 aa){float2 b=1-smoothstep(extent-aa,extent+aa,abs(p));return b.x*b.y;}
 half4 frag(V i,FRONT_FACE_TYPE facing:FRONT_FACE_SEMANTIC):SV_Target {
  float2 grid=float2(i.uv.x*4-i.facade.x,i.uv.y);float2 dx=ddx(grid),dy=ddy(grid),fw=abs(dx)+abs(dy);
  float seed=i.facade.y*71;float style=i.facade.x;
  // Pouillon's north-quay frontage: a rectified Panoramax storey module.
  // Restrict it to the water-facing walls, excluding the historic town hall.
  float north=i.world.z-.15*i.world.x+43;
  float quay=step(-420,i.world.x)*step(i.world.x,-65)*step(8,north)*step(north,75)*step(i.normal.z,-.65)*_QuaiPhotoReady;
  // Repère du mur tiré des dérivées : il donne aussi la taille réelle d'une travée en mètres.
  float3 wall=normalize(i.normal);float3 p1=ddx(i.world),p2=ddy(i.world);float det=dx.x*dy.y-dx.y*dy.x;
  float3 tangent=cross(float3(0,1,0),wall),bitangent=float3(0,1,0);float2 cell=float2(3.4,3.2);
  if(abs(det)>1e-9){float side=det<0?-1:1;float3 t=(p1*dy.y-p2*dx.y)*side,b=(p2*dx.x-p1*dy.x)*side;cell=clamp(float2(length(t),length(b))/abs(det),1,9);tangent=t;bitangent=b;}
  tangent=normalize(tangent+float3(1e-5,0,0));bitangent=normalize(bitangent);
  float3 toEye=_WorldSpaceCameraPos-i.world;float range=length(toEye);float3 view=toEye/max(.001,range);
  float3 viewT=float3(dot(view,tangent),dot(view,bitangent),max(.3,abs(dot(view,wall))));
  // Sur le Quai du Port, la photo habille les étages ; le rez-de-chaussée reçoit les devantures cuites.
  float relief=_ReliefReady*(1-quay*step(1,grid.y));
  // Rez-de-chaussée commerçant autour du Vieux-Port, une façade sur deux environ.
  float centre=1-length((i.world.xz-float2(-80,-180))/float2(820,580));
  float shop=max(step(.42,hash(float2(seed,style+3.7)))*step(0,centre),quay)*relief;
  // Parallaxe à pas fixes dans la carte de hauteur : embrasures, volets et bandeaux se décalent avec le regard.
  float depth=relief*_Parallax*saturate(1.6-range/90);float2 g=grid;
  if(depth>.01){
   // Pas plus fins de près, puis dichotomie : l'arête des embrasures reste nette.
   float2 slope=viewT.xy/viewT.z/cell;int count=range<35?12:6;float layer=.25*depth,pace=.6*depth/count,low=-.35*depth,high=layer;
   for(int k=0;k<=count;k++){
    if(layer-(Relief(grid+slope*layer,shop,dx,dy).b*.6-.35)*depth<=0){low=layer;break;}
    high=layer;layer-=pace;
   }
   for(int r=0;r<4;r++){float middle=(low+high)*.5;if(middle-(Relief(grid+slope*middle,shop,dx,dy).b*.6-.35)*depth<=0)low=middle;else high=middle;}
   g=grid+slope*(low+high)*.5;
  }
  float2 cellId=floor(g),p=frac(g)-.5;float2 aa=max(fw*.75,.001);
  float4 baked=Relief(g,shop,dx,dy);
  float3 plaster=style<.5?float3(.82,.76,.65):style<1.5?float3(.87,.75,.58):style<2.5?float3(.80,.68,.60):float3(.83,.81,.73);
  // Quai de Rive Neuve : enduit beige relevé sur Panoramax, façades tournées vers le bassin.
  float south=-i.world.z-(307-.437*(i.world.x-221));
  float riveNeuve=step(0,south)*step(south,75)*step(-480,i.world.x)*step(i.world.x,235)*step(.25,i.normal.z);
  plaster=lerp(plaster,float3(.712,.665,.60),riveNeuve*.85);
  float2 metres=g*float2(3.4,3.2);float2 fwMetres=fw*float2(3.4,3.2);
  float grain=lerp(.5,noise(metres*22+seed),1-saturate(length(fwMetres)*12));float weather=noise(metres*.45+seed);
  float3 color=plaster*(.86+.10*weather+.08*grain);
  // Limestone courses on one style, subtle plaster grain on the others.
  float2 stone=float2(metres.x/1.1+floor(metres.y/.34)*.5,metres.y/.34);float2 joint=abs(frac(stone)-.5);
  float mortar=smoothstep(.46,.49,max(joint.x,joint.y));color*=1-mortar*.12*(1-step(.5,style))*(1-saturate(length(fwMetres*float2(1/1.1,1/.34))*2));
  float window=box(p,float2(.185,.295),aa);float surround=box(p,float2(.225,.335),aa);
  color=lerp(color,plaster*1.12,surround);
  // Le vitrage renvoie le ciel, davantage en vue rasante, et accroche le soleil.
  float3 sun=normalize(_GabianSunDirection.xyz);float sunUp=saturate(sun.y*5)*_GabianDay;
  float fresnel=pow(1-saturate(abs(dot(view,wall))),4);float3 sky=lerp(float3(.03,.05,.09),float3(.50,.66,.84),_GabianDay);
  float reflection=.13+.14*saturate(p.y+.5);float3 glass=lerp(float3(.075,.14,.19)*(.65+reflection),sky,.10+.7*fresnel);
  glass+=_GabianSunColor.rgb*pow(saturate(dot(reflect(-view,wall),sun)),160)*.5*sunUp;
  float occupied=step(.43,hash(cellId+float2(seed,seed*.73)));float detail=1-smoothstep(.12,.5,max(fw.x,fw.y));occupied=lerp(.22,occupied,detail);
  float3 warmth=lerp(float3(1,.51,.16),float3(1,.82,.48),hash(cellId+seed+21));
  // Every room keeps its own stable on/off state across sector reloads and hours.
  float lit=occupied*smoothstep(.03,.65,_GabianNight);
  float curtains=.65+.35*smoothstep(-.16,.15,sin(p.x*90+seed));
  float mullion=1-smoothstep(.011,.022,abs(p.x));mullion=max(mullion,1-smoothstep(.009,.019,abs(p.y-.025)));
  float3 pane=lerp(glass,warmth*.7*curtains,lit);pane=lerp(pane,plaster*.36,mullion*.85);
  color=lerp(color,pane,window);
  // Green / blue shutters flank the tall Marseille windows.
  float shutter=(box(p,float2(.34,.295),aa)-box(p,float2(.24,.31),aa));float slats=lerp(.83,.72+.22*smoothstep(.3,.7,frac(g.y*24)),1-saturate(fw.y*24));
  float3 shutterColor=style<2?float3(.17,.29,.24):float3(.20,.30,.38);color=lerp(color,shutterColor*slats,saturate(shutter));
  float ledge=box(p-float2(0,-.34),float2(.245,.024),aa);color=lerp(color,plaster*.72,ledge);
  float3 shopGlow=0;
  if(shop>.5&&g.y>0&&g.y<1){
   // Devanture cuite : pierre teintée par l'enduit de l'immeuble, store à la couleur du commerce.
   half4 front=SAMPLE_TEXTURE2D_GRAD(_BoutiqueCouleur,sampler_BoutiqueCouleur,g,dx,dy);float trade=hash(float2(seed*1.7,5.3));
   float3 awning=trade<.3?float3(.62,.13,.10):trade<.55?float3(.10,.30,.21):trade<.8?float3(.11,.22,.42):float3(.86,.78,.60);
   float tinted=smoothstep(.75,.95,front.a);float canvas=box(p-float2(0,.2),float2(.353,.065),aa)*step(.25,front.a)*step(front.a,.75);
   color=lerp(front.rgb,plaster*(.86+.10*weather)*front.rgb/.68,tinted);color=lerp(color,awning*front.rgb*1.15,canvas);
   float vitrine=box(p-float2(-.115,-.098),float2(.225,.222),aa);float open=step(.3,hash(float2(seed,9.1)));
   shopGlow=lerp(float3(1,.80,.52),float3(.85,.92,1),step(.7,trade))*vitrine*open*smoothstep(.03,.65,_GabianNight)*1.5;
   window=0;surround=0;
  }
  float3 normalT=float3((baked.xy*2-1)*relief*saturate(2-range/260),1);float shade=lerp(1,baked.a/.8,relief);
  if(quay>.5){
   float3 stone=float3(.65,.59,.45);float2 photoUv=float2(g.x*.5,g.y),photoDx=dx*float2(.5,1),photoDy=dy*float2(.5,1);
   float3 reference=SAMPLE_TEXTURE2D_GRAD(_QuaiFacade,sampler_QuaiFacade,photoUv,photoDx,photoDy).rgb;
   // Keep the ground floor open as arcades, rather than repeating apartment windows.
   float arcade=box(p,float2(.36,.44),aa);float3 ground=lerp(stone,float3(.085,.085,.073),arcade);
   float upper=step(1,g.y);color=lerp(lerp(ground,color,_ReliefReady),reference,upper);
   // Relief déduit de la photo : les loggias sombres se creusent entre les piliers clairs.
   float3 luma=float3(.3,.59,.11);float here=dot(reference,luma);
   float right=dot(SAMPLE_TEXTURE2D_GRAD(_QuaiFacade,sampler_QuaiFacade,photoUv+float2(.006,0),photoDx,photoDy).rgb,luma),over=dot(SAMPLE_TEXTURE2D_GRAD(_QuaiFacade,sampler_QuaiFacade,photoUv+float2(0,.012),photoDx,photoDy).rgb,luma);
   normalT=lerp(normalT,float3(float2(here-right,here-over)*2.2*saturate(2-range/260),1),upper);
   window*=1-quay;surround*=1-quay;shopGlow*=1-upper;
  }
  // Soleil sur le relief : faces éclairées plus claires, embrasures et dessous d'appuis dans l'ombre.
  float3 lit3=normalize(tangent*normalT.x+bitangent*normalT.y+wall*normalT.z);float direct=saturate(dot(lit3,sun));
  if(depth>.01&&dot(wall,sun)>0){float3 sunT=float3(dot(sun,tangent),dot(sun,bitangent),max(.25,dot(sun,wall)));float higher=(Relief(g+sunT.xy/sunT.z/cell*.07,shop,dx,dy).b-baked.b)*.6;direct*=1-.85*smoothstep(.03,.09,higher)*saturate(depth);}
  color*=lerp(1,.70+.52*direct,_ReliefLight*sunUp)*shade;
  // Stable daylight palette across camera movement and sector LODs.
  float3 irradiance=lerp(float3(.035,.05,.085),float3(1,1,1),_GabianDay);
  float3 emission=warmth*_WindowEmission*window*lit*curtains*(1-mullion*.9)+shopGlow;
  // Soft warmth around the frame hints at light spilling onto the facade.
  emission+=warmth*.22*surround*lit;
  return half4(MixFog(color*irradiance+emission,i.fog),1);
 }
 ENDHLSL
 }
 Pass {Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"} ZWrite On ZTest LEqual ColorMask 0
 HLSLPROGRAM
 #pragma vertex ShadowPassVertex
 #pragma fragment ShadowPassFragment
 #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
 #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
 ENDHLSL
 }
 Pass {Name "DepthOnly" Tags {"LightMode"="DepthOnly"} ZWrite On ColorMask R
 HLSLPROGRAM
 #pragma vertex depthVert
 #pragma fragment depthFrag
 struct DA{float4 p:POSITION;};float4 depthVert(DA i):SV_POSITION{return TransformObjectToHClip(i.p.xyz);}half depthFrag():SV_Target{return 0;}
 ENDHLSL
 }
 }
}
