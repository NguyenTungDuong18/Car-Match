using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using CarMatch.Core;

namespace CarMatch.Game
{
    // Gốc của phần hiển thị: nạp màn, nhận chạm, ra lệnh hoạt ảnh, kiểm tra thắng/thua, hướng dẫn.
    public class GameController : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] GameUI ui;
        [SerializeField] Camera mainCamera;
        [SerializeField] Camera uiCamera;
        [SerializeField] CameraRig cameraRig;

        class MatchGroup
        {
            public List<CarView> cars; public bool started; public int remaining;
            public int combo; public bool barrierOpened;            // thưởng hiện khi nhóm bắt đầu nổ
            public string praise;                                   // chữ khen của bước hướng dẫn vừa xong (thay chữ khen thường)
            public List<string> unlocked = new List<string>();      // thành tựu vừa mở ở lượt chạm này
        }

        IReadOnlyList<LevelData> levels;
        Transform viewRoot;
        BoardView board;
        MaterialCache mats;
        RunStats stats = new RunStats();   // thống kê lượt chơi màn hiện tại: sao + thành tựu
        int praiseCursor, lastCamW, lastCamH;
        TutorialRunner tutorial;
        readonly Dictionary<int, CarView> views = new Dictionary<int, CarView>();
        readonly Dictionary<Vector2Int, BarrierView> barriers = new Dictionary<Vector2Int, BarrierView>();
        readonly List<CarView> bankView = new List<CarView>();   // thứ tự HIỂN THỊ của bãi (gồm xe đang chờ nổ)
        readonly List<MatchGroup> matches = new List<MatchGroup>();
        float idleTimer;
        bool resultShown;

        // ----- API công khai (input, test, màn admin sau này đều dùng) -----
        public GameConfig Config => config;
        public Camera MainCamera => mainCamera;
        public Camera UiCamera => uiCamera;
        public GameUI UI => ui;
        public GameState State { get; private set; }
        public LevelData CurrentLevel { get; private set; }
        public int CurrentIndex { get; private set; } = -1;     // -1 nếu màn nạp từ LevelData ngoài danh sách
        public IReadOnlyList<LevelData> Levels => levels ??= LevelLoader.LoadAllFromResources();
        public bool HasPrev => CurrentIndex > 0;
        public bool HasNext => CurrentIndex >= 0 && CurrentIndex < Levels.Count - 1 && IsUnlocked(CurrentIndex + 1);
        public bool IsUnlocked(int index) => index >= 0 && index < Progress.Unlocked(Levels.Count);
        public int TutorialStepIndex => tutorial?.Index ?? -1;
        public int OnBoardViewCount => views.Values.Count(v => v != null && v.OnBoard);
        public int BankViewCount => bankView.Count;
        public int BarrierViewCount => barriers.Values.Count(b => b != null);   // rào còn hiển thị (kể cả đang mở dở)
        public BarrierView BarrierAt(Vector2Int cell) => barriers.TryGetValue(cell, out var b) ? b : null;
        // true khi không còn xe nào đang chạy/bay/nổ/giật.
        public bool IsIdle => !IsAnimating();
        public bool ResultShown => resultShown;
        public RunStats Stats => stats;
        public int LastStars { get; private set; }     // số sao của lần thắng gần nhất (công thức ở RunStats.Stars)
        // Ngưỡng tính sao hiệu lực: giá trị riêng của màn (>= 0) hoặc mặc định ở GameConfig. Dùng chung cho tính sao lúc thắng và bảng tiêu chí.
        public int StarMaxBank => CurrentLevel != null && CurrentLevel.starMaxBank >= 0 ? CurrentLevel.starMaxBank : config.starMaxBank;
        public int StarMaxBlocked => CurrentLevel != null && CurrentLevel.starMaxBlocked >= 0 ? CurrentLevel.starMaxBlocked : config.starMaxBlocked;
        public TutorialRunner Tutorial => tutorial;

        void Awake()
        {
            QualitySettings.shadowDistance = config.shadowDistance;
            if (Application.isMobilePlatform)   // điện thoại (kể cả WebGL trên trình duyệt di động): bóng cứng, độ phân giải bóng thấp, không MSAA
            {
                QualitySettings.shadows = ShadowQuality.HardOnly;
                QualitySettings.shadowResolution = ShadowResolution.Low;
                QualitySettings.antiAliasing = 0;
            }
            gameObject.AddComponent<AudioManager>();   // trước ui.Init để nút/bảng phát được tiếng ngay
            ui.Init(this);
        }

        void Start() => ShowLobby();

        // Về sảnh: dọn board hiện tại rồi hiện màn hình sảnh.
        public void ShowLobby()
        {
            ClearView();
            State = null; CurrentLevel = null; CurrentIndex = -1; resultShown = false;
            ui.ShowLobby(Levels.Count);
        }

        // Nút "Chơi": vào màn cao nhất đã mở khoá.
        public void PlayHighest() => LoadLevel(Progress.Unlocked(Levels.Count) - 1);

        public void ReloadLevelList() { levels = null; }

        public bool LoadLevel(int index)
        {
            if (index < 0 || index >= Levels.Count)
            {
                Debug.LogError($"[GameController] Không có màn index {index} (có {Levels.Count} màn).");
                return false;
            }
            CurrentIndex = index;
            Build(Levels[index]);
            return true;
        }

        // Dùng cho màn hình admin/test: nạp LevelData bất kỳ (đã kiểm tra bằng LevelValidator).
        public bool LoadLevel(LevelData data)
        {
            if (data == null) return false;
            data.Normalize();
            var errors = LevelValidator.Validate(data);
            if (errors.Count > 0)
            {
                Debug.LogError("[GameController] Màn không hợp lệ: " + string.Join("; ", errors));
                return false;
            }
            int idx = -1;
            for (int i = 0; i < Levels.Count; i++) if (ReferenceEquals(Levels[i], data)) idx = i;
            CurrentIndex = idx;
            Build(data);
            return true;
        }

        public void Restart() { if (CurrentLevel != null) Build(CurrentLevel); }
        public bool NextLevel() => HasNext && LoadLevel(CurrentIndex + 1);
        public void PrevLevel() { if (HasPrev) LoadLevel(CurrentIndex - 1); }
        public void NextOrFirst() { if (!NextLevel()) LoadLevel(0); }

        // Chạm xe `carId`. Trả null nếu bị bỏ qua (xe đã rời bàn, đang giật blocked, chưa nạp màn).
        public TapResult TapCar(int carId)
        {
            if (State == null) return null;
            if (tutorial != null && tutorial.IsPanel) return null;   // bảng thông tin đang chờ mở / đang mở: bàn chơi đứng yên
            if (!views.TryGetValue(carId, out var v) || v == null || !v.OnBoard || v.BlockedBusy) return null;
            if (IsLockedOut(carId)) { ui.Guide.Nudge(); ui.NudgeTutorial(); AudioManager.Play(Sfx.UiLocked); return null; }   // hướng dẫn khoá: chỉ nhắc nhẹ

            bool bankOk0 = stats.BankOk(StarMaxBank), blockedOk0 = stats.BlockedOk(StarMaxBlocked);
            var r = State.TryTap(carId);
            MatchGroup group = null;
            if (r.Outcome == TapOutcome.Exited)
            {
                group = HandleExit(v, r); UpdateBarriers(r);
                AudioManager.Play(Sfx.TapExit);
                int free = State.BankSize - State.Bank.Count;   // sau khi ghép: chỗ trống thật còn lại
                if (free == 2) AudioManager.Play(Sfx.Warn); else if (free == 1) AudioManager.Play(Sfx.Warn, 1.35f);
            }
            else if (r.Outcome == TapOutcome.Blocked) { HandleBlocked(v, r); AudioManager.Play(Sfx.Blocked); }
            else return r;

            var step0 = tutorial?.Current;
            bool scripted = r.Outcome == TapOutcome.Blocked && step0 != null && step0.advanceOn == "blocked" && step0.highlightCar == carId;
            stats.Record(r, config.comboTapWindow);
            if (scripted) stats.BlockedTaps--;   // lần chạm bị chặn do hướng dẫn bắt làm: không tính là va chạm (không mất sao / thành tựu "Careful")
            if ((bankOk0 && !stats.BankOk(StarMaxBank)) || (blockedOk0 && !stats.BlockedOk(StarMaxBlocked))) AudioManager.Play(Sfx.StarFail);   // vừa trượt một tiêu chí sao
            var guidePos = ui.Guide.Visible ? ui.Guide.TargetCanvas : WorldToCanvas(board.BankSlot(board.BankSize / 2));
            string stepPraise = null;
            if (tutorial != null && tutorial.OnTap(r)) { stepPraise = tutorial.LastCompleted?.praise; RefreshTutorialUi(); }

            var unlocked = new List<string>();
            if (group != null) unlocked.AddRange(Achievements.OnMatch(stats, r.OpenedBarriers.Count > 0));
            if (State.Status == GameStatus.Won)
            {
                if (CurrentIndex >= 0) Progress.MarkCleared(CurrentIndex);   // màn ngoài danh sách (-1) không ghi tiến trình
                LastStars = stats.Stars(StarMaxBank, StarMaxBlocked);
                if (CurrentIndex >= 0) Progress.SetStars(CurrentIndex, LastStars);
                unlocked.AddRange(Achievements.OnWin(LastStars, stats, tutorial != null && tutorial.IsFinished, CurrentIndex == Levels.Count - 1));
            }

            if (group != null)
            {
                group.combo = stats.Combo; group.barrierOpened = r.OpenedBarriers.Count > 0;
                group.praise = string.IsNullOrEmpty(stepPraise) ? null : stepPraise;
                group.unlocked = unlocked;
            }
            else
            {
                if (!string.IsNullOrEmpty(stepPraise)) ui.Reward.Praise(stepPraise, guidePos, new Color(1f, 0.97f, 0.55f), 1f);
                foreach (var id in unlocked) ui.Reward.Toast(id);
            }
            return r;
        }

        // Bước hướng dẫn đang khoá và xe được chỉ còn trên bàn: chạm xe khác bị bỏ qua.
        bool IsLockedOut(int carId)
        {
            var s = tutorial?.Current;
            if (s == null || !s.lockToHighlight || s.highlightCar < 0 || s.highlightCar == carId) return false;
            return views.TryGetValue(s.highlightCar, out var hv) && hv != null && hv.OnBoard;
        }

        // ----- nội bộ -----

        void Build(LevelData level)
        {
            ClearView();
            level.Normalize();
            CurrentLevel = level;
            State = new GameState(level);
            mats = new MaterialCache(config.baseMaterial);
            viewRoot = new GameObject("LevelView").transform;
            viewRoot.SetParent(transform, false);
            board = new BoardView(viewRoot, level, config, mats);
            foreach (var car in State.BoardCars)
                views[car.Id] = CarView.Create(car, board, config, mats, viewRoot);
            BuildBarriers(level);
            stats = new RunStats(); LastStars = 0;
            ui.Reward.ClearTransient(); ui.Guide.Hide();
            tutorial = level.isTutorial && level.tutorialSteps.Length > 0 ? new TutorialRunner(level.tutorialSteps) : null;
            idleTimer = 0f; resultShown = false;
            tapLockUntil = Time.unscaledTime + TapLockAfterUi;

            float reserve = config.hudReserve + (tutorial != null ? config.tutorialReserve : 0f);
            ui.Stars.Begin(StarMaxBank, StarMaxBlocked);
            cameraRig.Fit(board.Bounds, reserve, config.bottomReserve, (cw, ch) => Mathf.Max(0f, StarPanelBottom(cw, ch) + 8f - reserve));   // bảng sao nằm dưới HUD/hộp hướng dẫn khi cửa sổ hẹp: chừa chỗ (tính lại mỗi lần đổi cỡ) để không đè bàn
            ui.ShowLevel(level, HasPrev, HasNext);
            RefreshTutorialUi();
        }

        void ClearView()
        {
            // Nhóm chưa kịp nổ mà đã bị dọn (Restart/về sảnh): thành tựu đã lưu rồi nên vẫn báo toast.
            foreach (var g in matches) if (!g.started) foreach (var id in g.unlocked) ui.Reward.Toast(id);
            if (viewRoot != null) Destroy(viewRoot.gameObject);
            viewRoot = null;
            board?.DestroyOwnedMeshes();   // mesh gộp của static batching không tự mất theo viewRoot (rò dần -> lag)
            mats?.Destroy(); mats = null;
            views.Clear(); bankView.Clear(); matches.Clear(); barriers.Clear();
            tutorial = null;
        }

        // Rào xoay 90° khi nối với rào trên/dưới mà không nối với rào trái/phải.
        void BuildBarriers(LevelData level)
        {
            var cells = new HashSet<Vector2Int>();
            foreach (var o in level.obstacles) cells.Add(new Vector2Int(o.x, o.y));
            foreach (var b in State.Barriers)
            {
                bool horiz = cells.Contains(b.Cell + Vector2Int.left) || cells.Contains(b.Cell + Vector2Int.right);
                bool vert = cells.Contains(b.Cell + Vector2Int.up) || cells.Contains(b.Cell + Vector2Int.down);
                barriers[b.Cell] = BarrierView.Create(b.Cell, b.OpensAfter, State.SetsLeft(b), vert && !horiz, board, config, mats, viewRoot, mainCamera.transform);
            }
        }

        // Sau mỗi lượt chạm: cập nhật số đếm ngược các rào còn đóng, mở các rào vừa đủ điều kiện.
        void UpdateBarriers(TapResult r)
        {
            if (r.Matched.Count == 0) return;
            foreach (var b in State.Barriers)
                if (barriers.TryGetValue(b.Cell, out var bv) && bv != null) bv.SetRemaining(State.SetsLeft(b));
            foreach (var cell in r.OpenedBarriers)
                if (barriers.TryGetValue(cell, out var bv) && bv != null) { bv.PlayOpen(); AudioManager.Play(Sfx.BarrierOpen); }
        }

        MatchGroup HandleExit(CarView v, TapResult r)
        {
            var car = r.Car;
            // Chèn vào danh sách hiển thị ở vị trí logic (bỏ qua xe đang chờ nổ).
            int seen = 0, at = 0;
            for (; at < bankView.Count; at++)
            {
                if (bankView[at].PendingMatch) continue;
                if (seen == r.BankIndex) break;
                seen++;
            }
            bankView.Insert(at, v);

            v.BankTarget = board.BankSlot(at);
            v.StartExit();

            MatchGroup made = null;
            if (r.Matched.Count > 0)
            {
                var group = new MatchGroup { cars = r.Matched.Select(c => views[c.Id]).ToList() };
                group.remaining = group.cars.Count;
                foreach (var c in group.cars) c.PendingMatch = true;
                matches.Add(group);
                made = group;
            }
            AssignBankTargets();
            return made;
        }

        void HandleBlocked(CarView v, TapResult r)
        {
            var car = r.Car;
            int gap = Mathf.Abs(r.BlockCell.x - car.Nose.x) + Mathf.Abs(r.BlockCell.y - car.Nose.y);
            float travel = Mathf.Max(0.18f, (gap - 1) * config.cellSize);
            var blocker = r.Blocker != null && views.TryGetValue(r.Blocker.Id, out var bv) ? bv : null;
            var barrier = r.BlockedByBarrier && barriers.TryGetValue(r.BlockCell, out var rb) ? rb : null;
            var dir = BoardView.DirToWorld(car.Dir);
            // Rào mỏng hơn ô: xe chạy thêm cho tới sát mặt rào (mũi xe cách tâm ô rào cellSize - (cellSize - carLengthGap)/2).
            if (barrier != null)
                travel = (gap - 1) * config.cellSize
                         + Mathf.Max(0.08f, 0.5f * (config.cellSize + config.carLengthGap) - barrier.HalfExtentAlong(dir) - 0.03f);
            v.PlayBlocked(dir, travel, () => { AudioManager.Play(barrier != null ? Sfx.BarrierHit : Sfx.Hit); if (blocker != null) blocker.PlayShake(dir); if (barrier != null) barrier.PlayShake(dir); });
        }

        void AssignBankTargets()
        {
            for (int i = 0; i < bankView.Count; i++) bankView[i].BankTarget = board.BankSlot(i);
        }

        void Update()
        {
            HandleInput();
            UpdateMatches();
            UpdateGuide();
            UpdateTutorialPanel();
            UpdateBankMeter();
            UpdateStarPanel();
            UpdateResult();
        }

        void UpdateMatches()
        {
            for (int i = matches.Count - 1; i >= 0; i--)
            {
                var g = matches[i];
                if (g.started) continue;
                bool arrived = true;
                for (int k = 0; k < g.cars.Count && arrived; k++) arrived = g.cars[k] != null && g.cars[k].HasArrived;
                if (!arrived) continue;
                g.started = true;
                ShowMatchRewards(g);
                foreach (var c in g.cars)
                {
                    var car = c;
                    car.Pop(() =>
                    {
                        bankView.Remove(car);
                        if (--g.remaining == 0) { matches.Remove(g); AssignBankTargets(); }
                    });
                }
            }
        }

        // ----- khen thưởng + hướng dẫn trên Canvas -----

        Vector2 WorldToCanvas(Vector3 world) => ui.ScreenToCanvas(mainCamera.WorldToScreenPoint(world));

        // Chữ khen bật lên ngay chỗ 3 xe vừa ghép; toast thành tựu theo sau.
        void ShowMatchRewards(MatchGroup g)
        {
            var sum = Vector3.zero;
            foreach (var c in g.cars) sum += c.transform.position;
            var pos = WorldToCanvas(sum / g.cars.Count) + new Vector2(0f, 150f);   // phía trên dãy bãi chờ, không đè xe đang chạy vào
            bool tut = g.praise != null;
            AudioManager.Play(Sfx.Match, Mathf.Min(1.5f, 1f + 0.08f * Mathf.Max(0, g.combo - 1)));   // combo càng cao tiếng càng cao
            if (g.combo >= 2) AudioManager.Play(Sfx.Combo);
            ui.Reward.Praise(tut ? g.praise : UiText.Praises[praiseCursor++ % UiText.Praises.Length], pos,
                tut ? new Color(1f, 0.97f, 0.55f) : new Color(1f, 0.88f, 0.2f), tut ? 1.1f : 1f);
            if (g.combo >= 2) ui.Reward.Praise(string.Format(UiText.ComboFormat, g.combo), pos + new Vector2(0f, -120f), new Color(1f, 0.5f, 0.2f), 0.8f);
            if (g.barrierOpened && !tut) ui.Reward.Praise(UiText.BarrierOpened, pos + new Vector2(0f, 130f), new Color(0.4f, 0.95f, 1f), 0.8f);
            foreach (var id in g.unlocked) ui.Reward.Toast(id);
        }

        // Ngón tay + vòng sáng bám theo mục tiêu của bước hướng dẫn hiện tại (xe / bãi chờ / rào).
        void UpdateGuide()
        {
            var step = tutorial?.Current;
            if (step == null || step.panel || State == null || State.Status != GameStatus.Playing) { ui.Guide.Hide(); ui.Hints.Clear(); return; }
            UpdateHints(step);
            bool resized = mainCamera.pixelWidth != lastCamW || mainCamera.pixelHeight != lastCamH;
            lastCamW = mainCamera.pixelWidth; lastCamH = mainCamera.pixelHeight;
            switch (step.PointTarget)
            {
                case "car":
                    if (views.TryGetValue(step.highlightCar, out var hv) && hv != null && hv.OnBoard && CarScreenRect(hv, out var c, out var sz))
                        ui.Guide.Point(c, sz, true, step.lockToHighlight);
                    else ui.Guide.Hide();
                    break;
                case "bank":
                {
                    // khung bao đúng làn bãi chờ: chiếu 4 góc ngoài của dãy ô qua camera + lề nhỏ
                    float hx = config.bankSlotSpacing * 0.5f, hz = config.cellSize * config.bankCarScale * 1.1f;
                    var s0 = board.BankSlot(0); var s1 = board.BankSlot(board.BankSize - 1);
                    Vector2 lo = new Vector2(float.MaxValue, float.MaxValue), hi = new Vector2(float.MinValue, float.MinValue);
                    for (int k = 0; k < 4; k++)   // 4 góc ngoài của dãy ô (không tạo mảng mỗi frame)
                    {
                        var e = (k & 2) == 0 ? s0 : s1;
                        var p = WorldToCanvas(new Vector3(e.x + ((k & 2) == 0 ? -hx : hx), e.y, e.z + ((k & 1) == 0 ? -hz : hz)));
                        lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p);
                    }
                    ui.Guide.Point((lo + hi) * 0.5f, (hi - lo) + new Vector2(40f, 40f), false, false);
                    break;
                }
                case "barrier":
                {
                    var bv = BarrierAt(new Vector2Int(step.barrierX, step.barrierY));
                    if (bv != null) ui.Guide.Point(WorldToCanvas(bv.transform.position + Vector3.up * 0.15f), Vector2.one * 190f, true, false);
                    else ui.Guide.Hide();
                    break;
                }
                default: ui.Guide.Hide(); break;
            }
            if (resized) ui.Guide.Snap();   // đổi cỡ cửa sổ: bám ngay, không trượt từ vị trí cũ
        }

        // Hình chữ nhật chiếu lên màn hình (toạ độ Canvas) của mọi renderer của xe -> tâm + kích thước vòng.
        bool CarScreenRect(CarView v, out Vector2 center, out Vector2 size)
        {
            center = size = Vector2.zero;
            Bounds? b = null;
            foreach (var r in v.Renderers)
            {
                if (b == null) b = r.bounds; else { var t = b.Value; t.Encapsulate(r.bounds); b = t; }
            }
            if (b == null) return false;
            var e = b.Value.extents; var cen = b.Value.center;
            Vector2 lo = new Vector2(float.MaxValue, float.MaxValue), hi = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 8; i++)
            {
                var p = WorldToCanvas(cen + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z));
                lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p);
            }
            center = (lo + hi) * 0.5f;
            size = Vector2.one * (Mathf.Max(hi.x - lo.x, hi.y - lo.y) + 60f);
            return true;
        }

        void RefreshTutorialUi()
        {
            var s = tutorial?.Current;
            ui.Hints.Clear();   // sang bước mới: gợi ý cũ biến mất ngay, UpdateHints vẽ gợi ý của bước mới ở frame sau
            if (s == null || s.panel) { ui.SetTutorial(null); return; }   // bước bảng: hộp nhỏ ẩn, UpdateTutorialPanel mở bảng lớn khi bàn yên
            ResolveHintColors(s, out var a, out var b, out bool barrier);
            ui.SetTutorial(s.text, tutorial.ActionIndex + 1, tutorial.ActionCount, s.hint, a, b, barrier);
        }

        // ----- bảng thông tin lớn (các bước `panel` liền nhau = các trang) -----

        float panelWait;

        // Bước hiện tại là bảng nhưng chưa mở: đợi mọi xe yên + tutorialPanelDelay rồi mở (để người chơi kịp thấy xe vào bãi / nổ).
        void UpdateTutorialPanel()
        {
            if (tutorial == null || !tutorial.IsPanel || ui.IsTutorialPanelVisible || State == null || State.Status != GameStatus.Playing) { panelWait = 0f; return; }
            if (IsAnimating()) { panelWait = 0f; return; }
            panelWait += Time.unscaledDeltaTime;
            if (panelWait >= config.tutorialPanelDelay) { panelWait = 0f; RefreshPanelUi(0); }
        }

        void RefreshPanelUi(int dir)
        {
            var s = tutorial.Current;
            ResolveHintColors(s, out var a, out var b, out bool barrier);
            ui.Guide.Hide(); ui.Hints.Clear();
            AudioManager.Play(dir == 0 ? Sfx.PanelOpen : Sfx.Page);
            ui.SetTutorialPanel(s.text, s.hint, a, b, barrier, tutorial.PanelPage, tutorial.PanelPageCount, dir);
        }

        public void TutorialPanelNext() { if (tutorial != null && ui.IsTutorialPanelVisible && tutorial.PanelNext()) RefreshPanelUi(1); }
        public void TutorialPanelPrev() { if (tutorial != null && ui.IsTutorialPanelVisible && tutorial.PanelPrev()) RefreshPanelUi(-1); }

        // Nút "Chơi!" (hoặc test): bỏ cả nhóm trang, tắt bảng, chơi tiếp. Gọi được cả khi bảng đang chờ mở.
        public void CloseTutorialPanel()
        {
            if (tutorial == null || !tutorial.IsPanel) return;
            tutorial.ClosePanel();
            panelWait = 0f;
            ui.HideTutorialPanel();
            RefreshTutorialUi();
        }

        // ----- gợi ý trên bàn + hình minh hoạ + đồng hồ bãi -----

        readonly List<Vector2Int> frontCells = new List<Vector2Int>();
        readonly List<Vector2> hintPos = new List<Vector2>();
        readonly List<float> hintAng = new List<float>();
        readonly List<Vector2> meterPos = new List<Vector2>();

        // Đi từ sau mũi xe theo hướng xe, gom các ô trống cho tới khi gặp xe/rào (block) hoặc hết lưới. true = có vật chặn.
        bool ScanFront(Car car, List<Vector2Int> free, out Vector2Int block, out Car blocker, out bool isBarrier)
        {
            free.Clear();
            var step = Directions.Step(car.Dir);
            var cell = car.Nose + step;
            block = default; blocker = null; isBarrier = false;
            while (cell.x >= 0 && cell.x < State.Width && cell.y >= 0 && cell.y < State.Height)
            {
                var bars = State.Barriers;   // IReadOnlyList: for (không foreach) để không cấp phát enumerator mỗi ô mỗi khung
                for (int i = 0; i < bars.Count; i++) if (bars[i].Cell == cell) { block = cell; isBarrier = true; return true; }
                blocker = State.GetCarAt(cell);
                if (blocker != null) { block = cell; return true; }
                free.Add(cell); cell += step;
            }
            return false;
        }

        // Màu cho hình minh hoạ: a = xe được chỉ (không có thì xe đầu tiên trên bàn), b = vật chặn (xe), barrier = vật chặn là rào.
        void ResolveHintColors(TutorialStep step, out Color a, out Color b, out bool barrier)
        {
            var hc = State?.BoardCar(step.highlightCar);
            a = hc != null ? config.GetColor(hc.Color) : State != null && State.BoardCars.Count > 0 ? config.GetColor(State.BoardCars[0].Color) : UiTheme.Gold;
            b = UiTheme.Gray; barrier = false;
            if (hc != null && step.hint == "blocked" && ScanFront(hc, frontCells, out _, out var bl, out bool isB))
            {
                barrier = isB;
                if (bl != null) b = config.GetColor(bl.Color);
            }
        }

        // Huy hiệu rào đặt NGOÀI vùng ô có xe: ưu tiên phía trên mép trên của lưới (dưới hộp hướng dẫn, thu nhỏ nếu hẹp), cùng hoành độ với rào; hết chỗ thì ra mép phải/trái lưới.
        void PlaceBarrierBadge(Vector2 target, int setsLeft, Color col)
        {
            const float Gap = 6f, SideGap = 14f;
            float BoxBottom = ui.TutorialBoxBottomFromTop;    // đáy THẬT của hộp hướng dẫn (đổi cỡ hộp thì tự theo)
            if (ui.Stars.Visible) BoxBottom = Mathf.Max(BoxBottom, ui.RectInCanvas(ui.Stars.Rect).yMax);   // bảng sao nằm ngay dưới hộp khi cửa sổ hẹp: huy hiệu phải ở dưới nó
            var cr = ((RectTransform)ui.transform).rect;
            Vector2 lo = new Vector2(float.MaxValue, float.MaxValue), hi = new Vector2(float.MinValue, float.MinValue);
            float cs = config.cellSize;
            for (int i = 0; i < 4; i++)
            {
                var p = WorldToCanvas(new Vector3(((i & 1) == 0 ? -0.5f : board.Width - 0.5f) * cs, config.tileHeight + config.carHeight + config.cabinHeight, ((i & 2) == 0 ? -0.5f : board.Height - 0.5f) * cs));   // cao tới nóc xe: nóc xe hàng trên cùng nhô lên khỏi mép lưới trên màn hình
                lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p);
            }
            float w = TutorialHints.BadgeW, h = TutorialHints.BadgeH, tail = TutorialHints.BadgeTail;
            float free = cr.height * 0.5f - BoxBottom - Gap - hi.y;   // chỗ trống giữa hộp hướng dẫn và mép trên lưới
            float s = Mathf.Clamp(free / (h + tail), 0.7f, 1f);
            var pos = new Vector2(target.x, hi.y + tail + h * s * 0.5f);
            if (free < (h + tail) * 0.7f)
            {
                float sw = w * 0.85f * 0.5f + tail + SideGap;
                if (hi.x + sw < cr.width * 0.5f) { s = 0.85f; pos = new Vector2(hi.x + sw, target.y); }
                else if (lo.x - sw > -cr.width * 0.5f) { s = 0.85f; pos = new Vector2(lo.x - sw, target.y); }
            }
            float m = w * s * 0.5f + 10f;
            pos.x = Mathf.Clamp(pos.x, -cr.width * 0.5f + m, cr.width * 0.5f - m);
            ui.Hints.ShowBarrier(pos, setsLeft, col, target, s);
        }

        // Vẽ gợi ý của bước hiện tại trên bàn: path / blocked (mũi tên dọc đường đi, X ở vật chặn) hoặc barrier (huy hiệu số bộ trên rào).
        void UpdateHints(TutorialStep step)
        {
            var hints = ui.Hints;
            if (step.hint == "barrier")
            {
                var cell = new Vector2Int(step.barrierX, step.barrierY);
                var bv = BarrierAt(cell);
                bool found = false; BarrierInfo info = default;
                for (int i = 0; i < State.Barriers.Count; i++) if (State.Barriers[i].Cell == cell) { info = State.Barriers[i]; found = true; }
                if (bv == null || !found) { hints.Clear(); return; }
                ResolveHintColors(step, out var col, out _, out _);
                PlaceBarrierBadge(WorldToCanvas(bv.transform.position + Vector3.up * 0.5f), State.SetsLeft(info), col);
                return;
            }
            if (step.hint != "path" && step.hint != "blocked") { hints.Clear(); return; }
            var car = State.BoardCar(step.highlightCar);
            if (car == null) { hints.Clear(); return; }
            bool blocked = ScanFront(car, frontCells, out var bc, out _, out _);
            var dir = Directions.Step(car.Dir);
            if (step.hint == "path" && !blocked) frontCells.Add((frontCells.Count > 0 ? frontCells[frontCells.Count - 1] : car.Nose) + dir);   // một ô nữa ra ngoài mép lưới
            float cs = config.cellSize, y = config.tileHeight + 0.03f;
            var dirW = BoardView.DirToWorld(car.Dir);
            hintPos.Clear(); hintAng.Clear();
            float size = 60f;
            for (int i = 0; i < frontCells.Count; i++)
            {
                var w = board.CellToWorld(frontCells[i]) + Vector3.up * y;
                var p = WorldToCanvas(w);
                var q = WorldToCanvas(w + dirW * 0.3f * cs);
                hintPos.Add(p); hintAng.Add(Mathf.Atan2(q.y - p.y, q.x - p.x) * Mathf.Rad2Deg);
                if (i == 0) size = Mathf.Clamp(Mathf.Abs(WorldToCanvas(w + Vector3.right * 0.5f * cs).x - WorldToCanvas(w - Vector3.right * 0.5f * cs).x) * 0.6f, 50f, 120f);
            }
            bool cross = step.hint == "blocked" && blocked;
            hints.ShowRoute(step.hint, hintPos, hintAng, size, cross, cross ? WorldToCanvas(board.CellToWorld(bc) + Vector3.up * (y + 0.35f)) : Vector2.zero);
        }

        // Đồng hồ chỗ bãi chờ: hàng chấm ngay dưới dãy ô bãi, lấp theo số xe trong bãi (GameState.Bank.Count).
        void UpdateBankMeter()
        {
            if (State == null || board == null || CurrentLevel == null) { ui.Meter.Hide(); return; }
            int n = board.BankSize;
            int maxLen = 2;
            foreach (var c in CurrentLevel.cars) if (c.length > maxLen) maxLen = c.length;
            float cs = config.cellSize;
            float depth = maxLen * cs * config.bankCarScale + 0.3f * cs;   // cùng công thức bankDepth của BoardView
            meterPos.Clear();
            for (int i = 0; i < n; i++)
            {
                var s = board.BankSlot(i);
                meterPos.Add(WorldToCanvas(new Vector3(s.x, config.tileHeight, s.z - depth * 0.5f - 0.3f * cs)));
            }
            float d = n > 1 ? Mathf.Clamp(Mathf.Abs(meterPos[1].x - meterPos[0].x) * 0.46f, 16f, 34f) : 28f;
            ui.Meter.Show(meterPos, d, State.Bank.Count, n);
        }

        // Bảng tiêu chí sao: đọc rect THẬT của HUD (Bar) và hộp hướng dẫn. Đủ chỗ bên phải thanh HUD thì nằm góc trên phải ngang mép trên thanh;
        // không đủ (cửa sổ hẹp, màn dọc) thì dính ngay dưới hộp hướng dẫn (nếu đang hiện) hoặc dưới thanh HUD, căn mép phải với phần tử đó. Luôn trong Canvas, không giao Bar/hộp.
        const float StarMargin = 12f, StarGap = 10f;
        void StarPlacement(float cw, bool portrait, bool boxShown, out float right, out float top, out Vector2 size)
        {
            size = ui.Stars.SizeFor(portrait ? StarPanel.PortraitScale : 1f);
            float half = cw * 0.5f;
            var bar = ui.BarRectFor(cw);
            var box = boxShown ? ui.TutorialBoxRect(portrait, cw) : default;
            var side = new Rect(half - StarMargin - size.x, bar.yMin, size.x, size.y);
            if (half - bar.xMax >= size.x + 2f * StarMargin && !(boxShown && side.Overlaps(box))) { right = StarMargin; top = bar.yMin; return; }
            var rf = boxShown ? box : bar;
            top = rf.yMax + StarGap;
            right = Mathf.Clamp(half - rf.xMax, StarMargin, Mathf.Max(StarMargin, cw - size.x - StarMargin));
        }

        float StarPanelBottom(float cw, float ch)
        {
            StarPlacement(cw, ch > cw, tutorial != null, out _, out float top, out var size);
            return top + size.y;
        }

        void UpdateStarPanel()
        {
            if (State == null || CurrentLevel == null) { ui.Stars.Hide(); return; }
            var cr = ((RectTransform)ui.transform).rect;
            bool portrait = cr.height > cr.width;
            StarPlacement(cr.width, portrait, ui.IsTutorialVisible, out float right, out float top, out _);
            ui.Stars.Show(StarMaxBank, StarMaxBlocked, stats, right, top, portrait ? StarPanel.PortraitScale : 1f);
        }

        bool IsAnimating()
        {
            if (matches.Count > 0) return true;
            foreach (var v in views.Values) if (v != null && v.Busy) return true;
            foreach (var b in barriers.Values) if (b != null && b.Busy) return true;
            return false;
        }

        void UpdateResult()
        {
            if (State == null || State.Status == GameStatus.Playing || resultShown) return;
            if (IsAnimating()) { idleTimer = 0f; return; }
            idleTimer += Time.deltaTime;
            if (idleTimer < config.resultDelay) return;
            resultShown = true;
            bool won = State.Status == GameStatus.Won;
            AudioManager.Play(won ? Sfx.Win : Sfx.Lose); AudioManager.Duck(won ? 3f : 2.5f);
            if (won) ui.ShowWin(!HasNext, LastStars); else ui.ShowLose();
        }

        // ----- input: chuột + cảm ứng (legacy Input), gọi chung TapCar -----

        void HandleInput()
        {
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase != TouchPhase.Began) continue;
                    if (PointerOverUi(t.fingerId)) tapLockUntil = Time.unscaledTime + TapLockAfterUi; else TapAtScreen(t.position);
                }
            }
            else if (Input.GetMouseButtonDown(0))
            {
                if (PointerOverUi(-1)) tapLockUntil = Time.unscaledTime + TapLockAfterUi; else TapAtScreen(Input.mousePosition);
            }
        }

        // Chạm nhanh liên tiếp vào nút UI ("Màn tiếp", "Chơi lại"): nút đổi màn xong thì lần chạm kế tiếp rơi xuống bàn và ăn nhầm một xe của màn mới.
        // Khoá chạm xe 0.3 giây (giờ thật) sau mỗi lần chạm trúng UI và sau mỗi lần nạp màn. Chỉ áp cho chạm màn hình thật; TapCar (test, mã) không bị khoá.
        const float TapLockAfterUi = 0.3f;
        float tapLockUntil;
        public bool TapLocked => Time.unscaledTime < tapLockUntil;

        static bool PointerOverUi(int fingerId)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            return fingerId < 0 ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(fingerId);
        }

        // Chạm vào bàn tại toạ độ màn hình. false = bị khoá (vừa chạm UI / vừa nạp màn) hoặc không trúng xe.
        public bool TapAtScreen(Vector2 screenPos)
        {
            if (TapLocked) return false;
            var ray = mainCamera.ScreenPointToRay(screenPos);
            if (!Physics.Raycast(ray, out var hit, 200f)) return false;
            var v = hit.collider.GetComponentInParent<CarView>();
            if (v == null) return false;
            TapCar(v.Id);
            return true;
        }
    }
}
