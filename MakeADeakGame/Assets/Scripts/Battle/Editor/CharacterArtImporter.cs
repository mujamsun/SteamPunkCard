using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 캐릭터 그림 (2026-11-23). Assets/Resources/Characters/ 아래 PNG를 UI용 스프라이트로 가져옴
    /// (2의 거듭제곱이 아닌 1920×1080 컷인 · 1400×2000 카드 원화가 늘어나지 않게, 밉맵 없음, 최대 2048).
    /// 이 스크립트보다 그림이 먼저 들어와서 기본 설정으로 가져와진 경우에도 에디터가 켜질 때 한 번 다시 가져옴.
    /// </summary>
    [InitializeOnLoad]
    public class CharacterArtImporter : AssetPostprocessor
    {
        const string Root = "Assets/Resources/Characters/";
        /// <summary>적 그림 · 배경 그림도 같은 설정으로 가져옴 (2026-12-04, EnemyArt)</summary>
        static readonly string[] Roots = { Root, "Assets/Resources/Enemies/", "Assets/Resources/Backgrounds/" };

        static CharacterArtImporter()
        {
            EditorApplication.delayCall += FixExisting;
        }

        void OnPreprocessTexture()
        {
            if (!Roots.Any(r => assetPath.StartsWith(r))) return;
            Apply((TextureImporter)assetImporter, assetPath);
        }

        /// <summary>카드 원화는 게임에서 300px 남짓으로만 보여서 1024로 줄여 가져옴 (원본 1400×2000은 Art/에 있음)</summary>
        static int MaxSize(string path)
        {
            string f = System.IO.Path.GetFileName(path);
            return f.StartsWith("card_") || f.StartsWith("fx_") ? 1024 : 2048; // 이펙트 그림도 화면에서 300px 안팎
        }

        static bool Apply(TextureImporter ti, string path)
        {
            int max = MaxSize(path);
            bool changed = ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single
                || ti.mipmapEnabled || !ti.alphaIsTransparency || ti.maxTextureSize != max;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = max;
            ti.wrapMode = TextureWrapMode.Clamp;
            return changed;
        }

        static void FixExisting()
        {
            var folders = Roots.Select(r => r.TrimEnd('/')).Where(AssetDatabase.IsValidFolder).ToArray();
            if (folders.Length == 0) return;
            var paths = AssetDatabase.FindAssets("t:Texture2D", folders)
                .Select(AssetDatabase.GUIDToAssetPath).ToList();
            int fixedCount = 0;
            foreach (var p in paths)
            {
                if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
                if (!Apply(ti, p)) continue;
                ti.SaveAndReimport();
                fixedCount++;
            }
            if (fixedCount > 0) Debug.Log($"[CharacterArt] 스프라이트 설정으로 다시 가져옴: {fixedCount}장");
        }
    }
}
