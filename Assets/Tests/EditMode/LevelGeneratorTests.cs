using System.Diagnostics;
using System.Linq;
using CarMatch.Core;
using NUnit.Framework;
using static CarMatch.Core.LevelGenerator;

namespace CarMatch.Tests
{
    public class LevelGeneratorTests
    {
        static readonly string[] Six = { "Red", "Blue", "Green", "Yellow", "Purple", "Orange" };

        static GenSettings Like3() => new GenSettings { width = 5, height = 6, colors = new[] { "Red", "Blue", "Green", "Yellow" }, barriers = 1 };
        static GenSettings Like5() => new GenSettings { width = 6, height = 7, colors = Six, buses = 1, barriers = 2, walls = 1 };
        static GenSettings Harder() => new GenSettings { width = 7, height = 7, colors = Six, buses = 2, barriers = 2, walls = 1 };

        static GenResult GenTimed(GenSettings s, int seed, float lossMin, float lossMax, string label)
        {
            var sw = Stopwatch.StartNew();
            var r = Generate(s, seed, 400, lossMin, lossMax);
            long ms = sw.ElapsedMilliseconds;
            TestContext.WriteLine($"[{label}] {ms} ms, attempts={r.Attempts}, loss={r.RandomLossRate:P0}, peak={r.MinPeakBank}, greedyLoses={r.GreedyLoses}, steps={r.Solution?.Count}, err={r.Error}, note={r.Note}");
            if (r.Level != null)
            {
                TestContext.WriteLine(ToAscii(r.Level));
                var t = Stopwatch.StartNew(); LevelSolver.Solve(r.Level); long solveMs = t.ElapsedMilliseconds;
                t.Restart(); LevelSolver.MinPeakBank(r.Level, 300000);
                TestContext.WriteLine($"[{label}] (xac nhan lai) Solve {solveMs} ms, MinPeakBank {t.ElapsedMilliseconds} ms");
            }
            Assert.Less(ms, 10000, label);
            return r;
        }

        static void AssertSolvable(GenResult r)
        {
            Assert.IsNull(r.Error, r.Error);
            Assert.IsNull(r.Note, r.Note);   // đạt khoảng độ khó của preset
            Assert.IsEmpty(LevelValidator.Validate(r.Level));
            Assert.IsNotNull(LevelSolver.Solve(r.Level, 200000));
            Assert.Greater(r.MinPeakBank, 0);
        }

        [Test] public void Generate_Like3_ValidAndSolvable() => AssertSolvable(GenTimed(Like3(), 1, 0.1f, 0.4f, "like3"));

        [Test] public void Generate_Like5_ValidAndSolvable() => AssertSolvable(GenTimed(Like5(), 1, 0.5f, 0.85f, "like5"));

        [Test] public void Generate_HarderThan5_ValidAndSolvable() => AssertSolvable(GenTimed(Harder(), 1, 0.8f, 0.95f, "harder"));

        [Test]
        public void Generate_SameSeed_SameJson()
        {
            var a = Generate(Like3(), 42);
            var b = Generate(Like3(), 42);
            Assert.IsNull(a.Error);
            Assert.AreEqual(ToJson(a.Level), ToJson(b.Level));
        }

        [Test]
        public void ToJson_Parse_RoundTrips()
        {
            var r = Generate(Like5(), 7);
            Assert.IsNull(r.Error, r.Error);
            r.Level.name = "Màn \"thử\"";
            var back = LevelLoader.Parse(ToJson(r.Level));
            Assert.IsEmpty(LevelValidator.Validate(back));
            Assert.AreEqual(r.Level.name, back.name);
            Assert.AreEqual(r.Level.cars.Length, back.cars.Length);
            Assert.AreEqual(r.Level.obstacles.Length, back.obstacles.Length);
            Assert.AreEqual(r.Level.cars.GroupBy(c => c.color).Select(g => g.Key + g.Count()).OrderBy(x => x),
                            back.cars.GroupBy(c => c.color).Select(g => g.Key + g.Count()).OrderBy(x => x));
            Assert.AreEqual(r.Level.cars.Count(c => c.length == 3), back.cars.Count(c => c.length == 3));
            Assert.AreEqual(r.Level.obstacles.Count(o => o.opensAfter == 0), back.obstacles.Count(o => o.opensAfter == 0));
        }

        [Test]
        public void Generate_ImpossibleInput_ErrorQuickly()
        {
            var sw = Stopwatch.StartNew();
            var r = Generate(new GenSettings { width = 2, height = 2, colors = Six }, 1);
            Assert.IsNull(r.Level);
            Assert.IsNotEmpty(r.Error);
            Assert.Less(sw.ElapsedMilliseconds, 2000);
        }

        [Test]
        public void ToAscii_HasOneRowPerGridRow()
        {
            var r = Generate(Like3(), 3);
            var lines = ToAscii(r.Level).Split('\n');
            Assert.GreaterOrEqual(lines.Length, r.Level.height + 1);
            Assert.AreEqual(r.Level.cars.Length, lines.Take(r.Level.height).SelectMany(l => l).Count(ch => "^v<>".Contains(ch)));
        }
    }
}
