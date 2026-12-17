using UnityEngine;

namespace CarMatch.Game
{
    // Vài mảnh vỡ nhỏ xoay và văng lên khi 3 xe nổ, mờ dần bằng material Fade. Tự hủy sau ~0.6s.
    public class PopBurst : MonoBehaviour
    {
        Transform[] bits; Vector3[] vels; float t; Material mat; Color color;
        const float Life = 0.6f, Size = 0.14f;

        public static void Spawn(Transform parent, Vector3 pos, GameConfig cfg, Color color)
        {
            var go = new GameObject("Burst");
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            var b = go.AddComponent<PopBurst>();
            b.color = color;
            b.mat = new Material(cfg.FxMat) { color = color };
            b.bits = new Transform[cfg.burstCount]; b.vels = new Vector3[cfg.burstCount];
            for (int i = 0; i < cfg.burstCount; i++)
            {
                var bit = Prim.Cube(go.transform, "Bit", Vector3.up * 0.3f, Vector3.one * Size, b.mat);
                bit.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                b.bits[i] = bit;
                b.vels[i] = new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(2.5f, 5f), Random.Range(-2.5f, 2.5f));
            }
            Destroy(go, Life + 0.1f);
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / Life);
            var c = color; c.a = 1f - k * k;
            mat.color = c;
            for (int i = 0; i < bits.Length; i++)
            {
                vels[i].y -= 12f * Time.deltaTime;
                bits[i].localPosition += vels[i] * Time.deltaTime;
                bits[i].localScale = Vector3.one * (Size * (1f - 0.4f * k));
                bits[i].Rotate(300f * Time.deltaTime, 200f * Time.deltaTime, 0f);
            }
        }
    }
}
