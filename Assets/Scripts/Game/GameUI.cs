using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CarMatch.Core;

namespace CarMatch.Game
{
    // HUD + hộp hướng dẫn + bảng thắng/thua + sảnh + bảng thành tựu. Các tham chiếu do SceneBuilder gán; chữ cố định lấy từ UiText.
    // Hoạt ảnh UI dùng unscaledDeltaTime (không bị chạy chậm khi test đổi Time.timeScale).
    public class GameUI : MonoBehaviour
    {
        [Header("Lớp hiệu ứng (tạo hình ở lúc chạy)")]
        [SerializeField] HighlightMarker guide;
        [SerializeField] TutorialHints hints;     // gợi ý trên bàn (mũi tên, X, huy hiệu rào)
        [SerializeField] BankMeter bankMeter;     // hàng chấm đếm chỗ bãi chờ
        [SerializeField] StarPanel starPanel;     // bảng tiêu chí sao góc trên phải
        [SerializeField] RewardFx reward;
        [Header("HUD")]
        [SerializeField] Text titleText, levelBadge;
        [SerializeField] Button prevButton, nextButton, retryButton;   // nút chỉ có biểu tượng (UiArt.ArrowLeft/ArrowRight/Replay)
        [Header("Hướng dẫn")]
        [SerializeField] GameObject tutorialBox;
        [SerializeField] Text tutorialText;
        [SerializeField] CanvasGroup tutorialContent;
        [SerializeField] RectTransform tutorialPictoPanel, tutorialDots;   // khung hình minh hoạ bên trái + hàng chấm tiến độ
        [SerializeField] TutorialPicto picto;
        [Header("Bảng thông tin lớn (các bước panel)")]
        [SerializeField] GameObject tPanel;
        [SerializeField] RectTransform tpCard, tpContent, tpBg, tpPictoRt, tpDots;
        [SerializeField] Image tpStar;
        [SerializeField] Text tpTitle, tpText, tpPlayLabel;
        [SerializeField] Button tpPrev, tpNext, tpPlay;
        [SerializeField] TutorialPicto tpPicto;
        [Header("Bảng thắng")]
        [SerializeField] GameObject winPanel;
        [SerializeField] Text winTitle, winNextLabel, winRetryLabel;
        [SerializeField] Button winNextButton, winRetryButton;
        [SerializeField] RectTransform winStarsRow;
        [Header("Bảng thua")]
        [SerializeField] GameObject losePanel;
        [SerializeField] Text loseTitle, loseRetryLabel, loseMessage, loseHint;
        [SerializeField] Button loseRetryButton;

        [Header("Sảnh")]
        [SerializeField] GameObject lobbyPanel;
        [SerializeField] Text lobbyTitle, lobbyBest, playLabel, achievementsLabel;
        [SerializeField] Image lobbyCar;
        [SerializeField] Button playButton, achievementsButton;
        [SerializeField] Button levelButtonTemplate;   // nút mẫu (ẩn) nằm trong lưới; Instantiate theo số màn
        [Header("Bảng thành tựu")]
        [SerializeField] GameObject achPanel;
        [SerializeField] Text achTitle, achCount, achCloseLabel;
        [SerializeField] Button achCloseButton;
        [SerializeField] RectTransform achList;
        [SerializeField] GameObject achRowTemplate;
        [Header("Cài đặt âm thanh")]
        [SerializeField] SettingsPanel settings;
        [SerializeField] Button settingsButton, lobbySettingsButton;   // bánh răng ở HUD và ở sảnh
        [Header("Nút Sảnh")]
        [SerializeField] Button lobbyButton, winLobbyButton, loseLobbyButton;   // lobbyButton (HUD) chỉ có biểu tượng nhà
        [SerializeField] Text winLobbyLabel, loseLobbyLabel;

        GameController game;
        Font font;
        int titleBaseSize, loseCount;
        float titleFitW;
        Image[] winStars;
        Coroutine starsRoutine;
        float tutAge, nudgeT;
        string tutLast;
        Vector2 tutBasePos;
        Vector2 tbLayoutFor;
        bool tbHasPicto;
        RectTransform hudBar;
        readonly List<Image> tutDots = new List<Image>(), tpDotImgs = new List<Image>();
        const float PlayGap = 50f;
        float tpAge, tpDir;
        int tpPage, tpCount;
        Vector2 tpLayoutFor;
        int tutDotIndex;
        RectTransform canvasRect;
        readonly List<Button> levelButtons = new List<Button>();
        readonly List<GameObject> achRows = new List<GameObject>();

        public HighlightMarker Guide => guide;
        public TutorialHints Hints => hints;
        public TutorialPicto Picto => picto;
        public BankMeter Meter => bankMeter;
        public StarPanel Stars => starPanel;
        public int TutorialDotCount { get { int n = 0; foreach (var d in tutDots) if (d.gameObject.activeSelf) n++; return n; } }
        public int TutorialDotIndex => tutDotIndex;                 // chấm sáng = bước hiện tại (đếm từ 0)
        public bool PictoVisible => tutorialPictoPanel.gameObject.activeSelf && picto.Kind != "";
        public RewardFx Reward => reward;
        public bool IsLobbyVisible => lobbyPanel.activeSelf;
        public IReadOnlyList<Button> LevelButtons => levelButtons;
        public bool IsWinVisible => winPanel.activeSelf;
        public bool IsLoseVisible => losePanel.activeSelf;
        public bool IsTutorialVisible => tutorialBox.activeSelf;
        // ----- bảng thông tin lớn (test đọc) -----
        public bool IsTutorialPanelVisible => tPanel.activeSelf;
        public string TutorialPanelString => tpText.text;
        public int TutorialPanelPage => tpPage;
        public int TutorialPanelCount => tpCount;
        public bool PanelPrevVisible => tpPrev.gameObject.activeSelf;
        public bool PanelNextVisible => tpNext.gameObject.activeSelf;
        public bool PanelPlayVisible => tpPlay.gameObject.activeSelf;
        public bool PanelStarVisible => tpStar.gameObject.activeSelf;
        public int PanelDotCount { get { int n = 0; foreach (var d in tpDotImgs) if (d.gameObject.activeSelf) n++; return n; } }
        public int TutorialPanelFontSize => tpText.fontSize;
        public bool PanelAboveRewards => tPanel.transform.GetSiblingIndex() > reward.transform.GetSiblingIndex();   // chữ khen/toast vẽ DƯỚI bảng
        public TutorialPicto PanelPicto => tpPicto;
        public RectTransform PanelCard => tpCard;
        public RectTransform PanelPictoBg => tpBg;   // ô nền của hình minh hoạ trong bảng lớn (test kiểm nội dung hình nằm trong ô)
        public RectTransform PanelDots => tpDots;   // hàng chấm trang (con trực tiếp của mặt thẻ); test kiểm nằm trọn trong thẻ
        // Khoảng cách từ mép trên Canvas tới ĐÁY THẬT của hộp hướng dẫn nhỏ (px Canvas): huy hiệu rào (GameController.PlaceBarrierBadge) và test dựa vào đây, không chép số tay.
        public float TutorialBoxBottomFromTop => TutorialBoxRect(IsPortrait).yMax;   // hộp neo + pivot mép trên Canvas; tính từ cỡ thật nên đúng cả khi hộp chưa hiện
        // Hộp hướng dẫn nhỏ to thêm 10% trên màn dọc (điện thoại); màn ngang giữ nguyên. Đổi cỡ rect + chữ, không localScale.
        public const float TutBoxW = 920f, TutBoxH = 150f, TutPortraitScale = 1.1f;
        bool IsPortrait => canvasRect.rect.height > canvasRect.rect.width;
        public float TutorialBoxScale => IsPortrait ? TutPortraitScale : 1f;
        // Rect theo "toạ độ Canvas" của GameController.StarPlacement: x từ GIỮA Canvas (phải dương), y từ MÉP TRÊN (xuống dương).
        public Rect TutorialBoxRect(bool portrait, float canvasW = -1f) { float k = portrait ? TutPortraitScale : 1f, w = BoxWidth(k, canvasW < 0f ? canvasRect.rect.width : canvasW); return new Rect(tutBasePos.x - w * 0.5f, -tutBasePos.y, w, TutBoxH * k); }
        static float BoxWidth(float k, float canvasW) => Mathf.Min(TutBoxW * k, canvasW - 32f);   // điện thoại hẹp (Canvas < 1000): hộp không tràn ra ngoài Canvas
        public Rect BarRect => BarRectFor(-1f);
        // Rect THẬT của thanh HUD; canvasW > 0 = cho Canvas rộng canvasW giả định (camera tính trước khi đổi cỡ): bề rộng thanh = min(1056, canvasW - 24) như GameUI.Update đặt.
        public Rect BarRectFor(float canvasW)
        {
            hudBar ??= (RectTransform)transform.Find("HUD/Bar");
            var r = RectInCanvas(hudBar);
            if (canvasW <= 0f) return r;
            float half = Mathf.Min(1056f, canvasW - 24f) * 0.5f;
            return Rect.MinMaxRect(-half, r.yMin, half, r.yMax);
        }
        // Rect thật của một RectTransform trong toạ độ Canvas (x từ giữa, y từ mép trên), dùng cho bố trí + test.
        readonly Vector3[] corners = new Vector3[4];   // dùng lại: GameController.UpdateStarPanel gọi mỗi khung
        public Rect RectInCanvas(RectTransform rt)
        {
            var c = corners; rt.GetWorldCorners(c);
            Vector2 lo = new Vector2(float.MaxValue, float.MaxValue), hi = new Vector2(float.MinValue, float.MinValue);
            var cr = canvasRect.rect;
            foreach (var w in c) { var l = canvasRect.InverseTransformPoint(w); var p = new Vector2(l.x - cr.center.x, cr.yMax - l.y); lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
            return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }
        public RectTransform TutorialBoxRt => (RectTransform)tutorialBox.transform;      // test: rect thật của hộp / khung picto / chữ / hàng chấm
        public RectTransform TutorialPictoFrame => tutorialPictoPanel;
        public Text TutorialTextUi => tutorialText;
        public RectTransform TutorialDotsRt => tutorialDots;
        public Button PanelPrevButton => tpPrev;
        public Button PanelNextButton => tpNext;
        public Button PanelPlayButton => tpPlay;
        public string TutorialString => tutorialText.text;
        public bool IsAchievementsVisible => achPanel.activeSelf;
        public int AchievementRowCount => achRows.Count;
        public string AchievementsCountString => achCount.text;
        public string AchievementsButtonString => achievementsLabel.text;
        public string LevelBadgeString => levelBadge.text;
        public int WinStarsEarned { get; private set; }     // số sao bảng thắng ĐƯỢC nhận
        public int WinStarsLit { get; private set; }        // số sao đã sáng lên (tăng dần theo hoạt ảnh)
        public string LoseHintString => loseHint.text;
        public int TitleFontSize => titleText.fontSize;
        public bool TitleFits => titleText.preferredWidth <= titleText.rectTransform.rect.width + 1f;
        public int TitleLineCount => titleText.cachedTextGenerator.lineCount;
        public Text TitleText => titleText;
        public SettingsPanel Settings => settings;
        public Button SettingsButton => settingsButton;
        public Button LobbySettingsButton => lobbySettingsButton;

        public void Init(GameController gc)
        {
            game = gc;
            font = titleText.font;   // font do SceneBuilder gán (Baloo 2); RewardFx tạo chữ lúc chạy cũng dùng nó
            canvasRect = (RectTransform)transform;
            // Hình vẽ bằng code: sprite mặc định của Unity hiện vuông khi scene dựng ở batchmode, nên mọi ô 9-slice dùng hình bo góc
            // vẽ bằng code (tên kết thúc "Ring" = viền rỗng); nền sảnh, xe, vòng/sao trang trí gán theo tên.
            foreach (var im in GetComponentsInChildren<Image>(true))
            {
                if (im.type == Image.Type.Sliced) im.sprite = im.name.EndsWith("Ring") ? UiArt.RoundRing : UiArt.Round;
                else if (im.name.StartsWith("DecoCircle")) im.sprite = UiArt.Circle;
                else if (im.name.StartsWith("DecoStar")) im.sprite = UiArt.Star;
            }
            lobbyPanel.GetComponent<Image>().sprite = UiArt.Gradient(UiTheme.BgTop, UiTheme.BgBottom);
            lobbyCar.sprite = UiArt.Car;
            SetIcon(lobbyButton, UiArt.Home); SetIcon(prevButton, UiArt.ArrowLeft); SetIcon(nextButton, UiArt.ArrowRight); SetIcon(retryButton, UiArt.Replay);
            SetIcon(settingsButton, UiArt.Gear); SetIcon(lobbySettingsButton, UiArt.Gear);
            settings.Init(); settingsButton.onClick.AddListener(settings.Open); lobbySettingsButton.onClick.AddListener(settings.Open);
            UiArt.Trophy((RectTransform)achievementsButton.transform.Find("Face/Trophy"), true);
            guide.Init(gc.Config);
            hints.Init(font); picto.Init(font); tpPicto.Init(font); bankMeter.Init(); starPanel.Init(font);
            tpStar.sprite = UiArt.Star;
            SetIcon(tpPrev, UiArt.ArrowLeft); SetIcon(tpNext, UiArt.ArrowRight);
            tpTitle.text = UiText.TutorialPanelTitle; tpPlayLabel.text = UiText.TutorialPlay;
            tpPrev.onClick.AddListener(gc.TutorialPanelPrev); tpNext.onClick.AddListener(gc.TutorialPanelNext); tpPlay.onClick.AddListener(gc.CloseTutorialPanel);
            reward.Init(gc.Config, font);
            reward.ToastAtBottom = () => winPanel.activeSelf || losePanel.activeSelf;
            titleText.resizeTextForBestFit = false;                         // tên màn dài: tự thu cỡ chữ cho vừa 1 dòng (FitTitle)
            titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            titleBaseSize = titleText.fontSize;
            tutBasePos = ((RectTransform)tutorialBox.transform).anchoredPosition;
            winStars = new Image[winStarsRow.childCount];
            for (int i = 0; i < winStars.Length; i++) { winStars[i] = winStarsRow.GetChild(i).GetComponent<Image>(); winStars[i].sprite = UiArt.Star; winStars[i].color = UiTheme.StarOff; }

            playButton.onClick.AddListener(gc.PlayHighest);
            achievementsButton.onClick.AddListener(ShowAchievements);
            achCloseButton.onClick.AddListener(() => achPanel.SetActive(false));
            lobbyButton.onClick.AddListener(gc.ShowLobby);
            winLobbyButton.onClick.AddListener(gc.ShowLobby);
            loseLobbyButton.onClick.AddListener(gc.ShowLobby);
            lobbyTitle.text = UiText.GameName; playLabel.text = UiText.Play;
            winLobbyLabel.text = UiText.Lobby; loseLobbyLabel.text = UiText.Lobby;
            achTitle.text = UiText.AchievementsTitle; achCloseLabel.text = UiText.AchievementsClose;
            levelButtonTemplate.gameObject.SetActive(false);
            achRowTemplate.SetActive(false);
            prevButton.onClick.AddListener(gc.PrevLevel);
            nextButton.onClick.AddListener(() => gc.NextLevel());
            retryButton.onClick.AddListener(gc.Restart);
            winNextButton.onClick.AddListener(gc.NextOrFirst);
            winRetryButton.onClick.AddListener(gc.Restart);
            loseRetryButton.onClick.AddListener(gc.Restart);
            winRetryLabel.text = UiText.Retry; loseRetryLabel.text = UiText.Retry;
            winTitle.text = UiText.WinTitle; loseTitle.text = UiText.LoseTitle; loseMessage.text = UiText.LoseEncourage;
            HidePanels();
            achPanel.SetActive(false);
        }

        static void SetIcon(Button b, Sprite s) => b.transform.Find("Face/Icon").GetComponent<Image>().sprite = s;

        public void ShowLevel(LevelData level, bool hasPrev, bool hasNext)
        {
            lobbyPanel.SetActive(false);
            achPanel.SetActive(false);
            titleText.text = level.name;
            string badgeNew = UiText.LevelBadge(level);
            if (levelBadge.text != badgeNew) { levelBadge.text = badgeNew; var fx = levelBadge.GetComponentInParent<UiFx>(); if (fx != null && isActiveAndEnabled) fx.Bump(); }   // số màn đổi: huy hiệu nảy 1 -> 1.2 -> 1
            FitTitle();
            prevButton.interactable = hasPrev;
            nextButton.interactable = hasNext;
            HidePanels();
        }

        // Thu cỡ chữ tên màn dần từ cỡ gốc cho tới khi vừa chiều rộng ô (1 dòng, không xuống dòng).
        void FitTitle()
        {
            float maxW = titleText.rectTransform.rect.width;
            if (maxW <= 1f) maxW = 460f;
            titleFitW = titleText.rectTransform.rect.width;
            int size = titleBaseSize;
            titleText.fontSize = size;
            while (size > 22 && titleText.preferredWidth > maxW) { size -= 2; titleText.fontSize = size; }
        }

        // Dựng lại sảnh theo tiến trình hiện tại. levelCount public để test thử với số màn giả.
        // shortcut: lưới cố định 5 cột (SceneBuilder), nhiều màn quá sẽ tràn khung, khi đó thêm ScrollRect.
        public void ShowLobby(int levelCount)
        {
            HidePanels();
            SetTutorial(null);
            guide.Hide(); hints.Clear(); bankMeter.Hide(); starPanel.Hide();
            reward.ClearTransient();
            achPanel.SetActive(false);
            lobbyPanel.SetActive(true);
            int unlocked = Progress.Unlocked(levelCount);
            lobbyBest.text = Progress.AllCleared(levelCount) ? UiText.LobbyAllDone : string.Format(UiText.LobbyBestFormat, unlocked);
            achievementsLabel.text = string.Format(UiText.AchievementsButtonFormat, Achievements.UnlockedCount, Achievements.All.Length);

            foreach (var old in levelButtons) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
            levelButtons.Clear();
            for (int i = 0; i < levelCount; i++)
            {
                int idx = i;
                bool open = i < unlocked;
                bool current = open && i == unlocked - 1 && !Progress.AllCleared(levelCount);   // màn đang chơi tới: viền sáng nhấp nháy
                var b = Instantiate(levelButtonTemplate, levelButtonTemplate.transform.parent);
                b.name = "Level" + (i + 1);
                b.gameObject.SetActive(true);
                b.interactable = open;
                UiTheme.Paint(b, !open ? UiTheme.Gray : current ? UiTheme.Green : UiTheme.Blue);
                var face = b.targetGraphic.transform;
                var num = face.Find("Label").GetComponent<Text>();
                num.text = (i + 1).ToString();
                num.gameObject.SetActive(open);                      // màn khoá: KHÔNG số, KHÔNG chữ, chỉ ổ khoá
                var lockIcon = face.Find("Lock").GetComponent<Image>();
                lockIcon.sprite = UiArt.Lock; lockIcon.color = new Color(0.9f, 0.92f, 0.97f, 0.9f);
                lockIcon.gameObject.SetActive(!open);
                b.transform.Find("GlowRing").gameObject.SetActive(current);
                var row = face.Find("Stars");
                row.gameObject.SetActive(open);
                int earned = Progress.Stars(i);
                for (int s = 0; s < row.childCount; s++)
                {
                    var im = row.GetChild(s).GetComponent<Image>();
                    im.sprite = UiArt.Star;
                    im.color = s < earned ? UiTheme.StarOn : new Color(0f, 0f, 0f, 0.28f);
                }
                b.onClick.AddListener(() => game.LoadLevel(idx));
                levelButtons.Add(b);
            }
        }

        // Nút màn `i` chỉ có ổ khoá: ổ khoá hiện, số màn và hàng sao ẩn (test).
        public bool LevelButtonShowsLockOnly(int i)
        {
            var face = levelButtons[i].targetGraphic.transform;
            return face.Find("Lock").gameObject.activeSelf && !face.Find("Label").gameObject.activeSelf && !face.Find("Stars").gameObject.activeSelf;
        }

        // Đọc số sao đang hiện trên nút màn `i` của sảnh (test).
        public int LevelButtonStars(int i)
        {
            var row = levelButtons[i].targetGraphic.transform.Find("Stars");
            int n = 0;
            if (row == null || !row.gameObject.activeSelf) return 0;
            for (int s = 0; s < row.childCount; s++) if (row.GetChild(s).GetComponent<Image>().color.a > 0.9f) n++;
            return n;
        }

        // ----- thành tựu -----

        public void ShowAchievements()
        {
            foreach (var r in achRows) { r.SetActive(false); Destroy(r); }
            achRows.Clear();
            achCount.text = string.Format(UiText.AchievementsCountFormat, Achievements.UnlockedCount, Achievements.All.Length);
            foreach (var id in Achievements.All)
            {
                bool got = Achievements.IsUnlocked(id);
                var row = Instantiate(achRowTemplate, achRowTemplate.transform.parent);
                row.name = "Ach_" + id;
                row.SetActive(true);
                if (got) UiTheme.PaintPlate(row.transform, UiTheme.CreamDeep, UiTheme.CellEdge);
                else UiTheme.PaintPlate(row.transform, new Color(0.91f, 0.89f, 0.84f), new Color(0.81f, 0.78f, 0.71f));
                var face = row.transform.Find("Face");
                UiArt.Trophy((RectTransform)face.Find("Trophy"), got);
                var name = face.Find("Name").GetComponent<Text>();
                var desc = face.Find("Desc").GetComponent<Text>();
                name.text = UiText.AchievementName(id); desc.text = UiText.AchievementDesc(id);
                name.color = got ? UiTheme.Ink : new Color(0.55f, 0.53f, 0.5f);
                desc.color = got ? UiTheme.InkSoft : new Color(0.64f, 0.62f, 0.59f);
                achRows.Add(row);
            }
            achList.anchoredPosition = Vector2.zero;   // cuộn về đầu danh sách
            achPanel.SetActive(true);
        }

        // ----- hướng dẫn -----

        // Hộp hướng dẫn: chữ ngắn + hình minh hoạ `hint` (path | blocked | match3 | bankFull | barrier, rỗng = không hình) + hàng chấm tiến độ.
        // a / b = màu xe được chỉ / màu vật chặn cho hình; blockerIsBarrier: vật chặn là rào.
        public void SetTutorial(string text, int step = 0, int total = 0, string hint = null, Color a = default, Color b = default, bool blockerIsBarrier = false)
        {
            tutorialBox.SetActive(!string.IsNullOrEmpty(text));
            if (text == null) { tutLast = null; picto.Show(null, a, b, false); hints.Clear(); return; }
            tutorialText.text = text;
            bool hasPicto = !string.IsNullOrEmpty(hint) && IsPictoKind(hint);
            tutorialPictoPanel.gameObject.SetActive(hasPicto);
            picto.Show(hasPicto ? hint : null, a, b, blockerIsBarrier);
            LayoutTutorialBox(hasPicto);
            float dk = TutorialBoxScale;
            tutDotIndex = Mathf.Max(0, step - 1);
            while (tutDots.Count < total)
            {
                var d = UiArt.NewImage("Dot", tutorialDots, UiArt.Circle, UiTheme.CreamEdge);
                d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                tutDots.Add(d);
            }
            for (int i = 0; i < tutDots.Count; i++)
            {
                var d = tutDots[i];
                d.gameObject.SetActive(i < total);
                d.rectTransform.anchoredPosition = new Vector2((i - (total - 1) * 0.5f) * 34f * dk, 0f);
                d.color = i < tutDotIndex ? UiTheme.GreenLip : i == tutDotIndex ? UiTheme.Green : UiTheme.CellEdge;   // xong = xanh đậm, đang = xanh nút chính (to + nhịp), chưa = kem đậm
                d.rectTransform.sizeDelta = Vector2.one * (i == tutDotIndex ? 26f : 20f) * dk;
                d.rectTransform.localScale = Vector3.one;
            }
            if (text != tutLast) { tutLast = text; tutAge = 0f; }   // chữ mới: chạy lại hiệu ứng trượt/mờ vào
        }

        // ----- bảng thông tin lớn -----

        // Hiện (hoặc đổi sang) một trang của bảng: hình minh hoạ to (hint rỗng = ngôi sao lớn) + chữ to + hàng chấm trang + mũi tên/nút Chơi.
        // dir = chiều lật (+1 tới, -1 lui, 0 mở mới) để trang trượt vào đúng phía.
        public void SetTutorialPanel(string text, string hint, Color a, Color b, bool blockerIsBarrier, int page, int count, int dir)
        {
            tPanel.SetActive(true);   // vừa bật => UiFx.popIn của thẻ chạy lại
            tpPage = page; tpCount = count; tpDir = dir; tpAge = 0f;
            tpText.text = text;
            bool hasPicto = !string.IsNullOrEmpty(hint) && IsPictoKind(hint);
            tpPictoRt.gameObject.SetActive(hasPicto);
            tpStar.gameObject.SetActive(!hasPicto);
            tpPicto.Show(hasPicto ? hint : null, a, b, blockerIsBarrier);
            bool last = page >= count - 1;
            tpPrev.gameObject.SetActive(count > 1 && page > 0);
            tpNext.gameObject.SetActive(count > 1 && !last);
            tpPlay.gameObject.SetActive(last);
            while (tpDotImgs.Count < count)
            {
                var d = UiArt.NewImage("Dot", tpDots, UiArt.Circle, UiTheme.CreamEdge);
                d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                tpDotImgs.Add(d);
            }
            for (int i = 0; i < tpDotImgs.Count; i++)
            {
                var d = tpDotImgs[i];
                d.gameObject.SetActive(count > 1 && i < count);
                d.rectTransform.anchoredPosition = new Vector2((i - (count - 1) * 0.5f) * 48f, 0f);
                d.color = i == page ? UiTheme.Green : UiTheme.CellEdge;   // đang = màu nút chính, tắt = kem đậm
                d.rectTransform.sizeDelta = Vector2.one * (i == page ? 32f : 24f);
            }
            LayoutTutorialPanel(true);
        }

        public void HideTutorialPanel() { tPanel.SetActive(false); tpPicto.Show(null, default, default, false); }

        // Kích thước + vị trí các phần tử của bảng theo hướng màn hình (dọc: thẻ 900x880, ngang: 1300x640). Toạ độ từ tâm thẻ, y dương lên trên.
        // Thẻ nằm giữa màn; ruy băng (nhô 70px lên trên thẻ) luôn dưới HUD (cao 140); nút "Chơi!" nằm NGOÀI thẻ, cách đáy thẻ PlayGap (chỉ hiện ở trang cuối).
        void LayoutTutorialPanel(bool force)
        {
            var cr = canvasRect.rect;
            if (!force && tpLayoutFor == cr.size) return;
            tpLayoutFor = cr.size;
            bool land = cr.width > cr.height;
            var card = land ? new Vector2(1300f, 640f) : new Vector2(900f, 880f);
            card = new Vector2(Mathf.Min(card.x, cr.width - 40f), Mathf.Min(card.y, cr.height - 440f));
            tpCard.sizeDelta = card;
            // Mọi phần tử đặt theo chiều cao THẬT của thẻ (bị kẹp khi cửa sổ thấp), toạ độ tính từ tâm mặt thẻ (mặt = thẻ trừ lip đáy 12px):
            // từ dưới lên: chấm trang -> chữ -> ô hình; trần = đáy ruy băng (nhô 70px xuống mặt thẻ). Ô hình + chữ co lại cho vừa chỗ còn lại.
            float faceHalf = (card.y - 12f) * 0.5f, arrowD = land ? 110f : 112f;
            float dotsY = -faceHalf + 52f;
            float textH = land ? 110f : 160f, textY = dotsY + 30f + textH * 0.5f;
            float areaTop = faceHalf - 70f - 26f, areaBottom = textY + textH * 0.5f + 20f;
            float py = (areaTop + areaBottom) * 0.5f;
            float bgW = land ? Mathf.Min(860f, card.x - 440f) : Mathf.Min(620f, card.x - 240f);
            float bgH = Mathf.Clamp(areaTop - areaBottom, 120f, land ? 320f : 440f);
            tpBg.anchoredPosition = tpPictoRt.anchoredPosition = tpStar.rectTransform.anchoredPosition = new Vector2(0f, py);
            tpBg.sizeDelta = new Vector2(bgW, bgH);
            tpPictoRt.localScale = Vector3.one * Mathf.Min(1.9f, (bgH - 16f) / 164f, (bgW - 24f) / 320f);
            tpStar.rectTransform.sizeDelta = Vector2.one * Mathf.Min(land ? 250f : 340f, bgH - 30f);
            foreach (var bt in new[] { tpPrev, tpNext })
            {
                var rt = (RectTransform)bt.transform;
                rt.sizeDelta = Vector2.one * arrowD;
                float x = (card.x * 0.5f - arrowD * 0.5f - 14f) * (bt == tpPrev ? -1f : 1f);
                rt.anchoredPosition = new Vector2(x, py);
            }
            tpText.rectTransform.sizeDelta = new Vector2(card.x - 100f, textH);
            tpText.rectTransform.anchoredPosition = new Vector2(0f, textY);
            tpText.fontSize = land ? 72 : 68;
            tpDots.anchoredPosition = new Vector2(0f, dotsY);
            var pr = (RectTransform)tpPlay.transform;
            pr.sizeDelta = land ? new Vector2(520f, 120f) : new Vector2(580f, 140f);
            pr.anchoredPosition = new Vector2(0f, -card.y * 0.5f - PlayGap - pr.sizeDelta.y * 0.5f);
        }

        // Hộp nhỏ: mọi kích thước tính từ hệ số k (1 ngang, 1.1 dọc). Khung picto có lề trên = dưới = trái = Margin; chữ + hàng chấm
        // nằm thành MỘT khối cân giữa vùng còn lại bên phải (và giữa theo chiều dọc mặt thẻ). Hình trong khung do TutorialPicto.Recenter cân giữa.
        const float TutLip = 8f, TutMargin = 10f, TutPictoW = 320f, TutPictoH = 164f, TutFont = 56f, TutTextH = 76f, TutDotsH = 26f, TutBlockGap = 8f;
        void LayoutTutorialBox(bool hasPicto)
        {
            tbHasPicto = hasPicto; tbLayoutFor = canvasRect.rect.size;
            float k = TutorialBoxScale;
            var box = (RectTransform)tutorialBox.transform;
            float w = BoxWidth(k, canvasRect.rect.width);
            box.sizeDelta = new Vector2(w, TutBoxH * k);
            float faceH = TutBoxH * k - TutLip, m = TutMargin * k;
            float s = (faceH - 2f * m) / TutPictoH;                       // hình minh hoạ thiết kế trong 320x164 rồi thu/phóng s (không có chữ cần nét)
            var pf = tutorialPictoPanel;
            pf.anchorMin = pf.anchorMax = pf.pivot = new Vector2(0f, 0.5f);
            pf.sizeDelta = new Vector2(TutPictoW, TutPictoH); pf.localScale = new Vector3(s, s, 1f);
            pf.anchoredPosition = new Vector2(m, 0f);                    // cạnh trái cách mép m, trên/dưới cách mép m (faceH - 2m = chiều cao khung)
            float left = hasPicto ? m + TutPictoW * s + m : m, right = w - m;
            float cx = (left + right) * 0.5f - w * 0.5f;                  // tâm vùng chữ so với tâm hộp
            float block = TutTextH * k + TutBlockGap * k + TutDotsH * k;
            var tr = tutorialText.rectTransform;
            tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(0.5f, 0.5f);
            tr.sizeDelta = new Vector2(right - left, TutTextH * k);
            tr.anchoredPosition = new Vector2(cx, (block - TutTextH * k) * 0.5f);
            tutorialText.fontSize = Mathf.RoundToInt(TutFont * k);
            tutorialDots.anchorMin = tutorialDots.anchorMax = tutorialDots.pivot = new Vector2(0.5f, 0.5f);
            tutorialDots.sizeDelta = new Vector2(300f * k, TutDotsH * k);
            tutorialDots.anchoredPosition = new Vector2(cx, -(block - TutDotsH * k) * 0.5f);
        }

        static bool IsPictoKind(string h) => h == "path" || h == "match3" || h == "bankFull" || h == "blocked" || h == "barrier" || h == "hud";

        // Chạm nhầm xe bị khoá: hộp chữ lắc.
        public void NudgeTutorial() { nudgeT = game.Config.tutorialNudgeTime; }

        void Update()
        {
            if (game == null) return;
            // đổi cỡ cửa sổ / xoay màn hình làm ô tên màn đổi bề rộng: thu chữ lại cho vừa 1 dòng
            var bar = (RectTransform)titleText.transform.parent;   // thanh HUD rộng tối đa 1056 nhưng không rộng hơn Canvas (điện thoại dọc: Canvas chỉ ~980 px)
            float barW = Mathf.Min(1056f, canvasRect.rect.width - 24f);
            if (Mathf.Abs(bar.sizeDelta.x - barW) > 0.5f) { bar.sizeDelta = new Vector2(barW, bar.sizeDelta.y); Canvas.ForceUpdateCanvases(); }
            if (titleText.gameObject.activeInHierarchy && Mathf.Abs(titleText.rectTransform.rect.width - titleFitW) > 1f) FitTitle();
            if (tPanel.activeSelf) UpdateTutorialPanelAnim();
            if (!tutorialBox.activeSelf) return;
            if (canvasRect.rect.size != tbLayoutFor) LayoutTutorialBox(tbHasPicto);   // xoay / đổi cỡ cửa sổ: dọc to thêm 10%
            float dt = Time.unscaledDeltaTime;
            tutAge += dt;
            float k = Ease.OutCubic(tutAge / Mathf.Max(0.01f, game.Config.tutorialTextSlideTime));
            tutorialContent.alpha = k;
            var content = (RectTransform)tutorialContent.transform;
            content.anchoredPosition = new Vector2(0f, TutLip * 0.5f + (1f - k) * -36f);   // +TutLip/2: nội dung (chừa lip đáy 8px) cân giữa MẶT thẻ; gán anchoredPosition làm nội dung về giữa hộp nên phải cộng lại
            float shake = 0f;
            if (nudgeT > 0f)
            {
                nudgeT = Mathf.Max(0f, nudgeT - dt);
                shake = Mathf.Sin(nudgeT * 70f) * 18f * (nudgeT / game.Config.tutorialNudgeTime);
            }
            ((RectTransform)tutorialBox.transform).anchoredPosition = tutBasePos + new Vector2(shake, 0f);
            if (tutDotIndex < tutDots.Count) { float s = 1f + 0.18f * Mathf.Sin(Time.unscaledTime * 6f); tutDots[tutDotIndex].rectTransform.localScale = new Vector3(s, s, 1f); }
        }

        // Trang mới trượt + mờ vào theo chiều lật; ngôi sao lớn nhún nhẹ.
        void UpdateTutorialPanelAnim()
        {
            LayoutTutorialPanel(false);
            tpAge += Time.unscaledDeltaTime;
            float k = Ease.OutCubic(tpAge / 0.18f);   // trang mới trượt 16px + mờ vào trong 180ms
            var grp = tpContent.GetComponent<CanvasGroup>();
            grp.alpha = tpDir == 0f ? 1f : k;
            tpContent.anchoredPosition = new Vector2((1f - k) * 16f * tpDir, 0f);
            if (tpStar.gameObject.activeSelf) { float s = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 4f); tpStar.rectTransform.localScale = new Vector3(s, s, 1f); tpStar.rectTransform.localEulerAngles = new Vector3(0f, 0f, 6f * Mathf.Sin(Time.unscaledTime * 2f)); }

        }

        // Toạ độ màn hình (pixel của camera UI) -> toạ độ Canvas (gốc ở giữa) cho các object neo giữa.
        public Vector2 ScreenToCanvas(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, game.UiCamera, out var local);
            return local;
        }

        // ----- thắng / thua -----

        public void ShowWin(bool isLastLevel, int stars)
        {
            winNextLabel.text = isLastLevel ? UiText.WinRestartFromStart : UiText.WinNext;
            SetTutorial(null);
            winPanel.SetActive(true);
            WinStarsEarned = stars; WinStarsLit = 0;
            foreach (var s in winStars) { s.color = UiTheme.StarOff; s.rectTransform.localScale = Vector3.one; s.rectTransform.localRotation = Quaternion.identity; }
            if (starsRoutine != null) StopCoroutine(starsRoutine);
            starsRoutine = StartCoroutine(StarsRoutine(stars));
            reward.Confetti();
        }

        IEnumerator StarsRoutine(int stars)
        {
            var cfg = game.Config;
            yield return new WaitForSecondsRealtime(0.25f);
            for (int i = 0; i < stars && i < winStars.Length; i++)
            {
                WinStarsLit = i + 1;
                AudioManager.Play(Sfx.StarPop, 1f + 0.12f * i);   // mỗi sao cao hơn sao trước
                var s = winStars[i];
                s.color = UiTheme.StarOn;
                for (float t = 0f; t < cfg.starPopDuration; t += Time.unscaledDeltaTime)
                {
                    float k = t / cfg.starPopDuration;
                    // vọt lên 1.5 rồi nảy về 1
                    float sc = k < 0.55f ? Mathf.Lerp(0f, 1.5f, Ease.OutCubic(k / 0.55f)) : Mathf.Lerp(1.5f, 1f, Ease.InOut((k - 0.55f) / 0.45f));
                    s.rectTransform.localScale = Vector3.one * sc;
                    s.rectTransform.localRotation = Quaternion.Euler(0, 0, (1f - k) * -25f);
                    yield return null;
                }
                s.rectTransform.localScale = Vector3.one; s.rectTransform.localRotation = Quaternion.identity;
                yield return new WaitForSecondsRealtime(Mathf.Max(0f, cfg.starPopInterval - cfg.starPopDuration));
            }
            starsRoutine = null;
        }

        public void ShowLose()
        {
            SetTutorial(null);
            loseHint.text = UiText.LoseHints[loseCount++ % UiText.LoseHints.Length];
            losePanel.SetActive(true);
        }

        public void HidePanels()
        {
            if (starsRoutine != null) { StopCoroutine(starsRoutine); starsRoutine = null; }
            winPanel.SetActive(false); losePanel.SetActive(false);
            if (tPanel != null && tPanel.activeSelf) HideTutorialPanel();
        }
    }
}
