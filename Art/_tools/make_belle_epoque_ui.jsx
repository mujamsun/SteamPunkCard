// ﻿벨에포크 스팀펑크 UI 장식 (2026-12-08) — Photoshop 2027에서 COM으로 실행
// 만드는 것
//   frame_*  : 9-slice 테두리 장식 (256x256, 테두리 96, 가운데 투명). 요소 위에 덮어 씀
//   plate_*  : 바탕판 (256x256, 테두리 48, 회색조 무늬 → 게임에서 원래 색이 곱해짐). 가운데 · 변은 바둑판으로 반복
//   crest_*  : 창 · 큰 패널 위쪽 가운데 문장 (256x128)
//   card_*   : 카드 테두리 (카드 색 7가지, 256x256 테두리 80)
// 규칙: 모서리 모티프(20종) x 형태 변형(4가지)을 프레임마다 한 번씩만 씀 → 같은 프레임이 둘 생기지 않음
// 원본 PSD는 Art/UI/BelleEpoque/psd, PNG는 MakeADeakGame/Assets/Resources/UI/Ornate
// 실행: $.global.BE_ONLY = "frame_panel_00" 처럼 이름 앞부분을 주면 그것만 만듦 (시험용)
#target photoshop
app.preferences.rulerUnits = Units.PIXELS;
app.preferences.typeUnits = TypeUnits.PIXELS;
app.displayDialogs = DialogModes.NO;

var ROOT = File($.fileName).parent.parent.parent; // Art/_tools → 저장소 루트
var PSD_DIR = new Folder(ROOT + "/Art/UI/BelleEpoque/psd");
var PNG_DIR = new Folder(ROOT + "/MakeADeakGame/Assets/Resources/UI/Ornate");
if (!PSD_DIR.exists) PSD_DIR.create();
if (!PNG_DIR.exists) PNG_DIR.create();
var ONLY = $.global.BE_ONLY || "";
var LOG = [];

function cTID(s) { return charIDToTypeID(s); }
function sTID(s) { return stringIDToTypeID(s); }

// ───────── 색 · 재질 ─────────
function col(hex) { var c = new SolidColor(); c.rgb.hexValue = hex; return c; }
var MAT = {
    brass:   { base: "B8893A", light: "F6DC92", dark: "5E3F12", line: "3A260A" },
    copper:  { base: "B0603A", light: "F4B08A", dark: "552414", line: "33150B" },
    verdigr: { base: "3E7A62", light: "9AD4B4", dark: "173528", line: "0E2219" },
    nickel:  { base: "A6A49A", light: "F2F0E6", dark: "4E4C45", line: "2A2925" },
    iron:    { base: "4A433A", light: "9C907C", dark: "17130F", line: "0B0907" },
    gold:    { base: "D6A42E", light: "FFF2B0", dark: "70500C", line: "3E2B05" },
    bronze:  { base: "8C6A3C", light: "D8B888", dark: "3E2A12", line: "241708" }
};
var ENAMEL = {
    peacock: "1E8C8E", violet: "6B3F92", wine: "8E2240", amber: "E0901E", emerald: "2E8C50",
    sapphire: "2D52AE", opal: "BFD8E8", ruby: "C02838", ivory: "EDE3C8", jade: "5FB39A", night: "1B2340"
};

// ───────── 기하 ─────────
function P(x, y) { return [x, y]; }
function lerp(a, b, t) { return a + (b - a) * t; }
function bez(p0, p1, p2, p3, n) {
    var o = [];
    for (var i = 0; i <= n; i++) {
        var t = i / n, u = 1 - t;
        o.push([u * u * u * p0[0] + 3 * u * u * t * p1[0] + 3 * u * t * t * p2[0] + t * t * t * p3[0],
                u * u * u * p0[1] + 3 * u * u * t * p1[1] + 3 * u * t * t * p2[1] + t * t * t * p3[1]]);
    }
    return o;
}
function circ(cx, cy, r, n) { var p = []; n = n || 72; for (var i = 0; i < n; i++) { var a = 2 * Math.PI * i / n; p.push([cx + r * Math.cos(a), cy + r * Math.sin(a)]); } return p; }
function ell(cx, cy, rx, ry, rot, n) {
    var p = []; n = n || 64; var cr = Math.cos(rot || 0), sr = Math.sin(rot || 0);
    for (var i = 0; i < n; i++) { var a = 2 * Math.PI * i / n, x = rx * Math.cos(a), y = ry * Math.sin(a); p.push([cx + x * cr - y * sr, cy + x * sr + y * cr]); }
    return p;
}
function rect(x0, y0, x1, y1) { return [[x0, y0], [x1, y0], [x1, y1], [x0, y1]]; }
function poly(cx, cy, r, n, rot) { var p = []; for (var i = 0; i < n; i++) { var a = (rot || 0) + 2 * Math.PI * i / n; p.push([cx + r * Math.cos(a), cy + r * Math.sin(a)]); } return p; }
function star(cx, cy, r0, r1, n, rot) { var p = []; for (var i = 0; i < n * 2; i++) { var a = (rot || 0) + Math.PI * i / n, r = i % 2 ? r1 : r0; p.push([cx + r * Math.cos(a), cy + r * Math.sin(a)]); } return p; }
function gearPts(cx, cy, n, R, r, rot) {
    var p = [], k = n * 4;
    for (var i = 0; i < k; i++) { var a = (rot || 0) + 2 * Math.PI * i / k, rr = (i % 4 < 2) ? R : r; p.push([cx + rr * Math.cos(a), cy + rr * Math.sin(a)]); }
    return p;
}
// 꽃잎 / 잎: 밑동(bx,by)에서 각 a 방향으로 길이 L, 폭 w인 뾰족한 잎
function petal(bx, by, a, L, w, tipSharp) {
    var o = [], n = 28, ca = Math.cos(a), sa = Math.sin(a);
    for (var i = 0; i <= n; i++) { var t = i / n, x = t * L, y = w * Math.pow(Math.sin(Math.PI * t), tipSharp || 0.8) * (1 - 0.25 * t); o.push([bx + x * ca - y * sa, by + x * sa + y * ca]); }
    for (var j = n - 1; j > 0; j--) { var t2 = j / n, x2 = t2 * L, y2 = -w * Math.pow(Math.sin(Math.PI * t2), tipSharp || 0.8) * (1 - 0.25 * t2); o.push([bx + x2 * ca - y2 * sa, by + x2 * sa + y2 * ca]); }
    return o;
}
// 선(점 목록)을 폭 w0→w1로 가늘어지는 띠(닫힌 다각형)로
function ribbon(pts, w0, w1) {
    var L = [], R = [], n = pts.length;
    for (var i = 0; i < n; i++) {
        var a = pts[Math.max(0, i - 1)], b = pts[Math.min(n - 1, i + 1)];
        var dx = b[0] - a[0], dy = b[1] - a[1], d = Math.sqrt(dx * dx + dy * dy) || 1;
        var nx = -dy / d, ny = dx / d, w = lerp(w0, w1 === undefined ? w0 : w1, i / (n - 1)) / 2;
        L.push([pts[i][0] + nx * w, pts[i][1] + ny * w]);
        R.push([pts[i][0] - nx * w, pts[i][1] - ny * w]);
    }
    return L.concat(R.reverse());
}
// 로그 나선 (채찍 곡선의 말린 끝)
function spiral(cx, cy, r0, a0, turns, shrink, n) {
    var o = []; n = n || 60;
    for (var i = 0; i <= n; i++) { var t = i / n, a = a0 + turns * 2 * Math.PI * t, r = r0 * Math.pow(shrink, t * turns); o.push([cx + r * Math.cos(a), cy + r * Math.sin(a)]); }
    return o;
}

// ───────── 문서 · 선택 · 채움 ─────────
var DOC = null, XF = null; // XF: 지금 그리는 모서리의 좌표 변환 (모서리 기준 → 캔버스)
function newDoc(name, w, h) { DOC = app.documents.add(w, h, 72, name, NewDocumentMode.RGB, DocumentFill.TRANSPARENT); return DOC; }
function tx(pts) {
    if (!XF) return pts;
    var o = []; for (var i = 0; i < pts.length; i++) o.push(XF(pts[i][0], pts[i][1])); return o;
}
function layer(name) { var l = DOC.artLayers.add(); l.name = name; DOC.activeLayer = l; return l; }
function onLayer(l) { DOC.activeLayer = l; }
function sel(pts, mode) { DOC.selection.select(tx(pts), mode || SelectionType.REPLACE, 0, true); }
function addSel(pts) { DOC.selection.select(tx(pts), SelectionType.EXTEND, 0, true); }
function subSel(pts) { DOC.selection.select(tx(pts), SelectionType.DIMINISH, 0, true); }
var CUR = "";
// 빈 선택에 fill을 하면 레이어 전체가 칠해짐 (Photoshop 동작) → 선택 범위를 먼저 확인
function hasSel() { try { var b = DOC.selection.bounds; return b[2].as("px") - b[0].as("px") > 0 && b[3].as("px") - b[1].as("px") > 0; } catch (e) { return false; } }
function fillSel(hex, op, keepAlpha) {
    if (!hasSel()) return;
    try { DOC.selection.fill(col(hex), ColorBlendMode.NORMAL, op || 100, !!keepAlpha); }
    catch (e) { LOG.push("fill fail [" + CUR + "] layer=" + DOC.activeLayer.name + " " + e); }
}
// 캔버스에 조금이라도 걸치는지 (밖으로 완전히 나간 도형은 건너뜀)
function onCanvas(pts) {
    var W = DOC.width.as("px"), H = DOC.height.as("px"), x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
    for (var i = 0; i < pts.length; i++) { var p = pts[i]; if (p[0] < x0) x0 = p[0]; if (p[0] > x1) x1 = p[0]; if (p[1] < y0) y0 = p[1]; if (p[1] > y1) y1 = p[1]; }
    return x1 > 0 && y1 > 0 && x0 < W && y0 < H && (x1 - x0) > 0.5 && (y1 - y0) > 0.5;
}
// 모아 그리기 (바탕 무늬처럼 도형이 수백 개일 때): COLLECT가 있으면 선택만 모으고 끝에 한 번 채움
var COLLECT = null;
function shape(pts, hex, op) {
    var t = tx(pts);
    if (!onCanvas(t)) return;
    if (COLLECT) { COLLECT.fill.push(t); return; }
    DOC.selection.select(t, SelectionType.REPLACE, 0, true); fillSel(hex, op); DOC.selection.deselect();
}
function shapeCut(pts, holes, hex, op) {
    var t = tx(pts);
    if (!onCanvas(t)) return;
    if (COLLECT) { COLLECT.fill.push(t); for (var j = 0; j < holes.length; j++) COLLECT.cut.push(tx(holes[j])); return; }
    DOC.selection.select(t, SelectionType.REPLACE, 0, true); for (var i = 0; i < holes.length; i++) subSel(holes[i]); fillSel(hex, op); DOC.selection.deselect();
}
function flushCollect(hex) {
    var c = COLLECT; COLLECT = null;
    if (!c || !c.fill.length) return;
    for (var i = 0; i < c.fill.length; i++) DOC.selection.select(c.fill[i], i ? SelectionType.EXTEND : SelectionType.REPLACE, 0, true);
    fillSel(hex); DOC.selection.deselect();
    var any = false;
    for (var j = 0; j < c.cut.length; j++) if (onCanvas(c.cut[j])) { DOC.selection.select(c.cut[j], any ? SelectionType.EXTEND : SelectionType.REPLACE, 0, true); any = true; }
    if (any && hasSel()) DOC.selection.clear();
    DOC.selection.deselect();
}
// 레이어를 캔버스 가운데 기준으로 좌우(h) / 상하(v) 뒤집은 사본을 만들어 원본에 합침 → 모서리 하나만 그리면 넷이 됨
function mirrorMerge(l, horiz) {
    if (isEmpty(l)) return;
    onLayer(l);
    var d = l.duplicate();
    var b = d.bounds, W = DOC.width.as("px"), H = DOC.height.as("px");
    if (horiz) { d.resize(-100, 100, AnchorPosition.MIDDLECENTER); d.translate(W - (b[0].as("px") + b[2].as("px")), 0); }
    else { d.resize(100, -100, AnchorPosition.MIDDLECENTER); d.translate(0, H - (b[1].as("px") + b[3].as("px"))); }
    d.merge();
}
function ringShape(cx, cy, r0, r1, hex, op) { shapeCut(circ(cx, cy, r1, 96), [circ(cx, cy, r0, 96)], hex, op); }
// 고리를 띠 하나로 (도려내기 없이): 모아 그리기에서도 다른 무늬를 지우지 않음
function ringLine(cx, cy, r, w) { var p = circ(cx, cy, r, 40); p.push(p[0]); p.push(p[1]); line(p, w, w); }
function line(pts, w0, w1, hex, op) { shape(ribbon(pts, w0, w1), hex || "000000", op); }

// 금속 질감: 투명 잠그고 빛 띠를 칠한 뒤 흐림 → 레이어 스타일(베벨 + 그림자)
function shadeMetal(l, m, opt) {
    opt = opt || {};
    onLayer(l);
    if (isEmpty(l)) return;
    var W = DOC.width.as("px"), H = DOC.height.as("px");
    // 왼쪽 위에서 빛: 대각선 띠 세 개
    DOC.selection.select([[0, 0], [W * 0.55, 0], [0, H * 0.55]]); fillSel(m.light, 55, true); DOC.selection.deselect();
    DOC.selection.select([[W, H * 0.4], [W, H], [W * 0.4, H]]); fillSel(m.dark, 45, true); DOC.selection.deselect();
    l.transparentPixelsLocked = true; // 필터가 모양 밖으로 번지지 않게
    l.applyAddNoise(opt.noise || 4, NoiseDistribution.GAUSSIAN, true);
    l.applyGaussianBlur(opt.blur || 1.2);
    l.transparentPixelsLocked = false;
    fx({ bevel: opt.bevel || 4, depth: opt.depth || 180, soften: 0, shadow: opt.shadow === undefined ? 3 : opt.shadow,
         shadowOp: 70, gloss: true, innerGlow: m.light });
}
function shadeEnamel(l, hex, opt) {
    opt = opt || {};
    onLayer(l);
    if (isEmpty(l)) return;
    var W = DOC.width.as("px"), H = DOC.height.as("px");
    DOC.selection.select([[0, 0], [W, 0], [W, H * 0.45], [0, H * 0.2]]); fillSel("FFFFFF", 18, true); DOC.selection.deselect();
    l.transparentPixelsLocked = true;
    l.applyGaussianBlur(6);
    l.transparentPixelsLocked = false;
    fx({ bevel: opt.bevel || 2, depth: 120, soften: 2, shadow: 0, innerShadow: 3 });
    if (opt.opacity) l.opacity = opt.opacity;
}
function isEmpty(l) { try { var b = l.bounds; return b[2].as("px") - b[0].as("px") <= 0; } catch (e) { return true; } }

// 레이어 효과 (ActionDescriptor). bevel = 크기 px, shadow = 그림자 거리 px
function rgbDesc(hex) {
    var c = col(hex), d = new ActionDescriptor();
    d.putDouble(cTID("Rd  "), c.rgb.red); d.putDouble(cTID("Grn "), c.rgb.green); d.putDouble(cTID("Bl  "), c.rgb.blue);
    return d;
}
function fx(o) {
    var d = new ActionDescriptor(), r = new ActionReference();
    r.putProperty(cTID("Prpr"), cTID("Lefx"));
    r.putEnumerated(cTID("Lyr "), cTID("Ordn"), cTID("Trgt"));
    d.putReference(cTID("null"), r);
    var e = new ActionDescriptor();
    e.putUnitDouble(cTID("Scl "), cTID("#Prc"), 100);
    if (o.bevel) {
        var b = new ActionDescriptor();
        b.putBoolean(cTID("enab"), true);
        b.putEnumerated(cTID("hglM"), cTID("BlnM"), cTID("Scrn"));
        b.putObject(cTID("hglC"), cTID("RGBC"), rgbDesc("FFFFFF"));
        b.putUnitDouble(cTID("hglO"), cTID("#Prc"), 80);
        b.putEnumerated(cTID("sdwM"), cTID("BlnM"), cTID("Mltp"));
        b.putObject(cTID("sdwC"), cTID("RGBC"), rgbDesc("000000"));
        b.putUnitDouble(cTID("sdwO"), cTID("#Prc"), 70);
        b.putEnumerated(cTID("bvlT"), cTID("bvlT"), cTID("SfBL"));
        b.putEnumerated(cTID("bvlS"), cTID("BESl"), cTID("InrB"));
        b.putBoolean(cTID("uglg"), false);
        b.putUnitDouble(cTID("lagl"), cTID("#Ang"), 125);
        b.putUnitDouble(cTID("Lald"), cTID("#Ang"), 42);
        b.putUnitDouble(cTID("srgR"), cTID("#Prc"), o.depth || 150);
        b.putUnitDouble(cTID("blur"), cTID("#Pxl"), o.bevel);
        b.putEnumerated(cTID("bvlD"), cTID("BESs"), cTID("In  "));
        b.putUnitDouble(cTID("Sftn"), cTID("#Pxl"), o.soften || 0);
        e.putObject(cTID("ebbl"), cTID("ebbl"), b);
    }
    if (o.shadow) {
        var s = new ActionDescriptor();
        s.putBoolean(cTID("enab"), true);
        s.putEnumerated(cTID("Md  "), cTID("BlnM"), cTID("Mltp"));
        s.putObject(cTID("Clr "), cTID("RGBC"), rgbDesc("000000"));
        s.putUnitDouble(cTID("Opct"), cTID("#Prc"), o.shadowOp || 65);
        s.putBoolean(cTID("uglg"), false);
        s.putUnitDouble(cTID("lagl"), cTID("#Ang"), 125);
        s.putUnitDouble(cTID("Dstn"), cTID("#Pxl"), o.shadow);
        s.putUnitDouble(cTID("Ckmt"), cTID("#Pxl"), 0);
        s.putUnitDouble(cTID("blur"), cTID("#Pxl"), o.shadow + 2);
        e.putObject(cTID("DrSh"), cTID("DrSh"), s);
    }
    if (o.innerShadow) {
        var i = new ActionDescriptor();
        i.putBoolean(cTID("enab"), true);
        i.putEnumerated(cTID("Md  "), cTID("BlnM"), cTID("Mltp"));
        i.putObject(cTID("Clr "), cTID("RGBC"), rgbDesc("000000"));
        i.putUnitDouble(cTID("Opct"), cTID("#Prc"), 60);
        i.putBoolean(cTID("uglg"), false);
        i.putUnitDouble(cTID("lagl"), cTID("#Ang"), 125);
        i.putUnitDouble(cTID("Dstn"), cTID("#Pxl"), o.innerShadow);
        i.putUnitDouble(cTID("Ckmt"), cTID("#Pxl"), 0);
        i.putUnitDouble(cTID("blur"), cTID("#Pxl"), o.innerShadow + 2);
        e.putObject(cTID("IrSh"), cTID("IrSh"), i);
    }
    d.putObject(cTID("T   "), cTID("Lefx"), e);
    try { executeAction(cTID("setd"), d, DialogModes.NO); } catch (err) { LOG.push("fx fail: " + err); }
}

function savePng(name) {
    var o = new PNGSaveOptions(); o.compression = 6; o.interlaced = false;
    DOC.saveAs(new File(PNG_DIR + "/" + name + ".png"), o, true, Extension.LOWERCASE); // 사본 저장 = 효과까지 합친 그림
    var ps = new PhotoshopSaveOptions(); ps.layers = true;
    DOC.saveAs(new File(PSD_DIR + "/" + name + ".psd"), ps, true, Extension.LOWERCASE);
}

// ───────── 모서리 모티프 (모서리 기준 좌표: (0,0)=바깥 모서리, x·y는 안쪽으로) ─────────
// 각 함수: (L, v) — L = {metal, metal2, enamel, line} 레이어 묶음, v = 형태 변형 0..3. 테두리 선은 d=24에 있음
var E = 24; // 요소 가장자리 (그림 바깥에서 24px 안)
var MOTIF = [];
function motif(name, fn) { MOTIF.push({ name: name, draw: fn }); }

motif("whiplash", function (L, v) { // 채찍 곡선: 모서리에서 S자로 휘어 나선으로 말림
    onLayer(L.metal);
    var turns = [1.25, 1.6, 2.0, 1.1][v], w = [7, 6, 5, 8][v], r = [20, 17, 22, 15][v];
    line(bez(P(4, 86), P(10, 40), P(40, 8), P(86, 4), 40), w * 0.6, w * 0.6);
    var s = spiral(46, 46, r, Math.PI * 1.25, turns, 0.42, 70);
    line(bez(P(10, 70), P(16, 50), P(26, 34), s[0], 24).concat(s), w, 2);
    if (v % 2 == 0) { onLayer(L.enamel); shape(circ(46, 46, 5), v == 0 ? ENAMEL.peacock : ENAMEL.amber); }
});
motif("guimardBud", function (L, v) { // 기마르 꽃봉오리 등: 줄기가 휘어 올라가 유리 봉오리
    onLayer(L.metal);
    var bx = [56, 50, 60, 46][v], by = [56, 60, 48, 52][v];
    line(bez(P(E + 2, 92), P(E + 4, 60), P(30, 40), P(bx - 6, by + 8), 36), 7, 4);
    line(bez(P(92, E + 2), P(66, E + 4), P(54, 30), P(bx + 6, by - 10), 36), 5, 3);
    shape(petal(bx - 10, by + 12, -Math.PI / 4, 18, 7), MAT.brass.base); // 꽃받침
    onLayer(L.enamel);
    shape(ell(bx, by, [13, 11, 14, 10][v], [9, 8, 10, 12][v], -Math.PI / 4), [ENAMEL.amber, ENAMEL.ruby, ENAMEL.opal, ENAMEL.amber][v]);
});
motif("fanCanopy", function (L, v) { // 부채꼴 유리 차양: 살과 유리
    var R = [64, 58, 70, 52][v], ribs = [5, 7, 4, 9][v];
    onLayer(L.enamel);
    shapeCut(circ(E, E, R, 96), [circ(E, E, 14, 48)], [ENAMEL.opal, ENAMEL.jade, ENAMEL.amber, ENAMEL.sapphire][v], 85);
    onLayer(L.metal2);
    ringShape(E, E, R - 5, R + 1, "000000");
    for (var i = 0; i <= ribs; i++) { var a = (Math.PI / 2) * i / ribs; line([[E + 12 * Math.cos(a), E + 12 * Math.sin(a)], [E + R * Math.cos(a), E + R * Math.sin(a)]], 3.5, 2.5); }
    ringShape(E, E, 10, 16, "000000");
});
motif("peacockEye", function (L, v) { // 공작 깃 눈
    var cx = [52, 48, 56, 44][v], cy = [52, 56, 46, 44][v], a = [-Math.PI / 4, -Math.PI / 3, -Math.PI / 6, -Math.PI / 4][v];
    onLayer(L.metal);
    for (var i = 0; i < [9, 7, 11, 5][v]; i++) { var t = -0.9 + 1.8 * i / ([9, 7, 11, 5][v] - 1); line([[cx - 30 * Math.cos(a), cy - 30 * Math.sin(a)], [cx + 26 * Math.cos(a + t), cy + 26 * Math.sin(a + t)]], 2, 1); }
    shape(ell(cx, cy, 19, 14, a), "000000");
    onLayer(L.enamel);
    shape(ell(cx, cy, 16, 11.5, a), ENAMEL.emerald);
    shape(ell(cx + 2 * Math.cos(a), cy + 2 * Math.sin(a), 11, 8, a), ENAMEL.peacock);
    shape(ell(cx + 3 * Math.cos(a), cy + 3 * Math.sin(a), 6, 5, a), ENAMEL.sapphire);
    shape(circ(cx + 4 * Math.cos(a), cy + 4 * Math.sin(a), 2.6), ENAMEL.night);
});
motif("dragonfly", function (L, v) { // 잠자리 날개 두 쌍 (플리크아주르)
    var cx = [50, 46, 54, 42][v], cy = cx, k = [1, 0.85, 1.1, 0.75][v];
    onLayer(L.enamel);
    var wings = [[-0.2, 34], [0.35, 30], [1.4, 34], [1.0, 30]];
    for (var i = 0; i < 4; i++) shape(petal(cx, cy, wings[i][0] + (v * 0.08), wings[i][1] * k, 7 * k, 0.6), [ENAMEL.opal, ENAMEL.jade, ENAMEL.opal, ENAMEL.jade][i], 80);
    onLayer(L.metal2);
    for (var j = 0; j < 4; j++) { var aa = wings[j][0] + v * 0.08; line([[cx, cy], [cx + wings[j][1] * k * Math.cos(aa), cy + wings[j][1] * k * Math.sin(aa)]], 1.6, 0.8); }
    line(bez(P(cx - 2, cy - 2), P(cx - 14, cy - 14), P(cx - 22, cy - 18), P(cx - 34 * k, cy - 34 * k), 16), 5, 2);
    shape(circ(cx + 4, cy + 4, 5), "000000");
});
motif("muchaHalo", function (L, v) { // 무하 후광 원반
    var R = [34, 30, 38, 27][v], cx = E + [12, 16, 10, 18][v], cy = cx;
    onLayer(L.enamel);
    shape(circ(cx, cy, R - 4, 96), [ENAMEL.ivory, ENAMEL.night, ENAMEL.wine, ENAMEL.jade][v]);
    onLayer(L.metal2);
    ringShape(cx, cy, R - 5, R, "000000");
    ringShape(cx, cy, R - 13, R - 10, "000000");
    var n = [16, 12, 24, 8][v];
    for (var i = 0; i < n; i++) { var a = 2 * Math.PI * i / n; shape(circ(cx + (R - 7.5) * Math.cos(a), cy + (R - 7.5) * Math.sin(a), 1.8, 16), "000000"); }
    if (v != 2) shape(star(cx, cy, 9, 3.5, [8, 6, 0, 5][v] || 6, 0), "000000");
});
motif("zigzagMosaic", function (L, v) { // 비잔틴 지그재그 금 띠 (L자)
    var step = [10, 12, 8, 14][v], h = [12, 10, 14, 9][v];
    onLayer(L.metal);
    for (var s = 0; s < 2; s++) {
        for (var i = 0; i * step < 92; i++) {
            var x0 = E + 6 + i * step, tri = [[x0, E + 6], [x0 + step / 2, E + 6 + h], [x0 + step, E + 6]];
            if (s == 1) tri = [[E + 6, x0], [E + 6 + h, x0 + step / 2], [E + 6, x0 + step]];
            shape(tri, "000000");
        }
    }
    onLayer(L.enamel);
    shape(rect(E + 6, E + 6, E + 6 + h + 6, E + 6 + h + 6), [ENAMEL.violet, ENAMEL.sapphire, ENAMEL.wine, ENAMEL.emerald][v]);
});
motif("ginkgo", function (L, v) { // 은행잎
    var cx = [44, 40, 48, 38][v], R = [32, 28, 36, 26][v], a0 = [Math.PI * 0.05, Math.PI * 0.1, 0, Math.PI * 0.15][v];
    onLayer(L.metal);
    var fan = [[cx - 10, cx - 10]];
    for (var i = 0; i <= 30; i++) { var a = a0 + (Math.PI / 2 - 2 * a0) * i / 30, r = R + 4 * Math.sin(i / 30 * Math.PI * [2, 3, 1, 2][v]); fan.push([cx - 10 + r * Math.cos(a), cx - 10 + r * Math.sin(a)]); }
    shape(fan, "000000");
    onLayer(L.enamel);
    for (var j = 1; j < 8; j++) { var b = a0 + (Math.PI / 2 - 2 * a0) * j / 8; line([[cx - 6, cx - 6], [cx - 10 + (R - 4) * Math.cos(b), cx - 10 + (R - 4) * Math.sin(b)]], 1.4, 1.4, ENAMEL.ivory, 70); }
    onLayer(L.metal);
    line(bez(P(cx - 10, cx - 10), P(cx - 16, cx - 18), P(E + 2, E + 8), P(E - 2, E + 2), 12), 4, 3);
});
motif("lily", function (L, v) { // 백합 세 잎
    var bx = E + [10, 8, 12, 6][v], n = [3, 3, 5, 3][v], Lp = [40, 34, 32, 44][v];
    onLayer(L.enamel);
    for (var i = 0; i < n; i++) { var a = Math.PI / 4 + (i - (n - 1) / 2) * [0.55, 0.7, 0.42, 0.5][v]; shape(petal(bx, bx, a, Lp, 9, 0.7), [ENAMEL.ivory, ENAMEL.violet, ENAMEL.ivory, ENAMEL.ruby][v]); }
    onLayer(L.metal2);
    for (var k = 0; k < 3; k++) { var b = Math.PI / 4 + (k - 1) * 0.25; line([[bx, bx], [bx + 28 * Math.cos(b), bx + 28 * Math.sin(b)]], 1.5, 1.2); shape(circ(bx + 29 * Math.cos(b), bx + 29 * Math.sin(b), 2.4), "000000"); }
    shape(circ(bx, bx, 6), "000000");
});
motif("poppy", function (L, v) { // 양귀비 (무하 문양집)
    var cx = [50, 46, 54, 44][v], n = [5, 4, 6, 7][v], R = [20, 22, 18, 16][v];
    onLayer(L.enamel);
    for (var i = 0; i < n; i++) { var a = 2 * Math.PI * i / n + v * 0.3; shape(circ(cx + R * 0.55 * Math.cos(a), cx + R * 0.55 * Math.sin(a), R * 0.62), [ENAMEL.ruby, ENAMEL.amber, ENAMEL.wine, ENAMEL.ruby][v]); }
    onLayer(L.metal2);
    shape(circ(cx, cx, R * 0.35), "000000");
    for (var j = 0; j < 8; j++) { var b = 2 * Math.PI * j / 8; shape(circ(cx + R * 0.48 * Math.cos(b), cx + R * 0.48 * Math.sin(b), 1.6, 12), "000000"); }
    line(bez(P(cx - R * 0.5, cx - R * 0.5), P(E + 14, E + 30), P(E + 6, E + 12), P(E, E), 14), 3.5, 2.5);
});
motif("gear", function (L, v) { // 톱니
    var cx = E + [16, 20, 14, 22][v], R = [26, 22, 30, 20][v], n = [10, 8, 14, 7][v];
    onLayer(L.metal);
    shapeCut(gearPts(cx, cx, n, R, R - 6, v * 0.2), [circ(cx, cx, R * 0.42)], "000000");
    var sp = [4, 3, 5, 6][v];
    for (var i = 0; i < sp; i++) { var a = 2 * Math.PI * i / sp + 0.3; line([[cx, cx], [cx + (R - 6) * Math.cos(a), cx + (R - 6) * Math.sin(a)]], 3, 3); }
    onLayer(L.metal2);
    shape(circ(cx, cx, R * 0.24), "000000");
});
motif("gaugeDial", function (L, v) { // 압력계
    var cx = E + [18, 14, 20, 16][v], R = [24, 21, 27, 19][v];
    onLayer(L.enamel);
    shape(circ(cx, cx, R - 3, 96), ENAMEL.ivory);
    onLayer(L.metal);
    ringShape(cx, cx, R - 3, R + 2, "000000");
    onLayer(L.line);
    var ticks = [12, 9, 16, 10][v];
    for (var i = 0; i <= ticks; i++) { var a = Math.PI * 0.75 + Math.PI * 1.5 * i / ticks; line([[cx + (R - 9) * Math.cos(a), cx + (R - 9) * Math.sin(a)], [cx + (R - 4) * Math.cos(a), cx + (R - 4) * Math.sin(a)]], i % 3 ? 1 : 2, i % 3 ? 1 : 2, MAT.iron.dark); }
    var na = Math.PI * [1.1, 1.6, 2.0, 0.95][v];
    line([[cx, cx], [cx + (R - 8) * Math.cos(na), cx + (R - 8) * Math.sin(na)]], 2.4, 0.8, ENAMEL.ruby);
    shape(circ(cx, cx, 3), "000000");
});
motif("rivetPlate", function (L, v) { // 리벳 박은 삼각 덧판
    var s = [56, 48, 64, 44][v];
    onLayer(L.metal);
    var tri = v % 2 ? [[E - 6, E - 6], [E - 6 + s, E - 6], [E - 6, E - 6 + s]] : [[E - 6, E - 6], [E - 6 + s, E - 6], [E - 6 + s * 0.45, E - 6 + s * 0.45], [E - 6, E - 6 + s]];
    shape(tri, "000000");
    onLayer(L.metal2);
    var n = [3, 5, 4, 6][v];
    for (var i = 0; i < n; i++) { var t = (i + 0.5) / n; shape(circ(E + (s - 18) * t, E + 2, 3.2, 20), "000000"); shape(circ(E + 2, E + (s - 18) * t, 3.2, 20), "000000"); }
});
motif("volute", function (L, v) { // C 소용돌이 한 쌍
    onLayer(L.metal);
    var r = [14, 12, 16, 11][v], t = [1.4, 1.8, 1.2, 2.2][v];
    var s1 = spiral(E + 38, E + 10, r, Math.PI, t, 0.35, 60), s2 = spiral(E + 10, E + 38, r, Math.PI * 1.5, -t, 0.35, 60);
    line(s1, 5, 1.5); line(s2, 5, 1.5);
    line(bez(P(E + 38 - r, E + 10), P(E + 20, E + 12), P(E + 12, E + 20), P(E + 10, E + 38 - r), 20), 5, 5);
    onLayer(L.enamel);
    shape(ell(E + 16, E + 16, 6, 9, Math.PI / 4), [ENAMEL.wine, ENAMEL.emerald, ENAMEL.sapphire, ENAMEL.amber][v]);
});
motif("constellation", function (L, v) { // 별자리 원반
    var cx = E + [20, 18, 22, 16][v], R = [26, 22, 30, 20][v];
    onLayer(L.enamel);
    shape(circ(cx, cx, R, 96), ENAMEL.night);
    onLayer(L.metal);
    ringShape(cx, cx, R, R + 3.5, "000000");
    onLayer(L.metal2);
    var st = [[-0.5, -0.3], [-0.1, -0.55], [0.35, -0.2], [0.2, 0.35], [-0.35, 0.4], [0.55, 0.1]];
    var k = [5, 4, 6, 3][v];
    for (var i = 0; i < k; i++) {
        var a = st[(i + v) % 6], b = st[(i + v + 1) % 6];
        if (i < k - 1) line([[cx + a[0] * R, cx + a[1] * R], [cx + b[0] * R, cx + b[1] * R]], 1, 1, MAT.gold.light, 80);
        shape(star(cx + a[0] * R, cx + a[1] * R, 4, 1.4, 4, 0), MAT.gold.light);
    }
});
motif("keyhole", function (L, v) { // 열쇠구멍 방패
    var cx = E + [16, 14, 18, 12][v], h = [40, 36, 44, 32][v];
    onLayer(L.metal);
    var sh = [[cx - 14, cx - 14], [cx + 14 + v * 2, cx - 14], [cx + 14 + v * 2, cx + 6], [cx, cx + h - 14], [cx - 14, cx + 6]];
    shape(sh, "000000");
    onLayer(L.enamel);
    shape(circ(cx, cx - 4, 5), ENAMEL.night); shape([[cx - 3, cx - 2], [cx + 3, cx - 2], [cx + 4, cx + 12], [cx - 4, cx + 12]], ENAMEL.night);
});
motif("acanthus", function (L, v) { // 아칸서스 잎 (갈라진 잎)
    var bx = E + 2, n = [4, 5, 3, 6][v], Lp = [44, 40, 50, 36][v];
    onLayer(L.metal);
    for (var i = 0; i < n; i++) { var a = Math.PI / 4 + (i - (n - 1) / 2) * 0.32, len = Lp * (1 - Math.abs(i - (n - 1) / 2) * 0.16); shape(petal(bx, bx, a, len, 7, 1.4), "000000"); }
    onLayer(L.line);
    for (var j = 0; j < n; j++) { var b = Math.PI / 4 + (j - (n - 1) / 2) * 0.32; line([[bx + 6 * Math.cos(b), bx + 6 * Math.sin(b)], [bx + 26 * Math.cos(b), bx + 26 * Math.sin(b)]], 1.2, 0.6); }
});
motif("sunrise", function (L, v) { // 해돋이 살 (반원 + 빛살)
    var cx = E + 4, R = [22, 18, 26, 16][v], n = [9, 13, 7, 17][v];
    onLayer(L.metal);
    for (var i = 0; i < n; i++) { var a = (Math.PI / 2) * (i + 0.5) / n; line([[cx + R * Math.cos(a), cx + R * Math.sin(a)], [cx + (R + [30, 24, 34, 20][v] * (i % 2 ? 0.7 : 1)) * Math.cos(a), cx + (R + [30, 24, 34, 20][v] * (i % 2 ? 0.7 : 1)) * Math.sin(a)]], 3, 1); }
    onLayer(L.enamel);
    shape(circ(cx, cx, R - 2, 64), [ENAMEL.amber, ENAMEL.ruby, ENAMEL.amber, ENAMEL.wine][v]);
});
motif("iris", function (L, v) { // 붓꽃: 늘어진 꽃잎과 선 꽃잎
    var bx = E + [16, 14, 18, 12][v];
    onLayer(L.enamel);
    shape(petal(bx, bx, Math.PI / 4 - 0.9, 32, 9, 0.7), ENAMEL.violet);
    shape(petal(bx, bx, Math.PI / 4 + 0.9, 32, 9, 0.7), ENAMEL.violet);
    shape(petal(bx, bx, Math.PI / 4, [36, 30, 40, 28][v], 8, 0.9), [ENAMEL.sapphire, ENAMEL.violet, ENAMEL.peacock, ENAMEL.sapphire][v]);
    onLayer(L.metal);
    line(bez(P(bx, bx), P(bx - 6, bx - 6), P(E, E + 4), P(E - 4, E - 4), 10), 4, 3);
    onLayer(L.line);
    for (var i = 0; i < 3; i++) { var a = Math.PI / 4 + (i - 1) * 0.9; line([[bx, bx], [bx + 26 * Math.cos(a), bx + 26 * Math.sin(a)]], 1.4, 0.6); }
});
motif("cogWing", function (L, v) { // 날개 달린 톱니
    var cx = E + [12, 14, 10, 16][v];
    onLayer(L.metal);
    var nf = [5, 4, 6, 3][v];
    for (var i = 0; i < nf; i++) { shape(petal(cx, cx, 0.05 + i * 0.12, 40 - i * 5, 5, 0.8), "000000"); shape(petal(cx, cx, Math.PI / 2 - 0.05 - i * 0.12, 40 - i * 5, 5, 0.8), "000000"); }
    onLayer(L.metal2);
    shapeCut(gearPts(cx, cx, [8, 6, 10, 7][v], 13, 9, 0.1), [circ(cx, cx, 4)], "000000");
});

// ───────── 테두리 변 (늘어나는 부분: 끊기지 않는 선만) ─────────
var EDGES = ["bar", "double", "inlay", "triple", "barInner", "stepped", "bimetal"];
// R = 요소 가장자리 [x0, y0, x1, y1]. d는 가장자리에서 안쪽으로 (음수 = 바깥), k = 굵기 배율
var ER = null, EK = 1;
function band(d0, d1, hex, op) {
    var a = d0 * EK, b = d1 * EK;
    shapeCut(rect(ER[0] + a, ER[1] + a, ER[2] - a, ER[3] - a), [rect(ER[0] + b, ER[1] + b, ER[2] - b, ER[3] - b)], hex, op);
}
function drawEdge(L, kind, R, k, enamelHex) {
    var X = XF; XF = null; ER = R; EK = k || 1;
    onLayer(L.metal);
    if (kind == "bar") band(-4, 5, "000000");
    else if (kind == "double") { band(-4, 1, "000000"); band(5, 9, "000000"); }
    else if (kind == "inlay") { band(-5, 7, "000000"); onLayer(L.enamel); band(-1, 3, enamelHex); }
    else if (kind == "triple") { band(-4, -1, "000000"); band(2, 5, "000000"); band(8, 10, "000000"); }
    else if (kind == "barInner") { band(-4, 4, "000000"); onLayer(L.metal2); band(14, 16, "000000"); }
    else if (kind == "stepped") { band(-5, 3, "000000"); onLayer(L.line); band(3, 6, "000000", 55); }
    else if (kind == "bimetal") { band(-4, 3, "000000"); onLayer(L.metal2); band(3, 6, "000000"); }
    XF = X;
}

// 모티프 하나를 모서리 변환 corner 위에 (ox, oy)만큼 옮기고 s배로 그림. swap = 대각선으로 뒤집어 (세로 변을 따라) 놓음
function drawMotif(L, cell, corner, ox, oy, s, swap) {
    XF = function (x, y) { return swap ? corner(ox + s * y, oy + s * x) : corner(ox + s * x, oy + s * y); };
    CUR = cell.name + "/" + cell.v; MIDX[cell.name].draw(L, cell.v);
    XF = null;
}
function cornersOf(W, H) {
    return [function (x, y) { return [x, y]; }, function (x, y) { return [W - x, y]; },
            function (x, y) { return [x, H - y]; }, function (x, y) { return [W - x, H - y]; }];
}
function finishLayers(L, mat, mat2, enamel, bevel) {
    recolor(L.metal, MAT[mat].base); shadeMetal(L.metal, MAT[mat], { bevel: bevel || 3, shadow: 2 });
    recolor(L.metal2, MAT[mat2].base); shadeMetal(L.metal2, MAT[mat2], { bevel: Math.max(1, (bevel || 3) - 1), shadow: 1 });
    shadeEnamel(L.enamel, enamel, { opacity: 92 });
    recolor(L.line, MAT[mat].line); L.line.opacity = 70;
}
function wanted(name) { // ONLY = "앞부분,앞부분,..." (시험용)
    if (!ONLY) return true;
    var o = ONLY.split(",");
    for (var i = 0; i < o.length; i++) if (name.indexOf(o[i]) == 0) return true;
    return false;
}

// ───────── 틀 (창 · 패널 · 칸 · 카드): 256x256, 테두리 96, 요소 가장자리 24 ─────────
// a: {name, top, bottom, acc, mat, mat2, en, edge}
// 모서리 받침판 (변 레이어에 네 모서리 모두): 모양 5가지
var BRACKETS = ["L", "quarter", "diamond", "stepped", "ogee"];
function bracketPts(kind, k) {
    var e = E, o = e - 8, L = 40 * k;
    if (kind == "L") return [[o, o], [e + L, o], [e + L, e + 3], [e + 3, e + 3], [e + 3, e + L], [o, e + L]];
    if (kind == "quarter") { var q = [[o, o]]; for (var i = 0; i <= 16; i++) { var a = (Math.PI / 2) * i / 16; q.push([o + (L + 8) * Math.cos(a), o + (L + 8) * Math.sin(a)]); } return q; }
    if (kind == "diamond") return poly(e, e, 18 * k + 6, 4, 0);
    if (kind == "stepped") return [[o, o], [e + L, o], [e + L, e], [e + L * 0.5, e], [e + L * 0.5, e + 8], [e + 8, e + 8], [e + 8, e + L * 0.5], [e, e + L * 0.5], [e, e + L], [o, e + L]];
    var g = [[o, o]]; return g.concat(bez(P(e + L + 6, o), P(e + 18, e), P(e, e + 18), P(o, e + L + 6), 20));
}
function hashIdx(s, n) { var h = 7; for (var i = 0; i < s.length; i++) h = (h * 31 + s.charCodeAt(i)) % 100003; return h % n; }

// ───────── 틀 (창 · 패널 · 칸 · 카드): 256x256, 테두리 96, 요소 가장자리 24 ─────────
// a: {asset, top, bottom, acc, mat, mat2, en, edge}. 모서리는 왼쪽 위 하나(+아래가 다르면 왼쪽 아래)만 그리고 뒤집어 복사
function makeFrame(a) {
    if (!wanted(a.asset)) return;
    var W = 256, H = 256;
    newDoc(a.asset, W, H);
    // 레이어 (아래→위): 변 metal · enamel · metal2 · engrave, 그 위에 모서리 cmetal · cenamel · cmetal2 · cengrave
    var L = { metal: layer("metal"), enamel: layer("enamel"), metal2: layer("metal2"), line: layer("engrave") };
    var C = { metal: layer("cmetal"), enamel: layer("cenamel"), metal2: layer("cmetal2"), line: layer("cengrave") };
    drawEdge(L, a.edge, [E, E, W - E, H - E], 1, ENAMEL[a.en]);
    // 받침판: 네 모서리에 (변 레이어라 모서리 장식 아래에 깔림)
    var cs = cornersOf(W, H), bk = BRACKETS[hashIdx(a.id, BRACKETS.length)];
    onLayer(L.metal);
    for (var c = 0; c < 4; c++) { XF = cs[c]; shape(bracketPts(bk, a.kind == "card" ? 0.7 : 1), "000000"); }
    XF = null;
    // 모서리: 왼쪽 위 (+ 아래가 다르면 왼쪽 아래)
    drawMotif(C, a.top, cs[0], 0, 0, 1, false);
    if (a.acc) { drawMotif(C, a.acc, cs[0], 50, 2, 0.46, false); drawMotif(C, a.acc, cs[0], 2, 50, 0.46, true); }
    if (a.bottom) {
        drawMotif(C, a.bottom, cs[2], 0, 0, 1, false);
        if (a.acc) { drawMotif(C, a.acc, cs[2], 50, 2, 0.46, false); drawMotif(C, a.acc, cs[2], 2, 50, 0.46, true); }
    }
    var ks = ["metal", "enamel", "metal2", "line"];
    for (var i = 0; i < 4; i++) { mirrorMerge(C[ks[i]], true); if (!a.bottom) mirrorMerge(C[ks[i]], false); }
    finishLayers(L, a.mat, a.mat2, ENAMEL[a.en], 3);
    finishLayers(C, a.mat, a.mat2, ENAMEL[a.en], 3);
    savePng(a.asset);
    DOC.close(SaveOptions.DONOTSAVECHANGES);
    LOG.push(a.asset);
}
// 레이어의 보이는 픽셀을 한 색으로 (투명 잠금 + 전체 채움). 에나멜처럼 이미 색이 있는 곳은 쓰지 않음
function recolor(l, hex) {
    onLayer(l);
    if (isEmpty(l)) return;
    DOC.selection.selectAll(); fillSel(hex, 100, true); DOC.selection.deselect();
}

// ───────── 바탕판 (회색조, 반복 무늬) ─────────
// 테두리 48 · 가운데 160 → 무늬 주기는 160의 약수여야 바둑판 이음매가 안 보임
var PLATES = [
    { name: "damask",    period: 40 }, { name: "guilloche", period: 32 }, { name: "lattice",  period: 40 },
    { name: "scales",    period: 32 }, { name: "honeycomb", period: 40 }, { name: "rings",    period: 40 },
    { name: "pinstripe", period: 16 }, { name: "rivetgrid", period: 32 }, { name: "chevron",  period: 32 },
    { name: "waves",     period: 40 }, { name: "crosshatch", period: 20 }, { name: "basket",  period: 40 },
    { name: "quatrefoil", period: 80 }, { name: "fleur",    period: 80 }];
var SIL = ["chamfer", "round", "notch", "ogee"]; // 판 모양: 깎은 모서리 · 둥근 · 오목하게 파낸 · 물결
function silhouette(kind, W, H, inset) {
    var i = inset, k = 22;
    if (kind == "chamfer") return [[i + k, i], [W - i - k, i], [W - i, i + k], [W - i, H - i - k], [W - i - k, H - i], [i + k, H - i], [i, H - i - k], [i, i + k]];
    var pts = [], cs = [[i + k, i + k, Math.PI], [W - i - k, i + k, Math.PI * 1.5], [W - i - k, H - i - k, 0], [i + k, H - i - k, Math.PI * 0.5]];
    for (var c = 0; c < 4; c++) {
        for (var s = 0; s <= 12; s++) {
            var a = cs[c][2] + (Math.PI / 2) * s / 12;
            var cx = cs[c][0], cy = cs[c][1];
            if (kind == "round") pts.push([cx + k * Math.cos(a), cy + k * Math.sin(a)]);
            else { // notch: 모서리 바깥 점을 중심으로 오목 / ogee: 오목 + 볼록
                var ox = c == 0 || c == 3 ? i : W - i, oy = c < 2 ? i : H - i;
                var b = Math.PI / 2 * (c + 1) - (Math.PI / 2) * s / 12;
                var rr = kind == "notch" ? k : k * (0.7 + 0.3 * Math.sin(s / 12 * Math.PI * 2));
                pts.push([ox + rr * Math.cos(b), oy + rr * Math.sin(b)]);
            }
        }
    }
    return pts;
}
function platePattern(name, W, H, p) {
    var x, y, i;
    if (name == "damask") for (x = 0; x < W + p; x += p) for (y = 0; y < H + p; y += p) { shape(ell(x, y, p * 0.32, p * 0.18, 0.0), "000000"); shape(ell(x + p / 2, y + p / 2, p * 0.18, p * 0.32, 0.0), "000000"); }
    if (name == "guilloche") for (y = 0; y < H + p; y += p / 2) { var w = []; for (x = -4; x <= W + 4; x += 2) w.push([x, y + 5 * Math.sin(x / p * 2 * Math.PI)]); line(w, 1.4, 1.4, "000000"); }
    if (name == "lattice") for (i = -H; i < W + H; i += p / 2) { line([[i, 0], [i + H, H]], 2, 2, "000000"); line([[i, H], [i + H, 0]], 2, 2, "000000"); }
    if (name == "scales") for (y = 0; y < H + p; y += p / 2) for (x = ((y / (p / 2)) % 2) * p / 2; x < W + p; x += p) ringLine(x, y, p * 0.49, p * 0.06);
    if (name == "honeycomb") for (y = 0; y < H + p; y += p * 0.5) for (x = ((y / (p * 0.5)) % 2) * p / 2; x < W + p; x += p) { var hx = poly(x, y, p * 0.36, 6, Math.PI / 6); hx.push(hx[0]); hx.push(hx[1]); line(hx, p * 0.05, p * 0.05); }
    if (name == "rings") for (x = 0; x < W + p; x += p) for (y = 0; y < H + p; y += p) { ringLine(x, y, p * 0.245, p * 0.05); shape(circ(x + p / 2, y + p / 2, 2), "000000"); }
    if (name == "pinstripe") for (x = 0; x < W + p; x += p) shape(rect(x, 0, x + 1.5, H), "000000");
    if (name == "rivetgrid") for (x = 0; x < W + p; x += p) for (y = 0; y < H + p; y += p) shape(circ(x, y, 2.6, 16), "000000");
    if (name == "chevron") for (y = 0; y < H + p; y += p / 2) { var c = []; for (x = 0; x <= W + p; x += p / 2) c.push([x, y + ((x / (p / 2)) % 2 ? p / 4 : 0)]); line(c, 1.6, 1.6, "000000"); }
    if (name == "waves") for (y = 0; y < H + p; y += p / 2) { var wv = []; for (x = -4; x <= W + 4; x += 2) wv.push([x, y + 6 * Math.sin(x / p * 2 * Math.PI) + 3 * Math.sin(x / p * 4 * Math.PI)]); line(wv, 2.2, 2.2, "000000"); }
    if (name == "crosshatch") for (i = -H; i < W + H; i += p) { line([[i, 0], [i + H, H]], 1, 1, "000000"); line([[i, H], [i + H, 0]], 1, 1, "000000"); }
    if (name == "basket") for (x = 0; x < W + p; x += p / 2) for (y = 0; y < H + p; y += p / 2) { var hz = ((x + y) / (p / 2)) % 2 == 0; for (i = 1; i < 4; i++) { if (hz) shape(rect(x + 2, y + i * p / 8, x + p / 2 - 2, y + i * p / 8 + 1.2), "000000"); else shape(rect(x + i * p / 8, y + 2, x + i * p / 8 + 1.2, y + p / 2 - 2), "000000"); } }
    if (name == "quatrefoil") for (x = 0; x < W + p; x += p / 2) for (y = 0; y < H + p; y += p / 2) { for (i = 0; i < 4; i++) { var a = Math.PI / 2 * i; ringLine(x + 7 * Math.cos(a), y + 7 * Math.sin(a), 6.8, 1.6); } }
    if (name == "fleur") for (x = 0; x < W + p; x += p / 2) for (y = 0; y < H + p; y += p / 2) { var off = ((x + y) / (p / 2)) % 2 ? p / 4 : 0; shape(petal(x + off, y + 8, -Math.PI / 2, 16, 4, 0.8), "000000"); shape(petal(x + off, y + 8, -Math.PI / 2 - 0.8, 11, 3, 0.8), "000000"); shape(petal(x + off, y + 8, -Math.PI / 2 + 0.8, 11, 3, 0.8), "000000"); }
}
function makePlate(idx) {
    var pl = PLATES[idx], name = "plate_" + (idx < 10 ? "0" : "") + idx + "_" + pl.name;
    if (!wanted(name)) return;
    var W = 256, H = 256, sil = SIL[idx % SIL.length];
    newDoc(name, W, H);
    var base = layer("base");
    shape(silhouette(sil, W, H, 2), "FFFFFF");
    var pat = layer("pattern");
    // 무늬를 원점 48(=테두리)에 맞춰 그림: 주기가 160의 약수라 48에서 시작해도 전체가 주기적
    XF = function (x, y) { return [x + 48 % pl.period - pl.period, y + 48 % pl.period - pl.period]; };
    COLLECT = { fill: [], cut: [] };
    platePattern(pl.name, W + pl.period * 2, H + pl.period * 2, pl.period);
    XF = null;
    flushCollect("000000");
    // 판 모양 밖은 지움
    sel(silhouette(sil, W, H, 10)); DOC.selection.invert(); DOC.selection.clear(); DOC.selection.deselect();
    recolor(pat, "5E574F"); pat.opacity = 72; // 게임에서 어두운 색이 곱해져도 새김이 보이게 진하게
    // 가장자리 띠: 밝은 테 + 어두운 홈 (회색조라 원래 색이 곱해짐)
    var rim = layer("rim");
    sel(silhouette(sil, W, H, 2)); subSel(silhouette(sil, W, H, 8)); fillSel("FFFFFF"); DOC.selection.deselect();
    sel(silhouette(sil, W, H, 8)); subSel(silhouette(sil, W, H, 11)); fillSel("6E675E"); DOC.selection.deselect();
    fx({ bevel: 3, depth: 120, shadow: 0 });
    savePng(name);
    DOC.close(SaveOptions.DONOTSAVECHANGES);
    LOG.push(name);
}

// ───────── 문장 (crest) 256x128 ─────────
var CRESTS = [];
function crest(name, fn) { CRESTS.push({ name: name, draw: fn }); }
crest("wingedGear", function (L) {
    onLayer(L.metal);
    for (var i = 0; i < 6; i++) { shape(petal(110, 70, Math.PI + 0.15 - i * 0.14, 90 - i * 10, 7, 0.8), "000000"); shape(petal(146, 70, -0.15 + i * 0.14, 90 - i * 10, 7, 0.8), "000000"); }
    onLayer(L.metal2); shapeCut(gearPts(128, 66, 12, 34, 28, 0), [circ(128, 66, 12)], "000000");
    onLayer(L.enamel); shape(circ(128, 66, 11), ENAMEL.ruby);
});
crest("haloStars", function (L) {
    onLayer(L.enamel); shape(circ(128, 72, 50, 120), ENAMEL.night);
    onLayer(L.metal2); ringShape(128, 72, 50, 56, "000000"); ringShape(128, 72, 40, 43, "000000");
    for (var i = 0; i < 20; i++) { var a = Math.PI + Math.PI * i / 19; shape(circ(128 + 61 * Math.cos(a), 72 + 61 * Math.sin(a), 3), "000000"); }
    for (var j = 0; j < 7; j++) shape(star(128 + 26 * Math.cos(j * 0.9), 72 + 22 * Math.sin(j * 0.9) - 6, 5, 2, 4, 0), "000000");
});
crest("guimardLamps", function (L) {
    onLayer(L.metal);
    line(bez(P(128, 120), P(128, 80), P(90, 70), P(70, 40), 30), 7, 4); line(bez(P(128, 120), P(128, 80), P(166, 70), P(186, 40), 30), 7, 4);
    line(bez(P(128, 120), P(124, 90), P(132, 60), P(128, 30), 30), 6, 3);
    onLayer(L.enamel);
    shape(ell(64, 32, 16, 12, -0.6), ENAMEL.amber); shape(ell(192, 32, 16, 12, 0.6), ENAMEL.amber); shape(ell(128, 22, 12, 16, 0), ENAMEL.ruby);
});
crest("peacockFan", function (L) {
    for (var i = 0; i < 9; i++) {
        var a = Math.PI + Math.PI * (i + 0.5) / 9, x = 128 + 78 * Math.cos(a), y = 118 + 78 * Math.sin(a);
        onLayer(L.metal); line([[128, 118], [x, y]], 3, 1.5);
        onLayer(L.enamel); shape(ell(x, y, 13, 9, a), ENAMEL.emerald); shape(ell(x, y, 8, 6, a), ENAMEL.peacock); shape(circ(x, y, 3), ENAMEL.night);
    }
    onLayer(L.metal); shape(circ(128, 118, 16), "000000");
});
crest("dragonflyCrest", function (L) {
    onLayer(L.enamel);
    shape(petal(128, 64, Math.PI + 0.25, 90, 14, 0.6), ENAMEL.opal, 85); shape(petal(128, 64, -0.25, 90, 14, 0.6), ENAMEL.opal, 85);
    shape(petal(128, 70, Math.PI - 0.3, 76, 12, 0.6), ENAMEL.jade, 85); shape(petal(128, 70, 0.3, 76, 12, 0.6), ENAMEL.jade, 85);
    onLayer(L.metal2); shape(ell(128, 76, 6, 40, 0), "000000"); shape(circ(128, 34, 9), "000000");
});
crest("sunburst", function (L) {
    onLayer(L.metal);
    for (var i = 0; i < 25; i++) { var a = Math.PI + Math.PI * i / 24, r = i % 2 ? 70 : 100; line([[128 + 30 * Math.cos(a), 124 + 30 * Math.sin(a)], [128 + r * Math.cos(a), 124 + r * Math.sin(a)]], 4, 1); }
    onLayer(L.enamel); shape(circ(128, 124, 30), ENAMEL.amber);
});
crest("clockFace", function (L) {
    onLayer(L.enamel); shape(circ(128, 70, 44, 120), ENAMEL.ivory);
    onLayer(L.metal2); ringShape(128, 70, 44, 52, "000000");
    for (var i = 0; i < 12; i++) { var a = 2 * Math.PI * i / 12; shape(circ(128 + 38 * Math.cos(a), 70 + 38 * Math.sin(a), i % 3 ? 2 : 3.5), "000000"); }
    line([[128, 70], [128, 38]], 4, 1); line([[128, 70], [150, 82]], 4, 1);
    for (var j = 0; j < 2; j++) line(spiral(j ? 196 : 60, 76, 18, j ? 0 : Math.PI, j ? 1.4 : -1.4, 0.4, 40), 5, 1.5);
});
crest("lilyTrio", function (L) {
    onLayer(L.enamel);
    for (var k = -1; k <= 1; k++) for (var i = 0; i < 3; i++) shape(petal(128 + k * 52, 108 - (k == 0 ? 20 : 0), -Math.PI / 2 + (i - 1) * 0.5, k == 0 ? 60 : 46, 11, 0.7), k == 0 ? ENAMEL.ivory : ENAMEL.violet);
    onLayer(L.metal); line([[40, 112], [216, 112]], 6, 6); for (var j = -1; j <= 1; j++) shape(circ(128 + j * 52, 108 - (j == 0 ? 20 : 0), 6), "000000");
});
crest("gearCrown", function (L) {
    onLayer(L.metal);
    shapeCut(rect(48, 88, 208, 112), [], "000000");
    for (var i = 0; i < 5; i++) { var x = 64 + i * 32, h = i == 2 ? 70 : (i % 2 ? 50 : 40); shape([[x - 12, 90], [x, 90 - h], [x + 12, 90]], "000000"); }
    onLayer(L.enamel); for (var j = 0; j < 5; j++) shape(circ(64 + j * 32, 100, 6), [ENAMEL.ruby, ENAMEL.sapphire, ENAMEL.emerald, ENAMEL.sapphire, ENAMEL.ruby][j]);
    onLayer(L.metal2); for (var k = 0; k < 5; k++) { var x2 = 64 + k * 32, h2 = k == 2 ? 70 : (k % 2 ? 50 : 40); shape(circ(x2, 90 - h2, 6), "000000"); }
});
crest("cartouche", function (L) {
    onLayer(L.metal);
    var c = []; for (var i = 0; i <= 40; i++) { var t = i / 40, a = Math.PI + Math.PI * t; c.push([128 + 96 * Math.cos(a), 112 + 70 * Math.sin(a) + 10 * Math.sin(t * Math.PI * 6)]); }
    shapeCut(c, [ell(128, 100, 70, 46, 0, 80)], "000000");
    line(spiral(36, 104, 16, 0, -1.6, 0.4, 40), 6, 2); line(spiral(220, 104, 16, Math.PI, 1.6, 0.4, 40), 6, 2);
    onLayer(L.enamel); shape(ell(128, 100, 70, 46, 0, 80), ENAMEL.wine);
});
crest("ginkgoPair", function (L) {
    for (var s = -1; s <= 1; s += 2) {
        var f = [[128, 116]];
        for (var i = 0; i <= 30; i++) { var a = -Math.PI / 2 + s * (0.15 + 1.0 * i / 30), r = 84 + 8 * Math.sin(i / 30 * Math.PI * 3); f.push([128 + r * Math.cos(a), 116 + r * Math.sin(a)]); }
        onLayer(L.metal); shape(f, "000000");
        onLayer(L.line); for (var j = 1; j < 10; j++) { var b = -Math.PI / 2 + s * (0.15 + 1.0 * j / 10); line([[128, 116], [128 + 78 * Math.cos(b), 116 + 78 * Math.sin(b)]], 1.4, 1); }
    }
    onLayer(L.enamel); shape(circ(128, 112, 10), ENAMEL.jade);
});
crest("poppyWreath", function (L) {
    onLayer(L.metal); var arc = []; for (var i = 0; i <= 40; i++) { var a = Math.PI * 1.05 + Math.PI * 0.9 * i / 40; arc.push([128 + 92 * Math.cos(a), 124 + 92 * Math.sin(a)]); } line(arc, 6, 6);
    for (var j = 0; j < 7; j++) {
        var b = Math.PI * 1.1 + Math.PI * 0.8 * j / 6, x = 128 + 92 * Math.cos(b), y = 124 + 92 * Math.sin(b);
        onLayer(L.enamel); for (var k = 0; k < 5; k++) { var c = 2 * Math.PI * k / 5; shape(circ(x + 7 * Math.cos(c), y + 7 * Math.sin(c), 8), ENAMEL.ruby); }
        onLayer(L.metal2); shape(circ(x, y, 4), "000000");
    }
});
crest("gaugeTwin", function (L) {
    for (var s = -1; s <= 1; s += 2) {
        var cx = 128 + s * 50;
        onLayer(L.enamel); shape(circ(cx, 70, 34, 96), ENAMEL.ivory);
        onLayer(L.metal); ringShape(cx, 70, 34, 41, "000000");
        onLayer(L.line);
        for (var i = 0; i <= 10; i++) { var a = Math.PI * 0.75 + Math.PI * 1.5 * i / 10; line([[cx + 26 * Math.cos(a), 70 + 26 * Math.sin(a)], [cx + 32 * Math.cos(a), 70 + 32 * Math.sin(a)]], 2, 2); }
        onLayer(L.line); line([[cx, 70], [cx + 24 * Math.cos(s > 0 ? 5.2 : 4.0), 70 + 24 * Math.sin(s > 0 ? 5.2 : 4.0)]], 3, 1);
    }
    onLayer(L.metal2); shape(rect(110, 60, 146, 80), "000000"); shape(circ(128, 70, 8), "000000");
});
crest("owlMask", function (L) { // 부엉이 가면 (지혜 · 밤의 조율사)
    onLayer(L.metal);
    shape([[60, 110], [80, 40], [110, 60], [128, 30], [146, 60], [176, 40], [196, 110]], "000000");
    onLayer(L.enamel); shape(circ(102, 80, 16), ENAMEL.amber); shape(circ(154, 80, 16), ENAMEL.amber);
    onLayer(L.metal2); ringShape(102, 80, 16, 21, "000000"); ringShape(154, 80, 16, 21, "000000"); shape(circ(102, 80, 6), "000000"); shape(circ(154, 80, 6), "000000");
    shape([[120, 96], [136, 96], [128, 112]], "000000");
});
crest("thistleSpire", function (L) {
    onLayer(L.metal);
    line(bez(P(128, 124), P(128, 100), P(128, 80), P(128, 50), 20), 8, 4);
    for (var i = 0; i < 8; i++) shape(petal(128, 50, -Math.PI / 2 + (i - 3.5) * 0.28, 46, 4, 1), "000000");
    onLayer(L.enamel); shape(ell(128, 60, 18, 14, 0), ENAMEL.violet);
    onLayer(L.metal2); line(bez(P(128, 110), P(100, 96), P(70, 108), P(40, 96), 20), 4, 2); line(bez(P(128, 110), P(156, 96), P(186, 108), P(216, 96), 20), 4, 2);
});
crest("keyStone", function (L) {
    onLayer(L.metal);
    shape([[96, 124], [84, 30], [172, 30], [160, 124]], "000000");
    onLayer(L.enamel); shape([[104, 116], [94, 40], [162, 40], [152, 116]], ENAMEL.sapphire);
    onLayer(L.metal2); shape(circ(128, 70, 10), "000000"); shape([[124, 74], [132, 74], [135, 100], [121, 100]], "000000");
    for (var s = -1; s <= 1; s += 2) line(bez(P(128 + s * 44, 110), P(128 + s * 70, 110), P(128 + s * 90, 90), P(128 + s * 110, 60), 20), 5, 2);
});
function makeCrest(cname, mat, mat2) {
    var name = "crest_" + cname;
    if (!wanted(name) || DONE[name]) return name; DONE[name] = true;
    newDoc(name, 256, 128);
    var L = { metal: layer("metal"), enamel: layer("enamel"), metal2: layer("metal2"), line: layer("engrave") };
    CUR = name; CIDX[cname].draw(L);
    finishLayers(L, mat, mat2, "", 4);
    savePng(name);
    DOC.close(SaveOptions.DONOTSAVECHANGES);
    LOG.push(name);
    return name;
}
var DONE = {};

// ───────── 모티프 8종 더 (2026-12-08 배정표용) ─────────
motif("valveWheel", function (L, v) { // 증기관 꺾임 + 밸브 손잡이
    var cx = E + [22, 18, 26, 16][v], R = [17, 15, 19, 13][v], sp = [4, 5, 6, 3][v];
    onLayer(L.metal);
    line([[E + 4, 96], [E + 4, E + 4], [96, E + 4]], 9, 9);
    shape(rect(E - 2, 80, E + 10, 86), "000000"); shape(rect(80, E - 2, 86, E + 10), "000000");
    onLayer(L.metal2);
    ringShape(cx, cx, R - 3.5, R, "000000");
    for (var i = 0; i < sp; i++) { var a = 2 * Math.PI * i / sp + v * 0.4; line([[cx, cx], [cx + (R - 2) * Math.cos(a), cx + (R - 2) * Math.sin(a)]], 2.6, 2.6); }
    onLayer(L.enamel); shape(circ(cx, cx, 4), ENAMEL.ruby);
});
motif("gasLamp", function (L, v) { // 가스등: 대각선 기둥 끝에 등롱
    var lx = [58, 52, 62, 48][v];
    onLayer(L.metal);
    line(bez(P(E - 2, E - 2), P(30, 34), P(lx - 18, lx - 8), P(lx - 8, lx - 8), 20), 5, 3);
    shape([[lx - 12, lx - 14], [lx + 4, lx - 14], [lx + 8, lx - 22], [lx - 16, lx - 22]], "000000"); // 갓
    shape([[lx - 10, lx + 8], [lx + 2, lx + 8], [lx - 4, lx + 14]], "000000");
    onLayer(L.enamel); shape(rect(lx - 10, lx - 14, lx + 2, lx + 8), [ENAMEL.amber, ENAMEL.opal, ENAMEL.amber, ENAMEL.jade][v]);
    onLayer(L.metal2); line([[lx - 4, lx - 14], [lx - 4, lx + 8]], 1.6, 1.6); shape(circ(lx - 4, lx - 26, 3), "000000");
});
motif("bellflower", function (L, v) { // 초롱꽃 줄기
    var n = [3, 2, 4, 3][v];
    onLayer(L.metal);
    var stem = bez(P(E - 2, E + 6), P(40, E - 6), P(70, E + 4), P(92, E + 16), 30);
    line(stem, 3.5, 2);
    for (var i = 0; i < n; i++) {
        var q = stem[Math.floor(8 + 18 * i / Math.max(1, n - 1))];
        line([q, [q[0], q[1] + 10]], 1.5, 1.2);
        onLayer(L.enamel); shape([[q[0] - 6, q[1] + 10], [q[0] + 6, q[1] + 10], [q[0] + 8, q[1] + 22], [q[0] + 3, q[1] + 19], [q[0], q[1] + 23], [q[0] - 3, q[1] + 19], [q[0] - 8, q[1] + 22]], [ENAMEL.violet, ENAMEL.sapphire, ENAMEL.ivory, ENAMEL.violet][v]);
        onLayer(L.metal);
    }
});
motif("shell", function (L, v) { // 로카유 조개
    var cx = E + [10, 8, 12, 6][v], R = [40, 34, 44, 30][v], n = [9, 7, 11, 13][v];
    onLayer(L.metal);
    var o = [[cx, cx]];
    for (var i = 0; i <= n * 4; i++) { var a = (Math.PI / 2) * i / (n * 4), r = R - 5 * Math.abs(Math.sin(i / 4 * Math.PI)); o.push([cx + r * Math.cos(a), cx + r * Math.sin(a)]); }
    shape(o, "000000");
    onLayer(L.line);
    for (var j = 0; j <= n; j++) { var b = (Math.PI / 2) * j / n; line([[cx + 4 * Math.cos(b), cx + 4 * Math.sin(b)], [cx + (R - 6) * Math.cos(b), cx + (R - 6) * Math.sin(b)]], 1.6, 0.8); }
    onLayer(L.enamel); shape(circ(cx + 5, cx + 5, 5), [ENAMEL.ivory, ENAMEL.opal, ENAMEL.ivory, ENAMEL.jade][v]);
});
motif("spiderweb", function (L, v) { // 거미줄 모서리 (아르누보 단골)
    var n = [6, 5, 7, 4][v], rings = [4, 3, 5, 3][v], R = [62, 54, 68, 48][v];
    onLayer(L.metal);
    for (var i = 0; i <= n; i++) { var a = (Math.PI / 2) * i / n; line([[E - 4, E - 4], [E - 4 + R * Math.cos(a), E - 4 + R * Math.sin(a)]], 2.2, 1.2); }
    for (var k = 1; k <= rings; k++) {
        var rr = R * k / (rings + 0.4), pts = [];
        for (var j = 0; j <= n; j++) { var b = (Math.PI / 2) * j / n; pts.push([E - 4 + rr * Math.cos(b), E - 4 + rr * Math.sin(b)]); if (j < n) { var c2 = (Math.PI / 2) * (j + 0.5) / n; pts.push([E - 4 + rr * 0.9 * Math.cos(c2), E - 4 + rr * 0.9 * Math.sin(c2)]); } }
        line(pts, 1.4, 1.4);
    }
    onLayer(L.enamel); shape(ell(E + R * 0.42, E + R * 0.42, 5, 7, Math.PI / 4), [ENAMEL.ruby, ENAMEL.night, ENAMEL.amber, ENAMEL.ruby][v]);
});
motif("crescent", function (L, v) { // 초승달과 별
    var cx = E + [20, 16, 24, 18][v], R = [22, 19, 25, 17][v];
    onLayer(L.metal);
    shapeCut(circ(cx, cx, R, 80), [circ(cx + R * 0.42, cx - R * 0.3, R * 0.86, 80)], "000000");
    onLayer(L.metal2);
    var st = [[cx + 18, cx + 6], [cx + 6, cx + 24], [cx + 28, cx + 22]];
    for (var i = 0; i < [3, 2, 3, 1][v]; i++) shape(star(st[i][0], st[i][1], 5, 2, 4, 0.3), "000000");
    onLayer(L.enamel); shape(circ(cx - R * 0.55, cx + R * 0.3, 3), ENAMEL.opal);
});
motif("quill", function (L, v) { // 깃펜
    var len = [70, 60, 78, 54][v], a = Math.PI / 4 + [0, 0.12, -0.1, 0.2][v];
    onLayer(L.enamel);
    shape(petal(E - 2, E - 2, a, len, 11, 0.9), [ENAMEL.ivory, ENAMEL.opal, ENAMEL.ivory, ENAMEL.jade][v], 90);
    onLayer(L.line);
    for (var i = 2; i < 12; i++) { var t = i / 12, x = E - 2 + len * t * Math.cos(a), y = E - 2 + len * t * Math.sin(a); line([[x, y], [x + 9 * Math.cos(a + 1.1), y + 9 * Math.sin(a + 1.1)]], 1, 0.5); line([[x, y], [x + 9 * Math.cos(a - 1.1), y + 9 * Math.sin(a - 1.1)]], 1, 0.5); }
    onLayer(L.metal); line([[E - 6, E - 6], [E - 2 + len * Math.cos(a), E - 2 + len * Math.sin(a)]], 3, 1);
    shape([[E - 8, E - 8], [E, E - 4], [E - 4, E]], "000000");
});
motif("chain", function (L, v) { // 사슬 + 매달린 장식
    var n = [4, 3, 5, 3][v], step = [16, 19, 13, 20][v];
    onLayer(L.metal);
    for (var i = 0; i < n; i++) {
        ringShape(0, 0, 0, 0, "000000"); // (빈 호출 아님: 아래 두 줄이 실제 고리)
        var x = E + 8 + i * step;
        shapeCut(ell(x, E + 2, step * 0.55, 4.5, 0, 32), [ell(x, E + 2, step * 0.55 - 2.6, 2, 0, 32)], "000000");
        shapeCut(ell(E + 2, x, 4.5, step * 0.55, 0, 32), [ell(E + 2, x, 2, step * 0.55 - 2.6, 0, 32)], "000000");
    }
    line([[E + 4, E + 4], [E + 22, E + 22]], 2, 2);
    onLayer(L.enamel); shape(poly(E + 27, E + 27, 7, 4, Math.PI / 4), [ENAMEL.ruby, ENAMEL.sapphire, ENAMEL.emerald, ENAMEL.amber][v]);
    onLayer(L.metal2); ringShape(E + 27, E + 27, 7, 9.5, "000000");
});
var MIDX = {};
for (var mi = 0; mi < MOTIF.length; mi++) MIDX[MOTIF[mi].name] = MOTIF[mi];

// ───────── 문장 더 ─────────
crest("glassVault", function (L) { // 그랑 팔레의 철골 유리 궁륭
    onLayer(L.enamel); var vault = []; for (var i = 0; i <= 40; i++) { var a = Math.PI + Math.PI * i / 40; vault.push([128 + 104 * Math.cos(a), 124 + 100 * Math.sin(a)]); } shape(vault, ENAMEL.opal, 80);
    onLayer(L.metal); for (var r = 0; r < 3; r++) { var arc = []; for (var j = 0; j <= 40; j++) { var b = Math.PI + Math.PI * j / 40; arc.push([128 + (104 - r * 30) * Math.cos(b), 124 + (100 - r * 30) * Math.sin(b)]); } line(arc, r == 0 ? 7 : 4, r == 0 ? 7 : 4); }
    for (var k = 0; k <= 8; k++) { var c = Math.PI + Math.PI * k / 8; line([[128 + 14 * Math.cos(c), 124 + 14 * Math.sin(c)], [128 + 104 * Math.cos(c), 124 + 100 * Math.sin(c)]], 3, 3); }
    onLayer(L.metal2); shape(rect(14, 114, 242, 126), "000000"); shape(circ(128, 124, 14), "000000");
});
crest("metroSign", function (L) { // 메트로폴리탱 간판 아치
    onLayer(L.metal); line(bez(P(20, 124), P(30, 40), P(80, 20), P(128, 20), 30), 6, 6); line(bez(P(236, 124), P(226, 40), P(176, 20), P(128, 20), 30), 6, 6);
    onLayer(L.enamel); shape(rect(58, 40, 198, 76), ENAMEL.ivory);
    onLayer(L.metal2); shapeCut(rect(52, 34, 204, 82), [rect(58, 40, 198, 76)], "000000");
    onLayer(L.line); for (var i = 0; i < 9; i++) shape(rect(70 + i * 14, 50, 78 + i * 14, 66), "000000", 80); // 글자 자리 (간판의 글씨 흉내)
    onLayer(L.enamel); shape(ell(26, 30, 10, 14, -0.4), ENAMEL.amber); shape(ell(230, 30, 10, 14, 0.4), ENAMEL.amber);
});
crest("laurel", function (L) { // 월계관 (새 리더)
    for (var s = -1; s <= 1; s += 2) for (var i = 0; i < 8; i++) {
        var a = Math.PI / 2 + s * (0.3 + i * 0.3), x = 128 + 80 * Math.cos(a), y = 40 + 80 * Math.sin(a);
        onLayer(L.metal); shape(petal(x, y, a + s * 1.9, 26, 7, 0.9), "000000");
    }
    onLayer(L.metal2); shape(star(128, 66, 22, 9, 5, -Math.PI / 2), "000000");
    onLayer(L.enamel); shape(circ(128, 66, 7), ENAMEL.ruby);
});
crest("compass", function (L) { // 나침반 장미 (오토 = 길잡이)
    onLayer(L.enamel); shape(circ(128, 70, 46, 96), ENAMEL.night);
    onLayer(L.metal); ringShape(128, 70, 46, 54, "000000");
    onLayer(L.metal2); shape(star(128, 70, 44, 8, 4, -Math.PI / 2), "000000"); shape(star(128, 70, 28, 6, 4, -Math.PI / 4), "000000");
    for (var s = -1; s <= 1; s += 2) line(spiral(128 + s * 84, 80, 18, s > 0 ? Math.PI : 0, s > 0 ? 1.5 : -1.5, 0.4, 40), 5, 1.5);
});
crest("hourglass", function (L) { // 모래시계
    onLayer(L.metal); shape(rect(92, 14, 164, 24), "000000"); shape(rect(92, 112, 164, 122), "000000"); line([[98, 24], [98, 112]], 4, 4); line([[158, 24], [158, 112]], 4, 4);
    onLayer(L.enamel); shape([[104, 26], [152, 26], [132, 68], [152, 110], [104, 110], [124, 68]], ENAMEL.opal, 80); shape([[112, 104], [144, 104], [128, 86]], ENAMEL.amber);
    onLayer(L.metal2); for (var s = -1; s <= 1; s += 2) line(bez(P(128 + s * 40, 70), P(128 + s * 70, 50), P(128 + s * 90, 90), P(128 + s * 112, 66), 24), 5, 2);
});
crest("balance", function (L) { // 저울 (기여도 = 공을 다는 저울)
    onLayer(L.metal); line([[128, 120], [128, 26]], 6, 4); line([[50, 40], [206, 40]], 5, 5); shape(rect(108, 114, 148, 124), "000000");
    onLayer(L.metal2); for (var s = -1; s <= 1; s += 2) { line([[128 + s * 74, 40], [128 + s * 92, 84]], 1.6, 1.6); line([[128 + s * 74, 40], [128 + s * 56, 84]], 1.6, 1.6); shape([[128 + s * 50, 84], [128 + s * 98, 84], [128 + s * 86, 96], [128 + s * 62, 96]], "000000"); }
    onLayer(L.enamel); shape(circ(128, 22, 8), ENAMEL.emerald);
});
var CIDX = {};
for (var ci = 0; ci < CRESTS.length; ci++) CIDX[CRESTS[ci].name] = CRESTS[ci];

// ───────── 버튼: 256x128, 요소 [10,16,246,112], 끝마개 56 · 위아래 32 ─────────
// 양 끝에 모서리 모티프(0.45배) 둘 + 가운데 보석(cp). 가운데는 늘어나는 변이라 선만
var BR = [10, 16, 246, 112];
var CP = {
    gem: function (x, y) { onLayer(L_.metal2); shape(circ(x, y, 9), "000000"); onLayer(L_.enamel); shape(circ(x, y, 6.5), CPEN); },
    marquise: function (x, y) { onLayer(L_.metal2); shape(ell(x, y, 6, 11, 0), "000000"); onLayer(L_.enamel); shape(ell(x, y, 4, 8.5, 0), CPEN); },
    gear: function (x, y) { onLayer(L_.metal2); shapeCut(gearPts(x, y, 8, 10, 7.5, 0), [circ(x, y, 3)], "000000"); },
    rivets: function (x, y) { onLayer(L_.metal2); for (var i = -1; i <= 1; i++) shape(circ(x, y + i * 9, 3), "000000"); },
    fleur: function (x, y) { onLayer(L_.metal2); shape(petal(x, y + 8, -Math.PI / 2, 18, 4, 0.8), "000000"); shape(petal(x, y + 4, -Math.PI / 2 - 0.9, 11, 3, 0.8), "000000"); shape(petal(x, y + 4, -Math.PI / 2 + 0.9, 11, 3, 0.8), "000000"); },
    star: function (x, y) { onLayer(L_.metal2); shape(star(x, y, 10, 4, 5, -Math.PI / 2), "000000"); },
    ring: function (x, y) { onLayer(L_.metal2); ringShape(x, y, 5, 9, "000000"); onLayer(L_.enamel); shape(circ(x, y, 4.5), CPEN); },
    lozenge: function (x, y) { onLayer(L_.metal2); shape(poly(x, y, 11, 4, 0), "000000"); onLayer(L_.enamel); shape(poly(x, y, 7, 4, 0), CPEN); },
    crescent: function (x, y) { onLayer(L_.metal2); shapeCut(circ(x, y, 9), [circ(x + 4, y - 3, 8)], "000000"); },
    dial: function (x, y) { onLayer(L_.enamel); shape(circ(x, y, 8), ENAMEL.ivory); onLayer(L_.metal2); ringShape(x, y, 8, 10.5, "000000"); onLayer(L_.line); line([[x, y], [x + 6, y - 4]], 1.6, 0.8); },
    bud: function (x, y) { onLayer(L_.metal2); shape(petal(x, y + 10, -Math.PI / 2, 10, 5, 0.8), "000000"); onLayer(L_.enamel); shape(ell(x, y - 3, 6, 8, 0), CPEN); },
    cross: function (x, y) { onLayer(L_.metal2); shape(rect(x - 2.5, y - 10, x + 2.5, y + 10), "000000"); shape(rect(x - 10, y - 2.5, x + 10, y + 2.5), "000000"); shape(circ(x, y, 4), "000000"); }
};
var L_ = null, CPEN = "";
// 버튼 끝마개 (왼쪽 끝 모양, 오른쪽은 뒤집어 그림): 5가지
var CAPS = ["ogee", "point", "round", "notch", "scroll"];
function capPts(kind) {
    var b = BR[0], x1 = b + 30, t = 11, u = 117, m = 64;
    if (kind == "ogee") return [[x1, t], [b + 4, t]].concat(bez(P(b + 4, t), P(b - 8, 30), P(b - 10, 50), P(b - 12, m), 12), bez(P(b - 12, m), P(b - 10, 78), P(b - 8, 98), P(b + 4, u), 12), [[x1, u]], bez(P(x1, u), P(x1 - 9, 90), P(x1 - 9, 38), P(x1, t), 12));
    if (kind == "point") return [[x1, t], [b + 2, t], [b - 12, m], [b + 2, u], [x1, u], [x1 - 7, m]];
    if (kind == "round") { var r = [[x1, t]]; for (var i = 0; i <= 24; i++) { var a = -Math.PI / 2 - Math.PI * i / 24; r.push([b + 12 + 22 * Math.cos(a), m + 53 * Math.sin(a)]); } r.push([x1, u]); return r; }
    if (kind == "notch") return [[x1, t], [b - 6, t], [b - 6, 40], [b + 6, 52], [b + 6, 76], [b - 6, 88], [b - 6, u], [x1, u], [x1 - 7, m]];
    return [[x1, t], [b, t]].concat(bez(P(b, t), P(b - 16, 20), P(b - 16, 52), P(b, m), 12), bez(P(b, m), P(b - 16, 76), P(b - 16, 108), P(b, u), 12), [[x1, u], [x1 - 7, m]]);
}
function makeButton(a) {
    if (!wanted(a.asset)) return;
    var W = 256, H = 128;
    newDoc(a.asset, W, H);
    var L = { metal: layer("metal"), enamel: layer("enamel"), metal2: layer("metal2"), line: layer("engrave") };
    var C = { metal: layer("cmetal"), enamel: layer("cenamel"), metal2: layer("cmetal2"), line: layer("cengrave") };
    drawEdge(L, a.edge, BR, 0.7, ENAMEL[a.en]);
    // 끝마개: 변 레이어에 양쪽
    var cap = CAPS[hashIdx(a.id, CAPS.length)], cs = cornersOf(W, H);
    onLayer(L.metal);
    XF = cs[0]; shape(capPts(cap), "000000"); XF = cs[1]; shape(capPts(cap), "000000"); XF = null;
    // 왼쪽 위 · 왼쪽 아래 모서리 모티프 + 가운데 보석 → 좌우로 뒤집어 복사
    var s = 0.42, o = E * s;
    drawMotif(C, a.top, cs[0], BR[0] - o, BR[1] - o, s, false);
    drawMotif(C, a.top, cs[2], BR[0] - o, H - BR[3] - o, s, false);
    L_ = C; CPEN = ENAMEL[a.en];
    CP[a.cp](BR[0] + 12, H / 2);
    var ks = ["metal", "enamel", "metal2", "line"];
    for (var i = 0; i < 4; i++) mirrorMerge(C[ks[i]], true);
    finishLayers(L, a.mat, a.mat2, ENAMEL[a.en], 2);
    finishLayers(C, a.mat, a.mat2, ENAMEL[a.en], 2);
    savePng(a.asset);
    DOC.close(SaveOptions.DONOTSAVECHANGES);
    LOG.push(a.asset);
}

// ───────── 둥근 메달 (일시정지 · AUTO), 기둥 (버튼 양옆), 화살 (‹ ›) ─────────
function makeMedal(a) {
    if (!wanted(a.asset)) return;
    newDoc(a.asset, 256, 256);
    var L = { metal: layer("metal"), enamel: layer("enamel"), metal2: layer("metal2"), line: layer("engrave") };
    L_ = L; CPEN = ENAMEL[a.en];
    if (a.style == "gauge") {
        onLayer(L.metal); ringShape(128, 128, 92, 112, "000000");
        onLayer(L.line); for (var i = 0; i < 24; i++) { var t = 2 * Math.PI * i / 24; line([[128 + 96 * Math.cos(t), 128 + 96 * Math.sin(t)], [128 + 106 * Math.cos(t), 128 + 106 * Math.sin(t)]], i % 2 ? 2 : 4, 2); }
        onLayer(L.metal2); for (var j = 0; j < 8; j++) { var u = 2 * Math.PI * j / 8 + 0.2; shape(circ(128 + 102 * Math.cos(u), 128 + 102 * Math.sin(u), 4.5), "000000"); }
        XF = null; CP.crescent(128, 30); CP.star(128, 226);
    } else {
        onLayer(L.metal); shapeCut(gearPts(128, 128, 16, 122, 108, 0), [circ(128, 128, 94, 120)], "000000");
        onLayer(L.enamel); ringShape(128, 128, 94, 100, ENAMEL[a.en]);
        onLayer(L.metal2); for (var k = 0; k < 4; k++) { var w = Math.PI / 2 * k + Math.PI / 4; shape(circ(128 + 97 * Math.cos(w), 128 + 97 * Math.sin(w), 7), "000000"); }
    }
    finishLayers(L, a.mat, a.mat2, ENAMEL[a.en], 4);
    savePng(a.asset); DOC.close(SaveOptions.DONOTSAVECHANGES); LOG.push(a.asset);
}
function makeFlank(fname, mat, mat2, en) { // 128x256, 왼쪽 기둥 (오른쪽은 게임에서 좌우 뒤집음). 요소 쪽은 오른쪽 가장자리
    var name = "flank_" + fname;
    if (!wanted(name) || DONE[name]) return name; DONE[name] = true;
    newDoc(name, 128, 256);
    var L = { metal: layer("metal"), enamel: layer("enamel"), metal2: layer("metal2"), line: layer("engrave") };
    if (fname == "guimardPost") { // 기마르 입구 기둥: 땅에서 휘어 올라가 붉은 봉오리 등
        onLayer(L.metal); line(bez(P(70, 252), P(60, 170), P(96, 120), P(70, 40), 50), 12, 6);
        shape(petal(60, 150, -2.4, 40, 9, 0.9), "000000"); shape(petal(84, 110, -0.7, 34, 8, 0.9), "000000");
        onLayer(L.enamel); shape(ell(64, 26, 20, 26, 0.25), ENAMEL.ruby); shape(ell(60, 20, 8, 10, 0.25), "FFB070");
        onLayer(L.metal2); shapeCut(ell(66, 34, 24, 10, 0.2), [ell(66, 30, 18, 7, 0.2)], "000000"); shape(rect(52, 236, 96, 252), "000000");
    } else if (fname == "gasLampPost") { // 가스등 기둥 두 개 달린 팔
        onLayer(L.metal); shape(rect(58, 60, 70, 248), "000000"); shape(rect(44, 236, 84, 252), "000000");
        line(bez(P(64, 90), P(40, 80), P(26, 66), P(30, 44), 20), 5, 4); line(bez(P(64, 90), P(88, 80), P(102, 66), P(98, 44), 20), 5, 4);
        for (var s = 0; s < 2; s++) { var x = s ? 98 : 30; shape([[x - 12, 30], [x + 12, 30], [x + 16, 20], [x - 16, 20]], "000000"); onLayer(L.enamel); shape(rect(x - 9, 30, x + 9, 50), ENAMEL.amber); onLayer(L.metal); }
        onLayer(L.metal2); for (var r = 0; r < 4; r++) ringShape(64, 110 + r * 34, 6, 9, "000000");
    } else { // spirePost: 엉겅퀴 첨탑 (최종 보스)
        onLayer(L.metal); shape([[56, 252], [64, 30], [72, 252]], "000000");
        for (var i = 0; i < 6; i++) { shape(petal(64, 60 + i * 30, Math.PI + 0.5, 34 - i * 3, 5, 1.1), "000000"); shape(petal(64, 60 + i * 30, -0.5, 34 - i * 3, 5, 1.1), "000000"); }
        onLayer(L.enamel); shape(ell(64, 34, 12, 18, 0), ENAMEL.violet);
        onLayer(L.metal2); shape(star(64, 14, 12, 4, 4, 0), "000000");
    }
    finishLayers(L, mat, mat2, ENAMEL[en], 3);
    savePng(name); DOC.close(SaveOptions.DONOTSAVECHANGES); LOG.push(name);
    return name;
}
function makeArrow(a) { // 128x256 세로 카르투슈 (‹ ›), 가운데 투명
    if (!wanted(a.asset)) return;
    newDoc(a.asset, 128, 256);
    var L = { metal: layer("metal"), enamel: layer("enamel"), metal2: layer("metal2"), line: layer("engrave") };
    onLayer(L.metal);
    line(bez(P(96, 12), P(30, 30), P(18, 100), P(40, 128), 30), 7, 4); line(bez(P(96, 244), P(30, 226), P(18, 156), P(40, 128), 30), 7, 4);
    line(spiral(100, 22, 12, Math.PI * 0.5, -1.6, 0.4, 40), 5, 1.5); line(spiral(100, 234, 12, -Math.PI * 0.5, 1.6, 0.4, 40), 5, 1.5);
    onLayer(L.enamel); shape(poly(40, 128, 12, 4, 0), ENAMEL[a.en]);
    onLayer(L.metal2); ringShape(40, 128, 12, 16, "000000");
    finishLayers(L, a.mat, a.mat2, ENAMEL[a.en], 3);
    savePng(a.asset); DOC.close(SaveOptions.DONOTSAVECHANGES); LOG.push(a.asset);
}
function plateName(i) { return "plate_" + (i < 10 ? "0" : "") + i + "_" + PLATES[i].name; }
function plateIdx(n) { for (var i = 0; i < PLATES.length; i++) if (PLATES[i].name == n) return i; throw new Error("판 없음 " + n); }

function writeLog() { var f = new File(PSD_DIR + "/../_ornate_log.txt"); f.encoding = "UTF-8"; f.open("w"); f.write(LOG.join("\n")); f.close(); }

// ═════════════════════════ 배정표: 어떤 UI를 어떤 장식으로 ═════════════════════════
// 맞춤 규칙 (게임의 Ornate.cs가 읽음): "label:글자"(버튼 글자 그대로) · "label^:앞부분" · "label$:끝부분" · "label*:포함"
//   "tag:이름"(코드에서 붙인 이름표) · "name:오브젝트 이름" · "sheet:창 제목" · "modal:창 제목" (^ $ * 똑같이) · "card:카드 색" · "pool:범주"
// 버튼 글자는 "(Space)" 같은 단축키 안내와 서식 태그를 뗀 뒤 비교
// 같은 기능(뒤로 · 닫기 · 취소 · 메인 화면으로 · 포기)은 어느 화면에서나 같은 모양: 찾기 쉬워야 해서. 그 밖에는 전부 다름
function c(nm) { var p = nm.split("/"); return { name: p[0], v: +p[1] }; }
var ASSIGN = [];
// 틀: id, 종류(window/panel/tile/card), 자리 설명, 맞춤, 위 모서리, 아래 모서리, 곁장식, 재질, 재질2, 에나멜, 변, 문장, 판
function F(id, kind, desc, match, top, bottom, acc, mat, mat2, en, edge, crest, plate) {
    ASSIGN.push({ id: id, kind: kind, desc: desc, match: match, top: c(top), bottom: bottom ? c(bottom) : null, acc: acc ? c(acc) : null,
        mat: mat, mat2: mat2, en: en, edge: edge, crest: crest, plate: plate, asset: "frame_" + id.replace(/\./g, "_") });
}
// 버튼: id, 종류(primary/secondary/danger/plain), 자리 설명, 맞춤, 끝마개 모티프, 가운데 보석, 재질, 재질2, 에나멜, 변, 판, 양옆 기둥, 문장
function B(id, kind, desc, match, top, cp, mat, mat2, en, edge, plate, flank, crest) {
    ASSIGN.push({ id: id, kind: kind, desc: desc, match: match, top: c(top), cp: cp, mat: mat, mat2: mat2, en: en, edge: edge,
        plate: plate, flank: flank || null, crest: crest || null, asset: "btn_" + id.replace(/\./g, "_") });
}

// ── 창 (화면 가운데 뜨는 큰 틀 + 위 문장) ──
F("hub.hero", "window", "메인 · [전투 진입] 큰 칸 (파티 초상)", "tag:hub.hero", "guimardBud/0", "fanCanopy/0", "gasLamp/0", "gold", "verdigr", "amber", "inlay", "glassVault", "damask");
F("sheet.party_equip", "window", "여정 지도 · [파티 · 장비] 창", "sheet:파티 · 장비", "cogWing/0", "rivetPlate/0", "gear/0", "bronze", "iron", "emerald", "barInner", "gearCrown", "rivetgrid");
F("sheet.saved_party", "window", "전투 진입 · [저장 파티] 창", "sheet:저장 파티", "lily/0", "ginkgo/0", "bellflower/0", "brass", "nickel", "violet", "double", "lilyTrio", "fleur");
F("sheet.auto", "window", "전투 진입 · [오토 조작] 창", "sheet:오토 조작", "gaugeDial/0", "gear/1", "valveWheel/0", "copper", "brass", "night", "stepped", "clockFace", "guilloche");
F("sheet.unlock", "window", "전투원 보기 · [○○ 해금] 창", "sheet$: 해금", "keyhole/0", "peacockEye/0", "chain/0", "gold", "iron", "sapphire", "bimetal", "keyStone", "scales");
F("sheet.settings", "window", "[설정] 창 (메인 · 전투 공통)", "sheet:설정", "valveWheel/1", "chain/1", "gaugeDial/1", "nickel", "brass", "jade", "triple", "gaugeTwin", "crosshatch");
F("battle.pause", "window", "전투 · 일시정지 판", "name:PausePanel", "crescent/0", "constellation/0", "spiderweb/0", "verdigr", "gold", "night", "inlay", "haloStars", "waves");
F("modal.abandon", "window", "전투 · 포기 확인 창 (여정 포기 · 이 장 그만두기)", "modal$:그만둘까요?|modal$:포기할까요?", "spiderweb/1", "keyhole/1", "crescent/1", "iron", "copper", "wine", "bar", "owlMask", "lattice");
F("modal.result", "window", "전투 결과 창 (승리 · 패배 · 기록 · 이벤트 보상 탭)", "tag:battle.end", "sunrise/0", "whiplash/0", "dragonfly/0", "gold", "brass", "ruby", "double", "wingedGear", "honeycomb");
F("modal.joker", "window", "전투 · 조커: 가져올 카드 고르기", "modal^:조커", "peacockEye/1", "iris/0", "quill/0", "brass", "verdigr", "peacock", "inlay", "peacockFan", "quatrefoil");
F("modal.discard", "window", "전투 · 버릴 카드 고르기", "modal^:버릴 카드", "dragonfly/1", "shell/0", "quill/1", "nickel", "copper", "opal", "barInner", "dragonflyCrest", "chevron");
F("modal.super", "window", "전투 · 초강화 고르기", "modal^:초강화", "sunrise/1", "muchaHalo/0", "zigzagMosaic/0", "gold", "copper", "amber", "stepped", "sunburst", "rings");
F("modal.event_pick", "window", "전투 결과 · 이벤트 (카드 · 전투원 강화, 부활)", "modal^:이벤트:|modal^:회복 이벤트", "poppy/0", "acanthus/0", "bellflower/1", "copper", "gold", "ruby", "bimetal", "poppyWreath", "basket");
F("modal.leader", "window", "전투 결과 · 새 리더 고르기", "modal^:리더 ", "muchaHalo/1", "lily/1", "cogWing/1", "brass", "gold", "wine", "triple", "laurel", "pinstripe");
F("modal.shop", "window", "여정 · 상점 / 정비소 · 상점 (복제 · 제거 · 받을 전투원 포함)", "modal*:상점", "shell/1", "ginkgo/1", "chain/2", "bronze", "brass", "amber", "double", "ginkgoPair", "guilloche");
F("modal.equip", "window", "여정 · 장비 획득 (누구에게 장착)", "modal^:장비 획득", "gear/2", "rivetPlate/1", "cogWing/2", "iron", "brass", "amber", "barInner", "thistleSpire", "rivetgrid");
F("modal.event", "window", "여정 · 이벤트 창 (제목이 이벤트마다 다름)", "tag:journey.modal", "acanthus/1", "iris/1", "whiplash/1", "verdigr", "bronze", "jade", "inlay", "cartouche", "damask");
F("auto.editor", "window", "오토 규칙 편집 창", "tag:auto.editor", "gaugeDial/2", "valveWheel/2", "gear/3", "copper", "nickel", "sapphire", "stepped", "compass", "crosshatch");
F("auto.option", "window", "오토 편집 · 항목 고르기 창", "tag:auto.option", "constellation/1", "quill/2", "sunrise/2", "nickel", "copper", "violet", "double", "hourglass", "pinstripe");
F("contribution", "window", "기여도 창", "tag:contribution", "zigzagMosaic/1", "poppy/1", "fanCanopy/1", "bronze", "gold", "emerald", "bimetal", "balance", "waves");
F("saveselect", "window", "여정 끝 · 저장할 칸 고르기 창", "tag:saveselect", "ginkgo/2", "lily/2", "shell/1", "brass", "verdigr", "jade", "triple", null, "scales");
F("tutorial.bubble", "window", "튜토리얼 안내 말풍선", "name:TutBubble", "dragonfly/2", null, "lily/3", "verdigr", "brass", "jade", "double", null, "fleur");
F("story.dialog", "window", "스토리 대화 상자", "tag:story.dialog", "iris/2", "whiplash/2", "bellflower/2", "brass", "copper", "violet", "inlay", null, "damask");

// ── 판 (화면에 붙은 큰 판) ──
F("entry.member", "panel", "전투 진입 · 왼쪽 전투원 판", "tag:entry.member", "whiplash/3", null, "lily/3", "brass", "verdigr", "peacock", "double", null, "damask");
F("entry.card", "panel", "전투 진입 · 오른쪽 시작 카드 판", "tag:entry.card", "peacockEye/2", null, "poppy/2", "copper", "gold", "wine", "inlay", null, "quatrefoil");
F("party.slot0", "panel", "파티 편성 · 1번 자리", "tag:party.slot0", "guimardBud/1", null, "bellflower/0", "brass", "verdigr", "amber", "bar", null, "rings");
F("party.slot1", "panel", "파티 편성 · 2번 자리", "tag:party.slot1", "fanCanopy/2", null, "gear/0", "copper", "brass", "opal", "double", null, "scales");
F("party.slot2", "panel", "파티 편성 · 3번 자리", "tag:party.slot2", "dragonfly/3", null, "quill/0", "nickel", "verdigr", "jade", "triple", null, "honeycomb");
F("party.slot3", "panel", "파티 편성 · 4번 자리", "tag:party.slot3", "muchaHalo/2", null, "crescent/0", "bronze", "gold", "wine", "stepped", null, "fleur");
F("party.empty", "panel", "파티 편성 · 빈 자리", "tag:party.empty", "spiderweb/2", null, null, "iron", "nickel", "night", "bar", null, "crosshatch");
F("party.info", "panel", "파티 편성 · 오른쪽 파티 정보 판", "tag:party.info", "volute/0", null, "gear/1", "brass", "copper", "sapphire", "barInner", null, "guilloche");
F("story.list", "panel", "스토리 · 장 목록", "tag:story.list", "bellflower/3", null, "lily/0", "brass", "nickel", "violet", "double", null, "pinstripe");
F("story.detail", "panel", "스토리 · 장 설명", "tag:story.detail", "quill/3", null, "iris/1", "copper", "brass", "ivory", "inlay", null, "damask");
F("challenge.list", "panel", "도전 · 스테이지 목록", "tag:challenge.list", "chain/3", null, "rivetPlate/0", "iron", "brass", "ruby", "stepped", null, "rivetgrid");
F("challenge.detail", "panel", "도전 · 스테이지 설명", "tag:challenge.detail", "rivetPlate/2", null, "zigzagMosaic/1", "bronze", "copper", "amber", "bimetal", null, "chevron");
F("codex.list", "panel", "전투원 보기 · 전투원 목록", "tag:codex.list", "ginkgo/3", null, "peacockEye/0", "verdigr", "brass", "peacock", "double", null, "scales");
F("codex.detail", "panel", "전투원 보기 · 패시브 · 카드 판", "tag:codex.detail", "acanthus/3", null, "muchaHalo/0", "brass", "verdigr", "emerald", "inlay", null, "quatrefoil");
F("codex.equip", "panel", "장비 도감 · 장비 설명 판", "tag:codex.equip", "gear/3", null, "valveWheel/1", "iron", "copper", "amber", "barInner", null, "basket");
F("saves.detail", "panel", "전투원 보기 · 세이브 탭 설명 판", "tag:saves.detail", "keyhole/2", null, "chain/1", "nickel", "brass", "sapphire", "triple", null, "lattice");
F("pausecodex.list", "panel", "전투 · 전체 카드 목록", "tag:pausecodex.list", "constellation/2", null, "crescent/2", "verdigr", "nickel", "night", "double", null, "waves");
F("pausecodex.detail", "panel", "전투 · 전체 카드 설명", "tag:pausecodex.detail", "crescent/2", null, "constellation/1", "nickel", "verdigr", "opal", "inlay", null, "honeycomb");
F("end.mvp", "panel", "전투 결과 · MVP 칸", "tag:end.mvp", "sunrise/2", null, "cogWing/2", "gold", "copper", "ruby", "stepped", null, "rings");
F("end.reward", "panel", "전투 결과 · 보상 칸", "tag:end.reward", "zigzagMosaic/2", null, "poppy/0", "brass", "gold", "emerald", "bimetal", null, "basket");
F("journey.map", "panel", "여정 지도 · 지도 판", "tag:journey.map", "whiplash/2", null, "guimardBud/1", "verdigr", "brass", "amber", "inlay", null, "lattice"); // 위 문장은 체력 막대와 겹쳐서 뺌
F("journey.next", "panel", "여정 지도 · 다음 막 판", "tag:journey.next", "fanCanopy/3", null, "sunrise/1", "gold", "verdigr", "opal", "double", null, "chevron");
F("choice.battle", "tile", "여정 갈림길 · 전투 칸", "tag:choice.Battle", "zigzagMosaic/3", null, null, "iron", "copper", "ruby", "stepped", null, "chevron");
F("choice.elite", "tile", "여정 갈림길 · 정예 칸", "tag:choice.Elite", "spiderweb/3", null, null, "bronze", "iron", "amber", "bimetal", null, "lattice");
F("choice.event", "tile", "여정 갈림길 · 이벤트 칸", "tag:choice.Event", "iris/3", null, null, "verdigr", "nickel", "sapphire", "double", null, "waves");
F("choice.workshop", "tile", "여정 갈림길 · 정비소 칸", "tag:choice.Workshop", "valveWheel/3", null, null, "copper", "brass", "emerald", "barInner", null, "rivetgrid");
F("choice.boss", "tile", "여정 갈림길 · 보스 칸", "tag:choice.Boss", "crescent/3", null, null, "iron", "gold", "violet", "inlay", null, "scales");
F("choice.shop", "tile", "여정 갈림길 · 상점 칸", "tag:choice.Shop", "shell/2", null, null, "gold", "bronze", "amber", "triple", null, "basket");
F("journey.equip_item", "tile", "장비 획득 · 장비 카드", "tag:journey.equip_item", "chain/2", null, null, "brass", "iron", "amber", "double", null, "rivetgrid");
F("journey.member_row", "tile", "장비 획득 · 전투원 줄", "tag:journey.member_row", "rivetPlate/3", null, null, "nickel", "brass", "jade", "bar", null, "pinstripe");

// ── 칸 (메인 화면 길잡이 · 튜토리얼 · 쪽지) ──
F("nav.story", "tile", "메인 · [스토리] 칸", "tag:nav.스토리", "lily/1", null, "iris/0", "brass", "verdigr", "violet", "inlay", null, "fleur");
F("nav.tutorial", "tile", "메인 · [튜토리얼] 칸", "tag:nav.튜토리얼", "gaugeDial/1", null, "quill/2", "nickel", "brass", "ivory", "double", null, "guilloche");
F("nav.party", "tile", "메인 · [파티 편성] 칸", "tag:nav.파티 편성", "cogWing/1", null, "rivetPlate/1", "bronze", "brass", "emerald", "barInner", null, "honeycomb");
F("nav.chars", "tile", "메인 · [전투원 보기] 칸", "tag:nav.전투원 보기", "peacockEye/0", null, "dragonfly/0", "verdigr", "gold", "peacock", "bimetal", null, "scales");
F("nav.equip", "tile", "메인 · [장비 도감] 칸", "tag:nav.장비 도감", "gear/0", null, "valveWheel/0", "iron", "brass", "amber", "stepped", null, "rivetgrid");
F("tut.0", "tile", "튜토리얼 · 1 기본 전투", "tag:tut.0", "dragonfly/0", null, "bellflower/1", "brass", "verdigr", "jade", "double", null, "rings");
F("tut.1", "tile", "튜토리얼 · 2 발현과 강화", "tag:tut.1", "ginkgo/1", null, "sunrise/0", "gold", "brass", "amber", "inlay", null, "quatrefoil");
F("tut.2", "tile", "튜토리얼 · 3 오토", "tag:tut.2", "poppy/1", null, "gaugeDial/0", "copper", "nickel", "ruby", "triple", null, "guilloche");
F("tut.3", "tile", "튜토리얼 · 4 여정", "tag:tut.3", "acanthus/2", null, "gasLamp/1", "verdigr", "bronze", "emerald", "barInner", null, "lattice");
F("chip.tooltip", "tile", "전투 · 카드 설명 쪽지", "name:Tooltip", "bellflower/1", null, null, "brass", "iron", "amber", "double", null, "pinstripe");
F("chip.leader", "tile", "전투 · 리더 스킬 쪽지", "name:LeaderTip", "volute/1", null, null, "gold", "iron", "ruby", "inlay", null, "damask");
F("chip.rule", "tile", "전투 · 규칙 설명 쪽지", "name:RuleDetail", "volute/2", null, null, "nickel", "iron", "sapphire", "triple", null, "crosshatch");
F("chip.toast", "tile", "알림 쪽지", "name:Toast", "volute/3", null, null, "bronze", "iron", "jade", "bar", null, "waves");
F("story.namebar", "tile", "스토리 · 이름 띠", "name:NameBar", "quill/0", null, null, "gold", "brass", "wine", "bimetal", null, "fleur");

// ── 카드 (카드 색마다) ──
F("card.red", "card", "카드 테두리 · 빨강", "card:Red", "whiplash/0", null, "poppy/3", "copper", "gold", "ruby", "inlay", null, null);
F("card.blue", "card", "카드 테두리 · 파랑", "card:Blue", "fanCanopy/0", null, "iris/3", "nickel", "brass", "sapphire", "double", null, null);
F("card.green", "card", "카드 테두리 · 초록", "card:Green", "guimardBud/2", null, "ginkgo/0", "verdigr", "brass", "emerald", "bimetal", null, null);
F("card.yellow", "card", "카드 테두리 · 노랑", "card:Yellow", "sunrise/3", null, "bellflower/3", "gold", "bronze", "amber", "triple", null, null);
F("card.orange", "card", "카드 테두리 · 주황", "card:Orange", "gasLamp/0", null, "shell/3", "bronze", "copper", "amber", "stepped", null, null);
F("card.black", "card", "카드 테두리 · 검정", "card:Black", "constellation/3", null, "crescent/3", "iron", "nickel", "night", "barInner", null, null);
F("card.purple", "card", "카드 테두리 · 보라", "card:Purple", "muchaHalo/3", null, "lily/2", "brass", "gold", "violet", "inlay", null, null);

// ── 이름표 없는 틀이 쓰는 예비 (서로 다르게 돌려 씀) ──
F("spare.window0", "window", "예비 창 1", "pool:window", "gasLamp/2", "keyhole/3", "chain/3", "copper", "brass", "wine", "double", "guimardLamps", "lattice");
F("spare.window1", "window", "예비 창 2", "pool:window", "gasLamp/3", "poppy/3", "fanCanopy/2", "nickel", "gold", "jade", "inlay", "gearCrown", "scales");
F("spare.panel0", "panel", "예비 판 1", "pool:panel", "keyhole/3", null, "acanthus/1", "brass", "iron", "amber", "triple", null, "damask");
F("spare.panel1", "panel", "예비 판 2", "pool:panel", "guimardBud/3", null, "dragonfly/2", "verdigr", "copper", "opal", "double", null, "honeycomb");
F("spare.panel2", "panel", "예비 판 3", "pool:panel", "iris/0", null, "whiplash/3", "copper", "nickel", "violet", "bimetal", null, "guilloche");
F("spare.panel3", "panel", "예비 판 4", "pool:panel", "poppy/2", null, "gear/2", "bronze", "verdigr", "ruby", "inlay", null, "rings");
F("spare.panel4", "panel", "예비 판 5", "pool:panel", "gasLamp/1", null, "spiderweb/3", "nickel", "copper", "sapphire", "stepped", null, "chevron");
F("spare.tile0", "tile", "예비 칸 1", "pool:tile", "shell/0", null, null, "brass", "verdigr", "amber", "double", null, "fleur");
F("spare.tile1", "tile", "예비 칸 2", "pool:tile", "shell/3", null, null, "copper", "brass", "jade", "bar", null, "rings");
F("spare.tile2", "tile", "예비 칸 3", "pool:tile", "quill/1", null, null, "nickel", "brass", "violet", "triple", null, "scales");
F("spare.tile3", "tile", "예비 칸 4", "pool:tile", "quill/2", null, null, "bronze", "nickel", "ruby", "inlay", null, "basket");
F("spare.tile4", "tile", "예비 칸 5", "pool:tile", "chain/0", null, null, "verdigr", "copper", "amber", "barInner", null, "lattice");
F("spare.tile5", "tile", "예비 칸 6", "pool:tile", "chain/1", null, null, "gold", "iron", "sapphire", "double", null, "honeycomb");
F("spare.tile6", "tile", "예비 칸 7", "pool:tile", "bellflower/2", null, null, "iron", "brass", "emerald", "stepped", null, "waves");
F("spare.tile7", "tile", "예비 칸 8", "pool:tile", "bellflower/0", null, null, "brass", "copper", "night", "bimetal", null, "crosshatch");

// ── 버튼 ──
B("back", "secondary", "모든 화면 · ‹ 뒤로 / ‹ 돌아가기 / 뒤로", "label:‹ 뒤로|label:‹ 돌아가기|label:뒤로", "whiplash/0", "lozenge", "iron", "brass", "jade", "bar", "pinstripe");
B("close", "secondary", "모든 창 · 닫기", "label^:닫기", "keyhole/0", "ring", "nickel", "iron", "night", "double", "crosshatch");
B("cancel", "secondary", "모든 창 · 취소", "label:취소", "rivetPlate/0", "rivets", "iron", "nickel", "wine", "stepped", "rivetgrid");
B("ok", "primary", "여정 이벤트 · 확인", "label:확인", "sunrise/0", "star", "gold", "brass", "amber", "inlay", "rings");
B("hub.enter", "primary", "메인 · 전투 진입 (대표, 양옆 기마르 기둥)", "label:전투 진입", "guimardBud/0", "bud", "gold", "verdigr", "amber", "inlay", "damask", "guimardPost");
B("hub.device", "secondary", "메인 · 모바일 화면으로 / 컴퓨터 화면으로", "label:모바일 화면으로|label:컴퓨터 화면으로", "constellation/0", "dial", "nickel", "brass", "sapphire", "triple", "guilloche");
B("tut.start", "primary", "튜토리얼 · 시작", "label:시작", "fanCanopy/0", "gem", "gold", "brass", "emerald", "bimetal", "fleur");
B("tut.retry", "secondary", "튜토리얼 · 다시 하기", "label:다시 하기", "volute/1", "cross", "brass", "iron", "jade", "double", "scales");
B("tut.list", "secondary", "튜토리얼 끝 · 튜토리얼 목록", "label:튜토리얼 목록", "ginkgo/1", "bud", "brass", "nickel", "emerald", "barInner", "fleur");
B("entry.partyslot", "secondary", "전투 진입 · 저장 파티 고르기 (구석)", "label^:저장 파티", "lily/0", "fleur", "brass", "nickel", "violet", "barInner", "damask");
B("entry.autoslot", "secondary", "전투 진입 · 오토 조작 고르기 (구석)", "label^:오토 조작", "gear/0", "gear", "copper", "brass", "night", "stepped", "guilloche");
B("entry.party", "primary", "전투 진입 · 파티 편성 (빈 파티일 때)", "label:파티 편성", "cogWing/0", "gem", "gold", "bronze", "ruby", "inlay", "honeycomb");
B("entry.journey", "primary", "전투 진입 · 여정 시작 / 전투 시작 (대표, 메트로 간판 + 가스등 기둥)", "label:여정 시작|label:전투 시작", "gasLamp/0", "bud", "gold", "verdigr", "amber", "double", "lattice", "gasLampPost", "metroSign");
B("entry.pickcard", "primary", "전투 진입 · 시작 카드로 선택하기", "label:시작 카드로 선택하기", "peacockEye/0", "marquise", "gold", "copper", "peacock", "bimetal", "quatrefoil");
B("party.leader", "secondary", "파티 편성 · 리더로", "label:리더로", "muchaHalo/0", "star", "brass", "gold", "wine", "triple", "rings");
B("party.remove", "danger", "파티 편성 · 빼기", "label:빼기", "spiderweb/0", "cross", "copper", "iron", "ruby", "bar", "crosshatch");
B("party.fill", "secondary", "파티 편성 · 기본덱으로 채우기", "label:기본덱으로 채우기", "acanthus/0", "rivets", "bronze", "brass", "jade", "double", "basket");
B("party.clear", "danger", "파티 편성 · 모두 빼기", "label:모두 빼기", "chain/0", "lozenge", "iron", "copper", "wine", "stepped", "lattice");
B("party.rename", "secondary", "파티 편성 · 이름 바꾸기 / 확정", "label:이름 바꾸기|label:확정", "quill/0", "ring", "nickel", "brass", "ivory", "triple", "pinstripe");
B("party.chars", "secondary", "파티 편성 · 전투원 보기", "label:전투원 보기", "peacockEye/1", "gem", "verdigr", "brass", "peacock", "inlay", "scales");
B("story.party", "secondary", "스토리 · 파티 고르기", "label:파티 고르기", "lily/1", "bud", "brass", "verdigr", "emerald", "double", "fleur");
B("story.start", "primary", "스토리 · 이야기 시작 / 다시 보기", "label:이야기 시작|label:다시 보기", "iris/0", "fleur", "gold", "brass", "violet", "inlay", "damask");
B("story.skip", "secondary", "스토리 대화 · 건너뛰기", "label^:건너뛰기", "iris/1", "crescent", "nickel", "verdigr", "violet", "double", "waves");
B("challenge.party", "secondary", "도전 · 도전 파티 고르기", "label:도전 파티 고르기", "zigzagMosaic/0", "lozenge", "bronze", "nickel", "sapphire", "barInner", "chevron");
B("challenge.start", "primary", "도전 · 도전 시작", "label:도전 시작", "sunrise/1", "star", "gold", "copper", "ruby", "double", "chevron");
B("saves.start", "primary", "세이브 탭 · 도전 시작 · 스테이지 고르기", "label:도전 시작 · 스테이지 고르기", "sunrise/2", "dial", "gold", "bronze", "amber", "triple", "rings");
B("saves.team", "secondary", "세이브 탭 · 도전 파티에 넣기 / 빼기", "label*:도전 파티|label^:이 전투원은", "cogWing/1", "gear", "brass", "verdigr", "jade", "bar", "honeycomb");
B("saves.delete", "danger", "세이브 탭 · 이 세이브 지우기", "label:이 세이브 지우기|label:한 번 더 누르면 삭제", "spiderweb/1", "crescent", "copper", "iron", "ruby", "double", "crosshatch");
B("unlock.buy", "primary", "전투원 보기 · 해금 · 영혼석 N개", "label^:해금 · 영혼석", "keyhole/1", "gem", "gold", "iron", "sapphire", "stepped", "scales");
B("unlock.confirm", "primary", "해금 창 · 해금하기", "label:해금하기", "keyhole/2", "marquise", "gold", "brass", "ruby", "inlay", "quatrefoil");
B("auto.edit", "secondary", "오토 조작 창 · 오토 규칙 편집", "label:오토 규칙 편집", "gaugeDial/0", "dial", "copper", "nickel", "night", "inlay", "guilloche");
B("auto.use", "primary", "오토 편집 · 이 오토 사용하기", "label:이 오토 사용하기", "gaugeDial/2", "star", "verdigr", "brass", "emerald", "inlay", "rings");
B("auto.add", "secondary", "오토 편집 · 규칙 추가", "label^:규칙 추가", "valveWheel/2", "cross", "bronze", "nickel", "violet", "double", "basket");
B("auto.template", "secondary", "오토 편집 · 기본 오토 템플릿", "label^:기본 오토 템플릿", "constellation/1", "dial", "brass", "copper", "night", "triple", "waves");
B("auto.clear", "danger", "오토 편집 · 규칙 모두 지우기", "label:규칙 모두 지우기", "chain/2", "crescent", "copper", "iron", "ruby", "bar", "lattice");
B("auto.rename", "secondary", "오토 편집 · 슬롯 이름 바꾸기 / 저장", "label:슬롯 이름 바꾸기|label:저장", "acanthus/1", "ring", "nickel", "brass", "ivory", "double", "pinstripe");
B("battle.pause", "plain", "전투 · 일시정지 (둥근 압력계 메달)", "label:||", "crescent/0", "ring", "brass", "iron", "night", "bar", null);
B("battle.auto", "plain", "전투 · AUTO (둥근 톱니 메달)", "label:AUTO", "gear/1", "gear", "copper", "brass", "emerald", "bar", null);
B("battle.resume", "primary", "일시정지 · 계속", "label:계속", "crescent/1", "star", "gold", "verdigr", "night", "double", "waves");
B("battle.codex", "secondary", "일시정지 · 전체 카드", "label:전체 카드", "quill/1", "marquise", "brass", "nickel", "peacock", "triple", "scales");
B("battle.contrib", "secondary", "일시정지 · 결과 · 기여도", "label:기여도", "gaugeDial/1", "ring", "bronze", "brass", "emerald", "stepped", "rings");
B("battle.autoset", "secondary", "일시정지 · 오토 설정", "label:오토 설정", "gear/2", "gear", "copper", "brass", "sapphire", "bimetal", "guilloche");
B("battle.settings", "secondary", "일시정지 · 설정", "label:설정", "valveWheel/0", "dial", "nickel", "copper", "jade", "barInner", "crosshatch");
B("battle.help", "secondary", "일시정지 · 조작법 / 조작법 접기", "label^:조작법", "ginkgo/0", "fleur", "verdigr", "bronze", "amber", "double", "fleur");
B("quit", "danger", "전투 · 여정 · 포기 / 나가기 (빨간 글씨, 어느 화면이든 같은 모양)", "label:여정 포기|label:스토리 나가기|label:튜토리얼 나가기|label:전투 그만두기|label:그만두기|label:한 번 더: 포기|label:여정 그만두기", "spiderweb/2", "cross", "iron", "copper", "ruby", "stepped", "lattice");
B("end.log", "secondary", "전투 결과 · 전투 기록", "label:전투 기록", "quill/2", "lozenge", "nickel", "bronze", "ivory", "double", "pinstripe");
B("end.event", "secondary", "전투 결과 · 이벤트 보상", "label:이벤트 보상", "poppy/0", "gem", "copper", "gold", "ruby", "inlay", "quatrefoil");
B("end.next", "primary", "전투 결과 · 다음 스테이지 / 이야기 이어 보기 / N막으로", "label^:다음 스테이지|label:이야기 이어 보기|label$:막으로", "dragonfly/0", "bud", "gold", "verdigr", "opal", "double", "honeycomb");
B("end.retry", "primary", "전투 결과 · 다시 도전", "label:다시 도전", "whiplash/1", "ring", "gold", "copper", "amber", "bimetal", "damask");
B("mainmenu", "secondary", "모든 결과 화면 · 메인 화면으로", "label:메인 화면으로", "guimardBud/1", "lozenge", "brass", "iron", "jade", "triple", "fleur");
B("end.stagepick", "secondary", "전투 결과 · 스테이지 고르기", "label:스테이지 고르기", "zigzagMosaic/1", "star", "bronze", "gold", "violet", "double", "chevron");
B("end.chapterpick", "secondary", "전투 결과 · 장 고르기", "label:장 고르기", "lily/2", "marquise", "brass", "verdigr", "violet", "bar", "fleur");
B("end.overtime", "secondary", "전투 결과 · 연장전 (보스 +15%)", "label^:연장전", "sunrise/3", "crescent", "copper", "gold", "wine", "stepped", "rings");
B("end.finalboss", "primary", "전투 결과 · 최종 보스 도전 (양옆 엉겅퀴 첨탑)", "label:최종 보스 도전", "crescent/2", "gem", "gold", "iron", "ruby", "inlay", "scales", "spirePost");
B("reward.skip", "secondary", "조커 · 가져오지 않기", "label:가져오지 않기", "shell/0", "ring", "nickel", "iron", "opal", "double", "waves");
B("journey.partyequip", "secondary", "여정 지도 · 파티 · 장비", "label:파티 · 장비", "cogWing/2", "gear", "bronze", "brass", "emerald", "barInner", "rivetgrid");
B("journey.nextact", "primary", "여정 지도 · N막으로 출발", "label$:막으로 출발", "gasLamp/1", "star", "gold", "verdigr", "amber", "inlay", "lattice");
B("journey.go", "primary", "여정 갈림길 · 출발 / 출발 · 전투", "label^:출발", "gasLamp/2", "bud", "gold", "brass", "ruby", "double", "chevron");
B("journey.leave", "primary", "상점 · 나가기", "label:나가기", "shell/1", "lozenge", "gold", "bronze", "amber", "triple", "basket");
B("journey.extract", "danger", "장비 획득 · 추출 (톱니 +N)", "label^:추출", "valveWheel/1", "rivets", "copper", "iron", "ruby", "stepped", "rivetgrid");
B("tutorial.next", "primary", "튜토리얼 말풍선 · 다음 ▶", "label$:▶", "dragonfly/1", "star", "gold", "brass", "jade", "inlay", "fleur");
B("settings.default", "secondary", "설정 · 기본값으로", "label:기본값으로", "chain/1", "ring", "nickel", "iron", "jade", "triple", "crosshatch");
B("saveselect.save", "primary", "여정 끝 · 저장하고 끝내기", "label:저장하고 끝내기", "quill/3", "gem", "gold", "nickel", "sapphire", "double", "guilloche");
B("arrow", "plain", "전투 진입 · 전투원 넘기기 ‹ ›", "label:‹|label:›", "volute/2", "lozenge", "brass", "verdigr", "peacock", "bar", null);
// 예비 버튼 (글자로 맞출 수 없는 것들: 카드 고르기 줄, 전투원 버튼, 켜기/끄기 등)
B("spare.sec0", "secondary", "예비 버튼 1", "pool:secondary", "bellflower/0", "gem", "brass", "iron", "peacock", "double", "damask");
B("spare.sec1", "secondary", "예비 버튼 2", "pool:secondary", "bellflower/1", "star", "nickel", "brass", "violet", "bar", "scales");
B("spare.sec2", "secondary", "예비 버튼 3", "pool:secondary", "bellflower/2", "ring", "verdigr", "copper", "amber", "triple", "rings");
B("spare.sec3", "secondary", "예비 버튼 4", "pool:secondary", "shell/2", "fleur", "bronze", "nickel", "jade", "inlay", "waves");
B("spare.sec4", "secondary", "예비 버튼 5", "pool:secondary", "shell/3", "dial", "copper", "brass", "sapphire", "double", "honeycomb");
B("spare.sec5", "secondary", "예비 버튼 6", "pool:secondary", "volute/3", "marquise", "iron", "gold", "wine", "barInner", "lattice");
B("spare.sec6", "secondary", "예비 버튼 7", "pool:secondary", "muchaHalo/1", "cross", "brass", "nickel", "night", "stepped", "pinstripe");
B("spare.sec7", "secondary", "예비 버튼 8", "pool:secondary", "dragonfly/2", "lozenge", "nickel", "verdigr", "opal", "bimetal", "fleur");
B("spare.sec8", "secondary", "예비 버튼 9", "pool:secondary", "poppy/1", "bud", "bronze", "copper", "ruby", "double", "quatrefoil");
B("spare.sec9", "secondary", "예비 버튼 10", "pool:secondary", "ginkgo/2", "rivets", "verdigr", "brass", "emerald", "triple", "basket");
B("spare.pri0", "primary", "예비 강조 버튼 1", "pool:primary", "fanCanopy/1", "star", "gold", "copper", "ruby", "inlay", "rings");
B("spare.pri1", "primary", "예비 강조 버튼 2", "pool:primary", "muchaHalo/2", "gem", "gold", "verdigr", "sapphire", "double", "damask");
B("spare.pri2", "primary", "예비 강조 버튼 3", "pool:primary", "iris/2", "fleur", "gold", "nickel", "violet", "bimetal", "fleur");
B("spare.dan0", "danger", "예비 지우기 버튼 1", "pool:danger", "acanthus/3", "cross", "copper", "iron", "ruby", "stepped", "crosshatch");
B("spare.dan1", "danger", "예비 지우기 버튼 2", "pool:danger", "rivetPlate/3", "crescent", "iron", "copper", "wine", "double", "lattice");

// ───────── 검사: 같은 디자인이 둘 생기지 않게 ─────────
function isFrameKind(k) { return k == "window" || k == "panel" || k == "tile" || k == "card"; }
function tplOf(a) { // ExtendScript는 ?: 를 이어 쓰면 잘못 묶어서 if로
    if (isFrameKind(a.kind)) return "frame";
    if (a.id == "battle.pause" || a.id == "battle.auto") return "medal";
    if (a.id == "arrow") return "arrow";
    return "button";
}
function checkUnique() {
    var seen = {}, errs = [];
    for (var i = 0; i < ASSIGN.length; i++) {
        var a = ASSIGN[i];
        // 틀은 위 모서리 모티프가 전부 달라야 하고, 버튼은 (끝마개 모티프, 보석) 짝이 전부 달라야 함
        var k = isFrameKind(a.kind) ? "F:" + a.top.name + "/" + a.top.v : "B:" + a.top.name + "/" + a.top.v + "+" + a.cp;
        if (seen[k]) errs.push(a.id + " = " + seen[k] + " (" + k + ")"); else seen[k] = a.id;
        if (!MIDX[a.top.name]) errs.push(a.id + ": 모티프 없음 " + a.top.name);
        if (a.crest && !CIDX[a.crest]) errs.push(a.id + ": 문장 없음 " + a.crest);
        if (a.plate) plateIdx(a.plate);
        if (!a.kind || !MAT[a.mat] || !MAT[a.mat2] || !ENAMEL[a.en]) errs.push(a.id + ": 재질/에나멜 이름 틀림");
    }
    return errs;
}

// ───────── 출력: 게임용 배정 JSON + 문서 ─────────
function jstr(x) { return '"' + String(x).replace(/\\/g, "\\\\").replace(/"/g, '\\"') + '"'; }
function writeMap() {
    var rows = [];
    for (var i = 0; i < ASSIGN.length; i++) {
        var a = ASSIGN[i];
        var tpl = tplOf(a);
        rows.push("{" + ["\"id\":" + jstr(a.id), "\"kind\":" + jstr(a.kind), "\"tpl\":" + jstr(tpl), "\"match\":" + jstr(a.match), "\"asset\":" + jstr(a.asset),
            "\"plate\":" + jstr(a.plate ? plateName(plateIdx(a.plate)) : ""), "\"crest\":" + jstr(a.crest ? "crest_" + a.crest : ""), "\"flank\":" + jstr(a.flank ? "flank_" + a.flank : "")].join(",") + "}");
    }
    var f = new File(PNG_DIR + "/ornate_map.json"); f.encoding = "UTF-8"; f.lineFeed = "Unix"; f.open("w");
    f.write("{\"items\":[\n" + rows.join(",\n") + "\n]}\n"); f.close();

    var KNAME = { window: "창", panel: "판", tile: "칸", card: "카드", primary: "강조 버튼", secondary: "버튼", danger: "지우기 버튼", plain: "특수 버튼" };
    var md = ["# 벨에포크 UI 배정표", "", "`Art/_tools/make_belle_epoque_ui.jsx`의 ASSIGN 표에서 자동으로 만든 문서. 고칠 때는 그 표를 고치고 스크립트를 다시 돌릴 것.", "",
        "- 틀(창 · 판 · 칸 · 카드)은 **위 모서리 모티프가 전부 다름**, 버튼은 **(끝마개 모티프, 가운데 보석) 짝이 전부 다름** — 스크립트가 검사함",
        "- 같은 기능(뒤로 · 닫기 · 취소 · 메인 화면으로 · 포기/나가기)은 어느 화면에서나 같은 모양 (찾기 쉬워야 하므로). 그 밖에는 겹치는 모양 없음",
        "- 맞춤 규칙: `label:` 버튼 글자 (단축키 안내 뗀 것) · `^` 앞부분 · `$` 끝부분 · `*` 포함 · `tag:` 코드에서 붙인 이름표 · `name:` 오브젝트 이름 · `sheet:`/`modal:` 창 제목 · `pool:` 이름표 없는 것들이 돌려 쓰는 예비",
        "", "| 자리 | 종류 | 맞춤 | 장식 (모서리 / 보석 · 곁장식) | 재질 · 에나멜 | 변 | 문장 · 기둥 | 바탕 무늬 | 에셋 |", "|---|---|---|---|---|---|---|---|---|"];
    for (var j = 0; j < ASSIGN.length; j++) {
        var b = ASSIGN[j], deco = b.top.name + " " + b.top.v;
        if (b.bottom) deco += " · 아래 " + b.bottom.name + " " + b.bottom.v;
        if (b.acc) deco += " · 곁 " + b.acc.name + " " + b.acc.v;
        if (b.cp) deco += " · 보석 " + b.cp;
        md.push("| " + b.desc + " | " + KNAME[b.kind] + " | `" + b.match.split("|").join("` `") + "` | " + deco + " | " + b.mat + " / " + b.mat2 + " · " + b.en + " | " + b.edge + " | " +
            (b.crest || "") + (b.flank ? " " + b.flank : "") + " | " + (b.plate || "") + " | " + b.asset + " |");
    }
    var g = new File(ROOT + "/Docs/Art/벨에포크_UI_배정표.md"); g.encoding = "UTF-8"; g.lineFeed = "Unix"; g.open("w"); g.write(md.join("\n") + "\n"); g.close();
}

function main() {
    var t0 = new Date().getTime();
    var errs = checkUnique();
    if (errs.length) { LOG.push("중복: " + errs.join(" / ")); return; }
    writeMap();
    if ($.global.BE_MAPONLY) { LOG.push("map only " + ASSIGN.length); return; }
    for (var i = 0; i < ASSIGN.length; i++) {
        var a = ASSIGN[i];
        var tp = tplOf(a);
        if (tp == "frame") makeFrame(a);
        else if (a.id == "battle.pause") makeMedal({ asset: a.asset, style: "gauge", mat: a.mat, mat2: a.mat2, en: a.en });
        else if (a.id == "battle.auto") makeMedal({ asset: a.asset, style: "gear", mat: a.mat, mat2: a.mat2, en: a.en });
        else if (a.id == "arrow") makeArrow(a);
        else makeButton(a);
        if (a.crest) makeCrest(a.crest, a.mat, a.mat2 == a.mat ? "iron" : a.mat2);
        if (a.flank) makeFlank(a.flank, a.mat, a.mat2, a.en);
    }
    for (var p = 0; p < PLATES.length; p++) makePlate(p);
    LOG.push(((new Date().getTime() - t0) / 1000) + "s");
}
try { main(); } catch (e) { LOG.push("ERROR line " + e.line + ": " + e); }
writeLog();
LOG.join(" / ");
