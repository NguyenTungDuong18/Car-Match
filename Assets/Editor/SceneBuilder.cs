using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using CarMatch.Game;

namespace CarMatch.EditorTools
{
    // Dựng lại Assets/Scenes/Main.unity từ đầu. Gọi: menu CarMatch/Rebuild Main Scene
    // hoặc: Unity.exe -batchmode -projectPath ... -executeMethod CarMatch.EditorTools.SceneBuilder.Rebuild -quit
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        const string ConfigPath = "Assets/Settings/GameConfig.asset";
        const string MatPath = "Assets/Materials/CarBase.mat";
        const int UiLayer = 5;

        static Font font;
        static Sprite roundSprite;

        [MenuItem("CarMatch/Rebuild Main Scene")]
        public static void Rebuild()
        {
            var cfg = EnsureConfig();
            font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Baloo2.ttf");   // Baloo 2 (OFL), có tiếng Việt; thiếu thì dùng font mặc định
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            roundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);   // NewScene có thể giải phóng asset đã nạp

            // --- camera 3D (+ tự căn) và camera UI ---
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = cfg.backgroundColor;
            cam.cullingMask = ~(1 << UiLayer);
            cam.fieldOfView = cfg.cameraFov;
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();
            var rig = camGo.AddComponent<CameraRig>();
            SetRef(rig, "config", cfg);
            camGo.transform.SetPositionAndRotation(new Vector3(1.5f, 9f, -8f), Quaternion.Euler(cfg.cameraPitch, 0, 0));

            var uiCamGo = new GameObject("UI Camera");
            var uiCam = uiCamGo.AddComponent<Camera>();
            uiCam.clearFlags = CameraClearFlags.Depth;
            uiCam.cullingMask = 1 << UiLayer;
            uiCam.orthographic = true; uiCam.orthographicSize = 5f;
            uiCam.nearClipPlane = 0.1f; uiCam.farClipPlane = 10f; uiCam.depth = 10;
            uiCamGo.transform.position = new Vector3(0, 0, -50);

            // --- ánh sáng ---
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = cfg.sunColor;                       // nắng ấm dịu
            light.intensity = 0.95f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.6f;                      // bóng mềm vừa phải, không đen kịt
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            // Ambient 3 tầng (trời xanh nhạt / đất ấm) để mặt hướng lên và hướng xuống khác sắc, cảnh bớt phẳng.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = cfg.ambientSkyColor;
            RenderSettings.ambientGroundColor = cfg.ambientGroundColor;
            RenderSettings.ambientEquatorColor = Color.Lerp(cfg.ambientSkyColor, cfg.ambientGroundColor, 0.5f);
            // Sương mù nhẹ cùng màu nền camera: chỉ ăn vào vật ở xa (cỏ 160x160), xe ở gần không bị bạc.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = cfg.backgroundColor;
            RenderSettings.fogStartDistance = 32f;
            RenderSettings.fogEndDistance = 90f;

            // --- UI ---
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = uiCam;
            canvas.planeDistance = 1f;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var ui = canvasGo.AddComponent<GameUI>();
            BuildUi(canvasGo.transform, ui);
            foreach (var t in canvasGo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = UiLayer;

            // --- GameRoot ---
            var root = new GameObject("GameRoot");
            var gc = root.AddComponent<GameController>();
            SetRef(gc, "config", cfg);
            SetRef(gc, "ui", ui);
            SetRef(gc, "mainCamera", cam);
            SetRef(gc, "uiCamera", uiCam);
            SetRef(gc, "cameraRig", rig);

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[SceneBuilder] Đã dựng " + ScenePath);
        }

        static GameConfig EnsureConfig()
        {
            System.IO.Directory.CreateDirectory("Assets/Settings");
            System.IO.Directory.CreateDirectory("Assets/Materials");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                mat.SetFloat("_Glossiness", 0.25f);
                mat.SetFloat("_Metallic", 0f);
                AssetDatabase.CreateAsset(mat, MatPath);
            }
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<GameConfig>();
                AssetDatabase.CreateAsset(cfg, ConfigPath);
            }
            if (cfg.baseMaterial == null) { cfg.baseMaterial = mat; EditorUtility.SetDirty(cfg); }
            if (cfg.fxMaterial == null) { cfg.fxMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FxFade.mat"); EditorUtility.SetDirty(cfg); }
            AssetDatabase.SaveAssets();
            return cfg;
        }


        // ---------------- dựng UI ----------------
        // Mọi màu lấy từ UiTheme. Nút = "tấm" (Plate): lip đáy (root Image) + mặt (Face) + vạch sáng mảnh sát cạnh trên (Shine, 5px alpha 0.3).
        // Cấu trúc nút: root(Button, UiFx nhún) / Face / {Shine, Label hoặc Icon, ...}. GameUI tìm con theo đường dẫn "Face/...".

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        static void BuildUi(Transform canvas, GameUI ui)
        {
            var white = Color.white;

            // Lớp hướng dẫn cầm tay (ngón tay, vòng sáng, phủ tối): dưới HUD, hình tạo lúc chạy trong HighlightMarker.Init
            var guideRt = NewRect("GuideLayer", canvas);
            Stretch(guideRt, 0, 0, 0, 0);
            var guide = guideRt.gameObject.AddComponent<HighlightMarker>();
            // Gợi ý vẽ trên bàn (mũi tên chạy, dấu X, huy hiệu rào) và đồng hồ chấm chỗ bãi chờ: hình tạo lúc chạy, không nhận chạm
            var hintRt = NewRect("HintLayer", canvas);
            Stretch(hintRt, 0, 0, 0, 0);
            var hints = hintRt.gameObject.AddComponent<TutorialHints>();
            var meterRt = NewRect("BankMeter", canvas);
            Stretch(meterRt, 0, 0, 0, 0);
            var meter = meterRt.gameObject.AddComponent<BankMeter>();
            // Bảng tiêu chí sao (góc trên phải, dưới lớp HUD/hộp hướng dẫn trong thứ tự vẽ): hình + chữ tạo lúc chạy trong StarPanel.Init
            var starsRt = NewRect("StarPanel", canvas);
            var starPanel = starsRt.gameObject.AddComponent<StarPanel>();

            // HUD: thanh bo góc bán trong suốt ở giữa mép trên (rộng 1056, giống nhau cả dọc lẫn ngang):
            // [Sảnh] [Trước] [Sau] [huy hiệu số màn] tên màn ........ [Cài đặt] [Chơi lại]
            var hud = NewRect("HUD", canvas);
            Place(hud, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 140));
            var bar = NewRect("Bar", hud);
            Place(bar, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(1056, 124));
            AddImage(bar, UiTheme.Bar, true, true, UiTheme.Ppum(UiTheme.RadCard));
            var hudSize = new Vector2(92, 92);
            // HUD chỉ dùng xanh dương (nút) + vàng (huy hiệu số màn): nút Chơi lại cũng xanh dương, cam dành cho cảnh báo
            var lobbyBtn = MakeIconButton(bar, "LobbyButton", UiTheme.Blue, hudSize);
            PutLeft(lobbyBtn.GetComponent<RectTransform>(), 12, hudSize);
            var prev = MakeIconButton(bar, "PrevButton", UiTheme.Blue, hudSize);
            PutLeft(prev.GetComponent<RectTransform>(), 112, hudSize);
            var next = MakeIconButton(bar, "NextButton", UiTheme.Blue, hudSize);
            PutLeft(next.GetComponent<RectTransform>(), 212, hudSize);
            prev.gameObject.GetComponent<UiFx>().dimWhenDisabled = true; next.gameObject.GetComponent<UiFx>().dimWhenDisabled = true;
            var retry = MakeIconButton(bar, "RetryButton", UiTheme.Blue, hudSize);
            var retryRt = retry.GetComponent<RectTransform>();
            Place(retryRt, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), hudSize);
            var settingsBtn = MakeIconButton(bar, "SettingsButton", UiTheme.Blue, hudSize);   // bên trái nút Chơi lại; ảnh bánh răng gán trong GameUI.Init
            Place(settingsBtn.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-112, 0), hudSize);
            var badge = Plate(bar, "Badge", UiTheme.Gold, UiTheme.GoldLip, new Vector2(96, 96), UiTheme.LipIcon, UiTheme.Ppum(UiTheme.RadCell), true, false, out _);
            Place(badge, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(316, 0), new Vector2(96, 96));
            badge.gameObject.AddComponent<UiFx>();                                       // Bump() khi đổi số màn
            var badgeText = MakeText((RectTransform)badge.Find("Face"), "Text", "1", 62, white, TextAnchor.MiddleCenter);
            badgeText.resizeTextForBestFit = false; badgeText.fontSize = 62; badgeText.fontStyle = FontStyle.Bold;
            Stroke(badgeText, UiTheme.GoldLip, 3f);
            var title = MakeText(bar, "Title", "", 50, white, TextAnchor.MiddleLeft);   // chữ trắng trên thanh tối: không viền
            title.fontStyle = FontStyle.Bold;
            Stretch(title.rectTransform, 424, 0, -216, 0);

            // Hộp hướng dẫn (chỉ bước THAO TÁC, gọn để không che bàn): thẻ sáng bo góc 920x150 (màn dọc GameUI.LayoutTutorialBox to thêm 10%); bên trái khung hình minh hoạ động (TutorialPicto, thu 0.78),
            // bên phải chữ 56px, dưới chữ là hàng chấm tiến độ. Không có hình thì GameUI.SetTutorial ẩn khung và mở rộng chữ ra hết hộp.
            // Hộp nằm dưới HUD (HUD cao ~130, hộp bắt đầu ở 158 và kết thúc ở 308; GameConfig.tutorialReserve chừa chỗ cho camera). Bước thông tin dùng BẢNG LỚN (BuildTutorialPanelUi).
            // Thẻ kem viền rõ (bo 36, viền 4, lip 8) + bóng cứng lệch xuống; GameUI.TutorialBoxBottomFromTop đọc đáy THẬT của hộp này (huy hiệu rào dựa vào đó).
            var tut = CreamPanel(canvas, "TutorialBox", new Vector2(920, 150), UiTheme.RadButton, 8, 4, out _);
            Place(tut, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -158), new Vector2(920, 150));
            tut.GetComponent<Image>().raycastTarget = false;
            var tutShadow = tut.gameObject.AddComponent<Shadow>();
            tutShadow.effectColor = UiTheme.ShadowColor; tutShadow.effectDistance = new Vector2(0, -6);
            var tutContent = NewRect("Content", tut);
            Stretch(tutContent, 0, 8, 0, 0);                              // chừa lip đáy 8px: nội dung căn giữa phần mặt thẻ
            var tutGroup = tutContent.gameObject.AddComponent<CanvasGroup>();
            tutGroup.interactable = false; tutGroup.blocksRaycasts = false;
            var pictoPanel = Cell(tutContent, "PictoPanel");
            Place(pictoPanel, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(320, 164));
            pictoPanel.localScale = Vector3.one * 0.744f;   // khung có lề trên = dưới = trái = 10 (mặt thẻ cao 142); GameUI.LayoutTutorialBox đặt lại theo hệ số màn dọc/ngang lúc chạy
            var picto = pictoPanel.gameObject.AddComponent<TutorialPicto>();
            var tutText = MakeText(tutContent, "Text", "", 56, UiTheme.Ink, TextAnchor.MiddleCenter);
            tutText.fontStyle = FontStyle.Bold; tutText.resizeTextForBestFit = false; tutText.fontSize = 56;   // chữ hướng dẫn cố định 56px
            Stretch(tutText.rectTransform, 290, 38, -20, -6);
            var tutDots = NewRect("Dots", tutContent);
            Place(tutDots, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(625, 12), new Vector2(300, 26));

            // Bảng thắng: thẻ kem + ruy băng xanh lá + 3 sao + 3 nút
            var win = Overlay(canvas, "WinPanel");
            var winCard = Card(win, "Card", new Vector2(900, 800), out var winFace);
            var winTitle = Ribbon(winFace, UiText.WinTitle, UiTheme.Teal, 800);
            var starsRow = NewRect("Stars", winFace);
            Place(starsRow, Mid, Mid, Mid, new Vector2(0, 150), new Vector2(680, 200));
            for (int i = 0; i < 3; i++)
            {
                var st = NewRect("Star" + (i + 1), starsRow);
                Place(st, Mid, Mid, Mid, new Vector2((i - 1) * 215, i == 1 ? 18 : -8), new Vector2(190, 190));
                st.gameObject.AddComponent<Image>().raycastTarget = false;   // sprite sao gán lúc chạy (UiArt.Star)
                var ssh = st.gameObject.AddComponent<Shadow>(); ssh.effectColor = new Color(0.35f, 0.2f, 0.05f, 0.6f); ssh.effectDistance = new Vector2(0, -8);   // bóng cứng dưới sao (mờ theo alpha sao chưa đạt)
            }
            var winNext = MakeButton(winFace, "NextButton", UiText.WinNext, 64, UiTheme.Green, out var winNextLabel, new Vector2(700, 140));
            Put(winNext.GetComponent<RectTransform>(), Mid, new Vector2(0, -90), new Vector2(700, 140));
            var winRetry = MakeButton(winFace, "RetryButton", UiText.Retry, 50, UiTheme.Blue, out var winRetryLabel, new Vector2(340, 120));
            Put(winRetry.GetComponent<RectTransform>(), Mid, new Vector2(-185, -265), new Vector2(340, 120));
            var winLobby = MakeButton(winFace, "LobbyButton", UiText.Lobby, 50, UiTheme.Blue, out var winLobbyLabel, new Vector2(340, 120));
            Put(winLobby.GetComponent<RectTransform>(), Mid, new Vector2(185, -265), new Vector2(340, 120));

            // Bảng thua: ruy băng đỏ + lời động viên + hộp gợi ý + 2 nút
            var lose = Overlay(canvas, "LosePanel");
            var loseCard = Card(lose, "Card", new Vector2(900, 700), out var loseFace);
            var loseTitle = Ribbon(loseFace, UiText.LoseTitle, UiTheme.Brown, 800);
            var loseMsg = MakeText(loseFace, "Message", UiText.LoseEncourage, 56, UiTheme.Ink, TextAnchor.MiddleCenter);
            loseMsg.fontStyle = FontStyle.Bold;
            Put(loseMsg.rectTransform, Mid, new Vector2(0, 150), new Vector2(800, 90));
            var hintBox = Cell(loseFace, "HintBox");
            Put(hintBox, Mid, new Vector2(0, 15), new Vector2(790, 210));
            var loseHint = MakeText(hintBox, "Hint", "", 42, UiTheme.Ink, TextAnchor.MiddleCenter);
            Stretch(loseHint.rectTransform, 24, 10, -24, -10);
            var loseRetry = MakeButton(loseFace, "RetryButton", UiText.Retry, 52, UiTheme.Green, out var loseRetryLabel, new Vector2(370, 130));
            Put(loseRetry.GetComponent<RectTransform>(), Mid, new Vector2(-205, -215), new Vector2(370, 130));
            var loseLobby = MakeButton(loseFace, "LobbyButton", UiText.Lobby, 52, UiTheme.Blue, out var loseLobbyLabel, new Vector2(370, 130));
            Put(loseLobby.GetComponent<RectTransform>(), Mid, new Vector2(205, -215), new Vector2(370, 130));

            SetRef(ui, "titleText", title); SetRef(ui, "levelBadge", badgeText);
            SetRef(ui, "prevButton", prev); SetRef(ui, "nextButton", next); SetRef(ui, "retryButton", retry);
            SetRef(ui, "tutorialBox", tut.gameObject); SetRef(ui, "tutorialText", tutText);
            SetRef(ui, "tutorialContent", tutGroup); SetRef(ui, "tutorialPictoPanel", pictoPanel); SetRef(ui, "tutorialDots", tutDots);
            SetRef(ui, "picto", picto); SetRef(ui, "hints", hints); SetRef(ui, "bankMeter", meter); SetRef(ui, "starPanel", starPanel);
            SetRef(ui, "winStarsRow", starsRow); SetRef(ui, "loseMessage", loseMsg); SetRef(ui, "loseHint", loseHint);
            SetRef(ui, "guide", guide);
            SetRef(ui, "winPanel", win.gameObject); SetRef(ui, "winTitle", winTitle);
            SetRef(ui, "winNextLabel", winNextLabel); SetRef(ui, "winRetryLabel", winRetryLabel);
            SetRef(ui, "winNextButton", winNext); SetRef(ui, "winRetryButton", winRetry);
            SetRef(ui, "losePanel", lose.gameObject); SetRef(ui, "loseTitle", loseTitle);
            SetRef(ui, "loseRetryLabel", loseRetryLabel); SetRef(ui, "loseRetryButton", loseRetry);
            SetRef(ui, "lobbyButton", lobbyBtn); SetRef(ui, "settingsButton", settingsBtn);
            SetRef(ui, "winLobbyButton", winLobby); SetRef(ui, "winLobbyLabel", winLobbyLabel);
            SetRef(ui, "loseLobbyButton", loseLobby); SetRef(ui, "loseLobbyLabel", loseLobbyLabel);

            BuildLobbyUi(canvas, ui);   // nằm trên HUD/board
            BuildAchievementsUi(canvas, ui);

            // Lớp thưởng (chữ khen, pháo giấy, toast thành tựu): trên cùng; hình tạo lúc chạy trong RewardFx
            var rewardRt = NewRect("RewardRoot", canvas);
            Stretch(rewardRt, 0, 0, 0, 0);
            SetRef(ui, "reward", rewardRt.gameObject.AddComponent<RewardFx>());

            BuildSettingsUi(canvas, ui);   // trên cùng mọi bảng khác (mở được từ HUD lẫn sảnh)
            BuildTutorialPanelUi(canvas, ui);   // trên cùng, kể cả trên chữ khen/toast: chữ khen và toast hiện DƯỚI bảng (bị lớp tối phủ), không đè lên chữ của bảng
        }

        // Bảng thông tin lớn của hướng dẫn (modal): lớp phủ tối chặn chạm + thẻ kem + ruy băng + (hình minh hoạ to hoặc sao lớn) + chữ to + chấm trang +
        // 2 nút mũi tên tròn; nút "Chơi!" ở trang cuối nằm dưới thẻ, ngoài thẻ. Chỉ dựng cây phần tử; kích thước/vị trí theo hướng màn hình do GameUI.LayoutTutorialPanel đặt.
        static void BuildTutorialPanelUi(Transform canvas, GameUI ui)
        {
            var panel = Overlay(canvas, "TutorialPanel");
            var card = Card(panel, "Card", new Vector2(900, 1000), out var face);
            var title = Ribbon(face, UiText.TutorialPanelTitle, UiTheme.Teal, 640);
            var content = NewRect("Content", face);                       // phần trượt/mờ khi lật trang: nền hình + hình + chữ
            Stretch(content, 0, 0, 0, 0);
            var group = content.gameObject.AddComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false;
            var bg = Cell(content, "PictoBg");                            // ô minh hoạ: nền kem đậm + viền 3px (bo 28)
            Put(bg, Mid, Vector2.zero, new Vector2(660, 440));
            var pictoRt = NewRect("Picto", content);
            Put(pictoRt, Mid, Vector2.zero, new Vector2(320, 164));
            var picto = pictoRt.gameObject.AddComponent<TutorialPicto>();
            var star = NewRect("BigStar", content);
            Put(star, Mid, Vector2.zero, new Vector2(340, 340));
            var starImg = star.gameObject.AddComponent<Image>(); starImg.raycastTarget = false; starImg.color = UiTheme.StarOn;   // sprite UiArt.Star gán trong GameUI.Init
            var starSh = star.gameObject.AddComponent<Shadow>(); starSh.effectColor = new Color(0.45f, 0.28f, 0.05f, 0.45f); starSh.effectDistance = new Vector2(0, -10);   // sao có bóng cứng
            var text = MakeText(content, "Text", "", 68, UiTheme.Ink, TextAnchor.MiddleCenter);
            text.fontStyle = FontStyle.Bold; text.resizeTextForBestFit = false; text.fontSize = 68;   // chữ bảng >= 64px
            Put(text.rectTransform, Mid, Vector2.zero, new Vector2(800, 160));
            var dots = NewRect("Dots", face);
            Put(dots, Mid, Vector2.zero, new Vector2(400, 40));
            var prev = MakeIconButton(face, "PrevButton", UiTheme.Blue, new Vector2(112, 112));
            Put(prev.GetComponent<RectTransform>(), Mid, Vector2.zero, new Vector2(112, 112));
            var next = MakeIconButton(face, "NextButton", UiTheme.Blue, new Vector2(112, 112));
            Put(next.GetComponent<RectTransform>(), Mid, Vector2.zero, new Vector2(112, 112));   // (hai nút mũi tên; vị trí do GameUI.LayoutTutorialPanel đặt)
            // "Chơi!" nằm NGOÀI thẻ (con của lớp phủ, vị trí do GameUI.LayoutTutorialPanel đặt), chỉ bật ở trang cuối; popIn = nảy vào mỗi lần bật.
            var play = MakeButton(panel, "PlayButton", UiText.TutorialPlay, 80, UiTheme.Green, out var playLabel, new Vector2(580, 140));
            Put(play.GetComponent<RectTransform>(), Mid, Vector2.zero, new Vector2(580, 140));
            var playFx = play.GetComponent<UiFx>(); playFx.pulse = 0.03f; playFx.pulseSpeed = 3f; playFx.popIn = true;

            SetRef(ui, "tPanel", panel.gameObject); SetRef(ui, "tpCard", card); SetRef(ui, "tpContent", content); SetRef(ui, "tpBg", bg);
            SetRef(ui, "tpPictoRt", pictoRt); SetRef(ui, "tpDots", dots); SetRef(ui, "tpStar", starImg);
            SetRef(ui, "tpTitle", title); SetRef(ui, "tpText", text); SetRef(ui, "tpPlayLabel", playLabel);
            SetRef(ui, "tpPrev", prev); SetRef(ui, "tpNext", next); SetRef(ui, "tpPlay", play); SetRef(ui, "tpPicto", picto);
        }

        // Sảnh: nền gradient (sprite gán lúc chạy) + vòng/sao trang trí mờ + một cột giữa (VerticalLayoutGroup) gồm
        // xe, tên game, nhãn "Màn cao nhất", nút Chơi, nút Thành tựu, lưới thẻ màn. Các khoảng đệm giãn ra ở màn dọc, thu lại ở màn ngang.
        static void BuildLobbyUi(Transform canvas, GameUI ui)
        {
            var lobby = NewRect("LobbyPanel", canvas);
            Stretch(lobby, 0, 0, 0, 0);
            AddImage(lobby, Color.white, false, true);                       // sprite gradient gán trong GameUI.Init
            Deco(lobby, "DecoCircle1", new Vector2(0.05f, 0.93f), 760, UiTheme.Deco);
            Deco(lobby, "DecoCircle2", new Vector2(0.97f, 0.62f), 560, UiTheme.Deco);
            Deco(lobby, "DecoCircle3", new Vector2(0.12f, 0.08f), 640, UiTheme.Deco);
            var tw = new Color(1f, 0.9f, 0.5f, 0.55f);
            float[] sx = { 0.14f, 0.86f, 0.07f, 0.93f, 0.78f }, sy = { 0.80f, 0.86f, 0.52f, 0.30f, 0.12f }, ss = { 54, 70, 38, 56, 44 };
            for (int i = 0; i < sx.Length; i++) { var d = Deco(lobby, "DecoStar" + i, new Vector2(sx[i], sy[i]), ss[i], tw); var fx = d.gameObject.AddComponent<UiFx>(); fx.pulseAlpha = true; fx.pulseSpeed = 1.5f + i * 0.4f; }

            var col = NewRect("Column", lobby);
            Place(col, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 0));
            var vl = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(0, 0, 34, 34); vl.spacing = 16; vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = false; vl.childForceExpandHeight = false;

            Spacer(col, 1f);
            var car = NewRect("Car", col); AddImage(car, Color.white, false, false); car.GetComponent<Image>().preserveAspect = true;   // sprite UiArt.Car gán lúc chạy
            Size(car, 300, 150);
            var carFx = car.gameObject.AddComponent<UiFx>(); carFx.pulse = 0.03f; carFx.pulseSpeed = 2.6f;
            var title = MakeText(col, "Title", UiText.GameName, 128, UiTheme.Gold, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            Size(title.rectTransform, 900, 140);
            Stroke(title, UiTheme.GoldEdge, 5f);                 // tên game vàng, viền nâu vàng ấm (không viền xanh đen)
            var titleSh = title.gameObject.AddComponent<Shadow>(); titleSh.effectColor = new Color(0.1f, 0.06f, 0.2f, 0.35f); titleSh.effectDistance = new Vector2(0, -8);
            var titleFx = title.gameObject.AddComponent<UiFx>(); titleFx.pulse = 0.025f; titleFx.pulseSpeed = 2.2f;
            var bestPill = NewRect("BestPill", col);
            AddImage(bestPill, UiTheme.Bar, true, false, UiTheme.Ppum(32));
            Size(bestPill, 560, 64);
            var best = MakeText(bestPill, "Best", "", 42, Color.white, TextAnchor.MiddleCenter);
            Stretch(best.rectTransform, 16, 0, -16, 0);
            Spacer(col, 1.2f);
            var play = MakeButton(col, "PlayButton", UiText.Play, 86, UiTheme.Green, out var playLabel, new Vector2(560, 136));
            Size(play.GetComponent<RectTransform>(), 560, 136);
            var playFx = play.GetComponent<UiFx>(); playFx.pulse = 0.03f; playFx.pulseSpeed = 3f;
            var ach = MakeButton(col, "AchievementsButton", UiText.AchievementsTitle, 46, UiTheme.Blue, out var achLabel, new Vector2(560, 104));
            Size(ach.GetComponent<RectTransform>(), 560, 104);
            var achFace = (RectTransform)ach.transform.Find("Face");
            Stretch(achLabel.rectTransform, 112, 0, -18, 0);
            var achTrophy = NewRect("Trophy", achFace);
            Place(achTrophy, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(76, 76));
            Spacer(col, 1f);

            // lưới thẻ màn: GameUI.ShowLobby nhân bản thẻ mẫu (ẩn) theo số màn
            var grid = NewRect("Grid", col);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(160, 176); gl.spacing = new Vector2(22, 18);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 5;
            gl.childAlignment = TextAnchor.UpperCenter;
            var tpl = MakeButton(grid, "LevelButtonTemplate", "1", 84, UiTheme.Blue, out var tplLabel, new Vector2(160, 176));
            tplLabel.resizeTextForBestFit = false; tplLabel.fontSize = 84; tplLabel.fontStyle = FontStyle.Bold;
            tplLabel.rectTransform.offsetMin = new Vector2(0, 50);   // chừa đáy cho hàng sao
            var tplFace = (RectTransform)tpl.transform.Find("Face");
            var tplStars = NewRect("Stars", tplFace);
            Place(tplStars, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(132, 40));
            for (int i = 0; i < 3; i++)
            {
                var st = NewRect("Star" + (i + 1), tplStars);
                Place(st, Mid, Mid, Mid, new Vector2((i - 1) * 42, 0), new Vector2(40, 40));
                st.gameObject.AddComponent<Image>().raycastTarget = false;
            }
            var tplLock = NewRect("Lock", tplFace);
            Place(tplLock, Mid, Mid, Mid, Vector2.zero, new Vector2(84, 84));
            var lockImg = tplLock.gameObject.AddComponent<Image>(); lockImg.raycastTarget = false;   // sprite UiArt.Lock gán lúc chạy
            var glow = NewRect("GlowRing", tpl.GetComponent<RectTransform>());                       // viền sáng nhấp nháy quanh màn đang chơi tới
            Stretch(glow, -10, -10, 10, 10);
            AddImage(glow, UiTheme.Gold, true, false, UiTheme.Ppum(46));
            var glowFx = glow.gameObject.AddComponent<UiFx>(); glowFx.pulseAlpha = true; glowFx.pulseSpeed = 5f;
            Spacer(col, 1.2f);
            tpl.gameObject.SetActive(false);
            var lobbySettings = MakeIconButton(lobby, "SettingsButton", UiTheme.Blue, new Vector2(100, 100));   // góc trên phải, ngoài cột nội dung
            Put(lobbySettings.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(100, 100));
            ((RectTransform)lobbySettings.transform).pivot = new Vector2(1, 1);

            SetRef(ui, "lobbyPanel", lobby.gameObject); SetRef(ui, "lobbyTitle", title); SetRef(ui, "lobbyBest", best);
            SetRef(ui, "lobbyCar", car.GetComponent<Image>());
            SetRef(ui, "playButton", play); SetRef(ui, "playLabel", playLabel);
            SetRef(ui, "achievementsButton", ach); SetRef(ui, "achievementsLabel", achLabel);
            SetRef(ui, "levelButtonTemplate", tpl); SetRef(ui, "lobbySettingsButton", lobbySettings);
        }

        // Bảng Cài đặt: lớp phủ tối + tấm gỗ (sprite UiArt.WoodBoard gán trong SettingsPanel.Init) + ruy băng teal + 2 dòng [biểu tượng, nhãn, thanh trượt, nút tắt tiếng] + nút Đóng.
        // Thanh trượt: rãnh gỗ sẫm, phần đã kéo xanh lá, núm tròn vàng có lip. Mọi vị trí tính từ tâm tấm gỗ 800x740.
        static void BuildSettingsUi(Transform canvas, GameUI ui)
        {
            var panel = Overlay(canvas, "SettingsPanel");
            var sp = panel.gameObject.AddComponent<SettingsPanel>();
            var board = NewRect("Board", panel);
            Put(board, Mid, Vector2.zero, new Vector2(800, 740));
            var boardImg = board.gameObject.AddComponent<Image>(); boardImg.raycastTarget = true;
            var bsh = board.gameObject.AddComponent<Shadow>(); bsh.effectColor = UiTheme.ShadowColor; bsh.effectDistance = new Vector2(0, -UiTheme.ShadowDrop);
            board.gameObject.AddComponent<UiFx>().popIn = true;
            var title = Ribbon(board, UiText.SettingsTitle, UiTheme.Teal, 480);
            var wood = new Color(0.17f, 0.09f, 0.04f);
            var cream = UiTheme.Cream;

            Image RowIcon(string name, float y)
            {
                var rt = NewRect(name, board); Put(rt, Mid, new Vector2(-300, y), new Vector2(84, 84));
                var img = rt.gameObject.AddComponent<Image>(); img.raycastTarget = false; img.color = cream; img.preserveAspect = true;
                var sh = rt.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.45f); sh.effectDistance = new Vector2(0, -4);
                return img;
            }
            Text RowLabel(string txt, float y)
            {
                var t = MakeText(board, "Label", txt, 46, cream, TextAnchor.MiddleLeft);
                t.fontStyle = FontStyle.Bold; t.resizeTextForBestFit = false; t.fontSize = 46;
                Place(t.rectTransform, Mid, Mid, new Vector2(0, 0.5f), new Vector2(-240, y + 52), new Vector2(380, 60));
                Stroke(t, wood, 3f);
                return t;
            }
            Slider RowSlider(float y)
            {
                var root = NewRect("Slider", board); Put(root, Mid, new Vector2(-15, y - 22), new Vector2(480, 76));
                var track = NewRect("Track", root); Place(track, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 34));
                AddImage(track, wood, true, true, UiTheme.Ppum(17));
                var fillArea = NewRect("FillArea", root); Place(fillArea, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-38, 0), new Vector2(-76, 22));   // trái = mép rãnh, phải = tâm núm khi đầy
                var fill = NewRect("Fill", fillArea); fill.anchorMin = new Vector2(0, 0); fill.anchorMax = new Vector2(0.5f, 1); fill.pivot = new Vector2(0.5f, 0.5f);
                fill.offsetMin = new Vector2(0, 0); fill.offsetMax = new Vector2(38, 0);   // đầu phải dài thêm 38px: kết thúc đúng tâm núm (núm rộng 76)
                AddImage(fill, UiTheme.Green, true, false, UiTheme.Ppum(11));
                var handleArea = NewRect("HandleArea", root); Stretch(handleArea, 38, 0, -38, 0);
                var handle = NewRect("DecoCircleHandle", handleArea); handle.sizeDelta = new Vector2(76, 0);   // tên DecoCircle*: GameUI.Init gán sprite tròn
                var hImg = handle.gameObject.AddComponent<Image>(); hImg.color = UiTheme.GoldLip;
                var hFace = NewRect("DecoCircleFace", handle); hFace.anchorMin = hFace.anchorMax = Mid; hFace.pivot = Mid; hFace.sizeDelta = new Vector2(70, 70); hFace.anchoredPosition = new Vector2(0, 4);
                var fImg = hFace.gameObject.AddComponent<Image>(); fImg.color = UiTheme.Gold; fImg.raycastTarget = false;
                var sl = root.gameObject.AddComponent<Slider>();
                sl.fillRect = fill; sl.handleRect = handle; sl.targetGraphic = hImg; sl.direction = Slider.Direction.LeftToRight;
                sl.minValue = 0f; sl.maxValue = 1f; sl.wholeNumbers = false; sl.value = 0.5f; sl.transition = Selectable.Transition.None;
                return sl;
            }
            Button RowMute(string name, float y, out Image icon)
            {
                var b = MakeIconButton(board, name, UiTheme.Blue, new Vector2(96, 96));
                Put(b.GetComponent<RectTransform>(), Mid, new Vector2(300, y - 10), new Vector2(96, 96));
                icon = b.transform.Find("Face/Icon").GetComponent<Image>();
                return b;
            }

            const float y1 = 140f, y2 = -60f;
            var musicIcon = RowIcon("MusicIcon", y1 - 10); var musicLabel = RowLabel(UiText.SettingsMusic, y1); var musicSlider = RowSlider(y1); var musicMute = RowMute("MusicMute", y1, out var musicMuteIcon);
            var sfxIcon = RowIcon("SfxIcon", y2 - 10); var sfxLabel = RowLabel(UiText.SettingsSfx, y2); var sfxSlider = RowSlider(y2); var sfxMute = RowMute("SfxMute", y2, out var sfxMuteIcon);
            var close = MakeButton(board, "CloseButton", UiText.SettingsClose, 56, UiTheme.Green, out var closeLabel, new Vector2(380, 110));
            Put(close.GetComponent<RectTransform>(), Mid, new Vector2(0, -262), new Vector2(380, 110));

            SetRef(sp, "board", boardImg); SetRef(sp, "title", title);
            SetRef(sp, "musicIcon", musicIcon); SetRef(sp, "sfxIcon", sfxIcon); SetRef(sp, "musicMuteIcon", musicMuteIcon); SetRef(sp, "sfxMuteIcon", sfxMuteIcon);
            SetRef(sp, "musicSlider", musicSlider); SetRef(sp, "sfxSlider", sfxSlider); SetRef(sp, "musicMute", musicMute); SetRef(sp, "sfxMute", sfxMute);
            SetRef(sp, "closeButton", close); SetRef(sp, "musicLabel", musicLabel); SetRef(sp, "sfxLabel", sfxLabel); SetRef(sp, "closeLabel", closeLabel);
            SetRef(ui, "settings", sp);
        }

        // Bảng thành tựu: lớp phủ tối + thẻ kem, ruy băng tím, nhãn "3/8", danh sách cuộn (hàng nhân bản từ hàng mẫu ẩn), nút Đóng.
        static void BuildAchievementsUi(Transform canvas, GameUI ui)
        {
            var panel = Overlay(canvas, "AchievementsPanel");
            var card = Card(panel, "Card", new Vector2(940, 0), out var face);
            card.anchorMin = new Vector2(0.5f, 0.04f); card.anchorMax = new Vector2(0.5f, 0.93f); card.sizeDelta = new Vector2(940, 0);   // cao theo màn hình
            var title = Ribbon(face, UiText.AchievementsTitle, UiTheme.Brown, 720);
            var countPill = Cell(face, "CountPill", 32f, 3f);
            Place(countPill, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(220, 64));
            var count = MakeText(countPill, "Count", "0/8", 44, UiTheme.Ink, TextAnchor.MiddleCenter);
            count.fontStyle = FontStyle.Bold;
            Stretch(count.rectTransform, 8, 0, -8, 0);

            var scroll = NewRect("Scroll", face);
            scroll.anchorMin = Vector2.zero; scroll.anchorMax = Vector2.one;
            scroll.offsetMin = new Vector2(28, 168); scroll.offsetMax = new Vector2(-28, -168);
            AddImage(scroll, new Color(0, 0, 0, 0), false, true);              // nhận kéo
            scroll.gameObject.AddComponent<RectMask2D>();
            var list = NewRect("List", scroll);
            list.anchorMin = new Vector2(0, 1); list.anchorMax = new Vector2(1, 1); list.pivot = new Vector2(0.5f, 1);
            list.anchoredPosition = Vector2.zero; list.sizeDelta = Vector2.zero;
            var vl = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 14; vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = scroll.gameObject.AddComponent<ScrollRect>();
            sr.content = list; sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Elastic; sr.scrollSensitivity = 40f;

            var row = Plate(list, "RowTemplate", UiTheme.CreamDeep, UiTheme.CellEdge, new Vector2(880, 150), 6, UiTheme.Ppum(UiTheme.RadCell), false, false, out _);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 150;
            var rowFace = (RectTransform)row.Find("Face");
            var trophy = NewRect("Trophy", rowFace);
            Place(trophy, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, 2), new Vector2(104, 104));
            var nm = MakeText(rowFace, "Name", "", 44, UiTheme.Ink, TextAnchor.MiddleLeft);
            nm.fontStyle = FontStyle.Bold; nm.resizeTextForBestFit = false; nm.fontSize = 44;
            nm.rectTransform.anchorMin = new Vector2(0, 0.5f); nm.rectTransform.anchorMax = new Vector2(1, 1);
            nm.rectTransform.offsetMin = new Vector2(144, 0); nm.rectTransform.offsetMax = new Vector2(-20, -12);
            var ds = MakeText(rowFace, "Desc", "", 32, UiTheme.InkSoft, TextAnchor.UpperLeft);
            ds.rectTransform.anchorMin = new Vector2(0, 0); ds.rectTransform.anchorMax = new Vector2(1, 0.5f);
            ds.rectTransform.offsetMin = new Vector2(144, 8); ds.rectTransform.offsetMax = new Vector2(-20, 0);
            row.gameObject.SetActive(false);

            var close = MakeButton(face, "CloseButton", UiText.AchievementsClose, 56, UiTheme.Blue, out var closeLabel, new Vector2(420, 120));
            Place(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(420, 120));

            SetRef(ui, "achPanel", panel.gameObject); SetRef(ui, "achTitle", title); SetRef(ui, "achCount", count);
            SetRef(ui, "achCloseButton", close); SetRef(ui, "achCloseLabel", closeLabel);
            SetRef(ui, "achList", list); SetRef(ui, "achRowTemplate", row.gameObject);
        }

        // ---------------- khối dựng nhỏ ----------------

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Place(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        // neo = pivot = một điểm
        static void Put(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size) => Place(rt, anchor, anchor, anchor, pos, size);
        static void PutLeft(RectTransform rt, float x, Vector2 size) => Place(rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), size);

        static void Stretch(RectTransform rt, float l, float b, float r, float t)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(r, t);
        }

        // Kích thước ưu tiên cho phần tử nằm trong LayoutGroup.
        static void Size(RectTransform rt, float w, float h)
        {
            rt.sizeDelta = new Vector2(w, h);
            if (!rt.TryGetComponent<LayoutElement>(out var le)) le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = w; le.preferredHeight = h;
        }

        static void Spacer(RectTransform parent, float flex)
        {
            var rt = NewRect("Spacer", parent);
            var le = rt.gameObject.AddComponent<LayoutElement>(); le.flexibleHeight = flex; le.preferredHeight = 0;
        }

        // ppum < 1 => góc bo lớn hơn (sprite Round có góc 24px; 0.5 => 48px).
        static Image AddImage(RectTransform rt, Color c, bool rounded, bool raycast, float ppum = 1f)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c; img.raycastTarget = raycast;
            if (rounded)
            {
                if (roundSprite != null) img.sprite = roundSprite;
                img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = ppum;   // batchmode không có sprite bo góc: GameUI.Init gán UiArt.Round lúc chạy
            }
            return img;
        }

        static Image Deco(RectTransform parent, string name, Vector2 anchor, float size, Color c)
        {
            var rt = NewRect(name, parent);
            Put(rt, anchor, Vector2.zero, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>(); img.color = c; img.raycastTarget = false;   // sprite gán trong GameUI.Init theo tên (DecoCircle / DecoStar)
            return img;
        }

        // Viền chữ trắng trên nút/ruy băng: ~3px, màu = lip của chính nút (không viền đen/xanh dày, không bóng mờ).
        static void Stroke(Text t, Color outline, float d)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = outline; o.effectDistance = new Vector2(d, -d);
        }

        static Text MakeText(RectTransform parent, string name, string txt, int size, Color col, TextAnchor anchor)
        {
            var rt = NewRect(name, parent);
            Stretch(rt, 0, 0, 0, 0);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.text = txt; t.fontSize = size; t.color = col; t.alignment = anchor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;   // Baloo có dòng cao: Truncate sẽ làm mất chữ khi khung thấp
            t.resizeTextForBestFit = true; t.resizeTextMinSize = size / 2; t.resizeTextMaxSize = size;
            return t;
        }

        // "Tấm" nổi 3D: gờ đáy tối (root Image) + Face + vệt sáng nửa trên. Trả về root.
        static RectTransform Plate(Transform parent, string name, Color face, Color lip, Vector2 size, float lipH, float ppum, bool shine, bool raycast, out Image faceImg)
        {
            var root = NewRect(name, parent);
            root.sizeDelta = size;
            AddImage(root, lip, true, raycast, ppum);
            var f = NewRect("Face", root);
            f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.pivot = new Vector2(0.5f, 0.5f);
            f.offsetMin = new Vector2(0, lipH); f.offsetMax = Vector2.zero;
            faceImg = AddImage(f, face, true, false, ppum);
            if (shine) Highlight(f, 24f / ppum);
            return root;
        }

        // Vạch sáng mảnh (5px, trắng alpha 0.3) sát cạnh trên của mặt, cách mép 8px, chừa bo góc: thay cho dải gel phủ nửa trên.
        static void Highlight(RectTransform face, float corner)
        {
            var sh = NewRect("Shine", face);
            sh.anchorMin = new Vector2(0, 1); sh.anchorMax = Vector2.one; sh.pivot = new Vector2(0.5f, 1);
            sh.anchoredPosition = new Vector2(0, -8); sh.sizeDelta = new Vector2(-corner * 1.6f, 5);
            AddImage(sh, new Color(1, 1, 1, 0.30f), true, false, 1f);
        }

        // Nút chữ: Plate + Button (không đổi màu khi bấm, thay bằng UiFx nhún 0.95) + nhãn trắng viền 3px màu lip của chính nút.
        // corner: bán kính bo (mặc định nút lớn 36); lip: bề cao gờ đáy (mặc định 10).
        static Button MakeButton(RectTransform parent, string name, string label, int fontSize, Color c, out Text labelText, Vector2 size, float corner = UiTheme.RadButton, float lip = UiTheme.LipHeight)
        {
            var root = Plate(parent, name, c, UiTheme.Lip(c), size, lip, UiTheme.Ppum(corner), true, true, out var faceImg);
            var b = root.gameObject.AddComponent<Button>();
            b.targetGraphic = faceImg; b.transition = Selectable.Transition.None;
            var fx = root.gameObject.AddComponent<UiFx>(); fx.press = true;
            labelText = MakeText((RectTransform)root.Find("Face"), "Label", label, fontSize, Color.white, TextAnchor.MiddleCenter);
            labelText.fontStyle = FontStyle.Bold;
            Stroke(labelText, UiTheme.Lip(c), fontSize >= 80 ? 4f : 3f);
            return b;
        }

        // Nút chỉ có biểu tượng (bo 24, lip 6): Face/Icon là Image trắng (sprite UiArt.* gán trong GameUI.Init).
        static Button MakeIconButton(RectTransform parent, string name, Color c, Vector2 size)
        {
            var b = MakeButton(parent, name, "", 40, c, out var lbl, size, UiTheme.RadIcon, UiTheme.LipIcon);
            Object.DestroyImmediate(lbl.gameObject);
            var icon = NewRect("Icon", (RectTransform)b.transform.Find("Face"));
            Stretch(icon, 22, 18, -22, -22);
            var img = icon.gameObject.AddComponent<Image>(); img.raycastTarget = false; img.preserveAspect = true;
            var sh = icon.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.25f); sh.effectDistance = new Vector2(0, -4);
            return b;
        }

        // Lớp phủ tối toàn màn (chặn chạm xuống dưới), mờ dần vào (UiFx.fadeIn) mỗi lần bật.
        static RectTransform Overlay(Transform parent, string name)
        {
            var rt = NewRect(name, parent);
            Stretch(rt, 0, 0, 0, 0);
            AddImage(rt, UiTheme.Overlay, false, true);
            rt.gameObject.AddComponent<UiFx>().fadeIn = true;
            return rt;
        }

        // Thẻ kem: root = lip đáy, "Face" = viền kem đậm (border px), "Inner" = mặt kem. Trả về root; face = vùng nội dung (tâm trùng tâm thẻ).
        // Các lớp phủ sau (nội dung) là con của face nên vẽ ĐÈ lên Inner. Hình dựng Inner = một Image 9-slice (GameUI.Init gán sprite).
        static RectTransform CreamPanel(Transform parent, string name, Vector2 size, float corner, float lip, float border, out RectTransform face)
        {
            var root = Plate(parent, name, UiTheme.CreamEdge, UiTheme.CreamLip, size, lip, UiTheme.Ppum(corner), false, true, out _);
            face = (RectTransform)root.Find("Face");
            var inner = NewRect("Inner", face);
            Stretch(inner, border, border, -border, -border);
            AddImage(inner, UiTheme.Cream, true, false, UiTheme.Ppum(corner - border));
            return root;
        }

        // Thẻ kem lớn (bo 48, viền 6, lip 12, bóng cứng lệch xuống), bật vào bằng hoạt ảnh scale (UiFx.popIn). face = vùng nội dung.
        static RectTransform Card(Transform parent, string name, Vector2 size, out RectTransform face)
        {
            var root = CreamPanel(parent, name, size, UiTheme.RadCard, 12, 6, out face);
            Put(root, Mid, Vector2.zero, size);
            var sh = root.gameObject.AddComponent<Shadow>(); sh.effectColor = UiTheme.ShadowColor; sh.effectDistance = new Vector2(0, -UiTheme.ShadowDrop);
            root.gameObject.AddComponent<UiFx>().popIn = true;
            return root;
        }

        // Ô con trong thẻ: viền CellEdge `border` px + nền CreamDeep, bo `corner`. Trả về khung ngoài (đặt vị trí/kích thước trên nó).
        static RectTransform Cell(Transform parent, string name, float corner = UiTheme.RadCell, float border = 3f)
        {
            var rt = NewRect(name, parent);
            AddImage(rt, UiTheme.CellEdge, true, false, UiTheme.Ppum(corner));
            var inner = NewRect("Inner", rt);
            Stretch(inner, border, border, -border, -border);
            AddImage(inner, UiTheme.CreamDeep, true, false, UiTheme.Ppum(corner - border));
            return rt;
        }

        // Ruy băng tiêu đề màu (teal/nâu), PHẲNG không lip, bo 36, bóng cứng; đè lên mép trên của `face`. Trả về Text tiêu đề.
        static Text Ribbon(RectTransform face, string text, Color c, float width)
        {
            var rb = Plate(face, "Ribbon", c, c, new Vector2(width, 140), 0, UiTheme.Ppum(UiTheme.RadButton), false, false, out _);
            Place(rb, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 140));
            var sh = rb.gameObject.AddComponent<Shadow>(); sh.effectColor = UiTheme.ShadowColor; sh.effectDistance = new Vector2(0, -6);
            var t = MakeText((RectTransform)rb.Find("Face"), "Title", text, 72, Color.white, TextAnchor.MiddleCenter);
            t.fontStyle = FontStyle.Bold;
            Stretch(t.rectTransform, 24, 0, -24, 0);
            Stroke(t, UiTheme.Darker(c, 0.7f), 3f);
            return t;
        }

        static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) throw new System.Exception($"{target.GetType().Name} không có field '{field}'");
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
