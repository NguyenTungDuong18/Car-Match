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
            var seen = new HashSet<StateKey>();
            var path = new List<int>();
            int nodes = 0;
            return Dfs(start.Clone(), new KeyMaker(), seen, path, ref nodes, maxNodes) ? path : null;
        }

        static bool Dfs(GameState s, KeyMaker km, HashSet<StateKey> seen, List<int> path, ref int nodes, int maxNodes)
        {
            if (s.Status == GameStatus.Won) return true;
            if (s.Status == GameStatus.Lost) return false;
            if (++nodes > maxNodes || !seen.Add(km.Make(s))) return false;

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
                if (Dfs(m.next, km, seen, path, ref nodes, maxNodes)) return true;
                path.RemoveAt(path.Count - 1);
            }
            return false;
        }

        // Khoá trạng thái: tập xe còn trên bàn + thứ tự MÀU trong bãi + số bộ đã xóa (quyết định rào).
        // Dạng số: bitmask id xe (id < 64) + mỗi màu trong bãi 4 bit (tối đa 15 xe / 14 màu) + số bộ: không tạo chuỗi, băm nhanh, ít RAM hơn nhiều (DFS giữ hàng trăm nghìn khoá).
        // Vượt giới hạn (hiếm: màn > 64 xe...) thì rơi về chuỗi `slow` như trước: vẫn chính xác, chỉ chậm hơn.
        readonly struct StateKey : IEquatable<StateKey>
        {
            readonly ulong board, bank; readonly int sets; readonly string slow;
            public StateKey(ulong board, ulong bank, int sets, string slow) { this.board = board; this.bank = bank; this.sets = sets; this.slow = slow; }
            public bool Equals(StateKey o) => board == o.board && bank == o.bank && sets == o.sets && slow == o.slow;
            public override bool Equals(object obj) => obj is StateKey k && Equals(k);
            public override int GetHashCode() => slow != null ? slow.GetHashCode() : unchecked((int)((board * 0x9E3779B97F4A7C15UL ^ bank * 0xC2B2AE3D27D4EB4FUL) >> 32) + sets);
        }

        sealed class KeyMaker
        {
            readonly Dictionary<string, int> colors = new Dictionary<string, int>();   // tên màu -> 1..14

            public StateKey Make(GameState s)
            {
                ulong board = 0, bank = 0; bool fast = s.Bank.Count <= 15;
                var cars = s.BoardCars;
                for (int i = 0; i < cars.Count && fast; i++)
                    if (cars[i].Id < 64) board |= 1UL << cars[i].Id; else fast = false;
                var bk = s.Bank;
                for (int i = 0; i < bk.Count && fast; i++)
                {
                    if (!colors.TryGetValue(bk[i].Color, out int idx)) colors[bk[i].Color] = idx = colors.Count + 1;
                    if (idx > 15) fast = false; else bank |= (ulong)idx << (4 * i);
                }
                return fast ? new StateKey(board, bank, s.ClearedSets, null) : new StateKey(0, 0, 0, SlowKey(s));
            }

            static string SlowKey(GameState s)
            {
                var sb = new StringBuilder();
                foreach (var c in s.BoardCars.OrderBy(c => c.Id)) sb.Append(c.Id).Append(',');
                sb.Append('|');
                foreach (var c in s.Bank) sb.Append(c.Color).Append(',');
                return sb.Append('|').Append(s.ClearedSets).ToString();
            }
        }

        // Số xe tối thiểu phải có cùng lúc trong bãi (đỉnh, tính cả xe thứ 3 vừa vào trước khi bộ 3 bị xoá, như RunStats.MaxBank)
        // trên mọi lời giải thắng. -1 nếu không giải được hoặc vượt maxNodes. Sao 2 (bãi) khả thi khi kết quả <= starMaxBank; sao 3 luôn khả thi nếu chơi không va chạm.
        // DFS nhớ (trạng thái -> đỉnh thấp nhất đã tới đó), cắt nhánh khi đỉnh hiện tại >= kết quả tốt nhất.
        public static int MinPeakBank(LevelData level, int maxNodes = 500000)
        {
            int best = int.MaxValue, nodes = 0;
            var seen = new Dictionary<StateKey, int>();
            if (!PeakDfs(new GameState(level), 0, ref best, new KeyMaker(), seen, ref nodes, maxNodes)) return -1;
            return best == int.MaxValue ? -1 : best;
        }

        // false = vượt maxNodes.
        static bool PeakDfs(GameState s, int peak, ref int best, KeyMaker km, Dictionary<StateKey, int> seen, ref int nodes, int maxNodes)
        {
            if (s.Status == GameStatus.Won) { best = Math.Min(best, peak); return true; }
            if (s.Status == GameStatus.Lost || peak >= best) return true;
            var key = km.Make(s);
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
                if (!PeakDfs(m.next, m.peak, ref best, km, seen, ref nodes, maxNodes)) return false;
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
