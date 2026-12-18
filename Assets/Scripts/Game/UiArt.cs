using UnityEngine;
using UnityEngine.UI;

namespace CarMatch.Game
{
    // Hình UI vẽ bằng code (không dùng ảnh ngoài): tròn, vòng, ô bo góc, sao, bàn tay chỉ, cúp ghép từ các khối.
    // Texture tạo một lần lúc dùng lần đầu; ngoài Editor không cần asset nào.
    public static class UiArt
    {
        static Sprite white, circle, ring, round, roundRing, star, hole, hand, lockIcon, home, replay, gear, left, right, car, carBody, carDetail, cross, barrier, trophyGold, trophyGray;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { white = circle = ring = round = roundRing = star = hole = hand = lockIcon = home = replay = gear = left = right = car = carBody = carDetail = cross = barrier = trophyGold = trophyGray = null; trophyTried = false; }

        public static Sprite White => white != null ? white : white = Make(4, 0, (x, y) => 1f);
        public static Sprite Circle => circle != null ? circle : circle = Make(128, 0, (x, y) => Aa(63.5f - Dist(x, y, 64, 64)));
        // Vòng tròn rỗng (viền dày ~9/128).
        public static Sprite Ring => ring != null ? ring : ring = Make(128, 0, (x, y) =>
        {
            float d = Dist(x, y, 64, 64);
            return Mathf.Min(Aa(63.5f - d), Aa(d - 54f));
        });
        // Ô bo góc, 9-slice (Image.Type.Sliced).
        public static Sprite Round => round != null ? round : round = Make(64, 24, (x, y) => Aa(-RoundBox(x, y, 32, 32, 32, 32, 24)));
        // Viền ô bo góc rỗng, 9-slice.
        public static Sprite RoundRing => roundRing != null ? roundRing : roundRing = Make(64, 24, (x, y) =>
        {
            float d = RoundBox(x, y, 32, 32, 32, 32, 24);
            return Mathf.Min(Aa(-d), Aa(d + 7f));
        });
        // Vuông có lỗ tròn trong suốt ở giữa: phủ tối quanh mục tiêu (tô màu bằng Image.color).
        public static Sprite Hole => hole != null ? hole : hole = Make(128, 0, (x, y) => Aa(Dist(x, y, 64, 64) - 62f));

        public static Sprite Star => star != null ? star : star = Make(128, 0, (x, y) => StarCover(x, y));

        // Bàn tay chỉ: ưu tiên ảnh Resources/UI/hand.png (Microsoft Fluent Emoji 3D "Backhand index pointing up", MIT, không có bóng đổ; xem hand_LICENSE.txt),
        // không có ảnh thì dùng bàn tay vẽ bằng code bên dưới (512px, khối liền + viền dày + tay áo xanh). Đầu ngón trỏ ở pivot (HandPivot).
        static readonly Vector2 HandPivotCode = new Vector2(200f / 512f, 468f / 512f), HandPivotPng = new Vector2(0.39f, 0.88f);   // đầu ngón trỏ của ảnh Fluent 256px: (100, 30) tính từ góc trên-trái
        static Vector2 handPivot;
        public static Vector2 HandPivot { get { var _ = Hand; return handPivot; } }
        public static Sprite Hand
        {
            get
            {
                if (hand != null) return hand;
                var png = Resources.Load<Texture2D>("UI/hand");
                if (png != null)
                {
                    png.wrapMode = TextureWrapMode.Clamp;
                    handPivot = HandPivotPng;
                    return hand = Sprite.Create(png, new Rect(0, 0, png.width, png.height), HandPivotPng, 100f);
                }
                handPivot = HandPivotCode;
                var line = new Color32(30, 35, 64, 255);
                var cuffCol = (Color32)UiTheme.Blue;
                var cuffDark = new Color32((byte)(cuffCol.r * 0.82f), (byte)(cuffCol.g * 0.82f), (byte)(cuffCol.b * 0.82f), 255);
                const int N = 512;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color32[N * N];
                for (int py = 0; py < N; py++)
                    for (int pxl = 0; pxl < N; pxl++)
                    {
                        float x = pxl + 0.5f, y = py + 0.5f;
                        float palm = RoundBox(x, y, 250, 190, 110, 100, 70);
                        float index = Capsule(x, y, 200, 250, 200, 424, 44f);
                        float f3 = Dist(x, y, 290, 276, 40f), f4 = Dist(x, y, 338, 262, 37f), f5 = Dist(x, y, 378, 240, 33f);
                        float thumb = Capsule(x, y, 168, 172, 100, 238, 33f);
                        float skin = SMin(SMin(SMin(palm, index, 18f), SMin(SMin(f3, f4, 18f), f5, 18f), 18f), thumb, 18f);
                        float cuff = RoundBox(x, y, 254, 56, 124, 50, 26);
                        float sil = Mathf.Min(skin, cuff);

                        // nền da: tối dần về phía phải-dưới + bóng mềm sát mép phải-dưới + vệt sáng
                        float dirShade = Mathf.Clamp01(((x - 256f) * 0.6f - (y - 220f) * 0.8f) / 260f + 0.3f);
                        float edge = Mathf.Clamp01((sil + 46f) / 34f) * dirShade;               // gần mép + phía phải-dưới
                        float k = 1f - 0.06f * dirShade - 0.08f * edge;
                        var fill = new Color32((byte)(255 * k), (byte)(224 * k), (byte)(189 * k), 255);
                        float nail = RoundBox(x, y, 200, 428, 27, 34, 22);
                        if (nail < 0f && skin < -16f) fill = Color32.Lerp(fill, new Color32(255, 244, 236, 255), Aa(-nail - 1.5f));
                        fill = Color32.Lerp(fill, new Color32(255, 255, 255, 255), 0.4f * Mathf.Clamp01((22f - Mathf.Sqrt((x - 172f) * (x - 172f) * 2.2f + (y - 350f) * (y - 350f) * 0.18f)) / 6f));
                        // nếp mảnh (4px): giữa các ngón gập, gốc ngón trỏ, ngón cái
                        float crease = Mathf.Min(
                            Mathf.Min(SegDist(x, y, 316, 262, 322, 214), SegDist(x, y, 360, 246, 366, 200)),
                            Mathf.Min(SegDist(x, y, 246, 244, 250, 206), SegDist(x, y, 150, 210, 186, 188))) - 2f;
                        if (crease < 0f && skin < -14f && cuff > 4f) fill = Color32.Lerp(fill, line, Aa(-crease));
                        // tay áo
                        if (cuff < 0f)
                        {
                            float cs = Mathf.Clamp01(((x - 254f) * 0.5f - (y - 56f) * 0.2f) / 120f + 0.4f);
                            fill = Color32.Lerp(cuffCol, cuffDark, cs * 0.6f);
                            if (y > 76f && y < 88f && Mathf.Abs(x - 254f) < 100f) fill = Color32.Lerp(fill, new Color32(255, 255, 255, 255), 0.25f);   // vệt sáng
                        }
                        else if (cuff < 5f && skin < 0f) fill = Color32.Lerp(fill, line, Aa(5f - cuff - 1f) * Aa(-skin - 0.1f));   // mép trên tay áo đè lên da
                        // viền ngoài ~12px theo silhouette
                        var c = Color32.Lerp(line, fill, Aa(-(sil + 12f)));
                        c.a = (byte)(Aa(-sil) * 255f);
                        px[py * N + pxl] = c;
                    }
                tex.SetPixels32(px);
                tex.Apply(true, true);
                hand = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
                return hand;
            }
        }

        // ----- biểu tượng cho HUD / sảnh (trắng, tô màu bằng Image.color; Car có màu riêng) -----

        // Ổ khoá: thân khối bo góc + quai chữ U + lỗ khoá trong suốt.
        public static Sprite Lock => lockIcon != null ? lockIcon : lockIcon = Cover(128, 128, (x, y) =>
        {
            float body = RoundBox(x, y, 64, 44, 38, 32, 11);
            float shackle = y >= 78f ? Mathf.Abs(Dist(x, y, 64, 78) - 22f) - 7f
                : Mathf.Min(Box(x, y, 42f, 70f, 7f, 10f), Box(x, y, 86f, 70f, 7f, 10f));
            float hole = Mathf.Min(Dist(x, y, 64, 50) - 8f, Box(x, y, 64f, 38f, 4f, 10f));
            return Mathf.Min(Aa(-Mathf.Min(body, shackle)), Aa(hole));
        });

        // Nhà: mái tam giác + thân + cửa.
        public static Sprite Home => home != null ? home : home = Cover(128, 128, (x, y) =>
        {
            float roof = TriangleSd(x, y, 64f, 114f, 6f, 62f, 122f, 62f) - 3f;
            float walls = RoundBox(x, y, 64, 40, 40, 28, 6);
            float door = RoundBox(x, y, 64, 26, 11, 20, 8);
            float cut = Mathf.Min(Box(x, y, 64f, 18f, 11f, 10f), door);
            return Mathf.Min(Aa(-Mathf.Min(roof, walls)), Aa(cut));
        });

        // Mũi tên vòng (Chơi lại): cung gần tròn hở ở phía trên bên phải, đầu mũi tên chỉ lên.
        public static Sprite Replay => replay != null ? replay : replay = Cover(128, 128, (x, y) =>
        {
            const float R = 35f;
            float d = Dist(x, y, 64, 64);
            float ang = Mathf.Atan2(y - 64f, x - 64f) * Mathf.Rad2Deg; if (ang < 0f) ang += 360f;
            float arc = Mathf.Abs(d - R) - 8.5f;
            if (ang > 12f && ang < 82f) arc = 99f;                                   // khoảng hở
            float cap = Dist(x, y, 64f + R * Mathf.Cos(82f * Mathf.Deg2Rad), 64f + R * Mathf.Sin(82f * Mathf.Deg2Rad)) - 8.5f;
            float a = 12f * Mathf.Deg2Rad;
            float bx = 64f + R * Mathf.Cos(a), by = 64f + R * Mathf.Sin(a);          // tâm đáy mũi tên (trên cung, góc 12°)
            float tx = -Mathf.Sin(a), ty = Mathf.Cos(a), nx = Mathf.Cos(a), ny = Mathf.Sin(a);
            float head = TriangleSd(x, y, bx + tx * 30f, by + ty * 30f, bx + nx * 21f, by + ny * 21f, bx - nx * 21f, by - ny * 21f);
            return Aa(-Mathf.Min(arc, Mathf.Min(cap, head)));
        });

        // Bánh răng (Cài đặt): thân tròn + 8 răng bo góc + lỗ tròn giữa.
        public static Sprite Gear => gear != null ? gear : gear = Cover(128, 128, (x, y) =>
        {
            float d = Dist(x, y, 64, 64, 36f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                float u = (x - 64f) * c + (y - 64f) * s, v = -(x - 64f) * s + (y - 64f) * c;   // toạ độ trong hệ của răng i
                d = Mathf.Min(d, RoundBox(u, v, 46f, 0f, 14f, 10f, 4f));
            }
            return Aa(-Mathf.Max(d, 13f - Dist(x, y, 64, 64)));
        });

        // ----- âm thanh / cài đặt: nốt nhạc, loa, bảng gỗ -----
        static Sprite note, speaker, speakerOff, wood;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetAudioArt() { note = speaker = speakerOff = wood = null; }

        // Nốt nhạc đôi (Nhạc nền): 2 đầu nốt tròn + 2 cán + thanh nối.
        public static Sprite Note => note != null ? note : note = Cover(128, 128, (x, y) => Aa(-Mathf.Min(
            Mathf.Min(Dist(x, y, 38, 32, 17f), Dist(x, y, 92, 22, 17f)),
            Mathf.Min(Mathf.Min(Capsule(x, y, 53, 32, 53, 100, 6f), Capsule(x, y, 107, 22, 107, 90, 6f)), Capsule(x, y, 53, 100, 107, 90, 9f)))));

        // Loa (Âm thanh): thân + loa nón + 2 sóng; bản "tắt" thay sóng bằng dấu X.
        public static Sprite Speaker => speaker != null ? speaker : speaker = Cover(128, 128, (x, y) =>
        {
            float ang = Mathf.Atan2(y - 64f, x - 80f) * Mathf.Rad2Deg, d = Dist(x, y, 80, 64);
            float waves = Mathf.Abs(ang) < 44f ? Mathf.Min(Mathf.Abs(d - 28f), Mathf.Abs(d - 48f)) - 5.5f : 99f;
            return Aa(-Mathf.Min(SpeakerBody(x, y), waves));
        });

        public static Sprite SpeakerOff => speakerOff != null ? speakerOff : speakerOff = Cover(128, 128, (x, y) =>
            Aa(-Mathf.Min(SpeakerBody(x, y), Mathf.Min(Capsule(x, y, 92, 42, 122, 86, 7f), Capsule(x, y, 92, 86, 122, 42, 7f)))));

        static float SpeakerBody(float x, float y) => Mathf.Min(RoundBox(x, y, 30, 64, 15, 18, 5),
            Mathf.Min(TriangleSd(x, y, 42, 46, 42, 82, 74, 108), TriangleSd(x, y, 42, 46, 74, 108, 74, 20)));

        // Bảng gỗ 640x592 (hiển thị 800x740): khung gỗ sẫm bo góc + 5 tấm ván ngang (sắc độ khác nhau, vân gỗ, khe giữa ván, mối nối so le) + 4 đinh tán ở góc.
        const int WoodW = 640, WoodH = 592;
        public static Sprite WoodBoard => wood != null ? wood : wood = Pixels(WoodW, WoodH, WoodPixel);

        static Color32 WoodPixel(float x, float y)
        {
            const float F = 34f, PlankH = (WoodH - 2 * F) / 5f;
            float inner = -RoundBox(x, y, WoodW / 2f, WoodH / 2f, WoodW / 2f, WoodH / 2f, 34f);   // khoảng cách vào trong từ mép (px)
            float alpha = Mathf.Clamp01(inner + 0.5f);
            if (alpha <= 0f) return new Color32(0, 0, 0, 0);
            Color c;
            if (inner < F)   // khung: vân chạy dọc theo cạnh
            {
                bool sideBar = x < F || x > WoodW - F;
                float g = sideBar ? Vn(x * 0.4f, y * 0.012f) : Vn(x * 0.012f, y * 0.4f);
                c = new Color(0.42f, 0.24f, 0.11f) * (0.82f + 0.36f * g);
                if (inner < 3f) c = new Color(0.17f, 0.09f, 0.04f);                       // viền ngoài tối
                else if (inner < 6f) c *= 1.18f;                                          // gờ sáng
                else if (inner > F - 5f) c = new Color(0.20f, 0.11f, 0.05f);             // rãnh tối giữa khung và ván
            }
            else
            {
                int p = Mathf.Clamp((int)((y - F) / PlankH), 0, 4);
                float ly = y - F - p * PlankH, tone = 0.90f + 0.20f * Hash(p, 3);
                float n = Vn(x * 0.006f + p * 5.3f, ly * 0.05f), rings = 0.5f + 0.5f * Mathf.Sin(ly * 0.30f + 6f * n + p);
                float streak = Vn(x * 0.02f + p * 9.1f, ly * 0.9f);
                float k = tone * (0.84f + 0.12f * rings + 0.07f * streak);
                c = new Color(0.74f, 0.47f, 0.23f) * k;
                float jx = F + 120f + Hash(p, 7) * (WoodW - 2 * F - 240f);                // mối nối ngang của tấm ván p (so le giữa các tấm)
                bool gap = ly < 2.5f || ly > PlankH - 0.5f || Mathf.Abs(x - jx) < 1.5f;
                if (gap) c = new Color(0.20f, 0.11f, 0.05f);
                else if (ly < 8f || Mathf.Abs(x - jx) < 5f) c *= 0.9f;                    // bóng nhẹ cạnh khe
                else if (ly > PlankH - 6f) c *= 1.06f;
            }
            for (int i = 0; i < 4; i++)   // đinh tán thép ở 4 góc, có vệt sáng
            {
                float nx = (i & 1) == 0 ? 22f : WoodW - 22f, ny = (i & 2) == 0 ? 22f : WoodH - 22f, dn = Dist(x, y, nx, ny);
                if (dn < 10.5f) c = dn >= 8f ? new Color(0.12f, 0.07f, 0.03f) : new Color(0.58f, 0.60f, 0.64f) * (0.75f + 0.45f * Mathf.Clamp01(1f - Dist(x, y, nx - 2.5f, ny + 2.5f) / 9f));
            }
            return new Color32((byte)(Mathf.Clamp01(c.r) * 255f), (byte)(Mathf.Clamp01(c.g) * 255f), (byte)(Mathf.Clamp01(c.b) * 255f), (byte)(alpha * 255f));
        }

        static float Hash(int x, int y) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; } }

        // Nhiễu giá trị 2D (nội suy mượt giữa các nút lưới ngẫu nhiên) cho vân gỗ.
        static float Vn(float x, float y)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi; fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash(xi, yi), Hash(xi + 1, yi), fx), Mathf.Lerp(Hash(xi, yi + 1), Hash(xi + 1, yi + 1), fx), fy);
        }

        // Mũi tên trái / phải: chữ V dày đầu tròn.
        public static Sprite ArrowLeft => left != null ? left : left = Chevron(false);
        public static Sprite ArrowRight => right != null ? right : right = Chevron(true);

        static Sprite Chevron(bool flip) => Cover(128, 128, (x, y) =>
        {
            if (flip) x = 128f - x;
            float d = Mathf.Min(Capsule(x, y, 84, 20, 44, 64, 11f), Capsule(x, y, 44, 64, 84, 108, 11f));
            return Aa(-d);
        });

        // Xe hoạt hình nhìn ngang (mũi bên phải) cho sảnh: thân đỏ, kính xanh, bánh có viền sẫm.
        public static Sprite Car
        {
            get
            {
                if (car != null) return car;
                var line = new Color32(60, 26, 44, 255);
                var red = new Color32(240, 74, 70, 255); var redDark = new Color32(196, 46, 56, 255);
                var glass = new Color32(170, 226, 255, 255); var tire = new Color32(56, 50, 70, 255);
                var hub = new Color32(220, 224, 236, 255); var lamp = new Color32(255, 226, 90, 255);
                var shapes = new (System.Func<float, float, float> sd, Color32 fill)[]
                {
                    ((x, y) => RoundBox(x, y, 122, 86, 54, 30, 24), redDark),            // cabin
                    ((x, y) => RoundBox(x, y, 128, 54, 108, 30, 20), red),               // thân
                    ((x, y) => RoundBox(x, y, 100, 88, 24, 17, 8), glass),               // kính sau
                    ((x, y) => RoundBox(x, y, 150, 88, 24, 17, 8), glass),               // kính trước
                    ((x, y) => RoundBox(x, y, 128, 40, 100, 5, 2), redDark),             // đường gân thân
                    ((x, y) => Dist(x, y, 226, 60) - 9f, lamp),                           // đèn pha
                    ((x, y) => Dist(x, y, 30, 60) - 7f, new Color32(255, 110, 90, 255)), // đèn hậu
                    ((x, y) => Dist(x, y, 70, 30) - 25f, tire), ((x, y) => Dist(x, y, 70, 30) - 10f, hub),
                    ((x, y) => Dist(x, y, 186, 30) - 25f, tire), ((x, y) => Dist(x, y, 186, 30) - 10f, hub),
                };
                car = Pixels(256, 128, (x, y) =>
                {
                    float u = float.MaxValue; Color32 c = default; bool set = false;
                    for (int i = shapes.Length - 1; i >= 0; i--)
                    {
                        float d = shapes[i].sd(x, y);
                        u = Mathf.Min(u, d);
                        if (!set && d < 0f) { c = d > -4f ? line : shapes[i].fill; set = true; }
                    }
                    if (!set) c = line;
                    c.a = (byte)(Aa(-u) * 255f);
                    return c;
                });
                return car;
            }
        }

        // ----- hình cho hướng dẫn (hộp minh hoạ + gợi ý trên bàn) -----

        // Xe nhìn ngang tô được màu: lớp thân (trắng/xám, nhân với Image.color) + lớp chi tiết (kính, bánh, đèn, giữ nguyên màu). Xếp chồng cùng một RectTransform.
        public static Sprite CarBody => carBody != null ? carBody : carBody = Compose(new (System.Func<float, float, float>, Color32)[]
        {
            ((x, y) => RoundBox(x, y, 122, 86, 54, 30, 24), new Color32(205, 205, 205, 255)),   // cabin
            ((x, y) => RoundBox(x, y, 128, 54, 108, 30, 20), new Color32(255, 255, 255, 255)),  // thân
            ((x, y) => RoundBox(x, y, 128, 40, 100, 5, 2), new Color32(205, 205, 205, 255)),    // đường gân
        });

        public static Sprite CarDetail => carDetail != null ? carDetail : carDetail = Compose(new (System.Func<float, float, float>, Color32)[]
        {
            ((x, y) => RoundBox(x, y, 100, 88, 24, 17, 8), new Color32(170, 226, 255, 255)),
            ((x, y) => RoundBox(x, y, 150, 88, 24, 17, 8), new Color32(170, 226, 255, 255)),
            ((x, y) => Dist(x, y, 226, 60) - 9f, new Color32(255, 226, 90, 255)),
            ((x, y) => Dist(x, y, 30, 60) - 7f, new Color32(255, 110, 90, 255)),
            ((x, y) => Dist(x, y, 70, 30) - 25f, new Color32(56, 50, 70, 255)), ((x, y) => Dist(x, y, 70, 30) - 10f, new Color32(220, 224, 236, 255)),
            ((x, y) => Dist(x, y, 186, 30) - 25f, new Color32(56, 50, 70, 255)), ((x, y) => Dist(x, y, 186, 30) - 10f, new Color32(220, 224, 236, 255)),
        });

        static Sprite Compose((System.Func<float, float, float> sd, Color32 fill)[] shapes) =>
            Pixels(256, 128, (x, y) =>
            {
                var line = new Color32(60, 26, 44, 255);
                float u = float.MaxValue; Color32 c = default; bool set = false;
                for (int i = shapes.Length - 1; i >= 0; i--)
                {
                    float d = shapes[i].sd(x, y);
                    u = Mathf.Min(u, d);
                    if (!set && d < 0f) { c = d > -4f ? line : shapes[i].fill; set = true; }
                }
                if (!set) c = line;
                c.a = (byte)(Aa(-u) * 255f);
                return c;
            });

        // Dấu X đỏ viền trắng (màu cố định, không tô): xe bị chặn / bãi đầy.
        public static Sprite Cross => cross != null ? cross : cross = Pixels(128, 128, (x, y) =>
        {
            float d = Mathf.Min(Capsule(x, y, 30, 30, 98, 98, 12f), Capsule(x, y, 30, 98, 98, 30, 12f));
            var c = d < 0f ? new Color32(232, 52, 64, 255) : new Color32(255, 255, 255, 255);
            c.a = (byte)(Aa(6f - d) * 255f);
            return c;
        });

        // Rào mini sọc xanh-trắng chéo (màu cố định, như rào 3D).
        public static Sprite Barrier => barrier != null ? barrier : barrier = Pixels(128, 64, (x, y) =>
        {
            float d = RoundBox(x, y, 64, 32, 62, 28, 10);
            bool blue = (int)Mathf.Floor((x + y) / 15f) % 2 == 0;
            var c = d > -4f ? new Color32(30, 48, 96, 255) : blue ? new Color32(46, 110, 220, 255) : new Color32(246, 248, 252, 255);
            c.a = (byte)(Aa(-d) * 255f);
            return c;
        });

        // Nền chuyển màu dọc (top -> bottom), 9-slice không cần; tạo mới mỗi lần gọi.
        public static Sprite Gradient(Color top, Color bottom)
        {
            const int H = 128;
            var tex = new Texture2D(4, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[4 * H];
            for (int y = 0; y < H; y++)
            {
                var c = (Color32)Color.Lerp(bottom, top, y / (H - 1f));
                for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, 4, H), new Vector2(0.5f, 0.5f), 100f);
        }

        // ----- dựng UI nhanh (đúng layer của cha: camera UI chỉ vẽ layer UI) -----

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static Image NewImage(string name, Transform parent, Sprite sprite, Color color, bool sliced = false)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = color; img.raycastTarget = false;
            if (sliced) img.type = Image.Type.Sliced;
            return img;
        }

        public static Text NewText(string name, Transform parent, Font font, string text, int size, Color color, FontStyle style = FontStyle.Bold, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.color = color; t.fontStyle = style; t.alignment = anchor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        // Cúp: ảnh Resources/UI/trophy.png (Microsoft Fluent Emoji 3D "Trophy", MIT, xem trophy_LICENSE.txt); chưa đạt = bản xám làm MỘT lần từ chính ảnh đó
        // (cache static, không tạo texture mới mỗi lần gọi). Thiếu ảnh thì ghép từ khối UI như trước. Ảnh giữ tỉ lệ (preserveAspect).
        const string TrophyImg = "TrophyImg";
        static bool trophyTried;
        static void LoadTrophy()
        {
            if (trophyTried) return;
            trophyTried = true;
            var png = Resources.Load<Texture2D>("UI/trophy");
            if (png == null) return;
            png.wrapMode = TextureWrapMode.Clamp;
            trophyGold = Sprite.Create(png, new Rect(0, 0, png.width, png.height), new Vector2(0.5f, 0.5f), 100f);
            var src = png.isReadable && png.format == TextureFormat.RGBA32 ? png.GetPixels32() : null;   // meta: đọc được + không nén
            if (src == null) { trophyGray = trophyGold; return; }
            var gray = new Texture2D(png.width, png.height, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            for (int i = 0; i < src.Length; i++)
            {
                float l = (0.30f * src[i].r + 0.59f * src[i].g + 0.11f * src[i].b) * 0.62f + 22f;   // xám, tối hơn bản màu
                src[i] = new Color32((byte)l, (byte)l, (byte)(l * 1.06f), (byte)(src[i].a * 0.85f));
            }
            gray.SetPixels32(src); gray.Apply(true, true);
            trophyGray = Sprite.Create(gray, new Rect(0, 0, gray.width, gray.height), new Vector2(0.5f, 0.5f), 100f);
        }

        public static void Trophy(RectTransform holder, bool gold)
        {
            LoadTrophy();
            if (trophyGold != null)
            {
                Transform t = null;
                for (int i = holder.childCount - 1; i >= 0; i--)
                {
                    var c = holder.GetChild(i);
                    if (c.name == TrophyImg) t = c; else Object.Destroy(c.gameObject);   // bỏ phần vẽ bằng khối của lần gọi cũ
                }
                var img = t != null ? t.GetComponent<Image>() : UiArt.NewImage(TrophyImg, holder, null, Color.white);
                var rt = img.rectTransform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                img.sprite = gold ? trophyGold : trophyGray; img.preserveAspect = true;
                return;
            }
            for (int i = holder.childCount - 1; i >= 0; i--) Object.Destroy(holder.GetChild(i).gameObject);
            var body = gold ? new Color(1f, 0.8f, 0.15f) : new Color(0.42f, 0.44f, 0.5f);
            var dark = gold ? new Color(0.85f, 0.58f, 0.05f) : new Color(0.32f, 0.34f, 0.4f);
            var shine = gold ? new Color(1f, 0.96f, 0.7f) : new Color(0.55f, 0.57f, 0.62f);
            Part(holder, Ring, dark, 0.04f, 0.50f, 0.40f, 0.86f);    // quai trái
            Part(holder, Ring, dark, 0.60f, 0.50f, 0.96f, 0.86f);    // quai phải
            Part(holder, Round, body, 0.26f, 0.56f, 0.74f, 0.92f, true);   // miệng cúp
            Part(holder, Circle, body, 0.26f, 0.34f, 0.74f, 0.82f);        // bầu cúp
            Part(holder, White, dark, 0.44f, 0.18f, 0.56f, 0.40f);   // chân
            Part(holder, Round, dark, 0.26f, 0.05f, 0.74f, 0.22f, true);   // đế
            Part(holder, Star, shine, 0.38f, 0.50f, 0.62f, 0.78f);   // sao trên thân
        }

        static void Part(RectTransform holder, Sprite s, Color c, float x0, float y0, float x1, float y1, bool sliced = false)
        {
            var img = NewImage("Part", holder, s, c, sliced);
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // ----- vẽ pixel -----

        static float Dist(float x, float y, float cx, float cy) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
        static float Aa(float signedInside) => Mathf.Clamp01(signedInside + 0.5f);   // >0 = trong hình; chuyển thành alpha có khử răng cưa

        // Khoảng cách có dấu tới hộp bo góc (âm = bên trong).
        static float RoundBox(float x, float y, float cx, float cy, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(x - cx) - (hx - r), qy = Mathf.Abs(y - cy) - (hy - r);
            return Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static float Dist(float x, float y, float cx, float cy, float r) => Dist(x, y, cx, cy) - r;   // khoảng cách có dấu tới hình tròn

        // Hợp mềm hai khoảng cách có dấu (k = độ rộng vùng trộn, px).
        static float SMin(float a, float b, float k)
        {
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        static float SegDist(float px, float py, float ax, float ay, float bx, float by) => Mathf.Sqrt(SegDist2(px, py, ax, ay, bx, by));

        static float Capsule(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float px = x - ax, py = y - ay, dx = bx - ax, dy = by - ay;
            float h = Mathf.Clamp01((px * dx + py * dy) / (dx * dx + dy * dy));
            float ex = px - dx * h, ey = py - dy * h;
            return Mathf.Sqrt(ex * ex + ey * ey) - r;
        }

        // Độ phủ của ngôi sao 5 cánh (lấy mẫu 3x3 mỗi pixel).
        static float StarCover(float px, float py)
        {
            int hit = 0;
            for (int sy = 0; sy < 3; sy++)
                for (int sx = 0; sx < 3; sx++)
                    if (InStar((px + (sx - 1) / 3f - 64f) / 62f, (py + (sy - 1) / 3f - 62f) / 62f)) hit++;
            return hit / 9f;
        }

        static bool InStar(float x, float y)
        {
            // Đa giác 10 đỉnh: bán kính ngoài 1, trong 0.45; đỉnh đầu hướng lên.
            bool inside = false;
            for (int i = 0, j = 9; i < 10; j = i++)
            {
                float ai = Mathf.PI / 2f + i * Mathf.PI / 5f, aj = Mathf.PI / 2f + j * Mathf.PI / 5f;
                float ri = (i & 1) == 0 ? 1f : 0.45f, rj = (j & 1) == 0 ? 1f : 0.45f;
                float xi = Mathf.Cos(ai) * ri, yi = Mathf.Sin(ai) * ri, xj = Mathf.Cos(aj) * rj, yj = Mathf.Sin(aj) * rj;
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }

        static float Box(float x, float y, float cx, float cy, float hx, float hy)
        {
            float qx = Mathf.Abs(x - cx) - hx, qy = Mathf.Abs(y - cy) - hy;
            return Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f);
        }

        // Khoảng cách có dấu tới tam giác (âm = bên trong).
        static float TriangleSd(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float d = Mathf.Min(SegDist2(px, py, ax, ay, bx, by), Mathf.Min(SegDist2(px, py, bx, by, cx, cy), SegDist2(px, py, cx, cy, ax, ay)));
            float s1 = (bx - ax) * (py - ay) - (by - ay) * (px - ax), s2 = (cx - bx) * (py - by) - (cy - by) * (px - bx), s3 = (ax - cx) * (py - cy) - (ay - cy) * (px - cx);
            bool inside = (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
            return inside ? -Mathf.Sqrt(d) : Mathf.Sqrt(d);
        }

        static float SegDist2(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float h = Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy));
            float ex = px - ax - dx * h, ey = py - ay - dy * h;
            return ex * ex + ey * ey;
        }

        // Sprite trắng w x h từ hàm độ phủ alpha (0..1) theo pixel.
        static Sprite Cover(int w, int h, System.Func<float, float, float> alpha) =>
            Pixels(w, h, (x, y) => new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x, y)) * 255f)));

        static Sprite Pixels(int w, int h, System.Func<float, float, Color32> color)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = color(x + 0.5f, y + 0.5f);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite Make(int size, int border, System.Func<float, float, float> alpha) =>
            Make(size, border, alpha, (x, y) => new Color32(255, 255, 255, (byte)(alpha(x, y) * 255f)));

        static Sprite Make(int size, int border, System.Func<float, float, float> unused, System.Func<float, float, Color32> color)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = color(x + 0.5f, y + 0.5f);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }
    }
}
