// 캐릭터 작업용 PSD 세트를 만든다 (Docs/Art/캐릭터_아트_가이드.md 기준).
// 다른 캐릭터에 쓸 때는 CFG만 바꾸면 됨. 실행: Photoshop > 파일 > 스크립트 > 찾아보기, 또는 COM DoJavaScriptFile.
#target photoshop

var CFG = {
    name: "Rosetta",
    root: "C:/unityAfterSchoolProject/SteamPunkCard/Art/Characters/Rosetta/",
    ref: "ref/rosetta_ref.jpg",
    layoutShot: "C:/unityAfterSchoolProject/SteamPunkCard/Docs/screenshots/2026-11-22_wave_second.png",
    palette: [
        ["hair", "5c4634"], ["hair_shadow", "372719"], ["eye", "76a14d"], ["leather_cap", "493626"],
        ["blouse", "efe0d5"], ["blouse_shadow", "bcafa1"], ["skin", "ebcfc1"], ["brass", "a0804c"],
        ["brass_light", "d9b36a"], ["copper", "835337"], ["steam", "f4f1ea"], ["theme_glow", "ffcf6e"]
    ],
    cards: [
        ["PressureControl", "압력 조절"], ["ValveOpen", "밸브 개방"], ["EngineUpdate", "기관 최신화"],
        ["OverclockBoiler", "오버클럭 증기관 (필살기)"], ["LatestEngine", "최신 기관 (파생)"]
    ]
};

app.preferences.rulerUnits = Units.PIXELS;
app.preferences.typeUnits = TypeUnits.PIXELS;
app.displayDialogs = DialogModes.NO;

function pngOpt() { var o = new PNGSaveOptions(); o.compression = 6; return o; }
function col(hex) { var c = new SolidColor(); c.rgb.hexValue = hex; return c; }
function newDoc(name, w, h) { return app.documents.add(w, h, 72, name, NewDocumentMode.RGB, DocumentFill.TRANSPARENT); }
function gH(doc, y) { doc.guides.add(Direction.HORIZONTAL, new UnitValue(y, "px")); }
function gV(doc, x) { doc.guides.add(Direction.VERTICAL, new UnitValue(x, "px")); }
function rectPts(x, y, w, h) { return [[x, y], [x + w, y], [x + w, y + h], [x, y + h]]; }
function ellPts(cx, cy, rx, ry) { var p = []; for (var i = 0; i < 96; i++) { var a = 2 * Math.PI * i / 96; p.push([cx + rx * Math.cos(a), cy + ry * Math.sin(a)]); } return p; }
function fillSel(doc, layer, pts, hex, op) { doc.activeLayer = layer; doc.selection.select(pts); doc.selection.fill(col(hex), ColorBlendMode.NORMAL, op || 100, false); doc.selection.deselect(); }
function strokeSel(doc, layer, pts, hex, w) { doc.activeLayer = layer; doc.selection.select(pts); doc.selection.stroke(col(hex), w, StrokeLocation.CENTER); doc.selection.deselect(); }
function layerIn(parent, name) { var l = parent.artLayers.add(); l.name = name; return l; }
function group(parent, name) { var g = parent.layerSets.add(); g.name = name; return g; }
function text(parent, str, x, y, size, hex) {
    var l = parent.artLayers.add(); l.kind = LayerKind.TEXT; var t = l.textItem;
    try { t.font = "MalgunGothic"; } catch (e) {}
    t.size = size; t.color = col(hex || "ffffff"); t.contents = str; t.position = [x, y];
    l.name = "note: " + str.substr(0, 20); return l;
}
function placeImage(doc, parent, path, x, y, targetW) {
    var src = app.open(new File(path));
    src.flatten();
    var srcW = src.width.as("px");
    var dup = src.activeLayer.duplicate(doc, ElementPlacement.PLACEATBEGINNING);
    src.close(SaveOptions.DONOTSAVECHANGES);
    app.activeDocument = doc;
    dup.move(parent, ElementPlacement.PLACEATBEGINNING);
    var pct = targetW / srcW * 100;
    dup.resize(pct, pct, AnchorPosition.TOPLEFT);
    var b = dup.bounds; dup.translate(x - b[0].as("px"), y - b[1].as("px"));
    return dup;
}
function addRefAndPalette(doc, x, y, refW) {
    var g = group(doc, "REF (지우지 말 것, 내보낼 때 숨김)");
    var img = placeImage(doc, g, CFG.root + CFG.ref, x, y, refW);
    img.name = "rosetta_ref";
    // 칸이 캔버스 밖으로 나가면 선택 영역이 비어서 레이어 전체가 칠해지므로 refW 안에 맞춘다
    var sw = Math.floor(refW / 6);
    for (var i = 0; i < CFG.palette.length; i++) {
        var cx = x + (i % 6) * sw, cy = y + refW + 8 + Math.floor(i / 6) * sw;
        var l = layerIn(g, "pal_" + CFG.palette[i][0] + " #" + CFG.palette[i][1]);
        fillSel(doc, l, rectPts(cx, cy, sw - 4, sw - 4), CFG.palette[i][1]);
    }
    return g;
}
function save(doc, file) {
    var f = new File(CFG.root + file); f.parent.create();
    doc.saveAs(f, new PhotoshopSaveOptions(), true, Extension.LOWERCASE);
    doc.close(SaveOptions.DONOTSAVECHANGES);
}

// ---------- 1. SD 전투 캐릭터 (4등신) ----------
function makeSD() {
    // 1024 캔버스: 캐릭터는 440px(4등신)로 아래쪽에 두고, 위 · 옆 여백은 시전 이펙트(증기 등)용
    var W = 1024, H = 1024, top = 520, ground = 960, head = (ground - top) / 4;
    var doc = newDoc(CFG.name + "_SD", W, H);
    var guide = group(doc, "GUIDE (내보낼 때 숨김)");
    var gl = layerIn(guide, "4head_silhouette");
    fillSel(doc, gl, ellPts(W / 2, top + head / 2, head * 0.5, head * 0.5), "6fa8dc", 35);
    fillSel(doc, gl, [[W / 2 - 48, top + head], [W / 2 + 48, top + head], [W / 2 + 58, top + head * 2.3], [W / 2 - 58, top + head * 2.3]], "6fa8dc", 25);
    fillSel(doc, gl, rectPts(W / 2 - 42, top + head * 2.3, 34, head * 1.7), "6fa8dc", 20);
    fillSel(doc, gl, rectPts(W / 2 + 8, top + head * 2.3, 34, head * 1.7), "6fa8dc", 20);
    var pl = layerIn(guide, "pivot_feet");
    fillSel(doc, pl, ellPts(W / 2, ground, 6, 6), "ff4040");
    fillSel(doc, pl, rectPts(0, ground, W, 2), "ff4040", 60);
    text(guide, "머리 1", 6, top + head * 0.6, 14, "6fa8dc");
    text(guide, "몸 2", 6, top + head * 1.6, 14, "6fa8dc");
    text(guide, "몸 3", 6, top + head * 2.6, 14, "6fa8dc");
    text(guide, "다리 4", 6, top + head * 3.6, 14, "6fa8dc");
    text(guide, "→ 적 방향 (오른쪽을 보게). 위·옆 빈 곳은 이펙트 자리", 300, 40, 22, "ffcf6e");
    text(guide, "빨간 점 = 발바닥 기준점 (512, 960), 모든 프레임 고정", 300, 1000, 20, "ff8080");
    for (var i = 0; i <= 4; i++) gH(doc, top + head * i);
    gV(doc, W / 2);
    var anims = ["down 전투불능", "hit 피격", "ultimate 필살기", "cast_skill 스킬", "cast_attack 공격", "idle 대기"];
    for (var a = 0; a < anims.length; a++) { var g = group(doc, anims[a]); layerIn(g, "frame_01"); }
    addRefAndPalette(doc, 800, 60, 200);
    save(doc, CFG.name + "_SD.psd");
}

// ---------- 2. 컷인 ----------
function makeCutin() {
    var W = 1920, H = 1080;
    var doc = newDoc(CFG.name + "_Cutin", W, H);
    var guide = group(doc, "GUIDE (내보낼 때 숨김)");
    try {
        var shot = placeImage(doc, guide, CFG.layoutShot, 0, 0, W);
        shot.name = "layout_전투화면"; shot.opacity = 35;
    } catch (e) {}
    var zl = layerIn(guide, "cutin_zone_left40");
    fillSel(doc, zl, rectPts(0, 0, 768, H), "ffcf6e", 12);
    fillSel(doc, zl, rectPts(766, 0, 4, H), "ffcf6e", 80);
    fillSel(doc, zl, rectPts(80, 270, 600, 162), "6fa8dc", 18);
    text(guide, "컷인 영역 (화면 왼쪽 40%). 왼쪽·아래는 잘려도 됨", 24, 40, 26, "ffcf6e");
    text(guide, "얼굴 높이 (위에서 25~40%)", 100, 300, 22, "6fa8dc");
    text(guide, "오른쪽 60%는 비움: 가운데 카드 + 적이 보여야 함", 800, 40, 26, "ffffff");
    text(guide, "3/4 뒷모습~옆모습, 오른쪽(적)을 바라봄", 800, 80, 26, "ffffff");
    gV(doc, 768); gH(doc, 270); gH(doc, 432);
    var cast = group(doc, "cutin_cast 시전포즈 (0.2~0.3초)");
    var parts = ["fx_glow", "hair_front", "arm_front", "prop", "face", "body", "arm_back", "hair_back"];
    for (var i = parts.length - 1; i >= 0; i--) layerIn(cast, parts[i]);
    cast.visible = false;
    var idle = group(doc, "cutin_idle 대기 (흔들림용 레이어 분리)");
    for (var j = parts.length - 1; j >= 0; j--) layerIn(idle, parts[j]);
    addRefAndPalette(doc, 1640, 620, 240);
    save(doc, CFG.name + "_Cutin.psd");
}

// ---------- 3. 카드 원화 ----------
function makeCard(id, label) {
    var W = 1400, H = 2000;
    var doc = newDoc(CFG.name + "_Card_" + id, W, H);
    var guide = group(doc, "GUIDE (내보낼 때 숨김)");
    var gl = layerIn(guide, "zones");
    fillSel(doc, gl, rectPts(0, 1100, W, 900), "000000", 35);
    fillSel(doc, gl, rectPts(0, 998, W, 4), "ffcf6e", 90);
    fillSel(doc, gl, rectPts(60, 60, W - 120, 1040), "6fa8dc", 8);
    text(guide, label, 80, 150, 64, "ffffff");
    text(guide, "얼굴·핵심 동작은 이 위 (손패에서는 위 절반만 보임)", 80, 980, 30, "ffcf6e");
    text(guide, "설명 상자가 덮는 영역 (배경만)", 80, 1180, 34, "cccccc");
    gH(doc, 60); gH(doc, 1000); gH(doc, 1100); gV(doc, 60); gV(doc, W - 60); gV(doc, W / 2);
    var art = group(doc, "ART");
    layerIn(art, "fx");
    layerIn(art, "character");
    layerIn(art, "background");
    addRefAndPalette(doc, 1100, 1500, 260);
    save(doc, "cards/" + CFG.name + "_Card_" + id + ".psd");
}

// ---------- 4. 소개 원화 ----------
function makeProfile() {
    var W = 2048, H = 2048;
    var doc = newDoc(CFG.name + "_Profile", W, H);
    var guide = group(doc, "GUIDE (내보낼 때 숨김)");
    var gl = layerIn(guide, "lines");
    fillSel(doc, gl, rectPts(0, 1950, W, 4), "ff4040", 70);
    fillSel(doc, gl, rectPts(0, 100, W, 3), "6fa8dc", 70);
    text(guide, "전신 스탠딩: 머리 위 100px, 발 1950px", 60, 80, 40, "6fa8dc");
    text(guide, "투명 배경 1장 + 배경 있는 1장 (background 그룹 켜고 내보내기)", 60, 2020, 34, "ffffff");
    gH(doc, 100); gH(doc, 1950); gV(doc, W / 2);
    var bg = group(doc, "background (배경판용)"); layerIn(bg, "bg");
    var ch = group(doc, "character");
    var parts = ["fx", "hair_front", "arm_front", "prop", "face", "body", "arm_back", "hair_back"];
    for (var i = parts.length - 1; i >= 0; i--) layerIn(ch, parts[i]);
    addRefAndPalette(doc, 1700, 1500, 300);
    save(doc, CFG.name + "_Profile.psd");
}

// ---------- 5. 아이콘 ----------
function makeIcons() {
    var doc = newDoc(CFG.name + "_Icons", 1024, 640);
    var guide = group(doc, "GUIDE (내보낼 때 숨김)");
    var gl = layerIn(guide, "frames");
    strokeSel(doc, gl, ellPts(128, 128, 128, 128), "ffcf6e", 3);
    strokeSel(doc, gl, rectPts(320, 0, 256, 256), "ffcf6e", 3);
    strokeSel(doc, gl, rectPts(0, 320, 512, 128), "ffcf6e", 3);
    text(guide, "원형 256 (카드 핀·파티)", 10, 290, 20, "ffcf6e");
    text(guide, "사각 256 (순서 목록·카드 이름 띠)", 330, 290, 20, "ffcf6e");
    text(guide, "체력바 띠 512×128 (눈~코)", 10, 480, 20, "ffcf6e");
    var names = ["icon_strip", "icon_square", "icon_round"];
    for (var i = 0; i < names.length; i++) { var g = group(doc, names[i]); layerIn(g, "art"); }
    addRefAndPalette(doc, 760, 20, 200);
    save(doc, CFG.name + "_Icons.psd");
}

// ---------- 6. 팔레트 (PNG도 같이) ----------
function makePalette() {
    var doc = newDoc(CFG.name + "_Palette", 1200, 420);
    var bg = layerIn(doc, "bg"); fillSel(doc, bg, rectPts(0, 0, 1200, 420), "1e1a16");
    var g = group(doc, "swatches");
    for (var i = 0; i < CFG.palette.length; i++) {
        var x = 20 + (i % 6) * 196, y = 20 + Math.floor(i / 6) * 200;
        var l = layerIn(g, CFG.palette[i][0]);
        fillSel(doc, l, rectPts(x, y, 176, 130), CFG.palette[i][1]);
        text(g, CFG.palette[i][0], x, y + 156, 20, "ffffff");
        text(g, "#" + CFG.palette[i][1], x, y + 182, 18, "bbbbbb");
    }
    var f = new File(CFG.root + "export/" + CFG.name + "_Palette.png"); f.parent.create();
    doc.saveAs(f, pngOpt(), true, Extension.LOWERCASE);
    save(doc, CFG.name + "_Palette.psd");
}

// 일부만 다시 만들 때: DoJavaScript('var ONLY = "makeSD"; $.evalFile("<이 파일>")')
if (typeof ONLY == "string") {
    eval(ONLY + "()");
} else {
    makePalette();
    makeSD();
    makeCutin();
    for (var c = 0; c < CFG.cards.length; c++) makeCard(CFG.cards[c][0], CFG.cards[c][1]);
    makeProfile();
    makeIcons();
}
"ok";
