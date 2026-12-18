using UnityEngine;
using UnityEngine.UI;

namespace CarMatch.Game
{
    // Bảng Cài đặt kiểu bảng gỗ: 2 thanh trượt âm lượng (Nhạc nền / Âm thanh) + nút tắt/bật tiếng nhanh + nút Đóng.
    // Cây phần tử do SceneBuilder.BuildSettingsUi dựng (field gán bằng SetRef theo tên). Kéo thanh trượt = đổi và lưu ngay (AudioManager.MusicVolume/SfxVolume).
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] Image board, musicIcon, sfxIcon, musicMuteIcon, sfxMuteIcon;
        [SerializeField] Slider musicSlider, sfxSlider;
        [SerializeField] Button musicMute, sfxMute, closeButton;
        [SerializeField] Text title, musicLabel, sfxLabel, closeLabel;

        float lastTick, musicBefore = 0.5f, sfxBefore = 0.8f;   // âm lượng trước khi tắt tiếng (bật lại thì trả về mức này)

        public bool IsOpen => gameObject.activeSelf;
        public Slider MusicSlider => musicSlider;
        public Slider SfxSlider => sfxSlider;
        public Button MusicMuteButton => musicMute;
        public Button SfxMuteButton => sfxMute;
        public Button CloseButton => closeButton;
        public bool MusicMuteShowsOff => musicMuteIcon.sprite == UiArt.SpeakerOff;
        public RectTransform Board => (RectTransform)board.transform;

        public void Init()
        {
            board.sprite = UiArt.WoodBoard;
            musicIcon.sprite = UiArt.Note; sfxIcon.sprite = UiArt.Speaker;
            title.text = UiText.SettingsTitle; musicLabel.text = UiText.SettingsMusic; sfxLabel.text = UiText.SettingsSfx; closeLabel.text = UiText.SettingsClose;
            musicSlider.onValueChanged.AddListener(v => { AudioManager.MusicVolume = v; Refresh(); });
            sfxSlider.onValueChanged.AddListener(v =>
            {
                AudioManager.SfxVolume = v; Refresh();
                if (Time.unscaledTime - lastTick > 0.12f) { lastTick = Time.unscaledTime; AudioManager.Play(Sfx.UiClick); }   // nghe thử mức mới (chặn lặp khi đang kéo)
            });
            musicMute.onClick.AddListener(() => ToggleMute(musicSlider, ref musicBefore));
            sfxMute.onClick.AddListener(() => ToggleMute(sfxSlider, ref sfxBefore));
            closeButton.onClick.AddListener(Close);
            gameObject.SetActive(false);
        }

        public void Open()
        {
            gameObject.SetActive(true);   // vừa bật => popIn + fadeIn chạy lại
            Refresh();
            AudioManager.Play(Sfx.PanelOpen);
        }

        public void Close() { gameObject.SetActive(false); }

        void ToggleMute(Slider s, ref float before)
        {
            if (s.value > 0.001f) { before = s.value; s.value = 0f; }
            else s.value = Mathf.Max(0.05f, before);
        }

        // Kéo giá trị từ AudioManager vào thanh trượt (không phát sự kiện) + đổi biểu tượng loa gạch chéo khi = 0.
        void Refresh()
        {
            musicSlider.SetValueWithoutNotify(AudioManager.MusicVolume);
            sfxSlider.SetValueWithoutNotify(AudioManager.SfxVolume);
            musicMuteIcon.sprite = musicSlider.value <= 0.001f ? UiArt.SpeakerOff : UiArt.Speaker;
            sfxMuteIcon.sprite = sfxSlider.value <= 0.001f ? UiArt.SpeakerOff : UiArt.Speaker;
        }
    }
}
