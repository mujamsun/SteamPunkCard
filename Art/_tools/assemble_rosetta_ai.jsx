// AI로 받은 로제타 그림(ai_src/)을 흰 배경 제거 → 템플릿 PSD에 배치 → Unity용 PNG로 내보낸다.
// 단계만 실행: DoJavaScript('var ONLY = "stepCut"; $.evalFile("<이 파일>")')
#target photoshop

var R = "C:/unityAfterSchoolProject/SteamPunkCard/Art/Characters/Rosetta/";
var SRC = R + "ai_src/", CUT = R + "ai_cut/", EXP = R + "export/";
// 2026-11-23부터 SD · 컷인 · 소개 원화는 사용자가 직접 배경을 지운 user_cut/*.webp를 씀 (자동 제거본 ai_cut/보다 깔끔)
var USERCUT = R + "user_cut/";
function removeNamed(group, name) { for (var k = group.artLayers.length - 1; k >= 0; k--) if (group.artLayers[k].name == name) group.artLayers[k].remove(); }

app.preferences.rulerUnits = Units.PIXELS;
app.displayDialogs = DialogModes.NO;

function cTID(s) { return charIDToTypeID(s); }
function sTID(s) { return stringIDToTypeID(s); }
function pngOpt() { var o = new PNGSaveOptions(); o.compression = 6; return o; }
function rect(x, y, w, h) { return [[x, y], [x + w, y], [x + w, y + h], [x, y + h]]; }
function ell(x, y, w, h) { var p = []; for (var i = 0; i < 128; i++) { var a = 2 * Math.PI * i / 128; p.push([x + w / 2 + w / 2 * Math.cos(a), y + h / 2 + h / 2 * Math.sin(a)]); } return p; }
function savePng(doc, path) { var f = new File(path); f.parent.create(); doc.saveAs(f, pngOpt(), true, Extension.LOWERCASE); }
function savePsd(doc) { doc.save(); }

function openFlat(path) {
    var d = app.open(new File(path));
    if (d.mode != DocumentMode.RGB) d.changeMode(ChangeMode.RGB);
    d.flatten();
    d.activeLayer.isBackgroundLayer = false;
    return d;
}
function isWhite(doc, x, y) {
    var s = doc.colorSamplers.add([x, y]); var c = s.color.rgb; var w = c.red > 246 && c.green > 246 && c.blue > 246; s.remove(); return w;
}
function wand(x, y, tol, addTo) {
    var d = new ActionDescriptor(), r = new ActionReference();
    r.putProperty(cTID("Chnl"), cTID("fsel")); d.putReference(cTID("null"), r);
    var p = new ActionDescriptor(); p.putUnitDouble(cTID("Hrzn"), cTID("#Pxl"), x); p.putUnitDouble(cTID("Vrtc"), cTID("#Pxl"), y);
    d.putObject(cTID("T   "), cTID("Pnt "), p); d.putInteger(cTID("Tlrn"), tol); d.putBoolean(cTID("AntA"), true); d.putBoolean(cTID("Cntg"), true);
    executeAction(addTo ? cTID("AddT") : cTID("setd"), d, DialogModes.NO);
}
function defringe(px) {
    try { var d = new ActionDescriptor(); d.putUnitDouble(cTID("Wdth"), cTID("#Pxl"), px); executeAction(cTID("Dfrg"), d, DialogModes.NO); } catch (e) {}
}
// 가장자리에서 이어진 흰 배경만 지움 (캐릭터 안쪽의 흰 증기 · 블라우스는 남음)
function cutWhite(doc, tol) {
    var W = doc.width.as("px"), H = doc.height.as("px"), seeds = [], i, any = false;
    for (i = 0; i <= 20; i++) { var fx = Math.round((W - 3) * i / 20) + 1, fy = Math.round((H - 3) * i / 20) + 1; seeds.push([fx, 1], [fx, H - 2], [1, fy], [W - 2, fy]); }
    for (i = 0; i < seeds.length; i++) {
        if (!isWhite(doc, seeds[i][0], seeds[i][1])) continue;
        wand(seeds[i][0], seeds[i][1], tol, any); any = true;
    }
    if (any) { doc.selection.expand(1); doc.selection.clear(); doc.selection.deselect(); }
    defringe(1);
}

// 다른 문서의 레이어를 dst의 group 안으로: 원본 좌표 p → (tx, ty) + p * s
function placeLayer(srcDoc, dst, group, name, s, tx, ty) {
    app.activeDocument = srcDoc;
    // 해상도(ppi)가 다른 문서 사이에서 레이어를 옮기면 Photoshop이 크기를 바꿔 버림 → 픽셀은 그대로 두고 72ppi로 맞춤
    if (srcDoc.resolution != dst.resolution) srcDoc.resizeImage(undefined, undefined, dst.resolution, ResampleMethod.NONE);
    var b0 = srcDoc.activeLayer.bounds, b0x = b0[0].as("px"), b0y = b0[1].as("px");
    var L = srcDoc.activeLayer.duplicate(dst, ElementPlacement.PLACEATBEGINNING);
    app.activeDocument = dst;
    if (group) L.move(group, ElementPlacement.PLACEATBEGINNING);
    L.name = name;
    // 크기를 바꿀 때 기준점은 바꾸기 전 경계의 왼쪽 위 (b0). 바꾼 뒤 경계로 계산하면 안 됨:
    // 거의 투명한 픽셀(알파 1)이 캔버스 전체에 깔린 그림은 줄이면 그 픽셀이 사라져서 경계가 달라짐
    L.resize(s * 100, s * 100, AnchorPosition.TOPLEFT);
    L.translate(tx + b0x * s - b0x, ty + b0y * s - b0y);
    return L;
}
function clearOutside(doc, layer, pts) {
    doc.activeLayer = layer; doc.selection.select(pts); doc.selection.invert(); doc.selection.clear(); doc.selection.deselect();
}
function removeEmpty(group) {
    for (var i = group.artLayers.length - 1; i >= 0; i--) {
        var l = group.artLayers[i], b = l.bounds;
        if (b[2].as("px") - b[0].as("px") == 0) l.remove();
    }
}
// 최상위 그룹 중 keep 이름만 보이게 해서 PNG로 저장 → 원래대로
function exportOnly(doc, keepNames, path) {
    var vis = [], i, k;
    for (i = 0; i < doc.layers.length; i++) {
        vis.push(doc.layers[i].visible);
        var on = false; for (k = 0; k < keepNames.length; k++) if (doc.layers[i].name == keepNames[k]) on = true;
        doc.layers[i].visible = on;
    }
    savePng(doc, path);
    for (i = 0; i < doc.layers.length; i++) doc.layers[i].visible = vis[i];
}

// ---------- 1. 흰 배경 제거 ----------
var WHITE = ["profile_white", "cutin_idle_white", "cutin_cast_white", "sd_cast_skill_white", "sd_hit_white", "sd_ultimate_white", "sd_down_white"];
function stepCut() {
    for (var i = 0; i < WHITE.length; i++) {
        var d = openFlat(SRC + WHITE[i] + ".webp");
        cutWhite(d, 14);
        savePng(d, CUT + WHITE[i].replace("_white", "") + ".png");
        d.close(SaveOptions.DONOTSAVECHANGES);
    }
}

// ---------- 1-2. 테두리와 안 이어진 흰 배경 (다리 사이, 머리카락 사이 등) ----------
// ai_cut/pockets.json = { "이름": [[x, y], ...] } — 지울 흰 덩어리 안의 한 점. 증기 속 흰색은 목록에서 뺀다.
function stepPockets() {
    var f = new File(CUT + "pockets.json"); f.encoding = "UTF-8"; f.open("r"); var P = eval("(" + f.read() + ")"); f.close();
    for (var name in P) {
        var seeds = P[name]; if (!seeds.length) continue;
        var d = app.open(new File(CUT + name + ".png"));
        for (var i = 0; i < seeds.length; i++) wand(seeds[i][0], seeds[i][1], 14, i > 0);
        d.selection.expand(1); d.selection.clear(); d.selection.deselect();
        savePng(d, CUT + name + ".png");
        d.close(SaveOptions.DONOTSAVECHANGES);
    }
}

// ---------- 2. SD ----------
// s: 머리~발 440px가 되게 맞춘 배율, fx/fy: 원본에서 발바닥 가운데 → (512, 960)
var SD = [
    ["idle", "idle 대기", 0.475, 668, 1173],
    ["cast_skill", "cast_skill 스킬", 0.475, 583, 1173],
    ["hit", "hit 피격", 0.464, 753, 1178],
    ["ultimate", "ultimate 필살기", 0.577, 640, 1292],
    ["down", "down 전투불능", 0.374, 729, 976]
];
function stepSD() {
    var doc = app.open(new File(R + "Rosetta_SD.psd"));
    for (var i = 0; i < SD.length; i++) {
        var e = SD[i], src = app.open(new File(USERCUT + "sd_" + e[0] + ".webp"));
        app.activeDocument = doc;
        var g = doc.layerSets.getByName(e[1]);
        removeNamed(g, "pose (AI)");
        placeLayer(src, doc, g, "pose (AI)", e[2], 512 - e[3] * e[2], 960 - e[4] * e[2]);
        src.close(SaveOptions.DONOTSAVECHANGES);
        removeEmpty(g);
        exportOnly(doc, [e[1]], EXP + "sd/rosetta_sd_" + e[0] + ".png");
    }
    savePsd(doc); doc.close(SaveOptions.DONOTSAVECHANGES);
}

// ---------- 3. 컷인 ----------
function stepCutin() {
    var doc = app.open(new File(R + "Rosetta_Cutin.psd"));
    var gi = doc.layerSets.getByName("cutin_idle 대기 (흔들림용 레이어 분리)");
    var gc = doc.layerSets.getByName("cutin_cast 시전포즈 (0.2~0.3초)");
    removeNamed(gi, "full (AI, 레이어 분리 전)"); removeNamed(gc, "full (AI, 레이어 분리 전)");
    var s1 = app.open(new File(USERCUT + "cutin_idle.webp"));
    placeLayer(s1, doc, gi, "full (AI, 레이어 분리 전)", 1.0, -100, 56); s1.close(SaveOptions.DONOTSAVECHANGES);
    var s2 = app.open(new File(USERCUT + "cutin_cast.webp"));
    placeLayer(s2, doc, gc, "full (AI, 레이어 분리 전)", 1.1, -120, 1080 - 941 * 1.1); s2.close(SaveOptions.DONOTSAVECHANGES);
    gc.visible = true;
    exportOnly(doc, [gi.name], EXP + "cutin/rosetta_cutin_idle.png");
    exportOnly(doc, [gc.name], EXP + "cutin/rosetta_cutin_cast.png");
    gc.visible = false;
    savePsd(doc); doc.close(SaveOptions.DONOTSAVECHANGES);
}

// ---------- 4. 카드 원화 ----------
// [id, 배율, x, y] — 1024×1536 원본을 1400×2000에 채움. 최신 기관은 손 위 톱니가 설명 상자에 가리지 않게 더 키워서 올림
var CARDS = [["PressureControl", 1400 / 1024, 0, -50], ["ValveOpen", 1400 / 1024, 0, -50], ["EngineUpdate", 1400 / 1024, 0, -50],
             ["OverclockBoiler", 1400 / 1024, 0, -50], ["LatestEngine", 1.5, -68, -270]];
function stepCards() {
    for (var i = 0; i < CARDS.length; i++) {
        if (typeof ONLY_CARD == "string" && CARDS[i][0] != ONLY_CARD) continue;
        var id = CARDS[i][0], doc = app.open(new File(R + "cards/Rosetta_Card_" + id + ".psd"));
        var art = doc.layerSets.getByName("ART");
        for (var k = art.artLayers.length - 1; k >= 0; k--) if (art.artLayers[k].name == "illust (AI)") art.artLayers[k].remove();
        var src = openFlat(SRC + "card_" + id + ".webp");
        placeLayer(src, doc, art, "illust (AI)", CARDS[i][1], CARDS[i][2], CARDS[i][3]);
        src.close(SaveOptions.DONOTSAVECHANGES);
        removeEmpty(art);
        exportOnly(doc, ["ART"], EXP + "cards/rosetta_card_" + id + ".png");
        savePsd(doc); doc.close(SaveOptions.DONOTSAVECHANGES);
    }
}

// ---------- 5. 소개 원화 ----------
function stepProfile() {
    var doc = app.open(new File(R + "Rosetta_Profile.psd"));
    var ch = doc.layerSets.getByName("character");
    var s = 1850 / (1527 - 8);
    removeNamed(ch, "full (AI, 레이어 분리 전)");
    var src = app.open(new File(USERCUT + "profile.webp"));
    placeLayer(src, doc, ch, "full (AI, 레이어 분리 전)", s, 1024 - 530 * s, 100 - 8 * s);
    src.close(SaveOptions.DONOTSAVECHANGES);
    removeEmpty(ch);
    exportOnly(doc, ["character"], EXP + "profile/rosetta_profile.png");
    savePsd(doc); doc.close(SaveOptions.DONOTSAVECHANGES);
    // 배경 있는 버전은 원본 비율 그대로 (세로 2048)
    var bg = openFlat(SRC + "profile_bg.webp");
    bg.resizeImage(new UnitValue(1365, "px"), new UnitValue(2048, "px"), 72, ResampleMethod.BICUBICSMOOTHER);
    savePng(bg, EXP + "profile/rosetta_profile_bg.png");
    bg.close(SaveOptions.DONOTSAVECHANGES);
}

// ---------- 6. 아이콘 (압력 조절 원화의 얼굴에서 자름) ----------
function stepIcons() {
    var doc = app.open(new File(R + "Rosetta_Icons.psd"));
    var crops = [
        // group, 원본 x, y, 크기(가로), 슬롯 x, y, w, h, 원형?
        ["icon_round", 310, 210, 460, 0, 0, 256, 256, true],
        ["icon_square", 240, 120, 560, 320, 0, 256, 256, false],
        ["icon_strip", 340, 430, 520, 0, 320, 512, 128, false]
    ];
    for (var i = 0; i < crops.length; i++) {
        var c = crops[i], g = doc.layerSets.getByName(c[0]);
        var src = openFlat(SRC + "card_PressureControl.webp");
        var s = c[6] / c[3];
        var L = placeLayer(src, doc, g, "face (AI)", s, c[4] - c[1] * s, c[5] - c[2] * s);
        src.close(SaveOptions.DONOTSAVECHANGES);
        clearOutside(doc, L, c[8] ? ell(c[4], c[5], c[6], c[7]) : rect(c[4], c[5], c[6], c[7]));
        removeEmpty(g);
        var dup = doc.duplicate("tmp_" + c[0]);
        dup.crop([new UnitValue(c[4], "px"), new UnitValue(c[5], "px"), new UnitValue(c[4] + c[6], "px"), new UnitValue(c[5] + c[7], "px")]);
        exportOnly(dup, [c[0]], EXP + "icons/rosetta_" + c[0] + ".png");
        dup.close(SaveOptions.DONOTSAVECHANGES);
        app.activeDocument = doc;
    }
    savePsd(doc); doc.close(SaveOptions.DONOTSAVECHANGES);
}

if (typeof ONLY == "string") eval(ONLY + "()");
else { stepCut(); stepPockets(); stepSD(); stepCutin(); stepCards(); stepProfile(); stepIcons(); }
"ok";
