const { test, expect } = require("./server.cjs");

test.beforeEach(async ({ page }) => {
    page.on("pageerror", error => { throw error; });
});

test("o monitor desenha em 2D, pausa e avança um tick", async ({ page }, info) => {
    await page.goto("/");
    const world = page.locator("#world");
    await expect(world).toBeVisible();
    await expect.poll(() => world.evaluate(canvas =>
        canvas.getContext("2d").getImageData(50, 50, 1, 1).data[3])).toBeGreaterThan(0);
    await page.getByRole("button", { name: /Pausar/ }).click();
    const step = page.getByRole("button", { name: "+1 tick" });
    await expect(step).toBeEnabled();
    try {
        const tick = page.locator(".row").filter({ has: page.getByText("Tick", { exact: true }) }).locator("b");
        const before = Number(await tick.innerText());
        await step.click();
        await expect(tick).toHaveText(String(before + 1));
        await page.screenshot({ path: info.outputPath("monitor.png"), fullPage: true });
    } finally {
        await page.getByRole("button", { name: /Continuar/ }).click();
    }
});

test("a vista 3D renderiza a colônia e responde à câmera e às camadas", async ({ page }, info) => {
    await page.goto("/");
    await page.getByRole("link", { name: "Vista 3D" }).click();
    await expect(page.locator("#count")).toHaveText("500");
    await expect(page.locator("#error")).toBeHidden();
    const scene = page.locator("#scene");
    const first = Number(await page.locator("#tick").innerText());
    await expect.poll(async () => Number(await page.locator("#tick").innerText())).toBeGreaterThan(first);
    await page.locator("#freeze").click();
    const frozen = await page.locator("#tick").innerText();
    await page.screenshot({ path: info.outputPath("colonia.png") });
    const original = await scene.screenshot();
    await page.locator("#plus").click();
    await expect(page.locator("#zoom")).toHaveText("130%");
    await page.locator("#layer").selectOption("all");
    await page.locator("#paths").check();
    await page.locator("#area").check();
    await scene.press("ArrowRight");
    await expect.poll(async () => (await scene.screenshot()).equals(original)).toBe(false);
    await expect(page.locator("#tick")).toHaveText(frozen);
    expect(await scene.evaluate(canvas => canvas.getContext("webgl2").getError())).toBe(0);
    await page.screenshot({ path: info.outputPath("camadas.png") });
    await page.locator("#reset").click();
    await expect(page.locator("#zoom")).toHaveText("100%");
    await page.locator("#freeze").click();
    await expect.poll(async () => Number(await page.locator("#tick").innerText())).toBeGreaterThan(Number(frozen));
});

test("o histórico abre o tick salvo em 3D", async ({ page }, info) => {
    await page.goto("/history.html");
    const link = page.getByRole("link", { name: "Ver em 3D" });
    await expect(link).toBeVisible();
    const url = new URL(await link.getAttribute("href"), page.url());
    await link.click();
    await expect(page.locator("#tick")).toHaveText(url.searchParams.get("tick"));
    await expect(page.locator("#status")).toContainText("Quadro salvo");
    await expect(page.locator("#freeze")).toBeHidden();
    await expect(page.locator("#paths")).toBeDisabled();
    await page.screenshot({ path: info.outputPath("historico.png") });
});
