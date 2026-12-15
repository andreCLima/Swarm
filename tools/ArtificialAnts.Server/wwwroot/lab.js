const el = id => document.getElementById(id);
const names = {
    "exp-001":"EXP-001 · Regras", "exp-002":"EXP-002 · Regras", "exp-003":"EXP-003 · Neural",
    transformer:"Mini-Transformer", hybrid:"Híbrido", "exp-004":"EXP-004 · Mista",
    "exp-005":"EXP-005 · Seleção", "exp-005-control":"EXP-005 · Sorteio"
};
const states = { running:"Em andamento", finished:"Concluído", cancelled:"Cancelado",
    failed:"Falha", interrupted:"Interrompido" };
const number = value => value == null ? "—" : value.toLocaleString("pt-BR",{maximumFractionDigits:4});
let selected, timer;

function node(tag, text, className) {
    const item = document.createElement(tag);
    if (text != null) item.textContent = text;
    if (className) item.className = className;
    return item;
}

async function request(path, body) {
    const response = await fetch("/api/lab"+path, body === undefined ? {cache:"no-store"} : {
        method:"POST", headers:{"Content-Type":"application/json","X-Swarm-Lab":"1"},
        body:JSON.stringify(body)
    });
    const data = await response.json().catch(()=>null);
    if (!response.ok) throw Error(data?.error ?? "Não foi possível concluir a operação. Atualize o laboratório.");
    return data;
}

function fail(error) {
    el("error").hidden=false;
    el("error").textContent=error.message;
}

function choices(group, options, defaults) {
    for (const option of options) {
        const label=node("label"), input=node("input");
        input.type="checkbox";
        input.value=option.id;
        input.checked=defaults.includes(option.id);
        label.append(input,option.name ?? names[option.id]);
        if (option.population) label.append(node("small",option.population+" formigas"));
        el(group).append(label);
    }
}

function plan() {
    const checked = group => Array.from(el(group).querySelectorAll("input:checked"), i=>i.value);
    return {name:el("name").value, ticks:Number(el("ticks").value),
        seeds:el("seeds").value.trim().split(/[,;\s]+/).filter(Boolean),
        scenarios:checked("scenarios"), maps:checked("maps")};
}

function quantity(n, singular, plural) {
    return number(n)+" "+(n===1 ? singular : plural);
}

function estimate() {
    const p=plan(), count=p.scenarios.length*p.maps.length*p.seeds.length;
    el("estimate").textContent=quantity(count,"execução","execuções")+" · "+quantity(count*p.ticks,"tick","ticks")+" no total";
    el("start").disabled=!count || count>100 || selected?.status==="running";
    if (count>100) el("estimate").textContent+=" · Limite de 100 execuções";
}

function plot() {
    const metric=el("metric").value, groups=selected.summary;
    const max=Math.max(...groups.map(g=>g[metric]),1e-10);
    el("bars").replaceChildren();
    for (const map of new Set(groups.map(g=>g.map))) {
        el("bars").append(node("h4",map));
        for (const g of groups.filter(item=>item.map===map)) {
            const row=node("div",null,"bar"), track=node("div",null,"track"), value=node("span");
            value.style.width=100*g[metric]/max+"%";
            track.append(value);
            row.append(node("span",names[g.scenario]+" · n="+g.count),track,node("b",number(g[metric])));
            if (metric==="delivered") row.title="Entregas de "+g.min+" a "+g.max;
            el("bars").append(row);
        }
    }
}

function render(report) {
    const changed=selected?.id!==report.id || selected.results.length!==report.results.length;
    selected=report;
    const {id,results,total,status,plan:p}=report;
    el("empty").hidden=true;
    el("report").hidden=false;
    el("batchName").textContent=report.name;
    el("status").textContent=states[status];
    el("details").textContent=quantity(p.ticks,"tick","ticks")+" por execução · "+quantity(p.seeds.length,"semente","sementes")+" · "+quantity(p.maps.length,"mapa","mapas");
    el("progress").value=(results.length+(status==="running"?report.currentTick/p.ticks:0))/total;
    el("done").textContent=results.length+" de "+quantity(total,"concluída","concluídas");
    el("cancel").hidden=status!=="running";
    el("warning").textContent=report.error || (status!=="finished" ? "As médias incluem apenas execuções concluídas." :
        "Compare cenários com populações, estoques e condições iniciais equivalentes.");
    for (const format of ["csv","json","md"]) el(format).href="/api/lab/"+id+"/export/"+format;
    estimate();
    if (!changed) return;
    plot();
    el("rows").replaceChildren();
    for (const r of results) {
        const tr=node("tr");
        for (const value of [names[r.scenario],r.map,r.seed,r.delivered,r.collected,r.alive,r.stock,
            r.energy,r.area,r.survival,r.reward,r.diversity,r.seconds,r.inferenceMs])
            tr.append(node("td",typeof value==="string" ? value : number(value)));
        const cell=node("td"), link=node("a","Ver em 3D");
        link.href="/viewer3d.html?run="+r.runId+"&tick="+p.ticks;
        cell.append(link);
        tr.append(cell);
        el("rows").append(tr);
    }
}

async function load() {
    clearTimeout(timer);
    const id=el("catalog").value;
    if (!id) return;
    try {
        const report=await request("/"+id);
        if (el("catalog").value!==id) return;
        render(report);
        if (report.status==="running") timer=setTimeout(load,650);
    } catch (e) { fail(e); }
}

async function catalog() {
    const batches=await request("/");
    if (batches.length) {
        el("catalog").replaceChildren(...batches.map(b=>new Option(b.name+" · "+new Date(b.started).toLocaleString("pt-BR"),b.id)));
        await load();
    }
}

el("plan").oninput=estimate;
el("metric").onchange=plot;
el("catalog").onchange=load;
el("copy").onclick=()=>{
    const p=selected.plan;
    el("name").value=p.name;
    el("ticks").value=p.ticks;
    el("seeds").value=p.seeds.join(", ");
    for (const group of ["maps","scenarios"])
        for (const input of el(group).querySelectorAll("input")) input.checked=p[group].includes(input.value);
    estimate();
    el("name").focus();
};

el("plan").onsubmit=async event=>{
    event.preventDefault();
    el("error").hidden=true;
    el("start").disabled=true;
    try {
        const report=await request("/",plan());
        render(report);
        await catalog();
    } catch(e) { fail(e); estimate(); }
};

el("cancel").onclick=async ()=>{
    if (!confirm("Interromper o lote? Os resultados já concluídos serão preservados.")) return;
    try { await request("/"+selected.id+"/cancel",{}); await load(); }
    catch(e) { fail(e); }
};

async function init() {
    const options=await request("/options");
    choices("scenarios",options.scenarios,["exp-002","hybrid"]);
    choices("maps",options.maps,["double-bridge"]);
    await catalog();
    estimate();
}
init().catch(fail);
