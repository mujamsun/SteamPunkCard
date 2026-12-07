// 마리엔 방열 커튼 카드(12): 가방에 십자와 약병 2개를 다는 Photoshop 스크립트 (2026-11-30, 사용자 요청)
// 원래 가방 모양은 그대로 두고 (비스듬히 기운 가방),
//   0) 덮개의 분홍 · 초록 얼룩(AI가 만든 무지갯빛)을 내용 인식 채우기로 지우고
//   1) 덮개 면의 기울기에 맞춰 기울인 크림색 십자를 그려 넣고 (두 톤 음영)
//   2) 대기 그림(04)의 가방에서 오려 낸 약병 2개(parts/vials_from_idle.png)를 옆면에 기울여 붙이고
//   3) 약병을 잡는 가죽 띠를 그 위에 그림 (밝은 윗줄 · 어두운 아랫줄 · 황동 리벳)
// 실행 (PowerShell): $ps = New-Object -ComObject Photoshop.Application; $ps.DoJavaScriptFile("...\make_marien_curtain_bag.jsx")
// 결과: 12_card_m_curtain/curtain_bag_v3.psd (레이어 그대로) · curtain_bag_v3.png   (v2 = 얼룩 · 음영 없이 처음 만든 판)
// 열려 있던 다른 문서는 건드리지 않고, 끝나면 원래 문서로 돌아감. ExtendScript는 ES3 (let · const · 화살표 함수 없음).
#target photoshop

var ROOT = "C:/unityAfterSchoolProject/SteamPunkCard/Art/Characters/Marien/pixai/12_card_m_curtain/";
var SRC = ROOT + "curtain_eyes_fixed.png";
var VIALS = ROOT + "parts/vials_from_idle.png";
var OUT = "curtain_bag_v3";

// ── 얼룩: 덮개 가운데의 세로로 긴 분홍 · 초록 줄 (원본 픽셀)
var STAIN = [[850, 928], [864, 928], [869, 958], [867, 990], [862, 1016], [846, 1016], [846, 978], [850, 950]];

// ── 십자: 덮개 면 가운데. u = 덮개를 가로지르는 방향, v = 덮개를 따라 내려가는 방향 (화면에서 약 20도 기울어 있음)
var CROSS_C = [865, 975];
var CROSS_U = [0.975, -0.22];
var CROSS_V = [0.35, 0.937];
var CROSS_LU = 28, CROSS_LV = 34, CROSS_T = 10;  // 가로 팔 길이 · 세로 팔 길이 · 팔 굵기의 반
var CREAM = [246, 239, 203], CREAM_SHADE = [228, 215, 174], CROSS_LINE = [66, 44, 33];

// ── 약병: 가방 아래쪽 옆면. 가방 축에 맞춰 시계 반대 방향으로 19도
var VIAL_C = [852, 1150];
var VIAL_ANGLE = -19;       // Photoshop 기준 (+ = 시계 방향)
var VIAL_SCALE = 100;       // %
var VIAL_W = 60, VIAL_H = 124;                   // 오려 낸 그림 크기
var BAND = [-29, -31, 29, 3];                     // 약병 그림 가운데 기준 띠 사각형 (x0, y0, x1, y1): 원본에서 가죽 띠에 가려 있던 자리
var LEATHER = [152, 105, 77], LEATHER_LINE = [66, 44, 33], LEATHER_LIGHT = [182, 134, 102], LEATHER_DARK = [121, 80, 58];
var BRASS = [214, 180, 96], BRASS_LINE = [96, 70, 34];

function rgb(a) { var c = new SolidColor(); c.rgb.red = a[0]; c.rgb.green = a[1]; c.rgb.blue = a[2]; return c; }

function fillPoly(doc, layer, pts, color, expandPx) {
    doc.activeLayer = layer;
    doc.selection.select(pts, SelectionType.REPLACE, 0, true);
    if (expandPx) doc.selection.expand(expandPx);
    doc.selection.fill(rgb(color));
    doc.selection.deselect();
}

// pts 모양 안에서 clip 모양과 겹치는 곳만 칠함 (음영)
function fillPolyClipped(doc, layer, pts, clip, color) {
    doc.activeLayer = layer;
    doc.selection.select(pts, SelectionType.REPLACE, 0, true);
    doc.selection.select(clip, SelectionType.INTERSECT, 0, true);
    doc.selection.fill(rgb(color));
    doc.selection.deselect();
}

function fillCircle(doc, layer, cx, cy, r, color) {
    var pts = [];
    for (var i = 0; i < 16; i++) pts.push([cx + r * Math.cos(i * Math.PI / 8), cy + r * Math.sin(i * Math.PI / 8)]);
    fillPoly(doc, layer, pts, color, 0);
}

function crossUV(x, y) {
    return [CROSS_C[0] + CROSS_U[0] * x + CROSS_V[0] * y, CROSS_C[1] + CROSS_U[1] * x + CROSS_V[1] * y];
}

function crossPoints() {
    var L = CROSS_LU, M = CROSS_LV, t = CROSS_T;
    var uv = [[-t, -M], [t, -M], [t, -t], [L, -t], [L, t], [t, t], [t, M], [-t, M], [-t, t], [-L, t], [-L, -t], [-t, -t]];
    var out = [];
    for (var i = 0; i < uv.length; i++) out.push(crossUV(uv[i][0], uv[i][1]));
    return out;
}

// 약병 그림 가운데 기준 좌표 → 문서 좌표 (크기 조절 뒤 회전)
function vialPoint(x, y) {
    var s = VIAL_SCALE / 100, a = VIAL_ANGLE * Math.PI / 180;
    x *= s; y *= s;
    return [VIAL_C[0] + x * Math.cos(a) - y * Math.sin(a), VIAL_C[1] + x * Math.sin(a) + y * Math.cos(a)];
}

function rectPoints(x0, y0, x1, y1) { return [vialPoint(x0, y0), vialPoint(x1, y0), vialPoint(x1, y1), vialPoint(x0, y1)]; }

// 선택 영역을 내용 인식으로 채움 (DOM에 없어서 ActionManager)
function contentAwareFill() {
    var d = new ActionDescriptor();
    d.putEnumerated(charIDToTypeID("Usng"), charIDToTypeID("FlCn"), stringIDToTypeID("contentAware"));
    d.putUnitDouble(charIDToTypeID("Opct"), charIDToTypeID("#Prc"), 100);
    d.putEnumerated(charIDToTypeID("Md  "), charIDToTypeID("BlnM"), charIDToTypeID("Nrml"));
    executeAction(charIDToTypeID("Fl  "), d, DialogModes.NO);
}

function main() {
    var orig = app.documents.length ? app.activeDocument : null;
    var ru = app.preferences.rulerUnits, dd = app.displayDialogs;
    app.preferences.rulerUnits = Units.PIXELS;
    app.displayDialogs = DialogModes.NO;
    var msg = "";
    try {
        var doc = app.open(new File(SRC));

        // 0) 얼룩 지우기: 배경을 복사한 레이어에서 (원본 배경은 그대로 남김)
        var clean = doc.activeLayer.duplicate();
        clean.name = "얼룩 지움";
        doc.activeLayer = clean;
        doc.selection.select(STAIN, SelectionType.REPLACE, 0, true);
        doc.selection.expand(2);
        try { contentAwareFill(); msg += "stain=contentAware "; }
        catch (e1) { doc.selection.feather(2); doc.selection.fill(rgb([178, 131, 99])); msg += "stain=flat "; }
        doc.selection.deselect();

        // 1) 십자: 짙은 테두리(바깥으로 2px) → 크림색 → 오른쪽 아래 절반은 한 톤 어둡게
        var cross = doc.artLayers.add();
        cross.name = "십자";
        var cp = crossPoints();
        fillPoly(doc, cross, cp, CROSS_LINE, 2);
        fillPoly(doc, cross, cp, CREAM, 0);
        fillPolyClipped(doc, cross, cp, [crossUV(-50, 58), crossUV(50, -42), crossUV(50, 58)], CREAM_SHADE);

        // 2) 약병: 오려 낸 그림을 가져와 크기 · 기울기 · 자리 맞춤
        var vd = app.open(new File(VIALS));
        vd.activeLayer.duplicate(doc, ElementPlacement.PLACEATBEGINNING);
        vd.close(SaveOptions.DONOTSAVECHANGES);
        app.activeDocument = doc;
        var vl = doc.activeLayer;
        vl.name = "약병 (대기 그림에서)";
        if (VIAL_SCALE != 100) vl.resize(VIAL_SCALE, VIAL_SCALE, AnchorPosition.MIDDLECENTER);
        // 투명 여백 때문에 bounds 중심 ≠ 그림 중심이라, 그 차이만큼 보정해서 그림 중심이 VIAL_C에 오게 함
        var b0 = vl.bounds;
        var bx = (b0[0].value + b0[2].value) / 2, by = (b0[1].value + b0[3].value) / 2;
        var offX = (bx - VIAL_W / 2) * VIAL_SCALE / 100, offY = (by - VIAL_H / 2) * VIAL_SCALE / 100;
        vl.rotate(VIAL_ANGLE, AnchorPosition.MIDDLECENTER);
        var a = VIAL_ANGLE * Math.PI / 180;
        var want = [VIAL_C[0] + offX * Math.cos(a) - offY * Math.sin(a), VIAL_C[1] + offX * Math.sin(a) + offY * Math.cos(a)];
        var b1 = vl.bounds;
        vl.translate(want[0] - (b1[0].value + b1[2].value) / 2, want[1] - (b1[1].value + b1[3].value) / 2);

        // 3) 가죽 띠: 테두리 → 가죽색 → 밝은 윗줄 · 어두운 아랫줄 → 양 끝 황동 리벳
        var band = doc.artLayers.add();
        band.name = "약병 띠";
        var bp = rectPoints(BAND[0], BAND[1], BAND[2], BAND[3]);
        fillPoly(doc, band, bp, LEATHER_LINE, 2);
        fillPoly(doc, band, bp, LEATHER, 0);
        fillPoly(doc, band, rectPoints(BAND[0] + 2, BAND[1] + 2, BAND[2] - 2, BAND[1] + 8), LEATHER_LIGHT, 0);
        fillPoly(doc, band, rectPoints(BAND[0], BAND[3] - 9, BAND[2], BAND[3]), LEATHER_DARK, 0);
        var rv = [vialPoint(BAND[0] + 6, (BAND[1] + BAND[3]) / 2), vialPoint(BAND[2] - 6, (BAND[1] + BAND[3]) / 2)];
        for (var i = 0; i < rv.length; i++) {
            fillCircle(doc, band, rv[i][0], rv[i][1], 3.6, BRASS_LINE);
            fillCircle(doc, band, rv[i][0], rv[i][1], 2.4, BRASS);
        }

        // 저장: 레이어가 있는 PSD + 합친 PNG
        var psd = new PhotoshopSaveOptions();
        psd.layers = true;
        doc.saveAs(new File(ROOT + OUT + ".psd"), psd, true, Extension.LOWERCASE);
        var png = new PNGSaveOptions();
        png.compression = 6;
        doc.saveAs(new File(ROOT + OUT + ".png"), png, true, Extension.LOWERCASE);
        doc.close(SaveOptions.DONOTSAVECHANGES);
        msg += "ok";
    } catch (e) {
        msg += "error: " + e + " (line " + e.line + ")";
    }
    app.preferences.rulerUnits = ru;
    app.displayDialogs = dd;
    if (orig) { try { app.activeDocument = orig; } catch (e2) {} }
    return msg;
}

main();
