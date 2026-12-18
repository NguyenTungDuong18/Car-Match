# Hướng dẫn code Car Match

Unity 6000.6.7f1, built-in 3D, **Input Handling = legacy Input Manager** (`activeInputHandler: 0`). Lõi game là C# thuần, không phụ thuộc scene. File này trả lời "code nằm ở đâu và sửa thế nào"; còn **vì sao chọn từng con số (giá trị, lý do, mục đích)** nằm ở [THONG_SO.md](THONG_SO.md). File [PHONG_VAN.md](PHONG_VAN.md) là tài liệu ôn bảo vệ (tạo màn tại chỗ bằng công cụ, bảng sửa nhanh, câu hỏi khó, checklist).

Mục lục:

1. Tổng quan và cây thư mục
2. Luật game và toạ độ
3. Kiến trúc và luồng dữ liệu
4. Class trong Core
5. Class trong Game: 5.1 Controller, 5.2 Views (bàn, xe, cảnh, camera), 5.3 UI, 5.4 Sảnh và tiến trình, 5.5 Hình ảnh xe và cảnh, 5.6 Hướng dẫn cầm tay, 5.7 Khen thưởng, sao, thành tựu, 5.8 Âm thanh và bảng Cài đặt
6. Dữ liệu màn: 6.1 Thêm màn mới, 6.2 Sửa màn hướng dẫn, 6.3 Rào chắn và màn 2-5, 6.4 Tạo màn bằng công cụ (bộ sinh màn)
7. Muốn chỉnh X thì sửa ở đâu
8. Dựng scene, build WebGL, chạy test: 8.1 Dựng lại scene, 8.2 Build WebGL và đẩy lên GitHub Pages, 8.3 EditMode test, 8.4 PlayMode test, 8.5 Xuất số liệu màn
9. Demo khi phỏng vấn

## 1. Tổng quan và cây thư mục

Game: xếp xe ra bãi chờ, đủ 3 xe cùng màu thì biến mất, bãi chờ đầy thì thua. Có **rào chắn** xanh-trắng chặn đường xe, mở ra sau khi xoá đủ N bộ 3. Mở `Assets/Scenes/Main.unity` rồi bấm Play là vào **sảnh**.

```
Assets/
  Resources/Levels/level_01..05.json   <- DỮ LIỆU MÀN (thêm màn = thêm file ở đây)
  Resources/Models/Car.fbx, Bus.fbx    <- model xe (xuất từ Blender)
  Resources/Models/Barrier.fbx         <- model rào chắn xanh-trắng (Blender)
  Resources/Audio/                     <- ÂM THANH (tự tổng hợp bằng code, không mẫu tải về): Sfx/*.wav (18 hiệu ứng), Music/bgm.wav (nhạc nền ukulele ~48s lặp), AUDIO_LICENSE.txt
  Fonts/Baloo2.ttf, OFL.txt            <- font UI Baloo 2 (Google Fonts, giấy phép SIL OFL 1.1, có tiếng Việt)
  Scripts/Core/                        <- LÕI LUẬT GAME (C# thuần, không MonoBehaviour)
    LevelData.cs                       <- class dữ liệu khớp JSON (LevelData, CarData, ObstacleData, TutorialStep, có `hint`, `panel`)
    Achievements.cs                    <- 8 thành tựu + RunStats (đếm lượt chạm/combo/công thức SAO), lưu PlayerPrefs
    Direction.cs                       <- enum Direction + Directions.Step()
    Car.cs                             <- 1 xe (bất biến)
    GameState.cs                       <- toàn bộ luật: TryTap, bãi chờ, match, rào chắn, thắng/thua
    LevelSolver.cs                     <- bộ giải tự động + đo độ khó (chứng minh màn giải được)
    LevelGenerator.cs                  <- bộ sinh màn: đặt xe/rào ngẫu nhiên, lọc, giải thử, đo độ khó; ToAscii, ToJson (mục 6.4)
    LevelLoader.cs                     <- đọc JSON / đọc cả thư mục Levels
    LevelValidator.cs                  <- kiểm tra màn hợp lệ
    CarMatch.Core.asmdef
  Scripts/Game/                        <- PHẦN HIỂN THỊ (MonoBehaviour, asmdef CarMatch.Game)
    GameController.cs, BoardView.cs, SceneryView.cs, CarView.cs, BarrierView.cs, CameraRig.cs
    GameUI.cs, UiText.cs, TutorialRunner.cs   <- TutorialRunner: bước + nhóm trang bảng lớn (PanelNext/PanelPrev/ClosePanel/IsFinished)
    TutorialHints.cs                   <- hình minh hoạ hướng dẫn: TutorialArt (hàm vẽ chung), TutorialHints (chevron/X đỏ/huy hiệu trên bàn), TutorialPicto (chuyển sang file riêng)
    TutorialPicto.cs                   <- pictogram động (path/match3/bankFull/blocked/barrier/hud) dùng ở hộp nhỏ VÀ bảng lớn; file riêng để scene giữ được tham chiếu script
    StarPanel.cs                       <- bảng tiêu chí sao (rộng vừa chữ; góc trên phải HUD hoặc dính dưới HUD/hộp hướng dẫn; dựng bằng code, cập nhật trực tiếp; mục 5.7)
    AudioManager.cs                    <- nhạc nền + 18 hiệu ứng (`Sfx`), âm lượng lưu PlayerPrefs (mục 5.8)
    SettingsPanel.cs                   <- bảng Cài đặt kiểu bảng gỗ: 2 thanh trượt âm lượng + nút tắt tiếng (mục 5.8)
    BankMeter.cs                       <- đồng hồ chấm dưới bãi chờ (mọi màn): trắng, cam còn 2 chỗ, đỏ nhịp đập còn 1 chỗ
    UiTheme.cs                         <- MỌI MÀU UI (nền, nút + lip đáy, ruy băng, thẻ kem, chữ) + số đo (bo góc `Rad*`, `LipHeight`, `ShadowDrop`) + hàm Lip/Darker/PaintPlate/Paint
    UiFx.cs                            <- hiệu ứng UI gắn lên object: nhún khi bấm, nhịp phóng/thu, nhịp sáng, bật vào, mờ khi khoá
    HighlightMarker.cs                 <- ngón tay chỉ + vòng sáng + phủ tối (UI, bám theo mục tiêu)
    RewardFx.cs                        <- chữ khen, pháo giấy, toast thành tựu
    UiArt.cs                           <- hình UI vẽ bằng code (bàn tay chỉ và cúp nạp từ ảnh `Resources/UI/hand.png`, `trophy.png`, thiếu ảnh thì vẽ bằng code): tròn, vòng, sao, bàn tay, ô bo góc, cúp, ổ khoá, nhà, chơi lại, bánh răng, loa, nốt nhạc, tấm gỗ, mũi tên, xe, nền gradient, thân xe (`CarBody`, `CarDetail`), dấu X (`Cross`), rào (`Barrier`)
    Progress.cs                        <- lưu tiến trình + sao mỗi màn (PlayerPrefs)
    GameConfig.cs                      <- định nghĩa mọi số chỉnh được
    PopBurst.cs, Fx.cs, ViewUtil.cs, ScreenshotUtil.cs
  Editor/SceneBuilder.cs, BuildScript.cs <- dựng scene + toàn bộ UI, build WebGL (chỉ Editor)
  Editor/AudioImportSettings.cs        <- tự đặt cách nạp cho mọi file trong Resources/Audio (hiệu ứng nạp sẵn, nhạc nén trong bộ nhớ)
  Editor/LevelStatsExporter.cs         <- xuất số liệu mọi màn ra docs/LEVEL_STATS.md + level_stats.csv (mục 8.5)
  Editor/LevelGeneratorWindow.cs       <- cửa sổ menu Car Match > Tạo màn mới: sinh, xem, lưu level_NN.json, mở khoá màn để chơi thử (mục 6.4)
  WebGLTemplates/CarMatch/             <- trang index.html của bản WebGL (giới hạn độ phân giải vẽ trên điện thoại: `Math.min(window.devicePixelRatio, 2)`)
  Scenes/Main.unity                    <- scene duy nhất
  Settings/GameConfig.asset            <- giá trị các số chỉnh được
  Materials/CarBase.mat                <- material gốc, mọi màu xe nhân bản từ đây
  Resources/UI/hand.png                <- ảnh bàn tay chỉ (Microsoft Fluent Emoji 3D "Backhand index pointing up", giấy phép MIT; nguồn + giấy phép ở `hand_LICENSE.txt`)
  Resources/UI/trophy.png              <- ảnh cúp thành tựu (Microsoft Fluent Emoji 3D "Trophy", giấy phép MIT, `trophy_LICENSE.txt`; cần `isReadable` bật để tạo bản xám)
  Tests/EditMode/                      <- 68 test lõi (GameStateTests.cs, LevelTests.cs, BarrierTests.cs, AchievementTests.cs, LevelGeneratorTests.cs)
  Tests/PlayMode/                      <- 67 test chơi thật trong scene (56 chạy + 11 ảnh; PlayModeTests.cs, UiScreenshotTests.cs, AudioTests.cs)
Art/Blender/vehicles.blend             <- nguồn Blender của Car/Bus
Art/Blender/props.blend                <- nguồn Blender của rào chắn
Art/Audio/make_sfx.py, make_music.py   <- script Python (numpy) TỔNG HỢP hiệu ứng và nhạc nền, ghi ra Assets/Resources/Audio
README.md                              <- 1 trang trả lời 4 câu của đề, link chơi + repo, nguồn tài nguyên
docs/AI_USAGE_LOG.md                   <- log dùng AI
docs/PHONG_VAN.md                      <- tài liệu ôn phỏng vấn (nói 30 giây, tạo màn tại chỗ, sửa nhanh, câu hỏi khó, bẫy cần tránh, checklist)
docs/THONG_SO.md                       <- từng thông số: giá trị, lý do chọn, mục đích (đối chiếu với mục 7 của file này)
docs/HUONG_DAN_CODE.md                 <- file này
docs/LEVEL_STATS.md, level_stats.csv   <- số liệu mọi màn + thông số GameConfig (do code sinh, mục 8.5)
.ai/run_tests.ps1                      <- script chạy test trên bản sao project (mục 8.3; file riêng cho AI, không đẩy GitHub)
```

## 2. Luật game và toạ độ

- Lưới `width` x `height`. Ô **(0,0) ở góc dưới-trái**, `x` tăng sang phải, `y` tăng lên trên.
- Xe: `x,y` = ô **ĐUÔI**; `dir` = hướng **MŨI**; `length` (mặc định 2) ô kéo dài từ đuôi theo `dir`.
- Chạm xe: nếu mọi ô từ trước mũi tới mép lưới theo `dir` đều trống thì xe **rời bàn, vào bãi chờ**. Có xe chặn thì **Blocked**, không gì thay đổi (không phạt).
- Bãi chờ `bankSize` chỗ (mặc định 7). Xe vào bãi **luôn đậu ở cuối hàng**, sát xe cuối cùng (không chen vào giữa nên không xe nào bị dịch chỗ; bãi `[đỏ, xanh]` thêm 1 xe đỏ thành `[đỏ, xanh, đỏ]`). Đủ **3 xe cùng màu** (ở bất kỳ vị trí nào trong bãi) thì xóa 3 xe đó, các xe còn lại dồn lại lấp chỗ trống.
- **Rào chắn**: mỗi rào chiếm 1 ô, **xe không đi xuyên qua** (chạm xe mà đường tới mép lưới có rào đang đóng thì **Blocked**, giống bị xe chặn). Mỗi rào có `opensAfter` = số **bộ 3 đã xoá** để rào mở: `opensAfter: 2` nghĩa là sau khi xoá bộ 3 thứ hai thì rào biến mất. `opensAfter: 0` = rào **vĩnh viễn** (dùng làm tường định hình bàn; màn nào vì rào vĩnh viễn mà không giải được sẽ bị `LevelSolver` bắt). Rào hiển thị số = số bộ 3 còn phải xoá. Rào đã mở thì ô trống như thường.
- **Thắng**: bàn trống và bãi trống (rào vĩnh viễn không cản thắng). **Thua**: sau khi xử lý match, bãi đầy. Đã thắng/thua thì `TryTap` trả `GameOver`.

Ví dụ xe `x=1, y=0, dir=Up, length=2` (đuôi T, mũi M), lưới 4x4:

```
y=3  .  .  .  .
y=2  .  .  .  .     <- xe đi lên: các ô (1,2),(1,3) phải trống
y=1  .  M  .  .     <- mũi (1,1)
y=0  .  T  .  .     <- đuôi (1,0)
     x0 x1 x2 x3
```
Xe chiếm ô (1,0) và (1,1). Đường đi: (1,2), (1,3). Hết lưới = ra được.

Ví dụ rào trong JSON (key `obstacles` là tuỳ chọn, thiếu thì không có rào):

```json
"obstacles": [
  { "x": 2, "y": 2, "opensAfter": 1 },
  { "x": 4, "y": 1, "opensAfter": 0 }
]
```
Ô (2,2) có rào mở sau 1 bộ 3; ô (4,1) là rào vĩnh viễn. Rào không được ra ngoài lưới, không trùng ô xe hay rào khác, `opensAfter` từ 0 tới tổng số bộ 3 của màn.

## 3. Kiến trúc và luồng dữ liệu

**Core** (`Assets/Scripts/Core`) giữ toàn bộ luật, không biết gì về Unity scene nên test được bằng EditMode. **Game** (`Assets/Scripts/Game`) chỉ vẽ và diễn hoạt ảnh theo kết quả Core trả về; logic cập nhật NGAY khi chạm, hoạt ảnh chạy sau.

```
level_XX.json --> LevelLoader.Parse / LoadAllFromResources --> LevelData
      (LevelValidator.Validate lọc màn lỗi)                        |
                                                                   v
                                                  new GameState(levelData)
                                                                   |
                                    view gọi TryTap(carId) -> TapResult (view đọc kết quả để diễn hoạt ảnh)
```

Luồng chạm -> thắng/thua:

```
Chuột/cảm ứng -> HandleInput (bỏ qua nếu đang chạm UI) -> Physics.Raycast -> CarView.Id
   -> GameController.TapCar(id)         (test cũng gọi hàm này)
   -> GameState.TryTap(id)              (logic cập nhật NGAY, không đợi hoạt ảnh)
        Exited : chèn vào bankView -> CarView.StartExit: dựng lộ trình MẶT ĐẤT (chạy thẳng ra làn đường vòng -> đi vòng
                 xuống đường phía trước -> lái vào ô BankTarget, bo cua, giảm tốc) -> tới nơi (HasArrived) giữ ô bằng SmoothDamp
                 Matched>0: chờ cả 3 xe tới ô -> Pop (phồng rồi biến mất) -> xe còn lại trượt về đúng ô
        Blocked: CarView.PlayBlocked (chạy tới sát xe/rào chặn, giật lùi) + xe hoặc rào bị chặn rung
        Exited + Matched>0: GameController.UpdateBarriers (số đếm ngược các rào giảm, rào đủ điều kiện thì PlayOpen)
   -> Thắng màn có trong danh sách -> Progress.MarkCleared(CurrentIndex)
   -> RunStats.Record + Achievements.OnMatch/OnWin + Progress.SetStars (xem 5.7)
   -> TutorialRunner.OnTap(result)      (qua bước nếu đúng advanceOn; chạm xe khác ở bước khoá bị bỏ qua từ đầu hàm TapCar; bước/bảng thông tin đang chờ mở hoặc đang mở thì TapCar trả null)
   -> UpdateResult: Status != Playing và mọi xe đứng yên >= resultDelay (0.3s) -> hiện bảng Thắng/Thua
```

Vì sao chạm nhanh không lỗi: mỗi xe trong bãi luôn có `BankTarget` tính từ thứ tự mới nhất (`bankView`). Chặng cuối của lộ trình (chạy dọc đường trước tới x của ô rồi rẽ lên) được tính lại mỗi khi `BankTarget` đổi (độ lệch được bù dần, không giật); xe đã tới ô thì SmoothDamp về ô mới. Nên không bao giờ lệch ô hay chồng nhau.

## 4. Class trong Core

| Class / hàm | File | Việc |
|---|---|---|
| `LevelData`, `CarData`, `ObstacleData`, `TutorialStep` | `LevelData.cs` | Dữ liệu JSON. `ObstacleData { x, y, opensAfter }`. `TutorialStep` có thêm `lockToHighlight, pointAt, barrierX, barrierY, praise, hint, panel` (mục 5.6). `LevelData.Normalize()` đặt `length<=0 -> 2`, `bankSize<=0 -> 7`, `obstacles` thiếu -> mảng rỗng (JSON cũ vẫn chạy) |
| `Direction`, `Directions.Step(d)` | `Direction.cs` | Up(0,1) Down(0,-1) Left(-1,0) Right(1,0). `Directions.TryParse(string)` |
| `Car` (`Id, Tail, Dir, Length, Color, Nose, Cells()`) | `Car.cs` | `Id` = chỉ số trong mảng `cars` của JSON |
| `GameState` | `GameState.cs` | Luật game |
| `GameState.TryTap(id)` | `GameState.cs` | Xử lý chạm xe, trả `TapResult` |
| `GameState.CanExit(id)` | `GameState.cs` | Xe có ra được không (không đổi state) |
| `GameState.GetCarAt(cell)` | `GameState.cs` | Xe ở ô đó trên bàn, hoặc `null` |
| `GameState.Clone()` | `GameState.cs` | Bản sao độc lập (cho solver/test), gồm cả trạng thái rào |
| `GameState.ClearedSets`, `Barriers`, `SetsLeft(b)` | `GameState.cs` | Số bộ 3 đã xoá; danh sách rào **còn đóng** (`BarrierInfo`: `Cell`, `OpensAfter`, `Permanent`); số bộ còn phải xoá của một rào (`-1` nếu vĩnh viễn) |
| `LevelSolver.Solve(level, maxNodes)` | `LevelSolver.cs` | DFS trên `Clone()`, nhớ trạng thái đã thất bại, bỏ nhánh bãi đầy. Trả danh sách id xe để thắng hoặc `null` |
| `LevelSolver.PlayGreedyMinId(level)` | `LevelSolver.cs` | Chơi "luôn chạm xe ra được có id nhỏ nhất"; `true` = thắng |
| `LevelSolver.RandomLossRate(level, games, seed)` | `LevelSolver.cs` | Độ khó: tỉ lệ thua khi chạm ngẫu nhiên một xe ra được (mặc định 200 ván, seed 12345) |
| `LevelSolver.MinPeakBank(level, maxNodes)` | `LevelSolver.cs` | Số xe tối thiểu phải cùng có mặt trong bãi (đỉnh, tính cả xe thứ 3 vừa vào trước khi xoá bộ 3, như `RunStats.MaxBank`) trên mọi lời giải thắng. DFS nhớ trạng thái, cắt nhánh khi đỉnh >= kết quả tốt nhất. `-1` = không giải được hoặc quá `maxNodes`. 3 sao khả thi khi `MinPeakBank <= starMaxBank` (chơi không va chạm lần nào thì tiêu chí va chạm luôn đạt) |
| `LevelSolver` (ghi chú) | `LevelSolver.cs` | Match chỉ phụ thuộc SỐ LƯỢNG xe theo màu (không phụ thuộc thứ tự bãi) nên đổi luật đậu xe không làm đổi độ giải được hay độ khó |
| `LevelGenerator.Generate(settings, seed, maxAttempts, targetLossMin, targetLossMax)` | `LevelGenerator.cs` | Sinh một màn giải được theo `GenSettings` (lưới, màu, số bộ mỗi màu, buýt, rào, tường) và khoảng tỉ lệ thua ngẫu nhiên; trả `GenResult` (`Level`, `Solution`, `MinPeakBank`, `RandomLossRate`, `GreedyLoses`, `Attempts`, `Error`, `Note`). Cùng seed ra cùng màn. Mục 6.4 |
| `LevelGenerator.ToAscii(level)`, `ToJson(level)` | `LevelGenerator.cs` | Bản đồ chữ để xem trước (hàng trên cùng là `y` lớn nhất) và JSON cùng định dạng `level_0N.json` (`LevelLoader.Parse` đọc lại được) |
| `LevelLoader.Parse(json)` | `LevelLoader.cs` | JSON -> `LevelData` (ném lỗi nếu JSON hỏng) |
| `LevelLoader.LoadAllFromResources()` | `LevelLoader.cs` | Đọc `Resources/Levels/*`, sắp theo tên file, **log lỗi và bỏ qua màn hỏng** |
| `LevelValidator.Validate(level)` | `LevelValidator.cs` | Trả `List<string>` lỗi, rỗng = hợp lệ |
| `RunStats` (`Record`, `Stars`) | `Achievements.cs` | Thống kê một lượt chơi: `Taps`, `BlockedTaps`, `MaxBank`, `Combo`. `BankOk(maxBank)`, `BlockedOk(maxBlocked)`, `Stars(maxBank, maxBlocked)` = công thức sao: mỗi sao một tiêu chí, số sao = 1 + số tiêu chí đạt (mục 5.7) |
| `Achievements` (`All`, `OnMatch`, `OnWin(stars, stats, tutorialDone, isFinalLevel)`, `IsUnlocked`, `UnlockedCount`, `Reset`) | `Achievements.cs` | 8 thành tựu, mỗi sự kiện trả danh sách id VỪA mở khoá. Lưu `PlayerPrefs` key `carmatch.ach` |

`LevelValidator` kiểm: `width/height > 0`, `bankSize > 0`, `starMaxBank`/`starMaxBlocked >= -1`, `dir` hợp lệ, `length > 0`, có `color`, mọi ô xe nằm trong lưới và không chồng nhau, mỗi màu có số xe chia hết cho 3, rào nằm trong lưới / không trùng xe hoặc rào khác / `opensAfter >= 0` và không quá tổng số bộ 3 của màn, `advanceOn` nằm trong `tap|exit|blocked|match|barrier|none`, `highlightCar` < số xe, `pointAt` nằm trong `car|bank|barrier|none` (`car` cần `highlightCar` hợp lệ, `barrier` cần đúng ô có rào), `lockToHighlight` cần `highlightCar >= 0`. `hint` KHÔNG được kiểm (giá trị lạ hoặc thiếu = không hình).

`TapResult`:

| Field | Ý nghĩa |
|---|---|
| `Outcome` | `Exited`, `Blocked`, `Invalid` (xe không còn trên bàn), `GameOver` |
| `Car` | xe được chạm |
| `BankIndex` | vị trí xe đậu trong bãi = luôn cuối hàng (số xe trong bãi trước khi vào; tính trước khi xóa match), `-1` nếu không ra |
| `Matched` | 3 xe bị xóa (rỗng nếu không match) |
| `Blocker`, `BlockCell` | xe chặn đầu tiên và ô bị chặn (để chạy tới đó rồi giật lại). Bị rào chặn thì `Blocker = null`, `BlockCell` = ô rào |
| `BlockedByBarrier` | `true` nếu vật chặn là rào đang đóng |
| `OpenedBarriers` | ô các rào vừa mở sau lượt chạm này (khi vừa xoá một bộ 3) |
| `BankOrderAfter` | Id các xe trong bãi sau xử lý, trái -> phải |
| `StatusAfter` | `Playing` / `Won` / `Lost` |

## 5. Class trong Game

Code ở `Assets/Scripts/Game/` (asmdef `CarMatch.Game`).

### 5.1 Controller

| Class | File | Việc |
|---|---|---|
| `GameController` | `GameController.cs` | Gốc: nạp màn, nhận chạm, `TapCar`, ra lệnh hoạt ảnh, kiểm tra thắng/thua, hướng dẫn |
| `GameConfig` | `GameConfig.cs` | **Mọi con số chỉnh được** (tốc độ, màu, camera...). Asset: `Assets/Settings/GameConfig.asset` |
| `UiText` | `UiText.cs` | **Mọi chữ UI cố định** ("Hoàn thành!", "Chơi lại"...) |

Public API của `GameController` (màn admin sau này dùng): `LoadLevel(int index)`, `LoadLevel(LevelData data)` (nạp màn bất kỳ, tự `LevelValidator`), `Restart()`, `NextLevel()`, `PrevLevel()`, `NextOrFirst()`, `TapCar(int carId)` (trả `null` nếu bỏ qua), `ShowLobby()`, `PlayHighest()`, `IsUnlocked(int)`, `Levels`, `CurrentLevel`, `CurrentIndex` (-1 nếu màn ngoài danh sách), `State`, `IsIdle`, `BarrierViewCount` (số rào còn hiển thị), `BarrierAt(cell)`, `Stats` (`RunStats` màn hiện tại), `LastStars` (sao lần thắng gần nhất), `StarMaxBank` / `StarMaxBlocked` (ngưỡng sao hiệu lực của màn hiện tại: JSON `starMaxBank`/`starMaxBlocked` nếu có, không thì `GameConfig`), `UI.Stars` (`StarPanel`), `Tutorial` (`TutorialRunner` hoặc null), `TutorialPanelNext()`, `TutorialPanelPrev()`, `CloseTutorialPanel()` (nút "Chơi!" của bảng lớn).

### 5.2 Views (bàn, xe, cảnh, camera)

| Class | File | Việc |
|---|---|---|
| `BoardView` | `BoardView.cs` | Dựng bãi đỗ nhựa đường + vạch ô + làn bãi chờ, gọi `SceneryView`; đổi ô -> tọa độ thế giới (`CellToWorld`, `BankSlot`); tâm các làn đường cho xe chạy: `RoadLeftX/RightX/BackZ/FrontZ`, `ServiceLaneZ` (làn giữa bàn và bãi chờ, cho xe hướng Down). `Bounds` được nới về phía trước để thấy đường xe lái vào bãi |
| `SceneryView` | `SceneryView.cs` | Cảnh vật tĩnh quanh bãi, dựng dưới node `Scenery` (xem 5.5): mỗi loại vật một hàm (`Ground`, `Road`, `Sidewalk`, `Houses`, `Plants`, `FrontGarden`, `Furniture`, `Lamps`), vị trí tất định (seed theo kích thước bãi), cuối cùng `StaticBatchingUtility.Combine` và trả về danh sách mesh gộp (`Build` trả `List<Mesh>`; `BoardView.DestroyOwnedMeshes`, do `GameController.ClearView` gọi, huỷ chúng vì Unity KHÔNG tự huỷ mesh gộp khi Destroy cảnh: quên là game rò mesh mỗi lần vào màn và lag dần). Hằng `LaneInset` = khoảng từ mép bãi tới tâm làn đường (một nguồn cho cả vạch đứt lẫn lộ trình xe) |
| `BarrierView` | `BarrierView.cs` | 1 rào: nạp `Models/Barrier` (thiếu thì hộp sọc xanh-trắng dự phòng + cảnh báo), đặt ở tâm ô, `y = tileHeight`; xoay 90° khi rào có hàng xóm trên/dưới mà không có trái/phải (`GameController.BuildBarriers`). Nhãn số đếm ngược = nền tròn + `TextMesh` (font `LegacyRuntime.ttf`) luôn quay về camera, **chỉ rào có `opensAfter > 0` mới có số**; `SetRemaining(n)` đổi số (nhún nhẹ), `PlayShake(dir)` rung khi xe va, `PlayOpen()` nâng lên + thu nhỏ + `Fx.Puff`/`Fx.Ring` xanh rồi tự huỷ. Không có collider nên không chặn chạm xe; là con của `LevelView` nên Restart dọn sạch. Số chỉnh được: `GameConfig` mục "Rào chắn" |
| `CarView` | `CarView.cs` | 1 xe: model FBX (xem 5.5) + hoạt ảnh. 3 mode: `OnBoard` -> `Driving` (chạy theo lộ trình: `BuildFixedRoute` + `BuildPieces` = đoạn thẳng + cung bo cua, `Eval(u)` lấy vị trí/hướng; `DriveStep` lo tốc độ, yaw, nghiêng, khói) -> `Parked` (giữ ô, `ParkedStep`). Cũng lo giật blocked (có tia va chạm) và nổ (có sóng tròn). Nghiêng/ngóc áp lên child `Model` |
| `Fx` | `Fx.cs` | Hiệu ứng nhỏ không collider/không đổ bóng, dùng material Fade `Assets/Materials/FxFade.mat` (gán ở `GameConfig.fxMaterial`; Standard, Rendering Mode = Fade) nên mờ dần bằng alpha: `Fx.Puff` (hạt khói/bụi/tia, giới hạn `fxMaxParticles`), `Fx.Ring` (nhẫn phẳng nở rộng: vòng sáng khi đỗ `ParkRing`, sóng khi nổ `MatchWave`). Màu/alpha đổi qua `MaterialPropertyBlock`. Hạt là con của `LevelView` nên dọn cùng màn |
| `CameraRig` | `CameraRig.cs` | Tự căn camera nghiêng cho mọi tỉ lệ màn hình (`Fit`) |
| `HighlightMarker` | `HighlightMarker.cs` | Lớp hướng dẫn trong Canvas (`GuideLayer`): vòng sáng nhịp đập + ngón tay chỉ nhấn lặp + phủ tối quanh mục tiêu. `GameController.UpdateGuide` gọi `Point(vị trí Canvas, kích thước, tròn/khung, tối?)` mỗi frame; `Hide()`, `Nudge()` (ngón nhún khi chạm nhầm). Bàn tay: sprite `UiArt.Hand` nạp từ ảnh `Assets/Resources/UI/hand.png` (Microsoft Fluent Emoji 3D "Backhand index pointing up", MIT, nguồn ở `hand_LICENSE.txt`); thiếu ảnh thì tự rơi về bàn tay vẽ bằng code. `UiArt.HandPivot` = đầu ngón trỏ (property; với ảnh là `HandPivotPng` = (0.39, 0.88), đổi ảnh khác thì đo lại số này). Bóng đổ cứng `FingerShadow` luôn bật (không còn cờ `HandHasShadow`). Hiển thị `HandSize` 130px, nghiêng `HandTilt` 30°, đi vào từ dưới-phải (`HandBack` 46px lùi xa mục tiêu; sát mép phải, cách `HandReach` 100px, thì tự lật sang trái), vòng gợn `FingerRipple` nở ở đầu ngón mỗi lần nhấn. Cỡ/góc/độ lệch là hằng số đầu file (`HandSize`, `HandTilt`, `HandBack`, `HandReach`, `ShadowOffset`) |
| `PopBurst`, `ViewUtil`, `ScreenshotUtil` | cùng thư mục | Vài mảnh vỡ xoay, văng lên rồi mờ dần (material Fade) khi nổ / tạo cube + material (`MaterialCache`, `Prim`, `Ease`) / chụp ảnh PNG |

### 5.3 UI

`GameUI` (`GameUI.cs`) điều khiển HUD, hộp hướng dẫn, bảng Thắng/Thua, sảnh, bảng thành tựu. Tham chiếu do `SceneBuilder` gán; chữ cố định lấy từ `UiText`. **Toàn bộ UI được dựng bằng code ở `Assets/Editor/SceneBuilder.cs`** (`BuildUi`, `BuildLobbyUi`, `BuildAchievementsUi`; Canvas 1080x1920), nên sửa bố cục = sửa file này rồi chạy lại `SceneBuilder.Rebuild` (mục 8.1). Thứ tự lớp trong Canvas (dưới lên): `GuideLayer` (ngón tay) < HUD < hộp hướng dẫn < bảng Thắng < bảng Thua < sảnh < bảng thành tựu < `RewardRoot` (chữ khen, pháo giấy, toast) < `TutorialPanel` (bảng thông tin lớn của hướng dẫn; trên nó chỉ còn `SettingsPanel` (bảng Cài đặt, mục 5.8): chữ khen và toast nằm DƯỚI lớp tối của bảng nên không bao giờ đè lên chữ của bảng).

**Phong cách:** ít chữ, nhiều biểu tượng. Font **Baloo 2** (`Assets/Fonts/Baloo2.ttf`, `SceneBuilder` nạp lúc dựng; thiếu file thì dùng font mặc định). Chữ trắng đậm có viền tối (`Stroke`), nút nổi có "gờ" đáy (`lip`), bảng là thẻ kem có ruy băng phẳng màu teal/nâu. Phong cách phẳng có chiều sâu (không còn dải gel nửa trên: chỉ một vạch sáng 5px sát mép trên mặt nút), ít màu: nút chỉ xanh lá (chính), xanh dương (phụ), đỏ (thoát/nguy hiểm), vàng cho huy hiệu và sao.

- **Màu**: gom hết ở `UiTheme.cs` (`BgTop/BgBottom` nền sảnh, `Bar` thanh HUD, `Overlay` lớp phủ tối; mỗi màu nút có màu mặt + màu gờ đáy: `Green/GreenLip`, `Blue/BlueLip`, `Red/RedLip`, `Gold/GoldLip/GoldEdge`, `Gray/GrayLip`; ruy băng phẳng `Teal` (Cách chơi, Thắng) và `Brown` (Thua, Thành tựu); thẻ kem `Cream/CreamEdge/CreamLip/CreamDeep/CellEdge`, chữ nâu `Ink/InkSoft`, `StarOn/StarOff`, bóng cứng `ShadowColor`). Số đo (px Canvas 1080): bo góc `RadCard` 48 (thẻ), `RadButton` 36 (nút lớn), `RadIcon` 24 (nút icon), `RadCell` 28 (ô con); gờ đáy `LipHeight` 10 (nút lớn) / `LipIcon` 6 (nút icon); `ShadowDrop` 8 (bóng đổ xuống). `Lip(face)` trả màu gờ của một màu mặt (bảng cố định cho các màu nút, màu khác thì tối đi), `Darker(c)`, `PaintPlate(root, face, lip)` / `Paint(Button, face)` đổi màu nút lúc chạy (sảnh dùng để tô thẻ màn). Chữ trắng trên nút/ruy băng có viền 3px màu lip của chính nút đó.
- **Khối dựng** (hàm trong `SceneBuilder.cs`): `Plate` (tấm nổi: gờ đáy + mặt + vạch sáng `Highlight` 5px), `MakeButton` (nút chữ), `MakeIconButton` (nút chỉ có biểu tượng), `Card` (thẻ kem: root = viền, con `Face` = mặt, con `Inner` = lớp kem; có bóng, bật vào), `CreamPanel` (khung kem nhỏ), `Cell` (ô con kem đậm có viền, dùng cho ô hình/hộp gợi ý/hàng thành tựu), `Ribbon` (ruy băng tiêu đề phẳng teal hoặc nâu), `Overlay` (lớp phủ tối, có `UiFx.fadeIn`), `Stroke` (chỉ còn viền chữ `Outline` màu lip của nút, không còn bóng).
- **Hiệu ứng** (`UiFx.cs`, gắn lên object lúc dựng scene nên được lưu trong scene): `press` nhún khi bấm, `pulse` (biên độ, vd 0.03) nhịp phóng/thu của tiêu đề và nút Chơi, `pulseAlpha` nhịp sáng/mờ (viền màn đang tới, sao nền sảnh), `popIn` thẻ bật vào khi hiện (scale 0.85 -> 1.05 -> 1 trong 220ms), `fadeIn` lớp phủ mờ dần vào (180ms), `Bump()` (gọi từ code) làm object nảy một nhịp; `press` nhún còn 0.95, `dimWhenDisabled` mờ nút bị khoá. Tất cả dùng `Time.unscaledDeltaTime`.
- **Hình vẽ bằng code** ở `UiArt.cs` (chỉ bàn tay chỉ và cúp là ảnh ngoài): `Circle`, `Ring`, `Round` (ô bo góc 9-slice), `RoundRing`, `Hole`, `Star`, `Hand`, `Trophy(holder, gold)` (nạp ảnh `Resources/UI/trophy.png`, Microsoft Fluent Emoji 3D "Trophy", MIT; cúp xám của thành tựu chưa đạt được tạo từ chính ảnh đó MỘT lần rồi nhớ lại; thiếu ảnh thì rơi về cúp vẽ bằng khối) và các biểu tượng `Lock` (ổ khoá), `Home`, `Replay` (vòng mũi tên), `Gear` (bánh răng), `Note` (nốt nhạc), `Speaker` / `SpeakerOff` (loa / loa gạch chéo), `WoodBoard` (tấm bảng gỗ vẽ bằng pixel: ván, vân gỗ, viền), `ArrowLeft`, `ArrowRight`, `Car` (xe ở sảnh), `Gradient(top, bottom)` (nền sảnh). `GameUI.Init` gán sprite vào các nút icon (`SetIcon`), nền gradient cho sảnh và thay mọi ô 9-slice bằng `UiArt.Round` vì sprite mặc định của Unity hiện vuông khi dựng scene ở batchmode.
- **HUD** (thanh bo góc bán trong suốt ở mép trên): chỉ biểu tượng, nút nhà (về sảnh), mũi tên trái/phải (màn trước/sau, mờ khi không đi được), huy hiệu vàng chứa số màn, tên màn, nút bánh răng (Cài đặt âm thanh, bên trái nút chơi lại) và nút vòng tròn xanh dương (chơi lại; HUD chỉ còn xanh dương + vàng). Bề rộng thanh = `min(1056, rộng Canvas - 24)` (`GameUI.Update`, đọc rect thật bằng `GameUI.BarRectFor`): trên điện thoại dọc Canvas chỉ ~980px nên thanh co lại cho khỏi bị cắt. Không còn chữ "Sảnh", "Chơi lại" hay `<` `>` ở HUD.
- **Bảng Thắng / Thua / Thành tựu**: thẻ kem có ruy băng (teal "Hoàn thành!" và "Cách chơi", nâu thua và "Thành tựu"), bật vào bằng `popIn`. Bảng thành tựu có danh sách **cuộn được** (`ScrollRect`, hàng nhân bản từ hàng mẫu ẩn).
- Tên màn dài tự thu cỡ chữ cho vừa 1 dòng (`GameUI.FitTitle`, chạy lại khi đổi cỡ cửa sổ).
- Hộp hướng dẫn nằm trong `BuildUi` nhưng thuộc mục 5.6.

### 5.4 Sảnh và tiến trình

- Mở game vào **sảnh** (không tự nạp màn). Nền gradient tím-xanh có vòng và sao trang trí nhấp nháy. Từ trên xuống: xe + tên game "Car Match" (nhịp phóng/thu), nhãn "Màn cao nhất: N" (hoặc "Đã phá đảo tất cả!"), nút **Chơi** (vào màn cao nhất đã mở), nút **Thành tựu N/8** có cúp (mở bảng danh sách), nút bánh răng **Cài đặt** ở góc trên phải, lưới **thẻ màn** (5 cột, tự sinh theo `Levels.Count`).
- Thẻ màn có 3 trạng thái (`GameUI.ShowLobby`): **khoá** = xám, **chỉ có ổ khoá** (không số, không chữ, không sao, không bấm được); **màn đang chơi tới** = xanh lá, viền vàng nhấp nháy (`GlowRing`) + số + 3 sao; **đã qua** = xanh dương + số + sao tốt nhất. Bấm thẻ đã mở thì `LoadLevel(i)`.
- **Không còn nút "Xoá tiến trình"** (đã bỏ `GameController.ResetProgress` và `UiText.ResetProgress/Locked`). Muốn xoá khi demo/thử: Unity Editor, dừng Play, menu **Edit > Clear All PlayerPrefs**. `Progress.Reset()` vẫn còn nhưng chỉ để test dọn dữ liệu.
- Trong màn: nút nhà ở HUD về sảnh; bảng Thắng và bảng Thua cũng có nút về sảnh.
- Code: `Progress.cs` (lưu), `GameController.ShowLobby/PlayHighest/IsUnlocked`, `GameUI.ShowLobby(levelCount)` (dựng lưới từ thẻ mẫu ẩn `LevelButtonTemplate`), UI dựng ở `SceneBuilder.BuildLobbyUi`, chữ ở `UiText`, màu ở `UiTheme`. Test đọc trạng thái thẻ qua `GameUI.LevelButtonShowsLockOnly(i)`, `LevelButtonStars(i)`.
- Lưu bằng `PlayerPrefs` key **`carmatch.unlocked`** (int = số màn đã mở, tối thiểu 1; thắng màn cuối = số màn + 1 nghĩa là phá đảo). Chạy được trên WebGL.
- Thắng màn `CurrentIndex >= 0` thì `Progress.MarkCleared`. Màn nạp từ `LevelData` ngoài danh sách (`CurrentIndex = -1`) không ghi tiến trình. `LoadLevel(int)` không chặn màn khoá (chỉ UI chặn), `NextLevel/HasNext` chỉ đi tới màn đã mở.
- Sao tốt nhất mỗi màn: key **`carmatch.stars.{index}`** (0-3), chỉ ghi khi cao hơn (`Progress.Stars/SetStars`). Thành tựu: key `carmatch.ach`.

### 5.5 Hình ảnh xe và cảnh

- Model: `Assets/Resources/Models/Car.fbx` (dài 1.8, xe 1-2 ô) và `Bus.fbx` (dài 2.8, xe >= 3 ô). Nguồn Blender: `Art/Blender/vehicles.blend` (xuất lại FBX rồi ghi đè 2 file này, giữ nguyên tên file).
- Quy tắc trong `CarView.Build`: `Length <= 2` -> Car, `>= 3` -> Bus; scale đều bằng `cellSize`; xe >= 4 ô kéo giãn riêng trục Z cho vừa; xe 1 ô thu nhỏ cho vừa ô. Đáy bánh đặt ở `y = tileHeight` (mặt nhựa đường). Thiếu file model -> cảnh báo `[CarView] Thiếu model` và dùng hộp dự phòng (`BuildPrimitive`).
- Đầu xe = +Z cục bộ của model (đã kiểm sau import, không xoay bù). Slot material **Body** (trắng) được thay bằng màu `palette` của xe (10 màu: Red, Blue, Green, Yellow, Purple, Orange, Pink, Cyan, White, Brown), tìm **theo tên "Body"** vì Unity xáo thứ tự slot khi import (Car: Body là slot 3, Bus: slot 2). Các slot còn lại (Glass, Tire, Light, TailLight, Trim) dùng chung material của FBX. Đèn pha vàng ở đầu, đèn hậu đỏ ở đuôi, mũi tên Trim trên nóc chỉ về đầu.
- Chỉ báo đầu xe thứ hai: mũi tên sơn dạng `>` màu `headlightColor` trên mặt đường ngay trước mũi xe (`CarView.noseArrow`), ẩn khi xe rời bàn.
- Cảnh: `BoardView` dựng nền nhựa (`Lot`) + vạch sơn trắng chia ô bàn + làn bãi chờ có vạch chia chỗ; `SceneryView` dựng phần còn lại thành khu phố nhỏ, tất cả dưới node `Scenery` (con của `Board` -> `LevelView`, Restart/đổi màn dọn sạch):
  - `Ground`: cỏ 160x160 + 16 mảng cỏ tròn khác tông (sáng/sẫm) rải ngoài vỉa hè.
  - `Road`: đường vòng rộng 1.2 có vạch đứt, lề thấp, 2 vạch qua đường kiểu phím đàn (đường sau + đường phải, không ở đường trước nơi xe rẽ vào bãi; vạch đứt tự chừa chỗ).
  - `Sidewalk`: vỉa hè be lát gạch (ron mảnh cách ~1.2) bao ngoài đường.
  - `Houses` + `Plants`: nhà thấp (tường + mái chữ A + cửa sổ, nhà chẵn có cửa, nhà lẻ là cửa hàng có mái hiên) ở hàng sau và hai bên; cây 3 kiểu (tròn, thông 2 tầng nón, bụi thấp) theo mẫu chuỗi `"BPBTBS"` (B nhà, T cây tròn, P thông, S bụi, `.` trống); hàng cây ngoài xa lấp chỗ trống ở màn ngang. Mẫu chuỗi + hàm `Row` quyết định ai đứng ở ô nào.
  - `FrontGarden`: hàng rào cây thấp xen bồn hoa pastel dọc vỉa hè trước (cao <= 0.3 để không che bàn).
  - `Furniture`: biển P (góc trước-trái), 2 ghế đá + thùng rác. `Lamps`: 4 cột đèn cần cong đứng giữa vỉa hè.
  - Nón và mái chữ A không có sẵn trong Unity nên dựng mesh bằng code (`Cone`, `Gable`, `Flat`).
  - Chỉ vật cao (cây, nhà, cột) đổ bóng; mọi renderer được gộp tĩnh (`StaticBatchingUtility.Combine`). Màn 5 (lớn nhất) có 229 GameObject cảnh (giới hạn ~350, có test kiểm).
  - Không có collider nào dưới `Board` (test `Scenery_HasNoColliders_AndNeverBlocksRaycastToCars`: tia từ camera vào tâm mọi xe màn 5 đều trúng đúng xe). Vật phía trước (gần camera) chỉ cao <= 0.3; nhà/cây cao chỉ ở sau hoặc hai bên bãi nên không che ô nào ở góc 55°, cả màn dọc lẫn ngang. Mọi thứ nằm ngoài `Bounds` nên không làm camera lùi xa.
  - Ánh sáng (dựng ở `SceneBuilder.Rebuild`, đổi xong phải chạy lại Rebuild): nắng ấm `sunColor` (cường độ 0.95, bóng mềm độ đậm 0.6), ambient 3 tầng (`ambientSkyColor` trời xanh nhạt, `ambientGroundColor` đất ấm, tầng giữa là trung bình), sương mù tuyến tính 32 -> 90 màu `backgroundColor` (xe cách camera ~20-25 nên không bị bạc; chỉ cỏ xa ăn sương) và nền camera cũng là `backgroundColor`.
  - Màu cảnh nhạt/dịu hơn xe để xe nổi bật (cỏ xanh nhạt, tường kem, mái đất nung/xám xanh/xanh xô thơm, hoa pastel). Muốn đổi màu: các field màu mục "Bối cảnh" ở bảng mục 7.
- Bãi chờ gọn để bàn to hơn trên màn dọc: `bankSlotSpacing` 0.6, `bankCarScale` 0.62.

### 5.6 Hướng dẫn cầm tay (tutorial)

Hướng dẫn có **hai loại bước**. (a) **Bước thao tác** (mặc định): chạm xe thật trên bàn; hiện **hộp nhỏ** phía trên (chữ 56px + hình minh hoạ nhỏ bên trái + chấm tiến độ) và ngón tay chỉ xe. (b) **Bước thông tin** (`"panel": true`): hiện thẳng một **bảng lớn giữa màn** (modal) có hình to, chữ to (68-72px) và 2 mũi tên để lật qua lại; xong thì bấm "Chơi!" để tắt bảng và chơi tiếp. Mọi bước chỉ có **chữ ngắn (<= 6 từ)** + **hình động**. `TutorialRunner` (`TutorialRunner.cs`) là máy trạng thái bước: nhận `TapResult` sau mỗi lần chạm, qua bước thao tác khi đúng `advanceOn` (`tap` = exit hoặc blocked; `exit`; `blocked`; `match` = có bộ 3 bị xoá; `barrier` = có rào vừa mở; `none` = đứng yên ở bước cuối). `LastCompleted` = bước vừa xong (lấy `praise`). Các bước `panel` **liền nhau gộp thành một bảng nhiều trang** (`IsPanel`, `PanelFirst`, `PanelPageCount`, `PanelPage`, `PanelNext()`, `PanelPrev()`); `ClosePanel()` nhảy qua hết nhóm sang bước kế. `IsFinished` = đã đóng bảng cuối (Index vượt cuối) hoặc đang đứng ở bước cuối không phải bảng; `GameController.TapCar` dùng nó cho thành tựu "Học trò giỏi" (`Achievements.OnWin(..., tutorialDone)`), nên thắng khi đã đóng bảng cuối vẫn được thành tựu như trước. `ActionCount`/`ActionIndex` đếm riêng bước thao tác (cho hàng chấm). Chỉ chạy khi `isTutorial = true` và có `tutorialSteps`. Màn 1 (7 bước: 4 bước thao tác + bảng 3 trang) và màn 3 (6 bước: 1 thao tác, bảng 1 trang, 3 thao tác, bảng 1 trang) có hướng dẫn; màn 2, 4, 5 không có (không hiện ngón tay, hộp chữ).

`GameController` đọc `tutorial.Current` để:

- **Khoá input**: `TapCar` bỏ qua xe không phải `highlightCar` khi bước có `lockToHighlight` (trả `null`, ngón tay nhún + hộp chữ lắc). Nếu xe được chỉ đã rời bàn thì tự mở khoá (không bao giờ kẹt).
- **Chỉ mục tiêu** (`UpdateGuide`): `pointAt = car` (xe `highlightCar`), `bank` (cả bãi chờ: khung tính từ toạ độ màn hình của 4 góc ngoài dãy `BankSlot` + lề 20px, ngón tay chỉ giữa khung), `barrier` (rào ở `barrierX, barrierY`), `none`. Ngón tay + vòng sáng bám theo vị trí màn hình mục tiêu. Bước khoá thì phủ tối mọi thứ ngoài mục tiêu (`tutorialDimAlpha`).
- **Hộp hướng dẫn nhỏ** (`GameUI.SetTutorial(text, step, total, hint, a, b, blockerIsBarrier)`, chỉ cho bước thao tác): thẻ sáng 920x150 ở trên (màn dọc/điện thoại to thêm 10% = 1012x165, chữ 56 -> 62px: `GameUI.LayoutTutorialBox` với hệ số `TutPortraitScale` = 1.1, đổi cỡ rect + chữ chứ không dùng `localScale` để chữ không bị mờ; cách mép trên 158, kết thúc ở 308 nên không che bàn; `GameConfig.tutorialReserve` = 230 chừa chỗ cho camera; `GameUI.TutorialBoxBottomFromTop` = khoảng cách thật từ mép trên Canvas tới đáy hộp, dùng để đặt huy hiệu rào), bên trái là khung hình 320x164 (thu theo chiều cao thẻ để lề trên = dưới = trái đều nhau; `TutorialPicto.Recenter` cân hình vẽ vào giữa khung) chứa pictogram, bên phải là chữ **56px** (62px ở màn dọc; chữ + hàng chấm cân giữa vùng còn lại, trượt/mờ vào khi đổi bước). Tiến độ là **hàng chấm** chỉ đếm bước thao tác (`GameUI.TutorialDotCount` = `TutorialRunner.ActionCount`, `TutorialDotIndex` = chấm sáng, từ 0), không còn "Bước x/y". Bước bảng thì hộp này ẩn.
- **Bảng thông tin lớn** (bước `panel`): `GameController.UpdateTutorialPanel` đợi mọi xe đứng yên + `GameConfig.tutorialPanelDelay` (0.45s, để thấy xe vào bãi/nổ trước) rồi gọi `GameUI.SetTutorialPanel(text, hint, a, b, barrier, page, count, dir)`. Bảng gồm lớp phủ tối chặn chạm (`TutorialPanel` trong `SceneBuilder.BuildTutorialPanelUi`), thẻ kem căn giữa màn + ruy băng teal "Cách chơi" (`Card` + `Ribbon` như bảng thắng/thua, bật vào bằng `UiFx.popIn`; ruy băng nhô 70px lên trên thẻ nhưng luôn nằm dưới HUD cao 140), khung hình to (pictogram phóng 1.9x dọc / 2.3x ngang, vẫn chạy hình động; `hint` rỗng thì **ngôi sao vàng lớn** nhún nhẹ), một dòng chữ to, hàng chấm trang, hai nút mũi tên tròn (`UiArt.ArrowLeft/ArrowRight`) hai bên. Nút xanh lá **"Chơi!"** (`tpPlay`) là con trực tiếp của `TutorialPanel`, nằm NGOÀI thẻ, đặt dưới đáy thẻ cách `PlayGap` = 50px, chỉ hiện ở trang cuối (pop-in); mũi tên phải ẩn ở trang cuối (mũi tên trái vẫn ở bên trái thẻ). Trang đầu ẩn mũi tên trái; chỉ một trang thì không mũi tên, không chấm, chỉ có "Chơi!". Đổi trang: nội dung trượt + mờ vào theo chiều lật (0.28s). Kích thước theo hướng màn hình do `GameUI.LayoutTutorialPanel` đặt (dọc thẻ 900x880, ngang 1300x640, tự co theo Canvas): `LayoutTutorialPanel` đặt MỌI phần tử theo chiều cao THẬT của thẻ (chấm trang -> chữ -> ô hình, tính từ đáy lên; ô hình, pictogram và ngôi sao co lại khi cửa sổ thấp) nên hàng chấm không tràn ra khỏi thẻ. Test đọc `GameUI.PanelDots` (hàng chấm), `PanelCard`, `PanelPlayButton`. Muốn đổi cỡ/vị trí sửa hàm này, KHÔNG cần Rebuild scene. Khi bảng mở hoặc đang chờ mở: `TapCar` trả `null`, ngón tay/phủ tối/gợi ý trên bàn ẩn (`UpdateGuide`, `RefreshPanelUi`); `Restart`/về sảnh tự tắt bảng. Nút "Chơi!" gọi `GameController.CloseTutorialPanel()` = `TutorialRunner.ClosePanel()` + tắt bảng + `RefreshTutorialUi` (bước thao tác kế hiện hộp nhỏ, hoặc hết hướng dẫn thì không còn hộp, chơi tự do).
- **Hình minh hoạ**, chọn theo field `hint` của bước (`GameController.UpdateHints`, `ScanFront`, `ResolveHintColors`; code ở `TutorialHints.cs`):
  - `TutorialPicto` (pictogram động lặp 2 giây trong khung hình của hộp, `Show(kind, a, b, blockerIsBarrier)`, `FreezeAt(u)` dừng ở một thời điểm để chụp ảnh). `kind`: `path` (xe chạy ra theo mũi tên), `match3` (3 xe cùng màu gom lại, nổ sao), `bankFull` (bãi đầy 7 ô), `blocked` (xe đâm vào xe/rào chặn), `barrier` (rào mở sau số bộ), `hud` (chỉ dùng ở bảng lớn: 5 dòng [nút nhỏ + chú thích] giải thích các nút trên thanh HUD, chữ ở `UiText.HudHelp`, từng dòng nảy lên lần lượt). Màu xe trong hình lấy từ xe thật của màn (`ResolveHintColors`).
  - `TutorialHints` (lớp "HintLayer" trên bàn, không nhận chạm): `ShowRoute(kind, pos, ang, size, hasCross, crossAt)` vẽ **chevron** (mũi tên vàng) chạy từ mũi xe tới mép lưới, hoặc tới sát vật chặn đầu tiên và **dấu X đỏ** nhịp đập ở vật chặn (`hint = blocked`); `ShowBarrier(pos, setsLeft, carColor, pointAt, scale)` vẽ **huy hiệu "N x 3 xe"** (N = số bộ còn phải xoá, đổi theo `SetsLeft`) có mũi nhọn chỉ vào rào (`BadgeW`/`BadgeH`/`BadgeTail` = cỡ huy hiệu và mũi, `BadgeRect` = hình chữ nhật huy hiệu cho test). Huy hiệu KHÔNG đè lên xe: `GameController.PlaceBarrierBadge` đặt nó trên mép trên lưới (ở độ cao nóc xe hàng trên cùng), cùng hoành độ với rào, dưới đáy hộp hướng dẫn; thiếu chỗ thì thu nhỏ tới 0.7, hết chỗ nữa thì đặt ra mép phải/trái lưới; `Clear()` xoá hết khi sang bước không có hình. `TutorialArt` là hàm vẽ chung (`Pic`, `Car`, `SetTint`, `SetAlpha`, `Put`) dùng cho cả hai lớp, ảnh vẽ bằng `UiArt` (`CarBody`, `CarDetail`, `Cross`, `Barrier`).
  - Bước thiếu `hint` hoặc `hint` rỗng thì không có pictogram và không có hình trên bàn (JSON cũ vẫn chạy).
- **Khen**: bước xong thì hiện `praise` (cùng chỗ với chữ khen khi ghép, mục 5.7).

**Đồng hồ bãi chờ** (`BankMeter.cs`, `GameController.UpdateBankMeter` gọi mỗi frame, hiện ở MỌI màn, không riêng màn hướng dẫn): hàng chấm nằm sát dưới bãi chờ, mỗi chỗ một chấm, chấm sáng = chỗ đã có xe (rụng bớt khi xoá bộ 3). Màu: trắng bình thường (`StateNormal`), **cam** khi còn 2 chỗ (`StateWarn`), **đỏ nhịp đập** khi còn 1 chỗ (`StateDanger`). Không nhận chạm nên không chặn việc chạm xe.

Kịch bản (id xe ở mục 6.2; chữ <= 6 từ, JSON là nguồn đúng):

| Màn | Bước | Chữ | `hint` | `pointAt` | Khoá xe | `advanceOn` | Khen |
|---|---|---|---|---|---|---|---|
| 1 | 1 | Chạm xe đỏ | `path` | car | xe 0 | `exit` | Giỏi lắm! |
| 1 | 2 | Xe xanh bị chặn! | `blocked` | car | xe 3 | `blocked` | Đúng rồi! |
| 1 | 3 | Dọn đường nào! | `path` | car | xe 1 | `exit` | Tốt lắm! |
| 1 | 4 | Gom 3 xe cùng màu | `match3` | car | xe 2 | `match` | Tuyệt vời! |
| 1 | 5 (bảng) | Đầy 7 ô là thua | `bankFull` | none | không | `none` | không |
| 1 | 6 (bảng) | Các nút trên thanh | `hud` | none | không | `none` | không |
| 1 | 7 (bảng) | Dọn hết xe để thắng! | không (ngôi sao lớn) | none | không | `none` | không |
| 3 | 1 | Rào chắn đường! | `blocked` (X ở ô rào) | car | xe 0 | `blocked` | Đúng rồi! |
| 3 | 2 (bảng) | Ghép 3 xe cùng màu để mở rào | `barrier` | none | không | `none` | không |
| 3 | 3 | Chạm xe xanh lá 1/3 | `barrier` (huy hiệu trên rào) | car | xe 9 | `exit` | Tốt lắm! |
| 3 | 4 | Chạm xe xanh lá 2/3 | `barrier` | car | xe 10 | `exit` | Sắp được rồi! |
| 3 | 5 | Chạm xe xanh lá 3/3 | `barrier` | car | xe 6 | `barrier` | Rào đã mở! |
| 3 | 6 (bảng) | Dọn hết xe để thắng! | không | none | không | `none` | không |

Màn 1 (7 bước = 4 thao tác + 3 trang bảng lớn): thứ tự đi được `0, 3(bị chặn), 1, 2, 4, 5, 3`; sau bước 4 (ghép 3 xe đỏ) hiện bảng 3 trang (bãi đầy, các nút trên thanh, thắng), bấm "Chơi!" rồi tự chơi nốt tới thắng. Trang "Các nút trên thanh" giải thích 5 nút HUD theo đúng thứ tự trên thanh: về sảnh chọn màn, màn trước, màn sau, chơi lại màn này, cài đặt âm thanh. Màn 3: tay chỉ lần lượt 3 xe xanh lá (9 -> 10 -> 6), KHÔNG chỉ vào rào, vì trước đây tay chỉ rào nên người chơi cứ bấm vào hàng rào; rào chỉ có huy hiệu "N x 3 xe" đếm số bộ còn thiếu.

### 5.7 Khen thưởng, sao, thành tựu

**Chữ khen** (`RewardFx.Praise`, cấu hình mục "Khen thưởng" của `GameConfig`): mỗi lần ghép 3, tới lúc 3 xe bắt đầu nổ thì chữ bật lên ngay chỗ 3 xe (phóng to, nảy, bay lên, chỉ mờ ở 40% cuối vòng đời; chữ vàng nhạt, viền tối + bóng cứng lệch xuống; đặt phía trên dãy bãi chờ để không đè xe đang chạy vào), xoay vòng `UiText.Praises` ("Tuyệt!", "Đỉnh!", "Xuất sắc!"). Ghép 2 lần trong `comboTapWindow` (3) lượt chạm thì thêm "Combo x2" (x3...). Rào mở thì thêm "Rào đã mở!". Nếu lượt chạm vừa xong một bước hướng dẫn có `praise` thì chữ khen của bước đó thay chữ khen thường.

**Thắng**: pháo giấy bắn từ 2 góc dưới (`RewardFx.Confetti`, màu lấy từ `palette` xe), bảng thắng hiện từng ngôi sao 1 -> 3 có nảy (`GameUI.StarsRoutine`). Sao tốt nhất lưu vào `Progress` và hiện trên nút màn ở sảnh. Thua: bảng thua có lời động viên + gợi ý (xoay vòng `UiText.LoseHints`, đầu tiên là "Thử ghép những màu đã có trong bãi trước").

**Công thức sao** (`RunStats.Stars(maxBank, maxBlocked)`): mỗi sao một tiêu chí, số sao = 1 + số tiêu chí đạt. Ngưỡng mặc định ở `GameConfig`: `starMaxBank` = 5, `starMaxBlocked` = 2; một màn có thể ghi đè bằng `"starMaxBank"` / `"starMaxBlocked"` trong JSON (bỏ qua = dùng `GameConfig`; `0` hợp lệ = không cho phép lần nào). `GameController.StarMaxBank/StarMaxBlocked` là ngưỡng đang có hiệu lực.

| Sao | Tiêu chí |
|---|---|
| 1 | thắng màn |
| 2 | bãi chờ đông nhất `<= starMaxBank` xe (`RunStats.BankOk`) |
| 3 | va chạm `<= starMaxBlocked` lần (`RunStats.BlockedOk`) |

Hai tiêu chí độc lập: trượt tiêu chí bãi mà giữ được tiêu chí va chạm vẫn được 2 sao. "Bãi đông nhất" (`RunStats.MaxBank`) tính cả xe thứ 3 vừa vào trước khi bộ 3 bị xoá; "va chạm" (`BlockedTaps`) = chạm xe bị chặn, gồm cả bị xe lẫn bị rào chặn. **Lần chạm bị chặn do hướng dẫn bắt làm** (bước `advanceOn: "blocked"`, chạm đúng xe `highlightCar`, như màn 1 bước 2 và màn 3 bước 1) **không tính** (`GameController.TapCar`: trừ lại `BlockedTaps`), nên người chơi làm đúng hướng dẫn vẫn được "Va chạm 0/2" (cũng vì thế thành tựu "Cẩn thận" không bị phá).

**Bảng tiêu chí sao** (`StarPanel.cs`, hiện ở mọi màn đang chơi, ẩn ở sảnh): 3 dòng "Thắng màn" / "Bãi chờ tối đa N xe  x/N" / "Va chạm tối đa M lần  y/M" (chữ ở `UiText.StarGoalWin/StarGoalBankFormat/StarGoalBlockedFormat/StarCountFormat`). `GameController.UpdateStarPanel` gọi `StarPanel.Show(...)` mỗi frame; chữ chỉ dựng lại khi số đổi (không sinh rác). Dòng trượt tiêu chí thì mờ đi, sao đổi thành dấu X đỏ (`UiArt.Cross`) và lắc một lần; chơi lại thì về 0. Hình tạo lúc chạy (như `BankMeter`), không nhận chạm. **Kích thước**: bảng rộng vừa chữ (`StarPanel.Configure(maxBank, maxBlocked)` đo nhãn rồi kẹp trong `MinW` 250 .. `MaxW` 430), mỗi hàng cao `RowH` 42, lề `Pad` 6; `SizeFor(scale)` cho kích thước thật. Màn dọc (điện thoại) phóng `PortraitScale` = 1.45 (đổi kích thước + cỡ chữ thật, không dùng `localScale` vì chữ sẽ mờ) để chữ cao >= ~15px ở ảnh 375x812; màn ngang hệ số 1. **Vị trí** (`GameController.StarPlacement`, đọc rect THẬT của thanh HUD `GameUI.BarRectFor` và hộp hướng dẫn `GameUI.TutorialBoxRect`): còn đủ chỗ bên phải thanh HUD thì nằm góc trên phải, ngang mép trên thanh (lề 12); không đủ (cửa sổ hẹp, điện thoại dọc) thì dính ngay dưới hộp hướng dẫn (nếu đang hiện) hoặc dưới thanh HUD, cách 10px, căn mép phải với phần tử đó, luôn nằm trong Canvas và không giao thanh/hộp (test `StarPanel_NeverOverlapsHudOrTutorialBox_AndStaysInCanvas_AtAllWindowSizes`). Camera chừa chỗ cho bảng: `CameraRig.Fit(..., extraTop)` nhận hàm `(rộngCanvas, caoCanvas) -> chỗ chừa thêm` (`GameController.StarPanelBottom`), tính lại mỗi lần đổi cỡ cửa sổ; `PlaceBarrierBadge` lấy đáy bảng làm cận trên cho huy hiệu rào. Đổi cỡ Canvas/xoay màn hình thì `Show` gọi `SetAllDirty` để chữ dựng lại đúng độ phân giải. Lý do chọn các con số của bảng và ngưỡng sao: [THONG_SO.md](THONG_SO.md).

**Thành tựu** (`Achievements.cs`; tên/mô tả ở `UiText.AchievementName/AchievementDesc`):

| Id | Tên | Điều kiện | Sự kiện |
|---|---|---|---|
| `first_match` | Ghép đầu tiên | Ghép đủ 3 xe cùng màu lần đầu | `OnMatch` |
| `student` | Học trò giỏi | Thắng màn có hướng dẫn (đã tới bước cuối) | `OnWin` |
| `barrier` | Phá rào | Mở rào chắn đầu tiên | `OnMatch` (rào vừa mở) |
| `combo` | Combo | 2 lần ghép trong 3 lượt chạm | `OnMatch` |
| `careful` | Cẩn thận | Thắng mà không chạm xe bị chặn lần nào | `OnWin` |
| `tidy` | Ngăn nắp | Thắng mà bãi chờ chưa bao giờ quá 3 xe (`Achievements.TidyMaxBank`) | `OnWin` |
| `three_stars` | Ba sao | Thắng một màn được 3 sao | `OnWin` |
| `clear_all` | Phá đảo | Thắng màn cuối của danh sách (`GameController.TapCar` truyền `isFinalLevel = CurrentIndex == Levels.Count - 1`, không đặt cứng số màn) | `OnWin` |

Thành tựu tính ngay lúc chạm (logic) nhưng toast + chữ khen hiện lúc 3 xe nổ. **Toast** (`RewardFx.Toast`): trượt xuống từ trên (thẻ thấp 132px, chỉ phủ vùng HUD nên không che hộp hướng dẫn; bảng lớn của hướng dẫn nằm TRÊN `RewardRoot` nên toast/chữ khen hiện dưới lớp tối của bảng, không đè chữ bảng), khung vàng (`GoldEdge`/`GoldLip`), cúp vàng (ảnh `trophy.png`, qua `UiArt.Trophy`), "Thành tựu mới!" + tên, sao lấp lánh, tự ẩn sau `toastDuration` (2,5s); nhiều toast thì xếp hàng, hiện lần lượt. Restart dọn chữ khen và pháo giấy nhưng toast đang xếp hàng vẫn hiện nốt (thành tựu đã lưu thật). Bảng thành tựu mở từ nút "Thành tựu N/8" ở sảnh: mục đã đạt sáng + cúp vàng, chưa đạt xám + mô tả cách đạt.

### 5.8 Âm thanh và bảng Cài đặt

**Nguồn âm thanh**: toàn bộ do mình TỰ TỔNG HỢP bằng code, không dùng mẫu âm thanh tải về (nên không có bản quyền bên thứ ba; ghi trong `Assets/Resources/Audio/AUDIO_LICENSE.txt`). Hai script Python (cần `numpy`): `Art/Audio/make_sfx.py` (18 hiệu ứng: sóng sine, quét tần số, "chuông" từ hoà âm không nguyên, nhiễu lọc dải bằng FFT, nhân với đường bao tắt dần) ghi `Assets/Resources/Audio/Sfx/*.wav`; `Art/Audio/make_music.py` (nhạc nền ukulele 100 BPM: ukulele gảy Karplus-Strong + glockenspiel + bass pizzicato + shaker nhẹ, 48 giây, nối vòng không có tiếng tách, mức ~-24 dBFS cho dịu) ghi `Assets/Resources/Audio/Music/bgm.wav`. Chạy lại: `python Art/Audio/make_sfx.py` và `python Art/Audio/make_music.py`. Preset: `--preset ukulele` (mặc định, đang dùng) | `classic` (marimba cũ 104 BPM) | `lofi` | `musicbox`; `--gain-db` chỉnh to/nhỏ (mặc định -4 so với chuẩn -20 dBFS).

**`AudioManager`** (`AudioManager.cs`, gắn bằng code ở `GameController.Awake` trước `ui.Init`, không nằm trong scene): `enum Sfx` có 18 giá trị `TapExit, Blocked, Hit, Park, Match, BarrierOpen, BarrierHit, UiClick, UiLocked, PanelOpen, Page, StarFail, Warn, Combo, StarPop, Win, Lose, Toast`; tên file = tên enum viết snake_case (`TapExit` -> `tap_exit.wav`). 8 `AudioSource` xoay vòng cho hiệu ứng + 1 `AudioSource` lặp cho nhạc. API tĩnh, an toàn khi chưa có instance: `AudioManager.Play(Sfx, pitch)`, `Duck(giây)` (nhạc nền nhỏ còn 25% khi nhạc thắng/thua phát), `MusicVolume` / `SfxVolume` (lưu `PlayerPrefs` key `carmatch.vol.music` mặc định 0.35 và `carmatch.vol.sfx` mặc định 0.8; `Progress.Reset` KHÔNG xoá). Cùng một âm không phát lại trong 0.05s; vài âm lặp nhiều (`TapExit`, `Park`, `UiClick`) lệch cao độ nhẹ cho đỡ máy móc.

| Hành động | Âm | Chỗ gọi |
|---|---|---|
| Chạm xe ra bãi | `TapExit` (+ `Warn` khi còn 2 chỗ, cao hơn khi còn 1 chỗ) | `GameController.TapCar` |
| Chạm xe bị chặn / va vào xe hoặc rào | `Blocked` / `Hit`, `BarrierHit` | `TapCar` / `HandleBlocked` |
| Chạm xe đang bị hướng dẫn khoá | `UiLocked` | `TapCar` |
| Xe đỗ vào ô bãi chờ | `Park` | `CarView.Arrive` |
| Ghép 3 xe (combo cao thì tiếng cao hơn) | `Match`, `Combo` | `ShowMatchRewards` |
| Rào mở | `BarrierOpen` | `UpdateBarriers` |
| Trượt một tiêu chí sao | `StarFail` | `TapCar` |
| Mở bảng hướng dẫn / lật trang | `PanelOpen` / `Page` | `RefreshPanelUi` |
| Bảng thắng / thua, từng ngôi sao nảy, toast thành tựu | `Win`/`Lose` (+ `Duck`), `StarPop`, `Toast` | `UpdateResult`, `GameUI.StarsRoutine`, `RewardFx` |
| MỌI nút bấm (kể cả thẻ màn ở sảnh) | `UiClick`, nút khoá `UiLocked` | `UiFx.OnPointerDown` (một chỗ duy nhất) |

**Bảng Cài đặt** (`SettingsPanel.cs`, dựng ở `SceneBuilder.BuildSettingsUi`, nằm trên cùng mọi bảng): lớp phủ tối + tấm gỗ 800x740 (`UiArt.WoodBoard`) + ruy băng teal "Cài đặt" + 2 dòng [biểu tượng, nhãn, thanh trượt, nút tắt tiếng] cho "Nhạc nền" và "Âm thanh" + nút "Đóng". Mở bằng nút bánh răng ở HUD (bên trái nút chơi lại) hoặc ở góc trên phải sảnh. Kéo thanh trượt là đổi và lưu ngay (nhạc nền đổi mượt, kéo thanh "Âm thanh" thì nghe thử tiếng nút); nút loa đưa thanh về 0 (biểu tượng loa gạch chéo `UiArt.SpeakerOff`) và bấm lại thì trả về mức trước đó. Chữ ở `UiText.SettingsTitle/SettingsMusic/SettingsSfx/SettingsClose`.

**Âm thanh khi chạy test**: `AudioManager` tự TẮT LOA khi chạy batchmode hoặc khi đặt biến môi trường `CARMATCH_MUTE=1` (vẫn đếm `AudioManager.PlayCount(sfx)` nên test kiểm được "đã phát tiếng X" mà không phát ra tiếng); `Setup` của các test PlayMode đặt thêm `AudioListener.volume = 0`.

**Cách nạp**: `Assets/Editor/AudioImportSettings.cs` (`AssetPostprocessor`) đặt cách nạp cho mọi file dưới `Resources/Audio/`: hiệu ứng nạp sẵn dạng giải nén, nhạc nền nén trong bộ nhớ (Vorbis 0.5, mono), nên máy khác clone về import giống hệt. Trên WebGL trình duyệt chỉ cho phát tiếng sau lần chạm đầu của người chơi (Unity tự mở lại âm thanh lúc đó).

## 6. Dữ liệu màn

### 6.1 Thêm màn mới

Cách nhanh nhất là công cụ **Car Match > Tạo màn mới** (mục 6.4). Cách sửa JSON bằng tay:

1. Copy `Assets/Resources/Levels/level_01.json` thành file mới cùng thư mục, tên `level_NN.json` (đủ 2 chữ số; thứ tự màn = thứ tự tên file; hiện có `level_01..05` nên màn kế tiếp là `level_06`).
2. Sửa nội dung: `id` (hiện trong tiêu đề "Màn {id}: {name}"), `name`, `width`, `height`, `cars`. Màn thường: đặt `"isTutorial": false` và `"tutorialSteps": []`. Tuỳ chọn: `"starMaxBank"` / `"starMaxBlocked"` đặt ngưỡng sao riêng cho màn (bỏ qua = dùng `GameConfig`).
3. Mỗi màu phải có số xe chia hết cho 3; xe không chồng ô, không ra ngoài lưới; `dir` là `Up|Down|Left|Right`; `color` phải có trong `palette` của `GameConfig.asset` (Red, Blue, Green, Yellow, Purple, Orange, Pink, Cyan, White, Brown). Muốn có rào thêm key `obstacles` (mục 6.3).
4. Kiểm tra: chạy Test Runner (mục 8), hoặc vào Play: màn lỗi sẽ hiện `Debug.LogError "[LevelLoader] level_NN: ..."` trong Console và bị bỏ qua. Muốn test riêng, thêm vào `LevelTests.cs` một test giống `Level01_IsValidTutorialWithExpectedShape` trỏ tới file mới. Mọi file trong `Resources/Levels` đều tự được test `AllLevels_AreValid_AndSolvable` kiểm (hợp lệ + `LevelSolver.Solve != null`).
5. Không cần sửa code. Màn cuối được tính tự động theo số màn nạp được, nên khi có `level_06` thì thành tựu "Phá đảo" tính ở màn 6.

Ví dụ một xe: `{ "x": 0, "y": 2, "dir": "Right", "length": 2, "color": "Blue" }`. Id xe = vị trí trong mảng `cars` (bắt đầu từ 0).

### 6.2 Sửa màn hướng dẫn (`level_01.json`)

Lưới 4x5 của màn 1 (số = Id xe, R/B = màu, mũi tên = hướng mũi):

```
y=4  B4< B4  .   R2^
y=3   .   .  R1  R2
y=2  B3   B3> R1v B5^
y=1   .   .   .  B5
y=0  R0   R0> .   .
     x0   x1  x2  x3
```

`tutorialSteps` (mỗi bước một object, chạy lần lượt):

| Field | Ý nghĩa |
|---|---|
| `panel` | `true` = trang của **bảng lớn lật trang** (mục 5.6). Các bước `panel` liền nhau là các trang của cùng một bảng. Với bước panel chỉ cần `text` và `hint`; vẫn nên ghi `"highlightCar": -1, "pointAt": "none", "advanceOn": "none"` (validator vẫn kiểm `advanceOn`). Thiếu key = `false` (JSON cũ vẫn chạy) |
| `text` | Chữ hiện trong hộp nhỏ / bảng lớn. **Giữ <= 6 từ** (người chơi lười đọc; ý chính để hình nói, test `Level01_And03_Scripts_HaveExpectedHints_AndShortText` kiểm độ dài) |
| `hint` | Hình minh hoạ của bước: `path` (đường đi ra), `blocked` (bị chặn, X đỏ ở vật chặn), `match3` (3 xe cùng màu gom lại), `bankFull` (bãi đầy là thua), `barrier` (rào mở sau N bộ), `hud` (chú thích các nút trên thanh HUD, chỉ hợp với bước `panel`). Rỗng hoặc thiếu key = không hình (JSON cũ vẫn chạy). `LevelValidator` không kiểm field này |
| `highlightCar` | Id xe được chỉ/được phép chạm; `-1` = không xe nào. **Luôn ghi rõ key này** (thiếu key = 0 = xe số 0) |
| `advanceOn` | Khi nào sang bước kế: `tap` (chạm xe bất kỳ), `exit` (một xe ra bãi), `blocked` (chạm xe bị chặn), `match` (xóa được 3 xe), `barrier` (một rào vừa mở), `none` (bước cuối, chỉ hiện chữ) |
| `pointAt` | Ngón tay chỉ vào đâu: `car` (xe `highlightCar`), `bank` (bãi chờ), `barrier` (rào ở `barrierX, barrierY`), `none`. Thiếu key = `car` nếu `highlightCar >= 0`, ngược lại `none` (JSON cũ vẫn chạy) |
| `lockToHighlight` | `true`: chỉ xe `highlightCar` chạm được, các xe khác tối đi và chạm vào bị bỏ qua. Thiếu key = `false` |
| `barrierX`, `barrierY` | Ô rào được chỉ (chỉ đọc khi `pointAt = barrier`). Thiếu key = 0 (bẫy JsonUtility), nên luôn ghi rõ |
| `praise` | Chữ khen khi bước hoàn thành (rỗng/thiếu = không khen). Nên ngắn (dưới ~12 chữ) |

Ví dụ một bước khoá vào xe 0, một trang bảng lớn và một bước chỉ vào rào (đúng như trong `level_01.json` và `level_03.json`):

```json
{ "text": "Chạm xe đỏ", "hint": "path", "highlightCar": 0, "pointAt": "car", "lockToHighlight": true,
  "barrierX": 0, "barrierY": 0, "advanceOn": "exit", "praise": "Giỏi lắm!" },
{ "panel": true, "text": "Đầy 7 ô là thua", "hint": "bankFull", "highlightCar": -1, "pointAt": "none", "lockToHighlight": false,
  "barrierX": 0, "barrierY": 0, "advanceOn": "none", "praise": "" },
{ "text": "Gom 1 bộ để mở rào", "hint": "barrier", "highlightCar": -1, "pointAt": "barrier", "lockToHighlight": false,
  "barrierX": 2, "barrierY": 2, "advanceOn": "barrier", "praise": "Rào đã mở!" }
```

**Kịch bản màn 1** (7 bước): 4 bước thao tác khoá từng xe ("Chạm xe đỏ" xe 0 -> "Xe xanh bị chặn!" xe 3 -> "Dọn đường nào!" xe 1 -> "Gom 3 xe cùng màu" xe 2 ghép 3 đỏ) rồi bảng 3 trang ("Đầy 7 ô là thua" hình `bankFull`, "Các nút trên thanh" hình `hud` = 5 nút HUD kèm chú thích, "Dọn hết xe để thắng!" ngôi sao lớn); đóng bảng thì chơi tự do tới thắng.

Nếu đổi vị trí xe, nhớ cập nhật lại `highlightCar` (Id = thứ tự trong `cars`) và kiểm tra kịch bản vẫn đi được (test `Level01_TutorialScript_IsPlayableAndEndsInWin`). `LevelValidator` bắt `advanceOn`, `pointAt` sai, `highlightCar` không tồn tại, `lockToHighlight` thiếu xe, `pointAt: barrier` mà ô đó không có rào. Màn 3 cũng có hướng dẫn (`isTutorial: true`, 6 bước gồm 4 bước thao tác và 2 trang bảng, kịch bản ở mục 5.6 và 6.3) dùng `hint: barrier`, `pointAt: barrier` và `advanceOn: barrier`.

### 6.3 Rào chắn và màn 2-5

Thêm rào: trong JSON màn thêm `"obstacles": [ { "x": 2, "y": 2, "opensAfter": 1 } ]` (toạ độ ô như xe, mục 2). Nên đặt rào ở ô trống trong đường đi của 1-2 xe để người chơi phải nghĩ tới việc xoá bộ 3 trước. Đừng cho xe hướng thẳng vào rào vĩnh viễn (`opensAfter: 0`) vì xe đó kẹt mãi. Sau khi sửa, chạy EditMode test: `AllLevels_AreValid_AndSolvable` báo màn nào không giải được.

Các màn đã làm (số liệu từ test `Levels2To5_RandomLossRate_RisesWithLevel`: tỉ lệ thua khi chạm ngẫu nhiên một xe ra được, 200 ván, seed 12345):

| Màn | Tên | Lưới | Xe | Màu | Rào | Thua ngẫu nhiên | Tham lam id nhỏ nhất |
|---|---|---|---|---|---|---|---|
| 2 | Khởi động | 5x5 | 9 (có 1 buýt) | 3 | 0 | 0,0 % | thắng |
| 3 | Rào chắn | 5x6 | 12 | 4 | 1 (mở sau 1 bộ) | 25,5 % | thắng |
| 4 | Ngã tư | 6x6 | 15 (có 1 buýt) | 5 | 3 (2 rào mở sau 2 bộ, 1 vĩnh viễn) | 51,5 % | thắng |
| 5 | Giờ cao điểm | 6x7 | 18 (có 1 buýt) | 6 | 3 (mở sau 1, sau 2, 1 vĩnh viễn) | 75,0 % | **thua** |

Hướng dẫn màn 3 (rào), 6 bước trong `level_03.json`: bước 1 thao tác "Rào chắn đường!" (`hint: blocked`, khoá xe 0, dấu X đỏ ở ô rào, chạm xe 0 bị rào chặn; lần chạm này không tính là va chạm); bước 2 là bảng 1 trang "Ghép 3 xe cùng màu để mở rào" (`hint: barrier`); bước 3-5 thao tác "Chạm xe xanh lá 1/3", "2/3", "3/3": ngón tay chỉ lần lượt xe 9, 10, 6 (`lockToHighlight`, `advanceOn` = `exit`, `exit`, `barrier`; huy hiệu "N x 3 xe" nằm trên rào), xe thứ 3 ra thì bộ 3 xanh lá nổ, rào mở ("Rào đã mở!"); bước 6 là bảng 1 trang "Dọn hết xe để thắng!" (ngôi sao lớn), bấm "Chơi!" rồi chơi tự do. Màn 2, 4, 5 không có hướng dẫn nhưng vẫn có đồng hồ bãi chờ (mục 5.6).

Số trong bảng là của test (200 ván); `docs/LEVEL_STATS.md` đo 1000 ván nên lệch chút (màn 3 / 4 / 5: 19,9 / 47,5 / 79 %), cùng chiều tăng. Độ khó thật nằm ở mật độ xe, số màu và số rào; `MinPeakBank` gần như phẳng (3, 4, 4, 4, 4).

Màn 2-5 ban đầu được sinh bằng tìm kiếm ngẫu nhiên (bản Python của luật game, đoạn Python này không nằm trong repo) rồi kiểm lại bằng `LevelSolver` trong Unity. Muốn làm màn mới: dùng công cụ ở mục 6.4, hoặc chép một màn rồi sửa tay và chạy test.

### 6.4 Tạo màn bằng công cụ (bộ sinh màn)

Menu **Car Match > Tạo màn mới** (`Assets/Editor/LevelGeneratorWindow.cs`) dùng `Assets/Scripts/Core/LevelGenerator.cs` (C# thuần, test được không cần Editor). Từng bước trình diễn: [PHONG_VAN.md](PHONG_VAN.md) mục 2.1.

**Cửa sổ.** Preset "Giống màn 3" (5x6, 4 màu, 1 rào, thua 10-40 %), "Giống màn 5" (6x7, 6 màu, 1 buýt, 2 rào, 1 tường, 50-85 %), "Khó hơn màn 5" (7x7, 6 màu, 2 buýt, 2 rào, 1 tường, 80-95 %). Ô nhập: tên màn, rộng, cao, nút bật/tắt màu (lấy từ `palette` của `GameConfig.asset`), số bộ 3 mỗi màu (số xe = số màu x số bộ x 3), xe buýt (dài 3), rào (mở được, `opensAfter` 1 hoặc 2), tường (`opensAfter` 0), thanh trượt khoảng thua ngẫu nhiên (mặc định 30-70 %), seed. Nút: **Seed mới**, **Sinh màn**, **Lưu thành level_NN.json** (NN = số lớn nhất hiện có + 1, hỏi trước khi ghi đè, rồi `AssetDatabase.Refresh`), **Mở khoá mọi màn (để chơi thử)** (đặt `PlayerPrefs` `carmatch.unlocked` = 99), **Nạp màn có sẵn để xem số liệu** (chọn file `level_*.json`, hiện cùng số liệu).

**Thuật toán** (`LevelGenerator.Generate`, tối đa 400 lượt thử): (1) đặt xe ngẫu nhiên, buýt đặt trước, rào và tường vào ô trống (`TryLayout`); (2) lọc bằng `LevelValidator`; (3) giải "lỏng" với bãi vô hạn (`RelaxedSolvable`) để loại sớm màn chắc chắn không giải được; (4) đo `RandomLossRate` (200 ván, seed 12345); (5) chỉ gọi `LevelSolver.Solve` (200000 nút) khi ứng viên gần khoảng độ khó hơn ứng viên tốt nhất đang giữ; (6) lấy ứng viên giải được đầu tiên có tỉ lệ thua trong khoảng; hết lượt thì lấy ứng viên giải được gần khoảng nhất, kèm `Note`. Thông số và lý do: [THONG_SO.md](THONG_SO.md) mục 2 "Bộ sinh màn".

**Bản đồ chữ** (`ToAscii`): hàng trên cùng là `y` lớn nhất; mỗi ô 2 ký tự = chữ màu + mũi tên ở đầu xe; chữ màu B=Blue, G=Green, Y=Yellow, R=Red, O=Orange, P=Purple, K=Pink, N=Brown, C=Cyan, W=White; số = rào mở sau N bộ; `#` = tường vĩnh viễn; `.` = trống.

**Giới hạn.** Màn sinh ra không có hướng dẫn (`isTutorial: false`) và dùng ngưỡng sao chung; độ khó đo bằng chạm ngẫu nhiên, không đo người thật; chỉ chạy trong Unity Editor; bản web cần build lại mới có màn mới (mục 8.2). Hai nút Lưu và Mở khoá mới biên dịch, chưa ai bấm thử bằng tay trong Editor; bộ sinh có 7 test `LevelGeneratorTests` (mục 8.3).

## 7. Muốn chỉnh X thì sửa ở đâu

Bảng này nói SỬA Ở ĐÂU. Muốn biết VÌ SAO một con số đang có giá trị đó và nó nhằm mục đích gì (ngưỡng sao, bãi chờ 7 chỗ, tốc độ xe, âm lượng, cỡ hộp hướng dẫn...), xem [THONG_SO.md](THONG_SO.md).

| Muốn chỉnh | Sửa ở | Field / ví dụ |
|---|---|---|
| Bộ nhớ WebGL, tên file build, chống trộn cache | `Assets/Editor/BuildScript.cs`, `ProjectSettings.asset` | `InitialMemoryMB`, `MaximumMemoryMB`, `nameFilesAsHashes` |
| Tự tải lại khi mất đồ hoạ, canvas máy tính/iPad | `Assets/WebGLTemplates/CarMatch/index.html` | `webglcontextlost`, nhánh `/iPhone\|iPad\|iPod\|Android/` |
| Thời gian khoá chạm xe sau khi chạm UI/nạp màn | `GameController.cs` | `TapLockAfterUi` (0,3 giây), `TapAtScreen` |
| Chữ đếm trên bảng sao ("9+") | `StarPanel.cs` | `Shown(...)` |
| Đồ hoạ trên điện thoại (bóng, MSAA) | `GameController.Awake`, nhánh `Application.isMobilePlatform` (true trên trình duyệt điện thoại ở WebGL; máy tính không đổi) | `QualitySettings.shadows = HardOnly`, `shadowResolution = Low`, `antiAliasing = 0`; tầm bóng chung cho mọi máy: `GameConfig.shadowDistance` |
| Độ phân giải vẽ trên điện thoại (WebGL) | `Assets/WebGLTemplates/CarMatch/index.html` (nhánh mobile) | `config.devicePixelRatio = Math.min(window.devicePixelRatio, 2)`; đổi số 2 -> 1 để nhẹ hơn nữa (chữ UI mờ hơn); phải build lại WebGL |
| Tốc độ xe chạy ra bãi chờ | `GameConfig.asset` (mục "Chuyển động xe") | `roadSpeed` (ô/giây, tối đa trên đường), `exitStartSpeed` + `exitAcceleration` (lúc vọt), `cornerSpeed` (khi cua), `parkSpeed` + `parkDecel` (giảm tốc vào ô). |
| Độ rộng cua, tốc độ xe trượt ô khi bãi đổi | `GameConfig.asset` | `turnRadius`, `bankShiftTime`, `bankMaxSpeed` |
| Khói, bụi, nghiêng thân, vòng sáng khi đỗ, tia va chạm, sóng nổ | `GameConfig.asset` (mục "Hiệu ứng") | `smokeInterval/Size/Life`, `launchPitch`, `maxRoll`, `parkPitch`, `parkBounce`, `parkRingRadius`, `sparkCount`, `matchWaveRadius`, `burstCount`, `fxMaxParticles`, `smokeColor`/`dustColor` (alpha = độ đục lúc sinh)... Material mờ: `fxMaterial` (`FxFade.mat`) |
| Hiệu ứng nổ / giật lùi / rung | `GameConfig.asset` | `matchPopDuration`, `matchPopScale`, `blockedBounceDistance`, `blockerShakeAmount` |
| Màu xe | `GameConfig.asset` | `palette` (tên khớp `color` trong JSON). **Thêm màu** = thêm 1 phần tử `name` + `color` vào `palette` của `GameConfig.asset` (và vào `GameConfig.DefaultPalette()` nếu muốn mặc định cho asset mới), rồi dùng tên đó trong JSON. Hiện có 10 màu (thêm White, Brown) |
| Thêm màn | `Assets/Resources/Levels/level_NN.json` | Mục 6.1. Test `AllLevels_AreValid_AndSolvable` tự kiểm màn mới |
| Tạo màn tự động (sinh, xem số liệu, lưu) | menu **Car Match > Tạo màn mới**: `Assets/Editor/LevelGeneratorWindow.cs` (giao diện, preset), `Assets/Scripts/Core/LevelGenerator.cs` (thuật toán) | Mục 6.4. Đổi preset: `LevelGeneratorWindow.OnGUI` (hàm `Preset(rộng, cao, số màu, buýt, rào, tường, thua tối thiểu %, thua tối đa %)`); khoảng mặc định `lossMin/lossMax`; hằng thuật toán `SolveNodes`, `LossGames`, `LayoutRetries`, `PlaceTries` ở đầu `LevelGenerator` |
| Đặt rào / đổi số bộ mở rào | JSON màn | `obstacles[i].x, y, opensAfter` (`0` = vĩnh viễn). Mục 6.3 |
| Cỡ rào, nhãn số (độ cao, cỡ, màu), thời gian/độ cao khi rào mở, màu khói | `GameConfig.asset` (mục "Rào chắn") | `barrierScale`, `barrierLabelLift`, `barrierLabelSize`, `barrierLabelColor/BackColor/RimColor`, `barrierOpenDuration`, `barrierLiftHeight`, `barrierFxColor`, `barrierRingRadius`, `barrierPuffCount` |
| Mô hình rào | `Assets/Resources/Models/Barrier.fbx` (nguồn `Art/Blender/props.blend`) | Giữ nguyên tên file; màu lấy từ FBX, code không tô lại |
| Màu bãi đỗ, vạch sơn, lề, đường, cỏ, cây | `GameConfig.cs` / `GameConfig.asset` (mục "Bối cảnh") | `asphaltColor`, `lineColor`, `curbColor`, `roadColor`, `grassColor`, `treeTrunkColor`, `treeLeafColor` (đèn dùng `headlightColor`) |
| Màu mảng cỏ, vỉa hè, thông, bụi/hàng rào cây, hoa, tường, mái, cửa sổ, cửa, biển P, ghế | `GameConfig.cs` (mục "Bối cảnh"; field chưa nằm trong `.asset` thì lấy mặc định ở code, chỉnh trong Inspector rồi lưu là có) | `grassLightColor`, `grassDarkColor`, `sidewalkColor`, `sidewalkJointColor`, `pineColor`, `bushColor`, `flowerColors[]`, `wallColors[]`, `roofColors[]`, `windowColor`, `doorColor`, `signColor`, `benchColor` |
| Ánh sáng: nắng, ambient trời/đất, sương mù | màu: `GameConfig` (`sunColor`, `ambientSkyColor`, `ambientGroundColor`, `backgroundColor` = màu sương + nền camera); cường độ/bóng/sương mù (32 -> 90): `SceneBuilder.Rebuild` | Sửa xong chạy lại `SceneBuilder.Rebuild` (mục 8.1) vì ánh sáng lưu trong scene |
| Màu nền camera | `GameConfig.asset` | `backgroundColor` (cũng là màu sương mù; trong màn bị cỏ che kín, sảnh có nền UI đặc nên gần như không thấy). |
| Mô hình xe, màu thân xe | `Assets/Resources/Models/Car.fbx`, `Bus.fbx`; màu = `palette` | Xem 5.5 |
| Bề rộng đường / lề / vỉa hè, nhà, cây, đèn nằm đâu | `SceneryView.cs` | hằng `CurbW`, `RoadW`, `WalkW`, `Slot`, `HouseD`; mẫu chuỗi trong `Houses`/`Plants` (thêm/bớt chữ `B T P S .`); `House` (cỡ/màu nhà), `FrontGarden`, `Furniture`, `Lamps` |
| Góc camera, độ gần | `GameConfig.asset` | `cameraPitch` (55), `cameraFov`, `cameraPadding` |
| Chỗ chừa cho HUD/hộp hướng dẫn | `GameConfig.asset` | `hudReserve`, `tutorialReserve` (230 cho hộp hướng dẫn nhỏ cao 150, bắt đầu cách mép trên 158, chừa thêm chỗ cho huy hiệu rào phía trên lưới) |
| Kích thước ô, khe giữa 2 xe nối đuôi | `GameConfig.asset` | `cellSize`, `carLengthGap` (model xe tự scale theo `cellSize`; `carWidthRatio`, `carHeight`, `cabinHeight` chỉ còn cho hộp dự phòng / vòng sáng) |
| Số chỗ bãi chờ | JSON màn | `"bankSize": 7` (hình bãi tự vẽ theo số này) |
| Khoảng cách các ô bãi / xe trong bãi | `GameConfig.asset` | `bankSlotSpacing`, `bankCarScale`, `bankOffsetFromBoard` |
| Chữ UI cố định | `UiText.cs` | `WinTitle`, `LoseTitle`, `Retry`, `WinNext`, `Lobby`, `Play`, `Praises`, `ComboFormat`, `AchievementUnlocked`... |
| Sửa kịch bản hướng dẫn (chữ, hình, xe được chỉ, khoá, lời khen) | `level_01.json` / `level_03.json` | `tutorialSteps[i].text` (<= 6 từ), `hint`, `highlightCar`, `pointAt`, `lockToHighlight`, `advanceOn`, `praise` (mục 6.2) |
| **Thêm một trang thông tin vào hướng dẫn** (bảng lớn lật trang) | `level_01.json` / `level_03.json` | Chèn một bước `{ "panel": true, "text": "...", "hint": "bankFull", "highlightCar": -1, "pointAt": "none", "advanceOn": "none", ... }`. Hai bước `panel` liền nhau = bảng 2 trang. `hint` rỗng = ngôi sao lớn. Không cần sửa code |
| Cỡ, vị trí, hiệu ứng bảng thông tin lớn (thẻ 900x880 dọc / 1300x640 ngang, chữ 68-72px, mũi tên, nút Chơi! ngoài thẻ cách `PlayGap`, chấm trang) | `GameUI.LayoutTutorialPanel` (cỡ/vị trí, không cần Rebuild), `SceneBuilder.BuildTutorialPanelUi` (cây phần tử) | Chữ nút: `UiText.TutorialPlay`, tiêu đề ruy băng: `UiText.TutorialPanelTitle` |
| Hình minh hoạ hướng dẫn (pictogram trong hộp, chevron đường đi, X đỏ, huy hiệu rào) | `TutorialPicto.cs` (pictogram), `TutorialHints.cs` (`TutorialHints`, `TutorialArt`) + `GameController.UpdateHints` | Thêm kiểu hình mới: thêm `case` trong `TutorialPicto.Show` và hàm `BuildXxx`; cỡ/vị trí khung hình và hàng chấm tiến độ: `SceneBuilder.BuildUi` (hộp 920x150, khung hình 320x164 thu 0.78, chữ 56px) |
| Đồng hồ chấm bãi chờ (màu trắng/cam/đỏ, nhịp đập) | `BankMeter.cs` + `GameController.UpdateBankMeter` | Đổi ngưỡng cam (còn 2 chỗ) / đỏ (còn 1 chỗ) trong `BankMeter`; vị trí hàng chấm tính ở `UpdateBankMeter`; nút dựng ở `SceneBuilder` |
| Độ tối, tốc độ ngón tay/vòng sáng, thời gian chữ trượt vào | `GameConfig.asset` (mục "Hướng dẫn cầm tay") | `tutorialDimAlpha`, `guideTapPeriod`, `guidePulseSpeed`, `guideGlideSpeed`, `tutorialTextSlideTime`, `tutorialNudgeTime`, `tutorialPanelDelay` (đợi bao lâu sau khi xe yên thì mở bảng lớn) |
| Cỡ, góc nghiêng, bóng của bàn tay chỉ | `HighlightMarker.cs` (hằng số đầu file) | `HandSize` (130), `HandTilt` (30°), `HandBack` (46), `HandReach` (100), `ShadowOffset`. Hình bàn tay: thay file `Assets/Resources/UI/hand.png` (đầu ngón trỏ ở `HandPivotPng` (0.39, 0.88) trong `UiArt.cs`, đo lại khi đổi ảnh; ghi giấy phép vào `hand_LICENSE.txt` và README mục "Nguồn tài nguyên"; xoá ảnh thì dùng bàn tay vẽ bằng code `HandPivotCode`) |
| Xem mọi số liệu / thông số của các màn (để phân tích) | `docs/LEVEL_STATS.md`, `docs/level_stats.csv` (sinh bởi `Assets/Editor/LevelStatsExporter.cs`) | Menu Car Match > Xuất số liệu màn (mục 8.5). Sửa JSON màn hay `GameConfig.asset` xong thì xuất lại |
| Ngưỡng sao CHUNG cho mọi màn (sao 2 = bãi chờ, sao 3 = va chạm) | `GameConfig.asset` (mục "Khen thưởng") | `starMaxBank` (5), `starMaxBlocked` (2). Công thức ở `RunStats.Stars` (`Achievements.cs`) |
| Ngưỡng sao RIÊNG một màn | JSON màn | thêm `"starMaxBank": 3` và/hoặc `"starMaxBlocked": 0` (bỏ key = dùng `GameConfig`; bảng tiêu chí và số sao đổi theo, không cần sửa code) |
| Chữ trên bảng tiêu chí sao | `UiText.cs` | `StarGoalWin`, `StarGoalBankFormat`, `StarGoalBlockedFormat`, `StarCountFormat` |
| Kích thước bảng tiêu chí sao (rộng, cao hàng, phóng ở điện thoại) | `StarPanel.cs` (hằng số đầu file) | `RowH` (42), `Pad` (6), `MinW` / `MaxW` (250 / 430, bề rộng ôm chữ), `PortraitScale` (1.45) |
| Vị trí bảng tiêu chí sao (góc trên phải hay dính dưới HUD/hộp hướng dẫn, khoảng cách) | `GameController.StarPlacement` (`StarMargin` 12, `StarGap` 10), `StarPanelBottom`, `UpdateStarPanel` | Camera tự chừa chỗ theo `StarPanelBottom` (hàm truyền cho `CameraRig.Fit`), không cần chỉnh riêng |
| Cỡ hộp hướng dẫn nhỏ (to thêm 10% trên điện thoại, lề các khung) | `GameUI.LayoutTutorialBox` + hằng `TutBoxW` 920, `TutBoxH` 150, `TutPortraitScale` 1.1, `TutMargin`, `TutPictoW/H`, `TutFont` | Không cần Rebuild (cỡ đặt lúc chạy); đổi `1.1` thành `1.2` để to thêm. Cấu trúc hộp ở `SceneBuilder.BuildUi` ("TutorialBox") thì phải Rebuild |
| Trang giải thích các nút trên thanh (màn 1) | `level_01.json` bước `{ "panel": true, "hint": "hud" }` (vị trí trang = vị trí bước); hình: `TutorialPicto.BuildHud`; 5 dòng chú thích: `UiText.HudHelp[]` (đúng thứ tự nút trên thanh) | Muốn ẩn trang: xoá bước đó khỏi JSON (và sửa 7 -> 6 ở test `Level01_IsValidTutorialWithExpectedShape`) |
| Âm lượng mặc định (nhạc nền / hiệu ứng) | `AudioManager.cs`: `DefaultMusic` (0.35) và giá trị `0.8f` của `SfxVolume` | Máy đã chỉnh trong bảng Cài đặt thì dùng giá trị đã lưu: Edit > Clear All PlayerPrefs để thấy lại mặc định |
| Thêm / đổi một hiệu ứng âm thanh | `AudioManager.cs` (thêm tên vào `enum Sfx`), `Art/Audio/make_sfx.py` (viết cách tổng hợp, chạy lại) hoặc thả thẳng file `.wav` vào `Assets/Resources/Audio/Sfx/` đặt tên snake_case, rồi gọi `AudioManager.Play(Sfx.TenMoi)` đúng chỗ xảy ra hành động | Thiếu file wav = im lặng (không báo lỗi). Ghi thêm dòng vào `AUDIO_LICENSE.txt` |
| Tạo lại / đổi nhạc nền | Chạy `python Art/Audio/make_music.py` (mặc định preset ukulele, `--gain-db -4` => ~-24 dBFS; đổi bản khác: `--preset classic|lofi|musicbox`, nhỏ/to hơn: `--gain-db`; sửa nhạc: bảng `PRESETS` và `UKE`, `chords`, `mel` của "ukulele" trong file) | Ghi đè `Assets/Resources/Audio/Music/bgm.wav`; cần `numpy`. Muốn nhạc nhỏ/to hơn khi chạy thì chỉnh thanh "Nhạc nền" trong bảng Cài đặt |
| Bảng Cài đặt (gỗ): hình, bố cục, chữ | `SceneBuilder.BuildSettingsUi` (cấu trúc, tấm gỗ 800x740), `UiArt.WoodBoard/Gear/Note/Speaker/SpeakerOff` (hình), `SettingsPanel.cs` (hành vi), `UiText.Settings*` (chữ) | Sửa `SceneBuilder` xong chạy `SceneBuilder.Rebuild` |
| Ảnh cúp thành tựu | Thay file `Assets/Resources/UI/trophy.png` (giữ `isReadable` bật trong import settings, code đọc điểm ảnh để tạo cúp xám) + ghi `trophy_LICENSE.txt` | `UiArt.Trophy` dùng ở nút Thành tựu, bảng thành tựu, toast |
| Bước hướng dẫn màn 3 (chữ, xe được chỉ, khen) | `level_03.json` `tutorialSteps` | `text`, `highlightCar`, `advanceOn`, `praise`; không cần sửa code |
| Chữ khen, combo, pháo giấy, toast, nhịp hiện sao | `GameConfig.asset` (mục "Khen thưởng") | `comboTapWindow`, `praiseDuration`, `praiseFontSize`, `praiseRise`, `confettiPerSide`, `confettiLife`, `confettiGravity`, `toastDuration`, `toastSlideTime`, `starPopInterval`, `starPopDuration`. Chữ khen xoay vòng: `UiText.Praises` |
| Thêm / sửa thành tựu | `Achievements.cs` + `UiText.cs` | (1) thêm `const string` id và đưa vào mảng `Achievements.All`; (2) thêm điều kiện trong `OnMatch` hoặc `OnWin`; (3) thêm tên + mô tả vào `UiText.AchievementName/AchievementDesc`. Bảng thành tựu và toast tự có mục mới |
| Lời gợi ý khi thua | `UiText.cs` | `LoseEncourage`, `LoseHints` |
| Đợi bao lâu mới hiện bảng thắng/thua | `GameConfig.asset` | `resultDelay` |
| Bố cục nút/bảng UI | scene `Main` (Inspector) hoặc `SceneBuilder.cs` (`BuildUi`, `BuildLobbyUi`, `BuildAchievementsUi`) | Canvas 1080x1920. Sửa `SceneBuilder.cs` xong phải chạy lại `SceneBuilder.Rebuild` (mục 8.1) |
| Đổi màu UI (nền sảnh, nút, thẻ kem, chữ, thanh HUD) | `UiTheme.cs` | `BgTop/BgBottom`, `Bar`, `Green/Blue/Red/Gold/Gray` (+ `...Lip` gờ đáy, hàm `Lip(face)`), `Teal/Brown` (ruy băng), `Cream/CreamLip/CreamDeep/CellEdge/Ink`, `StarOn`. Sửa xong chạy lại `SceneBuilder.Rebuild` (màu nút được ghi vào scene) |
| Đổi font UI | `Assets/Fonts/Baloo2.ttf` + `SceneBuilder.cs` | Thay file font (giữ tên) hoặc đổi đường dẫn nạp font ở đầu `SceneBuilder.Rebuild`, rồi chạy lại Rebuild. Font phải có tiếng Việt. Giữ file `OFL.txt` nếu còn dùng Baloo 2 |
| Hiệu ứng nhún khi bấm, nhịp phóng/thu, nhịp sáng của UI | `UiFx` gắn trên object (Inspector của scene `Main`) hoặc gán trong `SceneBuilder.cs` | `press` (0.95), `pulse` (biên độ), `pulseSpeed`, `pulseAlpha`, `popIn` (0.85 -> 1.05 -> 1, 220ms), `fadeIn`, `dimWhenDisabled`; `Bump()` gọi từ code |
| Độ dày gờ đáy nút, độ bo góc thẻ | `UiTheme.LipHeight`; `Card/Plate` trong `SceneBuilder.cs` | `LipHeight = 10`, `LipIcon = 6`, `RadCard` 48 / `RadButton` 36 / `RadIcon` 24 / `RadCell` 28; tham số `lipH`, `ppum` của `Plate` (`UiTheme.Ppum(radius)` đổi bán kính ra `ppum`) |
| Hình ngón tay (ảnh `hand.png`), ngôi sao, cúp (ảnh `trophy.png`), ổ khoá, nhà, mũi tên, ô bo góc, thân xe, dấu X, rào | `UiArt.cs` | `Hand`, `Star`, `Trophy`, `Lock`, `Home`, `Replay`, `ArrowLeft/Right`, `Round`, `CarBody`, `CarDetail`, `Cross`, `Barrier`... (vẽ bằng pixel/khối UI) |
| Cách lưu tiến trình / sao / key | `Progress.cs` | `Key = "carmatch.unlocked"`, sao `carmatch.stars.{i}`; thành tựu `Achievements.Key = "carmatch.ach"` |

Sửa file `.asset` xong chỉ cần bấm Play lại. Muốn sửa nhanh khi chạy: chọn `GameConfig.asset` trong Project và chỉnh trong Inspector lúc đang Play (xe mới/màn nạp lại sẽ áp dụng; bấm "Chơi lại" để dựng lại).

## 8. Dựng scene, build WebGL, chạy test

### 8.1 Dựng lại scene

Menu **CarMatch > Rebuild Main Scene**, hoặc dòng lệnh (đóng Unity trước, vì project bị khoá khi Editor đang mở):

```
"C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe" -batchmode -quit -projectPath "C:\Users\Admin\Downloads\Car Match" -executeMethod CarMatch.EditorTools.SceneBuilder.Rebuild -logFile build_scene.log
```
Tạo lại Camera, Light, EventSystem, Canvas (HUD, hộp hướng dẫn, bảng thắng/thua, sảnh), `GameRoot` và thêm scene vào Build Settings. `GameConfig.asset` đã có thì KHÔNG bị ghi đè. Muốn đặt lại mặc định: xóa `Assets/Settings/GameConfig.asset` rồi dựng lại.

### 8.2 Build WebGL và đẩy lên GitHub Pages

Menu **CarMatch > Build WebGL**, hoặc (đóng Unity trước):

```
"C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe" -batchmode -quit -projectPath "C:\Users\Admin\Downloads\Car Match" -buildTarget WebGL -executeMethod CarMatch.EditorTools.BuildScript.BuildWebGL -logFile build_webgl.log
```
Build dùng template `Assets/WebGLTemplates/CarMatch` (`BuildScript` đặt `PlayerSettings.WebGL.template = "PROJECT:CarMatch"`): trên trình duyệt điện thoại `index.html` đặt `config.devicePixelRatio = Math.min(window.devicePixelRatio, 2)` (iPhone ratio 3 -> vẽ ít hơn ~2.25 lần điểm ảnh); máy tính giữ nguyên.

Kết quả ở `Builds/WebGL` (không nén, nên đẩy thẳng lên GitHub Pages / itch.io không cần cấu hình server). Dòng `[BuildScript] WebGL: Succeeded ...` trong log ghi thời gian và dung lượng. Chạy thử cục bộ: `python -m http.server` trong thư mục đó (không mở file:// trực tiếp).

**Cache, bộ nhớ và treo trình duyệt (bản web).**

- `BuildScript` bật `nameFilesAsHashes`: file build có tên băm (`<hash>.wasm/.data/.framework.js/.loader.js`). Trước đây tên cố định, GitHub Pages cho trình duyệt giữ `.framework.js`/`.wasm` 10 phút (`max-age=600`) trong khi `.data` được kiểm tra lại -> sau khi đẩy bản mới có thể trộn bản cũ với bản mới và game chết lúc khởi động. Tên băm loại lỗi đó. Khi đẩy: dùng `robocopy <thư mục build> Builds\WebGL /E /XD .git` (KHÔNG `/MIR`) để các file băm cũ còn đó cho trang `index.html` cũ còn trong cache.
- Bộ nhớ WebGL: khởi đầu 64 MB, tối đa 512 MB (trước 32/2048; 2048 MB dễ không cấp được vùng địa chỉ trên điện thoại 32 bit / iOS cũ). Nhạc nền hạ 22 kHz (`AudioImportSettings`). `BuildScript.InitialMemoryMB/MaximumMemoryMB` chỉnh các số này.
- `index.html` (template): bắt `webglcontextlost` (trình duyệt thu hồi đồ hoạ khi thiếu RAM/khoá màn hình) rồi tự tải lại, tối đa 2 lần/60 giây, sau đó hiện nút "Tải lại trang"; lỗi khởi động xoá cache IndexedDB `UnityCache` và hiện banner; máy tính: canvas lấp cửa sổ; iPad (UA "Macintosh" + cảm ứng) đi nhánh di động.
- `AudioManager`: kéo thanh âm lượng chỉ đặt cờ, 0,5 giây sau mới `PlayerPrefs.Save()` (trên WebGL mỗi lần Save ghi IndexedDB).
- Mesh khối cơ bản lấy bằng `Prim.BuiltinMesh` (`Resources.GetBuiltinResource`), không dùng `GameObject.CreatePrimitive` vì build WebGL không có module vật lý -> báo lỗi thêm collider.
- Test chống rác: `FrameGcAlloc_WhilePlaying_IsSmall` (đếm `GC.Alloc` mỗi frame bằng `Recorder`), `Soak_RepeatedPlay_NoResourceGrowth` (thêm mở/đóng Cài đặt, Thành tựu, đếm AudioClip).

**Quy trình đẩy bản web (link chơi: https://nguyentungduong18.github.io/Car-Match/):**

- `Builds/` nằm trong `.gitignore` của repo chính, nên bản build KHÔNG đi theo `git push` của project. `Builds/WebGL` là một **repo git riêng**, đang ở nhánh `gh-pages` (remote `origin` = `https://github.com/NguyenTungDuong18/Car-Match.git`), và GitHub Pages phục vụ nhánh này.
- Sau khi build xong, vào thư mục đó và đẩy: `cd Builds/WebGL`, `git add -A`, `git commit -m "Cập nhật bản web"`, `git push`. Đợi khoảng một hai phút rồi mở link bằng cửa sổ ẩn danh để thấy bản mới (không bị cache).
- Cẩn thận: `BuildPipeline.BuildPlayer` có thể xoá và ghi đè cả thư mục đầu ra, kể cả thư mục `.git` bên trong. Cách an toàn là build trên một bản sao project (ra thư mục build khác), rồi chép kết quả vào `Builds/WebGL` bằng `robocopy <build> Builds\WebGL /MIR /XD .git` (`/XD .git` để giữ nguyên lịch sử git của nhánh `gh-pages`), rồi mới `git add -A; git commit; git push` trong `Builds/WebGL`. Trước khi push, chạy `git status` trong thư mục đó cho chắc `.git` còn nguyên.

### 8.3 EditMode test (68 test)

**Cách nhanh (khuyên dùng khi Unity Editor đang mở):** `.ai\run_tests.ps1` chạy test trên BẢN SAO project nên không đụng Editor. Tự robocopy project sang bản sao (mặc định `%TEMP%\carmatch-mirror`, đổi bằng `-Mirror` hoặc biến `CARMATCH_MIRROR`), tự dựng lại `Main.unity` khi nguồn C# mới hơn, chặn chạy song song hai Unity batchmode (chờ cái kia xong), in tóm tắt + 5 test chậm nhất:

```
.ai\run_tests.ps1 -Mode EditMode                       # ~14s
.ai\run_tests.ps1 -Mode PlayMode                       # ~39s kể cả dựng scene
.ai\run_tests.ps1 -Mode PlayMode -Filter TutorialPanel # chạy một nhóm test
.ai\run_tests.ps1 -Mode Screenshots -Shots C:\tmp\shots\ # chỉ test ảnh
.ai\run_tests.ps1 -Mode Scene                          # chỉ dựng lại Main.unity trong bản sao
```
Cờ khác: `-Nographics`, `-Rebuild` (ép dựng lại scene). Mã thoát: 0 = pass hết, 1 = có test fail, 3 = lỗi robocopy, 4 = lỗi biên dịch / dựng scene, 5 = không có xml kết quả, 6 = chờ Unity khác quá 20 phút, 7 = 0 test chạy (sai `-Filter`).

- Trong Unity: **Window > General > Test Runner**, tab **EditMode**, bấm **Run All**.
- Dòng lệnh (đóng Unity Editor trước):

```
"C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe" -batchmode -nographics -projectPath "C:\Users\Admin\Downloads\Car Match" -runTests -testPlatform EditMode -testResults results.xml -logFile test.log
```
Mở `results.xml`, đầu file có `total / passed / failed`. Exit code 0 = tất cả pass. Gồm `GameStateTests.cs` (9 test luật: ra bãi, blocked, xe mới luôn đậu cuối bãi (`Bank_AlwaysAppendsAtEnd`), match, thắng, thua, clone...), `LevelTests.cs` (13 test: validator bắt lỗi, `Parse`, `level_01` hợp lệ và giải được bằng DFS) và `AchievementTests.cs` (20 test: mở đúng điều kiện và không mở lại, combo trong/ngoài 3 lượt chạm, rào, điều kiện thắng, `Reset`, ranh giới công thức sao, `MaxBank`, `Win_ClearAll_OnlyOnFinalLevel` ("Phá đảo" chỉ mở khi `isFinalLevel = true`), validator bắt `pointAt` sai / khoá thiếu xe / rào không tồn tại, JSON hướng dẫn cũ vẫn chạy, kịch bản màn 1 đi được tới thắng, màn 3 chỉ đúng rào; `Hint_MissingKeyIsNull_AndOldJsonStillValid` = thiếu key `hint` thì null và JSON cũ vẫn hợp lệ; `Level01_And03_Scripts_HaveExpectedHints_AndShortText` = màn 1 và 3 có đúng `hint` từng bước và chữ <= 6 từ; 4 test mới của bảng lớn: `Panel_MissingKey_IsFalse_AndConsecutivePanelStepsFormOneGroup` = thiếu key `panel` vẫn chạy và các bước panel liền nhau gộp một nhóm, `ClosePanel_SkipsWholeGroup_AndNextActionStepContinues` = `ClosePanel` nhảy qua hết nhóm và `IsFinished` chỉ đúng sau khi đóng bảng cuối, `IsFinished_OldStyleLastNonPanelStep_IsTrueAtLastStep`, `Level01_And03_PanelGroups_AreAsDesigned`) và `BarrierTests.cs` (17 test: rào chặn đường, rào mở đúng lúc, rào vĩnh viễn không mở, `Clone` độc lập, validator bắt rào sai, JSON cũ không có `obstacles`, `LevelSolver`, `MinPeakBank` (màn tự tạo có đáp án 4, màn rào vĩnh viễn trả -1), **mọi màn trong `Resources/Levels` hợp lệ và giải được**, màn 5 chơi tham lam thua, tỉ lệ thua ngẫu nhiên tăng từ màn 2 tới 5; test cuối in bảng độ khó ra Console) và `LevelGeneratorTests.cs` (7 test cho bộ sinh màn: `Generate_Like3_ValidAndSolvable`, `Generate_Like5_ValidAndSolvable`, `Generate_HarderThan5_ValidAndSolvable` (seed 1, phải đạt khoảng độ khó của preset, không có `Note`, hợp lệ, `LevelSolver.Solve` ra lời giải, mỗi lần sinh dưới 10 giây), `Generate_SameSeed_SameJson`, `ToJson_Parse_RoundTrips` (JSON đọc lại bằng `LevelLoader.Parse` hợp lệ, giữ số xe theo màu, buýt, tường), `Generate_ImpossibleInput_ErrorQuickly` (lưới 2x2 với 6 màu báo lỗi dưới 2 giây), `ToAscii_HasOneRowPerGridRow`).

### 8.4 PlayMode test (67 test: 56 chạy + 11 ảnh)

Test Runner > tab **PlayMode** > Run All, hoặc:

```
"C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe" -batchmode -projectPath "C:\Users\Admin\Downloads\Car Match" -runTests -testPlatform PlayMode -testResults playmode.xml -logFile playmode.log
```
(KHÔNG thêm `-nographics` nếu muốn chụp ảnh.) **Tăng tốc**: `PlayModeTests.Setup` đặt `Time.timeScale = FastScale` (mặc định 20, đổi bằng biến môi trường `CARMATCH_TEST_SCALE`; đặt `1` để chạy theo giờ thật khi dò lỗi) cho mọi test KHÔNG thuộc nhóm `Screenshots` (ảnh cần tốc độ thật), và hạ `tutorialPanelDelay` xuống 0.05 trong test (`TearDown` trả `GameConfig` về giá trị gốc bằng `JsonUtility`). Nhờ đó cả bộ PlayMode ~39s. Đừng chạy hai Unity batchmode cùng lúc: `PlayerPrefs` dùng chung nên test fail giả. Test nằm ở `Assets/Tests/PlayMode/PlayModeTests.cs`:

- **Test chống lag dần** `Soak_RepeatedPlay_NoResourceGrowth` (cuối `PlayModeTests.cs`): chơi 20 vòng (5 vòng khởi động đủ 5 màn rồi 15 vòng đo): vào màn, chơi thắng bằng lời giải `LevelSolver` (nổ, PopBurst, chữ khen, toast), vào lại, chơi lại + vài nước, về sảnh. Sau mỗi vòng đợi hiệu ứng tắt hết rồi đếm `Resources.FindObjectsOfTypeAll` của Mesh, Material, Texture2D, Sprite, GameObject và `Fx.Alive`; so với mốc sau khởi động, mức tăng phải bằng 0. Trước khi sửa: Mesh tăng 92 -> 332 sau 15 vòng (~16 mesh gộp mỗi vòng); sau khi sửa: 10 -> 10. Ghi số từng vòng ra Console với tiền tố `[SOAK]`.
- **Cách đếm 52 test chạy thường** = 47 trong `PlayModeTests.cs` (kể cả `Soak_...` ở trên) + 5 trong `AudioTests.cs`. Còn 11 test ảnh = 7 trong `PlayModeTests.cs` + 3 trong `UiScreenshotTests.cs` + 1 trong `AudioTests.cs`. Nhóm test của đợt làm âm thanh, bảng sao, hộp hướng dẫn (8 test): `StarPanel_NeverOverlapsHudOrTutorialBox_AndStaysInCanvas_AtAllWindowSizes` (ở nhiều cỡ cửa sổ, kể cả điện thoại dọc: bảng sao không giao thanh HUD / hộp hướng dẫn và nằm trong Canvas), `TutorialBox_EvenFrames_CenteredPicto_AndTenPercentBiggerOnPortrait` (lề các khung hộp hướng dẫn đều nhau, hình căn giữa, màn dọc to hơn đúng 10%), `TutorialPanel_HudPage_FiveRows_InsideFrame_Centered` (trang "Các nút trên thanh": 5 dòng nằm trong khung, căn giữa); `AudioTests.cs`: `AudioManager_Exists_AndMusicPlays`, `PlayLevel1_PlaysTapExitBlockedParkMatchWin_AndButtonClick`, `LockedLevelButton_PlaysLockedSound`, `Settings_FromLobbyAndHud_ChangeAndPersistVolumes` (kéo thanh trượt, tắt tiếng, đóng/mở lại, giá trị còn lưu), `TutorialPanel_OpenAndPageSounds`. Test âm thanh kiểm bằng `AudioManager.PlayCount`, không cần nghe.
- **44 test chạy thường còn lại của `PlayModeTests.cs`** (kể cả `Soak_...` ở trên), theo nhóm:
  - Luồng cơ bản: `Level1_SolvedShowsWinPanel`, `LostLevel_ShowsLosePanel`, `Restart_ResetsState`, `BlockedTap_DoesNotChangeLogicAndIgnoresRetapWhileAnimating`, `Tutorial_AdvancesWhenCar0Exits`.
  - Chuyển động và bãi chờ: `ExitCar_DrivesOnGround_NoTeleport` (xe chạy sát đất, mỗi frame dịch không quá `roadSpeed`, dừng đúng ô, xe lâu nhất < 2.2s), `QuickTapManyCars_EndOnDistinctSlots` (chạm nhanh 6 xe cùng frame: mỗi xe một ô, không chồng), `Bank_NewCarParksAtEnd_OtherCarKeepsTarget` (bãi [đỏ, xanh] chạm thêm xe đỏ: `BankTarget` của xe xanh không đổi, xe đỏ mới đậu cuối).
  - Sảnh và tiến trình: `Lobby_ShownOnStart_NoBoardLoaded`, `Lobby_PlayLoadsLevel_ThenLobbyButtonReturns`, `Progress_WinningLevelUnlocksNext_AndNeverDecreases`, `Progress_OutsideLevelDoesNotSaveProgress`, `Lobby_LockedButtonsNotInteractable` (nút khoá không bấm được, chỉ có ổ khoá), `Lobby_ShowsStarsOnLevelButton_AndAchievementsPanelWithCount`, `Hud_Level5Title_FitsOneLine`.
  - Rào và các màn: `Level3_BarrierBlockedCar_DoesNotLeave`, `Level3_SolverSolution_Wins_AndBarrierDisappears` (chơi theo lời giải `LevelSolver` tới bảng Thắng, rào biến mất), `Level5_SolverSolution_Wins` (rào vĩnh viễn còn tới hết màn), `Level2_HasNoTutorialOrFinger`.
  - Cảnh vật: `Scenery_HasNoColliders_AndNeverBlocksRaycastToCars` (không collider dưới `Board`, cảnh <= 350 GameObject, tia từ camera vào tâm 18 xe màn 5 đều trúng đúng xe).
  - Hướng dẫn màn 1 và bảng lớn lật trang (màn 1 khoá từng xe nên test đi theo kịch bản `Level1Script = 0,3,1,2,4,5,3` hoặc dùng bản sao màn 1 không hướng dẫn `StartLevel1Free`; `SkipPanel()` đóng bảng giữa chừng): `Level1_ScriptWalksFourActionSteps_ThenPanel_ToWin_WithThreeStarsSaved` (4 bước thao tác rồi bảng 3 trang tới thắng, 3 sao lưu vào `Progress`), `Level1_LockedStep_IgnoresOtherCars_AndShowsFingerAndDim`, `Level1_AfterMatch_PanelOpensWhenBoardIsIdle_NoBoxNoFinger_PraiseShown`, `TutorialPanel_PendingBeforeItOpens_BlocksTaps`, `TutorialPanel_TapOnBoardDoesNothing_WhileOpen`, `TutorialPanel_Arrows_FlipPages_PlayButtonOnLastPage_ClosesAndGameContinues` (mũi tên trái tắt ở trang đầu, trang cuối có "Chơi!", bấm thì tắt bảng, chơi tiếp, thắng, vẫn được "Học trò giỏi"), `TutorialPanel_BigText_FitsCanvas_AndDrawnAboveRewards` (chữ >= 64px, bảng vừa Canvas, vẽ trên chữ khen/toast), `TutorialPanel_DotsInsideCard_AtLowAndPortraitWindows` (render RenderTexture 1080x1920, 1920x900, 1920x1080: chấm trang nằm trong thẻ, chữ không đè chấm, ô hình không đè chữ; helper `AssertPlayBelowCard` kiểm nút Chơi nằm dưới và ngoài thẻ, còn trong Canvas), `TutorialPanel_RestartAndLobby_CloseIt`, `TutorialPanel_SinglePageGroup_HasNoArrows_OnlyPlay` (luồng đầy đủ màn 3).
  - Hướng dẫn màn 3, hình minh hoạ, đồng hồ bãi: `Level3_Tutorial_PointsAtEachGreenCar_NotBarrier_LocksOthers_AndOpensBarrier`, `Hints_FollowCurrentStep_AndDisappearWhenStepHasNone`, `Level3_Hints_BlockedByBarrier_ThenBadgeCountsSetsLeft`, `Tutorial_StepsWithoutHintKey_StillRun_WithoutPictoOrBoardHints` (JSON thiếu `hint` vẫn chạy), `BankMeter_FollowsBank_OrangeAt2Left_RedAt1Left_AndDropsAfterMatch`, `BankMeter_DropsWhenSetIsCleared_AndDoesNotBlockTapping`, `BankMeter_ShownOnEveryLevel_DotsFollowBankSlots`.
  - Khen thưởng, sao, thành tựu: `FirstMatch_UnlocksAchievement_ToastShows_AndToastsQueue`, `Restart_MidwayLeavesNoPraiseConfettiOrFinger_ButGuideComesBack`, `Stars_FollowFormula_EachStarOneCriterion` (3 sao, 2 sao, 1 sao theo từng tiêu chí), `StarPanel_ShowsCriteriaAndLiveCounts_FailsAfterThirdBlockedTap`, `StarPanel_ScriptedBlockedTap_InTutorial_NotCounted_ButOtherBlockedTapsAre`, `StarThresholds_PerLevelOverride_FeedPanelAndWinStars`.
- **11 test ảnh** (7 trong `PlayModeTests.cs` + 3 trong `UiScreenshotTests.cs` + 1 trong `AudioTests.cs` là `CaptureSettingsScreenshots` chụp bảng Cài đặt; `UiScreenshotTests` gồm `CaptureStarPanelScreenshots`: bảng tiêu chí sao ở 8 cỡ (`_portrait` 1080x1920, `_landscape` 1920x1080, `_tall` 1080x2400, `_phone` 375x812, `_phoneland` 812x375, `_land1280`, `_land1024`, `_land1366`): màn 1 + màn 3 hướng dẫn, màn thường, dòng trượt tiêu chí; category `Screenshots`; `CaptureSceneryScreenshots` chụp màn 1 + màn 5 dọc/ngang và xe đang chạy, tên file có tiền tố từ biến môi trường `CARMATCH_SHOTS_TAG`): `CaptureRewardScreenshots` (ảnh dọc 1080x1920: `01-04_tut_step*` 4 bước thao tác màn 1, `03b_tut_locked_nudge`, `10_praise_match`, `11_toast_achievement`, `12_win_stars_confetti`, `13_lobby_stars`, `14_achievements`, `15-16_level3_*`, `17_hud_level5`, `18_lose_hint`), `CaptureBarrierScreenshots` (`41-44_level02..05`, `50-51_barrier_closeup`, `52_barrier_opening`, `53_barrier_hit`), `CapturePaletteScreenshots` (`60-61_palette`: 10 màu xe đứng cạnh nhau), `CaptureLobbyScreenshots` (10-11), `CaptureBusScreenshot` (`20_bus`, `21_bus_bank`; màn dựng tay có xe hơi 2 ô và buýt 3 ô đủ 4 hướng), `CaptureMotionScreenshots` (`30-32_run_*` xe đi Up và Down ở 0.15/0.5/0.9s, `33_parked_ring` vòng sáng khi đỗ, `34_match_wave` sóng khi nổ; chạy chậm 4x cho đúng mốc). `UiScreenshotTests.CaptureUiScreens` (file `Assets/Tests/PlayMode/UiScreenshotTests.cs`) chụp UI mới ở cả dọc 1080x1920 lẫn ngang 1920x1080: `u10-u12_lobby*` (sảnh có tiến trình, 8 sao, sảnh mới), `u20-u22_hud_level*` (HUD màn 1, 3, 5), `u30_win`, `u31_lose`, `u40_achievements`. `UiScreenshotTests.CaptureTutorialScreenshots` chụp hướng dẫn bằng hình, dọc lẫn ngang: ở 4 tỉ lệ (`_portrait` 1080x1920, `_landscape` 1920x1080, `_tall` 1080x2400, `_ipad` 1536x2048): `t1_s1..s4` (4 bước thao tác màn 1), `t1_p1`, `t1_p2_hud`, `t1_p3` (3 trang bảng lớn, trang giữa là "Các nút trên thanh"), `t1_after` (sau khi bấm "Chơi!"), `t3_s1`, `t3_p1`, `t3_s2..s4`, `t3_p2` (màn 3), `t5_bankmeter_red` (đồng hồ bãi chuyển đỏ ở màn 5). Chỉ chạy khi đặt biến môi trường `CARMATCH_SHOTS_DIR` (thư mục lưu PNG, kết thúc bằng dấu `\`) và thêm `-testCategory Screenshots`; không đặt thì bị bỏ qua (Ignored).
- Lưu ý: các test chơi dùng chỉ số màn (`LoadLevel(2)` = màn 3, `LoadLevel(4)` = màn 5) và `StartLevel1` (= `PlayHighest` khi tiến trình sạch). Thêm màn ở CUỐI (`level_06`...) không làm hỏng test dùng chỉ số; (ghi chú về màn cuối và lần thử thêm màn 6: `docs/PHONG_VAN.md` mục 2.2); chèn màn vào giữa thì phải sửa chỉ số.

### 8.5 Xuất số liệu màn

Menu **Car Match > Xuất số liệu màn** (Unity Editor), hoặc dòng lệnh (đóng Unity trước):

```
"C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe" -batchmode -quit -projectPath "C:\Users\Admin\Downloads\Car Match" -executeMethod CarMatch.EditorTools.LevelStatsExporter.Export -statsOut "C:\Users\Admin\Downloads\Car Match\docs" -logFile stats.log
```
`-statsOut <thư mục>` là tuỳ chọn (mặc định `<project>/docs`). Ghi 2 file, đều do code tính (`GameState`, `LevelSolver`, đọc `GameConfig.asset`), không gõ tay:

- `docs/level_stats.csv`: mỗi màn 1 dòng (UTF-8 có BOM, mở thẳng bằng Excel): kích thước, số xe theo màu / độ dài / hướng, mật độ, rào, xe ra được ngay, lời giải, `MinPeakBank`, chỗ trống dư, tỉ lệ thua ngẫu nhiên (1000 ván), tham lam, 3 sao khả thi.
- `docs/LEVEL_STATS.md`: bảng tổng quan, từng màn có bản đồ ASCII + bảng xe + bảng rào + kết quả solver, công thức sao, bảng MỌI field của `GameConfig.asset` (tên, giá trị, tooltip).

Sửa JSON màn hoặc `GameConfig.asset` xong thì xuất lại để số liệu khớp.

## 9. Demo khi phỏng vấn

Kịch bản làm trực tiếp trong Unity Editor, không cần sửa code C#.

1. **Mở project và chạy.** Unity Hub mở thư mục `Car Match` (Unity 6000.6.7f1), trong Project mở `Assets/Scenes/Main.unity`, bấm **Play**. Thấy sảnh gradient: xe + "Car Match", "Màn cao nhất: 1", nút Chơi, nút "Thành tựu 0/8" có cúp, 5 thẻ màn: thẻ 1 xanh lá viền vàng nhấp nháy, thẻ 2-5 xám chỉ có ổ khoá (không chữ). Nếu còn tiến trình cũ: dừng Play, Edit > Clear All PlayerPrefs rồi Play lại (không còn nút xoá tiến trình trong game).
2. **Chơi màn 1 thắng (hướng dẫn: thao tác + bảng lớn).** Bấm **Chơi**. Góc trên phải có **bảng tiêu chí sao** (Thắng màn / Bãi chờ tối đa 5 xe 0/5 / Va chạm tối đa 2 lần 0/2): xe vào bãi thì số bãi tăng; chạm xe bị chặn ở bước hướng dẫn "Xe xanh bị chặn!" vẫn là 0/2 (lần chạm do hướng dẫn bắt làm không tính). Hộp hướng dẫn nhỏ ở trên (chữ 56px, hình động bên trái, hàng 4 chấm tiến độ) không che bãi xe. Ngón tay chỉ từng xe, các xe khác tối đi và chạm vào không phản ứng (thử chạm xe khác: ngón tay nhún, hộp chữ lắc). Làm theo: bước 1 "Chạm xe đỏ" -> xe 0 ra bãi ("Giỏi lắm!") -> bước 2 "Xe xanh bị chặn!" (X đỏ nhịp đập ngay xe chắn) chạm xe 3 giật lùi ("Đúng rồi!") -> bước 3 "Dọn đường nào!" xe 1 ra -> bước 4 "Gom 3 xe cùng màu" xe 2 ra, ghép 3 xe đỏ nổ: chữ khen "Tuyệt vời!" bật lên, toast "Ghép đầu tiên" trượt xuống. Chờ xe yên khoảng nửa giây thì hiện **bảng lớn giữa màn** (nền tối, thẻ kem, ruy băng "Cách chơi"): trang 1 "Đầy 7 ô là thua" với hình 7 ô đầy dần, ô cuối đỏ; bấm **mũi tên phải** lật sang trang 2 "Các nút trên thanh" (5 nút HUD kèm chú thích, mục 14 bên dưới), rồi trang 3 "Dọn hết xe để thắng!" với ngôi sao lớn (thử mũi tên trái để lật lại; thử chạm bàn phía sau: không phản ứng). Ở trang cuối hiện nút xanh lá **"Chơi!"** NGOÀI thẻ, ngay dưới thẻ (mũi tên phải ẩn đi, mũi tên trái còn); bấm thì bảng tắt, không còn hộp hướng dẫn, tự chơi nốt xe 4, 5, 3. Để ý **đồng hồ chấm** dưới bãi chờ: chấm lấp theo số xe trong bãi, cam khi còn 2 chỗ, đỏ nhịp đập khi còn 1 chỗ (có ở mọi màn). Hiện "Hoàn thành!" với 3 sao nảy lần lượt và pháo giấy từ 2 góc; toast "Học trò giỏi", "Ngăn nắp", "Ba sao" xếp hàng. Bấm nút **nhà** ở HUD (hoặc ở bảng Thắng) về sảnh: "Màn cao nhất: 2", thẻ màn 1 xanh dương có 3 sao, thẻ màn 2 xanh lá viền nhấp nháy, nút "Thành tựu 4/8". Bấm Thành tựu: bảng thẻ kem, ruy băng nâu, danh sách cuộn được. Giải thích: `Progress.MarkCleared`/`SetStars` ghi `carmatch.unlocked`/`carmatch.stars.0` bằng `PlayerPrefs` (`Assets/Scripts/Game/Progress.cs`); công thức sao ở `RunStats.Stars` (mục 5.7); bước thao tác và bước `panel` ở `level_01.json` (mục 6.2), bảng lớn ở `GameUI.SetTutorialPanel` / `LayoutTutorialPanel`, hình minh hoạ ở `TutorialPicto.cs`, đồng hồ bãi ở `BankMeter.cs`. Muốn demo thêm một trang thông tin: thêm một bước `"panel": true` vào `level_01.json` (mục 7) rồi chơi lại, không cần sửa code.
3. **Xoá tiến trình và đổi giao diện.** Dừng Play, menu **Edit > Clear All PlayerPrefs**, Play lại: về "Màn cao nhất: 1", hết sao, "Thành tựu 0/8" (dữ liệu nằm trong `PlayerPrefs`: `carmatch.unlocked`, `carmatch.stars.{i}`, `carmatch.ach`). Muốn đổi màu giao diện: mở `Assets/Scripts/Game/UiTheme.cs`, đổi ví dụ `Green` (màu nút Chơi và thẻ màn đang tới), chạy menu **CarMatch > Rebuild Main Scene**, Play: màu đổi theo. Trả lại giá trị cũ sau demo.
4. **Thêm màn chỉ bằng một file JSON.** Dừng Play. Copy `Assets/Resources/Levels/level_01.json` thành `Assets/Resources/Levels/level_06.json` và thay toàn bộ nội dung bằng JSON dưới đây (không sửa code). Quay lại Unity cho nó import rồi Play: sảnh có thêm nút **6** (khoá xám cho tới khi phá màn 5; muốn thử ngay thì bấm "Mở khoá mọi màn" trong cửa sổ Car Match > Tạo màn mới, mục 6.4, rồi Play).

```json
{
  "id": 6,
  "name": "Thử nghiệm",
  "width": 5,
  "height": 4,
  "bankSize": 7,
  "isTutorial": false,
  "tutorialSteps": [],
  "cars": [
    { "x": 0, "y": 0, "dir": "Right", "length": 2, "color": "Green" },
    { "x": 3, "y": 1, "dir": "Down",  "length": 2, "color": "Green" },
    { "x": 0, "y": 2, "dir": "Right", "length": 2, "color": "Green" },
    { "x": 3, "y": 2, "dir": "Up",    "length": 2, "color": "Yellow" },
    { "x": 1, "y": 3, "dir": "Left",  "length": 2, "color": "Yellow" },
    { "x": 4, "y": 1, "dir": "Up",    "length": 2, "color": "Yellow" }
  ]
}
```

   Hợp lệ theo `LevelValidator` (`Assets/Scripts/Core/LevelValidator.cs`): lưới 5x4, mọi ô xe nằm trong lưới và không chồng nhau, Green 3 xe và Yellow 3 xe (đều chia hết cho 3), `bankSize` 7 > 0, không có `tutorialSteps`. Bố cục (số = Id xe trong mảng `cars`, G = Green, Y = Yellow, mũi tên = hướng mũi):

```
y=3  Y4< Y4  .   Y3^  .
y=2  G2  G2> .   Y3  Y5^
y=1   .   .  .   G1  Y5
y=0  G0  G0> .   G1v  .
     x0  x1  x2  x3  x4
```

   Thứ tự giải (đã mô phỏng theo luật `GameState`): **1, 0, 3, 5, 2, 4**. Xe 1 (nhìn xuống) ra trước vì đã hết lưới; sau đó xe 0 mới thông đường (trước đó xe 1 chặn ô (3,0)); xe 3 (nhìn lên) ra; xe 5 ra; xe 2 thông đường (hết bị xe 3 và 5 chặn) và đủ 3 xanh lá nổ; xe 4 ra, đủ 3 vàng nổ, thắng. Bãi chờ tối đa 5 xe. Chạm 0 hoặc 2 trước thì bị chặn (giật lùi). Muốn demo màn lỗi: đổi một xe `"Green"` thành `"Yellow"` -> Console báo `[LevelLoader] level_06: Màu ... không chia hết cho 3` và màn bị bỏ qua.
   Dọn sau demo: xoá `level_06.json` (và `level_06.json.meta`) nếu không muốn giữ.
5. **Đổi tốc độ xe và màu trong GameConfig.** Trong Project chọn `Assets/Settings/GameConfig.asset`, Inspector: đổi `roadSpeed` từ 18 xuống 4 (xe chạy vòng quanh bãi rất chậm, dễ thấy lộ trình và khói); thử thêm `smokeInterval` 0.02 (khói dày) hoặc `maxRoll` 20 (nghiêng mạnh khi cua); mở `palette`, đổi màu phần tử `Red` sang màu khác. Bấm Play, vào màn 1: xe đỏ đổi màu, tốc độ đổi. Bảng đầy đủ ở mục 7.
6. **Đổi kịch bản hướng dẫn.** Mở `Assets/Resources/Levels/level_01.json`, sửa `tutorialSteps[0].text` (ví dụ "Chạm xe đỏ nào!", giữ <= 6 từ) và `praise`, lưu, Play lại > Chơi: hộp hướng dẫn hiện chữ mới, lời khen mới. Đổi `hint` của bước 0 từ `"path"` sang `"match3"` (hoặc `"bankFull"`) thì pictogram trong hộp đổi hình theo; đổi thành `""` thì hộp không còn hình và mũi tên trên bàn biến mất. Thử thêm: đổi `highlightCar` của bước 0 từ 0 sang 1 thì ngón tay và vòng sáng chuyển sang xe số 1 (xe đỏ đi xuống cũng ra được ngay) và chỉ xe 1 chạm được; đổi `"lockToHighlight": true` thành `false` thì hết khoá và hết tối. Ghi chú: sửa `highlightCar` làm kịch bản sau đó lệch (xe 3 hết bị xe 1 chắn), nên demo xong trả về 0 và trả `hint`, `text` về như cũ.
   Thêm một thành tựu thì làm theo bảng ở mục 7 ("Thêm / sửa thành tựu"): `Achievements.cs` + `UiText.cs`, không đụng UI.
7. **Sửa một con số trong JSON, hành vi đổi theo.** Trong `level_06.json` đổi `"bankSize": 7` thành `3`, Play màn 6 và chạm 1, 0, 3: bãi 3 chỗ đầy mà chưa match nên hiện "Bãi chờ đầy!" (thua). Trả lại `7` sau khi demo. (Nếu đã xoá `level_06.json` thì làm tương tự ở bước này bằng cách tạo lại file.)
8. **Thêm 1 rào vào JSON rồi để `LevelSolver` kiểm tra (không sửa code).** Trong `level_06.json` thêm sau mảng `cars` (nhớ dấu phẩy sau `]` của `cars`):

```json
  ],
  "obstacles": [
    { "x": 2, "y": 2, "opensAfter": 1 }
  ]
```
   Rào nằm ở ô trống (2,2), chặn đường xe 2 (xanh lá hàng y=2). Vào chơi: chạm xe 2 thì chạy tới sát rào rồi giật lùi, rào rung; số trên rào là 1. Lời giải mới (đã mô phỏng theo luật): **1, 0, 3, 4, 5, 2**: ba xe vàng ra trước, xoá bộ vàng thì rào mở (nâng lên, khói xanh) rồi xe 2 mới ra được. Chạy EditMode test `AllLevels_AreValid_AndSolvable`: PASS (`LevelSolver.Solve` tìm được lời giải). Rồi đổi `"opensAfter": 1` thành `0` (rào vĩnh viễn) và chạy lại: test FAIL với thông báo "Màn 6 không giải được", vì xe 2 kẹt mãi. Giải thích: `LevelSolver.Solve` (`Assets/Scripts/Core/LevelSolver.cs`) là DFS trên `GameState.Clone()`; rào là một phần trạng thái (`ClearedSets`, `Barriers`) nên solver tự hiểu rào. Trả `0` về `1` sau khi demo.
9. **Chạy test.** (Khi Unity đang mở thì dùng `.ai\run_tests.ps1 -Mode EditMode` / `-Mode PlayMode`, mục 8.3.) Window > General > Test Runner > **EditMode** > Run All: 68 test pass (nhớ trả `level_06.json` về hợp lệ, hoặc xoá nó). Tab **PlayMode** > Run All: 52 test pass, 11 test ảnh hiện Ignored (do không đặt `CARMATCH_SHOTS_DIR`).
10. **Đổi ngưỡng sao.** Chọn `Assets/Settings/GameConfig.asset`, mục "Khen thưởng": đổi `starMaxBank` từ 5 xuống 2, Play màn 1 làm theo kịch bản (bãi đông nhất 3 xe): bảng góc trên phải ghi "Bãi chờ tối đa 2 xe", dòng đó thành dấu X đỏ ngay khi bãi có 3 xe, thắng chỉ được 2 sao (1 + tiêu chí va chạm). Trả về 5 sau khi demo. Công thức: `RunStats.Stars` (`Assets/Scripts/Core/Achievements.cs`), test `StarFormula_EachStarOneCriterion`.
11. **Đổi ngưỡng sao riêng cho một màn (JSON).** Mở `Assets/Resources/Levels/level_02.json`, thêm vào gần `"bankSize"` dòng `"starMaxBank": 3, "starMaxBlocked": 0,` rồi Play màn 2 (màn không hướng dẫn): bảng ghi "Bãi chờ tối đa 3 xe" và "Va chạm tối đa 0 lần", các màn khác vẫn dùng 5 và 2 của `GameConfig`. Chạm một xe bị chặn: dòng va chạm 1/0 thành X đỏ và mờ đi. Xoá 2 dòng sau khi demo. Code đọc ở `LevelData.starMaxBank/starMaxBlocked` (-1 = dùng `GameConfig`), `GameController.StarMaxBank/StarMaxBlocked`; test `StarThresholds_PerLevelOverride_FeedPanelAndWinStars`.
12. **Xem số liệu các màn.** Mở `docs/LEVEL_STATS.md` (bảng tổng quan, bản đồ ASCII từng màn, solver, mọi field `GameConfig.asset`) và `docs/level_stats.csv` (mở bằng Excel). Giải thích số `MinPeakBank` (số xe ít nhất phải cùng có mặt trong bãi trên mọi lời giải) và tỉ lệ thua ngẫu nhiên. Xuất lại: menu **Car Match > Xuất số liệu màn** (dừng Play), xem `LEVEL_STATS.md` đổi giờ xuất. Thử sửa `opensAfter` trong một màn rồi xuất lại để thấy số đổi (trả lại sau demo). Code: `Assets/Editor/LevelStatsExporter.cs`, mục 8.5.
13. **Bảng Cài đặt và âm thanh.** Play (bật loa): nhạc nền nhẹ chạy ngay ở sảnh, bấm nút nào cũng có tiếng "tok". Bấm nút **bánh răng** góc trên phải sảnh (hoặc bánh răng ở HUD khi đang chơi): hiện bảng gỗ "Cài đặt" với 2 thanh trượt "Nhạc nền" và "Âm thanh". Kéo thanh "Nhạc nền" về 0: nhạc nhỏ dần rồi tắt; kéo thanh "Âm thanh" thì mỗi lần kéo nghe một tiếng thử; bấm nút loa bên cạnh để tắt/bật nhanh (loa gạch chéo khi bằng 0). Bấm "Đóng", thoát Play rồi Play lại: mức âm lượng vẫn giữ (lưu `PlayerPrefs` `carmatch.vol.music` / `carmatch.vol.sfx`). Muốn đổi âm lượng mặc định: `AudioManager.DefaultMusic`, rồi Edit > Clear All PlayerPrefs.
14. **Trang hướng dẫn các nút trên thanh.** Chơi màn 1 tới hết bước 4: bảng lớn có 3 trang, trang giữa "Các nút trên thanh" hiện 5 nút (về sảnh, màn trước, màn sau, chơi lại, cài đặt) kèm chú thích, từng dòng sáng lên lần lượt. Muốn bỏ hoặc đổi chữ: `level_01.json` (bước có `"hint": "hud"`) và `UiText.HudHelp`.
15. **Giải thích âm thanh tự tổng hợp.** Mở `Art/Audio/make_sfx.py`: mỗi hiệu ứng là vài dòng numpy (sóng sine, quét tần số, nhiễu lọc dải, nhân đường bao tắt dần) rồi ghi file `.wav`; `Art/Audio/make_music.py` ghép hợp âm + giai điệu ukulele 100 BPM thành vòng 48 giây, mặc định `--gain-db -4` (bản marimba cũ: `--preset classic`). Chạy `python Art/Audio/make_sfx.py` để tạo lại hiệu ứng. Nói rõ: không dùng mẫu âm thanh tải về nên không vướng bản quyền, và có thể nghe/đổi thông số ngay (ví dụ đổi `bpm` trong `PRESETS`).
16. **Tạo màn bằng công cụ.** Dừng Play, menu **Car Match > Tạo màn mới**, bấm preset "Khó hơn màn 5" > **Sinh màn**: bản đồ chữ, "Giải được: CÓ", `MinPeakBank`, tỉ lệ thua ngẫu nhiên, chơi tham lam. Bấm **Lưu thành level_NN.json** (ra `level_06.json`), **Mở khoá mọi màn**, Play, chơi màn 6. Dọn sau demo: xoá `level_06.json` và `level_06.json.meta`, Edit > Clear All PlayerPrefs. Giải thích: `LevelGenerator.Generate` (mục 6.4). Bước từng nút, số liệu và lỗi thường gặp: `docs/PHONG_VAN.md` mục 2.1.
17. **Ôn bảo vệ.** Đọc `docs/PHONG_VAN.md` (nói 30 giây về bài, tạo màn tại chỗ bằng công cụ và bằng JSON, bảng 16 yêu cầu sửa nhanh, 35 câu hỏi khó nhóm theo thiết kế/khảo sát/kỹ thuật/AI/tương lai, những câu không nên nói, checklist) và `docs/THONG_SO.md` (lý do chọn từng con số, để trả lời "vì sao").
