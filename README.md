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

Mình chọn Car Match. Chơi thử cả 3 game trong đề, mình thấy cơ chế của chúng khá giống nhau: đều là chạm để đưa từng vật ra khỏi bàn, và cái khó nằm ở việc chọn đúng thứ tự. Vì độ khó khi dựng lại gần như ngang nhau, mình chọn game mình đã thật sự chơi trước đó trên App Store. Đã quen game thì mình biết nó vui ở đâu (gom đủ 3 xe cùng màu cho chúng biến mất) và căng ở đâu (bãi chờ 7 chỗ sắp đầy), nên khi dựng lại mình tự so được bản của mình đã "đúng cảm giác" chưa, thay vì chỉ làm theo mô tả luật. Thêm một điểm cộng về kỹ thuật: luật không có yếu tố ngẫu nhiên, nên mình viết được bộ giải tự động để kiểm từng màn, đúng phần điểm cộng của đề.

Mình kiểm lại lựa chọn bằng một khảo sát nhỏ: 7 bạn bè chơi thử bản web rồi điền Google Form (5 người dùng máy tính Windows/Mac/Linux, 2 người dùng thiết bị di động Android và iPhone/iPad). Kết quả: 7/7 tải được trang, 6/7 chờ dưới 10 giây (1 người 10-30 giây); với hướng dẫn màn 1, 5/7 hiểu luật ngay và 2/7 hiểu sau vài lần thử (không ai nói là chưa rõ); 6/7 chơi thắng hết 5 màn. Mẫu rất nhỏ, toàn người quen, không chọn ngẫu nhiên, và tất cả chơi **bản build đầu tiên** (lúc đó chưa có nhạc, chưa có bảng tiêu chí sao, chưa sửa lag), nên mình chỉ dùng các số này như bằng chứng sơ bộ, không suy ra tỉ lệ cho người chơi nói chung.

## 2. Bạn làm được gì, chưa làm được gì?

**Làm được:**
- Đủ luật: chạm xe, xe chạy đường vòng vào bãi (không bay thẳng), ghép 3, rào chắn, thắng, thua, chơi lại, sảnh chọn màn, lưu tiến trình và 1-3 sao mỗi màn.
- 5 màn trong `Assets/Resources/Levels/level_01..05.json`. Màn 1 và 3 có hướng dẫn cầm tay bằng hình (màn 1 có bảng lớn lật trang gồm trang "Ghép 3 xe cùng màu" và giải thích 5 nút trên thanh phía trên; màn 3 dạy rào chắn). Màn 2, 4, 5 cố ý không có hướng dẫn riêng vì không có luật mới cần học: xe buýt (màn 2, 4, 5) chỉ là xe dài 3 ô theo đúng luật chạm xe đã học, tường vĩnh viễn (màn 4, 5) là rào ghi số 0, cách đọc số rào đã học ở màn 3. Có đồng hồ chấm báo bãi sắp đầy và 8 thành tựu.
- Âm thanh: 18 hiệu ứng và 1 nhạc nền ukulele lặp, có bảng Cài đặt gỗ chỉnh nhạc/âm thanh (lưu bằng `PlayerPrefs`). Toàn bộ do mình tự tổng hợp bằng Python/numpy (`Art/Audio/make_sfx.py`, `make_music.py`), không dùng mẫu tải về.
- Dữ liệu màn tách khỏi code: thêm màn 6 chỉ cần thêm 1 file `level_06.json`, không sửa C#.
- Công cụ tạo màn trong Unity Editor, menu **Car Match > Tạo màn mới** (`Assets/Editor/LevelGeneratorWindow.cs`, thuật toán ở `Assets/Scripts/Core/LevelGenerator.cs`): chọn kích thước lưới, các màu, số bộ 3 mỗi màu (số xe = số màu x số bộ x 3), số xe buýt, rào, tường, khoảng "thua ngẫu nhiên" mong muốn (độ khó) và seed, bấm **Sinh màn**. Bộ sinh đặt xe ngẫu nhiên, lọc bằng `LevelValidator`, loại màn chắc chắn không giải được, đo tỉ lệ thua ngẫu nhiên, rồi dùng `LevelSolver` chứng minh giải được (cùng seed ra cùng màn). Cửa sổ hiện bản đồ chữ, lời giải, `MinPeakBank`, tỉ lệ thua ngẫu nhiên, và nút lưu thành `level_NN.json`. Màn 2-5 ban đầu mình sinh bằng một đoạn Python tìm kiếm ngẫu nhiên rồi xác nhận bằng `LevelSolver` (đoạn Python đó không nằm trong repo); công cụ này thay nó bằng công cụ nằm ngay trong project, có 7 test EditMode. Mình đã tự chạy thử đủ quy trình trong Editor (sinh màn, lưu thành `level_06.json`, mở khoá, bấm Play chơi màn 6) rồi xoá màn thử để bài nộp giữ đúng 5 màn.
- Điểm cộng: `LevelSolver` (DFS trên `GameState.Clone()`) kiểm màn giải được, test `AllLevels_AreValid_AndSolvable` tự kiểm mọi file màn, menu **Car Match > Xuất số liệu màn** sinh [LEVEL_STATS.md](docs/LEVEL_STATS.md) (lời giải, `MinPeakBank`, tỉ lệ thua ngẫu nhiên). Lõi luật là C# thuần, có **66 test EditMode** và **63 test PlayMode** (52 chạy thật, 11 chụp ảnh giao diện).
- Đã build WebGL và đưa lên GitHub Pages (link ở trên). Có test chống rò tài nguyên khi chơi lâu (`Soak_RepeatedPlay_NoResourceGrowth`).
- Bằng chứng từ người chơi thật (7 bạn, bản build đầu tiên): 6/7 thắng hết 5 màn, điểm độ mượt trung bình 4,3/5 (5 người chấm 5, 1 người chấm 4, 1 người chấm 1), 5/7 chưa thua lần nào.
- **Đã sửa sau khảo sát** (góp ý của nhóm này là lý do của các đợt sửa): bảng tiêu chí sao hiện trực tiếp ở góc trên phải (mỗi sao một tiêu chí); sửa lag do rò mesh khi dọn màn (test soak: Mesh 92 lên 332 trước khi sửa, 10 giữ nguyên 10 sau khi sửa) và vài biện pháp nhẹ cho điện thoại; thêm âm thanh, nhạc nền và bảng Cài đặt; hướng dẫn màn 1 làm lại bằng hình minh hoạ. Mình **chưa gửi lại form** cho nhóm này nên chưa biết các bản sửa có hiệu quả không.
- Ghi chú về "số bước tối thiểu": trong luật này mỗi nước thoát đúng 1 xe và chạm xe bị chặn không đổi trạng thái, nên mọi lời giải có đúng số nước bằng số xe (6, 9, 12, 15, 18). `MinPeakBank` (số xe ít nhất phải cùng nằm trong bãi trên mọi lời giải) chỉ cho biết bãi còn dư bao nhiêu chỗ cho người chơi hoàn hảo; độ khó được đo chủ yếu bằng tỉ lệ thua ngẫu nhiên ở mục 3.

**Chưa làm / còn yếu:**
1. **Độ khó với người chơi thật thấp hơn kỳ vọng.** 3/7 chấm "quá dễ", 0/7 thấy "tăng quá nhanh", 5/7 chưa thua lần nào, và một người nhận xét thẳng là qua ván dễ quá, nên thêm ràng buộc. Đề yêu cầu màn 5 phải khiến người chơi suy nghĩ thật sự; với bằng chứng này mình chỉ đạt một phần (chi tiết ở mục 3).
2. **Chỉ có 5 màn.** 5/7 chọn "thêm nhiều màn" (câu hỏi cho chọn tối đa 3 điều muốn thêm), một người ghi riêng là 5 màn là ít.
3. **Các bản sửa sau khảo sát chưa được nhóm người chơi kiểm lại** (bảng sao, lag, hướng dẫn bằng hình, âm thanh), và chưa đo FPS trên điện thoại thật.
4. **Trình tạo/sửa màn ngay trong game (bản web) chưa có.** Công cụ **Car Match > Tạo màn mới** chỉ chạy trong Unity Editor, nên người không cài Unity chưa tự tạo màn được.
5. **Chưa có video 1 phút và chưa có APK** (đề không bắt buộc). Bản chơi duy nhất là WebGL.

## 3. Màn 5 khó hơn màn 1 ở chỗ nào? Bạn tăng độ khó bằng cách nào?

| Màn | Lưới | Xe | Màu | Rào | Mật độ | Ra được ngay | Thua khi chạm ngẫu nhiên | Chơi tham lam (id nhỏ nhất) |
|---|---|---|---|---|---|---|---|---|
| 1 | 4x5 | 6 | 2 | 0 | 60 % | 4/6 | 0 % | thắng |
| 2 | 5x5 | 9 | 3 | 0 | 76 % | 5/9 | 0 % | thắng |
| 3 | 5x6 | 12 | 4 | 1 | 80 % | 3/12 | 19,9 % | thắng |
| 4 | 6x6 | 15 | 5 | 3 (1 vĩnh viễn) | 86 % | 5/15 | 47,5 % | thắng |
| 5 | 6x7 | 18 | 6 | 3 (1 vĩnh viễn) | 88 % | 5/18 | 79 % | **thua** |

(Nguồn: [LEVEL_STATS.md](docs/LEVEL_STATS.md), thua ngẫu nhiên đo 1000 ván, seed 12345.)

Màn 1 chỉ có 2 màu và 6 xe, người chơi bị dẫn từng bước và gần như không thể thua. Màn 5 có 18 xe, 6 màu, 3 rào (một rào mở sau 1 bộ, một sau 2 bộ, một là tường vĩnh viễn) và 1 xe buýt dài 3 ô, xếp kín 88 % bàn nên mỗi lúc chỉ vài xe ra được. Theo máy đo, chạm bừa thì thua 79 % số ván và cả cách chơi "luôn chạm xe có id nhỏ nhất" cũng thua. Người chơi phải nhìn trước: xe nào mở đường cho xe nào, bộ màu nào gom trước để rào mở, và không để bãi 7 chỗ bị nhiều màu lẻ chiếm.

Cách tăng dần: mở rộng lưới (20 lên 42 ô), thêm xe và thêm màu (2 lên 6, nhiều màu lẻ cùng chờ trong bãi), thêm xe buýt dài 3 ô chặn nhiều ô, thêm rào mở sau N bộ (màn 3 giới thiệu 1 rào, màn 4 thêm rào hạn mở và rào vĩnh viễn), tăng mật độ xe. Mỗi màn mới được kiểm bằng `LevelSolver` là giải được và đo tỉ lệ thua ngẫu nhiên, chỉ giữ khi khó hơn màn trước (test `Levels2To5_RandomLossRate_RisesWithLevel`). Chi tiết lý do từng thông số: [THONG_SO.md](docs/THONG_SO.md).

**Người chơi thật nói gì (7 bạn, mẫu nhỏ, bản build đầu tiên):** qua 5 màn, 3 người thấy "quá dễ", 3 người "vừa phải", 1 người thấy "có một màn khó bất thường" (mình không biết màn nào), không ai thấy "tăng quá nhanh". 6/7 thắng hết, 5/7 chưa thua lần nào; trong 2 người còn lại có 1 người thua vì bấm nhầm xe, 1 người chọn "khác" và ghi là game quá dễ nên cần nâng độ khó, thêm ràng buộc. Một người gợi ý nhịp độ xen kẽ (dễ, trung bình, dễ, rất khó) thay vì tăng đều.

**Kết luận thẳng:** số đo máy và cảm nhận người chơi lệch nhau (khảo sát là trên bản build đầu tiên). Máy nói màn 5 thua 79 % khi chạm ngẫu nhiên, nhưng gần như tất cả bạn thử đều thắng nó và nhiều người không thua lần nào. Mình **suy luận** (chưa đo) lý do là người thật không chạm ngẫu nhiên, và luật không phạt chạm xe bị chặn nên họ dò đường miễn phí rồi chọn xe an toàn. Mình không có số lần chạm bị chặn hay thời gian mỗi màn của họ để kiểm điều này. Nghĩa là "thua khi chạm ngẫu nhiên" đánh giá quá cao độ khó với người thật, và phần "tăng độ khó" mới chứng minh được bằng máy chứ chưa bằng người chơi.

## 4. Nếu có thêm 1 tuần, bạn làm gì trước tiên?

Một bạn chơi thử viết một góp ý mà mình thấy trúng nhất: nên có **tim** (xe đụng nhau thì mất tim, hết tim thì không được chơi lại miễn phí), **vàng** để mua thêm tim hoặc thêm 1 ô bãi chờ, và **nhịp độ xen kẽ** kiểu màn 1 dễ, màn 2 vừa, màn 3 dễ, màn 4 cực khó thay vì tăng đều. Góp ý này trúng đúng chỗ yếu ở mục 3: hiện chạm xe bị chặn là miễn phí nên người chơi dò đường thoải mái, và 5/7 chưa thua lần nào. Vì vậy tuần thêm mình làm theo thứ tự (số ngày là ước tính của mình, chưa làm):

1. **Tim: chạm xe bị chặn thì mất tim (khoảng 2 ngày).** Game đã đếm số lần chạm bị chặn (dùng cho sao thứ 3), nên chỉ cần biến con số đó thành luật thua: mỗi màn có N tim ghi trong JSON (ví dụ `"hearts": 3`), mỗi lần xe đụng mất 1 tim, hết tim là thua như khi bãi đầy. Bước hướng dẫn cố ý cho chạm bị chặn thì không trừ tim, giống cách sao đang làm. Sau đó đo lại bằng máy (bot chỉ được dò N lần) và chỉnh N theo từng màn. Làm trước vì đây là cách rẻ nhất để chơi thật khó hơn mà không phải làm lại các màn, và nó giải đúng lý do mình nghi là khiến người thật thấy dễ.
2. **Thêm màn theo nhịp xen kẽ (khoảng 2 ngày).** Dùng công cụ **Car Match > Tạo màn mới** đã có để làm màn 6 đến 15, mỗi màn đặt khoảng tỉ lệ thua mong muốn theo nhịp dễ, vừa, dễ, rất khó (màn dễ để thở sau màn khó), rồi tự chơi qua từng màn trước khi giữ. Lý do: 5/7 người chọn "thêm nhiều màn", và góp ý trên chỉ ra rằng tăng đều 5 màn thì cảm giác phẳng.
3. **Vàng và vật phẩm (khoảng 2 ngày).** Thắng màn được vàng theo số sao; vàng dùng mua thêm 1 tim, hoặc thêm 1 ô bãi chờ cho lượt chơi đó (`bankSize` 7 lên 8, đã là một trường trong JSON). Chơi lại miễn phí khi còn tim, hết tim thì trả vàng để chơi lại. Làm sau tim vì vàng chỉ có ý nghĩa khi đã có cái để mất.
4. **Gửi lại form cho nhóm này (khoảng 1 ngày, gồm chờ trả lời).** Kiểm lag đã hết chưa, bảng sao có dễ hiểu không, tim và vàng có làm game hay hơn hay chỉ khó chịu hơn, và hỏi thêm số lần thua mỗi màn để chỉnh số tim. Lý do: các bản sửa sau khảo sát chưa ai xác nhận lại.

**Chưa làm trước, và vì sao:** nút gợi ý (2/7) và hoàn tác (1/7) làm game dễ đi, ngược hướng với 3/7 người thấy quá dễ; nếu làm sẽ để thành vật phẩm mua bằng vàng. Đồng hồ đếm giờ (1 góp ý) mình chưa làm vì game muốn người chơi thư giãn, tim đã đủ tạo áp lực. Bảng xếp hạng (2/7) cần máy chủ và chống gian lận. Đổi skin xe (1 góp ý) đợi khi có vàng. Bản APK (2/7) hoãn vì bản web đã chạy trên điện thoại. Trình tạo màn ngay trong bản web để sau, vì công cụ trong Editor đã đủ để mình tự làm màn mới.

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
