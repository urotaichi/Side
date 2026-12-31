(function () {
    if (!window.chrome || !window.chrome.webview) return;

    var installed = false;
    document.addEventListener("load", function (event) {
        if (installed || !event.target || event.target.tagName !== "SCRIPT") return;
        var type = window.CanvasMasao && window.CanvasMasao.Game;
        if (!type || !type.prototype || typeof type.prototype.__loop !== "function") return;
        installed = true;
        var loop = type.prototype.__loop;
        var hooked = new WeakSet();
        var states = new WeakMap();
        type.prototype.__loop = function () {
            var mc = this.__mc;
            if (mc && !hooked.has(mc) && typeof mc.run === "function") {
                hooked.add(mc);
                var run = mc.run;
                mc.run = function () {
                    var result = run.apply(this, arguments);
                    record(this);
                    return result;
                };
            }
            return loop.apply(this, arguments);
        };
        function record(mc) {
            var mp = mc.mp;
            if (!mp || !mp.co_j) return;
            var state = states.get(mc);
            if (!state) {
                state = { active: false, last: null, stage: 0, stationarySince: 0, marked: false };
                states.set(mc, state);
            }
            var player = mp.co_j;
            var alive = mp.ml_mode === 100 && player.c >= 100 && player.c < 200;
            var stage = mp.stage;
            function send(kind, point) {
                window.chrome.webview.postMessage({
                    type: "side-playtest-trace", kind: kind, stage: point.stage,
                    x: point.x, y: point.y
                });
            }
            if (alive && stage >= 1 && stage <= 4 && Number.isFinite(player.x) && Number.isFinite(player.y)) {
                var now = Date.now();
                var point = { stage: stage, x: player.x - 16, y: player.y - 304 };
                if (!state.active || state.stage !== stage) {
                    send("start", point);
                    state.stationarySince = now;
                    state.marked = false;
                } else if (point.x !== state.last.x || point.y !== state.last.y) {
                    send("point", point);
                    if (Math.abs(point.x - state.anchor.x) >= 16 || Math.abs(point.y - state.anchor.y) >= 16) {
                        state.stationarySince = now;
                        state.anchor = point;
                        state.marked = false;
                    }
                }
                if (!state.active || state.stage !== stage) state.anchor = point;
                if (!state.marked && now - state.stationarySince >= 3000) {
                    send("stuck", point);
                    state.marked = true;
                }
                state.last = point;
                state.stage = stage;
                state.active = true;
            } else if (state.active && mp.ml_mode === 100 && player.c >= 200 && player.c < 300) {
                send("death", state.last);
                state.active = false;
            } else if (mp.ml_mode === 110) {
                state.stationarySince = Date.now();
            } else {
                state.active = false;
            }
        }
    }, true);
}());
