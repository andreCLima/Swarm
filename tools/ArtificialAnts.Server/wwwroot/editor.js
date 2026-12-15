(() => {
    const el = id => document.getElementById(id);
    const canvas = el("editor");
    const ctx = canvas.getContext("2d");
    const key = "swarm.maps.v1";
    const tools = { nest:"Ninho", food:"Alimento", "#":"Parede", "~":"Água",
        ".":"Terra", g:"Grama", s:"Areia", m:"Lama", p:"Pedra", erase:"Borracha", hand:"Mover" };
    const ground = ".gsmp";
    const library = el("library");
    let map, catalog = [], saved = [], tool = "#", drawing = false, last;
    const undo = [];
    const canPan = event => tool === "hand" || event.button === 1;
    const camera = SwarmGrid.camera(canvas, canPan);
    function status(message, error = false) {
        el("status").textContent = message;
        el("status").classList.toggle("error",error);
    }
    function action(fn) {
        return async () => {
            try { await fn(); }
            catch(error) { status(error.message,true); }
        };
    }
    async function request(url, data) {
        const res = await fetch("/api/maps"+url, data === undefined ? {} : {
            method:"POST", headers:{"Content-Type":"application/json","X-Swarm-Editor":"1"},
            body:JSON.stringify(data)
        });
        const value = await res.json();
        if (!res.ok) throw new Error(value.error || "Revise a seed e as dimensões.");
        return value;
    }
    async function validate(data) {
        const result = await request("/validate", data);
        status("Rotas acessíveis · Distâncias A* em unidades do mapa: "+result.distances.join(" / "));
    }
    function snapshot() {
        if (map) undo.push(structuredClone(map));
        if (undo.length > 40) undo.shift();
        el("undo").disabled = !undo.length;
        status("Edição pendente de validação.");
    }
    function draw() {
        const w=map.rows[0].length*40, h=map.rows.length*40;
        if (canvas.width !== w*2 || canvas.height !== h*2) {
            canvas.width=w*2; canvas.height=h*2;
        }
        ctx.setTransform(2,0,0,2,0,0);
        SwarmGrid.paint(ctx,map,true);
        function icon(cell,color,label) {
            const x=cell.x*40+20, y=cell.y*40+20;
            ctx.fillStyle=color;
            ctx.beginPath(); ctx.arc(x,y,17,0,Math.PI*2);ctx.fill();
            ctx.strokeStyle="#fff9e5";ctx.lineWidth=2;ctx.stroke();
            ctx.fillStyle="white";ctx.textAlign="center";ctx.textBaseline="middle";
            ctx.font="bold 14px Segoe UI";ctx.fillText(label,x,y);
        }
        icon(map.nest,"#a6502b","N");
        for(const f of map.food) icon(f.cell,"#46782d",String(f.quantity));
    }
    function open(data, remember = true) {
        if (remember) snapshot();
        map=structuredClone(data);
        el("name").value=map.name;
        el("width").value=map.rows[0].length;
        el("height").value=map.rows.length;
        if (map.seed != null) el("seed").value=map.seed;
        el("undo").disabled = !undo.length;
        const rates = el("rates");
        rates.replaceChildren();
        for(const title of ["Terreno","Velocidade","Custo"]) {
            const text = document.createElement("b");text.textContent=title;rates.append(text);
        }
        map.rates.forEach((rate,i)=>{
            const label=document.createElement("span");
            label.textContent=tools[ground[i]];rates.append(label);
            for(const field of ["speed","energy"]) {
                const input=document.createElement("input");
                input.type="number";input.min=".1";input.max=field==="speed"?3:10;input.step=".01";
                input.value=rate[field];
                input.setAttribute("aria-label",label.textContent+(field==="speed"?" velocidade":" custo"));
                input.onchange=()=>{snapshot();rate[field]=Number(input.value);};
                rates.append(input);
            }
        });
        camera.reset();draw();
        status("Grade de "+map.rows[0].length+" × "+map.rows.length+" células · "+map.food.length+(map.food.length===1?" fonte":" fontes"));
    }
    function updateLibrary() {
        library.replaceChildren();
        catalog.forEach((m,i)=>library.add(new Option(m.name,String(i))));
        saved.forEach((m,i)=>library.add(new Option("Local · "+m.name,String(i+catalog.length))));
    }
    function integer(id) {
        const input=el(id);
        if (!input.value || !input.checkValidity()) throw new Error("Confira os limites de "+input.parentElement.textContent.trim()+".");
        return Number(input.value);
    }
    function paint(x,y) {
        const same = c => c.x===x && c.y===y;
        const cell={x,y};
        if (tool!=="nest" && same(map.nest)) return;
        const row=map.rows[y].split("");
        if (tool==="food" || tool==="nest") {
            const quantity=tool==="food"?integer("quantity"):0;
            if (!ground.includes(row[x])) row[x]=".";
            map.food=map.food.filter(f=>!same(f.cell));
            if (tool==="nest") map.nest=cell;
            else map.food.push({cell,quantity});
        } else {
            row[x]=tool==="erase"?".":tool;
            if(!ground.includes(tool)) map.food=map.food.filter(f=>!same(f.cell));
        }
        map.rows[y]=row.join("");
    }
    function stroke(e) {
        if (!drawing) return;
        const rect=canvas.getBoundingClientRect();
        const x=Math.floor((e.clientX-rect.left)*map.rows[0].length/rect.width);
        const y=Math.floor((e.clientY-rect.top)*map.rows.length/rect.height);
        if (x<0 || y<0 || y>=map.rows.length || x>=map.rows[0].length) return;
        if (last && last.x===x && last.y===y) return;
        try {
            const n=last ? Math.max(Math.abs(last.x-x),Math.abs(last.y-y)) : 1;
            if(last && tool!=="nest" && tool!=="food")
                for(let i=1;i<n;i++) paint(Math.round(last.x+(x-last.x)*i/n),Math.round(last.y+(y-last.y)*i/n));
            paint(x,y);last={x,y};draw();
        } catch(error) {status(error.message,true);}
    }
    canvas.addEventListener("pointerdown", e=>{
        if (!map || canPan(e) || e.button!==0) return;
        snapshot();drawing=true;last=null;canvas.setPointerCapture(e.pointerId);stroke(e);
    });
    canvas.addEventListener("pointermove",stroke);
    canvas.addEventListener("lostpointercapture",()=>drawing=false);
    for (const [code,title] of Object.entries(tools)) {
        const button=document.createElement("button");
        const swatch=document.createElement("i");
        swatch.style.background=SwarmGrid.colors[code] || ({food:"#46782d",nest:"#a6502b"})[code] || "#fff";
        button.append(swatch,title);
        button.classList.toggle("selected",code===tool);
        button.onclick=()=>{
            tool=code;
            for (const b of el("tools").children) b.classList.toggle("selected",b===button);
            canvas.style.cursor=tool==="hand"?"grab":"crosshair";
        };
        el("tools").append(button);
    }
    el("name").onchange=()=>{if(map){snapshot();map.name=el("name").value.trim();}};
    el("undo").onclick=()=>{if(undo.length)open(undo.pop(),false);};
    el("load").onclick=action(async()=>{
        const data=[...catalog,...saved][Number(library.value)];
        await validate(data);open(data);
    });
    el("clear").onclick=action(()=>{
        const w=integer("width"),h=integer("height");
        open({...catalog[0], name:"Novo mapa",seed:null,rows:Array(h).fill(".".repeat(w)),
            nest:{x:1,y:Math.floor(h/2)},food:[{cell:{x:w-2,y:1},quantity:integer("quantity")}]});
    });
    el("generate").onclick=action(async()=>{
        open(await request("/generate?seed="+integer("seed")+"&width="+integer("width")+"&height="+integer("height")));
    });
    el("check").onclick=action(()=>validate(map));
    el("save").onclick=action(async()=>{
        const copy=structuredClone(map);await validate(copy);
        const next=[...saved,copy];
        localStorage.setItem(key,JSON.stringify(next)); saved=next;updateLibrary();
        library.selectedIndex=library.length-1;status("Cópia salva neste navegador.");
    });
    el("export").onclick=action(async()=>{
        const copy=structuredClone(map);await validate(copy);
        const link=document.createElement("a");
        link.href=URL.createObjectURL(new Blob([JSON.stringify(copy,null,2)],{type:"application/json"}));
        link.download=copy.name.replace(/[^a-zA-Z0-9_-]/g,"-")+".json";link.click();
        setTimeout(()=>URL.revokeObjectURL(link.href),2000);
    });
    el("import").onclick=()=>el("file").click();
    el("file").onchange=action(async()=>{
        const file=el("file").files[0];el("file").value="";
        if(!file)return;
        if(file.size>65536)throw new Error("O arquivo deve ter até 64 KiB.");
        const data=JSON.parse(await file.text());await validate(data);open(data);
    });
    async function apply(data) {
        if(!confirm("Reiniciar a simulação compartilhada com este cenário?"))return;
        await request("/apply",data);
        location.assign("/");
    }
    el("apply").onclick=action(()=>apply(map));
    el("classic").onclick=action(()=>apply(null));
    action(async()=>{
        catalog=await request("");
        const current=await request("/current");
        try {saved=JSON.parse(localStorage.getItem(key)||"[]");} catch {saved=[];}
        updateLibrary();
        const initial=current.map || catalog.find(m=>m.name==="Bifurcação");
        library.selectedIndex=catalog.findIndex(m=>m.name===initial.name);
        open(initial,false);
    })();
})();
