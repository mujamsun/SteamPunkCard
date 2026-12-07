// 마리엔 이펙트 시안 (2026-11-28, 도형 · 필터로만 만든 것). Unity MarienFx.cs가 회전 · 크기 · 투명도 · 색을 붙여 쓰는 낱장 텍스처.
// 투명 PNG (색 그대로): 구급 캡슐 (초록 약 / 하늘색 약) + 위아래 두 조각, 보급 상자
// 투명 PNG (흰색, 코드가 테마색으로 물들임): 반짝이, 의료 십자, 육각 보호막, 발밑 치유 문양
// 검은 배경 PNG (나중에 밝기 → 투명도로 바꿔서 게임에 넣음): 증기 커튼
#target photoshop

var ROOT = "C:/unityAfterSchoolProject/SteamPunkCard/Art/Characters/Marien/";
var C = { brass: "a0804c", brassLight: "d9b36a", brassDark: "6d5431", ink: "2a2018",
          mint: "3fbf7f", mintLight: "8ff0c0", mintDark: "1f7a4f",
          sky: "8fd8ff", skyLight: "d4f4ff", skyDark: "3f8fc0",
          glass: "e8fff4", cream: "efe6d8", creamDark: "c9b99f", white: "ffffff" };

app.preferences.rulerUnits = Units.PIXELS;
app.displayDialogs = DialogModes.NO;

function pngOpt() { var o = new PNGSaveOptions(); o.compression = 6; return o; }
function col(hex) { var c = new SolidColor(); c.rgb.hexValue = hex; return c; }
function pt(cx, cy, r, a) { return [cx + r * Math.cos(a), cy + r * Math.sin(a)]; }
function circ(cx, cy, r) { var p = []; for (var i = 0; i < 128; i++) p.push(pt(cx, cy, r, 2 * Math.PI * i / 128)); return p; }
function ell(cx, cy, rx, ry) { var p = []; for (var i = 0; i < 128; i++) { var a = 2 * Math.PI * i / 128; p.push([cx + rx * Math.cos(a), cy + ry * Math.sin(a)]); } return p; }
function rect(x0, y0, x1, y1) { return [[x0, y0], [x1, y0], [x1, y1], [x0, y1]]; }
function spoke(cx, cy, r0, r1, a, hw) {
    var nx = -Math.sin(a) * hw, ny = Math.cos(a) * hw, p0 = pt(cx, cy, r0, a), p1 = pt(cx, cy, r1, a);
    return [[p0[0] + nx, p0[1] + ny], [p1[0] + nx, p1[1] + ny], [p1[0] - nx, p1[1] - ny], [p0[0] - nx, p0[1] - ny]];
}
// 세로로 선 알약 모양 (가운데 cx, cy · 폭 w · 높이 h), rot = 라디안 회전
function pill(cx, cy, w, h, rot) {
    var r = w / 2, p = [], i, a, x, y;
    for (i = 0; i <= 32; i++) { a = Math.PI + Math.PI * i / 32; p.push([r * Math.cos(a), -h / 2 + r + r * Math.sin(a)]); }
    for (i = 0; i <= 32; i++) { a = Math.PI * i / 32; p.push([r * Math.cos(a), h / 2 - r + r * Math.sin(a)]); }
    var out = [], cs = Math.cos(rot || 0), sn = Math.sin(rot || 0);
    for (i = 0; i < p.length; i++) { x = p[i][0]; y = p[i][1]; out.push([cx + x * cs - y * sn, cy + x * sn + y * cs]); }
    return out;
}
// 더하기 모양 십자 (팔 길이 L · 팔 반폭 hw)
function plus(cx, cy, L, hw) {
    return [[cx - hw, cy - L], [cx + hw, cy - L], [cx + hw, cy - hw], [cx + L, cy - hw], [cx + L, cy + hw], [cx + hw, cy + hw],
            [cx + hw, cy + L], [cx - hw, cy + L], [cx - hw, cy + hw], [cx - L, cy + hw], [cx - L, cy - hw], [cx - hw, cy - hw]];
}
function hexagon(cx, cy, R) { var p = []; for (var k = 0; k < 6; k++) p.push(pt(cx, cy, R, -Math.PI / 2 + k * Math.PI / 3)); return p; }
function star(cx, cy, n, R, r, rot) {
    var p = []; for (var i = 0; i < n * 2; i++) p.push(pt(cx, cy, i % 2 == 0 ? R : r, (rot || 0) + Math.PI * i / n)); return p;
}
function sel(doc, pts, type) { doc.selection.select(pts, type || SelectionType.REPLACE); }
function cut(doc, pts) { doc.selection.select(pts, SelectionType.DIMINISH); }
function add(doc, pts) { doc.selection.select(pts, SelectionType.EXTEND); }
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

// 1. 구급 캡슐 — 황동 뚜껑 두 개 + 가운데 유리관(약). 512 캔버스 가운데 기준, 위아래 두 조각은 같은 캔버스에 잘라서 위치가 맞음
function capsule(name, liq, liqLight, liqDark) {
    var d = doc("vfx_" + name, 512, 512), cx = 256, i;
    var W = 150, top = 56, bot = 456, H = bot - top, cy = (top + bot) / 2;
    var body = newLayer(d, "capsule");
    // 유리관 (뒤쪽 약 · 기포)
    sel(d, pill(cx, cy, W, H)); fill(d, liqDark);
    sel(d, pill(cx, cy, W - 10, H - 10)); fill(d, C.glass, 90);
    sel(d, rect(cx - 70, 214, cx + 70, 340)); fill(d, liq);
    sel(d, ell(cx, 214, 70, 9)); fill(d, liqLight);
    sel(d, rect(cx - 70, 300, cx + 70, 340)); fill(d, liqDark, 45);
    var bub = [[226, 300, 9], [282, 286, 6], [248, 254, 5], [296, 320, 8], [214, 244, 4]];
    for (i = 0; i < bub.length; i++) { sel(d, circ(bub[i][0], bub[i][1], bub[i][2])); cut(d, circ(bub[i][0] - 2, bub[i][1] - 2, bub[i][2] * 0.45)); fill(d, liqLight, 85); }
    // 약 위의 흰 의료 십자
    sel(d, plus(cx, 276, 30, 10)); fill(d, C.white, 95);
    // 황동 뚜껑 (위 · 아래)
    sel(d, pill(cx, cy, W, H)); cut(d, rect(0, 176, 512, 336)); fill(d, C.brassDark);
    sel(d, pill(cx, cy, W - 12, H - 12)); cut(d, rect(0, 170, 512, 342)); fill(d, C.brass);
    sel(d, pill(cx - 22, cy, 34, H - 52)); cut(d, rect(0, 168, 512, 344)); fill(d, C.brassLight, 75);
    // 이음 띠 + 리벳
    sel(d, rect(cx - 79, 168, cx + 79, 184)); add(d, rect(cx - 79, 328, cx + 79, 344)); fill(d, C.brassDark);
    sel(d, rect(cx - 77, 171, cx + 77, 179)); add(d, rect(cx - 77, 333, cx + 77, 341)); fill(d, C.brassLight);
    for (i = -2; i <= 2; i++) { sel(d, circ(cx + i * 30, 120, 6)); add(d, circ(cx + i * 30, 392, 6)); fill(d, C.brassDark); sel(d, circ(cx + i * 30 - 2, 118, 2.5)); add(d, circ(cx + i * 30 - 2, 390, 2.5)); fill(d, C.brassLight); }
    // 위쪽 압력 꼭지
    sel(d, rect(cx - 16, 34, cx + 16, 62)); fill(d, C.brassDark);
    sel(d, rect(cx - 11, 37, cx + 11, 60)); fill(d, C.brass);
    sel(d, rect(cx - 26, 26, cx + 26, 38)); fill(d, C.brassDark);
    sel(d, rect(cx - 22, 28, cx + 22, 34)); fill(d, C.brassLight);
    // 유리 반사광
    sel(d, rect(cx - 52, 192, cx - 40, 322)); fill(d, C.white, 55);
    sel(d, rect(cx + 44, 200, cx + 50, 300)); fill(d, C.white, 30);
    var glow = glowUnder(d, body, 14, liq, 70);
    savePsd(d, "marien_" + name);
    savePng(d, "marien_" + name);
    // 위아래 두 조각 (가운데 유리 높이 256에서 살짝 비스듬히 갈라짐)
    d.mergeVisibleLayers(); // flatten은 투명한 곳을 흰색으로 채워서 안 됨
    var whole = d.activeLayer;
    var bottom = whole.duplicate(); bottom.name = "bottom";
    whole.name = "top";
    var crack = [[0, 248], [180, 252], [220, 262], [256, 250], [300, 262], [340, 254], [512, 258]];
    var below = crack.concat([[512, 512], [0, 512]]), above = crack.concat([[512, 0], [0, 0]]);
    d.activeLayer = whole; sel(d, below); d.selection.clear(); d.selection.deselect();
    d.activeLayer = bottom; sel(d, above); d.selection.clear(); d.selection.deselect();
    bottom.visible = false; savePng(d, "marien_" + name + "_top");
    bottom.visible = true; whole.visible = false; savePng(d, "marien_" + name + "_bottom");
    d.close(SaveOptions.DONOTSAVECHANGES);
}

// 2. 반짝이 (흰색) — 4갈래 + 대각선 짧은 4갈래
function sparkle() {
    var d = doc("vfx_sparkle", 256, 256), cx = 128, cy = 128;
    var l = newLayer(d, "sparkle");
    sel(d, star(cx, cy, 4, 120, 12, -Math.PI / 2)); add(d, star(cx, cy, 4, 52, 8, -Math.PI / 4)); fill(d, C.white);
    sel(d, circ(cx, cy, 16)); fill(d, C.white);
    glowUnder(d, l, 10, C.white, 85);
    saveBoth(d, "marien_sparkle"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 3. 의료 십자 (흰색, 가장자리 살짝 어둡게)
function medCross() {
    var d = doc("vfx_cross", 256, 256), cx = 128, cy = 128;
    var l = newLayer(d, "cross");
    sel(d, plus(cx, cy, 100, 36)); fill(d, "d8efe4");
    sel(d, plus(cx, cy, 92, 28)); fill(d, C.white);
    sel(d, plus(cx - 6, cy - 6, 70, 10)); fill(d, C.white);
    glowUnder(d, l, 14, C.white, 80);
    saveBoth(d, "marien_cross"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 4. 육각 보호막 (흰색) — 원 안에 육각 격자, 가장자리로 갈수록 진함
function hexShield() {
    var d = doc("vfx_hex_shield", 512, 512), cx = 256, cy = 256, R = 30, Rmax = 226, i, j;
    var fillL = newLayer(d, "fill");
    sel(d, circ(cx, cy, Rmax)); d.selection.feather(30); fill(d, C.white, 14);
    var grid = newLayer(d, "grid");
    var dx = Math.sqrt(3) * R, dy = 1.5 * R;
    for (j = -9; j <= 9; j++) {
        for (i = -9; i <= 9; i++) {
            var x = cx + (i + (Math.abs(j) % 2) * 0.5) * dx, y = cy + j * dy;
            var dist = Math.sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            if (dist > Rmax - R * 0.6) continue;
            sel(d, hexagon(x, y, R - 1)); cut(d, hexagon(x, y, R - 5)); fill(d, C.white, Math.round(25 + 75 * Math.pow(dist / Rmax, 1.6)));
        }
    }
    var rim = newLayer(d, "rim");
    sel(d, circ(cx, cy, Rmax + 12)); cut(d, circ(cx, cy, Rmax + 2)); fill(d, C.white);
    sel(d, circ(cx, cy, Rmax - 4)); cut(d, circ(cx, cy, Rmax - 8)); fill(d, C.white, 60);
    glowUnder(d, rim, 12, C.white, 90);
    glowUnder(d, grid, 6, C.white, 50);
    saveBoth(d, "marien_hex_shield"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 5. 발밑 치유 문양 (흰색, Unity에서 세로로 납작하게 눌러 바닥에 깔기)
function healRing() {
    var d = doc("vfx_heal_ring", 1024, 1024), cx = 512, cy = 512, i;
    var l = newLayer(d, "ring");
    sel(d, circ(cx, cy, 490)); cut(d, circ(cx, cy, 468)); fill(d, C.white);
    sel(d, circ(cx, cy, 440)); cut(d, circ(cx, cy, 432)); fill(d, C.white);
    for (i = 0; i < 72; i++) { var major = i % 9 == 0; if (major) continue; sel(d, spoke(cx, cy, 404, 428, 2 * Math.PI * i / 72, 2.5)); fill(d, C.white, 80); }
    for (i = 0; i < 8; i++) { var p = pt(cx, cy, 418, 2 * Math.PI * i / 8); sel(d, plus(p[0], p[1], 30, 10)); fill(d, C.white); }
    sel(d, circ(cx, cy, 330)); cut(d, circ(cx, cy, 320)); fill(d, C.white);
    // 캡슐 6개가 바퀴살처럼
    for (i = 0; i < 6; i++) {
        var a = Math.PI / 6 + 2 * Math.PI * i / 6, q = pt(cx, cy, 228, a);
        sel(d, pill(q[0], q[1], 52, 150, a + Math.PI / 2)); cut(d, pill(q[0], q[1], 36, 134, a + Math.PI / 2)); fill(d, C.white);
        sel(d, pill(q[0], q[1], 24, 70, a + Math.PI / 2)); fill(d, C.white, 70);
    }
    sel(d, circ(cx, cy, 150)); cut(d, circ(cx, cy, 140)); fill(d, C.white);
    sel(d, plus(cx, cy, 110, 34)); cut(d, plus(cx, cy, 96, 20)); fill(d, C.white);
    sel(d, plus(cx, cy, 80, 12)); fill(d, C.white, 80);
    glowUnder(d, l, 16, C.white, 80);
    saveBoth(d, "marien_heal_ring"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 6. 보급 상자 (긴급 의료보급, 캡슐이 없을 때) — 정면, 황동 테두리 + 초록 십자
function crate() {
    var d = doc("vfx_supply_crate", 512, 512), cx = 256, i;
    var x0 = 96, x1 = 416, y0 = 150, y1 = 440;
    var l = newLayer(d, "crate");
    sel(d, rect(x0, y0, x1, y1)); fill(d, C.brassDark);
    sel(d, rect(x0 + 6, y0 + 6, x1 - 6, y1 - 6)); fill(d, C.brass);
    sel(d, rect(x0 + 22, y0 + 22, x1 - 22, y1 - 22)); fill(d, C.creamDark);
    sel(d, rect(x0 + 26, y0 + 26, x1 - 26, y1 - 26)); fill(d, C.cream);
    // 판자 줄
    for (i = 1; i < 4; i++) { var yy = y0 + 22 + (y1 - y0 - 44) * i / 4; sel(d, rect(x0 + 26, yy - 2, x1 - 26, yy + 1)); fill(d, C.creamDark, 70); }
    // 모서리 쇠판 + 리벳
    var cs = [[x0, y0], [x1 - 56, y0], [x0, y1 - 56], [x1 - 56, y1 - 56]];
    for (i = 0; i < 4; i++) {
        sel(d, rect(cs[i][0], cs[i][1], cs[i][0] + 56, cs[i][1] + 56)); fill(d, C.brassDark);
        sel(d, rect(cs[i][0] + 4, cs[i][1] + 4, cs[i][0] + 52, cs[i][1] + 52)); fill(d, C.brass);
        sel(d, circ(cs[i][0] + 28, cs[i][1] + 28, 8)); fill(d, C.brassDark);
        sel(d, circ(cs[i][0] + 26, cs[i][1] + 26, 3)); fill(d, C.brassLight);
    }
    // 앞면 초록 십자 (흰 원 안)
    sel(d, circ(cx, 295, 84)); fill(d, C.mintDark);
    sel(d, circ(cx, 295, 78)); fill(d, C.white);
    sel(d, plus(cx, 295, 58, 20)); fill(d, C.mint);
    sel(d, plus(cx - 4, 291, 48, 7)); fill(d, C.mintLight, 80);
    // 뚜껑 띠 + 손잡이
    sel(d, rect(x0 - 10, y0 - 22, x1 + 10, y0 + 10)); fill(d, C.brassDark);
    sel(d, rect(x0 - 6, y0 - 18, x1 + 6, y0 + 4)); fill(d, C.brass);
    sel(d, rect(x0 - 6, y0 - 18, x1 + 6, y0 - 12)); fill(d, C.brassLight);
    sel(d, rect(cx - 50, y0 - 60, cx + 50, y0 - 22)); cut(d, rect(cx - 36, y0 - 48, cx + 36, y0 - 22)); fill(d, C.brassDark);
    // 오른쪽 위 압력 밸브
    sel(d, rect(x1 - 70, y0 - 54, x1 - 46, y0 - 22)); fill(d, C.brassDark);
    sel(d, circ(x1 - 58, y0 - 62, 18)); fill(d, C.brassDark);
    sel(d, circ(x1 - 58, y0 - 62, 12)); fill(d, C.brassLight);
    glowUnder(d, l, 16, C.mint, 55);
    saveBoth(d, "marien_supply_crate"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 7. 증기 커튼 (검은 배경) — 세로로 흘러내리는 증기 띠
function curtain() {
    var d = app.documents.add(512, 1024, 72, "vfx_curtain", NewDocumentMode.RGB, DocumentFill.TRANSPARENT);
    var bg = newLayer(d, "black"); d.selection.selectAll(); fill(d, "000000");
    var l = newLayer(d, "steam");
    app.foregroundColor = col("ffffff"); app.backgroundColor = col("000000");
    l.applyClouds(); l.applyDifferenceClouds(); l.invert();
    l.adjustLevels(60, 230, 1.15, 0, 255);
    l.applyMotionBlur(90, 90);
    l.applyGaussianBlur(4);
    sel(d, rect(110, 30, 402, 1000)); d.selection.feather(90); d.selection.invert(); d.selection.clear(); d.selection.deselect();
    // 위쪽(커튼 봉)이 조금 더 진하게
    var top = newLayer(d, "top");
    sel(d, rect(70, 0, 442, 120)); d.selection.feather(60); fill(d, C.white, 35);
    saveBoth(d, "marien_curtain_black"); d.close(SaveOptions.DONOTSAVECHANGES);
}

for (var o = app.documents.length - 1; o >= 0; o--) if (app.documents[o].name.indexOf("vfx_") == 0) app.documents[o].close(SaveOptions.DONOTSAVECHANGES);
capsule("capsule", C.mint, C.mintLight, C.mintDark);
capsule("capsule_shield", C.sky, C.skyLight, C.skyDark);
sparkle();
medCross();
hexShield();
healRing();
crate();
curtain();
"ok";
