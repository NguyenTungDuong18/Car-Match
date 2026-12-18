using UnityEngine;
using UnityEngine.UI;

namespace CarMatch.Game
{
    // Lớp hướng dẫn cầm tay nằm trong Canvas: vòng sáng nhịp đập quanh mục tiêu, ngón tay chỉ nhấn lặp,
    // và (khi bước khoá) phủ tối mọi thứ ngoài mục tiêu bằng 4 tấm tối + 1 ô vuông có lỗ tròn.
    // GameController gọi Point(...) mỗi frame; mọi hoạt ảnh dùng unscaledDeltaTime.
    public class HighlightMarker : MonoBehaviour
    {
        const float HandSize = 130f, HandTilt = 30f, HandBack = 46f, HandReach = 100f;   // cỡ tay (px), độ nghiêng, quãng tay lùi ra xa mục tiêu, bề ngang tay tràn ra phía phải
        static readonly Vector2 ShadowOffset = new Vector2(8f, -10f);
        GameConfig cfg;
        RectTransform layer, finger, shadow, ripple;
        Image rippleImg;
        Image hole, dimL, dimR, dimT, dimB, ringCircle, ringRect;
        Image[] dimSet, allImgs;           // tạo 1 lần ở Init: Apply/Hide chạy mỗi khung, không được `new[]` mỗi lần
        RectTransform[] handSet, allRects;
        Vector2 target, size, cur, curSize;
        bool shown, circle, dim, snap, hidden;
        float nudgeT, clock;

        public bool Visible => shown;
        public Vector2 TargetCanvas => target;       // vị trí mục tiêu (toạ độ Canvas) lần Point gần nhất
        public bool DimVisible => shown && dim;
        public bool FingerVisible => finger != null && finger.gameObject.activeSelf;
        public Vector2 FingerTip => cur;

        public void Init(GameConfig c)
        {
            cfg = c;
            layer = (RectTransform)transform;
            var black = Color.black;
            dimL = Box("DimL"); dimR = Box("DimR"); dimT = Box("DimT"); dimB = Box("DimB");
            hole = UiArt.NewImage("DimHole", layer, UiArt.Hole, black);
            ringCircle = UiArt.NewImage("RingCircle", layer, UiArt.Ring, c.highlightColor);
            ringRect = UiArt.NewImage("RingRect", layer, UiArt.RoundRing, c.highlightColor, true);
            rippleImg = UiArt.NewImage("FingerRipple", layer, UiArt.Ring, c.highlightColor);
            ripple = rippleImg.rectTransform;
            shadow = UiArt.NewImage("FingerShadow", layer, UiArt.Hand, new Color(0f, 0f, 0f, 0.25f)).rectTransform;
            finger = UiArt.NewImage("Finger", layer, UiArt.Hand, Color.white).rectTransform;
            dimSet = new[] { dimL, dimR, dimT, dimB, hole };
            allImgs = new[] { dimL, dimR, dimT, dimB, hole, ringCircle, ringRect };
            handSet = new[] { finger, shadow };
            allRects = new[] { finger, shadow, ripple };
            foreach (var rt in handSet) { rt.sizeDelta = Vector2.one * HandSize; rt.pivot = UiArt.HandPivot; }
            foreach (var im in allImgs) Center(im.rectTransform);
            Center(ripple); Center(shadow); Center(finger);
            Hide();
        }

        Image Box(string name) => UiArt.NewImage(name, layer, UiArt.White, Color.black);

        static void Center(RectTransform rt) { rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); }

        // Chỉ vào (pos, size) trong toạ độ Canvas (gốc ở giữa màn). circle = vòng tròn, ngược lại là khung bo góc. dim = phủ tối quanh mục tiêu.
        public void Point(Vector2 pos, Vector2 sz, bool isCircle, bool dimOthers)
        {
            if (!shown) { snap = true; clock = 0f; }
            shown = true; hidden = false; target = pos; size = sz; circle = isCircle; dim = dimOthers;
            if (snap) { cur = pos; curSize = sz; snap = false; }
            Apply(0f);
        }

        // Nhảy thẳng tới mục tiêu (khi camera/cửa sổ đổi cỡ, không trượt theo).
        public void Snap() { cur = target; curSize = size; }

        public void Hide()
        {
            shown = false;
            if (allImgs == null || hidden) return;   // GameController gọi Hide mỗi khung khi không có bước hướng dẫn: đã ẩn rồi thì thôi
            hidden = true;
            foreach (var im in allImgs) if (im != null) im.gameObject.SetActive(false);
            foreach (var rt in allRects) if (rt != null) rt.gameObject.SetActive(false);
        }

        // Chạm nhầm xe bị khoá: ngón tay nhún sang hai bên.
        public void Nudge() { nudgeT = cfg != null ? cfg.tutorialNudgeTime : 0.4f; }

        void Update()
        {
            if (!shown) return;
            Apply(Time.unscaledDeltaTime);
        }

        void Apply(float dt)
        {
            clock += dt;
            float k = 1f - Mathf.Exp(-cfg.guideGlideSpeed * dt);
            cur = Vector2.Lerp(cur, target, k);
            curSize = Vector2.Lerp(curSize, size, k);

            // vòng sáng nhịp đập
            float pulse = 1f + 0.07f * Mathf.Sin(clock * cfg.guidePulseSpeed);
            float cycle = Mathf.Repeat(clock, cfg.guideTapPeriod) / cfg.guideTapPeriod;
            float press = cycle < 0.45f ? Ease.InOut(cycle / 0.45f) : cycle < 0.6f ? 1f : 1f - Ease.InOut((cycle - 0.6f) / 0.4f);
            float flash = cycle >= 0.45f && cycle < 0.75f ? 1f - (cycle - 0.45f) / 0.3f : 0f;   // vòng loé lên lúc ngón chạm
            var ringCol = cfg.highlightColor; ringCol.a = 0.8f + 0.2f * Mathf.Sin(clock * cfg.guidePulseSpeed);
            var rsize = curSize * (pulse + 0.1f * flash);
            ringCircle.gameObject.SetActive(circle); ringRect.gameObject.SetActive(!circle);
            var ring = circle ? ringCircle : ringRect;
            ring.color = ringCol;
            ring.rectTransform.anchoredPosition = cur;
            ring.rectTransform.sizeDelta = circle ? Vector2.one * Mathf.Max(rsize.x, rsize.y) : rsize;

            // phủ tối quanh mục tiêu (khi bước khoá)
            bool showDim = dim && circle;
            foreach (var im in dimSet) im.gameObject.SetActive(showDim);
            if (showDim)
            {
                var col = new Color(0f, 0f, 0f, cfg.tutorialDimAlpha);
                float r = Mathf.Max(curSize.x, curSize.y) * 0.5f;
                var half = layer.rect.size * 0.5f;
                float x0 = cur.x - r, x1 = cur.x + r, y0 = cur.y - r, y1 = cur.y + r;
                hole.color = col; hole.rectTransform.anchoredPosition = cur; hole.rectTransform.sizeDelta = Vector2.one * r * 2f;
                Rect2(dimL, -half.x, -half.y, x0, half.y, col);
                Rect2(dimR, x1, -half.y, half.x, half.y, col);
                Rect2(dimT, x0, y1, x1, half.y, col);
                Rect2(dimB, x0, -half.y, x1, y0, col);
            }

            // ngón tay: đi vào từ phía dưới-phải mục tiêu (lật sang trái nếu sắp tràn mép), chúc xuống nhấn, rút lại, lặp lại
            bool flip = cur.x + HandReach > layer.rect.width * 0.5f;
            float sx = flip ? -1f : 1f, tilt = HandTilt * sx;
            var back = new Vector2(Mathf.Sin(tilt * Mathf.Deg2Rad), -Mathf.Cos(tilt * Mathf.Deg2Rad));   // hướng từ đầu ngón về phía cổ tay
            float shake = nudgeT > 0f ? Mathf.Sin((cfg.tutorialNudgeTime - nudgeT) * 60f) * 22f * (nudgeT / cfg.tutorialNudgeTime) : 0f;
            nudgeT = Mathf.Max(0f, nudgeT - dt);
            var tip = cur + back * (HandBack * (1f - press)) + new Vector2(shake, 0f);
            float sc = 1f - 0.1f * press;
            finger.gameObject.SetActive(true); shadow.gameObject.SetActive(true);
            finger.anchoredPosition = tip;
            shadow.anchoredPosition = tip + ShadowOffset;
            foreach (var rt in handSet) { rt.localScale = new Vector3(sx * sc, sc, 1f); rt.localRotation = Quaternion.Euler(0f, 0f, tilt); }

            // gợn sóng nở từ đầu ngón ngay lúc chạm (cycle 0.45), rồi mờ dần
            float rp = (cycle - 0.45f) / 0.4f;
            bool rippling = rp >= 0f && rp < 1f;
            ripple.gameObject.SetActive(rippling);
            if (rippling)
            {
                float e = 1f - (1f - rp) * (1f - rp);
                ripple.anchoredPosition = cur + new Vector2(shake, 0f);
                ripple.sizeDelta = Vector2.one * Mathf.Lerp(30f, 170f, e);
                var rc = cfg.highlightColor; rc.a = 0.9f * (1f - rp);
                rippleImg.color = rc;
            }
        }

        static void Rect2(Image im, float x0, float y0, float x1, float y1, Color col)
        {
            im.color = col;
            im.rectTransform.anchoredPosition = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
            im.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, x1 - x0), Mathf.Max(0f, y1 - y0));
        }
    }
}
