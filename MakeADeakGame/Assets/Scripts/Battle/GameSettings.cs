using System;
using UnityEngine;

namespace SteamPunkCard.Battle
{
    /// <summary>컷인이 나오는 범위: 모든 카드 / 필살기만 / 끔</summary>
    public enum CutinMode { All, UltimateOnly, Off }

    /// <summary>카드 이펙트 양: 전체 / 간단히 (손패 카드 위 장식 입자 없음 · 입자 수 줄임) / 끔 (캐릭터 전용 이펙트 없음)</summary>
    public enum FxLevel { Full, Simple, Off }

    /// <summary>타격 흔들림 (화면 · 맞은 유닛): 전체 / 약하게 / 끔</summary>
    public enum ShakeLevel { Full, Weak, Off }

    /// <summary>터치 조작 (2026-12-07 모바일): 자동 = 휴대폰 · 태블릿에서만 켬, 켬 = PC에서도 (터치 화면 · 미리 보기용), 끔</summary>
    public enum TouchUiMode { Auto, On, Off }

    /// <summary>
    /// 연출 설정 값 (2026-12-01). 전투 규칙 · 수치 · 난수 순서와는 무관하고 화면에 보이는 것만 바꿈.
    /// 기본값은 설정이 생기기 전의 동작과 같음. JsonUtility로 저장하므로 필드를 지우거나 이름을 바꾸지 말 것 (새 필드는 기본값으로 읽힘)
    /// </summary>
    [Serializable]
    public class GameSettingsData
    {
        // ───────── 컷인 ─────────
        /// <summary>리더 전투원의 카드 · 리더 스킬 컷인</summary>
        public CutinMode leaderCutin = CutinMode.All;
        /// <summary>리더가 아닌 전투원의 카드 컷인</summary>
        public CutinMode memberCutin = CutinMode.UltimateOnly;
        /// <summary>손패 카드 · 리더 스킬 버튼에 마우스를 올리면 대기 컷인을 미리 보여 줌</summary>
        public bool cutinHover = true;
        /// <summary>컷인이 떠 있는 동안 뒤 화면을 어둡게</summary>
        public bool cutinDim = true;

        // ───────── 전투원 · 이펙트 ─────────
        /// <summary>카드를 낼 때 SD 전투원의 시전 동작 (공격 · 스킬). 맞는 동작은 그대로</summary>
        public bool sdCastPose = true;
        public FxLevel cardFx = FxLevel.Full;
        public ShakeLevel shake = ShakeLevel.Full;
        /// <summary>피해 · 회복 · 보호막을 이펙트가 닿는 순간에 보여 줌 (끄면 카드를 낸 순간 바로)</summary>
        public bool impactSync = true;

        // ───────── 화면 알림 ─────────
        /// <summary>피해 · 회복 · 보호막 숫자</summary>
        public bool damageNumbers = true;
        /// <summary>리더 스킬 · 필살기를 쓸 때 왼쪽에서 들어오는 이름 띠</summary>
        public bool skillBanner = true;
        /// <summary>웨이브 알림을 화면 전체로 (끄면 한 줄 알림)</summary>
        public bool waveBanner = true;
        /// <summary>코스트가 모자란 카드 위의 모래시계 + 낼 수 있을 때까지 남은 초 (끄면 어두운 막이 걷히는 것만, 2026-12-15)</summary>
        public bool cardWaitSeconds = true;

        // ───────── 조작 ─────────
        /// <summary>터치 조작: 큰 손패 · 버튼, 길게 눌러 카드 정보 보기, 단축키 안내 숨김 (View/MobileUI)</summary>
        public TouchUiMode touchUi = TouchUiMode.Auto;

        /// <summary>저장된 값이 범위를 벗어났으면 기본값으로 (손으로 고쳤거나 나중 버전에서 항목이 줄어든 경우)</summary>
        public void Sanitize()
        {
            if (!Enum.IsDefined(typeof(CutinMode), leaderCutin)) leaderCutin = CutinMode.All;
            if (!Enum.IsDefined(typeof(CutinMode), memberCutin)) memberCutin = CutinMode.UltimateOnly;
            if (!Enum.IsDefined(typeof(FxLevel), cardFx)) cardFx = FxLevel.Full;
            if (!Enum.IsDefined(typeof(ShakeLevel), shake)) shake = ShakeLevel.Full;
            if (!Enum.IsDefined(typeof(TouchUiMode), touchUi)) touchUi = TouchUiMode.Auto;
        }
    }

    /// <summary>
    /// 연출 설정 저장소. PlayerPrefs에 JSON으로 저장 (AutoPresetStore · SaveStore와 같은 방식).
    /// 값을 바꾼 뒤 Save()를 부르면 바로 저장되고, 연출 코드는 쓸 때마다 Current를 읽으므로 바로 적용됨
    /// </summary>
    public static class GameSettings
    {
        public const string Key = "SteamPunkCard.Settings.v1";

        static GameSettingsData data;

        public static GameSettingsData Current => data ?? (data = Load());

        static GameSettingsData Load()
        {
            GameSettingsData d = null;
            var json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { d = JsonUtility.FromJson<GameSettingsData>(json); }
                catch (Exception e) { Debug.LogWarning($"[GameSettings] 저장된 설정을 읽지 못해 기본값으로 돌립니다: {e.Message}"); }
            }
            if (d == null) d = new GameSettingsData();
            d.Sanitize();
            return d;
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
        }

        /// <summary>전부 기본값으로 돌리고 저장</summary>
        public static void ResetToDefaults()
        {
            data = new GameSettingsData();
            Save();
        }

        /// <summary>저장된 값을 다시 읽음 (테스트 · 에디터에서 PlayerPrefs를 직접 고친 뒤)</summary>
        public static void Reload() => data = null;

        // ───────── 연출 코드가 읽는 값 ─────────
        /// <summary>이 카드에서 컷인이 나오는지. leader = 카드 주인이 리더 전투원, ultimate = 필살기 카드 (리더 스킬 포함)</summary>
        public static bool CutinFor(bool leader, bool ultimate)
        {
            var mode = leader ? Current.leaderCutin : Current.memberCutin;
            return mode == CutinMode.All || (mode == CutinMode.UltimateOnly && ultimate);
        }

        /// <summary>캐릭터 전용 이펙트 (카드를 낼 때 · 패시브가 터질 때). 꺼도 탄약 응집 게이지 · 탄창 같은 상태 표시는 남음</summary>
        public static bool FxCards => Current.cardFx != FxLevel.Off;
        /// <summary>손패 카드 · 리더 스킬 버튼 위에 계속 피어오르는 장식 입자</summary>
        public static bool FxAmbient => Current.cardFx == FxLevel.Full;
        /// <summary>여러 개가 한꺼번에 터질 때 쓰는 가벼운 이펙트를 늘 씀</summary>
        public static bool FxLite => Current.cardFx != FxLevel.Full;
        /// <summary>공통 입자 수 배율</summary>
        public static float ParticleScale => Current.cardFx == FxLevel.Full ? 1f : Current.cardFx == FxLevel.Simple ? 0.5f : 0f;
        /// <summary>화면 · 유닛 흔들림 세기 배율</summary>
        public static float ShakeScale => Current.shake == ShakeLevel.Full ? 1f : Current.shake == ShakeLevel.Weak ? 0.5f : 0f;
        /// <summary>컷인 뒤 어둡게 깔리는 정도 배율</summary>
        public static float CutinDimScale => Current.cutinDim ? 1f : 0f;
    }
}
