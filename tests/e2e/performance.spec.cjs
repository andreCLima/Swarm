const { test, expect } = require("./server.cjs");

test("o monitor mede o motor e a vista 3D conta quadros desenhados", async ({ page, request }) => {
    await page.goto("/");
    await expect(page.getByText("Desempenho ao vivo")).toBeVisible();
    await expect(page.locator("#render-rate")).toHaveText(/^[1-9]\d*\.\d FPS$/);
    await expect(page.locator(".readings")).toContainText("GPU do sistema");
    const sample = await (await request.get("/api/performance")).json();
    expect(sample.ticksPerSecond).toBeGreaterThan(0);
    expect(sample.simulationMs).toBeGreaterThan(0);
    expect(sample.workingSetMiB).toBeGreaterThan(0);
    expect(sample.cpuPercent).toBeGreaterThanOrEqual(0);
    await page.getByRole("link", {name:"Vista 3D"}).click();
    await expect(page.locator("#render-rate")).toHaveText(/^[1-9]\d*\.\d FPS$/);
    await page.locator("#freeze").click();
    await expect(page.locator("#render-rate")).toHaveText("0.0 FPS");
});

test("o painel apresenta curvas e distribuições genéticas", async ({ page, request }, info) => {
    const response = await request.post("/api/lab/", {headers:{"X-Swarm-Lab":"1"},
        data:{name:"Genética", scenarios:["exp-005"], seeds:["123456"], maps:["classic"], ticks:60}});
    expect(response.status()).toBe(202);
    const id = (await response.json()).id;
    await expect.poll(async () => (await (await request.get("/api/lab/"+id)).json()).status).toBe("finished");
    await page.goto("/dashboard");
    await expect(page.locator(".gene-hist").first()).toBeVisible();
    // Blazor draws the first frame only after the interactive circuit is ready.
    await expect(page.locator("#world")).toHaveAttribute("width", /[1-9]\d+/);
    await page.getByLabel("Indicador",{exact:true}).selectOption("GeneticDiversity");
    await expect(page.locator(".plot svg")).toHaveAttribute("aria-label","Diversidade genética");
    await expect(page.locator(".plot polyline").first()).toHaveAttribute("points", /\d,\d.* /);
    await expect(page.getByRole("cell", {name:"G0", exact:true})).toBeVisible({timeout:3000});
    await page.getByLabel("Formiga",{exact:true}).selectOption("1");
    await expect(page.getByRole("heading",{name:/Formiga #1 · G0$/})).toBeVisible();
    await page.screenshot({path:info.outputPath("genetica.png"),fullPage:true});
});
