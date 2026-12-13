using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 잘리는 글자 찾기 (2026-12-07 모바일). 화면 점검(VisualCheck)이 사진을 찍을 때마다 지금 보이는 글자를 훑어서 적음:
    /// - 넘침: 글이 글상자보다 길어 상자 밖으로 삐져나감 (옆 · 아래 요소와 겹치거나 패널 밖으로 나감)
    /// - 잘림: 줄임(Truncate) 상자라 뒷부분이 안 보이거나, RectMask2D(스크롤 목록 등) · 화면 가장자리에 걸려 일부가 안 보임
    /// 스크롤 목록 안에서 아래로 내려 봐야 보이는 줄처럼 원래 가려진 것은 "목록 밖"으로 따로 셈 (문제 아님)
    /// </summary>
    public static class TextClipScan
    {
        const float Tol = 3f; // 글자 크기 단위로 이만큼은 봐줌

        public static string Scan()
        {
            var sb = new StringBuilder();
            int over = 0, cut = 0;
            var seen = new HashSet<string>();
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
            {
                if (!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text) || t.color.a < 0.05f) continue;
                if (!Visible(t)) continue;
                var r = t.rectTransform.rect;
                if (r.width < 4f || r.height < 4f) continue;
                string issue = null;
                float ph = t.preferredHeight, pw = t.preferredWidth;
                if (t.resizeTextForBestFit) { /* 상자에 맞춰 줄어드는 글자: 최소 크기에서도 안 들어가는지만 */ }
                else if (t.horizontalOverflow == HorizontalWrapMode.Overflow && pw > r.width + Tol) issue = $"가로 넘침 {pw:0}>{r.width:0}";
                else if (ph > r.height + Tol) issue = (t.verticalOverflow == VerticalWrapMode.Truncate ? "잘림(줄임)" : "세로 넘침") + $" {ph:0}>{r.height:0}";
                if (issue == null && t.verticalOverflow == VerticalWrapMode.Truncate) // 줄임 상자: 들어가지 않는 줄은 통째로 안 그려짐 (2026-12-13: 장비 요약의 "-25%"가 사라졌는데 못 잡았음)
                {
                    float need = DrawnHeight(t, out float size);
                    if (need > r.height + size * 0.35f) issue = $"잘림(사라진 줄) {need:0}>{r.height:0}";
                }
                string screen = ScreenCut(t);
                if (issue == null && screen == null) continue;
                string key = Path(t.transform) + t.text;
                if (!seen.Add(key)) continue;
                if (issue != null && issue.StartsWith("잘림")) cut++; else if (issue != null) over++;
                if (screen != null) cut++;
                string txt = t.text.Replace("\n", " / ");
                if (txt.Length > 60) txt = txt.Substring(0, 60) + "…";
                sb.AppendLine($"    [{issue ?? ""}{(issue != null && screen != null ? " · " : "")}{screen ?? ""}] {Path(t.transform)} 크기{t.fontSize} \"{txt}\"");
            }
            var overlaps = ButtonOverlaps();
            var small = SmallText();
            return $"  글자 점검: 넘침 {over} · 잘림 {cut} · 버튼 겹침 {overlaps.Count} · 작은 글자 {small.Count}\n" + sb + string.Concat(overlaps) + string.Concat(small);
        }

        /// <summary>
        /// 작은 글자 (2026-12-13, HIG 최소 11pt): 화면에 실제로 그려지는 크기(부모 배율 · 상자에 맞춰 줄어든 크기 포함)가
        /// UIKit.MinFont(터치 30 · 컴퓨터 12)보다 작은 글자. 같은 자리 · 같은 크기는 점검 한 번에 한 줄만 (Reset으로 비움)
        /// </summary>
        static List<string> SmallText()
        {
            var outp = new List<string>();
            float min = View.UIKit.MinFont - 0.6f;
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
            {
                if (!t.isActiveAndEnabled || string.IsNullOrWhiteSpace(t.text) || t.color.a < 0.05f || !Visible(t)) continue;
                var canvas = t.canvas;
                if (canvas == null) continue;
                float k = t.rectTransform.lossyScale.y / Mathf.Max(0.0001f, canvas.rootCanvas.transform.lossyScale.y);
                float size = t.fontSize;
                if (t.resizeTextForBestFit)
                {
                    int used = t.cachedTextGenerator.fontSizeUsedForBestFit;
                    if (used > 0) size = used / Mathf.Max(0.0001f, t.pixelsPerUnit);
                }
                float shown = size * k;
                if (shown >= min) continue;
                var c = new Vector3[4];
                t.rectTransform.GetWorldCorners(c);
                if (c[2].x < 0 || c[0].x > Screen.width || c[2].y < 0 || c[0].y > Screen.height) continue; // 화면 밖
                if (FullPath(t.transform).Contains("/Fly/")) continue; // transient: a card flying to or from the hand
                string key = Path(t.transform) + "|" + Mathf.RoundToInt(shown);
                if (!seenSmall.Add(key)) continue;
                string txt = t.text.Replace("\n", " / ");
                if (txt.Length > 28) txt = txt.Substring(0, 28) + "…";
                outp.Add($"    [작은 글자 {shown:0.#}] {Path(t.transform)} 크기{t.fontSize}{(t.resizeTextForBestFit ? "(맞춤)" : "")} x{k:0.##} 상자{t.rectTransform.rect.width:0}x{t.rectTransform.rect.height:0} \"{txt}\"\n");
            }
            return outp;
        }

        /// <summary>지금 그려진 글자 크기(상자에 맞춰 줄어든 크기 포함)로 글 전체를 다 적을 때 필요한 높이</summary>
        static float DrawnHeight(Text t, out float size)
        {
            float ppu = Mathf.Max(0.0001f, t.pixelsPerUnit);
            size = t.fontSize;
            if (t.resizeTextForBestFit && t.cachedTextGenerator.fontSizeUsedForBestFit > 0) size = t.cachedTextGenerator.fontSizeUsedForBestFit / ppu;
            var s = t.GetGenerationSettings(new Vector2(t.rectTransform.rect.width, 0f));
            s.resizeTextForBestFit = false;
            s.fontSize = Mathf.FloorToInt(size + 0.01f);
            s.verticalOverflow = VerticalWrapMode.Overflow;
            return measure.GetPreferredHeight(t.text, s) / ppu;
        }
        static readonly TextGenerator measure = new TextGenerator();

        static readonly HashSet<string> seenSmall = new HashSet<string>();
        /// <summary>점검을 새로 시작할 때: 이미 적은 작은 글자 목록을 비움</summary>
        public static void Reset() => seenSmall.Clear();

        /// <summary>
        /// 버튼끼리 겹침 (2026-12-07: 터치에서 버튼을 키운 뒤 이웃과 부딪히는지). 화면 절반 이상을 덮는 막(창 밖을 누르면 닫힘)과
        /// 버튼 안의 버튼(칸 안의 작은 버튼)은 뺌. 서로 2px 넘게 겹치면 적음
        /// </summary>
        static List<string> ButtonOverlaps()
        {
            var list = new List<(UnityEngine.UI.Button b, Rect r)>();
            float screenArea = Screen.width * (float)Screen.height;
            var c = new Vector3[4];
            foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
            {
                if (!b.isActiveAndEnabled || !Visible(b.transform)) continue;
                ((RectTransform)b.transform).GetWorldCorners(c);
                var r = Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
                if (r.width * r.height > screenArea * 0.5f || r.width < 2f) continue;
                foreach (var m in b.GetComponentsInParent<RectMask2D>()) // 목록(스크롤) 밖으로 나간 부분은 눌리지 않으므로 뺌 (2026-12-13)
                {
                    ((RectTransform)m.transform).GetWorldCorners(c);
                    r = Rect.MinMaxRect(Mathf.Max(r.xMin, c[0].x), Mathf.Max(r.yMin, c[0].y), Mathf.Min(r.xMax, c[2].x), Mathf.Min(r.yMax, c[2].y));
                }
                if (r.width < 2f || r.height < 2f) continue;
                list.Add((b, r));
            }
            var outp = new List<string>();
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++)
                {
                    var a = list[i]; var d = list[j];
                    if (a.b.transform.IsChildOf(d.b.transform) || d.b.transform.IsChildOf(a.b.transform)) continue;
                    if (Top(a.b.transform) != Top(d.b.transform)) continue; // 창이 떠 있으면 뒤 화면은 막이 막아 줌 (2026-12-13)
                    float ox = Mathf.Min(a.r.xMax, d.r.xMax) - Mathf.Max(a.r.xMin, d.r.xMin);
                    float oy = Mathf.Min(a.r.yMax, d.r.yMax) - Mathf.Max(a.r.yMin, d.r.yMin);
                    if (ox > 2f && oy > 2f)
                        outp.Add($"    [버튼 겹침 {ox:0}x{oy:0}px] {Label(a.b)} ↔ {Label(d.b)}\n");
                }
            return outp;
        }

        /// <summary>그 버튼이 들어 있는 창 (가장 안쪽). 어두운 막이 있는 창이 뒤의 버튼을 막으므로, 창이 서로 다르면 겹쳐도 문제 아님</summary>
        static Transform Top(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.name == "CardPicker" || t.name == "PauseCodex" || t.name == "Tutorial" || t.name == "Modal" || t.name == "Pause") return t;
            return null;
        }

        static string Label(UnityEngine.UI.Button b)
        {
            var t = b.GetComponentInChildren<Text>();
            string s = t != null ? t.text.Replace("\n", " ") : "";
            if (s.Length > 24) s = s.Substring(0, 24) + "…";
            return $"{Path(b.transform)} \"{s}\"";
        }

        static bool Visible(Transform tr)
        {
            for (var p = tr; p != null; p = p.parent)
            {
                var g = p.GetComponent<CanvasGroup>();
                if (g != null && g.alpha < 0.05f) return false;
            }
            return true;
        }

        /// <summary>부모 중 꺼진 CanvasGroup(alpha 0) · 화면 밖이면 안 보이는 것</summary>
        static bool Visible(Text t)
        {
            for (var p = t.transform; p != null; p = p.parent)
            {
                var g = p.GetComponent<CanvasGroup>();
                if (g != null && g.alpha < 0.05f) return false;
            }
            return true;
        }

        /// <summary>화면 가장자리 · 스크롤 목록(RectMask2D)에 일부만 걸려 잘리는지</summary>
        static string ScreenCut(Text t)
        {
            var c = new Vector3[4];
            t.rectTransform.GetWorldCorners(c);
            // 실제로 글자가 그려지는 폭: 상자보다 글이 짧으면 정렬에 따라 일부만 씀 → 가운데 정렬 기준으로 대략
            float w = Mathf.Min(t.preferredWidth, t.rectTransform.rect.width) * t.rectTransform.lossyScale.x;
            float h = Mathf.Min(t.preferredHeight, t.rectTransform.rect.height) * t.rectTransform.lossyScale.y;
            float cx = (c[0].x + c[2].x) / 2f, cy = (c[0].y + c[2].y) / 2f;
            var a = t.alignment;
            int col = (int)a % 3, row = (int)a / 3;
            if (col == 0) cx = c[0].x + w / 2f; else if (col == 2) cx = c[2].x - w / 2f;
            if (row == 0) cy = c[1].y - h / 2f; else if (row == 2) cy = c[0].y + h / 2f;
            var box = new Rect(cx - w / 2f, cy - h / 2f, w, h);
            // 스크린 스페이스 오버레이: 월드 좌표 = 화면 픽셀
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            foreach (var m in t.GetComponentsInParent<RectMask2D>())
            {
                var mc = new Vector3[4];
                ((RectTransform)m.transform).GetWorldCorners(mc);
                var mr = Rect.MinMaxRect(mc[0].x, mc[0].y, mc[2].x, mc[2].y);
                if (!box.Overlaps(mr)) return null; // 목록 밖 (밀어서 보는 줄): 문제 아님
                if (!Contains(mr, box)) return "목록 가장자리에 걸림";
            }
            if (!box.Overlaps(screen)) return null; // 화면 밖 (위아래로 밀어서 보는 곳)
            if (!Contains(screen, box)) return "화면 가장자리에 걸림";
            return null;
        }

        static bool Contains(Rect outer, Rect inner) =>
            inner.xMin >= outer.xMin - 2 && inner.xMax <= outer.xMax + 2 && inner.yMin >= outer.yMin - 2 && inner.yMax <= outer.yMax + 2;

        static string FullPath(Transform t)
        {
            var sb = new StringBuilder();
            for (; t != null; t = t.parent) sb.Insert(0, "/" + t.name);
            return sb.ToString() + "/";
        }

        static string Path(Transform t)
        {
            var parts = new List<string>();
            for (int i = 0; t != null && i < 4; i++, t = t.parent) parts.Insert(0, t.name);
            return string.Join("/", parts);
        }
    }
}
