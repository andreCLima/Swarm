(() => {
    const tau = Math.PI * 2;
    const terrain = document.createElement("canvas");
    let background;
    function oval(ctx, x, y, rx, ry, color, angle = 0) {
        ctx.fillStyle = color;
        ctx.beginPath();
        ctx.ellipse(x, y, rx, ry, angle, 0, tau);
        ctx.fill();
    }

    function paintTerrain(world, key) {
        terrain.width = world.width * 2;
        terrain.height = world.height * 2;
        const c = terrain.getContext("2d");
        c.scale(2, 2);
        let state = 173;
        // A fixed cosmetic texture independent of the simulation's random streams.
        function rand() {
            state = Math.imul(1664525, state) + 1013904223 >>> 0;
            return state / 4294967296;
        }
        const sand = c.createRadialGradient(480, 280, 50, 480, 280, 550);
        sand.addColorStop(0, "#f5e8c5");
        sand.addColorStop(0.65, "#e9dfb7");
        sand.addColorStop(1, "#c8d09a");
        c.fillStyle = sand;
        c.fillRect(0, 0, world.width, world.height);
        if (world.map) {
            c.save();
            c.translate(0,world.height);
            c.scale(1,-1);
            SwarmGrid.paint(c, world.map, false);
            c.restore();
        }
        for (let i = 0; i < 10000; i++) {
            oval(c, rand()*world.width, rand()*world.height, rand()*1.9, rand()*.9,
                rand() < .5 ? "#9c793121" : "#fffbea66", rand()*tau);
        }
        for (let i = 0; !world.map && i < 110; i++) {
            const x = rand()*world.width, y = rand()*world.height;
            for (let j = 0; j < 4; j++) {
                oval(c, x+j*2, y+rand()*3, 1.2, 2+rand()*6, "#75833159", (j-1.5)*.55);
            }
        }
        for (const {center:{x,y}, radius:r} of world.obstacles) {
            oval(c, x+3, y+6, r+2, r, "#625d4940");
            oval(c, x, y, r, r, "#757669");
            oval(c, x-1, y-r*.1, r*.96, r*.89, "#9b9a87");
            oval(c, x-r*.14, y-r*.24, r*.81, r*.68, "#b7b49f", -.35);
            oval(c, x-r*.23, y-r*.52, r*.46, r*.11, "#d7d3b8", -.4);
            for (let i=0; i<30; i++) {
                oval(c, x+(rand()-.5)*r, y+(rand()-.5)*r, rand()*2, 1, "#64655747");
            }
        }
        const nest = world.nest.position;
        c.save();
        if (world.map) {
            c.translate(nest.x,nest.y);
            c.scale(.46,.46);
            c.translate(-nest.x,-nest.y);
        }
        for (let i=0; i<260; i++) {
            const a=rand()*tau, d=21+rand()*31;
            oval(c, nest.x+Math.cos(a)*d, nest.y+Math.sin(a)*d, rand()*4, rand()*3, "#af673873");
        }
        for (const [r,color,offset] of [[39,"#9d562f",4],[38,"#bd7542",0],[32,"#d69153",-3],
            [25,"#ecb574",-5],[19,"#8a4329",-5],[15,"#43291e",-3]]) {
            oval(c,nest.x,nest.y+offset,r,r*.88,color);
        }
        c.restore();
        background = key;
    }

    function paintFood(c, world) {
        for (const food of world.food) {
            if (!food.quantity) continue;
            let state = food.id;
            function rand() {
                state = Math.imul(1664525, state) + 1013904223 >>> 0;
                return state / 4294967296;
            }
            const {x,y}=food.position;
            c.save();
            if (world.map) {
                c.translate(x,y);
                c.scale(.54,.54);
                c.translate(-x,-y);
            }
            oval(c,x+3,y+6,34,26,"#70783148");
            for (let i=0;i<Math.min(30,food.quantity/6);i++) {
                const a=rand()*tau, d=rand()*24;
                const u=x+Math.cos(a)*d, v=y+Math.sin(a)*d;
                oval(c,u,v+2,13,6,"#476527",a);
                oval(c,u,v,13,6,i%2 ? "#8cb535" : "#659725",a);
                oval(c,u,v,10,.8,"#d1e581",a);
            }
            c.restore();
        }
    }

    function paintAnt(c, ant, tick) {
        c.save();
        c.translate(ant.position.x, ant.position.y);
        c.rotate(ant.rotation);
        c.strokeStyle = "#30241c";
        c.lineWidth = 1.05;
        c.lineCap = "round";
        c.beginPath();
        for (const side of [-1,1]) {
            for (const k of [-1,0,1]) {
                const stride = ((tick+ant.id+k)%2 ? 1 : -1)*side;
                c.moveTo(0,0);
                c.lineTo(k*2.6,side*2.5);
                c.lineTo(k*4+stride,side*4.5);
            }
            c.moveTo(4,0);
            c.lineTo(6,side*1.6);
            c.lineTo(7,side*3);
        }
        c.stroke();
        oval(c,-3.4,0,3,2.25,"#281f1b");
        oval(c,.2,0,1.8,1.55,"#4e3020");
        oval(c,3.4,0,2,1.9,"#241c19");
        if (ant.carryingFood) {
            oval(c,7,0,5,3.3,"#30531a",.6);
            oval(c,7,0,4,2.4,"#bef13c",.6);
        }
        c.restore();
    }

    const overlay = document.createElement("canvas");
    const palette = [[0,129,80],[121,66,184],[219,62,41]];
    function paintHeat(c, frame, layer) {
        const field = frame.pheromones;
        if (!field || layer === "none") return;
        const {columns,rows,heat} = field;
        const bytes = atob(heat);
        const selected = ["food","nest","danger"].indexOf(layer);
        if (overlay.width !== columns || overlay.height !== rows) {
            overlay.width = columns;
            overlay.height = rows;
        }
        const ctx = overlay.getContext("2d");
        const pixels = ctx.createImageData(columns,rows);
        for (let cell=0; cell<columns*rows; cell++) {
            const i=cell*3;
            let channel=selected;
            if (channel<0) {
                channel=bytes.charCodeAt(i+1)>bytes.charCodeAt(i) ? 1 : 0;
                if (bytes.charCodeAt(i+2)>bytes.charCodeAt(i+channel)) channel=2;
            }
            const intensity=bytes.charCodeAt(i+channel);
            if (!intensity) continue;
            pixels.data.set(palette[channel],cell*4);
            pixels.data[cell*4+3]=Math.round(210*Math.sqrt(intensity/255));
        }
        ctx.putImageData(pixels,0,0);
        c.save();
        c.imageSmoothingEnabled = false;
        c.drawImage(overlay,0,0,frame.world.width,frame.world.height);
        c.restore();
    }

    window.drawWorld = (frame,layer,selectedId) => {
        const canvas = document.getElementById("world");
        if (!canvas) return;
        const key = JSON.stringify(frame.world.map ?? null);
        if (background !== key || canvas.width !== frame.world.width * 2) {
            paintTerrain(frame.world, key);
            canvas.width = terrain.width;
            canvas.height = terrain.height;
            SwarmGrid.camera(canvas).reset();
        }
        const c = canvas.getContext("2d");
        c.save();
        c.translate(0,canvas.height);
        c.scale(1,-1);
        c.drawImage(terrain,0,0,canvas.width,canvas.height);
        c.scale(canvas.width/frame.world.width,canvas.height/frame.world.height);
        paintHeat(c,frame,layer);
        paintFood(c,frame.world);
        for (const ant of frame.ants) paintAnt(c,ant,frame.tick);
        const selected = frame.ants.find(a=>a.id===selectedId);
        if (selected) {
            c.strokeStyle="#0064cc";
            c.lineWidth=2;
            c.beginPath();
            c.arc(selected.position.x,selected.position.y,14,0,2*Math.PI);
            c.stroke();
        }
        c.restore();
        window.swarmDrawn?.();
    };
})();
