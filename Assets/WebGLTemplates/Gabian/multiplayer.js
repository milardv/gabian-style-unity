import QRCode from 'qrcode';
function playerId(){if(crypto.randomUUID)return crypto.randomUUID();const b=crypto.getRandomValues(new Uint8Array(16));b[6]=(b[6]&15)|64;b[8]=(b[8]&63)|128;const h=[...b].map(v=>v.toString(16).padStart(2,'0')).join('');return `${h.slice(0,8)}-${h.slice(8,12)}-${h.slice(12,16)}-${h.slice(16,20)}-${h.slice(20)}`;}
const $=id=>document.getElementById(id),panel=$('multi-panel'),peers=new Map(),labels=new Map();
let ws=null,code='',myId=playerId(),connected=false,joined=false,retries=0,retryTimer=0,lastState=null,needMeet=false,pendingStart=false,lastPong=0,uiEngine=null,dirty=false,config={maxPlayers:8,inviteOrigin:location.origin};
const engine=(method,arg='')=>window.unityInstance?.SendMessage('GabianGame',method,String(arg));
try{$('multi-name').value=localStorage.getItem('gabian:multiplayer-name')||'';}catch{}
const configPromise=fetch('api/multiplayer',{cache:'no-store'}).then(r=>r.ok?r.json():null).then(c=>{if(c)config=c;}).catch(()=>{});
const cleanCode=value=>value.toUpperCase().replace(/[\s-]/g,'');
function status(text,error=false){$('multi-status').textContent=text;$('multi-status').classList.toggle('multi-error',error);}
function busy(value){$('multi-name').disabled=connected||value;$('multi-create').disabled=$('multi-join').disabled=value;$('multi-form').setAttribute('aria-busy',String(value));}
function open(){panel.hidden=false;$('multi-open').setAttribute('aria-expanded','true');uiEngine=window.unityInstance;engine('SetMultiplayerUI','1');$('multi-name').focus();}
function close(){panel.hidden=true;$('multi-open').setAttribute('aria-expanded','false');engine('SetMultiplayerUI','0');$('unity-canvas').focus();}
$('multi-open').onclick=()=>panel.hidden?open():close();$('multi-close').onclick=close;
panel.addEventListener('keydown',event=>{if(event.key==='Escape'){event.stopPropagation();event.preventDefault();close();}});
function redraw(){
 $('multi-open').textContent=connected?`À plusieurs · ${peers.size+1}`:'À plusieurs';
 const list=$('multi-players');list.replaceChildren();const self=document.createElement('li');self.textContent=($('multi-name').value.trim()||'Gabian')+' · toi';list.append(self);
 for(const p of peers.values()){const li=document.createElement('li'),name=document.createElement('span');name.textContent=p.name;li.append(name);if(p.state){const meet=document.createElement('button');meet.type='button';meet.textContent='Rejoindre';meet.setAttribute('aria-label',`Rejoindre ${p.name} dans Marseille`);meet.onclick=()=>{engine('MeetMultiplayer',JSON.stringify(peers.get(p.id)?.state));close();};li.append(meet);}list.append(li);}
 for(const [id,label] of labels)if(!peers.has(id)){label.remove();labels.delete(id);}
 window.gabianMultiplayer={connected,code,id:myId,players:[...peers.values()],maxPlayers:config.maxPlayers};
}
function flush(){
 if(!window.unityInstance||!window.gabianTelemetry?.ready)return;
 if(uiEngine!==window.unityInstance){uiEngine=window.unityInstance;if(!panel.hidden)engine('SetMultiplayerUI','1');}
 if(pendingStart){pendingStart=false;if(!document.getElementById('welcome').hidden)$('start').click();}
 if(dirty){dirty=false;engine('SetMultiplayerPeers',JSON.stringify({players:[...peers.values()].filter(p=>p.state)}));}
 if(needMeet&&window.gabianTelemetry?.ready){const target=[...peers.values()].find(p=>p.state);if(target){needMeet=false;engine('MeetMultiplayer',JSON.stringify(target.state));}}
}
async function invitation(){await configPromise;const link=new URL(location.pathname,config.inviteOrigin);link.searchParams.set('salon',code);$('multi-link').value=link.href;$('multi-room-code').textContent=code;try{await QRCode.toCanvas($('multi-qr'),link.href,{width:176,margin:2,errorCorrectionLevel:'M',color:{dark:'#123471',light:'#fff8e5'}});}catch{status('Le code fonctionne ; le QR code n’a pas pu être affiché.',true);}}
function clearPeers(){peers.clear();dirty=true;engine('ClearMultiplayer');for(const label of labels.values())label.remove();labels.clear();redraw();}
function leave(){clearTimeout(retryTimer);joined=false;connected=false;code='';const old=ws;ws=null;old?.close(1000,'Quitter');clearPeers();busy(false);$('multi-form').hidden=false;$('multi-room').hidden=true;status('');const url=new URL(location.href);url.searchParams.delete('salon');history.replaceState(null,'',url);}
$('multi-leave').onclick=leave;
function connect(room,reconnect=false){
 code=room;busy(true);status(reconnect?'Connexion interrompue · on se reconnecte…':'On rejoint le salon…');
 const url=new URL(`api/rooms/${code}/socket`,location.href);url.protocol=location.protocol==='https:'?'wss:':'ws:';url.searchParams.set('player',myId);url.searchParams.set('name',$('multi-name').value.trim()||'Gabian');
 const socket=new WebSocket(url);ws=socket;
 socket.onmessage=event=>{
  if(ws!==socket)return;if(event.data==='pong'){lastPong=Date.now();return;}
  let packet;try{packet=JSON.parse(event.data);}catch{return;}
  if(packet.type==='welcome'){const first=!joined;connected=joined=true;retries=0;lastPong=Date.now();config.maxPlayers=packet.maxPlayers;busy(false);$('multi-form').hidden=true;$('multi-room').hidden=false;status('');pendingStart=first;needMeet=first&&(packet.players||[]).some(p=>p.id!==myId);invitation();const link=new URL(location.href);link.searchParams.set('salon',code);history.replaceState(null,'',link);}
  if(packet.type==='players'||packet.type==='welcome'){peers.clear();for(const p of packet.players||[])if(p.id!==myId)peers.set(p.id,p);dirty=true;redraw();}
  if(packet.type==='state'&&packet.player?.id!==myId){const old=peers.get(packet.player.id);peers.set(packet.player.id,packet.player);dirty=true;if(!old?.state)redraw();else window.gabianMultiplayer.players=[...peers.values()];}
  if(lastState&&packet.type==='welcome')socket.send(JSON.stringify({type:'state',state:lastState}));flush();
 };
 socket.onclose=event=>{
  if(ws!==socket)return;connected=false;clearPeers();
  if(joined&&event.code!==4001&&event.code!==4004&&event.code!==1000){status('Connexion interrompue · on se reconnecte…');retryTimer=setTimeout(()=>connect(code,true),Math.min(15000,1000*2**Math.min(retries++,4)));}
  else{joined=false;busy(false);$('multi-form').hidden=false;$('multi-room').hidden=true;status(event.code===4004?'Le salon a expiré. Crée-en un nouveau.':event.code===4001?'Ce joueur est déjà connecté ailleurs.':'Salon introuvable ou complet. Vérifie le code et réessaie.',true);}
 };
 socket.onerror=()=>{};
}
async function create(){leave();busy(true);status('Création du salon…');try{const r=await fetch('api/rooms',{method:'POST',headers:{'Content-Type':'application/json'},body:'{}'});const body=await r.json();if(!r.ok)throw Error(body.error||'Création indisponible');connect(body.code);}catch(e){busy(false);status(e.message+' · Réessaie.',true);}}
$('multi-create').onclick=create;
$('multi-form').onsubmit=event=>{event.preventDefault();const room=cleanCode($('multi-code').value);if(!/^[A-HJ-NP-Z2-9]{6}$/.test(room)){status('Entre les 6 caractères du code reçu.',true);$('multi-code').focus();return;}leave();connect(room);};
$('multi-name').onchange=()=>{try{localStorage.setItem('gabian:multiplayer-name',$('multi-name').value.trim().slice(0,20));}catch{}};
$('multi-copy').onclick=async()=>{try{await navigator.clipboard.writeText($('multi-link').value);status('Lien copié.');}catch{$('multi-link').focus();$('multi-link').select();status('Sélectionne et copie le lien ci-dessus.');}};
$('multi-share').onclick=async()=>{if(!navigator.share){$('multi-copy').click();return;}try{await navigator.share({title:'À plusieurs dans Marseille',text:`Rejoins mon salon Gabian Style · ${code}`,url:$('multi-link').value});}catch{}};
window.gabianMultiplayerState=state=>{lastState=state;if(connected&&ws?.readyState===WebSocket.OPEN&&ws.bufferedAmount<8192)ws.send(JSON.stringify({type:'state',state}));};
window.gabianMultiplayerLabels=packet=>{for(const item of packet.labels||[]){const p=peers.get(item.id);if(!p)continue;let label=labels.get(item.id);if(!label){label=document.createElement('span');label.className='multi-player-label';$('multi-labels').append(label);labels.set(item.id,label);}label.textContent=p.name;label.hidden=!connected||!item.visible;label.style.left=`${item.x/packet.width*100}%`;label.style.top=`${item.y/packet.height*100}%`;}};
setInterval(flush,100);
setInterval(()=>{if(!connected||ws?.readyState!==WebSocket.OPEN)return;if(Date.now()-lastPong>45000){ws.close(4000,'Reconnexion');return;}ws.send('ping');},15000);
window.addEventListener('online',()=>{if(joined&&!connected){clearTimeout(retryTimer);connect(code,true);}});
window.addEventListener('pagehide',()=>ws?.close(1000,'Page fermée'));
const invitationCode=cleanCode(new URL(location.href).searchParams.get('salon')||'');if(/^[A-HJ-NP-Z2-9]{6}$/.test(invitationCode)){$('multi-code').value=invitationCode;open();status('Invitation reçue · choisis ton pseudo et rejoins le salon.');}
redraw();
