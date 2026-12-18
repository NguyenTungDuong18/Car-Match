using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CarMatch.Game
{
    // Cảnh vật tĩnh quanh bãi đỗ kiểu khu phố nhỏ: cỏ + mảng cỏ, đường vòng (vạch đứt, vạch qua đường), vỉa hè lát gạch,
    // nhà thấp, cây 3 kiểu, hàng rào cây + bồn hoa phía trước, biển P, ghế, đèn.
    // Mọi thứ nằm dưới node "Scenery" (con của Board -> LevelView nên Restart dọn sạch). Vị trí tất định: seed theo kích thước bãi.
    // Prim/Solid không có collider nên không chặn raycast chạm xe. Vật phía trước (gần camera) chỉ cao <= 0.3 để không che bàn.
    public static class SceneryView
    {
        const float CurbW = 0.2f, RoadW = 1.2f, CurbH = 0.1f, WalkW = 0.7f, WalkH = 0.08f;
        // Khoảng cách từ mép bãi tới tâm làn đường vòng: nguồn duy nhất cho cả xe chạy (BoardView.Road*) lẫn vạch đứt.
        public const float LaneInset = CurbW + RoadW / 2;
        const float Ring = CurbW + RoadW;          // mép bãi -> mép ngoài đường
        const float Out = Ring + WalkW;            // mép bãi -> mép ngoài vỉa hè
        const float Slot = 2.2f, HouseD = 1.3f;    // bước giữa các ô trong một hàng; bề sâu nhà
        static readonly float[] Size = { 1f, 1.2f, 0.9f, 1.1f, 0.95f, 1.15f, 1f, 0.9f, 1.2f };

        sealed class Site
        {
            public Transform root; public GameConfig cfg; public MaterialCache mats; public System.Random rng;
            public float left, right, front, back, cx, cz, w, d, top;
            public Material M(Color c) => mats.Get(c);
            public float Rand() => (float)rng.NextDouble();
        }

        // (left,right,front,back) = mép bãi đỗ (đã gồm lề sàn), z front < z back.
        // Trả về các mesh gộp do StaticBatchingUtility.Combine tạo: Unity KHÔNG huỷ chúng khi Destroy cảnh -> người gọi phải Object.Destroy (BoardView.DestroyOwnedMeshes).
        public static List<Mesh> Build(Transform parent, GameConfig cfg, MaterialCache mats, float left, float right, float front, float back)
        {
            var root = new GameObject("Scenery").transform;
            root.SetParent(parent, false);
            float w = right - left, d = back - front;
            var s = new Site
            {
                root = root, cfg = cfg, mats = mats, left = left, right = right, front = front, back = back,
                cx = (left + right) / 2, cz = (front + back) / 2, w = w, d = d, top = cfg.tileHeight,
                rng = new System.Random((int)(w * 100) * 7919 + (int)(d * 100)),
            };

            Ground(s);
            Road(s);
            Sidewalk(s);
            Houses(s);
            Plants(s);
            FrontGarden(s);
            Furniture(s);
            Lamps(s);

            // Chỉ vật cao (cây, nhà, cột) đổ bóng; vạch/mảng cỏ/hoa nhỏ thì không (đỡ tốn, đỡ bẩn bóng).
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                if (r.bounds.size.y < 0.5f) r.shadowCastingMode = ShadowCastingMode.Off;
            StaticBatchingUtility.Combine(root.gameObject);   // gộp mesh tĩnh: vài chục draw call thay vì vài trăm
            var combined = new List<Mesh>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh;
                if (m != null && m.name.StartsWith("Combined Mesh") && !combined.Contains(m)) combined.Add(m);
            }
            return combined;
        }

        // ---------- mặt đất, đường ----------

        static void Ground(Site s)
        {
            Prim.Cube(s.root, "Grass", new Vector3(s.cx, -s.cfg.floorThickness / 2, s.cz), new Vector3(160f, s.cfg.floorThickness, 160f), s.M(s.cfg.grassColor));
            // Mảng cỏ tròn khác tông rải ngoài vỉa hè cho mặt cỏ bớt phẳng (y nhích dần để không z-fight).
            var light = s.M(s.cfg.grassLightColor); var dark = s.M(s.cfg.grassDarkColor);
            for (int i = 0, made = 0; i < 60 && made < 16; i++)
            {
                float x = s.cx + (s.Rand() * 2 - 1) * (s.w / 2 + 10), z = s.cz + (s.Rand() * 2 - 1) * (s.d / 2 + 8), dia = 1.2f + 1.8f * s.Rand();
                if (x > s.left - Out && x < s.right + Out && z > s.front - Out && z < s.back + Out) continue;
                Prim.Shape(PrimitiveType.Cylinder, s.root, "Patch", new Vector3(x, 0.004f + 0.0015f * made, z), new Vector3(dia, 0.005f, dia), made++ % 2 == 0 ? light : dark);
            }
        }

        static void Road(Site s)
        {
            var c = s.cfg; float th = c.floorThickness, top = s.top, w = s.w, d = s.d;
            Prim.Cube(s.root, "Road", new Vector3(s.cx, top - 0.02f - th / 2, s.cz), new Vector3(w + 2 * Ring, th, d + 2 * Ring), s.M(c.roadColor));

            // Lề: 4 dải thấp sát mép bãi.
            var curb = s.M(c.curbColor);
            float cy = top + CurbH / 2 - 0.01f;
            Prim.Cube(s.root, "CurbBack", new Vector3(s.cx, cy, s.back + CurbW / 2), new Vector3(w + 2 * CurbW, CurbH, CurbW), curb);
            Prim.Cube(s.root, "CurbFront", new Vector3(s.cx, cy, s.front - CurbW / 2), new Vector3(w + 2 * CurbW, CurbH, CurbW), curb);
            Prim.Cube(s.root, "CurbLeft", new Vector3(s.left - CurbW / 2, cy, s.cz), new Vector3(CurbW, CurbH, d), curb);
            Prim.Cube(s.root, "CurbRight", new Vector3(s.right + CurbW / 2, cy, s.cz), new Vector3(CurbW, CurbH, d), curb);

            // Vạch qua đường ở đường sau và đường phải (không ở đường trước: xe rẽ vào bãi ở đó); vạch đứt chừa chỗ cho nó.
            float zbX = s.left + w * 0.3f, zbZ = s.cz + d * 0.15f, m = LaneInset, ly = top - 0.02f + 0.006f;
            var line = s.M(c.lineColor);
            Dashes(s.root, line, ly, s.cx, s.back + m, w + 2 * m - 1.6f, true, zbX);
            Dashes(s.root, line, ly, s.cx, s.front - m, w + 2 * m - 1.6f, true, float.NaN);
            Dashes(s.root, line, ly, s.left - m, s.cz, d + 2 * m - 1.6f, false, float.NaN);
            Dashes(s.root, line, ly, s.right + m, s.cz, d + 2 * m - 1.6f, false, zbZ);
            Zebra(s.root, line, ly, zbX, s.back + m, true);
            Zebra(s.root, line, ly, s.right + m, zbZ, false);
        }

        // Dải vạch đứt dọc theo trục x (alongX) hoặc z, căn giữa tại (px,pz); bỏ vạch gần toạ độ `skip` (NaN = không bỏ).
        static void Dashes(Transform root, Material mat, float y, float px, float pz, float len, bool alongX, float skip)
        {
            const float dash = 0.55f, period = 1.1f;
            int n = Mathf.Max(1, Mathf.FloorToInt((len - dash) / period) + 1);
            for (int i = 0; i < n; i++)
            {
                float t = (i - (n - 1) * 0.5f) * period;
                if (Mathf.Abs((alongX ? px : pz) + t - skip) < 0.8f) continue;
                Prim.Cube(root, "Dash", new Vector3(alongX ? px + t : px, y, alongX ? pz : pz + t),
                    alongX ? new Vector3(dash, 0.012f, 0.08f) : new Vector3(0.08f, 0.012f, dash), mat);
            }
        }

        // Vạch qua đường kiểu "phím đàn": 7 thanh song song với chiều xe chạy, xếp ngang bề rộng đường.
        static void Zebra(Transform root, Material mat, float y, float px, float pz, bool alongX)
        {
            for (int k = -3; k <= 3; k++)
                Prim.Cube(root, "Zebra", new Vector3(alongX ? px : px + k * 0.16f, y, alongX ? pz + k * 0.16f : pz),
                    alongX ? new Vector3(0.6f, 0.012f, 0.09f) : new Vector3(0.09f, 0.012f, 0.6f), mat);
        }

        // ---------- vỉa hè lát gạch ----------

        static void Sidewalk(Site s)
        {
            var walk = s.M(s.cfg.sidewalkColor); var joint = s.M(s.cfg.sidewalkJointColor);
            float h = WalkH + 0.02f, y = WalkH - h / 2, mid = Ring + WalkW / 2, lx = s.w + 2 * Out, lz = s.d + 2 * Ring;
            Prim.Cube(s.root, "WalkBack", new Vector3(s.cx, y, s.back + mid), new Vector3(lx, h, WalkW), walk);
            Prim.Cube(s.root, "WalkFront", new Vector3(s.cx, y, s.front - mid), new Vector3(lx, h, WalkW), walk);
            Prim.Cube(s.root, "WalkLeft", new Vector3(s.left - mid, y, s.cz), new Vector3(WalkW, h, lz), walk);
            Prim.Cube(s.root, "WalkRight", new Vector3(s.right + mid, y, s.cz), new Vector3(WalkW, h, lz), walk);

            // Ron gạch: vạch mảnh ngang bề rộng vỉa hè, cách ~1.2.
            float jy = WalkH + 0.004f;
            int nx = Mathf.Max(2, Mathf.RoundToInt(lx / 1.2f)), nz = Mathf.Max(2, Mathf.RoundToInt(lz / 1.2f));
            for (int i = 1; i < nx; i++)
            {
                float x = s.cx - lx / 2 + i * lx / nx;
                Prim.Cube(s.root, "Joint", new Vector3(x, jy, s.back + mid), new Vector3(0.03f, 0.008f, WalkW), joint);
                Prim.Cube(s.root, "Joint", new Vector3(x, jy, s.front - mid), new Vector3(0.03f, 0.008f, WalkW), joint);
            }
            for (int i = 1; i < nz; i++)
            {
                float z = s.cz - lz / 2 + i * lz / nz;
                Prim.Cube(s.root, "Joint", new Vector3(s.left - mid, jy, z), new Vector3(WalkW, 0.008f, 0.03f), joint);
                Prim.Cube(s.root, "Joint", new Vector3(s.right + mid, jy, z), new Vector3(WalkW, 0.008f, 0.03f), joint);
            }
        }

        // ---------- nhà, cây ----------

        // Hàng sau + hàng hai bên (cạnh trước để trống cho camera). B = nhà, T = cây tròn, P = thông, S = bụi, '.' = trống.
        static void Houses(Site s)
        {
            float off = Out + 0.35f + HouseD / 2;
            Row(s, "BPBTBS", new Vector3(s.left - Out - 1f, 0, s.back + off), new Vector3(s.right + Out + 1f, 0, s.back + off), 0f, 0);
            Row(s, "BTBSPB", new Vector3(s.left - off, 0, s.front + 0.4f), new Vector3(s.left - off, 0, s.back - 0.2f), -90f, 1);
            Row(s, "BPBSTB", new Vector3(s.right + off, 0, s.front + 0.4f), new Vector3(s.right + off, 0, s.back - 0.2f), 90f, 2);
        }

        // Hàng cây ngoài xa (sau nhà) lấp khoảng trống cho màn ngang / dải trên màn dọc.
        static void Plants(Site s)
        {
            float far = Out + 3.6f;
            Row(s, "TP.ST.PS", new Vector3(s.left - far, 0, s.front + 0.5f), new Vector3(s.left - far, 0, s.back + 2f), 0f, 3);
            Row(s, "PS.TP.ST", new Vector3(s.right + far, 0, s.front + 0.5f), new Vector3(s.right + far, 0, s.back + 2f), 0f, 4);
            Row(s, "TP.ST.PS", new Vector3(s.left - Out - 1f, 0, s.back + far + 0.5f), new Vector3(s.right + Out + 1f, 0, s.back + far + 0.5f), 0f, 5);
        }

        // Chia đoạn a->b thành các ô đều, mỗi ô một vật theo ký tự mẫu (lệch nhẹ dọc cạnh cho đỡ đều tăm tắp).
        static void Row(Site s, string pat, Vector3 a, Vector3 b, float yaw, int seed)
        {
            int n = Mathf.Max(1, Mathf.FloorToInt((b - a).magnitude / Slot));
            for (int i = 0; i < n; i++)
            {
                char c = pat[(i + seed) % pat.Length];
                if (c == '.') continue;
                var p = Vector3.Lerp(a, b, (i + 0.5f) / n) + (b - a).normalized * (s.Rand() - 0.5f) * 0.4f;
                if (c == 'B') House(s, p, yaw, i + seed);
                else Plant(s, c, p, Size[(i + seed) % Size.Length]);
            }
        }

        static void Plant(Site s, char kind, Vector3 p, float k)
        {
            var c = s.cfg;
            if (kind == 'S')   // bụi thấp
            {
                Prim.Shape(PrimitiveType.Sphere, s.root, "Bush", p + new Vector3(0, 0.2f * k, 0), new Vector3(0.9f, 0.55f, 0.9f) * k, s.M(c.bushColor));
                return;
            }
            var trunk = s.M(c.treeTrunkColor);
            if (kind == 'P')   // thông: 2 tầng nón
            {
                Prim.Shape(PrimitiveType.Cylinder, s.root, "Trunk", p + new Vector3(0, 0.15f, 0), new Vector3(0.14f, 0.15f, 0.14f), trunk);
                var m = s.M(c.pineColor);
                Solid(Cone(), s.root, "Pine", p + new Vector3(0, 0.25f, 0), new Vector3(1.0f, 0.85f, 1.0f) * k, m);
                Solid(Cone(), s.root, "Pine", p + new Vector3(0, 0.25f + 0.55f * k, 0), new Vector3(0.7f, 0.7f, 0.7f) * k, m);
                return;
            }
            Prim.Shape(PrimitiveType.Cylinder, s.root, "Trunk", p + new Vector3(0, 0.25f, 0), new Vector3(0.16f, 0.25f, 0.16f), trunk);
            float dia = 0.95f * k;
            Prim.Shape(PrimitiveType.Sphere, s.root, "Crown", p + new Vector3(0, 0.45f + dia * 0.4f, 0), Vector3.one * dia, s.M(c.treeLeafColor));
        }

        // Nhà thấp: tường + mái chữ A + cửa sổ (+ cửa ra vào hoặc mái hiên cửa hàng). yaw xoay để mặt trước (-z cục bộ) hướng về bãi.
        static void House(Site s, Vector3 p, float yaw, int idx)
        {
            var c = s.cfg;
            float wd = 1.3f + 0.15f * (idx % 3), h = 0.7f + 0.3f * (idx % 3) + 0.2f * s.Rand(), z = -HouseD / 2 - 0.012f;
            var g = new GameObject("House").transform;
            g.SetParent(s.root, false);
            g.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            var win = s.M(c.windowColor); var door = s.M(c.doorColor);
            Prim.Cube(g, "Wall", new Vector3(0, h / 2, 0), new Vector3(wd, h, HouseD), s.M(c.wallColors[idx % c.wallColors.Length]));
            Solid(Gable(), g, "Roof", new Vector3(0, h, 0), new Vector3(wd + 0.16f, 0.42f, HouseD + 0.16f), s.M(c.roofColors[(idx * 5 + 1) % c.roofColors.Length]));
            foreach (float sx in new[] { -1f, 1f })
                Prim.Cube(g, "Window", new Vector3(sx * wd * 0.27f, h * 0.62f, z), new Vector3(0.28f, 0.28f, 0.03f), win);
            if (idx % 2 == 0) Prim.Cube(g, "Door", new Vector3(0, 0.24f, z), new Vector3(0.3f, 0.48f, 0.03f), door);
            else   // cửa hàng: kính lớn + mái hiên
            {
                Prim.Cube(g, "Shopfront", new Vector3(0, 0.26f, z), new Vector3(wd * 0.6f, 0.3f, 0.03f), win);
                Prim.Cube(g, "Awning", new Vector3(0, 0.5f, z - 0.15f), new Vector3(wd * 0.75f, 0.05f, 0.34f), door);
            }
        }

        // ---------- phía trước (thấp), đồ đường phố ----------

        // Hàng rào cây thấp xen bồn hoa pastel dọc vỉa hè trước. Cao <= 0.3 để không che bàn khi nhìn từ camera.
        static void FrontGarden(Site s)
        {
            float len = s.w + 2 * Out, z = s.front - Out - 0.35f;
            int n = Mathf.Max(2, Mathf.FloorToInt(len / 2f));
            for (int i = 0; i < n; i++)
            {
                var p = new Vector3(s.cx - len / 2 + (i + 0.5f) * len / n, 0, z);
                if (i % 2 == 0) Prim.Cube(s.root, "Hedge", p + new Vector3(0, 0.14f, 0), new Vector3(len / n * 0.85f, 0.28f, 0.35f), s.M(s.cfg.bushColor));
                else FlowerBed(s, p, i);
            }
        }

        static void FlowerBed(Site s, Vector3 p, int idx)
        {
            var c = s.cfg;
            Prim.Cube(s.root, "Planter", p + new Vector3(0, 0.06f, 0), new Vector3(1.1f, 0.12f, 0.5f), s.M(c.sidewalkColor));
            Prim.Cube(s.root, "Greens", p + new Vector3(0, 0.14f, 0), new Vector3(0.98f, 0.06f, 0.38f), s.M(c.bushColor));
            for (int k = 0; k < 5; k++)
                Prim.Shape(PrimitiveType.Sphere, s.root, "Flower", p + new Vector3(-0.4f + 0.2f * k, 0.2f, (s.Rand() - 0.5f) * 0.22f), Vector3.one * 0.13f,
                    s.M(c.flowerColors[(k + idx) % c.flowerColors.Length]));
        }

        // Biển P ở góc trước-trái, ghế đá + thùng rác trên vỉa hè hai bên (đều nằm ngoài bãi nên không che ô nào).
        static void Furniture(Site s)
        {
            var c = s.cfg; float px = s.left - Ring - WalkW / 2, pz = s.front + 1f, y = WalkH;
            Prim.Shape(PrimitiveType.Cylinder, s.root, "SignPole", new Vector3(px, y + 0.7f, pz), new Vector3(0.06f, 0.7f, 0.06f), s.M(c.asphaltColor));
            Prim.Cube(s.root, "SignBoard", new Vector3(px, y + 1.55f, pz), new Vector3(0.5f, 0.5f, 0.04f), s.M(c.signColor));
            var white = s.M(c.lineColor); float lz = pz - 0.03f, ly = y + 1.55f;   // chữ P ghép từ 4 thanh, mặt hướng camera
            Prim.Cube(s.root, "P", new Vector3(px - 0.07f, ly, lz), new Vector3(0.06f, 0.3f, 0.015f), white);
            Prim.Cube(s.root, "P", new Vector3(px, ly + 0.12f, lz), new Vector3(0.2f, 0.06f, 0.015f), white);
            Prim.Cube(s.root, "P", new Vector3(px, ly + 0.03f, lz), new Vector3(0.2f, 0.06f, 0.015f), white);
            Prim.Cube(s.root, "P", new Vector3(px + 0.07f, ly + 0.075f, lz), new Vector3(0.06f, 0.15f, 0.015f), white);

            Bench(s, s.left - Ring - WalkW / 2, s.cz, 1f);
            Bench(s, s.right + Ring + WalkW / 2, s.cz + s.d * 0.12f, -1f);
        }

        // inward = +1 nếu vỉa hè bên trái (mặt ghế hướng +x, ra đường), -1 bên phải.
        static void Bench(Site s, float x, float z, float inward)
        {
            var wood = s.M(s.cfg.benchColor); float y = WalkH;
            Prim.Cube(s.root, "BenchLegs", new Vector3(x, y + 0.12f, z), new Vector3(0.22f, 0.24f, 0.8f), wood);
            Prim.Cube(s.root, "BenchSeat", new Vector3(x, y + 0.26f, z), new Vector3(0.32f, 0.05f, 0.9f), wood);
            Prim.Cube(s.root, "BenchBack", new Vector3(x - inward * 0.14f, y + 0.42f, z), new Vector3(0.05f, 0.28f, 0.9f), wood);
            Prim.Shape(PrimitiveType.Cylinder, s.root, "Bin", new Vector3(x, y + 0.19f, z + 0.85f), new Vector3(0.22f, 0.19f, 0.22f), s.M(Color.Lerp(s.cfg.benchColor, Color.black, 0.4f)));
        }

        // Cột đèn cần cong: thân + thanh chống chéo + cần ngang + đầu đèn, đứng giữa vỉa hè, đầu đèn chìa ra mặt đường.
        static void Lamps(Site s)
        {
            var pole = s.M(s.cfg.asphaltColor); var lamp = s.M(s.cfg.headlightColor);
            foreach (float f in new[] { 0.3f, 0.72f })
            {
                float z = Mathf.Lerp(s.front, s.back, f);
                Lamp(s.root, pole, lamp, new Vector3(s.left - Ring - WalkW / 2, WalkH, z), 1f);
                Lamp(s.root, pole, lamp, new Vector3(s.right + Ring + WalkW / 2, WalkH, z), -1f);
            }
        }

        // inward = +1 nếu đèn ở bên trái bãi (cần chìa sang +x, vào phía đường), -1 bên phải.
        static void Lamp(Transform root, Material pole, Material head, Vector3 p, float inward)
        {
            float top = p.y + 1.4f;
            Prim.Shape(PrimitiveType.Cylinder, root, "Pole", p + new Vector3(0, 0.7f, 0), new Vector3(0.06f, 0.7f, 0.06f), pole);
            Prim.Cube(root, "Brace", new Vector3(p.x + inward * 0.1f, top - 0.12f, p.z), new Vector3(0.24f, 0.04f, 0.04f), pole).rotation = Quaternion.Euler(0, 0, inward * 51f);
            Prim.Cube(root, "Arm", new Vector3(p.x + inward * 0.22f, top + 0.02f, p.z), new Vector3(0.5f, 0.045f, 0.045f), pole);
            Prim.Cube(root, "Lamp", new Vector3(p.x + inward * 0.42f, top - 0.01f, p.z), new Vector3(0.26f, 0.05f, 0.14f), head);
        }

        // ---------- mesh dựng bằng code (Unity không có sẵn nón/mái) ----------

        static Mesh cone, gable;

        static Transform Solid(Mesh mesh, Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var t = go.transform;
            t.SetParent(parent, false); t.localPosition = pos; t.localScale = scale;
            return t;
        }

        // Nón đáy bán kính 0.5, cao 1, 8 cạnh (không đáy). Đặt đáy ở y=0.
        static Mesh Cone()
        {
            if (cone != null) return cone;
            var polys = new List<Vector3[]>();
            for (int i = 0; i < 8; i++)
            {
                float a0 = i * Mathf.PI / 4, a1 = (i + 1) * Mathf.PI / 4;
                polys.Add(new[] { new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f), new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f), new Vector3(0, 1, 0) });
            }
            return cone = Flat("Cone", polys);
        }

        // Mái chữ A đáy 1x1, sống mái dọc trục x ở y=1 (không đáy).
        static Mesh Gable()
        {
            if (gable != null) return gable;
            Vector3 v(float x, float y, float z) => new Vector3(x, y, z);
            return gable = Flat("Gable", new List<Vector3[]>
            {
                new[] { v(-.5f, 0, -.5f), v(-.5f, 1, 0), v(.5f, 1, 0), v(.5f, 0, -.5f) },
                new[] { v(.5f, 0, .5f), v(.5f, 1, 0), v(-.5f, 1, 0), v(-.5f, 0, .5f) },
                new[] { v(-.5f, 0, .5f), v(-.5f, 1, 0), v(-.5f, 0, -.5f) },
                new[] { v(.5f, 0, -.5f), v(.5f, 1, 0), v(.5f, 0, .5f) },
            });
        }

        // Mỗi đa giác lồi (>=3 đỉnh) thành các mặt phẳng riêng (bóng phẳng low-poly); tự lật chiều để mặt hướng ra ngoài.
        static Mesh Flat(string name, List<Vector3[]> polys)
        {
            var vs = new List<Vector3>(); var ts = new List<int>(); var inside = new Vector3(0, 0.3f, 0);
            foreach (var poly in polys)
            {
                int s0 = vs.Count; vs.AddRange(poly);
                for (int k = 1; k < poly.Length - 1; k++)
                {
                    var a = poly[0]; var b = poly[k]; var c = poly[k + 1];
                    bool outward = Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3 - inside) > 0;
                    ts.Add(s0); ts.Add(outward ? s0 + k : s0 + k + 1); ts.Add(outward ? s0 + k + 1 : s0 + k);
                }
            }
            var m = new Mesh { name = name };
            m.SetVertices(vs); m.SetTriangles(ts, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
