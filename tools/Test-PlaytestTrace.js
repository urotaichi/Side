const assert = require("node:assert/strict");
const fs = require("node:fs");
const vm = require("node:vm");
const path = require("node:path");

const script = fs.readFileSync(path.join(__dirname, "..", "side", "PlaytestTrace.js"), "utf8");
const messages = [];
let load;
let now = 0;
const context = {
    window: { chrome: { webview: { postMessage: message => messages.push(message) } } },
    document: { addEventListener: (name, handler) => { if (name === "load") load = handler; } },
    Date: { now: () => now },
    WeakMap,
    WeakSet,
    Number,
    Math
};
vm.runInNewContext(script, context);

function Construction() {}
Construction.prototype.run = function () { return 42; };
function Game() { this.__mc = new Construction(); }
Game.prototype.__loop = function () { return this.__mc.run(); };
context.window.CanvasMasao = { Game };
load({ target: { tagName: "SCRIPT" } });
load({ target: { tagName: "SCRIPT" } });
const runner = new Game();
const game = runner.__mc;
game.mp = { stage: 1, ml_mode: 100, co_j: { x: 32, y: 320, c: 100 } };
assert.equal(runner.__loop(), 42);
game.mp.co_j.x = 48;
game.run();
now = 2999;
game.run();
assert.deepEqual(messages.map(x => x.kind), ["start", "point"]);
now = 3000;
game.run();
game.run();
assert.deepEqual(messages.map(x => x.kind), ["start", "point", "stuck"]);
assert.equal(messages[0].x, 16);
assert.equal(messages[0].y, 16);
game.mp.co_j.c = 200;
game.run();
game.run();
game.mp.co_j.c = 100;
game.run();
game.mp.stage = 2;
game.run();
assert.deepEqual(messages.map(x => x.kind), ["start", "point", "stuck", "death", "start", "start"]);
assert.equal(messages.at(-1).stage, 2);

game.mp.ml_mode = 110;
now = 10000;
game.run();
game.mp.ml_mode = 100;
game.run();
assert.equal(messages.at(-1).kind, "start");

const pausedRunner = new Game();
const paused = pausedRunner.__mc;
paused.mp = { stage: 1, ml_mode: 100, co_j: { x: 32, y: 320, c: 100 } };
pausedRunner.__loop();
now = 11000;
paused.mp.ml_mode = 110;
paused.run();
now = 20000;
paused.run();
paused.mp.ml_mode = 100;
paused.run();
assert.equal(messages.at(-1).kind, "start");
now = 23000;
paused.run();
assert.equal(messages.at(-1).kind, "stuck");

game.mp.stage = 1;
game.run();
game.mp.co_j.x += 32;
game.run();
assert.equal(messages.at(-2).kind, "start");
assert.equal(messages.at(-2).stage, 1);
assert.equal(messages.at(-1).stage, 1);
console.log("Playtest trace recording passed.");
