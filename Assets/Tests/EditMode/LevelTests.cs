using System.Collections.Generic;
using System.Linq;
using CarMatch.Core;
using NUnit.Framework;
using UnityEngine;

namespace CarMatch.Tests
{
    public class LevelTests
    {
        static CarData C(int x, int y, string dir, string color, int len = 2) =>
            new CarData { x = x, y = y, dir = dir, color = color, length = len };

        static LevelData L(int w, int h, params CarData[] cars) =>
            new LevelData { width = w, height = h, bankSize = 7, cars = cars };

        static CarData[] Three(string color, int y) =>
            new[] { C(0, y, "Right", color), C(0, y + 1, "Right", color), C(0, y + 2, "Right", color) };

        [Test]
        public void Validator_AcceptsValidLevel() =>
            Assert.IsEmpty(LevelValidator.Validate(L(4, 4, Three("Red", 0))));

        [Test]
        public void Validator_CatchesOverlap()
        {
            var cars = Three("Red", 0).ToList();
            cars[1] = C(1, 0, "Right", "Red");   // chồng ô (1,0) với xe 0
            Assert.IsTrue(LevelValidator.Validate(L(4, 4, cars.ToArray())).Any(e => e.Contains("chồng")));
        }

        [Test]
        public void Validator_CatchesOutOfGrid()
        {
            var cars = Three("Red", 0).ToList();
            cars[0] = C(3, 0, "Right", "Red");   // ô (4,0) ngoài lưới
            Assert.IsTrue(LevelValidator.Validate(L(4, 4, cars.ToArray())).Any(e => e.Contains("ngoài lưới")));
        }

        [Test]
        public void Validator_CatchesColorNotMultipleOf3() =>
            Assert.IsTrue(LevelValidator.Validate(L(4, 4, C(0, 0, "Right", "Red"), C(0, 1, "Right", "Red")))
                .Any(e => e.Contains("chia hết")));

        [Test]
        public void Validator_CatchesBadDir()
        {
            var cars = Three("Red", 0);
            cars[0].dir = "Sideways";
            Assert.IsTrue(LevelValidator.Validate(L(4, 4, cars)).Any(e => e.Contains("dir")));
        }

        [Test]
        public void Validator_CatchesBadSize() =>
            Assert.IsNotEmpty(LevelValidator.Validate(L(0, 4, Three("Red", 0))));

        [Test]
        public void Parse_MissingLengthAndBankSize_UseDefaults()
        {
            var l = LevelLoader.Parse("{\"width\":3,\"height\":3,\"cars\":[{\"x\":0,\"y\":0,\"dir\":\"Up\",\"color\":\"Red\"}]}");
            Assert.AreEqual(2, l.cars[0].length);
            Assert.AreEqual(7, l.bankSize);
        }

        [Test]
        public void Parse_StarThresholds_MissingIsMinusOne_ZeroIsZero()
        {
            const string cars = "\"cars\":[{\"x\":0,\"y\":0,\"dir\":\"Up\",\"color\":\"Red\"}]";
            var none = LevelLoader.Parse("{\"width\":3,\"height\":3," + cars + "}");
            Assert.AreEqual(-1, none.starMaxBank, "Thiếu key = -1 = dùng GameConfig");
            Assert.AreEqual(-1, none.starMaxBlocked);
            var set = LevelLoader.Parse("{\"width\":3,\"height\":3,\"starMaxBank\":4,\"starMaxBlocked\":0," + cars + "}");
            Assert.AreEqual(4, set.starMaxBank);
            Assert.AreEqual(0, set.starMaxBlocked, "0 là giá trị hợp lệ (không được va chạm), khác -1");
        }

        [Test]
        public void Validate_StarThresholdBelowMinusOne_IsRejected()
        {
            var l = L(4, 4, Three("Red", 0)); l.starMaxBank = -2;
            Assert.IsNotEmpty(LevelValidator.Validate(l));
            l.starMaxBank = -1; l.starMaxBlocked = 0;
            Assert.IsEmpty(LevelValidator.Validate(l));
        }

        [Test]
        public void Parse_BrokenJson_Throws() =>
            Assert.Throws<System.ArgumentException>(() => LevelLoader.Parse("{ not json"));

        [Test]
        public void Level01_IsValidTutorialWithExpectedShape()
        {
            var level = LevelLoader.Parse(Resources.Load<TextAsset>("Levels/level_01").text);
            Assert.IsEmpty(LevelValidator.Validate(level));
            Assert.IsTrue(level.isTutorial);
            Assert.AreEqual(7, level.tutorialSteps.Length);   // 4 thao tác + 3 trang bảng (bãi đầy, nút HUD, thắng)
            Assert.AreEqual(6, level.cars.Length);
            Assert.AreEqual(3, level.cars.Count(c => c.color == "Red"));
            Assert.AreEqual(3, level.cars.Count(c => c.color == "Blue"));
            var g = new GameState(level);
            Assert.IsTrue(g.CanExit(level.tutorialSteps[0].highlightCar));
            Assert.IsFalse(g.CanExit(level.tutorialSteps[1].highlightCar));   // xe Blue bị chặn
        }

        [Test]
        public void LoadAllFromResources_LoadsLevel01()
        {
            var all = LevelLoader.LoadAllFromResources();
            Assert.GreaterOrEqual(all.Count, 1);
            Assert.AreEqual(1, all[0].id);
        }

        [Test]
        public void Level01_IsSolvable()
        {
            var level = LevelLoader.Parse(Resources.Load<TextAsset>("Levels/level_01").text);
            Assert.IsTrue(Solve(new GameState(level), new HashSet<string>()));
        }

        // DFS brute-force; chỉ dùng cho màn nhỏ.
        static bool Solve(GameState s, HashSet<string> seen)
        {
            if (s.Status == GameStatus.Won) return true;
            if (s.Status == GameStatus.Lost) return false;
            var key = string.Join(",", s.BoardCars.Select(c => c.Id)) + "|" + string.Join(",", s.Bank.Select(c => c.Id));
            if (!seen.Add(key)) return false;
            foreach (var car in s.BoardCars.ToList())
            {
                if (!s.CanExit(car.Id)) continue;
                var next = s.Clone();
                next.TryTap(car.Id);
                if (Solve(next, seen)) return true;
            }
            return false;
        }
    }
}
