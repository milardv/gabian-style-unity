// Shared protocol for the local server and Cloudflare. Clients own their movement;
// the room validates and relays only whitelisted state, never arbitrary messages.
export const MAX_PLAYERS=8;
export const CODE_PATTERN=/^[A-HJ-NP-Z2-9]{6}$/;
export const PLAYER_PATTERN=/^[a-f0-9-]{36}$/i;
const vehicles=new Set(['bird','human','tier','scooter','car','plane','boat','sailboat']);
const models=new Set(['Idle','Walk','Run','Jump']);
export function cleanName(value){return String(value||'Gabian').replace(/[\p{C}<>]/gu,'').trim().slice(0,20)||'Gabian';}
export function makeCode(){const alphabet='ABCDEFGHJKLMNPQRSTUVWXYZ23456789',bytes=crypto.getRandomValues(new Uint8Array(6));return [...bytes].map(b=>alphabet[b%32]).join('');}
export function normalizeState(s){
 if(!s||typeof s!=='object'||!vehicles.has(s.vehicle))return null;
 const ranges={x:[-20000,30000],z:[-20000,30000],altitude:[-30,6000],heading:[-100000,100000],pitch:[-20,20],roll:[-20,20],speed:[0,1200]};
 const out={vehicle:s.vehicle};for(const [key,[min,max]] of Object.entries(ranges)){if(!Number.isFinite(s[key])||s[key]<min||s[key]>max)return null;out[key]=s[key];}
 out.heading=((out.heading%(Math.PI*2))+Math.PI*2)%(Math.PI*2);
 for(const key of ['flap','gear','flaps','power','trim','tilt','wheelie','steering'])out[key]=Number.isFinite(s[key])?Math.max(-90,Math.min(100,s[key])):0;
 out.pose=models.has(s.pose)?s.pose:'Idle';out.model=/^[a-z0-9-]{1,48}$/.test(s.model||'')?s.model:'';
 out.sector=/^[a-z0-9-]{1,32}$/.test(s.sector||'')?s.sector:'port';out.playing=!!s.playing;out.onGround=!!s.onGround;out.nitro=!!s.nitro;
 return out;
}
export class Room {
 constructor(code){this.code=code;this.clients=new Map();}
 send(socket,message){try{socket.send(JSON.stringify(message));}catch{/* close handler removes disconnected peers */}}
 players(){return [...this.clients.values()].map(c=>c.peer);}
 broadcast(message,except){for(const {socket} of this.clients.values())if(socket!==except)this.send(socket,message);}
 connect(socket,id,name,restoredState=null){
  const previous=this.clients.get(id);if(!previous&&this.clients.size>=MAX_PLAYERS)return false;
  if(previous){this.clients.delete(id);previous.socket.close(4001,'Connexion remplacée');}
  const peer={id,name:cleanName(name),state:normalizeState(restoredState)};
  this.clients.set(id,{socket,peer,lastAt:0});
  this.send(socket,{type:'welcome',code:this.code,id,players:this.players(),maxPlayers:MAX_PLAYERS});
  this.broadcast({type:'players',players:this.players()});return true;
 }
 restore(socket,peer){this.clients.set(peer.id,{socket,peer,lastAt:0});}
 message(socket,raw){
  if(typeof raw!=='string'||raw.length>2048){socket.close(1009,'Message trop grand');return;}
  if(raw==='ping'){socket.send('pong');return;}
  let data;try{data=JSON.parse(raw);}catch{return;}
  const c=[...this.clients.values()].find(c=>c.socket===socket);if(!c||data.type!=='state')return;
  const now=Date.now();if(now-c.lastAt<70)return;const state=normalizeState(data.state);if(!state)return;
  c.lastAt=now;c.peer.state=state;this.broadcast({type:'state',player:c.peer},socket);return c.peer;
 }
 disconnect(socket){for(const [id,c] of this.clients)if(c.socket===socket){this.clients.delete(id);this.broadcast({type:'players',players:this.players()});break;}}
}
