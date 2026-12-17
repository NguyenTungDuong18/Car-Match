using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CarMatch.Game
{
    // Đồng hồ chỗ bãi chờ: hàng chấm (1 chấm / 1 chỗ) nằm sát bãi chờ, lấp theo số xe đang trong bãi.
    // Còn 2 chỗ: chấm cam. Còn 1 chỗ (hoặc đầy): chấm đỏ + nhịp đập. GameController gọi Show(...) mỗi frame với toạ độ màn hình.
    // Không nhận chạm (raycastTarget = false) nên không chặn việc chạm xe.
    public class BankMeter : MonoBehaviour
    {
        class Dot { public Image back, rim, fill; public float k; }

        public const int StateNormal = 0, StateWarn = 1, StateDanger = 2;
        static readonly Color RimColor = new Color(UiTheme.Cream.r, UiTheme.Cream.g, UiTheme.Cream.b, 0.85f);
        readonly List<Dot> dots = new List<Dot>();
        RectTransform layer;
        int total;
        float pulse;

        public bool Visible { get; private set; }
        public int Total => Visible ? total : 0;
        public int Filled { get; private set; }
        public int State { get; private set; }
        public float DotSize { get; private set; }
        public Vector2 DotPosition(int i) => dots[i].back.rectTransform.anchoredPosition;

        public void Init() { layer = (RectTransform)transform; Hide(); }

        public void Hide()
        {
            Visible = false; total = 0; Filled = 0; State = StateNormal;
            foreach (var d in dots) d.back.gameObject.SetActive(false);
        }

        // centers[i] = tâm chấm thứ i (toạ độ Canvas), diameter = đường kính, filled = số xe trong bãi, size = số chỗ.
        public void Show(IList<Vector2> centers, float diameter, int filled, int size)
        {
            Visible = true; total = size; Filled = Mathf.Clamp(filled, 0, size); DotSize = diameter;
            int left = size - Filled;
            State = left <= 1 ? StateDanger : left == 2 ? StateWarn : StateNormal;
            while (dots.Count < size) dots.Add(NewDot());
            for (int i = 0; i < dots.Count; i++)
            {
                var d = dots[i];
                bool on = i < size;
                d.back.gameObject.SetActive(on);
                if (!on) continue;
                d.back.rectTransform.anchoredPosition = centers[i];
                d.back.rectTransform.sizeDelta = Vector2.one * diameter;
            }
        }

        Dot NewDot()
        {
            var d = new Dot();
            d.back = UiArt.NewImage("Dot", layer, UiArt.Circle, new Color(UiTheme.Bar.r, UiTheme.Bar.g, UiTheme.Bar.b, 0.7f));
            d.back.rectTransform.anchorMin = d.back.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            d.rim = UiArt.NewImage("Rim", d.back.transform, UiArt.Ring, RimColor);
            d.fill = UiArt.NewImage("Fill", d.back.transform, UiArt.Circle, Color.white);
            foreach (var im in new[] { d.rim, d.fill })
            {
                im.rectTransform.anchorMin = Vector2.zero; im.rectTransform.anchorMax = Vector2.one;
                im.rectTransform.offsetMin = im.rectTransform.offsetMax = Vector2.zero;
            }
            d.fill.rectTransform.anchorMin = new Vector2(0.14f, 0.14f); d.fill.rectTransform.anchorMax = new Vector2(0.86f, 0.86f);
            return d;
        }

        void Update()
        {
            if (!Visible) return;
            float dt = Time.unscaledDeltaTime;
            pulse += dt;
            var col = State == StateDanger ? UiTheme.Red : State == StateWarn ? UiTheme.Orange : UiTheme.Cream;
            float beat = State == StateDanger ? 1f + 0.16f * Mathf.Sin(pulse * 9f) : 1f;
            for (int i = 0; i < total; i++)
            {
                var d = dots[i];
                d.k = Mathf.MoveTowards(d.k, i < Filled ? 1f : 0f, dt * 8f);   // chấm lấp/rỗng có nảy nhẹ
                float s = d.k <= 0f ? 0f : Mathf.Lerp(0.3f, 1f, Ease.OutCubic(d.k)) * beat;
                d.fill.rectTransform.localScale = new Vector3(s, s, 1f);
                d.fill.color = col;
                bool danger = State == StateDanger;
                d.rim.color = danger ? new Color(UiTheme.Red.r, UiTheme.Red.g, UiTheme.Red.b, 0.5f + 0.5f * Mathf.Sin(pulse * 9f)) : RimColor;
                d.back.rectTransform.localScale = Vector3.one * (danger ? beat : 1f);
            }
        }
    }
}
