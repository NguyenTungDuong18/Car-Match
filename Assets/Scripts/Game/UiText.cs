using CarMatch.Core;

namespace CarMatch.Game
{
    // Mọi chữ UI cố định gom ở đây. Chữ hướng dẫn nằm trong JSON (tutorialSteps[i].text).
    public static class UiText
    {
        public const string Retry = "Chơi lại";
        public const string SettingsTitle = "Cài đặt", SettingsMusic = "Nhạc nền", SettingsSfx = "Âm thanh", SettingsClose = "Đóng";
        public const string WinTitle = "Hoàn thành!";
        public const string WinNext = "Màn tiếp";
        public const string WinRestartFromStart = "Chơi lại từ đầu";
        public const string LoseTitle = "Bãi chờ đầy!";
        public const string LevelTitleFormat = "Màn {0}: {1}";
        public const string LevelBadgeFormat = "{0}";   // huy hiệu số màn ở HUD (chỉ số, tên màn nằm cạnh)
        public const string Lobby = "Sảnh";
        public const string GameName = "Car Match";
        public const string Play = "Chơi";
        public const string LobbyBestFormat = "Màn cao nhất: {0}";
        public const string LobbyAllDone = "Đã phá đảo tất cả!";

        // ----- hướng dẫn, khen thưởng -----
        public static readonly string[] Praises = { "Tuyệt!", "Đỉnh!", "Xuất sắc!" };   // xoay vòng mỗi lần ghép 3
        public const string TutorialPanelTitle = "Cách chơi";   // ruy băng của bảng thông tin lớn
        public const string TutorialPlay = "Chơi!";             // nút đóng bảng ở trang cuối
        // ----- bảng tiêu chí sao (HUD góc trên phải): mỗi sao một tiêu chí -----
        public const string StarGoalWin = "Thắng màn";
        public const string StarGoalBankFormat = "Bãi chờ tối đa {0} xe";
        public const string StarGoalBlockedFormat = "Va chạm tối đa {0} lần";   // "va chạm" = chạm vào xe bị chặn
        public const string StarCountFormat = "{0}/{1}";
        // ----- trang "Các nút trên thanh" (TutorialPicto kind "hud"): chú thích 5 nút HUD, đúng thứ tự trên thanh -----
        public static readonly string[] HudHelp = { "Về sảnh chọn màn", "Màn trước", "Màn sau", "Chơi lại màn này", "Cài đặt âm thanh" };
        public const string ComboFormat = "Combo x{0}";
        public const string BarrierOpened = "Rào đã mở!";
        public const string LoseEncourage = "Đừng nản, thử lại nhé!";
        public static readonly string[] LoseHints =
        {
            "Gợi ý: Thử ghép những màu đã có trong bãi trước.",
            "Gợi ý: Cho xe đang chắn đường ra trước để mở đường cho xe khác.",
            "Gợi ý: Nhìn bãi chờ, đừng đưa ra quá nhiều màu lẻ một lúc.",
        };

        // ----- thành tựu -----
        public const string AchievementUnlocked = "Thành tựu mới!";
        public const string AchievementsButtonFormat = "Thành tựu {0}/{1}";
        public const string AchievementsCountFormat = "{0}/{1}";
        public const string AchievementsTitle = "Thành tựu";
        public const string AchievementsClose = "Đóng";

        public static string AchievementName(string id)
        {
            switch (id)
            {
                case Achievements.FirstMatch: return "Ghép đầu tiên";
                case Achievements.Student: return "Học trò giỏi";
                case Achievements.BarrierBreaker: return "Phá rào";
                case Achievements.Combo: return "Combo";
                case Achievements.Careful: return "Cẩn thận";
                case Achievements.Tidy: return "Ngăn nắp";
                case Achievements.ThreeStars: return "Ba sao";
                case Achievements.ClearAll: return "Phá đảo";
                default: return id;
            }
        }

        public static string AchievementDesc(string id)
        {
            switch (id)
            {
                case Achievements.FirstMatch: return "Ghép đủ 3 xe cùng màu lần đầu tiên.";
                case Achievements.Student: return "Thắng một màn có hướng dẫn.";
                case Achievements.BarrierBreaker: return "Mở rào chắn đầu tiên bằng cách ghép đủ bộ.";
                case Achievements.Combo: return "Ghép 2 lần trong 3 lượt chạm liên tiếp.";
                case Achievements.Careful: return "Thắng một màn mà không chạm xe bị chặn lần nào.";
                case Achievements.Tidy: return "Thắng một màn mà bãi chờ chưa bao giờ quá 3 xe.";
                case Achievements.ThreeStars: return "Thắng một màn và đạt 3 sao.";
                case Achievements.ClearAll: return "Thắng màn cuối.";
                default: return "";
            }
        }

        public static string LevelTitle(LevelData l) => string.Format(LevelTitleFormat, l.id, l.name);
        public static string LevelBadge(LevelData l) => string.Format(LevelBadgeFormat, l.id);
    }
}
