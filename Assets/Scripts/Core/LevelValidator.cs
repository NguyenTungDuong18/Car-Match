using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CarMatch.Core
{
    public static class LevelValidator
    {
        static readonly string[] AdvanceModes = { "tap", "exit", "blocked", "match", "barrier", "none" };
        static readonly string[] PointModes = { "car", "bank", "barrier", "none" };

        // Danh sách rỗng = màn hợp lệ.
        public static List<string> Validate(LevelData level)
        {
            var errors = new List<string>();
            if (level == null) { errors.Add("Level null"); return errors; }
            if (level.width <= 0 || level.height <= 0) errors.Add($"width/height phải > 0 (hiện {level.width}x{level.height})");
            if (level.bankSize <= 0) errors.Add("bankSize phải > 0");
            if (level.starMaxBank < -1 || level.starMaxBlocked < -1) errors.Add("starMaxBank/starMaxBlocked phải >= -1 (-1 = dùng GameConfig)");
            var cars = level.cars ?? new CarData[0];

            var occupied = new Dictionary<Vector2Int, int>();
            for (int i = 0; i < cars.Length; i++)
            {
                var c = cars[i];
                if (!Directions.TryParse(c.dir, out var dir)) { errors.Add($"Xe {i}: dir sai '{c.dir}'"); continue; }
                if (c.length <= 0) { errors.Add($"Xe {i}: length phải > 0"); continue; }
                if (string.IsNullOrEmpty(c.color)) errors.Add($"Xe {i}: thiếu color");
                var step = Directions.Step(dir);
                for (int k = 0; k < c.length; k++)
                {
                    var cell = new Vector2Int(c.x, c.y) + step * k;
                    if (cell.x < 0 || cell.x >= level.width || cell.y < 0 || cell.y >= level.height)
                    { errors.Add($"Xe {i}: ô {cell} nằm ngoài lưới"); continue; }
                    if (occupied.TryGetValue(cell, out int other)) errors.Add($"Xe {i} chồng ô {cell} với xe {other}");
                    else occupied[cell] = i;
                }
            }

            var obstacles = level.obstacles ?? new ObstacleData[0];
            int totalSets = cars.Count(c => !string.IsNullOrEmpty(c.color)) / GameState.MatchCount;
            var barrierCells = new HashSet<Vector2Int>();
            for (int i = 0; i < obstacles.Length; i++)
            {
                var o = obstacles[i];
                var cell = new Vector2Int(o.x, o.y);
                if (cell.x < 0 || cell.x >= level.width || cell.y < 0 || cell.y >= level.height) errors.Add($"Rào {i}: ô {cell} nằm ngoài lưới");
                else if (occupied.TryGetValue(cell, out int car)) errors.Add($"Rào {i}: ô {cell} trùng xe {car}");
                else if (!barrierCells.Add(cell)) errors.Add($"Rào {i}: ô {cell} trùng rào khác");
                if (o.opensAfter < 0) errors.Add($"Rào {i}: opensAfter phải >= 0 (hiện {o.opensAfter})");
                else if (o.opensAfter > totalSets) errors.Add($"Rào {i}: opensAfter {o.opensAfter} lớn hơn tổng số bộ 3 của màn ({totalSets})");
            }

            foreach (var g in cars.Where(c => !string.IsNullOrEmpty(c.color)).GroupBy(c => c.color))
                if (g.Count() % GameState.MatchCount != 0)
                    errors.Add($"Màu '{g.Key}' có {g.Count()} xe, không chia hết cho {GameState.MatchCount}");

            if (level.tutorialSteps != null)
                for (int i = 0; i < level.tutorialSteps.Length; i++)
                {
                    var s = level.tutorialSteps[i];
                    if (!AdvanceModes.Contains(s.advanceOn)) errors.Add($"tutorialSteps[{i}]: advanceOn sai '{s.advanceOn}'");
                    if (s.highlightCar >= cars.Length) errors.Add($"tutorialSteps[{i}]: highlightCar {s.highlightCar} không tồn tại");
                    if (!string.IsNullOrEmpty(s.pointAt) && !PointModes.Contains(s.pointAt)) errors.Add($"tutorialSteps[{i}]: pointAt sai '{s.pointAt}'");
                    else if (s.PointTarget == "car" && (s.highlightCar < 0 || s.highlightCar >= cars.Length)) errors.Add($"tutorialSteps[{i}]: pointAt car cần highlightCar hợp lệ");
                    else if (s.PointTarget == "barrier" && !obstacles.Any(o => o.x == s.barrierX && o.y == s.barrierY)) errors.Add($"tutorialSteps[{i}]: pointAt barrier nhưng ô ({s.barrierX},{s.barrierY}) không có rào");
                    if (s.lockToHighlight && s.highlightCar < 0) errors.Add($"tutorialSteps[{i}]: lockToHighlight cần highlightCar >= 0");
                }
            return errors;
        }
    }
}
