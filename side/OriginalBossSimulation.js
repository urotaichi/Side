const CanvasMasao = { MasaoConstruction: function () {} };
let previewDraw;
let previewShots;
let previewMessage = 1;
let previewViewX = 0;
const previewViewY = previewConfig.y - Math.floor(previewConfig.screenHeight / 2);
const previewGraphics = {
    x: 0, y: 0, scaleX: 1, scaleY: 1,
    translate(x, y) { this.x += x; this.y += y; },
    scale(x, y) { this.scaleX *= x; this.scaleY *= y; },
    drawImage(image, x, y) {
        if (image != null) {
            previewDraw = {
                image, x: previewViewX + this.x + x * this.scaleX,
                y: previewViewY + this.y + y * this.scaleY,
                scaleX: this.scaleX, scaleY: this.scaleY
            };
        }
    },
    dispose() {}
};
const previewMp = {
    mapWidth: previewConfig.mapWidth,
    mapHeight: previewConfig.mapHeight,
    co_b: { c: 300, x: previewConfig.x, y: previewConfig.y - 16 },
    co_j: { x: previewConfig.playerX, y: previewConfig.playerY, muki: 0 },
    maps: { wx: 0, wy: previewViewY },
    tdb: { options: {} },
    gs: { rsAddSound() {} },
    mSet(x, y, code) { previewShots.push({ x, y, code, method: 0, vx: 0, vy: 0 }); },
    mSet2(x, y, code, vx, vy) { previewShots.push({ x, y, code, method: 1, vx, vy }); },
    tSetBoss(x, y, code, velocity) {
        previewShots.push({ x, y, code, method: 2, vx: velocity, vy: 0 });
    }
};
const previewMc = {
    mp: previewMp,
    gg: {
        di: { width: previewConfig.screenWidth, height: previewConfig.screenHeight },
        os_img: { getGraphics() {
            return Object.assign({}, previewGraphics, { x: 0, y: 0, scaleX: 1, scaleY: 1 });
        } }
    },
    tdb: { getValueInt() { return 0; } },
    getParameter(name) { return Object.hasOwn(previewConfig.parameters, name) ? previewConfig.parameters[name] : null; },
    getImage(name) { return name || null; },
    getMode() { return 100; },
    getJSMes() { return previewMessage; },
    setJSMes(value) { previewMessage = Number(value); },
    getViewXReal() { return previewViewX; },
    getViewYReal() { return previewViewY; },
    setScrollLock(x) { previewViewX = x; previewMp.maps.wx = x; },
    getMyXReal() { return -100000; },
    getMyYReal() { return -100000; },
    attackFire() { return 0; },
    showGauge() {},
    setMyMaxHP() {},
    showMyHP() {},
    equipFire() {},
    equipGrenade() {}
};
function previewInit() {
    previewDraw = null;
    previewShots = [];
    globalThis.previewBoss = new CanvasMasao.MasaoKani2(previewMc);
    previewBoss.masaoEvent(previewGraphics, null);
}
function previewStep() {
    previewDraw = null;
    previewShots = [];
    previewBoss.masaoEvent(previewGraphics, null);
    return JSON.stringify({ draw: previewDraw, shots: previewShots });
}
