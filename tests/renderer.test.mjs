import test from "node:test";
import assert from "node:assert/strict";
import { ColonyRenderer } from "../tools/ArtificialAnts.Server/wwwroot/colonyRenderer.js";

test("500 ants share one draw and skipped frames preserve pending uploads", () => {
    const draws=[], uploads=[];
    const canvas={clientWidth:1100,clientHeight:650};
    const gl=new Proxy({
        canvas,
        getProgramParameter:()=>true,
        getShaderParameter:()=>true,
        drawArraysInstanced:(mode,start,size,count)=>draws.push(count),
        bufferSubData:(target,offset,data,start,length)=>uploads.push({data,length})
    },{get:(obj,key)=>obj[key] ?? (()=>({}))});
    canvas.getContext=()=>gl;
    globalThis.devicePixelRatio=1;
    const view=new ColonyRenderer(canvas);
    const world={width:960,height:560,obstacles:[],nest:{position:{x:480,y:280}},
        food:[{position:{x:200,y:180},quantity:60}]};
    const ants=Array.from({length:500},(_,i)=>({id:i+1,rotation:0,position:{x:i,y:20},carryingFood:i<10}));
    view.layers("none",false,false);
    for (const tick of [0,1]) view.update("first",{world,ants,tick});
    view.draw();
    assert.deepEqual(draws,[1,1,500,10]);
    assert.ok(uploads.some(u=>u.data===view.food.data));
    const n=uploads.length;
    view.draw();
    assert.equal(uploads.length,n);
    const moved=ants.slice();
    moved[10]={...ants[10],rotation:.5};
    view.update("first",{world,ants:moved,tick:2});
    view.draw();
    assert.equal(uploads.length,n+1);
    assert.equal(uploads.at(-1).length,1);
    view.zoom=4;
    view.draw();
    assert.equal(view.active,view.near);
    view.update("second",{world,ants:[],tick:0});
    view.draw();
    assert.equal(view.history.history.length,1);
    assert.equal(view.active.count,0);
});
