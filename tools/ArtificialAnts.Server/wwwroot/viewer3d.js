import { ColonyRenderer } from "./colonyRenderer.js";

const el=id=>document.getElementById(id);
const canvas=el("scene"), params=new URLSearchParams(location.search);
const run=params.get("run"), tick=params.get("tick");
const saved=run!==null;
const clamp=(value,min,max)=>Math.min(max,Math.max(min,value));

function error(message) {
    el("error").hidden=false;
    el("error").textContent=message;
    el("status").textContent="Vista indisponível";
}

function start() {
    const view=new ColonyRenderer(canvas);
    let pending=false, frozen=false, drag;
    function redraw() {
        if (pending) return;
        pending=true;
        requestAnimationFrame(()=>{
            pending=false;
            if (!view.frame) return;
            view.draw();
            window.swarmDrawn();
            el("zoom").textContent=Math.round(100*view.zoom)+"%";
        });
    }
    function layers() {
        view.layers(el("layer").value,el("paths").checked,el("area").checked);
        redraw();
    }
    for (const id of ["layer","paths","area"]) el(id).onchange=layers;
    layers();
    const zoom=factor=>{
        const next=clamp(view.zoom*factor,.45,12);
        view.x*=next/view.zoom;
        view.y*=next/view.zoom;
        view.zoom=next;
        redraw();
    };
    el("plus").onclick=()=>zoom(1.3);
    el("minus").onclick=()=>zoom(1/1.3);
    el("reset").onclick=()=>{view.reset();redraw();};
    el("top").onclick=()=>{view.reset();view.yaw=0;view.pitch=Math.PI/2;redraw();};
    canvas.onwheel=e=>{e.preventDefault();zoom(Math.exp(-e.deltaY*.0014));};
    function rotate(dx,dy) {
        view.yaw+=dx*.006;
        view.pitch=clamp(view.pitch+dy*.006,.22,Math.PI/2);
        redraw();
    }
    canvas.onkeydown=e=>{
        const keys={ArrowLeft:()=>rotate(-20,0),ArrowRight:()=>rotate(20,0),
            ArrowDown:()=>rotate(0,-20),ArrowUp:()=>rotate(0,20),
            "+":()=>zoom(1.3),"-":()=>zoom(1/1.3),Home:el("reset").onclick};
        if (Object.hasOwn(keys,e.key)) {e.preventDefault();keys[e.key]();}
    };
    canvas.onpointerdown=e=>{
        canvas.setPointerCapture(e.pointerId);
        drag={id:e.pointerId,x:e.clientX,y:e.clientY,pan:e.shiftKey || e.button===2};
    };
    canvas.oncontextmenu=e=>e.preventDefault();
    canvas.onlostpointercapture=()=>{drag=null;};
    canvas.onpointermove=e=>{
        if (drag?.id!==e.pointerId) return;
        const dx=e.clientX-drag.x,dy=e.clientY-drag.y;
        drag.x=e.clientX;
        drag.y=e.clientY;
        if (drag.pan) {view.x+=dx;view.y+=dy;redraw();}
        else rotate(dx,dy);
    };
    canvas.addEventListener("webglcontextlost",e=>{e.preventDefault();error("Contexto gráfico perdido. Aguardando recuperação…");});
    canvas.addEventListener("webglcontextrestored",()=>location.reload());
    new ResizeObserver(redraw).observe(canvas);

    if (saved && (!/^[a-f0-9]{32}$/i.test(run) || !/^\d+$/.test(tick))) throw Error("Identificador ou tick inválido.");
    const url=saved ? "/api/runs/"+run+"/frame/"+tick : "/api/frame";
    el("freeze").hidden=saved;
    el("paths").disabled=saved;
    el("freeze").onclick=()=>{
        frozen=!frozen;
        el("freeze").textContent=frozen ? "Voltar ao vivo" : "Congelar vista";
        el("status").textContent=frozen ? "Vista congelada" : "Atualizando…";
    };
    async function sample() {
        try {
            if (frozen || (!saved && document.hidden)) return;
            const response=await fetch(url,{cache:"no-store"});
            if (!response.ok) throw Error(saved ? "Quadro salvo indisponível." : "Aguardando o servidor local…");
            const data=await response.json();
            if (frozen) return;
            const frame=saved ? data : data.frame;
            view.update(saved ? run : data.runId,frame);
            el("map").textContent=frame.world.map?.name ?? "Clássico";
            el("status").textContent=saved ? "Quadro salvo · "+run.slice(0,8) :
                data.paused ? "Simulação pausada" : "Ao vivo";
            el("tick").textContent=frame.tick;
            el("count").textContent=frame.ants.length;
            el("loaded").textContent=frame.ants.filter(a=>a.carryingFood).length;
            el("delivered").textContent=frame.totals.delivered;
            el("layer").disabled=!frame.pheromones;
            el("error").hidden=true;
            redraw();
        } catch (e) {error(e.message);}
        finally {if (!saved) setTimeout(sample,100);}
    }
    sample();
}
try {start();} catch (e) {error(e.message);}
