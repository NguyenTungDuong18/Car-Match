using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CarMatch.Core
{
    public static class LevelLoader
    {
        // Ném ArgumentException nếu JSON hỏng.
        public static LevelData Parse(string json)
        {
            var level = JsonUtility.FromJson<LevelData>(json);
            if (level == null) throw new ArgumentException("JSON rỗng hoặc không đọc được");
            level.Normalize();
            return level;
        }

        // Đọc Resources/Levels/*.json theo thứ tự tên file; màn lỗi bị log và bỏ qua.
        public static IReadOnlyList<LevelData> LoadAllFromResources()
        {
            var result = new List<LevelData>();
            var assets = Resources.LoadAll<TextAsset>("Levels").OrderBy(a => a.name, StringComparer.Ordinal);
            foreach (var asset in assets)
            {
                try
                {
                    var level = Parse(asset.text);
                    var errors = LevelValidator.Validate(level);
                    if (errors.Count > 0)
                    {
                        Debug.LogError($"[LevelLoader] {asset.name}: {string.Join("; ", errors)}");
                        continue;
                    }
                    result.Add(level);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[LevelLoader] {asset.name}: {e.Message}");
                }
            }
            return result;
        }
    }
}
