// Public action vocabulary shared by the prompt, validation and the local executor.
export const ACTIONS = {
 explore:'Explore locally; keep trying short paths', move:'Reach a visible place', follow:'Follow a visible person',
 run:'Run to a visible place, or locally', walk:'Walk locally', jump:'Jump on foot', spray:'Paint the wall ahead on foot',
 enter:'Approach and enter a visible unoccupied vehicle', exit:'Stop and leave the current vehicle at a clear position',
 drive:'Drive toward a visible place or ahead', nitro:'Drive with boost', drift:'Handbrake turn', brake:'Brake', reverse:'Reverse',
 interact:'Use a nearby lift or transporter gondola', takeoff:'Take off in the current aircraft', land:'Attempt landing in the current aircraft', wheelie:'Lift the front wheel on a TIER', swim:'Swim locally when in water', wait:'Pause briefly', speak:'Talk without cancelling movement'
};
const str=()=>({type:'string'});
export const orderSchema={type:'object',additionalProperties:false,properties:{action:{type:'string',enum:Object.keys(ACTIONS)},target:str(),seconds:{type:'number'},turn:{type:'number'}},required:['action','target','seconds','turn']};
export const decisionSchema={type:'object',additionalProperties:false,properties:{
 orders:{type:'array',items:orderSchema,maxItems:6},speech:str(),target:str(),intention:str(),memory:str(),
 cooperate:{type:'array',maxItems:2,items:{type:'object',additionalProperties:false,properties:{agent:str(),task:str()},required:['agent','task']}}
},required:['orders','speech','target','intention','memory','cooperate']};
export function instructions(a){return `Tu es ${a.name}. ${a.personality.slice(0,1200)}
Poursuis goal. Reste humain, jamais gabian. Renvoie 1 à 6 ordres courts: action,target (identifiant observé ou ""),seconds (1..60),turn (-1..1). Le moteur les exécute et contourne localement, sans toi. Aucun plan de trajet détaillé.
Actions: explore=essais locaux continus; move=lieu; follow=personne; walk/run=marche/course (cible facultative); jump=saut; spray=mur devant soi; swim=dans l'eau; enter=approcher un véhicule libre puis monter; exit=descendre sans obstacle; drive/nitro/drift/brake/reverse=conduire/accélérer/déraper/freiner/reculer; wheelie=TIER; interact=ascenseur/nacelle proches; takeoff/land=avion; wait=pause. Vérifie capabilities et vehicle, mais tu peux enchaîner enter puis drive/exit. target prend exactement d0/v0/p0 observé, jamais un nom. enter inclut l’approche: inutile de le précéder de move. Après enter, drive/nitro avec target="" avance. Respecte les gestes demandés. explore/wait final continue sans rappel.
Réponds au joueur en priorité. speech<=180 caractères, target=personne ou "". Parler conserve le déplacement: orders=[] pour une simple réponse. heard=[personne,paroles]. memory<=140, fait nouveau seulement. team montre les objectifs et intentions des proches; cooperate propose au plus 2 tâches de 180 caractères à ces agents, sans remplacer leur objectif. Si goal demande de parler, remplis speech; s’il demande de proposer une tâche, remplis cooperate. Évite les redélégations et salutations répétées. N'invente aucun succès: fie-toi au retour moteur. Français, JSON seulement.`;}
