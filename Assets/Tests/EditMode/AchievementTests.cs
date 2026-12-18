using System.Linq;
using CarMatch.Core;
using CarMatch.Game;
using NUnit.Framework;
using UnityEngine;

namespace CarMatch.Tests
{
    // Thành tựu, thống kê sao/combo và kịch bản hướng dẫn (logic thuần, không cần scene).
    public class AchievementTests
    {
        [SetUp] public void Clean() => Achievements.Reset();
        [TearDown] public void CleanAfter() => Achievements.Reset();

        static TapResult Exit(int bankAfter, int matched = 0)
        {
            var r = new TapResult { Outcome = TapOutcome.Exited, BankOrderAfter = new int[bankAfter] };
            for (int i = 0; i < matched; i++) r.Matched.Add(null);
            return r;
        }
        static TapResult Blocked() => new TapResult { Outcome = TapOutcome.Blocked };

        [Test]
        public void HasEightAchievements() => Assert.AreEqual(8, Achievements.All.Length);

        [Test]
        public void FirstMatch_UnlocksOnce_NotTwice()
        {
            var s = new RunStats();
            s.Record(Exit(3, 3), 3);
            CollectionAssert.AreEqual(new[] { Achievements.FirstMatch }, Achievements.OnMatch(s, false));
            Assert.IsTrue(Achievements.IsUnlocked(Achievements.FirstMatch));
            Assert.AreEqual(1, Achievements.UnlockedCount);
            Assert.IsEmpty(Achievements.OnMatch(s, false), "Không mở lại lần 2");
        }

        [Test]
        public void Combo_TwoMatchesWithinThreeTaps_Unlocks_ButNotWhenFarApart()
        {
            var far = new RunStats();
            far.Record(Exit(3, 3), 3); far.Record(Exit(1), 3); far.Record(Exit(2), 3); far.Record(Exit(3, 3), 3);   // ghép ở lượt 1 và 4: quá xa
            Assert.AreEqual(1, far.Combo);
            Assert.IsFalse(Achievements.OnMatch(far, false).Contains(Achievements.Combo));

            var near = new RunStats();
            near.Record(Exit(3, 3), 3); near.Record(Exit(1), 3); near.Record(Exit(3, 3), 3);   // lượt 1 và 3: trong 3 lượt
            Assert.AreEqual(2, near.Combo);
            Assert.IsTrue(Achievements.OnMatch(near, false).Contains(Achievements.Combo));
        }

        [Test]
        public void Barrier_UnlocksOnlyWhenBarrierOpened()
        {
            var s = new RunStats(); s.Record(Exit(2, 3), 3);
            Assert.IsFalse(Achievements.OnMatch(s, false).Contains(Achievements.BarrierBreaker));
            Assert.IsTrue(Achievements.OnMatch(s, true).Contains(Achievements.BarrierBreaker));
        }

        [Test]
        public void Win_Careful_Tidy_ThreeStars_Student_ClearAll_Conditions()
        {
            var clean = new RunStats(); clean.Record(Exit(0, 3), 3);   // đỉnh bãi = 3 xe
            var got = Achievements.OnWin(3, clean, true, true);
            CollectionAssert.AreEquivalent(new[] { Achievements.Student, Achievements.Careful, Achievements.Tidy, Achievements.ThreeStars, Achievements.ClearAll }, got);
            Assert.IsEmpty(Achievements.OnWin(3, clean, true, true), "Không mở lại lần 2");

            Achievements.Reset();
            var messy = new RunStats(); messy.Record(Blocked(), 3); messy.Record(Exit(6, 3), 3);
            got = Achievements.OnWin(2, messy, false, false);
            Assert.IsEmpty(got, "Chạm xe bị chặn + bãi đông + 2 sao + không phải màn cuối + không hướng dẫn: không mở gì");
        }

        [Test]
        public void Win_ClearAll_OnlyOnFinalLevel()
        {
            var s = new RunStats(); s.Record(Exit(0, 3), 3);
            Assert.IsFalse(Achievements.OnWin(3, s, false, false).Contains(Achievements.ClearAll), "Không phải màn cuối thì không Phá đảo");
            Assert.IsTrue(Achievements.OnWin(3, s, false, true).Contains(Achievements.ClearAll));
        }

        [Test]
        public void Reset_ClearsEverything()
        {
            var s = new RunStats(); s.Record(Exit(3, 3), 3);
            Achievements.OnMatch(s, true);
            Assert.Greater(Achievements.UnlockedCount, 0);
            Achievements.Reset();
            Assert.AreEqual(0, Achievements.UnlockedCount);
            foreach (var id in Achievements.All) Assert.IsFalse(Achievements.IsUnlocked(id));
        }

        [Test]
        public void StarFormula_EachStarOneCriterion()
        {
            // sao 1 = thắng; sao 2 = bãi đông nhất <= 5; sao 3 = chạm bị chặn <= 2; số sao = 1 + số tiêu chí đạt
            RunStats S(int maxBank, int blocked) => new RunStats { MaxBank = maxBank, BlockedTaps = blocked };
            Assert.AreEqual(3, S(5, 2).Stars(5, 2));
            Assert.AreEqual(2, S(6, 0).Stars(5, 2));   // trượt bãi, không va chạm: vẫn được sao 3 (tiêu chí 3 độc lập) nên là 2 sao
            Assert.AreEqual(2, S(5, 3).Stars(5, 2));   // đạt bãi, va chạm nhiều: 2 sao
            Assert.AreEqual(1, S(6, 3).Stars(5, 2));
            Assert.AreEqual(3, S(1, 0).Stars(5, 2));
            Assert.IsTrue(S(5, 0).BankOk(5)); Assert.IsFalse(S(6, 0).BankOk(5));
            Assert.IsTrue(S(0, 2).BlockedOk(2)); Assert.IsFalse(S(0, 3).BlockedOk(2));
            Assert.AreEqual(3, S(2, 0).Stars(2, 0)); Assert.AreEqual(2, S(2, 1).Stars(2, 0));   // ngưỡng 0: không được va chạm lần nào
        }

        [Test]
        public void RunStats_MaxBankCountsThirdCarBeforeMatch()
        {
            var s = new RunStats();
            s.Record(Exit(1), 3); s.Record(Exit(2), 3); s.Record(Exit(0, 3), 3);   // bãi 2 xe + xe thứ 3 vào rồi xoá: đỉnh = 3
            Assert.AreEqual(3, s.MaxBank);
            Assert.AreEqual(3, s.Taps);
        }

        // ----- validator hướng dẫn -----

        static LevelData Tut(TutorialStep step)
        {
            var l = LevelLoader.Parse(Resources.Load<TextAsset>("Levels/level_01").text);
            l.tutorialSteps = new[] { step };
            return l;
        }

        [Test]
        public void Validator_CatchesBadPointAt()
        {
            var errs = LevelValidator.Validate(Tut(new TutorialStep { text = "x", highlightCar = -1, advanceOn = "none", pointAt = "banana" }));
            Assert.IsTrue(errs.Any(e => e.Contains("pointAt")), string.Join("; ", errs));
        }

        [Test]
        public void Validator_CatchesPointAtCarWithoutCar_AndLockWithoutCar_AndBarrierWithoutBarrier()
        {
            Assert.IsTrue(LevelValidator.Validate(Tut(new TutorialStep { text = "x", highlightCar = -1, advanceOn = "none", pointAt = "car" })).Any(e => e.Contains("pointAt car")));
            Assert.IsTrue(LevelValidator.Validate(Tut(new TutorialStep { text = "x", highlightCar = -1, advanceOn = "none", pointAt = "none", lockToHighlight = true })).Any(e => e.Contains("lockToHighlight")));
            Assert.IsTrue(LevelValidator.Validate(Tut(new TutorialStep { text = "x", highlightCar = -1, advanceOn = "none", pointAt = "barrier", barrierX = 1, barrierY = 1 })).Any(e => e.Contains("không có rào")));
        }

        [Test]
        public void Validator_AcceptsOldStepWithoutNewKeys()
        {
            // JSON cũ: chỉ text/highlightCar/advanceOn -> pointAt null được hiểu là "car" (vì highlightCar >= 0)
            var l = LevelLoader.Parse("{\"width\":3,\"height\":1,\"isTutorial\":true,\"tutorialSteps\":[{\"text\":\"a\",\"highlightCar\":0,\"advanceOn\":\"exit\"}],\"cars\":[{\"x\":0,\"y\":0,\"dir\":\"Up\",\"length\":1,\"color\":\"Red\"},{\"x\":1,\"y\":0,\"dir\":\"Up\",\"length\":1,\"color\":\"Red\"},{\"x\":2,\"y\":0,\"dir\":\"Up\",\"length\":1,\"color\":\"Red\"}]}");
            Assert.IsEmpty(LevelValidator.Validate(l));
            Assert.AreEqual("car", l.tutorialSteps[0].PointTarget);
            Assert.IsFalse(l.tutorialSteps[0].lockToHighlight);
        }

        // ----- kịch bản level 1 và level 3 đi được -----

        static LevelData Load(string name) => LevelLoader.Parse(Resources.Load<TextAsset>("Levels/" + name).text);

        [Test]
        public void Level01_TutorialScript_IsPlayableAndEndsInWin()
        {
            var level = Load("level_01");
            Assert.IsEmpty(LevelValidator.Validate(level));
            var g = new GameState(level);
            var steps = level.tutorialSteps;
            int i = 0;
            // 4 bước khoá đầu: xe được chỉ phải đúng loại (ra được / bị chặn) và chạm xong thì qua bước
            TapResult Tap(int id) => g.TryTap(id);
            Assert.AreEqual("exit", steps[i].advanceOn); Assert.IsTrue(g.CanExit(steps[i].highlightCar)); Assert.AreEqual(TapOutcome.Exited, Tap(steps[i++].highlightCar).Outcome);
            Assert.AreEqual("blocked", steps[i].advanceOn); Assert.IsFalse(g.CanExit(steps[i].highlightCar)); Assert.AreEqual(TapOutcome.Blocked, Tap(steps[i++].highlightCar).Outcome);
            Assert.AreEqual("exit", steps[i].advanceOn); Assert.IsTrue(g.CanExit(steps[i].highlightCar)); Assert.AreEqual(TapOutcome.Exited, Tap(steps[i++].highlightCar).Outcome);
            Assert.AreEqual("match", steps[i].advanceOn); Assert.IsTrue(g.CanExit(steps[i].highlightCar)); Assert.Greater(Tap(steps[i++].highlightCar).Matched.Count, 0);
            Assert.IsTrue(steps[i].panel && steps[i + 1].panel && steps[i + 2].panel, "Sau 4 bước thao tác là bảng 3 trang");
            Assert.IsTrue(steps.Take(4).All(s => s.lockToHighlight && !s.panel));
            Assert.IsTrue(steps.Take(4).All(s => !string.IsNullOrEmpty(s.praise)));
            // phần còn lại: tự chơi, mọi xe còn lại đều ra được -> thắng
            foreach (int id in new[] { 4, 5, 3 }) { Assert.IsTrue(g.CanExit(id), "Xe " + id); g.TryTap(id); }   // xe 3 chỉ ra được sau xe 5
            Assert.AreEqual(GameStatus.Won, g.Status);
        }

        [Test]
        public void Level03_TutorialSteps_BlockedCar_ThenThreeGreenCarsOpenBarrier_AndLevelStaysSolvable()
        {
            var level = Load("level_03");
            Assert.IsTrue(level.isTutorial);
            Assert.IsEmpty(LevelValidator.Validate(level));
            var g = new GameState(level);
            var r = g.TryTap(level.tutorialSteps[0].highlightCar);
            Assert.IsTrue(r.BlockedByBarrier, "Bước 1 của màn 3 phải là xe bị rào chặn");
            Assert.IsTrue(level.tutorialSteps[1].panel, "Sau bước rào chặn là trang bảng");
            Assert.IsTrue(level.tutorialSteps[5].panel, "Cuối cùng là trang bảng");
            // 3 bước chỉ xe: tay chỉ XE (không chỉ rào), khoá vào xe đó, cùng màu, mỗi xe ra được ngay lúc chạm; xe thứ 3 mở rào
            var carSteps = level.tutorialSteps.Skip(2).Take(3).ToArray();
            Assert.IsTrue(carSteps.All(c => !c.panel && c.PointTarget == "car" && c.lockToHighlight));
            Assert.AreEqual(new[] { "exit", "exit", "barrier" }, carSteps.Select(c => c.advanceOn).ToArray());
            var color = level.cars[carSteps[0].highlightCar].color;
            Assert.IsTrue(carSteps.All(c => level.cars[c.highlightCar].color == color), "3 xe phải cùng màu");
            Assert.AreEqual(3, level.cars.Count(c => c.color == color), "Đúng bộ 3 của màu đó");
            var rn = new TutorialRunner(level.tutorialSteps);
            var gs = new GameState(level);
            var tap0 = gs.TryTap(level.tutorialSteps[0].highlightCar);
            Assert.IsTrue(rn.OnTap(tap0)); rn.ClosePanel();
            for (int i = 0; i < 3; i++)
            {
                var step = rn.Current;
                Assert.IsTrue(gs.CanExit(step.highlightCar), "Xe " + step.highlightCar + " phải ra được ngay lúc chạm");
                Assert.AreEqual(1, gs.Barriers.Count, "Rào còn đóng tới lượt chạm cuối");
                var res = gs.TryTap(step.highlightCar);
                Assert.AreEqual(TapOutcome.Exited, res.Outcome);
                Assert.IsTrue(rn.OnTap(res), "Bước chỉ xe " + (i + 1) + " phải tiến sau khi chạm đúng");
                Assert.AreEqual(i == 2 ? 1 : 0, res.OpenedBarriers.Count, "Chỉ lần chạm thứ 3 mở rào");
            }
            Assert.AreEqual(0, gs.Barriers.Count);
            Assert.IsTrue(rn.IsPanel, "Rào mở xong thì sang bảng cuối");
            Assert.IsNotNull(LevelSolver.Solve(gs), "Sau 3 lần chạm hướng dẫn màn vẫn phải giải được");
        }

        // ----- hình minh hoạ (hint) trong kịch bản -----

        [Test]
        public void Hint_MissingKeyIsNull_AndOldJsonStillValid()
        {
            var l = LevelLoader.Parse("{\"width\":3,\"height\":1,\"isTutorial\":true,\"tutorialSteps\":[{\"text\":\"a\",\"highlightCar\":0,\"advanceOn\":\"exit\"}],\"cars\":[{\"x\":0,\"y\":0,\"dir\":\"Up\",\"length\":1,\"color\":\"Red\"},{\"x\":1,\"y\":0,\"dir\":\"Up\",\"length\":1,\"color\":\"Red\"},{\"x\":2,\"y\":0,\"dir\":\"Up\",\"length\":1,\"color\":\"Red\"}]}");
            Assert.IsTrue(string.IsNullOrEmpty(l.tutorialSteps[0].hint));
            Assert.IsEmpty(LevelValidator.Validate(l));
        }

        [Test]
        public void Level01_And03_Scripts_HaveExpectedHints_AndShortText()
        {
            string[] l1 = { "path", "blocked", "path", "match3", "bankFull", "hud", "" };   // 4 thao tác + 3 trang bảng
            var s1 = Load("level_01").tutorialSteps;
            Assert.AreEqual(l1.Length, s1.Length);
            for (int i = 0; i < l1.Length; i++) Assert.AreEqual(l1[i], s1[i].hint ?? "", "Màn 1 bước " + (i + 1));
            string[] l3 = { "blocked", "barrier", "barrier", "barrier", "barrier", "" };
            var s3 = Load("level_03").tutorialSteps;
            Assert.AreEqual(l3.Length, s3.Length);
            for (int i = 0; i < l3.Length; i++) Assert.AreEqual(l3[i], s3[i].hint ?? "", "Màn 3 bước " + (i + 1));
            foreach (var st in s1.Concat(s3).Where(x => !x.panel))   // chữ trang bảng lớn dài tuỳ ý
                Assert.LessOrEqual(st.text.Split(' ').Length, 6, "Chữ hướng dẫn tối đa 6 từ: " + st.text);
        }

        // ----- bảng lớn: gộp nhóm panel, ClosePanel, IsFinished -----

        static TutorialStep Act(string adv) => new TutorialStep { text = "a", highlightCar = -1, advanceOn = adv };
        static TutorialStep Pan() => new TutorialStep { text = "p", highlightCar = -1, advanceOn = "none", panel = true };
        static TapResult Exit() => new TapResult { Outcome = TapOutcome.Exited };

        [Test]
        public void Panel_MissingKey_IsFalse_AndConsecutivePanelStepsFormOneGroup()
        {
            var l = LevelLoader.Parse("{\"width\":3,\"height\":1,\"isTutorial\":true,\"tutorialSteps\":[{\"text\":\"a\",\"highlightCar\":0,\"advanceOn\":\"exit\"}],\"cars\":[{\"x\":0,\"y\":0,\"dir\":\"Up\",\"length\":1,\"color\":\"Red\"},{\"x\":1,\"y\":0,\"dir\":\"Up\",\"length\":1,\"color\":\"Red\"},{\"x\":2,\"y\":0,\"dir\":\"Up\",\"length\":1,\"color\":\"Red\"}]}");
            Assert.IsFalse(l.tutorialSteps[0].panel, "JSON cũ thiếu key panel vẫn chạy như bước thao tác");
            var r = new TutorialRunner(new[] { Act("exit"), Pan(), Pan(), Pan(), Act("exit"), Pan() });
            Assert.IsFalse(r.IsPanel);
            Assert.AreEqual(2, r.ActionCount);
            r.OnTap(Exit());
            Assert.AreEqual(1, r.Index);
            Assert.IsTrue(r.IsPanel);
            Assert.AreEqual(3, r.PanelPageCount, "3 bước panel liền nhau = 1 bảng 3 trang");
            Assert.AreEqual(1, r.PanelFirst);
            Assert.AreEqual(0, r.PanelPage);
            Assert.IsFalse(r.PanelPrev(), "Trang đầu không lùi được");
            Assert.IsTrue(r.PanelNext()); Assert.IsTrue(r.PanelNext());
            Assert.AreEqual(2, r.PanelPage); Assert.AreEqual(3, r.Index);
            Assert.IsFalse(r.PanelNext(), "Trang cuối không tiến được");
            Assert.IsTrue(r.PanelPrev()); Assert.AreEqual(1, r.PanelPage);
            Assert.AreEqual(1, r.ActionIndex, "Chấm tiến độ chỉ đếm bước thao tác");
            Assert.IsFalse(r.OnTap(Exit()), "Chạm bàn không qua được bước panel");
            Assert.AreEqual(2, r.Index);
        }

        [Test]
        public void ClosePanel_SkipsWholeGroup_AndNextActionStepContinues()
        {
            var r = new TutorialRunner(new[] { Act("exit"), Pan(), Pan(), Act("exit"), Pan() });
            r.OnTap(Exit());
            r.PanelNext();
            r.ClosePanel();
            Assert.AreEqual(3, r.Index, "Nhảy qua hết nhóm panel sang bước thao tác kế");
            Assert.IsFalse(r.IsPanel);
            Assert.IsFalse(r.IsFinished);
            r.ClosePanel();   // không phải panel: không làm gì
            Assert.AreEqual(3, r.Index);
            Assert.IsTrue(r.OnTap(Exit()));
            Assert.IsTrue(r.IsPanel);
            Assert.IsFalse(r.IsFinished, "Đang ở bảng cuối chưa đóng: chưa xong");
            Assert.IsTrue(r.IsLastStep);
            r.ClosePanel();
            Assert.AreEqual(5, r.Index);
            Assert.IsNull(r.Current);
            Assert.IsTrue(r.IsFinished, "Đóng bảng cuối = xong hướng dẫn");
            Assert.IsFalse(r.IsPanel);
            Assert.AreEqual(0, r.PanelPageCount);
            Assert.IsFalse(r.OnTap(Exit()));
        }

        [Test]
        public void IsFinished_OldStyleLastNonPanelStep_IsTrueAtLastStep()
        {
            var r = new TutorialRunner(new[] { Act("exit"), Act("none") });
            Assert.IsFalse(r.IsFinished);
            r.OnTap(Exit());
            Assert.IsTrue(r.IsFinished, "Kiểu cũ: đứng yên ở bước cuối (không phải bảng) = đã xong");
            Assert.IsTrue(r.IsLastStep);
        }

        [Test]
        public void Level01_And03_PanelGroups_AreAsDesigned()
        {
            var r1 = new TutorialRunner(Load("level_01").tutorialSteps);
            Assert.AreEqual(4, r1.ActionCount);
            for (int i = 0; i < 4; i++) r1.OnTap(i == 1 ? new TapResult { Outcome = TapOutcome.Blocked } : i == 3 ? new TapResult { Outcome = TapOutcome.Exited, Matched = new System.Collections.Generic.List<Car> { null } } : Exit());
            Assert.IsTrue(r1.IsPanel);
            Assert.AreEqual(3, r1.PanelPageCount);
            r1.ClosePanel();
            Assert.IsTrue(r1.IsFinished);
            var r3 = new TutorialRunner(Load("level_03").tutorialSteps);
            Assert.AreEqual(4, r3.ActionCount);
            r3.OnTap(new TapResult { Outcome = TapOutcome.Blocked });
            Assert.IsTrue(r3.IsPanel); Assert.AreEqual(1, r3.PanelPageCount);
            r3.ClosePanel();
            Assert.AreEqual(2, r3.Index); Assert.IsFalse(r3.IsPanel);
        }
    }
}
