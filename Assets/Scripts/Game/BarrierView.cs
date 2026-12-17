using System.Collections;
using UnityEngine;

namespace CarMatch.Game
{
    // View của một rào chắn xanh-trắng (Models/Barrier.fbx). Logic (đóng/mở) nằm ở GameState; controller ra lệnh SetRemaining / PlayShake / PlayOpen.
    // Không có collider nên không chặn raycast chạm xe. Là con của LevelView nên Restart dọn sạch.
    public class BarrierView : MonoBehaviour
    {
        // Kích thước mô hình gốc (Barrier.fbx, trước khi nhân barrierScale): dài theo X, mỏng theo Z.
        public const float ModelHalfLength = 0.43f, ModelHalfDepth = 0.20f, ModelHeight = 0.55f;

        public Vector2Int Cell { get; private set; }
        public bool Permanent { get; private set; }
        public bool Vertical { get; private set; }               // đã xoay 90° (nối với rào phía trên/dưới)
        public int Remaining { get; private set; } = -1;         // số bộ 3 còn phải xóa (-1 = rào vĩnh viễn)
        public string LabelText => text != null ? text.text : "";
        public bool Opening { get; private set; }
        public bool Shaking { get; private set; }
        public bool Busy => Opening || Shaking;

        GameConfig cfg;
        Transform model, label;
        Transform cam;
        TextMesh text;
        Vector3 home, shakeOffset;
        float pulseT = 1f;
        Coroutine shakeRoutine;
        static GameObject prefab;

        public static BarrierView Create(Vector2Int cell, int opensAfter, int remaining, bool vertical, BoardView board,
            GameConfig cfg, MaterialCache mats, Transform parent, Transform cam)
        {
            var go = new GameObject($"Barrier_{cell.x}_{cell.y}");
            go.transform.SetParent(parent, false);
            go.transform.position = board.CellToWorld(cell);
            var v = go.AddComponent<BarrierView>();
            v.Build(cell, opensAfter <= 0, remaining, vertical, cfg, mats, cam);
            return v;
        }

        // Nửa bề rộng rào theo hướng chạy dir (thế giới), dùng để xe chạy tới sát rào.
        public float HalfExtentAlong(Vector3 dir)
        {
            bool alongX = Mathf.Abs(dir.x) > 0.5f;
            bool lengthOnX = !Vertical;
            return (alongX == lengthOnX ? ModelHalfLength : ModelHalfDepth) * cfg.barrierScale;
        }

        void Build(Vector2Int cell, bool permanent, int remaining, bool vertical, GameConfig c, MaterialCache mats, Transform camTransform)
        {
            Cell = cell; Permanent = permanent; Vertical = vertical; cfg = c; cam = camTransform;
            home = transform.position;
            Remaining = permanent ? -1 : remaining;

            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            model.localPosition = new Vector3(0f, cfg.tileHeight, 0f);
            model.localRotation = Quaternion.Euler(0f, vertical ? 90f : 0f, 0f);
            model.localScale = Vector3.one * cfg.barrierScale;

            if (prefab == null) prefab = Resources.Load<GameObject>("Models/Barrier");
            if (prefab != null) Instantiate(prefab, model).name = "Mesh";
            else
            {
                Debug.LogWarning("[BarrierView] Thiếu model Resources/Models/Barrier -> dùng hộp sọc xanh-trắng dự phòng.");
                var blue = mats.Get(new Color(0.15f, 0.45f, 0.9f)); var white = mats.Get(Color.white);
                for (int i = 0; i < 4; i++)
                    Prim.Cube(model, "Stripe", new Vector3(-0.3225f + i * 0.215f, 0.2f, 0f), new Vector3(0.215f, 0.3f, 0.14f), i % 2 == 0 ? blue : white);
            }

            if (!permanent) BuildLabel(mats);
        }

        // Nhãn số: nền tròn (viền + mặt tối) + TextMesh luôn quay mặt về camera.
        void BuildLabel(MaterialCache mats)
        {
            label = new GameObject("Label").transform;
            label.SetParent(transform, false);
            label.localPosition = new Vector3(0f, cfg.tileHeight + ModelHeight * cfg.barrierScale + cfg.barrierLabelLift, 0f);
            float d = cfg.barrierLabelSize;
            // Cylinder dẹt: trục Y xoay thành trục Z cục bộ của nhãn (nhãn nhìn dọc +Z, giống camera).
            Prim.Shape(PrimitiveType.Cylinder, label, "Rim", new Vector3(0f, 0f, 0.012f), new Vector3(d * 1.18f, 0.005f, d * 1.18f), mats.Get(cfg.barrierLabelRimColor))
                .localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim.Shape(PrimitiveType.Cylinder, label, "Back", new Vector3(0f, 0f, 0.004f), new Vector3(d, 0.005f, d), mats.Get(cfg.barrierLabelBackColor))
                .localRotation = Quaternion.Euler(90f, 0f, 0f);

            var go = new GameObject("Digit");
            go.transform.SetParent(label, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.012f);
            text = go.AddComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            go.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontStyle = FontStyle.Bold;
            text.fontSize = 100;
            text.characterSize = d * 0.06f;
            text.color = cfg.barrierLabelColor;
            text.text = Remaining.ToString();
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.GetComponent<MeshRenderer>().receiveShadows = false;
        }

        void LateUpdate()
        {
            transform.position = home + shakeOffset;
            if (label == null) return;
            if (cam != null) label.rotation = cam.rotation;
            if (pulseT < 1f)
            {
                pulseT = Mathf.Min(1f, pulseT + Time.deltaTime / 0.28f);
                label.localScale = Vector3.one * (1f + 0.45f * Mathf.Sin(pulseT * Mathf.PI));
            }
        }

        // Đổi số đếm ngược (nhún nhẹ). Bỏ qua với rào vĩnh viễn.
        public void SetRemaining(int n)
        {
            if (Permanent || n == Remaining) return;
            Remaining = n;
            if (text != null) text.text = n.ToString();
            pulseT = 0f;
        }

        public void PlayShake(Vector3 dir)
        {
            if (Opening) return;
            if (shakeRoutine != null) StopCoroutine(shakeRoutine);
            shakeRoutine = StartCoroutine(ShakeRoutine(dir));
        }

        IEnumerator ShakeRoutine(Vector3 dir)
        {
            Shaking = true;
            float T = cfg.blockerShakeDuration;
            for (float t = 0; t < T; t += Time.deltaTime)
            {
                float k = t / T;
                shakeOffset = dir * (cfg.blockerShakeAmount * Mathf.Sin(k * Mathf.PI * 6f) * (1 - k) * (1 - k));
                yield return null;
            }
            shakeOffset = Vector3.zero;
            Shaking = false;
        }

        // Rào mở: khói + vòng sáng xanh, rào nâng lên rồi thu nhỏ biến mất; xong thì tự hủy (ô trống).
        public void PlayOpen()
        {
            if (Opening) return;
            if (shakeRoutine != null) StopCoroutine(shakeRoutine);
            shakeOffset = Vector3.zero; Shaking = false;
            StartCoroutine(OpenRoutine());
        }

        IEnumerator OpenRoutine()
        {
            Opening = true;
            if (label != null) label.gameObject.SetActive(false);
            var parent = transform.parent;
            var c = home + Vector3.up * (cfg.tileHeight + 0.25f);
            for (int i = 0; i < cfg.barrierPuffCount; i++)
            {
                float a = i * Mathf.PI * 2f / Mathf.Max(1, cfg.barrierPuffCount) + Random.Range(-0.3f, 0.3f);
                Fx.Puff(parent, cfg.FxMat, c, new Vector3(Mathf.Cos(a), 0.7f, Mathf.Sin(a)) * Random.Range(1.2f, 2.2f),
                    0.3f, 0.6f, cfg.barrierFxColor, cfg.fxMaxParticles, 0f, 0.8f);
            }
            Fx.Ring(parent, cfg.FxMat, home + Vector3.up * (cfg.tileHeight + 0.03f), cfg.barrierFxColor, cfg.barrierRingRadius, 0.5f, "BarrierRing");
            float T = Mathf.Max(0.05f, cfg.barrierOpenDuration);
            for (float t = 0; t < T; t += Time.deltaTime)
            {
                float k = t / T;
                model.localPosition = new Vector3(0f, cfg.tileHeight + cfg.barrierLiftHeight * Ease.OutCubic(k), 0f);
                model.localScale = Vector3.one * (cfg.barrierScale * (1f - Ease.InQuad(Mathf.Clamp01((k - 0.3f) / 0.7f))));
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
