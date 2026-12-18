using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CarMatch.Game
{
    // Hình vẽ nhỏ dùng chung cho hướng dẫn (đều dựng bằng UiArt, không ảnh ngoài).
    static class TutorialArt
    {
        public static Image Pic(Transform parent, string name, Sprite s, Color c, Vector2 size, bool sliced = false, float ppum = 1f)
        {
            var im = UiArt.NewImage(name, parent, s, c, sliced);
            var rt = im.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            if (sliced) im.pixelsPerUnitMultiplier = ppum;
            return im;
        }

        // Xe nhìn ngang (mũi bên phải), thân tô màu `tint`. Trả về khung chứa (có CanvasGroup để mờ cả xe).
        public static RectTransform Car(Transform parent, string name, Color tint, float width)
        {
            var rt = UiArt.NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, width * 0.5f);
            rt.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            foreach (var (n, sp, col) in new[] { ("Body", UiArt.CarBody, tint), ("Detail", UiArt.CarDetail, Color.white) })
            {
                var im = UiArt.NewImage(n, rt, sp, col);
                im.rectTransform.anchorMin = Vector2.zero; im.rectTransform.anchorMax = Vector2.one;
                im.rectTransform.offsetMin = im.rectTransform.offsetMax = Vector2.zero;
            }
            return rt;
        }

        public static void SetTint(RectTransform car, Color tint) => car.Find("Body").GetComponent<Image>().color = tint;

        public static void SetAlpha(Image im, float a) { var c = im.color; c.a = a; im.color = c; }

        public static void Put(RectTransform rt, Vector2 pos, float scale = 1f, float rot = 0f)
        {
            rt.anchoredPosition = pos; rt.localScale = new Vector3(scale, scale, 1f); rt.localEulerAngles = new Vector3(0f, 0f, rot);
        }
    }

    // Gợi ý vẽ ngay trên bàn (lớp UI bám toạ độ màn hình do GameController tính mỗi frame):
    //  path    : dãy mũi tên sáng chạy từ mũi xe tới mép lưới
    //  blocked : mũi tên chạy tới sát vật chặn đầu tiên, tại đó dấu X đỏ nhịp đập
    //  barrier : huy hiệu "số bộ còn thiếu x 3 xe" nằm trên rào
    // Mọi hoạt ảnh dùng unscaledTime. Không nhận chạm (raycastTarget = false).
    public class TutorialHints : MonoBehaviour
    {
        const int MaxChevrons = 12;
        static readonly Color ChevronColor = new Color(1f, 0.9f, 0.2f);

        RectTransform layer;
        Font font;
        readonly List<Image> chevrons = new List<Image>();
        Image cross;
        RectTransform badge, badgeTail;
        Text badgeNum;
        RectTransform[] badgeCars;
        int chevCount;
        float badgeBase = 1f;
        float chevSize, crossSize;

        public string Kind { get; private set; } = "";
        public int ChevronCount => chevCount;
        public bool CrossVisible => cross != null && cross.gameObject.activeSelf;
        public bool BadgeVisible => badge != null && badge.gameObject.activeSelf;
        public int BadgeNumber { get; private set; }
        public Vector2 BadgePosition => badge.anchoredPosition;
        public const float BadgeW = 330f, BadgeH = 96f, BadgeTail = 26f;   // cỡ huy hiệu + phần mũi nhọn nhô ra ngoài (px Canvas)
        public Rect BadgeRect => new Rect(badge.anchoredPosition - badgeSize * 0.5f, badgeSize);   // chữ nhật huy hiệu (không tính mũi nhọn), toạ độ Canvas
        Vector2 badgeSize = new Vector2(BadgeW, BadgeH);

        public void Init(Font f)
        {
            font = f; layer = (RectTransform)transform;
            cross = TutorialArt.Pic(layer, "Cross", UiArt.Cross, Color.white, Vector2.one * 100f);
            BuildBadge();
            Clear();
        }

        void BuildBadge()
        {
            // mũi nhọn: hình thoi kem chui dưới huy hiệu, chỉ nửa nhô ra thấy được (tạo trước huy hiệu để nằm dưới)
            badgeTail = TutorialArt.Pic(layer, "BarrierBadgeTail", UiArt.White, UiTheme.CreamEdge, Vector2.one * (BadgeTail * 1.4f)).rectTransform;
            badgeTail.localEulerAngles = new Vector3(0f, 0f, 45f);
            var tsh = badgeTail.gameObject.AddComponent<Shadow>(); tsh.effectColor = UiTheme.ShadowColor; tsh.effectDistance = new Vector2(0f, -UiTheme.ShadowDrop);
            // huy hiệu = khung viền kem đậm (bo 36) + mặt kem inset 4px + bóng cứng lệch xuống; mũi nhọn cùng màu viền
            badge = TutorialArt.Pic(layer, "BarrierBadge", UiArt.Round, UiTheme.CreamEdge, new Vector2(330f, 96f), true, UiTheme.Ppum(UiTheme.RadButton)).rectTransform;
            var edge = TutorialArt.Pic(badge, "Inner", UiArt.Round, UiTheme.Cream, new Vector2(322f, 88f), true, UiTheme.Ppum(UiTheme.RadButton - 4f));
            edge.rectTransform.anchorMin = Vector2.zero; edge.rectTransform.anchorMax = Vector2.one; edge.rectTransform.offsetMin = new Vector2(4f, 4f); edge.rectTransform.offsetMax = new Vector2(-4f, -4f);
            var sh = badge.gameObject.AddComponent<Shadow>(); sh.effectColor = UiTheme.ShadowColor; sh.effectDistance = new Vector2(0f, -UiTheme.ShadowDrop);
            var circle = TutorialArt.Pic(badge, "NumCircle", UiArt.Circle, UiTheme.Gold, Vector2.one * 70f);
            TutorialArt.Put(circle.rectTransform, new Vector2(-122f, 0f));
            badgeNum = UiArt.NewText("Num", circle.transform, font, "1", 52, UiTheme.Ink);
            badgeNum.rectTransform.anchorMin = Vector2.zero; badgeNum.rectTransform.anchorMax = Vector2.one;
            badgeNum.rectTransform.offsetMin = badgeNum.rectTransform.offsetMax = Vector2.zero;
            var times = UiArt.NewText("Times", badge, font, "x", 44, UiTheme.InkSoft);
            times.rectTransform.anchorMin = times.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            times.rectTransform.sizeDelta = new Vector2(40f, 60f); times.rectTransform.anchoredPosition = new Vector2(-66f, 2f);
            badgeCars = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                badgeCars[i] = TutorialArt.Car(badge, "Car" + i, Color.white, 58f);
                badgeCars[i].anchoredPosition = new Vector2(-8f + i * 62f, 0f);
            }
        }

        bool cleared;   // GameController gọi Clear mỗi khung khi không có gợi ý: đã trống thì thôi

        public void Clear()
        {
            if (cleared && badge != null) return;
            cleared = true;
            Kind = ""; chevCount = 0; BadgeNumber = 0;
            foreach (var c in chevrons) c.gameObject.SetActive(false);
            if (cross != null) cross.gameObject.SetActive(false);
            if (badge != null) { badge.gameObject.SetActive(false); badgeTail.gameObject.SetActive(false); }
        }

        // kind = path | blocked. Chevron i nằm ở pos[i] (toạ độ Canvas), xoay theo ang[i] (độ), cỡ `size`. Có X thì đặt ở crossAt.
        public void ShowRoute(string kind, IList<Vector2> pos, IList<float> ang, float size, bool hasCross, Vector2 crossAt)
        {
            Kind = kind; cleared = false;
            if (badge != null) { badge.gameObject.SetActive(false); badgeTail.gameObject.SetActive(false); }
            chevCount = Mathf.Min(pos.Count, MaxChevrons); chevSize = size;
            while (chevrons.Count < chevCount)
            {
                var im = TutorialArt.Pic(layer, "Chevron", UiArt.ArrowRight, ChevronColor, Vector2.one * 100f);
                var o = im.gameObject.AddComponent<Outline>(); o.effectColor = UiTheme.GoldEdge; o.effectDistance = new Vector2(3f, -3f);
                chevrons.Add(im);
            }
            for (int i = 0; i < chevrons.Count; i++)
            {
                bool on = i < chevCount;
                chevrons[i].gameObject.SetActive(on);
                if (!on) continue;
                chevrons[i].rectTransform.anchoredPosition = pos[i];
                chevrons[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, ang[i]);
            }
            crossSize = size * 1.25f;
            cross.gameObject.SetActive(hasCross);
            if (hasCross) cross.rectTransform.anchoredPosition = crossAt;
        }

        // Huy hiệu "n x 3 xe" tâm `pos` (toạ độ Canvas), thu theo `scale`; mũi nhọn nằm trên cạnh huy hiệu gần `pointAt` nhất (vị trí rào) và chỉ về phía đó.
        public void ShowBarrier(Vector2 pos, int setsLeft, Color carColor, Vector2 pointAt, float scale = 1f)
        {
            Kind = "barrier"; cleared = false; chevCount = 0; BadgeNumber = Mathf.Max(0, setsLeft);
            foreach (var c in chevrons) c.gameObject.SetActive(false);
            cross.gameObject.SetActive(false);
            badge.gameObject.SetActive(true); badgeTail.gameObject.SetActive(true);
            badge.anchoredPosition = pos;
            badgeBase = scale;
            badgeSize = new Vector2(BadgeW, BadgeH) * scale;
            var half = badgeSize * 0.5f;
            var d = pointAt - pos;
            Vector2 e = Mathf.Abs(d.x) * half.y > Mathf.Abs(d.y) * half.x
                ? new Vector2(Mathf.Sign(d.x) * half.x, Mathf.Clamp(d.y, -half.y * 0.6f, half.y * 0.6f))
                : new Vector2(Mathf.Clamp(d.x, -half.x * 0.7f, half.x * 0.7f), Mathf.Sign(d.y) * half.y);
            badgeTail.anchoredPosition = pos + e;
            badgeNum.text = BadgeNumber.ToString();
            foreach (var c in badgeCars) TutorialArt.SetTint(c, carColor);
        }

        void Update()
        {
            float t = Time.unscaledTime;
            if (chevCount > 0)
            {
                float head = Mathf.Repeat(t * 2.6f, chevCount + 2.5f);   // đầu sóng sáng chạy dọc đường đi rồi lặp lại
                for (int i = 0; i < chevCount; i++)
                {
                    float a = Mathf.Clamp01(1f - Mathf.Abs(i - head) / 1.8f);
                    TutorialArt.SetAlpha(chevrons[i], 0.5f + 0.5f * a);
                    chevrons[i].rectTransform.sizeDelta = Vector2.one * chevSize * (0.85f + 0.25f * a);
                }
            }
            if (CrossVisible) { float s = 1f + 0.14f * Mathf.Sin(t * 8f); cross.rectTransform.sizeDelta = Vector2.one * crossSize * s; }
            if (BadgeVisible) { float s = badgeBase * (1f + 0.04f * Mathf.Sin(t * 5f)); badge.localScale = new Vector3(s, s, 1f); }
        }
    }
}
