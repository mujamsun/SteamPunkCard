using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 글자 정렬 재기 (2026-12-18 "내려져 있는 글자 정렬"). 화면 점검(ScreenTour)이 사진을 찍을 때마다 지금 보이는 글자의
    /// 실제 글자 덩어리(잉크: 글리프 사각형의 위아래 · 좌우 끝)가 글상자와 그 글자가 든 칸(가장 가까운 그림 부모)의
    /// 가운데에서 얼마나 벗어났는지를 Logs/ScreenTour/[해상도]/align.tsv에 한 줄씩 적음 (캔버스 단위, +는 위 · 오른쪽).
    /// 사진으로 눈대중하는 대신 이 표를 걸러서 내려앉은 글자를 찾음 (예: 가운데 정렬인데 dyBox가 글자 크기의 10%를 넘는 한 줄짜리 칸)
    /// </summary>
    public static class TextAlignScan
    {
        public const string Header = "shot\tpath\ttext\tfont\talign\tlines\trectW\trectH\tinkW\tinkH\tdxRect\tdyRect\tbox\tboxW\tboxH\tdxBox\tdyBox\ttextsInBox\tscale\ticon\ticonH\tgapIcon\tdyIcon";

        /// <summary>그 해상도의 점검을 새로 시작할 때: 지난번 표를 지움 (Log는 뒤에 이어 적음)</summary>
        public static void Reset(string dir)
        {
            if (File.Exists(dir + "/align.tsv")) File.Delete(dir + "/align.tsv");
        }

        public static void Log(string dir, string shot)
        {
            string file = dir + "/align.tsv";
            var sb = new StringBuilder();
            if (!File.Exists(file)) sb.AppendLine(Header);
            var corners = new Vector3[4];
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
            {
                if (!t.isActiveAndEnabled || string.IsNullOrWhiteSpace(t.text) || t.color.a < 0.05f || !Shown(t.transform)) continue;
                var canvas = t.canvas;
                if (canvas == null) continue;
                t.rectTransform.GetWorldCorners(corners);
                if (corners[2].x < 0 || corners[0].x > Screen.width || corners[2].y < 0 || corners[0].y > Screen.height) continue; // 화면 밖
                if (!Ink(t, out Rect ink, out int lines, out float font)) continue;
                var r = t.rectTransform.rect;
                float scale = t.rectTransform.lossyScale.y / Mathf.Max(0.0001f, canvas.rootCanvas.transform.lossyScale.y);

                // 글자가 든 칸: 가장 가까운 그림(버튼 · 딱지 · 줄 바탕) 부모
                RectTransform box = null;
                for (var p = t.transform.parent; p != null && box == null; p = p.parent)
                {
                    var g = p.GetComponent<Graphic>();
                    if (g != null && !(g is Text) && g.enabled && (g.color.a > 0.05f || p.GetComponent<Button>() != null)) box = (RectTransform)p;
                    if (p.GetComponent<Canvas>() != null) break;
                }
                string boxPath = "", boxW = "", boxH = "", dxBox = "", dyBox = "", inBox = "";
                if (box != null)
                {
                    Vector3 a = box.InverseTransformPoint(t.rectTransform.TransformPoint(new Vector3(ink.xMin, ink.yMin)));
                    Vector3 b = box.InverseTransformPoint(t.rectTransform.TransformPoint(new Vector3(ink.xMax, ink.yMax)));
                    var br = box.rect;
                    boxPath = box.name; boxW = br.width.ToString("0.#"); boxH = br.height.ToString("0.#");
                    dxBox = ((a.x + b.x) / 2f - br.center.x).ToString("0.#");
                    dyBox = ((a.y + b.y) / 2f - br.center.y).ToString("0.#");
                    int n = 0;
                    foreach (var o in box.GetComponentsInChildren<Text>(false)) if (o.isActiveAndEnabled && !string.IsNullOrWhiteSpace(o.text) && o.color.a >= 0.05f) n++;
                    inBox = n.ToString();
                }
                string txt = t.text.Replace("\n", " / ").Replace("\t", " ");
                if (txt.Length > 40) txt = txt.Substring(0, 40) + "…";
                sb.Append(shot).Append('\t').Append(Path(t.transform)).Append('\t').Append(txt).Append('\t').Append(font.ToString("0.#")).Append('\t')
                  .Append(t.alignment).Append('\t').Append(lines).Append('\t').Append(r.width.ToString("0.#")).Append('\t').Append(r.height.ToString("0.#")).Append('\t')
                  .Append(ink.width.ToString("0.#")).Append('\t').Append(ink.height.ToString("0.#")).Append('\t')
                  .Append((ink.center.x - r.center.x).ToString("0.#")).Append('\t').Append((ink.center.y - r.center.y).ToString("0.#")).Append('\t')
                  .Append(boxPath).Append('\t').Append(boxW).Append('\t').Append(boxH).Append('\t').Append(dxBox).Append('\t').Append(dyBox).Append('\t').Append(inBox).Append('\t')
                  .Append(scale.ToString("0.##")).Append('\t').Append(Icon(t, ink, font)).Append('\n');
            }
            File.AppendAllText(file, sb.ToString());
        }

        /// <summary>
        /// 글자 바로 옆(같은 부모 아래, 세로로 겹치고 가로로 글자 크기의 1.5배 안)에 있는 아이콘 크기의 그림 중 가장 가까운 것과
        /// 가운데 높이가 얼마나 다른지: "이름 \t 높이 \t 사이 간격 \t 글자 가운데 − 아이콘 가운데" (글자 부모의 로컬 단위). 없으면 빈칸
        /// </summary>
        static string Icon(Text t, Rect ink, float font)
        {
            var parent = t.transform.parent as RectTransform;
            if (parent == null || t.cachedTextGenerator.lineCount != 1) return "\t\t\t";
            Vector3 a = parent.InverseTransformPoint(t.rectTransform.TransformPoint(new Vector3(ink.xMin, ink.yMin)));
            Vector3 b = parent.InverseTransformPoint(t.rectTransform.TransformPoint(new Vector3(ink.xMax, ink.yMax)));
            float k = Mathf.Abs(b.y - a.y) / Mathf.Max(0.01f, ink.height), f = font * k; // 글자 크기를 부모 단위로
            string best = null; float bestGap = float.MaxValue, bestH = 0f, bestDy = 0f;
            var c = new Vector3[4];
            foreach (Transform sib in parent)
            {
                if (sib == t.transform || !sib.gameObject.activeInHierarchy) continue;
                var g = sib.GetComponent<Graphic>();
                if (g == null || g is Text || !g.enabled || g.color.a < 0.05f) continue;
                ((RectTransform)sib).GetWorldCorners(c);
                Vector3 p0 = parent.InverseTransformPoint(c[0]), p1 = parent.InverseTransformPoint(c[2]);
                float h = Mathf.Abs(p1.y - p0.y), w = Mathf.Abs(p1.x - p0.x);
                if (h < f * 0.5f || h > f * 3.2f || w > f * 4f) continue; // 아이콘 크기만 (바탕 · 막대는 뺌)
                float y0 = Mathf.Min(p0.y, p1.y), y1 = Mathf.Max(p0.y, p1.y), x0 = Mathf.Min(p0.x, p1.x), x1 = Mathf.Max(p0.x, p1.x);
                if (Mathf.Min(y1, b.y) - Mathf.Max(y0, a.y) < Mathf.Min(h, b.y - a.y) * 0.4f) continue; // 같은 줄이 아님
                float gap = Mathf.Max(x0 - b.x, a.x - x1);
                if (gap > f * 1.5f || gap < -f * 0.5f) continue; // 멀거나 겹쳐 있음 (글자 뒤 바탕)
                if (gap < bestGap) { bestGap = gap; best = sib.name; bestH = h; bestDy = (a.y + b.y) / 2f - (y0 + y1) / 2f; }
            }
            return best == null ? "\t\t\t" : best + "\t" + bestH.ToString("0.#") + "\t" + bestGap.ToString("0.#") + "\t" + bestDy.ToString("0.#");
        }

        /// <summary>그려진 글리프 사각형 전체의 테두리 (글상자의 로컬 좌표). 빈칸 · 태그처럼 넓이가 없는 사각형은 뺌</summary>
        static bool Ink(Text t, out Rect ink, out int lines, out float font)
        {
            var gen = t.cachedTextGenerator;
            float ppu = Mathf.Max(0.0001f, t.pixelsPerUnit);
            font = t.fontSize;
            if (t.resizeTextForBestFit && gen.fontSizeUsedForBestFit > 0) font = gen.fontSizeUsedForBestFit / ppu;
            lines = gen.lineCount;
            IList<UIVertex> v = gen.verts;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i + 3 < v.Count; i += 4)
            {
                float qx0 = Mathf.Min(v[i].position.x, v[i + 2].position.x), qx1 = Mathf.Max(v[i].position.x, v[i + 2].position.x);
                float qy0 = Mathf.Min(v[i].position.y, v[i + 2].position.y), qy1 = Mathf.Max(v[i].position.y, v[i + 2].position.y);
                if (qx1 - qx0 < 0.01f || qy1 - qy0 < 0.01f) continue;
                x0 = Mathf.Min(x0, qx0); x1 = Mathf.Max(x1, qx1); y0 = Mathf.Min(y0, qy0); y1 = Mathf.Max(y1, qy1);
            }
            ink = default;
            if (x1 < x0) return false;
            float lift = t is View.MidText m ? m.Lift : 0f; // 가운데 정렬 글자는 그릴 때 올려 그림 (MidText)
            ink = Rect.MinMaxRect(x0 / ppu, y0 / ppu + lift, x1 / ppu, y1 / ppu + lift);
            return true;
        }

        static bool Shown(Transform tr)
        {
            for (var p = tr; p != null; p = p.parent)
            {
                var g = p.GetComponent<CanvasGroup>();
                if (g != null && g.alpha < 0.05f) return false;
            }
            return true;
        }

        static string Path(Transform t)
        {
            var parts = new List<string>();
            for (int i = 0; t != null && i < 5; i++, t = t.parent) parts.Insert(0, t.name);
            return string.Join("/", parts);
        }
    }
}
