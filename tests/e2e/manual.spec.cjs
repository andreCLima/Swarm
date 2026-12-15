const { test, expect } = require("./server.cjs");

test("o manual abre em outra aba com imagens e PDF", async ({ page, request }) => {
    await page.goto("/");
    const [guide] = await Promise.all([
        page.waitForEvent("popup"),
        page.getByRole("link", { name: "Manual", exact: true }).click()
    ]);
    await guide.setViewportSize({ width: 360, height: 740 });
    await guide.waitForLoadState("load");
    await expect(guide.locator("section")).toHaveCount(7);
    expect(await guide.evaluate(() => document.body.scrollWidth <= innerWidth &&
        Array.from(document.images).every(image => image.naturalWidth > 0))).toBe(true);
    await guide.getByRole("link", { name: "5. Experimentos" }).click();
    await expect(guide.locator("#experimentos h2")).toBeInViewport();
    const href = await guide.getByRole("link", { name: "Baixar PDF" }).getAttribute("href");
    const pdf = await request.get(new URL(href, guide.url()).href);
    expect(pdf.headers()["content-type"]).toContain("application/pdf");
    expect((await pdf.body()).subarray(0, 5).toString()).toBe("%PDF-");
});
