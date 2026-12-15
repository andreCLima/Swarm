import { ColonyRenderer } from "./colonyRenderer.js";
import { Observations } from "./colonyView.js";

const el = id => document.getElementById(id);
const names = {"exp-002":"Regras", "exp-003":"Neural", transformer:"Mini-Transformer",
    hybrid:"Híbrido", "exp-005":"Seleção", "exp-005-control":"Sorteio"};
const modes = {
    food:["Entregas","Vence quem levar mais comida ao próprio ninho. São 360 unidades compartilhadas."],
    scarcity:["Entregas","São apenas 36 unidades no mapa. Vence quem entregar mais."],
    survival:["Formigas vivas","Vence quem tiver mais formigas vivas no fim. Experimente 3.000 ticks para dar tempo de envelhecer."],
    territory:["Áreas visitadas","Vence quem visitar mais dos quadrados livres do mapa. Ambos podem visitar o mesmo lugar."],
    evolution:["Entregas","Seleção contra sorteio dos pais. Vence quem entregar mais comida. G indica a geração mais recente."],
    league:["Entregas","Quatro estratégias se enfrentam em 12 partidas. Cada dupla troca de lado. Vitória na soma das entregas vale 3 pontos e empate vale 1."]
};
let state, renderer, depth=false, pending=false, revision=0, lastReport="";
const teams=["red","blue"];
const ctx=el("map").getContext("2d");
const overlay=document.createElement("canvas");

function circle(x,y,r,color) {
    ctx.fillStyle=color;
    ctx.beginPath();
    ctx.arc(x,y,r,0,Math.PI*2);
    ctx.fill();
}

function draw() {
    if (!state) return;
    const {world,secondNest,red,blue,tick,current,id}=state;
    const field=state[el("trails").value]?.pheromones;
    if (depth) {
        const ants=teams.flatMap((team,i)=>state[team].ants.map(a=>({...a,
            team:i===0 ? -1 : 1,id:i===0 ? a.id : -a.id})));
        renderer.update(id+"-"+current.number,{tick,world:{...world,secondNest},ants});
        renderer.frame.pheromones=field;
        renderer.layers(field ? "food" : "none",false,false);
        renderer.draw();
        return;
    }
    ctx.setTransform(2,0,0,-2,0,880);
    ctx.fillStyle="#f1dfba";
    ctx.fillRect(0,0,world.width,world.height);
    ctx.fillStyle="#784b2216";
    for (let x=0;x<world.width;x+=40) ctx.fillRect(x,0,.65,world.height);
    for (let y=0;y<world.height;y+=40) ctx.fillRect(0,y,world.width,.65);
    world.map.rows.forEach((row,j)=>{
        for(let i=0;i<row.length;i++) if(row[i]==="#") {
            const y=world.height-40*(j+1);
            ctx.fillStyle="#766657";
            ctx.fillRect(i*40,y,40,40);
            ctx.fillStyle="#978678";
            ctx.fillRect(i*40+3,y+5,34,32);
        }
    });
    if (field) {
        const {cols,rows,pixels}=new Observations(world).overlay(field,"food",false);
        overlay.width=cols;
        overlay.height=rows;
        overlay.getContext("2d").putImageData(new ImageData(new Uint8ClampedArray(pixels),cols,rows),0,0);
        ctx.drawImage(overlay,0,0,world.width,world.height);
    }
    for (const f of world.food) {
        const {x,y}=f.position;
        if (!f.quantity) continue;
        const radius=6+Math.sqrt(f.quantity);
        circle(x,y,radius+3,"#fffcda");
        circle(x,y,radius,"#2c7035");
        circle(x-3,y+3,radius*.57,"#a2c650");
    }
    for (const [team,nest,color] of [[red,world.nest,"#b52132"],[blue,secondNest,"#124caf"]]) {
        const {x,y}=nest.position;
        circle(x,y,24,"#fff9ee");
        circle(x,y,21,color);
        circle(x,y,12,"#442e26");
        ctx.fillStyle=color;
        ctx.beginPath();
        for (const ant of team.ants) {
            const {x,y}=ant.position;
            const dx=Math.cos(ant.rotation),dy=Math.sin(ant.rotation);
            ctx.moveTo(x+dx*3,y+dy*3);
            ctx.ellipse(x,y,3,1.65,ant.rotation,0,Math.PI*2);
            ctx.moveTo(x+dx*4.7,y+dy*4.7);
            ctx.arc(x+dx*3.5,y+dy*3.5,1.2,0,Math.PI*2);
        }
        ctx.fill();
        for (const ant of team.ants)
            if (ant.carryingFood) circle(ant.position.x,ant.position.y,2.2,"#47ad29");
    }
}

function showScore(team) {
    const s=state.current[team], t=s.totals;
    el(team).innerHTML='<div class="row"><b>'+ (team==="red" ? "Vermelhas" : "Azuis")+
        ' · '+names[s.strategy]+'</b><strong>'+s.points+'</strong></div>'+
        '<small>'+s.living+' vivas · '+s.stock+' no ninho · '+t.delivered+' entregas</small>'+
        '<small>'+t.births+' nascimentos · '+t.deaths+' mortes · '+s.cells+' áreas'+
        (state.plan.mode==="evolution" ? ' · G'+s.generation : '')+'</small>';
}

function table(headers, rows) {
    return "<table><thead><tr>"+headers.map(h=>"<th>"+h+"</th>").join("")+
        "</tr></thead><tbody>"+rows.map(row=>"<tr>"+row.map(x=>"<td>"+x+"</td>").join("")+
        "</tr>").join("")+"</tbody></table>";
}

function report() {
    const {results,table:rank,finished,id}=state;
    const key=id+":"+results.length;
    if (lastReport===key) return;
    lastReport=key;
    el("export").disabled=!results.length;
    el("table").innerHTML=rank.length ? table(["Estratégia","Confrontos","Vitórias","Empates","Pontos"],
        rank.map(r=>[names[r.strategy],r.played,r.wins,r.draws,r.points])) : "";
    el("results").innerHTML=results.length ? table(["Partida","Vermelhas","Placar","Azuis","Disputas"],
        results.map(r=>[r.number,names[r.red.strategy],r.red.points+" × "+r.blue.points,names[r.blue.strategy],r.contested])) :
        "As partidas concluídas aparecem aqui.";
    let text=rank.length ? "Vale a soma da ida e da volta. Vitória vale 3 pontos e empate vale 1." : "";
    if (finished && rank.length) {
        const best=rank.filter(s=>s.points===rank[0].points);
        text=(best.length>1 ? "Empate na liderança • " : "Estratégia vencedora • ")+best.map(s=>names[s.strategy]).join(", ");
    } else if (finished) {
        const diff=results.reduce((sum,r)=>sum+r.red.points-r.blue.points,0);
        text=diff===0 ? "Empate" : diff>0 ? "As vermelhas venceram" : "As azuis venceram";
    }
    el("winner").textContent=text;
}

function render() {
    const {current,paused,finished,rounds,plan,tick,world,speed,error}=state;
    el("status").textContent=error ? "Interrompida" : finished ? "Concluída" : paused ? "Pausada" : "Em andamento";
    el("mapTitle").textContent=plan.passages ? "Disputa nas passagens" : "Disputa na clareira";
    el("round").textContent="Partida "+current.number+" de "+rounds;
    el("title").textContent=modes[plan.mode][0]+" · "+el("mode").querySelector('[value="'+plan.mode+'"]').textContent;
    teams.forEach(showScore);
    el("time").textContent="Tick "+tick+" de "+plan.ticks;
    el("food").textContent=world.food.reduce((n,f)=>n+f.quantity,0)+" unidades no mapa";
    el("contested").textContent=current.contested+" disputas simultâneas";
    el("progress").value=tick/plan.ticks;
    el("speed").value=speed;
    el("toggle").textContent=finished ? "Encerrada" : paused ? tick ? "Continuar" : "Iniciar" : "Pausar";
    el("toggle").disabled=finished || !!error;
    el("step").disabled=finished || !paused || !!error;
    el("start").disabled=false;
    if (error) warn(error);
    report();
    draw();
}

function warn(text) {
    el("error").textContent=text;
    el("error").hidden=!text;
}

async function sync(action,plan) {
    if (pending && !action) return;
    const version=++revision;
    pending=true;
    try {
        const url="/api/arena"+(action ? "/"+state.id+"/"+action : "");
        const res=await fetch(url,action ? {method:"POST",headers:{"Content-Type":"application/json","X-Swarm-Arena":"1"},
            body:JSON.stringify(plan ?? null)} : {cache:"no-store"});
        if (version!==revision) return;
        if (!res.ok) throw Error(res.status===409 ? "Outra aba iniciou uma competição. Atualize a página." : "Confira as opções da competição.");
        const data=await res.json();
        if (version!==revision) return;
        if (!action && state?.paused && data.paused && data.id===state.id &&
            data.speed===state.speed && data.tick===state.tick && data.current.number===state.current.number && data.error===state.error) return;
        if (!state || data.id!==state.id) {
            for (const [key,name] of Object.entries({a:"red",b:"blue",mode:"mode",seed:"seed",ticks:"ticks"}))
                el(key).value=data.plan[name];
            el("terrain").value=data.plan.passages ? "passages" : "plain";
            for (const key of ["mirror","avoid"]) el(key).checked=data.plan[key];
            explain();
        }
        state=data;
        if (action) warn("");
        render();
    } catch(e) { warn(e.message); }
    finally { if (version===revision) pending=false; }
}

function explain() {
    const mode=el("mode").value;
    el("hint").textContent=modes[mode][1];
    el("strategies").hidden=["league","evolution"].includes(mode);
    el("mirror").disabled=mode==="league";
    if (mode==="league") el("mirror").checked=true;
}
for (const id of ["a","b"])
    for (const key of ["exp-002","exp-003","transformer","hybrid"]) el(id).add(new Option(names[key],key));
el("mode").onchange=explain;
el("plan").onsubmit=e=>{
    e.preventDefault();
    if ((state.tick || state.results.length) && !confirm("Substituir a competição atual? Baixe os resultados antes de continuar se quiser guardá-los.")) return;
    sync("new",{red:el("a").value,blue:el("b").value,seed:+el("seed").value,ticks:+el("ticks").value,
        passages:el("terrain").value==="passages",mode:el("mode").value,mirror:el("mirror").checked,avoid:el("avoid").checked});
};
el("toggle").onclick=()=>sync(state.paused ? "play" : "pause");
el("step").onclick=()=>sync("step");
el("speed").onchange=()=>sync(el("speed").value);
el("trails").onchange=draw;
function selectView(use3d) {
    try {
        if (use3d) renderer ??= new ColonyRenderer(el("scene"));
        depth=use3d;
        el("map").hidden=depth;
        el("scene").hidden=!depth;
        el("flat").setAttribute("aria-pressed",!depth);
        el("depth").setAttribute("aria-pressed",depth);
        draw();
    } catch(e) { warn(e.message); }
}
el("depth").onclick=()=>selectView(true);
el("flat").onclick=()=>selectView(false);
window.addEventListener("resize",()=>{if(depth) draw();});
el("export").onclick=()=>{
    const {plan,results,table,finished}=state;
    const a=document.createElement("a");
    a.href=URL.createObjectURL(new Blob([JSON.stringify({plan,results,table,finished},null,2)],{type:"application/json"}));
    a.download="swarm-competicao-"+plan.seed+".json";
    a.click();
    setTimeout(()=>URL.revokeObjectURL(a.href),1000);
};
async function poll() {
    if (!document.hidden) await sync();
    setTimeout(poll,state?.paused ? 1200 : 160);
}
poll();
