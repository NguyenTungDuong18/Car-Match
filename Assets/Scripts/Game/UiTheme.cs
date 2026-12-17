using UnityEngine;
using UnityEngine.UI;

namespace CarMatch.Game
{
    // Bộ màu + số đo UI gom một chỗ (phong cách game casual mobile: phẳng có chiều sâu, ấm, ít màu).
    //  - Nút: mặt + "lip" đáy tối cùng tông (Lip(face)); chỉ 3 màu nút: xanh lá (chính), xanh dương (phụ), đỏ (nguy hiểm/thoát); vàng dành cho huy hiệu/sao.
    //  - Thẻ: kem ấm + viền kem đậm + lip; ô con kem đậm có viền; ruy băng tiêu đề màu teal/nâu, phẳng, KHÔNG phải màu nút.
    //  - Chữ trắng trên nút/ruy băng có viền 3px màu = lip của chính nút đó; chữ trên nền kem không viền.
    //  - Bo góc theo bậc (px Canvas 1080): thẻ 48, nút lớn 36, nút icon 24, ô con 28.
    // Mọi màu UI (SceneBuilder, GameUI, RewardFx...) lấy từ đây; muốn đổi diện mạo cả game chỉ sửa file này rồi Rebuild scene.
    public static class UiTheme
    {
        // nền
        public static readonly Color BgTop = Hex(0x2B3E82);
        public static readonly Color BgBottom = Hex(0x4A3C84);
        public static readonly Color Bar = Hex(0x1F2A5C, 0.90f);                        // thanh HUD, nhãn bán trong suốt
        public static readonly Color Overlay = Hex(0x1A1030, 0.65f);                    // lớp phủ tối sau bảng
        public static readonly Color Deco = new Color(1f, 1f, 1f, 0.06f);               // vòng/sao trang trí nền sảnh
        // nút (mặt) và lip đáy tương ứng
        public static readonly Color Green = Hex(0x4CC35A), GreenLip = Hex(0x2E8B3F);   // nút chính (Chơi / Tiếp)
        public static readonly Color Blue = Hex(0x3F8EEA), BlueLip = Hex(0x2A5FB0);     // nút phụ
        public static readonly Color Red = Hex(0xE5524A), RedLip = Hex(0xA8302B);       // nguy hiểm / cảnh báo
        public static readonly Color Gold = Hex(0xFFC933), GoldLip = Hex(0xD4901A), GoldEdge = Hex(0xA9650F);   // huy hiệu, sao
        public static readonly Color Gray = Hex(0x8F94AB), GrayLip = Hex(0x646A84);     // màn khoá
        public static readonly Color Orange = Hex(0xF59A23);                            // chỉ cảnh báo nhẹ (đồng hồ bãi chờ còn 2 chỗ, hình minh hoạ)
        public static readonly Color Purple = Hex(0x8F63E6);                            // chỉ cho màu xe trong hình minh hoạ
        // ruy băng tiêu đề (phẳng, không lip)
        public static readonly Color Teal = Hex(0x2E7D8C), Brown = Hex(0x7A4B2A);
        // thẻ / chữ
        public static readonly Color Cream = Hex(0xFFF4DC);                             // mặt thẻ
        public static readonly Color CreamEdge = Hex(0xD9B97F);                         // viền thẻ
        public static readonly Color CreamLip = Hex(0xC9A468);                          // lip đáy thẻ
        public static readonly Color CreamDeep = Hex(0xF6E3B8);                         // ô con trong thẻ (ô minh hoạ, hộp gợi ý, hàng thành tựu)
        public static readonly Color CellEdge = Hex(0xE4C98F);                          // viền ô con; chấm trang tắt
        public static readonly Color Ink = Hex(0x4A2E1A);                               // chữ nâu đậm trên thẻ kem
        public static readonly Color InkSoft = Hex(0x8A6A4C);
        public static readonly Color White = Color.white;
        public static readonly Color StarOff = new Color(0.30f, 0.22f, 0.16f, 0.25f);   // sao chưa đạt (alpha < 0.9 để test phân biệt)
        public static readonly Color StarOn = Hex(0xFFCB2E);
        public static readonly Color ShadowColor =new Color(0f, 0f, 0f, 0.25f);             // bóng cứng lệch xuống, không blur
        // số đo (px Canvas 1080 rộng)
        public const float LipHeight = 10f;                                             // lip nút lớn
        public const float LipIcon = 6f;                                                // lip nút icon
        public const float RadCard = 48f, RadButton = 36f, RadIcon = 24f, RadCell = 28f;
        public const float ShadowDrop = 8f;

        public static Color Hex(int rgb, float a = 1f) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        public static Color Darker(Color c, float k = 0.62f) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        // Lip (gờ đáy / màu viền chữ) của một màu mặt: bảng màu cố định cho các màu nút, các màu khác tối đi.
        public static Color Lip(Color face)
        {
            if (Near(face, Green)) return GreenLip;
            if (Near(face, Blue)) return BlueLip;
            if (Near(face, Red)) return RedLip;
            if (Near(face, Gold)) return GoldLip;
            if (Near(face, Gray)) return GrayLip;
            if (Near(face, Teal) || Near(face, Brown)) return Darker(face, 0.7f);
            return Darker(face, 0.68f);
        }

        static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.02f;

        // Bán kính bo góc (px Canvas) -> pixelsPerUnitMultiplier của ảnh 9-slice UiArt.Round (góc gốc 24px).
        public static float Ppum(float radius) => 24f / radius;

        // Tô lại một "tấm" (root Image = gờ đáy, con "Face" = mặt) theo màu mặt (+ màu lip tuỳ chọn).
        public static void PaintPlate(Transform root, Color face) => PaintPlate(root, face, Lip(face));

        public static void PaintPlate(Transform root, Color face, Color lip)
        {
            root.GetComponent<Image>().color = lip;
            root.Find("Face").GetComponent<Image>().color = face;
        }

        // Tô lại một nút tạo bởi SceneBuilder.MakeButton (cả gờ, mặt và viền chữ của nhãn).
        public static void Paint(Button b, Color face)
        {
            PaintPlate(b.transform, face);
            var label = b.GetComponentInChildren<Text>(true);
            if (label != null) { var o = label.GetComponent<Outline>(); if (o != null) o.effectColor = Lip(face); }
        }
    }
}
