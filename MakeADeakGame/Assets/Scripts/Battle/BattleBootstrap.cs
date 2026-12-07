using SteamPunkCard.Battle.View;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 씬에서 Play를 누르면 메인 메뉴를 자동으로 띄움 (씬 파일을 건드리지 않기 위한 장치).
    /// - SampleScene: 정식 여정 (기본 카드 + 고른 시작 카드 1장, 발현으로 카드를 모음)
    /// - BattlePrototype: 전투 프로토타입 (파티원 카드를 전부 원래 장수대로 들고 시작)
    /// </summary>
    public static class BattleBootstrap
    {
        public const string SceneName = "SampleScene";
        public const string PrototypeSceneName = "BattlePrototype";

        public static bool IsPrototypeScene => SceneManager.GetActiveScene().name == PrototypeSceneName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var scene = SceneManager.GetActiveScene().name;
            if (scene != SceneName && scene != PrototypeSceneName) return;
            if (Object.FindFirstObjectByType<BattleView>() != null) return;
            if (Object.FindFirstObjectByType<MainMenuView>() != null) return;
            MainMenuView.Open(prototype: scene == PrototypeSceneName);
        }
    }
}
