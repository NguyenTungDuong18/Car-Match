using UnityEngine;
using UnityEngine.Rendering;

namespace CarMatch.Game
{
    // Hiệu ứng nhỏ dùng material Fade (GameConfig.fxMaterial): không collider, không đổ bóng, mờ dần bằng alpha rồi tự hủy.
    // Mọi hạt là con của viewRoot nên dọn cùng màn. Màu/alpha đổi qua MaterialPropertyBlock nên không phải nhân bản material.
    // Hạt khói/bụi (FxBit) được TÁI DÙNG qua một kho (pool): mỗi xe chạy sinh hàng chục hạt, tạo/huỷ GameObject liên tục làm WebGL trên điện thoại phình heap + GC giật.
    public static class Fx
    {
        public static int Alive;   // số hạt khói/bụi đang sống, chặn bằng GameConfig.fxMaxParticles
        static Mesh sphere, annulus;
        static readonly System.Collections.Generic.Stack<FxBit> pool = new System.Collections.Generic.Stack<FxBit>();
        static readonly int ColorId = Shader.PropertyToID("_Color");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Alive = 0; sphere = annulus = null; pool.Clear(); }

        // Hạt hết đời: tắt và trả về kho (không Destroy).
        internal static void Release(FxBit b)
        {
            Alive = Mathf.Max(0, Alive - 1);
            b.gameObject.SetActive(false);
            pool.Push(b);
        }

        internal static void SetAlpha(Renderer r, MaterialPropertyBlock mpb, Color c, float a)
        {
            c.a = a;
            mpb.SetColor(ColorId, c);
            r.SetPropertyBlock(mpb);
        }

        static MeshRenderer NewRenderer(GameObject go, Mesh mesh, Material mat)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        // Vòng phẳng (nhẫn) bán kính ngoài 1, trong 0,8; hai mặt để nhìn từ đâu cũng thấy.
        static Mesh Annulus()
        {
            if (annulus != null) return annulus;
            const int n = 48; const float inner = 0.8f;
            var v = new Vector3[n * 2]; var nrm = new Vector3[n * 2]; var t = new int[n * 12];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                v[i * 2] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); v[i * 2 + 1] = v[i * 2] * inner;
                nrm[i * 2] = nrm[i * 2 + 1] = Vector3.up;
                int o0 = i * 2, i0 = o0 + 1, o1 = (i + 1) % n * 2, i1 = o1 + 1, k = i * 12;
                t[k] = o0; t[k + 1] = o1; t[k + 2] = i0; t[k + 3] = i0; t[k + 4] = o1; t[k + 5] = i1;
                t[k + 6] = o0; t[k + 7] = i0; t[k + 8] = o1; t[k + 9] = i0; t[k + 10] = i1; t[k + 11] = o1;
            }
            return annulus = new Mesh { name = "FxRing", vertices = v, normals = nrm, triangles = t };
        }

        // Hạt khói/bụi/tia: bay theo vel, to dần rồi mờ hết sau `life` giây (alpha ban đầu = color.a). flat < 1 = dẹt sát mặt đất.
        public static void Puff(Transform parent, Material fade, Vector3 pos, Vector3 vel, float size, float life, Color color, int cap, float gravity = 0f, float flat = 1f)
        {
            if (Alive >= cap) return;
            if (sphere == null) sphere = Prim.BuiltinMesh(PrimitiveType.Sphere);
            FxBit b = null;
            while (pool.Count > 0 && (b = pool.Pop()) == null) { }   // bỏ hạt đã bị huỷ cùng màn cũ (viewRoot bị Destroy)
            GameObject go;
            if (b != null) { go = b.gameObject; go.transform.SetParent(parent, false); go.SetActive(true); }
            else
            {
                go = new GameObject("Puff");
                go.transform.SetParent(parent, false);
                b = go.AddComponent<FxBit>();
                b.r = NewRenderer(go, sphere, fade);
            }
            go.transform.position = pos;
            b.Begin(vel, size, life, gravity, flat, color);
            b.Apply(0f);          // frame đầu chưa có Update: đặt ngay kích thước/alpha để không hiện cầu trắng to
            Alive++;
        }

        // Nhẫn phẳng nở rộng rồi mờ dần (vòng sáng khi đỗ, sóng khi nổ).
        public static void Ring(Transform parent, Material fade, Vector3 pos, Color color, float radius, float duration, string name = "Ring")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var f = go.AddComponent<FxRing>();
            f.r = NewRenderer(go, Annulus(), fade);
            f.radius = radius; f.duration = Mathf.Max(0.05f, duration); f.color = color;
            f.Apply(0f);
        }
    }

    public class FxBit : MonoBehaviour
    {
        public Renderer r; public Color color; public Vector3 vel; public float size, life, gravity, flat; float t;
        MaterialPropertyBlock mpb;
        bool live;   // đang sống (đã tính vào Fx.Alive); hạt nằm trong kho thì false

        public void Begin(Vector3 vel, float size, float life, float gravity, float flat, Color color)
        {
            this.vel = vel; this.size = size; this.life = Mathf.Max(0.05f, life); this.gravity = gravity; this.flat = flat; this.color = color;
            t = 0f; live = true;
        }

        void OnDestroy() { if (live) Fx.Alive = Mathf.Max(0, Fx.Alive - 1); }   // bị huỷ giữa chừng (dọn màn); hạt trong kho đã trừ lúc Release

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            float k = Mathf.Clamp01(t / life);
            vel.y -= gravity * dt;
            vel *= Mathf.Max(0f, 1f - 3f * dt);
            transform.position += vel * dt;
            Apply(k);
            if (t >= life) { live = false; Fx.Release(this); }
        }

        public void Apply(float k)
        {
            float s = size * (0.35f + 0.65f * Mathf.Sqrt(k));
            transform.localScale = new Vector3(s, s * flat, s);
            Fx.SetAlpha(r, mpb ??= new MaterialPropertyBlock(), color, color.a * (1f - k) * (1f - k));
        }
    }

    public class FxRing : MonoBehaviour
    {
        public Renderer r; public Color color; public float radius, duration; float t;
        MaterialPropertyBlock mpb;

        void Update()
        {
            t += Time.deltaTime;
            Apply(Mathf.Clamp01(t / duration));
            if (t >= duration) Destroy(gameObject);
        }

        public void Apply(float k)
        {
            float rad = radius * (0.25f + 0.75f * Ease.OutCubic(k));
            transform.localScale = new Vector3(rad, 1f, rad);
            Fx.SetAlpha(r, mpb ??= new MaterialPropertyBlock(), color, 0.9f * (1f - k * k));
        }
    }
}
