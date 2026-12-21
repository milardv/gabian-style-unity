import test from 'node:test';
import assert from 'node:assert/strict';
import {EventEmitter} from 'node:events';
import http from 'node:http';
import {AgentSession, validateSettings} from './agents-session.mjs';
import {attachAgents} from './agents-local.mjs';

class FakeCodex extends EventEmitter {
 constructor(){super();this.cwd='/tmp';this.calls=[];this.count=0;this.responses=[];}
 async start(){return this;}
 async close(){}
 async request(method,params){
  this.calls.push({method,params});
  if(method==='model/list')return {data:[{model:'test-model',displayName:'Test',isDefault:true}]};
  if(method==='thread/start')return {thread:{id:'thread-'+(++this.count)}};
  if(method==='turn/interrupt'){this.emit('notification','turn/completed',{threadId:params.threadId,turn:{id:params.turnId,status:'interrupted'}});return {};}
  if(method==='turn/start'){
   if(!this.hold)setImmediate(()=>{
    const decision=this.responses.shift()||{action:'wait',target:'',speech:'',intention:'Observer',memory:''};
    this.emit('notification','thread/tokenUsage/updated',{threadId:params.threadId,tokenUsage:{total:{totalTokens:120,inputTokens:100,outputTokens:20,cachedInputTokens:30,reasoningOutputTokens:5}}});
    this.emit('notification','turn/completed',{threadId:params.threadId,turn:{id:'turn-1',status:'completed',items:[{type:'agentMessage',text:JSON.stringify(decision)}]}});
   });
   return {turn:{id:'turn-1'}};
  }return {};
 }
}
const settings=()=>({budget:50000,interval:15,agents:['a','b'].map(id=>({id,name:id,model:'test-model',personality:'Curieux',budget:20000}))});
const observe=()=>({playing:true,agents:['a','b'].map(id=>({id,status:'Au port',location:'Quai',destinations:[{id:'quai',name:'Le quai'}],people:[{id:id==='a'?'b':'a',name:'Autre',distance:3},{id:'player',name:'Toi',distance:5}]}))});

test('each character has a distinct thread and hears a nearby agent before replying',async()=>{
 const c=new FakeCodex(),s=new AgentSession(c,settings());
 c.responses=[{action:'speak',target:'b',speech:'On va au quai ?',intention:'Inviter',memory:'Je rencontre b.'},{action:'speak',target:'a',speech:'Oui, allons-y.',intention:'Répondre',memory:'a propose une balade.'}];
 try{s.observe(observe());await s.tick();await s.tick();assert.equal(s.logs.length,2);assert.notEqual(s.agents[0].threadId,s.agents[1].threadId);const prompts=c.calls.filter(c=>c.method==='turn/start').map(c=>JSON.parse(c.params.input[0].text));assert.equal(prompts[1].heard[0][1],'On va au quai ?');assert.deepEqual(s.agents[0].memory,['Je rencontre b.']);assert.equal(s.total,240);}finally{await s.close();}
});
test('cumulative token notifications are not double counted; cache and reasoning remain subsets',async()=>{
 const c=new FakeCodex(),s=new AgentSession(c,settings());
 try{s.observe(observe());await s.tick();for(let i=0;i<3;i++)s.notification('thread/tokenUsage/updated',{threadId:s.agents[0].threadId,tokenUsage:{total:{totalTokens:200,inputTokens:150,outputTokens:50,cachedInputTokens:100,reasoningOutputTokens:10}}});assert.equal(s.total,200);assert.equal(s.snapshot().agents[0].cached,100);}finally{await s.close();}
});
test('global stop interrupts an in-flight turn and discards its late output',async()=>{
 const c=new FakeCodex(),s=new AgentSession(c,settings());c.hold=true;
 try{s.observe(observe());const work=s.tick();await new Promise(r=>setImmediate(r));s.stop();await work;assert.equal(s.running,false);assert.equal(s.snapshot().usageIncomplete,true);assert(c.calls.some(c=>c.method==='turn/interrupt'));const count=c.calls.length;await s.tick();assert.equal(c.calls.length,count);assert(s.agents.every(a=>a.stopped));assert(!s.actions.some(a=>a.action==='move'));}finally{await s.close();}
});
test('individual stop leaves the other agent available; unloaded agents do not consume tokens',async()=>{
 const c=new FakeCodex(),s=new AgentSession(c,settings());
 try{s.observe(observe());s.stopAgent('a');await s.tick();assert.equal(s.agents[0].tokens,0);assert.equal(s.agents[1].tokens,120);assert.equal(s.running,true);s.agents[1].nextAt=0;s.observe({...observe(),agents:observe().agents.map(a=>({...a,available:false}))});await s.tick();assert.equal(c.calls.filter(c=>c.method==='turn/start').length,1);}finally{await s.close();}
});
test('a player message arriving during generation is answered at the next available turn',async()=>{
 const c=new FakeCodex(),s=new AgentSession(c,settings());c.hold=true;
 try{s.observe(observe());const work=s.tick();await new Promise(r=>setImmediate(r));s.chat('a','On va où ?');c.emit('notification','turn/completed',{threadId:s.agents[0].threadId,turn:{status:'completed',items:[{type:'agentMessage',text:JSON.stringify({action:'wait',target:'',speech:'',intention:'Observer',memory:''})}]}});await work;assert.equal(s.agents[0].nextAt,0);c.hold=false;await s.tick();const last=c.calls.filter(c=>c.method==='turn/start').at(-1);assert.equal(JSON.parse(last.params.input[0].text).heard[0][1],'On va où ?');}finally{await s.close();}
});
test('an interlocutor moving out of range does not permanently stop an agent or broadcast a remote reply',async()=>{
 const c=new FakeCodex(),s=new AgentSession(c,settings());
 try{s.observe(observe());const original=s.agents[0].observations;s.observe({playing:true,agents:[{id:'a',people:[],destinations:[]}]});s.decide(s.agents[0],{action:'speak',target:'b',speech:'Bonjour'},original);assert.equal(s.agents[0].stopped,false);assert.equal(s.logs.length,0);assert.equal(s.actions.length,0);}finally{await s.close();}
});
test('closing the game or pausing stops new generations',async()=>{
 let now=0;const c=new FakeCodex(),s=new AgentSession(c,settings(),{now:()=>now});
 try{s.observe({...observe(),playing:false});await s.tick();assert.equal(c.calls.length,0);now=13000;await s.tick();assert.equal(s.running,false);}finally{await s.close();}
});
test('player speech requires proximity; inaccessible model and destination are rejected',async()=>{
 const c=new FakeCodex(),s=new AgentSession(c,settings());
 try{s.observe(observe());s.chat('a','Bonjour');assert.equal(s.agents[0].inbox[0].from,'player');assert.equal(s.agents[1].inbox.length,0);s.observe({playing:true,agents:[{id:'a',people:[],destinations:[]}]});assert.throws(()=>s.chat('a','Bonjour'),/Approche/);assert.throws(()=>s.decide(s.agents[0],{action:'move',target:'inconnu'}),/inconnue/);assert.throws(()=>validateSettings({agents:[{model:'absent'}]},[{model:'test-model'}]),/Modèle/);}finally{await s.close();}
});
test('budget exhaustion stops new turns and keeps confirmed usage visible',async()=>{
 const c=new FakeCodex(),config=settings();config.budget=100;const s=new AgentSession(c,config);
 try{s.observe(observe());await s.tick();assert.equal(s.total,120);assert.equal(s.running,false);assert.match(s.reason,/Budget/);assert.equal(s.logs.length,0);}finally{await s.close();}
});
test('walking and unchanged observations do not generate a periodic chain of model calls',async()=>{
 let now=0;const c=new FakeCodex(),config=settings();config.agents=config.agents.slice(0,1);const s=new AgentSession(c,config,{now:()=>now});clearInterval(s.timer);
 c.responses=[{action:'explore',target:'',speech:'',intention:'Marcher',memory:''}];
 try{for(let i=0;i<120;i++){now=i*1000;s.observe({...observe(),agents:[{...observe().agents[0],moving:true,distanceTravelled:i*.5}]});await s.tick();}assert.equal(c.calls.filter(c=>c.method==='turn/start').length,1);assert.equal(s.snapshot().agents[0].distance,59.5);}finally{await s.close();}
});
test('fresh contexts keep the objective and bounded memories while token ledgers include every thread',async()=>{
 const c=new FakeCodex(),config=settings();config.agents=config.agents.slice(0,1);const s=new AgentSession(c,config);clearInterval(s.timer);
 try{s.observe(observe());await s.tick();const first=s.agents[0].threadId;s.agents[0].memory=Array.from({length:20},(_,i)=>'Souvenir '+i);s.setGoal('a','Retrouver une personne et découvrir le quai');await s.tick();const last=c.calls.filter(c=>c.method==='turn/start').at(-1);const prompt=JSON.parse(last.params.input[0].text);assert.equal(prompt.goal,'Retrouver une personne et découvrir le quai');assert.equal(prompt.memory.length,5);assert.notEqual(s.agents[0].threadId,first);assert.equal(s.total,240);s.notification('thread/tokenUsage/updated',{threadId:first,tokenUsage:{total:{totalTokens:130}}});assert.equal(s.total,250);assert.equal(last.params.effort,'low');assert(JSON.stringify(prompt).length<2500);}finally{await s.close();}
});
test('a new objective during a turn discards the obsolete plan without losing usage',async()=>{
 const c=new FakeCodex(),config=settings();config.agents=config.agents.slice(0,1);const s=new AgentSession(c,config);clearInterval(s.timer);c.hold=true;
 try{s.observe(observe());const work=s.tick();await new Promise(r=>setImmediate(r));s.setGoal('a','Revenir près de moi');c.emit('notification','turn/completed',{threadId:s.agents[0].threadId,turn:{status:'completed',items:[{type:'agentMessage',text:JSON.stringify({action:'move',target:'d0',speech:'',intention:'Ancien objectif',memory:''})}]}});await work;assert.deepEqual(s.actions.map(a=>a.action),['cancel']);assert.equal(s.agents[0].nextAt,0);assert.equal(s.agents[0].goal,'Revenir près de moi');}finally{await s.close();}
});
test('NPC replies have a cooldown and do not create a rapid ping-pong loop',async()=>{
 let now=0;const c=new FakeCodex(),s=new AgentSession(c,settings(),{now:()=>now});clearInterval(s.timer);c.responses=[{action:'speak',target:'p0',speech:'Viens explorer.',intention:'Inviter',memory:''},{action:'speak',target:'p0',speech:'Allons-y.',intention:'Répondre',memory:''}];
 try{s.observe(observe());await s.tick();await s.tick();for(let i=1;i<100;i++){now=i*1000;s.observe(observe());await s.tick();}assert.equal(c.calls.filter(c=>c.method==='turn/start').length,2);}finally{await s.close();}
});
test('HTTP session lifecycle isolates capabilities and rejects foreign origins',async()=>{
 let handler;const server=http.createServer((req,res)=>{if(!handler(req,res)){res.writeHead(404);res.end();}});handler=attachAgents(server,{createConnection:()=>new FakeCodex()});await new Promise(r=>server.listen(0,'127.0.0.1',r));
 const base=`http://127.0.0.1:${server.address().port}`;
 const request=(route,body,token,origin=base)=>fetch(base+'/api/agents/'+route,{method:body?'POST':'GET',headers:{Origin:origin,...(body?{'Content-Type':'application/json'}:{}),...(token?{Authorization:'Bearer '+token}:{})},body:body?JSON.stringify(body):undefined});
 try{assert.equal((await request('config',null,null,'http://foreign.invalid')).status,403);assert.equal((await request('state')).status,401);const created=await (await request('start',{agents:[{name:'a',model:'test-model'}]})).json();assert(created.token);const goal=await (await request('goal',{id:created.agents[0].id,goal:'Explorer le quai'},created.token)).json();assert.equal(goal.agents[0].goal,'Explorer le quai');assert.equal((await request('state',null,'bad')).status,401);const stopped=await (await request('stop',{},created.token)).json();assert.equal(stopped.running,false);assert.equal((await request('close',{},created.token)).status,200);assert.equal((await request('state',null,created.token)).status,401);}finally{await new Promise(r=>server.close(r));}
});
test('a failed discovery and cleanup do not poison subsequent model-list requests',async()=>{
 let first=true,handler;const server=http.createServer((req,res)=>handler(req,res));
 handler=attachAgents(server,{createConnection:()=>{const c=new FakeCodex();if(first){first=false;c.request=async()=>{throw Error('Temporary discovery failure')};c.close=async()=>{throw Error('Temporary cleanup failure')};}return c;}});
 await new Promise(r=>server.listen(0,'127.0.0.1',r));const url=`http://127.0.0.1:${server.address().port}/api/agents/config`;
 try{assert.equal((await fetch(url)).status,400);const retry=await fetch(url);assert.equal(retry.status,200);assert.equal((await retry.json()).models[0].model,'test-model');}finally{await new Promise(r=>server.close(r));}
});

test('a strategy is validated as a whole and forwarded as one bounded local queue',async()=>{
 const c=new FakeCodex(),s=new AgentSession(c,settings());clearInterval(s.timer);
 try{s.observe(observe());const a=s.agents[0];s.decide(a,{orders:[{action:'run',target:'quai',seconds:900,turn:8},{action:'jump',target:'',seconds:2,turn:0}],intention:'Essayer',speech:'',cooperate:[]});assert.equal(s.actions.length,1);assert.equal(s.actions[0].action,'plan');assert.equal(s.actions[0].orders[0].seconds,60);assert.equal(s.actions[0].orders[0].turn,1);const count=s.actions.length;assert.throws(()=>s.decide(a,{orders:[{action:'jump'},{action:'enter',target:'unknown'}]}),/Véhicule/);assert.equal(s.actions.length,count);}finally{await s.close();}
});
test('queued local actions do not call the strategist on intermediate results',async()=>{
 let now=0;const c=new FakeCodex(),config=settings();config.agents=config.agents.slice(0,1);const s=new AgentSession(c,config,{now:()=>now});clearInterval(s.timer);
 try{s.observe(observe());await s.tick();for(let i=1;i<=60;i++){now=i*1000;s.observe({playing:true,agents:[{...observe().agents[0],queue:3,resultSeq:i,result:'Manœuvre en cours'}]});await s.tick();}assert.equal(s.agents[0].calls,1);now+=16000;s.observe({playing:true,agents:[{...observe().agents[0],queue:0,resultSeq:70,result:'Séquence terminée'}]});await s.tick();assert.equal(s.agents[0].calls,2);}finally{await s.close();}
});
test('cooperation offers a task to a nearby agent without replacing its own objective, and is rate-limited',async()=>{
 let now=100;const c=new FakeCodex(),s=new AgentSession(c,settings(),{now:()=>now});clearInterval(s.timer);
 try{s.observe(observe());const a=s.agents[0],b=s.agents[1],goal=b.goal;const plan={orders:[],speech:'',cooperate:[{agent:'b',task:'Vérifie le passage au quai'}]};s.decide(a,plan);assert.match(b.task,/Vérifie/);assert(s.actions.some(a=>a.action==='speak'&&a.target==='b'&&a.speech.includes('Vérifie')));assert.equal(b.goal,goal);assert.equal(s.logs.filter(l=>l.kind==='cooperation').length,1);s.decide(a,plan);assert.equal(s.logs.filter(l=>l.kind==='cooperation').length,1);s.setGoal('all','Se retrouver au quai');assert(s.agents.every(a=>a.goal==='Se retrouver au quai'&&a.task===''));}finally{await s.close();}
});

test('strategy schema constrains each action target without constraining dialogue or task text',async()=>{
 const c=new FakeCodex(),s=new AgentSession(c,settings());clearInterval(s.timer);
 try{s.observe({playing:true,agents:[{...observe().agents[0],vehicles:[{id:'car',name:'Mustang',kind:'car',distance:3}]}]});await s.tick();const schema=c.calls.find(c=>c.method==='turn/start').params.outputSchema;const variants=schema.properties.orders.items.anyOf;assert.deepEqual(variants.find(v=>v.properties.action.enum.includes('enter')).properties.target.enum,['v0']);assert.equal(schema.properties.speech.enum,undefined);assert.equal(schema.properties.intention.enum,undefined);assert.equal(schema.properties.memory.enum,undefined);assert.equal(schema.properties.cooperate.items.properties.task.enum,undefined);assert(schema.properties.target.enum.includes('p0'));}finally{await s.close();}
});
