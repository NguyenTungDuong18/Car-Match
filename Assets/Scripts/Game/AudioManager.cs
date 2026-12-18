using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CarMatch.Game
{
    // Mỗi giá trị = một file Assets/Resources/Audio/Sfx/<snake_case>.wav (TapExit -> tap_exit). Tạo file bằng Art/Audio/make_sfx.py.
    public enum Sfx { TapExit, Blocked, Hit, Park, Match, BarrierOpen, BarrierHit, UiClick, UiLocked, PanelOpen, Page, StarFail, Warn, Combo, StarPop, Win, Lose, Toast }

    // Nhạc nền (1 AudioSource lặp) + hiệu ứng (nhóm 8 AudioSource xoay vòng). Gắn bằng code ở GameController.Awake, KHÔNG DontDestroyOnLoad.
    // API tĩnh an toàn khi chưa có instance (không làm gì). Âm lượng lưu PlayerPrefs, Progress.Reset không xoá. Dùng thời gian unscaled (test chạy timeScale 20).
    public class AudioManager : MonoBehaviour
    {
        public const string MusicKey = "carmatch.vol.music", SfxKey = "carmatch.vol.sfx";
        const int Voices = 8;
        const float MinGap = 0.05f, DuckLevel = 0.25f, DefaultMusic = 0.35f;
        // Chạy test (batchmode) hoặc đặt CARMATCH_MUTE=1: tắt hẳn loa (AudioListener.volume = 0), không bật nhạc; PlayCount/LastPlayed vẫn đếm.
        static bool Silent => Application.isBatchMode || System.Environment.GetEnvironmentVariable("CARMATCH_MUTE") == "1";

        static AudioManager inst;
        static readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();   // nạp 1 lần, giữ tới hết phiên
        static AudioClip bgm;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { inst = null; clips.Clear(); bgm = null; prefsDirty = false; }

        AudioSource music;
        bool silent;
        AudioSource[] voices;
        float musicVol, sfxVol, duckLeft, duck = 1f;
        int nextVoice;
        readonly Dictionary<Sfx, float> lastAt = new Dictionary<Sfx, float>();
        readonly Dictionary<Sfx, int> counts = new Dictionary<Sfx, int>();

        public static float MusicVolume
        {
            get => inst != null ? inst.musicVol : PlayerPrefs.GetFloat(MusicKey, DefaultMusic);
            set { value = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MusicKey, value); Persist(); if (inst != null) inst.musicVol = value; }
        }

        public static float SfxVolume
        {
            get => inst != null ? inst.sfxVol : PlayerPrefs.GetFloat(SfxKey, 0.8f);
            set { value = Mathf.Clamp01(value); PlayerPrefs.SetFloat(SfxKey, value); Persist(); if (inst != null) inst.sfxVol = value; }
        }

        // PlayerPrefs.Save() trên WebGL ghi lại IndexedDB: kéo thanh trượt = hàng trăm lần ghi. Có instance thì gộp lại, ghi 1 lần khi ngừng chỉnh 0.5s (Update) / khi tắt-ẩn trang; không có thì ghi ngay.
        static bool prefsDirty;
        static float prefsChangedAt;
        static void Persist()
        {
            if (inst == null) { PlayerPrefs.Save(); return; }
            prefsDirty = true; prefsChangedAt = Time.unscaledTime;
        }
        static void FlushPrefs() { if (!prefsDirty) return; prefsDirty = false; PlayerPrefs.Save(); }

        public static void Play(Sfx id, float pitch = 1f) { if (inst != null) inst.PlayInternal(id, pitch); }

        // Hạ nhạc nền trong `seconds` giây (nhạc thắng/thua nghe rõ), sau đó tự lên lại.
        public static void Duck(float seconds) { if (inst != null) inst.duckLeft = Mathf.Max(inst.duckLeft, seconds); }

        // ----- chỉ cho test -----
        public static bool Exists => inst != null;
        public static int PlayCount(Sfx id) => inst != null && inst.counts.TryGetValue(id, out var n) ? n : 0;
        public static Sfx? LastPlayed { get; private set; }
        public static bool MusicPlaying => inst != null && inst.music != null && inst.music.clip != null && (inst.silent || inst.music.isPlaying);   // im lặng: coi như đang "phát" (nguồn không bật)
        public static float MusicSourceVolume => inst != null && inst.music != null ? inst.music.volume : 0f;
        public static float MusicTarget => inst != null ? inst.musicVol * inst.duck : 0f;

        void Awake()
        {
            inst = this;
            LastPlayed = null;
            musicVol = PlayerPrefs.GetFloat(MusicKey, DefaultMusic);
            sfxVol = PlayerPrefs.GetFloat(SfxKey, 0.8f);
            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) { voices[i] = gameObject.AddComponent<AudioSource>(); voices[i].playOnAwake = false; }
            if (bgm == null) bgm = Resources.Load<AudioClip>("Audio/Music/bgm");
            music = gameObject.AddComponent<AudioSource>();
            music.clip = bgm; music.loop = true; music.playOnAwake = false; music.volume = 0f;
            silent = Silent;
            if (silent) AudioListener.volume = 0f;
            else if (bgm != null) music.Play();   // WebGL: trình duyệt chỉ bật âm sau lần chạm đầu tiên, Unity tự mở lại AudioContext lúc đó
        }

        void OnDestroy() { FlushPrefs(); if (inst == this) inst = null; }
        void OnApplicationPause(bool paused) { if (paused) FlushPrefs(); }   // trình duyệt ẩn tab / điện thoại tắt màn hình: đảm bảo đã lưu

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (prefsDirty && Time.unscaledTime - prefsChangedAt > 0.5f) FlushPrefs();
            if (duckLeft > 0f) duckLeft -= dt;
            duck = Mathf.MoveTowards(duck, duckLeft > 0f ? DuckLevel : 1f, dt * 2f);
            music.volume = Mathf.MoveTowards(music.volume, musicVol * duck, dt * 2f);   // chuyển mượt, không tiếng tách khi kéo thanh
        }

        void PlayInternal(Sfx id, float pitch)
        {
            float now = Time.unscaledTime;
            if (lastAt.TryGetValue(id, out var last) && now - last < MinGap) return;
            lastAt[id] = now;
            counts[id] = (counts.TryGetValue(id, out var n) ? n : 0) + 1;
            LastPlayed = id;
            if (!clips.TryGetValue(id, out var clip) || clip == null) clips[id] = clip = Resources.Load<AudioClip>("Audio/Sfx/" + FileName(id));
            if (clip == null || sfxVol <= 0f || silent) return;
            if (id == Sfx.TapExit || id == Sfx.Park || id == Sfx.UiClick) pitch *= Random.Range(0.95f, 1.05f);   // âm lặp nhiều: lệch nhẹ cho đỡ máy móc
            var src = voices[nextVoice]; nextVoice = (nextVoice + 1) % Voices;   // xoay vòng: cắt âm cũ nhất khi hết kênh
            src.clip = clip; src.pitch = pitch; src.volume = sfxVol; src.Play();
        }

        // TapExit -> tap_exit
        static string FileName(Sfx id)
        {
            var s = id.ToString(); var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++) { if (i > 0 && char.IsUpper(s[i])) sb.Append('_'); sb.Append(char.ToLowerInvariant(s[i])); }
            return sb.ToString();
        }
    }
}
