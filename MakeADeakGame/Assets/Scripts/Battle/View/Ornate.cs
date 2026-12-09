using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 벨에포크 장식 (2026-12-08). 포토샵 스크립트(Art/_tools/make_belle_epoque_ui.jsx)가 그린 틀 · 버튼 · 문장 · 기둥 · 바탕 무늬를
    /// 배정표(Resources/UI/Ornate/ornate_map.json)대로 UI에 입힘. 배정표 사람용 문서: Docs/Art/벨에포크_UI_배정표.md
    /// - UIKit.Img가 명판 스프라이트(RoundRect · RoundRectSmall)를 쓰는 곳마다 OrnateFrame을 붙이고, 첫 프레임에 크기 · 글자 · 이름표를 보고 장식을 고름
    /// - 바탕판은 회색조 무늬라 원래 색(Surface · 강조색 · 캐릭터 색)이 그대로 곱해짐 → 버튼 의미 색은 그대로
    /// - 틀은 요소의 첫 자식으로 깔려서 글자 · 그림 아래, 바탕판 위에 보임
    /// </summary>
    public static class Ornate
    {
        [Serializable] public class ItemJ { public string id, kind, tpl, match, asset, plate, crest, flank; }
        [Serializable] class MapJ { public ItemJ[] items; }

        public class Rule { public string type, op, value; }
        public class Item { public ItemJ j; public Rule[] rules; public string Id => j.id; public string Kind => j.kind; public string Tpl => j.tpl; }

        /// <summary>끄면 예전 명판 모양 (시험 · 비교용). 환경 변수 SPC_ORNATE_OFF=1이면 꺼진 채로 시작 (도메인 리로드를 넘어 유지되어 전후 비교 캡처에 씀)</summary>
        public static bool Enabled = Environment.GetEnvironmentVariable("SPC_ORNATE_OFF") != "1";

        static List<Item> items;
        static readonly Dictionary<string, List<Item>> pools = new Dictionary<string, List<Item>>();
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        static void Load()
        {
            if (items != null) return;
            items = new List<Item>();
            var ta = Resources.Load<TextAsset>("UI/Ornate/ornate_map");
            if (ta == null) { Enabled = false; return; }
            var map = JsonUtility.FromJson<MapJ>(ta.text);
            foreach (var j in map.items)
            {
                var it = new Item { j = j, rules = ParseRules(j.match) };
                items.Add(it);
                foreach (var r in it.rules)
                    if (r.type == "pool")
                    {
                        if (!pools.TryGetValue(r.value, out var list)) pools[r.value] = list = new List<Item>();
                        list.Add(it);
                    }
            }
        }

        static Rule[] ParseRules(string match)
        {
            var parts = match.Split('|');
            var rules = new Rule[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i];
                int colon = p.IndexOf(':');
                string head = colon < 0 ? p : p.Substring(0, colon), val = colon < 0 ? "" : p.Substring(colon + 1);
                string op = "";
                char last = head.Length > 0 ? head[head.Length - 1] : ' ';
                if (last == '^' || last == '$' || last == '*') { op = last.ToString(); head = head.Substring(0, head.Length - 1); }
                rules[i] = new Rule { type = head, op = op, value = val };
            }
            return rules;
        }

        static bool Test(Rule r, string s)
        {
            if (s == null) return false;
            switch (r.op)
            {
                case "^": return s.StartsWith(r.value, StringComparison.Ordinal);
                case "$": return s.EndsWith(r.value, StringComparison.Ordinal);
                case "*": return s.IndexOf(r.value, StringComparison.Ordinal) >= 0;
                default: return s == r.value;
            }
        }

        // 버튼 글자 정리: 서식 태그 · 줄바꿈 뒤 · 끝의 (단축키 안내) 떼고 공백 하나로
        static readonly Regex Tags = new Regex("<[^>]+>"), TrailParen = new Regex(@"\s*\([^()]*\)\s*$"), Spaces = new Regex(@"\s+");
        public static string CleanLabel(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = Tags.Replace(s, "");
            int nl = s.IndexOf('\n');
            if (nl >= 0) s = s.Substring(0, nl);
            s = TrailParen.Replace(s, "");
            return Spaces.Replace(s, " ").Trim();
        }

        /// <summary>keys: "tag:…" "sheet:…" "modal:…" "card:…" 같은 이름표들, label: 버튼 글자, name: 오브젝트 이름</summary>
        public static Item Find(List<string> keys, string label, string name)
        {
            Load();
            foreach (var it in items)
                foreach (var r in it.rules)
                {
                    if (r.type == "pool") continue;
                    if (r.type == "label") { if (label != null && Test(r, label)) return it; continue; }
                    if (r.type == "name") { if (Test(r, name)) return it; continue; }
                    foreach (var k in keys)
                    {
                        int c = k.IndexOf(':');
                        if (c > 0 && k.Substring(0, c) == r.type && Test(r, k.Substring(c + 1))) return it;
                    }
                }
            return null;
        }

        // 예비 칸 돌려 쓰기: 같은 프레임에 같은 범주 안에서 아직 안 쓴 것부터
        static int poolFrame = -1;
        static readonly Dictionary<string, HashSet<int>> poolUsed = new Dictionary<string, HashSet<int>>();
        public static Item FromPool(string pool, string seed)
        {
            Load();
            if (!pools.TryGetValue(pool, out var list) || list.Count == 0) return null;
            if (poolFrame != Time.frameCount) { poolFrame = Time.frameCount; poolUsed.Clear(); }
            if (!poolUsed.TryGetValue(pool, out var used)) poolUsed[pool] = used = new HashSet<int>();
            int start = (Hash(seed) & 0x7fffffff) % list.Count;
            for (int i = 0; i < list.Count; i++)
            {
                int k = (start + i) % list.Count;
                if (used.Add(k)) return list[k];
            }
            return list[start];
        }

        static int Hash(string s) { unchecked { int h = 17; foreach (char ch in s) h = h * 31 + ch; return h; } }

        // ───────── 스프라이트 ─────────
        public static Sprite Sprite(string asset, Vector4 border)
        {
            if (string.IsNullOrEmpty(asset)) return null;
            if (sprites.TryGetValue(asset, out var s)) return s;
            var tex = Resources.Load<Texture2D>("UI/Ornate/" + asset);
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                s = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
                s.name = asset;
            }
            sprites[asset] = s;
            return s;
        }

        // 틀 256x256: 테두리 96, 요소 가장자리는 그림 바깥에서 24 안. 버튼 256x128: 끝마개 56 · 위아래 32, 요소 [10,16,246,112]. 판: 테두리 48
        public static readonly Vector4 FrameBorder = new Vector4(96, 96, 96, 96), ButtonBorder = new Vector4(56, 32, 56, 32), PlateBorder = new Vector4(48, 48, 48, 48);
        public const float FrameInset = 24f, ButtonInsetX = 10f, ButtonInsetY = 16f, ButtonInnerH = 96f;

        // ───────── 이름표 ─────────
        /// <summary>코드에서 요소에 이름표를 붙임 (배정표의 "tag:이름"과 맞춰짐). "none"이면 장식을 붙이지 않음</summary>
        public static T Tag<T>(T c, string tag) where T : Component
        {
            if (c == null) return c;
            var f = c.GetComponent<OrnateFrame>();
            if (f != null) f.Keys.Add(tag.Contains(":") ? tag : "tag:" + tag);
            return c;
        }

        /// <summary>카드 테두리: 카드 앞면(face) 위에 카드 색 틀을 깜. 그림 · 마스크 다음, 코스트 · 이름보다 먼저 불러야 그 아래에 깔림</summary>
        public static void CardFrame(Transform face, CardColor color)
        {
            if (!Enabled) return;
            var it = Find(new List<string> { "card:" + color }, null, null);
            if (it == null) return;
            var spr = Sprite(it.j.asset, FrameBorder);
            if (spr == null) return;
            var img = UIKit.Img("OrnateCard", face, spr, Color.white, true);
            const float bDisp = 30f;
            float m = FrameBorder.x / bDisp, o = FrameInset / m;
            img.pixelsPerUnitMultiplier = m;
            img.rectTransform.anchorMin = Vector2.zero;
            img.rectTransform.anchorMax = Vector2.one;
            img.rectTransform.offsetMin = new Vector2(-o, -o);
            img.rectTransform.offsetMax = new Vector2(o, o);
        }

        /// <summary>장식을 붙이지 않는 이름 (게이지 칸 · 카드 속 · 선택 막대 같은 부품)</summary>
        public static readonly HashSet<string> Skip = new HashSet<string>
        {
            "Border", "Inner", "Art", "Dim", "Fill", "HpFill", "HpBg", "Seg", "Cell", "Suck", "Handle", "Selected", "ScrollBar",
            "Stripe", "Bg", "Glow", "Tick", "Area", "Cycler", "Tag", "Slot"
        };
    }

    /// <summary>
    /// 장식 한 개 (UIKit.Img가 명판 스프라이트를 쓸 때 붙임). 첫 Start에서 배정표를 찾아 바탕판 · 틀 · 문장 · 기둥을 입히고,
    /// 크기가 바뀌면 (터치 모드 TouchGrow 등) 장식 굵기를 다시 맞춤
    /// </summary>
    public class OrnateFrame : MonoBehaviour
    {
        public readonly List<string> Keys = new List<string>();
        Ornate.Item item;
        Image baseImg, frame, crest, flankL, flankR;
        bool applied, skip;

        void Start() { Apply(); }

        void OnRectTransformDimensionsChange() { if (applied) Layout(); }

        public void Apply()
        {
            if (applied || skip || !Ornate.Enabled) return;
            baseImg = GetComponent<Image>();
            if (baseImg == null || Keys.Contains("tag:none") || Ornate.Skip.Contains(gameObject.name)) { skip = true; return; }
            var rt = (RectTransform)transform;
            Vector2 size = rt.rect.size;
            var btn = GetComponent<Button>();
            string label = null;
            if (btn != null)
            {
                var t = GetComponentInChildren<Text>(true);
                label = t != null ? Ornate.CleanLabel(t.text) : "";
            }
            item = Ornate.Find(Keys, label, gameObject.name);
            if (item == null)
            {
                // 이름표 · 글자로 못 찾음: 너무 작거나 투명한 것은 그대로, 나머지는 범주 예비에서
                if (baseImg.color.a < 0.25f || Mathf.Min(size.x, size.y) < 40f) { skip = true; return; }
                string pool;
                if (btn != null) pool = IsAccent(baseImg.color) ? "primary" : IsDanger(label, btn) ? "danger" : "secondary";
                else if (size.x >= 700f && size.y >= 400f) pool = "window";
                else if (size.x >= 300f && size.y >= 180f) pool = "panel";
                else pool = "tile";
                item = Ornate.FromPool(pool, Path());
                if (item == null) { skip = true; return; }
            }
            applied = true;
            Build();
            Layout();
        }

        static bool IsAccent(Color c) => Mathf.Abs(c.r - MenuKit.Accent.r) < 0.06f && Mathf.Abs(c.g - MenuKit.Accent.g) < 0.06f && Mathf.Abs(c.b - MenuKit.Accent.b) < 0.06f;
        static bool IsDanger(string label, Button b)
        {
            var t = b.GetComponentInChildren<Text>(true);
            if (t == null) return false;
            var c = t.color;
            return Mathf.Abs(c.r - MenuKit.Danger.r) < 0.06f && Mathf.Abs(c.g - MenuKit.Danger.g) < 0.06f && Mathf.Abs(c.b - MenuKit.Danger.b) < 0.06f;
        }

        string Path()
        {
            var s = gameObject.name;
            var p = transform.parent;
            for (int i = 0; i < 3 && p != null; i++, p = p.parent) s = p.name + "/" + s;
            return s + "#" + transform.GetSiblingIndex();
        }

        void Build()
        {
            var j = item;
            string tpl = j.Tpl;
            // 리벳 점은 틀 장식이 대신함
            for (int i = transform.childCount - 1; i >= 0; i--)
                if (transform.GetChild(i).name == "Rivet") Destroy(transform.GetChild(i).gameObject);

            if (tpl == "medal")
            {
                frame = Child("OrnateMedal", Ornate.Sprite(j.j.asset, Vector4.zero), false);
                if (frame != null) { baseImg.sprite = UIKit.Circle; baseImg.type = Image.Type.Simple; }
                return;
            }
            if (tpl == "arrow")
            {
                frame = Child("OrnateArrow", Ornate.Sprite(j.j.asset, Vector4.zero), false);
                return;
            }
            // 바탕판: 무늬를 바둑판으로 (원래 색이 곱해짐)
            bool isBtn = tpl == "button";
            frame = Child("Ornate", Ornate.Sprite(j.j.asset, isBtn ? Ornate.ButtonBorder : Ornate.FrameBorder), true);
            if (frame == null) return; // 틀 그림이 없으면 바탕판도 예전 그대로
            var plate = Ornate.Sprite(j.j.plate, Ornate.PlateBorder);
            if (plate != null && baseImg.color.a >= 0.25f)
            {
                baseImg.sprite = plate; baseImg.type = Image.Type.Tiled;
                // 무늬는 곱해지므로 아주 어두운 판에서는 안 보임 → 어두운 판만 조금 밝혀 새김이 드러나게 (글자 대비는 그대로 충분)
                var c = baseImg.color;
                float v = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                if (v < 0.3f) baseImg.color = new Color(c.r * 1.55f + 0.02f, c.g * 1.55f + 0.02f, c.b * 1.55f + 0.02f, c.a);
            }
            if (!string.IsNullOrEmpty(j.j.crest)) crest = Child("OrnateCrest", Ornate.Sprite(j.j.crest, Vector4.zero), false);
            if (!string.IsNullOrEmpty(j.j.flank))
            {
                var fs = Ornate.Sprite(j.j.flank, Vector4.zero);
                if (fs == null) return;
                flankL = Child("OrnateFlankL", fs, false);
                flankR = Child("OrnateFlankR", fs, false);
                flankR.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        Image Child(string name, Sprite s, bool sliced)
        {
            if (s == null) return null; // 그림이 아직 없으면 (생성 중 등) 아무것도 붙이지 않음 — 흰 네모 방지
            var img = UIKit.Img(name, transform, s, Color.white, sliced);
            img.raycastTarget = false;
            img.transform.SetSiblingIndex(0); // 글자 · 그림 아래 (바탕판 바로 위)
            return img;
        }

        /// <summary>크기에 맞춰 장식 굵기 · 위치를 정함</summary>
        void Layout()
        {
            if (frame == null) return;
            var rt = (RectTransform)transform;
            Vector2 size = rt.rect.size;
            float w = size.x, h = size.y, mn = Mathf.Min(w, h);
            if (mn <= 1f) return;
            string tpl = item.Tpl, kind = item.Kind;
            var f = frame.rectTransform;
            f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.pivot = new Vector2(0.5f, 0.5f);

            if (tpl == "medal" || tpl == "arrow")
            {
                float ox = mn * (tpl == "medal" ? 0.16f : 0.1f);
                f.offsetMin = new Vector2(-ox, -ox); f.offsetMax = new Vector2(ox, ox);
                return;
            }
            if (tpl == "button")
            {
                float m = Ornate.ButtonInnerH / h;
                frame.pixelsPerUnitMultiplier = m;
                float ox = Ornate.ButtonInsetX / m, oy = Ornate.ButtonInsetY / m;
                f.offsetMin = new Vector2(-ox, -oy); f.offsetMax = new Vector2(ox, oy);
                baseImg.pixelsPerUnitMultiplier = Mathf.Max(2f, 128f / h);
                if (flankL != null)
                {
                    float fh = h * 1.9f, fw = fh * 0.5f;
                    // 기둥은 버튼 끝마개에 3/4쯤 겹쳐 세움: 바깥으로 조금만 나가야 옆 글자를 가리지 않음
                    Place(flankL.rectTransform, new Vector2(0, 0.5f), new Vector2(0.72f, 0.38f), Vector2.zero, new Vector2(fw, fh));
                    Place(flankR.rectTransform, new Vector2(1, 0.5f), new Vector2(0.72f, 0.38f), Vector2.zero, new Vector2(fw, fh)); // 뒤집혔으니 pivot이 거울처럼 바깥쪽
                }
                if (crest != null)
                {
                    float cw = Mathf.Clamp(w * 0.5f, 140f, 230f);
                    Place(crest.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0, oy * 0.3f), new Vector2(cw, cw * 0.5f));
                }
                return;
            }
            // 틀: 범주별 테두리 굵기 (화면 px)
            float b;
            if (kind == "window") b = Mathf.Clamp(mn * 0.14f, 46f, 86f);
            else if (kind == "panel") b = Mathf.Clamp(mn * 0.12f, 34f, 62f);
            else b = Mathf.Clamp(mn * 0.22f, 22f, 46f);
            b = Mathf.Min(b, mn * 0.45f);
            float fm = Ornate.FrameBorder.x / b, o = Ornate.FrameInset / fm;
            frame.pixelsPerUnitMultiplier = fm;
            f.offsetMin = new Vector2(-o, -o); f.offsetMax = new Vector2(o, o);
            baseImg.pixelsPerUnitMultiplier = kind == "tile" ? 2.4f : 2f;
            if (crest != null)
            {
                float cw = Mathf.Clamp(w * 0.28f, 150f, 320f);
                Place(crest.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0, o * 0.2f), new Vector2(cw, cw * 0.5f));
            }
        }

        static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }
    }
}
