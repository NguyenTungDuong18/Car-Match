using System.Collections.Generic;
using UnityEngine;

namespace CarMatch.Core
{
    // Thống kê một lượt chơi một màn (từ lúc nạp màn tới khi thắng/thua). Logic thuần, test được bằng EditMode.
    public class RunStats
    {
        public int Taps;          // số lượt chạm hợp lệ (xe ra bãi hoặc bị chặn)
        public int BlockedTaps;   // số lần chạm xe bị chặn (xe hoặc rào)
        public int MaxBank;       // số xe đông nhất trong bãi chờ, tính cả xe thứ 3 vừa vào trước khi bộ 3 bị xoá
        public int Combo;         // chuỗi ghép liên tiếp hiện tại: 1 = ghép đơn, 2 = "Combo x2"...
        public int Matches;       // số bộ 3 đã xoá
        int lastMatchTap = -1000;

        // comboWindow = số lượt chạm tối đa chứa 2 lần ghép liên tiếp (3: ghép ở lượt 5 và lượt 7 là combo, lượt 5 và 8 thì không).
        public void Record(TapResult r, int comboWindow)
        {
            if (r.Outcome == TapOutcome.Blocked) { Taps++; BlockedTaps++; return; }
            if (r.Outcome != TapOutcome.Exited) return;
            Taps++;
            MaxBank = System.Math.Max(MaxBank, r.BankOrderAfter.Length + r.Matched.Count);
            if (r.Matched.Count == 0) return;
            Matches++;
            Combo = Taps - lastMatchTap <= comboWindow - 1 ? Combo + 1 : 1;
            lastMatchTap = Taps;
        }

        // Mỗi sao một tiêu chí: sao 1 = thắng màn; sao 2 = bãi đông nhất <= maxBank; sao 3 = chạm xe bị chặn <= maxBlocked lần.
        // Số sao = 1 + số tiêu chí đạt (đạt tiêu chí 3 mà trượt tiêu chí 2 vẫn được 2 sao). Bảng tiêu chí ở HUD dùng chính BankOk/BlockedOk.
        public bool BankOk(int maxBank) => MaxBank <= maxBank;
        public bool BlockedOk(int maxBlocked) => BlockedTaps <= maxBlocked;
        public int Stars(int maxBank, int maxBlocked) => 1 + (BankOk(maxBank) ? 1 : 0) + (BlockedOk(maxBlocked) ? 1 : 0);
    }

    // 8 thành tựu, lưu bằng PlayerPrefs (key "carmatch.ach" = các id cách nhau dấu phẩy). Tên/mô tả tiếng Việt ở UiText.
    public static class Achievements
    {
        public const string Key = "carmatch.ach";
        public const string FirstMatch = "first_match";    // Ghép đầu tiên: ghép được bộ 3 đầu tiên
        public const string Student = "student";           // Học trò giỏi: thắng một màn hướng dẫn (đã đi tới bước cuối)
        public const string BarrierBreaker = "barrier";    // Phá rào: mở rào đầu tiên
        public const string Combo = "combo";               // Combo: 2 lần ghép trong 3 lượt chạm
        public const string Careful = "careful";           // Cẩn thận: thắng, không chạm xe bị chặn lần nào
        public const string Tidy = "tidy";                 // Ngăn nắp: thắng mà bãi chưa bao giờ quá TidyMaxBank xe
        public const string ThreeStars = "three_stars";    // Ba sao: thắng một màn được 3 sao
        public const string ClearAll = "clear_all";        // Phá đảo: thắng màn cuối (màn cuối = cuối danh sách màn, do GameController truyền vào)
        public const int TidyMaxBank = 3;

        public static readonly string[] All = { FirstMatch, Student, BarrierBreaker, Combo, Careful, Tidy, ThreeStars, ClearAll };

        public static bool IsUnlocked(string id) => Load().Contains(id);
        public static int UnlockedCount => Load().Count;

        // Sự kiện: vừa ghép một bộ 3 (stats đã Record lượt này). Trả danh sách id VỪA mở khoá (rỗng nếu không có gì mới).
        public static List<string> OnMatch(RunStats s, bool barrierOpened)
        {
            var set = Load(); var got = new List<string>();
            Add(set, got, FirstMatch);
            if (s.Combo >= 2) Add(set, got, Combo);
            if (barrierOpened) Add(set, got, BarrierBreaker);
            Save(set);
            return got;
        }

        // Sự kiện: thắng một màn với `stars` sao. tutorialDone = màn hướng dẫn và đã tới bước cuối; isFinalLevel = đây là màn cuối của danh sách.
        public static List<string> OnWin(int stars, RunStats s, bool tutorialDone, bool isFinalLevel)
        {
            var set = Load(); var got = new List<string>();
            if (tutorialDone) Add(set, got, Student);
            if (s.BlockedTaps == 0) Add(set, got, Careful);
            if (s.MaxBank <= TidyMaxBank) Add(set, got, Tidy);
            if (stars >= 3) Add(set, got, ThreeStars);
            if (isFinalLevel) Add(set, got, ClearAll);
            Save(set);
            return got;
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        static void Add(HashSet<string> set, List<string> got, string id) { if (set.Add(id)) got.Add(id); }

        static HashSet<string> Load()
        {
            var set = new HashSet<string>();
            foreach (var p in PlayerPrefs.GetString(Key, "").Split(',')) if (p.Length > 0) set.Add(p);
            return set;
        }

        static void Save(HashSet<string> set)
        {
            PlayerPrefs.SetString(Key, string.Join(",", set));
            PlayerPrefs.Save();
        }
    }
}
