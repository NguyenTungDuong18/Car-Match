using UnityEditor;
using UnityEngine;

namespace CarMatch.EditorTools
{
    // Cài đặt import cho Assets/Resources/Audio/**: hiệu ứng ngắn = Decompress On Load, nhạc nền = Compressed In Memory; Vorbis 0.5; Load In Background.
    // Dùng AssetPostprocessor để mọi máy clone về đều import giống nhau (không phụ thuộc file .meta tự chỉnh tay).
    public class AudioImportSettings : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            bool music = assetPath.Contains("/Music/");
            var s = new AudioImporterSampleSettings
            {
                loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad,
                compressionFormat = AudioCompressionFormat.Vorbis,
                quality = 0.5f,
                sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
                preloadAudioData = !music,   // nhạc nạp nền, hiệu ứng nạp sẵn để phát không trễ
            };
            ai.defaultSampleSettings = s;
            ai.forceToMono = true;
            ai.loadInBackground = true;
        }
    }
}
