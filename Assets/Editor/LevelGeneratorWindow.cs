using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CarMatch.Core;
using CarMatch.Game;
using UnityEditor;
using UnityEngine;
using static CarMatch.Core.LevelGenerator;

namespace CarMatch.EditorTools
{
    // Menu: Car Match > Tạo màn mới. Sinh màn ngẫu nhiên chắc chắn giải được, xem trước, lưu thành Resources/Levels/level_NN.json.
    public class LevelGeneratorWindow : EditorWindow
    {
        const string LevelsDir = "Assets/Resources/Levels";
        const string ConfigPath = "Assets/Settings/GameConfig.asset";

        string levelName = "Màn mới";
        int width = 5, height = 6, setsPerColor = 1, buses, barriers, walls, seed = 1;
        float lossMin = 30, lossMax = 70;           // %
        string[] paletteNames;
        bool[] picked;
        GenResult result;
        string info;                                 // dòng nguồn của kết quả đang xem (vừa sinh / màn nạp)
        Vector2 scroll;
        GUIStyle mono;

        [MenuItem("Car Match/Tạo màn mới")]
        static void Open() => GetWindow<LevelGeneratorWindow>("Tạo màn mới").minSize = new Vector2(420, 560);

        void OnEnable()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var pal = cfg != null && cfg.palette != null && cfg.palette.Length > 0 ? cfg.palette : GameConfig.DefaultPalette();
            paletteNames = pal.Select(p => p.name).ToArray();
            picked = paletteNames.Select((_, i) => i < 4).ToArray();
        }

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("Preset nhanh", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Giống màn 3")) Preset(5, 6, 4, 0, 1, 0, 10, 40);
                if (GUILayout.Button("Giống màn 5")) Preset(6, 7, 6, 1, 2, 1, 50, 85);
                if (GUILayout.Button("Khó hơn màn 5")) Preset(7, 7, 6, 2, 2, 1, 80, 95);
            }

            EditorGUILayout.Space();
            levelName = EditorGUILayout.TextField("Tên màn", levelName);
            width = Mathf.Max(1, EditorGUILayout.IntField("Rộng", width));
            height = Mathf.Max(1, EditorGUILayout.IntField("Cao", height));
            EditorGUILayout.LabelField("Màu (từ palette GameConfig)");
            for (int row = 0; row < paletteNames.Length; row += 5)
                using (new EditorGUILayout.HorizontalScope())
                    for (int i = row; i < Mathf.Min(row + 5, paletteNames.Length); i++)
                        picked[i] = GUILayout.Toggle(picked[i], paletteNames[i], "Button");
            setsPerColor = Mathf.Max(1, EditorGUILayout.IntField("Số bộ 3 mỗi màu", setsPerColor));
            buses = Mathf.Max(0, EditorGUILayout.IntField("Xe buýt (dài 3)", buses));
            barriers = Mathf.Max(0, EditorGUILayout.IntField("Rào (mở được)", barriers));
            walls = Mathf.Max(0, EditorGUILayout.IntField("Tường (vĩnh viễn)", walls));
            EditorGUILayout.LabelField($"Thua ngẫu nhiên mong muốn: {lossMin:0}% - {lossMax:0}%");
            EditorGUILayout.MinMaxSlider(ref lossMin, ref lossMax, 0, 100);
            using (new EditorGUILayout.HorizontalScope())
            {
                seed = EditorGUILayout.IntField("Seed", seed);
                if (GUILayout.Button("Seed mới", GUILayout.Width(80))) seed = Random.Range(1, 1000000);
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Sinh màn", GUILayout.Height(30))) DoGenerate();

            if (result != null)
            {
                EditorGUILayout.Space();
                if (!string.IsNullOrEmpty(result.Error)) EditorGUILayout.HelpBox(result.Error, MessageType.Error);
                else
                {
                    if (!string.IsNullOrEmpty(result.Note)) EditorGUILayout.HelpBox(result.Note, MessageType.Warning);
                    EditorGUILayout.LabelField(info, EditorStyles.boldLabel);
                    mono ??= new GUIStyle(EditorStyles.textArea) { font = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New", "Menlo" }, 14), wordWrap = false };
                    EditorGUILayout.TextArea(ToAscii(result.Level), mono);
                    EditorGUILayout.LabelField($"Giải được: {(result.Solution != null ? "CÓ, " + result.Solution.Count + " bước" : "KHÔNG")}");
                    EditorGUILayout.LabelField($"MinPeakBank (bãi nhiều nhất trên đường thắng tốt nhất): {result.MinPeakBank}");
                    EditorGUILayout.LabelField($"Thua ngẫu nhiên: {result.RandomLossRate * 100:0.#}%");
                    EditorGUILayout.LabelField($"Chơi tham lam (xe id nhỏ nhất): {(result.GreedyLoses ? "THUA" : "THẮNG")}");
                    if (result.Attempts > 0) EditorGUILayout.LabelField($"Số lần thử: {result.Attempts}");
                }
            }

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(result == null || result.Level == null))
                if (GUILayout.Button("Lưu thành level_NN.json", GUILayout.Height(26))) Save();
            if (GUILayout.Button("Mở khoá mọi màn (để chơi thử)")) Unlock();
            if (GUILayout.Button("Nạp màn có sẵn để xem số liệu")) LoadExisting();
            EditorGUILayout.EndScrollView();
        }

        void Preset(int w, int h, int colorCount, int bus, int barrier, int wall, float lo, float hi)
        {
            width = w; height = h; buses = bus; barriers = barrier; walls = wall; setsPerColor = 1; lossMin = lo; lossMax = hi;
            for (int i = 0; i < picked.Length; i++) picked[i] = i < colorCount;
            GUI.FocusControl(null);
        }

        void DoGenerate()
        {
            var settings = new GenSettings
            {
                width = width, height = height, setsPerColor = setsPerColor, buses = buses, barriers = barriers, walls = walls,
                name = levelName, id = NextLevelNumber(),
                colors = paletteNames.Where((_, i) => picked[i]).ToArray(),
            };
            EditorUtility.DisplayProgressBar("Tạo màn mới", "Đang sinh và giải thử...", 0.5f);
            try { result = Generate(settings, seed, 400, lossMin / 100f, lossMax / 100f); }
            finally { EditorUtility.ClearProgressBar(); }
            info = $"Màn sinh ra (seed {seed}), sẽ lưu thành level_{settings.id:00}.json";
            if (result.Error == null) Debug.Log($"[LevelGenerator] seed {seed}: giải {result.Solution.Count} bước, thua ngẫu nhiên {result.RandomLossRate * 100:0.#}%, MinPeakBank {result.MinPeakBank}, {result.Attempts} lần thử.");
        }

        static int NextLevelNumber()
        {
            int max = 0;
            if (Directory.Exists(LevelsDir))
                foreach (var f in Directory.GetFiles(LevelsDir, "level_*.json"))
                    if (int.TryParse(Path.GetFileNameWithoutExtension(f).Substring("level_".Length), out int n)) max = Mathf.Max(max, n);
            return max + 1;
        }

        void Save()
        {
            int n = NextLevelNumber();
            string path = $"{LevelsDir}/level_{n:00}.json";
            if (File.Exists(path) && !EditorUtility.DisplayDialog("Ghi đè?", $"{path} đã tồn tại. Ghi đè?", "Ghi đè", "Huỷ")) return;
            result.Level.id = n;
            Directory.CreateDirectory(LevelsDir);
            File.WriteAllText(path, ToJson(result.Level), new UTF8Encoding(false));
            AssetDatabase.Refresh();
            Debug.Log($"[LevelGenerator] Đã lưu {Path.GetFullPath(path)} (id {n}). Bấm 'Mở khoá mọi màn' rồi Play để chơi thử.");
            EditorUtility.DisplayDialog("Đã lưu", $"{path}\n\nBấm 'Mở khoá mọi màn (để chơi thử)' rồi Play để chơi màn {n}.", "OK");
        }

        // Màn mới là màn cuối nên bị khoá tới khi thắng màn trước; đặt tiến trình = 99 (Progress.Unlocked tự kẹp theo số màn).
        static void Unlock()
        {
            PlayerPrefs.SetInt(CarMatch.Game.Progress.Key, 99);
            PlayerPrefs.Save();
            Debug.Log($"[LevelGenerator] PlayerPrefs {CarMatch.Game.Progress.Key} = 99: mọi màn đã mở.");
        }

        void LoadExisting()
        {
            string file = EditorUtility.OpenFilePanel("Chọn level_*.json", LevelsDir, "json");
            if (string.IsNullOrEmpty(file)) return;
            var level = LevelLoader.Parse(File.ReadAllText(file));
            var errors = LevelValidator.Validate(level);
            if (errors.Count > 0) { result = new GenResult { Error = string.Join("\n", errors) }; return; }
            EditorUtility.DisplayProgressBar("Tạo màn mới", "Đang phân tích...", 0.5f);
            try
            {
                var sol = LevelSolver.Solve(level, 200000);
                result = new GenResult
                {
                    Level = level, Solution = sol, MinPeakBank = LevelSolver.MinPeakBank(level, 500000),
                    RandomLossRate = LevelSolver.RandomLossRate(level, 200, 12345), GreedyLoses = !LevelSolver.PlayGreedyMinId(level),
                };
            }
            finally { EditorUtility.ClearProgressBar(); }
            info = $"Màn có sẵn: {Path.GetFileName(file)} ({level.name})";
        }
    }
}
