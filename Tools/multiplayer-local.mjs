import {WebSocketServer} from 'ws';
import {networkInterfaces} from 'node:os';
import {Room,CODE_PATTERN,PLAYER_PATTERN,makeCode,MAX_PLAYERS} from './multiplayer-room.mjs';
export function attachMultiplayer(server){
 const rooms=new Map(),wsServer=new WebSocketServer({noServer:true,maxPayload:2048});
 const reply=(res,status,body)=>{res.writeHead(status,{'Content-Type':'application/json','Cache-Control':'no-store'});res.end(JSON.stringify(body));};
 const originAllowed=req=>!req.headers.origin||req.headers.origin===`http://${req.headers.host}`;
 server.on('upgrade',(req,socket,head)=>{
  const url=new URL(req.url,'http://local'),m=url.pathname.match(/^\/api\/rooms\/([A-Z2-9]{6})\/socket$/),id=url.searchParams.get('player');const record=m&&rooms.get(m[1]);
  if(!originAllowed(req)||!m||!CODE_PATTERN.test(m[1])||!PLAYER_PATTERN.test(id||'')||!record||record.expiresAt<Date.now()){socket.end('HTTP/1.1 404 Not Found\r\nConnection: close\r\n\r\n');return;}
  if(record.room.clients.size>=MAX_PLAYERS&&!record.room.clients.has(id)){socket.end('HTTP/1.1 409 Conflict\r\nConnection: close\r\n\r\n');return;}
  wsServer.handleUpgrade(req,socket,head,ws=>{const room=record.room;room.connect(ws,id,url.searchParams.get('name'));ws.on('message',(bytes,binary)=>room.message(ws,binary?null:bytes.toString()));ws.on('close',()=>room.disconnect(ws));ws.on('error',()=>room.disconnect(ws));});
 });
 return (req,res)=>{
  if(!req.url.startsWith('/api/'))return false;
  if(!originAllowed(req)){reply(res,403,{error:'Origine refusée'});return true;}
  if(req.url==='/api/multiplayer'&&req.method==='GET'){
   const host=req.headers.host,ip=Object.entries(networkInterfaces()).filter(([name])=>!/^docker|^br-|^veth|^lo$/.test(name)).flatMap(([,a])=>a||[]).find(a=>a.family==='IPv4'&&!a.internal)?.address;
   reply(res,200,{maxPlayers:MAX_PLAYERS,inviteOrigin:/^(localhost|127\.0\.0\.1):/.test(host)&&ip?`http://${ip}:${host.split(':').pop()}`:`http://${host}`});return true;
  }
  if(req.url==='/api/rooms'&&req.method==='POST'){
   for(const [code,r] of rooms)if(r.expiresAt<Date.now()&&!r.room.clients.size)rooms.delete(code);
   if(rooms.size>=1000){reply(res,503,{error:'Trop de salons actifs'});return true;}
   let code;do{code=makeCode();}while(rooms.has(code));rooms.set(code,{room:new Room(code),expiresAt:Date.now()+24*60*60*1000});reply(res,201,{code,maxPlayers:MAX_PLAYERS});return true;
  }
  reply(res,404,{error:'Salon introuvable'});return true;
 };
}
