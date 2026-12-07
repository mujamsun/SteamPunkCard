// 콜스틴 이펙트 (2026-11-28, 도형 · 필터로만 만든 것). Unity ColstinFx.cs가 회전 · 크기 · 투명도 · 색을 붙여 쓰는 낱장 텍스처.
// 흰색 (코드가 색을 입힘): 번개 3종, 스파크, 전파 호, 진공관 유리, 전자기 돔, 심전도 파형, 노이즈 고리, 증폭 고리, 축전기 창
// 색 그대로: 진공관 받침, 전신 띠지, 축전기, 안테나
#target photoshop

var ROOT = "C:/unityAfterSchoolProject/SteamPunkCard/Art/Characters/Colstin/";
var C = { brass: "a0804c", brassLight: "d9b36a", brassDark: "6d5431", ink: "2a2018",
          lime: "a6d93a", limeLight: "d8ff7a", limeDark: "5f8a1a",
          copper: "b87333", copperLight: "e09a5a", copperDark: "7a4a20",
          metal: "6f747c", metalDark: "3c4046", metalLight: "b4bac2",
          cream: "efe6d8", creamDark: "c9b99f", white: "ffffff" };

app.preferences.rulerUnits = Units.PIXELS;
app.displayDialogs = DialogModes.NO;

var seed = 1;
function rnd() { seed = (seed * 16807) % 2147483647; return seed / 2147483647; }
function rr(a, b) { return a + (b - a) * rnd(); }

function pngOpt() { var o = new PNGSaveOptions(); o.compression = 6; return o; }
function col(hex) { var c = new SolidColor(); c.rgb.hexValue = hex; return c; }
function pt(cx, cy, r, a) { return [cx + r * Math.cos(a), cy + r * Math.sin(a)]; }
function circ(cx, cy, r) { var p = []; for (var i = 0; i < 96; i++) p.push(pt(cx, cy, r, 2 * Math.PI * i / 96)); return p; }
function ell(cx, cy, rx, ry) { var p = []; for (var i = 0; i < 128; i++) { var a = 2 * Math.PI * i / 128; p.push([cx + rx * Math.cos(a), cy + ry * Math.sin(a)]); } return p; }
function rect(x0, y0, x1, y1) { return [[x0, y0], [x1, y0], [x1, y1], [x0, y1]]; }
function spoke(cx, cy, r0, r1, a, hw) {
    var nx = -Math.sin(a) * hw, ny = Math.cos(a) * hw, p0 = pt(cx, cy, r0, a), p1 = pt(cx, cy, r1, a);
    return [[p0[0] + nx, p0[1] + ny], [p1[0] + nx, p1[1] + ny], [p1[0] - nx, p1[1] - ny], [p0[0] - nx, p0[1] - ny]];
}
function seg(p, q, hw) {
    var dx = q[0] - p[0], dy = q[1] - p[1], L = Math.sqrt(dx * dx + dy * dy);
    if (L < 0.5) return null;
    var nx = -dy / L * hw, ny = dx / L * hw;
    return [[p[0] + nx, p[1] + ny], [q[0] + nx, q[1] + ny], [q[0] - nx, q[1] - ny], [p[0] - nx, p[1] - ny]];
}
function pill(cx, cy, w, h) {
    var r = w / 2, p = [], i, a;
    for (i = 0; i <= 32; i++) { a = Math.PI + Math.PI * i / 32; p.push([cx + r * Math.cos(a), cy - h / 2 + r + r * Math.sin(a)]); }
    for (i = 0; i <= 32; i++) { a = Math.PI * i / 32; p.push([cx + r * Math.cos(a), cy + h / 2 - r + r * Math.sin(a)]); }
    return p;
}
function sel(doc, pts, type) { doc.selection.select(pts, type || SelectionType.REPLACE); }
function cut(doc, pts) { doc.selection.select(pts, SelectionType.DIMINISH); }
function add(doc, pts) { doc.selection.select(pts, SelectionType.EXTEND); }
function inter(doc, pts) { doc.selection.select(pts, SelectionType.INTERSECT); }
function fill(doc, hex, op) { doc.selection.fill(col(hex), ColorBlendMode.NORMAL, op || 100, false); doc.selection.deselect(); }
function newLayer(doc, name) { var l = doc.artLayers.add(); l.name = name; doc.activeLayer = l; return l; }
function glowUnder(doc, layer, radius, hex, op) {
    var g = layer.duplicate(layer, ElementPlacement.PLACEAFTER); g.name = layer.name + "_glow";
    doc.activeLayer = g; doc.selection.selectAll(); doc.selection.fill(col(hex), ColorBlendMode.NORMAL, 100, true); doc.selection.deselect();
    g.applyGaussianBlur(radius); g.opacity = op; return g;
}
function savePsd(doc, name) { var psd = new File(ROOT + "vfx/" + name + ".psd"); psd.parent.create(); doc.saveAs(psd, new PhotoshopSaveOptions(), true, Extension.LOWERCASE); }
function savePng(doc, name) { var png = new File(ROOT + "export/vfx/" + name + ".png"); png.parent.create(); doc.saveAs(png, pngOpt(), true, Extension.LOWERCASE); }
function saveBoth(doc, name) { savePsd(doc, name); savePng(doc, name); }
function doc(name, w, h) { return app.documents.add(w, h, 72, name, NewDocumentMode.RGB, DocumentFill.TRANSPARENT); }

var SHARP = false; // 번개: 꺾이는 곳을 덜 둥글게
// 꺾은선을 굵기 hw로 칠함 (hws가 배열이면 마디마다 굵기). 첫 조각은 REPLACE, 나머지는 EXTEND
function stroke(d, pts, hw, first) {
    var started = !first, i, h;
    for (i = 0; i + 1 < pts.length; i++) {
        h = (hw instanceof Array) ? hw[i] : hw;
        var q = seg(pts[i], pts[i + 1], h);
        if (q == null) continue;
        if (!started) { sel(d, q); started = true; } else add(d, q);
        if (i > 0 && h > 1.5) add(d, SHARP ? circ(pts[i][0], pts[i][1], h * 0.6) : circ(pts[i][0], pts[i][1], h));
    }
}
// 지그재그 번개 꺾은선 (가운데 변위 반복)
function boltPts(p, q, disp, depth) {
    if (depth == 0) return [p, q];
    var dx = q[0] - p[0], dy = q[1] - p[1], L = Math.sqrt(dx * dx + dy * dy);
    var off = rr(-disp, disp), m = [(p[0] + q[0]) / 2 - dy / L * off, (p[1] + q[1]) / 2 + dx / L * off];
    var a = boltPts(p, m, disp * 0.55, depth - 1), b = boltPts(m, q, disp * 0.55, depth - 1);
    return a.concat(b.slice(1));
}
function taper(n, h0, h1) { var a = []; for (var i = 0; i < n; i++) { var t = i / Math.max(1, n - 1); a.push(h0 + (h1 - h0) * Math.sin(Math.PI * t)); } return a; }

// 1. 번개 (흰색) — 왼쪽 가운데에서 오른쪽 가운데까지. Unity가 두 점 사이에 늘려 씀 (색 입힌 굵은 것 + 흰 가는 것을 겹쳐서 흰 심 + 색 빛)
function bolt(k) {
    seed = 1000 + k * 7919; SHARP = true;
    var d = doc("vfx_bolt_" + k, 1024, 192), cy = 96, i;
    // 처음 꺾이는 곳 몇 군데를 크게 흔든 뒤 잘게 지그재그 (가운데 변위만 쓰면 너무 납작해서)
    var knots = [[12, cy]], nk = 11;
    for (i = 1; i < nk; i++) knots.push([12 + 1000 * i / nk + rr(-25, 25), cy + (i % 2 ? 1 : -1) * rr(14, 50)]);
    knots.push([1012, cy]);
    var main = [knots[0]];
    for (i = 0; i + 1 < knots.length; i++) main = main.concat(boltPts(knots[i], knots[i + 1], 16, 2).slice(1));
    for (i = 1; i < main.length - 1; i++) main[i][1] = Math.max(22, Math.min(170, main[i][1]));
    var outer = newLayer(d, "outer");
    stroke(d, main, taper(main.length - 1, 4, 11), true);
    // 곁가지 2~3개
    var nb = 2 + (k % 2);
    for (var b = 0; b < nb; b++) {
        var at = main[4 + Math.floor(rnd() * (main.length - 9))];
        var ang = rr(0.35, 0.8) * (rnd() < 0.5 ? -1 : 1), len = rr(110, 200);
        var end = [at[0] + Math.cos(ang) * len, Math.max(8, Math.min(184, at[1] + Math.sin(ang) * len))];
        var br = boltPts(at, end, 30, 3);
        stroke(d, br, taper(br.length - 1, 1.5, 4), false);
    }
    fill(d, C.white, 70);
    var core = newLayer(d, "core");
    stroke(d, main, taper(main.length - 1, 1.5, 4.5), true);
    fill(d, C.white);
    glowUnder(d, outer, 16, C.white, 90);
    saveBoth(d, "colstin_bolt_" + k); d.close(SaveOptions.DONOTSAVECHANGES); SHARP = false;
}

// 2. 스파크 (흰색) — 가운데에서 지그재그 빛살 7개
function spark() {
    seed = 4242;
    var d = doc("vfx_spark", 256, 256), cx = 128, cy = 128, i, j;
    var l = newLayer(d, "spark");
    var first = true;
    for (i = 0; i < 7; i++) {
        var a = 2 * Math.PI * i / 7 + rr(-0.25, 0.25), L = rr(88, 118), pts = [[cx, cy]];
        for (j = 1; j <= 4; j++) { var r = L * j / 4, w = (j < 4) ? rr(-0.28, 0.28) : 0; pts.push(pt(cx, cy, r, a + w)); }
        stroke(d, pts, [7, 5, 3, 1.5], first); first = false;
    }
    add(d, circ(cx, cy, 20));
    fill(d, C.white);
    glowUnder(d, l, 10, C.white, 90);
    saveBoth(d, "colstin_spark"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 3. 전파 호 (흰색) — 가운데 (256, 256)에서 오른쪽으로 퍼지는 ")" 모양 한 줄. Unity가 안테나에 두고 키우며 방향을 돌림
function waveArc() {
    var d = doc("vfx_wave_arc", 512, 512), cx = 256, cy = 256, i, n = 40, pts = [];
    var l = newLayer(d, "arc");
    for (i = 0; i <= n; i++) pts.push(pt(cx, cy, 214, -0.85 + 1.7 * i / n));
    stroke(d, pts, taper(n, 2, 12), true);
    fill(d, C.white);
    glowUnder(d, l, 10, C.white, 85);
    saveBoth(d, "colstin_wave_arc"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 4. 진공관 — 받침(색 그대로) + 유리 빛(흰색, 코드가 효과 색으로 물들임). 같은 256×512 캔버스라 겹치면 맞음
function tube() {
    var d = doc("vfx_tube", 256, 512), cx = 128, i;
    var base = newLayer(d, "base");
    // 유리 테두리 · 안쪽 전극판 (어두운 금속)
    sel(d, pill(cx, 222, 152, 336)); cut(d, pill(cx, 222, 138, 322)); fill(d, C.metalDark, 85);
    sel(d, rect(cx - 40, 150, cx - 26, 330)); add(d, rect(cx + 26, 150, cx + 40, 330)); fill(d, C.metal);
    sel(d, rect(cx - 40, 150, cx - 35, 330)); add(d, rect(cx + 26, 150, cx + 31, 330)); fill(d, C.metalLight, 70);
    sel(d, rect(cx - 46, 140, cx + 46, 148)); add(d, rect(cx - 46, 332, cx + 46, 340)); fill(d, C.metal);
    // 위 꼭지
    sel(d, pill(cx, 52, 22, 34)); fill(d, C.metalDark, 85);
    // 황동 받침 + 홈 + 핀
    sel(d, rect(cx - 82, 372, cx + 82, 466)); fill(d, C.brassDark);
    sel(d, rect(cx - 76, 376, cx + 76, 460)); fill(d, C.brass);
    for (i = 0; i < 4; i++) { var yy = 388 + i * 20; sel(d, rect(cx - 76, yy, cx + 76, yy + 5)); fill(d, C.brassDark, 80); }
    sel(d, rect(cx - 60, 378, cx - 50, 458)); fill(d, C.brassLight, 70);
    sel(d, rect(cx - 90, 360, cx + 90, 378)); fill(d, C.brassDark);
    sel(d, rect(cx - 86, 363, cx + 86, 370)); fill(d, C.brassLight);
    for (i = -1; i <= 1; i++) { sel(d, rect(cx + i * 40 - 6, 466, cx + i * 40 + 6, 500)); fill(d, C.copperDark); sel(d, rect(cx + i * 40 - 3, 466, cx + i * 40 + 1, 498)); fill(d, C.copperLight); }
    // 유리 빛 (흰색): 옅은 유리 채움 + 필라멘트 + 위쪽 반사
    var glow = newLayer(d, "glow");
    sel(d, pill(cx, 222, 138, 322)); d.selection.feather(18); fill(d, C.white, 40);
    var fil = [], n = 12;
    for (i = 0; i <= n; i++) fil.push([cx + ((i % 2) ? 14 : -14), 170 + 140 * i / n]);
    stroke(d, fil, 3.5, true); add(d, rect(cx - 2, 150, cx + 2, 172)); add(d, rect(cx - 2, 308, cx + 2, 332)); fill(d, C.white);
    sel(d, ell(cx, 210, 26, 70)); d.selection.feather(14); fill(d, C.white, 85);
    sel(d, pill(cx - 46, 170, 14, 120)); fill(d, C.white, 60);
    var gg = glowUnder(d, glow, 14, C.white, 80);
    savePsd(d, "colstin_tube");
    glow.visible = false; gg.visible = false; savePng(d, "colstin_tube_base");
    glow.visible = true; gg.visible = true; base.visible = false; savePng(d, "colstin_tube_glow");
    d.close(SaveOptions.DONOTSAVECHANGES);
}

// 5. 전자기 장벽 (흰색) — 캐릭터 앞(오른쪽, 적 쪽)에 세로로 서는 볼록한 막. 256×512, 볼록한 면이 오른쪽.
//    Unity가 아군 그림 가운데 높이에 맞춰 몸 앞에 세움 (2026-11-28, 반구 돔 대신)
function barrier() {
    var d = doc("vfx_barrier", 256, 512), cx = -300, cy = 256, i, n = 48;
    var outer = [], inner = [];
    for (i = 0; i <= n; i++) {
        var a = -0.46 + 0.92 * i / n, o = pt(cx, cy, 512, a), th = 64 * Math.sin(Math.PI * i / n); // 가운데가 두껍고 양 끝은 뾰족
        outer.push(o); inner.push([o[0] - th, o[1]]);
    }
    var f = newLayer(d, "fill");
    sel(d, outer.concat(inner.slice().reverse())); d.selection.feather(10); fill(d, C.white, 32);
    var l = newLayer(d, "lines");
    // 가로 주사선 (가운데가 진하고 위아래로 옅어짐)
    for (i = 3; i < n - 2; i += 2) {
        var t = Math.abs(i - n / 2) / (n / 2);
        sel(d, rect(inner[i][0] + 2, inner[i][1] - 1.2, outer[i][0] - 2, inner[i][1] + 1.2)); fill(d, C.white, Math.round(60 - 40 * t));
    }
    // 바깥 테두리 (굵게) + 안쪽 테두리 (가늘게)
    stroke(d, outer, taper(n, 1.5, 7), true); fill(d, C.white);
    stroke(d, inner, taper(n, 0.8, 2.5), true); fill(d, C.white, 65);
    glowUnder(d, l, 10, C.white, 85);
    saveBoth(d, "colstin_barrier"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 6. 심전도 파형 (흰색) — 1024×256 가로. Unity가 왼쪽부터 채워 그림
function ecg() {
    var d = doc("vfx_ecg", 1024, 256);
    var l = newLayer(d, "ecg");
    var p = [[16, 150], [300, 150], [330, 132], [360, 150], [420, 150], [446, 172], [482, 26], [522, 226], [552, 150],
             [640, 150], [684, 122], [730, 150], [1008, 150]];
    stroke(d, p, 6, true); fill(d, C.white);
    glowUnder(d, l, 12, C.white, 90);
    saveBoth(d, "colstin_ecg"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 7. 노이즈 고리 (흰색) — 어긋난 고리 조각 + 흩어진 잡음 점
function noiseRing() {
    seed = 31337;
    var d = doc("vfx_noise_ring", 512, 512), cx = 256, cy = 256, i;
    var l = newLayer(d, "ring");
    var first = true;
    for (i = 0; i < 18; i++) {
        var a0 = 2 * Math.PI * i / 18, a1 = a0 + 2 * Math.PI / 18 * rr(0.55, 0.95), r = 180 + rr(-14, 14), pts = [];
        for (var j = 0; j <= 6; j++) pts.push(pt(cx, cy, r, a0 + (a1 - a0) * j / 6));
        stroke(d, pts, rr(4, 9), first); first = false;
    }
    fill(d, C.white);
    var st = newLayer(d, "static");
    for (i = 0; i < 46; i++) {
        var aa = rr(0, 2 * Math.PI), rad = rr(110, 236), c = pt(cx, cy, rad, aa), w = rr(5, 26), h = rr(2, 6);
        sel(d, rect(c[0] - w / 2, c[1] - h / 2, c[0] + w / 2, c[1] + h / 2)); fill(d, C.white, Math.round(rr(45, 100)));
    }
    glowUnder(d, l, 10, C.white, 85);
    saveBoth(d, "colstin_noise_ring"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 8. 증폭 고리 (흰색) — 무전기 다이얼 같은 고리 (눈금 24개 + 안쪽을 가리키는 삼각 3개)
function ampRing() {
    var d = doc("vfx_amp_ring", 256, 256), cx = 128, cy = 128, i;
    var l = newLayer(d, "ring");
    sel(d, circ(cx, cy, 104)); cut(d, circ(cx, cy, 94)); fill(d, C.white);
    sel(d, circ(cx, cy, 70)); cut(d, circ(cx, cy, 65)); fill(d, C.white, 80);
    for (i = 0; i < 24; i++) { sel(d, spoke(cx, cy, 76, i % 6 == 0 ? 92 : 86, 2 * Math.PI * i / 24, 2)); fill(d, C.white, 85); }
    for (i = 0; i < 3; i++) {
        var a = -Math.PI / 2 + 2 * Math.PI * i / 3, t = pt(cx, cy, 98, a), b0 = pt(cx, cy, 122, a - 0.12), b1 = pt(cx, cy, 122, a + 0.12);
        sel(d, [t, b0, b1]); fill(d, C.white);
    }
    sel(d, circ(cx, cy, 16)); cut(d, circ(cx, cy, 10)); fill(d, C.white, 90);
    glowUnder(d, l, 8, C.white, 85);
    saveBoth(d, "colstin_amp_ring"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 9. 전신 띠지 (색 그대로) — 구멍 뚫린 종이 테이프. 1024×128 가로, 구멍은 투명
function tape() {
    seed = 2026;
    var d = doc("vfx_tape", 1024, 128), x, r;
    var l = newLayer(d, "tape");
    sel(d, rect(0, 30, 1024, 98)); fill(d, C.cream);
    sel(d, rect(0, 30, 1024, 35)); add(d, rect(0, 93, 1024, 98)); fill(d, C.creamDark, 80);
    for (x = 40; x < 1024; x += 64) { sel(d, rect(x, 36, x + 2, 92)); fill(d, C.creamDark, 35); }
    // 구멍: 데이터 4줄 (40 · 52 · 76 · 88) + 가운데 이송 구멍 (64)
    sel(d, circ(8, 64, 3));
    for (x = 8; x < 1024; x += 16) {
        add(d, circ(x, 64, 3));
        var rows = [41, 53, 75, 87];
        for (r = 0; r < 4; r++) if (rnd() < 0.5) add(d, circ(x, rows[r], 5.5));
    }
    d.selection.clear(); d.selection.deselect();
    saveBoth(d, "colstin_tape"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 10. 축전기 (색 그대로) + 창 빛 (흰색). 256×384 같은 캔버스
function capacitor() {
    seed = 99;
    var d = doc("vfx_capacitor", 256, 384), cx = 128, i;
    var body = newLayer(d, "body");
    // 단자 두 개
    for (i = -1; i <= 1; i += 2) {
        sel(d, rect(cx + i * 34 - 6, 34, cx + i * 34 + 6, 84)); fill(d, C.copperDark);
        sel(d, rect(cx + i * 34 - 3, 36, cx + i * 34 + 1, 82)); fill(d, C.copperLight);
        sel(d, circ(cx + i * 34, 32, 13)); fill(d, C.brassDark); sel(d, circ(cx + i * 34 - 3, 29, 6)); fill(d, C.brassLight);
    }
    // 원통 몸통
    sel(d, rect(cx - 64, 92, cx + 64, 334)); add(d, ell(cx, 334, 64, 18)); fill(d, C.brassDark);
    sel(d, rect(cx - 58, 96, cx + 58, 330)); add(d, ell(cx, 330, 58, 14)); fill(d, C.brass);
    sel(d, rect(cx - 46, 100, cx - 34, 326)); fill(d, C.brassLight, 70);
    sel(d, ell(cx, 92, 64, 18)); fill(d, C.brassDark); sel(d, ell(cx, 90, 58, 13)); fill(d, C.brassLight);
    // 구리 코일 띠
    var bands = [112, 128, 300, 316];
    for (i = 0; i < bands.length; i++) { sel(d, rect(cx - 62, bands[i], cx + 62, bands[i] + 9)); fill(d, C.copper); sel(d, rect(cx - 62, bands[i], cx + 62, bands[i] + 3)); fill(d, C.copperLight); }
    // 유리창 (어두운 바탕)
    sel(d, pill(cx, 216, 54, 138)); fill(d, C.metalDark);
    sel(d, pill(cx, 216, 46, 130)); fill(d, C.ink);
    // 창 빛 (흰색)
    var glow = newLayer(d, "glow");
    sel(d, pill(cx, 216, 44, 128)); d.selection.feather(10); fill(d, C.white, 75);
    var b = boltPts([cx, 158], [cx, 274], 14, 4);
    stroke(d, b, 3, true); fill(d, C.white);
    var gg = glowUnder(d, glow, 10, C.white, 80);
    savePsd(d, "colstin_capacitor");
    glow.visible = false; gg.visible = false; savePng(d, "colstin_capacitor");
    glow.visible = true; gg.visible = true; body.visible = false; savePng(d, "colstin_capacitor_glow");
    d.close(SaveOptions.DONOTSAVECHANGES);
}

// 11. 안테나 (색 그대로) — 황동 받침 + 가는 막대 + 가로대 + 라임 구슬
function antenna() {
    var d = doc("vfx_antenna", 256, 384), cx = 128, i;
    var l = newLayer(d, "antenna");
    sel(d, rect(cx - 5, 92, cx + 5, 330)); fill(d, C.brassDark);
    sel(d, rect(cx - 2, 94, cx + 1, 328)); fill(d, C.brassLight);
    var bars = [[150, 46], [210, 34], [262, 22]];
    for (i = 0; i < bars.length; i++) {
        sel(d, rect(cx - bars[i][1], bars[i][0] - 4, cx + bars[i][1], bars[i][0] + 4)); fill(d, C.brassDark);
        sel(d, rect(cx - bars[i][1], bars[i][0] - 3, cx + bars[i][1], bars[i][0] - 1)); fill(d, C.brassLight);
        sel(d, circ(cx - bars[i][1], bars[i][0], 6)); add(d, circ(cx + bars[i][1], bars[i][0], 6)); fill(d, C.copper);
    }
    sel(d, rect(cx - 46, 322, cx + 46, 366)); fill(d, C.brassDark);
    sel(d, rect(cx - 42, 326, cx + 42, 362)); fill(d, C.brass);
    sel(d, circ(cx, 344, 12)); fill(d, C.ink); sel(d, circ(cx, 344, 8)); fill(d, C.lime);
    sel(d, rect(cx - 38, 328, cx - 32, 360)); fill(d, C.brassLight, 70);
    var tip = newLayer(d, "tip");
    sel(d, circ(cx, 78, 20)); fill(d, C.limeDark);
    sel(d, circ(cx, 78, 16)); fill(d, C.lime);
    sel(d, circ(cx - 5, 72, 6)); fill(d, C.limeLight);
    glowUnder(d, tip, 14, C.lime, 90);
    saveBoth(d, "colstin_antenna"); d.close(SaveOptions.DONOTSAVECHANGES);
}

for (var o = app.documents.length - 1; o >= 0; o--) if (app.documents[o].name.indexOf("vfx_") == 0) app.documents[o].close(SaveOptions.DONOTSAVECHANGES);
if (typeof COLSTIN_ONLY == "undefined") {
bolt(1); bolt(2); bolt(3);
spark();
waveArc();
tube();
barrier();
ecg();
noiseRing();
ampRing();
tape();
capacitor();
antenna();
}
"ok";
