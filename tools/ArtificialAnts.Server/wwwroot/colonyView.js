// Bounded visual history. Never advances the scientific clock.
export class Observations {
    constructor(world) {
        this.width = world.width;
        this.height = world.height;
        this.columns = Math.ceil(world.width / 20);
        this.rows = Math.ceil(world.height / 20);
        this.visits = new Uint8Array(this.columns*this.rows);
        this.history = [];
    }

    add(frame) {
        const previous = this.history.at(-1);
        if (previous && frame.tick <= previous.tick) return false;
        for (const {position:p} of frame.ants) {
            const x = Math.min(this.columns-1, Math.floor(p.x/20));
            const y = Math.min(this.rows-1, Math.floor(p.y/20));
            this.visits[x+y*this.columns] = 1;
        }
        this.history.push({tick:frame.tick, positions:new Map(frame.ants.map(a=>[a.id,a.position]))});
        if (this.history.length > 9) this.history.shift();
        return true;
    }

    segments(emit) {
        for (let i=1;i<this.history.length;i++) {
            const prev = this.history[i-1].positions;
            for (const [id,p] of this.history[i].positions) {
                const q = prev.get(id);
                if (!q) continue;
                const dx = p.x-q.x, dy = p.y-q.y, length = Math.hypot(dx,dy);
                if (length>0 && length<=40)
                    emit(q.x,q.y,Math.atan2(dy,dx),length,i/this.history.length);
            }
        }
    }

    overlay(field, layer, area) {
        const cols = field?.columns ?? this.columns, rows = field?.rows ?? this.rows;
        const pixels = new Uint8Array(cols*rows*4);
        const bytes = field && layer!=="none" ? atob(field.heat) : "";
        const selected = ["food","nest","danger"].indexOf(layer);
        const colors = [[36,210,89],[154,77,235],[255,54,33]];
        for (let i=0;i<cols*rows;i++) {
            const x = Math.floor((i%cols+.5)*this.columns/cols);
            const y = Math.floor((Math.floor(i/cols)+.5)*this.rows/rows);
            if (area && this.visits[x+y*this.columns]) pixels.set([34,193,223,125],i*4);
            if (!bytes) continue;
            let channel = Math.max(0,selected);
            if (selected<0) for (let c=1;c<3;c++)
                if (bytes.charCodeAt(i*3+c)>bytes.charCodeAt(i*3+channel)) channel=c;
            const intensity = bytes.charCodeAt(i*3+channel);
            if (!intensity) continue;
            pixels.set(colors[channel],i*4);
            pixels[i*4+3] = Math.round(230*Math.sqrt(intensity/255));
        }
        return {cols,rows,pixels};
    }
}

export function cameraScale(world, width, height, yaw, pitch, zoom) {
    const c = Math.abs(Math.cos(yaw)), s = Math.abs(Math.sin(yaw));
    const span = world.width*c + world.height*s;
    const rise = (world.height*c + world.width*s)*Math.sin(pitch)+100*Math.cos(pitch);
    return zoom*Math.min(width*.9/span, height*.84/rise);
}
