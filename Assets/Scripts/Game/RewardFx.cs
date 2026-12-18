using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CarMatch.Game
{
    // Hiệu ứng thưởng trên Canvas: chữ khen bật lên, pháo giấy bắn từ 2 góc, toast thành tựu xếp hàng.
    // Mọi hoạt ảnh dùng unscaledDeltaTime. Toàn bộ đối tượng con tạo lúc chạy và đặt dưới chính object này (stretch toàn màn).
    public class RewardFx : MonoBehaviour
    {
        class Pop { public Text text; public float age, life, rise, size; public Vector2 start; }
        class Piece { public RectTransform rt; public Image img; public Vector2 vel; public float age, life, delay, spin; public Color color; }

        GameConfig cfg;
        Font font;
        RectTransform layer;
        readonly List<Pop> pops = new List<Pop>();
        readonly List<Piece> pieces = new List<Piece>();
        readonly Queue<string> queue = new Queue<string>();

        // toast
        RectTransform toast, toastTrophy;
        Text toastHead, toastName;
        Image[] sparks;
        string toastId;
        float toastT = -1f;           // < 0: không có toast đang hiện
        Vector2 toastHidden, toastShown;
        public System.Func<bool> ToastAtBottom;   // GameUI: true khi bảng Thắng/Thua đang hiện -> toast trượt từ đáy lên, không đè thanh HUD / ruy băng bảng

        public int ActivePops => pops.Count;
        public int ActivePieces => pieces.Count;
        public bool ToastVisible => toastT >= 0f;
        public int ToastsPending => queue.Count;
        public string ToastId => toastT >= 0f ? toastId : null;
        public string ToastTitle => toastHead != null ? toastHead.text : null;
        public string ToastName => toastName != null ? toastName.text : null;
        public int ToastsShownTotal { get; private set; }
        public bool ToastFromBottom => toast != null && toast.anchorMin.y < 0.5f;   // test: toast đang/đã trượt từ đáy (bảng Thắng/Thua đang hiện)

        public void Init(GameConfig c, Font f)
        {
            cfg = c; font = f; layer = (RectTransform)transform;
            BuildToast();
        }

        // ---------------- chữ khen ----------------

        public void Praise(string text, Vector2 canvasPos, Color color, float scale = 1f)
        {
            var t = UiArt.NewText("Praise", layer, font, text, Mathf.RoundToInt(cfg.praiseFontSize * scale), color);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(900, 200);
            float maxW = layer.rect.width * 0.92f;
            while (t.fontSize > 40 && t.preferredWidth > maxW) t.fontSize -= 4;   // chữ khen dài tự thu nhỏ cho vừa màn hình
            var o = t.gameObject.AddComponent<Outline>();   // viền 4px cùng tông (tối hơn) với màu chữ, không viền xanh đen; 1 lớp bóng cứng lệch xuống
            o.effectColor = Color.Lerp(UiTheme.Darker(color, 0.45f), UiTheme.Ink, 0.5f); o.effectDistance = new Vector2(4f, -4f);   // tối hơn màu chữ, ngả nâu để rõ trên nền sáng
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = UiTheme.ShadowColor; sh.effectDistance = new Vector2(0f, -7f);
            t.rectTransform.anchoredPosition = canvasPos;
            t.rectTransform.localScale = Vector3.zero;
            pops.Add(new Pop { text = t, life = cfg.praiseDuration, start = canvasPos, rise = cfg.praiseRise * (0.8f + 0.2f * scale) });
        }

        // ---------------- pháo giấy ----------------

        // Bắn từ hai góc dưới của màn hình chéo vào giữa, màu lấy từ palette xe.
        public void Confetti()
        {
            var half = layer.rect.size * 0.5f;
            var cols = new List<Color>();
            foreach (var e in cfg.palette) cols.Add(e.color);
            if (cols.Count == 0) cols.Add(Color.yellow);
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < cfg.confettiPerSide; i++)
                {
                    float dirX = side == 0 ? 1f : -1f;
                    float ang = Random.Range(50f, 82f) * Mathf.Deg2Rad;
                    float spd = Random.Range(1300f, 2300f);
                    var img = UiArt.NewImage("Confetti", layer, UiArt.White, Color.white);
                    var rt = img.rectTransform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(Random.Range(14f, 24f), Random.Range(22f, 38f));
                    rt.anchoredPosition = new Vector2(-dirX * half.x * 0.98f, -half.y * 0.9f);
                    var col = cols[Random.Range(0, cols.Count)];
                    img.color = new Color(col.r, col.g, col.b, 0f);
                    pieces.Add(new Piece
                    {
                        rt = rt, img = img, color = col,
                        vel = new Vector2(dirX * Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd),
                        life = cfg.confettiLife * Random.Range(0.8f, 1.1f), delay = Random.Range(0f, 0.35f),
                        spin = Random.Range(-540f, 540f),
                    });
                }
        }

        // ---------------- toast thành tựu ----------------

        public void Toast(string id) { queue.Enqueue(id); }

        void BuildToast()
        {
            // thẻ toast: viền vàng 4px (khung ngoài) + nền xanh đậm của thanh HUD (khung trong), bo 48, bóng cứng lệch xuống
            toast = UiArt.NewImage("Toast", layer, UiArt.Round, UiTheme.GoldEdge, true).rectTransform;
            toast.GetComponent<Image>().pixelsPerUnitMultiplier = UiTheme.Ppum(UiTheme.RadCard);
            toast.anchorMin = toast.anchorMax = new Vector2(0.5f, 1f);
            toast.pivot = new Vector2(0.5f, 1f);
            toast.sizeDelta = new Vector2(900, 132);
            toastHidden = new Vector2(0, 240); toastShown = new Vector2(0, -4);   // chỉ phủ vùng HUD, không che huy hiệu "Bước x/y"
            toast.anchoredPosition = toastHidden;
            var toastSh = toast.gameObject.AddComponent<Shadow>(); toastSh.effectColor = UiTheme.ShadowColor; toastSh.effectDistance = new Vector2(0, -UiTheme.ShadowDrop);
            var rim = UiArt.NewImage("Rim", toast, UiArt.Round, new Color(UiTheme.Bar.r, UiTheme.Bar.g, UiTheme.Bar.b, 1f), true).rectTransform;
            rim.GetComponent<Image>().pixelsPerUnitMultiplier = UiTheme.Ppum(UiTheme.RadCard - 4f);
            rim.anchorMin = Vector2.zero; rim.anchorMax = Vector2.one; rim.offsetMin = new Vector2(4, 4); rim.offsetMax = new Vector2(-4, -4);
            toastTrophy = UiArt.NewRect("Trophy", toast);
            toastTrophy.anchorMin = toastTrophy.anchorMax = new Vector2(0, 0.5f);
            toastTrophy.pivot = new Vector2(0, 0.5f);
            toastTrophy.anchoredPosition = new Vector2(28, 0); toastTrophy.sizeDelta = new Vector2(104, 104);
            toastHead = UiArt.NewText("Head", toast, font, UiText.AchievementUnlocked, 34, UiTheme.Gold, FontStyle.Bold, TextAnchor.MiddleLeft);
            toastName = UiArt.NewText("Name", toast, font, "", 50, UiTheme.White, FontStyle.Bold, TextAnchor.MiddleLeft);
            Left(toastHead.rectTransform, 170, 78, 860, 124); Left(toastName.rectTransform, 170, 12, 860, 80);
            sparks = new Image[7];
            for (int i = 0; i < sparks.Length; i++)
            {
                var s = UiArt.NewImage("Spark", toast, UiArt.Star, new Color(1f, 0.95f, 0.6f));
                s.rectTransform.anchorMin = s.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                float[] xs = { -400, -300, -120, 160, 330, 410, 40 }, ys = { 30, -38, 40, 38, -36, 28, -46 };
                s.rectTransform.anchoredPosition = new Vector2(xs[i], ys[i]);
                s.rectTransform.sizeDelta = Vector2.one * (22 + (i % 3) * 8);
                sparks[i] = s;
            }
            toast.gameObject.SetActive(false);
        }

        static void Left(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 0);
            rt.pivot = new Vector2(0, 0);
            rt.anchoredPosition = new Vector2(x0, y0); rt.sizeDelta = new Vector2(x1 - x0, y1 - y0);
        }

        // ---------------- dọn ----------------

        // Chữ khen + pháo giấy: dọn khi Restart/về sảnh. Toast KHÔNG bị dọn (thành tựu đã mở thật, toast tự ẩn sau vài giây).
        public void ClearTransient()
        {
            foreach (var p in pops) if (p.text != null) Destroy(p.text.gameObject);
            foreach (var p in pieces) if (p.rt != null) Destroy(p.rt.gameObject);
            pops.Clear(); pieces.Clear();
        }

        // Dọn cả toast (dùng cho test).
        public void ClearAll()
        {
            ClearTransient();
            queue.Clear(); toastT = -1f;
            if (toast != null) toast.gameObject.SetActive(false);
        }

        // ---------------- cập nhật ----------------

        void Update()
        {
            if (cfg == null) return;
            float dt = Time.unscaledDeltaTime;
            UpdatePops(dt);
            UpdatePieces(dt);
            UpdateToast(dt);
        }

        void UpdatePops(float dt)
        {
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i];
                p.age += dt;
                float k = p.age / p.life;
                if (k >= 1f) { Destroy(p.text.gameObject); pops.RemoveAt(i); continue; }
                // 0-0.18: phóng to vọt quá cỡ; 0.18-0.3: nảy về 1; sau đó giữ rồi bay lên mờ dần.
                float s = k < 0.18f ? Mathf.Lerp(0f, 1.3f, Ease.OutCubic(k / 0.18f))
                        : k < 0.3f ? Mathf.Lerp(1.3f, 1f, Ease.InOut((k - 0.18f) / 0.12f)) : 1f;
                float rise = Ease.OutCubic(k) * p.rise;
                float alpha = k < 0.6f ? 1f : 1f - Ease.InOut((k - 0.6f) / 0.4f);   // chỉ mờ ở nửa sau vòng đời
                var c = p.text.color; c.a = alpha; p.text.color = c;
                p.text.rectTransform.localScale = Vector3.one * s;
                p.text.rectTransform.anchoredPosition = p.start + new Vector2(0f, rise);
            }
        }

        void UpdatePieces(float dt)
        {
            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                var p = pieces[i];
                p.age += dt;
                if (p.age < p.delay) continue;
                float a = p.age - p.delay;
                if (a >= p.life) { Destroy(p.rt.gameObject); pieces.RemoveAt(i); continue; }
                p.vel.y -= cfg.confettiGravity * dt;
                p.vel *= Mathf.Max(0f, 1f - 0.9f * dt);
                p.rt.anchoredPosition += p.vel * dt;
                p.rt.localRotation = Quaternion.Euler(0f, 0f, p.spin * a);
                var c = p.color; c.a = Mathf.Clamp01((p.life - a) / 0.5f);
                p.img.color = c;
            }
        }

        void UpdateToast(float dt)
        {
            if (toastT < 0f)
            {
                if (queue.Count == 0) return;
                toastId = queue.Dequeue();
                toastName.text = UiText.AchievementName(toastId);
                toastHead.text = UiText.AchievementUnlocked;
                UiArt.Trophy(toastTrophy, true);
                bool bottom = ToastAtBottom != null && ToastAtBottom();
                toast.anchorMin = toast.anchorMax = new Vector2(0.5f, bottom ? 0f : 1f);
                toast.pivot = new Vector2(0.5f, bottom ? 0f : 1f);
                toastHidden = new Vector2(0, bottom ? -240f : 240f); toastShown = new Vector2(0, bottom ? 24f : -4f);
                toast.gameObject.SetActive(true);
                toast.SetAsLastSibling();
                toastT = 0f; ToastsShownTotal++;
                AudioManager.Play(Sfx.Toast);
            }
            toastT += dt;
            float slide = cfg.toastSlideTime, total = cfg.toastDuration;
            float y;
            if (toastT < slide) y = Mathf.LerpUnclamped(0f, 1f, EaseOutBack(toastT / slide));
            else if (toastT > total - slide) y = 1f - Ease.InQuad((toastT - (total - slide)) / slide);
            else y = 1f;
            toast.anchoredPosition = Vector2.LerpUnclamped(toastHidden, toastShown, y);
            for (int i = 0; i < sparks.Length; i++)
            {
                float s = 0.5f + 0.5f * Mathf.Sin(toastT * 9f + i * 1.7f);
                sparks[i].rectTransform.localScale = Vector3.one * s;
                sparks[i].rectTransform.localRotation = Quaternion.Euler(0, 0, toastT * 90f + i * 30f);
            }
            toastTrophy.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(toastT * 8f));
            if (toastT >= total) { toastT = -1f; toast.gameObject.SetActive(false); }
        }

        static float EaseOutBack(float k)
        {
            k = Mathf.Clamp01(k) - 1f;
            return 1f + 2.70158f * k * k * k + 1.70158f * k * k;
        }
    }
}
