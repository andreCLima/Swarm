const { test, expect } = require("./server.cjs");

test("o servidor fornece 500 formigas e o quadro inicial da mesma execução", async ({ request }) => {
    const live = await request.get("/api/frame");
    expect(live.ok()).toBeTruthy();
    const { frame, runId, hybrid } = await live.json();
    expect(hybrid).toBe(true);
    expect(frame.ants).toHaveLength(500);
    const saved = await request.get("/api/runs/" + runId + "/frame/0");
    expect(saved.ok()).toBeTruthy();
    const initial = await saved.json();
    expect(initial.tick).toBe(0);
    expect(initial.ants).toHaveLength(500);
    expect(initial.world.width).toBe(frame.world.width);
});
