using System.Collections.Generic;
using UnityEngine;

namespace CarMatch.Game
{
    // Mỗi màu 1 Material nhân bản từ GameConfig.baseMaterial (dùng chung giữa các xe cùng màu).
    public class MaterialCache
    {
        readonly Material baseMat;
        readonly Dictionary<Color32, Material> map = new Dictionary<Color32, Material>();
        public MaterialCache(Material b) { baseMat = b; }

        public Material Get(Color c)
        {
            var key = (Color32)c;
            if (!map.TryGetValue(key, out var m))
            {
                m = new Material(baseMat) { color = c, name = "Mat_" + ColorUtility.ToHtmlStringRGB(c) };
                map[key] = m;
            }
            return m;
        }

        public void Destroy()
        {
            foreach (var m in map.Values) Object.Destroy(m);
            map.Clear();
        }
    }

    public static class Prim
    {
        static readonly Dictionary<PrimitiveType, Mesh> meshes = new Dictionary<PrimitiveType, Mesh>();

        // Mesh dựng sẵn của Unity, KHÔNG qua GameObject.CreatePrimitive: bản WebGL strip module vật lý nên AddComponent collider của CreatePrimitive báo lỗi console.error mỗi phiên.
        public static Mesh BuiltinMesh(PrimitiveType type)
        {
            if (!meshes.TryGetValue(type, out var mesh) || mesh == null)
                meshes[type] = mesh = Resources.GetBuiltinResource<Mesh>(type + ".fbx");
            return mesh;
        }

        // Khối cơ bản không collider (xe tự thêm BoxCollider riêng; cảnh vật không được chặn raycast).
        public static Transform Cube(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat) =>
            Shape(PrimitiveType.Cube, parent, name, localPos, scale, mat);

        public static Transform Shape(PrimitiveType type, Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            var mesh = BuiltinMesh(type);
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localScale = scale;
            return t;
        }
    }

    public static class Ease
    {
        public static float OutCubic(float k) { k = Mathf.Clamp01(k); return 1f - Mathf.Pow(1f - k, 3f); }
        public static float InQuad(float k) { k = Mathf.Clamp01(k); return k * k; }
        public static float InOut(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }
    }
}
