import { execFileSync } from "node:child_process";
import { mkdirSync, writeFileSync } from "node:fs";
import { fileURLToPath } from "node:url";

const cwd = fileURLToPath(new URL("../", import.meta.url));
const output = process.argv[2] ?? "artifacts/scale.json";
const ticks = 300;
const sizes = [500, 1000, 5000, 10000];
const hashes = new Map();
const rows = [];

mkdirSync(new URL("../artifacts/", import.meta.url), {recursive:true});
for (let round = 1; round <= 3; round++) {
    for (const size of sizes) {
        const result = execFileSync("dotnet", [
            "artifacts/benchmark-cli/ArtificialAnts.Cli.dll", "benchmark",
            "experiments/hybrid.json", String(size), String(ticks)
        ], {cwd, windowsHide:true, encoding:"utf8"});
        const row = JSON.parse(result);
        if (hashes.has(size) && hashes.get(size) !== row.StateHash)
            throw new Error("O hash divergiu para a população de " + size);
        hashes.set(size, row.StateHash);
        rows.push({round, ...row});
        console.log(round, size, row.Metrics.TicksPerSecond.toFixed(2), "ticks/s");
    }
}
writeFileSync(output, JSON.stringify(rows, null, 2)+"\n");
