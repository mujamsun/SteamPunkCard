using UnityEditor;
using UnityEngine;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 플레이 중에 스크립트가 다시 컴파일되면 플레이를 껐다가 바로 다시 켬.
    ///
    /// 이 프로젝트는 Enter Play Mode Options로 "플레이 시작 때 도메인 리로드"를 꺼 둬서, 스크립트를 고친 뒤 Play를 누르면
    /// 게임이 먼저 시작되고 그 직후에 컴파일 · 도메인 리로드가 일어남. 그러면 전투 화면(BattleView · UnitView)이 들고 있던
    /// 전투 데이터 참조가 전부 null이 돼서 게임이 멈추고 NullReferenceException이 매 프레임 쌓임 (2026-11-20 Editor.log 확인).
    /// Unity 설정 Preferences > General > Script Changes While Playing을 "Recompile After Finished Playing"으로 바꿔도 막을 수 있음
    /// </summary>
    [InitializeOnLoad]
    static class PlayModeReloadGuard
    {
        const string InPlayKey = "SteamPunkCard.PlayModeReloadGuard.InPlay";
        const string ReloadedKey = "SteamPunkCard.PlayModeReloadGuard.ReloadedDuringPlay";
        const string RestartKey = "SteamPunkCard.PlayModeReloadGuard.Restart";

        static PlayModeReloadGuard()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            // 리로드 직전: 이미 시작된 플레이 도중이면 표시해 둠 (도메인 리로드를 켜고 플레이를 시작할 때의 리로드는 EnteredPlayMode 전이라 해당 없음)
            AssemblyReloadEvents.beforeAssemblyReload += () =>
            {
                if (SessionState.GetBool(InPlayKey, false)) SessionState.SetBool(ReloadedKey, true);
            };

            if (!SessionState.GetBool(ReloadedKey, false)) return;
            SessionState.EraseBool(ReloadedKey);
            if (!EditorApplication.isPlaying) return;
            Debug.LogWarning("[SteamPunkCard] 플레이 중에 스크립트가 다시 컴파일돼서 전투 화면이 멈췄어요. 플레이를 껐다가 자동으로 다시 시작합니다");
            SessionState.SetBool(RestartKey, true);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = false;
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            switch (state)
            {
                case PlayModeStateChange.EnteredPlayMode:
                    SessionState.SetBool(InPlayKey, true);
                    break;
                case PlayModeStateChange.ExitingPlayMode:
                    SessionState.SetBool(InPlayKey, false);
                    break;
                case PlayModeStateChange.EnteredEditMode:
                    if (!SessionState.GetBool(RestartKey, false)) break;
                    SessionState.EraseBool(RestartKey);
                    EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
                    break;
            }
        }
    }
}
