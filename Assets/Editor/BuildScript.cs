using System.Diagnostics;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace CarMatch.EditorTools
{
    // Build WebGL ra Builds/WebGL (không nén -> chạy được trên GitHub Pages/itch.io không cần cấu hình server).
    // Dòng lệnh: Unity.exe -batchmode -projectPath ... -buildTarget WebGL -executeMethod CarMatch.EditorTools.BuildScript.BuildWebGL -quit -logFile build.log
    public static class BuildScript
    {
        [MenuItem("CarMatch/Build WebGL")]
        public static void BuildWebGL()
        {
            if (!System.IO.File.Exists(SceneBuilder.ScenePath)) SceneBuilder.Rebuild();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.dataCaching = true;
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
