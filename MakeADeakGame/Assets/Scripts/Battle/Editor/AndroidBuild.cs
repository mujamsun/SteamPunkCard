using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 안드로이드 APK 빌드 (2026-12-07). 휴대폰에 바로 설치해서 해 보는 용도 (디버그 서명, 스토어용 아님).
    /// 메뉴 SteamPunkCard/안드로이드 APK 빌드, 또는 Unity를 끈 상태에서 명령줄로:
    ///   Unity.exe -batchmode -projectPath MakeADeakGame -executeMethod SteamPunkCard.Battle.EditorTools.AndroidBuild.Build -logFile Logs/android_build.log
    /// 결과: Builds/Android/SteamPunkCard.apk (Builds는 git에 안 올라감). 빌드 뒤에는 원래 플랫폼(PC)으로 되돌림
    /// </summary>
    public static class AndroidBuild
    {
        public const string OutPath = "Builds/Android/SteamPunkCard.apk";

        [MenuItem("SteamPunkCard/안드로이드 APK 빌드")]
        public static void Build()
        {
            var before = EditorUserBuildSettings.activeBuildTarget;
            var beforeGroup = BuildPipeline.GetBuildTargetGroup(before);
            if (before != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            EditorUserBuildSettings.buildAppBundle = false; // .aab(스토어용)가 아니라 바로 설치하는 .apk
            Directory.CreateDirectory(Path.GetDirectoryName(OutPath));
            var opts = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = OutPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var sum = report.summary;
            bool ok = sum.result == BuildResult.Succeeded;
            Debug.Log($"[AndroidBuild] {sum.result} · {sum.totalSize / (1024f * 1024f):0.0}MB · {sum.totalTime} · 오류 {sum.totalErrors} → {Path.GetFullPath(OutPath)}");

            if (before != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(beforeGroup, before);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
