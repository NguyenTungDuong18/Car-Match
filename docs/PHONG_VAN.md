# Ôn phỏng vấn Car Match

Tài liệu ôn cho buổi bảo vệ. Đề nói: bạn mở bản chơi, giải thích một quyết định thiết kế hoặc kỹ thuật, và người phỏng vấn có thể nhờ sửa nhanh một chi tiết hoặc **thêm một màn ngay tại chỗ**. Vì vậy tài liệu tập trung vào ba việc: tạo màn tại chỗ (mục 2), sửa nhanh (mục 3), trả lời câu hỏi khó (mục 4).

Tài liệu liên quan: [HUONG_DAN_CODE.md](HUONG_DAN_CODE.md) (code nằm ở đâu), [THONG_SO.md](THONG_SO.md) (vì sao chọn từng con số), [LEVEL_STATS.md](LEVEL_STATS.md) (số liệu các màn), [AI_USAGE_LOG.md](AI_USAGE_LOG.md). Mỗi câu trả lời ghi sẵn file/hàm để mở minh hoạ. Chỗ nào tài liệu không ghi được lý do thì câu trả lời nói thẳng là chưa có lý do ghi lại. Đừng bịa thêm khi bị hỏi.

Mục lục:

1. Nói 30 giây về bài
2. Tạo màn ngay tại chỗ: 2.1 bằng công cụ, 2.2 bằng tay sửa JSON, 2.3 nếu giám khảo yêu cầu, 2.4 lỗi thường gặp, 2.5 lời giải các màn có sẵn
3. Sửa nhanh một chi tiết
4. Câu hỏi khó và cách trả lời: (a) thiết kế, (b) khảo sát, (c) kỹ thuật, (d) AI và tài nguyên, (e) tương lai và chỗ yếu
5. Bẫy cần tránh
6. Checklist trước buổi phỏng vấn

## 1. Nói 30 giây về bài

Car Match là game puzzle 3D: chạm một xe, nếu đường theo hướng mũi tới mép bàn trống thì xe chạy ra bãi chờ 7 chỗ; đủ 3 xe cùng màu thì biến mất; bãi đầy thì thua, dọn hết xe thì thắng; rào chắn xanh-trắng mở sau N bộ 3. Có 5 màn tăng dần độ khó, hướng dẫn cầm tay bằng hình ở màn 1 và 3, bảng tiêu chí sao (mỗi sao một tiêu chí), 8 thành tựu, âm thanh và nhạc nền tự tổng hợp có bảng Cài đặt. Bản web chạy được ở link trong README.

Mình cho 7 bạn chơi thử bản build đầu tiên và điền form. Kết quả là chỉ dấu nhỏ (mẫu nhỏ, toàn người quen): 6/7 thắng hết 5 màn, 3/7 thấy quá dễ. Sau đó mình sửa bảng sao, lag, âm thanh, hướng dẫn bằng hình, nhưng chưa gửi lại form để kiểm. Vì đề cho phép nhờ thêm màn tại chỗ, mình có **công cụ tạo màn** trong Unity Editor: chọn cỡ lưới, số màu, rào và độ khó mong muốn, bấm sinh, máy tự chứng minh màn giải được và hiện số liệu, bấm lưu là có màn mới.

Code chia 3 lớp:
- **Core** (`Assets/Scripts/Core`): luật game bằng C# thuần, không biết scene (`GameState`, `LevelLoader`, `LevelValidator`, `LevelSolver`, `LevelGenerator`, `Achievements`).
- **Game** (`Assets/Scripts/Game`): MonoBehaviour chỉ vẽ và diễn hoạt ảnh theo kết quả Core trả về (`GameController` là gốc; `CarView`, `BoardView`, `GameUI`...).
- **Editor** (`Assets/Editor`): công cụ chỉ chạy trong Editor (`SceneBuilder` dựng scene và UI, `LevelStatsExporter` xuất số liệu, `LevelGeneratorWindow` tạo màn, `BuildScript` build WebGL).

Dữ liệu màn là JSON (`Assets/Resources/Levels/level_NN.json`), thêm màn = thêm file, không sửa code. `LevelSolver` (DFS) chứng minh màn giải được và đo độ khó. Test: 66 EditMode + 63 PlayMode (52 test chạy thật trong scene + 11 test chụp ảnh, chỉ chạy khi đặt `CARMATCH_SHOTS_DIR`).

## 2. Tạo màn ngay tại chỗ

Bản web trên GitHub Pages **không có** màn mới cho tới khi build WebGL lại (`HUONG_DAN_CODE.md` mục 8.2). Khi phỏng vấn, chơi màn mới bằng nút **Play** trong Unity Editor. Nói trước với giám khảo điều này.

### 2.1 Bằng công cụ (cách chính, dưới 2 phút)

Dừng Play trước khi bắt đầu. Làm lần lượt:

1. **Mở công cụ.** Menu **Car Match > Tạo màn mới** (chữ "Car Match" có dấu cách, khác menu **CarMatch** của Rebuild và Build WebGL). Cửa sổ "Tạo màn mới" hiện ra, kéo rộng ra nếu bị cắt (có thanh cuộn).
2. **Chọn preset hoặc nhập số.** Ba nút ở trên cùng điền sẵn mọi ô:
   - **Giống màn 3**: lưới 5x6, 4 màu, 0 buýt, 1 rào, 0 tường, thua ngẫu nhiên 10-40 %.
   - **Giống màn 5**: lưới 6x7, 6 màu, 1 buýt, 2 rào, 1 tường, 50-85 %.
   - **Khó hơn màn 5**: lưới 7x7, 6 màu, 2 buýt, 2 rào, 1 tường, 80-95 %.
   Muốn tự nhập: **Tên màn** (hiện ở tiêu đề "Màn N: tên", giữ ngắn), **Rộng**, **Cao**, bấm các nút màu để bật/tắt (màu lấy từ `palette` của `GameConfig.asset`), **Số bộ 3 mỗi màu** (số xe = số màu x số bộ x 3), **Xe buýt** (xe dài 3 ô, còn lại dài 2), **Rào (mở được)**, **Tường (vĩnh viễn)**, thanh trượt **Thua ngẫu nhiên mong muốn** (mặc định 30-70 %).
3. **Bấm "Sinh màn".** Mất khoảng 0,05 giây tới 1,2 giây (đã đo với 3 preset, seed 1). Một thanh tiến trình hiện chớp qua.
4. **Đọc kết quả.** Cửa sổ hiện bản đồ chữ và 5 dòng số liệu. Giải thích từng số để nói với giám khảo:
   - **Giải được: CÓ, N bước.** `LevelSolver.Solve` (DFS) đã tìm được một lời giải thật. N luôn bằng số xe, vì mỗi nước thoát đúng 1 xe. Đây là bằng chứng màn không bị kẹt. Nếu hiện KHÔNG thì đừng lưu.
   - **MinPeakBank.** Số xe nhiều nhất phải cùng nằm trong bãi, trên đường thắng tốt nhất. Bãi có 7 chỗ nên chỗ dư = 7 trừ số này. Số nhỏ = người chơi giỏi còn rộng chỗ.
   - **Thua ngẫu nhiên.** Cho máy chạm bừa 200 ván (mỗi lượt chọn ngẫu nhiên một xe ra được), đây là tỉ lệ ván thua. Đây là thước đo độ khó chính của mình. Số này lệch vài điểm so với bảng ở README (README đo 1000 ván; cửa sổ đo 200 ván, ví dụ màn 5 hiện khoảng 75 % thay vì 79 %).
   - **Chơi tham lam (xe id nhỏ nhất).** Luôn chạm xe ra được có id nhỏ nhất. THUA nghĩa là màn đòi hỏi suy nghĩ thật; THẮNG nghĩa là cách chơi ngây thơ cũng qua.
   - **Số lần thử.** Bộ sinh đã thử bao nhiêu bố cục (tối đa 400) mới ra màn này.
   - Khung vàng "Note" (nếu có): không tìm được màn trong khoảng độ khó bạn chọn, nên máy lấy màn giải được gần khoảng nhất.
5. **Đọc bản đồ chữ.** Hàng trên cùng là `y` lớn nhất. Mỗi ô 2 ký tự: chữ màu rồi mũi tên ở **đầu** xe (`^ v < >`). Chữ màu: B=Blue, G=Green, Y=Yellow, R=Red, O=Orange, P=Purple, K=Pink, N=Brown, C=Cyan, W=White. Số trên ô = rào mở sau N bộ 3. `#` = tường vĩnh viễn. `.` = ô trống. Ví dụ minh hoạ định dạng (không phải màn thật):

   ```
   R^ .  B< B  1
   R  .  G  G> #
   ```
   Xe đỏ nằm dọc đầu hướng lên, xe xanh dương nằm ngang đầu hướng trái, xe xanh lá nằm ngang đầu hướng phải, rào mở sau 1 bộ, một tường.
6. **Chưa ưng thì đổi seed.** Nút **Seed mới** (hoặc gõ số vào ô Seed) rồi **Sinh màn** lại. Cùng seed + cùng thông số thì luôn ra cùng màn, nên có thể quay lại seed cũ.
7. **Bấm "Lưu thành level_NN.json".** NN là số lớn nhất hiện có cộng 1 (hiện có `level_01..05` nên ra `level_06.json`). Công cụ ghi file vào `Assets/Resources/Levels`, tự Refresh, hiện hộp thoại "Đã lưu". Nút này xám khi chưa sinh được màn. Màn sinh ra không có hướng dẫn (`isTutorial: false`) và dùng ngưỡng sao chung của `GameConfig`.
8. **Bấm "Mở khoá mọi màn (để chơi thử)".** Màn mới là màn cuối nên mặc định bị khoá tới khi thắng màn 5. Nút này đặt `PlayerPrefs` `carmatch.unlocked` = 99 (code tự kẹp theo số màn).
9. **Bấm Play** (scene `Assets/Scenes/Main.unity`). Sảnh có thẻ màn 6. Bấm thẻ 6, hoặc bấm **Chơi** (nút Chơi vào màn cao nhất đã mở, giờ là màn cuối). Chơi màn mới.
10. **Muốn bỏ màn thử.** Dừng Play, trong cửa sổ Project xoá `Assets/Resources/Levels/level_06.json` và `level_06.json.meta`, rồi **Edit > Clear All PlayerPrefs**. Muốn giữ thì để nguyên.

Nút **"Nạp màn có sẵn để xem số liệu"** mở hộp chọn file, nạp `level_NN.json` bất kỳ và hiện đúng 5 số liệu ở trên. Dùng khi giám khảo hỏi "màn 5 của bạn khó cỡ nào" hoặc để so với màn vừa sinh.

Đã thử: ngày 18/12 bạn đã chạy đủ quy trình này trong Editor (sinh, lưu `level_06.json`, mở khoá, Play chơi màn 6) rồi xoá màn thử. Nếu hôm phỏng vấn nút nào lỗi thì dùng cách 2.2.

### 2.2 Bằng tay sửa JSON (dự phòng khi công cụ có sự cố)

Làm trong Unity Editor, dừng Play trước khi tạo file. Tóm tắt luật toạ độ:
- Ô `(x, y)` là ô **ĐUÔI** của xe. `(0,0)` là góc dưới-trái, `x` tăng sang phải, `y` tăng lên trên.
- Xe dài `length` ô (mặc định 2; 3 là xe buýt) kéo dài từ đuôi theo `dir` (`Up|Down|Left|Right`, hướng MŨI).
- Xe ra được khi mọi ô từ trước mũi tới mép lưới theo `dir` đều trống (không xe, không rào đóng).
- Mỗi màu có số xe chia hết cho 3; xe không chồng ô; id xe = vị trí trong mảng `cars` (từ 0).
- Rào: `"obstacles": [ { "x": 2, "y": 2, "opensAfter": 1 } ]`; `opensAfter` từ 0 (vĩnh viễn) tới tổng số bộ 3.

Cách làm: copy `level_05.json` thành `Assets/Resources/Levels/level_06.json` rồi sửa, hoặc dán mẫu nhỏ dưới đây (đã tự mô phỏng bằng tay):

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

Lời giải: **1, 0, 3, 5, 2, 4**. Xe 1 (nhìn xuống) ra trước vì đã hết lưới; xe 0 ra sau (trước đó xe 1 chặn ô (3,0)); xe 3, 5 ra; xe 2 ra thì đủ 3 xanh lá, xoá; xe 4 ra, đủ 3 vàng, thắng. Bãi đông nhất 5 xe. Chạm 0 hoặc 2 sớm thì bị chặn (giật lùi, không mất gì).

Bản có rào để demo: thêm sau mảng `cars` (nhớ dấu phẩy sau `]`) `"obstacles": [ { "x": 2, "y": 2, "opensAfter": 1 } ]`. Rào chặn xe 2; lời giải: **1, 0, 3, 4, 5, 2**. Đổi `opensAfter` thành 0 thì xe 2 kẹt mãi, test `AllLevels_AreValid_AndSolvable` báo "Màn 6 không giải được".

Kiểm và chơi:
- **Kiểm hợp lệ và giải được:** Window > General > Test Runner > **EditMode** > chạy `AllLevels_AreValid_AndSolvable`. Hoặc bấm Play: màn lỗi hiện `[LevelLoader] level_06: ...` ở Console và sảnh không có thẻ 6. Muốn xem số liệu: dùng nút "Nạp màn có sẵn" của công cụ (mục 2.1).
- **Chơi:** màn 6 bị khoá. Mở khoá bằng công cụ (nút "Mở khoá mọi màn") hoặc mẹo tạm: đặt tên file `level_00.json`; nó thành màn đầu, luôn mở, bấm Chơi là vào ngay (cần Clear PlayerPrefs trước). Thử xong đổi tên lại. Khi `level_00` còn đó, test đọc màn theo chỉ số có thể lệch, nên đừng chạy test lúc đó.

Ghi chú về màn cuối: `GameController` truyền `isFinalLevel = CurrentIndex == Levels.Count - 1` cho `Achievements.OnWin`, nên có `level_06` thì thành tựu "Phá đảo" chuyển sang màn 6 và sảnh chỉ hiện "Đã phá đảo tất cả!" sau khi thắng màn 6. Test `Levels2To5_RandomLossRate_RisesWithLevel` chỉ xét màn có `id` 2 tới 5 nên không đổi.

Đã thử thật (17/12/2026, trên bản sao project, khi bộ test còn 57 EditMode và 40 PlayMode): thêm `level_06.json` mẫu ở trên rồi chạy toàn bộ test thì không test nào hỏng. Sau đó, với bộ 66 EditMode + 63 PlayMode, AI đã dùng bộ sinh tạo một màn "Khó hơn màn 5" (seed 7: thua ngẫu nhiên 81,5 %, `MinPeakBank` 5, chơi tham lam thua, lời giải 18 bước), lưu thành `level_06.json` trên bản sao project và chạy lại toàn bộ test: EditMode 66/66, PlayMode 52/52 pass (11 test ảnh bị bỏ qua). Chưa thử riêng mẫu JSON tay ở trên với bộ 66 + 63.

### 2.3 Nếu giám khảo yêu cầu...

Các tổ hợp dưới đây dựa trên cách bộ sinh làm việc và trên màn có thật làm mốc. Chỉ 3 preset đã được đo. Hãy thử trước các tổ hợp bạn định dùng (mục 6). Nếu hiện Note hoặc lỗi thì quay về preset gần nhất.

| Giám khảo nói | Đổi thông số | Mốc / ghi chú |
|---|---|---|
| "Làm màn dễ hơn" | Bấm **Giống màn 3**, kéo khoảng thua về **0-15 %**; hoặc 5x5, 3 màu, 1 buýt, 0 rào, 0 tường | Giống màn 2 thật (5x5, 3 màu, 1 buýt, 0 rào, thua 0 %). Ít màu và không rào thì bãi hiếm khi đầy |
| "Màn có nhiều rào hơn" | Lưới 6x7, 4 màu, 0 buýt, **rào 4, tường 1**, khoảng 30-70 % | Cần đủ chỗ: ô xe + buýt + rào + tường không quá số ô lưới (4 màu = 12 xe = 24 ô, cộng 5 = 29 trên 42 ô). Rào tự đặt vào ô trống, `opensAfter` 1 hoặc 2 |
| "Màn chỉ có 2 màu" | Tắt các màu khác, chỉ bật 2; **Số bộ 3 mỗi màu = 2**; lưới 5x6; 0 rào; khoảng 0-30 % | Giống màn 1 thật (2 màu, thua 0 %). Với 2 màu bãi gần như không đầy, nên đừng đặt khoảng cao, sẽ ra Note |
| "Màn khó nhất có thể" | Bấm **Khó hơn màn 5**, kéo cận dưới lên **90**, bấm **Seed mới** vài lần | Đã đo seed 1: thua ngẫu nhiên khoảng 93 %, chơi tham lam thua. Số này đo bằng máy chạm bừa, người thật vẫn có thể thắng dễ (mục 4b). Nếu hiện Note, tăng lưới hoặc hạ cận dưới |
| "Màn to hơn" | Tăng **Rộng/Cao** (ví dụ 7x8) và tăng **Số bộ 3 mỗi màu** | Lưới càng to, bộ giải càng tốn thời gian. Có thể đợi vài giây |
| "Thêm một màu mới" | Thêm màu vào `palette` (mục 3), đóng và mở lại cửa sổ công cụ, bật màu mới | Công cụ đọc `palette` lúc mở cửa sổ |
| "Cho xem lời giải" | Lời giải nằm trong kết quả: bản đồ chữ + số bước | Dòng log `[LevelGenerator] seed ...` ở Console ghi số bước, tỉ lệ thua, `MinPeakBank`. Danh sách id xe của lời giải thì xem bằng `LevelStatsExporter` (mục 8.5 `HUONG_DAN_CODE.md`; lệnh này ghi đè `docs/LEVEL_STATS.md` và `level_stats.csv`, xong nhớ `git checkout` hai file đó) |

### 2.4 Lỗi thường gặp

| Hiện tượng | Nguyên nhân | Cách xử lý |
|---|---|---|
| Không thấy menu **Car Match > Tạo màn mới** | Console đang có lỗi biên dịch, hoặc nhầm với menu **CarMatch** | Sửa lỗi biên dịch; menu đúng có dấu cách |
| Khung đỏ "Không sinh được màn giải được sau N lần thử. Thử lưới to hơn hoặc ít xe/rào/tường hơn." | Bố cục quá chật hoặc quá khó giải trong 400 lượt | Tăng Rộng/Cao, giảm rào/tường/buýt, hoặc **Seed mới** |
| Khung đỏ "Cần X ô (xe + rào + tường) nhưng lưới ... chỉ có ... ô" | Quá nhiều thứ so với lưới | Làm lưới to hơn hoặc bớt xe/rào/tường |
| "Chọn ít nhất 1 màu", "Màu bị trùng", "Xe buýt nhiều hơn tổng số xe", "Số bộ mỗi màu phải >= 1" | Thông số sai | Sửa ô tương ứng |
| Khung vàng Note: "Không có ứng viên nào thua ngẫu nhiên trong a-b% sau N lần; lấy ứng viên giải được gần nhất" | Khoảng độ khó quá hẹp hoặc không đạt được với cấu hình này | Vẫn lưu được (màn vẫn giải được). Muốn đúng khoảng thì **Seed mới**, nới khoảng, hoặc đổi cấu hình |
| Nút "Lưu" xám | Chưa sinh màn nào, hoặc lần sinh vừa rồi bị lỗi | Bấm **Sinh màn** cho tới khi có bản đồ |
| Lưu xong mà Play không có thẻ màn 6 | Đang ở chế độ Play lúc lưu, hoặc Unity chưa Refresh; hoặc file lỗi | Dừng Play, bấm Play lại; xem Console có `[LevelLoader] level_06: ...` không |
| Thẻ màn 6 xám có ổ khoá | Chưa mở khoá | Dừng Play, bấm **Mở khoá mọi màn**, Play lại. Nếu chưa được: Edit > Clear All PlayerPrefs rồi mở khoá lại |
| Bấm **Chơi** vào màn khác | **Chơi** vào màn cao nhất đã mở; chưa mở khoá | Mở khoá rồi Play lại, hoặc bấm thẳng thẻ màn 6 |
| Hiện "Bãi chờ đầy!" ngay màn mới | Màn khó, chạm sai thứ tự | Đúng luật. Chơi theo lời giải ở `LEVEL_STATS.md` sau khi xuất số liệu |

Thông báo của `LevelValidator.Validate` khi sửa JSON tay (hiện ở Console dạng `[LevelLoader] level_06: ...`):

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
| `starMaxBank/starMaxBlocked phải >= -1` | ngưỡng sao riêng nhỏ hơn -1 | bỏ key (dùng `GameConfig`) hoặc đặt 0 trở lên |
| `tutorialSteps[i]: ...` | bước hướng dẫn sai | đặt `"isTutorial": false`, `"tutorialSteps": []` nếu không cần |
| lỗi cú pháp JSON | thiếu dấu phẩy/ngoặc | kiểm dấu phẩy giữa các object |

Hai lỗi validator không bắt: (1) màu không có trong `palette` (xe hiện màu hồng tím và có cảnh báo), (2) màn hợp lệ nhưng không giải được (xe kẹt, rào vĩnh viễn): chỉ test `AllLevels_AreValid_AndSolvable` báo. Màn do công cụ sinh thì không dính hai lỗi này (bộ sinh dùng màu có trong `palette` và đã giải được).

### 2.5 Lời giải các màn có sẵn

Lấy từ `LEVEL_STATS.md` (xuất 2026-12-18; số = id xe = thứ tự trong `cars`). Đây là lời giải DFS tìm được, không phải cách chơi gọn nhất: màn 3 và 5 có đỉnh bãi 7, nên nếu chạm khác đi bạn có thể gần thua.

- Màn 1: `0-1-2-4-5-3`. Nhưng có hướng dẫn khoá xe nên đi theo thứ tự 0, 3 (bị chặn, đúng chỉ dẫn), 1, 2, đóng bảng "Chơi!", rồi 4, 5, 3.
- Màn 2: `0-6-2-5-4-3-8-7-1`.
- Màn 3: chạm xe 0 trước (bị rào chặn, đúng chỉ dẫn), đóng bảng, rồi `2-8-4-5-9-6-10-3-11-0-1-7`.
- Màn 4: `1-6-3-7-8-11-2-9-13-4-10-14-5-0-12`.
- Màn 5: `4-0-6-14-8-5-11-12-9-16-17-15-2-3-1-7-13-10`.

## 3. Sửa nhanh một chi tiết

`GameConfig.asset` ở `Assets/Settings/`. Sửa xong chỉ cần bấm Play lại. Field chưa có trong file `.asset` thì lấy mặc định ở `GameConfig.cs`; chỉnh trong Inspector rồi lưu là có (ví dụ `comboTapWindow`). Cột cuối: **Play** = bấm Play lại là thấy; **Rebuild** = chạy menu **CarMatch > Rebuild Main Scene** (ghi đè `Main.unity`); **Biên dịch** = đợi Unity biên dịch xong rồi Play.

| # | Giám khảo nói | Sửa ở | Field / giá trị ví dụ | Sau đó |
|---|---|---|---|---|
| 1 | "Bãi chỉ 6 chỗ thôi" | `Assets/Resources/Levels/level_0N.json` | `"bankSize": 6` (hình bãi và đồng hồ chấm tự theo số này). Màn 1 còn chữ "Đầy 7 ô là thua" ở bước `panel` `bankFull` | Play. Một số test giả định 7, đừng chạy test lúc đó |
| 2 | "Cho xe chạy nhanh hơn" | `GameConfig.asset` | `roadSpeed` 18 sang 28; `cornerSpeed` 10 sang 14 | Play |
| 3 | "Đổi màu xe đỏ" | `GameConfig.asset` > `palette` | phần tử `Red`, đổi `r, g, b` (ví dụ `0.93, 0.2, 0.22` sang cam) | Play |
| 4 | "Thêm một màu mới" | `GameConfig.asset` > `palette` | thêm phần tử `name: Teal` + `color: {r: 0.1, g: 0.7, b: 0.7, a: 1}`; dùng `"color": "Teal"` trong JSON | Play (đóng mở lại cửa sổ Tạo màn mới để thấy nút màu) |
| 5 | "Dễ/khó hơn về sao" | `GameConfig.asset` mục "Khen thưởng" | `starMaxBank` 5 sang 4, `starMaxBlocked` 2 sang 1. Riêng một màn: thêm `"starMaxBank": 3, "starMaxBlocked": 0` vào JSON màn. Bảng sao tự đổi | Play |
| 6 | "Đổi chữ hướng dẫn" | `level_01.json` / `level_03.json` | `tutorialSteps[0].text` sang "Chạm xe đỏ nào!" (giữ <= 6 từ), `praise` | Play |
| 7 | "Tắt nhạc nền mặc định" | `Assets/Scripts/Game/AudioManager.cs` | `DefaultMusic = 0.35f` sang `0f` | Biên dịch, rồi Edit > Clear All PlayerPrefs (máy đã chỉnh âm lượng thì dùng giá trị đã lưu) |
| 8 | "Đổi kích thước bàn" | JSON màn | `width`, `height`; mọi xe/rào phải còn nằm trong lưới. Camera tự khớp | Play; sai thì Console báo validator |
| 9 | "Rào mở sớm/muộn hơn" | JSON màn | `obstacles[i].opensAfter` 2 sang 1 (0 = tường vĩnh viễn) | Play; chạy test `AllLevels_AreValid_AndSolvable` để chắc màn vẫn giải được |
| 10 | "Biến xe thường thành xe buýt" | JSON màn | `"length": 2` sang `3` (cần đủ ô trống) | Play; kiểm giải được bằng nút "Nạp màn có sẵn" của công cụ |
| 11 | "Đổi góc nhìn camera" | `GameConfig.asset` | `cameraPitch` 55 sang 40; `cameraFov` (32) | Play |
| 12 | "Đổi chữ nút, chữ Hoàn thành" | `Assets/Scripts/Game/UiText.cs` | `WinTitle`, `Retry`, `Play`, `Praises` | Biên dịch; nếu chữ cũ còn hiện thì chạy Rebuild |
| 13 | "Đổi màu nút Chơi" | `Assets/Scripts/Game/UiTheme.cs` | `Green` (`0x4CC35A`) | Biên dịch + **Rebuild** (màu nút ghi vào scene) |
| 14 | "Ghép combo dễ hơn" | `GameConfig.asset` (hoặc `GameConfig.cs`) | `comboTapWindow` 3 sang 5 | Play |
| 15 | "Bảng thắng hiện chậm/nhanh" | `GameConfig.asset` | `resultDelay` 0.3 sang 1.0 | Play |
| 16 | "Đổi ghép 3 thành ghép 4" | `GameState.MatchCount` (hằng) | Không nên làm tại chỗ: mọi màu trong 5 màn hiện có là bội của 3 nên validator sẽ bỏ hết màn, chữ hướng dẫn cũng ghi "3" | Chỉ giải thích: luật nằm đúng một chỗ, nhưng dữ liệu màn phải làm lại |

Sau demo trả lại giá trị cũ (`git diff`, hoặc `git checkout -- <file>`). Danh sách đầy đủ: mục 7 của [HUONG_DAN_CODE.md](HUONG_DAN_CODE.md); lý do từng giá trị: [THONG_SO.md](THONG_SO.md).

## 4. Câu hỏi khó và cách trả lời

### (a) Thiết kế

**1. Vì sao bạn chọn game này?**
Chơi thử cả 3 game trong đề, mình thấy cơ chế khá giống nhau: đều là chạm để đưa từng vật ra khỏi bàn, cái khó là thứ tự. Mình đã chơi Car Match thật trên App Store nên biết nó vui ở đâu (gom 3 xe cho biến mất) và căng ở đâu (bãi sắp đầy). Biết như vậy mình so được bản dựng lại có "đúng cảm giác" chưa. Thêm một điểm kỹ thuật: luật không có ngẫu nhiên nên mình viết được bộ giải tự động. (README mục 1.)

**2. Vì sao bãi chờ 7 chỗ?**
Số 7 nằm trong các điều mình chốt khi chốt luật (dòng 1 nhật ký AI). Ý ở README: bãi chỉ có 7 chỗ nên thứ tự chạm quyết định thắng thua. Tài liệu KHÔNG ghi thí nghiệm so sánh 6 hay 8 chỗ, nên đừng nói đã thử. Số liệu để biện hộ: `MinPeakBank` của 5 màn là 3, 4, 4, 4, 4, tức người chơi hoàn hảo còn dư 3-4 chỗ (`LEVEL_STATS.md` cột "Chỗ dư"): đủ thở nhưng không rộng rãi; chạm ngẫu nhiên thì màn 5 thua 79 %. Số 7 không bị đóng cứng: `bankSize` là field JSON từng màn, hình bãi và đồng hồ chấm tự vẽ theo số đó. Chỉ chữ/hình hướng dẫn ("Đầy 7 ô là thua", hình `bankFull`) và một số test giả định 7. Chi tiết: [THONG_SO.md](THONG_SO.md).

**3. Vì sao chạm xe bị chặn không bị phạt?**
Đây là quyết định mình chốt khi chốt luật (dòng 1 nhật ký AI: "không phạt khi chạm xe bị chặn"). Lý do không được ghi thành văn bản riêng, nên hãy nói theo ý mình; gợi ý: người mới cần thử và nhìn xe giật lùi để hiểu "bị chặn" là gì, phạt ngay sẽ làm họ sợ chạm. Đúng với code: chạm xe bị chặn không đổi trạng thái (`GameState.TryTap` trả `TapOutcome.Blocked`), nên luật không có "lượt" để tốn và solver không phải xét nước vô hiệu. Không phạt trong màn nhưng có ảnh hưởng tới sao: sao 3 yêu cầu va chạm `<= starMaxBlocked` (2) lần. Lần chạm bị chặn do hướng dẫn bắt làm không tính (`GameController.TapCar`). Mặt trái mình nhận: người chơi dò đường miễn phí nên game dễ hơn số đo (câu 12).

**4. Vì sao có bảng tiêu chí sao, và vì sao mỗi sao một tiêu chí?**
Người chơi phản ánh không biết cần làm gì để được 3 sao. Mình chọn mỗi sao một tiêu chí cho dễ hiểu (sao 1 thắng màn, sao 2 bãi chờ đông nhất <= 5 xe, sao 3 va chạm <= 2 lần) và hiện bảng nhỏ ở góc trên phải, cập nhật trực tiếp (x/N, dòng trượt thì mờ đi và hiện dấu X). Công thức cũ gộp 2 điều kiện vào sao 3 nên khó đoán. Code: `StarPanel.cs`, `RunStats.Stars`; ngưỡng ở `GameConfig`, mỗi màn ghi đè được bằng `starMaxBank`/`starMaxBlocked` trong JSON.

**5. Vì sao ngưỡng sao là 5 xe và 2 lần va chạm?**
Phần chắc chắn: số sao = 1 + số tiêu chí đạt. Ràng buộc kiểm được bằng số: 3 sao phải khả thi ở mọi màn, tức `MinPeakBank <= starMaxBank` (`LEVEL_STATS.md`, cột "3 sao khả thi" đều "có"); `MinPeakBank` là 3, 4, 4, 4, 4 nên 5 chừa đúng 1 chỗ dư so với đường tối ưu. Tiêu chí va chạm không ảnh hưởng tính khả thi vì chơi không va chạm lần nào luôn đạt. Phần chưa chắc: hai con số 5 và 2 không được ghi là quyết định riêng của mình và chưa được hiệu chỉnh bằng dữ liệu người chơi (khảo sát không đo số sao; 3/7 thấy quá dễ nên ngưỡng nhiều khả năng đang dễ). Hãy nói thẳng đó là giá trị khởi điểm hợp lý và đổi được ở một chỗ (mục 3, dòng 5).

**6. Sao có phân biệt được màn 2 với màn 5 không?**
Sao đo hành vi người chơi trong một màn, không đo độ khó của màn. Cả 5 màn đều cho phép 3 sao vì `MinPeakBank <= 5`, nên "3 sao khả thi" ở mọi màn là đúng. Còn độ khó giữa các màn là do lưới, số xe, số màu, rào, mật độ (câu 8), đo bằng tỉ lệ thua ngẫu nhiên. Suy luận (chưa đo): để được 3 sao ở màn 5 người chơi phải tìm đúng thứ tự mà ít chạm sai hơn ở màn 2, vì chạm bừa màn 5 thua 79 % còn màn 2 thua 0 %. Mình chưa có dữ liệu số sao của người chơi thật.

**7. Vì sao màn 2, 4, 5 không có hướng dẫn riêng?**
Đó là quyết định của mình: các màn đó không có luật mới. Xe buýt (màn 2, 4, 5) chỉ là xe dài 3 ô theo đúng luật chạm xe đã học; tường vĩnh viễn (màn 4, 5) là rào ghi số 0, và cách đọc số rào đã học ở màn 3. Hướng dẫn chỉ ở màn 1 (luật cơ bản, ghép 3, bãi, các nút) và màn 3 (rào chắn), mỗi chỗ có luật mới. Màn do công cụ tạo ra cũng không có hướng dẫn vì lý do này.

**8. Bạn tăng độ khó bằng gì? (số liệu thật)**
Lưới 4x5 lên 6x7, xe 6 lên 18, màu 2 lên 6, rào 0 lên 3 (1 vĩnh viễn), xe buýt dài 3 ô, mật độ 60 % lên 88 %. Đo được: thua khi chạm ngẫu nhiên 0, 0, 19,9, 47,5, 79 % (màn 1 đến 5), và ở màn 5 cách chơi "luôn chạm xe id nhỏ nhất" cũng thua. Test `Levels2To5_RandomLossRate_RisesWithLevel` bắt buộc tỉ lệ tăng dần. Mở `LEVEL_STATS.md` bảng "Tổng quan". Từng bước tăng và lý do: `THONG_SO.md` mục 2.

**9. Sao không dùng "số bước tối thiểu" làm thước đo độ khó?**
Trong luật này mỗi nước thoát đúng 1 xe và chạm xe bị chặn không đổi trạng thái, nên mọi lời giải có đúng số nước bằng số xe; thước đo đó vô nghĩa. Dùng `LevelSolver.MinPeakBank` (số xe ít nhất phải cùng có trong bãi trên mọi lời giải; 3, 4, 4, 4, 4) cho biết bãi còn dư bao nhiêu chỗ, không phải thước đo độ khó chính. Thước đo chính là tỉ lệ thua khi chạm ngẫu nhiên.

**10. Vì sao xe đậu ở CUỐI bãi chờ?**
Bản đầu chèn xe mới ngay sau xe cùng màu cuối cùng, nên bãi `[đỏ, xanh]` thêm xe đỏ thành `[đỏ, đỏ, xanh]` và xe xanh bị dịch chỗ. Mình báo lỗi này khi chơi thử. Đã sửa: `GameState.TryTap` luôn `_bank.Add(car)` ở cuối nên không xe nào bị dịch. Match vẫn tính theo số lượng màu nên solver không ảnh hưởng. Test: `Bank_AlwaysAppendsAtEnd` (EditMode), `Bank_NewCarParksAtEnd_OtherCarKeepsTarget` (PlayMode).

**11. Vì sao xe chạy đường vòng thay vì bay thẳng?**
Phản hồi khi chơi thử: xe bay thẳng vào bãi trông không thật. Logic vẫn cập nhật ngay lúc chạm, hoạt ảnh chạy sau: `CarView.StartExit` dựng lộ trình mặt đất (`BuildFixedRoute` + `BuildPieces`: đoạn thẳng và cung bo cua) ra làn đường vòng rồi lái vào ô bãi. Chạm nhanh nhiều xe vẫn đúng vì mỗi xe có `BankTarget` tính lại theo thứ tự bãi mới nhất. Test: `ExitCar_DrivesOnGround_NoTeleport`, `QuickTapManyCars_EndOnDistinctSlots`.

### (b) Khảo sát

**12. Game có dễ quá không?**
Có phần dễ, mình nhận. Bằng chứng: 3/7 chấm "quá dễ", 0/7 thấy "tăng quá nhanh", 5/7 chưa thua lần nào, và 6/7 thắng hết. Máy đo màn 5 thua 79 % khi chạm ngẫu nhiên nhưng người thật thắng dễ. Mình **suy luận** (chưa đo) là người thật không chạm ngẫu nhiên và chạm xe bị chặn không bị phạt nên họ dò đường miễn phí. Mình không có số lần chạm bị chặn hay thời gian mỗi màn của họ để kiểm. Việc mình làm sau đó: bộ sinh màn cho nhắm mức thua 80-95 % để làm màn khó hơn nhanh, và dự định thêm thước đo gần với người thật hơn (README mục 4, việc 2). Nhưng con số 80-95 % vẫn là máy chạm bừa, chưa chứng minh người thật thấy khó.

**13. Khảo sát 7 người thì có ý nghĩa gì?**
Rất ít về thống kê: mẫu nhỏ, toàn người quen, không chọn ngẫu nhiên (5 máy tính, 2 điện thoại). Mình dùng nó như chỉ dấu để quyết định sửa gì, không suy ra tỉ lệ cho mọi người chơi. Chỉ dấu có ích: 7/7 tải được, 6/7 dưới 10 giây; 5/7 hiểu luật ngay, 2/7 hiểu sau vài lần thử; độ mượt trung bình 4,3/5 (1 người chấm 1 vì lag); 2 góp ý không hiểu cách tính sao; muốn thêm: thêm màn 5/7, âm thanh 3/7, gợi ý 2, xếp hạng 2, bản cài 2, hoàn tác 1.

**14. Sau phản hồi bạn đã sửa gì?**
Bảng tiêu chí sao hiện trực tiếp (vì 2 góp ý không hiểu cách tính sao); sửa lag (test `Soak_RepeatedPlay_NoResourceGrowth` bắt được rò mesh 92 lên 332, sau sửa 10 giữ 10) và vài biện pháp nhẹ cho điện thoại; thêm âm thanh, nhạc nền và bảng Cài đặt (3/7 muốn âm thanh); hướng dẫn màn 1 làm lại bằng hình minh hoạ. Mình cũng thêm công cụ tạo màn để làm thêm màn nhanh (5/7 muốn thêm màn).

**15. Vì sao bạn không gửi lại form sau khi sửa?**
Vì thiếu thời gian, mình nói thật như vậy. Hệ quả mình ghi trong README: các bản sửa (bảng sao, lag, hướng dẫn bằng hình, âm thanh) **chưa được nhóm người chơi kiểm lại**, và chưa đo FPS trên điện thoại thật. Nếu có thêm thời gian, việc 3 trong README mục 4 là gửi lại form, kèm hỏi số lần thua và thời gian mỗi màn. Đừng nói người chơi đã thử bản sửa.

**16. Có người không hiểu luật ghép 3, hướng dẫn có vấn đề không?**
Khảo sát cho kết quả 5/7 hiểu ngay và 2/7 hiểu sau vài lần thử (không ai chọn "chưa rõ"), trên bản build đầu tiên. Sau đó mình làm lại hướng dẫn màn 1 bằng hình minh hoạ (4 bước thao tác khoá từng xe, rồi bảng lớn lật trang gồm "Đầy 7 ô là thua", "Các nút trên thanh", "Dọn hết xe để thắng!"). Mình chưa cho ai kiểm lại bản mới, nên không khẳng định nó hết vấn đề.

### (c) Kỹ thuật

**17. Vì sao tách Core khỏi MonoBehaviour?**
Để luật game test được không cần scene (EditMode, khoảng 14 giây cho cả bộ) và để solver chạy trên `GameState.Clone()` hàng trăm nghìn lần mà không đụng Unity. View chỉ đọc `TapResult` rồi diễn hoạt ảnh nên đổi hình ảnh không làm hỏng luật. Mở `Core/GameState.cs` (`TryTap`) và `Core/CarMatch.Core.asmdef` (không tham chiếu assembly nào).

**18. Vì sao JSON mà không phải ScriptableObject?**
Đề yêu cầu thêm màn không sửa code; JSON là text thuần: tạo bằng Notepad hoặc bằng bộ sinh, so sánh được trong git, `Resources.LoadAll<TextAsset>("Levels")` nạp cả thư mục nên không cần đăng ký ở đâu. ScriptableObject phải tạo trong Editor và khó đọc diff. Nhược điểm: `JsonUtility` thiếu key thì ra 0/false (vd thiếu `highlightCar` thành xe 0), nên có `LevelData.Normalize()` đặt mặc định và `LevelValidator` bắt lỗi. Mở `Core/LevelData.cs`, `Core/LevelLoader.cs`.

**19. `LevelValidator` làm gì? Màn lỗi xử lý ra sao?**
`LevelValidator.Validate(level)` trả danh sách lỗi (rỗng = hợp lệ): lưới > 0, `bankSize` > 0, `dir`/`length`/`color` hợp lệ, ô xe trong lưới và không chồng nhau, rào không ra ngoài/không trùng xe, `opensAfter` từ 0 tới số bộ 3, mỗi màu có số xe chia hết cho 3, các field hướng dẫn. `LevelLoader.LoadAllFromResources` gặp màn lỗi (hoặc JSON hỏng) thì `Debug.LogError("[LevelLoader] level_NN: ...")` và bỏ qua màn đó, game vẫn chạy với các màn còn lại. Validator không kiểm "giải được": việc đó của solver và test.

**20. Solver hoạt động thế nào? Độ phức tạp? `maxNodes`?**
`LevelSolver.Solve` là DFS: mỗi nút thử mọi xe `CanExit`, mỗi nước chạy trên `GameState.Clone()`. Hai mẹo: nhớ trạng thái đã thất bại (khoá = tập xe còn trên bàn + thứ tự màu trong bãi + số bộ đã xoá, hàm `Key`) và bỏ nhánh bãi đầy; ưu tiên nước ăn match trước. Trường hợp xấu nhất là mũ theo số xe, nhưng nhờ nhớ trạng thái và cắt nhánh thì cả 5 màn (tới 18 xe) nằm trong ngân sách `maxNodes`. `maxNodes` (200000 cho `Solve`, 500000 cho `MinPeakBank`) là cầu chì: quá giới hạn thì trả `null` / `-1`, tức "không chứng minh được", an toàn hơn là treo Editor. Giới hạn: màn quá lớn (vài chục xe) có thể chạm `maxNodes`.

**21. Bộ sinh màn hoạt động thế nào? Sao chắc màn giải được?**
Mở `Core/LevelGenerator.cs` (`Generate`). Mỗi lượt thử: đặt xe ngẫu nhiên (xe buýt đặt trước cho dễ nhét), đặt rào và tường vào ô trống; lọc bằng `LevelValidator`; giải "lỏng" với bãi vô hạn để loại sớm màn chắc chắn kẹt; đo tỉ lệ thua ngẫu nhiên bằng 200 ván; chỉ khi ứng viên gần khoảng độ khó hơn ứng viên tốt nhất đang giữ mới gọi `LevelSolver.Solve`. Ứng viên giải được và có tỉ lệ thua nằm trong khoảng thì được chọn. Hết 400 lượt mà chưa có thì lấy ứng viên giải được gần nhất và ghi `Note`. "Chắc chắn giải được" là vì lời giải do `LevelSolver` chạy trên đúng luật `GameState` tìm ra, không phải ước lượng. Cùng seed thì ra cùng màn. Có 7 test `LevelGeneratorTests` (3 preset ra màn hợp lệ và giải được, cùng seed cùng JSON, JSON đọc lại được, thông số bất khả thi báo lỗi nhanh, bản đồ chữ đúng số hàng). Giới hạn: chỉ đo độ khó bằng chạm ngẫu nhiên; chạy trong Unity Editor, chưa có trong game web. Thông số: `THONG_SO.md` mục 2 "Bộ sinh màn".

**22. Rào chắn `opensAfter` hoạt động thế nào?**
`ObstacleData { x, y, opensAfter }`. Rào là một ô đóng như xe: `FindBlock` coi rào đang đóng là vật chặn. Mỗi lần xoá một bộ 3, `ClearedSets++`, rào nào có `ClearedSets >= opensAfter` thì bị gỡ và ghi vào `TapResult.OpenedBarriers` (view đọc để diễn hoạt ảnh mở). `opensAfter: 0` = tường vĩnh viễn. Rào là một phần trạng thái nên `Clone()` và solver tự hiểu rào. Validator chặn `opensAfter` lớn hơn tổng số bộ.

**23. Hướng dẫn chạy bằng dữ liệu thế nào?**
Mục `tutorialSteps` trong JSON (màn 1 và 3): mỗi bước có `text`, `hint` (hình minh hoạ), `highlightCar`, `pointAt`, `lockToHighlight`, `advanceOn` (`tap|exit|blocked|match|barrier|none`), `praise`; bước `"panel": true` gộp thành bảng lớn lật trang. `TutorialRunner` là máy trạng thái nhận `TapResult` và qua bước khi đúng `advanceOn`; `GameController.UpdateGuide` đặt ngón tay theo `pointAt`. Màn 1 có 7 bước; màn 3 có 6 bước (rào; ngón tay chỉ lần lượt 3 xe xanh lá vì bản đầu người chơi cứ bấm vào hàng rào). Sửa kịch bản chỉ cần sửa JSON. Mở `Core/LevelData.cs` (`TutorialStep`), `Game/TutorialRunner.cs`, `level_01.json`.

**24. UI dựng bằng code (`SceneBuilder`): ưu và nhược?**
Ưu: scene sinh lại được từ code, không có tham chiếu gãy do kéo thả tay, đổi theme/bố cục bằng sửa file rồi Rebuild, diff đọc được. Nhược: sửa UI phải chạy lại **CarMatch > Rebuild Main Scene** (ghi đè `Main.unity`), `SetRef` nối field theo tên chuỗi (đổi tên field mà quên sửa thì thành null im lặng), không chỉnh trực quan bằng Inspector được. Mở `Assets/Editor/SceneBuilder.cs` (`Rebuild`, `BuildUi`).

**25. Test thế nào, tăng tốc ra sao?**
EditMode 68 test (luật, validator, solver, thành tựu, bộ sinh màn, mọi màn hợp lệ và giải được). PlayMode 63 test, gồm 52 test chơi thật trong scene (luồng thắng/thua, hướng dẫn, bảng sao, sảnh, bãi chờ, âm thanh và bảng Cài đặt, chơi lặp lại 20 vòng để bắt rò tài nguyên...) + 11 test chụp ảnh (chỉ chạy khi đặt `CARMATCH_SHOTS_DIR`). Khi Unity Editor đang mở thì chạy bằng `.ai\run_tests.ps1` trên bản sao project. Tăng tốc: `PlayModeTests.Setup` đặt `Time.timeScale = 20` cho test logic và hạ `tutorialPanelDelay`, nên PlayMode còn khoảng 39 giây. Đặt `CARMATCH_TEST_SCALE=1` để chạy giờ thật khi dò lỗi.

**26. Lag và rò mesh là gì? Bạn tìm ra bằng cách nào?**
Mình báo "chơi càng lâu càng lag, trên điện thoại lag hơn". AI viết test `Soak_RepeatedPlay_NoResourceGrowth`: chơi 20 vòng, đếm Mesh/Material/Texture/Sprite/GameObject sau mỗi vòng. Trước khi sửa Mesh tăng 92 lên 332 vì mesh gộp của static batching không tự mất khi huỷ `viewRoot`. Sửa: `BoardView.DestroyOwnedMeshes` huỷ chúng, sau đó 10 giữ 10. Thêm biện pháp cho điện thoại (bóng cứng, MSAA tắt, `devicePixelRatio` tối đa 2) nhưng **chưa đo FPS trên điện thoại thật**.

**27. Lưu tiến trình thế nào? Build và chạy web ra sao?**
`Progress.cs` lưu bằng `PlayerPrefs`: `carmatch.unlocked`, `carmatch.stars.{i}`, `carmatch.ach`. Trên WebGL `PlayerPrefs` nằm trong IndexedDB của trình duyệt nên giữ được qua lần mở sau. Build: menu **CarMatch > Build WebGL** (`BuildScript`), không nén; kết quả ở `Builds/WebGL` là một repo git riêng, đẩy lên nhánh `gh-pages` cho GitHub Pages (quy trình ở `HUONG_DAN_CODE.md` mục 8.2).

**28. Thêm màn mới có phải sửa code không?**
Không. `LevelLoader.LoadAllFromResources` tự đọc cả thư mục `Resources/Levels` (sắp theo tên file), sảnh tự sinh thẻ màn, màn lỗi bị `LevelValidator` chặn kèm thông báo Console, và test `AllLevels_AreValid_AndSolvable` tự kiểm màn mới. Làm thế nào tại chỗ: mục 2.

### (d) AI và tài nguyên

**29. AI làm hết thì bạn làm gì?**
Claude Code chia việc cho các agent thợ viết code, Blender điều khiển qua MCP, Unity chạy batchmode để dựng scene và test. Mình quyết định: game, luật, góc nhìn, không phạt chạm xe bị chặn, bãi 7 chỗ; báo lỗi thứ tự bãi; yêu cầu rào chắn và màn tăng dần; làm lại hướng dẫn thành hình và bảng lớn; chê UI/bàn tay xấu để làm lại; yêu cầu âm thanh, nhạc nền, bảng Cài đặt, chọn bản ukulele trong 3 bản nhạc thử; tự làm khảo sát; chỉ ra chỗ README viết sai; yêu cầu công cụ tạo màn tại chỗ. Mọi đợt mình chơi thử rồi phản hồi. Chi tiết: `AI_USAGE_LOG.md` (cột "Bạn phải sửa gì").

**30. Bạn có hiểu code không? Chứng minh.**
Gần hết code do AI viết; mình đọc và giải thích được qua `HUONG_DAN_CODE.md`. Cách chứng minh tốt nhất là mở đúng file và đi qua luồng một lần chạm: `GameController.TapCar` gọi `GameState.TryTap` (Core; kiểm đường thoát, đậu cuối bãi, match 3, mở rào), trả `TapResult`; `GameController.HandleExit` giao cho `CarView.StartExit` diễn hoạt ảnh. Rồi mở `LevelSolver.Solve` nói về nhớ trạng thái và `maxNodes`, và `LevelGenerator.Generate` nói về quy trình sinh màn. Nếu bị hỏi một chi tiết bạn không nhớ, nói thật là bạn tra ở đâu (`HUONG_DAN_CODE.md`, `.ai/CODEMAP.md`) rồi tra cho giám khảo thấy.

**31. Âm thanh lấy từ đâu, sao không dùng asset có sẵn?**
Toàn bộ do tự tổng hợp bằng Python + numpy, không dùng mẫu tải về: `Art/Audio/make_sfx.py` (18 hiệu ứng: sóng sine, quét tần số, "chuông" từ hoà âm không nguyên, nhiễu lọc dải bằng FFT, nhân với đường bao tắt dần) và `Art/Audio/make_music.py` (nhạc nền ukulele 100 BPM, 48 giây nối vòng, ukulele Karplus-Strong + glockenspiel + bass + shaker nhẹ). File ra ở `Assets/Resources/Audio`. Lý do ghi trong `AUDIO_LICENSE.txt`: không dùng mẫu tải về nên không vướng bản quyền. Nói thật về quá trình: mình yêu cầu có âm thanh cho mọi thao tác và nhạc nền vui nhẹ; cách tự tổng hợp do AI chọn; AI làm 3 bản nhạc thử (lo-fi, ukulele, hộp nhạc), mình chọn ukulele và yêu cầu nhỏ hơn khoảng 4 dB. Hình ảnh thì ngược lại: bàn tay và cúp là Fluent Emoji 3D giấy phép MIT, font Baloo 2 giấy phép SIL OFL. Điểm yếu: chất lượng chỉ ở mức đủ dễ chịu, chưa kiểm trên nhiều thiết bị.

**32. Làm sao test không phát tiếng?**
`AudioManager` tự tắt loa (`AudioListener.volume = 0`, không bật nhạc) khi `Application.isBatchMode` hoặc biến môi trường `CARMATCH_MUTE=1`. Nó vẫn đếm `AudioManager.PlayCount(sfx)` và `LastPlayed`, nên test kiểm được "đã phát tiếng X" mà không cần nghe. Lý do có cơ chế này: lúc chạy test mình báo "test nhạc ồn quá" (nhật ký AI dòng 14). Mở `Game/AudioManager.cs` và `Tests/PlayMode/AudioTests.cs`.

**33. Mô hình xe, rào ở đâu ra?**
Dựng bằng Blender qua MCP theo yêu cầu của mình (xe hơi, xe buýt đơn giản đổi màu được, rào xanh-trắng), nguồn ở `Art/Blender/`, xuất ra `Assets/Resources/Models/*.fbx`. Ban đầu AI khuyên dùng khối hộp, mình đổi ý (dòng 3 nhật ký AI). Khi nói, dùng "AI dựng theo yêu cầu của mình", đừng nói mình tự dựng từng đỉnh.

### (e) Tương lai và chỗ yếu

**34. Nếu có thêm 1 tuần, bạn làm gì trước?**
Theo README mục 4, dựa trên một góp ý trong form (tim, vàng, nhịp độ xen kẽ): (1) **tim**, khoảng 2 ngày: chạm xe bị chặn mất 1 tim, hết tim là thua; số tim ghi trong JSON từng màn; game đã đếm chạm bị chặn cho sao thứ 3 nên chỉ cần biến nó thành luật thua; giải đúng lý do người thật thấy dễ (dò đường miễn phí); (2) **thêm màn 6-15 theo nhịp dễ, vừa, dễ, rất khó**, khoảng 2 ngày, bằng công cụ Car Match > Tạo màn mới; (3) **vàng** theo số sao, mua thêm tim hoặc thêm 1 ô bãi chờ (`bankSize` 7 lên 8), khoảng 2 ngày, làm sau tim vì vàng chỉ có nghĩa khi có cái để mất; (4) **gửi lại form**, khoảng 1 ngày. Gợi ý và hoàn tác để sau vì làm game dễ đi, ngược với 3/7 thấy quá dễ. Số ngày là ước tính, chưa làm.

**35. Chỗ yếu bạn tự nhận?**
(1) Độ khó với người thật thấp hơn kỳ vọng và thước đo "thua ngẫu nhiên" không mô tả người thật. (2) Chỉ có 5 màn. (3) Các bản sửa sau khảo sát chưa được kiểm lại, chưa đo FPS trên điện thoại thật. (4) Chưa có trình tạo màn trong game bản web (công cụ trong Unity Editor đã có). (5) Chưa có video 1 phút và APK. (6) Âm thanh tự tổng hợp, chỉ ở mức đủ dễ chịu. (7) Ngưỡng sao 5 và 2 chưa chỉnh theo dữ liệu. (8) Thành tựu "Ngăn nắp" (bãi chưa quá 3 xe) chỉ đạt được ở màn 1 vì `MinPeakBank` các màn khác là 4: chưa sửa, hướng sửa là nâng `TidyMaxBank` hoặc tính theo màn (`THONG_SO.md` mục 9).

## 5. Bẫy cần tránh

Những câu KHÔNG nên nói, vì tài liệu hoặc số liệu không đỡ được:
- "Người chơi đã thử bản sửa và thấy tốt." Sai: 7 bạn chơi bản build đầu tiên (chưa nhạc, chưa bảng sao, chưa sửa lag), chưa ai kiểm lại.
- "Mình đã thử bãi 6 hay 8 chỗ rồi chọn 7." Sai: không có thí nghiệm nào ghi lại.
- "Âm thanh lấy từ thư viện/asset." Sai: tự tổng hợp bằng numpy. Ngược lại, bàn tay và cúp THÌ là asset (Fluent Emoji, MIT) và font là Baloo 2.
- "Game khó/độ khó đã được chứng minh." Chỉ nói: máy đo thua ngẫu nhiên tăng dần, người thật thấy khá dễ.
- "Sao thể hiện độ khó của màn." Sai: sao đo hành vi người chơi (câu 6).
- "Mình tự viết hết code" hoặc "AI làm hết, mình không biết gì." Cả hai đều sai (câu 29, 30). Mô tả đúng vai trò: mình quyết định, kiểm bằng chơi thử, AI viết code.
- "Mình tự dựng mô hình trong Blender." Đúng hơn: AI dựng qua Blender MCP theo yêu cầu của mình.
- "Bản web có công cụ tạo màn / có màn 6." Sai: công cụ chỉ chạy trong Unity Editor; web chỉ có 5 màn tới khi build lại.
- "Lý do không phạt chạm xe bị chặn là ..." với lý do bạn bịa. Tài liệu chỉ ghi đó là quyết định của bạn; nói theo ý thật của bạn.
- "Solver giải được mọi màn." Sai: `maxNodes` là cầu chì, màn rất lớn có thể trả `null`/`-1`.
- Đổ lỗi cho người chơi thử ("họ không đọc hướng dẫn"). Chỉ nói số liệu: 5/7 hiểu ngay, 2/7 sau vài lần thử.
- Sửa C# tại chỗ khi chưa chắc. Ưu tiên sửa JSON/`GameConfig.asset` (mục 3), và luôn nói trước "xong mình trả lại giá trị cũ".

## 6. Checklist trước buổi phỏng vấn

Làm trước 1 ngày, rồi nhìn lại 15 phút trước giờ.

1. **Mở Unity sẵn.** Project trong Unity 6000.6.7f1, mở `Assets/Scenes/Main.unity`, Console không có lỗi đỏ. Đóng mọi Unity batchmode còn chạy.
2. **Thử công cụ tạo màn một lần, đủ mọi nút.** Car Match > Tạo màn mới > preset "Khó hơn màn 5" > Sinh màn > **Lưu thành level_NN.json** > **Mở khoá mọi màn** > Play > chơi màn 6 > xem sảnh. Ghi lại giờ làm xong (mục tiêu dưới 2 phút). Thử thêm "Nạp màn có sẵn" với `level_05.json`, và thử các tổ hợp ở mục 2.3 bạn định dùng. Nếu nút Lưu hoặc Mở khoá lỗi, ghi lại thông báo ở Console và dùng cách 2.2.
3. **Xoá màn thử.** Dừng Play, xoá `Assets/Resources/Levels/level_06.json` và `level_06.json.meta` (và `level_00.json` nếu có thử), rồi **Edit > Clear All PlayerPrefs**. Nếu còn thay đổi lạ thì `git status` kiểm `GameConfig.asset`, `UiTheme.cs`, `AudioManager.cs`, `docs/LEVEL_STATS.md`.
4. **Kiểm link web.** Mở https://nguyentungduong18.github.io/Car-Match/ bằng cửa sổ ẩn danh, bật loa, chơi thử một màn, mở bảng Cài đặt (nút bánh răng) để chắc có tiếng và thanh trượt chạy (trình duyệt chỉ phát tiếng sau lần chạm đầu). Chuẩn bị cả cách mở `Builds/WebGL` cục bộ (`python -m http.server`) phòng mất mạng.
5. **Chạy test.** Test Runner EditMode một lần (66 pass) và PlayMode một lần (52 pass, 11 test ảnh hiện Ignored vì không đặt `CARMATCH_SHOTS_DIR`); hoặc `.ai\run_tests.ps1 -Mode EditMode` / `-Mode PlayMode` nếu Editor đang mở. Không chạy hai lần song song.
6. **Clear PlayerPrefs lần cuối** (dừng Play): sảnh về "Màn cao nhất: 1", không sao, âm lượng về mặc định (nhạc 0.35, hiệu ứng 0.8).
7. **Mở sẵn các file hay bị hỏi:** `Core/GameState.cs` (`TryTap`), `Core/LevelSolver.cs`, `Core/LevelValidator.cs`, `Core/LevelGenerator.cs`, `Editor/LevelGeneratorWindow.cs`, `Resources/Levels/level_05.json`, `docs/LEVEL_STATS.md`, `Settings/GameConfig.asset`, `Game/AudioManager.cs`, `Game/StarPanel.cs`, `HUONG_DAN_CODE.md` mục 6 và 9, `THONG_SO.md`, tab này.
8. **Đọc lại** README (4 câu trả lời) và `AI_USAGE_LOG.md` cột "Bạn phải sửa gì" cho đúng ý mình; đọc lại mục 4 và mục 5 ở đây.
9. **Nhớ giới hạn để nói thẳng:** chưa có trình tạo màn trong game bản web, video, APK; âm thanh tự tổng hợp; ngưỡng sao 5 và 2 chưa chỉnh theo dữ liệu; khảo sát 7 bạn trên bản build đầu tiên (6/7 thắng hết 5 màn, 3/7 quá dễ, 2/7 từng chưa hiểu cách tính sao, 1/7 báo lag), bản sửa chưa được hỏi lại.
