const { defineConfig, chromium } = require("playwright/test");
const { existsSync, mkdirSync } = require("node:fs");
const { join } = require("node:path");

const windows = process.platform === "win32";
// Keep the temporary browser profile in a writable directory on Windows.
if (windows) {
    const temp = join(__dirname, ".local", "browser-temp");
    mkdirSync(temp, { recursive: true });
    process.env.TEMP = process.env.TMP = temp;
}
const channel = process.env.SWARM_BROWSER ||
    (windows && !existsSync(chromium.executablePath()) ? "msedge" : "chromium");

module.exports = defineConfig({
    testDir: "./tests/e2e",
    workers: 1,
    timeout: 60000,
    expect: { timeout: 10000 },
    reporter: "list",
    use: {
        navigationTimeout: 35000,
        actionTimeout: 12000,
        channel,
        viewport: { width: 1280, height: 900 },
        screenshot: "only-on-failure",
        trace: "retain-on-failure",
        launchOptions: {
            ignoreDefaultArgs: windows ? ["--no-startup-window"] : [],
            args: windows
                ? ["--enable-unsafe-swiftshader", "--disable-gpu", "--disable-gpu-compositing", "--in-process-gpu", "--no-proxy-server"]
                : ["--enable-unsafe-swiftshader"]
        }
    }
});
