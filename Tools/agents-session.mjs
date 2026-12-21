import {randomUUID} from 'node:crypto';
import {GAME_CONFIG} from './agents-codex.mjs';
import {decisionSchema, instructions, ACTIONS} from './agents-world.mjs';

const text = (value, max) => typeof value === 'string' ? value.slice(0, max) : '';
const number = (value, min, max, fallback) => Number.isFinite(Number(value)) ? Math.max(min, Math.min(max, Number(value))) : fallback;
export function validateSettings(input, models) {
  if (!Array.isArray(input.agents) || input.agents.length < 1 || input.agents.length > 12) throw Error('Choisis entre 1 et 12 agents.');
  const ids = new Set(models.map(m => m.model));
  return {
    budget: number(input.budget, 1000, 10000000, 50000), interval: number(input.interval, 5, 300, 45),
    agents: input.agents.map((a, i) => {
      if (!ids.has(a.model)) throw Error(`Modèle indisponible pour l’agent ${i + 1}.`);
      return {id: randomUUID(), name: text(a.name, 32).trim() || `Agent ${i + 1}`, model: a.model,
        personality: text(a.personality, 1200).trim() || 'Curieux, sociable et amateur de balades.',
        goal: text(a.goal, 500).trim() || 'Explorer les alentours et faire des rencontres.',
        effort: ['none','minimal','low','medium','high'].find(e => models.find(m => m.model === a.model)?.efforts?.includes(e)) || 'low',
        budget: number(a.budget, 1000, 10000000, 20000)};
    })
  };
}

export class AgentSession {
  constructor(connection, settings, {now = Date.now} = {}) {
    this.connection = connection; this.now = now; this.settings = settings;
    this.agents = settings.agents.map(a => ({...a, goal: a.goal || 'Explorer les alentours et faire des rencontres.', status: 'ready', threadId: null, tokens: 0, input: 0, output: 0, cached: 0,
      reasoning: 0, usageIncomplete: false, urgent: false, memory: [], inbox: [], intention: 'Découvrir les environs', nextAt: 0, observations: null, stopped: false, calls: 0, distance: 0, goalRevision: 0, lastDecisionAt: null, lastDistance: 0, task: '', cooperationAt: 0, pendingEvent: 'Première observation', socialUntil: 0, lastResult: -1, lastStep: 0, seen: new Set()}));
    this.threads = new Map(); this.logs = []; this.actions = []; this.seq = 0; this.leaseAt = now(); this.running = true; this.busy = false;
    this.connection.on('notification', (method, params) => this.notification(method, params));
    this.connection.on('disconnected', () => { if (this.running) this.stop('Connexion Codex perdue.'); });
    this.timer = setInterval(() => this.tick(), 500); this.timer.unref();
  }
  get total() { return this.agents.reduce((sum, a) => sum + a.tokens, 0); }
  log(agent, speech, target = '', kind = 'speech') {
    this.logs.push({seq: ++this.seq, at: this.now(), agentId: agent.id, name: agent.name, target, text: speech, kind});
    this.logs = this.logs.slice(-200);
  }
  snapshot() {
    return {running: this.running, reason: this.reason || '', total: this.total, budget: this.settings.budget, usageIncomplete: this.agents.some(a => a.usageIncomplete),
      usageNote: 'Usage confirmé par le modèle, cache et raisonnement inclus. Un tour peut dépasser le seuil ; après interruption, son usage final peut ne pas être remonté.',
      agents: this.agents.map(a => ({id: a.id, name: a.name, model: a.model, personality: a.personality, goal: a.goal, budget: a.budget, calls: a.calls, distance: a.distance, runtime: a.observations?.status || '', currentAction:a.observations?.order||'', ordersRemaining:a.observations?.queue||0, task: a.task, plan: a.plan || [],
        status: a.status, tokens: a.tokens, input: a.input, output: a.output, cached: a.cached, reasoning: a.reasoning, usageIncomplete: a.usageIncomplete,
        intention: a.intention, memory: a.memory, stopped: a.stopped})), logs: this.logs, actions: this.actions};
  }
  observe(packet) {
    this.leaseAt = this.now(); this.playing = packet.playing === true;
    for (const agent of this.agents) {
      const observation = packet.agents?.find(a => a.id === agent.id);
      if (!observation || observation.available === false) { agent.observations = null; continue; }
      agent.distance = number(observation.distanceTravelled, 0, 1000000, agent.distance);
      const people = (Array.isArray(observation.people) ? observation.people : []).slice(0,14);
      if (people.some(p => p.id !== 'player' && !agent.seen.has(p.id))) agent.pendingEvent = 'Nouvelle rencontre';
      for (const p of people) agent.seen.add(p.id);
      const resultSeq = number(observation.resultSeq, 0, 1000000, 0);
      if (resultSeq > agent.lastResult) { agent.lastResult = resultSeq; if (observation.result) agent.pendingEvent = text(observation.result,100); }
      agent.observations = {
        order: text(observation.order,24), vehicle: text(observation.vehicle,16) || 'human', capabilities: (Array.isArray(observation.capabilities)?observation.capabilities:[]).filter(v=>v in ACTIONS), queue: number(observation.queue,0,6,0),
        vehicles: (Array.isArray(observation.vehicles)?observation.vehicles:[]).slice(0,8).map(v=>({id:text(v.id,100),name:text(v.name,48),kind:text(v.kind,16),distance:number(v.distance,0,1000,1000),occupied:v.occupied===true})),
        moving: observation.moving === true, mode: text(observation.mode,16), result: text(observation.result,100),
        x: number(observation.x,-30000,30000,0), z: number(observation.z,-30000,30000,0),
        status: text(observation.status, 150), location: text(observation.location, 120),
        destinations: (Array.isArray(observation.destinations) ? observation.destinations : []).slice(0, 12).map(p => ({id: text(p.id, 100), name: text(p.name, 64), distance: number(p.distance,0,1000,0), visited: p.visited === true})),
        people: (Array.isArray(observation.people) ? observation.people : []).slice(0, 14).map(p => ({id: text(p.id, 100), name: text(p.name, 32), distance: number(p.distance, 0, 1000, 1000)})),
      };
    }
  }
  chat(target, message) {
    message = text(message, 600).trim(); if (!message || !this.running) throw Error('Message vide ou session arrêtée.');
    const recipients = this.agents.filter(a => !a.stopped && (target === 'all' || a.id === target) && a.observations?.people.some(p => p.id === 'player' && p.distance <= 35));
    if (!recipients.length) throw Error('Approche-toi des agents à moins de 35 mètres pour leur parler.');
    this.log({id: 'player', name: 'Toi'}, message, target);
    for (const a of recipients) { a.inbox.push({from: 'player', name: 'Toi', text: message}); a.inbox = a.inbox.slice(-12); a.urgent = true; a.nextAt = 0; }
  }
  setGoal(id, goal) {
    goal = text(goal,500).trim(); if (!goal || !this.running) throw Error('Objectif vide ou session arrêtée.');
    const targets = this.agents.filter(a => !a.stopped && (id === 'all' || a.id === id));
    if (!targets.length) throw Error('Agent actif introuvable.');
    for (const a of targets) { a.task = ''; a.plan = []; this.actions.push({seq:++this.seq,id:a.id,action:'cancel',target:'',speech:'',intention:'Nouvel objectif'}); a.goal = goal; a.goalRevision++; if(this.active?.agent===a)void this.interrupt(a); a.urgent = true; a.nextAt = 0; a.pendingEvent = 'Nouvel objectif'; a.intention = 'Objectif reçu'; }
  }
  ready(a) {
    if (a.stopped || !a.observations || a.nextAt > this.now()) return false;
    if (a.urgent || a.lastDecisionAt === null) return true;
    if (a.inbox.length && this.now() >= a.socialUntil) return true;
    if (a.observations.queue > 0 && !['explore','wait'].includes(a.observations.mode)) return false;
    if (a.pendingEvent && (a.observations.queue === 0 || a.pendingEvent === 'Nouvelle rencontre')) return true;
    return a.observations.moving && a.distance-a.lastDistance >= 15 && this.now()-a.lastDecisionAt >= 180000;
  }
  notification(method, p) {
    const ledger = this.threads.get(p?.threadId); if (!ledger) return; const a = ledger.agent;
    if (method === 'thread/tokenUsage/updated') {
      const u = p.tokenUsage?.total; if (!u) return;
      // The event contains cumulative thread totals, not increments. Never sum snapshots.
      for (const [key,source] of Object.entries({tokens:'totalTokens',input:'inputTokens',output:'outputTokens',cached:'cachedInputTokens',reasoning:'reasoningOutputTokens'})) {
        const total = Math.max(ledger[key] || 0, Number(u[source]) || 0); a[key] += total-(ledger[key] || 0); ledger[key] = total;
      }
      if (this.total >= this.settings.budget) this.stop('Budget global atteint.');
      else if (a.tokens >= a.budget) this.stopAgent(a.id, 'Budget individuel atteint.');
    }
    if (method === 'item/agentMessage/delta' && this.active?.agent === a && this.active.threadId === p.threadId) this.active.text += p.delta || '';
    if (method === 'turn/completed' && this.active?.agent === a && this.active.threadId === p.threadId) {
      if (p.turn.status !== 'completed') a.usageIncomplete = true;
      this.active.finish(p.turn);
    }
    if (method === 'error' && this.active?.agent === a && this.active.threadId === p.threadId && !p.willRetry) this.active.finish({status: 'failed', error: p.error});
  }
  async tick() {
    if (!this.running) return;
    if (this.now() - this.leaseAt > 12000) { this.stop('Partie déconnectée ou onglet inactif.'); return; }
    if (!this.playing || this.busy) return;
    const a = this.agents.filter(a => this.ready(a)).sort((a, b) => a.nextAt - b.nextAt)[0];
    if (!a) return;
    this.busy = true; a.status = 'thinking';
    try {
      // A fresh, small context per decision: personality + goal + short factual memory.
      // Motor feedback and heard dialogue replace a growing transcript.
      const revision = a.goalRevision;
      const observations = a.observations;
      const result = await this.connection.request('thread/start', {model: a.model, cwd: this.connection.cwd,
        approvalPolicy: 'never', sandbox: 'read-only', ephemeral: true, environments: [],
        baseInstructions: instructions(a), config: GAME_CONFIG, serviceName: 'gabian_agents'});
      a.threadId = result.thread.id; this.threads.set(a.threadId, {agent: a});
      if (!this.running || a.stopped || revision !== a.goalRevision) return;
      const pending = a.inbox.splice(0); const inbox = [...pending.filter(m=>m.from==='player').slice(-1),...pending.filter(m=>m.from!=='player').slice(-2)]; a.urgent = revision !== a.goalRevision; a.pendingEvent = '';
      const choices = new Map();
      const destinations = observations.destinations.slice(0,8).map((d,i) => {const key='d'+i;choices.set(key,d.id);return [key,d.name.slice(0,48),Math.round(d.distance),d.visited?1:0];});
      const people = observations.people.slice(0,6).map((p,i) => {const key='p'+i;choices.set(key,p.id);return [key,p.name,Math.round(p.distance)];});
      const vehicles=(observations.vehicles||[]).slice(0,8).map((v,i)=>{const key='v'+i;choices.set(key,v.id);return [key,v.name,v.kind,Math.round(v.distance),v.occupied?1:0];});
      const team=this.agents.filter(other=>other!==a&&observations.people.some(p=>p.id===other.id)).slice(0,5).map(other=>({id:[...choices].find(([,id])=>id===other.id)?.[0],goal:other.goal.slice(0,180),doing:other.intention,task:other.task}));
      const prompt = JSON.stringify({vehicle:observations.vehicle,capabilities:observations.capabilities,vehicles,team,task:a.task,goal:a.goal,position:[Math.round(observations.x),Math.round(observations.z)],
        doing:observations.mode,feedback:observations.status,choices:destinations,people,
        heard:inbox.map(m=>[[...choices].find(([,id])=>id===m.from)?.[0]||m.name,m.text.slice(0,180)]),memory:a.memory.slice(-5),last:a.intention});
      let complete;
      const done = new Promise(resolve => { complete = resolve; });
      this.active = {agent: a, threadId: a.threadId, text: '', turnId: null, finish: complete};
      a.calls++; a.lastDecisionAt = this.now(); a.lastDistance = a.distance;
      const schema=structuredClone(decisionSchema);
      const variant=(actions,targets)=>{const order=structuredClone(decisionSchema.properties.orders.items);order.properties.action.enum=actions;order.properties.target.enum=targets;return order;};
      const destinationKeys= [...choices.keys()].filter(id=>id.startsWith('d'));
      const persons=people.map(p=>p[0]);const vehiclesKeys=vehicles.map(v=>v[0]);
      schema.properties.orders.items={anyOf:[
        variant(['walk','jump','spray','exit','drift','brake','reverse','wheelie','wait','swim','interact','takeoff','land','explore'],['']),
        variant(['run','drive','nitro'],['',...destinationKeys]),
        ...(choices.size?[variant(['move'],[...choices.keys()])]:[]),
        ...(persons.length?[variant(['follow'],persons)]:[]),
        ...(vehiclesKeys.length?[variant(['enter'],vehiclesKeys)]:[])
      ]};
      schema.properties.target.enum=['',...people.map(p=>p[0])];
      schema.properties.cooperate.items.properties.agent.enum=['',...people.filter(p=>choices.get(p[0])!=='player').map(p=>p[0])];
      const resultTurn = await this.connection.request('turn/start', {threadId: a.threadId, model: a.model, effort: a.effort || 'low', summary: 'none',
        input: [{type: 'text', text: prompt}], outputSchema: schema, environments: []});
      const active = this.active; active.turnId = resultTurn.turn.id;
      if (!this.running || a.stopped) await this.interrupt(a);
      let timeout;
      const turn = await Promise.race([done, new Promise(resolve => { timeout = setTimeout(() => resolve({status: 'timeout'}), 90000); })]);
      clearTimeout(timeout);
      if (turn.status === 'timeout') { await this.interrupt(a); throw Error('Délai de réponse dépassé.'); }
      if (turn.status === 'failed') throw Error(turn.error?.message || 'Échec de la génération.');
      if (this.running && !a.stopped && revision === a.goalRevision && turn.status === 'completed') {
        const final = turn.items?.filter(i => i.type === 'agentMessage').map(i => i.text).join('') || active.text;
        const decision = JSON.parse(final); if (choices.has(decision.target)) decision.target = choices.get(decision.target);
        for(const order of decision.orders||[]) if(choices.has(order.target)) order.target=choices.get(order.target);
        for(const task of decision.cooperate||[]) if(choices.has(task.agent)) task.agent=choices.get(task.agent);
        this.decide(a, decision, observations);
      }
    } catch (error) {
      if (this.running && !a.stopped) { a.status = 'error'; this.log(a, text(error.message, 250), '', 'error'); this.stopAgent(a.id, 'Erreur IA : agent arrêté.'); a.status = 'error'; }
    } finally {
      if (a.status === 'thinking') a.status = a.stopped ? 'stopped' : 'ready';
      a.nextAt = a.urgent ? 0 : this.now() + this.settings.interval * 1000; this.active = null;
      if (a.threadId) await this.connection.request('thread/unsubscribe', {threadId: a.threadId}, 4000).catch(() => {});
      this.busy = false;
    }
  }
  decide(a, decision, observation = a.observations) {
    if (!observation || !a.observations) return;
    const target = text(decision.target, 100);
    const orders = Array.isArray(decision.orders) ? decision.orders.slice(0,6).filter(o=>o.action!=='speak').map(o=>({action:o.action,target:text(o.target,100),seconds:number(o.seconds,1,60,10),turn:number(o.turn,-1,1,0)})) : [{action:decision.action || 'wait',target,seconds:15,turn:0}];
    for(const order of orders){
      if(!(order.action in ACTIONS)) throw Error('Action inconnue.');
      if(['move','run','drive','nitro'].includes(order.action)&&order.target&&![...observation.destinations,...(observation.vehicles||[]),...observation.people].some(p=>p.id===order.target)) throw Error('Destination inconnue.');
      if(order.action==='move'&&!order.target)throw Error('Destination inconnue.');
      if(order.action==='enter'&&!(observation.vehicles||[]).some(v=>v.id===order.target&&!v.occupied))throw Error('Véhicule indisponible.');
      if(['speak','follow'].includes(order.action)&&!observation.people.some(p=>p.id===order.target&&p.distance<=35))throw Error('Personnage inconnu.');
      if(['speak','follow'].includes(order.action)&&!a.observations.people.some(p=>p.id===order.target&&p.distance<=35)){a.intention='Interlocuteur éloigné : observer à nouveau.';return;}
    }
    if(decision.speech&&target&&!a.observations.people.some(p=>p.id===target&&p.distance<=35))return;
    a.intention = text(decision.intention, 80);
    const memory = text(decision.memory, 140).trim(); if (memory) a.memory = [...a.memory, memory].slice(-5);
    const speech = text(decision.speech, 180).trim();
    if (speech) {
      this.log(a, speech, target);
      if (target && target !== 'player') a.socialUntil = this.now()+120000;
      // Local speech is heard by nearby agents, including those not directly addressed.
      for (const other of this.agents) if (other !== a && !other.stopped && other.observations?.people.some(p => p.id === a.id && p.distance <= 35)) {
        other.inbox.push({from: a.id, name: a.name, text: speech, addressed: target === other.id}); other.inbox = other.inbox.slice(-12);
        // Receiving dialogue does not bypass the configured autonomous decision interval.
      }
    }
    a.plan=orders;
    if(Array.isArray(decision.orders)) this.actions.push({seq:++this.seq,id:a.id,action:'plan',target:'',speech,intention:a.intention,orders});
    else this.actions.push({seq:++this.seq,id:a.id,action:orders[0].action,target,speech,intention:a.intention});
    this.actions=this.actions.slice(-100);
    for(const proposal of (decision.cooperate||[]).slice(0,2)){
      const other=this.agents.find(o=>o.id===proposal.agent&&!o.stopped&&o!==a);const task=text(proposal.task,180).trim();
      if(!other||!task||!a.observations.people.some(p=>p.id===other.id&&p.distance<=35)||this.now()<a.cooperationAt)continue;
      other.task=`${a.name} propose : ${task}`;other.inbox.push({from:a.id,name:a.name,text:other.task});other.inbox=other.inbox.slice(-12);
      const proposalText=`${other.name}, ${task}`.slice(0,180);this.log(a,proposalText,other.id,'cooperation');
      this.actions.push({seq:++this.seq,id:a.id,action:'speak',target:other.id,speech:proposalText,intention:a.intention});this.actions=this.actions.slice(-100);
      a.socialUntil=this.now()+120000;a.cooperationAt=this.now()+120000;
    }
  }
  async interrupt(a) {
    const active = this.active;
    if (active?.agent === a && active.turnId) await this.connection.request('turn/interrupt', {threadId: a.threadId, turnId: active.turnId}, 4000).catch(() => {});
  }
  stopAgent(id, reason = 'Arrêt demandé.') {
    const a = this.agents.find(a => a.id === id); if (!a) throw Error('Agent introuvable.');
    if (this.active?.agent === a) a.usageIncomplete = true;
    a.stopped = true; a.status = 'stopped'; a.intention = reason;
    this.actions.push({seq: ++this.seq, id: a.id, action: 'stop', target: '', speech: '', intention: reason});
    this.actions = this.actions.slice(-100);
    void this.interrupt(a);
  }
  stop(reason = 'Arrêt demandé.') {
    this.running = false; this.reason = reason; clearInterval(this.timer);
    for (const a of this.agents) if (!a.stopped) this.stopAgent(a.id, reason);
  }
  async close() { this.stop(); this.active?.finish({status: 'interrupted'}); await this.connection.close(); }
}
