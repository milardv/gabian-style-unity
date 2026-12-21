import {DurableObject} from 'cloudflare:workers';
import {Room,CODE_PATTERN,PLAYER_PATTERN,makeCode,MAX_PLAYERS} from './multiplayer-room.mjs';
const json=(body,status=200)=>Response.json(body,{status,headers:{'Cache-Control':'no-store'}});
export default {async fetch(request,env){
 const url=new URL(request.url);
 if(!url.pathname.startsWith('/api/'))return env.ASSETS.fetch(request);
 const origin=request.headers.get('Origin');if(origin&&origin!==url.origin)return json({error:'Origine refusée'},403);
 if(url.pathname==='/api/multiplayer'&&request.method==='GET')return json({maxPlayers:MAX_PLAYERS,inviteOrigin:url.origin});
 if(url.pathname==='/api/rooms'&&request.method==='POST'){
  for(let i=0;i<4;i++){const code=makeCode(),stub=env.ROOMS.getByName(code);const result=await stub.fetch(new Request('https://room/create',{method:'POST',body:JSON.stringify({code})}));if(result.status===201)return json({code,maxPlayers:MAX_PLAYERS},201);}
  return json({error:'Réessaie de créer un salon'},503);
 }
 const match=url.pathname.match(/^\/api\/rooms\/([A-Z2-9]{6})\/socket$/);
 if(match&&CODE_PATTERN.test(match[1])&&request.method==='GET')return env.ROOMS.getByName(match[1]).fetch(request);
 return json({error:'Salon introuvable'},404);
}};
export class MarseilleRoom extends DurableObject {
 constructor(ctx,env){super(ctx,env);this.room=new Room('');for(const ws of ctx.getWebSockets()){const peer=ws.deserializeAttachment();if(peer)this.room.restore(ws,peer);}ctx.setWebSocketAutoResponse(new WebSocketRequestResponsePair('ping','pong'));}
 async fetch(request){
  const url=new URL(request.url);let meta=await this.ctx.storage.get('room');
  if(url.pathname==='/create'){
   if(meta&&meta.expiresAt>Date.now())return json({error:'Existe déjà'},409);
   const {code}=await request.json();meta={code,expiresAt:Date.now()+24*60*60*1000};await this.ctx.storage.put('room',meta);await this.ctx.storage.setAlarm(meta.expiresAt);return json({code},201);
  }
  if(!meta||meta.expiresAt<Date.now())return json({error:'Ce salon a expiré ou n’existe pas'},404);
  if(request.headers.get('Upgrade')?.toLowerCase()!=='websocket')return json({error:'WebSocket requis'},426);
  const id=url.searchParams.get('player');if(!PLAYER_PATTERN.test(id||''))return json({error:'Joueur invalide'},400);
  if(this.room.clients.size>=MAX_PLAYERS&&!this.room.clients.has(id))return json({error:'Salon complet'},409);
  const [client,server]=Object.values(new WebSocketPair());this.ctx.acceptWebSocket(server);this.room.code=meta.code;
  this.room.connect(server,id,url.searchParams.get('name'));server.serializeAttachment(this.room.clients.get(id).peer);
  return new Response(null,{status:101,webSocket:client});
 }
 webSocketMessage(ws,message){const peer=this.room.message(ws,message);if(peer)ws.serializeAttachment(peer);}
 webSocketClose(ws,code,reason){this.room.disconnect(ws);try{ws.close(code,reason);}catch{}}
 webSocketError(ws){this.room.disconnect(ws);try{ws.close(1011,'Connexion interrompue');}catch{}}
 async alarm(){for(const ws of this.ctx.getWebSockets())ws.close(4004,'Salon expiré');await this.ctx.storage.deleteAll();}
}
