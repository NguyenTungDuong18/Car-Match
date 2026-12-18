using System;

namespace CarMatch.Core
{
    // Dữ liệu màn chơi, khớp 1-1 với file JSON trong Resources/Levels (JsonUtility).
    [Serializable]
    public class LevelData
    {
        public int id;
        public string name;
        public int width;
        public int height;
        public int bankSize = 7;
        public bool isTutorial;
        public TutorialStep[] tutorialSteps;
        public CarData[] cars;
        public ObstacleData[] obstacles;   // rào chắn (có thể thiếu trong JSON cũ)
        // Ngưỡng tính sao riêng của màn (tuỳ chọn). -1 hoặc thiếu key = dùng GameConfig.starMaxBank / starMaxBlocked; 0 là giá trị hợp lệ ("không được va chạm lần nào").
        public int starMaxBank = -1;
        public int starMaxBlocked = -1;

        // JsonUtility không dùng initializer khi JSON thiếu key (field = 0) nên phải chuẩn hóa lại.
        public void Normalize()
        {
            if (bankSize <= 0) bankSize = 7;
            cars ??= Array.Empty<CarData>();
            tutorialSteps ??= Array.Empty<TutorialStep>();
            obstacles ??= Array.Empty<ObstacleData>();
            foreach (var c in cars) if (c.length <= 0) c.length = 2;
        }
    }

    [Serializable]
    public class CarData
    {
        public int x;          // ô ĐUÔI xe
        public int y;
        public string dir;     // Up | Down | Left | Right = hướng mũi xe
        public int length = 2;
        public string color;
    }

    // Rào chắn xanh-trắng: chặn đường xe. opensAfter = số bộ 3 phải xóa thì rào mở; 0 = rào vĩnh viễn (tường).
    [Serializable]
    public class ObstacleData
    {
        public int x;
        public int y;
        public int opensAfter;
    }

    [Serializable]
    public class TutorialStep
    {
        public string text;
        public int highlightCar = -1;   // JSON luôn nên ghi rõ key này (thiếu key => 0, không phải -1)
        public string advanceOn;        // tap | exit | blocked | match | barrier | none
        // ----- hướng dẫn cầm tay (JSON cũ thiếu các key này vẫn chạy: bool = false, int = 0, string = null) -----
        public bool lockToHighlight;    // true: chỉ xe highlightCar chạm được, xe khác bị bỏ qua (chỉ khoá khi xe đó còn trên bàn)
        public string pointAt;          // car | bank | barrier | none. Thiếu = "car" nếu highlightCar >= 0, ngược lại "none"
        public int barrierX;            // ô rào được chỉ khi pointAt = barrier (thiếu key => 0, nên chỉ đọc khi pointAt = barrier)
        public int barrierY;
        public string praise;           // chữ khen hiện khi bước này hoàn thành (null/rỗng = không khen)
        public string hint;             // hình minh hoạ thay chữ dài: path | blocked | match3 | bankFull | barrier ("" hoặc thiếu key = không hình)
        public bool panel;              // true: trang thông tin trong BẢNG LỚN lật trang (các bước panel liên tiếp = một bảng). Bỏ qua highlightCar/pointAt/advanceOn; thiếu key = false

        public string PointTarget => string.IsNullOrEmpty(pointAt) ? (highlightCar >= 0 ? "car" : "none") : pointAt;
    }
}
