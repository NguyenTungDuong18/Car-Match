using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CarMatch.Core
{
    // Bộ giải + đo độ khó (C# thuần, dùng cho test và kiểm tra màn giải được).
    public static class LevelSolver
    {
        // Chuỗi id xe (theo thứ tự chạm) để thắng, hoặc null nếu không tìm được (không giải được hoặc quá maxNodes).
        // DFS trên GameState.Clone(); nhớ trạng thái đã thất bại; bỏ nhánh thua (bãi đầy); thử nước ăn match trước.
        public static List<int> Solve(LevelData level, int maxNodes = 200000) => Solve(new GameState(level), maxNodes);

        // Giải tiếp từ một trạng thái đang chơi (không đổi `start`); dùng cho test đã chạm vài xe theo hướng dẫn.
        public static List<int> Solve(GameState start, int maxNodes = 200000)
        {
            var seen = new HashSet<string>();
            var path = new List<int>();
            int nodes = 0;
            return Dfs(start.Clone(), seen, path, ref nodes, maxNodes) ? path : null;
        }

        static bool Dfs(GameState s, HashSet<string> seen, List<int> path, ref int nodes, int maxNodes)
        {
            if (s.Status == GameStatus.Won) return true;
            if (s.Status == GameStatus.Lost) return false;
            if (++nodes > maxNodes || !seen.Add(Key(s))) return false;

            var moves = new List<(int prio, int id, GameState next)>();
            foreach (var car in s.BoardCars)
            {
                if (!s.CanExit(car.Id)) continue;
                var next = s.Clone();
                var r = next.TryTap(car.Id);
                moves.Add((r.Matched.Count > 0 ? 0 : s.Bank.Any(b => b.Color == car.Color) ? 1 : 2, car.Id, next));
            }
            foreach (var m in moves.OrderBy(m => m.prio).ThenBy(m => m.id))
            {
                path.Add(m.id);
                if (Dfs(m.next, seen, path, ref nodes, maxNodes)) return true;
                path.RemoveAt(path.Count - 1);
            }
            return false;
        }

        // Khoá trạng thái: tập xe còn trên bàn + thứ tự MÀU trong bãi + số bộ đã xóa (quyết định rào).
        static string Key(GameState s)
        {
            var sb = new StringBuilder();
            foreach (var c in s.BoardCars.OrderBy(c => c.Id)) sb.Append(c.Id).Append(',');
            sb.Append('|');
            foreach (var c in s.Bank) sb.Append(c.Color).Append(',');
            return sb.Append('|').Append(s.ClearedSets).ToString();
        }

        // Số xe tối thiểu phải có cùng lúc trong bãi (đỉnh, tính cả xe thứ 3 vừa vào trước khi bộ 3 bị xoá, như RunStats.MaxBank)
        // trên mọi lời giải thắng. -1 nếu không giải được hoặc vượt maxNodes. Sao 2 (bãi) khả thi khi kết quả <= starMaxBank; sao 3 luôn khả thi nếu chơi không va chạm.
        // DFS nhớ (trạng thái -> đỉnh thấp nhất đã tới đó), cắt nhánh khi đỉnh hiện tại >= kết quả tốt nhất.
        public static int MinPeakBank(LevelData level, int maxNodes = 500000)
        {
            int best = int.MaxValue, nodes = 0;
            var seen = new Dictionary<string, int>();
            if (!PeakDfs(new GameState(level), 0, ref best, seen, ref nodes, maxNodes)) return -1;
            return best == int.MaxValue ? -1 : best;
        }

        // false = vượt maxNodes.
        static bool PeakDfs(GameState s, int peak, ref int best, Dictionary<string, int> seen, ref int nodes, int maxNodes)
        {
            if (s.Status == GameStatus.Won) { best = Math.Min(best, peak); return true; }
            if (s.Status == GameStatus.Lost || peak >= best) return true;
            string key = Key(s);
            if (seen.TryGetValue(key, out int p) && p <= peak) return true;
            seen[key] = peak;
            if (++nodes > maxNodes) return false;

            var moves = new List<(int prio, int id, GameState next, int peak)>();
            foreach (var car in s.BoardCars)
            {
                if (!s.CanExit(car.Id)) continue;
                var next = s.Clone();
                var r = next.TryTap(car.Id);
                moves.Add((r.Matched.Count > 0 ? 0 : s.Bank.Any(b => b.Color == car.Color) ? 1 : 2, car.Id, next,
                           Math.Max(peak, r.BankOrderAfter.Length + r.Matched.Count)));
            }
            foreach (var m in moves.OrderBy(m => m.prio).ThenBy(m => m.id))
                if (!PeakDfs(m.next, m.peak, ref best, seen, ref nodes, maxNodes)) return false;
            return true;
        }

        // Chơi tham lam: luôn chạm xe ra được có id nhỏ nhất. true = thắng (kẹt hoặc bãi đầy = thua).
        public static bool PlayGreedyMinId(LevelData level)
        {
            var s = new GameState(level);
            while (s.Status == GameStatus.Playing)
            {
                var car = s.BoardCars.Where(c => s.CanExit(c.Id)).OrderBy(c => c.Id).FirstOrDefault();
                if (car == null) return false;
                s.TryTap(car.Id);
            }
            return s.Status == GameStatus.Won;
        }

        // Độ khó: tỉ lệ thua (0..1) khi chạm ngẫu nhiên một xe ra được, `games` ván, seed cố định. Kẹt không còn xe ra được = thua.
        public static float RandomLossRate(LevelData level, int games = 200, int seed = 12345)
        {
            var rng = new Random(seed);
            int lost = 0;
            for (int g = 0; g < games; g++)
            {
                var s = new GameState(level);
                while (s.Status == GameStatus.Playing)
                {
                    var open = s.BoardCars.Where(c => s.CanExit(c.Id)).ToList();
                    if (open.Count == 0) break;
                    s.TryTap(open[rng.Next(open.Count)].Id);
                }
                if (s.Status != GameStatus.Won) lost++;
            }
            return lost / (float)games;
        }
    }
}
