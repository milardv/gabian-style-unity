(() => {
 'use strict';
 const mount=document.createElement('div');mount.id='agents-ui';
 mount.innerHTML=`<div id="agents-bar"><button id="agents-open" aria-expanded="false" aria-controls="agents-panel">Agents IA</button><span id="agents-meter" hidden><span id="agents-total">0</span> tokens</span><button id="agents-emergency" class="agents-stop" hidden>Tout arrêter</button></div>
 <aside id="agents-panel" hidden aria-labelledby="agents-title">
  <div class="agents-heading"><h2 id="agents-title">Des rencontres à Marseille</h2><button id="agents-close" aria-label="Fermer le panneau des agents">Fermer</button></div>
  <p>Des compagnons humains qui explorent, conduisent et coopèrent. Le modèle choisit la stratégie ; les gestes sont exécutés dans le jeu.</p>
  <p id="agents-status" role="status" aria-live="polite">Connexion au modèle à l’ouverture.</p>
  <button id="agents-reconnect" type="button">Actualiser la connexion</button><p>Codex local · utilise ta connexion existante. Aucune clé API supplémentaire.</p><form id="agents-setup"><fieldset id="agents-settings"><legend>Ta compagnie</legend>
   <div class="agents-fields"><label>Nombre d’agents<input id="agents-count" type="number" min="1" max="12" value="2" required></label><label>Seuil total de tokens<input id="agents-budget" type="number" min="1000" max="10000000" step="1000" value="50000" required></label><label>Délai minimal entre décisions autonomes (s)<input id="agents-interval" type="number" min="5" max="300" value="45" required></label></div>
   <div id="agents-configs"></div></fieldset><button id="agents-start" class="primary" disabled>Créer les agents</button>
  </form>
  <section id="agents-live" hidden aria-label="Activité des agents"><div class="agents-heading"><h3>Dans ta partie</h3><button id="agents-unwatch">Revenir à ma vue</button></div><form id="agents-team-goal" class="agents-goal"><label>Objectif commun<textarea id="agents-team-message" rows="2" maxlength="500" required placeholder="Explorez le quartier ensemble et retrouvez-vous au quai."></textarea></label><button>Donner à toute la compagnie</button></form><ul id="agents-residents"></ul><p id="agents-usage-note"></p><button id="agents-new" hidden>Configurer une nouvelle compagnie</button></section>
  <section id="agents-conversation"><div class="agents-heading"><h3>Conversations</h3><label>Afficher<select id="agents-filter"><option value="all">Tout le monde</option></select></label></div><div id="agents-log" role="log" aria-live="polite" aria-label="Dialogues des personnages"><p>Les premières conversations apparaîtront ici.</p></div>
   <form id="agents-chat"><label for="agents-recipient">Parler à</label><select id="agents-recipient"><option value="all">Tous les agents proches</option></select><label for="agents-message">Ton message · à moins de 35 m</label><div class="agents-chat-row"><input id="agents-message" maxlength="600" placeholder="On se balade ensemble ?" autocomplete="off" required><button id="agents-send" disabled>Dire</button></div></form>
  </section>
 </aside><div id="agents-bubbles" aria-hidden="true"></div>`;
 document.body.append(mount);
 const $=id=>document.getElementById(id), panel=$('agents-panel');
 const engine=(method,arg='')=>window.unityInstance?.SendMessage('GabianGame',method,typeof arg==='string'?arg:JSON.stringify(arg));
 let models=[],token='',state=null,report=null,configured=false,lastAction=0,polling=false,starting=false,lastLogSignature='',watching='',disconnected=false;
 let drafts=[];try{drafts=JSON.parse(localStorage.getItem('gabian:agent-configs')||'[]');if(!Array.isArray(drafts))drafts=[];}catch{}
 const defaults=[['Marius','Curieux et sociable, passionné par le port et les bateaux. Propose des balades et écoute les autres.'],['Nina','Observatrice, indépendante, humour discret. Aime découvrir des rues et se souvient des personnes rencontrées.']];
 const status=(message,error=false)=>{$('agents-status').textContent=message;$('agents-status').classList.toggle('agents-error',error);};
 function readDrafts(){return [...$('agents-configs').children].map(row=>({name:row.querySelector('[data-field=name]').value,model:row.querySelector('[data-field=model]').value,personality:row.querySelector('[data-field=personality]').value,goal:row.querySelector('[data-field=goal]').value,budget:Number(row.querySelector('[data-field=budget]').value)}));}
 function save(){drafts=readDrafts();try{localStorage.setItem('gabian:agent-configs',JSON.stringify(drafts));}catch{}}
 function field(row,label,tag,fieldName,value){const wrap=document.createElement('label');wrap.textContent=label;const input=document.createElement(tag);input.dataset.field=fieldName;if(tag!=='select')input.value=value;wrap.append(input);row.append(wrap);return input;}
 function configs(){
  const count=Math.min(12,Math.max(1,Number($('agents-count').value)||1));$('agents-count').value=count;
  $('agents-configs').replaceChildren();for(let i=0;i<count;i++){
   const draft=drafts[i]||{},row=document.createElement('fieldset'),legend=document.createElement('legend');legend.textContent=`Personnage ${i+1}`;row.append(legend);
   const name=field(row,'Prénom','input','name',draft.name||defaults[i]?.[0]||`Agent ${i+1}`);name.maxLength=32;name.required=true;
   const model=field(row,'Modèle Codex','select','model','');model.required=true;if(!models.length)model.append(new Option('Chargement des modèles…',draft.model||''));for(const m of models){const option=document.createElement('option');option.value=m.model;option.textContent=m.name;model.append(option);}model.value=models.some(m=>m.model===draft.model)?draft.model:(models.find(m=>m.model.includes('luna'))||models.find(m=>m.isDefault)||models[0])?.model||draft.model||'';
   const personality=field(row,'Personnalité et envies','textarea','personality',draft.personality||defaults[i]?.[1]||'Curieux et amateur de rencontres.');personality.maxLength=1200;personality.rows=3;personality.required=true;
   const goal=field(row,'Objectif à essayer','textarea','goal',draft.goal||'Explorer les alentours et faire des rencontres.');goal.maxLength=500;goal.rows=2;goal.required=true;
   const budget=field(row,'Seuil de tokens de cet agent','input','budget',draft.budget||20000);budget.type='number';budget.min=1000;budget.max=10000000;budget.step=1000;budget.required=true;
   $('agents-configs').append(row);
  }
 }
 if(drafts.length)$('agents-count').value=Math.min(12,drafts.length);configs();
 $('agents-count').onchange=()=>{save();configs();};$('agents-configs').onchange=save;
 async function api(route,body){
  const response=await fetch('api/agents/'+route,{method:body?'POST':'GET',headers:{...(body?{'Content-Type':'application/json'}:{}),...(token?{Authorization:'Bearer '+token}:{})},body:body?JSON.stringify(body):undefined,cache:'no-store',signal:AbortSignal.timeout(25000)});
  const data=await response.json();if(!response.ok)throw Error(data.error||`HTTP ${response.status}`);return data;
 }
 async function loadModels(){
  status('Vérification de la connexion au modèle…');try{const data=await api('config');save();models=data.models;configs();$('agents-start').disabled=!models.length;status(models.length?'Codex local prêt. Configure tes compagnons, puis crée-les.':'Aucun modèle disponible dans Codex.');}catch(error){status(location.hostname==='localhost'||location.hostname==='127.0.0.1'?error.message:'Ouvre le jeu sur localhost:4184 pour utiliser les agents locaux.',true);}
 }
 $('agents-reconnect').onclick=()=>void loadModels();
 $('agents-team-goal').onsubmit=async event=>{event.preventDefault();try{state=await api('goal',{id:'all',goal:$('agents-team-message').value});redraw();status('Objectif commun transmis. Les compagnons peuvent se proposer des tâches.');}catch(error){status(error.message,true);}};
 function open(){panel.hidden=false;$('agents-open').setAttribute('aria-expanded','true');$('agents-close').focus();if(!models.length)void loadModels();}
 function close(){panel.hidden=true;$('agents-open').setAttribute('aria-expanded','false');engine('SetAgentInput','0');$('unity-canvas')?.focus();}
 $('agents-open').onclick=()=>panel.hidden?open():close();$('agents-close').onclick=close;
 panel.addEventListener('focusin',()=>engine('SetAgentInput','1'));panel.addEventListener('focusout',()=>setTimeout(()=>engine('SetAgentInput',panel.contains(document.activeElement)?'1':'0'),0));
 panel.addEventListener('keydown',event=>{event.stopPropagation();if(event.key==='Escape'){event.preventDefault();close();}});
 function configureEngine(){if(configured||!state||!window.unityInstance||!window.gabianTelemetry?.ready)return;engine('ConfigureAgents',{agents:state.agents.map(a=>({id:a.id,name:a.name}))});configured=true;}
 $('agents-setup').onsubmit=async event=>{
  event.preventDefault();if(starting)return;starting=true;$('agents-start').disabled=true;status('Création des personnages…');
  try{save();if(token){await api('close',{});token='';}const created=await api('start',{agents:readDrafts(),budget:Number($('agents-budget').value),interval:Number($('agents-interval').value)});token=created.token;state=created;configured=false;disconnected=false;report=null;lastAction=0;lastLogSignature='';configureEngine();redraw();status('Agents créés. Ils s’activent pendant la partie, près de toi.');}catch(error){status(error.message,true);}finally{starting=false;$('agents-start').disabled=!models.length;}
 };
 function options(id,all){const select=$(id),signature=state.agents.map(a=>a.id+':'+a.name).join('|');if(select.dataset.agents===signature)return;select.dataset.agents=signature;const value=select.value;select.replaceChildren(new Option(all,'all'));for(const a of state.agents)select.append(new Option(a.name,a.id));if([...select.options].some(o=>o.value===value))select.value=value;}
 function redraw(){
  if(!state)return;$('agents-meter').hidden=false;$('agents-total').textContent=(state.usageIncomplete?'≥ ':'')+state.total.toLocaleString('fr-FR');$('agents-meter').title=state.usageIncomplete?'Total minimal confirmé : une génération interrompue peut ne pas avoir remonté son usage final.':'Tokens confirmés par le modèle';$('agents-emergency').hidden=!state.running;
  $('agents-setup').hidden=true;$('agents-live').hidden=false;$('agents-send').disabled=!state.running;$('agents-new').hidden=state.running;
  $('agents-usage-note').textContent=`${state.total.toLocaleString('fr-FR')} / ${state.budget.toLocaleString('fr-FR')} tokens. ${state.usageNote}`;
  const list=$('agents-residents');
  for(const a of state.agents){
   let li=[...list.children].find(li=>li.dataset.id===a.id);if(!li){li=document.createElement('li');li.dataset.id=a.id;const title=document.createElement('strong'),detail=document.createElement('p'),activity=document.createElement('p'),controls=document.createElement('div'),watch=document.createElement('button'),stop=document.createElement('button'),memory=document.createElement('details'),summary=document.createElement('summary'),memories=document.createElement('ul');summary.textContent='Souvenirs';memory.append(summary,memories);watch.textContent='Suivre';watch.onclick=()=>{watching=a.id;engine('WatchAgent',a.id);close();};stop.textContent='Arrêter';stop.className='agents-stop';stop.onclick=()=>void stopAgent(a.id);controls.className='agents-row-actions';controls.append(watch,stop);const goalForm=document.createElement('form'),goalLabel=document.createElement('label'),goalInput=document.createElement('textarea'),goalButton=document.createElement('button'),measure=document.createElement('p');
    goalLabel.textContent='Objectif de '+a.name;goalInput.setAttribute('aria-label','Objectif de '+a.name);goalInput.maxLength=500;goalInput.required=true;goalInput.rows=2;goalLabel.append(goalInput);goalButton.textContent='Donner cet objectif';goalForm.className='agents-goal';goalForm.append(goalLabel,goalButton);measure.className='agents-measure';
    goalForm.onsubmit=async event=>{event.preventDefault();goalButton.disabled=true;try{state=await api('goal',{id:a.id,goal:goalInput.value});redraw();status('Nouvel objectif transmis à '+a.name+'.');}catch(error){status(error.message,true);}finally{goalButton.disabled=!state?.running;}};
    li.append(title,detail,activity,controls,memory,goalForm,measure);list.append(li);}
   const statusLabel={ready:'Disponible',thinking:'Réfléchit',stopped:'Arrêté',error:'Erreur'}[a.status]||a.status;
   li.children[0].textContent=a.name;li.children[1].textContent=`${a.model} · ${statusLabel} · ${a.tokens.toLocaleString('fr-FR')} tokens`;
   li.children[1].title=`Entrée : ${a.input} · cache inclus : ${a.cached} · sortie : ${a.output} · raisonnement inclus : ${a.reasoning}`;
   li.children[2].textContent=a.runtime||a.intention;li.children[2].title=[a.intention,a.task,...(a.plan||[]).map(o=>o.action+(o.target?' → '+o.target:''))].filter(Boolean).join(' · ');li.querySelector('.agents-stop').disabled=a.stopped;
   const goalInput=li.querySelector('.agents-goal textarea');if(document.activeElement!==goalInput&&goalInput.dataset.saved!==a.goal){goalInput.value=a.goal||'';goalInput.dataset.saved=a.goal||'';}goalInput.disabled=li.querySelector('.agents-goal button').disabled=a.stopped;
   let plan=li.querySelector('.agents-plan');if(!plan){plan=document.createElement('p');plan.className='agents-plan';li.append(plan);}const names={explore:'explorer',move:'rejoindre',follow:'suivre',run:'courir',walk:'marcher',jump:'sauter',spray:'graffer',enter:'monter',exit:'descendre',drive:'conduire',nitro:'nitro',drift:'déraper',brake:'freiner',reverse:'reculer',wheelie:'roue arrière',swim:'nager',wait:'attendre',speak:'parler'};plan.textContent=[a.task,a.ordersRemaining?'Suite locale : '+a.ordersRemaining+' ordre(s), '+(names[a.currentAction]||a.currentAction||'en cours'):'',(a.plan||[]).length?'Stratégie proposée : '+a.plan.map(o=>names[o.action]||o.action).join(' → '):''].filter(Boolean).join(' · ');
   const distance=Number(a.distance)||0;li.querySelector('.agents-measure').textContent=`${a.calls||0} appels · ${distance.toFixed(1)} m parcourus${distance>=1?' · '+Math.round(a.tokens/distance).toLocaleString('fr-FR')+' tokens/m':''}`;
   const memories=li.querySelector('details ul');memories.replaceChildren();for(const m of a.memory){const item=document.createElement('li');item.textContent=m;memories.append(item);}
  }
  options('agents-recipient','Tous les agents proches');options('agents-filter','Tout le monde');renderLogs();
  for(const action of state.actions){if(action.seq<=lastAction)continue;lastAction=action.seq;if(action.speech){const bubble=$('agents-bubble-'+action.id);if(bubble){bubble.querySelector('span').textContent=action.speech;bubble.dataset.until=String(Date.now()+15000);}}}
  if(configured)engine('ApplyAgentActions',{actions:state.actions});
  if(!state.running){engine('StopAgents');status(state.reason||'Tous les agents sont arrêtés.');}
 }
 function renderLogs(){if(!state)return;const filter=$('agents-filter').value,signature=filter+':'+state.logs.map(l=>l.seq).join(',');if(signature===lastLogSignature)return;lastLogSignature=signature;const log=$('agents-log'),bottom=log.scrollHeight-log.scrollTop-log.clientHeight<50;log.replaceChildren();const entries=state.logs.filter(l=>filter==='all'||l.agentId===filter||l.target===filter);if(!entries.length){const empty=document.createElement('p');empty.textContent='Aucune conversation pour le moment.';log.append(empty);}for(const entry of entries){const p=document.createElement('p'),name=document.createElement('strong'),content=document.createElement('span');name.textContent=`${new Date(entry.at).toLocaleTimeString('fr-FR',{hour:'2-digit',minute:'2-digit'})} · ${entry.name} `;content.textContent=entry.text;if(entry.kind==='error')p.className='agents-error';p.append(name,content);log.append(p);}if(bottom)log.scrollTop=log.scrollHeight;}
 $('agents-filter').onchange=renderLogs;
 async function stopAgent(id){if(!token)return;engine(id?'StopAgent':'StopAgents',id||'');try{state=await api('stop',id?{id}:{});redraw();}catch(error){status(error.message+' Les déplacements sont arrêtés ; reconnexion nécessaire pour confirmer l’arrêt du modèle.',true);}}
 $('agents-emergency').onclick=()=>void stopAgent();
 $('agents-unwatch').onclick=()=>{watching='';engine('WatchAgent','');};
 $('agents-new').onclick=()=>{$('agents-setup').hidden=false;$('agents-live').hidden=true;$('agents-residents').replaceChildren();status('Les agents précédents sont arrêtés. Configure la prochaine compagnie.');};
 $('agents-chat').onsubmit=async event=>{event.preventDefault();if(!token)return;$('agents-send').disabled=true;try{state=await api('chat',{target:$('agents-recipient').value,message:$('agents-message').value});$('agents-message').value='';redraw();}catch(error){status(error.message,true);}finally{$('agents-send').disabled=!state?.running;}};
 window.gabianAgentsReport=packet=>{
  report=packet;const layer=$('agents-bubbles'),canvas=$('unity-canvas'),rect=canvas.getBoundingClientRect();
  for(const observation of packet.agents){let bubble=$('agents-bubble-'+observation.id);if(!bubble){bubble=document.createElement('div');bubble.id='agents-bubble-'+observation.id;bubble.className='agents-bubble';const name=document.createElement('strong'),speech=document.createElement('span');name.textContent=state?.agents.find(a=>a.id===observation.id)?.name||'Agent';bubble.append(name,speech);layer.append(bubble);}bubble.hidden=!observation.visible;if(Number(bubble.dataset.until||0)<Date.now())bubble.querySelector('span').textContent='';const half=bubble.offsetWidth/2,height=bubble.offsetHeight,x=rect.left+observation.screenX/packet.width*rect.width,y=rect.top+observation.screenY/packet.height*rect.height;bubble.style.left=Math.max(half+8,Math.min(innerWidth-half-8,x))+'px';bubble.style.top=Math.max(height+8,Math.min(innerHeight-8,y))+'px';}
  const visibleIds=new Set(packet.agents.map(a=>a.id));for(const bubble of layer.children)if(!visibleIds.has(bubble.id.slice('agents-bubble-'.length)))bubble.hidden=true;
 };
 async function poll(){if(!token||polling||starting)return;polling=true;try{configureEngine();state=await api(disconnected?'stop':'observe',disconnected?{}:report||{playing:false,agents:[]});redraw();}catch(error){disconnected=true;engine('StopAgents');status('Connexion interrompue : '+error.message+' Arrêt des agents ; l’annulation de la requête sera confirmée à la reconnexion.',true);}finally{polling=false;}}
 setInterval(()=>{configureEngine();void poll();},1000);
 window.addEventListener('pagehide',()=>{engine('StopAgents');if(token)navigator.sendBeacon('api/agents/stop',new Blob([JSON.stringify({token})],{type:'application/json'}));});
 document.addEventListener('visibilitychange',()=>{if(document.hidden&&token)void stopAgent();});
})();
