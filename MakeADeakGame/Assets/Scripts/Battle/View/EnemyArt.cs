using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 적 그림 · 전투 배경 (2026-12-04, AI로 뽑은 그림. 목록과 프롬프트는 Docs/Art/적_배경_AI주문서.md).
    /// Resources/Enemies/&lt;파일&gt; (투명 PNG, 그림에 맞게 잘라 둠, 왼쪽을 봄) · Resources/Backgrounds/&lt;파일&gt; (가로 3:2).
    /// 그림이 없으면 null → 적은 예전 원형 토큰, 배경은 예전 단색 그대로.
    /// 그림을 바꾸거나 더할 때: 원본을 Art/Enemies/raw · Art/Backgrounds/raw에 넣고 python Art/_tools/make_enemy_bg_art.py
    /// </summary>
    public static class EnemyArt
    {
        /// <summary>적 이름의 앞부분 → 파일 (이름 뒤의 " A" · " B"는 무시). 기믹 적 · CPU는 이름이 아니라 종류로 고름</summary>
        static readonly (string name, string file)[] ByName =
        {
            ("소형 드론", "drone_small"), ("정찰 드론", "drone_scout"), ("호위 드론", "drone_escort"), ("훈련 드론", "drone_training"),
            ("훈련용 증기 골렘", "golem_training"), ("경비 기갑병", "guard"), ("순찰 보행기", "walker"), ("압력 기사", "knight"),
            ("강철 증기룡", "dragon"), ("CPU", "cpu"), ("아멜칸토", "amelcanto"),
        };

        /// <summary>그림의 키(토큰 크기의 몇 배) · 땅에서 띄우는 높이(토큰 크기의 몇 배). 날아다니는 것은 띄우고 위아래로 둥실거림</summary>
        public struct Fit { public float Height, Lift; public bool Hover => Lift > 0f; }

        static readonly Fit Standing = new Fit { Height = 1.75f, Lift = 0f };
        static readonly Fit Flying = new Fit { Height = 1.25f, Lift = 0.5f };
        static readonly HashSet<string> Flyers = new HashSet<string> { "drone_small", "drone_scout", "drone_escort", "drone_training", "gimmick_seal" };

        /// <summary>가로로 긴 그림(증기룡)이 옆 적을 덮지 않게: 폭은 토큰 크기의 이 배수까지</summary>
        public const float MaxWidthPerSize = 2.3f;

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Texture2D> bgCache = new Dictionary<string, Texture2D>();

        /// <summary>도메인 리로드 없이 플레이에 들어가므로 (CharacterArt와 같은 이유) 플레이를 시작할 때마다 비움</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() { cache.Clear(); bgCache.Clear(); horizons = null; }

        public static string FileOf(Unit u)
        {
            if (u == null || !u.IsEnemy) return null;
            if (u.Gimmick != Gimmick.None) return "gimmick_" + u.Gimmick.ToString().ToLowerInvariant();
            if (u.Cpu != null) return "cpu";
            if (u.Rules != null) return "amelcanto";
            foreach (var (name, file) in ByName)
                if (u.Name != null && u.Name.StartsWith(name)) return file;
            return null;
        }

        public static Fit FitOf(Unit u) => Flyers.Contains(FileOf(u) ?? "") ? Flying : Standing;

        public static Sprite Of(Unit u)
        {
            string file = FileOf(u);
            if (file == null) return null;
            string path = "Enemies/" + file;
            if (cache.TryGetValue(path, out var s)) return s;
            s = Resources.Load<Sprite>(path);
            if (s == null)
            {
                var tex = Resources.Load<Texture2D>(path);
                if (tex != null) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), 100f);
            }
            cache[path] = s;
            return s;
        }

        /// <summary>
        /// 이 전투의 배경 파일. 모든 웨이브의 적을 보고 고름 (보스는 마지막 웨이브에 나오지만 배경은 처음부터 그곳):
        /// 아멜칸토 → 화실 · CPU → 지휘 중추 · 강철 증기룡 → 격납고 · 훈련장 · 2막(기믹 적이 있거나 2막 지도) · 정예 → 검문소 · 그 밖은 1막 선로
        /// </summary>
        public static string BackgroundKey(Encounter enc, RunState run)
        {
            if (enc == null) return "battle_act1";
            var all = Enumerable.Range(0, enc.WaveCount).SelectMany(w => enc.WaveUnits(w)).ToList();
            if (all.Any(u => u.Rules != null)) return "battle_final";
            if (all.Any(u => u.Cpu != null)) return "battle_act2_boss";
            if (all.Any(u => u.IsBoss)) return "battle_act1_boss";
            if (enc.Kind == "튜토리얼" || all.All(u => u.Name != null && u.Name.StartsWith("훈련"))) return "battle_training";
            if ((run?.Map != null && run.Map.Act >= 2) || all.Any(u => u.Gimmick != Gimmick.None)) return "battle_act2";
            if (enc.Kind == "정예") return "battle_act1_elite";
            return "battle_act1";
        }

        /// <summary>
        /// 배경 그림에서 아래쪽 빈 땅이 시작되는 높이 (위에서부터 0~1). 그림마다 달라서 make_enemy_bg_art.py가 재어 둔
        /// Resources/Backgrounds/horizons.txt ("이름=0.688" 줄들)를 읽음. 적혀 있지 않으면 0.7
        /// </summary>
        public static float BackgroundHorizon(string key)
        {
            if (horizons == null)
            {
                horizons = new Dictionary<string, float>();
                var txt = Resources.Load<TextAsset>("Backgrounds/horizons");
                if (txt != null)
                    foreach (var line in txt.text.Split((char)10))
                    {
                        var kv = line.Trim().Split('=');
                        if (kv.Length == 2 && float.TryParse(kv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v))
                            horizons[kv[0]] = v;
                    }
            }
            return key != null && horizons.TryGetValue(key, out float h) ? h : 0.7f;
        }

        static Dictionary<string, float> horizons;

        public static Texture2D Background(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (bgCache.TryGetValue(key, out var t)) return t;
            t = Resources.Load<Texture2D>("Backgrounds/" + key);
            if (t == null)
            {
                var s = Resources.Load<Sprite>("Backgrounds/" + key);
                if (s != null) t = s.texture;
            }
            bgCache[key] = t;
            return t;
        }
    }
}
