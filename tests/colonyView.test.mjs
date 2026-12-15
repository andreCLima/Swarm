import test from "node:test";
import assert from "node:assert/strict";
import { Observations, cameraScale } from "../tools/ArtificialAnts.Server/wwwroot/colonyView.js";
import { terrainMesh, antMesh, foodMesh, leafMesh } from "../tools/ArtificialAnts.Server/wwwroot/colonyMesh.js";

const world = {width:960,height:560,obstacles:[],nest:{position:{x:480,y:280}}};
const ant = (id,x,y) => ({id,position:{x,y}});

test("history is bounded and never connects different ants or long gaps", () => {
    const history = new Observations(world);
    for (let tick=0;tick<20;tick++)
        history.add({tick,ants:[ant(1,tick,0),ant(tick+2,1,0),ant(100,100*(tick%2),0)]});
    assert.equal(history.add({tick:19,ants:[]}),false);
    assert.equal(history.history.length,9);
    const paths=[];
    history.segments((x,y,a,d)=>paths.push([x,y,a,d]));
    assert.equal(paths.length,8);
    assert.deepEqual(paths[0],[11,0,0,1]);
});

test("heat uses the strongest channel or the explicit selection", () => {
    const history = new Observations(world);
    const field = {columns:1,rows:1,heat:btoa(String.fromCharCode(0,255,25))};
    assert.deepEqual([...history.overlay(field,"all",false).pixels],[154,77,235,230]);
    assert.deepEqual([...history.overlay(field,"food",false).pixels],[0,0,0,0]);
    assert.deepEqual([...history.overlay(field,"danger",false).pixels],[255,54,33,72]);
});

test("observations include border positions and do not mutate the source frame", () => {
    const history = new Observations(world);
    const frame = {tick:0,ants:[ant(1,0,0),ant(2,960,560)]};
    const original = structuredClone(frame);
    history.add(frame);
    const {pixels} = history.overlay(null,"none",true);
    assert.equal(pixels.at(-1),125);
    assert.equal(pixels[3],125);
    assert.equal(pixels[7],0);
    assert.deepEqual(frame,original);
});

test("initial camera fits landscape and portrait at any yaw", () => {
    for (const [w,h] of [[320,620],[1200,500]]) for (let yaw=0;yaw<6.3;yaw+=.2) {
        const scale=cameraScale(world,w,h,yaw,.92,1);
        assert.ok(scale>0);
        const span=world.width*Math.abs(Math.cos(yaw))+world.height*Math.abs(Math.sin(yaw));
        assert.ok(span*scale<w);
    }
});

test("all terrain symbols and both ant models yield complete finite triangles", () => {
    const small = antMesh(false), detailed = antMesh(true);
    assert.ok(detailed.vertices.length>small.vertices.length);
    for (const mesh of [small,detailed,foodMesh(),leafMesh(),terrainMesh(world),
        terrainMesh({...world,map:{rows:Array(14).fill(".gsmp#~.".repeat(3))}})]) {
        assert.equal(mesh.vertices.length%30,0);
        assert.ok(mesh.vertices.length>0 && mesh.vertices.every(Number.isFinite));
    }
});
