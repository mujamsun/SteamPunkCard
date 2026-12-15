using System.Collections.Generic;
using UnityEngine;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 캐릭터 그림 (2026-11-23). Resources/Characters/&lt;폴더&gt;/ 에서 불러옴. 그림이 없는 캐릭터는 null → 예전 원형 토큰 · 색 네모 그대로.
    /// 파일 이름 (Docs/Art/캐릭터_아트_가이드.md):
    ///   sd_idle · sd_cast_attack · sd_cast_skill · sd_hit           1024×1024, 발바닥 가운데 (512, 960)
    ///     (2026-11-27: 필살기 · 전투 불능 SD는 없음. 필살기 = 스킬 시전, 쓰러짐 = 대기를 어둡게. 공격 그림이 없으면 스킬 시전으로 대신함)
    ///   cutin_idle · cutin_cast                                     1920×1080, 화면 크기 그대로
    ///   card_&lt;카드 id&gt;                                            1400×2000 (예: card_r_tune)
    ///   icon_round · icon_square                                    256×256
    ///   icon_leader                                                 256×256 원 (필살기 카드 원화의 머리. 리더 스킬 버튼에 들어감, 2026-12-03)
    ///   icon_strip                                                  512×128 (체력바 옆 눈~코 띠. 없으면 icon_square에서 잘라 씀, 2026-11-29)
    ///   lobby_bust                                                  투명 배경 허리 위 그림 (로비, 2026-12-15. 없으면 profile 위쪽 절반을 잘라 씀)
    /// </summary>
    public static class CharacterArt
    {
        /// <summary>캐릭터 id → Resources 폴더. 그림이 생긴 캐릭터만 넣음</summary>
        static readonly Dictionary<string, string> Folders = new Dictionary<string, string>
        {
            { CardLibrary.Rose, "Rosetta" },
            { CardLibrary.Mari, "Marien" },   // 2026-11-28: 이펙트 그림(fx_*). 2026-11-30 ~ 12-01: 컷인 대기 · 시전, 소개 원화, 얼굴 아이콘, SD 대기 · 스킬 · 피격, 카드 원화 5장 전부. 공격 SD는 없음 (피해 카드가 없어서 스킬 시전 그림으로 대신함)
            { CardLibrary.Cols, "Colstin" },  // 2026-11-28: 이펙트 그림(fx_*)만 있음 (마리엔과 같음)
            { CardLibrary.Cast, "Castil" },   // 2026-11-28: 이펙트 그림(fx_*)만 있음 (마리엔과 같음)
        };

        /// <summary>SD 그림 1024 캔버스에서 발바닥 기준점과 캐릭터 키 (머리~발)</summary>
        public const float SdCanvas = 1024f, SdFeetY = 64f, SdBodyHeight = 440f;

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        /// <summary>
        /// 2026-12-01: 캐시는 그림이 없을 때의 null도 기억함. 이 프로젝트는 도메인 리로드 없이 플레이에 들어가서
        /// (Enter Play Mode Options: DisableDomainReload) static 캐시가 플레이 사이에 남음 →
        /// 그림 파일을 새로 넣어도 스크립트를 다시 컴파일하기 전까지 안 보였음 (마리엔 카드 원화 3장). 플레이를 시작할 때마다 비움
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => cache.Clear();

        public static bool Has(string charId) => charId != null && Folders.ContainsKey(charId);

        public static Sprite Sd(string charId, string pose) => Load(charId, "sd_" + pose);
        /// <summary>SD 그림과 같은 캔버스의 흐린 흰 윤곽 (sd_*_glow, 없으면 null). 2026-11-29 카스틸 포신 예열</summary>
        public static Sprite SdGlow(string charId, Sprite sd) => sd == null ? null : Load(charId, sd.name + "_glow");
        public static Sprite Cutin(string charId, bool cast) => Load(charId, cast ? "cutin_cast" : "cutin_idle");
        public static Sprite Card(CardDef def) => def == null ? null : Load(def.Owner, "card_" + def.Id);
        public static Sprite IconRound(string charId) => Load(charId, "icon_round");
        public static Sprite IconSquare(string charId) => Load(charId, "icon_square");
        /// <summary>
        /// 리더 스킬 버튼에 넣는 머리 (2026-12-03): 필살기 카드 원화에서 머리만 원으로 자른 256×256 그림 icon_leader
        /// (Art/_tools/make_leader_icons.py가 만듦). 없으면 null → 버튼은 예전 그대로 캐릭터 색 원
        /// </summary>
        public static Sprite IconLeader(string charId) => Load(charId, "icon_leader");
        /// <summary>소개 원화 (투명 배경, 그림에 맞게 잘라 둔 세로 그림)</summary>
        public static Sprite Profile(string charId) => Load(charId, "profile");

        /// <summary>로비 상반신 그림이 없을 때 소개 원화에서 잘라 쓰는 위쪽 비율 (머리 ~ 허리)</summary>
        public const float BustFraction = 0.5f;

        /// <summary>
        /// 로비에 크게 놓는 상반신 (2026-12-15 사용자 요청: 로비에서는 캐릭터 상반신만).
        /// lobby_bust(투명 배경, 허리 위, 그림 전체를 씀)가 있으면 그것, 없으면 소개 원화(profile)의 위쪽 BustFraction만 잘라 씀.
        /// uv = 텍스처에서 쓸 부분 (RawImage.uvRect), aspect = 폭 / 높이. 둘 다 없으면 false
        /// </summary>
        public static bool Bust(string charId, out Texture texture, out Rect uv, out float aspect)
        {
            var s = Load(charId, "lobby_bust");
            float frac = 1f;
            if (s == null) { s = Profile(charId); frac = BustFraction; }
            texture = s != null ? s.texture : null;
            if (texture == null) { uv = default; aspect = 1f; return false; }
            var tr = s.textureRect;
            float tw = texture.width, th = texture.height, h = tr.height * frac;
            uv = new Rect(tr.x / tw, (tr.yMax - h) / th, tr.width / tw, h / th);
            aspect = tr.width / h;
            return true;
        }

        /// <summary>
        /// SD 그림에서 실제로 그려진 맨 위(모자 · 머리카락 끝)의 높이, 캔버스 아래에서부터 0~1.
        /// 그림마다 키 440px 기준보다 머리 장식이 더 올라가 있어서 이름을 그 위에 띄우려고 씀.
        /// 스프라이트의 Tight 외곽선 꼭짓점으로 계산 (텍스처를 읽을 수 없어도 됨). 못 구하면 기준 키로
        /// </summary>
        public static float SdTopFraction(Sprite s)
        {
            float fallback = (SdFeetY + SdBodyHeight) / SdCanvas;
            if (s == null) return fallback;
            var verts = s.vertices;
            if (verts == null || verts.Length == 0) return fallback;
            float maxY = float.MinValue;
            foreach (var v in verts) maxY = Mathf.Max(maxY, v.y);
            float h = s.rect.height;
            if (h <= 0f) return fallback;
            float topPx = maxY * s.pixelsPerUnit + s.pivot.y; // 꼭짓점은 pivot 기준 단위
            float frac = topPx / h;
            // 외곽선이 캔버스 전체(FullRect)면 쓸모가 없으니 기준 키로
            return frac >= 0.99f || frac <= fallback * 0.5f ? fallback : frac;
        }

        /// <summary>
        /// 동그란 얼굴 (2026-11-26): 캐릭터 색 원 안에 icon_round, 그림이 없으면 이름 첫 글자. 크기만 정해서 돌려주니 위치는 부르는 쪽에서 UIKit.Place로
        /// </summary>
        public static RectTransform Portrait(Transform parent, CharacterDef ch, float size)
        {
            var c = UIKit.Img("Portrait", parent, UIKit.Circle, UIKit.Hex(ch.Rgb, 0.9f));
            c.raycastTarget = false;
            c.rectTransform.sizeDelta = new Vector2(size, size);
            var face = IconRound(ch.Id);
            if (face != null)
            {
                var pic = UIKit.Img("Face", c.transform, face, Color.white);
                pic.raycastTarget = false;
                UIKit.Stretch(pic.rectTransform, Mathf.Max(2f, size * 0.04f));
            }
            else
            {
                var init = UIKit.Label("Initial", c.transform, ch.Name.Substring(0, 1), Mathf.RoundToInt(size * 0.5f), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Stretch(init.rectTransform);
            }
            return c.rectTransform;
        }

        /// <summary>icon_square에서 체력바 얼굴 띠로 잘라 쓰는 가로 띠 (아래에서부터 비율, 높이 = 폭의 1/4). 로제타 사각 아이콘의 눈~코 높이에 맞춤</summary>
        public const float StripFromSquareY = 0.34f, StripFromSquareH = 0.25f;

        /// <summary>
        /// 체력바 얼굴 띠 (2026-11-29, 아트 가이드 "체력바 얼굴 띠 512×128"). icon_strip이 있으면 그것, 없으면 icon_square의 눈~코 부분을 잘라 씀.
        /// 둘 다 없으면 null (부르는 쪽은 띠를 그리지 않음). 위치는 부르는 쪽에서 UIKit.Place로
        /// </summary>
        public static RectTransform FaceStrip(Transform parent, string charId, Vector2 size)
        {
            var strip = Load(charId, "icon_strip");
            if (strip != null)
            {
                var img = UIKit.Img("FaceStrip", parent, strip, Color.white);
                img.raycastTarget = false;
                img.rectTransform.sizeDelta = size;
                return img.rectTransform;
            }
            var square = IconSquare(charId);
            if (square == null || square.texture == null) return null;
            var go = new GameObject("FaceStrip", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var raw = go.AddComponent<UnityEngine.UI.RawImage>();
            raw.texture = square.texture;
            raw.raycastTarget = false;
            var tr = square.textureRect;
            float tw = square.texture.width, th = square.texture.height;
            raw.uvRect = new Rect(tr.x / tw, (tr.y + tr.height * StripFromSquareY) / th, tr.width / tw, tr.height * StripFromSquareH / th);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>카드 이펙트용 낱장 그림 fx_&lt;이름&gt; (투명 PNG, 가운데 기준)</summary>
        public static Sprite Fx(string charId, string name) => Load(charId, "fx_" + name);

        static Sprite Load(string charId, string file)
        {
            if (!Has(charId)) return null;
            string path = "Characters/" + Folders[charId] + "/" + file;
            if (cache.TryGetValue(path, out var s)) return s;
            s = Resources.Load<Sprite>(path);
            if (s == null)
            {
                // 스프라이트로 가져오기 전이면 텍스처로라도 (CharacterArtImporter가 고치기 전 첫 실행 대비)
                var tex = Resources.Load<Texture2D>(path);
                if (tex != null) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            cache[path] = s;
            return s;
        }
    }
}
