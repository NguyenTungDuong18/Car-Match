using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CarMatch.Core
{
    // Sinh màn ngẫu nhiên nhưng CHẮC CHẮN giải được (C# thuần, không phụ thuộc UnityEditor, dùng được cả trong test).
    // Cách làm: đặt xe/rào ngẫu nhiên -> LevelValidator -> LevelSolver.Solve (phải ra lời giải) -> đo độ khó
    // (tỉ lệ thua khi chạm ngẫu nhiên) -> giữ ứng viên đầu tiên nằm trong khoảng độ khó mong muốn.
    public static class LevelGenerator
    {
        public class GenSettings
        {
            public int width = 5, height = 6;
            public string[] colors = { "Red", "Blue", "Green", "Yellow" };   // tên trong GameConfig.palette
            public int setsPerColor = 1;     // số bộ 3 xe mỗi màu
            public int buses;                // số xe dài 3 (còn lại dài 2)
            public int barriers;             // rào mở được (opensAfter 1..2)
            public int walls;                // tường vĩnh viễn (opensAfter 0)
            public int bankSize = 7;
            public string name = "Màn mới";
            public int id = 6;
        }

        public class GenResult
        {
            public LevelData Level;
            public List<int> Solution;       // thứ tự id xe chạm để thắng
            public int MinPeakBank;          // số xe nhiều nhất phải nằm cùng lúc trong bãi trên đường thắng tốt nhất
            public float RandomLossRate;     // 0..1
            public bool GreedyLoses;         // chạm xe ra được có id nhỏ nhất thì thua?
            public int Attempts;             // số ứng viên đã thử
            public string Error;             // khác rỗng = thất bại (Level = null)
            public string Note;              // ghi chú (ví dụ: không đạt khoảng độ khó, đã lấy ứng viên gần nhất)
        }

        const int SolveNodes = 200000, LossGames = 200, LossSeed = 12345, LayoutRetries = 300, PlaceTries = 80;

        public static GenResult Generate(GenSettings s, int seed, int maxAttempts = 400, float targetLossMin = -1f, float targetLossMax = 2f)
        {
            var err = CheckSettings(s);
            if (err != null) return new GenResult { Error = err };

            var rng = new System.Random(seed);
            var specs = BuildSpecs(s, rng);
            int totalSets = s.colors.Distinct().Count() * s.setsPerColor;

            LevelData best = null; List<int> bestSol = null; float bestLoss = 0, bestDist = float.MaxValue;
            int attempts = 0;
            while (attempts < maxAttempts)
            {
                attempts++;
                var level = TryLayout(s, rng, specs, totalSets);
                if (level == null || LevelValidator.Validate(level).Count > 0) continue;
                if (!RelaxedSolvable(level)) continue;   // kẹt cứng dù bãi vô hạn = chắc chắn không giải được, bỏ sớm, đỡ tốn bộ giải

                float loss = LevelSolver.RandomLossRate(level, LossGames, LossSeed);
                float dist = loss < targetLossMin ? targetLossMin - loss : loss > targetLossMax ? loss - targetLossMax : 0f;
                if (dist >= bestDist) continue;              // không tốt hơn ứng viên giải được đang giữ: khỏi giải
                var sol = LevelSolver.Solve(level, SolveNodes);
                if (sol == null) continue;
                best = level; bestSol = sol; bestLoss = loss; bestDist = dist;
                if (dist == 0f) break;
            }

            if (best == null)
                return new GenResult { Attempts = attempts, Error = $"Không sinh được màn giải được sau {attempts} lần thử. Thử lưới to hơn hoặc ít xe/rào/tường hơn." };

            return new GenResult
            {
                Level = best,
                Solution = bestSol,
                RandomLossRate = bestLoss,
                MinPeakBank = LevelSolver.MinPeakBank(best, 300000),
                GreedyLoses = !LevelSolver.PlayGreedyMinId(best),
                Attempts = attempts,
                Note = bestDist > 0f
                    ? $"Không có ứng viên nào thua ngẫu nhiên trong {targetLossMin * 100:0}-{targetLossMax * 100:0}% sau {attempts} lần; lấy ứng viên giải được gần nhất ({bestLoss * 100:0.#}%). Thử Seed mới hoặc nới khoảng."
                    : null
            };
        }

        // Giải "lỏng": bãi vô hạn (bankSize 1000), chạm lần lượt mọi xe ra được. Kết quả không phụ thuộc thứ tự (xe đã rời bàn chỉ làm đường thoáng thêm,
        // bộ 3 xoá càng nhiều rào càng mở). Không thắng được ở đây = chắc chắn không giải được với bãi thật; thắng được thì còn phải qua LevelSolver (bãi 7 chỗ).
        static bool RelaxedSolvable(LevelData level)
        {
            int bank = level.bankSize;
            level.bankSize = 1000;
            try { return LevelSolver.PlayGreedyMinId(level); }
            finally { level.bankSize = bank; }
        }

        static string CheckSettings(GenSettings s)
        {
            if (s == null) return "Thiếu thiết lập";
            if (s.width <= 0 || s.height <= 0) return "Rộng/Cao phải > 0";
            if (s.colors == null || s.colors.Length == 0 || s.colors.Any(string.IsNullOrEmpty)) return "Chọn ít nhất 1 màu";
            if (s.colors.Distinct().Count() != s.colors.Length) return "Màu bị trùng";
            if (s.setsPerColor < 1) return "Số bộ mỗi màu phải >= 1";
            if (s.buses < 0 || s.barriers < 0 || s.walls < 0) return "Số xe buýt/rào/tường không được âm";
            if (s.bankSize <= 0) return "bankSize phải > 0";
            int cars = s.colors.Length * s.setsPerColor * GameState.MatchCount;
            if (s.buses > cars) return $"Xe buýt ({s.buses}) nhiều hơn tổng số xe ({cars})";
            int need = cars * 2 + s.buses + s.barriers + s.walls;
            if (need > s.width * s.height)
                return $"Cần {need} ô (xe + rào + tường) nhưng lưới {s.width}x{s.height} chỉ có {s.width * s.height} ô. Làm lưới to hơn hoặc bớt xe/rào/tường.";
            return null;
        }

        // Danh sách (màu, độ dài) của mọi xe; buýt gán ngẫu nhiên.
        static List<(string color, int len)> BuildSpecs(GenSettings s, System.Random rng)
        {
            var list = new List<(string, int)>();
            foreach (var c in s.colors)
                for (int i = 0; i < s.setsPerColor * GameState.MatchCount; i++) list.Add((c, 2));
            foreach (int i in Enumerable.Range(0, list.Count).OrderBy(_ => rng.Next()).Take(s.buses)) list[i] = (list[i].Item1, 3);
            return list;
        }

        static T[] Shuffle<T>(IEnumerable<T> src, System.Random rng)
        {
            var a = src.ToArray();
            for (int i = a.Length - 1; i > 0; i--) { int j = rng.Next(i + 1); (a[i], a[j]) = (a[j], a[i]); }
            return a;
        }

        // Đặt xe ngẫu nhiên (buýt trước cho dễ nhét), rồi rào/tường vào ô trống. null = không nhét được sau LayoutRetries lần.
        static LevelData TryLayout(GenSettings s, System.Random rng, List<(string color, int len)> specs, int totalSets)
        {
            var order = specs.OrderByDescending(p => p.len).ToList();
            for (int retry = 0; retry < LayoutRetries; retry++)
            {
                var occ = new bool[s.width, s.height];
                var cars = new List<CarData>();
                bool ok = true;
                foreach (var (color, len) in order)
                {
                    CarData placed = null;
                    var step = Vector2Int.zero;
                    for (int t = 0; t < PlaceTries && placed == null; t++)
                    {
                        var dir = (Direction)rng.Next(4);
                        step = Directions.Step(dir);
                        int x = rng.Next(s.width), y = rng.Next(s.height);
                        if (Fits(occ, s, x, y, step, len)) placed = new CarData { x = x, y = y, dir = dir.ToString(), length = len, color = color };
                    }
                    if (placed == null) { ok = false; break; }
                    for (int k = 0; k < len; k++) occ[placed.x + step.x * k, placed.y + step.y * k] = true;
                    cars.Add(placed);
                }
                if (!ok) continue;

                var free = new List<Vector2Int>();
                for (int x = 0; x < s.width; x++) for (int y = 0; y < s.height; y++) if (!occ[x, y]) free.Add(new Vector2Int(x, y));
                int blocks = s.barriers + s.walls;
                if (free.Count < blocks) continue;
                var cells = Shuffle(free, rng);
                var obstacles = new List<ObstacleData>();
                for (int i = 0; i < blocks; i++)
                    obstacles.Add(new ObstacleData { x = cells[i].x, y = cells[i].y, opensAfter = i < s.barriers ? 1 + rng.Next(Math.Min(2, totalSets)) : 0 });

                var level = new LevelData
                {
                    id = s.id, name = s.name, width = s.width, height = s.height, bankSize = s.bankSize,
                    isTutorial = false, tutorialSteps = new TutorialStep[0],
                    cars = Shuffle(cars, rng),                 // id xe không gom theo màu
                    obstacles = obstacles.ToArray(),
                };
                return level;
            }
            return null;
        }

        static bool Fits(bool[,] occ, GenSettings s, int x, int y, Vector2Int step, int len)
        {
            for (int k = 0; k < len; k++)
            {
                int cx = x + step.x * k, cy = y + step.y * k;
                if (cx < 0 || cx >= s.width || cy < 0 || cy >= s.height || occ[cx, cy]) return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- hiển thị / lưu

        static char ColorLetter(string color)
        {
            switch (color)
            {
                case "Brown": return 'N';
                case "Pink": return 'K';
                default: return string.IsNullOrEmpty(color) ? '?' : char.ToUpperInvariant(color[0]);
            }
        }

        // Vẽ lưới bằng chữ, hàng trên cùng = y lớn nhất. Mỗi ô 2 ký tự: [chữ màu][mũi tên ở đầu xe].
        // Rào mở được = số bộ cần xóa, tường vĩnh viễn = '#', ô trống = '.'.
        public static string ToAscii(LevelData level)
        {
            var cell = new string[level.width, level.height];
            foreach (var c in level.cars)
            {
                if (!Directions.TryParse(c.dir, out var d)) continue;
                var st = Directions.Step(d);
                char arrow = d == Direction.Up ? '^' : d == Direction.Down ? 'v' : d == Direction.Left ? '<' : '>';
                for (int k = 0; k < c.length; k++)
                {
                    int x = c.x + st.x * k, y = c.y + st.y * k;
                    if (x >= 0 && x < level.width && y >= 0 && y < level.height)
                        cell[x, y] = ColorLetter(c.color).ToString() + (k == c.length - 1 ? arrow : ' ');
                }
            }
            foreach (var o in level.obstacles ?? new ObstacleData[0])
                if (o.x >= 0 && o.x < level.width && o.y >= 0 && o.y < level.height)
                    cell[o.x, o.y] = (o.opensAfter <= 0 ? "#" : o.opensAfter.ToString()) + " ";
            var sb = new StringBuilder();
            for (int y = level.height - 1; y >= 0; y--)
            {
                for (int x = 0; x < level.width; x++) sb.Append(cell[x, y] ?? ". ").Append(' ');
                sb.AppendLine();
            }
            var legend = level.cars.Select(c => c.color).Where(c => !string.IsNullOrEmpty(c)).Distinct().Select(c => $"{ColorLetter(c)}={c}");
            sb.Append("Mũi tên = đầu xe. ").Append(string.Join(" ", legend)).Append(" | số = rào mở sau N bộ, # = tường");
            return sb.ToString();
        }

        // JSON cùng định dạng level_0N.json hiện có (đọc lại được bằng LevelLoader.Parse).
        public static string ToJson(LevelData l)
        {
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine($"  \"id\": {l.id},");
            sb.AppendLine($"  \"name\": \"{(l.name ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"")}\",");
            sb.AppendLine($"  \"width\": {l.width},");
            sb.AppendLine($"  \"height\": {l.height},");
            sb.AppendLine($"  \"bankSize\": {l.bankSize},");
            sb.AppendLine("  \"isTutorial\": false,");
            sb.AppendLine("  \"tutorialSteps\": [],");
            sb.AppendLine("  \"cars\": [");
            for (int i = 0; i < l.cars.Length; i++)
            {
                var c = l.cars[i];
                sb.AppendLine($"    {{ \"x\": {c.x}, \"y\": {c.y}, \"dir\": \"{c.dir}\", \"length\": {c.length}, \"color\": \"{c.color}\" }}{(i < l.cars.Length - 1 ? "," : "")}");
            }
            var obs = l.obstacles ?? new ObstacleData[0];
            sb.AppendLine(obs.Length > 0 ? "  ]," : "  ]");
            if (obs.Length > 0)
            {
                sb.AppendLine("  \"obstacles\": [");
                for (int i = 0; i < obs.Length; i++)
                    sb.AppendLine($"    {{ \"x\": {obs[i].x}, \"y\": {obs[i].y}, \"opensAfter\": {obs[i].opensAfter} }}{(i < obs.Length - 1 ? "," : "")}");
                sb.AppendLine("  ]");
            }
            sb.Append("}");
            return sb.ToString();
        }
    }
}
