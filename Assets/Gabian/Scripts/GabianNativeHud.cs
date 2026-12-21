using System;using System.Collections.Generic;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.EventSystems;using UnityEngine.UI;
namespace GabianStyle {
// Interface de jeu Linux : écran titre, HUD de vol, menu pause, options, commandes et salon multijoueur.
// Verre sombre et or marseillais ; navigation clavier, souris et manette (InputSystemUIInputModule).
public sealed class GabianNativeHud:MonoBehaviour {
 public GabianGame game;public GabianNativeMultiplayer multiplayer;
 StreetLocator streets;Canvas canvas;Font font,serif;Sprite round,pill;Texture2D gradient;
 UnityEngine.Rendering.RenderPipelineAsset originalPipeline;UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset desktopPipeline;
 // Écrans et panneaux.
 RectTransform title,hud,pauseMenu,options,controls,lobby,hints,loadingChip;CanvasGroup titleGroup,hudGroup;
 Text location,locationKind,speed,altitude,vehicleName,score,fpsText,notice,loadingText,hintText,compassHeading,status,room,players,commandHelp,progressText;
 Image progressFill;RectTransform compassStrip;readonly List<(RectTransform rect,float angle)> compassMarks=new List<(RectTransform,float)>();
 Button launch,joinRoom,createRoom,copyInvite,leaveRoom,meetFriend,pauseResume;Dropdown transport,sector,paint;InputField pseudo,code;RawImage qr;Texture2D qrTexture;Slider power,trim,tilt;RectTransform planeControls,boatControls,sailControls;
 Choice titleVehicle,titleSector;Text titleVehicleText,titleSectorText;
 float updateAt,hintsUntil,lookSensitivity=.2f;bool syncing;string lastVehicle="";readonly Dictionary<string,Text> names=new Dictionary<string,Text>();
 static readonly Color Glass=new Color32(10,16,28,214),GlassLight=new Color32(22,32,52,230),Line=new Color32(255,255,255,26),TextMain=new Color32(244,239,228,255),Muted=new Color32(170,180,198,255),Gold=new Color32(255,198,84,255),GoldDim=new Color32(255,198,84,60),Azure=new Color32(86,152,255,255),Shade=new Color32(4,8,16,170);
 readonly string[] vehicles={"bird","human","scooter","car","sailboat","plane"},vehicleNames={"Gabian","Piéton en maillot OM","Vespa","Ford Mustang","Voilier","Avion Saint-Exupéry"};
 readonly string[] sectors={"port","transbordeur","bonnemere","borely","grandport","corniche","velodrome","frioul","calanques"},sectorNames={"Vieux-Port","Pont transbordeur","Bonne Mère","Borély · départ avion","Grand Port maritime","Corniche","Vélodrome","Frioul","Calanques"};
 int titleVehicleIndex,titleSectorIndex;

 // ------------------------------------------------------------------ construction
 public void Initialize(GabianGame owner,Canvas existing){
  game=owner;font=owner.font?owner.font:Resources.Load<Font>("Fonts/dm-sans-400");if(!font)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");serif=Resources.Load<Font>("Fonts/dm-serif-italic")??font;
  canvas=existing;canvas.sortingOrder=15;var scaler=canvas.GetComponent<CanvasScaler>();if(scaler){scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;}
  if(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset pipeline){originalPipeline=QualitySettings.renderPipeline;desktopPipeline=Instantiate(pipeline);desktopPipeline.renderScale=PlayerPrefs.GetFloat("gabian-native:scale",SystemInfo.graphicsMemorySize>=1024?1:.85f);QualitySettings.renderPipeline=desktopPipeline;}
  if(!FindFirstObjectByType<EventSystem>()){var es=new GameObject("Entrées Linux",typeof(EventSystem));es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();}
  multiplayer=new GameObject("Multijoueur Linux").AddComponent<GabianNativeMultiplayer>();multiplayer.game=game;multiplayer.Changed+=UpdateLobby;
  round=RoundedSprite(64,14);pill=RoundedSprite(64,31);gradient=HorizontalGradient();
  AudioListener.volume=PlayerPrefs.GetFloat("gabian-native:volume",.8f);lookSensitivity=PlayerPrefs.GetFloat("gabian-native:look",.2f);game.showPlaceLabels=PlayerPrefs.GetInt("gabian-native:labels",1)==1;
  streets=new StreetLocator();
  BuildHud();BuildControls();BuildLobby();BuildOptions();BuildPause();BuildTitle();
  ShowTitle(true);
 }

 void BuildTitle(){
  title=Stretch(canvas.transform,"Écran titre");titleGroup=title.gameObject.AddComponent<CanvasGroup>();
  var fade=new GameObject("Dégradé",typeof(RectTransform),typeof(RawImage));fade.transform.SetParent(title,false);var fr=fade.GetComponent<RectTransform>();fr.anchorMin=Vector2.zero;fr.anchorMax=new Vector2(.62f,1);fr.offsetMin=fr.offsetMax=Vector2.zero;var raw=fade.GetComponent<RawImage>();raw.texture=gradient;raw.color=new Color(1,1,1,.96f);raw.raycastTarget=false;
  var logo=Label(title,"Gabian",150,serif,TextMain);Anchor(logo.rectTransform,new Vector2(0,1),new Vector2(120,-120),new Vector2(900,190));
  var tag=Label(title,"MARSEILLE · VUE DU CIEL",22,font,Gold);Anchor(tag.rectTransform,new Vector2(0,1),new Vector2(128,-300),new Vector2(700,34));tag.gameObject.AddComponent<LetterSpacing>();
  var sub=Label(title,"Survole le Vieux-Port reconstruit d'après photos, LiDAR et données ouvertes.",22,font,Muted);Anchor(sub.rectTransform,new Vector2(0,1),new Vector2(128,-340),new Vector2(760,34));
  float y=-430;
  launch=MenuItem(title,"Décoller",ref y,()=>Launch());
  titleVehicle=ChoiceItem(title,"Monture",ref y,out titleVehicleText,d=>{titleVehicleIndex=(titleVehicleIndex+d+vehicles.Length)%vehicles.Length;RefreshTitleChoices();});
  titleSector=ChoiceItem(title,"Destination",ref y,out titleSectorText,d=>{titleSectorIndex=(titleSectorIndex+d+sectors.Length)%sectors.Length;RefreshTitleChoices();});
  MenuItem(title,"À plusieurs",ref y,()=>Open(lobby)).name="Titre · À plusieurs";
  MenuItem(title,"Options",ref y,()=>Open(options));
  MenuItem(title,"Quitter",ref y,()=>Application.Quit());
  // Barre de chargement du décor.
  var bar=Box(title,"Chargement",new Vector2(0,0),new Vector2(128,96),new Vector2(560,6),new Color(1,1,1,.12f),pill);
  progressFill=Box(bar,"Progression",new Vector2(0,.5f),Vector2.zero,new Vector2(0,6),Gold,pill).GetComponent<Image>();progressFill.rectTransform.pivot=new Vector2(0,.5f);
  progressText=Label(title,"",18,font,Muted);Anchor(progressText.rectTransform,new Vector2(0,0),new Vector2(128,112),new Vector2(700,30));
  var credits=Label(title,"Données : IGN (BD TOPO, LiDAR HD) · Métropole AMP · Panoramax · © contributeurs OpenStreetMap · Wikimedia Commons",15,font,new Color(Muted.r,Muted.g,Muted.b,.8f));credits.alignment=TextAnchor.LowerRight;Anchor(credits.rectTransform,new Vector2(1,0),new Vector2(-48,40),new Vector2(1200,24));
  var keys=Label(title,"↑ ↓  choisir     ◂ ▸  changer     Entrée  valider",17,font,Muted);Anchor(keys.rectTransform,new Vector2(0,0),new Vector2(128,40),new Vector2(700,26));
  titleVehicleIndex=Mathf.Max(0,Array.IndexOf(vehicles,game.vehicle));titleSectorIndex=Mathf.Max(0,Array.IndexOf(sectors,game.sector));RefreshTitleChoices();
 }

 void BuildHud(){
  hud=Stretch(canvas.transform,"HUD");hudGroup=hud.gameObject.AddComponent<CanvasGroup>();hudGroup.blocksRaycasts=false;
  // Lieu.
  var place=Box(hud,"Lieu",new Vector2(0,1),new Vector2(40,-36),new Vector2(520,92),Glass,round);
  locationKind=Label(place,"VIEUX-PORT",15,font,Gold);At(locationKind.rectTransform,26,16,470,22);locationKind.gameObject.AddComponent<LetterSpacing>();
  location=Label(place,"Marseille",30,serif,TextMain);At(location.rectTransform,26,38,480,44);location.horizontalOverflow=HorizontalWrapMode.Overflow;
  // Boussole.
  var compass=Box(hud,"Boussole",new Vector2(.5f,1),new Vector2(0,-36),new Vector2(520,58),Glass,pill);var mask=compass.gameObject.AddComponent<RectMask2D>();mask.padding=new Vector4(18,0,18,0);
  compassStrip=new GameObject("Graduations",typeof(RectTransform)).GetComponent<RectTransform>();compassStrip.SetParent(compass,false);compassStrip.anchorMin=compassStrip.anchorMax=new Vector2(.5f,.5f);compassStrip.sizeDelta=Vector2.zero;
  string[] cards={"N","NE","E","SE","S","SO","O","NO"};for(int k=0;k<72;k++){float a=k*5;var m=k%9==0?Label(compassStrip,cards[k/9],20,font,k==0?Gold:TextMain):Label(compassStrip,k%3==0?"|":"·",14,font,Muted);m.alignment=TextAnchor.MiddleCenter;m.rectTransform.sizeDelta=new Vector2(44,40);compassMarks.Add((m.rectTransform,a));}
  var needle=Box(compass,"Repère",new Vector2(.5f,0),new Vector2(0,4),new Vector2(26,4),Gold,pill);
  compassHeading=Label(hud,"",15,font,Muted);compassHeading.alignment=TextAnchor.UpperCenter;Anchor(compassHeading.rectTransform,new Vector2(.5f,1),new Vector2(0,-100),new Vector2(200,24));
  // Vitesse et altitude.
  var gauge=Box(hud,"Vol",new Vector2(0,0),new Vector2(40,40),new Vector2(330,150),Glass,round);
  speed=Label(gauge,"0",64,font,TextMain);At(speed.rectTransform,26,14,190,76);var kmh=Label(gauge,"km/h",18,font,Muted);At(kmh.rectTransform,196,46,100,30);
  altitude=Label(gauge,"↑ 0 m",22,font,Gold);At(altitude.rectTransform,28,88,140,32);vehicleName=Label(gauge,"Gabian",18,font,Muted);vehicleName.alignment=TextAnchor.UpperRight;At(vehicleName.rectTransform,150,92,156,30);
  // Score.
  var points=Box(hud,"Score",new Vector2(1,1),new Vector2(-40,-36),new Vector2(250,92),Glass,round);
  var pl=Label(points,"POINTS",15,font,Gold);pl.alignment=TextAnchor.UpperRight;At(pl.rectTransform,20,16,206,22);pl.gameObject.AddComponent<LetterSpacing>();
  score=Label(points,"0",36,font,TextMain);score.alignment=TextAnchor.UpperRight;At(score.rectTransform,20,36,206,48);
  fpsText=Label(hud,"",15,font,Muted);fpsText.alignment=TextAnchor.UpperRight;Anchor(fpsText.rectTransform,new Vector2(1,1),new Vector2(-44,-136),new Vector2(240,24));
  // Aide contextuelle, notifications, chargement de quartier.
  hints=Box(hud,"Aide",new Vector2(.5f,0),new Vector2(0,40),new Vector2(980,58),Glass,pill);hintText=Label(hints,"",19,font,TextMain);hintText.alignment=TextAnchor.MiddleCenter;hintText.supportRichText=true;Fill(hintText.rectTransform,20,0);
  notice=Label(hud,"",20,font,TextMain);notice.alignment=TextAnchor.UpperCenter;Anchor(notice.rectTransform,new Vector2(.5f,1),new Vector2(0,-136),new Vector2(1000,60));notice.gameObject.AddComponent<Shadow>().effectColor=new Color(0,0,0,.7f);
  loadingChip=Box(hud,"Chargement du quartier",new Vector2(1,0),new Vector2(-40,40),new Vector2(360,52),Glass,pill);loadingText=Label(loadingChip,"Chargement du quartier…",18,font,Gold);loadingText.alignment=TextAnchor.MiddleCenter;Fill(loadingText.rectTransform,12,0);
  var keys=Label(hud,"Échap  menu      F1  commandes      V  vue",15,font,Muted);keys.alignment=TextAnchor.LowerRight;Anchor(keys.rectTransform,new Vector2(1,0),new Vector2(-44,104),new Vector2(600,24));
 }

 void BuildPause(){
  pauseMenu=Stretch(canvas.transform,"Menu pause");pauseMenu.gameObject.AddComponent<Image>().color=Shade;
  var card=Box(pauseMenu,"Carte",new Vector2(.5f,.5f),Vector2.zero,new Vector2(520,640),Glass,round);
  var t=Label(card,"Pause",64,serif,TextMain);t.alignment=TextAnchor.UpperCenter;At(t.rectTransform,0,34,520,90);
  float y=-150;pauseResume=MenuItem(card,"Reprendre",ref y,()=>ClosePanels(),true);
  MenuItem(card,"Commandes · F1",ref y,()=>Open(controls),true);
  MenuItem(card,"À plusieurs",ref y,()=>Open(lobby),true);
  MenuItem(card,"Options",ref y,()=>Open(options),true);
  MenuItem(card,"Plein écran",ref y,()=>Screen.fullScreen=!Screen.fullScreen,true);
  MenuItem(card,"Quitter le jeu",ref y,()=>Application.Quit(),true);
  pauseMenu.gameObject.SetActive(false);
 }

 void BuildOptions(){
  options=Drawer("Options");float y=110;
  var lq=Section(options,"Qualité d'image",ref y);var q=SliderRow(options,ref y,.6f,1f,desktopPipeline?desktopPipeline.renderScale:1,v=>{if(desktopPipeline)desktopPipeline.renderScale=v;PlayerPrefs.SetFloat("gabian-native:scale",v);});
  Section(options,"Volume",ref y);SliderRow(options,ref y,0,1,AudioListener.volume,v=>{AudioListener.volume=v;PlayerPrefs.SetFloat("gabian-native:volume",v);});
  Section(options,"Musique",ref y);SliderRow(options,ref y,0,1,GabianAmbience.MusicVolume,v=>GabianAmbience.MusicVolume=v);
  Section(options,"Sensibilité de la souris",ref y);SliderRow(options,ref y,.05f,.6f,lookSensitivity,v=>{lookSensitivity=v;PlayerPrefs.SetFloat("gabian-native:look",v);});
  Section(options,"Heure à Marseille",ref y);SliderRow(options,ref y,0,24,14,v=>game.SetTimeOfDay(v.ToString(System.Globalization.CultureInfo.InvariantCulture)));
  y+=10;Toggle(options,"Noms des lieux",ref y,PlayerPrefs.GetInt("gabian-native:labels",1)==1,v=>{labelsWanted=v;if(!title.gameObject.activeSelf)game.showPlaceLabels=v;PlayerPrefs.SetInt("gabian-native:labels",v?1:0);});
  Toggle(options,"Images par seconde",ref y,PlayerPrefs.GetInt("gabian-native:fps",0)==1,v=>PlayerPrefs.SetInt("gabian-native:fps",v?1:0));
  Toggle(options,"Plein écran",ref y,Screen.fullScreen,v=>Screen.fullScreen=v);
  options.gameObject.SetActive(false);
 }

 void BuildControls(){
  controls=Drawer("Ta balade");float y=110;
  Section(controls,"Monture",ref y);transport=Dropdown(controls,"Transport",y,vehicleNames,i=>{if(!syncing)game.SelectVehicle(vehicles[i]);});y+=62;
  Section(controls,"Destination",ref y);sector=Dropdown(controls,"Destination",y,sectorNames,i=>{if(syncing)return;if(sectors[i]=="transbordeur")game.VisitTransporter("");else game.GoToSector(sectors[i]);});y+=70;
  Wide(controls,"Monter / descendre · E",ref y,()=>game.InteractTransport(""));
  var r=Wide(controls,"Repartir · R",ref y,()=>game.Recover(""));var d=Wide(controls,"Nouvelle livraison",ref y,()=>game.NewMission(""));
  paint=Dropdown(controls,"Peinture",y,new[]{"Bombe bleue","Bombe rouge","Bombe jaune","Bombe violette","Bombe noire"},i=>game.SetPaintColor(new[]{"#164bc1","#c64413","#ffe797","#8549ba","#123471"}[i]));y+=68;
  commandHelp=Label(controls,"",17,font,Muted);At(commandHelp.rectTransform,36,y,488,120);commandHelp.supportRichText=true;y+=120;
  planeControls=Group(controls,"Commandes avion",y);var p=Label(planeControls,"Gaz",16,font,Muted);At(p.rectTransform,0,0,488,24);power=PlainSlider(planeControls,0,30,488,0,100,0,v=>{if(!syncing)game.SetAircraftPower(v.ToString(System.Globalization.CultureInfo.InvariantCulture));});
  SmallButton(planeControls,"Train · G",0,64,238,()=>game.ToggleAircraftGear(""));SmallButton(planeControls,"Volets · F",250,64,238,()=>game.CycleAircraftFlaps(""));Held(SmallButton(planeControls,"Maintenir pour freiner",0,118,488,()=>{}),"plane-brake");
  boatControls=Group(controls,"Commandes moteur",y);var tl=Label(boatControls,"Trim moteur · −4° à +16°",16,font,Muted);At(tl.rectTransform,0,0,488,24);trim=PlainSlider(boatControls,0,30,488,-4,16,0,v=>{if(!syncing)game.SetBoatTrim(v.ToString(System.Globalization.CultureInfo.InvariantCulture));});
  var rl=Label(boatControls,"Relevage · 0° à 70°",16,font,Muted);At(rl.rectTransform,0,64,488,24);tilt=PlainSlider(boatControls,0,94,488,0,70,0,v=>{if(!syncing)game.SetBoatTilt(v.ToString(System.Globalization.CultureInfo.InvariantCulture));});SmallButton(boatControls,"Relever / abaisser · T",0,130,488,()=>game.ToggleBoatTilt(""));
  sailControls=Group(controls,"Commandes voilier",y);var w=Label(sailControls,"Mistral · km/h",16,font,Muted);At(w.rectTransform,0,0,488,24);PlainSlider(sailControls,0,30,488,0,200,25,v=>game.SetWind(v.ToString(System.Globalization.CultureInfo.InvariantCulture)));
  controls.gameObject.SetActive(false);
 }

 void BuildLobby(){
  lobby=Drawer("À plusieurs");float y=110;
  status=Label(lobby,"Joue avec tes amis",18,font,Muted);At(status.rectTransform,36,y,488,52);y+=60;
  pseudo=Input(lobby,"Pseudo",36,y,488,PlayerPrefs.GetString("gabian-native:pseudo",Environment.UserName));pseudo.characterLimit=20;y+=62;
  code=Input(lobby,"Code du salon",36,y,300,"");code.characterLimit=6;joinRoom=SmallButton(lobby,"Rejoindre",348,y,176,()=>multiplayer.Join(code.text,pseudo.text));y+=62;
  createRoom=SmallButton(lobby,"Créer un salon",36,y,488,()=>{PlayerPrefs.SetString("gabian-native:pseudo",pseudo.text);multiplayer.Create(pseudo.text);});y+=74;
  var image=new GameObject("QR code",typeof(RectTransform),typeof(RawImage));image.transform.SetParent(lobby,false);qr=image.GetComponent<RawImage>();At(qr.rectTransform,36,y,180,180);
  room=Label(lobby,"",38,serif,Gold);At(room.rectTransform,236,y,288,56);copyInvite=SmallButton(lobby,"Copier l’invitation",236,y+64,288,()=>GUIUtility.systemCopyBuffer=multiplayer.Invite);leaveRoom=SmallButton(lobby,"Quitter le salon",236,y+122,288,()=>multiplayer.Leave());y+=200;
  players=Label(lobby,"",18,font,TextMain);At(players.rectTransform,36,y,488,170);y+=180;
  meetFriend=SmallButton(lobby,"Rejoindre un ami",36,y,488,()=>{foreach(var peer in multiplayer.Players)if(peer.state!=null){game.MeetMultiplayer(JsonUtility.ToJson(peer.state));ClosePanels();break;}});
  lobby.gameObject.SetActive(false);UpdateLobby();
 }

 // ------------------------------------------------------------------ états
 bool labelsWanted=true;
 void ShowTitle(bool on){title.gameObject.SetActive(on);hud.gameObject.SetActive(!on);if(on){labelsWanted=game.showPlaceLabels;game.showPlaceLabels=false;Select(launch);}else{game.showPlaceLabels=labelsWanted;hintsUntil=Time.unscaledTime+12;}}
 void Launch(){if(!launch.interactable)return;int v=Array.IndexOf(vehicles,game.vehicle),s=Array.IndexOf(sectors,game.sector);
  ClosePanels();game.StartFlight("");if(sectors[titleSectorIndex]!=game.sector&&titleSectorIndex!=s){if(sectors[titleSectorIndex]=="transbordeur")game.VisitTransporter("");else game.GoToSector(sectors[titleSectorIndex]);}
  if(titleVehicleIndex!=v)game.SelectVehicle(vehicles[titleVehicleIndex]);ShowTitle(false);hintsUntil=Time.unscaledTime+12;}
 void RefreshTitleChoices(){titleVehicleText.text="◂  "+vehicleNames[titleVehicleIndex]+"  ▸";titleSectorText.text="◂  "+sectorNames[titleSectorIndex]+"  ▸";}
 public void ClosePanels(){
  foreach(var pane in new[]{controls,lobby,options,pauseMenu})if(pane)pane.gameObject.SetActive(false);
  game.SetMultiplayerUI("0");game.nativeInputBlocked=false;if(game.started&&game.paused)game.TogglePause("");
  if(title&&title.gameObject.activeSelf)Select(launch);else if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
 }
 void Open(RectTransform pane){
  foreach(var other in new[]{controls,lobby,options})if(other&&other!=pane)other.gameObject.SetActive(false);
  if(pane!=pauseMenu&&pauseMenu)pauseMenu.gameObject.SetActive(false);
  pane.gameObject.SetActive(true);pane.SetAsLastSibling();if(pane==lobby)game.SetMultiplayerUI("1");game.nativeInputBlocked=true;
  if(game.started&&!game.paused)game.TogglePause("");Select(pane.GetComponentInChildren<Selectable>());
 }
 // Contrôle de l'exécutable (--gabian-capture) : affiche un panneau pour la capture.
 public void ShowPanelForCapture(string name){Open(name=="options"?options:name=="commandes"||name=="liste"?controls:pauseMenu);if(name=="liste")transport.Show();}
 void TogglePauseMenu(){if(pauseMenu.gameObject.activeSelf)ClosePanels();else Open(pauseMenu);}
 void ToggleControls(){if(controls.gameObject.activeSelf)ClosePanels();else Open(controls);}
 bool AnyPanel=>controls.gameObject.activeSelf||lobby.gameObject.activeSelf||options.gameObject.activeSelf||pauseMenu.gameObject.activeSelf;

 void Update(){
  if(!game||!game.world)return;var keyboard=Keyboard.current;var pad=Gamepad.current;
  if(keyboard!=null&&keyboard.f1Key.wasPressedThisFrame&&game.started)ToggleControls();
  bool back=(keyboard!=null&&keyboard.escapeKey.wasPressedThisFrame)||(pad!=null&&pad.startButton.wasPressedThisFrame);
  if(back){if(!game.started){if(AnyPanel)ClosePanels();}else if(AnyPanel&&!pauseMenu.gameObject.activeSelf)Open(pauseMenu);else TogglePauseMenu();}
  if(game.started&&title.gameObject.activeSelf)ShowTitle(false);
  // Écran titre : progression du décor.
  if(title.gameObject.activeSelf){bool ready=game.world.Ready&&!game.sectorLoading;launch.interactable=ready;float k=ready?1:game.world.Progress;progressFill.rectTransform.sizeDelta=new Vector2(560*Mathf.Clamp01(k),6);
   progressText.text=ready?"Le Vieux-Port est prêt.":"Préparation du décor · "+Mathf.RoundToInt(k*100)+" %";launch.GetComponentInChildren<Text>().color=ready?TextMain:Muted;
   if(keyboard!=null&&keyboard.enterKey.wasPressedThisFrame&&EventSystem.current&&EventSystem.current.currentSelectedGameObject==null)Launch();}
  if(Mouse.current!=null&&Mouse.current.rightButton.isPressed&&!game.multiplayerInputBlocked&&!game.nativeInputBlocked&&game.started&&!game.paused){var delta=Mouse.current.delta.ReadValue();game.SetLook((delta.x*lookSensitivity).ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+":"+(delta.y*lookSensitivity).ToString("F3",System.Globalization.CultureInfo.InvariantCulture));}
  UpdateCompass();
  updateAt+=Time.unscaledDeltaTime;if(updateAt<.12f)return;updateAt=0;UpdateHud();DrawNames();
 }

 void UpdateCompass(){float h=Mathf.Repeat(game.state.heading*Mathf.Rad2Deg,360);foreach(var (rect,angle) in compassMarks){float d=Mathf.DeltaAngle(h,angle);rect.anchoredPosition=new Vector2(d*4.2f,0);rect.gameObject.SetActive(Mathf.Abs(d)<70);}compassHeading.text=Mathf.RoundToInt(h)+"°";}

 void UpdateHud(){
  bool onStreet=game.started&&(game.vehicle=="human"||game.vehicle=="tier"||game.vehicle=="scooter"||game.vehicle=="car");if(!onStreet)streets.Reset();
  int si=Array.IndexOf(sectors,game.sector);locationKind.text=(si>=0?sectorNames[si]:"Marseille").ToUpperInvariant();location.text=onStreet?streets.Locate(game.state.x,game.state.z):"Marseille";
  speed.text=Mathf.RoundToInt(Mathf.Abs(game.state.speed)*3.6f).ToString();altitude.text="↑ "+Mathf.RoundToInt(game.state.altitude)+" m";int vi=Array.IndexOf(vehicles,game.vehicle);vehicleName.text=vi>=0?vehicleNames[vi]:game.vehicle;
  score.text=game.score.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));fpsText.text=PlayerPrefs.GetInt("gabian-native:fps",0)==1?Mathf.RoundToInt(game.fps)+" images/s":"";
  hudGroup.alpha=Mathf.MoveTowards(hudGroup.alpha,AnyPanel?.35f:1,.5f);
  notice.text=game.world.Error!=""?game.world.Error:game.notice;loadingChip.gameObject.SetActive(game.sectorLoading);
  if(game.vehicle!=lastVehicle){lastVehicle=game.vehicle;hintsUntil=Time.unscaledTime+10;}
  string help=Hints(game.vehicle);hintText.text=help;hints.gameObject.SetActive(game.started&&Time.unscaledTime<hintsUntil&&!AnyPanel);
  commandHelp.text=help.Replace("     ","\n");
  syncing=true;transport.SetValueWithoutNotify(Mathf.Max(0,vi));sector.SetValueWithoutNotify(Mathf.Max(0,si));transport.interactable=sector.interactable=!game.sectorLoading&&game.world.Ready;
  planeControls.gameObject.SetActive(game.vehicle=="plane");sailControls.gameObject.SetActive(game.vehicle=="sailboat");boatControls.gameObject.SetActive(game.vehicle=="boat"&&game.marine.ActiveModel.HasAdjustableDrive);paint.gameObject.SetActive(game.vehicle=="human");
  power.SetValueWithoutNotify((game.aircraft?.throttle??0)*100);trim.SetValueWithoutNotify(game.marine.MotorState?.trimTarget??0);tilt.SetValueWithoutNotify(game.marine.MotorState?.tiltTarget??0);syncing=false;
 }
 static string Key(string k)=>"<color=#ffc654><b>"+k+"</b></color>";
 string Hints(string v){
  if(v=="plane")return Key("ZQSD")+" piloter     "+Key("+ −")+" gaz     "+Key("G")+" train     "+Key("F")+" volets     "+Key("Espace")+" frein     "+Key("E")+" sortir";
  if(v=="boat")return Key("ZQSD")+" piloter     "+Key("N")+" nitro     "+Key("Pg↑ Pg↓")+" trim     "+Key("T")+" relevage     "+Key("E")+" descendre";
  if(v=="human")return Key("ZQSD")+" marcher     "+Key("Maj")+" courir     "+Key("Espace")+" sauter     "+Key("G")+" graffer     "+Key("E")+" monter";
  if(v=="sailboat")return Key("↑ ↓")+" border / choquer     "+Key("← →")+" gouvernail     "+Key("F1")+" mistral";
  if(v=="bird")return Key("ZQSD")+" voler     "+Key("Espace")+" planer     "+Key("N")+" nitro     "+Key("+ −")+" vitesse     "+Key("C")+" crier     "+Key("V")+" vue";
  return Key("ZQSD")+" conduire     "+Key("↓")+" freiner, puis reculer     "+Key("Maj")+" déraper     "+Key("N")+" nitro     "+Key("Espace")+" roue arrière     "+Key("E")+" descendre";
 }
 void UpdateLobby(){if(!status)return;status.text=multiplayer.Status;room.text=multiplayer.Code;pseudo.interactable=code.interactable=!multiplayer.Connected&&!multiplayer.Busy;players.text=multiplayer.Connected?multiplayer.PlayerName+" (toi)":"";foreach(var p in multiplayer.Players)players.text+="\n"+p.name;joinRoom.interactable=createRoom.interactable=!multiplayer.Connected&&!multiplayer.Busy;copyInvite.interactable=leaveRoom.interactable=multiplayer.Connected;meetFriend.interactable=multiplayer.Connected&&game.multiplayer&&game.multiplayer.Count>0;qr.gameObject.SetActive(multiplayer.Connected);if(multiplayer.Connected&&(qrTexture==null||qr.name!=multiplayer.Code)){if(qrTexture)Destroy(qrTexture);qrTexture=multiplayer.MakeQr();qr.texture=qrTexture;qr.name=multiplayer.Code;}}
 void DrawNames(){var seen=new HashSet<string>();foreach(var label in game.multiplayer.ScreenLabels()){seen.Add(label.id);if(!names.TryGetValue(label.id,out var text)){text=Label(canvas.transform,"",18,font,TextMain);text.alignment=TextAnchor.MiddleCenter;text.rectTransform.sizeDelta=new Vector2(220,30);text.gameObject.AddComponent<Shadow>().effectColor=new Color(0,0,0,.8f);names[label.id]=text;}string name="";foreach(var p in multiplayer.Players)if(p.id==label.id)name=p.name;text.text=name;text.rectTransform.position=new Vector3(label.x,Screen.height-label.y,0);text.gameObject.SetActive(label.visible);}foreach(var kv in names)if(!seen.Contains(kv.Key))kv.Value.gameObject.SetActive(false);}
 void OnApplicationFocus(bool focused){if(!focused&&game)game.SetInput("plane-brake:0");}
 void OnDestroy(){PlayerPrefs.Save();if(desktopPipeline){if(QualitySettings.renderPipeline==desktopPipeline)QualitySettings.renderPipeline=originalPipeline;Destroy(desktopPipeline);}if(qrTexture)Destroy(qrTexture);if(gradient)Destroy(gradient);if(multiplayer)multiplayer.Changed-=UpdateLobby;}

 // ------------------------------------------------------------------ fabrique de widgets
 static Sprite RoundedSprite(int size,int radius){var t=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};var px=new Color32[size*size];
  for(int y=0;y<size;y++)for(int x=0;x<size;x++){float dx=Mathf.Max(radius-x-.5f,x+.5f-(size-radius),0),dy=Mathf.Max(radius-y-.5f,y+.5f-(size-radius),0);float a=Mathf.Clamp01(radius-Mathf.Sqrt(dx*dx+dy*dy)+.5f);px[y*size+x]=new Color32(255,255,255,(byte)(a*255));}
  t.SetPixels32(px);t.Apply();return Sprite.Create(t,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(radius,radius,radius,radius));}
 static Texture2D HorizontalGradient(){var t=new Texture2D(256,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};for(int x=0;x<256;x++){float k=x/255f;t.SetPixel(x,0,new Color(.03f,.05f,.10f,Mathf.Lerp(.92f,0,k*k)));}t.Apply();return t;}
 RectTransform Stretch(Transform parent,string name){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
 RectTransform Box(Transform parent,string name,Vector2 anchor,Vector2 position,Vector2 size,Color color,Sprite sprite){var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);var img=go.GetComponent<Image>();img.sprite=sprite;img.type=Image.Type.Sliced;img.color=color;img.raycastTarget=false;var r=go.GetComponent<RectTransform>();Anchor(r,anchor,position,size);return r;}
 RectTransform Drawer(string heading){var pane=Box(canvas.transform,heading,new Vector2(1,.5f),new Vector2(-40,-30),new Vector2(560,880),Glass,round);pane.GetComponent<Image>().raycastTarget=true;
  var t=Label(pane,heading,46,serif,TextMain);At(t.rectTransform,36,26,400,62);var close=SmallButton(pane,"Fermer",412,34,112,()=>ClosePanels());close.name="Fermer · "+heading;var line=Box(pane,"Filet",new Vector2(0,1),new Vector2(36,-92),new Vector2(488,1),Line,null);return pane;}
 Text Label(Transform parent,string value,int size,Font f,Color color){var text=new GameObject(value==""?"Texte":value,typeof(RectTransform),typeof(Text)).GetComponent<Text>();text.transform.SetParent(parent,false);text.font=f;text.fontSize=size;text.text=value;text.color=color;text.raycastTarget=false;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;return text;}
 static void Anchor(RectTransform rect,Vector2 anchor,Vector2 position,Vector2 size){rect.anchorMin=rect.anchorMax=anchor;rect.pivot=anchor;rect.anchoredPosition=position;rect.sizeDelta=size;}
 static void At(RectTransform rect,float x,float y,float width,float height){Anchor(rect,new Vector2(0,1),new Vector2(x,-y),new Vector2(width,height));}
 static void Fill(RectTransform rect,float padX,float padY){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=new Vector2(padX,padY);rect.offsetMax=new Vector2(-padX,-padY);}
 void Select(Selectable s){if(s&&EventSystem.current)EventSystem.current.SetSelectedGameObject(s.gameObject);}
 Button MenuItem(Transform parent,string text,ref float y,Action action,bool centered=false){
  var go=new GameObject(text,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);var r=go.GetComponent<RectTransform>();
  if(centered){Anchor(r,new Vector2(.5f,1),new Vector2(0,y),new Vector2(420,64));}else Anchor(r,new Vector2(0,1),new Vector2(112,y),new Vector2(560,66));y-=centered?74:74;
  var img=go.GetComponent<Image>();img.sprite=round;img.type=Image.Type.Sliced;img.color=Color.white;
  var b=go.GetComponent<Button>();b.targetGraphic=img;var c=b.colors;c.normalColor=new Color(1,1,1,0);c.highlightedColor=GoldDim;c.selectedColor=GoldDim;c.pressedColor=new Color(Gold.r,Gold.g,Gold.b,.35f);c.disabledColor=new Color(1,1,1,0);c.fadeDuration=.08f;b.colors=c;
  var bar=Box(r,"Marque",new Vector2(0,.5f),new Vector2(0,0),new Vector2(5,34),Gold,pill);bar.gameObject.AddComponent<SelectionMark>().owner=b;
  var label=Label(r,text,centered?30:36,centered?font:serif,TextMain);label.alignment=centered?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;Fill(label.rectTransform,centered?0:26,0);
  b.onClick.AddListener(()=>action());var nav=b.navigation;nav.mode=Navigation.Mode.Vertical;b.navigation=nav;return b;}
 Choice ChoiceItem(Transform parent,string caption,ref float y,out Text value,Action<int> change){
  var go=new GameObject(caption,typeof(RectTransform),typeof(Image),typeof(Choice));go.transform.SetParent(parent,false);var r=go.GetComponent<RectTransform>();Anchor(r,new Vector2(0,1),new Vector2(112,y),new Vector2(560,66));y-=74;
  var img=go.GetComponent<Image>();img.sprite=round;img.type=Image.Type.Sliced;img.color=Color.white;var ch=go.GetComponent<Choice>();ch.targetGraphic=img;ch.change=change;
  var c=ch.colors;c.normalColor=new Color(1,1,1,0);c.highlightedColor=GoldDim;c.selectedColor=GoldDim;c.pressedColor=GoldDim;c.fadeDuration=.08f;ch.colors=c;var nav=ch.navigation;nav.mode=Navigation.Mode.Vertical;ch.navigation=nav;
  ch.onClick.AddListener(()=>change(1));var bar=Box(r,"Marque",new Vector2(0,.5f),Vector2.zero,new Vector2(5,34),Gold,pill);bar.gameObject.AddComponent<SelectionMark>().owner=ch;
  var cap=Label(r,caption,22,font,Muted);cap.alignment=TextAnchor.MiddleLeft;Fill(cap.rectTransform,26,0);
  value=Label(r,"",26,font,TextMain);value.alignment=TextAnchor.MiddleRight;Fill(value.rectTransform,18,0);return ch;}
 Button SmallButton(Transform parent,string title,float x,float y,float width,Action action){
  var go=new GameObject(title,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);At(go.GetComponent<RectTransform>(),x,y,width,50);
  var img=go.GetComponent<Image>();img.sprite=pill;img.type=Image.Type.Sliced;img.color=Color.white;var b=go.GetComponent<Button>();b.targetGraphic=img;
  var c=b.colors;c.normalColor=GlassLight;c.highlightedColor=new Color32(44,62,96,255);c.selectedColor=new Color32(44,62,96,255);c.pressedColor=Gold;c.disabledColor=new Color32(22,28,40,140);c.fadeDuration=.08f;b.colors=c;
  var t=Label(go.transform,title,18,font,TextMain);t.alignment=TextAnchor.MiddleCenter;Fill(t.rectTransform,8,0);b.onClick.AddListener(()=>action());return b;}
 Button Wide(Transform parent,string title,ref float y,Action action){var b=SmallButton(parent,title,36,y,488,action);y+=60;return b;}
 Text Section(Transform parent,string title,ref float y){var t=Label(parent,title.ToUpperInvariant(),15,font,Gold);At(t.rectTransform,36,y,488,24);t.gameObject.AddComponent<LetterSpacing>();y+=30;return t;}
 RectTransform Group(Transform parent,string name,float y){var g=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();g.SetParent(parent,false);At(g,36,y,488,180);return g;}
 Slider SliderRow(Transform parent,ref float y,float min,float max,float value,Action<float> changed){var s=PlainSlider(parent,36,y,488,min,max,value,changed);y+=46;return s;}
 Slider PlainSlider(Transform parent,float x,float y,float width,float min,float max,float value,Action<float> changed){
  var go=DefaultControls.CreateSlider(new DefaultControls.Resources());go.transform.SetParent(parent,false);At(go.GetComponent<RectTransform>(),x,y,width,26);var slider=go.GetComponent<Slider>();slider.minValue=min;slider.maxValue=max;slider.SetValueWithoutNotify(value);slider.onValueChanged.AddListener(v=>changed(v));
  foreach(var image in go.GetComponentsInChildren<Image>()){image.sprite=pill;image.type=Image.Type.Sliced;image.color=image.name=="Handle"?Gold:image.name=="Fill"?Azure:new Color(1,1,1,.14f);}
  var handle=slider.handleRect;if(handle)handle.sizeDelta=new Vector2(22,0);var cb=slider.colors;cb.highlightedColor=Color.white;cb.selectedColor=Color.white;slider.colors=cb;return slider;}
 void Toggle(Transform parent,string title,ref float y,bool value,Action<bool> changed){
  var go=DefaultControls.CreateToggle(new DefaultControls.Resources());go.name=title;go.transform.SetParent(parent,false);At(go.GetComponent<RectTransform>(),36,y,488,40);y+=50;var toggle=go.GetComponent<UnityEngine.UI.Toggle>();toggle.SetIsOnWithoutNotify(value);toggle.onValueChanged.AddListener(v=>changed(v));
  foreach(var image in go.GetComponentsInChildren<Image>(true)){image.sprite=round;image.type=Image.Type.Sliced;image.color=image.name=="Checkmark"?Gold:new Color(1,1,1,.22f);}
  foreach(var text in go.GetComponentsInChildren<Text>(true)){text.font=font;text.fontSize=20;text.color=TextMain;text.text=title;text.rectTransform.offsetMin=new Vector2(36,0);}
  var bg=toggle.targetGraphic.rectTransform;bg.sizeDelta=new Vector2(26,26);}
 Dropdown Dropdown(Transform parent,string title,float y,string[] options,Action<int> changed){
  var go=DefaultControls.CreateDropdown(new DefaultControls.Resources());go.name=title;go.transform.SetParent(parent,false);At(go.GetComponent<RectTransform>(),36,y,488,52);
  foreach(var text in go.GetComponentsInChildren<Text>(true)){text.font=font;text.color=TextMain;text.fontSize=19;}
  foreach(var image in go.GetComponentsInChildren<Image>(true)){if(image.name=="Arrow"){image.enabled=false;var glyph=Label(image.transform,"▾",22,font,Gold);glyph.alignment=TextAnchor.MiddleCenter;Fill(glyph.rectTransform,-6,-6);continue;}if(image.name=="Item Checkmark"){image.enabled=false;var tick=Label(image.transform,"✓",20,font,Gold);tick.alignment=TextAnchor.MiddleCenter;Fill(tick.rectTransform,-8,-8);var owner=image.GetComponentInParent<UnityEngine.UI.Toggle>(true);if(owner)owner.graphic=tick;continue;}image.sprite=round;image.type=Image.Type.Sliced;image.color=image.name=="Item Background"?new Color32(30,44,70,255):GlassLight;}
  // Liste déroulante : entrées de 46 px (20 px par défaut tronquaient le texte), texte non coupé.
  foreach(var rt in go.GetComponentsInChildren<RectTransform>(true)){if(rt.name=="Item")rt.sizeDelta=new Vector2(rt.sizeDelta.x,46);else if(rt.name=="Content")rt.sizeDelta=new Vector2(rt.sizeDelta.x,46);}
  foreach(var text in go.GetComponentsInChildren<Text>(true)){text.verticalOverflow=VerticalWrapMode.Overflow;if(text.name=="Item Label")text.rectTransform.offsetMin=new Vector2(34,text.rectTransform.offsetMin.y);}
  var dropdown=go.GetComponent<Dropdown>();dropdown.ClearOptions();dropdown.AddOptions(new List<string>(options));dropdown.onValueChanged.AddListener(v=>changed(v));var tpl=dropdown.template;if(tpl)tpl.sizeDelta=new Vector2(0,Mathf.Min(options.Length,7)*46+8);return dropdown;}
 InputField Input(Transform parent,string title,float x,float y,float width,string value){
  var go=DefaultControls.CreateInputField(new DefaultControls.Resources());go.name=title;go.transform.SetParent(parent,false);At(go.GetComponent<RectTransform>(),x,y,width,50);
  foreach(var text in go.GetComponentsInChildren<Text>(true)){text.font=font;text.color=TextMain;text.fontSize=19;}var img=go.GetComponent<Image>();img.sprite=round;img.type=Image.Type.Sliced;img.color=GlassLight;
  var input=go.GetComponent<InputField>();input.text=value;var ph=(Text)input.placeholder;ph.text=title;ph.color=Muted;input.selectionColor=new Color(Gold.r,Gold.g,Gold.b,.4f);return input;}
 void Held(Button button,string action){var trigger=button.gameObject.AddComponent<EventTrigger>();foreach(var type in new[]{EventTriggerType.PointerDown,EventTriggerType.PointerUp,EventTriggerType.PointerExit}){var e=new EventTrigger.Entry{eventID=type};e.callback.AddListener(_=>game.SetInput(action+":"+(type==EventTriggerType.PointerDown?"1":"0")));trigger.triggers.Add(e);}}
}

// Sélecteur ◂ ▸ : gauche / droite change la valeur, haut / bas navigue comme un bouton.
public sealed class Choice:Button {public Action<int> change;public override void OnMove(AxisEventData e){if(e.moveDir==MoveDirection.Left){change?.Invoke(-1);return;}if(e.moveDir==MoveDirection.Right){change?.Invoke(1);return;}base.OnMove(e);}}
// Barre dorée visible quand l'entrée de menu est sélectionnée ou survolée.
public sealed class SelectionMark:MonoBehaviour {public Selectable owner;Image image;void Awake(){image=GetComponent<Image>();}void LateUpdate(){if(!owner||!image)return;bool on=EventSystem.current&&EventSystem.current.currentSelectedGameObject==owner.gameObject;image.enabled=on&&owner.interactable;}}
// Petites capitales espacées pour les surtitres (approximation : espaces fines entre lettres).
public sealed class LetterSpacing:MonoBehaviour {string last;void LateUpdate(){var t=GetComponent<Text>();if(!t||t.text==last)return;var src=t.text.Replace(" ","");var sb=new System.Text.StringBuilder();foreach(var ch in src){sb.Append(ch);if(ch!=' ')sb.Append(' ');}t.text=last=sb.ToString().TrimEnd(' ');}}
}
