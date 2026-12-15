// Count actual draw calls in this tab, independently of the server's tick frequency.
(() => {
    let draws = 0;
    let since = performance.now();
    window.swarmDrawn = () => { draws++; };
    setInterval(() => {
        const now = performance.now();
        const output = document.getElementById("render-rate");
        if (output) output.textContent = (1000 * draws / (now - since)).toFixed(1) + " FPS";
        draws = 0;
        since = now;
    }, 1000);
})();
