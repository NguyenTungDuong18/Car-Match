using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CarMatch.Core;
using CarMatch.Game;

namespace CarMatch.Tests
{
    // Âm thanh: AudioManager có mặt + nhạc chạy, hiệu ứng phát đúng chỗ khi chơi màn 1, bảng Cài đặt (HUD + sảnh) chỉnh và lưu âm lượng.
    public class AudioTests
    {
        GameController gc;
        static readonly int[] Level1Script = { 0, 3, 1, 2, 4, 5, 3 };   // cùng kịch bản với PlayModeTests

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f; AudioListener.volume = 1f;
            PlayerPrefs.DeleteKey(AudioManager.MusicKey); PlayerPrefs.DeleteKey(AudioManager.SfxKey);
            Progress.Reset();
            yield break;
        }

        [UnitySetUp]
        public IEnumerator Setup()
        {
            AudioListener.volume = 0f;   // test không phát ra tiếng
            Progress.Reset();
            PlayerPrefs.DeleteKey(AudioManager.MusicKey); PlayerPrefs.DeleteKey(AudioManager.SfxKey);
            yield return Load();
            if (!TestContext.CurrentContext.Test.Properties["Category"].Contains("Screenshots")) Time.timeScale = PlayModeTests.FastScale;
        }

        IEnumerator Load()
        {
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

        IEnumerator WaitIdle()
        {
            float t = 0;
            yield return null;
            while (!gc.IsIdle && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(gc.IsIdle);
        }

        static void Press(UnityEngine.UI.Button b) =>
            ExecuteEvents.Execute(b.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerDownHandler);

        [UnityTest]
        public IEnumerator AudioManager_Exists_AndMusicPlays()
        {
            Assert.IsTrue(AudioManager.Exists, "GameController.Awake phải gắn AudioManager");
            yield return null;
            Assert.IsTrue(AudioManager.MusicPlaying, "Nhạc nền phải chạy ngay khi vào game");
            float t = 0;
            while (AudioManager.MusicSourceVolume < AudioManager.MusicTarget - 0.01f && t < 3f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(0.35f, AudioManager.MusicTarget, 0.001f, "Mặc định nhạc 0.35");
            Assert.AreEqual(0.35f, AudioManager.MusicSourceVolume, 0.02f, "Âm lượng nhạc phải lên tới mức đặt");
            Assert.AreEqual(0.8f, AudioManager.SfxVolume, 0.001f, "Mặc định hiệu ứng 0.8");
        }

        [UnityTest]
        public IEnumerator PlayLevel1_PlaysTapExitBlockedParkMatchWin_AndButtonClick()
        {
            Press(gc.UI.LevelButtons[0]);   // nút màn 1 ở sảnh (nút nhân bản lúc chạy cũng phải có tiếng bấm)
            Assert.Greater(AudioManager.PlayCount(Sfx.UiClick), 0, "Bấm nút UI phải ra ui_click");
            gc.PlayHighest();
            yield return null;
            for (int i = 0; i < Level1Script.Length; i++)
            {
                if (gc.Tutorial != null && gc.Tutorial.IsPanel) gc.CloseTutorialPanel();
                var r = gc.TapCar(Level1Script[i]);
                Assert.IsNotNull(r, "Chạm xe " + Level1Script[i] + " bị bỏ qua");
                if (r.Outcome == TapOutcome.Blocked) yield return WaitIdle(); else yield return null;
            }
            float t = 0;
            while (!gc.UI.IsWinVisible && t < 6f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(gc.UI.IsWinVisible);
            foreach (var id in new[] { Sfx.TapExit, Sfx.Blocked, Sfx.Hit, Sfx.Park, Sfx.Match, Sfx.Win })
                Assert.Greater(AudioManager.PlayCount(id), 0, id + " chưa phát");
            t = 0;
            while (gc.UI.WinStarsLit < gc.UI.WinStarsEarned && t < 5f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.Greater(AudioManager.PlayCount(Sfx.StarPop), 0, "Sao bật lên phải có star_pop");
            Assert.Less(AudioManager.MusicTarget, 0.35f - 0.01f, "Nhạc nền phải hạ xuống (duck) khi phát nhạc thắng");
        }

        [UnityTest]
        public IEnumerator LockedLevelButton_PlaysLockedSound()
        {
            gc.UI.ShowLobby(5);
            yield return null;
            int before = AudioManager.PlayCount(Sfx.UiLocked);
            Press(gc.UI.LevelButtons[4]);
            Assert.AreEqual(before + 1, AudioManager.PlayCount(Sfx.UiLocked), "Chạm màn khoá phải ra ui_locked");
        }

        [UnityTest]
        public IEnumerator Settings_FromLobbyAndHud_ChangeAndPersistVolumes()
        {
            var ui = gc.UI;
            Assert.IsFalse(ui.Settings.IsOpen);
            ui.LobbySettingsButton.onClick.Invoke();                 // mở từ sảnh
            yield return null;
            Assert.IsTrue(ui.Settings.IsOpen);
            Assert.Greater(AudioManager.PlayCount(Sfx.PanelOpen), 0);
            ui.Settings.MusicSlider.value = 0.3f;
            ui.Settings.SfxSlider.value = 0.6f;
            Assert.AreEqual(0.3f, AudioManager.MusicVolume, 0.001f);
            Assert.AreEqual(0.6f, AudioManager.SfxVolume, 0.001f);
            Assert.AreEqual(0.3f, PlayerPrefs.GetFloat(AudioManager.MusicKey), 0.001f, "Phải lưu PlayerPrefs");
            Assert.AreEqual(0.6f, PlayerPrefs.GetFloat(AudioManager.SfxKey), 0.001f);
            Assert.Greater(AudioManager.PlayCount(Sfx.UiClick), 0, "Kéo thanh hiệu ứng phải phát tiếng thử");
            ui.Settings.MusicMuteButton.onClick.Invoke();            // tắt tiếng nhanh
            Assert.AreEqual(0f, AudioManager.MusicVolume, 0.001f);
            Assert.IsTrue(ui.Settings.MusicMuteShowsOff, "Âm lượng 0 phải hiện loa gạch chéo");
            ui.Settings.MusicMuteButton.onClick.Invoke();            // bật lại về mức cũ
            Assert.AreEqual(0.3f, AudioManager.MusicVolume, 0.001f);
            ui.Settings.CloseButton.onClick.Invoke();
            Assert.IsFalse(ui.Settings.IsOpen, "Đóng phải ẩn bảng");

            yield return Load();                                      // nạp lại scene: âm lượng vẫn giữ
            Assert.AreEqual(0.3f, AudioManager.MusicVolume, 0.001f);
            Assert.AreEqual(0.6f, AudioManager.SfxVolume, 0.001f);
            gc.PlayHighest();
            yield return null;
            gc.UI.SettingsButton.onClick.Invoke();                   // mở từ HUD
            yield return null;
            Assert.IsTrue(gc.UI.Settings.IsOpen);
            Assert.AreEqual(0.3f, gc.UI.Settings.MusicSlider.value, 0.001f, "Thanh trượt phải hiện đúng mức đã lưu");
            Assert.AreEqual(0.6f, gc.UI.Settings.SfxSlider.value, 0.001f);
            gc.UI.Settings.CloseButton.onClick.Invoke();
            Assert.IsFalse(gc.UI.Settings.IsOpen);
        }

        [UnityTest]
        public IEnumerator TutorialPanel_OpenAndPageSounds()
        {
            gc.PlayHighest();
            yield return null;
            foreach (int car in Level1Script)   // chạm theo kịch bản tới khi bảng thông tin mở (bước bảng chặn chạm tiếp)
            {
                if (gc.Tutorial.IsPanel) break;
                Assert.IsNotNull(gc.TapCar(car)); yield return WaitIdle();
                float w = 0;
                while (!gc.UI.IsTutorialPanelVisible && gc.Tutorial.IsPanel && w < 2f) { w += Time.unscaledDeltaTime; yield return null; }
            }
            float t = 0;
            while (!gc.UI.IsTutorialPanelVisible && t < 5f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(gc.UI.IsTutorialPanelVisible);
            Assert.Greater(AudioManager.PlayCount(Sfx.PanelOpen), 0, "Mở bảng hướng dẫn lớn phải có panel_open");
            if (gc.UI.PanelNextVisible)
            {
                gc.TutorialPanelNext();
                Assert.Greater(AudioManager.PlayCount(Sfx.Page), 0, "Lật trang phải có page");
            }
        }

        // ----- ảnh duyệt bảng Cài đặt -----

        [UnityTest, Category("Screenshots")]
        public IEnumerator CaptureSettingsScreenshots()
        {
            string dir = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Không đặt CARMATCH_SHOTS_DIR");
            string tag = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_TAG") ?? "";
            gc.PlayHighest(); yield return null;
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + "a10_hud_gear_portrait.png"), 1080, 1920, 0.6f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + "a10_hud_gear_landscape.png"), 1920, 1080, 0.6f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + "a10_hud_gear_phone.png"), 375, 812, 0.6f);
            gc.UI.SettingsButton.onClick.Invoke();
            gc.UI.Settings.MusicSlider.value = 0.65f; gc.UI.Settings.SfxSlider.value = 0.35f;
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + "a20_settings_hud_portrait.png"), 1080, 1920, 0.6f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + "a20_settings_hud_landscape.png"), 1920, 1080, 0.6f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + "a20_settings_phone.png"), 375, 812, 0.6f);
            gc.UI.Settings.MusicSlider.value = 0f;                        // loa gạch chéo
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + "a21_settings_muted_portrait.png"), 1080, 1920, 0.4f);
            gc.UI.Settings.CloseButton.onClick.Invoke();
            gc.ShowLobby();
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + "a30_lobby_gear_portrait.png"), 1080, 1920, 0.6f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + "a30_lobby_gear_landscape.png"), 1920, 1080, 0.6f);
            gc.UI.LobbySettingsButton.onClick.Invoke();
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + "a31_settings_lobby_landscape.png"), 1920, 1080, 0.6f);
        }
    }
}
