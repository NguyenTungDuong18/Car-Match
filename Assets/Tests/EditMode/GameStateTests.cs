using System.Collections.Generic;
using System.Linq;
using CarMatch.Core;
using NUnit.Framework;
using UnityEngine;

namespace CarMatch.Tests
{
    public class GameStateTests
    {
        static CarData C(int x, int y, string dir, string color, int len = 2) =>
            new CarData { x = x, y = y, dir = dir, color = color, length = len };

        static LevelData L(int w, int h, int bank, params CarData[] cars) =>
            new LevelData { width = w, height = h, bankSize = bank, cars = cars };

        [Test]
        public void Exit_WhenPathClear()
        {
            var g = new GameState(L(4, 4, 7, C(0, 0, "Right", "Red")));
            Assert.IsTrue(g.CanExit(0));
            var r = g.TryTap(0);
            Assert.AreEqual(TapOutcome.Exited, r.Outcome);
            Assert.AreEqual(0, r.BankIndex);
            Assert.AreEqual(0, g.BoardCars.Count);
            Assert.AreEqual(1, g.Bank.Count);
        }

        [Test]
        public void Blocked_ReportsBlockerAndKeepsState()
        {
            // Xe 0 mũi ở (1,0) hướng Right, xe 1 đứng dọc tại (3,0)-(3,1).
            var g = new GameState(L(4, 4, 7, C(0, 0, "Right", "Red"), C(3, 0, "Up", "Blue")));
            var r = g.TryTap(0);
            Assert.AreEqual(TapOutcome.Blocked, r.Outcome);
            Assert.AreEqual(1, r.Blocker.Id);
            Assert.AreEqual(new Vector2Int(3, 0), r.BlockCell);
            Assert.AreEqual(2, g.BoardCars.Count);
            Assert.AreEqual(0, g.Bank.Count);
            Assert.IsFalse(g.CanExit(0));
        }

        [Test]
        public void Invalid_WhenCarNotOnBoard()
        {
            var g = new GameState(L(4, 4, 7, C(0, 0, "Right", "Red"), C(0, 2, "Right", "Red"), C(0, 3, "Right", "Red")));
            g.TryTap(0);
            Assert.AreEqual(TapOutcome.Invalid, g.TryTap(0).Outcome);
            Assert.AreEqual(TapOutcome.Invalid, g.TryTap(99).Outcome);
        }

        [Test]
        public void Bank_AlwaysAppendsAtEnd()
        {
            // Thứ tự thoát: Red0, Blue1, Red2 => bãi: Red0 Blue1 Red2 (xe mới không chen vào giữa)
            var g = new GameState(L(4, 5, 7,
                C(0, 0, "Right", "Red"), C(0, 1, "Right", "Blue"), C(0, 2, "Right", "Red"),
                C(0, 3, "Right", "Red"), C(0, 4, "Right", "Blue"), C(2, 4, "Right", "Blue")));
            g.TryTap(0); g.TryTap(1);
            var r = g.TryTap(2);
            Assert.AreEqual(2, r.BankIndex);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, r.BankOrderAfter);
        }

        [Test]
        public void ThreeSameColor_AreRemovedAndBankCompacts()
        {
            var g = new GameState(L(4, 5, 7,
                C(0, 0, "Right", "Red"), C(0, 1, "Right", "Blue"), C(0, 2, "Right", "Red"),
                C(0, 3, "Right", "Red"), C(0, 4, "Right", "Blue"), C(2, 4, "Right", "Blue")));
            g.TryTap(0); g.TryTap(1); g.TryTap(2);
            var r = g.TryTap(3);
            Assert.AreEqual(3, r.Matched.Count);
            Assert.IsTrue(r.Matched.All(c => c.Color == "Red"));
            Assert.AreEqual(3, r.BankIndex);          // bãi [Red0, Blue1, Red2] + Red3 vào cuối, trước khi xóa
            CollectionAssert.AreEqual(new[] { 1 }, r.BankOrderAfter);
            Assert.AreEqual(1, g.Bank.Count);
            Assert.AreEqual(GameStatus.Playing, g.Status);
        }

        [Test]
        public void Won_WhenBoardAndBankEmpty()
        {
            var g = new GameState(L(4, 4, 7, C(0, 0, "Right", "Red"), C(0, 1, "Right", "Red"), C(0, 2, "Right", "Red")));
            g.TryTap(0); g.TryTap(1);
            var r = g.TryTap(2);
            Assert.AreEqual(GameStatus.Won, r.StatusAfter);
            Assert.AreEqual(GameStatus.Won, g.Status);
        }

        [Test]
        public void Lost_WhenBankFull_AndGameOverAfter()
        {
            var g = new GameState(L(4, 4, 2,
                C(0, 0, "Right", "Red"), C(0, 1, "Right", "Blue"), C(0, 2, "Right", "Red"),
                C(0, 3, "Right", "Blue"), C(2, 3, "Left", "Red"), C(3, 3, "Left", "Blue")));
            g.TryTap(0);
            var r = g.TryTap(1);
            Assert.AreEqual(GameStatus.Lost, r.StatusAfter);
            var after = g.TryTap(2);
            Assert.AreEqual(TapOutcome.GameOver, after.Outcome);
            Assert.AreEqual(2, g.Bank.Count);
            Assert.AreEqual(4, g.BoardCars.Count);
        }

        [Test]
        public void Clone_IsIndependent()
        {
            var g = new GameState(L(4, 4, 7, C(0, 0, "Right", "Red"), C(0, 1, "Right", "Red"), C(0, 2, "Right", "Red")));
            var c = g.Clone();
            c.TryTap(0);
            Assert.AreEqual(3, g.BoardCars.Count);
            Assert.AreEqual(0, g.Bank.Count);
            Assert.AreEqual(2, c.BoardCars.Count);
            Assert.AreEqual(1, c.Bank.Count);
        }

        [Test]
        public void GetCarAt_ReturnsCarOrNull()
        {
            var g = new GameState(L(4, 4, 7, C(1, 0, "Up", "Red")));
            Assert.AreEqual(0, g.GetCarAt(new Vector2Int(1, 0)).Id);
            Assert.AreEqual(0, g.GetCarAt(new Vector2Int(1, 1)).Id);
            Assert.IsNull(g.GetCarAt(new Vector2Int(1, 2)));
        }

        // Occupies (không cấp phát) phải khớp Cells() với mọi hướng/độ dài trên một vùng ô rộng hơn xe.
        [Test]
        public void Car_Occupies_MatchesCells_AllDirectionsAndLengths()
        {
            foreach (Direction d in System.Enum.GetValues(typeof(Direction)))
                for (int len = 1; len <= 4; len++)
                {
                    var car = new Car(0, new Vector2Int(5, 5), d, len, "Red");
                    var cells = new HashSet<Vector2Int>(car.Cells());
                    for (int x = 0; x < 11; x++)
                        for (int y = 0; y < 11; y++)
                            Assert.AreEqual(cells.Contains(new Vector2Int(x, y)), car.Occupies(new Vector2Int(x, y)), $"{d} len {len} ô ({x},{y})");
                }
        }

        [Test]
        public void BoardCar_FindsCarById_NullAfterItLeaves()
        {
            var g = new GameState(L(4, 4, 7, C(0, 0, "Right", "Red"), C(0, 2, "Right", "Blue")));
            Assert.AreEqual(1, g.BoardCar(1).Id);
            Assert.IsNull(g.BoardCar(-1));
            g.TryTap(1);
            Assert.IsNull(g.BoardCar(1));
            Assert.AreEqual(0, g.BoardCar(0).Id);
        }
    }
}
