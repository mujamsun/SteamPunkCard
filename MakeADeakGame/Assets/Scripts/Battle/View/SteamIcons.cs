using System.Collections.Generic;
using UnityEngine;

namespace SteamPunkCard.Battle.View
{
    /// <summary>새긴 그림 (아이콘) 종류</summary>
    public enum Glyph
    {
        // 여정 지도 칸
        Swords, Crest, Crown, Question, Tools, Scales,
        // 전투 HUD
        Pause, WindKey, Bin, Cards, Hourglass, Bolt, Snow, Drop, Crack, Shield, Cross, Strike,
        // 메뉴
        Back, Close, Cog, Book, Group, Compass, Play, Check, Lock, Star, Flag,
    }

    /// <summary>
    /// 고풍 아이콘 세트 (2026-12-09 사용자 요청: 노드 등의 아이콘을 고풍스럽게 다시). 전부 코드로 그린 흰 실루엣 (128px) → 쓰는 쪽에서 틴트.
    /// 문장(紋章) · 공구 · 저울 · 모래시계 · 태엽 열쇠처럼 빅토리아 시대 물건으로 통일. 메달 위에 얹을 때는 SteamKit.Medallion이 음각 그림자를 붙임.
    /// 좌표는 가운데가 (0, 0), 가장자리가 ±1, y는 위쪽이 +
    /// </summary>
    public static class SteamIcons
    {
        static readonly Dictionary<int, Sprite> cache = new Dictionary<int, Sprite>();
        const int Size = 128;

        // ───────── 로컬 AI로 만든 아이콘 (2026-12-18, Z-Image Turbo · 사용자가 후보에서 고름) ─────────
        // Resources/Icons/icon_<이름>.png = 흰 실루엣 512px (투명 배경) → 쓰는 쪽에서 틴트. 없으면 null (그 자리는 글자 그대로)
        /// <summary>체력 · 최대 체력 (황동 심장)</summary>
        public static Sprite Hp => Art("hp");
        /// <summary>웨이브 (셰브런 세 줄)</summary>
        public static Sprite Wave => Art("wave");
        /// <summary>소멸 (증기로 흩어지는 카드)</summary>
        public static Sprite Exhaust => Art("exhaust");
        /// <summary>장비 (고글)</summary>
        public static Sprite Equip => Art("equip");
        /// <summary>숙련도 (월계수 별)</summary>
        public static Sprite Mastery => Art("mastery");

        static readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();

        static Sprite Art(string name)
        {
            if (art.TryGetValue(name, out var s) && s != null) return s;
            string path = "Icons/icon_" + name;
            s = Resources.Load<Sprite>(path);
            if (s == null)
            {
                var tex = Resources.Load<Texture2D>(path); // 스프라이트로 가져오기 전이어도 텍스처로
                if (tex != null) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            art[name] = s;
            return s;
        }

        public static Sprite Get(Glyph g)
        {
            if (cache.TryGetValue((int)g, out var s) && s != null) return s;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[Size * Size];
            float R = Size * 0.5f;
            for (int iy = 0; iy < Size; iy++)
                for (int ix = 0; ix < Size; ix++)
                {
                    float x = (ix + 0.5f - R) / R, y = (iy + 0.5f - R) / R;
                    float d = Draw(g, x * 1.06f, y * 1.06f) / 1.06f; // 가장자리에 6% 여백
                    float a = Mathf.Clamp01(0.5f - d * R);
                    px[iy * Size + ix] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f));
            cache[(int)g] = s;
            return s;
        }

        // ───────── 다각형 ─────────
        static readonly float[] Blade = { 1.02f, 0f, 0.80f, 0.085f, -0.18f, 0.085f, -0.18f, -0.085f, 0.80f, -0.085f };
        static readonly float[] ShieldPts = { -0.70f, 0.84f, 0.70f, 0.84f, 0.70f, 0.20f, 0.62f, -0.16f, 0.45f, -0.48f, 0.24f, -0.72f, 0f, -0.92f, -0.24f, -0.72f, -0.45f, -0.48f, -0.62f, -0.16f, -0.70f, 0.20f };
        static readonly float[] CrownBody = { -0.62f, -0.42f, -0.74f, 0.34f, -0.36f, -0.02f, 0f, 0.60f, 0.36f, -0.02f, 0.74f, 0.34f, 0.62f, -0.42f };
        static readonly float[] BinBody = { -0.48f, 0.30f, 0.48f, 0.30f, 0.36f, -0.80f, -0.36f, -0.80f };
        static readonly float[] GlassShape = { -0.42f, 0.66f, 0.42f, 0.66f, 0.06f, 0f, 0.42f, -0.66f, -0.42f, -0.66f, -0.06f, 0f };
        static readonly float[] SandLow = { -0.27f, -0.58f, 0.27f, -0.58f, 0f, -0.24f };
        static readonly float[] SandHigh = { -0.21f, 0.44f, 0.21f, 0.44f, 0f, 0.14f };
        static readonly float[] BoltShape = { 0.12f, 0.94f, -0.52f, -0.06f, -0.08f, -0.06f, -0.26f, -0.94f, 0.52f, 0.18f, 0.06f, 0.18f, 0.42f, 0.94f };
        static readonly float[] DropTip = { 0f, 0.92f, 0.40f, -0.10f, -0.40f, -0.10f };
        static readonly float[] PlayTri = { -0.42f, 0.70f, 0.74f, 0f, -0.42f, -0.70f };
        static readonly float[] StarPts = MakeStar(5, 0.92f, 0.38f);
        static readonly float[] PageL = { -0.07f, 0.50f, -0.84f, 0.62f, -0.84f, -0.50f, -0.07f, -0.64f };
        static readonly float[] PageR = { 0.07f, 0.50f, 0.84f, 0.62f, 0.84f, -0.50f, 0.07f, -0.64f };
        static readonly float[] NeedleN = { 0f, 0.66f, 0.16f, 0f, -0.16f, 0f };
        static readonly float[] NeedleS = { 0f, -0.66f, 0.16f, 0f, -0.16f, 0f };
        static readonly float[] Pennant = { -0.38f, 0.86f, 0.70f, 0.52f, -0.38f, 0.16f };
        static readonly float[] HammerHead = { 0.36f, 0.36f, 0.76f, 0.30f, 0.76f, -0.30f, 0.36f, -0.36f };
        static readonly float[] ArrowHead = { 0.90f, 0.90f, 0.30f, 0.78f, 0.78f, 0.30f };

        /// <summary>
        /// 세트에 없는 아이콘을 화면 쪽에서 직접 그림 (같은 방식의 흰 실루엣 128px, key마다 한 번만 그려 캐시).
        /// draw = 거리 함수 (단위 좌표 ±1, y 위쪽 +, 안쪽이 음수). Sd의 도형을 조합해서 씀
        /// </summary>
        internal static Sprite Custom(string key, Sd.Fn draw)
        {
            if (custom.TryGetValue(key, out var s) && s != null) return s;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[Size * Size];
            float R = Size * 0.5f;
            for (int iy = 0; iy < Size; iy++)
                for (int ix = 0; ix < Size; ix++)
                {
                    float d = draw((ix + 0.5f - R) / R * 1.06f, (iy + 0.5f - R) / R * 1.06f) / 1.06f;
                    px[iy * Size + ix] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f - d * R) * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f));
            custom[key] = s;
            return s;
        }
        static readonly Dictionary<string, Sprite> custom = new Dictionary<string, Sprite>();

        static float[] MakeStar(int points, float outer, float inner)
        {
            var v = new float[points * 4];
            for (int i = 0; i < points * 2; i++)
            {
                float a = (90f + i * 180f / points) * Mathf.Deg2Rad, r = i % 2 == 0 ? outer : inner;
                v[i * 2] = Mathf.Cos(a) * r;
                v[i * 2 + 1] = Mathf.Sin(a) * r;
            }
            return v;
        }

        /// <summary>칼 한 자루: deg 방향으로 누운 칼 (칼끝이 그 방향)</summary>
        static float Sword(float x, float y, float deg)
        {
            Sd.Rot(x, y, deg, out float u, out float v);
            float blade = Sd.Poly(u, v, Blade);
            float guard = Sd.RBox(u, v, -0.24f, 0f, 0.055f, 0.27f, 0.05f);
            float grip = Sd.Box(u, v, -0.50f, 0f, 0.22f, 0.055f);
            float pommel = Sd.Circle(u, v, -0.79f, 0f, 0.105f);
            return Sd.U(blade, guard, grip, pommel);
        }

        static float Draw(Glyph g, float x, float y)
        {
            float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
            switch (g)
            {
                case Glyph.Swords: // 엇갈린 두 자루 칼
                    return Sd.U(Sword(x, y, 45f), Sword(x, y, 135f));

                case Glyph.Crest: // 방패 문장 + 갈매기 두 줄 (정예)
                {
                    float sh = Sd.Poly(x, y, ShieldPts);
                    float band = Mathf.Abs(sh + 0.075f) - 0.075f;
                    float c1 = Sd.U(Sd.Seg(x, y, -0.34f, 0.44f, 0f, 0.16f, 0.075f), Sd.Seg(x, y, 0.34f, 0.44f, 0f, 0.16f, 0.075f));
                    float c2 = Sd.U(Sd.Seg(x, y, -0.30f, 0.06f, 0f, -0.22f, 0.075f), Sd.Seg(x, y, 0.30f, 0.06f, 0f, -0.22f, 0.075f));
                    return Sd.U(band, c1, c2);
                }

                case Glyph.Crown: // 세 봉우리 왕관 + 구슬 + 보석 구멍
                {
                    float body = Sd.Poly(x, y, CrownBody);
                    float baseBand = Sd.RBox(x, y, 0f, -0.62f, 0.66f, 0.11f, 0.04f);
                    float orbs = Sd.U(Sd.Circle(x, y, -0.74f, 0.42f, 0.11f), Sd.Circle(x, y, 0f, 0.70f, 0.12f), Sd.Circle(x, y, 0.74f, 0.42f, 0.11f));
                    float jewels = Sd.U(Sd.Circle(x, y, 0f, -0.16f, 0.10f), (Mathf.Abs(x - 0.36f) + Mathf.Abs(y + 0.24f)) * 0.7071f - 0.06f, (Mathf.Abs(x + 0.36f) + Mathf.Abs(y + 0.24f)) * 0.7071f - 0.06f);
                    return Sd.U(Sd.Sub(body, jewels), baseBand, orbs);
                }

                case Glyph.Question: // 장식 물음표 + 마름모 점 (이벤트)
                {
                    float hook = Sd.Arc(x, y, 0f, 0.36f, 0.36f, 0.19f, -55f, 185f);
                    float stem = Sd.U(Sd.Seg(x, y, 0.206f, 0.065f, 0f, -0.14f, 0.095f), Sd.Seg(x, y, 0f, -0.14f, 0f, -0.30f, 0.095f));
                    float dot = (ax + Mathf.Abs(y + 0.70f)) * 0.7071f - 0.115f;
                    return Sd.U(hook, stem, dot);
                }

                case Glyph.Tools: // 엇갈린 렌치와 망치 (정비소)
                {
                    Sd.Rot(x, y, 45f, out float u, out float v);
                    float handle = Sd.Box(u, v, -0.08f, 0f, 0.62f, 0.08f);
                    float head = Sd.Sub(Sd.Circle(u, v, 0.66f, 0f, 0.27f), Sd.Box(u, v, 0.86f, 0f, 0.24f, 0.11f));
                    float tail = Sd.Sub(Sd.Circle(u, v, -0.74f, 0f, 0.17f), Sd.Circle(u, v, -0.74f, 0f, 0.07f));
                    float wrench = Sd.U(handle, head, tail);
                    Sd.Rot(x, y, 135f, out float p, out float q);
                    float shaft = Sd.Box(p, q, -0.16f, 0f, 0.66f, 0.065f);
                    float hammer = Sd.U(shaft, Sd.Poly(p, q, HammerHead));
                    // 렌치가 위에: 겹치는 곳은 망치를 조금 파내서 두 도구가 구분되게
                    return Sd.U(wrench, Sd.Sub(hammer, wrench - 0.06f));
                }

                case Glyph.Scales: // 천칭 (상점)
                {
                    float post = Sd.Box(x, y, 0f, -0.08f, 0.05f, 0.58f);
                    float foot = Sd.U(Sd.RBox(x, y, 0f, -0.78f, 0.38f, 0.08f, 0.04f), Sd.Box(x, y, 0f, -0.64f, 0.20f, 0.06f));
                    float beam = Sd.Seg(x, y, -0.62f, 0.52f, 0.62f, 0.52f, 0.055f);
                    float top = Sd.Circle(x, y, 0f, 0.62f, 0.12f);
                    float sx = ax; // 좌우 대칭
                    float cords = Sd.U(Sd.Seg(sx, y, 0.62f, 0.52f, 0.82f, 0.00f, 0.028f), Sd.Seg(sx, y, 0.62f, 0.52f, 0.42f, 0.00f, 0.028f));
                    float pan = Sd.And(Sd.Circle(sx, y * 1.5f, 0.62f, 0.0f, 0.27f) / 1.5f, y);
                    return Sd.U(Sd.U(post, foot, beam, top), cords, pan);
                }

                case Glyph.Pause: // 머리 · 받침이 있는 두 기둥
                {
                    float pillar = Sd.Box(ax, y, 0.32f, 0f, 0.13f, 0.56f);
                    float caps = Sd.U(Sd.RBox(ax, y, 0.32f, 0.66f, 0.22f, 0.075f, 0.03f), Sd.RBox(ax, y, 0.32f, -0.66f, 0.22f, 0.075f, 0.03f));
                    return Sd.U(pillar, caps);
                }

                case Glyph.WindKey: // 태엽 열쇠 (오토)
                {
                    float shaft = Sd.Box(x, y, 0f, -0.36f, 0.075f, 0.50f);
                    float bits = Sd.U(Sd.Box(x, y, 0.19f, -0.76f, 0.15f, 0.085f), Sd.Box(x, y, 0.15f, -0.50f, 0.11f, 0.07f));
                    float bow = Sd.U(Sd.Ring(x, y, -0.34f, 0.46f, 0.27f, 0.15f), Sd.Ring(x, y, 0.34f, 0.46f, 0.27f, 0.15f), Sd.Circle(x, y, 0f, 0.46f, 0.14f));
                    float collar = Sd.Box(x, y, 0f, 0.14f, 0.15f, 0.055f);
                    return Sd.U(shaft, bits, bow, collar);
                }

                case Glyph.Bin: // 뚜껑 달린 통 (버리기)
                {
                    float body = Sd.Poly(x, y, BinBody);
                    float slots = Sd.U(Sd.Seg(x, y, 0f, 0.10f, 0f, -0.60f, 0.045f), Sd.Seg(x, y, -0.23f, 0.10f, -0.19f, -0.60f, 0.045f), Sd.Seg(x, y, 0.23f, 0.10f, 0.19f, -0.60f, 0.045f));
                    float lid = Sd.RBox(x, y, 0f, 0.46f, 0.60f, 0.075f, 0.03f);
                    float knob = Sd.Arc(x, y, 0f, 0.54f, 0.18f, 0.09f, 0f, 180f);
                    return Sd.U(Sd.Sub(body, slots), lid, knob);
                }

                case Glyph.Cards: // 겹친 카드 두 장 (덱)
                {
                    Sd.Rot(x + 0.14f, y - 0.04f, 14f, out float u, out float v);
                    float back = Sd.RBox(u, v, 0f, 0f, 0.42f, 0.62f, 0.08f);
                    Sd.Rot(x - 0.12f, y + 0.02f, -8f, out float p, out float q);
                    float front = Sd.RBox(p, q, 0f, 0f, 0.42f, 0.62f, 0.08f);
                    float pip = (Mathf.Abs(p) + Mathf.Abs(q)) * 0.7071f - 0.15f;
                    return Sd.U(Sd.Sub(front, pip), Sd.Sub(back, front - 0.07f));
                }

                case Glyph.Hourglass: // 모래시계 (쿨타임 · 드로우)
                {
                    float caps = Sd.RBox(x, ay, 0f, 0.76f, 0.54f, 0.075f, 0.03f);
                    float glass = Sd.Poly(x, y, GlassShape);
                    float shell = Mathf.Abs(glass + 0.045f) - 0.045f;
                    float sand = Sd.U(Sd.Poly(x, y, SandLow), Sd.Poly(x, y, SandHigh), Sd.Seg(x, y, 0f, 0.10f, 0f, -0.30f, 0.02f));
                    float posts = Sd.Box(ax, y, 0.49f, 0f, 0.035f, 0.70f);
                    return Sd.U(caps, shell, sand, posts);
                }

                case Glyph.Bolt: return Sd.Poly(x, y, BoltShape); // 번개 (감전)

                case Glyph.Snow: // 눈 결정 (동결)
                {
                    float d = Sd.Circle(x, y, 0f, 0f, 0.13f);
                    for (int i = 0; i < 6; i++)
                    {
                        Sd.Rot(x, y, i * 60f + 30f, out float u, out float v);
                        float av = Mathf.Abs(v);
                        d = Sd.U(d, Sd.Seg(u, v, 0f, 0f, 0.90f, 0f, 0.06f), Sd.Seg(u, av, 0.50f, 0f, 0.74f, 0.24f, 0.05f));
                    }
                    return d;
                }

                case Glyph.Drop: // 방울 (부식)
                {
                    float body = Sd.U(Sd.Circle(x, y, 0f, -0.34f, 0.47f), Sd.Poly(x, y, DropTip));
                    float shine = Sd.Arc(x, y, 0f, -0.34f, 0.29f, 0.085f, 195f, 265f);
                    return Sd.Sub(body, shine);
                }

                case Glyph.Crack: // 금이 간 철판 (균열): 팔각 판을 지그재그 금이 가로지름
                {
                    float plate = Mathf.Max(Mathf.Max(ax, ay), (ax + ay) * 0.7071f) - 0.86f;
                    float main = Sd.U(Sd.Seg(x, y, 0.10f, 1.0f, -0.20f, 0.42f, 0.06f), Sd.Seg(x, y, -0.20f, 0.42f, 0.16f, 0.12f, 0.06f),
                        Sd.Seg(x, y, 0.16f, 0.12f, -0.14f, -0.36f, 0.06f), Sd.Seg(x, y, -0.14f, -0.36f, 0.08f, -1.0f, 0.06f));
                    float twigs = Sd.U(Sd.Seg(x, y, 0.16f, 0.12f, 0.58f, 0.26f, 0.04f), Sd.Seg(x, y, -0.14f, -0.36f, -0.56f, -0.30f, 0.04f));
                    return Sd.Sub(plate, Sd.U(main, twigs));
                }

                case Glyph.Shield: // 방패 (보호막)
                {
                    float sh = Sd.Poly(x, y, ShieldPts);
                    float band = Mathf.Abs(sh + 0.075f) - 0.075f;
                    float boss = Sd.Circle(x, y, 0f, 0.10f, 0.20f);
                    float rib = Sd.Box(x, y, 0f, 0.0f, 0.045f, 0.74f);
                    return Sd.U(band, boss, Sd.And(rib, sh));
                }

                case Glyph.Cross: // 구급 십자 (회복)
                    return Sd.U(Sd.RBox(x, y, 0f, 0f, 0.25f, 0.76f, 0.06f), Sd.RBox(x, y, 0f, 0f, 0.76f, 0.25f, 0.06f));

                case Glyph.Strike: // 치솟는 화살 (적의 공격 예고)
                    return Sd.U(Sd.Seg(x, y, -0.66f, -0.66f, 0.56f, 0.56f, 0.10f), Sd.Poly(x, y, ArrowHead), Sd.Seg(x, y, -0.80f, -0.30f, -0.30f, -0.80f, 0.07f));

                case Glyph.Back: // ‹
                    return Sd.U(Sd.Seg(x, y, 0.28f, 0.66f, -0.36f, 0f, 0.11f), Sd.Seg(x, y, -0.36f, 0f, 0.28f, -0.66f, 0.11f));

                case Glyph.Close: // ×
                    return Sd.U(Sd.Seg(x, y, -0.58f, 0.58f, 0.58f, -0.58f, 0.11f), Sd.Seg(x, y, -0.58f, -0.58f, 0.58f, 0.58f, 0.11f));

                case Glyph.Cog: // 톱니바퀴 (설정 · 화폐 "톱니")
                {
                    float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
                    float outer = 0.70f + 0.22f * Mathf.Clamp01(Mathf.Cos(a * 8f) * 2.4f + 0.5f);
                    return Sd.U(Mathf.Max(r - outer, 0.44f - r), Sd.Sub(Sd.Circle(x, y, 0f, 0f, 0.26f), Sd.Circle(x, y, 0f, 0f, 0.11f)));
                }

                case Glyph.Book: // 펼친 책 (도감)
                {
                    float pages = Sd.U(Sd.Poly(x, y, PageL), Sd.Poly(x, y, PageR));
                    float lines = Sd.U(Sd.Seg(ax, y, 0.24f, 0.26f, 0.66f, 0.32f, 0.035f), Sd.Seg(ax, y, 0.24f, 0.02f, 0.66f, 0.08f, 0.035f), Sd.Seg(ax, y, 0.24f, -0.22f, 0.66f, -0.16f, 0.035f));
                    float spine = Sd.Seg(x, y, 0f, 0.44f, 0f, -0.76f, 0.035f);
                    return Sd.U(Sd.Sub(pages, lines), spine);
                }

                case Glyph.Group: // 두 사람 (파티)
                {
                    float a1 = Sd.U(Sd.Circle(x, y, -0.26f, 0.34f, 0.24f), Sd.And(Sd.Circle(x, y, -0.26f, -0.62f, 0.50f), -0.66f - y));
                    float b1 = Sd.U(Sd.Circle(x, y, 0.40f, 0.22f, 0.19f), Sd.And(Sd.Circle(x, y, 0.40f, -0.62f, 0.40f), -0.66f - y));
                    return Sd.U(a1, Sd.Sub(b1, a1 - 0.07f));
                }

                case Glyph.Compass: // 나침반 (여정)
                {
                    float ring = Sd.Ring(x, y, 0f, 0f, 0.84f, 0.11f);
                    float needles = Sd.U(Sd.Poly(x, y, NeedleN), Mathf.Abs(Sd.Poly(x, y, NeedleS) + 0.035f) - 0.035f);
                    float ticks = Sd.Box(ax, y, 0.60f, 0f, 0.08f, 0.035f);
                    return Sd.U(ring, needles, ticks);
                }

                case Glyph.Play: return Sd.Poly(x, y, PlayTri);

                case Glyph.Check:
                    return Sd.U(Sd.Seg(x, y, -0.62f, -0.02f, -0.18f, -0.48f, 0.12f), Sd.Seg(x, y, -0.18f, -0.48f, 0.66f, 0.50f, 0.12f));

                case Glyph.Lock: // 자물쇠
                {
                    float body = Sd.RBox(x, y, 0f, -0.30f, 0.54f, 0.44f, 0.08f);
                    float shackle = Sd.U(Sd.Arc(x, y, 0f, 0.30f, 0.32f, 0.14f, 0f, 180f), Sd.Box(ax, y, 0.32f, 0.22f, 0.07f, 0.10f));
                    float hole = Sd.U(Sd.Circle(x, y, 0f, -0.22f, 0.11f), Sd.Box(x, y, 0f, -0.42f, 0.045f, 0.14f));
                    return Sd.U(Sd.Sub(body, hole), shackle);
                }

                case Glyph.Star: return Sd.Poly(x, y, StarPts);

                case Glyph.Flag: // 깃대와 삼각기 (출발)
                {
                    float pole = Sd.Box(x, y, -0.44f, -0.02f, 0.055f, 0.90f);
                    float foot = Sd.RBox(x, y, -0.44f, -0.86f, 0.30f, 0.07f, 0.03f);
                    float knob = Sd.Circle(x, y, -0.44f, 0.90f, 0.09f);
                    return Sd.U(pole, foot, knob, Sd.Poly(x, y, Pennant));
                }

                default: return Sd.Circle(x, y, 0f, 0f, 0.5f);
            }
        }
    }
}
