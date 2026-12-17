using System;
using UnityEngine;

namespace CarMatch.Game
{
    [Serializable]
    public struct ColorEntry
    {
        public string name;
        public Color color;
        public ColorEntry(string n, Color c) { name = n; color = c; }
    }

    // MỌI con số chỉnh được của phần hiển thị nằm ở đây (Assets/Settings/GameConfig.asset).
    [CreateAssetMenu(menuName = "CarMatch/GameConfig", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Kích thước (đơn vị thế giới)")]
        [Tooltip("Cạnh một ô lưới. Đổi số này là phóng to/thu nhỏ cả bàn (camera tự căn lại).")]
        public float cellSize = 1f;
        [Tooltip("Độ dày tấm ô lưới.")]
        public float tileHeight = 0.06f;
        [Tooltip("Viền sàn nhô ra ngoài mép lưới.")]
        public float floorMargin = 0.35f;
        public float floorThickness = 0.3f;
        [Tooltip("Bề ngang thân xe so với cạnh ô (0..1).")]
        [Range(0.4f, 1f)] public float carWidthRatio = 0.78f;
        [Tooltip("Thân xe ngắn hơn length*cellSize một đoạn này để có khe giữa 2 xe nối đuôi.")]
        public float carLengthGap = 0.14f;
        [Tooltip("Chiều cao thân xe (chỉ dùng cho hộp dự phòng khi thiếu model FBX, và cho vòng sáng hướng dẫn).")]
        public float carHeight = 0.45f;
        [Tooltip("Chiều cao khối cabin/kính (hộp dự phòng khi thiếu model FBX, và cho vòng sáng hướng dẫn).")]
        public float cabinHeight = 0.25f;

        [Header("Chuyển động xe")]
        [Tooltip("Tốc độ lúc bắt đầu chạy (ô/giây).")]
        public float exitStartSpeed = 4f;
        [Tooltip("Gia tốc lúc vọt (ô/giây^2). Lớn = xe vọt nhanh.")]
        public float exitAcceleration = 45f;
        [Tooltip("Tốc độ tối đa của xe trên đường vòng (ô/giây). Nhỏ = xe đi chậm, lâu tới bãi chờ.")]
        public float roadSpeed = 18f;
        [Tooltip("Bán kính bo cua trên đường (đơn vị thế giới). Lớn = cua rộng, mượt.")]
        public float turnRadius = 0.6f;
        [Tooltip("Tốc độ tối đa khi đang vào cua (ô/giây).")]
        public float cornerSpeed = 10f;
        [Tooltip("Tốc độ khi tới ô bãi chờ (ô/giây). Xe giảm dần về mức này khi lái vào ô.")]
        public float parkSpeed = 1.5f;
        [Tooltip("Độ phanh khi vào ô (ô/giây^2). Lớn = phanh gấp, vào ô muộn hơn.")]
        public float parkDecel = 40f;
        [Tooltip("Thời gian (giây) xe trong bãi trượt sang ô mới khi thứ tự bãi đổi.")]
        public float bankShiftTime = 0.17f;
        [Tooltip("Tốc độ tối đa khi xe trong bãi trượt sang ô khác (đơn vị/giây).")]
        public float bankMaxSpeed = 60f;
        [Tooltip("Xe trong bãi thu nhỏ còn bao nhiêu lần.")]
        public float bankCarScale = 0.62f;

        [Header("Hiệu ứng")]
        [Tooltip("Số hạt khói/bụi sống cùng lúc tối đa (cả màn). Nhỏ = nhẹ máy hơn.")]
        public int fxMaxParticles = 60;
        [Tooltip("Màu bụi (lúc vọt, lúc vào cua); alpha = độ đục lúc mới sinh. Tia va chạm dùng trắng.")]
        public Color dustColor = new Color(0.72f, 0.68f, 0.6f, 0.6f);
        [Tooltip("Màu khói xả sau đuôi xe; alpha = độ đục lúc mới sinh (mờ dần về 0).")]
        public Color smokeColor = new Color(0.6f, 0.57f, 0.53f, 0.5f);
        [Tooltip("Đầu xe ngóc lên bao nhiêu độ lúc vọt.")]
        public float launchPitch = 6f;
        [Tooltip("Thời gian ngóc đầu lúc vọt (giây).")]
        public float launchPitchTime = 0.15f;
        [Tooltip("Số cụm bụi sau đuôi lúc vọt.")]
        public int launchDustCount = 3;
        [Tooltip("Khoảng cách giữa 2 hạt khói xả (giây).")]
        public float smokeInterval = 0.09f;
        [Tooltip("Kích thước tối đa của hạt khói (đơn vị thế giới).")]
        public float smokeSize = 0.14f;
        [Tooltip("Thời gian sống của hạt khói (giây): lớn dần rồi nhỏ lại.")]
        public float smokeLife = 0.4f;
        [Tooltip("Độ nghiêng thân tối đa khi vào cua (độ).")]
        public float maxRoll = 8f;
        [Tooltip("Tốc độ xoay (độ/giây) mà ở đó thân nghiêng tối đa. Nhỏ = nghiêng nhạy hơn.")]
        public float rollFullRate = 400f;
        [Tooltip("Xe chúi đầu bao nhiêu độ khi phanh vào ô.")]
        public float parkPitch = 4f;
        [Tooltip("Xe nhún phồng thêm bao nhiêu (tỉ lệ) khi vào ô.")]
        public float parkBounce = 0.08f;
        [Tooltip("Bán kính vòng sáng khi xe đỗ vào ô (đơn vị thế giới).")]
        public float parkRingRadius = 0.7f;
        [Tooltip("Thời gian vòng sáng khi đỗ (giây).")]
        public float parkRingDuration = 0.35f;
        [Tooltip("Số tia trắng bắn ra khi xe bị chặn va vào xe khác.")]
        public int sparkCount = 6;
        [Tooltip("Bán kính sóng tròn khi 3 xe nổ (đơn vị thế giới).")]
        public float matchWaveRadius = 1.6f;
        [Tooltip("Thời gian sóng tròn khi nổ (giây).")]
        public float matchWaveDuration = 0.4f;

        [Header("Xe bị chặn")]
        [Tooltip("Tốc độ xe chạy tới chỗ bị chặn (ô/giây).")]
        public float blockedSpeed = 9f;
        [Tooltip("Xe giật lùi QUÁ chỗ cũ bao nhiêu ô trước khi về đúng chỗ.")]
        public float blockedBounceDistance = 0.12f;
        [Tooltip("Thời gian xe lùi về chỗ cũ (giây).")]
        public float blockedReturnDuration = 0.3f;
        [Tooltip("Biên độ rung của xe chặn (đơn vị).")]
        public float blockerShakeAmount = 0.07f;
        public float blockerShakeDuration = 0.3f;

        [Header("Rào chắn")]
        [Tooltip("Phóng to/thu nhỏ mô hình rào (Barrier.fbx dài 0.86 ô khi = 1).")]
        public float barrierScale = 1f;
        [Tooltip("Nhãn số đếm ngược nằm cao hơn đỉnh rào bao nhiêu (đơn vị thế giới).")]
        public float barrierLabelLift = 0.3f;
        [Tooltip("Đường kính nền tròn của nhãn số (đơn vị thế giới).")]
        public float barrierLabelSize = 0.4f;
        [Tooltip("Màu chữ số trên nhãn.")]
        public Color barrierLabelColor = Color.white;
        [Tooltip("Màu nền tròn sau chữ số (tối để chữ trắng dễ đọc).")]
        public Color barrierLabelBackColor = new Color(0.03f, 0.06f, 0.18f);
        [Tooltip("Màu viền nền tròn của nhãn số.")]
        public Color barrierLabelRimColor = new Color(0.3f, 0.65f, 1f);
        [Tooltip("Thời gian rào mở (nâng lên rồi thu nhỏ biến mất), giây.")]
        public float barrierOpenDuration = 0.55f;
        [Tooltip("Rào nâng lên cao bao nhiêu khi mở (đơn vị thế giới).")]
        public float barrierLiftHeight = 0.9f;
        [Tooltip("Màu khói/vòng sáng khi rào mở; alpha = độ đục lúc sinh.")]
        public Color barrierFxColor = new Color(0.35f, 0.7f, 1f, 0.85f);
        [Tooltip("Bán kính vòng sáng khi rào mở (đơn vị thế giới).")]
        public float barrierRingRadius = 1.3f;
        [Tooltip("Số hạt khói xanh khi rào mở.")]
        public int barrierPuffCount = 8;

        [Header("Bãi chờ")]
        [Tooltip("Khoảng cách giữa tâm 2 ô bãi chờ. Số ô bãi lấy từ bankSize trong JSON.")]
        public float bankSlotSpacing = 0.6f;
        [Tooltip("Khoảng trống giữa mép dưới bàn chơi và bãi chờ.")]
        public float bankOffsetFromBoard = 0.8f;

        [Header("Match / kết thúc")]
        [Tooltip("Thời gian hiệu ứng nổ khi đủ 3 xe cùng màu (giây).")]
        public float matchPopDuration = 0.4f;
        [Tooltip("Xe phồng lên tới mức này rồi mới biến mất.")]
        public float matchPopScale = 1.35f;
        [Tooltip("Số mảnh vỡ khi 3 xe nổ.")]
        public int burstCount = 8;
        [Tooltip("Đợi bao lâu sau khi mọi xe đứng yên mới hiện bảng thắng/thua (giây).")]
        public float resultDelay = 0.3f;

        [Header("Camera")]
        [Tooltip("Góc nghiêng camera (độ). 90 = nhìn thẳng từ trên xuống.")]
        public float cameraPitch = 55f;
        [Tooltip("Góc mở camera dọc (độ). Nhỏ = gần kiểu chiếu song song.")]
        public float cameraFov = 32f;
        [Tooltip("Lề thêm quanh bàn + bãi chờ khi tự căn camera (đơn vị thế giới).")]
        public float cameraPadding = 0.5f;
        [Tooltip("Chiều cao vùng HUD phía trên (đơn vị Canvas 1080x1920) camera chừa lại.")]
        public float hudReserve = 150f;
        [Tooltip("Chừa thêm chỗ cho hộp hướng dẫn nhỏ phía trên (chỉ màn isTutorial); hộp cao 150, bắt đầu cách mép trên 158; thêm chỗ cho huy hiệu rào phía trên bàn.")]
        public float tutorialReserve = 230f;
        [Tooltip("Chừa lề dưới (đơn vị Canvas).")]
        public float bottomReserve = 40f;
        [Tooltip("Khoảng cách đổ bóng (nhỏ = bóng nét hơn).")]
        public float shadowDistance = 30f;

        [Header("Màu sắc")]
        [Tooltip("Bảng màu xe: tên phải khớp trường color trong JSON (không phân biệt hoa thường). Màu lạ -> hồng tím + cảnh báo.")]
        public ColorEntry[] palette = DefaultPalette();
        [Tooltip("Nền camera = màu sương mù (màu trời nhạt) để cỏ ở xa tan vào nền. Sảnh có nền UI đặc nên không thấy.")]
        public Color backgroundColor = new Color(0.74f, 0.85f, 0.93f);
        public Color cabinColor = new Color(0.14f, 0.19f, 0.27f);
        public Color headlightColor = new Color(1f, 0.97f, 0.8f);
        public Color highlightColor = new Color(1f, 0.9f, 0.15f);

        [Header("Bối cảnh (bãi đỗ / đường / cỏ)")]
        [Tooltip("Nền nhựa đường của bãi đỗ (bàn chơi + bãi chờ).")]
        public Color asphaltColor = new Color(0.2f, 0.21f, 0.24f);
        [Tooltip("Vạch sơn trắng: chia ô bàn, chia ô bãi chờ, vạch đứt giữa đường.")]
        public Color lineColor = new Color(0.93f, 0.93f, 0.88f);
        [Tooltip("Lề đường (bờ thấp) bao quanh bãi đỗ.")]
        public Color curbColor = new Color(0.66f, 0.67f, 0.64f);
        [Tooltip("Mặt đường nhựa chạy vòng quanh bãi đỗ.")]
        public Color roadColor = new Color(0.31f, 0.32f, 0.35f);
        [Tooltip("Mặt cỏ ngoài cùng (che kín nền camera). Dịu hơn màu xe để xe nổi bật.")]
        public Color grassColor = new Color(0.42f, 0.62f, 0.36f);
        [Tooltip("Thân cây.")]
        public Color treeLeafColor = new Color(0.3f, 0.55f, 0.32f);
        public Color treeTrunkColor = new Color(0.45f, 0.32f, 0.22f);
        [Tooltip("Mảng cỏ sáng rải trên nền cỏ cho bớt phẳng.")]
        public Color grassLightColor = new Color(0.48f, 0.67f, 0.41f);
        [Tooltip("Mảng cỏ sẫm rải trên nền cỏ cho bớt phẳng.")]
        public Color grassDarkColor = new Color(0.38f, 0.57f, 0.33f);
        [Tooltip("Vỉa hè lát gạch (dải ngoài đường vòng).")]
        public Color sidewalkColor = new Color(0.75f, 0.71f, 0.64f);
        [Tooltip("Ron giữa các viên gạch vỉa hè.")]
        public Color sidewalkJointColor = new Color(0.65f, 0.61f, 0.54f);
        [Tooltip("Tán cây thông (hình nón).")]
        public Color pineColor = new Color(0.25f, 0.47f, 0.3f);
        [Tooltip("Bụi cây thấp và hàng rào cây.")]
        public Color bushColor = new Color(0.33f, 0.58f, 0.33f);
        [Tooltip("Màu hoa pastel trong bồn hoa (chọn luân phiên). Giữ nhạt để không trùng màu xe.")]
        public Color[] flowerColors =
        {
            new Color(0.97f, 0.78f, 0.83f), new Color(0.8f, 0.76f, 0.95f),
            new Color(0.99f, 0.94f, 0.7f), new Color(0.98f, 0.97f, 0.94f),
        };
        [Tooltip("Tường nhà/cửa hàng (chọn luân phiên). Màu kem nhạt, không chói.")]
        public Color[] wallColors =
        {
            new Color(0.93f, 0.87f, 0.75f), new Color(0.85f, 0.8f, 0.74f),
            new Color(0.79f, 0.85f, 0.88f), new Color(0.92f, 0.8f, 0.74f),
        };
        [Tooltip("Mái nhà (chọn luân phiên). Màu dịu, tránh đỏ/xanh bão hoà của xe.")]
        public Color[] roofColors =
        {
            new Color(0.7f, 0.46f, 0.4f), new Color(0.46f, 0.53f, 0.6f), new Color(0.52f, 0.6f, 0.5f),
        };
        [Tooltip("Cửa sổ nhà.")]
        public Color windowColor = new Color(0.6f, 0.76f, 0.85f);
        [Tooltip("Cửa ra vào và mái hiên cửa hàng.")]
        public Color doorColor = new Color(0.55f, 0.42f, 0.34f);
        [Tooltip("Biển báo P bãi đỗ (nền biển).")]
        public Color signColor = new Color(0.32f, 0.47f, 0.7f);
        [Tooltip("Ghế đá và thùng rác.")]
        public Color benchColor = new Color(0.6f, 0.47f, 0.35f);
        [Tooltip("Ánh nắng (đèn Directional). Ấm dịu. Đổi xong chạy lại SceneBuilder.Rebuild.")]
        public Color sunColor = new Color(1f, 0.94f, 0.84f);
        [Tooltip("Ambient: màu trời (mặt hướng lên). Đổi xong chạy lại SceneBuilder.Rebuild.")]
        public Color ambientSkyColor = new Color(0.52f, 0.6f, 0.72f);
        [Tooltip("Ambient: màu đất (mặt hướng xuống, bóng đổ ấm). Đổi xong chạy lại SceneBuilder.Rebuild.")]
        public Color ambientGroundColor = new Color(0.44f, 0.4f, 0.36f);

        [Header("Hướng dẫn cầm tay")]
        [Tooltip("Độ tối (0-1) phủ lên mọi thứ ngoài mục tiêu khi bước hướng dẫn có lockToHighlight.")]
        public float tutorialDimAlpha = 0.5f;
        [Tooltip("Chu kỳ một lần 'nhấn' của ngón tay chỉ (giây).")]
        public float guideTapPeriod = 1.1f;
        [Tooltip("Tốc độ vòng sáng nhịp đập quanh mục tiêu (rad/giây).")]
        public float guidePulseSpeed = 6f;
        [Tooltip("Tốc độ ngón tay/vòng sáng trượt sang mục tiêu mới (càng lớn càng nhanh).")]
        public float guideGlideSpeed = 10f;
        [Tooltip("Thời gian chữ hướng dẫn mới trượt/mờ vào (giây).")]
        public float tutorialTextSlideTime = 0.3f;
        [Tooltip("Thời gian ngón tay nhún + hộp chữ lắc khi chạm nhầm xe bị khoá (giây).")]
        public float tutorialNudgeTime = 0.4f;
        [Tooltip("Sau khi hoạt ảnh xe xong, đợi bấy nhiêu giây rồi mới mở bảng thông tin lớn (giây).")]
        public float tutorialPanelDelay = 0.45f;

        [Header("Khen thưởng")]
        [Tooltip("Số lượt chạm tối đa chứa 2 lần ghép liên tiếp thì tính Combo (3: ghép ở lượt 5 và lượt 7 là combo).")]
        public int comboTapWindow = 3;
        [Tooltip("Thời gian chữ khen bật lên rồi bay lên mờ dần (giây).")]
        public float praiseDuration = 1.2f;
        [Tooltip("Cỡ chữ khen (đơn vị Canvas).")]
        public int praiseFontSize = 96;
        [Tooltip("Chữ khen bay lên bao nhiêu (đơn vị Canvas).")]
        public float praiseRise = 170f;
        [Tooltip("Tính sao: 3 sao nếu bãi chờ đông nhất <= số này VÀ số lần chạm xe bị chặn <= star3MaxBlocked.")]
        public int star3MaxBank = 4;
        [Tooltip("Tính sao: số lần chạm xe bị chặn tối đa để được 3 sao.")]
        public int star3MaxBlocked = 2;
        [Tooltip("Tính sao: 2 sao nếu bãi chờ đông nhất <= số này (còn lại 1 sao).")]
        public int star2MaxBank = 5;
        [Tooltip("Khoảng cách giữa 2 ngôi sao hiện lần lượt trên bảng thắng (giây).")]
        public float starPopInterval = 0.35f;
        [Tooltip("Thời gian một ngôi sao nảy vào (giây).")]
        public float starPopDuration = 0.45f;
        [Tooltip("Số mảnh pháo giấy bắn ra từ MỖI góc khi thắng.")]
        public int confettiPerSide = 45;
        [Tooltip("Thời gian sống của mảnh pháo giấy (giây).")]
        public float confettiLife = 2.6f;
        [Tooltip("Lực kéo xuống của pháo giấy (đơn vị Canvas/giây^2).")]
        public float confettiGravity = 1500f;
        [Tooltip("Thời gian toast thành tựu hiện cả vào + giữ + ra (giây).")]
        public float toastDuration = 2.5f;
        [Tooltip("Thời gian toast trượt vào / ra (giây).")]
        public float toastSlideTime = 0.35f;

        [Header("Vật liệu")]
        [Tooltip("Material Standard gốc; mọi màu được nhân bản từ đây (SceneBuilder tự gán).")]
        public Material baseMaterial;
        [Tooltip("Material Standard chế độ Fade (Assets/Materials/FxFade.mat) cho khói, bụi, vòng sáng, mảnh vỡ: mờ dần bằng alpha.")]
        public Material fxMaterial;
        public Material FxMat => fxMaterial != null ? fxMaterial : baseMaterial;

        public static ColorEntry[] DefaultPalette() => new[]
        {
            new ColorEntry("Red",    new Color(0.93f, 0.2f, 0.22f)),
            new ColorEntry("Blue",   new Color(0.2f, 0.45f, 0.96f)),
            new ColorEntry("Green",  new Color(0.22f, 0.78f, 0.34f)),
            new ColorEntry("Yellow", new Color(1f, 0.84f, 0.15f)),
            new ColorEntry("Purple", new Color(0.62f, 0.34f, 0.9f)),
            new ColorEntry("Orange", new Color(1f, 0.52f, 0.08f)),
            new ColorEntry("Pink",   new Color(1f, 0.5f, 0.76f)),
            new ColorEntry("Cyan",   new Color(0.1f, 0.85f, 0.9f)),
            new ColorEntry("White",  new Color(0.96f, 0.96f, 0.96f)),
            new ColorEntry("Brown",  new Color(0.55f, 0.32f, 0.15f)),
        };

        public Color GetColor(string colorName)
        {
            if (palette != null)
                foreach (var e in palette)
                    if (string.Equals(e.name, colorName, StringComparison.OrdinalIgnoreCase)) return e.color;
            Debug.LogWarning($"[GameConfig] Màu '{colorName}' không có trong palette -> dùng magenta.");
            return Color.magenta;
        }
    }
}
