# Car Match

Game puzzle 3D chạm xe cho ra bãi chờ, gom đủ 3 xe cùng màu để xoá, dựng lại bằng Unity với 5 màn tăng dần độ khó, có âm thanh và nhạc nền.

- **Chơi trên web:** https://nguyentungduong18.github.io/Car-Match/
- **Repo:** https://github.com/NguyenTungDuong18/Car-Match
- Tài liệu: [nhật ký dùng AI](docs/AI_USAGE_LOG.md), [thông số và lý do chọn](docs/THONG_SO.md), [hướng dẫn code](docs/HUONG_DAN_CODE.md), [số liệu các màn](docs/LEVEL_STATS.md)

## Cách chơi

- Chạm vào một xe. Nếu mọi ô từ mũi xe tới mép bàn theo hướng mũi đều trống thì xe chạy ra **bãi chờ 7 chỗ**. Nếu bị xe hoặc rào chặn thì xe giật lùi, không bị phạt gì.
- Bãi chờ có đủ **3 xe cùng màu** thì 3 xe đó biến mất.
- **Thắng** khi dọn hết xe. **Thua** khi bãi chờ đầy (có nút Chơi lại).
- **Rào chắn** xanh-trắng chặn đường xe, tự mở sau khi bạn xoá đủ N bộ 3 (số N ghi trên rào). Rào có số 0 là tường vĩnh viễn.
- Mỗi màn tối đa 3 sao, mỗi sao một tiêu chí: thắng màn; bãi chờ không quá 5 xe cùng lúc; chạm xe bị chặn không quá 2 lần. Bảng tiêu chí hiện ở góc trên và cập nhật trực tiếp.

## 1. Bạn chọn game nào, và vì sao?

Mình chọn Car Match. Luật chỉ có một thao tác chạm nên người mới hiểu ngay, nhưng bãi chờ chỉ có 7 chỗ khiến thứ tự chạm quyết định thắng thua, nên màn khó vẫn bắt người chơi suy nghĩ chứ không chỉ chạm nhanh. Trạng thái game nhỏ và xác định (không có ngẫu nhiên), nên viết được bộ giải tự động để kiểm màn, đúng phần điểm cộng của đề. Mình cũng thấy thể loại này hợp với điện thoại: một ngón tay, ván ngắn, dễ chơi lại.

## 2. Bạn làm được gì, chưa làm được gì?

**Làm được:**
- Đủ luật: chạm xe, xe chạy đường vòng vào bãi (không bay thẳng), ghép 3, rào chắn, thắng, thua, chơi lại, sảnh chọn màn, lưu tiến trình và 1-3 sao mỗi màn.
- 5 màn trong `Assets/Resources/Levels/level_01..05.json`. Màn 1 và 3 có hướng dẫn cầm tay bằng hình (màn 1 còn giải thích 5 nút trên thanh phía trên). Có đồng hồ chấm báo bãi sắp đầy và 8 thành tựu.
- Âm thanh: 18 hiệu ứng và 1 nhạc nền ukulele lặp, có bảng Cài đặt gỗ chỉnh nhạc/âm thanh (lưu bằng `PlayerPrefs`). Toàn bộ do mình tự tổng hợp bằng Python/numpy (`Art/Audio/make_sfx.py`, `make_music.py`), không dùng mẫu tải về.
- Dữ liệu màn tách khỏi code: thêm màn 6 chỉ cần thêm 1 file `level_06.json`, không sửa C#.
- Điểm cộng: `LevelSolver` (DFS trên `GameState.Clone()`) kiểm màn giải được, test `AllLevels_AreValid_AndSolvable` tự kiểm mọi file màn, menu **Car Match > Xuất số liệu màn** sinh [LEVEL_STATS.md](docs/LEVEL_STATS.md) (lời giải, `MinPeakBank`, tỉ lệ thua ngẫu nhiên). Lõi luật là C# thuần, có **59 test EditMode** và **63 test PlayMode** (52 chạy thật, 11 chụp ảnh giao diện).
- Đã build WebGL và đưa lên GitHub Pages (link ở trên). Có test chống rò tài nguyên khi chơi lâu (`Soak_RepeatedPlay_NoResourceGrowth`).
- Ghi chú về "số bước tối thiểu": trong luật này mỗi nước thoát đúng 1 xe và chạm xe bị chặn không đổi trạng thái, nên mọi lời giải có đúng số nước bằng số xe (6, 9, 12, 15, 18). Con số có ý nghĩa hơn là `MinPeakBank`: số xe ít nhất phải cùng nằm trong bãi trên mọi lời giải.

**Chưa làm / còn yếu:**
- **Admin editor tạo màn trong game** đã dự định từ đầu nhưng chưa làm. Hiện thêm màn phải tự viết JSON và vẽ lưới ra giấy.
- **Chưa có video 1 phút và chưa có APK** (đề không bắt buộc). Bản chơi duy nhất là WebGL.
- **Chưa có người chơi thật ngoài mình thử.** Số liệu độ khó là do máy đo, chưa có dữ liệu người chơi thật mắc kẹt ở đâu.
- **Thước đo độ khó còn thô:** `MinPeakBank` chỉ là 3, 4, 4, 4, 4 và cả 5 màn đều đạt được 3 sao, nên sao không phân biệt được màn 2 với màn 5. Độ khó thật nằm ở việc tìm đúng thứ tự (xem mục 3).
- Màn 2-5 sinh bằng tìm kiếm ngẫu nhiên (bản Python của luật game) rồi xác nhận bằng `LevelSolver`; đoạn mã Python đó không nằm trong repo, nên muốn sinh thêm màn phải làm tay. Màn 2, 4, 5 không có hướng dẫn riêng.
- Âm thanh mới kiểm bằng số đo (mức âm lượng, vòng lặp liền mạch) và tai của mình, chưa thử trên nhiều thiết bị. Bố cục chỉ kiểm bằng ảnh chụp tự động (dọc, ngang, dọc dài, iPad); chữ ở bảng sao còn nhỏ khi điện thoại xoay ngang.

## 3. Màn 5 khó hơn màn 1 ở chỗ nào? Bạn tăng độ khó bằng cách nào?

| Màn | Lưới | Xe | Màu | Rào | Mật độ | Ra được ngay | Thua khi chạm ngẫu nhiên | Chơi tham lam (id nhỏ nhất) |
|---|---|---|---|---|---|---|---|---|
| 1 | 4x5 | 6 | 2 | 0 | 60 % | 4/6 | 0 % | thắng |
| 2 | 5x5 | 9 | 3 | 0 | 76 % | 5/9 | 0 % | thắng |
| 3 | 5x6 | 12 | 4 | 1 | 80 % | 3/12 | 19,9 % | thắng |
| 4 | 6x6 | 15 | 5 | 3 (1 vĩnh viễn) | 86 % | 5/15 | 47,5 % | thắng |
| 5 | 6x7 | 18 | 6 | 3 (1 vĩnh viễn) | 88 % | 5/18 | 79 % | **thua** |

(Nguồn: [LEVEL_STATS.md](docs/LEVEL_STATS.md), thua ngẫu nhiên đo 1000 ván, seed 12345.)

Màn 1 chỉ có 2 màu và 6 xe, người chơi bị dẫn từng bước và gần như không thể thua. Màn 5 có 18 xe, 6 màu, 3 rào (một rào mở sau 1 bộ, một sau 2 bộ, một là tường vĩnh viễn) và 1 xe buýt dài 3 ô, xếp kín 88 % bàn nên mỗi lúc chỉ vài xe ra được. Chạm bừa thì thua 79 % số ván và cả cách chơi "luôn chạm xe có id nhỏ nhất" cũng thua. Người chơi phải nhìn trước: xe nào mở đường cho xe nào, bộ màu nào gom trước để rào mở, và không để bãi 7 chỗ bị nhiều màu lẻ chiếm.

Cách tăng dần: mở rộng lưới (20 lên 42 ô), thêm xe và thêm màu (2 lên 6, nhiều màu lẻ cùng chờ trong bãi), thêm xe buýt dài 3 ô chặn nhiều ô, thêm rào mở sau N bộ (màn 3 giới thiệu 1 rào, màn 4 thêm rào hạn mở và rào vĩnh viễn), tăng mật độ xe. Mỗi màn mới được kiểm bằng `LevelSolver` là giải được và đo tỉ lệ thua ngẫu nhiên, chỉ giữ khi khó hơn màn trước (test `Levels2To5_RandomLossRate_RisesWithLevel`). Chi tiết lý do từng thông số: [THONG_SO.md](docs/THONG_SO.md).

## 4. Nếu có thêm 1 tuần, bạn làm gì trước tiên?

Theo thứ tự ưu tiên:
1. **Admin editor ngay trong game** (việc đã chốt từ đầu nhưng chưa làm). Bản đầu chỉ gồm: vẽ lưới bằng cách chạm ô, chọn hướng/độ dài/màu xe, đặt rào, nút **Kiểm** gọi `LevelValidator` và `LevelSolver` để báo "giải được không" cùng `MinPeakBank`, nút **Lưu** ghi ra JSON đúng định dạng hiện có. Lý do: khâu chậm và dễ sai nhất hiện nay là tự viết JSON và tự mô phỏng luật để chắc màn giải được; editor có sẵn solver biến việc đó thành vài phút và cho người khác tự thêm màn ngay trong bản chơi.
2. **Cho 3-5 người ngoài chơi thử và đo chỗ kẹt** (số lần chạm bị chặn, lần thua, bỏ ở màn nào). Lý do: hiện chỉ có mình thử, nên chưa biết thước đo độ khó bằng máy có khớp cảm nhận người chơi không. Dữ liệu này cũng để chỉnh lại ngưỡng sao cho màn 5 thật sự khó đạt 3 sao hơn màn 2.
3. **Bản APK** và kiểm âm thanh, chữ bảng sao trên vài máy thật, vì mục tiêu của thể loại này là điện thoại.

## Cách chạy

Unity **6000.6.7f1**. Mở thư mục này bằng Unity Hub, mở `Assets/Scenes/Main.unity`, bấm **Play** (vào sảnh). Test: **Window > General > Test Runner** (EditMode và PlayMode). Build web: menu **CarMatch > Build WebGL** (ra `Builds/WebGL`).

## Dữ liệu màn

Mỗi màn là một file `Assets/Resources/Levels/level_NN.json` (lưới, danh sách xe `x, y, dir, length, color`, rào `obstacles`, `bankSize`, các bước hướng dẫn). Game nạp mọi file trong thư mục này theo thứ tự tên, kiểm bằng `LevelValidator`; màn lỗi bị bỏ qua và báo ở Console. Thêm màn 6 = thêm `level_06.json`. Định dạng đầy đủ: mục 6 của [HUONG_DAN_CODE.md](docs/HUONG_DAN_CODE.md).

## Nguồn tài nguyên

- Font **Baloo 2** (Google Fonts, SIL OFL 1.1): `Assets/Fonts/Baloo2.ttf`, giấy phép `Assets/Fonts/OFL.txt`.
- Bàn tay hướng dẫn `Assets/Resources/UI/hand.png` và cúp thành tựu `Assets/Resources/UI/trophy.png`: emoji 3D của **Microsoft Fluent Emoji** (MIT), giấy phép + nguồn ở `hand_LICENSE.txt` và `trophy_LICENSE.txt` cùng thư mục.
- Âm thanh và nhạc nền: tự tổng hợp bằng code (`Art/Audio/make_sfx.py`, `make_music.py`), không dùng mẫu tải về; ghi chú ở `Assets/Resources/Audio/AUDIO_LICENSE.txt`.
- Mô hình xe, xe buýt, rào chắn: tự dựng bằng Blender (`Art/Blender/vehicles.blend`, `props.blend`, xuất ra `Assets/Resources/Models/*.fbx`).
- Cảnh, giao diện, hiệu ứng: vẽ bằng code. Không dùng code hay tài nguyên của game gốc.
- Dùng AI (Claude Code) để viết code và tài liệu, ghi trong [nhật ký dùng AI](docs/AI_USAGE_LOG.md).
