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

Mình kiểm lại lựa chọn bằng một khảo sát nhỏ: 7 bạn bè chơi thử bản web rồi điền Google Form (5 người dùng máy tính Windows/Mac/Linux, 2 người dùng thiết bị di động Android và iPhone/iPad). Kết quả: 7/7 tải được trang, 6/7 chờ dưới 10 giây (1 người 10-30 giây); với hướng dẫn màn 1, 5/7 hiểu luật ngay và 2/7 hiểu sau vài lần thử (không ai nói là chưa rõ); 6/7 chơi thắng hết 5 màn. Mẫu rất nhỏ, toàn người quen, không chọn ngẫu nhiên và mình không biết mỗi người chơi đúng bản build nào, nên mình chỉ dùng các số này như bằng chứng sơ bộ, không suy ra tỉ lệ cho người chơi nói chung.

## 2. Bạn làm được gì, chưa làm được gì?

**Làm được:**
- Đủ luật: chạm xe, xe chạy đường vòng vào bãi (không bay thẳng), ghép 3, rào chắn, thắng, thua, chơi lại, sảnh chọn màn, lưu tiến trình và 1-3 sao mỗi màn.
- 5 màn trong `Assets/Resources/Levels/level_01..05.json`. Màn 1 và 3 có hướng dẫn cầm tay bằng hình (màn 1 còn giải thích 5 nút trên thanh phía trên). Có đồng hồ chấm báo bãi sắp đầy và 8 thành tựu.
- Âm thanh: 18 hiệu ứng và 1 nhạc nền ukulele lặp, có bảng Cài đặt gỗ chỉnh nhạc/âm thanh (lưu bằng `PlayerPrefs`). Toàn bộ do mình tự tổng hợp bằng Python/numpy (`Art/Audio/make_sfx.py`, `make_music.py`), không dùng mẫu tải về.
- Dữ liệu màn tách khỏi code: thêm màn 6 chỉ cần thêm 1 file `level_06.json`, không sửa C#.
- Điểm cộng: `LevelSolver` (DFS trên `GameState.Clone()`) kiểm màn giải được, test `AllLevels_AreValid_AndSolvable` tự kiểm mọi file màn, menu **Car Match > Xuất số liệu màn** sinh [LEVEL_STATS.md](docs/LEVEL_STATS.md) (lời giải, `MinPeakBank`, tỉ lệ thua ngẫu nhiên). Lõi luật là C# thuần, có **59 test EditMode** và **63 test PlayMode** (52 chạy thật, 11 chụp ảnh giao diện).
- Đã build WebGL và đưa lên GitHub Pages (link ở trên). Có test chống rò tài nguyên khi chơi lâu (`Soak_RepeatedPlay_NoResourceGrowth`).
- Bằng chứng từ người chơi thật (7 bạn): 6/7 thắng hết 5 màn, điểm độ mượt trung bình 4,3/5 (5 người chấm 5, 1 người chấm 4, 1 người chấm 1), 5/7 chưa thua lần nào.
- Ghi chú về "số bước tối thiểu": trong luật này mỗi nước thoát đúng 1 xe và chạm xe bị chặn không đổi trạng thái, nên mọi lời giải có đúng số nước bằng số xe (6, 9, 12, 15, 18). Con số có ý nghĩa hơn là `MinPeakBank`: số xe ít nhất phải cùng nằm trong bãi trên mọi lời giải.

**Chưa làm / còn yếu** (các điểm 1-4 đến từ chính người chơi thử):
1. **Độ khó thấp hơn kỳ vọng.** 3/7 chấm "quá dễ", 0/7 thấy "tăng quá nhanh", 5/7 chưa thua lần nào, và một người nhận xét thẳng là qua ván dễ quá, nên thêm ràng buộc. Đề yêu cầu màn 5 phải khiến người chơi suy nghĩ thật sự; với bằng chứng này mình chỉ đạt một phần (chi tiết ở mục 3).
2. **Chỉ có 5 màn.** 5/7 chọn "thêm nhiều màn" (câu hỏi cho chọn tối đa 3 điều muốn thêm), một người ghi riêng là 5 màn là ít. Nguyên nhân gốc là chưa có admin editor nên thêm màn rất chậm.
3. **Luật sao từng khó hiểu và có lag.** 2 người góp ý không biết khi nào được 3 sao (hay 2, 1 sao); 1 người báo càng chơi lâu càng lag (người này chấm độ mượt 1/5). Sau phản hồi, mình đã đổi thành mỗi sao một tiêu chí kèm bảng hiện trực tiếp ở góc trên phải, và sửa rò mesh khi dọn màn (test soak: Mesh 92 lên 332 trước khi sửa, 10 giữ nguyên 10 sau khi sửa) cùng vài biện pháp nhẹ cho điện thoại. **Cả hai bản sửa chưa được người chơi xác nhận lại**, và chưa đo FPS trên điện thoại thật.
4. **Một người lúc đầu không hiểu luật ghép 3** (không biết 3 xe cùng màu sẽ biến mất; người đó tự nghĩ có thể đã bỏ lỡ hướng dẫn). Mình chưa sửa và chưa biết hướng dẫn màn 1 thiếu ở chỗ nào.
5. **Admin editor tạo màn trong game** đã dự định từ đầu nhưng chưa làm. Hiện thêm màn phải tự viết JSON và vẽ lưới ra giấy.
6. **Chưa có video 1 phút và chưa có APK** (đề không bắt buộc). Bản chơi duy nhất là WebGL.
7. **Thước đo độ khó còn thô:** `MinPeakBank` chỉ là 3, 4, 4, 4, 4 và cả 5 màn đều đạt được 3 sao, nên sao không phân biệt được màn 2 với màn 5. Ngưỡng sao (5 xe, 2 lần chạm bị chặn) chưa được chỉnh theo dữ liệu người chơi.
8. Màn 2-5 sinh bằng tìm kiếm ngẫu nhiên (bản Python của luật game) rồi xác nhận bằng `LevelSolver`; đoạn mã Python đó không nằm trong repo, nên muốn sinh thêm màn phải làm tay. Màn 2, 4, 5 không có hướng dẫn riêng.
9. Âm thanh mới kiểm bằng số đo (mức âm lượng, vòng lặp liền mạch) và tai của mình, khảo sát không hỏi riêng về âm thanh. Bố cục chỉ kiểm bằng ảnh chụp tự động (dọc, ngang, dọc dài, iPad); chữ ở bảng sao còn nhỏ khi điện thoại xoay ngang.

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

**Người chơi thật nói gì (7 bạn, mẫu nhỏ):** qua 5 màn, 3 người thấy "quá dễ", 3 người "vừa phải", 1 người thấy "có một màn khó bất thường" (mình không biết màn nào), không ai thấy "tăng quá nhanh". 6/7 thắng hết, 5/7 chưa thua lần nào; trong 2 người còn lại có 1 người thua vì bấm nhầm xe, 1 người chọn "khác" và ghi là game quá dễ nên cần nâng độ khó, thêm ràng buộc. Một người gợi ý nhịp độ xen kẽ (dễ, trung bình, dễ, rất khó) thay vì tăng đều.

**Kết luận thẳng:** số đo máy và cảm nhận người chơi lệch nhau. Máy nói màn 5 thua 79 % khi chạm ngẫu nhiên, nhưng gần như tất cả bạn thử đều thắng nó và nhiều người không thua lần nào. Mình **suy luận** (chưa đo) lý do là người thật không chạm ngẫu nhiên, và luật không phạt chạm xe bị chặn nên họ dò đường miễn phí rồi chọn xe an toàn. Mình không có số lần chạm bị chặn hay thời gian mỗi màn của họ để kiểm điều này. Nghĩa là "thua khi chạm ngẫu nhiên" đánh giá quá cao độ khó với người thật, và phần "tăng độ khó" mới chứng minh được bằng máy chứ chưa bằng người chơi.

## 4. Nếu có thêm 1 tuần, bạn làm gì trước tiên?

Theo thứ tự ưu tiên, mỗi việc gắn với dữ liệu ở trên (số ngày là ước tính của mình, chưa làm):
1. **Admin editor ngay trong game (khoảng 2 ngày).** Việc đã chốt từ đầu nhưng chưa làm. Bản đầu gồm: vẽ lưới bằng cách chạm ô, chọn hướng/độ dài/màu xe, đặt rào, nút **Kiểm** gọi `LevelValidator` và `LevelSolver` để báo "giải được không" cùng `MinPeakBank`, nút **Lưu** ghi ra JSON đúng định dạng hiện có. Lý do: 5/7 người chơi muốn thêm màn và nhiều người thấy game dễ, mà khâu chậm và dễ sai nhất hiện nay là tự viết JSON rồi tự mô phỏng luật để chắc màn giải được. Cần editor trước vì mọi việc sau (thêm màn, chỉnh độ khó) đều dựa vào nó.
2. **Làm độ khó khớp với người thật (khoảng 2 ngày).** Thêm vào nút Kiểm một thước đo mới thay cho "chạm ngẫu nhiên": ví dụ đếm ở mỗi bước có bao nhiêu xe chạm vào là "an toàn" (ít lựa chọn an toàn thì khó), hoặc cho một bot chơi tham lam thông minh hơn (ưu tiên xe làm bộ 3 sớm nhất) rồi xem nó thua ở màn nào. Chỉ giữ màn mới khi thước đo này tăng thật. Cân nhắc giới hạn số lần chạm bị chặn mỗi màn (gần với ý "tim" của một bạn) vì hiện chạm bị chặn là miễn phí, và sắp màn theo nhịp xen kẽ dễ, vừa, dễ, rất khó. Lý do: 3/7 thấy quá dễ, 0/7 thấy tăng quá nhanh, trong khi máy đo khó (mục 3).
3. **Gửi lại form cho đúng nhóm này (khoảng 1 ngày, gồm chờ trả lời).** Kiểm lag và bảng sao đã hết bối rối chưa, hỏi thêm số lần thua và thời gian chơi mỗi màn để có dữ liệu cho việc 2. Lý do: hai bản sửa lag và bảng sao chưa được ai xác nhận, và ngưỡng sao 5 và 2 chưa được chỉnh theo dữ liệu.
4. **Nút gợi ý trước nút hoàn tác (khoảng 1 ngày).** Gợi ý được 2/7 người chọn, hoàn tác 1/7. Gợi ý có thể dùng ngay `LevelSolver` đang có. Kèm hai việc nhỏ: làm rõ hướng dẫn luật ghép 3 ở màn 1 (1 người lúc đầu không hiểu) và để bảng kết thúc màn nói rõ vì sao được 2 hay 3 sao (1 góp ý).

**Chưa làm trước, và vì sao:** bảng xếp hạng (2/7) cần máy chủ và chống gian lận, trong khi game chưa có đủ màn để xếp hạng; vàng, tim, đổi skin xe (mỗi thứ chỉ 1 góp ý) làm đổi luật và kinh tế game khi chưa có dữ liệu độ khó; bản APK (2/7) hoãn vì bản web đã chạy trên điện thoại, mình sẽ làm sau khi có thêm màn; âm thanh và nhạc nền (3/7 muốn) đã làm xong ở bản hiện tại, nhưng mình không biết các bạn chơi bản đã có âm thanh chưa nên không tính là việc cần làm thêm.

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
