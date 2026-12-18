using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CarMatch.Game
{
    // Hiệu ứng UI dùng chung, gắn lên bất kỳ RectTransform; mọi chuyển động chạy bằng thời gian không bị co (unscaled).
    //  press          : nhấn nút scale 0.95 (~70ms), nhả về 1 có nảy nhẹ (~120ms)
    //  pulse          : nhịp phóng/thu nhẹ liên tục (tiêu đề, nút Chơi), giá trị = biên độ (0.04 = ±4%)
    //  pulseAlpha     : nhịp sáng/mờ của Graphic cùng object (viền sáng quanh màn đang chơi tới)
    //  popIn          : mỗi lần object bật lên thì scale 0.85 -> 1.05 -> 1 trong 220ms (bảng Thắng/Thua/Thành tựu)
    //  fadeIn         : mỗi lần object bật lên thì alpha của Graphic cùng object mờ dần 0 -> giá trị gốc trong 180ms (lớp phủ tối sau bảng)
    //  dimWhenDisabled: nút bị khoá interactable thì mờ đi (nút Trước/Sau ở HUD)
    //  Bump()         : nảy 1 -> 1.2 -> 1 trong 250ms (huy hiệu số màn khi đổi giá trị)
    // Các giá trị đặt bằng code lúc dựng scene (SceneBuilder) nên được lưu vào scene.
    public class UiFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool press, pulseAlpha, popIn, dimWhenDisabled, fadeIn;
        public float pulse;
        public float pulseSpeed = 2.4f;

        const float PressScale = 0.95f, PopTime = 0.22f, PopFrom = 0.85f, FadeTime = 0.18f, BumpTime = 0.25f;
        float pressScale = 1f, pressVel, popT, fadeT, bumpT = 1f;
        bool held;
        Graphic graphic;
        Color baseColor;
        Button button;
        CanvasGroup group;
        float phase;

        void Awake()
        {
            graphic = GetComponent<Graphic>();
            button = GetComponent<Button>();
            phase = Random.value * 6.28f;
            if (graphic != null) baseColor = graphic.color;   // màu gốc (fadeIn khôi phục lại khi object tắt giữa chừng)
        }

        void OnEnable()
        {
            hasScale = false; held = false; pressScale = 1f; pressVel = 0f; popT = 0f; fadeT = 0f; bumpT = BumpTime;
            if (pulseAlpha && graphic != null) baseColor = graphic.color;
            Apply();
        }

        void OnDisable() { if (fadeIn && graphic != null) graphic.color = baseColor; }

        public void OnPointerDown(PointerEventData e)
        {
            bool ok = button == null || button.interactable;
            if (ok) held = true;
            if (press) AudioManager.Play(ok ? Sfx.UiClick : Sfx.UiLocked);   // mọi nút bấm (kể cả nút màn nhân bản ở sảnh): một chỗ duy nhất
        }
        public void OnPointerUp(PointerEventData e) { held = false; }
        public void OnPointerExit(PointerEventData e) { held = false; }

        public void Bump() { bumpT = 0f; }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            if (press)
            {
                // lò xo giảm chấn kéo scale về 0.95 (đang giữ) hoặc 1 (thả): xuống nhanh ~70ms, thả ra thì nảy nhẹ quá 1 rồi yên ~120ms
                float target = held ? PressScale : 1f;
                pressVel += ((target - pressScale) * 1800f - pressVel * 40f) * dt;
                pressScale += pressVel * dt;
            }
            if (popIn) popT += dt;
            if (bumpT < BumpTime) bumpT += dt;
            if (dimWhenDisabled && button != null)
            {
                if (group == null && !TryGetComponent(out group)) group = gameObject.AddComponent<CanvasGroup>();
                group.alpha = button.interactable ? 1f : 0.4f;
            }
            if (pulseAlpha && graphic != null)
            {
                var c = baseColor; c.a = baseColor.a * (0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed + phase)));
                graphic.color = c;
            }
            if (fadeIn && graphic != null)
            {
                fadeT += dt;
                var c = baseColor; c.a = baseColor.a * Mathf.Clamp01(fadeT / FadeTime);
                graphic.color = c;
            }
            Apply();
        }

        void Apply()
        {
            float s = 1f;
            if (press) s *= pressScale;
            if (pulse > 0f) s *= 1f + pulse * Mathf.Sin(Time.unscaledTime * pulseSpeed + phase);
            if (popIn) s *= PopScale(popT / PopTime);
            if (bumpT < BumpTime) s *= 1f + 0.2f * Mathf.Sin(Mathf.PI * bumpT / BumpTime);
            if (hasScale && s == lastScale) return;   // gán localScale cùng giá trị vẫn làm Canvas dựng lại mesh: mỗi nút chạy Update mỗi khung nên chỉ gán khi đổi
            hasScale = true; lastScale = s;
            transform.localScale = new Vector3(s, s, 1f);
        }

        float lastScale;
        bool hasScale;

        // 0.85 -> 1.05 trong 65% đầu (ease-out), rồi về 1.
        static float PopScale(float k)
        {
            if (k >= 1f) return 1f;
            if (k < 0.65f) { float a = k / 0.65f; a = 1f - (1f - a) * (1f - a); return Mathf.Lerp(PopFrom, 1.05f, a); }
            float b = (k - 0.65f) / 0.35f; b = b * b * (3f - 2f * b);
            return Mathf.Lerp(1.05f, 1f, b);
        }
    }
}
