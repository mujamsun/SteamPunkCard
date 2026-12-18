using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>귀퉁이 모양: 직각 · 둥글게 · 45° 깎기 · 원형 따내기(승차권) · 계단 따내기</summary>
    public enum Corner { Square, Round, Chamfer, Notch, Step }

    /// <summary>메달(둥근 명패) 바탕 모양. 여정 지도의 칸 · 전투 HUD의 둥근 버튼에 씀</summary>
    public enum Medal { Disc, Gear, Scallop, HexNut, Octagon, Diamond, Star8, Shield, Ticket }

    /// <summary>
    /// 테두리 하나의 생김새: 네 귀퉁이(왼위 · 오른위 · 왼아래 · 오른아래)의 모양과 크기, 실선 두 줄, 리벳.
    /// 귀퉁이 크기가 0보다 작으면 "높이의 절반" (뾰족한 끝 · 알약 모양. 높이를 아는 버튼에서만: SteamKit.Skin의 exactHeight)
    /// </summary>
    public struct FrameLook
    {
        public Corner TL, TR, BL, BR;
        public float CTL, CTR, CBL, CBR;
        /// <summary>바깥 실선 두께 · 안쪽 실선 두께 (0 = 없음) · 두 선 사이 간격</summary>
        public float Line, Inner, Gap;
        /// <summary>귀퉁이 리벳 (귀퉁이 크기가 16 이하인 곳에만 박힘)</summary>
        public bool Rivets;
        /// <summary>좌우 끝 가운데의 징 (높이를 아는 버튼에서만)</summary>
        public bool Studs;

        public static FrameLook All(Corner c, float size, float line = 2f, float inner = 0f, float gap = 3f, bool rivets = false, bool studs = false)
        {
            return new FrameLook { TL = c, TR = c, BL = c, BR = c, CTL = size, CTR = size, CBL = size, CBR = size, Line = line, Inner = inner, Gap = gap, Rivets = rivets, Studs = studs };
        }

        public static FrameLook Mix(Corner tl, float ctl, Corner tr, float ctr, Corner bl, float cbl, Corner br, float cbr,
            float line = 2f, float inner = 0f, float gap = 3f, bool rivets = false, bool studs = false)
        {
            return new FrameLook { TL = tl, TR = tr, BL = bl, BR = br, CTL = ctl, CTR = ctr, CBL = cbl, CBR = cbr, Line = line, Inner = inner, Gap = gap, Rivets = rivets, Studs = studs };
        }

        public bool NeedsHeight => CTL < 0f || CTR < 0f || CBL < 0f || CBR < 0f || Studs;

        public string Key => $"{(int)TL}{(int)TR}{(int)BL}{(int)BR}_{CTL:0.#}_{CTR:0.#}_{CBL:0.#}_{CBR:0.#}_{Line:0.#}_{Inner:0.#}_{Gap:0.#}_{(Rivets ? 1 : 0)}{(Studs ? 1 : 0)}";
    }

    /// <summary>테두리 한 벌: 바탕(Fill, 흰색 → 원하는 색으로 틴트)과 실선(Line, 명암이 들어간 황동 선 → 선 색으로 틴트)</summary>
    public sealed class FrameSprites
    {
        public Sprite Fill, Line;
    }

    /// <summary>
    /// 증기 계기판 UI 키트 (2026-12-09, 사용자 참고: "SteamPunkCard 모바일 UI/UX 설계안" 아티팩트).
    /// 게임의 모든 테두리 · 버튼 · 메달 · 초상 고리를 코드로 그려서 돌려줌. 원칙:
    /// - 테두리는 종류마다 다르게 (버튼은 글자마다, 패널은 쓰임마다, 카드 · 초상은 캐릭터마다, 지도 칸은 칸 종류마다). 같은 종류는 같은 테두리
    /// - 질감(명암 · 리벳)은 테두리에만, 글자가 놓이는 바탕은 깨끗한 평면
    /// - 황동 = 지금 누를 것, 산화 구리(청록) = 보조 · 회복, 신호 적색 = 위험 · 적
    /// 스프라이트는 처음 쓸 때 한 번 그려서 캐시 (런타임 생성, 에셋 없음). 좌표 · 크기는 UIKit과 같은 1920x1080 캔버스 단위
    /// </summary>
    public static class SteamKit
    {
        // ───────────────────────────── 색 (설계안 00 시스템 시트) ─────────────────────────────
        public static readonly Color Soot = UIKit.Hex(0x14110E), Panel = UIKit.Hex(0x1E1914), Panel2 = UIKit.Hex(0x241D16), Track = UIKit.Hex(0x3A3027);
        public static readonly Color Ink = UIKit.Hex(0xEFE6D6), Ink2 = UIKit.Hex(0xBFB29C), Ink3 = UIKit.Hex(0xA89A84);
        public static readonly Color Brass = UIKit.Hex(0xC9A25C), BrassHi = UIKit.Hex(0xE2BE78), BrassDark = UIKit.Hex(0x6B5430), OnBrass = UIKit.Hex(0x1A140E);
        public static readonly Color Copper = UIKit.Hex(0x4FA39A), CopperHi = UIKit.Hex(0x7CC7BE);
        public static readonly Color Signal = UIKit.Hex(0xD9553F), SignalHi = UIKit.Hex(0xE88A78);
        public const string BrassHex = "#E2BE78", Ink2Hex = "#BFB29C", Ink3Hex = "#A89A84", CopperHex = "#7CC7BE", SignalHex = "#E88A78";

        // ───────────────────────────── 테두리 스프라이트 ─────────────────────────────
        static readonly Dictionary<string, FrameSprites> frames = new Dictionary<string, FrameSprites>();
        const float RivetR = 2.6f;

        /// <summary>
        /// 테두리 한 벌. exactHeight = 0이면 9-슬라이스 (패널 · 카드처럼 크기가 제각각인 것),
        /// 0보다 크면 그 높이에 꼭 맞게 그리고 좌우만 늘어남 (버튼: 뾰족한 끝 · 알약 모양이 찌그러지지 않게)
        /// </summary>
        public static FrameSprites Sprites(FrameLook k, int exactHeight = 0)
        {
            if (!k.NeedsHeight) exactHeight = 0;
            else if (exactHeight <= 0) exactHeight = 60;
            string key = k.Key + "@" + exactHeight;
            if (frames.TryGetValue(key, out var s) && s.Fill != null) return s;
            s = Build(k, exactHeight);
            frames[key] = s;
            return s;
        }

        static FrameSprites Build(FrameLook k, int exactH)
        {
            float half = exactH * 0.5f;
            float cTL = k.CTL < 0f ? half : k.CTL, cTR = k.CTR < 0f ? half : k.CTR, cBL = k.CBL < 0f ? half : k.CBL, cBR = k.CBR < 0f ? half : k.CBR;
            if (exactH > 0) { cTL = Mathf.Min(cTL, half); cTR = Mathf.Min(cTR, half); cBL = Mathf.Min(cBL, half); cBR = Mathf.Min(cBR, half); }
            float depth = k.Line + (k.Inner > 0f ? k.Gap + k.Inner : 0f);
            float maxC = Mathf.Max(Mathf.Max(cTL, cTR), Mathf.Max(cBL, cBR));
            float rivetReach = k.Rivets ? Mathf.Min(maxC, 16f) + depth + RivetR * 2f + 4f : 0f;
            float studX = depth * 1.5f + 7f;
            int B = Mathf.CeilToInt(Mathf.Max(Mathf.Max(maxC + depth + 2f, rivetReach), k.Studs ? studX + RivetR + 2f : 0f));
            int w = B * 2 + 4, h = exactH > 0 ? exactH : B * 2 + 4;

            var rivets = new List<Vector3>();
            if (k.Rivets)
            {
                void Add(float c, bool right, bool top)
                {
                    if (c > 16f) return;
                    float m = c * (c > 0f ? 0.6f : 0f) + depth + RivetR + 3f;
                    if (m * 2f > h - 2f) return;
                    rivets.Add(new Vector3(right ? w - m : m, top ? h - m : m, RivetR));
                }
                Add(cTL, false, true); Add(cTR, true, true); Add(cBL, false, false); Add(cBR, true, false);
            }
            if (k.Studs && exactH > 0)
            {
                rivets.Add(new Vector3(studX, h * 0.5f, RivetR));
                rivets.Add(new Vector3(w - studX, h * 0.5f, RivetR));
            }

            FrameLook kk = k;
            float fw = w, fh = h;
            Sd.Fn sdf = (x, y) => BoxSdf(x, y, fw, fh, kk, cTL, cTR, cBL, cBR);
            Raster(w, h, sdf, k.Line, k.Inner, k.Gap, rivets, out var fill, out var line);
            var border = exactH > 0 ? new Vector4(B, 0, B, 0) : new Vector4(B, B, B, B);
            return new FrameSprites
            {
                Fill = Sprite.Create(fill, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border),
                Line = Sprite.Create(line, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border),
            };
        }

        static float BoxSdf(float x, float y, float w, float h, FrameLook k, float cTL, float cTR, float cBL, float cBR)
        {
            bool right = x > w * 0.5f, top = y > h * 0.5f;
            float qx = right ? x - w : -x, qy = top ? y - h : -y; // 가장 가까운 귀퉁이 기준, 안쪽이 음수
            Corner st = top ? (right ? k.TR : k.TL) : (right ? k.BR : k.BL);
            float c = top ? (right ? cTR : cTL) : (right ? cBR : cBL);
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            float box = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f);
            if (c <= 0f) return box;
            switch (st)
            {
                case Corner.Round:
                {
                    float rx = Mathf.Max(qx + c, 0f), ry = Mathf.Max(qy + c, 0f);
                    return Mathf.Sqrt(rx * rx + ry * ry) + Mathf.Min(Mathf.Max(qx + c, qy + c), 0f) - c;
                }
                case Corner.Chamfer: return Mathf.Max(box, (qx + qy + c) * 0.70711f);
                case Corner.Notch: return Mathf.Max(box, c - Mathf.Sqrt(qx * qx + qy * qy));
                case Corner.Step: return Mathf.Max(box, Mathf.Min(qx + c, qy + c));
                default: return box;
            }
        }

        static Texture2D NewTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        // 빛은 왼쪽 위에서 (텍스처는 y가 위쪽)
        const float LightX = -0.5f, LightY = 0.866f;

        /// <summary>
        /// 거리 함수(픽셀 단위, 안쪽이 음수) 하나로 바탕 · 실선 텍스처를 그림.
        /// 실선: 가장자리에서 안쪽으로 line 두께, 그 안쪽 gap만큼 떨어져 inner 두께. 바깥 선은 볼록(왼위가 밝음), 안쪽 선은 오목(새김)
        /// </summary>
        internal static void Raster(int w, int h, Sd.Fn sdf, float line, float inner, float gap, List<Vector3> rivets, out Texture2D fill, out Texture2D lineTex)
        {
            var fp = new Color32[w * h];
            var lp = new Color32[w * h];
            float reach = line + (inner > 0f ? gap + inner : 0f) + 1.5f;
            for (int iy = 0; iy < h; iy++)
                for (int ix = 0; ix < w; ix++)
                {
                    float x = ix + 0.5f, y = iy + 0.5f;
                    float d = sdf(x, y);
                    float fa = Mathf.Clamp01(0.5f - d);
                    float edge = Mathf.Clamp01(-d / 9f);
                    byte fl = (byte)(255f * (0.86f + 0.14f * edge * edge * (3f - 2f * edge))); // 가장자리만 살짝 그을림
                    fp[iy * w + ix] = new Color32(fl, fl, fl, (byte)(fa * 255f));

                    float la = 0f, lum = 1f;
                    float t = -d;
                    if (fa > 0f && t < reach)
                    {
                        float gx = sdf(x + 1f, y) - sdf(x - 1f, y), gy = sdf(x, y + 1f) - sdf(x, y - 1f);
                        float gl = Mathf.Sqrt(gx * gx + gy * gy);
                        float ndl = gl > 1e-4f ? (gx * LightX + gy * LightY) / gl : 0f;
                        float a1 = line > 0f ? Mathf.Clamp01(0.5f - (Mathf.Abs(t - line * 0.5f) - line * 0.5f)) : 0f;
                        float a2 = inner > 0f ? Mathf.Clamp01(0.5f - (Mathf.Abs(t - (line + gap + inner * 0.5f)) - inner * 0.5f)) * 0.85f : 0f;
                        if (a1 >= a2) { la = a1; lum = 0.80f + 0.20f * ndl; }
                        else { la = a2; lum = 0.66f - 0.14f * ndl; }
                        la *= fa;
                    }
                    if (rivets != null)
                        for (int r = 0; r < rivets.Count; r++)
                        {
                            float rx = x - rivets[r].x, ry = y - rivets[r].y, rr = rivets[r].z;
                            float rd = Mathf.Sqrt(rx * rx + ry * ry);
                            float ra = Mathf.Clamp01(0.5f - (rd - rr));
                            if (ra > la)
                            {
                                la = ra;
                                lum = Mathf.Clamp01(0.70f + 0.30f * (rx * LightX + ry * LightY) / rr);
                            }
                        }
                    byte lb = (byte)(255f * Mathf.Clamp01(lum));
                    lp[iy * w + ix] = new Color32(lb, lb, lb, (byte)(Mathf.Clamp01(la) * 255f));
                }
            fill = NewTex(w, h); fill.SetPixels32(fp); fill.Apply();
            lineTex = NewTex(w, h); lineTex.SetPixels32(lp); lineTex.Apply();
        }

        // ───────────────────────────── 테두리 입히기 ─────────────────────────────
        /// <summary>
        /// 그림(바탕)에 테두리를 입힘: 바탕 스프라이트를 바꾸고 그 위에 실선 그림("FrameLine")을 자식으로 얹음. 돌려주는 것은 실선 그림.
        /// 바탕 색은 fill.color 그대로. look에 뾰족한 끝 · 알약 · 징이 있으면 높이를 따라 다시 그리는 SteamSkin이 붙음.
        /// 이미 입힌 그림에 다시 부르면 생김새만 바꿈
        /// </summary>
        public static Image Skin(Image fill, FrameLook look, Color lineColor)
        {
            var skin = fill.GetComponent<SteamSkin>();
            Image line;
            if (skin != null) line = skin.Line;
            else
            {
                line = UIKit.Img("FrameLine", fill.transform, null, lineColor, true);
                UIKit.Stretch(line.rectTransform);
                line.transform.SetAsFirstSibling();
                skin = fill.gameObject.AddComponent<SteamSkin>();
                skin.Fill = fill; skin.Line = line;
            }
            line.color = lineColor;
            fill.type = Image.Type.Sliced;
            skin.Look = look;
            skin.Apply(true);
            return line;
        }

        /// <summary>입힌 테두리를 벗김 (버튼을 동그란 아이콘 등 다른 모양으로 바꿀 때)</summary>
        public static void Unskin(Component c)
        {
            var skin = c != null ? c.GetComponent<SteamSkin>() : null;
            if (skin == null) return;
            if (skin.Line != null) UnityEngine.Object.DestroyImmediate(skin.Line.gameObject);
            UnityEngine.Object.DestroyImmediate(skin);
        }

        /// <summary>실선 색을 바꿈 (고른 칸 = 황동, 위험 = 적색 등). 테두리를 입힌 그림에만</summary>
        public static void LineColor(Component c, Color color)
        {
            var skin = c != null ? c.GetComponent<SteamSkin>() : null;
            if (skin != null && skin.Line != null) skin.Line.color = color;
        }

        /// <summary>새 틀: 바탕 그림을 만들고 테두리를 입혀서 돌려줌 (자리 · 크기는 부른 쪽에서 UIKit.Place 등으로)</summary>
        public static Image Frame(string name, Transform parent, FrameLook look, Color fillColor, Color lineColor)
        {
            var img = UIKit.Img(name, parent, null, fillColor, true);
            Skin(img, look, lineColor);
            return img;
        }

        // ───────────────────────────── 버튼: 글자마다 다른 생김새 ─────────────────────────────
        // 실루엣 16 × 실선 5 × 장식 4 = 320가지. 같은 글자(숫자 · 기호는 무시)는 언제나 같은 생김새, 다른 글자는 서로 다른 생김새
        static readonly FrameLook[] Silhouettes =
        {
            FrameLook.All(Corner.Chamfer, 10f),                                                             // 명판
            FrameLook.All(Corner.Notch, 9f),                                                                // 승차권
            FrameLook.All(Corner.Round, 8f),                                                                // 둥근 판
            FrameLook.All(Corner.Step, 7f),                                                                 // 계단 판
            FrameLook.Mix(Corner.Chamfer, 14f, Corner.Square, 0f, Corner.Square, 0f, Corner.Chamfer, 14f),  // 엇깎은 명판 ↘
            FrameLook.Mix(Corner.Square, 0f, Corner.Chamfer, 14f, Corner.Chamfer, 14f, Corner.Square, 0f),  // 엇깎은 명판 ↙
            FrameLook.Mix(Corner.Round, 5f, Corner.Chamfer, -1f, Corner.Round, 5f, Corner.Chamfer, -1f),    // 꼬리표 →
            FrameLook.Mix(Corner.Chamfer, -1f, Corner.Round, 5f, Corner.Chamfer, -1f, Corner.Round, 5f),    // 꼬리표 ←
            FrameLook.All(Corner.Chamfer, -1f),                                                             // 육각 볼트
            FrameLook.All(Corner.Round, -1f),                                                               // 알약
            FrameLook.Mix(Corner.Round, -1f, Corner.Chamfer, 10f, Corner.Round, -1f, Corner.Chamfer, 10f),  // 탄두
            FrameLook.Mix(Corner.Notch, 9f, Corner.Notch, 9f, Corner.Chamfer, 9f, Corner.Chamfer, 9f),      // 위는 따내고 아래는 깎음
            FrameLook.Mix(Corner.Step, 8f, Corner.Round, 8f, Corner.Round, 8f, Corner.Step, 8f),            // 계단 + 둥글게
            FrameLook.Mix(Corner.Chamfer, 12f, Corner.Chamfer, 12f, Corner.Square, 0f, Corner.Square, 0f),  // 탭
            FrameLook.Mix(Corner.Chamfer, 10f, Corner.Round, -1f, Corner.Chamfer, 10f, Corner.Round, -1f),  // 탄두 ←
            FrameLook.Mix(Corner.Notch, 10f, Corner.Chamfer, -1f, Corner.Notch, 10f, Corner.Chamfer, -1f),  // 따낸 꼬리표
        };
        static readonly Vector3[] LineSets = { new Vector3(2f, 0f, 0f), new Vector3(2f, 1.5f, 3f), new Vector3(3f, 0f, 0f), new Vector3(1.5f, 1.5f, 2f), new Vector3(3f, 1f, 2f) };
        const int LookCount = 16 * 5 * 4;
        static readonly Dictionary<string, int> lookOf = new Dictionary<string, int>();
        static readonly HashSet<int> lookTaken = new HashSet<int>();

        static uint Fnv(string s)
        {
            uint h = 2166136261u;
            for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 16777619u; }
            return h;
        }

        /// <summary>글자에서 숫자 · 공백 · 기호 · 리치 텍스트 태그를 뺀 것 ("버리기 12s" = "버리기 3s", "계속 (Space)" = "계속")</summary>
        static string SeedOf(string label)
        {
            if (string.IsNullOrEmpty(label)) return "";
            var sb = new System.Text.StringBuilder(label.Length);
            bool tag = false;
            foreach (char ch in label)
            {
                if (ch == '<') { tag = true; continue; }
                if (ch == '>') { tag = false; continue; }
                if (tag) continue;
                if (char.IsLetter(ch)) sb.Append(ch);
            }
            return sb.Length > 0 ? sb.ToString() : label;
        }

        /// <summary>
        /// 쓰임별 테두리 (2026-12-15 사용자 요청: 용도에 맞게 테두리 통일). 예전에는 버튼 글자 · 패널 이름마다 무작위 모양이라
        /// 같은 탭 줄에서도 고른 칸을 바꾸면 테두리 모양이 바뀌었음. 이제 버튼은 모두 ButtonFrame, 패널 · 창은 모두 PanelFrame.
        /// 종류(주요 · 보조 · 지우기)는 모양이 아니라 바탕 · 선 색으로 구분 (SkinButton). 카드 테두리(CardLook)는 캐릭터 표시라 그대로
        /// </summary>
        public static readonly FrameLook ButtonFrame = FrameLook.All(Corner.Chamfer, 9f, 2f, 1f, 3f);
        public static readonly FrameLook PanelFrame = FrameLook.All(Corner.Chamfer, 14f, 2f, 1.5f, 4f, true);
        /// <summary>예전처럼 글자마다 다른 무작위 모양이 필요할 때만 (지금은 쓰는 곳 없음)</summary>
        public static bool VariedLooks = false;

        /// <summary>버튼 생김새: 모두 ButtonFrame (2026-12-15 통일). seed는 예전 무작위 모양을 고르던 값 (VariedLooks일 때만 씀)</summary>
        public static FrameLook ButtonLook(string seed)
        {
            if (!VariedLooks) return ButtonFrame;
            string key = SeedOf(seed);
            if (!lookOf.TryGetValue(key, out int idx))
            {
                idx = (int)(Fnv(key) % LookCount);
                for (int i = 0; i < LookCount && lookTaken.Contains(idx); i++) idx = (idx + 37) % LookCount; // 37은 320과 서로소: 전부 돌아봄
                lookTaken.Add(idx);
                lookOf[key] = idx;
            }
            return LookAt(idx);
        }

        static FrameLook LookAt(int idx)
        {
            var k = Silhouettes[idx % 16];
            var ls = LineSets[idx / 16 % 5];
            int orn = idx / 80 % 4;
            k.Line = ls.x; k.Inner = ls.y; k.Gap = ls.z;
            k.Rivets = (orn & 1) != 0;
            k.Studs = (orn & 2) != 0;
            return k;
        }

        /// <summary>버튼 그림에 글자마다 다른 테두리를 입힘 (UIKit.Btn이 부름). 실선 색은 바탕 · 글자 색에서 고름</summary>
        public static void SkinButton(Image img, string seed, Color bg, Color fg)
        {
            float lum = bg.r * 0.299f + bg.g * 0.587f + bg.b * 0.114f;
            bool bright = bg.a > 0.5f && lum > 0.45f;                    // 황동판 (주요 버튼): 어두운 선
            bool danger = fg.r > 0.8f && fg.g < 0.62f && fg.b < 0.62f;   // 붉은 글씨 (되돌릴 수 없는 동작): 적색 선
            Color line = bright ? new Color(OnBrass.r, OnBrass.g, OnBrass.b, 0.55f) : danger ? new Color(Signal.r, Signal.g, Signal.b, 0.9f) : new Color(Brass.r, Brass.g, Brass.b, 0.9f);
            Skin(img, ButtonLook(seed), line);
        }

        // ───────────────────────────── 패널: 쓰임마다 다른 테두리 ─────────────────────────────
        static readonly FrameLook[] PanelLooks =
        {
            FrameLook.All(Corner.Chamfer, 14f, 2f, 1.5f, 4f, true),
            FrameLook.All(Corner.Notch, 14f, 3f, 1f, 3f, true),
            FrameLook.All(Corner.Step, 10f, 2f, 1.5f, 3f),
            FrameLook.All(Corner.Round, 12f, 2f, 1.5f, 4f, true),
            FrameLook.Mix(Corner.Chamfer, 22f, Corner.Square, 0f, Corner.Square, 0f, Corner.Chamfer, 22f, 2f, 1.5f, 4f, true),
            FrameLook.Mix(Corner.Square, 0f, Corner.Chamfer, 22f, Corner.Chamfer, 22f, Corner.Square, 0f, 3f, 1f, 3f, true),
            FrameLook.Mix(Corner.Notch, 12f, Corner.Notch, 12f, Corner.Chamfer, 12f, Corner.Chamfer, 12f, 2f, 1.5f, 4f),
            FrameLook.Mix(Corner.Chamfer, 16f, Corner.Chamfer, 16f, Corner.Step, 9f, Corner.Step, 9f, 3f, 1f, 3f, true),
            FrameLook.Mix(Corner.Step, 10f, Corner.Round, 12f, Corner.Round, 12f, Corner.Step, 10f, 2f, 1.5f, 3f),
            FrameLook.Mix(Corner.Round, 14f, Corner.Round, 14f, Corner.Chamfer, 10f, Corner.Chamfer, 10f, 2f, 0f, 0f, true),
            FrameLook.All(Corner.Chamfer, 8f, 3f, 0f, 0f),
            FrameLook.Mix(Corner.Notch, 16f, Corner.Chamfer, 16f, Corner.Chamfer, 16f, Corner.Notch, 16f, 2f, 1.5f, 4f, true),
        };
        static readonly Dictionary<string, int> panelOf = new Dictionary<string, int>();

        /// <summary>패널 테두리. seed(패널의 쓰임: "시트" "명부" "툴팁" 등)가 같으면 같은 테두리, 다르면 차례로 다른 테두리</summary>
        public static FrameLook PanelLook(string seed)
        {
            if (!VariedLooks) return PanelFrame; // 2026-12-15 통일
            seed = seed ?? "";
            if (!panelOf.TryGetValue(seed, out int idx))
            {
                idx = (int)(Fnv(seed) % (uint)PanelLooks.Length);
                var used = new HashSet<int>(panelOf.Values);
                for (int i = 0; i < PanelLooks.Length && used.Contains(idx); i++) idx = (idx + 5) % PanelLooks.Length;
                panelOf[seed] = idx;
            }
            return PanelLooks[idx];
        }

        // ───────────────────────────── 캐릭터: 카드 테두리 · 초상 고리 ─────────────────────────────
        /// <summary>카드 테두리: 주인 캐릭터마다 귀퉁이 · 실선이 다름 (색은 카드 색으로 틴트). 같은 캐릭터의 카드는 같은 테두리</summary>
        public static FrameLook CardLook(string ownerId)
        {
            switch (ownerId)
            {
                case CardLibrary.Cast: return FrameLook.All(Corner.Chamfer, 12f, 3f, 1f, 2f, true);                                                      // 총열 명판 + 리벳
                case CardLibrary.Cols: return FrameLook.All(Corner.Step, 9f, 2f, 1.5f, 3f);                                                              // 회로 기판
                case CardLibrary.Mari: return FrameLook.All(Corner.Round, 13f, 2f, 1.5f, 3f);                                                            // 둥근 약상자
                case CardLibrary.Rose: return FrameLook.All(Corner.Notch, 11f, 3f, 0f, 0f, true);                                                        // 밸브 승차권
                case CardLibrary.Nayu: return FrameLook.Mix(Corner.Chamfer, 18f, Corner.Round, 6f, Corner.Round, 6f, Corner.Chamfer, 18f, 2f, 1f, 2f);   // 엇깎은 트럼프
                case CardLibrary.Iso: return FrameLook.All(Corner.Chamfer, 7f, 4f, 0f, 0f);                                                              // 두꺼운 철판
                case CardLibrary.Beast: return FrameLook.Mix(Corner.Step, 10f, Corner.Chamfer, 12f, Corner.Chamfer, 12f, Corner.Step, 10f, 3f, 0f, 0f, true); // 덧댄 장갑판
                case CardLibrary.Luci: return FrameLook.All(Corner.Round, 18f, 1.5f, 1.5f, 2f);                                                          // 가는 두 줄
                case CardLibrary.Spil: return FrameLook.Mix(Corner.Notch, 12f, Corner.Notch, 12f, Corner.Chamfer, 10f, Corner.Chamfer, 10f, 2f, 1.5f, 3f); // 위는 따내고 아래는 깎음
                default:
                {
                    // 주인이 없는 카드 (파생 · 공용 · 저주) · 새 캐릭터: ID로 고름
                    var k = Silhouettes[(Fnv(ownerId ?? "") % 6u)];
                    k.Line = 2f; k.Inner = 1f; k.Gap = 2f;
                    return k;
                }
            }
        }

        static readonly Dictionary<string, Sprite> rings = new Dictionary<string, Sprite>();

        /// <summary>
        /// 초상 고리 (명암이 들어간 흰 고리 → 캐릭터 색 · 황동으로 틴트). 캐릭터마다 다른 모양, 같은 캐릭터는 어디서나 같은 고리.
        /// 그림 지름의 약 78%가 안쪽 구멍이라, 얼굴 그림보다 1.28배 크게 겹쳐 놓으면 얼굴 가장자리에 딱 맞음 (PortraitRing)
        /// </summary>
        public static Sprite RingSprite(string charId)
        {
            charId = charId ?? "";
            if (rings.TryGetValue(charId, out var s) && s != null) return s;
            const int size = 128;
            float R = size * 0.5f;
            int style = RingStyle(charId);
            Sd.Fn sdf = (x, y) => RingSdf(style, (x - R) / R, (y - R) / R) * R;
            Raster(size, size, sdf, 0f, 0f, 0f, null, out var fill, out _);
            // 고리는 바탕 텍스처에 명암을 직접 입힘 (전체가 금속)
            var px = fill.GetPixels32();
            for (int iy = 0; iy < size; iy++)
                for (int ix = 0; ix < size; ix++)
                {
                    int i = iy * size + ix;
                    if (px[i].a == 0) continue;
                    float x = ix + 0.5f, y = iy + 0.5f;
                    float gx = sdf(x + 1f, y) - sdf(x - 1f, y), gy = sdf(x, y + 1f) - sdf(x, y - 1f);
                    float gl = Mathf.Sqrt(gx * gx + gy * gy);
                    float ndl = gl > 1e-4f ? (gx * LightX + gy * LightY) / gl : 0f;
                    float depthIn = Mathf.Clamp01(-sdf(x, y) / 3f); // 가장자리 3px만 볼록하게
                    byte l = (byte)(255f * Mathf.Clamp01(0.84f + 0.16f * ndl * (1f - depthIn) - 0.06f * depthIn));
                    px[i] = new Color32(l, l, l, px[i].a);
                }
            fill.SetPixels32(px); fill.Apply();
            s = Sprite.Create(fill, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            rings[charId] = s;
            return s;
        }

        static int RingStyle(string charId)
        {
            switch (charId)
            {
                case CardLibrary.Cast: return 0;
                case CardLibrary.Cols: return 1;
                case CardLibrary.Mari: return 2;
                case CardLibrary.Rose: return 3;
                case CardLibrary.Nayu: return 4;
                case CardLibrary.Iso: return 5;
                case CardLibrary.Beast: return 6;
                case CardLibrary.Luci: return 7;
                case CardLibrary.Spil: return 8;
                default: return (int)(Fnv(charId) % 9u);
            }
        }

        // 단위 좌표(가장자리 = ±1). 안쪽 구멍 반지름 0.78은 모든 모양이 같음 (얼굴 그림이 맞닿는 곳)
        static float RingSdf(int style, float x, float y)
        {
            const float rin = 0.78f;
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
            float band = Mathf.Max(r - 0.90f, rin - r); // 기본 고리
            switch (style)
            {
                case 0: // 카스틸: 조준경. 대각선 네 곳이 끊기고, 위아래 좌우로 눈금이 튀어나옴
                {
                    float gapAng = Mathf.Abs(Mathf.Cos(a * 2f)); // 대각선에서 0
                    float cut = 0.11f - gapAng * 0.6f;           // 대각선 근처만 양수
                    float ring = Mathf.Max(band, cut);
                    float tick = Mathf.Min(Sd.Box(x, y, 0f, 0.93f, 0.045f, 0.07f), Mathf.Min(Sd.Box(x, y, 0f, -0.93f, 0.045f, 0.07f),
                        Mathf.Min(Sd.Box(x, y, 0.93f, 0f, 0.07f, 0.045f), Sd.Box(x, y, -0.93f, 0f, 0.07f, 0.045f))));
                    return Mathf.Min(ring, tick);
                }
                case 1: // 콜스틴: 동조 다이얼. 잔 톱니 24개 + 안쪽 가는 선
                {
                    float outer = 0.90f + 0.06f * Mathf.Clamp01(Mathf.Cos(a * 24f) * 2f + 0.5f);
                    float ring = Mathf.Max(r - outer, 0.83f - r);
                    float innerLine = Mathf.Abs(r - 0.795f) - 0.012f;
                    return Mathf.Min(ring, innerLine);
                }
                case 2: // 마리엔: 구급 십자. 고리 + 위아래 좌우의 네모 팔
                {
                    float arms = Mathf.Min(Sd.Box(x, y, 0f, 0.885f, 0.13f, 0.105f), Mathf.Min(Sd.Box(x, y, 0f, -0.885f, 0.13f, 0.105f),
                        Mathf.Min(Sd.Box(x, y, 0.885f, 0f, 0.105f, 0.13f), Sd.Box(x, y, -0.885f, 0f, 0.105f, 0.13f))));
                    float ring = Mathf.Max(r - 0.88f, rin - r);
                    return Mathf.Max(Mathf.Min(ring, arms), rin - r);
                }
                case 3: // 로제타: 밸브 손잡이. 둥근 꼭지 8개
                {
                    float ring = Mathf.Max(r - 0.87f, rin - r);
                    float seg = Mathf.PI / 4f;
                    float la = Mathf.Repeat(a + seg * 0.5f, seg) - seg * 0.5f;
                    float kx = Mathf.Cos(la) * r - 0.89f, ky = Mathf.Sin(la) * r;
                    float knob = Mathf.Sqrt(kx * kx + ky * ky) - 0.105f;
                    return Mathf.Max(Mathf.Min(ring, knob), rin - r);
                }
                case 4: // 나유시우스: 나침 별. 위아래 좌우 큰 뿔 + 대각선 작은 뿔
                {
                    float ring = Mathf.Max(r - 0.86f, rin - r);
                    float seg = Mathf.PI / 2f;
                    float la = Mathf.Repeat(a + seg * 0.5f, seg) - seg * 0.5f;
                    float px = Mathf.Cos(la) * r, py = Mathf.Abs(Mathf.Sin(la) * r);
                    float big = (px - 1.0f) * 0.45f + py * 0.89f;             // 꼭짓점 (1, 0)인 쐐기
                    float la2 = Mathf.Repeat(a + seg, seg) - seg * 0.5f;
                    float qx = Mathf.Cos(la2) * r, qy = Mathf.Abs(Mathf.Sin(la2) * r);
                    float small = (qx - 0.95f) * 0.6f + qy * 0.8f;
                    return Mathf.Max(Mathf.Min(ring, Mathf.Min(big, small)), rin - r);
                }
                case 5: // 이소카: 육각 너트
                {
                    float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                    float hex = Mathf.Max(ax * 0.866f + ay * 0.5f, ay) - 0.90f;
                    return Mathf.Max(hex, rin - r);
                }
                case 6: // 비스티: 톱날 12개 (한쪽으로 기운 이)
                {
                    float saw = Mathf.Repeat(a * 12f / (2f * Mathf.PI), 1f);
                    float outer = 0.86f + 0.12f * saw;
                    return Mathf.Max(r - outer, rin - r);
                }
                case 7: // 루시: 가는 두 줄 고리 + 구슬 12개
                {
                    float r1 = Mathf.Abs(r - 0.80f) - 0.02f, r2 = Mathf.Abs(r - 0.94f) - 0.02f;
                    float seg = Mathf.PI / 6f;
                    float la = Mathf.Repeat(a + seg * 0.5f, seg) - seg * 0.5f;
                    float kx = Mathf.Cos(la) * r - 0.87f, ky = Mathf.Sin(la) * r;
                    float bead = Mathf.Sqrt(kx * kx + ky * ky) - 0.05f;
                    return Mathf.Min(Mathf.Min(r1, r2), bead);
                }
                default: // 스필디: 팔각 테 + 변마다 홈
                {
                    float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                    float oct = Mathf.Max(Mathf.Max(ax, ay), (ax + ay) * 0.7071f) - 0.92f;
                    float seg = Mathf.PI / 4f;
                    float la = Mathf.Repeat(a + seg * 0.5f, seg) - seg * 0.5f;
                    float groove = 0.035f - Mathf.Abs(la) * r;                 // 변 가운데의 가는 홈
                    float cutOuter = Mathf.Max(groove, 0.86f - r);             // 바깥쪽 절반만 파냄
                    return Mathf.Max(Mathf.Max(oct, rin - r), cutOuter);
                }
            }
        }

        /// <summary>
        /// 얼굴 그림(동그란 초상)에 캐릭터 고리를 씌움. face = 얼굴 그림의 RectTransform (정사각형). 고리는 얼굴의 자식으로 1.28배 크게 겹침.
        /// color를 안 주면 황동. 고리 그림을 돌려줌 (쓰러졌을 때 흐리게 등)
        /// </summary>
        public static Image PortraitRing(RectTransform face, string charId, Color? color = null)
        {
            var ring = UIKit.Img("CharRing", face, RingSprite(charId), color ?? BrassHi);
            ring.rectTransform.anchorMin = Vector2.zero;
            ring.rectTransform.anchorMax = Vector2.one;
            float w = Mathf.Max(face.rect.width, face.sizeDelta.x);
            float grow = w * 0.14f;
            ring.rectTransform.offsetMin = new Vector2(-grow, -grow);
            ring.rectTransform.offsetMax = new Vector2(grow, grow);
            return ring;
        }

        // ───────────────────────────── 메달 ─────────────────────────────
        static readonly Dictionary<int, FrameSprites> medals = new Dictionary<int, FrameSprites>();

        /// <summary>메달 한 벌 (128px): 바탕(에나멜 색으로 틴트) + 테(명암 든 황동 테 · 안쪽 가는 선)</summary>
        public static FrameSprites MedalSprites(Medal m)
        {
            if (medals.TryGetValue((int)m, out var s) && s.Fill != null) return s;
            const int size = 128;
            float R = size * 0.5f;
            Sd.Fn sdf = (x, y) => MedalSdf(m, (x - R) / R, (y - R) / R) * R;
            Raster(size, size, sdf, 6f, 1.6f, 3f, null, out var fill, out var line);
            s = new FrameSprites
            {
                Fill = Sprite.Create(fill, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f)),
                Line = Sprite.Create(line, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f)),
            };
            medals[(int)m] = s;
            return s;
        }

        static readonly float[] ShieldPts = { -0.74f, 0.86f, 0.74f, 0.86f, 0.74f, 0.18f, 0.66f, -0.18f, 0.48f, -0.50f, 0.26f, -0.74f, 0f, -0.94f, -0.26f, -0.74f, -0.48f, -0.50f, -0.66f, -0.18f, -0.74f, 0.18f };

        static float MedalSdf(Medal m, float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x), ax = Mathf.Abs(x), ay = Mathf.Abs(y);
            switch (m)
            {
                case Medal.Gear: return r - (0.82f + 0.13f * Mathf.Clamp01(Mathf.Cos(a * 12f) * 2.2f + 0.5f));
                case Medal.Scallop: return r - (0.86f + 0.08f * Mathf.Cos(a * 8f));
                case Medal.HexNut: return Mathf.Max(ax * 0.866f + ay * 0.5f, ay) - 0.84f;
                case Medal.Octagon: return Mathf.Max(Mathf.Max(ax, ay), (ax + ay) * 0.7071f) - 0.90f;
                case Medal.Diamond: return (ax + ay) * 0.7071f - 0.68f;
                case Medal.Star8: return Mathf.Min(Mathf.Max(ax, ay) - 0.70f, (ax + ay) * 0.7071f - 0.70f);
                case Medal.Shield: return Sd.Poly(x, y, ShieldPts);
                case Medal.Ticket:
                {
                    float box = Mathf.Max(ax, ay) - 0.84f;
                    float cx = ax - 0.84f, cy = ay - 0.84f;
                    return Mathf.Max(box, 0.26f - Mathf.Sqrt(cx * cx + cy * cy));
                }
                default: return r - 0.95f;
            }
        }

        /// <summary>여정 지도 칸 종류 → 메달 바탕 모양 (종류마다 실루엣이 달라서 색을 못 봐도 구분됨)</summary>
        public static Medal MedalOf(NodeKind k)
        {
            switch (k)
            {
                case NodeKind.Battle: return Medal.Octagon;
                case NodeKind.Elite: return Medal.Shield;
                case NodeKind.Event: return Medal.Scallop;
                case NodeKind.Workshop: return Medal.HexNut;
                case NodeKind.Shop: return Medal.Ticket;
                default: return Medal.Star8; // 보스
            }
        }

        /// <summary>여정 지도 칸 종류 → 새긴 그림</summary>
        public static Sprite GlyphOf(NodeKind k)
        {
            switch (k)
            {
                case NodeKind.Battle: return SteamIcons.Get(Glyph.Swords);
                case NodeKind.Elite: return SteamIcons.Get(Glyph.Crest);
                case NodeKind.Event: return SteamIcons.Get(Glyph.Question);
                case NodeKind.Workshop: return SteamIcons.Get(Glyph.Tools);
                case NodeKind.Shop: return SteamIcons.Get(Glyph.Scales);
                default: return SteamIcons.Get(Glyph.Crown);
            }
        }

        /// <summary>여정 지도 칸 종류 → 에나멜 색 (설계안 03 여정 지도)</summary>
        public static Color EnamelOf(NodeKind k)
        {
            switch (k)
            {
                case NodeKind.Battle: return UIKit.Hex(0xB9473A);
                case NodeKind.Elite: return UIKit.Hex(0xD98A3A);
                case NodeKind.Event: return UIKit.Hex(0x4F86C6);
                case NodeKind.Workshop: return UIKit.Hex(0x5BAA6A);
                case NodeKind.Shop: return UIKit.Hex(0xC9A25C);
                default: return UIKit.Hex(0x9A6BC9);
            }
        }

        /// <summary>메달의 부품 (상태에 따라 색을 바꿀 수 있게)</summary>
        public sealed class MedalView
        {
            public RectTransform Root;
            public Image Shadow, Plate, Rim, GlyphShadow, Glyph;
            public CanvasGroup Group;
        }

        /// <summary>
        /// 메달: 그림자 + 에나멜 바탕 + 황동 테 + 새긴 그림(크림색, 아래로 어두운 그림자 = 음각 느낌).
        /// Root는 size × size, 가운데 기준. 자리는 부른 쪽에서 (UIKit.Place 등). glyph가 없으면 바탕 · 테만
        /// </summary>
        public static MedalView Medallion(Transform parent, Medal shape, Sprite glyph, Color enamel, float size, string name = "Medal")
        {
            var v = new MedalView { Root = UIKit.Rect(name, parent) };
            v.Root.sizeDelta = new Vector2(size, size);
            v.Group = v.Root.gameObject.AddComponent<CanvasGroup>();
            v.Group.blocksRaycasts = true;
            var sp = MedalSprites(shape);
            v.Shadow = UIKit.Img("Shadow", v.Root, sp.Fill, new Color(0, 0, 0, 0.5f));
            UIKit.Stretch(v.Shadow.rectTransform);
            v.Shadow.rectTransform.anchoredPosition = new Vector2(0, -size * 0.045f);
            v.Plate = UIKit.Img("Plate", v.Root, sp.Fill, Color.Lerp(Soot, enamel, 0.62f));
            UIKit.Stretch(v.Plate.rectTransform);
            v.Rim = UIKit.Img("Rim", v.Root, sp.Line, BrassHi);
            UIKit.Stretch(v.Rim.rectTransform);
            if (glyph != null)
            {
                float inset = size * 0.18f; // 2026-12-15 사용자 요청 (아이콘 크게): 0.24 → 0.18 (그림이 판의 52% → 64%)
                v.GlyphShadow = UIKit.Img("GlyphShadow", v.Root, glyph, new Color(0, 0, 0, 0.6f));
                UIKit.Stretch(v.GlyphShadow.rectTransform, inset);
                v.GlyphShadow.rectTransform.anchoredPosition = new Vector2(size * 0.012f, -size * 0.02f);
                v.Glyph = UIKit.Img("Glyph", v.Root, glyph, Ink);
                UIKit.Stretch(v.Glyph.rectTransform, inset);
            }
            return v;
        }

        /// <summary>여정 지도 칸 메달 (칸 종류에 맞는 바탕 모양 · 그림 · 색)</summary>
        public static MedalView NodeMedal(Transform parent, NodeKind kind, float size)
        {
            return Medallion(parent, MedalOf(kind), GlyphOf(kind), EnamelOf(kind), size, "Node_" + kind);
        }

        // ───────────────────────────── 계기 부품 ─────────────────────────────
        static readonly Dictionary<string, Sprite> arcs = new Dictionary<string, Sprite>();

        /// <summary>
        /// 칸으로 나뉜 호 (흰색). 맨 아래(6시)에서 시작해 시계 방향으로 sweepDeg만큼, segments칸, 칸 사이 gapPx.
        /// Image.Type.Filled + Radial360 + Origin360.Bottom + fillClockwise로 채우면 칸 단위로 차오름 (fillAmount = sweepDeg / 360 × 비율).
        /// 시작 각을 옮기려면 그림을 돌림 (localEulerAngles.z = -시작각). rIn · rOut은 반지름 비율 (0~1)
        /// </summary>
        public static Sprite ArcSprite(int size, float rIn, float rOut, float sweepDeg, int segments, float gapPx)
        {
            string key = $"{size}_{rIn:0.###}_{rOut:0.###}_{sweepDeg:0.#}_{segments}_{gapPx:0.#}";
            if (arcs.TryGetValue(key, out var s) && s != null) return s;
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            float R = size * 0.5f, mid = (rIn + rOut) * 0.5f * R, halfT = (rOut - rIn) * 0.5f * R;
            float segAng = sweepDeg / Mathf.Max(1, segments);
            for (int iy = 0; iy < size; iy++)
                for (int ix = 0; ix < size; ix++)
                {
                    float dx = ix + 0.5f - R, dy = iy + 0.5f - R;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(0.5f - (Mathf.Abs(r - mid) - halfT));
                    if (a > 0f)
                    {
                        float phi = Mathf.Atan2(-dx, -dy) * Mathf.Rad2Deg; // 6시 = 0, 시계 방향 +
                        if (phi < 0f) phi += 360f;
                        if (phi > sweepDeg + 0.5f && sweepDeg < 359.5f) a = 0f;
                        else if (gapPx > 0f || sweepDeg < 359.5f)
                        {
                            float local = Mathf.Repeat(phi, segAng);
                            float edgeDeg = Mathf.Min(local, segAng - local);
                            float edgePx = edgeDeg * Mathf.Deg2Rad * r - gapPx * 0.5f;
                            a *= Mathf.Clamp01(edgePx + 0.5f);
                        }
                    }
                    px[iy * size + ix] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            arcs[key] = s;
            return s;
        }

        static Sprite needle, bezel;

        /// <summary>계기 바늘 (위를 가리킴, 64x256). 중심축은 그림 아래에서 18% 지점: RectTransform.pivot = (0.5, 0.18)로 놓고 돌림</summary>
        public static Sprite Needle
        {
            get
            {
                if (needle != null) return needle;
                const int w = 64, h = 256;
                float[] blade = { -0.16f, -0.62f, 0.16f, -0.62f, 0.03f, 0.98f, -0.03f, 0.98f };
                float[] tail = { -0.10f, -0.66f, 0.10f, -0.66f, 0.22f, -0.98f, -0.22f, -0.98f };
                var tex = NewTex(w, h);
                var px = new Color32[w * h];
                for (int iy = 0; iy < h; iy++)
                    for (int ix = 0; ix < w; ix++)
                    {
                        // 가로 ±0.25, 세로 ±1 단위 좌표 (1 단위 = 128px)
                        float x = (ix + 0.5f - w * 0.5f) / 128f, y = (iy + 0.5f - h * 0.5f) / 128f;
                        float d = Mathf.Min(Sd.Poly(x, y, blade), Sd.Poly(x, y, tail));
                        float a = Mathf.Clamp01(0.5f - d * 128f);
                        byte l = (byte)(x < 0f ? 255 : 208); // 가운데 능선: 왼쪽 면이 밝음
                        px[iy * w + ix] = new Color32(l, l, l, (byte)(a * 255f));
                    }
                tex.SetPixels32(px); tex.Apply();
                return needle = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.18f));
            }
        }

        /// <summary>계기 테 (256px, 명암 든 고리: 반지름의 90~100%) → 황동으로 틴트. 계기판 · 둥근 버튼 둘레에</summary>
        public static Sprite Bezel
        {
            get
            {
                if (bezel != null) return bezel;
                const int size = 256;
                float R = size * 0.5f;
                Sd.Fn sdf = (x, y) => { float dx = x - R, dy = y - R; return Mathf.Sqrt(dx * dx + dy * dy) - (R - 1f); };
                Raster(size, size, sdf, R * 0.085f, 1.5f, 3f, null, out _, out var line);
                return bezel = Sprite.Create(line, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            }
        }

        /// <summary>
        /// 다이얼 (덱의 다음 드로우 · 쿨타임 등): 어두운 원판 + 궤도 고리 + 차오르는 고리 + 황동 테. 가운데는 비어 있음 (숫자 · 아이콘은 부른 쪽에서).
        /// 돌려주는 fill의 fillAmount(0~1)를 바꾸면 12시부터 시계 방향으로 참
        /// </summary>
        public static RectTransform Dial(Transform parent, float size, Color fillColor, out Image fill, string name = "Dial")
        {
            var root = UIKit.Rect(name, parent);
            root.sizeDelta = new Vector2(size, size);
            var face = UIKit.Img("Face", root, UIKit.Circle, new Color(Panel.r, Panel.g, Panel.b, 0.94f));
            UIKit.Stretch(face.rectTransform, size * 0.03f);
            var ringSprite = ArcSprite(128, 0.74f, 0.88f, 360f, 1, 0f);
            var track = UIKit.Img("Track", root, ringSprite, Track);
            UIKit.Stretch(track.rectTransform);
            fill = UIKit.Img("Fill", root, ringSprite, fillColor);
            UIKit.Stretch(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = true;
            var rim = UIKit.Img("Bezel", root, Bezel, Brass);
            UIKit.Stretch(rim.rectTransform);
            return root;
        }

        /// <summary>알림 딱지: 색 바탕의 작은 깎은 판 + 글자 (상태이상 · 약점 등). 폭은 글자에 맞춤. 왼쪽 가운데 기준으로 놓임</summary>
        public static RectTransform Chip(Transform parent, string text, Color bg, Color fg, int fontSize, out Text label)
        {
            var img = UIKit.Img("Chip", parent, Sprites(FrameLook.All(Corner.Chamfer, 4f, 0f)).Fill, bg, true);
            label = UIKit.Label("Text", img.transform, text, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Stretch(label.rectTransform);
            float w = label.preferredWidth + fontSize * (fontSize >= 24 ? 0.55f : 0.9f); // 큰 글자(터치)는 좌우 여백 비율을 줄임
            img.rectTransform.pivot = new Vector2(0f, 0.5f);
            img.rectTransform.sizeDelta = new Vector2(w, fontSize + 8f);
            return img.rectTransform;
        }
    }

    /// <summary>
    /// 테두리를 입힌 그림에 붙음 (SteamKit.Skin). 뾰족한 끝 · 알약 · 징이 있는 생김새는 높이에 꼭 맞는 스프라이트가 필요해서,
    /// 크기가 바뀔 때(자리를 잡을 때 · TouchGrow가 키울 때)마다 그 높이의 스프라이트로 바꿈. 그 밖의 생김새는 9-슬라이스 한 장 그대로
    /// </summary>
    public sealed class SteamSkin : MonoBehaviour
    {
        public FrameLook Look;
        public Image Fill, Line;
        int builtH = -1;

        public void Apply(bool force = false)
        {
            if (Fill == null || Line == null) return;
            int h = 0;
            if (Look.NeedsHeight)
            {
                h = Mathf.Max(12, Mathf.RoundToInt(((RectTransform)transform).rect.height));
                if (h > 200) h = 200; // 아주 큰 칸은 200 높이로 그린 것을 늘림 (텍스처를 무한정 만들지 않게)
            }
            if (!force && h == builtH) return;
            builtH = h;
            var s = SteamKit.Sprites(Look, h);
            Fill.sprite = s.Fill;
            Line.sprite = s.Line;
        }

        void Start() { Apply(); }
        void OnRectTransformDimensionsChange() { Apply(); }
    }

    /// <summary>거리 함수 도구 (단위 좌표 또는 픽셀, 안쪽이 음수)</summary>
    internal static class Sd
    {
        public delegate float Fn(float x, float y);

        public static float Circle(float x, float y, float cx, float cy, float r)
        {
            x -= cx; y -= cy;
            return Mathf.Sqrt(x * x + y * y) - r;
        }

        public static float Box(float x, float y, float cx, float cy, float hx, float hy)
        {
            float dx = Mathf.Abs(x - cx) - hx, dy = Mathf.Abs(y - cy) - hy;
            float ox = Mathf.Max(dx, 0f), oy = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f);
        }

        public static float RBox(float x, float y, float cx, float cy, float hx, float hy, float r) => Box(x, y, cx, cy, hx - r, hy - r) - r;

        /// <summary>선분 (두께 반지름 r의 캡슐)</summary>
        public static float Seg(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
            float dx = pax - bax * h, dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        public static float Ring(float x, float y, float cx, float cy, float r, float w) => Mathf.Abs(Circle(x, y, cx, cy, r)) - w * 0.5f;

        /// <summary>호: 중심 (cx, cy), 반지름 r, 두께 w, 각 a0 ~ a1 (도, +x에서 반시계, a0 &lt; a1). 끝은 둥금</summary>
        public static float Arc(float x, float y, float cx, float cy, float r, float w, float a0, float a1)
        {
            x -= cx; y -= cy;
            float a = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
            while (a < a0) a += 360f;
            while (a >= a0 + 360f) a -= 360f;
            if (a <= a1) return Mathf.Abs(Mathf.Sqrt(x * x + y * y) - r) - w * 0.5f;
            float e0x = Mathf.Cos(a0 * Mathf.Deg2Rad) * r, e0y = Mathf.Sin(a0 * Mathf.Deg2Rad) * r;
            float e1x = Mathf.Cos(a1 * Mathf.Deg2Rad) * r, e1y = Mathf.Sin(a1 * Mathf.Deg2Rad) * r;
            float d0 = Mathf.Sqrt((x - e0x) * (x - e0x) + (y - e0y) * (y - e0y)), d1 = Mathf.Sqrt((x - e1x) * (x - e1x) + (y - e1y) * (y - e1y));
            return Mathf.Min(d0, d1) - w * 0.5f;
        }

        /// <summary>다각형 (x0, y0, x1, y1, …). 볼록 · 오목 모두</summary>
        public static float Poly(float x, float y, float[] v)
        {
            int n = v.Length / 2;
            float d = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i, i++)
            {
                float xi = v[2 * i], yi = v[2 * i + 1], xj = v[2 * j], yj = v[2 * j + 1];
                float ex = xj - xi, ey = yj - yi, wx = x - xi, wy = y - yi;
                float t = Mathf.Clamp01((wx * ex + wy * ey) / (ex * ex + ey * ey));
                float bx = wx - ex * t, by = wy - ey * t;
                d = Mathf.Min(d, bx * bx + by * by);
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
            }
            return (inside ? -1f : 1f) * Mathf.Sqrt(d);
        }

        public static float U(float a, float b) => Mathf.Min(a, b);
        public static float U(float a, float b, float c) => Mathf.Min(a, Mathf.Min(b, c));
        public static float U(float a, float b, float c, float d) => Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, d));
        public static float Sub(float a, float b) => Mathf.Max(a, -b);
        public static float And(float a, float b) => Mathf.Max(a, b);

        /// <summary>(x, y)를 원점 둘레로 -deg만큼 돌린 좌표 = deg만큼 기울어진 모양의 자기 좌표</summary>
        public static void Rot(float x, float y, float deg, out float u, out float v)
        {
            float c = Mathf.Cos(deg * Mathf.Deg2Rad), s = Mathf.Sin(deg * Mathf.Deg2Rad);
            u = x * c + y * s;
            v = -x * s + y * c;
        }
    }
}
