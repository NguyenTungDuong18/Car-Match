using System.Linq;
using CarMatch.Core;
using NUnit.Framework;
using UnityEngine;

namespace CarMatch.Tests
{
    // Rào chắn (obstacles), LevelSolver và kiểm tra mọi màn thật trong Resources/Levels.
    public class BarrierTests
    {
        static CarData C(int x, int y, string dir, string color, int len = 2) =>
            new CarData { x = x, y = y, dir = dir, color = color, length = len };

        static ObstacleData O(int x, int y, int opensAfter) => new ObstacleData { x = x, y = y, opensAfter = opensAfter };

        // 3 xe đỏ ra tự do ở cột 0, xe xanh (id 3) ở hàng y=3 hướng Right bị rào (3,3) chặn.
        static LevelData WithBarrier(int opensAfter) => new LevelData
        {
            width = 4, height = 4, bankSize = 7,
            cars = new[] { C(0, 0, "Right", "Red"), C(0, 1, "Right", "Red"), C(0, 2, "Right", "Red"), C(0, 3, "Right", "Blue") },
            obstacles = new[] { O(3, 3, opensAfter) }
        };

        // Như WithBarrier nhưng đủ 3 xe xanh để thắng được (2 bộ 3).
        static LevelData FullLevel(int opensAfter) => new LevelData
        {
            width = 4, height = 5, bankSize = 7,
            cars = new[] { C(0, 0, "Right", "Red"), C(0, 1, "Right", "Red"), C(0, 2, "Right", "Red"), C(0, 3, "Right", "Blue"),
                           C(0, 4, "Right", "Blue"), C(2, 4, "Right", "Blue") },
            obstacles = new[] { O(3, 3, opensAfter) }
        };

        static void ClearRedSet(GameState g) { g.TryTap(0); g.TryTap(1); g.TryTap(2); }

        [Test]
        public void Barrier_BlocksCar_ReportsBarrierCell()
        {
            var g = new GameState(WithBarrier(1));
            Assert.IsFalse(g.CanExit(3));
            var r = g.TryTap(3);
            Assert.AreEqual(TapOutcome.Blocked, r.Outcome);
            Assert.IsTrue(r.BlockedByBarrier);
            Assert.IsNull(r.Blocker);
            Assert.AreEqual(new Vector2Int(3, 3), r.BlockCell);
            Assert.AreEqual(4, g.BoardCars.Count);
            Assert.AreEqual(1, g.Barriers.Count);
        }

        [Test]
        public void Barrier_CarBlockedByCar_IsNotBarrierBlock()
        {
            var g = new GameState(new LevelData { width = 4, height = 4, bankSize = 7,
                cars = new[] { C(0, 0, "Right", "Red"), C(3, 0, "Up", "Blue") }, obstacles = new[] { O(1, 3, 1) } });
            var r = g.TryTap(0);
            Assert.IsFalse(r.BlockedByBarrier);
            Assert.AreEqual(1, r.Blocker.Id);
        }

        [Test]
        public void Barrier_OpensWhenClearedSetsReached()
        {
            var g = new GameState(WithBarrier(1));
            g.TryTap(0); g.TryTap(1);
            Assert.AreEqual(1, g.SetsLeft(g.Barriers[0]));
            var r = g.TryTap(2);
            Assert.AreEqual(1, g.ClearedSets);
            CollectionAssert.AreEqual(new[] { new Vector2Int(3, 3) }, r.OpenedBarriers);
            Assert.AreEqual(0, g.Barriers.Count);
            Assert.IsTrue(g.CanExit(3));
            Assert.AreEqual(TapOutcome.Exited, g.TryTap(3).Outcome);
        }

        [Test]
        public void Barrier_NeedingTwoSets_StaysClosedAfterOne()
        {
            var g = new GameState(WithBarrier(2));
            ClearRedSet(g);
            Assert.AreEqual(1, g.ClearedSets);
            Assert.AreEqual(1, g.Barriers.Count);
            Assert.AreEqual(1, g.SetsLeft(g.Barriers[0]));
            Assert.IsFalse(g.CanExit(3));
        }

        [Test]
        public void Barrier_Permanent_NeverOpens()
        {
            var g = new GameState(WithBarrier(0));
            Assert.AreEqual(-1, g.SetsLeft(g.Barriers[0]));
            ClearRedSet(g);
            Assert.AreEqual(1, g.ClearedSets);
            Assert.AreEqual(1, g.Barriers.Count);
            Assert.IsFalse(g.CanExit(3));
        }

        [Test]
        public void Barrier_Clone_IsIndependent()
        {
            var g = new GameState(WithBarrier(1));
            var c = g.Clone();
            ClearRedSet(c);
            Assert.AreEqual(1, c.ClearedSets);
            Assert.AreEqual(0, c.Barriers.Count);
            Assert.AreEqual(0, g.ClearedSets);
            Assert.AreEqual(1, g.Barriers.Count);
            Assert.IsFalse(g.CanExit(3));
        }

        [Test]
        public void Barrier_DoesNotBlockWin_WhenPermanentWallNotInTheWay()
        {
            var g = new GameState(new LevelData { width = 4, height = 4, bankSize = 7,
                cars = new[] { C(0, 0, "Right", "Red"), C(0, 1, "Right", "Red"), C(0, 2, "Right", "Red") }, obstacles = new[] { O(0, 3, 0) } });
            ClearRedSet(g);
            Assert.AreEqual(GameStatus.Won, g.Status);
        }

        [Test]
        public void Validator_CatchesBadBarriers()
        {
            LevelData Lv(params ObstacleData[] o) => new LevelData { width = 4, height = 4, bankSize = 7, obstacles = o,
                cars = new[] { C(0, 0, "Right", "Red"), C(0, 1, "Right", "Red"), C(0, 2, "Right", "Red") } };   // 1 bộ 3
            Assert.IsEmpty(LevelValidator.Validate(Lv(O(3, 3, 1))));
            Assert.IsTrue(LevelValidator.Validate(Lv(O(4, 0, 1))).Any(e => e.Contains("ngoài lưới")));
            Assert.IsTrue(LevelValidator.Validate(Lv(O(-1, 0, 1))).Any(e => e.Contains("ngoài lưới")));
            Assert.IsTrue(LevelValidator.Validate(Lv(O(1, 0, 1))).Any(e => e.Contains("trùng xe")));
            Assert.IsTrue(LevelValidator.Validate(Lv(O(3, 3, 1), O(3, 3, 0))).Any(e => e.Contains("trùng rào")));
            Assert.IsTrue(LevelValidator.Validate(Lv(O(3, 3, -1))).Any(e => e.Contains("opensAfter")));
            Assert.IsTrue(LevelValidator.Validate(Lv(O(3, 3, 2))).Any(e => e.Contains("tổng số bộ")));
            Assert.IsEmpty(LevelValidator.Validate(Lv(O(3, 3, 0))));   // vĩnh viễn hợp lệ
        }

        [Test]
        public void Parse_OldJsonWithoutObstacles_StillWorks()
        {
            var l = LevelLoader.Parse("{\"width\":3,\"height\":3,\"cars\":[{\"x\":0,\"y\":0,\"dir\":\"Up\",\"color\":\"Red\"}]}");
            Assert.IsNotNull(l.obstacles);
            Assert.AreEqual(0, l.obstacles.Length);
            Assert.AreEqual(0, new GameState(l).Barriers.Count);
        }

        [Test]
        public void Parse_ReadsObstacles()
        {
            var l = LevelLoader.Parse("{\"width\":3,\"height\":3,\"cars\":[],\"obstacles\":[{\"x\":1,\"y\":2,\"opensAfter\":3}]}");
            Assert.AreEqual(1, l.obstacles.Length);
            Assert.AreEqual(2, l.obstacles[0].y);
            Assert.AreEqual(3, l.obstacles[0].opensAfter);
        }

        // ----- LevelSolver -----

        [Test]
        public void Solver_FindsSolution_AndReplayWins()
        {
            var level = FullLevel(1);
            var sol = LevelSolver.Solve(level);
            Assert.IsNotNull(sol);
            var g = new GameState(level);
            foreach (int id in sol) Assert.AreEqual(TapOutcome.Exited, g.TryTap(id).Outcome);
            Assert.AreEqual(GameStatus.Won, g.Status);
        }

        [Test]
        public void Solver_ReturnsNull_WhenPermanentBarrierTrapsCar() =>
            Assert.IsNull(LevelSolver.Solve(FullLevel(0)));

        // Đỏ a,b,c (id 0-2), xanh d,e,f (id 3-5). c bị d chặn (d đứng ở (3,0)), f bị c chặn (c nằm ở (1,0)) => d < c < f.
        // Đỉnh bãi thấp nhất = 4 (khi c ra thì bãi đã có d; muốn 3 xe cùng màu thì đỉnh phải là 4).
        static LevelData PeakLevel() => new LevelData
        {
            width = 4, height = 6, bankSize = 7,
            cars = new[] { C(0, 4, "Right", "Red"), C(0, 5, "Right", "Red"), C(0, 0, "Right", "Red"),
                           C(3, 0, "Up", "Blue"), C(0, 3, "Right", "Blue"), C(1, 2, "Down", "Blue") }
        };

        [Test]
        public void MinPeakBank_KnownLevel_Is4_AndUnsolvableIsMinus1()
        {
            Assert.AreEqual(4, LevelSolver.MinPeakBank(PeakLevel()));
            Assert.AreEqual(3, LevelSolver.MinPeakBank(FullLevel(1)));   // 2 bộ 3 ra tự do, mỗi bộ đỉnh 3
            Assert.AreEqual(-1, LevelSolver.MinPeakBank(FullLevel(0)));  // rào vĩnh viễn kẹt xe
        }

        // ----- Mọi màn thật trong Resources/Levels -----

        static LevelData[] AllLevels() => LevelLoader.LoadAllFromResources().ToArray();

        [Test]
        public void AllLevels_AreValid_AndSolvable()
        {
            int files = Resources.LoadAll<TextAsset>("Levels").Length;
            var levels = AllLevels();
            Assert.GreaterOrEqual(levels.Length, 5);
            Assert.AreEqual(files, levels.Length, "Có file màn bị loại vì không hợp lệ (xem Console)");
            foreach (var l in levels)
            {
                Assert.IsEmpty(LevelValidator.Validate(l), $"Màn {l.id} không hợp lệ");
                var sol = LevelSolver.Solve(l);
                Assert.IsNotNull(sol, $"Màn {l.id} không giải được");
                var g = new GameState(l);
                foreach (int id in sol) g.TryTap(id);
                Assert.AreEqual(GameStatus.Won, g.Status, $"Lời giải màn {l.id} không thắng");
            }
        }

        [Test]
        public void Level01_HasNoObstacles() => Assert.AreEqual(0, AllLevels()[0].obstacles.Length);

        [Test]
        public void Level05_GreedyMinIdLoses_ButSolverWins()
        {
            var l5 = AllLevels().First(l => l.id == 5);
            Assert.AreEqual(7, l5.bankSize);
            Assert.AreEqual(3, l5.obstacles.Length);
            Assert.IsFalse(LevelSolver.PlayGreedyMinId(l5), "Chơi tham lam id nhỏ nhất phải thua màn 5");
            Assert.IsNotNull(LevelSolver.Solve(l5));
        }

        [Test]
        public void Levels2To5_RandomLossRate_RisesWithLevel()
        {
            var levels = AllLevels().Where(l => l.id >= 2 && l.id <= 5).OrderBy(l => l.id).ToArray();
            var rates = levels.Select(l => LevelSolver.RandomLossRate(l, 200, 12345)).ToArray();
            for (int i = 0; i < levels.Length; i++)
            {
                var l = levels[i];
                Debug.Log($"[Difficulty] Màn {l.id} {l.width}x{l.height}, {l.cars.Length} xe, {l.cars.Select(c => c.color).Distinct().Count()} màu, {l.obstacles.Length} rào: " +
                          $"thua ngẫu nhiên {rates[i]:P1} (200 ván, seed 12345), tham lam id nhỏ nhất {(LevelSolver.PlayGreedyMinId(l) ? "THẮNG" : "THUA")}, lời giải {LevelSolver.Solve(l).Count} nước");
            }
            Assert.AreEqual(4, rates.Length);
            for (int i = 1; i < rates.Length; i++) Assert.Greater(rates[i], rates[i - 1], $"Màn {i + 2} phải khó hơn màn {i + 1}");
        }
    }
}
