using UnityEngine;
using CarMatch.Core;

namespace CarMatch.Game
{
    // Tiến trình người chơi, lưu bằng PlayerPrefs (chạy được trên WebGL: IndexedDB của trình duyệt).
    // Giá trị lưu = số màn đã mở khoá (tối thiểu 1). Lưu thô, không chặn trên: thắng màn cuối thì = số màn + 1 -> "đã phá đảo".
    public static class Progress
    {
        public const string Key = "carmatch.unlocked";

        static int Raw => Mathf.Max(1, PlayerPrefs.GetInt(Key, 1));

        // Số màn đã mở khoá, kẹp trong 1..levelCount. Màn cao nhất = giá trị này.
        public static int Unlocked(int levelCount) => Mathf.Clamp(Raw, 1, Mathf.Max(1, levelCount));

        // Thắng hết mọi màn.
        public static bool AllCleared(int levelCount) => Raw > levelCount;

        // Phá đảo màn `index` (0-based) -> mở khoá màn index+1. Chỉ tăng, không giảm.
        public static void MarkCleared(int index)
        {
            if (index < 0 || index + 2 <= Raw) return;
            PlayerPrefs.SetInt(Key, index + 2);
            PlayerPrefs.Save();
        }

        // Sao tốt nhất của màn `index` (0-based): 0 = chưa thắng, 1..3. Key "carmatch.stars.{index}".
        public static int Stars(int index) => index < 0 ? 0 : Mathf.Clamp(PlayerPrefs.GetInt(StarKey(index), 0), 0, 3);

        // Chỉ ghi khi cao hơn sao đã lưu.
        public static void SetStars(int index, int stars)
        {
            if (index < 0 || stars <= Stars(index)) return;
            PlayerPrefs.SetInt(StarKey(index), Mathf.Clamp(stars, 0, 3));
            PlayerPrefs.Save();
        }

        static string StarKey(int index) => "carmatch.stars." + index;

        // Xoá tất cả: màn đã mở, sao, thành tựu. Không còn nút trong game; test dùng để dọn PlayerPrefs.
        public static void Reset()
        {
            PlayerPrefs.DeleteKey(Key);
            for (int i = 0; i < 64; i++) PlayerPrefs.DeleteKey(StarKey(i));
            Achievements.Reset();
            PlayerPrefs.Save();
        }
    }
}
