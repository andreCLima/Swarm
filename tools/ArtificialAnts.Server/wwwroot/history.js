(() => {
    const el = id => document.getElementById(id);
    const runs=el("runs"), slider=el("slider"), snap=el("snap");
    const number=new Intl.NumberFormat("pt-BR",{maximumFractionDigits:4});
    const names={upper:"Superior",lower:"Inferior",east:"Ida →",west:"Volta ←",
        running:"Em execução",paused:"Pausada",finished:"Finalizada",stopped:"Encerrada",incomplete:"Incompleta",
        AntBorn:"Nascimento",AntDied:"Morte",FoodCollected:"Coleta",FoodDelivered:"Entrega",
        BridgeCrossed:"Travessia",PheromoneDeposited:"Depósito",SnapshotSaved:"Snapshot manual",
        SimulationStarted:"Início",SimulationContinued:"Continuação",SimulationPaused:"Pausa",
        SimulationStopped:"Servidor encerrado",SimulationResumed:"Retomada",SimulationFinished:"Fim",
        FoodTrail:"Alimento",NestTrail:"Ninho",DangerTrail:"Perigo"};
    const columns={
        routes:{Bridge:"Ponte",Direction:"Sentido",Trips:"Travessias",Loaded:"Com carga",MeanMs:"Tempo médio (ms)",MeanEnergy:"Energia média"},
        crossings:{Ant:"Formiga",Bridge:"Ponte",Direction:"Sentido",StartTick:"Início",EndTick:"Fim",DurationMs:"Tempo (ms)",Energy:"Energia",Carrying:"Com carga"},
        metrics:{Tick:"Tick",Name:"Métrica",Value:"Valor",Unit:"Unidade",Quality:"Qualidade"},
        events:{Tick:"Tick",Ant:"Formiga",Kind:"Evento",Detail:"Detalhe"}
    };
    const notes={
        routes:"Travessias completas da Bifurcação nesta execução. Ida segue para a direita e volta para a esquerda.",
        crossings:"Últimas 200 travessias completas. Retornos à mesma margem não contam.",
        metrics:"Últimas 500 amostras. Os totais acumulados incluem o estado herdado ao retomar.",
        events:"Últimos 200 eventos. Os depósitos individuais são amostrados."
    };
    let catalog, details, tab="routes", sequence=0;
    function handle(fn) {
        return async () => {
            el("message").textContent="";
            try {await fn();} catch(e){el("message").textContent=e.message;}
        };
    }
    async function request(path, options) {
        const result = await fetch("/api/runs"+path,options);
        if (!result.ok) throw new Error((await result.json().catch(()=>null))?.error || "Não foi possível consultar o registro.");
        return result.json();
    }
    function table() {
        for(const btn of document.querySelectorAll("[data-tab]"))
            btn.classList.toggle("selected",btn.dataset.tab===tab);
        el("note").textContent=notes[tab];
        const container=el("rows");
        container.replaceChildren();
        if (!details?.[tab].length) {container.textContent="Sem registros nesta execução.";return;}
        const table=document.createElement("table");
        const head=table.createTHead().insertRow();
        for (const text of Object.values(columns[tab])) {
            const cell=document.createElement("th");cell.textContent=text;head.append(cell);
        }
        const body=table.createTBody();
        for(const item of details[tab]){
            const row=body.insertRow();
            for(const key of Object.keys(columns[tab])){
                const value=item[key];
                row.insertCell().textContent=key==="Carrying" ? (value?"Sim":"Não") :
                    typeof value==="number" ? number.format(value) : names[value] ?? value ?? "—";
            }
        }
        container.append(table);
    }
    async function showFrame(){
        el("view3d").hidden=true;
        const tick=slider.value, id=runs.value;
        const frame=await request("/"+id+"/frame/"+tick);
        if(id!==runs.value || tick!==slider.value) return;
        drawWorld(frame,"all");
        el("view3d").href="/viewer3d.html?run="+encodeURIComponent(id)+"&tick="+frame.tick;
        el("view3d").hidden=false;
        el("frame").textContent="Tick salvo "+frame.tick+" · "+frame.ants.length+" formigas · "+frame.totals.delivered+" entregas";
    }
    async function selectRun(){
        const current=++sequence;
        const run=catalog.find(r=>r.Id===runs.value);
        el("resume").disabled=true;
        const data=await request("/"+run.Id);
        if (current!==sequence)return;
        details=data;
        el("title").textContent=run.MapName+" · "+run.Id.slice(0,8);
        el("meta").textContent="Ticks "+run.StartTick+" a "+run.LastTick+" · Seed "+run.Seed+
            (run.Parent?" · Origem "+run.Parent.slice(0,8):"");
        el("manifest").textContent=JSON.stringify({...run,Manifest:JSON.parse(run.Manifest),
            Configuration:JSON.parse(run.Configuration)},null,2);
        slider.min=run.StartTick;slider.max=run.LastTick;slider.value=run.LastTick;
        snap.replaceChildren(...details.snapshots.map(s=>new Option("Tick "+s.Tick,s.Tick)));
        el("resume").disabled=!snap.options.length;
        table();
        await showFrame();
    }
    async function refresh(){
        const previous=runs.value;
        catalog=await request("");
        runs.replaceChildren();
        for (const r of catalog){
            const sensor=JSON.parse(r.Configuration).Pheromone?.SensorsEnabled;
            const mode=sensor===undefined?"":sensor?" · Com sensores":" · Controle";
            runs.add(new Option(new Date(r.Started).toLocaleString("pt-BR")+" · "+r.MapName+" · "+r.Seed+
                mode+" · "+names[r.Status]+" · "+r.Id.slice(0,8),r.Id));
        }
        if (catalog.some(r=>r.Id===previous))runs.value=previous;
        if (catalog.length)await selectRun();
    }
    for(const button of document.querySelectorAll("[data-tab]"))
        button.onclick=()=>{tab=button.dataset.tab;table();};
    el("refresh").onclick=handle(refresh);
    runs.onchange=handle(selectRun);
    slider.onchange=handle(showFrame);
    snap.onchange=handle(async()=>{slider.value=snap.value;await showFrame();});
    el("resume").onclick=handle(async()=>{
        if(!confirm("Salvar e encerrar a execução atual e retomar o tick "+snap.value+" em uma nova execução?"))return;
        await request("/"+runs.value+"/resume/"+snap.value,{method:"POST",headers:{"X-Swarm-History":"1"}});
        location.assign("/");
    });
    handle(refresh)();
})();
