const { spawn } = require("node:child_process");
const { once } = require("node:events");
const path = require("node:path");
const { createInterface } = require("node:readline");
const { test: base, expect } = require("playwright/test");

// Own the server process directly. No shared database, fixed port or shell process tree.
const test = base.extend({
    serverURL: [async ({}, use) => {
        const server = spawn("dotnet", [
            `bin/${process.env.SWARM_BUILD || "Release"}/net10.0/ArtificialAnts.Server.dll`,
            "--environment", "Development",
            "--urls", "http://127.0.0.1:0",
            "--scenario", "../../experiments/hybrid.json",
            "--database", ":memory:"
        ], {
            cwd: path.resolve(__dirname, "../../tools/ArtificialAnts.Server"),
            windowsHide: true,
            stdio: ["ignore", "pipe", "inherit"]
        });
        const lines = createInterface({ input: server.stdout });
        const done = once(server, "close");
        let timer;
        try {
            const url = await new Promise((resolve, reject) => {
                timer = setTimeout(() => reject(new Error("O servidor não iniciou em 30 s.")), 30000);
                server.once("error", reject);
                server.once("exit", code => reject(new Error("O servidor encerrou com código " + code)));
                lines.on("line", line => {
                    const match = line.match(/Now listening on: (http:\/\/127\.0\.0\.1:\d+)/);
                    if (match) resolve(match[1]);
                });
            });
            clearTimeout(timer);
            await use(url);
        } finally {
            clearTimeout(timer);
            if (server.exitCode === null) server.kill();
            await done;
            lines.close();
        }
    }, { scope: "worker" }],
    baseURL: async ({ serverURL }, use) => use(serverURL)
});

module.exports = { test, expect };
