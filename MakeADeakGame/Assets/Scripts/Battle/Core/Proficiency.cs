using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>전투원 한 명의 숙련도 (누적 경험치)</summary>
    [Serializable]
    public class CharProficiency
    {
        public string charId;
        public long exp;
    }

    /// <summary>숙련도 저장 데이터 (ProficiencyStore가 PlayerPrefs에 JSON으로). 조율사 숙련도는 나중 작업에서 여기에 더함</summary>
    [Serializable]
    public class ProficiencyBook
    {
        public List<CharProficiency> chars = new List<CharProficiency>();

        public long ExpOf(string charId)
        {
            var c = chars.Find(x => x.charId == charId);
            return c != null ? c.exp : 0;
        }

        public void AddExp(string charId, long amount)
        {
            if (string.IsNullOrEmpty(charId) || amount <= 0) return;
            var c = chars.Find(x => x.charId == charId);
            if (c == null) chars.Add(c = new CharProficiency { charId = charId });
            c.exp = c.exp > long.MaxValue - amount ? long.MaxValue : c.exp + amount;
        }
    }

    /// <summary>숙련도를 한 번 받은 결과 (화면 표시용)</summary>
    public class ProficiencyGain
    {
        public string CharId;
        public long Amount;
        public int LevelBefore, LevelAfter;
    }

    /// <summary>
    /// 숙련도 · 단계 (2026-12-09). 공통 규칙은 Docs/숙련도_강화수칙.md, 로제타 수치는 RosettaProf.
    /// - 0단계부터 시작, 최대 30단계. 5단계 = 지금 게임 수치 (기준점).
    /// - 성장 폭: 1~4단계 S · 6~19단계 S/2 · 21~24단계 S/4 · 26~29단계 S/8. 5의 배수는 이정표 (숫자 성장 없음).
    /// - 획득 경로는 Grant 한 곳, 실효 단계는 EffectiveLevel 한 곳 (조율사 숙련도는 이 두 함수에 끼워 넣음).
    /// UnityEngine에 의존하지 않음 (콘솔 시뮬레이션에서도 씀)
    /// </summary>
    public static class Proficiency
    {
        public const int MinLevel = 0, MaxLevel = 30;
        /// <summary>지금 게임 수치에 해당하는 단계. 숙련도를 모르는 곳(시뮬레이션 · 렌탈덱 · 튜토리얼)은 이 단계로 싸움</summary>
        public const int BaseLevel = 5;

        // ───────── 단계별 필요 숙련도 (누적) ─────────
        /// <summary>LevelExp[n] = n단계가 되는 데 필요한 누적 숙련도. 획득량(여정 완주 170만 × 난이도, 도전 스테이지 × 100만)에 맞춰 30단계는 넉넉하게</summary>
        public static readonly long[] LevelExp =
        {
            0,                                                          // 0
            10, 30, 80, 180, 300,                                       // 1~5 (튜토리얼 4개 = 400이면 5단계)
            600, 1_200, 2_500, 5_000, 10_000,                           // 6~10
            20_000, 40_000, 70_000, 120_000, 200_000,                   // 11~15
            350_000, 600_000, 1_000_000, 1_700_000, 3_000_000,          // 16~20
            5_000_000, 8_000_000, 12_000_000, 18_000_000, 25_000_000,   // 21~25
            40_000_000, 65_000_000, 100_000_000, 170_000_000, 300_000_000, // 26~30
        };

        public static int LevelForExp(long exp)
        {
            int lv = 0;
            while (lv < MaxLevel && exp >= LevelExp[lv + 1]) lv++;
            return lv;
        }

        public static int Clamp(int level) => Math.Max(MinLevel, Math.Min(MaxLevel, level));

        /// <summary>
        /// 실효 단계: 전투에 쓰는 단계. 지금은 그 전투원 숙련도의 단계 그대로.
        /// (조율사 숙련도 작업에서: 조율사 단계보다 낮으면 조율사 단계로)
        /// </summary>
        public static int EffectiveLevel(ProficiencyBook book, string charId) => LevelForExp(book?.ExpOf(charId) ?? 0);

        /// <summary>
        /// 숙련도 지급은 모두 여기로. charIds 각자에게 amount씩.
        /// (조율사 숙련도 작업에서: 조율사가 1/2(올림)을 받고, 조율사보다 낮은 전투원은 5배로)
        /// </summary>
        public static List<ProficiencyGain> Grant(ProficiencyBook book, IEnumerable<string> charIds, long amount)
        {
            var gains = new List<ProficiencyGain>();
            if (book == null || charIds == null || amount <= 0) return gains;
            foreach (var id in charIds.Where(i => !string.IsNullOrEmpty(i)).Distinct())
            {
                int before = EffectiveLevel(book, id);
                book.AddExp(id, amount);
                gains.Add(new ProficiencyGain { CharId = id, Amount = amount, LevelBefore = before, LevelAfter = EffectiveLevel(book, id) });
            }
            return gains;
        }

        // ───────── 성장 곡선 ─────────
        /// <summary>이정표 단계 (5의 배수, 0 제외)</summary>
        public static bool IsMilestone(int level) => level > 0 && level % 5 == 0;

        /// <summary>5단계 뒤 한 칸의 크기 (S 기준 배율): 6~19 = 1/2 · 21~24 = 1/4 · 26~29 = 1/8 · 이정표 = 0</summary>
        static float PostStep(int level)
        {
            if (level <= 5 || IsMilestone(level)) return 0f;
            if (level < 20) return 0.5f;
            if (level < 25) return 0.25f;
            return 0.125f;
        }

        /// <summary>6단계부터 level까지 쌓인 칸 (S 단위). 30단계 = 7.5</summary>
        public static float PostSteps(int level)
        {
            float sum = 0f;
            for (int k = 6; k <= Math.Min(level, MaxLevel); k++) sum += PostStep(k);
            return sum;
        }

        /// <summary>
        /// 단계별 수치. at5 = 5단계(지금) 값, s = 1~4단계 한 칸, jump = 5단계에서 한 번에 오르는 몫 (시그니처 해금과 같이 붙는 보너스),
        /// post = 6단계부터의 칸 배율 (강화 후 1.5, 지속 시간처럼 5단계에서 멈추면 0)
        /// </summary>
        public static float Curve(int level, float at5, float s, float jump = 0f, float post = 1f)
        {
            level = Clamp(level);
            if (level >= 5) return at5 + s * post * PostSteps(level);
            return at5 - jump - s * (4 - level);
        }

        /// <summary>강화 후 카드는 6단계부터 한 칸이 강화 전의 1.5배</summary>
        public const float EpiPost = 1.5f;

        /// <summary>최대 체력 배율: 0단계 88% · 5단계 100% · 30단계 122.5%</summary>
        public static float HpMul(int level) => Curve(level, 1f, 0.03f);

        // ───────── 획득량 ─────────
        /// <summary>
        /// 여정을 끝내지 못했을 때 그 스테이지(여정 층 1~30)에서 받는 숙련도 (난이도 1 기준, 사용자 표).
        /// 8스테이지까지 2배, 그 뒤 1.5배, 보스를 잡으면 2배 (16 = 15 × 2, 완주 = 30 × 2). 반올림은 사용자 표대로 (.5는 올림).
        /// 2026-12-09: 사용자 표는 21이 빠져 22~30이 한 칸씩 밀려 있었음 → 사용자 요청으로 규칙대로 다시 맞춤 (21 = 33,218 … 30 = 1,277,027, 완주 2,554,054)
        /// </summary>
        public static readonly long[] JourneyFail =
        {
            0,
            1, 2, 4, 8, 16, 32, 64, 128,                // 1~8
            192, 288, 432, 648, 972, 1_458, 2_187,      // 9~15
            4_374, 6_561, 9_842, 14_763, 22_145,        // 16~20
            33_218, 49_827, 74_741, 112_112, 168_168,   // 21~25
            252_252, 378_378, 567_567, 851_351, 1_277_027, // 26~30
        };
        /// <summary>여정 완주 (30스테이지 보스 격파) = 30스테이지 × 2</summary>
        public const long JourneyClear = 2_554_054;
        /// <summary>여정 이후 스테이지(세이브 데이터 도전) 클리어: 스테이지 번호 × 이만큼</summary>
        public const long ChallengePerStage = 1_000_000;
        /// <summary>튜토리얼을 처음 끝까지 했을 때 (튜토리얼 파티 각자)</summary>
        public const long TutorialFirstClear = 100;

        /// <summary>
        /// 여정 난이도 (1~20). 난이도 작업(JourneyDifficulty)과 합칠 때 run.Difficulty로 연결. 없으면 1
        /// </summary>
        public static Func<RunState, int> DifficultySource;
        public static int DifficultyOf(RunState run) => Math.Max(1, DifficultySource?.Invoke(run) ?? (run != null ? run.Difficulty : 1)); // 2026-12-26: 난이도 병합으로 run.Difficulty에 연결

        /// <summary>
        /// 난이도가 1 오를 때마다 1스테이지 값이 1 늘어남 → 모든 스테이지 값에 난이도를 곱함 (스테이지 사이 배율은 그대로)
        /// </summary>
        public static long JourneyReward(int stage, bool cleared, int difficulty)
        {
            long baseAmount = cleared ? JourneyClear : JourneyFail[Math.Max(0, Math.Min(30, stage))];
            return baseAmount * Math.Max(1, difficulty);
        }

        /// <summary>끝난 여정에서 받을 숙련도. 도달한 스테이지 = 지금 칸의 층 (출발 전이면 0 → 숙련도 없음)</summary>
        public static long JourneyReward(RunState run, out int stage, out bool cleared)
        {
            var map = run?.Map;
            cleared = map != null && map.JourneyCleared;
            stage = map?.Current != null ? map.Current.Depth + 1 : 0;
            if (map == null || (!cleared && stage <= 0)) return 0;
            return JourneyReward(stage, cleared, DifficultyOf(run));
        }

        public static long ChallengeReward(int stageNumber) => Math.Max(0, stageNumber) * ChallengePerStage;

        /// <summary>숙련도를 받는 여정인지: 정식 여정 (튜토리얼 · 프로토타입 · 도전 · 스토리 제외)</summary>
        public static bool EarnsJourneyExp(RunState run) =>
            run != null && !run.IsPrototype && !run.IsTutorial && run.Challenge == null && run.Story == null && run.Map != null;

        public static string Format(long n) => n.ToString("N0");
    }
}
