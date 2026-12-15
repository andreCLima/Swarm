const { test, expect } = require("./server.cjs");

test("a vista de topo mantém a primeira linha ao norte e a fonte ao sul", async ({ page }) => {
    const world = {
        width: 320, height: 240, obstacles: [], nest: { position: { x: 260, y: 180 } },
        map: { name: "Margem norte", rows: ["~~~~~~~~", ...Array(5).fill("........")] },
        food: [{ id: 1, quantity: 100, position: { x: 60, y: 60 } }]
    };
    await page.route("**/api/frame", route => route.fulfill({ json: {
        runId: "orientation", frame: { tick: 1, ants: [], totals: { delivered: 0 }, world }
    }}));
    await page.goto("/viewer3d.html");
    await expect(page.locator("#tick")).toHaveText("1");
    const colors = await page.evaluate(async () => {
        const canvas = document.querySelector("#scene");
        const gl = canvas.getContext("webgl2");
        document.querySelector("#top").click();
        // Read in the same animation frame, before the browser clears the drawing buffer.
        return new Promise(resolve => requestAnimationFrame(() => {
            const scale = Math.min(canvas.width * .9 / 320, canvas.height * .84 / 240);
            function sample(x, y) {
                const rgba = new Uint8Array(4);
                gl.readPixels(Math.floor(canvas.width/2 + (x-160)*scale),
                    Math.floor(canvas.height/2 + (y-120)*scale), 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, rgba);
                return [...rgba];
            }
            resolve({ water: sample(140,220), food: sample(60,60), sand: sample(60,180) });
        }));
    });
    expect(colors.water[2]).toBeGreaterThan(colors.water[0]);
    expect(colors.food[1]).toBeGreaterThan(colors.food[0]);
    expect(colors.sand[0]).toBeGreaterThan(colors.sand[1]);
});
