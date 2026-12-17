using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CarMatch.Game
{
    // TutorialPicto nằm file riêng (scene tham chiếu script theo file; class phụ trong file khác tên dễ thành "missing script" khi Library đổi).
    // Hình minh hoạ động trong hộp hướng dẫn (thay câu dài): lặp vòng 2 giây theo thời gian không bị co.
    // kind = path | match3 | bankFull | blocked | barrier. Mỗi kind dựng sẵn các hình trong "Stage" và một hàm tick(u), u = 0..1 trong vòng.
    public class TutorialPicto : MonoBehaviour
    {
        public const float Period = 2f;
        Font font;
        RectTransform root, stage;
        CanvasGroup stageGroup;
        System.Action<float> tick;
        float freeze = -1f, t0;

        public string Kind { get; private set; } = "";
        public float Loop { get; private set; }
        public int ElementCount => stage != null ? stage.childCount : 0;

        public void Init(Font f) { font = f; root = (RectTransform)transform; }

        // Đứng yên ở điểm u của vòng (dùng cho chụp ảnh); -1 = chạy lại bình thường.
        public void FreezeAt(float u) { freeze = u; }

        public void Show(string kind, Color a, Color b, bool blockerIsBarrier)
        {
            if (stage != null) { stage.gameObject.SetActive(false); Destroy(stage.gameObject); }
            stage = null; tick = null; Kind = "";
            if (string.IsNullOrEmpty(kind)) return;
            stage = UiArt.NewRect("Stage", root);
            stage.anchorMin = Vector2.zero; stage.anchorMax = Vector2.one; stage.offsetMin = stage.offsetMax = Vector2.zero;
            stageGroup = stage.gameObject.AddComponent<CanvasGroup>();
            switch (kind)
            {
                case "path": BuildPath(a); break;
                case "match3": BuildMatch3(a); break;
                case "bankFull": BuildBankFull(); break;
                case "blocked": BuildBlocked(a, b, blockerIsBarrier); break;
                case "barrier": BuildBarrier(a); break;
                default: Destroy(stage.gameObject); stage = null; return;
            }
            Kind = kind; t0 = Time.unscaledTime; Loop = 0f;
            tick(0f);
        }

        void Update()
        {
            if (tick == null) return;
            Loop = freeze >= 0f ? freeze : Mathf.Repeat(Time.unscaledTime - t0, Period) / Period;
            stageGroup.alpha = Mathf.Min(K(Loop, 0f, 0.05f), 1f - K(Loop, 0.94f, 1f));   // mờ vào/ra ở mép vòng để lặp không giật
            tick(Loop);
        }

        static float K(float u, float a, float b) => Mathf.Clamp01((u - a) / (b - a));

        // ----- phần tử dùng chung -----

        (Image back, Image fill) Slot(Vector2 pos, Vector2 size)
        {
            var back = TutorialArt.Pic(stage, "Slot", UiArt.Round, new Color(0.40f, 0.30f, 0.22f, 0.42f), size, true, 2.5f);
            TutorialArt.Put(back.rectTransform, pos);
            var fill = TutorialArt.Pic(back.transform, "Fill", UiArt.Round, Color.clear, size - Vector2.one * 8f, true, 2.5f);
            fill.rectTransform.anchoredPosition = Vector2.zero;
            return (back, fill);
        }

        // Nổ sao: ngôi sao vàng to ra + vòng sáng nở + 6 tia sao nhỏ bay ra.
        class Burst
        {
            readonly Image star, ring; readonly Image[] sparks = new Image[6];
            public Burst(Transform parent)
            {
                ring = TutorialArt.Pic(parent, "BurstRing", UiArt.Ring, Color.white, Vector2.one * 60f);
                star = TutorialArt.Pic(parent, "BurstStar", UiArt.Star, UiTheme.StarOn, Vector2.one * 60f);
                for (int i = 0; i < sparks.Length; i++) sparks[i] = TutorialArt.Pic(parent, "Spark", UiArt.Star, i % 2 == 0 ? Color.white : UiTheme.Gold, Vector2.one * 26f);
                Set(Vector2.zero, 0f, 100f);
            }

            public void Set(Vector2 c, float p, float size)
            {
                bool on = p > 0f && p < 1f;
                star.gameObject.SetActive(on); ring.gameObject.SetActive(on);
                foreach (var s in sparks) s.gameObject.SetActive(on);
                if (!on) return;
                float grow = Ease.OutCubic(p * 1.5f);
                star.rectTransform.anchoredPosition = c;
                star.rectTransform.sizeDelta = Vector2.one * size * (0.35f + 0.85f * grow);
                star.rectTransform.localEulerAngles = new Vector3(0f, 0f, p * 50f);
                TutorialArt.SetAlpha(star, 1f - K(p, 0.55f, 1f));
                ring.rectTransform.anchoredPosition = c;
                ring.rectTransform.sizeDelta = Vector2.one * size * (0.4f + 1.5f * Ease.OutCubic(p));
                TutorialArt.SetAlpha(ring, (1f - p) * 0.85f);
                for (int i = 0; i < sparks.Length; i++)
                {
                    float ang = (15f + 60f * i) * Mathf.Deg2Rad;
                    float d = size * (0.3f + 0.75f * Ease.OutCubic(p));
                    sparks[i].rectTransform.anchoredPosition = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * d;
                    sparks[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, p * 120f);
                    sparks[i].rectTransform.sizeDelta = Vector2.one * 26f * (1f - 0.4f * p);
                    TutorialArt.SetAlpha(sparks[i], 1f - K(p, 0.4f, 1f));
                }
            }
        }

        // ----- từng hình -----

        // xe (đúng màu) chạy theo mũi tên -> thu nhỏ rồi lấp vào ô đầu tiên của bãi
        void BuildPath(Color col)
        {
            var slots = new (Image back, Image fill)[3];
            for (int i = 0; i < 3; i++) slots[i] = Slot(new Vector2(62f + 34f * i, -4f), new Vector2(30f, 48f));
            var chev = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                chev[i] = TutorialArt.Pic(stage, "Arrow", UiArt.ArrowRight, UiTheme.Orange, Vector2.one * 42f);
                TutorialArt.Put(chev[i].rectTransform, new Vector2(-46f + 32f * i, -4f));
            }
            var car = TutorialArt.Car(stage, "Car", col, 92f);
            tick = u =>
            {
                float k = Ease.InOut(K(u, 0.1f, 0.58f));
                TutorialArt.Put(car, new Vector2(Mathf.Lerp(-108f, 62f, k), -4f), Mathf.Lerp(1f, 0.4f, k));
                car.GetComponent<CanvasGroup>().alpha = u < 0.58f ? 1f : 0f;
                float h = Mathf.Repeat(u * 4f, 4f);
                for (int i = 0; i < 3; i++) TutorialArt.SetAlpha(chev[i], 0.25f + 0.75f * Mathf.Clamp01(1f - Mathf.Abs(i + 0.5f - h)));
                float f = K(u, 0.58f, 0.68f);
                slots[0].fill.color = f > 0f ? col : Color.clear;
                float pop = 0.5f + 0.5f * Ease.OutCubic(f); if (f >= 1f) pop = 1f;
                TutorialArt.Put(slots[0].fill.rectTransform, Vector2.zero, pop);
            };
        }

        // 3 xe cùng màu trượt sát nhau -> nổ thành sao
        void BuildMatch3(Color col)
        {
            var cars = new RectTransform[3];
            for (int i = 0; i < 3; i++) cars[i] = TutorialArt.Car(stage, "Car" + i, col, 76f);
            var burst = new Burst(stage);
            float[] x0 = { -113f, 0f, 113f }, x1 = { -77f, 0f, 77f };
            tick = u =>
            {
                float k = Ease.InOut(K(u, 0.06f, 0.4f));
                float pulse = 1f + 0.18f * Mathf.Sin(K(u, 0.4f, 0.52f) * Mathf.PI);
                for (int i = 0; i < 3; i++)
                {
                    TutorialArt.Put(cars[i], new Vector2(Mathf.Lerp(x0[i], x1[i], k), -6f), pulse);
                    cars[i].GetComponent<CanvasGroup>().alpha = u < 0.54f ? 1f : 0f;
                }
                burst.Set(new Vector2(0f, -6f), K(u, 0.54f, 1f), 92f);
            };
        }

        // 7 ô lần lượt đầy, ô cuối đỏ + dấu X (đầy = thua)
        void BuildBankFull()
        {
            var colors = new[] { UiTheme.Blue, UiTheme.Gold, UiTheme.Green, new Color(1f, 0.5f, 0.76f), UiTheme.Purple, UiTheme.Orange, UiTheme.Red };
            var slots = new (Image back, Image fill)[7];
            for (int i = 0; i < 7; i++) slots[i] = Slot(new Vector2((i - 3) * 42f, -30f), new Vector2(34f, 50f));
            var cross = TutorialArt.Pic(stage, "Cross", UiArt.Cross, Color.white, Vector2.one * 70f);
            TutorialArt.Put(cross.rectTransform, new Vector2(0f, 38f));
            tick = u =>
            {
                float danger = K(u, 0.62f, 0.7f);
                for (int i = 0; i < 7; i++)
                {
                    float f = K(u, 0.06f + i * 0.08f, 0.12f + i * 0.08f);
                    slots[i].fill.color = f > 0f ? colors[i] : Color.clear;
                    float s = 0.4f + 0.6f * Ease.OutCubic(f);
                    if (i == 6 && danger > 0f) s *= 1f + 0.1f * Mathf.Sin(u * 36f);
                    TutorialArt.Put(slots[i].fill.rectTransform, Vector2.zero, f > 0f ? s : 0f);
                    slots[i].back.color = Color.Lerp(new Color(0.40f, 0.30f, 0.22f, 0.42f), new Color(UiTheme.Red.r, UiTheme.Red.g, UiTheme.Red.b, 0.6f), danger);
                }
                float p = K(u, 0.64f, 0.76f);
                TutorialArt.Put(cross.rectTransform, new Vector2(0f, 38f), p <= 0f ? 0f : (0.3f + 0.7f * Ease.OutCubic(p)) * (1f + 0.1f * Mathf.Sin(u * 30f)));
            };
        }

        // xe chạy tới xe khác (hoặc rào), giật lại, dấu X
        void BuildBlocked(Color a, Color b, bool barrier)
        {
            RectTransform other;
            if (barrier)
            {
                var bi = TutorialArt.Pic(stage, "Barrier", UiArt.Barrier, Color.white, new Vector2(92f, 46f));
                other = bi.rectTransform;
            }
            else other = TutorialArt.Car(stage, "Blocker", b, 92f);
            var car = TutorialArt.Car(stage, "Car", a, 92f);
            var cross = TutorialArt.Pic(stage, "Cross", UiArt.Cross, Color.white, Vector2.one * 62f);
            tick = u =>
            {
                float run = u < 0.42f ? Ease.InQuad(K(u, 0.08f, 0.42f)) : 1f - 0.45f * Ease.OutCubic(K(u, 0.42f, 0.7f));
                TutorialArt.Put(car, new Vector2(Mathf.Lerp(-112f, -40f, run), -8f));
                float shake = u > 0.42f ? Mathf.Sin((u - 0.42f) * 110f) * 6f * (1f - K(u, 0.42f, 0.62f)) : 0f;
                TutorialArt.Put(other, new Vector2(52f + shake, -8f));
                float p = K(u, 0.42f, 0.54f);
                TutorialArt.Put(cross.rectTransform, new Vector2(6f, 44f), p <= 0f ? 0f : (0.3f + 0.7f * Ease.OutCubic(p)) * (1f + 0.1f * Mathf.Sin(u * 30f)));
            };
        }

        // rào + số bộ cần -> 3 xe nổ -> số về 0, rào nâng lên
        void BuildBarrier(Color col)
        {
            var bar = UiArt.NewRect("BarrierGroup", stage);
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0.5f); bar.sizeDelta = new Vector2(104f, 52f);
            var barGroup = bar.gameObject.AddComponent<CanvasGroup>();
            var img = TutorialArt.Pic(bar, "Barrier", UiArt.Barrier, Color.white, new Vector2(104f, 52f));
            var circle = TutorialArt.Pic(bar, "NumCircle", UiArt.Circle, UiTheme.Gold, Vector2.one * 46f);
            var num = UiArt.NewText("Num", circle.transform, font, "1", 36, UiTheme.Ink);
            num.rectTransform.anchorMin = Vector2.zero; num.rectTransform.anchorMax = Vector2.one;
            num.rectTransform.offsetMin = num.rectTransform.offsetMax = Vector2.zero;
            var cars = new RectTransform[3];
            for (int i = 0; i < 3; i++) cars[i] = TutorialArt.Car(stage, "Car" + i, col, 44f);
            var burst = new Burst(stage);
            float[] x0 = { 26f, 86f, 140f }, x1 = { 42f, 86f, 130f };
            tick = u =>
            {
                float k = Ease.InOut(K(u, 0.05f, 0.36f));
                float pulse = 1f + 0.2f * Mathf.Sin(K(u, 0.36f, 0.48f) * Mathf.PI);
                for (int i = 0; i < 3; i++)
                {
                    TutorialArt.Put(cars[i], new Vector2(Mathf.Lerp(x0[i], x1[i], k), -8f), pulse);
                    cars[i].GetComponent<CanvasGroup>().alpha = u < 0.5f ? 1f : 0f;
                }
                burst.Set(new Vector2(86f, -8f), K(u, 0.5f, 0.86f), 84f);
                num.text = u < 0.54f ? "1" : "0";
                float lift = Ease.InOut(K(u, 0.6f, 0.84f));
                TutorialArt.Put(bar, new Vector2(-92f, -8f + 46f * lift));
                barGroup.alpha = 1f - 0.75f * lift;
            };
        }
    }
}
