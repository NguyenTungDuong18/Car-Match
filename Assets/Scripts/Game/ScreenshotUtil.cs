using System.Collections;
using System.IO;
using UnityEngine;

namespace CarMatch.Game
{
    // Chụp 3D + UI ra PNG kích thước tùy ý (render cả 2 camera vào RenderTexture). Dùng cho test/ảnh duyệt.
    public static class ScreenshotUtil
    {
        public static IEnumerator Capture(GameController gc, string path, int w, int h, float settleSeconds = 0f)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            gc.MainCamera.targetTexture = rt;
            gc.UiCamera.targetTexture = rt;
            if (settleSeconds > 0f) yield return new WaitForSecondsRealtime(settleSeconds);   // để UI đang trượt (ngón tay, vòng sáng) kịp bám theo kích thước mới
            yield return null;
            yield return null;
            yield return null;   // WaitForEndOfFrame treo trong batchmode test; RT đã chứa khung hình trước
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            gc.MainCamera.targetTexture = null;
            gc.UiCamera.targetTexture = null;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
            yield return null;
        }
    }
}
