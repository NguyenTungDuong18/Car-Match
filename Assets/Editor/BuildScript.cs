using System.Diagnostics;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace CarMatch.EditorTools
{
    // Build WebGL ra Builds/WebGL (không nén -> chạy được trên GitHub Pages/itch.io không cần cấu hình server).
    // Dòng lệnh: Unity.exe -batchmode -projectPath ... -buildTarget WebGL -executeMethod CarMatch.EditorTools.BuildScript.BuildWebGL -quit -logFile build.log
    public static class BuildScript
    {
        public const int InitialMemoryMB = 64, MaximumMemoryMB = 512;

        [MenuItem("CarMatch/Build WebGL")]
        public static void BuildWebGL()
        {
            if (!System.IO.File.Exists(SceneBuilder.ScenePath)) SceneBuilder.Rebuild();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            // Tên file = băm nội dung (WebGL.<hash>.data/wasm/framework.js): bản mới có URL mới -> không bao giờ trộn .data mới với .wasm/.framework.js cũ còn trong cache HTTP (GitHub Pages max-age 600s)
            // hay IndexedDB (đây là nguyên nhân văng game ngay sau mỗi lần đẩy bản mới). Vì vậy giữ dataCaching = true: khoá cache theo URL nên luôn đúng phiên bản.
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.dataCaching = true;
            // Bộ nhớ: khởi đầu đủ cho phiên chơi bình thường (tránh nhiều lần memory.grow = sao chép bộ nhớ, đỉnh RAM gấp đôi trên Safari iOS);
            // trần 512 MB (trần 2048 MB bắt trình duyệt giữ chỗ địa chỉ quá lớn: Chrome Android 32-bit / iOS cũ không cấp được -> không khởi động nổi).
            PlayerSettings.WebGL.initialMemorySize = InitialMemoryMB;
            PlayerSettings.WebGL.maximumMemorySize = MaximumMemoryMB;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.geometricMemoryGrowthStep = 0.2f;
            UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.DiskSize;   // wasm nhỏ hơn = biên dịch nhanh hơn + ít RAM lúc khởi động trên điện thoại; game nhẹ CPU nên chậm chút không đáng kể
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.template = "PROJECT:CarMatch";   // Assets/WebGLTemplates/CarMatch: giới hạn devicePixelRatio trên điện thoại

            var sw = Stopwatch.StartNew();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.ScenePath },
                locationPathName = "Builds/WebGL",
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            sw.Stop();
            var s = report.summary;
            UnityEngine.Debug.Log($"[BuildScript] WebGL: {s.result}, {s.totalErrors} lỗi, {sw.Elapsed.TotalSeconds:F0}s, {s.totalSize / 1048576.0:F1} MB -> {s.outputPath}");
            if (s.result != BuildResult.Succeeded && UnityEngine.Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
