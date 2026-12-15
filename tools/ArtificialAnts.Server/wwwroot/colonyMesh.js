// World x/y follow the simulation. Height is local to the renderer.
export class Mesh {
    vertices = [];

    triangle(a, b, c, color, motion = 0) {
        const u = b.map((v, i) => v - a[i]), v = c.map((n, i) => n - a[i]);
        const normal = [u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0]];
        const length = Math.hypot(...normal);
        if (!length) return;
        const rgb = [color >> 16, (color >> 8) & 255, color & 255].map(n => n / 255);
        const face = [...normal.map(n => n / length), ...rgb, motion];
        for (const p of [a,b,c]) this.vertices.push(...p, ...face);
    }

    quad(a,b,c,d,color,motion) {
        this.triangle(a,b,c,color,motion);
        this.triangle(c,d,a,color,motion);
    }

    box(x,y,z,w,h,d,color,ground = false) {
        const p = [[x,y,z],[x+w,y,z],[x+w,y+h,z],[x,y+h,z]];
        const top = p.map(([a,b]) => [a,b,z+d]);
        this.quad(...top,color,ground ? 2 : 0);
        for (let i=0; i<4; i++) {
            const j = (i+1)%4;
            this.quad(p[i],p[j],top[j],top[i],color);
        }
    }

    oval(x,y,z,rx,ry,rz,color,n=8,m=4,angle=0) {
        const cos = Math.cos(angle), sin = Math.sin(angle);
        const point = (i,j) => {
            const a = i*2*Math.PI/n, b = (j/m-.5)*Math.PI;
            const dx = rx*Math.cos(a)*Math.cos(b), dy = ry*Math.sin(a)*Math.cos(b);
            return [x+dx*cos-dy*sin,y+dy*cos+dx*sin,z+rz*Math.sin(b)];
        };
        for (let j=0;j<m;j++) for (let i=0;i<n;i++)
            this.quad(point(i,j),point(i+1,j),point(i+1,j+1),point(i,j+1),color);
    }

    limb(a,b,r,color,motion) {
        const angle = Math.atan2(b[1]-a[1],b[0]-a[0]);
        const ring = p => [0,1,2,3].map(i => {
            const radial = r*Math.cos(i*Math.PI/2);
            return [p[0]-radial*Math.sin(angle), p[1]+radial*Math.cos(angle), p[2]+r*Math.sin(i*Math.PI/2)];
        });
        const start = ring(a), end = ring(b);
        for (let i=0;i<4;i++) {
            const j = (i+1)%4;
            this.quad(start[i],start[j],end[j],end[i],color,motion);
        }
    }
}

export function antMesh(detail) {
    const a = new Mesh(), n = detail ? 10 : 5, m = detail ? 6 : 2;
    a.oval(.45,.65,.12,5.9,2.6,.05,0x94734b,8,2);
    a.oval(-3.2,0,2.25,2.85,1.96,1.94,0x321e1e,n,m);
    a.oval(.55,0,2.25,1.75,1.26,1.26,0x703323,n,m);
    a.oval(3.35,0,2.43,1.75,1.65,1.53,0x44221d,n,m);
    for (const side of [-1,1]) {
        for (let i=-1;i<=1;i++) {
            const knee = [.5+2.35*i,side*2.8,2.25], foot = [.5+4*i,side*4.4,.16];
            const phase = side*(i===0 ? -1 : 1);
            if (detail) {
                a.limb([.5+i,side*.6,2],knee,.25,0x45221c,phase);
                a.limb(knee,foot,.19,0x271a18,phase);
            } else a.triangle([i,0,2],[i+.9,0,2],foot,0x30201a,phase);
        }
        if (!detail) continue;
        a.oval(3.95,side*1.37,2.95,.45,.36,.43,0x160f10,6,4);
        a.limb([4,side*.8,3],[5.4,side*2.1,4],.14,0x291b18);
        a.limb([5.4,side*2.1,4],[7.2,side*2.8,3.6],.12,0x291b18);
        a.limb([4.2,side*.8,2],[5.7,side*.4,1.7],.22,0x331c18);
    }
    return a;
}

export function leafMesh() {
    const leaf = new Mesh();
    for (const s of [-1,1]) {
        leaf.quad([2,0,3],[4,s*2.5,6],[8,0,9],[5,0,5.7],s>0 ? 0x69ac20 : 0xa9d935);
    }
    return leaf;
}

export function terrainMesh(world) {
    const mesh = new Mesh(), {width:w,height:h} = world;
    const soil = {".":0xe5c488,g:0xb5c667,s:0xf4d18b,m:0xb47b4d,p:0xb6aea0,"#":0x807a68,"~":0x50bcca};
    mesh.box(0,0,-42,w,h,33,0x74472e);
    mesh.box(0,0,-14,w,h,10,0xb57d49);
    const rock = (x,y,r) => {
        mesh.oval(x+2,y+3,.16,r*1.04,r,.12,0x9e8159,10,2);
        mesh.oval(x,y,0,r,r*.96,r*.78,0x787d74,8,5,x);
        mesh.oval(x-r*.42,y-r*.2,r*.28,r*.54,r*.53,r*.61,0x969988,7,4,y);
        mesh.oval(x+r*.59,y+r*.29,r*.14,r*.43,r*.46,r*.45,0x616d62,6,4,x);
    };
    if (!world.map) mesh.box(0,0,-4,w,h,4,soil["."],true);
    else world.map.rows.forEach((row,j) => [...row].forEach((tile,i) => {
        // Map rows start at the north edge, as in MapDefinition.Center.
        const x = i*40, y = h-(j+1)*40;
        mesh.box(x,y,-4,40,40,tile==="~" ? 2 : 4,soil[tile],tile!=="~");
        if (tile==="#") rock(x+20,y+20,20);
        if (tile==="~") {
            mesh.oval(x+13,y+10,-1.8,7,.8,.1,0x9bebe2,6,2);
            mesh.oval(x+28,y+25,-1.8,9,1,.1,0x79d7d9,6,2);
        }
    }));
    for (const {center,radius} of world.obstacles) rock(center.x,center.y,radius);
    // Deterministic surface details, independent of the simulation's random streams.
    for (let i=1;i<w*h/1150;i++) {
        const x = 6 + (i*293.71)%(w-12), y = 6 + (i*i*79.29)%(h-12);
        const tile = world.map?.rows[Math.floor((h-y)/40)][Math.floor(x/40)] ?? ".";
        if ("~#".includes(tile)) continue;
        if (tile==="g" || i%9===0) {
            for (let k=-1;k<=1;k++)
                mesh.triangle([x-1.7,y+k,0],[x+1.7,y+k,0],[x+k*6,y+2,8+(i%5)],k ? 0x799a41 : 0xa3bc43);
        } else mesh.oval(x,y,0,1+i%4,1+i%3,1+i%2,i%2 ? 0xc39e65 : 0xf8da9d,5,2);
    }
    const nests=world.secondNest ? [world.nest,world.secondNest] : [world.nest];
    for (const nest of nests) {
        const bands=!world.secondNest ? [0xb46432,0xd48441,0xe59f55]
            : nest===world.nest ? [0x932033,0xd5353f,0xff6546] : [0x123787,0x255ac6,0x42aafa];
        const {x,y} = nest.position, r = world.map ? 17 : 36;
        for (let i=0;i<3;i++)
            mesh.oval(x,y,i*r*.12,r*(1-i*.16),r*(1-i*.16),r*.26,bands[i],16,4);
        mesh.oval(x,y,r*.485,r*.37,r*.37,1.5,0x462718,16,4);
        for (let i=0;i<18;i++) {
            const t=i*Math.PI/9;
            mesh.oval(x+Math.cos(t)*r*.49,y+Math.sin(t)*r*.49,r*.42,r*.12,r*.12,r*.1,0xf1b665,6,3);
        }
    }
    return mesh;
}

export function foodMesh() {
    const mesh = new Mesh();
    for (let i=0;i<8;i++) {
        const t = i*Math.PI/4;
        mesh.oval(10*Math.cos(t),10*Math.sin(t),2.5,9,4,3,i%2 ? 0x449140 : 0x7caf26,7,4,t);
        mesh.oval(7*Math.cos(t),7*Math.sin(t),8+i%3,5,5,5,i%2 ? 0xc8db3b : 0x92c737,8,5);
    }
    mesh.oval(0,0,15,6,6,6,0xe1eb4b,8,5);
    return mesh;
}
