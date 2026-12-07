// 마리엔 카드 원화: 구급 캡슐 (파생 카드 d_capsule, 1400×2000). 2026-11-30
// PixAI 크레딧을 아끼려고 Photoshop 스크립트로 조립 (사용자 요청). 주문서 15번 구도: 캡슐이 주인공, 마리엔은 뒤에서 흐리게.
// 재료: 마리엔 = pixai/selected/10_cutin_idle.webp (흐리게 깔아서 확대해도 티 안 남)
//       캡슐 = 이 스크립트가 크게 다시 그림 (make_marien_vfx.jsx의 게임 fx_capsule과 같은 모양 · 색, 2배 크기 + 음영 조금 더)
//       증기 · 반짝이 · 십자 = 게임 이펙트 그림(Resources/Characters/Marien/fx_*)을 민트로 물들여 씀
// 결과: Art/Characters/Marien/card/marien_card_d_capsule.psd (레이어 그대로) + export/marien_card_d_capsule.png
// 실행: PowerShell에서 (New-Object -ComObject Photoshop.Application).DoJavaScriptFile("<이 파일>")
#target photoshop

var PROJ = "C:/unityAfterSchoolProject/SteamPunkCard/";
var ROOT = PROJ + "Art/Characters/Marien/";
var FX = PROJ + "MakeADeakGame/Assets/Resources/Characters/Marien/";
var W = 1400, H = 2000;
var G = [905, 650];   // 캡슐이 갈라지는 자리 (얼굴과 핵심은 카드 위쪽 55% 안)
var TILT = 24;        // 캡슐 기울기 (도, 시계 방향 = 윗부분이 오른쪽으로)
var CS = 2.0;         // 캡슐 크기 (fx_capsule 512 캔버스 기준 배율)
var FACE = [400, 640]; // 마리엔 얼굴(두 눈 가운데)을 놓을 자리
var C = { brass: "a0804c", brassLight: "d9b36a", brassDark: "6d5431",
          mint: "3fbf7f", mintLight: "8ff0c0", mintDark: "1f7a4f", mintPale: "c8f7e0",
          glass: "e8fff4", white: "ffffff", bg: "0f3b2f", bgDeep: "06201a" };

app.preferences.rulerUnits = Units.PIXELS;
app.displayDialogs = DialogModes.NO;

function pngOpt() { var o = new PNGSaveOptions(); o.compression = 6; return o; }
function col(hex) { var c = new SolidColor(); c.rgb.hexValue = hex; return c; }
function pt(cx, cy, r, a) { return [cx + r * Math.cos(a), cy + r * Math.sin(a)]; }
function circ(cx, cy, r) { var p = []; for (var i = 0; i < 128; i++) p.push(pt(cx, cy, r, 2 * Math.PI * i / 128)); return p; }
function ell(cx, cy, rx, ry) { var p = []; for (var i = 0; i < 128; i++) { var a = 2 * Math.PI * i / 128; p.push([cx + rx * Math.cos(a), cy + ry * Math.sin(a)]); } return p; }
function rect(x0, y0, x1, y1) { return [[x0, y0], [x1, y0], [x1, y1], [x0, y1]]; }
function pill(cx, cy, w, h) {
    var r = w / 2, p = [], i, a;
    for (i = 0; i <= 32; i++) { a = Math.PI + Math.PI * i / 32; p.push([cx + r * Math.cos(a), cy - h / 2 + r + r * Math.sin(a)]); }
    for (i = 0; i <= 32; i++) { a = Math.PI * i / 32; p.push([cx + r * Math.cos(a), cy + h / 2 - r + r * Math.sin(a)]); }
    return p;
}
function plus(cx, cy, L, hw) {
    return [[cx - hw, cy - L], [cx + hw, cy - L], [cx + hw, cy - hw], [cx + L, cy - hw], [cx + L, cy + hw], [cx + hw, cy + hw],
            [cx + hw, cy + L], [cx - hw, cy + L], [cx - hw, cy + hw], [cx - L, cy + hw], [cx - L, cy - hw], [cx - hw, cy - hw]];
}
function star(cx, cy, n, R, r, rot) {
    var p = []; for (var i = 0; i < n * 2; i++) p.push(pt(cx, cy, i % 2 == 0 ? R : r, (rot || 0) + Math.PI * i / n)); return p;
}
function sel(d, pts, type) { d.selection.select(pts, type || SelectionType.REPLACE); }
function cut(d, pts) { d.selection.select(pts, SelectionType.DIMINISH); }
function add(d, pts) { d.selection.select(pts, SelectionType.EXTEND); }
function fill(d, hex, op) { d.selection.fill(col(hex), ColorBlendMode.NORMAL, op || 100, false); d.selection.deselect(); }
function newLayer(d, name) { var l = d.artLayers.add(); l.name = name; d.activeLayer = l; return l; }
function px(v) { return (v && v.as) ? v.as("px") : v; }
function bnds(l) { var b = l.bounds; return [px(b[0]), px(b[1]), px(b[2]), px(b[3])]; }
function moveCenter(l, cx, cy) { var b = bnds(l); l.translate(cx - (b[0] + b[2]) / 2, cy - (b[1] + b[3]) / 2); }
// 레이어의 그려진 곳만 한 색으로 (투명도 유지)
function tint(d, l, hex, op) { d.activeLayer = l; d.selection.selectAll(); d.selection.fill(col(hex), ColorBlendMode.NORMAL, op, true); d.selection.deselect(); }
function glowUnder(d, l, radius, hex, op) {
    var g = l.duplicate(l, ElementPlacement.PLACEAFTER); g.name = l.name + "_glow";
    tint(d, g, hex, 100); g.applyGaussianBlur(radius); g.opacity = op; return g;
}
// 다른 그림 파일의 레이어를 카드 맨 위로 가져옴
function place(card, path, name) {
    var src = app.open(new File(path));
    var l = src.activeLayer;
    if (l.isBackgroundLayer) l.isBackgroundLayer = false;
    var dup = l.duplicate(card, ElementPlacement.PLACEATBEGINNING);
    src.close(SaveOptions.DONOTSAVECHANGES);
    app.activeDocument = card;
    dup.name = name;
    return dup;
}
// 정해진 순서로 같은 결과가 나오는 난수 (다시 돌려도 같은 그림)
var seed = 7;
function rnd() { seed = (seed * 9301 + 49297) % 233280; return seed / 233280; }
function rot(p, c, deg) {
    var a = deg * Math.PI / 180, cs = Math.cos(a), sn = Math.sin(a), out = [], i, dx, dy;
    for (i = 0; i < p.length; i++) { dx = p[i][0] - c[0]; dy = p[i][1] - c[1]; out.push([c[0] + dx * cs - dy * sn, c[1] + dx * sn + dy * cs]); }
    return out;
}

// ── 캡슐: 따로 그린 뒤 기울이고 위아래로 갈라서 카드로 옮김 ─────────────────────
function makeCapsule(card) {
    var s = CS, N = 1200, o = (N - 512 * s) / 2, i;
    var d = app.documents.add(N, N, 72, "capsule", NewDocumentMode.RGB, DocumentFill.TRANSPARENT);
    function T(p) { var r = []; for (var k = 0; k < p.length; k++) r.push([o + p[k][0] * s, o + p[k][1] * s]); return r; }
    var cx = 256, top = 56, bot = 456, Hh = bot - top, cy = (top + bot) / 2, Wd = 150;
    var body = newLayer(d, "capsule");
    // 유리관 (약 · 기포)
    sel(d, T(pill(cx, cy, Wd, Hh))); fill(d, C.mintDark);
    sel(d, T(pill(cx, cy, Wd - 10, Hh - 10))); fill(d, C.glass, 90);
    sel(d, T(rect(cx - 70, 214, cx + 70, 340))); fill(d, C.mint);
    sel(d, T(ell(cx, 214, 70, 9))); fill(d, C.mintLight);
    sel(d, T(rect(cx - 70, 300, cx + 70, 340))); fill(d, C.mintDark, 45);
    sel(d, T(rect(cx + 30, 214, cx + 70, 340))); fill(d, C.mintDark, 30); // 오른쪽 그늘
    var bub = [[226, 300, 9], [282, 286, 6], [248, 254, 5], [296, 320, 8], [214, 244, 4], [270, 318, 4]];
    for (i = 0; i < bub.length; i++) { sel(d, T(circ(bub[i][0], bub[i][1], bub[i][2]))); cut(d, T(circ(bub[i][0] - 2, bub[i][1] - 2, bub[i][2] * 0.45))); fill(d, C.mintLight, 85); }
    sel(d, T(plus(cx, 276, 30, 10))); fill(d, C.white, 95);
    // 황동 뚜껑 (위 · 아래) + 왼쪽 빛 · 오른쪽 그늘
    sel(d, T(pill(cx, cy, Wd, Hh))); cut(d, T(rect(0, 176, 512, 336))); fill(d, C.brassDark);
    sel(d, T(pill(cx, cy, Wd - 12, Hh - 12))); cut(d, T(rect(0, 170, 512, 342))); fill(d, C.brass);
    sel(d, T(pill(cx + 34, cy, 46, Hh - 40))); cut(d, T(rect(0, 168, 512, 344))); fill(d, C.brassDark, 45);
    sel(d, T(pill(cx - 22, cy, 34, Hh - 52))); cut(d, T(rect(0, 168, 512, 344))); fill(d, C.brassLight, 75);
    sel(d, T(pill(cx - 30, cy, 10, Hh - 90))); cut(d, T(rect(0, 160, 512, 352))); fill(d, C.white, 45);
    // 이음 띠 + 리벳
    sel(d, T(rect(cx - 79, 168, cx + 79, 184))); add(d, T(rect(cx - 79, 328, cx + 79, 344))); fill(d, C.brassDark);
    sel(d, T(rect(cx - 77, 171, cx + 77, 179))); add(d, T(rect(cx - 77, 333, cx + 77, 341))); fill(d, C.brassLight);
    for (i = -2; i <= 2; i++) {
        sel(d, T(circ(cx + i * 30, 120, 6))); add(d, T(circ(cx + i * 30, 392, 6))); fill(d, C.brassDark);
        sel(d, T(circ(cx + i * 30 - 2, 118, 2.5))); add(d, T(circ(cx + i * 30 - 2, 390, 2.5))); fill(d, C.brassLight);
    }
    // 위쪽 압력 꼭지
    sel(d, T(rect(cx - 16, 34, cx + 16, 62))); fill(d, C.brassDark);
    sel(d, T(rect(cx - 11, 37, cx + 11, 60))); fill(d, C.brass);
    sel(d, T(rect(cx - 26, 26, cx + 26, 38))); fill(d, C.brassDark);
    sel(d, T(rect(cx - 22, 28, cx + 22, 34))); fill(d, C.brassLight);
    // 유리 반사광
    sel(d, T(rect(cx - 52, 192, cx - 40, 322))); fill(d, C.white, 60);
    sel(d, T(rect(cx + 44, 200, cx + 50, 300))); fill(d, C.white, 30);
    glowUnder(d, body, 14 * s, C.mint, 70);
    d.mergeVisibleLayers();
    var whole = d.activeLayer;
    // 기울이기: 레이어 테두리 가운데를 축으로 돌므로, 갈라질 선도 같은 축으로 돌림
    var b = bnds(whole), c0 = [(b[0] + b[2]) / 2, (b[1] + b[3]) / 2];
    whole.rotate(TILT, AnchorPosition.MIDDLECENTER);
    var crack = T([[0, 248], [180, 252], [220, 262], [256, 250], [300, 262], [340, 254], [512, 258]]);
    var below = rot(crack.concat(T([[512, 560], [0, 560]])), c0, TILT);
    var above = rot(crack.concat(T([[512, -48], [0, -48]])), c0, TILT);
    var split = rot(T([[256, 256]]), c0, TILT)[0];
    var bottom = whole.duplicate(); bottom.name = "capsule_bottom";
    whole.name = "capsule_top";
    d.activeLayer = whole; sel(d, below); d.selection.clear(); d.selection.deselect();
    d.activeLayer = bottom; sel(d, above); d.selection.clear(); d.selection.deselect();
    // 위아래로 벌어짐 (캡슐 축 방향)
    var a = TILT * Math.PI / 180, ux = Math.sin(a), uy = -Math.cos(a);
    whole.translate(ux * 110, uy * 110);
    bottom.translate(-ux * 80, -uy * 80);
    // 카드로 옮김: 갈라진 자리(split)가 카드의 G에 오게
    var pieces = [bottom, whole], out = [], k, sb, nl, nb;
    for (k = 0; k < pieces.length; k++) {
        sb = bnds(pieces[k]);
        app.activeDocument = d;
        nl = pieces[k].duplicate(card, ElementPlacement.PLACEATBEGINNING);
        app.activeDocument = card;
        nb = bnds(nl);
        nl.translate(sb[0] + G[0] - split[0] - nb[0], sb[1] + G[1] - split[1] - nb[1]);
        out.push(nl);
    }
    d.close(SaveOptions.DONOTSAVECHANGES);
    app.activeDocument = card;
    return out;
}

function main() {
    var card = app.documents.add(W, H, 72, "card_d_capsule", NewDocumentMode.RGB, DocumentFill.TRANSPARENT);
    var i, l, a = TILT * Math.PI / 180, perp = [Math.cos(a), Math.sin(a)];

    // 1. 배경: 짙은 민트 + 캡슐 쪽에서 번지는 빛 + 아래쪽 어둡게
    var bg = newLayer(card, "bg");
    card.selection.selectAll(); fill(card, C.bg);
    l = newLayer(card, "bg_glow"); sel(card, ell(G[0] - 80, G[1] + 40, 760, 820)); fill(card, C.mint); l.applyGaussianBlur(240); l.opacity = 80;
    l = newLayer(card, "bg_glow_core"); sel(card, circ(G[0], G[1], 300)); fill(card, C.mintLight); l.applyGaussianBlur(170); l.opacity = 70;
    l = newLayer(card, "bg_bottom"); sel(card, rect(-100, 1350, W + 100, H + 100)); fill(card, C.bgDeep); l.applyGaussianBlur(180); l.opacity = 70;
    // 흐린 빛망울
    l = newLayer(card, "bokeh");
    for (i = 0; i < 16; i++) {
        var bx = 60 + rnd() * (W - 120), by = 80 + rnd() * 1300, br = 18 + rnd() * 60;
        sel(card, circ(bx, by, br)); fill(card, rnd() < 0.5 ? C.mintLight : C.mintPale, 20 + rnd() * 30);
    }
    l.applyGaussianBlur(7);

    // 2. 마리엔 (컷인 대기 그림을 2배로, 흐리게). 원본 그림 영역 x 120~842 · y 24~, 두 눈 가운데 (524, 316)
    var m = place(card, ROOT + "pixai/selected/10_cutin_idle.webp", "marien_blur");
    m.resize(200, 200, AnchorPosition.TOPLEFT);
    var mb = bnds(m);
    m.translate(FACE[0] - (mb[0] + (524 - 120) * 2), FACE[1] - (mb[1] + (316 - 24) * 2));
    m.applyGaussianBlur(7);
    l = newLayer(card, "haze"); card.selection.selectAll(); fill(card, C.mintPale, 100); l.blendMode = BlendMode.SCREEN; l.opacity = 16;
    l = newLayer(card, "marien_shade"); sel(card, rect(-100, 1250, W + 100, H + 100)); fill(card, C.bgDeep); l.applyGaussianBlur(200); l.opacity = 55;

    // 3. 갈라지는 자리의 빛 (빛살 + 둥근 빛)
    l = newLayer(card, "burst_rays"); sel(card, star(G[0], G[1], 14, 620, 46, 0.12)); fill(card, C.white, 100); l.applyGaussianBlur(16); l.opacity = 32;
    l = newLayer(card, "burst_core"); sel(card, circ(G[0], G[1], 170)); fill(card, C.mintLight); l.applyGaussianBlur(80); l.opacity = 90;
    l = newLayer(card, "burst_white"); sel(card, circ(G[0], G[1], 70)); fill(card, C.white); l.applyGaussianBlur(40); l.opacity = 85;

    // 4. 증기: 갈라진 틈에서 양옆으로 퍼짐. 캡슐 뒤에 깔아서 두 조각 사이 틈이 보이게 (11-30: 앞에 두니 캡슐이 증기에 묻혀 갈라진 게 안 보였음)
    var steams = [["fx_steam_1.png", 150, 0, 340, 80], ["fx_steam_2.png", -150, 10, 320, 78],
                  ["fx_steam_1.png", 290, 30, 230, 60], ["fx_steam_3.png", -280, 40, 220, 55]];
    for (i = 0; i < steams.length; i++) {
        var st = steams[i];
        l = place(card, FX + st[0], "steam_" + (i + 1));
        l.resize(st[3], st[3], AnchorPosition.MIDDLECENTER);
        moveCenter(l, G[0] + perp[0] * st[1], G[1] + perp[1] * st[1] + st[2]);
        tint(card, l, C.mintPale, 55);
        l.opacity = st[4];
    }

    // 5. 캡슐 (위아래 두 조각) + 틈에서 나오는 작은 증기 한 덩이
    makeCapsule(card);
    l = place(card, FX + "fx_steam_3.png", "steam_gap");
    l.resize(150, 150, AnchorPosition.MIDDLECENTER);
    moveCenter(l, G[0], G[1]);
    tint(card, l, C.mintPale, 40);
    l.opacity = 55;

    // 약 방울: 틈에서 양옆으로 튐
    l = newLayer(card, "droplets");
    for (i = 0; i < 12; i++) {
        var side = (i % 2 == 0) ? 1 : -1, dist = 120 + rnd() * 230, along = (rnd() - 0.5) * 120, dr = 6 + rnd() * 11;
        var dx = G[0] + perp[0] * dist * side + Math.sin(TILT * Math.PI / 180) * along;
        var dy = G[1] + perp[1] * dist * side - Math.cos(TILT * Math.PI / 180) * along;
        sel(card, circ(dx, dy, dr)); fill(card, i % 3 == 0 ? C.mintLight : C.mint, 95);
        sel(card, circ(dx - dr * 0.3, dy - dr * 0.3, dr * 0.35)); fill(card, C.white, 80);
    }
    glowUnder(card, l, 10, C.mintLight, 70);

    // 6. 반짝이 + 떠오르는 십자
    var sp = [[-210, -150, 70], [190, -230, 55], [260, 90, 45], [-120, 170, 40], [60, -330, 35], [-300, 20, 30], [340, -60, 32]];
    for (i = 0; i < sp.length; i++) {
        l = place(card, FX + "fx_sparkle.png", "sparkle_" + (i + 1));
        l.resize(sp[i][2], sp[i][2], AnchorPosition.MIDDLECENTER);
        moveCenter(l, G[0] + sp[i][0], G[1] + sp[i][1]);
        if (i % 2 == 1) tint(card, l, C.mintPale, 70);
    }
    l = place(card, FX + "fx_cross.png", "cross");
    l.resize(85, 85, AnchorPosition.MIDDLECENTER);
    moveCenter(l, G[0] - 190, G[1] - 250);
    glowUnder(card, l, 22, C.mintLight, 90);

    // 7. 가장자리 어둡게
    l = newLayer(card, "vignette"); card.selection.selectAll(); fill(card, "04140f");
    sel(card, ell(W / 2 + 60, 820, 820, 1050)); card.selection.feather(260); card.selection.clear(); card.selection.deselect();
    l.opacity = 55;

    // 저장
    var psd = new File(ROOT + "card/marien_card_d_capsule.psd"); psd.parent.create();
    card.saveAs(psd, new PhotoshopSaveOptions(), true, Extension.LOWERCASE);
    var png = new File(ROOT + "export/marien_card_d_capsule.png"); png.parent.create();
    card.saveAs(png, pngOpt(), true, Extension.LOWERCASE);
    card.close(SaveOptions.DONOTSAVECHANGES);
    return "ok";
}

var result;
try { result = main(); } catch (e) { result = "ERROR line " + e.line + ": " + e.message; }
result;
