using System.Collections;
using System.Collections.Generic;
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
    public class PlayModeTests
    {
        GameController gc;

        // Tăng tốc cho test logic: thời gian game (xe chạy, nổ, trễ bảng kết quả) chạy FastScale lần; không đụng ảnh chụp (cần tốc độ thật).
        // Batchmode chạy ~1000 khung/s (dt ~1ms) nên FastScale 20 vẫn cho dt ~0.02s/khung. CarView kẹp dt <= 0.05 mỗi khung:
        // nếu máy chậm (dt*FastScale > 0.05) xe chạy chậm hơn đồng hồ test -> chỉnh số này xuống.
        // Đặt biến môi trường CARMATCH_TEST_SCALE=1 để chạy theo giờ thật khi cần dò lỗi.
        public static readonly float FastScale = float.TryParse(System.Environment.GetEnvironmentVariable("CARMATCH_TEST_SCALE"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s) && s > 0f ? s : 20f;
        string cfgBackup;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f; AudioListener.volume = 1f;
            if (cfgBackup != null && gc != null) JsonUtility.FromJsonOverwrite(cfgBackup, gc.Config);   // GameConfig là asset: trả lại giá trị gốc
            cfgBackup = null;
            Progress.Reset();
            yield break;
        }

        [UnitySetUp]
        public IEnumerator Setup()
        {
            AudioListener.volume = 0f;       // test không phát ra tiếng
            Progress.Reset();                // PlayerPrefs bền giữa các lần chạy: dọn trước khi nạp scene
            SceneManager.LoadScene("Main");
            yield return null;               // đợi scene cũ bị hủy hẳn, tránh bắt nhầm GameController cũ
            yield return null;
            float t = 0;
            while (t < 10f)
            {
                gc = Object.FindAnyObjectByType<GameController>();
                if (gc != null && gc.UI.IsLobbyVisible) break;      // Start() đã chạy -> sảnh hiện
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.NotNull(gc, "Không tìm thấy GameController trong scene Main");
            Assert.IsTrue(gc.UI.IsLobbyVisible, "Mở game phải vào sảnh");
            if (!TestContext.CurrentContext.Test.Properties["Category"].Contains("Screenshots"))
            {
                cfgBackup = JsonUtility.ToJson(gc.Config);
                gc.Config.tutorialPanelDelay = 0.05f;      // chờ UI theo giờ thật (unscaled) nên timeScale không rút ngắn được
                Time.timeScale = FastScale;
            }
        }

        // Các test cũ chơi thẳng màn 1: bấm "Chơi" (màn cao nhất = màn 1 khi tiến trình sạch).
        IEnumerator StartLevel1()
        {
            gc.PlayHighest();
            yield return null;
            Assert.NotNull(gc.State, "GameController chưa nạp màn 1");
        }

        // Màn 1 là màn hướng dẫn khoá từng xe: thứ tự chạm theo kịch bản (xe 3 bị chặn ở bước 2, rồi 1, 2 ghép 3 đỏ, còn lại tự chơi).
        static readonly int[] Level1Script = { 0, 3, 1, 2, 4, 5, 3 };

        // Bảng thông tin của hướng dẫn chặn chạm: test chơi nhanh phải đóng bảng (nếu đang có) trước khi chạm tiếp.
        void SkipPanel() { if (gc.Tutorial != null && gc.Tutorial.IsPanel) gc.CloseTutorialPanel(); }

        IEnumerator PlayLevel1Script()
        {
            for (int i = 0; i < Level1Script.Length; i++)
            {
                SkipPanel();
                var r = gc.TapCar(Level1Script[i]);
                Assert.IsNotNull(r, $"Chạm xe {Level1Script[i]} (bước kịch bản {i + 1}) bị bỏ qua");
                if (r.Outcome == TapOutcome.Blocked) yield return WaitIdle(); else yield return null;   // xe bị chặn giật lùi xong mới chạm tiếp
            }
        }

        // Cùng bố cục màn 1 nhưng không hướng dẫn (không khoá xe): cho các test cần chạm tự do.
        IEnumerator StartLevel1Free()
        {
            yield return StartLevel1();
            var copy = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(gc.CurrentLevel));
            copy.isTutorial = false;
            Assert.IsTrue(gc.LoadLevel(copy));
            yield return null;
        }

        IEnumerator WaitUntil(System.Func<bool> cond, float timeout, string what)
        {
            float t = 0;
            while (!cond() && t < timeout) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(cond(), what + " không xảy ra sau " + timeout + "s");
        }

        IEnumerator WaitIdle(float timeout = 15f)
        {
            float t = 0;
            yield return null;
            while (!gc.IsIdle && t < timeout) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(gc.IsIdle, "Hoạt ảnh không kết thúc sau " + timeout + "s");
        }

        // Tự tìm lời giải bằng cách chạm lần lượt xe nào ra được (đủ cho level_01); kiểm chứng trên bản sao.
        static List<int> Solve(LevelData level)
        {
            var sim = new GameState(level);
            var order = new List<int>();
            while (sim.Status == GameStatus.Playing)
            {
                var car = sim.BoardCars.FirstOrDefault(c => sim.CanExit(c.Id));
                if (car == null) break;
                sim.TryTap(car.Id);
                order.Add(car.Id);
            }
            Assert.AreEqual(GameStatus.Won, sim.Status, "Không giải được màn bằng cách tham lam");
            return order;
        }

        [UnityTest]
        public IEnumerator Level1_SolvedShowsWinPanel()
        {
            yield return StartLevel1();
            Assert.AreEqual(1, gc.CurrentLevel.id);
            yield return PlayLevel1Script();     // chạm nhanh, KHÔNG đợi hoạt ảnh
            Assert.AreEqual(GameStatus.Won, gc.State.Status);
            yield return WaitIdle();
            float t = 0;
            while (!gc.UI.IsWinVisible && t < 3f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(gc.UI.IsWinVisible, "Bảng Thắng không hiện");
            Assert.AreEqual(0, gc.BankViewCount, "Bãi chờ phải trống sau khi thắng");
        }

        [UnityTest]
        public IEnumerator LostLevel_ShowsLosePanel()
        {
            yield return StartLevel1();
            // 3 màu x 3 xe (length 1, hướng Up), bãi chỉ 3 chỗ: chạm hàng trên (id 6,7,8) = 3 màu khác nhau -> thua.
            var cars = new CarData[9];
            string[] cols = { "Red", "Blue", "Green" };
            for (int i = 0; i < 9; i++)
                cars[i] = new CarData { x = i % 3, y = i / 3, dir = "Up", length = 1, color = cols[i % 3] };
            var level = new LevelData { id = 99, name = "Thua", width = 3, height = 3, bankSize = 3, cars = cars };
            Assert.IsTrue(gc.LoadLevel(level));
            yield return null;
            foreach (int id in new[] { 6, 7, 8 }) { Assert.IsNotNull(gc.TapCar(id)); yield return null; }
            Assert.AreEqual(GameStatus.Lost, gc.State.Status);
            yield return WaitIdle();
            float t = 0;
            while (!gc.UI.IsLoseVisible && t < 3f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(gc.UI.IsLoseVisible, "Bảng Thua không hiện");
            Assert.IsFalse(gc.UI.IsWinVisible);
            Assert.IsTrue(gc.UI.LoseHintString.StartsWith("Gợi ý"), "Bảng thua phải có gợi ý: " + gc.UI.LoseHintString);
        }

        [UnityTest]
        public IEnumerator Restart_ResetsState()
        {
            yield return StartLevel1();
            int total = gc.State.BoardCars.Count;
            gc.TapCar(0); yield return null; gc.TapCar(1);
            Assert.Less(gc.State.BoardCars.Count, total);
            yield return WaitIdle();
            gc.Restart();
            yield return null;
            Assert.AreEqual(total, gc.State.BoardCars.Count);
            Assert.AreEqual(0, gc.State.Bank.Count);
            Assert.AreEqual(GameStatus.Playing, gc.State.Status);
            Assert.AreEqual(total, gc.OnBoardViewCount);
            Assert.AreEqual(0, gc.BankViewCount);
            Assert.AreEqual(0, gc.TutorialStepIndex);
        }

        [UnityTest]
        public IEnumerator Tutorial_AdvancesWhenCar0Exits()
        {
            yield return StartLevel1();
            Assert.AreEqual(0, gc.TutorialStepIndex);
            Assert.IsTrue(gc.UI.IsTutorialVisible);
            var first = gc.UI.TutorialString;
            // Chạm xe bị chặn (id 3) KHÔNG làm bước "exit" chuyển.
            gc.TapCar(3);
            yield return WaitIdle();
            Assert.AreEqual(0, gc.TutorialStepIndex);
            gc.TapCar(0);
            Assert.AreEqual(1, gc.TutorialStepIndex);
            Assert.AreNotEqual(first, gc.UI.TutorialString);
            yield return WaitIdle();
        }

        [UnityTest]
        public IEnumerator BlockedTap_DoesNotChangeLogicAndIgnoresRetapWhileAnimating()
        {
            yield return StartLevel1Free();
            var r = gc.TapCar(3);
            Assert.AreEqual(TapOutcome.Blocked, r.Outcome);
            Assert.IsNull(gc.TapCar(3), "Chạm lại xe đang giật blocked phải bị bỏ qua");
            Assert.AreEqual(6, gc.State.BoardCars.Count);
            yield return WaitIdle();
            Assert.AreEqual(6, gc.OnBoardViewCount);
        }

        static CarView ViewOf(int id) => GameObject.Find("Car_" + id)?.GetComponent<CarView>();

        // Xe rời bàn phải chạy sát mặt đất, mỗi frame không dịch quá tốc độ cho phép (không dịch chuyển tức thời) và dừng đúng ô bãi.
        [UnityTest]
        public IEnumerator ExitCar_DrivesOnGround_NoTeleport()
        {
            yield return StartLevel1Free();
            var cfg = gc.Config;
            float maxDrive = 0f;
            foreach (int id in Solve(gc.CurrentLevel))
            {
                var v = ViewOf(id);
                Assert.IsNotNull(v, "Không thấy view xe " + id);
                Assert.IsNotNull(gc.TapCar(id));
                var prev = v.transform.position;
                float t = 0;
                while (!v.HasArrived && t < 6f)
                {
                    yield return null;
                    float dt = Time.deltaTime;
                    var p = v.transform.position;
                    float step = new Vector2(p.x - prev.x, p.z - prev.z).magnitude;
                    Assert.LessOrEqual(step, cfg.roadSpeed * cfg.cellSize * dt * 1.5f + 0.05f, $"Xe {id} dịch {step:F2} trong {dt:F3}s");
                    Assert.LessOrEqual(p.y, 0.1f, $"Xe {id} bị nhấc lên y={p.y:F2}");
                    prev = p; t += dt;
                }
                Assert.IsTrue(v.HasArrived, "Xe " + id + " không tới ô sau 6s");
                maxDrive = Mathf.Max(maxDrive, t);
                Assert.Less(Vector3.Distance(v.transform.position, v.BankTarget), 0.2f, "Xe " + id + " tới nơi nhưng lệch ô");
                yield return WaitIdle();
                if (v != null && v.CurrentMode == CarView.Mode.Parked)
                    Assert.Less(Vector3.Distance(v.transform.position, v.BankTarget), 0.05f, "Xe " + id + " không nằm đúng BankSlot");
            }
            Debug.Log($"[Test] Xe chạy lâu nhất tới ô: {maxDrive:F2}s");
            Assert.Less(maxDrive, 2.2f, "Xe chạy quá chậm");
        }

        // Chạm nhanh 6 xe trong cùng 1 frame: mỗi xe vào đúng 1 ô riêng, không chồng nhau.
        [UnityTest]
        public IEnumerator QuickTapManyCars_EndOnDistinctSlots()
        {
            yield return StartLevel1();
            var cars = new CarData[9];
            string[] cols = { "Red", "Blue", "Green" };
            for (int i = 0; i < 9; i++)
                cars[i] = new CarData { x = i % 3, y = i / 3, dir = "Up", length = 1, color = cols[i % 3] };
            Assert.IsTrue(gc.LoadLevel(new LevelData { id = 96, name = "Nhanh", width = 3, height = 3, bankSize = 7, cars = cars }));
            yield return null;
            var ids = new[] { 6, 7, 8, 3, 4, 5 };           // 2 xe mỗi màu: không ai nổ, bãi giữ đủ 6 xe
            foreach (int id in ids) Assert.IsNotNull(gc.TapCar(id));
            yield return WaitIdle();
            Assert.AreEqual(6, gc.BankViewCount);
            for (int i = 0; i < ids.Length; i++)
            {
                var a = ViewOf(ids[i]);
                Assert.Less(Vector3.Distance(a.transform.position, a.BankTarget), 0.05f, "Xe " + ids[i] + " lệch ô");
                for (int j = i + 1; j < ids.Length; j++)
                    Assert.Greater(Vector3.Distance(a.transform.position, ViewOf(ids[j]).transform.position), 0.3f, $"Xe {ids[i]} và {ids[j]} chồng ô");
            }
        }

        // Bãi [Đỏ, Xanh] + 1 xe đỏ: xe đỏ mới đậu CUỐI hàng, xe xanh giữ nguyên ô (không bị dịch sang phải).
        [UnityTest]
        public IEnumerator Bank_NewCarParksAtEnd_OtherCarKeepsTarget()
        {
            yield return StartLevel1();
            Assert.IsTrue(gc.LoadLevel(Row(97, 7, "Red", "Blue", "Red", "Red", "Blue", "Blue")));
            yield return null;
            Assert.IsNotNull(gc.TapCar(0)); Assert.IsNotNull(gc.TapCar(1));
            yield return WaitIdle();
            var blue = ViewOf(1);
            var before = blue.BankTarget;
            Assert.IsNotNull(gc.TapCar(2));
            Assert.AreEqual(before, blue.BankTarget, "Xe xanh bị đổi ô ngay lúc xe đỏ mới vào");
            yield return WaitIdle();
            Assert.AreEqual(before, blue.BankTarget, "Xe xanh bị đổi ô sau khi xe đỏ mới đậu");
            Assert.AreEqual(Vector3.Distance(ViewOf(0).BankTarget, before), Vector3.Distance(ViewOf(2).BankTarget, before), 0.001f, "Xe đỏ mới phải sát xe xanh ở ô kế (cuối hàng)");
            Assert.AreNotEqual(ViewOf(0).BankTarget, ViewOf(2).BankTarget);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, gc.State.Bank.Select(c => c.Id).ToArray());
        }

        [UnityTest]
        public IEnumerator Lobby_ShownOnStart_NoBoardLoaded()
        {
            Assert.IsTrue(gc.UI.IsLobbyVisible);
            Assert.IsNull(gc.State, "Sảnh: chưa được có màn nào nạp");
            Assert.AreEqual(0, gc.OnBoardViewCount);
            Assert.IsNull(GameObject.Find("LevelView"), "Sảnh: chưa được có board");
            Assert.AreEqual(gc.Levels.Count, gc.UI.LevelButtons.Count);
            Assert.IsTrue(gc.UI.LevelButtons[0].interactable);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Lobby_PlayLoadsLevel_ThenLobbyButtonReturns()
        {
            yield return StartLevel1();
            Assert.IsFalse(gc.UI.IsLobbyVisible);
            gc.ShowLobby();
            yield return null;
            Assert.IsTrue(gc.UI.IsLobbyVisible);
            Assert.IsNull(gc.State);
            Assert.AreEqual(0, gc.OnBoardViewCount);
        }

        [UnityTest]
        public IEnumerator Progress_WinningLevelUnlocksNext_AndNeverDecreases()
        {
            Assert.AreEqual(1, Progress.Unlocked(5));
            yield return StartLevel1();
            yield return PlayLevel1Script();
            Assert.AreEqual(GameStatus.Won, gc.State.Status);
            Assert.AreEqual(2, Progress.Unlocked(5), "Thắng màn 1 phải mở màn 2");
            Assert.IsFalse(Progress.AllCleared(gc.Levels.Count), "Còn màn 2-5 nên chưa phá đảo");
            Progress.MarkCleared(0);
            Assert.AreEqual(2, Progress.Unlocked(5), "MarkCleared không được giảm tiến trình");
            Progress.Reset();
            Assert.AreEqual(1, Progress.Unlocked(5));
        }

        [UnityTest]
        public IEnumerator Progress_OutsideLevelDoesNotSaveProgress()
        {
            yield return StartLevel1();
            var cars = new[] {
                new CarData { x = 0, y = 0, dir = "Up", length = 1, color = "Red" },
                new CarData { x = 1, y = 0, dir = "Up", length = 1, color = "Red" },
                new CarData { x = 2, y = 0, dir = "Up", length = 1, color = "Red" } };
            Assert.IsTrue(gc.LoadLevel(new LevelData { id = 98, name = "Ngoai", width = 3, height = 1, bankSize = 3, cars = cars }));
            Assert.AreEqual(-1, gc.CurrentIndex);
            for (int i = 0; i < 3; i++) { gc.TapCar(i); yield return null; }
            Assert.AreEqual(GameStatus.Won, gc.State.Status);
            Assert.AreEqual(1, Progress.Unlocked(5), "Màn ngoài không được ghi tiến trình");
        }

        [UnityTest]
        public IEnumerator Lobby_LockedButtonsNotInteractable()
        {
            // Hiện chỉ có 1 màn thật nên dựng sảnh với 5 màn giả; tiến trình sạch = mở 1 màn.
            gc.UI.ShowLobby(5);
            yield return null;
            Assert.AreEqual(5, gc.UI.LevelButtons.Count);
            Assert.IsTrue(gc.UI.LevelButtons[0].interactable);
            for (int i = 1; i < 5; i++)
            {
                Assert.IsFalse(gc.UI.LevelButtons[i].interactable, "Màn " + (i + 1) + " phải khoá");
                Assert.IsTrue(gc.UI.LevelButtonShowsLockOnly(i), "Nút màn khoá chỉ được hiện ổ khoá, không số, không chữ");
            }
            Assert.IsFalse(gc.UI.LevelButtonShowsLockOnly(0), "Màn đã mở hiện số, không hiện ổ khoá");
            Progress.MarkCleared(1);           // thắng màn 2 -> mở 3
            gc.UI.ShowLobby(5);
            Assert.IsTrue(gc.UI.LevelButtons[2].interactable);
            Assert.IsFalse(gc.UI.LevelButtons[3].interactable);
        }

        // ----- Rào chắn (màn 3 = index 2, màn 5 = index 4) -----

        // Chạm theo lời giải của LevelSolver (không đợi hoạt ảnh) tới thắng; trả về số lần rào đã biến mất khỏi view.
        IEnumerator PlaySolution(int levelIndex)
        {
            Assert.IsTrue(gc.LoadLevel(levelIndex));
            yield return null;
            Assert.IsNotNull(LevelSolver.Solve(gc.CurrentLevel), "Solver không giải được màn " + gc.CurrentLevel.id);
            yield return PassTutorialLock();
            var sol = LevelSolver.Solve(gc.State);
            Assert.IsNotNull(sol, "Solver không giải tiếp được màn " + gc.CurrentLevel.id);
            foreach (int id in sol)
            {
                SkipPanel();
                Assert.IsNotNull(gc.TapCar(id), "Chạm xe " + id + " bị bỏ qua");
                yield return null;
            }
            Assert.AreEqual(GameStatus.Won, gc.State.Status);
            yield return WaitIdle();
            float t = 0;
            while (!gc.UI.IsWinVisible && t < 3f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(gc.UI.IsWinVisible, "Bảng Thắng không hiện ở màn " + gc.CurrentLevel.id);
        }

        // Màn 3 có hướng dẫn khoá xe (xe bị rào chặn, rồi 3 xe xanh lá mở rào): chạm đúng xe được chỉ ở từng bước khoá để sang phần tự chơi.
        // Xong rồi thì trạng thái đã đổi: tính lời giải bằng LevelSolver.Solve(gc.State), không dùng lời giải của màn gốc.
        IEnumerator PassTutorialLock()
        {
            for (int guard = 0; guard < 8; guard++)
            {
                SkipPanel();
                var s = gc.Tutorial?.Current;
                if (s == null || s.panel || !s.lockToHighlight) yield break;
                Assert.IsNotNull(gc.TapCar(s.highlightCar));
                yield return WaitIdle();
            }
            SkipPanel();
        }

        [UnityTest]
        public IEnumerator Level3_BarrierBlockedCar_DoesNotLeave()
        {
            Assert.IsTrue(gc.LoadLevel(2));
            yield return null;
            Assert.AreEqual(1, gc.BarrierViewCount, "Màn 3 phải có đúng 1 rào");
            int carId = gc.State.BoardCars.Select(c => c.Id).First(id => { var t = gc.State.Clone().TryTap(id); return t.BlockedByBarrier; });
            int total = gc.State.BoardCars.Count;
            var r = gc.TapCar(carId);
            Assert.AreEqual(TapOutcome.Blocked, r.Outcome);
            Assert.IsTrue(r.BlockedByBarrier);
            var barrier = gc.BarrierAt(r.BlockCell);
            Assert.IsNotNull(barrier);
            yield return WaitIdle();
            Assert.AreEqual(total, gc.State.BoardCars.Count);
            Assert.AreEqual(total, gc.OnBoardViewCount, "Xe bị rào chặn không được rời bàn");
            Assert.AreEqual(0, gc.BankViewCount);
            Assert.AreEqual(1, gc.BarrierViewCount, "Rào chưa mở thì phải còn");
            Assert.AreEqual("1", barrier.LabelText);
        }

        [UnityTest]
        public IEnumerator Level3_SolverSolution_Wins_AndBarrierDisappears()
        {
            yield return PlaySolution(2);
            Assert.AreEqual(0, gc.BarrierViewCount, "Rào phải biến mất sau khi mở");
            Assert.IsNull(GameObject.Find("Barrier_2_2"), "Còn GameObject rào đang hiển thị");
        }

        [UnityTest]
        public IEnumerator Level5_SolverSolution_Wins()
        {
            yield return PlaySolution(4);
            Assert.AreEqual(1, gc.BarrierViewCount, "Rào vĩnh viễn (tường) phải còn tới hết màn");
        }

        // Ảnh: màn 2-5 lúc bắt đầu, cận cảnh rào có số, rào đang mở. Chạy bằng -testCategory Screenshots.
        [UnityTest, Category("Screenshots")]
        public IEnumerator CaptureBarrierScreenshots()
        {
            string dir = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Không đặt CARMATCH_SHOTS_DIR");
            for (int i = 1; i <= 4; i++)
            {
                Assert.IsTrue(gc.LoadLevel(i));
                yield return WaitIdle();
                yield return new WaitForSeconds(0.5f);
                yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, $"4{i}_level0{i + 1}.png"), 1080, 1920);
            }

            // Cận cảnh rào màn 4 (rào số 2 + rào vĩnh viễn): tắt CameraRig rồi đặt camera sát rào.
            yield return CloseUp(3, new Vector2Int(2, 3), Path.Combine(dir, "50_barrier_closeup.png"));
            yield return CloseUp(3, new Vector2Int(1, 1), Path.Combine(dir, "51_barrier_permanent_closeup.png"));

            // Rào đang mở: chơi theo lời giải màn 3 tới lượt xoá bộ đầu tiên, chụp lúc rào đang nâng lên.
            Assert.IsTrue(gc.LoadLevel(2));
            var free = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(gc.CurrentLevel));
            free.isTutorial = false;   // hướng dẫn màn 3 tự mở rào bằng 3 xe xanh lá: chơi bản không hướng dẫn để bắt được lúc rào mở theo lời giải
            Assert.IsTrue(gc.LoadLevel(free));
            yield return WaitIdle();
            var sol = LevelSolver.Solve(gc.CurrentLevel);
            foreach (int id in sol)
            {
                var r = gc.TapCar(id);
                if (r.OpenedBarriers.Count > 0)
                {
                    Time.timeScale = 0.25f;
                    yield return new WaitForSeconds(0.3f);
                    yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "52_barrier_opening.png"), 1080, 1920);
                    Time.timeScale = 1f;
                    break;
                }
                yield return WaitIdle();
            }
            yield return WaitIdle();

            // Xe chạy tới sát rào rồi giật lùi (màn 3).
            Assert.IsTrue(gc.LoadLevel(2));
            yield return WaitIdle();
            int blockedId = gc.State.BoardCars.Select(c => c.Id).First(id => gc.State.Clone().TryTap(id).BlockedByBarrier);
            Time.timeScale = 0.25f;
            gc.TapCar(blockedId);
            yield return new WaitForSeconds(0.2f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "53_barrier_hit.png"), 1080, 1920);
            Time.timeScale = 1f;
        }

        IEnumerator CloseUp(int levelIndex, Vector2Int cell, string path)
        {
            Assert.IsTrue(gc.LoadLevel(levelIndex));
            yield return WaitIdle();
            yield return new WaitForSeconds(0.3f);
            var cam = gc.MainCamera;
            cam.GetComponent<CameraRig>().enabled = false;
            cam.ResetProjectionMatrix();
            var rot = Quaternion.Euler(gc.Config.cameraPitch, 0f, 0f);
            cam.transform.SetPositionAndRotation(gc.BarrierAt(cell).transform.position - rot * Vector3.forward * 5f, rot);
            yield return ScreenshotUtil.Capture(gc, path, 1080, 1920);
            cam.GetComponent<CameraRig>().enabled = true;
        }

        // Bảng 10 màu xe đứng cạnh nhau (mỗi cột một màu, 3 xe/màu), dọc và ngang.
        [UnityTest, Category("Screenshots")]
        public IEnumerator CapturePaletteScreenshots()
        {
            string dir = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Không đặt CARMATCH_SHOTS_DIR");
            string[] cols = { "Red", "Blue", "Green", "Yellow", "Purple", "Orange", "Pink", "Cyan", "White", "Brown" };
            var cars = new List<CarData>();
            for (int c = 0; c < cols.Length; c++)
                for (int k = 0; k < 3; k++) cars.Add(new CarData { x = c, y = k * 2, dir = "Up", length = 2, color = cols[c] });
            Assert.IsTrue(gc.LoadLevel(new LevelData { id = 95, name = "Bảng màu", width = 10, height = 6, bankSize = 7, cars = cars.ToArray() }));
            yield return WaitIdle();
            yield return new WaitForSeconds(0.4f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "60_palette_portrait.png"), 1080, 1920);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "61_palette_landscape.png"), 1920, 1080);
        }

        [UnityTest, Category("Screenshots")]
        public IEnumerator CaptureLobbyScreenshots()
        {
            string dir = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Không đặt CARMATCH_SHOTS_DIR");
            // Ảnh minh hoạ: giả lập 8 màn, đã phá màn 1-2 (mở tới màn 3) để thấy cả nút mở lẫn nút khoá.
            Progress.MarkCleared(1);
            gc.UI.ShowLobby(8);
            yield return new WaitForSeconds(0.3f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "10_lobby_portrait.png"), 1080, 1920);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "11_lobby_landscape.png"), 1920, 1080);
        }

        // Ảnh chuyển động: xe đi Up (id 2) và Down (id 1) ở ~0.15/0.5/0.9s, lúc vừa đỗ (vòng sáng), lúc nổ (sóng tròn). Chạy chậm 4x cho ảnh đúng mốc.
        [UnityTest, Category("Screenshots")]
        public IEnumerator CaptureMotionScreenshots()
        {
            string dir = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Không đặt CARMATCH_SHOTS_DIR");
            yield return StartLevel1Free();
            yield return WaitIdle();
            yield return new WaitForSeconds(0.3f);
            Time.timeScale = 0.25f;
            gc.TapCar(2); gc.TapCar(1);
            float t0 = Time.time;
            foreach (var m in new[] { (0.15f, "30_run_015s"), (0.5f, "31_run_050s"), (0.9f, "32_run_090s") })
            {
                while (Time.time - t0 < m.Item1) yield return null;
                yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, m.Item2 + ".png"), 1080, 1920);
                Debug.Log($"[Shot] {m.Item2} chụp ở t={Time.time - t0:F2}s");
            }
            var v = ViewOf(1);                  // xe Down tới ô sau cùng
            float guard = 0;
            while (!v.HasArrived && guard < 20f) { guard += Time.unscaledDeltaTime; yield return null; }
            float ta = Time.time;
            while (Time.time - ta < 0.1f) yield return null;    // đợi vòng sáng nở ra khỏi thân xe
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "33_parked_ring.png"), 1080, 1920);
            Time.timeScale = 1f;
            yield return WaitIdle();

            gc.Restart();
            yield return null;
            Time.timeScale = 0.25f;
            gc.TapCar(0); gc.TapCar(1); gc.TapCar(2);
            guard = 0;
            while (GameObject.Find("MatchWave") == null && guard < 30f) { guard += Time.unscaledDeltaTime; yield return null; }
            float tw = Time.time;
            while (Time.time - tw < 0.08f) yield return null;   // đợi sóng nở bớt cho thấy rõ vòng
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "34_match_wave.png"), 1080, 1920);
            Time.timeScale = 1f;
        }

        // Cảnh vật (nút Scenery) không có collider để tia chạm luôn trúng xe; số vật thể trong ngân sách hiệu năng.
        [UnityTest]
        public IEnumerator Scenery_HasNoColliders_AndNeverBlocksRaycastToCars()
        {
            gc.PlayHighest(); yield return null;
            Assert.IsTrue(gc.LoadLevel(4));      // màn 5 (6x7): lớn nhất
            yield return WaitIdle();
            yield return null;

            var scenery = GameObject.Find("Scenery");
            Assert.NotNull(scenery, "Không thấy node Scenery");
            int count = scenery.GetComponentsInChildren<Transform>().Length;
            Debug.Log($"[Scenery] màn 5: {count} GameObject");
            Assert.Greater(count, 50, "Cảnh trống?");
            Assert.LessOrEqual(count, 350, "Quá nhiều GameObject cảnh");
            Assert.AreEqual(0, GameObject.Find("Board").GetComponentsInChildren<Collider>().Length, "Bàn/cảnh không được có collider");

            var cam = gc.MainCamera;
            var cars = Object.FindObjectsByType<CarView>();
            Assert.AreEqual(18, cars.Length);
            foreach (var v in cars)
            {
                var box = v.GetComponent<BoxCollider>();
                var ray = cam.ScreenPointToRay(cam.WorldToScreenPoint(box.bounds.center));
                Assert.IsTrue(Physics.Raycast(ray, out var hit, 200f), $"Tia vào xe {v.name} không trúng gì");
                Assert.AreSame(v, hit.collider.GetComponentInParent<CarView>(), $"Tia vào xe {v.name} trúng {hit.collider.name}");
            }
        }

        // Ảnh cảnh vật: màn 1 (có hộp hướng dẫn) và màn 5, dọc + ngang, và xe đang chạy trên đường.
        // Tiền tố tên file lấy từ biến môi trường CARMATCH_SHOTS_TAG (vd "before_", "after_").
        [UnityTest, Category("Screenshots")]
        public IEnumerator CaptureSceneryScreenshots()
        {
            string dir = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Không đặt CARMATCH_SHOTS_DIR");
            string tag = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_TAG") ?? "";
            IEnumerator Both(string name)
            {
                yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + name + "_portrait.png"), 1080, 1920, 0.6f);
                yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, tag + name + "_landscape.png"), 1920, 1080, 0.6f);
                Debug.Log($"[Shot] {name}: camera cách tâm bãi {Vector3.Distance(gc.MainCamera.transform.position, GameObject.Find("Board").transform.position):F1}");
            }

            yield return StartLevel1();          // màn 1: có hộp hướng dẫn
            yield return WaitIdle();
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Both("l1");

            Assert.IsTrue(gc.LoadLevel(4));
            yield return WaitIdle();
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Both("l5");

            // Xe đang chạy trên đường vòng (bản sao màn 1 không khoá).
            var copy = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(gc.Levels[0]));
            copy.isTutorial = false;
            Assert.IsTrue(gc.LoadLevel(copy));
            yield return WaitIdle();
            Time.timeScale = 0.25f;
            gc.TapCar(2); gc.TapCar(1);
            float t0 = Time.time;
            while (Time.time - t0 < 0.9f) yield return null;
            yield return Both("run");
            Time.timeScale = 1f;
        }

        // ===================== Hướng dẫn cầm tay, khen thưởng, thành tựu =====================

        static LevelData Row(int id, int bank, params string[] colors)
        {
            var cars = new CarData[colors.Length];
            for (int i = 0; i < colors.Length; i++) cars[i] = new CarData { x = i, y = 0, dir = "Up", length = 1, color = colors[i] };
            return new LevelData { id = id, name = "Hàng xe", width = colors.Length, height = 1, bankSize = bank, cars = cars };
        }

        IEnumerator TapAll(int count)
        {
            for (int i = 0; i < count; i++) { Assert.IsNotNull(gc.TapCar(i), "Chạm xe " + i); yield return null; }
        }

        [UnityTest]
        public IEnumerator Level1_ScriptWalksFourActionSteps_ThenPanel_ToWin_WithThreeStarsSaved()
        {
            yield return StartLevel1();
            Assert.AreEqual(7, gc.Tutorial.Count);
            Assert.AreEqual(4, gc.Tutorial.ActionCount, "4 bước thao tác + 3 trang bảng");
            Assert.AreEqual(4, gc.UI.TutorialDotCount, "Hàng chấm tiến độ trong hộp nhỏ: chỉ đếm bước thao tác");
            Assert.AreEqual(0, gc.UI.TutorialDotIndex);
            // sau mỗi lần chạm đúng kịch bản, bước tăng 1 (4 lần đầu); sau lần match tới bước bảng (4), đóng bảng thì xong hướng dẫn (6)
            int[] expectStep = { 1, 2, 3, 4 };
            for (int i = 0; i < 4; i++)
            {
                var r = gc.TapCar(Level1Script[i]);
                Assert.IsNotNull(r, "Bước kịch bản " + i);
                Assert.AreEqual(expectStep[i], gc.TutorialStepIndex, "Sau lần chạm thứ " + (i + 1));
                if (r.Outcome == TapOutcome.Blocked) yield return WaitIdle(); else yield return null;
            }
            Assert.IsTrue(gc.Tutorial.IsPanel);
            Assert.AreEqual(0, gc.Stats.BlockedTaps, "Lần chạm xe bị chặn do hướng dẫn bắt làm không tính là va chạm");
            Assert.AreEqual("0/2", gc.UI.Stars.Count(2));
            Assert.IsFalse(gc.UI.Stars.BlockedFailed);
            Assert.IsFalse(gc.Tutorial.IsFinished, "Chưa đóng bảng cuối thì chưa xong hướng dẫn");
            gc.CloseTutorialPanel();
            Assert.AreEqual(7, gc.TutorialStepIndex);
            Assert.IsTrue(gc.Tutorial.IsFinished);
            Assert.IsFalse(gc.UI.IsTutorialVisible, "Sau khi đóng bảng cuối: không còn hộp hướng dẫn");
            for (int i = 4; i < Level1Script.Length; i++) { Assert.IsNotNull(gc.TapCar(Level1Script[i]), "Chơi tự do xe " + Level1Script[i]); yield return null; }
            Assert.AreEqual(GameStatus.Won, gc.State.Status);
            yield return WaitIdle();
            yield return WaitUntil(() => gc.UI.IsWinVisible, 4f, "Bảng Thắng");
            var cfg = gc.Config;
            int expect = 1 + (gc.Stats.MaxBank <= cfg.starMaxBank ? 1 : 0) + (gc.Stats.BlockedTaps <= cfg.starMaxBlocked ? 1 : 0);
            Assert.AreEqual(3, expect, "Kịch bản: bãi đông nhất 3 xe, va chạm 0 (lần chạm bị chặn là do hướng dẫn) => đạt cả 2 tiêu chí => 3 sao");
            Assert.AreEqual(expect, gc.LastStars);
            Assert.AreEqual(expect, gc.UI.WinStarsEarned);
            Assert.AreEqual(expect, Progress.Stars(0), "Sao phải lưu vào Progress");
            yield return WaitUntil(() => gc.UI.WinStarsLit == 3, 3f, "Sao hiện lần lượt");
            Assert.Greater(gc.UI.Reward.ActivePieces, 0, "Pháo giấy phải bắn khi thắng");
            Assert.IsTrue(Achievements.IsUnlocked(Achievements.Student), "Đóng bảng cuối rồi thắng => Học trò giỏi (như trước)");
        }

        [UnityTest]
        public IEnumerator TutorialPanel_PendingBeforeItOpens_BlocksTaps()
        {
            // vừa xong bước match: bảng chưa kịp mở (xe còn chạy) nhưng đã chặn chạm bàn; chưa xong hướng dẫn nên chưa có "Học trò giỏi"
            yield return StartLevel1();
            for (int i = 0; i < 4; i++) { gc.TapCar(Level1Script[i]); yield return WaitIdle(); }
            Assert.IsTrue(gc.Tutorial.IsPanel);
            Assert.IsNull(gc.TapCar(4), "Bảng chờ mở chặn chạm bàn");
            Assert.IsFalse(Achievements.IsUnlocked(Achievements.Student));
        }

        [UnityTest]
        public IEnumerator Level1_LockedStep_IgnoresOtherCars_AndShowsFingerAndDim()
        {
            yield return StartLevel1();
            yield return null; yield return null;
            Assert.IsTrue(gc.UI.Guide.Visible, "Ngón tay phải hiện ở bước 1");
            Assert.IsTrue(gc.UI.Guide.FingerVisible);
            Assert.IsTrue(gc.UI.Guide.DimVisible, "Bước khoá phải làm tối các xe khác");
            foreach (int other in new[] { 1, 2, 3, 4, 5 })
            {
                Assert.IsNull(gc.TapCar(other), "Xe " + other + " phải bị khoá");
                Assert.AreEqual(0, gc.TutorialStepIndex);
            }
            Assert.AreEqual(6, gc.State.BoardCars.Count);
            Assert.AreEqual(6, gc.OnBoardViewCount, "Chạm xe khác không được làm xe nào rời bàn");
            Assert.IsNotNull(gc.TapCar(0));
            Assert.AreEqual(1, gc.TutorialStepIndex);
            yield return WaitIdle();
        }

        [UnityTest]
        public IEnumerator Level1_AfterMatch_PanelOpensWhenBoardIsIdle_NoBoxNoFinger_PraiseShown()
        {
            yield return StartLevel1();
            foreach (int id in new[] { 0, 3, 1 })
            {
                var r = gc.TapCar(id);
                Assert.IsNotNull(r);
                if (r.Outcome == TapOutcome.Blocked) yield return WaitIdle(); else yield return null;
            }
            yield return WaitIdle();
            Assert.IsFalse(gc.UI.IsTutorialPanelVisible, "Chưa tới bước bảng thì chưa mở");
            Assert.IsNotNull(gc.TapCar(2));   // xe 2 ra bãi, đủ 3 đỏ => ghép
            Assert.AreEqual(4, gc.TutorialStepIndex);
            Assert.IsTrue(gc.Tutorial.IsPanel);
            Assert.IsFalse(gc.UI.IsTutorialPanelVisible, "Bảng đợi xe vào bãi + nổ xong mới mở");
            Assert.IsFalse(gc.UI.IsTutorialVisible, "Bước bảng: hộp nhỏ ẩn");
            yield return WaitUntil(() => gc.UI.Reward.ActivePops > 0, 6f, "Chữ khen khi ghép");
            yield return WaitUntil(() => gc.UI.IsTutorialPanelVisible, 6f, "Bảng mở sau bước match");
            Assert.IsTrue(gc.IsIdle);
            Assert.AreEqual(0, gc.UI.TutorialPanelPage);
            Assert.AreEqual(3, gc.UI.TutorialPanelCount);
            Assert.AreEqual("Đầy 7 ô là thua", gc.UI.TutorialPanelString);
            Assert.AreEqual("bankFull", gc.UI.PanelPicto.Kind);
            yield return Frames();
            Assert.IsFalse(gc.UI.Guide.Visible, "Bảng mở: ngón tay ẩn");
            Assert.IsFalse(gc.UI.Guide.FingerVisible);
            Assert.IsFalse(gc.UI.Guide.DimVisible);
            Assert.AreEqual("", gc.UI.Hints.Kind);
        }

        [UnityTest]
        public IEnumerator TutorialPanel_TapOnBoardDoesNothing_WhileOpen()
        {
            yield return StartLevel1();
            yield return OpenLevel1Panel();
            int onBoard = gc.OnBoardViewCount, bank = gc.State.Bank.Count, idx = gc.TutorialStepIndex;
            foreach (int id in new[] { 3, 4, 5 }) Assert.IsNull(gc.TapCar(id), "Chạm xe " + id + " khi bảng mở phải bị bỏ qua");
            Assert.AreEqual(onBoard, gc.OnBoardViewCount);
            Assert.AreEqual(bank, gc.State.Bank.Count);
            Assert.AreEqual(idx, gc.TutorialStepIndex);
        }

        // Mở màn 1 và chơi 4 bước thao tác tới khi bảng mở.
        IEnumerator OpenLevel1Panel()
        {
            for (int i = 0; i < 4; i++)
            {
                var r = gc.TapCar(Level1Script[i]);
                Assert.IsNotNull(r);
                if (r.Outcome == TapOutcome.Blocked) yield return WaitIdle(); else yield return null;
            }
            yield return WaitUntil(() => gc.UI.IsTutorialPanelVisible, 8f, "Bảng mở");
        }

        [UnityTest]
        public IEnumerator TutorialPanel_Arrows_FlipPages_PlayButtonOnLastPage_ClosesAndGameContinues()
        {
            yield return StartLevel1();
            yield return OpenLevel1Panel();
            var ui = gc.UI;
            // trang 1/3: mũi tên trái ẩn, mũi tên phải hiện, không có nút Chơi, 3 chấm
            Assert.AreEqual(3, ui.PanelDotCount);
            Assert.IsFalse(ui.PanelPrevVisible, "Trang đầu: mũi tên trái tắt");
            Assert.IsTrue(ui.PanelNextVisible);
            Assert.IsFalse(ui.PanelPlayVisible);
            Assert.IsFalse(ui.PanelStarVisible);
            Assert.GreaterOrEqual(ui.PanelCard.sizeDelta.x, 800f);
            ui.PanelNextButton.onClick.Invoke();
            yield return Frames();
            // trang 2/3: chú thích các nút HUD (hình "hud"), cả 2 mũi tên hiện, chưa có nút Chơi
            Assert.AreEqual(1, ui.TutorialPanelPage);
            Assert.AreEqual(5, gc.TutorialStepIndex);
            Assert.AreEqual("hud", ui.PanelPicto.Kind);
            Assert.IsFalse(ui.PanelStarVisible);
            Assert.IsTrue(ui.PanelPrevVisible); Assert.IsTrue(ui.PanelNextVisible); Assert.IsFalse(ui.PanelPlayVisible);
            ui.PanelNextButton.onClick.Invoke();
            yield return Frames();
            // trang 3/3 (cuối): ngôi sao lớn, mũi tên trái hiện, mũi tên phải thay bằng "Chơi!"
            Assert.AreEqual(2, ui.TutorialPanelPage);
            Assert.AreEqual(6, gc.TutorialStepIndex);
            Assert.AreEqual("Dọn hết xe để thắng!", ui.TutorialPanelString);
            Assert.IsTrue(ui.PanelPrevVisible);
            Assert.IsFalse(ui.PanelNextVisible);
            Assert.IsTrue(ui.PanelPlayVisible);
            AssertPlayBelowCard(ui);
            Assert.IsTrue(ui.PanelStarVisible, "Hint rỗng => ngôi sao lớn");
            Assert.AreEqual("", ui.PanelPicto.Kind);
            // lật lại trang 1 rồi tới trang cuối lần nữa
            ui.PanelPrevButton.onClick.Invoke(); ui.PanelPrevButton.onClick.Invoke();
            Assert.AreEqual(0, ui.TutorialPanelPage);
            Assert.AreEqual("bankFull", ui.PanelPicto.Kind);
            Assert.IsFalse(ui.PanelPrevVisible);
            ui.PanelNextButton.onClick.Invoke(); ui.PanelNextButton.onClick.Invoke();
            Assert.IsTrue(ui.PanelPlayVisible);
            // Chơi! => bảng tắt, không còn hộp hướng dẫn, chơi tiếp được
            ui.PanelPlayButton.onClick.Invoke();
            yield return Frames();
            Assert.IsFalse(ui.IsTutorialPanelVisible);
            Assert.IsFalse(ui.IsTutorialVisible);
            Assert.IsTrue(gc.Tutorial.IsFinished);
            Assert.IsFalse(ui.Guide.Visible);
            foreach (int id in new[] { 4, 5, 3 }) { Assert.IsNotNull(gc.TapCar(id), "Xe " + id); yield return null; }
            Assert.AreEqual(GameStatus.Won, gc.State.Status);
            yield return WaitIdle();
            yield return WaitUntil(() => gc.UI.IsWinVisible, 4f, "Bảng Thắng");
            Assert.IsTrue(Achievements.IsUnlocked(Achievements.Student));
        }

        [UnityTest]
        public IEnumerator TutorialPanel_BigText_FitsCanvas_AndDrawnAboveRewards()
        {
            yield return StartLevel1();
            yield return OpenLevel1Panel();
            yield return Frames();
            Assert.GreaterOrEqual(gc.UI.TutorialPanelFontSize, 64, "Chữ bảng >= 64px");
            Assert.IsTrue(gc.UI.PanelAboveRewards, "Chữ khen/toast không được vẽ đè lên bảng");
            var canvas = (RectTransform)gc.UI.transform;
            Assert.LessOrEqual(gc.UI.PanelCard.rect.width, canvas.rect.width);
            Assert.LessOrEqual(gc.UI.PanelCard.rect.height, canvas.rect.height);
            Assert.GreaterOrEqual(gc.UI.PanelCard.rect.width, 800f, "Bảng lớn");
            // thẻ căn giữa màn dọc, ruy băng (nhô 70px trên thẻ) nằm dưới HUD (cao 140)
            var card = gc.UI.PanelCard;
            Assert.AreEqual(0f, card.anchoredPosition.y, 1f, "Thẻ căn giữa dọc");
            Assert.LessOrEqual(card.anchoredPosition.y + card.sizeDelta.y * 0.5f + 70f, canvas.rect.height * 0.5f - 140f, "Ruy băng không chồm lên HUD");
        }

        // Cửa sổ thấp (vd 1920x900): thẻ bị kẹp thấp hơn, hàng chấm trang + chữ + ô hình vẫn phải nằm trọn trong thẻ (cả cỡ dọc mặc định).
        [UnityTest]
        public IEnumerator TutorialPanel_DotsInsideCard_AtLowAndPortraitWindows()
        {
            yield return StartLevel1();
            yield return OpenLevel1Panel();
            foreach (var (w, h) in new[] { (1080, 1920), (1920, 900), (1920, 1080) })
            {
                var rt = new RenderTexture(w, h, 24);
                gc.MainCamera.targetTexture = rt; gc.UiCamera.targetTexture = rt;
                yield return Frames();
                yield return Frames();
                var canvas = (RectTransform)gc.UI.transform;
                var cardBox = Bounds(canvas, gc.UI.PanelCard);
                var dots = Bounds(canvas, gc.UI.PanelDots);
                Assert.AreEqual(3, gc.UI.PanelDotCount);
                Assert.GreaterOrEqual(dots.yMin, cardBox.yMin + 12f, $"{w}x{h}: chấm trang nằm trên đáy thẻ");
                Assert.LessOrEqual(dots.yMax, cardBox.yMax, $"{w}x{h}: chấm trang trong thẻ");
                var txt = Bounds(canvas, (RectTransform)gc.UI.PanelCard.Find("Face/Content/Text"));
                Assert.GreaterOrEqual(txt.yMin, dots.yMax - 1f, $"{w}x{h}: chữ không đè chấm trang");
                var bg = Bounds(canvas, (RectTransform)gc.UI.PanelCard.Find("Face/Content/PictoBg"));
                Assert.GreaterOrEqual(bg.yMin, txt.yMax - 1f, $"{w}x{h}: ô hình không đè chữ");
                gc.MainCamera.targetTexture = null; gc.UiCamera.targetTexture = null;
                rt.Release(); Object.Destroy(rt);
            }
            yield return Frames();
        }

        // Hình chữ nhật của một RectTransform trong toạ độ Canvas.
        static Rect Bounds(RectTransform canvas, RectTransform r)
        {
            var c = new Vector3[4]; r.GetWorldCorners(c);
            var lo = (Vector2)canvas.InverseTransformPoint(c[0]); var hi = (Vector2)canvas.InverseTransformPoint(c[2]);
            return Rect.MinMaxRect(Mathf.Min(lo.x, hi.x), Mathf.Min(lo.y, hi.y), Mathf.Max(lo.x, hi.x), Mathf.Max(lo.y, hi.y));
        }

        // Nút Chơi nằm ngoài thẻ: hoàn toàn dưới đáy thẻ và còn trong Canvas (cả khi bảng đang ở trang cuối).
        static void AssertPlayBelowCard(GameUI ui)
        {
            var canvas = (RectTransform)ui.transform;
            var card = ui.PanelCard; var play = (RectTransform)ui.PanelPlayButton.transform;
            float cardBottom = card.anchoredPosition.y - card.sizeDelta.y * 0.5f;
            float playTop = play.anchoredPosition.y + play.sizeDelta.y * 0.5f, playBottom = play.anchoredPosition.y - play.sizeDelta.y * 0.5f;
            Assert.LessOrEqual(playTop, cardBottom - 30f, "Nút Chơi nằm dưới thẻ, ngoài thẻ");
            Assert.GreaterOrEqual(playBottom, -canvas.rect.height * 0.5f, "Nút Chơi còn trong Canvas");
            Assert.AreNotSame(card, play.parent, "Nút Chơi không phải con của thẻ");
            Assert.IsFalse(play.IsChildOf(card), "Nút Chơi không nằm trong thẻ");
        }

        [UnityTest]
        public IEnumerator TutorialPanel_RestartAndLobby_CloseIt()
        {
            yield return StartLevel1();
            yield return OpenLevel1Panel();
            gc.Restart();
            yield return Frames();
            Assert.IsFalse(gc.UI.IsTutorialPanelVisible);
            Assert.AreEqual(0, gc.TutorialStepIndex);
            Assert.IsTrue(gc.UI.IsTutorialVisible);
            yield return OpenLevel1Panel();
            gc.ShowLobby();
            yield return Frames();
            Assert.IsFalse(gc.UI.IsTutorialPanelVisible);
        }

        [UnityTest]
        public IEnumerator TutorialPanel_SinglePageGroup_HasNoArrows_OnlyPlay()
        {
            // L3: bảng đầu (1 trang, hint barrier) và bảng cuối (1 trang, ngôi sao)
            Assert.IsTrue(gc.LoadLevel(2));
            yield return Frames();
            Assert.AreEqual(6, gc.Tutorial.Count);
            Assert.IsNull(gc.TapCar(1), "Bước 1 khoá vào xe 0");
            Assert.AreEqual(TapOutcome.Blocked, gc.TapCar(0).Outcome);
            Assert.AreEqual(1, gc.TutorialStepIndex);
            Assert.IsTrue(gc.Tutorial.IsPanel);
            yield return WaitIdle();
            yield return WaitUntil(() => gc.UI.IsTutorialPanelVisible, 6f, "Bảng L3 sau bước rào chặn");
            Assert.AreEqual(1, gc.UI.TutorialPanelCount);
            Assert.AreEqual("Ghép 3 xe cùng màu để mở rào", gc.UI.TutorialPanelString);
            Assert.AreEqual("barrier", gc.UI.PanelPicto.Kind);
            Assert.IsFalse(gc.UI.PanelPrevVisible); Assert.IsFalse(gc.UI.PanelNextVisible);
            Assert.AreEqual(0, gc.UI.PanelDotCount, "Một trang: không hàng chấm");
            Assert.IsTrue(gc.UI.PanelPlayVisible);
            gc.UI.PanelPlayButton.onClick.Invoke();
            Assert.AreEqual(2, gc.TutorialStepIndex);
            Assert.IsFalse(gc.UI.IsTutorialPanelVisible);
            Assert.IsTrue(gc.UI.IsTutorialVisible, "Bước chỉ xe đầu hiện hộp nhỏ");
            Assert.AreEqual("Chạm xe xanh lá 1/3", gc.UI.TutorialString);
            Assert.AreEqual(4, gc.UI.TutorialDotCount);
            Assert.AreEqual(1, gc.UI.TutorialDotIndex);
            yield return Frames();
            Assert.IsTrue(gc.UI.Guide.Visible, "Tay chỉ vào xe");
            Assert.AreEqual("barrier", gc.UI.Hints.Kind);
            // 3 xe xanh lá theo hướng dẫn tới khi rào mở => bảng cuối
            foreach (int id in new[] { 9, 10, 6 })
            {
                Assert.IsNotNull(gc.TapCar(id));
                yield return null;
            }
            Assert.AreEqual(5, gc.TutorialStepIndex);
            Assert.IsFalse(gc.Tutorial.IsFinished);
            yield return WaitIdle();
            yield return WaitUntil(() => gc.UI.IsTutorialPanelVisible, 6f, "Bảng cuối L3");
            Assert.AreEqual("Dọn hết xe để thắng!", gc.UI.TutorialPanelString);
            Assert.IsTrue(gc.UI.PanelStarVisible);
            Assert.IsNull(gc.TapCar(gc.State.BoardCars[0].Id), "Bảng mở chặn chạm");
            gc.UI.PanelPlayButton.onClick.Invoke();
            Assert.IsTrue(gc.Tutorial.IsFinished);
            Assert.IsFalse(gc.UI.IsTutorialVisible);
            // chơi nốt tới thắng (đã đóng bảng cuối nên có "Học trò giỏi")
            yield return WaitIdle();
            foreach (int id in LevelSolver.Solve(gc.State)) { Assert.IsNotNull(gc.TapCar(id)); yield return null; }
            Assert.AreEqual(GameStatus.Won, gc.State.Status);
            Assert.IsTrue(Achievements.IsUnlocked(Achievements.Student));
        }

        [UnityTest]
        public IEnumerator Level2_HasNoTutorialOrFinger()
        {
            Assert.IsTrue(gc.LoadLevel(1));
            yield return null; yield return null; yield return null;
            Assert.IsNull(gc.Tutorial);
            Assert.IsFalse(gc.UI.IsTutorialVisible);
            Assert.IsFalse(gc.UI.Guide.Visible);
            Assert.IsFalse(gc.UI.Guide.FingerVisible);
        }

        // Vị trí (toạ độ Canvas) của xe theo id, từ CarView đang trên bàn.
        Vector2 CarCanvas(int id)
        {
            var v = Object.FindObjectsByType<CarView>(FindObjectsSortMode.None).First(c => c.Id == id);
            var b = v.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
            return gc.UI.ScreenToCanvas(gc.MainCamera.WorldToScreenPoint(b.center));
        }

        [UnityTest]
        public IEnumerator Level3_Tutorial_PointsAtEachGreenCar_NotBarrier_LocksOthers_AndOpensBarrier()
        {
            Assert.IsTrue(gc.LoadLevel(2));
            yield return null; yield return null;
            Assert.AreEqual(6, gc.Tutorial.Count);
            Assert.IsNull(gc.TapCar(1), "Bước 1 khoá vào xe 0");
            Assert.IsTrue(gc.UI.Guide.DimVisible);
            Assert.AreEqual(TapOutcome.Blocked, gc.TapCar(0).Outcome);
            Assert.AreEqual(1, gc.TutorialStepIndex, "Sau bước rào chặn là trang bảng");
            yield return WaitIdle();
            yield return WaitUntil(() => gc.UI.IsTutorialPanelVisible, 6f, "Bảng 'Ghép 3 xe cùng màu để mở rào'");
            gc.CloseTutorialPanel();
            Assert.AreEqual(2, gc.TutorialStepIndex);
            var barrierCanvas = gc.UI.ScreenToCanvas(gc.MainCamera.WorldToScreenPoint(gc.BarrierAt(new Vector2Int(2, 2)).transform.position));
            int[] ids = { 9, 10, 6 };
            for (int k = 0; k < 3; k++)
            {
                Assert.AreEqual(2 + k, gc.TutorialStepIndex);
                Assert.AreEqual("Chạm xe xanh lá " + (k + 1) + "/3", gc.UI.TutorialString);
                yield return new WaitForSecondsRealtime(0.8f);
                Assert.IsTrue(gc.UI.Guide.Visible);
                Assert.IsTrue(gc.UI.Guide.DimVisible, "Bước chỉ xe khoá: nền tối quanh xe");
                var carCanvas = CarCanvas(ids[k]);
                Assert.Less(Vector2.Distance(gc.UI.Guide.TargetCanvas, carCanvas), 120f, "Ngón tay phải chỉ vào xe " + ids[k]);
                Assert.Less(Vector2.Distance(gc.UI.Guide.TargetCanvas, carCanvas), Vector2.Distance(gc.UI.Guide.TargetCanvas, barrierCanvas), "Tay chỉ xe, không chỉ rào");
                Assert.IsNull(gc.TapCar(1), "Xe 1 bị khoá");
                Assert.IsNull(gc.TapCar(2), "Xe 2 cũng ra được nhưng bị khoá");
                var r = gc.TapCar(ids[k]);
                Assert.AreEqual(TapOutcome.Exited, r.Outcome);
                Assert.AreEqual(k == 2 ? 1 : 0, r.OpenedBarriers.Count);
                yield return WaitIdle();
            }
            Assert.AreEqual(5, gc.TutorialStepIndex, "3 xe cùng màu mở rào => qua trang bảng cuối");
            Assert.AreEqual(0, gc.BarrierViewCount);
            yield return WaitUntil(() => gc.UI.IsTutorialPanelVisible, 6f, "Bảng cuối L3");
            gc.CloseTutorialPanel();
            foreach (int id in LevelSolver.Solve(gc.State)) { Assert.IsNotNull(gc.TapCar(id)); yield return null; }
            Assert.AreEqual(GameStatus.Won, gc.State.Status);
            yield return WaitIdle();
        }

        [UnityTest]
        public IEnumerator FirstMatch_UnlocksAchievement_ToastShows_AndToastsQueue()
        {
            Assert.IsTrue(gc.LoadLevel(Row(90, 7, "Red", "Red", "Red")));
            yield return null;
            Assert.AreEqual(0, Achievements.UnlockedCount);
            yield return TapAll(3);
            Assert.IsTrue(Achievements.IsUnlocked(Achievements.FirstMatch));
            yield return WaitUntil(() => gc.UI.Reward.ToastVisible, 6f, "Toast thành tựu");
            Assert.AreEqual("Thành tựu mới!", gc.UI.Reward.ToastTitle);
            Assert.IsNotEmpty(gc.UI.Reward.ToastName);
            // thắng cùng lượt mở thêm Cẩn thận, Ngăn nắp, Ba sao => còn toast xếp hàng chờ, không hiện chồng
            Assert.GreaterOrEqual(gc.UI.Reward.ToastsPending + 1, 3);
            int shown = gc.UI.Reward.ToastsShownTotal;
            Assert.AreEqual(1, shown, "Mỗi lúc chỉ một toast");
            yield return WaitUntil(() => gc.UI.Reward.ToastsShownTotal == 2, 5f, "Toast thứ hai sau khi toast đầu ẩn");
        }

        // Chạm nhanh "Màn tiếp"/"Chơi lại": lần chạm sau rơi xuống bàn và ăn nhầm xe của màn mới -> khoá chạm bàn 0.3s sau khi nạp màn / chạm UI.
        [UnityTest]
        public IEnumerator TapThroughGuard_ScreenTapRightAfterLevelLoad_IsIgnored_ThenWorks()
        {
            Assert.IsTrue(gc.LoadLevel(1)); yield return null;   // màn 2: không hướng dẫn
            CarView pick = null;
            foreach (var v in Object.FindObjectsByType<CarView>(FindObjectsSortMode.None)) if (gc.State.CanExit(v.Id)) { pick = v; break; }
            Assert.NotNull(pick, "Màn 2 phải có xe ra được ngay");
            var sp = (Vector2)gc.MainCamera.WorldToScreenPoint(pick.transform.position + Vector3.up * 0.2f);
            Assert.IsTrue(gc.TapLocked, "Vừa nạp màn phải đang khoá chạm bàn");
            Assert.IsFalse(gc.TapAtScreen(sp));
            Assert.AreEqual(0, gc.State.Bank.Count, "Chạm trong lúc khoá không được làm xe đi");
            yield return new WaitForSecondsRealtime(0.45f);
            Assert.IsFalse(gc.TapLocked);
            Assert.IsTrue(gc.TapAtScreen(sp), "Hết khoá thì chạm bàn hoạt động");
            Assert.AreEqual(1, gc.State.Bank.Count);
        }

        // Số lần chạm bị chặn không có trần: bảng sao ghi "9+" thay vì "41/2" (tràn đè nhãn).
        [UnityTest]
        public IEnumerator StarPanel_LargeBlockedCount_ShowsNinePlus_AndFitsPanel()
        {
            Assert.IsTrue(gc.LoadLevel(1)); yield return null;
            gc.Stats.BlockedTaps = 41; gc.Stats.MaxBank = 3;
            yield return Frames(3);
            Assert.AreEqual("9+/" + gc.StarMaxBlocked, gc.UI.Stars.Count(2));
            Assert.AreEqual("3/" + gc.StarMaxBank, gc.UI.Stars.Count(1));
            Assert.IsTrue(gc.UI.Stars.LabelsFit);
        }

        // Toast thành tựu không đè thanh HUD / ruy băng khi bảng Thắng đang hiện: trượt từ đáy lên.
        [UnityTest]
        public IEnumerator Toast_WhileWinPanelVisible_SlidesFromBottom()
        {
            Assert.IsTrue(gc.LoadLevel(Row(92, 7, "Red", "Red", "Red"))); yield return null;
            yield return TapAll(3);
            yield return WaitUntil(() => gc.UI.IsWinVisible, 6f, "Bảng thắng");
            gc.UI.Reward.ClearAll();
            gc.UI.Reward.Toast(Achievements.All[0]);
            yield return WaitUntil(() => gc.UI.Reward.ToastVisible, 3f, "Toast");
            Assert.IsTrue(gc.UI.Reward.ToastFromBottom);
            gc.UI.Reward.ClearAll();
            gc.ShowLobby(); yield return null;
            Assert.IsTrue(gc.LoadLevel(1)); yield return null;
            gc.UI.Reward.Toast(Achievements.All[0]);
            yield return WaitUntil(() => gc.UI.Reward.ToastVisible, 3f, "Toast khi đang chơi");
            Assert.IsFalse(gc.UI.Reward.ToastFromBottom, "Đang chơi toast vẫn ở thanh HUD phía trên");
        }

        [UnityTest]
        public IEnumerator Stars_FollowFormula_EachStarOneCriterion()
        {
            // 3 sao: bãi đông nhất 5 (tính cả xe thứ 3 vừa vào) <= 5, không chạm bị chặn lần nào
            Assert.IsTrue(gc.LoadLevel(Row(91, 7, "Red", "Red", "Blue", "Green", "Red", "Blue", "Green", "Blue", "Green")));
            yield return null;
            yield return TapAll(9);
            Assert.AreEqual(5, gc.Stats.MaxBank);
            Assert.AreEqual(3, gc.LastStars);
            yield return WaitIdle();
            yield return WaitUntil(() => gc.UI.IsWinVisible, 4f, "Bảng thắng 3 sao");
            Assert.AreEqual(3, gc.UI.WinStarsEarned);
            yield return WaitUntil(() => gc.UI.WinStarsLit == 3, 3f, "3 sao sáng");

            // 2 sao: bãi đông nhất 6 > 5 (trượt tiêu chí bãi), không va chạm (đạt tiêu chí va chạm)
            Assert.IsTrue(gc.LoadLevel(Row(93, 7, "Red", "Blue", "Green", "Yellow", "Red", "Red", "Blue", "Blue", "Green", "Green", "Yellow", "Yellow")));
            yield return null;
            yield return TapAll(12);
            Assert.AreEqual(GameStatus.Won, gc.State.Status);
            Assert.AreEqual(6, gc.Stats.MaxBank);
            Assert.AreEqual(0, gc.Stats.BlockedTaps);
            Assert.AreEqual(2, gc.LastStars);
            yield return WaitIdle();
            yield return WaitUntil(() => gc.UI.IsWinVisible, 4f, "Bảng thắng 2 sao");
            Assert.AreEqual(2, gc.UI.WinStarsEarned);
            yield return WaitUntil(() => gc.UI.WinStarsLit == 2, 3f, "2 sao sáng");

            // 1 sao: bãi đông nhất 9 > 5 và 3 lần chạm xe bị chặn > 2 (màn 1 không hướng dẫn, ghi đè ngưỡng bãi = 2)
            yield return StartLevel1Free();
            var copy = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(gc.CurrentLevel));
            copy.starMaxBank = 2;
            Assert.IsTrue(gc.LoadLevel(copy));
            yield return null;
            for (int i = 0; i < 3; i++) { Assert.AreEqual(TapOutcome.Blocked, gc.TapCar(3).Outcome); yield return WaitIdle(); }
            yield return PlayLevel1Script();   // thêm 1 lần chạm bị chặn nữa, bãi đông nhất 3 > 2
            Assert.AreEqual(GameStatus.Won, gc.State.Status);
            Assert.AreEqual(1, gc.LastStars);
            yield return WaitIdle();
            yield return WaitUntil(() => gc.UI.IsWinVisible, 4f, "Bảng thắng 1 sao");
            Assert.AreEqual(1, gc.UI.WinStarsEarned);
            Assert.AreEqual(0, Progress.Stars(0), "Màn ngoài danh sách không ghi sao");
        }

        [UnityTest]
        public IEnumerator Lobby_ShowsStarsOnLevelButton_AndAchievementsPanelWithCount()
        {
            yield return StartLevel1();
            yield return PlayLevel1Script();
            yield return WaitIdle();
            yield return WaitUntil(() => gc.UI.IsWinVisible, 4f, "Bảng thắng");
            gc.ShowLobby();
            yield return null;
            Assert.AreEqual(3, gc.UI.LevelButtonStars(0), "Nút màn 1 phải hiện 3 sao");
            Assert.AreEqual(0, gc.UI.LevelButtonStars(1));
            int got = Achievements.UnlockedCount;
            Assert.GreaterOrEqual(got, 4);
            Assert.AreEqual($"Thành tựu {got}/8", gc.UI.AchievementsButtonString);
            gc.UI.ShowAchievements();
            yield return null;
            Assert.IsTrue(gc.UI.IsAchievementsVisible);
            Assert.AreEqual(8, gc.UI.AchievementRowCount);
            Assert.AreEqual($"{got}/8", gc.UI.AchievementsCountString);
            Progress.Reset();                 // không còn nút "Xoá tiến trình"; Progress.Reset chỉ để dọn dữ liệu
            gc.ShowLobby();
            yield return null;
            Assert.AreEqual(0, Achievements.UnlockedCount, "Progress.Reset phải xoá cả thành tựu");
            Assert.AreEqual(0, Progress.Stars(0));
            Assert.AreEqual("Thành tựu 0/8", gc.UI.AchievementsButtonString);
        }

        [UnityTest]
        public IEnumerator Restart_MidwayLeavesNoPraiseConfettiOrFinger_ButGuideComesBack()
        {
            yield return StartLevel1();
            Assert.IsNotNull(gc.TapCar(0));
            Assert.AreEqual(1, gc.UI.Reward.ActivePops, "Bước 1 xong => chữ khen");
            gc.UI.Reward.Confetti();
            Assert.Greater(gc.UI.Reward.ActivePieces, 0);
            gc.Restart();
            yield return null; yield return null;
            Assert.AreEqual(0, gc.UI.Reward.ActivePops);
            Assert.AreEqual(0, gc.UI.Reward.ActivePieces);
            Assert.AreEqual(0, gc.TutorialStepIndex);
            Assert.IsTrue(gc.UI.Guide.Visible, "Restart màn hướng dẫn: ngón tay chỉ lại bước 1");
            Assert.AreEqual(6, gc.OnBoardViewCount);
            // về sảnh thì ngón tay biến mất
            gc.ShowLobby();
            yield return null;
            Assert.IsFalse(gc.UI.Guide.Visible);
            Assert.IsFalse(gc.UI.Guide.FingerVisible);
        }

        [UnityTest]
        public IEnumerator Hud_Level5Title_FitsOneLine()
        {
            Assert.IsTrue(gc.LoadLevel(4));
            yield return null; yield return null;
            Assert.AreEqual("Giờ cao điểm", gc.UI.TitleText.text);
            StringAssert.Contains("5", gc.UI.LevelBadgeString, "Huy hiệu phải ghi số màn");
            Assert.AreEqual(1, gc.UI.TitleLineCount, "Tên màn phải vừa 1 dòng, cỡ chữ " + gc.UI.TitleFontSize);
            Assert.IsTrue(gc.UI.TitleFits, "Chữ tên màn không được tràn ô, cỡ chữ " + gc.UI.TitleFontSize);
        }

        // ===================== Hình minh hoạ hướng dẫn + đồng hồ bãi =====================

        IEnumerator Frames(int n = 3) { for (int i = 0; i < n; i++) yield return null; }

        [UnityTest]
        public IEnumerator Hints_FollowCurrentStep_AndDisappearWhenStepHasNone()
        {
            yield return StartLevel1();
            yield return Frames();
            // bước 1: path (xe 0 đi tới mép lưới), hộp có hình path
            Assert.AreEqual("path", gc.UI.Hints.Kind);
            Assert.Greater(gc.UI.Hints.ChevronCount, 0);
            Assert.IsFalse(gc.UI.Hints.CrossVisible);
            Assert.AreEqual("path", gc.UI.Picto.Kind);
            Assert.IsTrue(gc.UI.PictoVisible);
            // bước 2: blocked (xe 3 sát xe 1: X đỏ tại xe chặn)
            Assert.IsNotNull(gc.TapCar(0));
            Assert.AreEqual("", gc.UI.Hints.Kind, "Qua bước: gợi ý cũ biến mất ngay");
            yield return WaitIdle(); yield return Frames();
            Assert.AreEqual("blocked", gc.UI.Hints.Kind);
            Assert.IsTrue(gc.UI.Hints.CrossVisible);
            Assert.AreEqual("blocked", gc.UI.Picto.Kind);
            Assert.IsNotNull(gc.TapCar(3)); yield return WaitIdle();
            Assert.IsNotNull(gc.TapCar(1)); yield return WaitIdle(); yield return Frames();
            // bước 4: match3 (không gợi ý trên bàn nào ngoài ngón tay, nhưng có hình), bước 5: bankFull
            Assert.AreEqual(3, gc.TutorialStepIndex);
            Assert.AreEqual("match3", gc.UI.Picto.Kind);
            Assert.IsNotNull(gc.TapCar(2)); yield return WaitIdle(); yield return Frames();
            // bước 5-6 là bảng lớn: hộp nhỏ + gợi ý trên bàn ẩn, hình bankFull nằm trong bảng
            Assert.AreEqual(4, gc.TutorialStepIndex);
            yield return WaitUntil(() => gc.UI.IsTutorialPanelVisible, 6f, "Bảng mở");
            Assert.AreEqual("bankFull", gc.UI.PanelPicto.Kind);
            Assert.IsFalse(gc.UI.IsTutorialVisible);
            Assert.AreEqual("", gc.UI.Hints.Kind, "bảng: không gợi ý trên bàn");
            Assert.AreEqual(0, gc.UI.Hints.ChevronCount);
            gc.CloseTutorialPanel(); yield return Frames();
            Assert.IsFalse(gc.UI.PictoVisible, "Hết hướng dẫn: ẩn khung hình");
            Assert.AreEqual("", gc.UI.Hints.Kind);
            // về sảnh: mọi gợi ý + đồng hồ biến mất
            gc.ShowLobby(); yield return Frames();
            Assert.AreEqual("", gc.UI.Hints.Kind);
            Assert.AreEqual(0, gc.UI.Hints.ChevronCount);
            Assert.IsFalse(gc.UI.Meter.Visible);
        }

        [UnityTest]
        public IEnumerator Level3_Hints_BlockedByBarrier_ThenBadgeCountsSetsLeft()
        {
            Assert.IsTrue(gc.LoadLevel(2));
            yield return Frames();
            Assert.AreEqual("blocked", gc.UI.Hints.Kind);
            Assert.IsTrue(gc.UI.Hints.CrossVisible, "X ở chỗ rào chặn");
            Assert.AreEqual("blocked", gc.UI.Picto.Kind);
            Assert.AreEqual(TapOutcome.Blocked, gc.TapCar(0).Outcome);
            yield return WaitIdle();
            yield return WaitUntil(() => gc.UI.IsTutorialPanelVisible, 6f, "Bảng rào");
            Assert.AreEqual("barrier", gc.UI.PanelPicto.Kind, "Hình rào nằm trong bảng lớn");
            Assert.AreEqual("", gc.UI.Hints.Kind, "Bảng mở: huy hiệu rào trên bàn ẩn");
            gc.CloseTutorialPanel();
            yield return Frames();
            Assert.AreEqual("barrier", gc.UI.Hints.Kind);
            Assert.IsTrue(gc.UI.Hints.BadgeVisible);
            Assert.AreEqual(1, gc.UI.Hints.BadgeNumber, "Rào cần 1 bộ nữa");
            Assert.IsFalse(gc.UI.Hints.CrossVisible);
            Assert.AreEqual("barrier", gc.UI.Picto.Kind);
            // đổi cỡ màn hình: huy hiệu vẫn nằm trên rào (không lệch khỏi toạ độ màn hình của rào)
            var barrierCanvas = gc.UI.ScreenToCanvas(gc.MainCamera.WorldToScreenPoint(gc.BarrierAt(new Vector2Int(2, 2)).transform.position));
            Assert.Less(Mathf.Abs(gc.UI.Hints.BadgePosition.x - barrierCanvas.x), 5f, "Huy hiệu ngay trên rào");
            Assert.Greater(gc.UI.Hints.BadgePosition.y, barrierCanvas.y, "Huy hiệu nằm phía trên rào");
            // huy hiệu (+ mũi nhọn) không đè lên xe nào đang trên bàn, cũng không đè hộp hướng dẫn nhỏ
            var br = gc.UI.Hints.BadgeRect; br.yMin -= TutorialHints.BadgeTail;
            foreach (var cv in Object.FindObjectsByType<CarView>(FindObjectsSortMode.None))
            {
                if (!cv.OnBoard) continue;
                Vector2 lo = new Vector2(float.MaxValue, float.MaxValue), hi = new Vector2(float.MinValue, float.MinValue);
                foreach (var rd in cv.GetComponentsInChildren<Renderer>())
                {
                    var e = rd.bounds.extents; var c0 = rd.bounds.center;
                    for (int k = 0; k < 8; k++)
                    {
                        var q = gc.UI.ScreenToCanvas(gc.MainCamera.WorldToScreenPoint(c0 + new Vector3((k & 1) == 0 ? -e.x : e.x, (k & 2) == 0 ? -e.y : e.y, (k & 4) == 0 ? -e.z : e.z)));
                        lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q);
                    }
                }
                Assert.IsFalse(br.Overlaps(Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y)), "Huy hiệu không được đè xe " + cv.name);
            }
            var canvasRt = (RectTransform)gc.UI.transform;
            Assert.LessOrEqual(br.yMax, canvasRt.rect.height * 0.5f - gc.UI.TutorialBoxBottomFromTop + 1f, "Huy hiệu dưới đáy hộp hướng dẫn");
            // mở rào bằng 3 xe xanh lá của hướng dẫn: huy hiệu biến mất
            foreach (int id in new[] { 9, 10, 6 })
            {
                var r = gc.TapCar(id);
                Assert.IsNotNull(r);
                if (r.OpenedBarriers.Count > 0) break;
                yield return null;
            }
            yield return WaitIdle(); yield return Frames();
            Assert.AreEqual("", gc.UI.Hints.Kind);
            Assert.IsFalse(gc.UI.Hints.BadgeVisible);
        }

        [UnityTest]
        public IEnumerator Tutorial_StepsWithoutHintKey_StillRun_WithoutPictoOrBoardHints()
        {
            yield return StartLevel1();
            var copy = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(gc.CurrentLevel));
            foreach (var st in copy.tutorialSteps) st.hint = null;   // như JSON cũ thiếu key hint
            Assert.IsTrue(gc.LoadLevel(copy));
            yield return Frames();
            Assert.IsTrue(gc.UI.IsTutorialVisible);
            Assert.IsTrue(gc.UI.Guide.Visible, "Ngón tay vẫn chỉ");
            Assert.AreEqual("", gc.UI.Picto.Kind);
            Assert.IsFalse(gc.UI.PictoVisible);
            Assert.AreEqual("", gc.UI.Hints.Kind);
            Assert.IsNotNull(gc.TapCar(0));
            Assert.AreEqual(1, gc.TutorialStepIndex);
            yield return WaitIdle();
        }

        [UnityTest]
        public IEnumerator BankMeter_FollowsBank_OrangeAt2Left_RedAt1Left_AndDropsAfterMatch()
        {
            // 5 chỗ, 5 xe khác màu: chạm lần lượt, đồng hồ đếm 1..5
            Assert.IsTrue(gc.LoadLevel(Row(94, 5, "Red", "Blue", "Green", "Yellow", "Purple", "Red", "Blue", "Green", "Yellow", "Purple", "Red", "Blue", "Green", "Yellow", "Purple")));
            yield return Frames();
            var m = gc.UI.Meter;
            Assert.IsTrue(m.Visible);
            Assert.AreEqual(5, m.Total);
            Assert.AreEqual(0, m.Filled);
            Assert.AreEqual(BankMeter.StateNormal, m.State);
            Assert.IsNotNull(gc.TapCar(0)); yield return Frames(2);
            Assert.AreEqual(1, m.Filled);
            Assert.AreEqual(BankMeter.StateNormal, m.State);
            Assert.IsNotNull(gc.TapCar(1)); Assert.IsNotNull(gc.TapCar(2)); yield return Frames(2);
            Assert.AreEqual(3, m.Filled);
            Assert.AreEqual(BankMeter.StateWarn, m.State, "Còn 2 chỗ: cam");
            Assert.IsNotNull(gc.TapCar(3)); yield return Frames(2);
            Assert.AreEqual(4, m.Filled);
            Assert.AreEqual(BankMeter.StateDanger, m.State, "Còn 1 chỗ: đỏ");
            Assert.IsNotNull(gc.TapCar(4)); yield return Frames(2);
            Assert.AreEqual(5, m.Filled, "Bãi đầy");
            Assert.AreEqual(BankMeter.StateDanger, m.State);
            yield return WaitIdle();
        }

        [UnityTest]
        public IEnumerator BankMeter_DropsWhenSetIsCleared_AndDoesNotBlockTapping()
        {
            Assert.IsTrue(gc.LoadLevel(Row(95, 7, "Red", "Red", "Red", "Blue", "Blue", "Blue")));
            yield return Frames();
            var m = gc.UI.Meter;
            Assert.IsNotNull(gc.TapCar(3)); Assert.IsNotNull(gc.TapCar(0)); Assert.IsNotNull(gc.TapCar(1)); yield return Frames(2);
            Assert.AreEqual(3, m.Filled);
            Assert.IsNotNull(gc.TapCar(2)); yield return Frames(2);
            Assert.AreEqual(1, m.Filled, "Ghép 3 đỏ: còn 1 xe xanh trong bãi");
            // chấm không nhận chạm: không Graphic nào của đồng hồ bật raycastTarget
            foreach (var g in m.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) Assert.IsFalse(g.raycastTarget, g.name);
            foreach (var g in gc.UI.Hints.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) Assert.IsFalse(g.raycastTarget, g.name);
            yield return WaitIdle();
        }

        [UnityTest]
        public IEnumerator BankMeter_ShownOnEveryLevel_DotsFollowBankSlots()
        {
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(gc.LoadLevel(i));
                yield return Frames();
                Assert.IsTrue(gc.UI.Meter.Visible, "Màn " + (i + 1));
                Assert.AreEqual(gc.CurrentLevel.bankSize, gc.UI.Meter.Total);
                Assert.AreEqual(0, gc.UI.Meter.Filled);
                var first = gc.UI.Meter.DotPosition(0); var last = gc.UI.Meter.DotPosition(gc.UI.Meter.Total - 1);
                Assert.Greater(last.x - first.x, 200f, "Hàng chấm trải dọc bãi chờ");
            }
        }

        // ----- bảng tiêu chí sao (HUD góc trên phải) -----

        [UnityTest]
        public IEnumerator StarPanel_ShowsCriteriaAndLiveCounts_FailsAfterThirdBlockedTap()
        {
            Assert.IsFalse(gc.UI.Stars.Visible, "Sảnh: không có bảng tiêu chí");
            yield return StartLevel1Free();
            yield return Frames();
            var sp = gc.UI.Stars;
            Assert.IsTrue(sp.Visible);
            Assert.AreEqual(UiText.StarGoalWin, sp.Label(0));
            Assert.AreEqual("Bãi chờ tối đa 5 xe", sp.Label(1));
            Assert.AreEqual("Va chạm tối đa 2 lần", sp.Label(2));
            Assert.AreEqual("0/5", sp.Count(1)); Assert.AreEqual("0/2", sp.Count(2));
            Assert.IsFalse(sp.BankFailed); Assert.IsFalse(sp.BlockedFailed);
            Assert.IsTrue(sp.LabelsFit, "Chữ phải vừa dòng");
            foreach (var g in sp.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) Assert.IsFalse(g.raycastTarget, g.name);
            Assert.IsNotNull(gc.TapCar(0)); yield return Frames(2);
            Assert.AreEqual("1/5", sp.Count(1), "Bãi chờ đếm trực tiếp");
            for (int i = 1; i <= 3; i++)
            {
                Assert.AreEqual(TapOutcome.Blocked, gc.TapCar(3).Outcome);
                yield return WaitIdle();
                Assert.AreEqual(i + "/2", sp.Count(2));
                Assert.AreEqual(i > 2, sp.BlockedFailed, "Trượt tiêu chí va chạm đúng lúc chạm lần thứ 3");
            }
            Assert.IsTrue(sp.CrossVisible(2)); Assert.IsFalse(sp.CrossVisible(1));
            yield return WaitUntil(() => sp.RowAlpha(2) < 0.9f, 2f, "Dòng trượt mờ đi");
            Assert.AreEqual(1f, sp.RowAlpha(1), 0.01f);
            Assert.IsFalse(sp.BankFailed);
            gc.Restart(); yield return Frames(2);
            Assert.AreEqual("0/2", sp.Count(2), "Chơi lại: đếm về 0");
            Assert.IsFalse(sp.BlockedFailed); Assert.IsFalse(sp.CrossVisible(2));
            gc.ShowLobby(); yield return Frames(2);
            Assert.IsFalse(sp.Visible, "Về sảnh: ẩn bảng");
        }

        [UnityTest]
        public IEnumerator StarPanel_ScriptedBlockedTap_InTutorial_NotCounted_ButOtherBlockedTapsAre()
        {
            // màn 1: bước 2 bắt chạm xe 3 (bị chặn) -> không tính
            yield return StartLevel1();
            Assert.IsNotNull(gc.TapCar(0)); yield return WaitIdle();
            Assert.AreEqual(TapOutcome.Blocked, gc.TapCar(3).Outcome); yield return WaitIdle();
            Assert.AreEqual(0, gc.Stats.BlockedTaps);
            yield return Frames();
            Assert.AreEqual("0/2", gc.UI.Stars.Count(2));
            Assert.AreEqual(2, gc.TutorialStepIndex, "Đã qua bước chặn");
            // màn 3: bước 1 bắt chạm xe 0 (bị rào chặn) -> không tính
            Assert.IsTrue(gc.LoadLevel(2)); yield return Frames(2);
            Assert.AreEqual(TapOutcome.Blocked, gc.TapCar(0).Outcome); yield return WaitIdle();
            Assert.AreEqual(0, gc.Stats.BlockedTaps);
            yield return Frames();
            Assert.AreEqual("0/2", gc.UI.Stars.Count(2));
            // chạm bị chặn NGOÀI hướng dẫn (màn không hướng dẫn) vẫn tính
            yield return StartLevel1Free();
            Assert.AreEqual(TapOutcome.Blocked, gc.TapCar(3).Outcome); yield return WaitIdle();
            Assert.AreEqual(1, gc.Stats.BlockedTaps);
            yield return Frames();
            Assert.AreEqual("1/2", gc.UI.Stars.Count(2));
        }

        [UnityTest]
        public IEnumerator StarThresholds_PerLevelOverride_FeedPanelAndWinStars()
        {
            yield return StartLevel1();
            Assert.AreEqual(gc.Config.starMaxBank, gc.StarMaxBank, "Không ghi đè: dùng GameConfig");
            Assert.AreEqual(gc.Config.starMaxBlocked, gc.StarMaxBlocked);
            var copy = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(gc.CurrentLevel));
            copy.isTutorial = false; copy.starMaxBank = 3; copy.starMaxBlocked = 0;   // 0 = không được va chạm lần nào
            Assert.IsTrue(gc.LoadLevel(copy));
            yield return Frames();
            Assert.AreEqual(3, gc.StarMaxBank); Assert.AreEqual(0, gc.StarMaxBlocked);
            Assert.AreEqual("Bãi chờ tối đa 3 xe", gc.UI.Stars.Label(1));
            Assert.AreEqual("Va chạm tối đa 0 lần", gc.UI.Stars.Label(2));
            for (int r = 0; r < 3; r++) Assert.AreEqual(Mathf.RoundToInt(28f * gc.UI.Stars.Scale), gc.UI.Stars.LabelSize(r), "Chữ không bị thu nhỏ khi còn vừa dòng (dòng " + r + ")");
            Assert.AreEqual("0/0", gc.UI.Stars.Count(2));
            yield return PlayLevel1Script();   // kịch bản có 1 lần chạm xe bị chặn, bãi đông nhất 3 xe (màn đã tắt hướng dẫn nên lần chạm đó tính là va chạm)
            yield return WaitUntil(() => gc.UI.IsWinVisible, 6f, "Bảng Thắng");
            Assert.AreEqual(1, gc.Stats.BlockedTaps);
            Assert.AreEqual(2, gc.LastStars, "Đạt bãi (3 <= 3), trượt va chạm (1 > 0) => 2 sao");
            Assert.IsTrue(gc.UI.Stars.BlockedFailed); Assert.IsFalse(gc.UI.Stars.BankFailed);
        }

        // ----- bố cục bảng sao + hộp hướng dẫn nhỏ ở nhiều cỡ cửa sổ -----

        static readonly (int w, int h)[] LayoutSizes = { (1920, 1080), (1366, 768), (1280, 800), (1024, 768), (1440, 900), (812, 375), (375, 812), (1080, 1920) };

        RenderTexture ResizeTo(int w, int h)
        {
            var rt = new RenderTexture(w, h, 24);
            gc.MainCamera.targetTexture = rt; gc.UiCamera.targetTexture = rt;
            return rt;
        }

        void ReleaseSize(RenderTexture rt)
        {
            gc.MainCamera.targetTexture = null; gc.UiCamera.targetTexture = null;
            rt.Release(); Object.Destroy(rt);
        }

        [UnityTest]
        public IEnumerator StarPanel_NeverOverlapsHudOrTutorialBox_AndStaysInCanvas_AtAllWindowSizes()
        {
            foreach (bool tutorial in new[] { true, false })
            {
                if (tutorial) yield return StartLevel1(); else { Assert.IsTrue(gc.LoadLevel(1)); yield return Frames(); }
                foreach (var (w, h) in LayoutSizes)
                {
                    var rt = ResizeTo(w, h);
                    yield return Frames(); yield return Frames();
                    var ui = gc.UI; var canvas = (RectTransform)ui.transform;
                    string who = $"{w}x{h} {(tutorial ? "màn 1" : "màn 2")}: ";
                    Assert.IsTrue(ui.Stars.Visible, who + "bảng sao hiện");
                    var sp = ui.RectInCanvas(ui.Stars.Rect); var bar = ui.BarRect;
                    Assert.IsFalse(sp.Overlaps(bar), who + "bảng sao đè thanh HUD " + sp + " / " + bar);
                    if (tutorial) { Assert.IsTrue(ui.IsTutorialVisible); var box = ui.RectInCanvas(ui.TutorialBoxRt); Assert.IsFalse(sp.Overlaps(box), who + "bảng sao đè hộp hướng dẫn " + sp + " / " + box); }
                    float hw = canvas.rect.width * 0.5f;
                    Assert.GreaterOrEqual(sp.xMin, -hw - 0.5f, who + "trong Canvas (trái)"); Assert.LessOrEqual(sp.xMax, hw + 0.5f, who + "trong Canvas (phải)");
                    Assert.GreaterOrEqual(sp.yMin, -0.5f, who + "trong Canvas (trên)"); Assert.LessOrEqual(sp.yMax, canvas.rect.height + 0.5f, who + "trong Canvas (dưới)");
                    Assert.IsTrue(ui.Stars.LabelsFit, who + "chữ vừa dòng");
                    bool portrait = canvas.rect.height > canvas.rect.width;
                    if (portrait) // màn dọc: dính ngay dưới phần tử phía trên, mép phải trùng
                    {
                        var above = tutorial ? ui.RectInCanvas(ui.TutorialBoxRt) : bar;
                        Assert.AreEqual(above.yMax, sp.yMin, 12.5f, who + "dính dưới hộp/HUD"); Assert.GreaterOrEqual(sp.yMin, above.yMax - 0.5f);
                        Assert.AreEqual(Mathf.Min(above.xMax, hw - 12f), sp.xMax, 1f, who + "mép phải trùng (kẹp trong Canvas khi thanh HUD rộng hơn Canvas hẹp)");
                    }
                    ReleaseSize(rt);
                }
            }
            yield return Frames();
        }

        // Hộp hướng dẫn nhỏ: dọc to thêm 10%; khung hình có lề trên = dưới = trái; hình trong khung cân giữa; chữ + chấm cân giữa vùng còn lại.
        [UnityTest]
        public IEnumerator TutorialBox_EvenFrames_CenteredPicto_AndTenPercentBiggerOnPortrait()
        {
            foreach (var (w, h) in new[] { (1080, 1920), (1920, 1080) })
            {
                gc.ShowLobby(); yield return Frames();
                var rt = ResizeTo(w, h);
                yield return StartLevel1(); yield return Frames(); yield return Frames();
                var ui = gc.UI; var canvas = (RectTransform)ui.transform;
                bool portrait = h > w;
                for (int step = 0; step < 4; step++)
                {
                    yield return new WaitForSecondsRealtime(0.6f);   // chữ trượt vào xong (tutorialTextSlideTime)
                    CheckTutorialBox(ui, canvas, portrait, $"{w}x{h} màn 1 bước {step + 1}");
                    if (step < 3) { var r = gc.TapCar(Level1Script[step]); Assert.IsNotNull(r); if (r.Outcome == TapOutcome.Blocked) yield return WaitIdle(); else yield return null; }
                }
                // màn 3: bước chặn bởi rào + bước "barrier" sau bảng
                Assert.IsTrue(gc.LoadLevel(2)); yield return Frames(3); yield return new WaitForSecondsRealtime(0.6f);
                CheckTutorialBox(ui, canvas, portrait, $"{w}x{h} màn 3 bước 1");
                Assert.AreEqual(TapOutcome.Blocked, gc.TapCar(0).Outcome);
                yield return WaitIdle();
                yield return WaitUntil(() => ui.IsTutorialPanelVisible, 6f, "Bảng màn 3");
                gc.CloseTutorialPanel(); yield return Frames(3); yield return new WaitForSecondsRealtime(0.6f);
                Assert.AreEqual("barrier", ui.Picto.Kind);
                CheckTutorialBox(ui, canvas, portrait, $"{w}x{h} màn 3 bước barrier");
                ReleaseSize(rt);
            }
            yield return Frames();
        }

        void CheckTutorialBox(GameUI ui, RectTransform canvas, bool portrait, string who)
        {
            Assert.IsTrue(ui.IsTutorialVisible, who);
            var box = ui.RectInCanvas(ui.TutorialBoxRt);
            Assert.AreEqual(portrait ? 920f * 1.1f : 920f, box.width, 1f, who + ": bề rộng hộp");
            Assert.AreEqual(portrait ? 150f * 1.1f : 150f, box.height, 1f, who + ": chiều cao hộp");
            Assert.AreEqual(portrait ? 62 : 56, ui.TutorialTextUi.fontSize, who + ": cỡ chữ");
            Assert.AreEqual(ui.TutorialBoxBottomFromTop, box.yMax, 1f, who + ": đáy hộp = TutorialBoxBottomFromTop");
            var frame = ui.RectInCanvas(ui.TutorialPictoFrame);
            float faceBottom = box.yMax - 8f;   // lip đáy 8px
            float top = frame.yMin - box.yMin, bottom = faceBottom - frame.yMax, left = frame.xMin - box.xMin;
            Assert.AreEqual(top, bottom, 2f, who + ": lề trên = lề dưới (hộp " + box + ", khung " + frame + ", content " + ((RectTransform)ui.TutorialTextUi.transform.parent).anchoredPosition + " " + ui.RectInCanvas((RectTransform)ui.TutorialTextUi.transform.parent) + " pf " + ui.TutorialPictoFrame.anchoredPosition + ui.TutorialPictoFrame.anchorMin + ui.TutorialPictoFrame.pivot + ui.TutorialPictoFrame.parent.name + ")");
            Assert.AreEqual(top, left, 2f, who + ": lề trên = lề trái");
            var pf = ui.Picto; Assert.IsTrue(ui.PictoVisible, who);
            var off = pf.ContentOffset * (pf.transform.lossyScale.x / canvas.lossyScale.x);
            Assert.LessOrEqual(Mathf.Abs(off.x), 4f, who + ": hình lệch tâm khung (x) " + off); Assert.LessOrEqual(Mathf.Abs(off.y), 4f, who + ": hình lệch tâm khung (y) " + off);
            var content = pf.MeasureContent(); var fr = ((RectTransform)pf.transform).rect;
            Assert.GreaterOrEqual(content.xMin, fr.xMin - 0.5f, who + ": hình trong khung"); Assert.LessOrEqual(content.xMax, fr.xMax + 0.5f, who);
            Assert.GreaterOrEqual(content.yMin, fr.yMin - 0.5f, who); Assert.LessOrEqual(content.yMax, fr.yMax + 0.5f, who);
            // chữ + chấm: cân giữa vùng bên phải khung (ngang) và giữa mặt thẻ (dọc)
            var text = ui.RectInCanvas(ui.TutorialTextUi.rectTransform); var dots = ui.RectInCanvas(ui.TutorialDotsRt);
            float regionMid = (frame.xMax + left + box.xMax - left) * 0.5f;
            Assert.AreEqual(regionMid, text.center.x, 2f, who + ": chữ cân giữa vùng còn lại"); Assert.AreEqual(regionMid, dots.center.x, 2f, who + ": chấm cân giữa vùng còn lại");
            float faceMid = (box.yMin + faceBottom) * 0.5f;
            Assert.AreEqual(faceMid, (text.yMin + dots.yMax) * 0.5f, 2f, who + ": khối chữ + chấm cân giữa dọc");
            Assert.GreaterOrEqual(dots.yMin, text.yMax - 0.5f, who + ": chấm dưới chữ");
            Assert.LessOrEqual(ui.TutorialTextUi.preferredWidth, text.width + 1f, who + ": chữ vừa vùng");
        }

        // Trang "Các nút trên thanh": đủ 5 dòng đúng chữ, nằm trọn trong ô hình của bảng lớn, cân giữa; ở nhiều cỡ cửa sổ.
        [UnityTest]
        public IEnumerator TutorialPanel_HudPage_FiveRows_InsideFrame_Centered()
        {
            yield return StartLevel1();
            yield return OpenLevel1Panel();
            gc.UI.PanelNextButton.onClick.Invoke(); yield return Frames();
            foreach (var (w, h) in new[] { (1080, 1920), (1920, 1080), (1280, 800), (1024, 768), (375, 812) })
            {
                var rt = ResizeTo(w, h);
                yield return Frames(); yield return Frames();
                var ui = gc.UI; var canvas = (RectTransform)ui.transform; var pp = ui.PanelPicto;
                string who = $"{w}x{h}: ";
                Assert.AreEqual("hud", pp.Kind, who);
                var labels = pp.GetComponentsInChildren<UnityEngine.UI.Text>(false);
                Assert.AreEqual(5, labels.Length, who + "5 dòng chú thích");
                for (int i = 0; i < 5; i++) Assert.AreEqual(UiText.HudHelp[i], labels[i].text, who + "dòng " + i);
                var bg = Bounds(canvas, ui.PanelPictoBg);
                var c = pp.MeasureContent();
                var lo = (Vector2)canvas.InverseTransformPoint(pp.transform.TransformPoint(c.min)); var hi = (Vector2)canvas.InverseTransformPoint(pp.transform.TransformPoint(c.max));
                var inCanvas = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
                Assert.GreaterOrEqual(inCanvas.xMin, bg.xMin, who + "nội dung trong ô hình (trái)"); Assert.LessOrEqual(inCanvas.xMax, bg.xMax, who + "(phải)");
                Assert.GreaterOrEqual(inCanvas.yMin, bg.yMin, who + "(dưới)"); Assert.LessOrEqual(inCanvas.yMax, bg.yMax, who + "(trên)");
                Assert.AreEqual(bg.center.x, inCanvas.center.x, 4f, who + "cân giữa ngang"); Assert.AreEqual(bg.center.y, inCanvas.center.y, 4f, who + "cân giữa dọc");
                foreach (var l in labels) Assert.LessOrEqual(l.preferredWidth, l.rectTransform.rect.width * 1.15f + 4f, who + "chữ không tràn dòng");
                ReleaseSize(rt);
            }
            yield return Frames();
        }

        // Ảnh cho đợt hướng dẫn/khen thưởng/thành tựu (dọc 1080x1920). Chạy bằng -testCategory Screenshots.
        [UnityTest, Category("Screenshots")]
        public IEnumerator CaptureRewardScreenshots()
        {
            string dir = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Không đặt CARMATCH_SHOTS_DIR");
            IEnumerator Shot(string name, float settle = 0.7f)
            {
                yield return new WaitForSecondsRealtime(settle);
                yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, name + ".png"), 1080, 1920, 0.6f);
            }

            // ----- màn 1: 6 bước -----
            yield return StartLevel1();
            yield return WaitIdle();
            yield return Shot("01_tut_step1");
            Assert.IsNotNull(gc.TapCar(0)); yield return WaitIdle();
            yield return Shot("02_tut_step2");
            Assert.IsNotNull(gc.TapCar(3)); yield return WaitIdle();
            yield return Shot("03_tut_step3");
            // chạm nhầm xe khoá: ngón tay nhún + hộp lắc (chụp ngay lúc đang lắc)
            Assert.IsNull(gc.TapCar(2));
            yield return new WaitForSecondsRealtime(0.1f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "03b_tut_locked_nudge.png"), 1080, 1920);
            Assert.IsNotNull(gc.TapCar(1)); yield return WaitIdle();
            yield return Shot("04_tut_step4");
            Assert.IsNotNull(gc.TapCar(2));
            yield return WaitUntil(() => gc.UI.Reward.ActivePops > 0, 6f, "Chữ khen");
            yield return new WaitForSecondsRealtime(0.22f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "10_praise_match_v2.png"), 1080, 1920);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "11_toast_achievement_v2.png"), 1080, 1920);
            yield return WaitIdle();
            yield return WaitUntil(() => gc.UI.IsTutorialPanelVisible, 6f, "Bảng");
            gc.CloseTutorialPanel();
            Assert.IsNotNull(gc.TapCar(4)); yield return WaitIdle();
            Assert.IsNotNull(gc.TapCar(5)); yield return null;
            Assert.IsNotNull(gc.TapCar(3));
            yield return WaitIdle();
            yield return WaitUntil(() => gc.UI.IsWinVisible, 4f, "Bảng Thắng");
            yield return WaitUntil(() => gc.UI.WinStarsLit == 3, 3f, "3 sao");
            yield return new WaitForSecondsRealtime(0.35f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "12_win_stars_confetti.png"), 1080, 1920);
            yield return new WaitForSecondsRealtime(3.5f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "12b_win_stars_after.png"), 1080, 1920);

            // ----- sảnh có sao, bảng thành tựu -----
            Progress.SetStars(1, 2);   // chỉ để ảnh có nhiều mức sao: giả lập màn 2 đã được 2 sao
            gc.UI.Reward.ClearAll();   // bỏ toast còn xếp hàng cho ảnh sảnh gọn
            gc.ShowLobby();
            yield return Shot("13_lobby_stars", 0.4f);
            gc.UI.ShowAchievements();
            yield return Shot("14_achievements", 0.4f);

            // ----- màn 3: chỉ lần lượt 3 xe xanh lá -----
            gc.ShowLobby();
            Assert.IsTrue(gc.LoadLevel(2));
            yield return WaitIdle();
            yield return Shot("15_level3_step1");
            Assert.IsNotNull(gc.TapCar(0)); yield return WaitIdle();
            yield return WaitUntil(() => gc.UI.IsTutorialPanelVisible, 6f, "Bảng");
            gc.CloseTutorialPanel();
            yield return Shot("16_level3_car_step");

            // ----- HUD màn 5, bảng thua -----
            Assert.IsTrue(gc.LoadLevel(4));
            yield return WaitIdle();
            yield return Shot("17_hud_level5", 0.4f);
            Assert.IsTrue(gc.LoadLevel(Row(93, 3, "Red", "Blue", "Green", "Red", "Blue", "Green", "Red", "Blue", "Green")));
            yield return null;
            foreach (int id in new[] { 0, 1, 2 }) { gc.TapCar(id); yield return null; }
            yield return WaitIdle();
            yield return WaitUntil(() => gc.UI.IsLoseVisible, 4f, "Bảng thua");
            yield return Shot("18_lose_hint", 0.3f);
        }

        // ----- Chơi lâu không rò tài nguyên (game từng lag dần: mesh gộp của static batching không bao giờ bị huỷ) -----

        static readonly string[] SoakNames = { "Mesh", "Material", "Texture2D", "Sprite", "GameObject", "AudioClip", "Fx.Alive" };

        static int[] SoakSnapshot() => new[]
        {
            Resources.FindObjectsOfTypeAll<Mesh>().Length, Resources.FindObjectsOfTypeAll<Material>().Length,
            Resources.FindObjectsOfTypeAll<Texture2D>().Length, Resources.FindObjectsOfTypeAll<Sprite>().Length,
            Resources.FindObjectsOfTypeAll<GameObject>().Length, Resources.FindObjectsOfTypeAll<AudioClip>().Length, Fx.Alive,
        };

        // Bộ nhớ (chỉ ghi log, không assert: GC không tất định): native (Unity) + managed.
        static string SoakMemory() =>
            $"nativeAlloc={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576f:F1}MB monoUsed={UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / 1048576f:F1}MB gcTotal={System.GC.GetTotalMemory(false) / 1048576f:F1}MB";

        // Đợi hiệu ứng (khói, pop chữ, hạt, toast) tắt hết + vài khung để Destroy chờ được xử lý.
        IEnumerator SoakSettle()
        {
            float t = 0;
            var rw = gc.UI.Reward;
            while ((Fx.Alive > 0 || rw.ActivePops > 0 || rw.ActivePieces > 0 || rw.ToastVisible || rw.ToastsPending > 0) && t < 8f)
            { t += Time.unscaledDeltaTime; yield return null; }
            yield return Frames(5);
        }

        // 1 vòng chơi: vào màn, chơi (thắng cả màn: nổ/PopBurst/RewardFx/toast), chơi lại + vài nước, về sảnh.
        IEnumerator SoakRound(int round)
        {
            int idx = round % 5;
            if (idx == 0)
            {
                Assert.IsTrue(gc.LoadLevel(0)); yield return null;
                yield return PlayLevel1Script(); yield return WaitIdle();
            }
            else
            {
                yield return PlaySolution(idx);
                Assert.IsTrue(gc.LoadLevel(idx)); yield return null;      // vào màn lại (như bấm lại từ sảnh)
                gc.Restart(); yield return null;                           // chơi lại
                yield return PassTutorialLock();
                var sol = LevelSolver.Solve(gc.State);
                for (int i = 0; i < 4 && i < sol.Count; i++) { SkipPanel(); gc.TapCar(sol[i]); yield return null; }
                yield return WaitIdle();
            }
            gc.ShowLobby(); yield return null;
            gc.UI.Settings.Open(); yield return null; gc.UI.Settings.MusicSlider.value = 0.2f + 0.1f * (round % 5); gc.UI.Settings.Close();   // bảng Cài đặt mở/đóng + kéo thanh trượt
            gc.UI.ShowAchievements(); yield return null; gc.UI.ShowAchievements(); yield return null;                                          // bảng Thành tựu dựng hàng mỗi lần mở
            gc.ShowLobby(); yield return null;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Soak_RepeatedPlay_NoResourceGrowth()
        {
            const int Warmup = 5, Rounds = 15;
            for (int r = 0; r < Warmup; r++) yield return SoakRound(r);   // 1 vòng đủ 5 màn: tạo hết thứ cache lười (sprite UI, mesh dùng chung...)
            yield return SoakSettle();
            var baseline = SoakSnapshot();
            var log = new System.Text.StringBuilder("[SOAK] " + string.Join(" | ", SoakNames) + "\n[SOAK] baseline: " + string.Join(" | ", baseline) + " | " + SoakMemory());
            for (int r = 0; r < Rounds; r++)
            {
                yield return SoakRound(Warmup + r);
                yield return SoakSettle();
                log.Append("\n[SOAK] after round " + (r + 1) + ": " + string.Join(" | ", SoakSnapshot()) + " | " + SoakMemory());
            }
            var end = SoakSnapshot();
            Debug.Log(log.ToString());
            for (int i = 0; i < end.Length; i++)
                Assert.LessOrEqual(end[i] - baseline[i], 0, $"{SoakNames[i]} tăng {baseline[i]} -> {end[i]} sau {Rounds} vòng chơi (rò tài nguyên)\n{log}");
            Assert.AreEqual(0, Fx.Alive, "Còn hạt FX sống sau khi yên");
        }

        // ----- Cấp phát GC mỗi khung khi chơi bình thường (đường nóng không được sinh rác: điện thoại/WebGL giật + phình bộ nhớ) -----

        // Đếm byte cấp phát qua heap Mono: mỗi khung cộng phần heap TĂNG so với khung trước (khung có GC thu hồi làm heap giảm thì bỏ qua khung đó).
        // GC.GetAllocatedBytesForCurrentThread không chạy trên runtime của Unity, GarbageCollector.GCMode không đặt được trong Editor.
        // Thêm Recorder "GC.Alloc" (đếm số lần cấp phát của khung trước, chính xác, không bị làm tròn theo khối 32 KB của heap): dùng để kiểm ngưỡng.
        long allocPrev, allocAcc, allocCount;
        UnityEngine.Profiling.Recorder allocRec;
        void AllocReset() { allocRec ??= UnityEngine.Profiling.Recorder.Get("GC.Alloc"); allocRec.enabled = true; allocAcc = 0; allocCount = 0; allocPrev = System.GC.GetTotalMemory(false); }
        void AllocSample() { long n = System.GC.GetTotalMemory(false); if (n > allocPrev) allocAcc += n - allocPrev; allocPrev = n; allocCount += allocRec.sampleBlockCount; }

        // Trung bình byte cấp phát mỗi khung trong n khung liên tiếp.
        IEnumerator MeasureAlloc(int frames, System.Action<float, float> result)
        {
            yield return null;
            AllocReset();
            for (int i = 0; i < frames; i++) { yield return null; AllocSample(); }
            result(allocAcc / (float)frames, allocCount / (float)frames);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator FrameGcAlloc_WhilePlaying_IsSmall() { yield return FrameGcAllocBody(); }

        IEnumerator FrameGcAllocBody()
        {
            float idleB = 0, idleN = 0, hintB = 0, hintN = 0, uiB = 0, uiN = 0;
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null) es.enabled = false;   // Input module của Unity UI tự sinh rác mỗi khung (không phải code game): tắt để đo đúng phần của mình
            const int Window = 400;

            // 0) nền của chính khung đo (vòng lặp test + Recorder tự cấp phát vài lần mỗi khung): đo khi GameController tắt rồi trừ đi
            float floorB = 0, floorN = 0;
            gc.enabled = false; yield return new WaitForSecondsRealtime(0.3f);
            yield return MeasureAlloc(Window, (b, n) => { floorB = b; floorN = n; });
            gc.enabled = true;

            // 1) màn 2 (không hướng dẫn), bàn yên
            Assert.IsTrue(gc.LoadLevel(1)); yield return WaitIdle(); yield return new WaitForSecondsRealtime(0.6f);   // đợi hoạt ảnh vào màn (pop-in 0.22s theo giờ thật) xong rồi mới đo trạng thái ổn định
            yield return MeasureAlloc(Window, (b, n) => { idleB = b; idleN = n; });

            // 2) màn 1 hướng dẫn: ngón tay + gợi ý đường đi chạy mỗi khung
            Assert.IsTrue(gc.LoadLevel(0)); yield return new WaitForSecondsRealtime(0.6f);
            Assert.IsNotNull(gc.Tutorial.Current);
            yield return MeasureAlloc(Window, (b, n) => { hintB = b; hintN = n; });

            // 3) xe chạy / vào bãi / nổ / hạt FX: chạm lần lượt, đo suốt lúc xe còn chuyển động
            Assert.IsTrue(gc.LoadLevel(2)); yield return Frames(10);
            yield return PassTutorialLock();
            var sol = LevelSolver.Solve(gc.State);
            Assert.IsNotNull(sol);
            int frames = 0; AllocReset();
            for (int i = 0; i < 6 && i < sol.Count; i++)
            {
                SkipPanel(); gc.TapCar(sol[i]);
                yield return null; allocPrev = System.GC.GetTotalMemory(false);   // bỏ khung chạm (tạo TapResult/MatchGroup một lần)
                for (int f = 0; f < 600 && !gc.IsIdle; f++) { yield return null; AllocSample(); frames++; }
            }
            float driveB = allocAcc / (float)Mathf.Max(1, frames), driveN = allocCount / (float)Mathf.Max(1, frames);

            // 4) bảng Cài đặt đang mở (UI hoạt ảnh xong)
            gc.ShowLobby(); yield return Frames(5);
            gc.UI.Settings.Open(); yield return new WaitForSecondsRealtime(0.6f);
            yield return MeasureAlloc(Window, (b, n) => { uiB = b; uiN = n; });
            gc.UI.Settings.Close();
            if (es != null) es.enabled = true;

            idleN -= floorN; hintN -= floorN; driveN -= floorN; uiN -= floorN;
            Debug.Log($"[ALLOC] số lần cấp phát GC mỗi khung của game (đã trừ nền {floorN:F2}): bàn yên={idleN:F2}; hướng dẫn={hintN:F2}; xe chạy ({frames} khung)={driveN:F2}; bảng cài đặt={uiN:F2}. Byte/khung thô (làm tròn khối 32 KB): nền={floorB:F0} yên={idleB:F0} hd={hintB:F0} chạy={driveB:F0} cài đặt={uiB:F0}");
            Assert.LessOrEqual(idleN, 0.3f, "Bàn yên không được cấp phát mỗi khung");
            Assert.LessOrEqual(hintN, 0.3f, "Hướng dẫn (ngón tay + gợi ý) không được cấp phát mỗi khung");
            Assert.LessOrEqual(driveN, 2f, "Xe chạy/nổ cấp phát quá nhiều mỗi khung");
            Assert.LessOrEqual(uiN, 0.3f, "Bảng Cài đặt đang mở không được cấp phát mỗi khung");
        }

        // Ảnh xe hơi (2 ô) + xe buýt (3 ô) đủ 4 hướng, đủ 4 màu x3. Chạy bằng -testCategory Screenshots.
        [UnityTest, Category("Screenshots")]
        public IEnumerator CaptureBusScreenshot()
        {
            string dir = System.Environment.GetEnvironmentVariable("CARMATCH_SHOTS_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Không đặt CARMATCH_SHOTS_DIR");
            yield return StartLevel1();
            CarData C(int x, int y, string d, int len, string col) => new CarData { x = x, y = y, dir = d, length = len, color = col };
            var level = new LevelData
            {
                id = 97, name = "Xe buyt", width = 6, height = 8, bankSize = 7,
                cars = new[]
                {
                    C(0, 0, "Up", 3, "Red"), C(3, 7, "Left", 3, "Red"), C(5, 7, "Down", 3, "Red"),
                    C(3, 0, "Right", 3, "Blue"), C(2, 4, "Up", 3, "Blue"), C(4, 4, "Down", 3, "Blue"),
                    C(1, 1, "Right", 2, "Green"), C(0, 4, "Up", 2, "Green"), C(4, 6, "Left", 2, "Green"),
                    C(3, 2, "Up", 2, "Yellow"), C(1, 3, "Down", 2, "Yellow"), C(0, 6, "Right", 2, "Yellow"),
                }
            };
            Assert.IsTrue(gc.LoadLevel(level), "Màn xe buýt phải hợp lệ");
            yield return WaitIdle();
            yield return new WaitForSeconds(0.5f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "20_bus.png"), 1080, 1920);

            gc.TapCar(3); yield return WaitIdle();    // buýt xanh ra bãi
            gc.TapCar(1); yield return WaitIdle();    // buýt đỏ ra bãi
            gc.TapCar(6); yield return WaitIdle();    // xe hơi xanh lá ra bãi
            yield return new WaitForSeconds(0.3f);
            yield return ScreenshotUtil.Capture(gc, Path.Combine(dir, "21_bus_bank.png"), 1080, 1920);
        }
    }
}
