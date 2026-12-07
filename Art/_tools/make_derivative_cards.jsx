// 파생 카드 원화 6장 (1400×2000). 2026-12-05
//   카스틸: 밀도 증가 (d_density, 빨강) — 화약이 꽉 압축돼 붉게 달아오른 탄약이 주인공
//   콜스틴: 진공관 5색 (d_tube_red / blue / green / yellow / purple) — 같은 구도에 색 표(TUBES)만 바꿔 5번 그림
// 구도는 make_marien_card_capsule.jsx(구급 캡슐)와 같은 원칙: 물건이 주인공(크게, 선명하게, 카드 위쪽에), 주인 캐릭터는 뒤에서 흐리게,
//   색은 카드 색으로 통일, 빛 · 빛망울 · 반짝이 · 가장자리 어둡게.
// 재료: 캐릭터 = Art/Characters/<이름>/export 의 컷인 그림 (흐리게 깔아서 확대해도 티 안 남)
//       물건(진공관 · 탄약) = 이 스크립트가 도형으로 크게 그림 (게임 이펙트 fx_tube_base / fx_warhead · fx_shell_casing 과 같은 모양 계열)
// 결과: Art/Characters/Castil/card/castil_card_d_density.psd, Art/Characters/Colstin/card/colstin_card_d_tube_<색>.psd (레이어 그대로)
//       Art/Characters/<이름>/export/<castil|colstin>_card_<id>.png → MakeADeakGame/Assets/Resources/Characters/<이름>/card_<id>.png 로 복사
// 실행: PowerShell에서 (New-Object -ComObject Photoshop.Application).DoJavaScriptFile("<이 파일>")
//       일부만 다시 만들려면 두 번째 인수로 id를 쉼표로: DoJavaScriptFile("<이 파일>", @("d_tube_red,d_density"))
//       난수 씨앗이 고정이라 다시 돌려도 같은 그림이 나옴. 이 파일은 UTF-8 BOM 포함으로 저장할 것 (한글 주석).
#target photoshop

var PROJ = "C:/unityAfterSchoolProject/SteamPunkCard/";
var ART = PROJ + "Art/Characters/";
var RES = PROJ + "MakeADeakGame/Assets/Resources/Characters/";
var W = 1400, H = 2000;

var BR = { brass: "a0804c", light: "d9b36a", dark: "6d5431", ink: "3a2a16",
           copper: "b87333", copperLight: "e09a5a", copperDark: "7a4a20",
           metal: "6f747c", metalDark: "3c4046", metalLight: "b4bac2", white: "ffffff" };

// 카드 색 표 (게임 카드 색 기준: 빨강 d8454a, 파랑 4a90e2, 초록 3fbf7f, 노랑 f2c230, 보라 9b6be0)
var PAL = {
    red:    { main: "d8454a", light: "ff8a84", dark: "8a1f28", pale: "ffd6d0", bg: "4a1418", bgDeep: "1e0709", ink: "3a0d12" },
    blue:   { main: "4a90e2", light: "9cc8ff", dark: "1f4f94", pale: "d6e9ff", bg: "12305c", bgDeep: "071428", ink: "0c2147" },
    green:  { main: "3fbf7f", light: "8ff0c0", dark: "1f7a4f", pale: "c8f7e0", bg: "0f3b2f", bgDeep: "06201a", ink: "0a2e22" },
    yellow: { main: "f2c230", light: "ffe58a", dark: "a87a10", pale: "fff4c8", bg: "4d3a0a", bgDeep: "211803", ink: "3d2c05" },
    purple: { main: "9b6be0", light: "c9a8ff", dark: "5a2fa0", pale: "e8dcff", bg: "2c1757", bgDeep: "120824", ink: "1f0f45" }
};
var TUBES = ["red", "blue", "green", "yellow", "purple"];

// 진공관 카드 구도 (5장 공통)
var TUBE = { at: [985, 640], tilt: 12, scale: 0.92,
             chr: "Colstin/export/colstin_cutin_idle.png", chrBox: [13, 57], chrEye: [345, 368], chrScale: 1.75, face: [340, 650] };
// 밀도 증가 카드 구도
var SHELL = { at: [900, 640], tilt: 18, scale: 0.9,
              chr: "Castil/export/castil_cutin_cast.png", chrBox: [0, 133], chrEye: [410, 425], chrScale: 1.6, face: [300, 700] };

var ONLY = "";
try { if (arguments && arguments.length > 0) ONLY = "," + String(arguments[0]) + ","; } catch (e0) {}
function wanted(id) { return ONLY == "" || ONLY.indexOf("," + id + ",") >= 0; }

var oldUnits = app.preferences.rulerUnits, oldDialogs = app.displayDialogs;
app.preferences.rulerUnits = Units.PIXELS;
app.displayDialogs = DialogModes.NO;
var OPENED = []; // 이 스크립트가 만든 문서 (오류가 나면 이것만 닫음)

function pngOpt() { var o = new PNGSaveOptions(); o.compression = 6; return o; }
function col(hex) { var c = new SolidColor(); c.rgb.hexValue = hex; return c; }
function pt(cx, cy, r, a) { return [cx + r * Math.cos(a), cy + r * Math.sin(a)]; }
function circ(cx, cy, r) { var p = []; for (var i = 0; i < 96; i++) p.push(pt(cx, cy, r, 2 * Math.PI * i / 96)); return p; }
function ell(cx, cy, rx, ry) { var p = []; for (var i = 0; i < 128; i++) { var a = 2 * Math.PI * i / 128; p.push([cx + rx * Math.cos(a), cy + ry * Math.sin(a)]); } return p; }
function rect(x0, y0, x1, y1) { return [[x0, y0], [x1, y0], [x1, y1], [x0, y1]]; }
function rrect(x0, y0, x1, y1, r) {
    var p = [], c = [[x1 - r, y0 + r, -0.5], [x1 - r, y1 - r, 0], [x0 + r, y1 - r, 0.5], [x0 + r, y0 + r, 1]], k, i;
    for (k = 0; k < 4; k++) for (i = 0; i <= 8; i++) p.push(pt(c[k][0], c[k][1], r, Math.PI * (c[k][2] + 0.5 * i / 8)));
    return p;
}
function pill(cx, cy, w, h) {
    var r = w / 2, p = [], i, a;
    for (i = 0; i <= 32; i++) { a = Math.PI + Math.PI * i / 32; p.push([cx + r * Math.cos(a), cy - h / 2 + r + r * Math.sin(a)]); }
    for (i = 0; i <= 32; i++) { a = Math.PI * i / 32; p.push([cx + r * Math.cos(a), cy + h / 2 - r + r * Math.sin(a)]); }
    return p;
}
function star(cx, cy, n, R, r, rot) {
    var p = []; for (var i = 0; i < n * 2; i++) p.push(pt(cx, cy, i % 2 == 0 ? R : r, (rot || 0) + Math.PI * i / n)); return p;
}
// 탄두 모양 (아래가 넓고 위가 둥글게 뾰족)
function ogive(cx, yBase, yTip, hw) {
    var p = [], n = 48, i, t, L = yBase - yTip;
    function w(t) { return hw * Math.pow(1 - Math.pow(t, 2.6), 0.55); }
    for (i = 0; i <= n; i++) { t = i / n; p.push([cx - w(t), yBase - L * t]); }
    for (i = n - 1; i >= 0; i--) { t = i / n; p.push([cx + w(t), yBase - L * t]); }
    return p;
}
// 오른쪽(+x)을 가리키는 ">" 모양. ang만큼 돌려서 (x, y)에 둠
function chevron(x, y, h, w, t, ang) {
    var q = [[h, 0], [-h, w], [-h - t, w], [h - t, 0], [-h - t, -w], [-h, -w]], cs = Math.cos(ang), sn = Math.sin(ang), p = [], i;
    for (i = 0; i < q.length; i++) p.push([x + q[i][0] * cs - q[i][1] * sn, y + q[i][0] * sn + q[i][1] * cs]);
    return p;
}
function seg(p, q, hw) {
    var dx = q[0] - p[0], dy = q[1] - p[1], L = Math.sqrt(dx * dx + dy * dy);
    if (L < 0.5) return null;
    var nx = -dy / L * hw, ny = dx / L * hw;
    return [[p[0] + nx, p[1] + ny], [q[0] + nx, q[1] + ny], [q[0] - nx, q[1] - ny], [p[0] - nx, p[1] - ny]];
}
function sel(d, pts, type) { d.selection.select(pts, type || SelectionType.REPLACE); }
function cut(d, pts) { d.selection.select(pts, SelectionType.DIMINISH); }
function add(d, pts) { d.selection.select(pts, SelectionType.EXTEND); }
// 선택이 비었으면(= 도형이 캔버스 밖) 아무것도 안 함. 빈 선택에 fill을 하면 레이어 전체가 칠해지므로 꼭 확인
function hasSel(d) { try { var b = d.selection.bounds; return px(b[2]) > px(b[0]); } catch (e) { return false; } }
function fill(d, hex, op) { if (!hasSel(d)) return; d.selection.fill(col(hex), ColorBlendMode.NORMAL, op || 100, false); d.selection.deselect(); }
// 꺾은선을 굵기 hw로 선택 (마디는 둥글게)
function stroke(d, pts, hw, first) {
    var started = !first, i, q;
    for (i = 0; i + 1 < pts.length; i++) {
        q = seg(pts[i], pts[i + 1], hw);
        if (q == null) continue;
        if (!started) { sel(d, q); started = true; } else add(d, q);
        add(d, circ(pts[i][0], pts[i][1], hw)); add(d, circ(pts[i + 1][0], pts[i + 1][1], hw));
    }
}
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
// 지금 레이어의 그려진 곳을 선택
function selTrans() {
    var d = new ActionDescriptor(), r = new ActionReference(), r2 = new ActionReference();
    r.putProperty(charIDToTypeID("Chnl"), charIDToTypeID("fsel"));
    d.putReference(charIDToTypeID("null"), r);
    r2.putEnumerated(charIDToTypeID("Chnl"), charIDToTypeID("Chnl"), charIDToTypeID("Trsp"));
    d.putReference(charIDToTypeID("T   "), r2);
    executeAction(charIDToTypeID("setd"), d, DialogModes.NO);
}
// 레이어 바깥 테두리에 굵은 외곽선 (아래에 깔고 합침)
function outline(d, l, w, hex) {
    d.activeLayer = l; selTrans(); d.selection.expand(new UnitValue(w, "px"));
    var o = newLayer(d, "outline"); o.move(l, ElementPlacement.PLACEAFTER);
    d.activeLayer = o; d.selection.fill(col(hex), ColorBlendMode.NORMAL, 100, false); d.selection.deselect();
    return o;
}
// 다른 그림 파일의 레이어를 카드 맨 위로 가져옴
function place(card, path, name) {
    var f = new File(path);
    if (!f.exists) throw new Error("no file: " + path);
    var src = app.open(f);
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

// 따로 그린 물건 문서(d)를 한 장으로 합쳐 외곽선을 두르고, 기울여서 카드로 옮김.
// 돌아오는 값: map(p) = 물건 문서의 좌표 p가 카드에서 어디인지
function finishObject(d, card, name, inkHex, outW, at, tilt) {
    d.mergeVisibleLayers();
    var whole = d.activeLayer; whole.name = name;
    outline(d, whole, outW, inkHex);
    d.mergeVisibleLayers();
    whole = d.activeLayer; whole.name = name;
    var b = bnds(whole), c0 = [(b[0] + b[2]) / 2, (b[1] + b[3]) / 2];
    whole.rotate(tilt, AnchorPosition.MIDDLECENTER); // 레이어 테두리 가운데(c0)를 축으로 돎
    var sb = bnds(whole);
    var nl = whole.duplicate(card, ElementPlacement.PLACEATBEGINNING);
    app.activeDocument = card;
    var nb = bnds(nl);
    nl.translate(sb[0] + at[0] - c0[0] - nb[0], sb[1] + at[1] - c0[1] - nb[1]);
    d.close(SaveOptions.DONOTSAVECHANGES); OPENED.pop();
    app.activeDocument = card;
    return { layer: nl, map: function (p) { var q = rot([p], c0, tilt)[0]; return [q[0] + at[0] - c0[0], q[1] + at[1] - c0[1]]; } };
}

// ── 진공관: 유리 벌브(안이 카드 색으로 빛남) + 전극판 · 그리드 · 필라멘트 + 황동 소켓과 핀 ─────────────
// fx_tube_base(256×512)와 같은 모양 계열을 900×1240 기준으로 크게 다시 그림
function makeTube(card, P, at, tilt, s) {
    var Wd = 900, Hd = 1240, cx = 450, i, l;
    var d = app.documents.add(Math.round(Wd * s), Math.round(Hd * s), 72, "tube", NewDocumentMode.RGB, DocumentFill.TRANSPARENT);
    OPENED.push(d);
    function T(p) { var r = []; for (var k = 0; k < p.length; k++) r.push([p[k][0] * s, p[k][1] * s]); return r; }
    function F(pts, hex, op) { sel(d, T(pts)); fill(d, hex, op); }
    function SF(pts, fe, hex, op) { sel(d, T(pts)); d.selection.feather(fe * s); fill(d, hex, op); }
    var bulbOut = pill(cx, 470, 400, 780), bulbIn = pill(cx, 470, 372, 752);

    // 위 꼭지 (유리를 봉한 자리)
    newLayer(d, "tip");
    F(pill(cx, 84, 64, 116), P.ink);
    F(pill(cx, 86, 40, 94), P.main);
    F(pill(cx - 8, 72, 10, 44), P.pale, 75);

    // 유리 벌브: 어두운 카드 색 바탕 + 가운데로 갈수록 밝게
    l = newLayer(d, "glass");
    F(bulbOut, P.ink);
    F(bulbIn, P.dark);
    SF(ell(cx, 470, 178, 345), 60, P.main, 100);
    SF(ell(cx, 466, 96, 250), 46, P.light, 80);
    sel(d, T(bulbOut)); d.selection.invert(); d.selection.clear(); d.selection.deselect();
    sel(d, T(bulbOut)); cut(d, T(bulbIn)); fill(d, P.ink);
    // 위쪽 은빛 게터 (유리 안쪽에 증착된 금속)
    sel(d, T(bulbIn)); cut(d, T(rect(0, 196, Wd, Hd))); fill(d, "e4eaf1", 50);
    sel(d, T(bulbIn)); cut(d, T(rect(0, 196, Wd, Hd))); cut(d, T(ell(cx, 120, 150, 70))); fill(d, P.dark, 35);
    // 아래 유리 기둥 (전극 다리가 모이는 곳)
    F([[cx - 64, 690], [cx + 64, 690], [cx + 104, 812], [cx - 104, 812]], P.dark, 70);
    F([[cx - 50, 700], [cx - 36, 700], [cx - 60, 806], [cx - 80, 806]], P.light, 40);

    // 전극: 위아래 가로대 + 양쪽 전극판 + 그리드 선 + 다리
    newLayer(d, "electrodes");
    var legs = [-80, -28, 28, 80];
    for (i = 0; i < legs.length; i++) { F(rect(cx + legs[i] - 6, 676, cx + legs[i] + 6, 806), P.ink, 90); F(rect(cx + legs[i] - 2, 680, cx + legs[i] + 1, 806), BR.metalLight, 70); }
    for (i = 314; i <= 628; i += 31) { F(rect(cx - 60, i, cx + 60, i + 6), P.ink, 55); }
    var sides = [-1, 1];
    for (i = 0; i < 2; i++) {
        var sx = cx + sides[i] * 82;
        F(rect(sx - 26, 276, sx + 26, 660), P.ink);
        F(rect(sx - 17, 276, sx + 17, 660), BR.metal);
        F(rect(sx - 17, 276, sx - 6, 660), BR.metalLight, 85);
        F(rect(sx + 8, 276, sx + 17, 660), BR.metalDark, 70);
    }
    var bars = [264, 664];
    for (i = 0; i < 2; i++) {
        F(rrect(cx - 132, bars[i] - 18, cx + 132, bars[i] + 18, 9), P.ink);
        F(rect(cx - 123, bars[i] - 9, cx + 123, bars[i] + 9), BR.metal);
        F(rect(cx - 123, bars[i] - 9, cx + 123, bars[i] - 3), BR.metalLight, 90);
        F(circ(cx - 104, bars[i], 5), P.ink, 80); F(circ(cx + 104, bars[i], 5), P.ink, 80);
    }

    // 필라멘트: 흰 지그재그 + 번지는 빛
    l = newLayer(d, "filament");
    var fil = [], n = 12;
    for (i = 0; i <= n; i++) fil.push([cx + ((i % 2) ? 24 : -24), 304 + 320 * i / n]);
    stroke(d, T(fil), 4.5 * s, true); add(d, T(rect(cx - 4, 282, cx + 4, 306))); add(d, T(rect(cx - 4, 622, cx + 4, 646))); fill(d, BR.white);
    glowUnder(d, l, 12 * s, P.pale, 100);
    glowUnder(d, l, 26 * s, P.pale, 55);

    // 전극 위로 덮이는 빛 (벌브 안이 빛나 보이게)
    l = newLayer(d, "inner_glow");
    SF(ell(cx, 466, 150, 260), 70, P.light, 100);
    sel(d, T(bulbIn)); d.selection.invert(); d.selection.clear(); d.selection.deselect();
    l.blendMode = BlendMode.SCREEN; l.opacity = 28;

    // 유리 반사광
    newLayer(d, "glass_shine");
    F(pill(cx - 138, 420, 26, 430), BR.white, 60);
    F(pill(cx - 104, 330, 9, 190), BR.white, 38);
    F(pill(cx + 150, 520, 12, 280), BR.white, 26);
    F(ell(cx - 66, 138, 58, 20), BR.white, 55);

    // 구리 핀
    newLayer(d, "pins");
    var pins = [-150, -50, 50, 150];
    for (i = 0; i < pins.length; i++) {
        F(rrect(cx + pins[i] - 17, 1040, cx + pins[i] + 17, 1178, 14), BR.ink);
        F(rrect(cx + pins[i] - 9, 1040, cx + pins[i] + 9, 1170, 8), BR.copper);
        F(rect(cx + pins[i] - 7, 1064, cx + pins[i] - 2, 1160), BR.copperLight);
        F(rect(cx + pins[i] + 4, 1064, cx + pins[i] + 9, 1162), BR.copperDark, 70);
    }
    // 황동 소켓: 몸통(홈 + 카드 색 띠와 표시등) + 위 테 + 아래 테
    newLayer(d, "socket");
    F(rect(cx - 212, 826, cx + 212, 1036), BR.ink);
    F(rect(cx - 203, 830, cx + 203, 1030), BR.brass);
    F(rect(cx - 203, 866, cx + 203, 872), BR.dark, 85);
    F(rect(cx - 203, 990, cx + 203, 996), BR.dark, 85); F(rect(cx - 203, 1010, cx + 203, 1016), BR.dark, 85);
    F(rect(cx - 203, 886, cx + 203, 974), BR.ink);
    F(rect(cx - 203, 893, cx + 203, 967), P.main);
    F(rect(cx - 203, 893, cx + 203, 902), P.light, 80);
    F(rect(cx - 203, 956, cx + 203, 967), P.dark, 70);
    F(rect(cx - 176, 830, cx - 142, 1030), BR.light, 60);
    F(rect(cx - 168, 836, cx - 160, 1024), BR.white, 40);
    F(rect(cx + 104, 830, cx + 203, 1030), BR.dark, 40);
    F(rect(cx + 160, 830, cx + 203, 1030), BR.dark, 40);
    F(circ(cx, 930, 40), BR.ink); F(circ(cx, 930, 32), BR.light); F(circ(cx, 930, 24), P.ink);
    F(circ(cx, 930, 19), P.light); SF(circ(cx - 2, 928, 9), 5, BR.white, 90); F(circ(cx - 7, 922, 4.5), BR.white);
    // 위 테 + 리벳
    F(rrect(cx - 238, 778, cx + 238, 846, 10), BR.ink);
    F(rect(cx - 229, 787, cx + 229, 837), BR.brass);
    F(rect(cx - 229, 787, cx + 229, 801), BR.light);
    F(rect(cx - 229, 827, cx + 229, 837), BR.dark, 80);
    F(rect(cx + 150, 801, cx + 229, 827), BR.dark, 35);
    for (i = -2; i <= 2; i++) { F(circ(cx + i * 88, 815, 9), BR.ink); F(circ(cx + i * 88 - 2, 813, 4.5), BR.light); }
    // 아래 테
    F(rrect(cx - 226, 1022, cx + 226, 1068, 9), BR.ink);
    F(rect(cx - 217, 1030, cx + 217, 1060), BR.dark);
    F(rect(cx - 217, 1030, cx + 217, 1040), BR.brass);
    F(rect(cx - 180, 1030, cx - 146, 1040), BR.light);

    var o = finishObject(d, card, "tube", P.ink, 8 * s, at, tilt);
    return { layer: o.layer, bulb: o.map(T([[cx, 466]])[0]), top: o.map(T([[cx, 60]])[0]), jewel: o.map(T([[cx, 930]])[0]) };
}

// ── 탄약: 황동 탄피(빨강 띠) + 붉게 달아오른 탄두 + 탄두를 조이는 황동 압축 고리 두 개 ─────────────
function makeShell(card, P, at, tilt, s) {
    var Wd = 900, Hd = 1260, cx = 450, i, l;
    var d = app.documents.add(Math.round(Wd * s), Math.round(Hd * s), 72, "shell", NewDocumentMode.RGB, DocumentFill.TRANSPARENT);
    OPENED.push(d);
    function T(p) { var r = []; for (var k = 0; k < p.length; k++) r.push([p[k][0] * s, p[k][1] * s]); return r; }
    function F(pts, hex, op) { sel(d, T(pts)); fill(d, hex, op); }
    function SF(pts, fe, hex, op) { sel(d, T(pts)); d.selection.feather(fe * s); fill(d, hex, op); }
    function tri(x, y, z, dir) { return [[x - dir * z, y - z * 0.8], [x + dir * z, y], [x - dir * z, y + z * 0.8]]; }
    var CORE = [cx, 345];
    var headOut = ogive(cx, 570, 56, 166), headIn = ogive(cx, 570, 72, 154);

    // 탄두: 어두운 빨강 → 가운데로 갈수록 주황 · 노랑 · 흰색 (압축돼 달아오른 화약)
    newLayer(d, "warhead");
    F(headOut, P.ink);
    F(headIn, "9c1c26");
    SF(ell(cx, 350, 124, 236), 50, "e23a34", 100);
    SF(ell(cx, 348, 88, 176), 40, "ff7a35", 95);
    SF(ell(cx, 346, 54, 112), 28, "ffd070", 95);
    SF(circ(cx, 345, 30), 14, BR.white, 92);
    sel(d, T(headOut)); d.selection.invert(); d.selection.clear(); d.selection.deselect();
    sel(d, T(headOut)); cut(d, T(headIn)); fill(d, P.ink);
    // 달아오른 금 (가운데에서 바깥으로)
    var cr = [[[-8, -70], [-30, -120], [-18, -168], [-40, -214]], [[10, 66], [34, 104], [22, 150], [44, 196]],
              [[-60, 20], [-96, 44], [-112, 92]], [[62, -24], [98, -52], [106, -100]]];
    for (i = 0; i < cr.length; i++) {
        var cp = [[CORE[0], CORE[1]]], k;
        for (k = 0; k < cr[i].length; k++) cp.push([CORE[0] + cr[i][k][0], CORE[1] + cr[i][k][1]]);
        stroke(d, T(cp), 3 * s, true); fill(d, "ffe9a8", 85);
    }
    F(pill(cx - 104, 420, 16, 170), BR.white, 34);
    F(pill(cx - 52, 150, 10, 70), BR.white, 40);

    // 탄피
    newLayer(d, "case");
    F(rrect(cx - 196, 548, cx + 196, 1104, 12), BR.ink);
    F(rect(cx - 186, 558, cx + 186, 1096), BR.brass);
    F(rect(cx - 186, 558, cx + 186, 590), BR.light);
    F(rect(cx - 186, 590, cx + 186, 598), BR.ink, 70);
    F(rect(cx - 152, 598, cx - 108, 1096), BR.light, 85);
    F(rect(cx - 140, 610, cx - 130, 1084), BR.white, 45);
    F(rect(cx + 80, 598, cx + 186, 1096), BR.dark, 45);
    F(rect(cx + 142, 598, cx + 186, 1096), BR.dark, 45);
    // 빨강 띠 + 응집 무늬 (가운데 점으로 모이는 화살촉)
    F(rect(cx - 186, 716, cx + 186, 828), BR.ink);
    F(rect(cx - 186, 725, cx + 186, 819), P.main);
    F(rect(cx - 152, 725, cx - 108, 819), P.light, 70);
    F(rect(cx + 80, 725, cx + 186, 819), P.dark, 50);
    F(tri(cx - 112, 772, 20, 1), P.pale); F(tri(cx - 62, 772, 20, 1), P.pale);
    F(tri(cx + 112, 772, 20, -1), P.pale); F(tri(cx + 62, 772, 20, -1), P.pale);
    F(circ(cx, 772, 15), P.pale);
    F(rect(cx - 186, 1012, cx + 186, 1022), BR.ink, 65);
    F(rect(cx - 186, 1022, cx + 186, 1028), BR.light, 60);
    // 홈 + 밑테
    F(rect(cx - 168, 1098, cx + 168, 1142), BR.ink);
    F(rect(cx - 159, 1100, cx + 159, 1138), BR.dark);
    F(rect(cx - 130, 1100, cx - 100, 1138), BR.brass, 80);
    F(rrect(cx - 218, 1130, cx + 218, 1202, 13), BR.ink);
    F(rrect(cx - 208, 1140, cx + 208, 1192, 7), BR.brass);
    F(rect(cx - 202, 1142, cx + 202, 1154), BR.light);
    F(rect(cx - 202, 1180, cx + 202, 1190), BR.dark, 75);
    F(rect(cx + 110, 1154, cx + 202, 1180), BR.dark, 40);

    // 압축 고리: 양 끝 조임 나사 + 띠 + 안쪽을 가리키는 세모 홈
    newLayer(d, "rings");
    function ring(yc, hw, h) {
        var e, x;
        for (e = -1; e <= 1; e += 2) {
            x = cx + e * (hw + 14);
            F(rrect(x - 30, yc - h / 2 - 9, x + 30, yc + h / 2 + 9, 8), BR.ink);
            F(rect(x - 21, yc - h / 2, x + 21, yc + h / 2), BR.brass);
            F(rect(x - 21, yc - h / 2, x + 21, yc - h / 2 + 9), BR.light);
            F(circ(x + e * 4, yc + 3, 13), BR.ink); F(circ(x + e * 4, yc + 3, 8.5), BR.light);
            F(rect(x + e * 4 - 8, yc + 1, x + e * 4 + 8, yc + 5), BR.ink);
        }
        F(rrect(cx - hw, yc - h / 2, cx + hw, yc + h / 2, 9), BR.ink);
        F(rect(cx - hw + 9, yc - h / 2 + 9, cx + hw - 9, yc + h / 2 - 9), BR.brass);
        F(rect(cx - hw + 9, yc - h / 2 + 9, cx + hw - 9, yc - h / 2 + 19), BR.light);
        F(rect(cx - hw + 9, yc + h / 2 - 18, cx + hw - 9, yc + h / 2 - 9), BR.dark, 80);
        F(rect(cx - hw + 30, yc - h / 2 + 9, cx - hw + 52, yc + h / 2 - 9), BR.white, 35);
        F(rect(cx + hw * 0.45, yc - h / 2 + 9, cx + hw - 9, yc + h / 2 - 9), BR.dark, 40);
        F(tri(cx - hw * 0.42, yc + 2, 11, 1), BR.ink, 85); F(tri(cx + hw * 0.42, yc + 2, 11, -1), BR.ink, 85);
    }
    ring(210, 140, 58);
    ring(470, 181, 66);

    // 달아오른 빛이 고리 · 탄피에 비침 (그려진 곳에만)
    d.mergeVisibleLayers();
    var body = d.activeLayer; body.name = "shell";
    l = newLayer(d, "heat");
    SF(ell(cx, 345, 190, 250), 70, "ff6a3a", 100);
    d.activeLayer = body; selTrans(); d.activeLayer = l; d.selection.invert(); d.selection.clear(); d.selection.deselect();
    l.blendMode = BlendMode.SCREEN; l.opacity = 42;

    var o = finishObject(d, card, "shell", P.ink, 8 * s, at, tilt);
    return { layer: o.layer, core: o.map(T([CORE])[0]), tip: o.map(T([[cx, 56]])[0]) };
}

// ── 카드 공통 부분 ─────────────────────────────────────────────────────────────
// 배경: 짙은 카드 색 + 물건 쪽에서 번지는 빛 + 아래쪽 어둡게 + 흐린 빛망울
function background(card, P, B) {
    var l, i;
    newLayer(card, "bg"); card.selection.selectAll(); fill(card, P.bg);
    l = newLayer(card, "bg_glow"); sel(card, ell(B[0] - 80, B[1] + 60, 760, 820)); fill(card, P.main); l.applyGaussianBlur(240); l.opacity = 80;
    l = newLayer(card, "bg_glow_core"); sel(card, circ(B[0], B[1], 300)); fill(card, P.light); l.applyGaussianBlur(170); l.opacity = 70;
    l = newLayer(card, "bg_bottom"); sel(card, rect(-100, 1350, W + 100, H + 100)); fill(card, P.bgDeep); l.applyGaussianBlur(180); l.opacity = 70;
    l = newLayer(card, "bokeh");
    for (i = 0; i < 16; i++) {
        var bx = 60 + rnd() * (W - 120), by = 80 + rnd() * 1300, br = 18 + rnd() * 60;
        sel(card, circ(bx, by, br)); fill(card, rnd() < 0.5 ? P.light : P.pale, 20 + rnd() * 30);
    }
    l.applyGaussianBlur(7);
}
// 주인 캐릭터: 컷인 그림을 키워서 한쪽에 흐리게 + 카드 색으로 물들임
function character(card, P, K, tintOp) {
    var m = place(card, ART + K.chr, "character_blur"), l;
    m.resize(K.chrScale * 100, K.chrScale * 100, AnchorPosition.TOPLEFT);
    var mb = bnds(m);
    m.translate(K.face[0] - (mb[0] + (K.chrEye[0] - K.chrBox[0]) * K.chrScale), K.face[1] - (mb[1] + (K.chrEye[1] - K.chrBox[1]) * K.chrScale));
    m.applyGaussianBlur(7);
    l = newLayer(card, "color_unify"); card.selection.selectAll(); fill(card, P.main); l.blendMode = BlendMode.COLORBLEND; l.opacity = tintOp;
    l = newLayer(card, "haze"); card.selection.selectAll(); fill(card, P.pale); l.blendMode = BlendMode.SCREEN; l.opacity = 14;
    l = newLayer(card, "character_shade"); sel(card, rect(-100, 1250, W + 100, H + 100)); fill(card, P.bgDeep); l.applyGaussianBlur(200); l.opacity = 55;
}
// 네 갈래 반짝이 여러 개를 한 레이어에. list = [[x, y, 크기], ...]
function sparkles(card, list, glowHex) {
    var l = newLayer(card, "sparkles"), i, s;
    for (i = 0; i < list.length; i++) {
        s = list[i];
        sel(card, star(s[0], s[1], 4, s[2], s[2] * 0.085, 0));
        add(card, star(s[0], s[1], 4, s[2] * 0.4, s[2] * 0.085, Math.PI / 4));
        add(card, circ(s[0], s[1], s[2] * 0.14));
        fill(card, BR.white);
    }
    glowUnder(card, l, 9, glowHex, 90);
    return l;
}
function vignette(card, P, B) {
    var l = newLayer(card, "vignette"); card.selection.selectAll(); fill(card, P.bgDeep);
    sel(card, ell(W / 2 + 60, 820, 820, 1050)); card.selection.feather(260); card.selection.clear(); card.selection.deselect();
    l.opacity = 55;
}
function saveCard(card, who, lower, id) {
    var psd = new File(ART + who + "/card/" + lower + "_card_" + id + ".psd"); psd.parent.create();
    card.saveAs(psd, new PhotoshopSaveOptions(), true, Extension.LOWERCASE);
    var png = new File(ART + who + "/export/" + lower + "_card_" + id + ".png"); png.parent.create();
    card.saveAs(png, pngOpt(), true, Extension.LOWERCASE);
    card.close(SaveOptions.DONOTSAVECHANGES); OPENED.pop();
    var dst = new File(RES + who + "/card_" + id + ".png");
    if (!png.copy(dst)) throw new Error("copy failed: " + dst.fsName);
}

// ── 콜스틴: 진공관 (색 이름만 바꿔 5번) ───────────────────────────────────────────
function tubeCard(name) {
    var P = PAL[name], K = TUBE, i, l;
    seed = 7;
    var card = app.documents.add(W, H, 72, "card_d_tube_" + name, NewDocumentMode.RGB, DocumentFill.TRANSPARENT);
    OPENED.push(card);
    // 벌브 가운데가 올 자리를 미리 셈 (배경 빛을 거기에 맞춤). 진공관을 그린 뒤 실제 값으로 다시 받음
    var B = [K.at[0] + 25, K.at[1] - 120];
    background(card, P, B);
    character(card, P, K, 62);

    // 벌브 뒤의 빛 (빛살 + 둥근 빛)
    l = newLayer(card, "burst_rays"); sel(card, star(B[0], B[1], 14, 640, 46, 0.12)); fill(card, BR.white); l.applyGaussianBlur(16); l.opacity = 30;
    l = newLayer(card, "burst_core"); sel(card, circ(B[0], B[1], 250)); fill(card, P.light); l.applyGaussianBlur(90); l.opacity = 90;
    l = newLayer(card, "burst_white"); sel(card, circ(B[0], B[1], 120)); fill(card, BR.white); l.applyGaussianBlur(60); l.opacity = 60;

    var t = makeTube(card, P, K.at, K.tilt, K.scale);
    B = t.bulb;
    glowUnder(card, t.layer, 34, P.light, 80);
    // 벌브 앞으로 번지는 빛
    l = newLayer(card, "bulb_bloom"); sel(card, ell(B[0], B[1], 150, 250)); fill(card, P.light); l.applyGaussianBlur(110); l.blendMode = BlendMode.SCREEN; l.opacity = 26;

    // 떠오르는 빛 알갱이
    l = newLayer(card, "motes");
    for (i = 0; i < 14; i++) {
        var a = rnd() * Math.PI * 2, dist = 250 + rnd() * 260, dr = 5 + rnd() * 10;
        var dx = B[0] + Math.cos(a) * dist * 0.9, dy = B[1] + Math.sin(a) * dist - 40;
        sel(card, circ(dx, dy, dr)); fill(card, i % 3 == 0 ? P.pale : P.light, 95);
        sel(card, circ(dx - dr * 0.3, dy - dr * 0.3, dr * 0.35)); fill(card, BR.white, 85);
    }
    glowUnder(card, l, 10, P.light, 80);
    sparkles(card, [[B[0] - 190, B[1] - 330, 62], [B[0] + 215, B[1] - 150, 46], [B[0] + 150, B[1] + 330, 40], [B[0] - 300, B[1] + 20, 34],
                    [B[0] + 300, B[1] + 200, 30], [B[0] - 120, B[1] + 420, 28], [t.top[0] + 70, t.top[1] + 40, 44]], P.pale);
    vignette(card, P, B);
    saveCard(card, "Colstin", "colstin", "d_tube_" + name);
}

// ── 카스틸: 밀도 증가 ──────────────────────────────────────────────────────────
function densityCard() {
    var P = PAL.red, K = SHELL, i, l, a, r;
    seed = 11;
    var card = app.documents.add(W, H, 72, "card_d_density", NewDocumentMode.RGB, DocumentFill.TRANSPARENT);
    OPENED.push(card);
    var B = [K.at[0] + 78, K.at[1] - 235];
    background(card, P, B);
    character(card, P, K, 28);

    // 탄두 뒤의 빛
    l = newLayer(card, "burst_core"); sel(card, circ(B[0], B[1], 260)); fill(card, "ff8a5a"); l.applyGaussianBlur(100); l.opacity = 90;
    l = newLayer(card, "burst_white"); sel(card, circ(B[0], B[1], 120)); fill(card, "ffe9c0"); l.applyGaussianBlur(60); l.opacity = 70;

    var sh = makeShell(card, P, K.at, K.tilt, K.scale);
    B = sh.core;
    // 안쪽으로 모이는 빛줄기 (바깥이 넓고 탄두 쪽이 뾰족) — 탄약 뒤에 깖
    l = newLayer(card, "converge_rays");
    for (i = 0; i < 18; i++) {
        a = 2 * Math.PI * i / 18 + 0.1; r = (i % 2) ? 520 : 620;
        sel(card, [pt(B[0], B[1], r, a - 0.02), pt(B[0], B[1], r, a + 0.02), pt(B[0], B[1], 215, a)]); fill(card, P.pale, 100);
    }
    l.applyGaussianBlur(6); l.opacity = 26;
    l.move(sh.layer, ElementPlacement.PLACEAFTER);
    // 조여드는 고리 두 겹 (탄약 뒤)
    l = newLayer(card, "squeeze_rings");
    sel(card, circ(B[0], B[1], 372)); cut(card, circ(B[0], B[1], 362)); fill(card, P.pale, 100);
    sel(card, circ(B[0], B[1], 292)); cut(card, circ(B[0], B[1], 278)); fill(card, "ffe9c0", 100);
    l.applyGaussianBlur(3); l.opacity = 42;
    l.move(sh.layer, ElementPlacement.PLACEAFTER);
    glowUnder(card, sh.layer, 34, "ff7a5a", 85);
    l = newLayer(card, "core_bloom"); sel(card, circ(B[0], B[1], 150)); fill(card, "ffb070"); l.applyGaussianBlur(100); l.blendMode = BlendMode.SCREEN; l.opacity = 50;

    // 응집: 양옆에서 탄두로 모이는 화살촉 세 겹 (탄약 축과 직각 방향)
    var ta = K.tilt * Math.PI / 180, perp = [Math.cos(ta), Math.sin(ta)];
    l = newLayer(card, "chevrons");
    var ch = [[345, 54, 28], [283, 44, 24], [230, 34, 20]], e;
    for (e = -1; e <= 1; e += 2) for (i = 0; i < ch.length; i++) {
        var cxp = B[0] + perp[0] * ch[i][0] * e, cyp = B[1] + perp[1] * ch[i][0] * e;
        var ang = Math.atan2(-perp[1] * e, -perp[0] * e);
        sel(card, chevron(cxp, cyp, ch[i][1] * 0.5 + 6, ch[i][1] + 8, ch[i][2] + 14, ang)); fill(card, P.ink);
        sel(card, chevron(cxp - Math.cos(ang) * 1, cyp - Math.sin(ang) * 1, ch[i][1] * 0.5, ch[i][1], ch[i][2], ang)); fill(card, i == 2 ? "fff1c8" : (i == 1 ? "ffd070" : "ffb050"));
    }
    glowUnder(card, l, 14, "ff9a5a", 90);

    // 안쪽으로 빨려드는 불티 (탄두를 향한 짧은 줄 + 머리 쪽 점)
    l = newLayer(card, "embers");
    for (i = 0; i < 26; i++) {
        a = rnd() * Math.PI * 2; r = 250 + rnd() * 380;
        var len = 22 + rnd() * 34, hw = 3 + rnd() * 4, p0 = pt(B[0], B[1], r + len, a), p1 = pt(B[0], B[1], r, a);
        if (p1[0] < 30 || p1[0] > W - 30 || p1[1] < 30) continue;
        // 탄약 위에 얹히는 것은 뺌 (탄약 축에서 가까운 것)
        var vx = p1[0] - K.at[0], vy = p1[1] - K.at[1];
        if (Math.abs(vx * perp[0] + vy * perp[1]) < 235 && Math.abs(-vx * perp[1] + vy * perp[0]) < 600) continue;
        sel(card, [[p0[0], p0[1]], pt(p1[0], p1[1], hw, a + Math.PI / 2), pt(p1[0], p1[1], hw, a - Math.PI / 2)]); add(card, circ(p1[0], p1[1], hw));
        fill(card, i % 3 == 0 ? "fff1c8" : "ffc060", 95);
    }
    glowUnder(card, l, 8, "ff7a3a", 90);
    sparkles(card, [[B[0] - 130, B[1] - 250, 56], [B[0] + 205, B[1] - 205, 42], [B[0] + 250, B[1] + 215, 36], [B[0] - 255, B[1] + 250, 32],
                    [sh.tip[0] + 10, sh.tip[1] + 30, 48], [B[0] - 420, B[1] + 470, 30]], "ffd6a0");
    vignette(card, P, B);
    saveCard(card, "Castil", "castil", "d_density");
}

function main() {
    var done = [], i;
    if (wanted("d_density")) { densityCard(); done.push("d_density"); }
    for (i = 0; i < TUBES.length; i++) if (wanted("d_tube_" + TUBES[i])) { tubeCard(TUBES[i]); done.push("d_tube_" + TUBES[i]); }
    return "ok: " + done.join(", ");
}

var result;
try { result = main(); }
catch (e) {
    result = "ERROR line " + e.line + ": " + e.message;
    while (OPENED.length > 0) { try { OPENED.pop().close(SaveOptions.DONOTSAVECHANGES); } catch (e2) {} }
}
app.preferences.rulerUnits = oldUnits;
app.displayDialogs = oldDialogs;
result;
