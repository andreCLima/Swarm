import { Mesh, antMesh, terrainMesh, leafMesh, foodMesh } from "./colonyMesh.js";
import { Observations, cameraScale } from "./colonyView.js";

const vertex = `#version 300 es
layout(location=0) in vec3 point;
layout(location=1) in vec3 normal;
layout(location=2) in vec3 pigment;
layout(location=3) in float motion;
layout(location=4) in vec4 instance;
layout(location=5) in vec2 extra;
uniform vec2 size;
uniform vec2 viewScale;
uniform vec2 shift;
uniform vec2 angle;
uniform vec3 nest;
uniform vec2 otherNest;
uniform int mode;
out vec3 color;
out vec2 uv;
flat out float floorTile;
mat2 turn(float a) {
    return mat2(cos(a),sin(a),-sin(a),cos(a));
}
void main() {
    vec3 p=point;
    mat2 rotation=turn(instance.z);
    if (mode==1 && abs(motion)==1.0) {
        float swing=motion*sin(extra.x)*min(1.0,abs(p.y)*.24);
        p.x+=swing;
        p.z+=max(0.0,swing)*.8;
    }
    if (mode==2) p.x*=instance.w;
    else p*=instance.w;
    p.xy=rotation*p.xy+instance.xy;
    if (mode==1) {
        float r=min(distance(instance.xy,nest.xy),distance(instance.xy,otherNest))/nest.z;
        p.z+=nest.z*.51*(1.0-smoothstep(.25,1.05,r));
    }
    uv=p.xy/size;
    floorTile=motion==2.0 ? 1.0 : 0.0;
    // World Y points north. The camera's depth axis points towards the viewer.
    vec2 plane=turn(angle.x)*((p.xy-size*.5)*vec2(1.,-1.));
    float vertical=p.z*cos(angle.y)-plane.y*sin(angle.y);
    float depth=plane.y*cos(angle.y)+p.z*sin(angle.y);
    gl_Position=vec4(vec2(plane.x,vertical)*viewScale+shift,-depth/4096.0,1.);
    vec3 n=vec3(rotation*normal.xy,normal.z);
    float light=.68+.44*max(0.,dot(n,normalize(vec3(-.5,-.55,.84))))+.06*n.z;
    color=pigment*light;
    if(mode==1 && extra.y!=0.) {
        vec3 team=extra.y<0. ? vec3(.86,.055,.07) : vec3(.025,.24,.86);
        color=team*light*(.65+pigment.r);
    }
    if(mode==2) color=mix(vec3(.75,.62,.39),pigment,extra.x);
}`;
const fragment = `#version 300 es
precision highp float;
in vec3 color;
in vec2 uv;
flat in float floorTile;
uniform sampler2D overlay;
out vec4 pixel;
void main() {
    vec3 base=color;
    if (floorTile>.5) {
        vec4 heat=texture(overlay,uv);
        float grain=fract(sin(dot(floor(uv*920.),vec2(12.9898,78.233)))*43758.5453);
        base=mix(base*(.96+.065*grain),heat.rgb,heat.a);
    }
    pixel=vec4(base,1.);
}`;

function programFor(gl) {
    const program = gl.createProgram();
    for (const [type,source] of [[gl.VERTEX_SHADER,vertex],[gl.FRAGMENT_SHADER,fragment]]) {
        const shader = gl.createShader(type);
        gl.shaderSource(shader,source);
        gl.compileShader(shader);
        if (!gl.getShaderParameter(shader,gl.COMPILE_STATUS)) throw Error(gl.getShaderInfoLog(shader));
        gl.attachShader(program,shader);
        gl.deleteShader(shader);
    }
    gl.linkProgram(program);
    if (!gl.getProgramParameter(program,gl.LINK_STATUS)) throw Error(gl.getProgramInfoLog(program));
    return program;
}

// Reuse GPU buffers between frames. Upload only the interval containing changed records.
class Batch {
    constructor(gl,mesh) {
        this.gl=gl;
        this.vao=gl.createVertexArray();
        gl.bindVertexArray(this.vao);
        this.geometry=gl.createBuffer();
        this.replace(mesh);
        for (let i=0;i<4;i++) {
            gl.enableVertexAttribArray(i);
            gl.vertexAttribPointer(i,i===3 ? 1 : 3,gl.FLOAT,false,40,i*12);
        }
        this.buffer=gl.createBuffer();
        gl.bindBuffer(gl.ARRAY_BUFFER,this.buffer);
        for (let i=4;i<=5;i++) {
            gl.enableVertexAttribArray(i);
            gl.vertexAttribPointer(i,i===4 ? 4 : 2,gl.FLOAT,false,24,(i-4)*16);
            gl.vertexAttribDivisor(i,1);
        }
        this.data=new Float32Array(0);
        this.begin(1);
    }

    replace(mesh) {
        const gl=this.gl;
        gl.bindBuffer(gl.ARRAY_BUFFER,this.geometry);
        gl.bufferData(gl.ARRAY_BUFFER,new Float32Array(mesh.vertices),gl.STATIC_DRAW);
        this.vertices=mesh.vertices.length/10;
    }

    begin(count) {
        if (count*6>this.data.length) {
            this.data=new Float32Array(6*2**Math.ceil(Math.log2(count)));
            this.data.fill(NaN);
            const gl=this.gl;
            gl.bindBuffer(gl.ARRAY_BUFFER,this.buffer);
            gl.bufferData(gl.ARRAY_BUFFER,this.data.byteLength,gl.DYNAMIC_DRAW);
        }
        this.count=0;
        // A second sample can arrive before the pending animation frame.
        this.first ??= Infinity;
        this.last ??= 0;
    }

    add(x,y,rotation,scale,phase=0,team=0) {
        const offset=this.count++*6;
        this.set(offset,x);
        this.set(offset+1,y);
        this.set(offset+2,rotation);
        this.set(offset+3,scale);
        this.set(offset+4,phase);
        this.set(offset+5,team);
    }

    set(i,value) {
        const next=Math.fround(value);
        if (this.data[i]===next) return;
        this.data[i]=next;
        this.first=Math.min(this.first,i);
        this.last=Math.max(this.last,i+1);
    }

    draw() {
        if (!this.count) return;
        const gl=this.gl;
        gl.bindVertexArray(this.vao);
        if (this.last>this.first) {
            gl.bindBuffer(gl.ARRAY_BUFFER,this.buffer);
            gl.bufferSubData(gl.ARRAY_BUFFER,this.first*4,this.data,this.first,this.last-this.first);
            this.first=Infinity;
            this.last=0;
        }
        gl.drawArraysInstanced(gl.TRIANGLES,0,this.vertices,this.count);
    }
}

export class ColonyRenderer {
    constructor(canvas) {
        const gl=canvas.getContext("webgl2",{antialias:true,alpha:true});
        if (!gl) throw Error("WebGL 2 indisponível. Ative a aceleração gráfica ou use o monitor 2D.");
        this.gl=gl;
        const program=programFor(gl);
        gl.useProgram(program);
        this.u=Object.fromEntries(["size","viewScale","shift","angle","nest","otherNest","mode"].map(k=>[k,gl.getUniformLocation(program,k)]));
        gl.enable(gl.DEPTH_TEST);
        gl.bindTexture(gl.TEXTURE_2D,gl.createTexture());
        for (const p of [gl.TEXTURE_MIN_FILTER,gl.TEXTURE_MAG_FILTER])
            gl.texParameteri(gl.TEXTURE_2D,p,gl.NEAREST);
        this.terrain=new Batch(gl,new Mesh());
        this.near=new Batch(gl,antMesh(true));
        this.far=new Batch(gl,antMesh(false));
        this.leaves=new Batch(gl,leafMesh());
        this.food=new Batch(gl,foodMesh());
        const path=new Mesh();
        path.quad([0,-.72,.32],[1,-.72,.32],[1,.72,.32],[0,.72,.32],0x117f74);
        this.paths=new Batch(gl,path);
        this.reset();
    }

    reset() {
        this.yaw=-.21;
        this.pitch=.92;
        this.zoom=1;
        this.x=0;
        this.y=0;
    }

    update(run,frame) {
        if (run!==this.run || !this.frame || frame.tick<this.frame.tick) {
            this.run=run;
            this.history=new Observations(frame.world);
            this.terrain.replace(terrainMesh(frame.world));
            this.terrain.begin(1);
            this.terrain.add(0,0,0,1);
            this.reset();
        }
        if (!this.history.add(frame)) return;
        this.frame=frame;
        this.food.begin(frame.world.food.length);
        for (const f of frame.world.food) if (f.quantity>0)
            this.food.add(f.position.x,f.position.y,0,.5+Math.min(1,Math.sqrt(f.quantity/100))*.65);
        this.dirty=true;
        this.layersDirty=true;
    }

    layers(layer,paths,area) {
        this.layer=layer;
        this.showPaths=paths;
        this.area=area;
        this.layersDirty=true;
    }

    draw() {
        if (!this.frame) return;
        const gl=this.gl, canvas=gl.canvas, u=this.u;
        const {world,ants,pheromones,tick}=this.frame;
        const width=canvas.clientWidth, height=canvas.clientHeight;
        if (!width || !height) return;
        const ratio=Math.min(devicePixelRatio,2);
        if (canvas.width!==Math.round(width*ratio) || canvas.height!==Math.round(height*ratio)) {
            canvas.width=Math.round(width*ratio);
            canvas.height=Math.round(height*ratio);
            gl.viewport(0,0,canvas.width,canvas.height);
        }
        const scale=cameraScale(world,width,height,this.yaw,this.pitch,this.zoom);
        const batch=scale>=1.65 ? this.near : this.far;
        if (this.dirty || this.active!==batch) {
            this.active=batch;
            batch.begin(ants.length);
            this.leaves.begin(ants.length);
            const previous=this.history.history.at(-2)?.positions;
            for (const a of ants) {
                const {x,y}=a.position, size=a.stage===0 ? .64 : 1;
                const old=previous?.get(a.id);
                const moving=old && (old.x!==x || old.y!==y);
                batch.add(x,y,a.rotation,size,moving ? tick*1.7+a.id : 0,a.team);
                if (a.carryingFood) this.leaves.add(x,y,a.rotation,size);
            }
            this.dirty=false;
        }
        if (this.layersDirty) {
            const {cols,rows,pixels}=this.history.overlay(pheromones,this.layer,this.area);
            gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,cols,rows,0,gl.RGBA,gl.UNSIGNED_BYTE,pixels);
            if (this.showPaths) {
                this.paths.begin(this.history.history.reduce((sum,f)=>sum+f.positions.size,0));
                this.history.segments((x,y,a,d,t)=>this.paths.add(x,y,a,d,t));
            }
            this.layersDirty=false;
        }
        gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
        gl.uniform2f(u.size,world.width,world.height);
        gl.uniform2f(u.viewScale,2*scale/width,2*scale/height);
        gl.uniform2f(u.shift,2*this.x/width,-2*this.y/height);
        gl.uniform2f(u.angle,this.yaw,this.pitch);
        const other=world.secondNest ?? world.nest;
        gl.uniform2f(u.otherNest,other.position.x,other.position.y);
        gl.uniform3f(u.nest,world.nest.position.x,world.nest.position.y,world.map ? 17 : 36);
        gl.uniform1i(u.mode,0);
        this.terrain.draw();
        this.food.draw();
        gl.uniform1i(u.mode,1);
        batch.draw();
        this.leaves.draw();
        if (this.showPaths) {
            gl.uniform1i(u.mode,2);
            this.paths.draw();
        }
    }
}
