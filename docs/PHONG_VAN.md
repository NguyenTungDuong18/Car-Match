# Ôn phỏng vấn Car Match

Tài liệu ôn cho buổi bảo vệ (đọc khoảng 10 phút). Chi tiết code: [HUONG_DAN_CODE.md](HUONG_DAN_CODE.md). Lý do chọn từng con số: [THONG_SO.md](THONG_SO.md). Số liệu màn: [LEVEL_STATS.md](LEVEL_STATS.md). Mỗi câu trả lời ghi sẵn file/hàm để mở minh hoạ. Chỗ nào tài liệu không ghi được lý do thì câu trả lời nói thẳng là chưa có, đừng bịa thêm khi bị hỏi.

## 1. Nói 30 giây về bài

Car Match là game puzzle 3D: chạm một xe, nếu đường theo hướng mũi tới mép bàn trống thì xe chạy ra bãi chờ 7 chỗ; đủ 3 xe cùng màu thì biến mất; bãi đầy thì thua, dọn hết xe thì thắng; rào chắn xanh-trắng mở sau N bộ 3. Có 5 màn tăng dần độ khó, hướng dẫn cầm tay ở màn 1 và 3, bảng tiêu chí sao (mỗi sao một tiêu chí), 8 thành tựu, âm thanh và nhạc nền tự tổng hợp có bảng Cài đặt chỉnh âm lượng. Bản web chạy được ở link trong README.

Code chia 3 lớp:
- **Core** (`Assets/Scripts/Core`): luật game bằng C# thuần, không biết scene (`GameState`, `LevelLoader`, `LevelValidator`, `LevelSolver`, `Achievements`).
- **Game** (`Assets/Scripts/Game`): MonoBehaviour chỉ vẽ và diễn hoạt ảnh theo kết quả Core trả về (`GameController` là gốc; `CarView`, `BoardView`, `GameUI`...).
- **Editor** (`Assets/Editor`): công cụ chỉ chạy trong Editor (`SceneBuilder` dựng scene và UI, `LevelStatsExporter` xuất số liệu, `BuildScript` build WebGL).

Dữ liệu màn là JSON (`Assets/Resources/Levels/level_NN.json`), thêm màn = thêm file, không sửa code. `LevelSolver` (DFS) chứng minh màn giải được và đo độ khó. Test: 59 EditMode + 63 PlayMode (52 test chạy thật trong scene + 11 test chụp ảnh, chỉ chạy khi đặt `CARMATCH_SHOTS_DIR`).

## 2. Câu hỏi dự kiến

**1. Vì sao tách Core khỏi MonoBehaviour?**
Để luật game test được không cần scene (EditMode, khoảng 14 giây cho 59 test) và để solver chạy trên `GameState.Clone()` hàng trăm nghìn lần mà không đụng Unity. View chỉ đọc `TapResult` rồi diễn hoạt ảnh nên đổi hình ảnh không làm hỏng luật. Mở `Core/GameState.cs` (`TryTap`) và `Core/CarMatch.Core.asmdef` (không tham chiếu assembly nào).

**2. Vì sao JSON mà không phải ScriptableObject?**
Đề yêu cầu thêm màn không sửa code; JSON là text thuần: tạo bằng Notepad, so sánh được trong git, `Resources.LoadAll<TextAsset>("Levels")` nạp cả thư mục nên không cần đăng ký ở đâu. ScriptableObject phải tạo trong Editor và khó đọc diff. Nhược điểm: `JsonUtility` thiếu key thì ra 0/false (vd thiếu `highlightCar` thành xe 0), nên có `LevelData.Normalize()` đặt mặc định và `LevelValidator` bắt lỗi. Mở `Core/LevelData.cs`, `Core/LevelLoader.cs`.

**3. `LevelValidator` làm gì? Màn lỗi xử lý ra sao?**
`LevelValidator.Validate(level)` trả danh sách lỗi (rỗng = hợp lệ): lưới > 0, `bankSize` > 0, `dir`/`length`/`color` hợp lệ, ô xe trong lưới và không chồng nhau, rào không ra ngoài/không trùng xe, `opensAfter` từ 0 tới số bộ 3, mỗi màu có số xe chia hết cho 3, các field hướng dẫn. `LevelLoader.LoadAllFromResources` gặp màn lỗi (hoặc JSON hỏng) thì `Debug.LogError("[LevelLoader] level_NN: ...")` và bỏ qua màn đó, game vẫn chạy với các màn còn lại. Validator không kiểm "giải được": việc đó của solver và test.

**4. Solver hoạt động thế nào? Độ phức tạp? `maxNodes`?**
`LevelSolver.Solve` là DFS: mỗi nút thử mọi xe `CanExit`, mỗi nước chạy trên `GameState.Clone()`. Hai mẹo: nhớ trạng thái đã thất bại (khoá = tập xe còn trên bàn + thứ tự màu trong bãi + số bộ đã xoá, hàm `Key`) và bỏ nhánh bãi đầy; ưu tiên nước ăn match trước. Trường hợp xấu nhất là mũ theo số xe (mỗi xe ra trước/sau nhau), nhưng nhờ nhớ trạng thái và cắt nhánh thì cả 5 màn (tới 18 xe) nằm trong ngân sách `maxNodes`; test `AllLevels_AreValid_AndSolvable` giải cả 5 màn trong bộ EditMode chạy khoảng 14 giây. `maxNodes` (200000 cho `Solve`, 500000 cho `MinPeakBank`) là cầu chì: quá giới hạn thì trả `null` / `-1`, tức "không chứng minh được", an toàn hơn là treo Editor. Giới hạn: màn quá lớn (vài chục xe) có thể chạm `maxNodes`; khi đó tăng `maxNodes` hoặc thu nhỏ màn.

**5. Bạn tăng độ khó bằng gì? (số liệu thật)**
Lưới 4x5 lên 6x7, xe 6 lên 18, màu 2 lên 6, rào 0 lên 3 (1 vĩnh viễn), xe buýt dài 3 ô, mật độ 60 % lên 88 %. Hệ quả đo được: thua khi chạm ngẫu nhiên 0, 0, 19,9, 47,5, 79 % (màn 1 đến 5), và ở màn 5 cách chơi "luôn chạm xe id nhỏ nhất" cũng thua. Test `Levels2To5_RandomLossRate_RisesWithLevel` bắt buộc tỉ lệ tăng dần. Mở `LEVEL_STATS.md` bảng "Tổng quan".

**6. Sao không dùng "số bước tối thiểu" làm thước đo?**
Trong luật này mỗi nước thoát đúng 1 xe, chạm xe bị chặn không đổi trạng thái (`GameState.TryTap`), nên mọi lời giải đều có đúng số nước = số xe; thước đo đó vô nghĩa. Dùng `LevelSolver.MinPeakBank` (số xe ít nhất phải cùng có trong bãi trên mọi lời giải; hiện 3, 4, 4, 4, 4) và tỉ lệ thua ngẫu nhiên. Điểm yếu tự nhận: `MinPeakBank` gần như phẳng nên độ khó chủ yếu nằm ở việc tìm đúng thứ tự. Khảo sát 7 bạn cho thấy thước đo "thua khi chạm ngẫu nhiên" đánh giá quá cao độ khó với người thật: màn 5 thua 79 % khi chạm ngẫu nhiên nhưng 6/7 người thắng hết, 3/7 thấy quá dễ (xem mục 3 README).

**7. Vì sao xe đậu ở CUỐI bãi chờ?**
Bản đầu chèn xe mới ngay sau xe cùng màu cuối cùng, nên bãi `[đỏ, xanh]` thêm xe đỏ thành `[đỏ, đỏ, xanh]` và xe xanh bị dịch chỗ. Đã sửa: `GameState.TryTap` luôn `_bank.Add(car)` ở cuối (`idx = _bank.Count`) nên không xe nào bị dịch. Match vẫn tính theo số lượng màu nên solver không bị ảnh hưởng. Test: `Bank_AlwaysAppendsAtEnd` (EditMode), `Bank_NewCarParksAtEnd_OtherCarKeepsTarget` (PlayMode).

**8. Rào chắn `opensAfter` hoạt động thế nào?**
`ObstacleData { x, y, opensAfter }`. Rào là một ô đóng như xe: `FindBlock` coi rào đang đóng là vật chặn. Mỗi lần xoá một bộ 3, `ClearedSets++`, rào nào có `ClearedSets >= opensAfter` thì bị gỡ và ghi vào `TapResult.OpenedBarriers` (view đọc để diễn hoạt ảnh mở). `opensAfter: 0` = tường vĩnh viễn. Rào là một phần trạng thái nên `Clone()` và solver tự hiểu rào. Validator chặn `opensAfter` lớn hơn tổng số bộ.

**9. Vì sao xe chạy đường vòng thay vì bay thẳng?**
Phản hồi khi chơi thử: xe bay thẳng vào bãi trông không thật. Logic vẫn cập nhật ngay lúc chạm, hoạt ảnh chạy sau: `CarView.StartExit` dựng lộ trình mặt đất (`BuildFixedRoute` + `BuildPieces`: đoạn thẳng và cung bo cua) ra làn đường vòng rồi lái vào ô bãi. Chạm nhanh nhiều xe vẫn đúng vì mỗi xe có `BankTarget` tính lại theo thứ tự bãi mới nhất và đoạn cuối lộ trình được dựng lại. Test: `ExitCar_DrivesOnGround_NoTeleport`, `QuickTapManyCars_EndOnDistinctSlots`.

**10. Hướng dẫn chạy bằng dữ liệu thế nào?**
Mục `tutorialSteps` trong JSON (màn 1 và 3): mỗi bước có `text`, `hint` (hình minh hoạ), `highlightCar`, `pointAt`, `lockToHighlight`, `advanceOn` (`tap|exit|blocked|match|barrier|none`), `praise`; bước `"panel": true` gộp thành bảng lớn lật trang. `TutorialRunner` là máy trạng thái nhận `TapResult` và qua bước khi đúng `advanceOn`; `GameController.UpdateGuide` đặt ngón tay theo `pointAt`. Màn 1 có 7 bước (4 bước thao tác khoá từng xe + bảng 3 trang: "Đầy 7 ô là thua", "Các nút trên thanh" giải thích 5 nút HUD, "Dọn hết xe để thắng!"); màn 3 có 6 bước (rào). Sửa kịch bản chỉ cần sửa JSON. Mở `Core/LevelData.cs` (`TutorialStep`), `Game/TutorialRunner.cs`, `level_01.json`.

**11. UI dựng bằng code (`SceneBuilder`): ưu và nhược?**
Ưu: scene sinh lại được từ code, không có tham chiếu gãy do kéo thả tay, đổi theme/bố cục bằng sửa file rồi Rebuild, diff đọc được. Nhược: sửa UI phải chạy lại **CarMatch > Rebuild Main Scene** (ghi đè `Main.unity`), `SetRef` nối field theo tên chuỗi (đổi tên field mà quên sửa thì thành null im lặng), không chỉnh trực quan bằng Inspector được. Mở `Assets/Editor/SceneBuilder.cs` (`Rebuild`, `BuildUi`).

**12. Test thế nào, tăng tốc ra sao?**
EditMode 59 test (luật, validator, solver, thành tựu, mọi màn hợp lệ và giải được). PlayMode 63 test, gồm 52 test chơi thật trong scene (luồng thắng/thua, hướng dẫn, bảng tiêu chí sao, sảnh, bãi chờ, âm thanh và bảng Cài đặt, chơi lặp lại 20 vòng để bắt rò tài nguyên...) + 11 test chụp ảnh (category `Screenshots`, chỉ chạy khi đặt `CARMATCH_SHOTS_DIR`). Khi Unity Editor đang mở thì chạy bằng `.ai\run_tests.ps1` trên bản sao project. Tăng tốc: `PlayModeTests.Setup` đặt `Time.timeScale = 20` cho test logic và hạ `tutorialPanelDelay`, nên PlayMode còn khoảng 39 giây. Đặt `CARMATCH_TEST_SCALE=1` để chạy giờ thật khi dò lỗi.

**13. Vì sao chạm xe bị chặn không bị phạt?**
Đây là quyết định bạn chốt khi chốt luật (dòng 1 nhật ký AI: "không phạt khi chạm xe bị chặn"). Lý do không được ghi thành văn bản riêng, nên hãy nói theo ý mình; cách giải thích gợi ý: người mới cần thử và nhìn xe giật lùi để hiểu thế nào là "bị chặn", phạt ngay sẽ làm họ sợ chạm. Hệ quả kỹ thuật đúng với code: chạm xe bị chặn không đổi trạng thái (`GameState.TryTap` trả `TapOutcome.Blocked`, bãi và bàn giữ nguyên), nên luật không có "lượt" để tốn và solver không phải xét nước đi vô hiệu. Không phạt trong màn, nhưng có ảnh hưởng tới sao: sao 3 yêu cầu va chạm (chạm xe bị chặn, gồm cả bị rào chặn) `<= starMaxBlocked` (2) lần, hiện trực tiếp ở bảng tiêu chí góc trên phải. Lần chạm bị chặn do hướng dẫn bắt làm (màn 1 bước 2, màn 3 bước 1) không tính là va chạm, để người chơi làm đúng hướng dẫn không bị trừ sao (`GameController.TapCar`).

**14. Lưu tiến trình thế nào? Chạy được trên web không?**
`Progress.cs` lưu bằng `PlayerPrefs`: `carmatch.unlocked` (số màn đã mở), `carmatch.stars.{i}` (sao tốt nhất), `carmatch.ach` (thành tựu). Trên WebGL `PlayerPrefs` nằm trong IndexedDB của trình duyệt nên giữ được qua lần mở sau; xoá bằng cửa sổ ẩn danh hoặc xoá dữ liệu trang.

**15. Dùng AI thế nào? Phần nào bạn tự quyết?**
Claude Code chia việc cho các agent thợ viết code, Blender điều khiển qua MCP, Unity chạy batchmode để dựng scene/test. Tôi quyết định: game, luật, góc nhìn, không phạt chạm xe bị chặn, bãi 7 chỗ; sửa lỗi thứ tự bãi; yêu cầu rào chắn và màn tăng dần; làm lại hướng dẫn thành hình và bảng lớn; chê UI/bàn tay xấu để làm lại; yêu cầu thêm âm thanh cho mọi thao tác, nhạc nền nhẹ và bảng Cài đặt kiểu bảng gỗ, chọn bản ukulele trong 3 bản nhạc thử. Mọi đợt tôi chơi thử rồi phản hồi. Chi tiết: `AI_USAGE_LOG.md` (cột "Bạn phải sửa gì"). Nếu được hỏi code nào do AI viết: gần hết code do AI viết, tôi đọc và giải thích được qua HUONG_DAN_CODE.

**16. Nếu có thêm 1 tuần?**
Admin editor ngay trong game: vẽ lưới, chọn xe/rào, nút Kiểm gọi `LevelValidator` + `LevelSolver` (báo giải được không và `MinPeakBank`), nút Lưu ra JSON. Lý do: khâu chậm và dễ sai nhất hiện nay là tự viết JSON và tự mô phỏng luật. Sau đó: bản APK.

**17. Chỗ yếu bạn tự nhận?**
Chưa có admin editor (đã dự định); chưa có video; âm thanh do AI tự tổng hợp nên chỉ ở mức "đủ dễ chịu", không bằng thu âm thật; `MinPeakBank` phẳng nên độ khó dựa vào tỉ lệ thua ngẫu nhiên; đoạn mã sinh màn 2-5 (Python) không nằm trong repo; chỉ có hướng dẫn ở màn 1 và 3; chưa có bản APK, bố cục mới kiểm bằng ảnh chụp tự động ở 4 tỉ lệ màn hình.

**18. Vì sao thêm bảng tiêu chí sao? Vì sao mỗi sao một tiêu chí?**
Người chơi phản ánh là không biết cần làm gì để được 3 sao. Tôi chọn cách mỗi sao một tiêu chí cho dễ hiểu (sao 1 thắng màn, sao 2 bãi chờ đông nhất <= 5 xe, sao 3 va chạm <= 2 lần) và hiện bảng nhỏ ở góc trên phải, cập nhật trực tiếp (x/N, dòng nào trượt thì mờ đi và hiện dấu X). Công thức cũ gộp 2 điều kiện vào sao 3 nên khó đoán. Code: `StarPanel.cs`, `RunStats.Stars`; ngưỡng ở `GameConfig`, mỗi màn ghi đè được bằng `starMaxBank`/`starMaxBlocked` trong JSON nên sau này đổi tiêu chí từng màn không cần sửa code. Trên điện thoại dọc bảng được phóng 1.45 lần để chữ đọc được.

**19. Hướng dẫn màn 3 đã đổi thế nào, vì sao?**
Người chơi cứ bấm vào hàng rào vì bàn tay chỉ vào rào. Giờ bàn tay chỉ lần lượt 3 xe xanh lá (xe 9, 10, 6; bước "Chạm xe xanh lá 1/3, 2/3, 3/3"), rào chỉ có huy hiệu "N x 3 xe" và một bảng giải thích "Ghép 3 xe cùng màu để mở rào" trước đó. Toàn bộ nằm trong `tutorialSteps` của `level_03.json` nên sửa không cần động code. Bàn tay cũng được thay bằng ảnh Fluent Emoji 3D (MIT) vì bản cũ nhìn xấu.

**20. Vì sao bãi chờ 7 chỗ?**
Số 7 nằm trong các điều bạn chốt khi chốt luật (dòng 1 nhật ký AI: "bãi chờ 7 chỗ"). Ý đã viết ở README: bãi chỉ có 7 chỗ nên thứ tự chạm quyết định thắng thua, màn khó vẫn bắt người chơi suy nghĩ chứ không chỉ chạm nhanh. Tài liệu KHÔNG ghi thí nghiệm so sánh 6 hay 8 chỗ, nên đừng nói đã thử. Số liệu có sẵn để biện hộ: `MinPeakBank` của 5 màn là 3, 4, 4, 4, 4, tức người chơi hoàn hảo còn dư 3 đến 4 chỗ (`LEVEL_STATS.md`, cột "Chỗ dư"): đủ thở nhưng không rộng rãi; chạm ngẫu nhiên thì màn 5 thua 79 %. Số 7 không bị đóng cứng: `bankSize` là field JSON từng màn, hình bãi và đồng hồ chấm tự vẽ theo số đó. Chỉ phần hướng dẫn (hình `bankFull`, chữ "Đầy 7 ô là thua") và một số test giả định 7, nên màn có hướng dẫn nên giữ 7. Chi tiết: [THONG_SO.md](THONG_SO.md).

**21. Âm thanh lấy từ đâu, sao không dùng asset có sẵn?**
Toàn bộ do tự tổng hợp bằng Python + numpy, không dùng mẫu tải về: `Art/Audio/make_sfx.py` (18 hiệu ứng: sóng sine, quét tần số, "chuông" từ hoà âm không nguyên, nhiễu lọc dải bằng FFT, nhân với đường bao tắt dần) và `Art/Audio/make_music.py` (nhạc nền ukulele 100 BPM, 48 giây nối vòng không có tiếng tách; ukulele Karplus-Strong + glockenspiel + bass + shaker nhẹ). File ra ở `Assets/Resources/Audio`. Lý do ghi trong `Assets/Resources/Audio/AUDIO_LICENSE.txt`: không dùng mẫu tải về nên không vướng bản quyền bên thứ ba và không cần ghi nguồn. Nói thật về quá trình: bạn yêu cầu có âm thanh cho mọi thao tác và nhạc nền vui nhẹ; cách tự tổng hợp do AI chọn; AI làm 3 bản nhạc thử (lo-fi, ukulele, hộp nhạc), bạn chọn ukulele và yêu cầu nhỏ hơn bản thử khoảng 4 dB (`--gain-db -4`). Hình ảnh thì ngược lại: bạn cho phép lấy asset có sẵn nên bàn tay và cúp là Fluent Emoji 3D giấy phép MIT (ghi ở README). Điểm yếu tự nhận: chất lượng chỉ ở mức đủ dễ chịu, không bằng thu âm thật; muốn thay thì thả file `.wav` cùng tên vào thư mục `Audio`.

**22. Làm sao test không phát tiếng?**
`AudioManager` tự tắt loa (`AudioListener.volume = 0`, không bật nhạc nền) khi `Application.isBatchMode` hoặc biến môi trường `CARMATCH_MUTE=1`. Nó vẫn đếm `AudioManager.PlayCount(sfx)` và `LastPlayed`, nên test kiểm được "đã phát tiếng X" mà không cần nghe. Thêm nữa, `Setup` của các test PlayMode đặt `AudioListener.volume = 0` (`TearDown` trả về 1). Lý do có cơ chế này: lúc chạy test bạn báo "test nhạc ồn quá" (nhật ký AI dòng 14). Mở `Game/AudioManager.cs` và `Tests/PlayMode/AudioTests.cs` (vd `PlayLevel1_PlaysTapExitBlockedParkMatchWin_AndButtonClick`).

**23. Vì sao chọn ngưỡng sao 5 xe và 2 lần va chạm?**
Phần chắc chắn: số sao = 1 + số tiêu chí đạt; ngưỡng mặc định ở `GameConfig` (`starMaxBank` = 5, `starMaxBlocked` = 2), mỗi màn ghi đè được bằng JSON. Ràng buộc kiểm được bằng số: 3 sao phải khả thi ở mọi màn, tức `MinPeakBank <= starMaxBank` (`LEVEL_STATS.md`, cột "3 sao khả thi" đều "có"); `MinPeakBank` của 5 màn là 3, 4, 4, 4, 4 nên 5 chừa đúng 1 chỗ dư so với đường chơi tối ưu, trên bãi 7 chỗ. Tiêu chí va chạm không ảnh hưởng tính khả thi vì chơi không va chạm lần nào luôn đạt. Phần chưa chắc: nhật ký AI ghi bạn chọn cấu trúc "mỗi sao một tiêu chí" và bảng tiêu chí góc trên phải; hai con số 5 và 2 không được ghi là quyết định riêng của bạn và chưa được hiệu chỉnh bằng dữ liệu người chơi (khảo sát 7 bạn chỉ có 2 góp ý không hiểu luật sao, không đo số sao; 3/7 thấy game quá dễ, nên ngưỡng nhiều khả năng đang dễ), nên hãy nói thẳng đó là giá trị khởi điểm hợp lý và đổi được ở một chỗ (mục 4 bên dưới). Lý do chi tiết hơn: [THONG_SO.md](THONG_SO.md).

**24. Thêm màn 6 thì sao?**
Không sửa code: copy `level_05.json` thành `Assets/Resources/Levels/level_06.json` rồi sửa. `LevelLoader.LoadAllFromResources` tự đọc cả thư mục (sắp theo tên file), sảnh tự sinh thẻ màn, màn lỗi bị `LevelValidator` chặn kèm thông báo ở Console, và test `AllLevels_AreValid_AndSolvable` tự kiểm màn mới (hợp lệ và `LevelSolver.Solve` giải được). Thành tựu "Phá đảo" tính theo màn cuối của danh sách (`isFinalLevel`), nên chuyển sang màn 6. Đã thử thật: chép màn mẫu ở mục 3 vào bản sao project rồi chạy toàn bộ test thì không test nào hỏng (lúc đó bộ test là 57 EditMode + 40 PlayMode; CHƯA chạy lại thử nghiệm này với bộ 59 + 63 test hiện tại). Bản web trên GitHub Pages không có màn 6 cho tới khi build WebGL lại. Kịch bản làm tại chỗ từng bước: mục 3.

## 3. Kịch bản thêm màn 6 tại chỗ (không sửa code)

Làm trong Unity Editor, dừng Play trước khi tạo file.

**Bước 1. Vẽ lưới ra giấy/ASCII.** Quy tắc nhanh:
- Ô `(x, y)` là ô **ĐUÔI** của xe. `(0,0)` là góc dưới-trái, `x` tăng sang phải, `y` tăng lên trên.
- Xe dài `length` ô (mặc định 2; 3 trở lên là xe buýt) kéo dài từ đuôi theo `dir` (`Up|Down|Left|Right`, hướng MŨI).
- Xe ra được khi mọi ô từ trước mũi tới mép lưới theo `dir` đều trống (không xe, không rào đóng).
- Mỗi màu có số xe chia hết cho 3; xe không chồng ô; id xe = vị trí trong mảng `cars` (từ 0).
- Rào: `"obstacles": [ { "x": 2, "y": 2, "opensAfter": 1 } ]`; `opensAfter` từ 0 (vĩnh viễn) tới tổng số bộ 3.
- Luôn ghi lời giải ra giấy bằng cách mô phỏng từng nước theo `GameState.TryTap`: tìm xe có đường trống, bỏ vào bãi, đủ 3 cùng màu thì xoá, rào mở khi đủ số bộ.

**Bước 2. Tạo file** `Assets/Resources/Levels/level_06.json` (copy `level_05.json` rồi sửa, hoặc dán mẫu dưới đây). Mẫu nhỏ, đã tự mô phỏng:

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

Bản đồ (số = id xe, G = Green, Y = Yellow, mũi tên = hướng mũi):

```
y=3  Y4< Y4  .   Y3^  .
y=2  G2  G2> .   Y3  Y5^
y=1   .   .  .   G1  Y5
y=0  G0  G0> .   G1v  .
     x0  x1  x2  x3  x4
```

Lời giải mô phỏng: **1, 0, 3, 5, 2, 4**.
- Chạm 1 (xe nhìn xuống, hết lưới): ra. Bãi: G1.
- Chạm 0: trước đó xe 1 chặn ô (3,0), giờ trống nên ra. Bãi: G1, G0.
- Chạm 3 (nhìn lên): ra. Bãi: G1, G0, Y3.
- Chạm 5: ra. Bãi: G1, G0, Y3, Y5.
- Chạm 2: ô (2,2), (3,2), (4,2) đã trống nên ra, đủ 3 xanh lá: xoá. Bãi: Y3, Y5.
- Chạm 4 (nhìn trái, hết lưới): ra, đủ 3 vàng: xoá, bàn và bãi trống: THẮNG. Bãi đông nhất: 5 xe.
- Chạm 0 hoặc 2 sớm hơn thì bị chặn (giật lùi, không mất gì).

Bản có rào để demo thêm: thêm sau mảng `cars` (nhớ dấu phẩy sau `]`) `"obstacles": [ { "x": 2, "y": 2, "opensAfter": 1 } ]`. Rào chặn xe 2; lời giải mô phỏng: **1, 0, 3, 4, 5, 2** (3 xe vàng ra trước, xoá bộ vàng thì rào mở, rồi xe 2 ra, đủ 3 xanh lá, thắng). Đổi `opensAfter` thành 0 thì xe 2 kẹt mãi, test `AllLevels_AreValid_AndSolvable` báo "Màn 6 không giải được".

**Bước 3. Kiểm hợp lệ và giải được.**
- Test Runner (Window > General > Test Runner) > **EditMode** > chạy `AllLevels_AreValid_AndSolvable`: mọi file trong `Resources/Levels` phải hợp lệ và `LevelSolver.Solve` tìm được lời giải. Khi bấm Play, màn lỗi hiện `[LevelLoader] level_06: ...` ở Console và lobby không có thẻ màn 6.
- Xem độ khó: menu **Car Match > Xuất số liệu màn** (ghi đè `docs/LEVEL_STATS.md` và `level_stats.csv`; sau demo trả lại bằng git hoặc đừng lưu). Xem lời giải, `MinPeakBank`, tỉ lệ thua ngẫu nhiên của màn 6.

**Bước 4. Chơi thử.** Màn 6 bị khoá tới khi thắng màn 5 (thẻ xám có ổ khoá). Hai cách:
- *Chơi lần lượt* với lời giải từ `LEVEL_STATS.md` (xuất 2026-12-18; số = id xe = thứ tự trong `cars`):
  - Màn 1: `0-1-2-4-5-3` nhưng có hướng dẫn khoá xe nên đi theo thứ tự 0, 3 (bị chặn, đúng chỉ dẫn), 1, 2, đóng bảng "Chơi!", rồi 4, 5, 3.
  - Màn 2: `0-6-2-5-4-3-8-7-1`.
  - Màn 3: chạm xe 0 trước (bị rào chặn, đúng chỉ dẫn), đóng bảng, rồi `2-8-4-5-9-6-10-3-11-0-1-7`.
  - Màn 4: `1-6-3-7-8-11-2-9-13-4-10-14-5-0-12`.
  - Màn 5: `4-0-6-14-8-5-11-12-9-16-17-15-2-3-1-7-13-10`.
- *Mẹo tạm thời* (đã đọc code): `LevelLoader.LoadAllFromResources` sắp theo tên file (`StringComparer.Ordinal`) và `Progress.Unlocked` luôn mở màn đầu danh sách. Nên đặt tên file `level_00.json`: nó thành màn đầu, đã mở khoá, bấm **Chơi** là vào ngay (cần Clear PlayerPrefs trước, vì nếu đã có tiến trình thì **Chơi** vào màn cao nhất). Thử xong đổi tên lại `level_06.json`. Khi `level_00` còn đó, test nào đọc màn theo chỉ số có thể lệch (vd `AllLevels()[0]`), nên đừng chạy test lúc đó.
- Bản web trên GitHub Pages không có màn 6 cho tới khi build WebGL lại; demo màn mới làm trong Editor.

**Bước 5. Độ khó tăng bằng các "núm"** (giải thích được khi bị hỏi "làm màn khó hơn thế nào"):
- Lưới to hơn (`width`, `height`), nhiều xe và nhiều màu hơn (mỗi màu bội số của 3).
- Xe dài (`length` 3 là buýt) chặn nhiều ô cùng lúc.
- Rào `opensAfter` (buộc gom đúng bộ trước), rào vĩnh viễn `opensAfter: 0` (tường định hình bàn; đừng cho xe hướng thẳng vào, xe đó kẹt mãi).
- Giảm `bankSize` (bãi nhỏ hơn 7 chỗ), nhưng test và hình minh hoạ giả định 7, nên chỉ dùng cho màn không có hướng dẫn.
- Kiểm bằng `LEVEL_STATS.md`: tỉ lệ thua ngẫu nhiên cao hơn màn 5 (79 %) là khó hơn; cột `Tham lam` mà ra `thua` là dấu hiệu màn đòi hỏi suy nghĩ thật.

**Bước 6. Lỗi thường gặp.** Thông báo của `LevelValidator.Validate` (hiện ở Console dạng `[LevelLoader] level_06: ...`):

| Thông báo | Nghĩa là | Sửa |
|---|---|---|
| `Màu 'Green' có 4 xe, không chia hết cho 3` | một màu không bội số của 3 | thêm/bớt xe hoặc đổi màu |
| `Xe 2 chồng ô (3, 2) với xe 3` | hai xe chiếm cùng ô (nhớ xe dài kéo từ đuôi theo `dir`) | dời xe |
| `Xe 4: ô (5, 3) nằm ngoài lưới` | đuôi hoặc thân xe ra ngoài lưới | kiểm `x, y, dir, length` và `width, height` |
| `Xe 1: dir sai 'down '` | `dir` không phải `Up|Down|Left|Right` | sửa chính tả |
| `Xe 0: thiếu color` / `Xe 0: length phải > 0` | thiếu field | điền vào |
| `Rào 0: ô (2, 2) trùng xe 3` / `trùng rào khác` / `nằm ngoài lưới` | rào đặt sai ô | đặt vào ô trống trong lưới |
| `Rào 0: opensAfter 4 lớn hơn tổng số bộ 3 của màn (3)` | rào không bao giờ mở | giảm `opensAfter` |
| `width/height phải > 0`, `bankSize phải > 0` | thiếu hoặc sai kích thước | điền |
| `starMaxBank/starMaxBlocked phải >= -1` | ngưỡng sao riêng của màn nhỏ hơn -1 | bỏ key (dùng `GameConfig`) hoặc đặt 0 trở lên |
| `tutorialSteps[i]: ...` | bước hướng dẫn sai (`advanceOn`, `highlightCar`, `pointAt`) | đặt `"isTutorial": false`, `"tutorialSteps": []` nếu không cần |
| `[LevelLoader] level_06: ...` kèm lỗi cú pháp JSON | thiếu dấu phẩy/ngoặc | kiểm dấu phẩy giữa các object |

Hai lỗi validator không bắt: (1) màu không có trong `palette` của `GameConfig.asset` (xe hiện màu hồng tím và có cảnh báo), (2) màn hợp lệ nhưng không giải được (xe kẹt, rào vĩnh viễn): chỉ test `AllLevels_AreValid_AndSolvable` báo "Màn 6 không giải được".

**Ghi chú về màn cuối và lần thử thật.** Màn cuối được tính tự động (`GameController` truyền `isFinalLevel = CurrentIndex == Levels.Count - 1` cho `Achievements.OnWin`), nên khi có `level_06` thì thành tựu "Phá đảo" chuyển sang màn 6, thắng màn 5 không còn nhận nó, và sảnh chỉ hiện "Đã phá đảo tất cả!" sau khi thắng màn 6. Test `Levels2To5_RandomLossRate_RisesWithLevel` vẫn chỉ xét màn có `id` 2 tới 5 nên không đổi. Đã thử thật (17/12/2026, trên bản sao project, khi bộ test còn 57 EditMode và 40 PlayMode): thêm `level_06.json` mẫu ở trên rồi chạy toàn bộ test thì 57/57 và 40/40 vẫn pass, không test nào hỏng (chưa chạy lại với bộ 59 + 63 hiện tại); `AllLevels_AreValid_AndSolvable` tự kiểm luôn màn 6. Lưu ý: mẹo `level_00.json` (chèn màn lên ĐẦU) có thể làm lệch các test đọc màn theo chỉ số, chỉ dùng để chơi thử rồi đổi tên lại.

## 4. Sửa nhanh một chi tiết

`GameConfig.asset` ở `Assets/Settings/`. Sửa xong chỉ cần bấm Play lại (field chưa có trong file `.asset` thì lấy mặc định ở `GameConfig.cs`; chỉnh trong Inspector rồi lưu là có). Cột "Rebuild" = phải chạy menu **CarMatch > Rebuild Main Scene**.

| Muốn chỉnh | Sửa ở | Field / ví dụ | Rebuild |
|---|---|---|---|
| Tốc độ xe chạy ra bãi | `GameConfig.asset` | `roadSpeed` (18), `cornerSpeed` (10), `parkSpeed` | không |
| Số chỗ bãi chờ | JSON màn | `"bankSize": 7` | không |
| Màu xe | `GameConfig.asset` > `palette` | đổi màu phần tử `Red`...; thêm màu = thêm phần tử `name` + `color` rồi dùng tên đó trong JSON | không |
| Ngưỡng sao | `GameConfig.asset` mục "Khen thưởng" (chung mọi màn); riêng một màn thì thêm key vào JSON màn | `starMaxBank` (5), `starMaxBlocked` (2); JSON `"starMaxBank"`, `"starMaxBlocked"`; công thức `RunStats.Stars`; bảng tiêu chí tự đổi theo | không |
| Rào: vị trí, số bộ mở | JSON màn | `obstacles[i].x, y, opensAfter` | không |
| Chữ hướng dẫn, hình, xe được chỉ | `level_01.json` / `level_03.json` | `tutorialSteps[i].text` (giữ <= 6 từ), `hint`, `highlightCar`, `praise` | không |
| Chữ UI cố định (Chơi lại, Hoàn thành!, lời khen) | `Game/UiText.cs` | `Retry`, `WinTitle`, `Praises`... | có, nếu chữ đó được `SceneBuilder` ghi vào scene (nút, ruy băng); chữ khen và gợi ý thì không |
| Tên/mô tả thành tựu | `Game/UiText.cs` | `AchievementName`, `AchievementDesc` | không |
| Màu giao diện (nút, nền sảnh, thẻ kem) | `Game/UiTheme.cs` | `Green`, `Blue`, `BgTop`... | **có** |
| Font UI | `Assets/Fonts/Baloo2.ttf` | thay file (giữ tên, font phải có tiếng Việt) | **có** |
| Góc camera | `GameConfig.asset` | `cameraPitch` (55), `cameraFov`, `cameraPadding` | không |
| Chờ bao lâu mới hiện bảng thắng/thua | `GameConfig.asset` | `resultDelay` (0.3) | không |
| Combo trong bao nhiêu lượt chạm | `GameConfig.asset` | `comboTapWindow` (3) | không |
| Âm lượng mặc định (nhạc nền / hiệu ứng) | `Game/AudioManager.cs` | `DefaultMusic` (0.35) và `0.8f` của `SfxVolume`; máy đã chỉnh trong bảng Cài đặt thì dùng giá trị đã lưu: Edit > Clear All PlayerPrefs để thấy lại mặc định | không |
| Đổi nhạc nền | chạy `python Art/Audio/make_music.py` (cần `numpy`) | `--preset ukulele\|classic\|lofi\|musicbox`, `--gain-db` (-4); ghi đè `Assets/Resources/Audio/Music/bgm.wav`, mở Unity cho nó import lại | không |
| Cỡ hộp hướng dẫn nhỏ | `GameUI.LayoutTutorialBox` | `TutBoxW` 920, `TutBoxH` 150, `TutPortraitScale` 1.1 (điện thoại dọc to thêm 10%) | không |

Danh sách đầy đủ: mục 7 của [HUONG_DAN_CODE.md](HUONG_DAN_CODE.md); lý do từng giá trị: [THONG_SO.md](THONG_SO.md). Sau demo trả lại giá trị cũ (xem `git diff`).

## 5. Checklist trước buổi phỏng vấn

- Đóng mọi Unity batchmode còn chạy; mở sẵn project trong Unity (6000.6.7f1), mở `Assets/Scenes/Main.unity`, Console không có lỗi đỏ.
- **Edit > Clear All PlayerPrefs** (dừng Play) để sảnh về "Màn cao nhất: 1", không còn sao, và âm lượng về mặc định (nhạc 0.35, hiệu ứng 0.8).
- Mở bản web https://nguyentungduong18.github.io/Car-Match/ (link trong README) bằng cửa sổ ẩn danh, bật loa, bấm Chơi thử một màn, mở bảng Cài đặt (nút bánh răng) để chắc có tiếng và thanh trượt chạy (trình duyệt chỉ phát tiếng sau lần chạm đầu tiên); chuẩn bị cả cách mở `Builds/WebGL` cục bộ (`python -m http.server`) phòng mất mạng.
- Xoá `level_06.json` / `level_00.json` thử nghiệm (và file `.meta`) nếu không muốn giữ; kiểm `git status` không còn thay đổi lạ ở `GameConfig.asset`, `UiTheme.cs`, `docs/LEVEL_STATS.md`.
- Chạy **Test Runner** EditMode một lần (59 pass) và PlayMode một lần (52 pass, 11 test ảnh hiện Ignored vì không đặt `CARMATCH_SHOTS_DIR`); hoặc `.ai\run_tests.ps1 -Mode EditMode` / `-Mode PlayMode` nếu Editor đang mở. Mở sẵn tab này.
- Mở sẵn các file: `Core/GameState.cs` (`TryTap`), `Core/LevelSolver.cs`, `Core/LevelValidator.cs`, `Resources/Levels/level_05.json`, `docs/LEVEL_STATS.md`, `Settings/GameConfig.asset`, `Game/AudioManager.cs`, `Game/StarPanel.cs`, `HUONG_DAN_CODE.md` mục 7 và mục 9, `THONG_SO.md` (đọc lại các con số và lý do trước khi bị hỏi).
- Đọc lại README câu 1 và 4 (bản nháp AI) và `AI_USAGE_LOG.md` cột "Bạn phải sửa gì" cho đúng ý mình.
- Nhớ giới hạn để trả lời thẳng: chưa có admin editor, video, APK; âm thanh là tự tổng hợp (không phải thu âm thật); ngưỡng sao 5 và 2 chưa được chỉnh theo dữ liệu người chơi (chỉ có khảo sát 7 bạn: 6/7 thắng hết 5 màn, 3/7 thấy quá dễ, 2/7 từng không hiểu luật sao, 1/7 báo lag; hai bản sửa lag và bảng sao chưa được hỏi lại).
