window.SwarmGrid = (() => {
    const colors = { ".":"#eee2bf", g:"#bfce88", s:"#efc781", m:"#b8835d",
        p:"#c0bdb1", "#":"#53615d", "~":"#71bac9" };

    function paint(ctx, map, grid) {
        map.rows.forEach((row, y) => [...row].forEach((tile, x) => {
            ctx.save();
            ctx.translate(x * 40, y * 40);
            ctx.fillStyle = colors[tile];
            ctx.fillRect(0,0,40,40);
            ctx.strokeStyle = "#18372f42";
            ctx.lineWidth = 1.6;
            if (tile === "#") {
                ctx.fillStyle = "#707d72";
                ctx.beginPath();
                ctx.roundRect(2,2,36,32,5);
                ctx.fill();
                ctx.fillStyle = "#869283";
                ctx.fillRect(7,5,26,3);
            } else if (tile === "~") {
                ctx.strokeStyle = "#cbf3f5aa";
                ctx.beginPath();
                ctx.moveTo(4,14); ctx.quadraticCurveTo(11,8,18,14);
                ctx.quadraticCurveTo(25,20,32,14);
                ctx.moveTo(13,27); ctx.quadraticCurveTo(19,23,26,27); ctx.stroke();
            } else if (tile === "g") {
                ctx.stroke(new Path2D("M12 9L17 20L19 6M17 20L24 12M28 25L31 32L35 24"));
            } else if (tile !== ".") {
                ctx.fillStyle = "#44332430";
                for(let n=0;n<6;n++) ctx.fillRect(4+n*5,5+(n*13+x*5+y*3)%30,tile==="s"?2:6,2);
            }
            if (grid) {
                ctx.lineWidth=1; ctx.strokeStyle="#23392122"; ctx.strokeRect(.5,.5,39,39);
            }
            ctx.restore();
        }));
    }

    function camera(canvas, canPan = () => true) {
        if (canvas.camera) return canvas.camera;
        const box = canvas.parentElement;
        let zoom=1, x=0, y=0, drag;
        const label = document.querySelector('[data-zoom="reset"]');
        function sync() {
            const maxX=canvas.clientWidth*(zoom-1)/2, maxY=canvas.clientHeight*(zoom-1)/2;
            x=Math.min(maxX,Math.max(-maxX,x)); y=Math.min(maxY,Math.max(-maxY,y));
            canvas.style.transform="translate("+x+"px,"+y+"px) scale("+zoom+")";
            label.textContent=Math.round(zoom*100)+"%";
        }
        function adjust(factor) {
            const next=Math.max(1,Math.min(6,zoom*factor));
            x*=next/zoom; y*=next/zoom; zoom=next; sync();
        }
        const reset=()=>adjust(0);
        label.onclick=reset;
        document.querySelector('[data-zoom="in"]').onclick=()=>adjust(1.25);
        document.querySelector('[data-zoom="out"]').onclick=()=>adjust(.8);
        box.addEventListener("wheel",e=>{
            if (!e.ctrlKey && !e.shiftKey) return;
            e.preventDefault(); adjust(e.deltaY<0?1.25:.8);
        },{passive:false});
        canvas.addEventListener("pointerdown", e=>{
            if (!canPan(e)) return;
            drag=[e.clientX-x,e.clientY-y]; canvas.setPointerCapture(e.pointerId);
        });
        canvas.addEventListener("pointermove",e=>{
            if (!drag) return;
            x=e.clientX-drag[0];y=e.clientY-drag[1];sync();
        });
        canvas.addEventListener("lostpointercapture",()=>drag=null);
        window.addEventListener("resize",sync);
        return canvas.camera={reset};
    }
    return {paint, camera, colors};
})();
