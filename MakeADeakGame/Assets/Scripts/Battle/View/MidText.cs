using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 세로 가운데 정렬(Middle…)이 실제 글자 덩어리의 가운데가 되는 Text (2026-12-18 사용자 요청: 내려앉은 글자 정렬).
    /// Unity의 Text는 글꼴의 줄 상자(위 여백 ascent ~ 아래 여백 descent)를 가운데에 놓는데, 맑은 고딕은 줄 상자가 글자 몸통보다
    /// 위로 길어서 한글 · 숫자가 글자 크기의 약 16%만큼 아래로 내려앉음 (44 크기 = 7단위). 버튼 · 탭 · 딱지 · 아이콘 옆 글자가 전부 그만큼 처져 보였음.
    /// 여기서는 글꼴마다 그 치우침을 한 번 재서 (Calibrate: 기준 글을 가운데 정렬로 만들어 글자 덩어리의 가운데를 잼)
    /// 가운데 정렬 글자를 줄 높이에 비례해 그만큼 올림. 위 · 아래 정렬 글자는 상자 가장자리에 맞춘 것이므로 그대로.
    /// 글상자 · 줄바꿈 · 필요 높이(preferredHeight)는 바뀌지 않고 그려지는 자리만 올라감. UIKit.Label이 모든 글자를 이것으로 만듦
    /// </summary>
    public class MidText : Text
    {
        /// <summary>이번에 그릴 때 올린 높이 (글상자의 로컬 단위). 화면 점검(TextAlignScan)이 글자 자리를 잴 때 더함</summary>
        public float Lift { get; private set; }

        static readonly Dictionary<int, float> dropPerLine = new Dictionary<int, float>();
        static TextGenerator probe;

        /// <summary>
        /// 그 글꼴의 가운데 정렬 글자가 줄 높이의 몇 배만큼 아래로 치우치는지 재서 기억함. 글꼴을 만든 직후 (화면을 그리는 중이 아닐 때) 한 번 부름:
        /// 글자를 그리는 도중에 재면 글꼴 그림(아틀라스)이 다시 만들어지면서 그리던 글자가 깨질 수 있음
        /// </summary>
        public static void Calibrate(Font f)
        {
            if (f == null || dropPerLine.ContainsKey(f.GetInstanceID())) return;
            probe = probe ?? new TextGenerator();
            bool ok = probe.Populate("한글 전투 카드 08", new TextGenerationSettings
            {
                font = f, fontSize = 64, fontStyle = FontStyle.Normal, richText = false, scaleFactor = 1f, lineSpacing = 1f, color = Color.white,
                horizontalOverflow = HorizontalWrapMode.Overflow, verticalOverflow = VerticalWrapMode.Overflow, generateOutOfBounds = true,
                generationExtents = new Vector2(2000, 400), pivot = new Vector2(0.5f, 0.5f), textAnchor = TextAnchor.MiddleCenter,
            });
            float drop = 0f;
            if (ok && probe.lineCount > 0 && probe.lines[0].height > 0)
            {
                // 기준점(pivot)이 상자 가운데라 y = 0이 가운데: 글리프 사각형의 위 끝 · 아래 끝의 중간이 0보다 얼마나 아래인지
                float y0 = float.MaxValue, y1 = float.MinValue;
                IList<UIVertex> v = probe.verts;
                for (int i = 0; i + 3 < v.Count; i += 4)
                {
                    float a = Mathf.Min(v[i].position.y, v[i + 2].position.y), b = Mathf.Max(v[i].position.y, v[i + 2].position.y);
                    if (b - a < 0.01f || Mathf.Abs(v[i].position.x - v[i + 2].position.x) < 0.01f) continue; // 빈칸
                    y0 = Mathf.Min(y0, a); y1 = Mathf.Max(y1, b);
                }
                if (y1 > y0) drop = -(y0 + y1) * 0.5f / probe.lines[0].height;
            }
            dropPerLine[f.GetInstanceID()] = Mathf.Clamp(drop, -0.3f, 0.3f);
        }

        /// <summary>글자 · 숫자가 하나도 없고 기호만 있는 글인지 (빈칸과 리치 텍스트 태그는 셈하지 않음)</summary>
        static bool SymbolsOnly(string s, bool rich)
        {
            bool any = false, tag = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (rich && c == '<') { tag = true; continue; }
                if (tag) { if (c == '>') tag = false; continue; }
                if (char.IsLetterOrDigit(c)) return false;
                if (!char.IsWhiteSpace(c)) any = true;
            }
            return any;
        }

        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            base.OnPopulateMesh(toFill);
            Lift = 0f;
            int n = toFill.currentVertCount;
            if (n == 0 || (int)alignment / 3 != 1 || font == null) return; // 세로 가운데 정렬만
            var v = new UIVertex();
            float px;
            if (SymbolsOnly(text, supportRichText))
            {
                // 기호만 있는 글자 (+ − × ▲ ▼ ★ ◀ ▶): 기호는 글꼴 안에서 높이가 제각각이라 (+는 낮고 ★은 높음) 글꼴 기준으로는 안 맞음.
                // 옆 글자와 밑줄을 맞출 일이 없으므로 그려진 모양 그대로의 위아래 가운데를 글상자 가운데에 놓음
                float y0 = float.MaxValue, y1 = float.MinValue;
                for (int i = 0; i < n; i++)
                {
                    toFill.PopulateUIVertex(ref v, i);
                    y0 = Mathf.Min(y0, v.position.y); y1 = Mathf.Max(y1, v.position.y);
                }
                px = Mathf.Round((rectTransform.rect.center.y - (y0 + y1) * 0.5f) * pixelsPerUnit);
            }
            else
            {
                if (!dropPerLine.TryGetValue(font.GetInstanceID(), out float drop) || drop == 0f) return;
                var lines = cachedTextGenerator.lines;
                if (lines.Count == 0) return;
                // 글 덩어리의 위 끝은 첫 줄, 아래 끝은 마지막 줄이 정하므로 두 줄 높이의 평균만큼 (줄마다 글자 크기가 다른 글)
                px = Mathf.Round(drop * (lines[0].height + lines[lines.Count - 1].height) * 0.5f);
            }
            // 화면 픽셀 단위로 반올림해서 올림: 반 픽셀 어긋나면 글자가 흐려짐
            if (px == 0f) return;
            Lift = px / pixelsPerUnit;
            for (int i = 0; i < n; i++)
            {
                toFill.PopulateUIVertex(ref v, i);
                v.position.y += Lift;
                toFill.SetUIVertex(v, i);
            }
        }
    }
}
