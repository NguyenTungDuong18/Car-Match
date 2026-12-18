using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using CarMatch.Core;
using CarMatch.Game;
using UnityEditor;
using UnityEngine;

namespace CarMatch.EditorTools
{
    // Xuất MỌI số liệu của các màn + mọi thông số GameConfig ra docs/level_stats.csv và docs/LEVEL_STATS.md.
    // Menu: Car Match > Xuất số liệu màn. Dòng lệnh (đóng Unity trước):
    //   Unity.exe -batchmode -quit -projectPath "<project>" -executeMethod CarMatch.EditorTools.LevelStatsExporter.Export [-statsOut "<thư mục>"]
    // Mọi số đều do code tính (LevelSolver, GameState), không gõ tay.
    public static class LevelStatsExporter
    {
        const string ConfigPath = "Assets/Settings/GameConfig.asset";
        const int RandomGames = 1000, RandomSeed = 12345;
        const int SolverNodes = 200000, PeakNodes = 2000000;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        class Row
        {
            public LevelData L;
            public int Cells, TotalCars, Colors, Exitable, Blocked, Perm;
            public Dictionary<string, int> ByColor = new Dictionary<string, int>();
            public Dictionary<int, int> ByLength = new Dictionary<int, int>();
            public Dictionary<Direction, int> ByDir = new Dictionary<Direction, int>();
            public float Density;
            public string Barriers;
            public bool Solvable, SolutionWins;
            public List<int> Solution;
            public int SolutionPeak, MinPeak, Spare;
            public float LossRate;
            public bool GreedyWins, Star3;
            public int BestStars;
            public HashSet<int> ExitableIds = new HashSet<int>();
        }

        [MenuItem("Car Match/Xuất số liệu màn")]
        public static void Export()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs"));
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-statsOut") outDir = Path.GetFullPath(args[i + 1]);
            Directory.CreateDirectory(outDir);

            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (config == null) throw new Exception("Không đọc được " + ConfigPath);
            var levels = LevelLoader.LoadAllFromResources();
            int files = Resources.LoadAll<TextAsset>("Levels").Length;
            if (levels.Count == 0 || levels.Count != files) throw new Exception($"Chỉ đọc được {levels.Count}/{files} màn (xem Console)");

            var rows = levels.Select(l => Analyze(l, config)).ToList();
            File.WriteAllText(Path.Combine(outDir, "level_stats.csv"), BuildCsv(rows, config), new UTF8Encoding(true));
            File.WriteAllText(Path.Combine(outDir, "LEVEL_STATS.md"), BuildMarkdown(rows, config), new UTF8Encoding(false));
            Debug.Log($"[LevelStatsExporter] Đã xuất {rows.Count} màn vào {outDir} (level_stats.csv, LEVEL_STATS.md)");
        }

        static Row Analyze(LevelData l, GameConfig cfg)
        {
            var r = new Row { L = l, Cells = l.width * l.height, TotalCars = l.cars.Length };
            foreach (var c in l.cars)
            {
                r.ByColor[c.color] = r.ByColor.TryGetValue(c.color, out int n) ? n + 1 : 1;
                r.ByLength[c.length] = r.ByLength.TryGetValue(c.length, out n) ? n + 1 : 1;
                Directions.TryParse(c.dir, out var d);
                r.ByDir[d] = r.ByDir.TryGetValue(d, out n) ? n + 1 : 1;
            }
            r.Colors = r.ByColor.Count;
            r.Density = 100f * l.cars.Sum(c => c.length) / r.Cells;
            r.Perm = l.obstacles.Count(o => o.opensAfter <= 0);
            r.Barriers = string.Join(" ; ", l.obstacles.Select(o => $"{o.x},{o.y}:{o.opensAfter}"));

            var s0 = new GameState(l);
            foreach (var c in s0.BoardCars) if (s0.CanExit(c.Id)) r.ExitableIds.Add(c.Id);
            r.Exitable = r.ExitableIds.Count;
            r.Blocked = r.TotalCars - r.Exitable;

            r.Solution = LevelSolver.Solve(l, SolverNodes);
            r.Solvable = r.Solution != null;
            if (r.Solvable)
            {
                var g = new GameState(l);
                foreach (int id in r.Solution)
                {
                    var t = g.TryTap(id);
                    if (t.Outcome != TapOutcome.Exited) { r.SolutionPeak = -1; break; }
                    r.SolutionPeak = Math.Max(r.SolutionPeak, t.BankOrderAfter.Length + t.Matched.Count);
                }
                r.SolutionWins = g.Status == GameStatus.Won;
            }
            r.MinPeak = LevelSolver.MinPeakBank(l, PeakNodes);
            r.Spare = r.MinPeak < 0 ? -1 : l.bankSize - r.MinPeak;
            r.LossRate = 100f * LevelSolver.RandomLossRate(l, RandomGames, RandomSeed);
            r.GreedyWins = LevelSolver.PlayGreedyMinId(l);
            // Chơi hoàn hảo không va chạm lần nào (BlockedTaps = 0) nên sao 3 luôn đạt được; sao 2 cần MinPeakBank <= ngưỡng bãi của màn.
            int bankLimit = l.starMaxBank >= 0 ? l.starMaxBank : cfg.starMaxBank;
            r.Star3 = r.MinPeak >= 0 && r.MinPeak <= bankLimit;
            r.BestStars = r.MinPeak < 0 ? 0 : r.MinPeak <= bankLimit ? 3 : 2;
            return r;
        }

        // ---------------- CSV ----------------

        static string Csv(string s) => s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        static string F(float v) => v.ToString("0.##", Inv);
        static string YesNo(bool b) => b ? "có" : "không";

        static List<string> ColorOrder(IEnumerable<Row> rows, GameConfig cfg)
        {
            var seen = new HashSet<string>(rows.SelectMany(r => r.ByColor.Keys));
            var order = cfg.palette.Select(p => p.name).Where(seen.Contains).ToList();
            order.AddRange(seen.Where(c => !order.Contains(c)).OrderBy(c => c, StringComparer.Ordinal));
            return order;
        }

        static string BuildCsv(List<Row> rows, GameConfig cfg)
        {
            var colors = ColorOrder(rows, cfg);
            var lengths = rows.SelectMany(r => r.ByLength.Keys).Distinct().OrderBy(x => x).ToList();
            var dirs = new[] { Direction.Up, Direction.Down, Direction.Left, Direction.Right };
            var h = new List<string> { "id", "tên", "rộng", "cao", "số ô", "bankSize", "là màn hướng dẫn", "số bước hướng dẫn", "tổng số xe", "số màu" };
            h.AddRange(colors.Select(c => "số xe " + c));
            h.AddRange(lengths.Select(n => "số xe dài " + n));
            h.AddRange(dirs.Select(d => "số xe hướng " + d));
            h.AddRange(new[] { "mật độ (ô xe / số ô, %)", "số rào", "số rào vĩnh viễn", "danh sách rào (x,y:opensAfter)",
                "số xe ra được ngay lúc đầu", "số xe bị chặn lúc đầu", "giải được", "độ dài lời giải", "lời giải (id xe)",
                "đỉnh bãi của lời giải tìm được", "MinPeakBank", "chỗ trống dư (bankSize - MinPeakBank)",
                $"RandomLossRate ({RandomGames} ván, seed {RandomSeed}, %)", "chơi tham lam id nhỏ nhất", "3 sao khả thi (MinPeakBank <= starMaxBank)" });

            var sb = new StringBuilder();
            sb.Append(string.Join(",", h.Select(Csv))).Append("\r\n");
            foreach (var r in rows)
            {
                var l = r.L;
                var v = new List<string> { l.id.ToString(), l.name, l.width.ToString(), l.height.ToString(), r.Cells.ToString(), l.bankSize.ToString(),
                    YesNo(l.isTutorial), l.tutorialSteps.Length.ToString(), r.TotalCars.ToString(), r.Colors.ToString() };
                v.AddRange(colors.Select(c => (r.ByColor.TryGetValue(c, out int n) ? n : 0).ToString()));
                v.AddRange(lengths.Select(n => (r.ByLength.TryGetValue(n, out int k) ? k : 0).ToString()));
                v.AddRange(dirs.Select(d => (r.ByDir.TryGetValue(d, out int k) ? k : 0).ToString()));
                v.AddRange(new[] { F(r.Density), l.obstacles.Length.ToString(), r.Perm.ToString(), r.Barriers,
                    r.Exitable.ToString(), r.Blocked.ToString(), YesNo(r.Solvable && r.SolutionWins), (r.Solution?.Count ?? 0).ToString(),
                    r.Solution == null ? "" : string.Join("-", r.Solution), r.SolutionPeak.ToString(), r.MinPeak.ToString(), r.Spare.ToString(),
                    F(r.LossRate), r.GreedyWins ? "thắng" : "thua", YesNo(r.Star3) });
                sb.Append(string.Join(",", v.Select(Csv))).Append("\r\n");
            }
            return sb.ToString();
        }

        // ---------------- Markdown ----------------

        static string Md(string s) => (s ?? "").Replace("|", "\\|").Replace("\r", "").Replace("\n", " ");

        static string Arrow(Direction d) => d == Direction.Up ? "^" : d == Direction.Down ? "v" : d == Direction.Left ? "<" : ">";

        // Mã màu ngắn duy nhất: tiền tố ngắn nhất (>= 1 ký tự) không trùng màu khác.
        static Dictionary<string, string> ColorCodes(IEnumerable<string> colors)
        {
            var all = colors.Distinct().ToList();
            var map = new Dictionary<string, string>();
            foreach (var c in all)
            {
                int n = 1;
                while (n < c.Length && all.Any(o => o != c && o.StartsWith(c.Substring(0, n), StringComparison.OrdinalIgnoreCase))) n++;
                map[c] = c.Substring(0, n);
            }
            return map;
        }

        static string BuildMap(Row r, Dictionary<string, string> code)
        {
            var l = r.L;
            var cell = new string[l.width, l.height];
            for (int i = 0; i < l.cars.Length; i++)
            {
                var c = l.cars[i];
                Directions.TryParse(c.dir, out var d);
                var car = new Car(i, new Vector2Int(c.x, c.y), d, c.length, c.color);
                foreach (var p in car.Cells()) cell[p.x, p.y] = code[c.color] + i + (p == car.Nose ? Arrow(d) : "");
            }
            foreach (var o in l.obstacles) cell[o.x, o.y] = o.opensAfter <= 0 ? "##" : "#" + o.opensAfter;
            int w = 3;
            for (int x = 0; x < l.width; x++) for (int y = 0; y < l.height; y++) if (cell[x, y] != null) w = Math.Max(w, cell[x, y].Length);
            var sb = new StringBuilder();
            for (int y = l.height - 1; y >= 0; y--)
            {
                var line = new StringBuilder($"y={y} ");
                for (int x = 0; x < l.width; x++) line.Append((cell[x, y] ?? ".").PadRight(w + 1));
                sb.AppendLine(line.ToString().TrimEnd());
            }
            sb.Append("    ");
            for (int x = 0; x < l.width; x++) sb.Append(("x" + x).PadRight(w + 1));
            return sb.ToString().TrimEnd();
        }

        static string BuildMarkdown(List<Row> rows, GameConfig cfg)
        {
            var sb = new StringBuilder();
            var code = ColorCodes(rows.SelectMany(r => r.ByColor.Keys));
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", Inv);
            sb.AppendLine("# Số liệu các màn chơi Car Match");
            sb.AppendLine();
            sb.AppendLine($"Xuất lúc: **{now}**. File này và `level_stats.csv` (mở bằng Excel, UTF-8) do code sinh tự động, không sửa tay. Mọi số do `GameState`, `LevelSolver` và `GameConfig.asset` tính ra.");
            sb.AppendLine();
            sb.AppendLine("Xuất lại: menu **Car Match > Xuất số liệu màn** trong Unity Editor, hoặc dòng lệnh (đóng Unity trước):");
            sb.AppendLine();
            sb.AppendLine("```");
            sb.AppendLine("\"C:\\Program Files\\Unity\\Hub\\Editor\\6000.6.7f1\\Editor\\Unity.exe\" -batchmode -quit -projectPath \"C:\\Users\\Admin\\Downloads\\Car Match\" -executeMethod CarMatch.EditorTools.LevelStatsExporter.Export -statsOut \"C:\\Users\\Admin\\Downloads\\Car Match\\docs\" -logFile stats.log");
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("Giải thích các chỉ số chính:");
            sb.AppendLine();
            sb.AppendLine("- **MinPeakBank**: số xe ít nhất phải cùng có mặt trong bãi chờ (tính cả xe thứ 3 vừa vào trước khi bộ 3 bị xoá) trên MỌI lời giải thắng. Càng nhỏ càng dễ. `-1` = không giải được hoặc vượt giới hạn tìm kiếm.");
            sb.AppendLine("- **Chỗ trống dư** = `bankSize - MinPeakBank`: người chơi giỏi nhất còn dư bao nhiêu chỗ.");
            sb.AppendLine($"- **Thua ngẫu nhiên**: tỉ lệ thua khi mỗi lượt chạm ngẫu nhiên một xe ra được ({RandomGames} ván, seed {RandomSeed}).");
            sb.AppendLine("- **Tham lam id nhỏ nhất**: luôn chạm xe ra được có id nhỏ nhất.");
            sb.AppendLine("- **Mật độ**: tổng số ô các xe chiếm / số ô lưới.");
            sb.AppendLine();

            sb.AppendLine("## Tổng quan");
            sb.AppendLine();
            sb.AppendLine("| Màn | Tên | Lưới | Bãi | Xe | Màu | Rào (vĩnh viễn) | Mật độ % | Ra được ngay | Lời giải (nước) | MinPeakBank | Chỗ dư | Thua ngẫu nhiên % | Tham lam | 3 sao khả thi | Sao tối đa |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var r in rows)
            {
                var l = r.L;
                sb.AppendLine($"| {l.id} | {Md(l.name)} | {l.width}x{l.height} | {l.bankSize} | {r.TotalCars} | {r.Colors} | {l.obstacles.Length} ({r.Perm}) | {F(r.Density)} | {r.Exitable}/{r.TotalCars} | " +
                              $"{(r.Solution == null ? "không giải được" : r.Solution.Count.ToString())} | {r.MinPeak} | {r.Spare} | {F(r.LossRate)} | {(r.GreedyWins ? "thắng" : "thua")} | {YesNo(r.Star3)} | {r.BestStars} |");
            }
            sb.AppendLine();
            sb.AppendLine("Mã màu trong bản đồ: " + string.Join(", ", code.Select(kv => $"`{kv.Value}` = {kv.Key}")) + ".");
            sb.AppendLine();

            foreach (var r in rows)
            {
                var l = r.L;
                sb.AppendLine($"## Màn {l.id}: {Md(l.name)}");
                sb.AppendLine();
                sb.AppendLine($"Lưới {l.width}x{l.height} ({r.Cells} ô), bãi chờ {l.bankSize} chỗ, {r.TotalCars} xe, {r.Colors} màu ({string.Join(", ", r.ByColor.Select(kv => kv.Key + " " + kv.Value))}), " +
                              $"màn hướng dẫn: {YesNo(l.isTutorial)} ({l.tutorialSteps.Length} bước).");
                sb.AppendLine();
                sb.AppendLine("Bản đồ (số = id xe, mũi tên = hướng mũi xe, `#n` = rào mở sau n bộ 3, `##` = rào vĩnh viễn):");
                sb.AppendLine();
                sb.AppendLine("```");
                sb.AppendLine(BuildMap(r, code));
                sb.AppendLine("```");
                sb.AppendLine();
                sb.AppendLine("| Id | Màu | Ô đuôi | Hướng | Dài | Ra được ngay? |");
                sb.AppendLine("|---|---|---|---|---|---|");
                for (int i = 0; i < l.cars.Length; i++)
                {
                    var c = l.cars[i];
                    sb.AppendLine($"| {i} | {c.color} | ({c.x},{c.y}) | {c.dir} | {c.length} | {YesNo(r.ExitableIds.Contains(i))} |");
                }
                sb.AppendLine();
                if (l.obstacles.Length > 0)
                {
                    sb.AppendLine("| Rào | Ô | Mở sau (bộ 3) |");
                    sb.AppendLine("|---|---|---|");
                    for (int i = 0; i < l.obstacles.Length; i++)
                    {
                        var o = l.obstacles[i];
                        sb.AppendLine($"| {i + 1} | ({o.x},{o.y}) | {(o.opensAfter <= 0 ? "0 (vĩnh viễn)" : o.opensAfter.ToString())} |");
                    }
                    sb.AppendLine();
                }
                sb.AppendLine("Kết quả solver:");
                sb.AppendLine();
                sb.AppendLine($"- Giải được: **{YesNo(r.Solvable)}**; chạy lại lời giải bằng `GameState` thì {(r.Solvable && r.SolutionWins ? "THẮNG" : "KHÔNG thắng")}.");
                sb.AppendLine($"- Lời giải DFS ({r.Solution?.Count ?? 0} nước): `{(r.Solution == null ? "-" : string.Join("-", r.Solution))}`; đỉnh bãi của lời giải này: {r.SolutionPeak}.");
                sb.AppendLine($"- MinPeakBank = **{r.MinPeak}**, chỗ trống dư = {r.Spare}, 3 sao khả thi: {YesNo(r.Star3)} (cần MinPeakBank <= {(l.starMaxBank >= 0 ? l.starMaxBank : cfg.starMaxBank)}, vì chơi không va chạm lần nào thì tiêu chí va chạm luôn đạt).");
                sb.AppendLine($"- Xe ra được ngay lúc đầu: {r.Exitable}, bị chặn: {r.Blocked}. Mật độ {F(r.Density)} %.");
                sb.AppendLine($"- Thua khi chơi ngẫu nhiên: {F(r.LossRate)} %; chơi tham lam id nhỏ nhất: {(r.GreedyWins ? "thắng" : "thua")}.");
                sb.AppendLine($"- Theo hướng: " + string.Join(", ", new[] { Direction.Up, Direction.Down, Direction.Left, Direction.Right }.Select(d => d + " " + (r.ByDir.TryGetValue(d, out int k) ? k : 0))) +
                              "; theo độ dài: " + string.Join(", ", r.ByLength.OrderBy(kv => kv.Key).Select(kv => $"dài {kv.Key}: {kv.Value}")) + ".");
                sb.AppendLine();
            }

            sb.AppendLine("## Công thức sao");
            sb.AppendLine();
            sb.AppendLine($"`RunStats.Stars(maxBank, maxBlocked)` (`Assets/Scripts/Core/Achievements.cs`): mỗi sao một tiêu chí, số sao = 1 + số tiêu chí đạt. Ngưỡng mặc định lấy từ `GameConfig`: `starMaxBank` = {cfg.starMaxBank}, `starMaxBlocked` = {cfg.starMaxBlocked}; mỗi màn có thể ghi đè bằng `starMaxBank` / `starMaxBlocked` trong JSON (-1 hoặc thiếu = dùng mặc định).");
            sb.AppendLine();
            sb.AppendLine("| Sao | Tiêu chí |");
            sb.AppendLine("|---|---|");
            sb.AppendLine("| 1 | thắng màn |");
            sb.AppendLine($"| 2 | bãi chờ đông nhất (`MaxBank`) <= {cfg.starMaxBank} xe |");
            sb.AppendLine($"| 3 | số lần chạm vào xe bị chặn / va chạm (`BlockedTaps`) <= {cfg.starMaxBlocked} lần |");
            sb.AppendLine();
            sb.AppendLine("`MaxBank` tính cả xe thứ 3 vừa vào trước khi bộ 3 bị xoá, cùng cách tính với `MinPeakBank`, nên cột \"Sao tối đa\" ở bảng tổng quan = sao cao nhất mà người chơi hoàn hảo (không chạm xe bị chặn) đạt được.");
            sb.AppendLine();

            sb.AppendLine("## Thông số GameConfig.asset");
            sb.AppendLine();
            sb.AppendLine($"Đọc từ `{ConfigPath}` bằng reflection (tên field, giá trị, tooltip). Các nhóm theo `[Header]` trong `GameConfig.cs`.");
            AppendConfig(sb, cfg);
            return sb.ToString();
        }

        static void AppendConfig(StringBuilder sb, GameConfig cfg)
        {
            string header = null;
            var fields = typeof(GameConfig).GetFields(BindingFlags.Public | BindingFlags.Instance).OrderBy(f => f.MetadataToken);
            foreach (var f in fields)
            {
                var h = f.GetCustomAttribute<HeaderAttribute>();
                if (h != null || header == null)
                {
                    header = h?.header ?? "(không nhóm)";
                    sb.AppendLine();
                    sb.AppendLine($"### {Md(header)}");
                    sb.AppendLine();
                    sb.AppendLine("| Tên | Giá trị | Mô tả |");
                    sb.AppendLine("|---|---|---|");
                }
                var tip = f.GetCustomAttribute<TooltipAttribute>()?.tooltip ?? "";
                sb.AppendLine($"| `{f.Name}` | {Md(Format(f.GetValue(cfg)))} | {Md(tip)} |");
            }
        }

        static string Format(object v)
        {
            switch (v)
            {
                case null: return "(null)";
                case float x: return x.ToString("0.####", Inv);
                case double d: return d.ToString("0.####", Inv);
                case Color c: return FormattableString.Invariant($"RGBA({c.r:0.##}, {c.g:0.##}, {c.b:0.##}, {c.a:0.##}) #{ColorUtility.ToHtmlStringRGB(c)}");
                case ColorEntry e: return $"{e.name} = {Format(e.color)}";
                case UnityEngine.Object o: return o.name + " (" + o.GetType().Name + ")";
                case string s: return s;
                case System.Collections.IEnumerable list: return string.Join("; ", list.Cast<object>().Select(Format));
                default: return Convert.ToString(v, Inv);
            }
        }
    }
}
