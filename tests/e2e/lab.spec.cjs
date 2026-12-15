const { test, expect } = require("./server.cjs");

test("o laboratório compara sementes sem trocar a execução do monitor", async ({ page, request }, info) => {
    const before = await (await request.get("/api/frame")).json();
    await page.goto("/");
    await page.getByRole("link", { name: "Experimentos" }).click();
    await page.locator("#name").fill("Teste de coleta");
    await page.locator("#ticks").fill("35");
    await page.locator("#seeds").fill("42, 43");
    await expect(page.locator("#estimate")).toContainText("4 execuções");
    await page.locator("#start").click();
    await expect(page.locator("#status")).toHaveText("Concluído", {timeout:20000});
    await expect(page.locator("#rows tr")).toHaveCount(4);
    await expect(page.locator(".bar")).toHaveCount(2);
    await page.locator("#metric").selectOption("area");
    await page.screenshot({path:info.outputPath("laboratorio.png"), fullPage:true});
    const url = await page.locator("#json").getAttribute("href");
    const report = await (await request.get(url)).json();
    expect(report.results.map(r=>r.seed)).toEqual(["42","42","43","43"]);
    expect(report.summary[0].count).toBe(2);
    for (const format of ["md","csv"]) {
        const response = await request.get(await page.locator("#"+format).getAttribute("href"));
        expect(await response.text()).toContain(report.results[0].runId);
    }
    await page.reload();
    await expect(page.locator("#done")).toHaveText("4 de 4 concluídas");
    await page.locator("#copy").click();
    await expect(page.locator("#ticks")).toHaveValue("35");
    expect((await (await request.get("/api/frame")).json()).runId).toBe(before.runId);
});

test("o laboratório valida as requisições, bloqueia concorrência e aceita cancelamento", async ({ request }) => {
    const data = {name:"Controle", ticks:10000, scenarios:["hybrid"], maps:["classic"], seeds:["12"]};
    const headers = {"X-Swarm-Lab":"1"};
    expect((await request.post("/api/lab/", {data})).status()).toBe(400);
    const started = await request.post("/api/lab/", {headers,data});
    expect(started.status()).toBe(202);
    const url = "/api/lab/"+(await started.json()).id;
    expect((await request.post("/api/lab/", {headers,data})).status()).toBe(409);
    expect((await request.post(url+"/cancel", {headers})).ok()).toBeTruthy();
    await expect.poll(async () => (await (await request.get(url)).json()).status).toBe("cancelled");
});
