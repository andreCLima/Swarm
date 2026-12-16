// Grava a disputa da arena e gera a animação do README (docs/demo-arena.gif).
//
// Pré-requisitos: compilação em Release, `npm install` e ffmpeg no PATH.
//   dotnet build ArtificialAnts.sln -c Release
//   npm run demo:record                   (3D, saída em artifacts/demo)
//   npm run demo:record -- --view 2d --width 720
//
// O servidor sobe em porta dinâmica com SQLite em memória e não afeta outro servidor aberto.
const { spawn, spawnSync } = require("node:child_process");
const { createInterface } = require("node:readline");
const fs = require("node:fs");
const path = require("node:path");
const { parseArgs } = require("node:util");
const { chromium } = require("playwright");

const repo = path.resolve(__dirname, "../..");
const { values: opt } = parseArgs({
    options: {
        view: { type: "string", default: "3d" },          // 3d ou 2d
        terrain: { type: "string", default: "passages" }, // passages ou plain
        red: { type: "string", default: "Regras" },
        blue: { type: "string", default: "Híbrido" },
        seed: { type: "string", default: "123456" },
        ticks: { type: "string", default: "500" },
        speed: { type: "string", default: "5" },          // velocidade da arena: 1, 5 ou 20
        trails: { type: "string", default: "red" },       // red, blue ou vazio
        fast: { type: "string", default: "1.8" },         // aceleração aplicada ao vídeo
        fps: { type: "string", default: "8" },
        width: { type: "string", default: "600" },
        colors: { type: "string", default: "96" },
        out: { type: "string", default: path.join(repo, "artifacts", "demo") }
    }
});
if (!["2d", "3d"].includes(opt.view)) throw new Error("--view deve ser 2d ou 3d.");
const out = path.resolve(opt.out);
fs.mkdirSync(out, { recursive: true });

function startServer() {
    const serverDir = path.join(repo, "tools", "ArtificialAnts.Server");
    const dll = path.join(serverDir, "bin", "Release", "net10.0", "ArtificialAnts.Server.dll");
    if (!fs.existsSync(dll)) throw new Error("Compile antes: dotnet build ArtificialAnts.sln -c Release");
    const server = spawn("dotnet", [dll,
        "--environment", "Development", "--urls", "http://127.0.0.1:0",
        "--scenario", "../../experiments/hybrid.json", "--database", ":memory:"
    ], { cwd: serverDir, windowsHide: true, stdio: ["ignore", "pipe", "inherit"] });
    const url = new Promise((resolve, reject) => {
        const timer = setTimeout(() => reject(new Error("O servidor não iniciou em 30 s.")), 30000);
        server.once("exit", code => reject(new Error("O servidor encerrou com código " + code)));
        createInterface({ input: server.stdout }).on("line", line => {
            const match = line.match(/Now listening on: (http:\/\/127\.0\.0\.1:\d+)/);
            if (match) { clearTimeout(timer); resolve(match[1]); }
        });
    });
    return { server, url };
}

async function selectByText(page, selector, text) {
    const options = await page.locator(selector + " option").evaluateAll(
        list => list.map(o => ({ value: o.value, text: o.textContent })));
    const option = options.find(o => o.text.includes(text));
    if (!option) throw new Error(`Opção "${text}" não encontrada em ${selector}.`);
    await page.selectOption(selector, option.value);
}

async function record() {
    const { server, url } = startServer();
    const channel = process.env.SWARM_BROWSER ||
        (fs.existsSync(chromium.executablePath()) ? "chromium" : "msedge");
    const browser = await chromium.launch({ channel, args: ["--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"] });
    const size = { width: 1280, height: 900 };
    const context = await browser.newContext({ viewport: size, deviceScaleFactor: 1, recordVideo: { dir: out, size } });
    const recordingStart = Date.now();
    const page = await context.newPage();
    page.on("dialog", d => d.accept());
    let clip;
    try {
        await page.goto(await url + "/arena.html");
        await page.waitForSelector("#start:not([disabled])").catch(() => {
            throw new Error("A arena não liberou \"Iniciar nova competição\" em 30 s. " +
                "O build em bin/Release pode ser anterior à arena: rode dotnet build ArtificialAnts.sln -c Release.");
        });
        await page.selectOption("#terrain", opt.terrain);
        await selectByText(page, "#a", opt.red);
        await selectByText(page, "#b", opt.blue);
        await page.fill("#seed", opt.seed);
        await page.fill("#ticks", opt.ticks);
        await page.selectOption("#trails", opt.trails);
        if (opt.view === "3d") await page.click("#depth");
        await page.selectOption("#speed", opt.speed);
        await page.locator("#time").scrollIntoViewIfNeeded();

        const start = (Date.now() - recordingStart) / 1000;
        await page.click("#start");
        await page.waitForFunction(() => document.querySelector("#status")?.textContent === "Concluída",
            null, { timeout: 180000 });
        await page.waitForTimeout(1500); // segura o placar final por um instante
        const end = (Date.now() - recordingStart) / 1000;

        // Recorta do placar até a linha do tick, na largura do painel da arena.
        const panel = await page.locator("main .layout > section").boundingBox();
        const title = await page.locator("#title").boundingBox();
        const time = await page.locator("#time").boundingBox();
        const top = Math.max(0, Math.floor(title.y - 8));
        clip = {
            x: Math.max(0, Math.floor(panel.x)), y: top,
            w: Math.floor(panel.width) & ~1, h: Math.ceil(time.y + time.height + 8 - top) & ~1,
            start, end
        };
        const score = async side => (await page.locator(side).innerText()).split("\n").slice(0, 2).join(" ");
        console.log(`${await page.textContent("#time")} · ${await score("#red")} × ${await score("#blue")}`);
    } finally {
        const video = page.video();
        await context.close();
        await browser.close();
        server.kill();
        if (clip) clip.video = await video.path();
    }
    return clip;
}

function toGif(clip) {
    const gif = path.join(out, "demo-arena.gif");
    const filter = `crop=${clip.w}:${clip.h}:${clip.x}:${clip.y},setpts=PTS/${opt.fast},fps=${opt.fps},` +
        `scale=${opt.width}:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=${opt.colors}:stats_mode=diff[p];` +
        `[b][p]paletteuse=dither=none:diff_mode=rectangle`;
    const args = ["-v", "error", "-y", "-ss", String(clip.start), "-to", String(clip.end),
        "-i", clip.video, "-filter_complex", filter, gif];
    const result = spawnSync("ffmpeg", args, { stdio: "inherit" });
    if (result.error || result.status !== 0) {
        console.log("ffmpeg indisponível ou com erro. Vídeo bruto:", clip.video);
        console.log("Converta com: ffmpeg " + args.map(a => /[\s;[\]]/.test(a) ? `"${a}"` : a).join(" "));
        return;
    }
    const mb = (fs.statSync(gif).size / 1024 / 1024).toFixed(1);
    console.log(`GIF: ${gif} (${mb} MB). Para publicar, copie para docs/demo-arena.gif.`);
}

record().then(toGif).catch(error => { console.error(error); process.exit(1); });
