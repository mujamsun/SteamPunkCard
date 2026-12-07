// 로제타 이펙트 시안 (도형 · 필터로만 만든 것). Unity에서 회전 · 크기 · 투명도 애니메이션을 붙여 쓰는 낱장 텍스처.
// 투명 PNG: 톱니 고리, 압력계(판 + 바늘 분리), 밸브 휠, 톱니
// 검은 배경 PNG (Additive 블렌드용): 증기 3종, 오버클럭 화면 테두리
#target photoshop

var ROOT = "C:/unityAfterSchoolProject/SteamPunkCard/Art/Characters/Rosetta/";
var C = { brass: "a0804c", brassLight: "d9b36a", brassDark: "6d5431", glow: "ffcf6e", cream: "efe0d5",
          green: "76a14d", yellow: "e0b040", red: "c0392b", ink: "2a2018", hot: "ff7a2e", purple: "9b6bff" };

app.preferences.rulerUnits = Units.PIXELS;
app.displayDialogs = DialogModes.NO;

function pngOpt() { var o = new PNGSaveOptions(); o.compression = 6; return o; }
function col(hex) { var c = new SolidColor(); c.rgb.hexValue = hex; return c; }
function pt(cx, cy, r, a) { return [cx + r * Math.cos(a), cy + r * Math.sin(a)]; }
function circ(cx, cy, r) { var p = []; for (var i = 0; i < 128; i++) p.push(pt(cx, cy, r, 2 * Math.PI * i / 128)); return p; }
function ell(cx, cy, rx, ry) { var p = []; for (var i = 0; i < 128; i++) { var a = 2 * Math.PI * i / 128; p.push([cx + rx * Math.cos(a), cy + ry * Math.sin(a)]); } return p; }
function gear(cx, cy, n, R, r) {
    var p = [], s = 2 * Math.PI / n;
    for (var i = 0; i < n; i++) { var a = i * s; p.push(pt(cx, cy, r, a)); p.push(pt(cx, cy, R, a + s * 0.18)); p.push(pt(cx, cy, R, a + s * 0.42)); p.push(pt(cx, cy, r, a + s * 0.6)); }
    return p;
}
function arcBand(cx, cy, r0, r1, a0, a1) {
    var p = [], n = 48, i;
    for (i = 0; i <= n; i++) p.push(pt(cx, cy, r1, a0 + (a1 - a0) * i / n));
    for (i = n; i >= 0; i--) p.push(pt(cx, cy, r0, a0 + (a1 - a0) * i / n));
    return p;
}
function spoke(cx, cy, r0, r1, a, hw) {
    var nx = -Math.sin(a) * hw, ny = Math.cos(a) * hw, p0 = pt(cx, cy, r0, a), p1 = pt(cx, cy, r1, a);
    return [[p0[0] + nx, p0[1] + ny], [p1[0] + nx, p1[1] + ny], [p1[0] - nx, p1[1] - ny], [p0[0] - nx, p0[1] - ny]];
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
function saveBoth(doc, name) {
    var psd = new File(ROOT + "vfx/" + name + ".psd"); psd.parent.create();
    doc.saveAs(psd, new PhotoshopSaveOptions(), true, Extension.LOWERCASE);
    var png = new File(ROOT + "export/vfx/" + name + ".png"); png.parent.create();
    doc.saveAs(png, pngOpt(), true, Extension.LOWERCASE);
}
function savePngOfLayers(doc, name, keep) {
    for (var i = 0; i < doc.layers.length; i++) doc.layers[i].visible = false;
    for (var k = 0; k < keep.length; k++) keep[k].visible = true;
    var png = new File(ROOT + "export/vfx/" + name + ".png"); png.parent.create();
    doc.saveAs(png, pngOpt(), true, Extension.LOWERCASE);
    for (var j = 0; j < doc.layers.length; j++) doc.layers[j].visible = true;
}
function doc(name, w, h) { return app.documents.add(w, h, 72, name, NewDocumentMode.RGB, DocumentFill.TRANSPARENT); }

// 1. 패시브 톱니 고리 (발밑 문양, Unity에서 세로로 납작하게 눌러 바닥에 깔기)
function gearRing() {
    var d = doc("vfx_gear_ring", 1024, 1024), cx = 512, cy = 512, i;
    var l = newLayer(d, "ring");
    sel(d, gear(cx, cy, 48, 490, 470)); cut(d, circ(cx, cy, 448)); fill(d, C.glow);
    sel(d, circ(cx, cy, 412)); cut(d, circ(cx, cy, 404)); fill(d, C.glow);
    for (i = 0; i < 60; i++) { var major = i % 5 == 0; sel(d, spoke(cx, cy, major ? 350 : 368, 396, 2 * Math.PI * i / 60, major ? 4 : 2)); fill(d, C.glow); }
    sel(d, circ(cx, cy, 312)); cut(d, circ(cx, cy, 304)); fill(d, C.glow);
    for (i = 0; i < 4; i++) {
        var p = pt(cx, cy, 230, Math.PI / 4 + i * Math.PI / 2);
        sel(d, gear(p[0], p[1], 12, 62, 50)); cut(d, circ(p[0], p[1], 22)); fill(d, C.glow);
    }
    sel(d, gear(cx, cy, 16, 112, 96)); cut(d, circ(cx, cy, 70)); fill(d, C.glow);
    sel(d, circ(cx, cy, 50)); cut(d, circ(cx, cy, 20)); fill(d, C.glow, 70);
    glowUnder(d, l, 14, C.glow, 80);
    saveBoth(d, "rosetta_gear_ring"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 2. 압력계 (압력 조절) — 판과 바늘을 따로 내보냄. 바늘 회전 중심 = 그림 정중앙
function gauge() {
    var d = doc("vfx_pressure_gauge", 512, 512), cx = 256, cy = 256, i, a0 = Math.PI * 0.75, sweep = Math.PI * 1.5;
    var dial = newLayer(d, "dial");
    sel(d, circ(cx, cy, 244)); cut(d, circ(cx, cy, 214)); fill(d, C.brassDark);
    sel(d, circ(cx, cy, 238)); cut(d, circ(cx, cy, 220)); fill(d, C.brass);
    sel(d, circ(cx, cy, 236)); cut(d, circ(cx, cy, 230)); fill(d, C.brassLight, 80);
    sel(d, circ(cx, cy, 214)); fill(d, C.cream);
    sel(d, arcBand(cx, cy, 168, 196, a0, a0 + sweep * 0.55)); fill(d, C.green);
    sel(d, arcBand(cx, cy, 168, 196, a0 + sweep * 0.55, a0 + sweep * 0.78)); fill(d, C.yellow);
    sel(d, arcBand(cx, cy, 168, 196, a0 + sweep * 0.78, a0 + sweep)); fill(d, C.red);
    for (i = 0; i <= 30; i++) { var big = i % 5 == 0; sel(d, spoke(cx, cy, big ? 140 : 152, 196, a0 + sweep * i / 30, big ? 3.5 : 1.5)); fill(d, C.ink); }
    sel(d, circ(cx, cy, 26)); fill(d, C.brassDark);
    sel(d, circ(cx, cy, 20)); fill(d, C.brass);
    var needle = newLayer(d, "needle (pivot = center)");
    sel(d, [[cx - 9, cy], [cx - 2, cy - 186], [cx, cy - 196], [cx + 2, cy - 186], [cx + 9, cy], [cx + 6, cy + 46], [cx - 6, cy + 46]]); fill(d, C.red);
    sel(d, circ(cx, cy, 12)); fill(d, C.brassLight);
    // 바늘 영역의 중심이 회전축(그림 중앙)에 오도록 반대쪽에 거의 투명한 점을 찍어 둠
    sel(d, [[cx - 1, cy + 195], [cx + 1, cy + 195], [cx + 1, cy + 197], [cx - 1, cy + 197]]); fill(d, C.red, 1);
    var p = new File(ROOT + "vfx/rosetta_pressure_gauge.psd"); p.parent.create();
    d.saveAs(p, new PhotoshopSaveOptions(), true, Extension.LOWERCASE);
    savePngOfLayers(d, "rosetta_pressure_gauge_dial", [dial]);
    savePngOfLayers(d, "rosetta_pressure_gauge_needle", [needle]);
    // 미리보기: 바늘이 빨간 구간을 가리킨 상태
    needle.rotate(100, AnchorPosition.MIDDLECENTER);
    savePngOfLayers(d, "rosetta_pressure_gauge_preview", [dial, needle]);
    d.close(SaveOptions.DONOTSAVECHANGES);
}

// 3. 밸브 휠 (밸브 개방)
function valve() {
    var d = doc("vfx_valve_wheel", 512, 512), cx = 256, cy = 256, i;
    var l = newLayer(d, "wheel");
    sel(d, circ(cx, cy, 226)); cut(d, circ(cx, cy, 186));
    for (i = 0; i < 8; i++) { var p = pt(cx, cy, 206, 2 * Math.PI * i / 8 + Math.PI / 8); add(d, circ(p[0], p[1], 26)); }
    fill(d, C.brassDark);
    sel(d, circ(cx, cy, 218)); cut(d, circ(cx, cy, 194)); fill(d, C.brass);
    sel(d, circ(cx, cy, 214)); cut(d, circ(cx, cy, 208)); fill(d, C.brassLight);
    for (i = 0; i < 8; i++) { var q = pt(cx, cy, 206, 2 * Math.PI * i / 8 + Math.PI / 8); sel(d, circ(q[0], q[1], 18)); fill(d, C.brass); sel(d, circ(q[0] - 5, q[1] - 5, 7)); fill(d, C.brassLight); }
    for (i = 0; i < 4; i++) { sel(d, spoke(cx, cy, 40, 192, Math.PI / 4 + i * Math.PI / 2, 16)); fill(d, C.brassDark); sel(d, spoke(cx, cy, 40, 190, Math.PI / 4 + i * Math.PI / 2, 9)); fill(d, C.brass); }
    sel(d, circ(cx, cy, 58)); cut(d, circ(cx, cy, 20)); fill(d, C.brassDark);
    sel(d, circ(cx, cy, 50)); cut(d, circ(cx, cy, 24)); fill(d, C.brass);
    sel(d, circ(cx - 12, cy - 12, 14)); fill(d, C.brassLight, 70);
    glowUnder(d, l, 10, C.glow, 45);
    saveBoth(d, "rosetta_valve_wheel"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 4. 톱니 (기관 최신화 · 최신 기관)
function cog() {
    var d = doc("vfx_cog", 512, 512), cx = 256, cy = 256, i;
    var l = newLayer(d, "cog");
    sel(d, gear(cx, cy, 14, 236, 196)); cut(d, circ(cx, cy, 44)); fill(d, C.brassDark);
    sel(d, gear(cx, cy, 14, 228, 190)); cut(d, circ(cx, cy, 44)); fill(d, C.brass);
    sel(d, circ(cx, cy, 170)); cut(d, circ(cx, cy, 150)); fill(d, C.brassDark);
    for (i = 0; i < 6; i++) { var p = pt(cx, cy, 104, 2 * Math.PI * i / 6); sel(d, circ(p[0], p[1], 30)); fill(d, C.brassDark); }
    sel(d, circ(cx, cy, 64)); cut(d, circ(cx, cy, 44)); fill(d, C.brassLight);
    sel(d, gear(cx, cy, 14, 228, 190)); cut(d, gear(cx + 6, cy + 6, 14, 228, 190)); fill(d, C.brassLight, 80);
    glowUnder(d, l, 12, C.glow, 50);
    saveBoth(d, "rosetta_cog"); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 5. 증기 (검은 배경, Additive)
function steam(idx, rx, ry) {
    var d = app.documents.add(512, 512, 72, "vfx_steam_" + idx, NewDocumentMode.RGB, DocumentFill.TRANSPARENT);
    var bg = newLayer(d, "black"); d.selection.selectAll(); fill(d, "000000");
    var l = newLayer(d, "steam");
    app.foregroundColor = col("ffffff"); app.backgroundColor = col("000000");
    l.applyClouds(); l.applyDifferenceClouds(); l.invert();
    l.adjustLevels(70, 235, 1.1, 0, 255);
    l.applyGaussianBlur(3);
    sel(d, ell(256, 270, rx, ry)); d.selection.feather(70); d.selection.invert(); d.selection.clear(); d.selection.deselect();
    saveBoth(d, "rosetta_steam_" + idx); d.close(SaveOptions.DONOTSAVECHANGES);
}

// 6. 오버클럭 화면 테두리 (검은 배경, Additive로 화면 위에 덮기)
function overclock() {
    var d = app.documents.add(1920, 1080, 72, "vfx_overclock_vignette", NewDocumentMode.RGB, DocumentFill.TRANSPARENT);
    var bg = newLayer(d, "black"); d.selection.selectAll(); fill(d, "000000");
    var l = newLayer(d, "heat");
    app.foregroundColor = col("ffffff"); app.backgroundColor = col("000000");
    l.applyClouds(); l.adjustLevels(40, 220, 1.2, 0, 255);
    var o = newLayer(d, "orange"); sel(d, [[0, 480], [1920, 480], [1920, 1080], [0, 1080]]); d.selection.feather(200); fill(d, C.hot); o.blendMode = BlendMode.MULTIPLY; o.merge();
    var pu = newLayer(d, "purple"); sel(d, [[0, 0], [1920, 0], [1920, 560], [0, 560]]); d.selection.feather(200); fill(d, C.purple); pu.blendMode = BlendMode.MULTIPLY; pu.merge();
    l = d.activeLayer;
    sel(d, ell(960, 540, 860, 430)); d.selection.feather(160); d.selection.clear(); d.selection.deselect();
    saveBoth(d, "rosetta_overclock_vignette"); d.close(SaveOptions.DONOTSAVECHANGES);
}

for (var o = app.documents.length - 1; o >= 0; o--) if (app.documents[o].name.indexOf("vfx_") == 0) app.documents[o].close(SaveOptions.DONOTSAVECHANGES);
gearRing();
gauge();
valve();
cog();
steam(1, 200, 170);
steam(2, 150, 220);
steam(3, 230, 120);
overclock();
"ok";
