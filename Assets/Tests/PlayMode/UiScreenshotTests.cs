using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CarMatch.Core;
using CarMatch.Game;

namespace CarMatch.Tests
{
    // Ảnh duyệt giao diện (dọc 1080x1920 và ngang 1920x1080): sảnh, HUD màn 1 và 3, bảng Thắng / Thua / Thành tựu.
    // Chạy: đặt CARMATCH_SHOTS_DIR (kết thúc bằng dấu \), tuỳ chọn CARMATCH_SHOTS_TAG làm tiền tố, và -testCategory Screenshots.
    public class UiScreenshotTests
    {
        GameController gc;

        [UnityTearDown]
        public IEnumerator TearDown() { Time.timeScale = 1f; AudioListener.volume = 1f; Progress.Reset(); yield break; }

        [UnitySetUp]
        public IEnumerator Setup()
        {
            AudioListener.volume = 0f;   // test không phát ra tiếng
            Progress.Reset();
            SceneManager.LoadScene("Main");
            yield return null; yield return null;
            float t = 0;
            while (t < 10f)
            {
                gc = Object.FindAnyObjectByType<GameController>();
                if (gc != null && gc.UI.IsLobbyVisible) break;
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.NotNull(gc);
        }

        IEnumerator Both(string dir, string name, float settle = 0.6f)
        {
            string tag = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_TAG") ?? "";
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + name + "_portrait.png"), 1080, 1920, settle);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + name + "_landscape.png"), 1920, 1080, settle);
        }

        [UnityTest, Category("Screenshots")]
        public IEnumerator CaptureUiScreens()
        {
            string dir = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Không đặt CARMATCH_SHOTS_DIR");

            // sảnh: màn 1-2 đã phá (3 và 2 sao), màn 3 đang chơi tới, màn 4-5 khoá
            Progress.MarkCleared(1);
            Progress.SetStars(0, 3); Progress.SetStars(1, 2);
            gc.ShowLobby();
            yield return Both(dir, "u10_lobby");
            gc.UI.ShowLobby(8);                                    // 8 màn giả: kiểm lưới 2 hàng
            yield return Both(dir, "u11_lobby8");
            Progress.Reset();
            gc.ShowLobby();
            yield return Both(dir, "u12_lobby_fresh");

            // HUD màn 1 (có hướng dẫn) và màn 3
            Assert.IsTrue(gc.LoadLevel(0));
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Both(dir, "u20_hud_level1");
            Assert.IsTrue(gc.LoadLevel(2));
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Both(dir, "u21_hud_level3");
            Assert.IsTrue(gc.LoadLevel(4));
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Both(dir, "u22_hud_level5");

            // bảng thắng (3 sao) và thua
            gc.UI.ShowWin(false, 3);
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Both(dir, "u30_win", 0.1f);
            gc.UI.HidePanels();
            gc.UI.Reward.ClearAll();
            gc.UI.ShowLose();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Both(dir, "u31_lose", 0.1f);
            gc.UI.HidePanels();

            // bảng thành tựu: 4/8 đã đạt
            PlayerPrefs.SetString(Achievements.Key, string.Join(",", Achievements.FirstMatch, Achievements.Student, Achievements.Combo, Achievements.Careful));
            gc.ShowLobby();
            gc.UI.ShowAchievements();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Both(dir, "u40_achievements", 0.1f);
        }

        // Bảng tiêu chí sao: dọc 1080x1920, ngang 1920x1080, dọc dài 1080x2400, điện thoại 375x812 (thật) và ngang 812x375.
        static readonly (string tag, int w, int h)[] StarSizes = { ("portrait", 1080, 1920), ("landscape", 1920, 1080), ("tall", 1080, 2400), ("phone", 375, 812), ("phoneland", 812, 375), ("land1280", 1280, 800), ("land1024", 1024, 768), ("land1366", 1366, 768) };

        IEnumerator StarShots(string dir, string name)
        {
            string tag = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_TAG") ?? "";
            foreach (var (t, w, h) in StarSizes)
                yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + name + "_" + t + ".png"), w, h, 0.8f);
        }

        [UnityTest, Category("Screenshots")]
        public IEnumerator CaptureStarPanelScreenshots()
        {
            string dir = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Không đặt CARMATCH_SHOTS_DIR");

            Assert.IsTrue(gc.LoadLevel(0));                       // màn hướng dẫn: bảng nằm dưới hộp hướng dẫn khi dọc
            yield return WaitIdle();
            yield return StarShots(dir, "s1_level1_tutorial");
            Assert.IsTrue(gc.LoadLevel(2));                       // màn 3: hướng dẫn + huy hiệu rào
            yield return WaitIdle();
            yield return StarShots(dir, "s2_level3_tutorial");
            Assert.IsTrue(gc.LoadLevel(1));                       // màn thường
            yield return WaitIdle();
            yield return StarShots(dir, "s3_level2_fresh");

            // màn 1 không hướng dẫn, ngưỡng bãi = 1: 2 xe vào bãi (trượt bãi) + 3 lần chạm xe bị chặn (trượt va chạm)
            var copy = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(gc.Levels[0]));
            copy.isTutorial = false; copy.starMaxBank = 1;
            Assert.IsTrue(gc.LoadLevel(copy));
            yield return WaitIdle();
            Assert.IsNotNull(gc.TapCar(0)); yield return WaitIdle();
            Assert.IsNotNull(gc.TapCar(4)); yield return WaitIdle();
            for (int i = 0; i < 3; i++) { Assert.AreEqual(TapOutcome.Blocked, gc.TapCar(3).Outcome); yield return WaitIdle(); }
            yield return new WaitForSecondsRealtime(0.6f);
            yield return StarShots(dir, "s4_failed_rows");
        }

        IEnumerator WaitIdle(float timeout = 15f)
        {
            float t = 0;
            yield return null;
            while (!gc.IsIdle && t < timeout) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(gc.IsIdle, "Hoạt ảnh không kết thúc");
        }

        // Điểm trong vòng 2s của hình minh hoạ cho ảnh rõ nhất (xe giữa đường, nổ sao, X hiện...).
        static float FreezeFor(string kind)
        {
            switch (kind)
            {
                case "path": return 0.2f;
                case "blocked": return 0.6f;
                case "match3": return 0.46f;
                case "bankFull": return 0.84f;
                case "barrier": return 0.44f;
                case "hud": return 0.5f;
                default: return -1f;
            }
        }

        // 4 tỉ lệ kiểm hộp hướng dẫn / bảng lớn: dọc 1080x1920, ngang 1920x1080, dọc dài 1080x2400, iPad 1536x2048.
        static readonly (string tag, int w, int h)[] Sizes = { ("portrait", 1080, 1920), ("landscape", 1920, 1080), ("tall", 1080, 2400), ("ipad", 1536, 2048) };
        // cỡ thêm cho ảnh hộp nhỏ / trang hud: điện thoại thật + các cửa sổ ngang hẹp (bảng sao dưới thanh HUD)
        static readonly (string tag, int w, int h)[] ExtraSizes = { ("phone", 375, 812), ("land1280", 1280, 800), ("land1024", 1024, 768) };

        // Ảnh của bước/trang hướng dẫn hiện tại ở cả 4 tỉ lệ (hình minh hoạ đứng yên ở điểm đẹp). panel = true: hình nằm trong bảng lớn.
        IEnumerator Step(string dir, string name, bool panel = false, bool extra = false)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            var pic = panel ? gc.UI.PanelPicto : gc.UI.Picto;
            pic.FreezeAt(FreezeFor(pic.Kind));
            string tag = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_TAG") ?? "";
            foreach (var (t, w, h) in Sizes)
                yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + name + "_" + t + ".png"), w, h, 0.8f);
            if (extra)
                foreach (var (t, w, h) in ExtraSizes)
                    yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + name + "_" + t + ".png"), w, h, 0.8f);
            pic.FreezeAt(-1f);
        }

        IEnumerator WaitPanel()
        {
            float t = 0;
            while (!gc.UI.IsTutorialPanelVisible && t < 10f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(gc.UI.IsTutorialPanelVisible, "Bảng không mở");
        }

        // Ảnh hướng dẫn: mỗi bước thao tác (hộp nhỏ) + mỗi trang bảng lớn, màn 1 và 3, đủ 4 tỉ lệ; và đồng hồ bãi đỏ ở màn 5.
        [UnityTest, Category("Screenshots")]
        public IEnumerator CaptureTutorialScreenshots()
        {
            string dir = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Không đặt CARMATCH_SHOTS_DIR");

            Assert.IsTrue(gc.LoadLevel(0));
            yield return WaitIdle();
            yield return Step(dir, "t1_s1", false, true);   // hộp to thêm 10% ở màn dọc
            Assert.IsNotNull(gc.TapCar(0)); yield return WaitIdle();
            yield return Step(dir, "t1_s2");
            Assert.IsNotNull(gc.TapCar(3)); yield return WaitIdle();
            yield return Step(dir, "t1_s3");
            Assert.IsNotNull(gc.TapCar(1)); yield return WaitIdle();
            yield return Step(dir, "t1_s4");
            Assert.IsNotNull(gc.TapCar(2)); yield return WaitIdle();
            yield return WaitPanel();
            yield return Step(dir, "t1_p1", true);
            gc.TutorialPanelNext();
            yield return Step(dir, "t1_p2_hud", true, true);   // trang "Các nút trên thanh"
            gc.TutorialPanelNext();
            yield return Step(dir, "t1_p3", true);
            gc.CloseTutorialPanel();
            yield return Step(dir, "t1_after");
            Assert.IsNotNull(gc.TapCar(4)); yield return WaitIdle();

            Assert.IsTrue(gc.LoadLevel(2));
            yield return WaitIdle();
            yield return Step(dir, "t3_s1");
            Assert.IsNotNull(gc.TapCar(0)); yield return WaitIdle();
            yield return WaitPanel();
            yield return Step(dir, "t3_p1", true);
            gc.CloseTutorialPanel();
            yield return Step(dir, "t3_s2");   // tay chỉ xe xanh lá 1/3
            Assert.IsNotNull(gc.TapCar(9)); yield return WaitIdle();
            yield return Step(dir, "t3_s3");   // 2/3
            Assert.IsNotNull(gc.TapCar(10)); yield return WaitIdle();
            yield return Step(dir, "t3_s4");   // 3/3
            Assert.IsNotNull(gc.TapCar(6));
            yield return WaitIdle();
            yield return WaitPanel();
            yield return Step(dir, "t3_p2", true);
            gc.CloseTutorialPanel();

            // đồng hồ bãi đỏ: màn 5, đưa 6 xe khác màu vào bãi 7 chỗ (còn 1 chỗ)
            Assert.IsTrue(gc.LoadLevel(4));
            yield return WaitIdle();
            while (gc.State.Bank.Count < gc.State.BankSize - 1)
            {
                var st = gc.State;
                var pick = st.BoardCars.FirstOrDefault(c => st.CanExit(c.Id) && st.Bank.Count(b => b.Color == c.Color) < 2);
                if (pick == null) break;
                Assert.IsNotNull(gc.TapCar(pick.Id));
                yield return WaitIdle();
            }
            Assert.AreEqual(gc.State.BankSize - 1, gc.State.Bank.Count, "Cần 6/7 xe trong bãi cho ảnh đồng hồ đỏ");
            yield return Step(dir, "t5_bankmeter_red");
        }
    }
}
