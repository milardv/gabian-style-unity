using UnityEngine;
namespace GabianStyle {
// Ambiance sonore. Couches en boucle (Resources/Audio/Amb_*, générées par ElevenLabs) dosées selon le contexte : port,
// drisses des voiliers, terrasses, marché du matin, quais animés, ville, côte rocheuse, large, bord de l'eau, heure,
// altitude et vitesse. Sons ponctuels tirés au hasard (cloches, corne de navire, goélands, moteur de bateau, scooter).
// Musique adaptative en couches : une nappe par humeur (Nappe_jour, soir, vol, nuit) et des phrases courtes
// (Phrase_<humeur>_<n>, toutes en ré) posées au hasard par-dessus ; de temps en temps un morceau (boucle Boucle_* ou
// morceau CC0) prend le relais en fondu. Sans fichier, les couches vent, ressac, cigales et grillons retombent sur la
// synthèse d'origine.
public sealed class GabianAmbience:MonoBehaviour {
 public GabianGame game;
 const int Rate=22050;
 sealed class Layer {public string file,legacy;public System.Func<float[]> synth;public AudioSource source;public float gain=1,target,idle;public bool dead;}
 Layer wind,surf,cicadas,crickets,port,street,crowd,traffic,lapping,openSea,halyards,terrace,market,rocks,evening,swifts,heights;Layer[] layers;
 float probeAt,shore,land,above,nearWater,harbour,openWater,rocky,clock=14;
 void Start(){
  wind=Make("Amb_vent","VentAltitude",Wind,1.8f);surf=Make("Amb_ressac",null,Surf,1.6f);cicadas=Make("Amb_cigales",null,Cicadas,1.3f);crickets=Make("Amb_nuit",null,Crickets,1.4f);
  port=Make("Amb_port",null,null,1.8f);street=Make("Amb_rue",null,null,1.8f);crowd=Make("Amb_foule",null,null,1.8f);traffic=Make("Amb_circulation",null,null,1.8f);lapping=Make("Amb_clapot",null,null,1.8f);openSea=Make("Amb_large",null,null,1.8f);
  halyards=Make("Amb_drisses",null,null,1.8f);terrace=Make("Amb_terrasse",null,null,1.8f);market=Make("Amb_marche",null,null,1.8f);rocks=Make("Amb_rochers",null,null,1.8f);
  evening=Make("Amb_soiree",null,null,1.8f);swifts=Make("Amb_martinets",null,null,1.8f);heights=Make("Amb_altitude",null,null,1.8f);
  layers=new[]{wind,surf,cicadas,crickets,port,street,crowd,traffic,lapping,openSea,halyards,terrace,market,rocks,evening,swifts,heights};
  // Random est interdit dans un initialiseur de champ : premier tirage ici.
  foreach(var e in events)e.next=Random.Range(e.min*.3f,e.max*.6f);
  oneShot=gameObject.AddComponent<AudioSource>();oneShot.spatialBlend=0;oneShot.playOnAwake=false;
 }
 Layer Make(string file,string legacy,System.Func<float[]> synth,float gain)=>new Layer{file=file,legacy=legacy,synth=synth,gain=gain};

 // --- Chargement à la demande --------------------------------------------------------------------------------------
 // Un son n'est chargé (en arrière-plan) qu'au moment où il doit jouer, et libéré après un long silence : charger les
 // ~70 sons au démarrage décodait près de 500 Mo d'audio d'un coup et faisait saccader l'arrivée dans la ville.
 readonly System.Collections.Generic.Dictionary<string,AudioClip> clips=new();readonly System.Collections.Generic.HashSet<string> pending=new(),missing=new();
 AudioClip Clip(string name,out bool known){
  if(clips.TryGetValue(name,out var clip)){known=true;return clip;}known=missing.Contains(name);if(known)return null;
  if(pending.Add(name)){var request=Resources.LoadAsync<AudioClip>("Audio/"+name);request.completed+=_=>{pending.Remove(name);if(request.asset is AudioClip c)clips[name]=c;else missing.Add(name);};}
  return null;}
 AudioClip Clip(string name)=>Clip(name,out _);
 void Release(string name){if(!clips.TryGetValue(name,out var clip))return;foreach(var s in GetComponents<AudioSource>())if(s.clip==clip&&s.isPlaying)return;
  foreach(var s in GetComponents<AudioSource>())if(s.clip==clip)s.clip=null;clips.Remove(name);Resources.UnloadAsset(clip);}
 void Feed(Layer l,float dt){
  if(l.source){if(l.target>0||l.source.volume>0){l.idle=0;return;}l.idle+=dt;if(l.idle<90)return;
   var old=l.source.clip;l.source.Stop();l.source.clip=null;Destroy(l.source);l.source=null;l.idle=0;if(!old)return;if(old.name.EndsWith("synthétique"))Destroy(old);else Release(old.name);return;}
  if(l.dead||l.target<=0)return;
  var clip=Clip(l.file,out bool known);if(!clip&&known&&l.legacy!=null)clip=Clip(l.legacy,out known);if(!clip&&!known)return;
  if(!clip){if(l.synth==null){l.dead=true;return;}var s=l.synth();clip=AudioClip.Create(l.file+" synthétique",s.Length,1,Rate,false);clip.SetData(s,0);l.gain=1;}
  var source=gameObject.AddComponent<AudioSource>();source.loop=true;source.spatialBlend=0;source.volume=0;source.playOnAwake=false;source.clip=clip;
  // Départ à un endroit au hasard : deux couches proches ne bouclent pas en phase.
  source.time=Random.Range(0,clip.length*.9f);source.Play();l.source=source;}
 public static float MusicVolume{get=>PlayerPrefs.GetFloat("gabian-native:music",.35f);set=>PlayerPrefs.SetFloat("gabian-native:music",value);}
 void OnDestroy(){foreach(var source in GetComponents<AudioSource>())if(source.clip&&source.clip.name.EndsWith("synthétique"))Destroy(source.clip);}

 // --- Synthèse de secours ------------------------------------------------------------------------------------------
 static float[] Noise(int length,int seed,float low,float high){int fade=Rate/2;var raw=new float[length+fade];var random=new System.Random(seed);float a=0,b=0;for(int i=0;i<raw.Length;i++){float white=(float)random.NextDouble()*2-1;a+=(white-a)*high;b+=(a-b)*low;raw[i]=a-b;}var loop=new float[length];for(int i=0;i<length;i++){if(i<fade){float t=(float)i/fade;loop[i]=raw[i]*Mathf.Sqrt(t)+raw[length+i]*Mathf.Sqrt(1-t);}else loop[i]=raw[i];}return loop;}
 static float Cycle(int i,int length,float cycles)=>Mathf.Sin(i*(Mathf.PI*2*cycles/length));
 static float[] Wind(){int n=Rate*6;var s=Noise(n,19,.004f,.09f);for(int i=0;i<n;i++)s[i]*=3.2f*(.72f+.2f*Cycle(i,n,1)+.08f*Cycle(i,n,5));return s;}
 static float[] Surf(){int n=Rate*12;var rumble=Noise(n,7,.002f,.03f);var hiss=Noise(n,11,.05f,.4f);for(int i=0;i<n;i++){float swell=.5f+.5f*Cycle(i,n,2),wash=.5f+.5f*Mathf.Sin(i*(Mathf.PI*2*5/n)+1.3f);float envelope=.12f+.68f*swell*swell*swell+.2f*wash*wash;rumble[i]=rumble[i]*2.4f+hiss[i]*1.5f*envelope;}return rumble;}
 static float[] Cicadas(){int n=Rate*4;var s=Noise(n,23,.55f,.9f);for(int i=0;i<n;i++){float pulse=.5f+.5f*Cycle(i,n,46),chorus=.8f+.2f*Cycle(i,n,2);s[i]*=1.6f*(.35f+.65f*pulse*pulse)*chorus;}return s;}
 static float[] Crickets(){int n=Rate*4;var s=new float[n];Voice(s,4300,.5f,0,.5f);Voice(s,4650,.8f,.21f,.33f);Voice(s,3980,1,.47f,.27f);return s;}
 static void Voice(float[] s,int frequency,float period,float offset,float gain){for(int i=0;i<s.Length;i++){float t=(float)i/Rate,u=Mathf.Repeat(t-offset,period);int k=(int)(u/.03f);float v=u-k*.03f;if(k>2||v>.018f)continue;float window=Mathf.Sin(v/.018f*Mathf.PI);s[i]+=Mathf.Sin(t*frequency*Mathf.PI*2)*window*window*gain;}}

 // --- Contexte -----------------------------------------------------------------------------------------------------
 void Probe(){var state=game.state;var world=game.world;float x=state.x,z=state.z;int water=world.IsWater(x,z)?3:0,total=3,close=0;
  for(int ring=0;ring<3;ring++){float radius=ring==0?20:ring==1?60:160;for(int i=0;i<8;i++){float angle=i*Mathf.PI/4;bool w=world.IsWater(x+Mathf.Sin(angle)*radius,z+Mathf.Cos(angle)*radius);if(ring==0){if(w)close++;continue;}total++;if(w)water++;}}
  shore=Mathf.Clamp01(water*1.6f/total);openWater=Mathf.InverseLerp(.75f,1,(float)water/total);land=world.IsWater(x,z)?0:1;nearWater=Mathf.Clamp01(close/3f);
  // Côte rocheuse : le sol se relève vite autour de l'eau (corniche, îles, calanques) plutôt qu'une plage ou un quai.
  float peak=0;for(int i=0;i<8;i++){float angle=i*Mathf.PI/4,px=x+Mathf.Sin(angle)*40,pz=z+Mathf.Cos(angle)*40;if(!world.IsWater(px,pz)&&world.HasGround(px,pz))peak=Mathf.Max(peak,world.Height(px,pz));}
  rocky=Mathf.InverseLerp(4,18,peak);
  above=land>0&&world.HasGround(x,z)?Mathf.Max(0,state.altitude-world.Height(x,z)):state.altitude;
  // Bassin du Vieux-Port et ses quais (repère jeu : x est, z sud).
  harbour=x>-660&&x<430&&z>-60&&z<480?1:0;}

 // --- Sons ponctuels -----------------------------------------------------------------------------------------------
 sealed class Event {public string name;public float min,max,volume,next;public Event(string n,float a,float b,float v){name=n;min=a;max=b;volume=v;}}
 readonly Event[] events={new Event("Sfx_cloches",150,320,.32f),new Event("Sfx_corne",110,260,.28f),new Event("Sfx_goelands",14,45,.34f),new Event("Sfx_moteur",35,90,.22f),new Event("Sfx_scooter",22,60,.22f),
  new Event("Sfx_petanque",40,110,.26f),new Event("Sfx_klaxon",30,80,.18f),new Event("Sfx_sirene",120,300,.16f),new Event("Sfx_chien",50,140,.18f),
  new Event("Sfx_enfants",70,180,.18f),new Event("Sfx_cloche_bateau",60,160,.22f),new Event("Sfx_avion",150,360,.16f),new Event("Sfx_drisse",18,50,.22f)};
 AudioSource oneShot;
 bool Allowed(Event e,float day){switch(e.name){
  case "Sfx_cloches":return land>0&&day>.3f&&above<250;
  case "Sfx_corne":return (harbour>0||shore>.3f)&&above<300;
  case "Sfx_goelands":return (harbour>0||shore>.2f)&&above<150;
  case "Sfx_moteur":return (harbour>0||nearWater>0)&&above<60;
  case "Sfx_scooter":return land>0&&harbour<1&&above<35&&day>.2f;
  case "Sfx_petanque":return land>0&&above<40&&clock>=10&&clock<21;
  case "Sfx_klaxon":return land>0&&above<50&&day>.2f;
  case "Sfx_sirene":return land>0&&above<200;
  case "Sfx_chien":return land>0&&above<40;
  case "Sfx_enfants":return land>0&&harbour<1&&above<60&&clock>=8.5f&&clock<18;
  case "Sfx_cloche_bateau":return (harbour>0||nearWater>0)&&above<60;
  case "Sfx_avion":return above>20||land>0;
  case "Sfx_drisse":return harbour>0&&above<40;}return false;}
 void UpdateEvents(float dt,float day){foreach(var e in events){e.next-=dt;if(e.next>0)continue;if(!Allowed(e,day)){e.next=Random.Range(e.min,e.max);continue;}
  // Premier passage autorisé : chargement, puis lecture dès qu'il est prêt.
  var clip=Clip(e.name,out bool known);if(!clip){e.next=known?float.MaxValue:1;continue;}
  e.next=Random.Range(e.min,e.max);oneShot.pitch=Random.Range(.94f,1.06f);oneShot.panStereo=Random.Range(-.6f,.6f);oneShot.PlayOneShot(clip,e.volume);}}

 // --- Musique adaptative -------------------------------------------------------------------------------------------
 static readonly string[] Moods={"jour","soir","vol","nuit"};
 static readonly string[] Tracks={"MusiqueVillageMarin","MusiqueGuitare"};const int MaxPhrases=12;
 readonly System.Collections.Generic.Dictionary<string,float> moodUsed=new();readonly System.Collections.Generic.List<AudioClip> pool=new();
 AudioSource[] beds,voices,deck;readonly float[] voiceGain=new float[3];
 string bedMood="",pieceMood="";int bedLive,live,voiceNext,tracksIndex;AudioClip lastPhrase;
 float bedFade,layered,layeredFor,layeredSpan=180,phraseIn=2,pieceFor,length,fadeLeft,releaseAt;bool inPiece;
 void InitMusic(){
  AudioSource Source(bool loop){var s=gameObject.AddComponent<AudioSource>();s.spatialBlend=0;s.playOnAwake=false;s.ignoreListenerPause=true;s.volume=0;s.loop=loop;return s;}
  beds=new[]{Source(true),Source(true)};voices=new[]{Source(false),Source(false),Source(false)};deck=new[]{Source(false),Source(false)};}
 string Mood(){if(game==null||!game.started)return "jour";var t=game.timeOfDay;float night=t?t.night:0,hour=t?t.hour:14;bool airborne=game.vehicle=="bird"||game.vehicle=="plane"||game.vehicle=="parachute";
  if(night>.5f)return "nuit";if(airborne&&game.state.altitude>90)return "vol";if(hour>=18.5f||hour<7.5f)return "soir";return "jour";}
 (AudioClip clip,bool loop) Pick(string m){
  // Le jour alterne la boucle méditerranéenne et les morceaux CC0 ; un morceau encore en chargement cède son tour.
  if(m=="jour"&&++tracksIndex%3!=0){var track=Clip(Tracks[tracksIndex%Tracks.Length]);if(track)return (track,false);}
  var loop=Clip("Boucle_"+m,out bool known);return (loop?loop:known?Clip("Boucle_jour"):null,true);}
 void StartPiece(string m){var (clip,loop)=Pick(m);if(!clip)return;live=1-live;var next=deck[live];next.clip=clip;next.loop=loop;next.volume=0;next.time=0;next.Play();pieceMood=m;pieceFor=0;length=clip.length;fadeLeft=4;inPiece=true;}
 // Le morceau suivant se charge pendant les dernières secondes des couches.
 void Preload(string m){if(m=="jour"&&(tracksIndex+1)%3!=0)Clip(Tracks[(tracksIndex+1)%Tracks.Length]);Clip("Boucle_"+m);}
 void StopDeck(AudioSource source){source.Stop();var clip=source.clip;source.clip=null;if(clip)Release(clip.name);}
 // Libère les clips d'une humeur inutilisée depuis deux minutes (le vol va et vient : pas de rechargement à chaque fois).
 void ReleaseMoods(){if(Time.unscaledTime<releaseAt)return;releaseAt=Time.unscaledTime+10;
  foreach(var m in Moods){if(m==bedMood||m==pieceMood&&inPiece)continue;if(moodUsed.TryGetValue(m,out float used)&&Time.unscaledTime-used<120)continue;
   Release("Nappe_"+m);Release("Boucle_"+m);for(int i=1;i<=MaxPhrases;i++)Release("Phrase_"+m+"_"+i);}}
 void UpdateMusic(float dt){if(beds==null)InitMusic();
  // La nappe d'une nouvelle humeur se charge pendant que l'ancienne continue.
  string wanted=Mood();Clip("Nappe_"+wanted,out bool ready);if(!ready){if(bedMood==""&&!inPiece)return;wanted=bedMood!=""?bedMood:pieceMood;}
  for(int i=1;i<=MaxPhrases;i++)Clip("Phrase_"+wanted+"_"+i);
  bool hasLayers=Clip("Nappe_"+wanted)!=null;float target=MusicVolume*(game!=null&&game.paused?.6f:1);
  // Couches pendant quelques minutes, puis un morceau : une boucle joue deux passages, un morceau va jusqu'au bout ;
  // un changement d'humeur écourte la boucle après un passage. Sans nappe, les morceaux s'enchaînent comme avant.
  if(inPiece){pieceFor+=dt;var cur=deck[live];
   bool done=!cur.isPlaying||(cur.loop?pieceFor>=length*2||(wanted!=pieceMood&&pieceFor>=length):cur.time>=length-4);
   if(done&&fadeLeft<=0){if(hasLayers){inPiece=false;layeredFor=0;layeredSpan=Random.Range(150f,260f);}else StartPiece(wanted);}}
  else if(!hasLayers)StartPiece(wanted);
  else{layeredFor+=dt;if(layeredFor>=layeredSpan-20)Preload(wanted);if(layeredFor>=layeredSpan&&layered>.99f)StartPiece(wanted);}
  if(fadeLeft>0){fadeLeft-=dt;float k=1-Mathf.Clamp01(fadeLeft/4);deck[live].volume=target*k;deck[1-live].volume=Mathf.Min(deck[1-live].volume,target*(1-k));if(fadeLeft<=0)StopDeck(deck[1-live]);}
  else{deck[live].volume=Mathf.MoveTowards(deck[live].volume,inPiece?target:0,dt*.25f);if(!inPiece&&deck[live].volume<=0&&deck[live].clip)StopDeck(deck[live]);}
  layered=Mathf.MoveTowards(layered,inPiece?0:1,dt/4);
  // Nappe : fondu enchaîné de 6 s quand l'humeur change, départ à un endroit au hasard.
  if(hasLayers&&wanted!=bedMood){bedLive=1-bedLive;var bed=beds[bedLive];bed.clip=Clip("Nappe_"+wanted);bed.time=Random.Range(0,bed.clip.length*.9f);bed.volume=0;bed.Play();bedMood=wanted;bedFade=6;}
  float b=1;if(bedFade>0){bedFade-=dt;b=1-Mathf.Clamp01(bedFade/6);if(bedFade<=0)beds[1-bedLive].Stop();}
  beds[bedLive].volume=target*.55f*layered*b;beds[1-bedLive].volume=Mathf.Min(beds[1-bedLive].volume,target*.55f*layered*(1-b));
  if(bedMood!="")moodUsed[bedMood]=Time.unscaledTime;if(inPiece)moodUsed[pieceMood]=Time.unscaledTime;ReleaseMoods();
  // Phrases : une à la fois, quelques secondes de silence entre deux, jamais deux fois la même d'affilée.
  if(!inPiece&&layered>.5f&&bedMood!=""){phraseIn-=dt;if(phraseIn<=0){
   pool.Clear();for(int i=1;i<=MaxPhrases;i++){var c=Clip("Phrase_"+bedMood+"_"+i);if(c)pool.Add(c);}
   if(pool.Count==0)phraseIn=1;else{
   AudioClip clip;do clip=pool[Random.Range(0,pool.Count)];while(pool.Count>1&&clip==lastPhrase);lastPhrase=clip;
   var v=voices[voiceNext];voiceGain[voiceNext]=Random.Range(.55f,.85f);voiceNext=(voiceNext+1)%voices.Length;
   v.clip=clip;v.panStereo=Random.Range(-.4f,.4f);v.Play();
   // Les phrases finissent sur ~4,5 s de réverbération : la suivante peut entrer dans la queue.
   phraseIn=Mathf.Max(2,clip.length-4.5f)+(bedMood=="vol"?Random.Range(1.5f,5):Random.Range(3f,11));}}}
  for(int i=0;i<voices.Length;i++)voices[i].volume=target*voiceGain[i]*layered;}

 // --- Mixage -------------------------------------------------------------------------------------------------------
 void Update(){float dt=Time.unscaledDeltaTime;UpdateMusic(dt);if(game==null||game.world==null||!game.started)return;
  bool active=!game.paused&&!game.sectorLoading&&game.world.Ready;foreach(var l in layers)l.target=0;
  float day=game.timeOfDay?game.timeOfDay.daylight:1,night=game.timeOfDay?game.timeOfDay.night:0,hour=game.timeOfDay?game.timeOfDay.hour:14;clock=hour;
  if(active){probeAt-=dt;if(probeAt<=0){probeAt=.5f;Probe();}
   var state=game.state;float speed=Mathf.Abs(state.speed);bool airborne=game.vehicle=="bird"||game.vehicle=="plane"||game.vehicle=="parachute";
   wind.target=(Mathf.Lerp(.022f,.15f,Mathf.InverseLerp(3,45,speed))+.03f*Mathf.InverseLerp(60,400,state.altitude))*(airborne?1:.6f);if(wind.source)wind.source.pitch=Mathf.Lerp(wind.source.pitch,Mathf.Lerp(.75f,1.4f,Mathf.InverseLerp(0,50,speed)),1-Mathf.Exp(-3*dt));
   float low=1-Mathf.InverseLerp(10,120,above),ground=1-Mathf.InverseLerp(15,90,above),calm=1-.5f*Mathf.InverseLerp(15,40,speed);
   surf.target=.10f*shore*(1-harbour)*(1-.6f*rocky)*(1-Mathf.InverseLerp(15,180,state.altitude));
   rocks.target=.12f*shore*(1-harbour)*(1-openWater)*rocky*(1-Mathf.InverseLerp(10,140,state.altitude));
   // Drisses : marinas du Vieux-Port, plus présentes la nuit quand la ville se tait.
   halyards.target=.10f*harbour*Mathf.Max(nearWater,.45f)*(1-Mathf.InverseLerp(6,70,above))*Mathf.Lerp(.75f,1.3f,night);
   // Terrasses de 8 h à minuit, marché aux poissons le matin (7 h - 13 h), au niveau du quai.
   float open=Mathf.InverseLerp(7.5f,9,hour)*(1-Mathf.InverseLerp(23,24,hour)),morning=Mathf.InverseLerp(6.5f,7.5f,hour)*(1-Mathf.InverseLerp(12,13.5f,hour));
   terrace.target=.09f*harbour*land*ground*calm*open;
   market.target=.10f*harbour*Mathf.Max(land,nearWater*.6f)*ground*morning;
   port.target=.12f*harbour*Mathf.Max(shore,.4f)*low;
   lapping.target=.14f*nearWater*(1-Mathf.InverseLerp(2,9,state.altitude))*calm;
   openSea.target=.10f*openWater*(1-harbour)*(1-Mathf.InverseLerp(40,200,state.altitude));
   street.target=.09f*land*ground*calm*Mathf.Lerp(.3f,1,day);
   crowd.target=.11f*harbour*Mathf.Max(land,shore*.6f)*ground*day;
   traffic.target=.06f*land*(1-Mathf.InverseLerp(20,220,above))+.02f*(1-openWater)*Mathf.InverseLerp(60,250,state.altitude);
   cicadas.target=.05f*land*(1-harbour)*ground*day*day;crickets.target=.07f*land*ground*night;
   // Soirée des bars du port (20 h - 2 h), martinets au-dessus des toits au crépuscule, souffle d'altitude en vol.
   float late=Mathf.Max(Mathf.InverseLerp(19.5f,21,hour),1-Mathf.InverseLerp(1,2.5f,hour)),dusk=Mathf.InverseLerp(18,19,hour)*(1-Mathf.InverseLerp(21,21.8f,hour));
   evening.target=.10f*harbour*Mathf.Max(land,nearWater*.6f)*ground*late;
   swifts.target=.07f*land*(1-openWater)*(1-Mathf.InverseLerp(80,220,above))*dusk;
   heights.target=.09f*(airborne?1:0)*Mathf.InverseLerp(150,450,state.altitude);
   UpdateEvents(dt,day);
  }
  foreach(var l in layers){Feed(l,dt);if(l.source)l.source.volume=Mathf.MoveTowards(l.source.volume,l.target*l.gain,dt*.12f);}
 }
}
}
