# Thông số và lý do chọn

Tài liệu này giải thích các con số quan trọng của Car Match: giá trị là bao nhiêu, để làm gì, vì sao mình chọn, đổi lên hay xuống thì sao, và sửa ở đâu. Mình viết để người chấm biết mình hiểu game của mình, và để mình tự bảo vệ khi phỏng vấn. Mình cố ghi thật: con số nào có lý do thì ghi lý do, con số nào mình chỉ chơi thử rồi chỉnh theo cảm giác thì nói thẳng là cảm giác, không bịa số đo hay nghiên cứu.

Nguyên tắc chung: không có con số nào bị gõ cứng trong logic. Số về hình ảnh, chuyển động, camera, hiệu ứng nằm ở `Assets/Settings/GameConfig.asset` (khai báo và chú thích ở `Assets/Scripts/Game/GameConfig.cs`). Số về từng màn (lưới, xe, rào, bãi chờ, ngưỡng sao) nằm ở `Assets/Resources/Levels/level_01..05.json`. Đổi các số này không cần sửa C#. Giá trị thật luôn lấy ở file `.asset`, còn giá trị trong `.cs` chỉ là mặc định cho field mới. Một vài số về bố cục UI và âm thanh là hằng số trong code (mình ghi rõ chỗ nào).

Cách đọc cột "Vì sao chọn": mỗi lý do mang một nhãn.

- **[QĐ]** quyết định mình đã chốt (hoặc yêu cầu khi chơi thử), có ghi trong `docs/AI_USAGE_LOG.md`.
- **[Suy ra]** tính ra được từ luật chơi hoặc từ các số khác, ai cũng kiểm lại được.
- **[Đo]** có số đo nằm trong repo (`docs/LEVEL_STATS.md`, test).
- **[Cảm giác]** mình chơi thử rồi chỉnh đến khi thấy ổn. Không có phép đo, không có so sánh có hệ thống với các giá trị khác.

Mục lục:

1. Luật chơi cốt lõi
2. Thiết kế 5 màn
3. Sao và thành tựu
4. Chuyển động và cảm giác điều khiển
5. Hiệu ứng
6. Camera, bố cục UI, khả năng đọc trên điện thoại
7. Âm thanh
8. Hiệu năng và test
9. Hạn chế và điều sẽ chỉnh tiếp

---

## 1. Luật chơi cốt lõi

Luật nằm ở `Assets/Scripts/Core/GameState.cs` (C# thuần, không phụ thuộc Unity), nên đổi luật chỉ đụng một file và test chạy được không cần mở scene.

| Thông số | Giá trị | Mục đích | Vì sao chọn | Đổi thì sao | Sửa ở đâu |
|---|---|---|---|---|---|
| Số chỗ bãi chờ (`bankSize`) | 7 (cả 5 màn) | Giới hạn "bộ nhớ" của người chơi: bãi đầy là thua | **[QĐ]** mình chốt 7 từ đầu (nhật ký AI, dòng 1). Mình không thử so 5, 6, 8 một cách có hệ thống. **[Suy ra]** với 7 chỗ thì phải có ít nhất 4 màu mới thua được (xem mục 2) | Nhỏ hơn: dễ thua, màn 3-5 sẽ cực khó. Lớn hơn: màn dễ ra, nhưng hình hướng dẫn và test đang giả định 7 | JSON `bankSize` (thiếu hoặc 0 thì mặc định 7 ở `LevelData.Normalize`) |
| Số xe để ghép (`MatchCount`) | 3 | Đủ 3 xe cùng màu trong bãi thì biến mất | **[QĐ]** luật "ghép 3" chốt cùng với việc chọn game | Đổi số này kéo theo: validator (mỗi màu phải chia hết cho số này), hình hướng dẫn, mọi màn | `GameState.MatchCount` |
| Vị trí xe mới trong bãi | Luôn đậu ở CUỐI hàng | Không xe nào bị dịch chỗ khi xe khác vào | **[QĐ]** lỗi do mình báo khi chơi thử: bãi `[đỏ, xanh]` thêm xe đỏ thì xe xanh bị dịch (nhật ký AI, dòng 8). Đã sửa trong `GameState.TryTap` | Chèn cạnh xe cùng màu thì xe khác bị dịch chỗ, nhìn rối | `GameState.TryTap` (`idx = _bank.Count`) |
| Phạt khi chạm xe bị chặn | Không phạt, xe chỉ giật lùi | Cho người mới thử và nhìn thấy "bị chặn" là gì | **[QĐ]** mình chốt từ đầu. Chạm bị chặn không đổi trạng thái game (`TapOutcome.Blocked`), chỉ ảnh hưởng tiêu chí sao 3 | Nếu phạt (mất lượt hoặc thêm xe vào bãi), màn khó sẽ khó hơn nhiều và hướng dẫn "Xe xanh bị chặn!" thành bẫy | `GameState.TryTap`, `RunStats.Record` |
| Rào mở sau N bộ (`opensAfter`) | Màn 3: rào 1 | Số trên rào = số bộ 3 phải xoá để rào biến mất | **[QĐ]** mình yêu cầu rào chắn để ép người chơi suy nghĩ thứ tự (nhật ký AI, dòng 5). Luật: rào mở khi `ClearedSets >= opensAfter` | Số lớn hơn: rào chắn lâu hơn. Số nhỏ hơn: dễ hơn | JSON `obstacles[].opensAfter` |
| `opensAfter = 0` | Tường vĩnh viễn | Một vật cản không bao giờ mở, buộc người chơi đi đường khác | **[Suy ra]** dùng số 0 cho "không bao giờ" để khỏi thêm field. Màn 4 và 5 mỗi màn có 1 tường vĩnh viễn | Bỏ tường: các xe nằm sau tường dễ ra hơn | JSON `obstacles[].opensAfter` |
| Điều kiện thắng | Bàn và bãi đều rỗng | | **[Suy ra]** luật phải kết thúc được | | `GameState.TryTap` |
| Điều kiện thua | Bãi có từ 7 xe trở lên SAU khi đã xoá bộ 3 | | **[Suy ra]** vì kiểm tra thua nằm sau bước ghép, xe thứ 7 vào mà tạo được bộ 3 thì KHÔNG thua. Vì vậy số xe cao nhất trong bãi (`MaxBank`) tính cả xe thứ 3 vừa vào | Nếu kiểm thua trước khi ghép, người chơi sẽ thua oan | `GameState.TryTap` |

Điều mình muốn nói thẳng: luật này xác định hoàn toàn (không có ngẫu nhiên). Nhờ vậy mình viết được `LevelSolver` để kiểm màn giải được và đo độ khó bằng máy, thay vì đoán.

---

## 2. Thiết kế 5 màn

Số liệu dưới đây lấy từ `docs/LEVEL_STATS.md` (do `LevelStatsExporter` sinh, xuất lúc 2026-12-18 00:35) và từ các file JSON.

| Màn | Tên | Lưới | Bãi | Xe | Màu | Rào (vĩnh viễn) | Mật độ | Ra được ngay | MinPeakBank | Thua ngẫu nhiên | Tham lam id nhỏ nhất |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Làm quen | 4x5 | 7 | 6 | 2 | 0 | 60% | 4/6 | 3 | 0% | thắng |
| 2 | Khởi động | 5x5 | 7 | 9 | 3 | 0 | 76% | 5/9 | 4 | 0% | thắng |
| 3 | Rào chắn | 5x6 | 7 | 12 | 4 | 1 (0) | 80% | 3/12 | 4 | 19.9% | thắng |
| 4 | Ngã tư | 6x6 | 7 | 15 | 5 | 3 (1) | 86.11% | 5/15 | 4 | 47.5% | thắng |
| 5 | Giờ cao điểm | 6x7 | 7 | 18 | 6 | 3 (1) | 88.1% | 5/18 | 4 | 79% | THUA |

Giải thích các cột đo:

- **Mật độ** = tổng số ô các xe chiếm chia số ô của lưới. Càng cao, xe càng chen nhau, càng ít xe ra được ngay.
- **MinPeakBank** = số xe ít nhất phải cùng có mặt trong bãi, trên MỌI lời giải thắng (do `LevelSolver.MinPeakBank` tính bằng tìm kiếm có nhớ trạng thái, giới hạn 500000 nút). Càng nhỏ càng dễ.
- **Thua ngẫu nhiên** = tỉ lệ thua khi mỗi lượt chạm ngẫu nhiên một xe đang ra được. Đo 1000 ván, `seed` cố định 12345 (`LevelStatsExporter`: `RandomGames = 1000`, `RandomSeed = 12345`). Seed cố định để chạy lại ra đúng số cũ, ai kiểm cũng thấy giống.
- **Tham lam id nhỏ nhất** = luôn chạm xe ra được có id nhỏ nhất. Màn 5 là màn duy nhất mà cách chơi này thua.

### Vì sao màn 1 và màn 2 không thể thua

Đây là hệ quả của luật, không phải tình cờ. Bãi sau khi xoá bộ 3 không bao giờ có 3 xe cùng màu, nên với `k` màu, bãi nhiều nhất giữ `2k` xe. Muốn thua phải có từ 7 xe, tức `2k >= 7`, tức `k >= 4`.

- Màn 1: chỉ có 6 xe, mà bãi có 7 chỗ, nên không thể đầy. Thua ngẫu nhiên 0% là đúng như vậy.
- Màn 2: 3 màu, bãi nhiều nhất 6 xe, nên cũng không thể thua. Thua ngẫu nhiên 0% cũng khớp.
- Màn 3 trở đi: từ 4 màu, lần đầu tiên thua được. Đó chính là bước ngoặt độ khó.

Màn 1 cố ý không thể thua vì nó là màn hướng dẫn: mình muốn người chơi mới học luật (chạm, bị chặn, ghép 3) mà không bị nản vì thua. Màn 2 vẫn không thể thua nhưng không có hướng dẫn: đó là màn để người chơi tự chơi lần đầu. Mình ghi lại điều này ở đây vì mình nhận ra nó khi phân tích số liệu; mình không nhớ là đã tính trước công thức `2k` lúc thiết kế, nên không nói đó là chủ ý ban đầu.

### Từng bước tăng độ khó

| Bước | Thay đổi | Tác động đo được |
|---|---|---|
| Màn 1 sang 2 | 6 xe lên 9 xe, thêm 1 màu, lưới 4x5 lên 5x5, xe dài 3 xuất hiện (xe buýt), bỏ hướng dẫn | Mật độ 60% lên 76%. Vẫn không thể thua. `MinPeakBank` 3 lên 4 |
| Màn 2 sang 3 | Thêm màu thứ 4, thêm 1 rào mở sau 1 bộ | Thua ngẫu nhiên 0% lên 19.9%. Xe ra được ngay chỉ còn 3/12 |
| Màn 3 sang 4 | Thêm màu thứ 5, 3 rào (2 rào mở sau 2 bộ, 1 tường vĩnh viễn), lưới 6x6 | Mật độ 86.11%. Thua ngẫu nhiên 19.9% lên 47.5% |
| Màn 4 sang 5 | Màu thứ 6, lưới 6x7, 18 xe, 3 rào (mở sau 1, sau 2, vĩnh viễn) | Mật độ 88.1%. Thua ngẫu nhiên 79%. Lần đầu "tham lam id nhỏ nhất" thua |

Cách mình tạo màn 2-5: sinh bằng tìm kiếm ngẫu nhiên (đoạn Python mô phỏng luật), rồi đưa vào JSON và xác nhận bằng `LevelSolver` và test `AllLevels_AreValid_AndSolvable`. Việc này giờ làm bằng công cụ trong Editor: menu **Car Match > Tạo màn mới** (sinh màn theo khoảng độ khó, tự kiểm giải được, hiện số liệu, lưu `level_NN.json`; thông số của nó ở mục "Bộ sinh màn" ngay dưới). Mình chọn các mốc kích thước, số màu, số rào theo ý đồ "tăng dần", rồi giữ lại màn nào giải được và có tỉ lệ thua tăng dần. Mình không có lý do ghi lại cho từng kích thước lưới cụ thể (4x5, 5x5, 5x6, 6x6, 6x7): đó là **[Cảm giác]**, chọn để lưới vừa màn hình điện thoại dọc.

### Điểm yếu của thước đo (nói thẳng)

`MinPeakBank` (3, 4, 4, 4, 4) chỉ là số xe tối thiểu phải cùng nằm trong bãi, dùng để biết bãi còn dư bao nhiêu chỗ và 3 sao có khả thi không; nó không phải thước đo độ khó chính. Độ khó tăng ở lưới, số xe, số màu, rào, mật độ và nằm ở chuyện tìm đúng thứ tự chạm, mà chỉ số "thua ngẫu nhiên" thấy rõ (0, 0, 19.9, 47.5, 79). Mình chưa đo số lời giải thắng của từng màn, nên chưa có thước đo "bao nhiêu phần trăm thứ tự là đúng".


### Bộ sinh màn (`LevelGenerator.cs`, cửa sổ `LevelGeneratorWindow.cs`)

Dùng để tạo màn mới ngay tại chỗ. Cách chạy: đặt xe ngẫu nhiên, đặt rào và tường vào ô trống, lọc bằng `LevelValidator`, giải "lỏng" (bãi vô hạn) để loại sớm màn chắc chắn không giải được, đo tỉ lệ thua ngẫu nhiên, và chỉ gọi `LevelSolver.Solve` khi ứng viên gần khoảng độ khó hơn ứng viên tốt nhất đang giữ. Ứng viên đầu tiên có tỉ lệ thua nằm trong khoảng thì được chọn. Hết số lượt mà chưa có thì lấy ứng viên giải được gần khoảng nhất và ghi `Note`. Cùng seed thì ra cùng màn.

| Thông số | Giá trị | Mục đích | Vì sao / đổi thì sao | Sửa ở đâu |
|---|---|---|---|---|
| `maxAttempts` | 400 lượt thử | Giới hạn thời gian sinh | **[Cảm giác]**: đủ cho cả 3 preset với seed 1 (đo: "giống màn 3" khoảng 50 ms, "giống màn 5" khoảng 0,7-0,8 s, "khó hơn màn 5" khoảng 1-1,2 s), mà không để cửa sổ đứng lâu khi cấu hình quá chật. Tăng nếu hay gặp `Note` "không đạt khoảng" | `Generate(..., maxAttempts)`, cửa sổ truyền 400 |
| `LossGames` / `LossSeed` | 200 ván, seed 12345 | Đo tỉ lệ thua ngẫu nhiên của mỗi ứng viên | **[Suy ra]**: giống mặc định của `LevelSolver.RandomLossRate`; với 200 ván sai số khoảng 3-4 điểm phần trăm (sqrt(0,25/200)), đủ để xếp vào khoảng rộng 15-30 điểm. `LEVEL_STATS.md` đo 1000 ván nên số lệch vài điểm | `LevelGenerator.LossGames`, `LossSeed` |
| `SolveNodes` | 200000 nút | Cầu chì cho `LevelSolver.Solve` | **[Suy ra]**: bằng ngân sách mà test `AllLevels_AreValid_AndSolvable` dùng, 5 màn có sẵn đều nằm trong đó. Ứng viên vượt ngân sách bị bỏ như không giải được | `LevelGenerator.SolveNodes` |
| Giải lỏng (`RelaxedSolvable`) | `bankSize = 1000` | Loại sớm màn kẹt cứng | **[Suy ra]**: nếu không thắng nổi dù bãi vô hạn thì chắc chắn không thắng với bãi 7; thắng được thì vẫn phải qua `Solve` thật. Mục đích là đỡ tốn thời gian giải DFS | `LevelGenerator.RelaxedSolvable` |
| `LayoutRetries` / `PlaceTries` | 300 / 80 | Nhét xe vào lưới | **[Cảm giác]**: xe buýt đặt trước cho dễ nhét; nếu lưới quá chật thì trả `null` và lượt thử đó tính là thất bại | `LevelGenerator` (hằng đầu file) |
| `opensAfter` của rào | 1 hoặc 2 (ngẫu nhiên, không vượt tổng số bộ) | Rào mở được | **[Suy ra]**: giống màn 3-5 (rào mở sau 1 và sau 2 bộ); tường vĩnh viễn là `opensAfter = 0` | `TryLayout` |
| Khoảng mặc định | thua ngẫu nhiên 30-70 % | Màn "vừa" | **[Cảm giác]**: nằm giữa màn 3 (19,9 %) và màn 5 (79 %) | `LevelGeneratorWindow.lossMin/lossMax` |
| Preset "Giống màn 3" | lưới 5x6, 4 màu, 0 buýt, 1 rào, 0 tường, 10-40 % | Tạo màn cùng cỡ màn 3 | **[Đo]**: màn 3 thật thua 19,9 % (1000 ván), nằm trong khoảng | `LevelGeneratorWindow.OnGUI` |
| Preset "Giống màn 5" | lưới 6x7, 6 màu, 1 buýt, 2 rào, 1 tường, 50-85 % | Tạo màn cùng cỡ màn 5 | **[Đo]**: màn 5 thật thua 79 %, nằm trong khoảng; bản sinh seed 1 ra thua khoảng 81 % | như trên |
| Preset "Khó hơn màn 5" | lưới 7x7, 6 màu, 2 buýt, 2 rào, 1 tường, 80-95 % | Màn khó hơn màn 5 | **[QĐ]**: khảo sát cho thấy người thật thấy màn 5 dễ nên cần màn đòi hỏi suy nghĩ hơn. **[Đo]**: seed 1 ra thua khoảng 93 % và cả cách chơi tham lam cũng thua. **[Cảm giác]** cho con số 95 % ở cận trên. Người thật có thể vẫn thắng dễ vì không chạm bừa | như trên |

Giới hạn cần nói thẳng: tỉ lệ thua ngẫu nhiên không đo được độ khó với người thật (mục "Điểm yếu của thước đo" ở trên và mục 9).

---

## 3. Sao và thành tựu

**Luật sao** (`RunStats.Stars` trong `Assets/Scripts/Core/Achievements.cs`): mỗi sao một tiêu chí, số sao = 1 + số tiêu chí đạt.

| Sao | Tiêu chí | Giá trị thật |
|---|---|---|
| 1 | Thắng màn | |
| 2 | Bãi chờ đông nhất không quá N xe (`starMaxBank`) | N = 5 |
| 3 | Số lần chạm xe bị chặn không quá M (`starMaxBlocked`) | M = 2 |

Giá trị 5 và 2 lấy từ `GameConfig.asset`. Cả 5 file JSON hiện KHÔNG khai báo `starMaxBank`/`starMaxBlocked`, nên cả 5 màn dùng chung 5 và 2. JSON có thể ghi đè riêng từng màn (thiếu hoặc -1 = dùng mặc định, 0 là hợp lệ và nghĩa là "không được va chạm lần nào").

### Vì sao mỗi sao một tiêu chí

**[QĐ]** Phản hồi khi chơi thử ghi trong nhật ký AI (dòng 13): người chơi không biết phải làm gì để được 3 sao. Bản đầu gộp hai điều kiện vào sao 3 nên khó đoán. Mình chọn mỗi sao một tiêu chí và hiện bảng `StarPanel` ở góc trên phải, cập nhật trực tiếp (số đếm, dòng trượt thì mờ đi kèm dấu X) để người chơi luôn biết mình đang mất sao nào. Trong khảo sát 7 người chơi thử, 2 người nêu đúng điều này (không biết khi nào được 3 sao, hay 2, 1 sao). Mình đã đổi sang luật mới sau phản hồi đó, nhưng mình chưa gửi lại form để hỏi xem cách mới có dễ hiểu hơn không, nên chưa có xác nhận.

### Vì sao N = 5 và M = 2

- **N = 5** nằm trong khoảng hợp lý so với `MinPeakBank`: **[Đo]** màn 1 cần tối thiểu 3, màn 2-5 cần tối thiểu 4. Như vậy mọi màn đều có thể đạt sao 2 (cột "3 sao khả thi" trong `LEVEL_STATS.md` đều là "có"). Màn 1 dư 2 xe, màn 2-5 chỉ dư đúng 1 xe. 5 cũng là 7 trừ 2: người chơi phải để dư ít nhất 2 chỗ. Còn việc tại sao đúng 5 mà không phải 4 hay 6: **[Cảm giác]**. 4 thì màn 2-5 không còn chỗ sai; 6 thì quá dễ. Mình chưa thử các giá trị khác với người chơi (khảo sát 7 người không so sánh các ngưỡng).
- **M = 2**: **[Cảm giác]**, cho phép người chơi nhầm 2 lần mà vẫn được sao cao nhất, để sao 3 không đòi hỏi hoàn hảo tuyệt đối. Có thành tựu "Cẩn thận" riêng cho người chơi không chạm bị chặn lần nào (`RunStats.BlockedTaps == 0`).
- **[Đo]** `MinPeakBank` là mức tối thiểu trên mọi lời giải, còn sao 2 dùng `MaxBank` của chính ván chơi (cùng cách đếm, tính cả xe thứ 3 vừa vào). Vì vậy một người chơi hoàn hảo không va chạm sẽ đạt tối đa sao ở cả 5 màn.

### Lần chạm bị chặn do hướng dẫn không tính

Màn 1 (bước "Xe xanh bị chặn!") và màn 3 (bước "Rào chắn đường!") yêu cầu người chơi cố tình chạm xe bị chặn để học. Nếu tính là va chạm thì người chơi làm đúng hướng dẫn vẫn bị trừ 1 trong 2 lần được phép. Nên `GameController.TapCar` kiểm bước hướng dẫn hiện tại TRƯỚC khi ghi thống kê (`advanceOn:"blocked"` và chạm đúng xe được yêu cầu thì bỏ qua). Test: `StarPanel_ScriptedBlockedTap_InTutorial_NotCounted_ButOtherBlockedTapsAre`.

### Thành tựu

| Thông số | Giá trị | Vì sao | Sửa ở đâu |
|---|---|---|---|
| `Achievements.TidyMaxBank` ("Ngăn nắp") | 3 | **[Cảm giác]** mình đặt cho người chơi giỏi | `Achievements.cs` (hằng số) |
| `comboTapWindow` | 3 | Hai lần ghép nằm trong 3 lượt chạm thì tính Combo (ví dụ ghép ở lượt 5 và 7). **[Cảm giác]** | `GameConfig.comboTapWindow` |

Vấn đề mình thấy khi viết tài liệu này: `TidyMaxBank = 3` nhưng `MinPeakBank` của màn 2-5 là 4, nên thành tựu "Ngăn nắp" chỉ đạt được ở màn 1. Mình chưa chỉnh. Xem mục 9.

---

## 4. Chuyển động và cảm giác điều khiển

Đề bài yêu cầu xe chuyển động mượt. Phản hồi khi chơi thử (nhật ký AI, dòng 4): xe bay thẳng vào bãi trông không thật. Mình yêu cầu xe chạy ra đường vòng, bo cua, giảm tốc rồi lái vào ô. Logic trò chơi vẫn cập nhật NGAY lúc chạm, hoạt ảnh chạy theo sau, nên chạm nhanh nhiều xe không bị sai.

Đơn vị: tốc độ tính bằng "ô/giây" (nhân với `cellSize`), gia tốc là ô/giây². Mọi số trong mục này **không có phép đo so sánh**: mình chọn bằng cách chơi thử và chỉnh theo cảm giác, trừ chỗ có ghi **[Suy ra]**. Có một ràng buộc đo bằng test: `ExitCar_DrivesOnGround_NoTeleport` kiểm xe chạy sát đất, mỗi frame không dịch quá `roadSpeed`, và xe lâu nhất tới ô trong chưa đầy 2.2 giây (giờ của game).

### Xe chạy ra bãi

| Thông số | Giá trị | Mục đích | Vì sao / đổi thì sao |
|---|---|---|---|
| `exitStartSpeed` | 4 | Tốc độ lúc bắt đầu chạy | **[Cảm giác]**. Cao hơn: mất cảm giác "nổ máy". Thấp hơn: xe ì |
| `exitAcceleration` | 45 | Gia tốc lúc vọt | **[Suy ra]** từ 4 lên 18 mất (18-4)/45 = khoảng 0.31 giây, quãng đường khoảng 3.4 ô. Nhỏ hơn: xe rề rà, lớn hơn: xe bắn vọt như teleport |
| `roadSpeed` | 18 | Tốc độ tối đa trên đường vòng | **[Cảm giác]**: đủ nhanh để người chơi không phải đợi (bãi chờ là phần thưởng chứ không phải màn hình chờ), vẫn đủ chậm để mắt theo dõi được xe. Nhỏ hơn: xe chậm, chạm nhanh nhiều xe bị dồn. Test dùng ràng buộc xe xong trong dưới 2.2 giây |
| `turnRadius` | 0.6 | Bán kính bo cua | **[Cảm giác]**. Nhỏ hơn 1 ô để cua gọn trong làn đường rộng 1.2 (hằng `RoadW` trong `SceneryView`). Lớn: cua rộng, mượt hơn nhưng có thể chạm lề. Khi xe đi xuống (hướng Down), cua ở làn dịch vụ giữa bàn và bãi bị kẹp tối đa `bankOffsetFromBoard * 0.5` = 0.4 (`CarView.BuildFixedRoute`), vì chỗ đó hẹp |
| `cornerSpeed` | 10 | Tốc độ tối đa khi đang vào cua | **[Cảm giác]**, chậm hơn `roadSpeed` để cua trông có trọng lượng thay vì cắt góc ở 18 |
| `parkSpeed` | 1.5 | Tốc độ khi tới ô bãi | **[Cảm giác]**. Xe không dừng phụt mà "trườn" vào ô |
| `parkDecel` | 40 | Độ phanh khi vào ô | **[Suy ra]** phanh từ 18 xuống 1.5 mất khoảng (18²-1.5²)/(2x40) = 4 ô. Lớn hơn: phanh gấp, muộn. Nhỏ hơn: xe lố qua ô |
| `bankShiftTime` | 0.17 | Thời gian xe trong bãi trượt sang ô mới khi thứ tự đổi | **[Cảm giác]**: đủ nhanh để bãi không bị "bơi" khi có bộ 3 bị xoá, đủ chậm để thấy xe trượt chứ không giật |
| `bankMaxSpeed` | 60 | Trần tốc độ khi trượt trong bãi | **[Cảm giác]**, chỉ là trần an toàn của `SmoothDamp` |
| `bankCarScale` | 0.62 | Xe trong bãi thu nhỏ còn bao nhiêu | **[Suy ra]** bề rộng thân xe = `carWidthRatio` x `bankCarScale` = 0.78 x 0.62 = 0.48, nhỏ hơn khoảng cách ô bãi 0.6 nên 2 xe cạnh nhau còn khe 0.12. Cũng là tỉ lệ để bãi 7 ô gọn hơn bàn |
| `bankSlotSpacing` | 0.6 | Khoảng cách tâm 2 ô bãi | **[Suy ra]** 7 ô x 0.6 = 4.2 đơn vị, vừa với các bàn rộng 4 đến 6 ô. Phần còn lại là **[Cảm giác]** |
| `bankOffsetFromBoard` | 0.8 | Khoảng trống giữa mép dưới bàn và bãi | **[Cảm giác]**, đủ cho 1 làn đường dịch vụ cho xe rẽ ngang |
| `carWidthRatio` | 0.78 | Bề ngang thân xe so với ô | **[Cảm giác]**: để lại khoảng hở hai bên cho dễ phân biệt xe cạnh nhau |
| `carLengthGap` | 0.14 | Thân xe ngắn hơn ô một đoạn này để có khe giữa 2 xe nối đuôi | **[Cảm giác]** |

### Xe bị chặn

| Thông số | Giá trị | Mục đích | Vì sao / đổi thì sao |
|---|---|---|---|
| `blockedSpeed` | 9 | Tốc độ xe lao tới chỗ bị chặn | **[Cảm giác]**: chậm hơn `roadSpeed` để người chơi kịp thấy xe "tông" vào đâu |
| `blockedBounceDistance` | 0.12 | Xe giật lùi QUÁ chỗ cũ bao nhiêu ô | **[Cảm giác]**: đủ để thấy nảy, không đủ để lộn chỗ |
| `blockedReturnDuration` | 0.3 | Thời gian về lại chỗ cũ (giây) | **[Cảm giác]**, đủ ngắn để chạm tiếp được |
| `blockerShakeAmount`, `blockerShakeDuration` | 0.07 và 0.3 | Xe/rào chắn rung để người chơi biết đâu là thủ phạm | **[Cảm giác]** |

Vì không phạt khi bị chặn (mục 1), hoạt ảnh này là phản hồi duy nhất cho người chơi, nên mình ưu tiên làm nó rõ chứ không làm nó lâu.

### Thời gian khác

| Thông số | Giá trị | Ghi chú |
|---|---|---|
| `matchPopDuration` | 0.4 giây | Hiệu ứng 3 xe nổ. **[Cảm giác]** |
| `matchPopScale` | 1.35 | Xe phồng lên tới mức này rồi biến mất. **[Cảm giác]** |
| `resultDelay` | 0.3 giây | Chờ mọi xe đứng yên bấy lâu mới hiện bảng Thắng/Thua, để người chơi kịp nhìn cú ghép cuối. **[Cảm giác]** |

---

## 5. Hiệu ứng

Hiệu ứng khói, bụi, vòng sáng, mảnh vỡ dùng vật liệu mờ dần bằng alpha (`FxFade.mat`, trong `fxMaterial`).

| Thông số | Giá trị | Mục đích | Vì sao / đổi thì sao |
|---|---|---|---|
| `fxMaxParticles` | 60 | Số hạt khói/bụi sống cùng lúc tối đa của cả màn | **Lý do chính: máy yếu và WebGL trên điện thoại.** Mỗi hạt là một GameObject, nên không chặn trần thì chạm nhanh nhiều xe làm số đối tượng tăng. **[Suy ra]** mỗi xe đang chạy sinh khoảng `smokeLife / smokeInterval` = 0.4/0.09 = 4.4 hạt khói sống cùng lúc, nên 60 đủ cho khoảng 13 xe chạy một lúc, nhiều hơn 7 chỗ bãi. Con số 60 thì **[Cảm giác]**; mình chưa đo FPS với 30 hay 120. Khi chạm trần thì `Fx.Puff` bỏ qua hạt mới chứ không làm đứng game |
| `smokeInterval` | 0.09 giây | Khoảng cách 2 hạt khói xả | **[Cảm giác]**: dày đủ để thành vệt, thưa đủ để rẻ |
| `smokeSize` | 0.14 | Kích thước tối đa hạt khói | **[Cảm giác]**, nhỏ hơn thân xe |
| `smokeLife` | 0.4 giây | Thời gian sống: lớn dần rồi nhỏ lại | **[Cảm giác]**, đủ ngắn để vệt không kéo dài qua cả đường |
| `launchDustCount` | 3 | Số cụm bụi sau đuôi lúc vọt | **[Cảm giác]** |
| `launchPitch`, `launchPitchTime` | 6 độ và 0.15 giây | Đầu xe ngóc lên lúc vọt | **[Cảm giác]**, gợi ý có lực kéo |
| `maxRoll`, `rollFullRate` | 8 độ và 400 độ/giây | Thân nghiêng ra ngoài khi cua. Đạt nghiêng tối đa khi xoay 400 độ/giây | **[Cảm giác]**. Nghiêng nhiều quá thì xe trông như sắp lật |
| `parkPitch`, `parkBounce` | 4 độ và 0.08 | Xe chúi đầu và nhún khi phanh vào ô | **[Cảm giác]**, tạo cảm giác có trọng lượng |
| `parkRingRadius`, `parkRingDuration` | 0.7 và 0.35 giây | Vòng sáng báo xe đã đỗ vào ô | **[Cảm giác]** |
| `sparkCount` | 6 | Số tia trắng khi xe bị chặn va vào xe khác | **[Cảm giác]** |
| `matchWaveRadius`, `matchWaveDuration` | 1.6 và 0.4 giây | Sóng tròn khi 3 xe nổ | **[Cảm giác]**, rộng hơn vòng đỗ để thấy đây là "phần thưởng" |
| `burstCount` | 8 | Số mảnh vỡ khi 3 xe nổ | **[Cảm giác]** |
| `dustColor`, `smokeColor` | xám nâu, alpha 0.6 và 0.5 | Màu bụi, khói | **[Cảm giác]**, trung tính để khỏi giống màu xe |
| `barrierOpenDuration`, `barrierLiftHeight` | 0.55 giây và 0.9 | Rào nâng lên rồi biến mất khi mở | **[Cảm giác]** |
| `shadowDistance` | 30 | Khoảng cách đổ bóng (nhỏ = bóng nét hơn) | **[Cảm giác]**. Còn trên điện thoại, `GameController.Awake` bật thêm bóng cứng, độ phân giải bóng thấp, tắt MSAA (xem mục 8) |
| `praiseDuration`, `praiseFontSize`, `praiseRise` | 1.2 giây, 96, 170 | Chữ khen bật lên, bay lên, mờ dần | **[Cảm giác]** |
| `confettiPerSide`, `confettiLife`, `confettiGravity` | 45, 2.6 giây, 1500 | Pháo giấy khi thắng | **[Cảm giác]** |

Mình không liệt kê màu từng loại cây, nhà, hạt: chúng nằm ở nhóm "Bối cảnh" của `GameConfig` và đều là chọn theo cảm giác (màu dịu cho nền, để xe là thứ sặc sỡ nhất).

---

## 6. Camera, bố cục UI, khả năng đọc trên điện thoại

### Camera (`GameConfig`, xử lý ở `CameraRig`)

| Thông số | Giá trị | Mục đích | Vì sao / đổi thì sao |
|---|---|---|---|
| `cameraPitch` | 55 độ | Góc nghiêng camera (90 = nhìn thẳng xuống) | **[QĐ]** mình chốt góc nhìn 3D chéo (nhật ký AI, dòng 1). Con số 55 là **[Cảm giác]**: đủ nghiêng để thấy mặt bên xe, đủ cao để không xe nào che xe khác. Đổi lớn: giống nhìn từ trên xuống, mất cảm giác 3D. Đổi nhỏ: xe gần che xe xa |
| `cameraFov` | 32 độ | Góc mở dọc | **[Cảm giác]**. Nhỏ hơn: gần kiểu chiếu song song, ít méo hình. Camera tự dịch ra xa để vừa bàn, nên FOV nhỏ không cắt bàn |
| `cameraPadding` | 0.5 | Lề thêm quanh bàn và bãi khi tự căn | **[Cảm giác]** |
| `hudReserve` | 150 | Chiều cao vùng HUD phía trên camera chừa lại (đơn vị Canvas 1080x1920) | **[Cảm giác]**, chừa vừa đủ cho thanh HUD (ghi chú trong `.ai/CODEMAP.md` nhắc HUD cao khoảng 140). Nhỏ hơn: bàn bị đè dưới thanh |
| `tutorialReserve` | 230 | Chừa thêm cho hộp hướng dẫn (chỉ màn có hướng dẫn) | **[Suy ra]** hộp cao 150 và bắt đầu cách mép trên 158, nên kết thúc ở 308. Tổng chừa là 150 + 230 = 380, thừa 72 cho huy hiệu rào phía trên bàn. Giá trị cũ là 180 (ghi trong `.ai/CODEMAP.md`); tooltip của field nói phần dư để chừa cho huy hiệu rào phía trên bàn |
| `bottomReserve` | 40 | Lề dưới | **[Cảm giác]** |

Camera tự dựng lại khi đổi cỡ cửa sổ hay xoay màn hình (`CameraRig.LateUpdate`), nên cùng một số hoạt động ở mọi tỉ lệ.

### Canvas và HUD

| Thông số | Giá trị | Vì sao | Sửa ở đâu |
|---|---|---|---|
| Canvas tham chiếu | 1080 x 1920, `match` = 0.5 | Thiết kế dọc cho điện thoại. `match` 0.5 là chia đều giữa co theo chiều rộng và theo chiều cao, để màn ngang và màn dọc đều dùng được. Mình không thử giá trị khác | `SceneBuilder` (`CanvasScaler`) |
| Bề rộng thanh HUD | `min(1056, rộng Canvas - 24)` | **[Đo]** thanh cố định 1056 bị cắt mất ở điện thoại dọc vì Canvas chỉ rộng khoảng 980. Đã sửa: lấy `min` và đặt mọi thứ theo khung thật (`GameUI.BarRectFor`) chứ không dùng hằng 1056 | `GameUI.Update`, `BarRectFor` |
| Nút HUD | 92 px (đơn vị Canvas) | **[Cảm giác]**. Tính ra khoảng 35 pixel thật ở 375x812 (Canvas co khoảng 0.38 lần), mình chưa thử chạm trên máy thật nên chưa biết có hơi nhỏ không | `SceneBuilder.BuildUi` |
| Hộp hướng dẫn nhỏ | 920 x 150 (màn dọc nhân 1.1 thành 1012 x 165, chữ 56 lên 62) | **[QĐ]** hộp ban đầu hơi nhỏ trên điện thoại, mình yêu cầu to thêm 10% (nhật ký AI, dòng 14). Kích thước 920x150 gốc là **[Cảm giác]**. Hệ số 1.1 áp dụng bằng đổi cỡ rect và chữ chứ không dùng `localScale`, vì scale làm mờ chữ | `GameUI.LayoutTutorialBox`, hằng `TutBoxW/TutBoxH/TutPortraitScale` |
| Bảng hướng dẫn lớn | 900x880 (dọc), 1300x640 (ngang), chữ 68/72 | **[QĐ]** mình yêu cầu bảng lớn giữa màn, nút "Chơi!" ngoài thẻ (nhật ký AI, dòng 10-11). Kích thước cụ thể là **[Cảm giác]** | `GameUI.LayoutTutorialPanel` |
| Tối đa chữ bước thao tác | 6 từ | **[Suy ra]** người chơi lười đọc (phản hồi ở nhật ký AI, dòng 10), nên hướng dẫn dùng hình, chữ ngắn. Có test ép | test `Level01_And03_*` |

### Bảng tiêu chí sao (`StarPanel`)

| Thông số | Giá trị | Vì sao |
|---|---|---|
| Rộng | từ 250 đến 430 (ôm theo chữ), `MinW`/`MaxW` | **[Cảm giác]**. Phản hồi của mình về bản trước là bảng "chơi vơi giữa màn hình" (nhật ký AI, dòng 14); bản viết lại cho rộng vừa chữ, kẹp trong khoảng này |
| Cao mỗi hàng `RowH` | 42 | **[Cảm giác]**, 3 hàng + lề 6 = 138 |
| `PortraitScale` | 1.45 (chỉ màn dọc) | Để chữ đọc được trên điện thoại. Với 375x812, Canvas được co khoảng 0.38 lần ra màn hình thật, nên hàng 42 x 1.45 = khoảng 61 đơn vị Canvas, tức khoảng 23 pixel thật. Điều kiện kiểm: chữ nhãn phải từ khoảng 15 pixel trở lên trên ảnh phone 375x812 (mình xem ảnh chụp tự động, không có test cứng cho con số này) |
| Lề, khoảng cách | 12 và 10 | **[Cảm giác]** |
| Vị trí | Đủ chỗ bên phải thanh HUD thì nằm góc trên phải, ngang mép trên thanh. Không đủ thì nằm ngay dưới thanh (hoặc hộp hướng dẫn), căn phải | **[QĐ]** mình phản hồi bảng cũ đè lên thanh phía trên khi chạy trên máy tính. Camera chừa chỗ theo bảng (`CameraRig.Fit` nhận hàm `extraTop`), nên bàn không bị che. Test `StarPanel_NeverOverlapsHudOrTutorialBox_AndStaysInCanvas_AtAllWindowSizes` thử nhiều cỡ cửa sổ |

Quy tắc đọc được trên điện thoại: mình chụp ảnh tự động ở 375x812 (điện thoại dọc), 812x375 (ngang) và các tỉ lệ khác để xem bằng mắt. Test kiểm hình học (không đè nhau, nằm trong Canvas), còn "chữ đủ to" là mình nhìn ảnh, chưa kiểm trên máy thật.

---

## 7. Âm thanh

Toàn bộ âm thanh do mình cho AI tự tổng hợp bằng code Python/numpy (`Art/Audio/make_sfx.py`, `make_music.py`), không dùng mẫu tải về, nên không có vấn đề bản quyền (ghi ở `Assets/Resources/Audio/AUDIO_LICENSE.txt`). 18 hiệu ứng (enum `Sfx`) cộng 1 bài nhạc nền.

| Thông số | Giá trị | Mục đích | Vì sao / đổi thì sao | Sửa ở đâu |
|---|---|---|---|---|
| Âm lượng nhạc mặc định | 0.35 | Nhạc là nền, không lấn tiếng hiệu ứng | **[QĐ]** mình thấy nhạc cũ ồn nên yêu cầu dịu hơn (xem dưới). 0.35 là **[Cảm giác]** | `AudioManager.DefaultMusic`; người chơi chỉnh trong bảng Cài đặt, lưu ở `PlayerPrefs` (`carmatch.vol.music`) |
| Âm lượng hiệu ứng mặc định | 0.8 | Tiếng hiệu ứng rõ hơn nhạc | **[Cảm giác]**: để chừa dư địa, không phát sát trần | `AudioManager.SfxVolume` (`carmatch.vol.sfx`) |
| Nhạc: nhịp | 100 BPM | Vui, nhẹ, không gấp | **[QĐ]** mình chọn bản ukulele trong 3 bản nghe thử (lo-fi 80 BPM, ukulele 100 BPM, hộp nhạc 90 BPM). Tốc độ cụ thể: **[Cảm giác]** | `make_music.py` (`PRESETS`) |
| Nhạc: độ dài | 48 giây, nối vòng liền mạch | Vòng lặp đủ dài để đỡ nhàm, không có tiếng tách ở chỗ nối | Cấu trúc A-A'-B-B'-A. 100 BPM x 20 ô nhịp = 48 giây | `make_music.py` |
| Nhạc: lọc thông thấp | 3300 Hz | Cắt bớt âm cao chói tai để nhạc dịu | **[Cảm giác]**. Bản lo-fi dùng 2300 Hz (dịu hơn nữa) | `make_music.py` (`fc`) |
| Nhạc: mức | RMS khoảng -24 dBFS | Nhạc nền nhỏ hơn bản nghe thử khoảng 4 dB | **[QĐ]** bản nghe thử chuẩn RMS -20 dBFS; khi chạy test mình báo "nhạc ồn quá" và yêu cầu nhỏ hơn bản thử khoảng 4 dB. Script chỉnh `--gain-db -4`, ra khoảng -24 dBFS | `make_music.py --gain-db` |
| Chống lặp tiếng | 0.05 giây (`MinGap`) | Cùng một tiếng không phát hai lần trong 0.05 giây | **[Suy ra]** chạm nhanh nhiều xe cùng frame sẽ phát chồng nhiều lần cùng một tiếng, nghe như một tiếng to bất thường. 0.05 giây là **[Cảm giác]** | `AudioManager.MinGap` |
| Số kênh hiệu ứng | 8 (`Voices`) | Phát nhiều tiếng cùng lúc | **[Cảm giác]**. Khi hết kênh thì cắt tiếng cũ nhất (xoay vòng) | `AudioManager.Voices` |
| Pitch ngẫu nhiên | cộng trừ 5% (0.95-1.05) cho `TapExit`, `Park`, `UiClick` | Các tiếng lặp nhiều nhất đỡ máy móc | **[Cảm giác]**. Chỉ áp dụng cho 3 tiếng này; số lớn hơn nghe như lỗi | `AudioManager.PlayInternal` |
| Pitch có ý nghĩa | `Warn` ở 1.35 khi còn 1 chỗ; `Match` tăng 8% mỗi bậc combo, tối đa 1.5 | Âm thanh báo hiệu mức độ: sắp thua thì tiếng gắt hơn, combo càng cao tiếng càng cao | **[Cảm giác]** | `GameController.TapCar`, `ShowMatchRewards` |
| Ducking (hạ nhạc) | Nhạc xuống còn 25% trong 3 giây khi thắng, 2.5 giây khi thua, lên lại trong khoảng 0.4 giây (tốc độ 2 đơn vị/giây) | Tiếng thắng/thua nghe rõ trên nền nhạc | **[Cảm giác]**. Chuyển mượt (2 đơn vị/giây) để không có tiếng tách khi hạ nhạc | `AudioManager.Duck`, `DuckLevel` |

### Import settings (`Assets/Editor/AudioImportSettings.cs`)

Mình dùng `AssetPostprocessor` thay vì chỉnh tay trong file `.meta`, để máy nào clone repo về cũng import giống hệt.

| Thông số | Giá trị | Vì sao |
|---|---|---|
| Hiệu ứng: `DecompressOnLoad` + `preloadAudioData` | bật | **[Suy ra]** tiếng ngắn (cả 18 file chiếm chừng 1 MB trên đĩa), giải nén sẵn trong bộ nhớ để phát ngay không trễ, đúng với hành động chạm xe cần phản hồi tức thì |
| Nhạc: `CompressedInMemory`, `loadInBackground` | bật | **[Suy ra]** file nhạc gốc 4.2 MB (48 giây WAV 44.1 kHz mono 16-bit): để nén trong bộ nhớ giảm RAM và dung lượng tải trên WebGL, nạp nền để không khựng khi vào game |
| Nén | Vorbis, quality 0.5 | **[Cảm giác]**: mức giữa, mình chưa so thính giác hay dung lượng với 0.3 hay 0.8 |
| `forceToMono` | bật | Nguồn đã là mono (script sinh mono), nên không mất gì; chắc chắn không nhân đôi dung lượng |
| `GetVersion()` | 2 | Tăng số này khi đổi luật import để Unity import lại |

### Tự câm khi chạy test

**[QĐ]** Khi chạy test mình thấy nhạc nổ ra và báo "test nhạc ồn quá". Cách xử lý: `AudioManager` tự đặt `AudioListener.volume = 0` và không bật nhạc khi `Application.isBatchMode` hoặc biến môi trường `CARMATCH_MUTE=1`. Điều quan trọng là nó VẪN đếm `PlayCount` và `LastPlayed`, nên test vẫn kiểm được "đã phát tiếng này" mà không cần phát thật. `Setup` của test cũng đặt `AudioListener.volume = 0` (`TearDown` trả lại 1). File test mới có chơi game cũng phải làm như vậy.

Trên WebGL, trình duyệt chỉ cho phát tiếng sau lần chạm đầu tiên của người chơi; Unity tự mở lại âm thanh lúc đó, nên nhạc có thể bắt đầu muộn hơn một chút so với lúc vào game.

---

## 8. Hiệu năng và test

| Thông số | Giá trị | Mục đích | Vì sao / đổi thì sao | Sửa ở đâu |
|---|---|---|---|---|
| `Time.timeScale` khi test logic | 20 (`FastScale`) | Test PlayMode chạy nhanh (xe chạy, nổ, đợi bảng kết quả) | **[QĐ]** mình yêu cầu mỗi lần chạy test dưới 1 phút (nhật ký AI, dòng 11). **[Đo]** PlayMode còn khoảng 39 giây (cả dựng scene), EditMode khoảng 14 giây. Batchmode chạy khoảng 1000 khung/giây nên dt khoảng 0.02 giây mỗi khung ở timeScale 20. `CarView` kẹp dt tối đa 0.05, nên trên máy chậm timeScale cao làm xe chạy chậm hơn đồng hồ test: khi đó giảm số này. Đặt `CARMATCH_TEST_SCALE=1` để chạy giờ thật khi dò lỗi | `PlayModeTests.FastScale` |
| Test ảnh chụp | chạy giờ thật | Ảnh phải ở tốc độ thật | Test thuộc Category `Screenshots` không đổi timeScale | `PlayModeTests.Setup` |
| `tutorialPanelDelay` khi test | hạ còn 0.05 | Bảng hướng dẫn chờ bằng thời gian UNSCALED nên timeScale không rút ngắn được | Test tự sao lưu và trả lại `GameConfig` ở `TearDown` (vì đây là asset) | `PlayModeTests.Setup` |
| `Soak_RepeatedPlay_NoResourceGrowth` | 5 vòng làm nóng + 15 vòng đo = 20 vòng chơi | Bắt rò tài nguyên khi chơi lâu | **[Đo]** trước khi sửa, đếm Mesh tăng 92 lên 332 qua các vòng (mesh gộp của static batching không tự bị huỷ khi dọn màn). Sau khi sửa (`BoardView.DestroyOwnedMeshes`): 10 giữ nguyên 10. Test đếm Mesh, Material, Texture2D, Sprite, GameObject và `Fx.Alive`; yêu cầu tăng bằng 0. 5 vòng đầu là để các cache lười (sprite UI, mesh dùng chung) sinh ra hết, tránh báo rò giả. Số vòng 5+15 là **[Cảm giác]**: đủ để lộ xu hướng, chạy khoảng 24 giây | `PlayModeTests` |
| Seed cố định | 12345, 1000 ván | Tỉ lệ thua ngẫu nhiên có thể tái lập | Cùng seed cùng số, ai chạy lại cũng ra đúng bảng ở mục 2. 1000 ván là **[Cảm giác]**: đủ để sai số vài phần trăm. Test `Levels2To5_RandomLossRate_RisesWithLevel` dùng `games` ít hơn (mặc định 200) để chạy nhanh, chỉ kiểm xu hướng tăng | `LevelStatsExporter`, `LevelSolver.RandomLossRate` |
| Giới hạn tìm kiếm của solver | 200000 nút (`Solve`), 500000 nút (`MinPeakBank`) | Không treo khi màn quá khó | **[Cảm giác]**: đủ cho 5 màn hiện có (cả 5 giải được trong giới hạn). Màn lớn hơn nhiều có thể vượt và trả `-1` | `LevelSolver` |
| Đồ hoạ trên điện thoại | bóng cứng, độ phân giải bóng thấp, MSAA tắt | Nhẹ hơn cho điện thoại, kể cả WebGL trên trình duyệt di động | **[QĐ]** mình báo game càng chơi càng lag và lag hơn trên điện thoại (nhật ký AI, dòng 12). Chỉ bật khi `Application.isMobilePlatform`; máy tính không đổi | `GameController.Awake` |
| Độ phân giải vẽ WebGL trên điện thoại | `devicePixelRatio` tối đa 2 | Màn hình di động có tỉ lệ pixel 3 trở lên, vẽ hết thì nặng | **[Cảm giác]**: 2 vừa nét vừa nhẹ; mình chưa đo FPS với 1 hay 3 | `Assets/WebGLTemplates/CarMatch/index.html` |
| Số test | 66 EditMode, 63 PlayMode (52 chạy logic + 11 chụp ảnh) | | Đếm bằng grep thuộc tính `[Test]`/`[UnityTest]` trong `Assets/Tests` | |

Một điều cần nói rõ: chưa có phép đo FPS trên điện thoại thật. Các biện pháp nhẹ máy (trần hạt, bóng, MSAA, devicePixelRatio) dựa trên hiểu biết chung về điện thoại và trên việc test đếm tài nguyên, không dựa trên số FPS đo được.

---

## 9. Hạn chế và điều sẽ chỉnh tiếp

Những điều mình biết còn yếu, nói thẳng để không ai tin quá mức vào các con số ở trên:

1. **Chỉ có một khảo sát nhỏ của 7 bạn bè, không phải thử nghiệm quy mô.** Mình cho 7 người quen chơi bản web rồi điền Google Form (5 máy tính, 2 thiết bị di động). Kết quả đếm được: 7/7 tải được (6/7 dưới 10 giây); 6/7 thắng hết 5 màn, 1/7 dừng ở màn 3; 5/7 chưa thua lần nào; về độ khó 3/7 "quá dễ", 3/7 "vừa phải", 1/7 "có một màn khó bất thường", 0/7 "tăng quá nhanh"; độ mượt (1-5) trung bình 30/7, tức khoảng 4,3 (5 người chấm 5, 1 người chấm 4, 1 người chấm 1, người này cũng là người báo lag khi chơi lâu). Mẫu nhỏ, không ngẫu nhiên, tất cả chơi bản build đầu tiên (chưa có nhạc, chưa có bảng tiêu chí sao, chưa sửa lag), nên đây là chỉ dấu chứ không phải thống kê. Mình không có dữ liệu thời gian chơi mỗi màn, số lần chạm bị chặn hay số sao của họ, và mình không gửi lại form sau khi sửa lag và bảng sao. Hệ quả cho các ngưỡng và độ khó: màn 5 máy đo thua 79 % khi chạm ngẫu nhiên nhưng 6/7 người thật thắng hết, nên nhận xét "khó" của mình ở trên là từ bộ giải tự động và dễ đánh giá quá cao độ khó với người thật (suy luận: người thật không chạm ngẫu nhiên và chạm bị chặn không bị phạt nên dò đường miễn phí; chưa đo).
2. **Thước đo độ khó chủ yếu là tỉ lệ thua ngẫu nhiên** (0, 0, 19.9, 47.5, 79): nó tăng đều theo màn nhưng mô tả người chơi chạm bừa, không phải người chơi thật. Mình chưa đếm số lời giải hay đo "độ rộng" của lời giải.
3. **Màn 1 và 2 không thể thua** (do luật, xem mục 2). Hợp lý cho màn học, nhưng nghĩa là cảnh báo bãi sắp đầy chỉ xuất hiện từ màn 3.
4. **Thành tựu "Ngăn nắp" chỉ đạt được ở màn 1.** `TidyMaxBank` là 3, nhưng `MinPeakBank` của màn 2-5 là 4. Mình chưa chỉnh số này hay đổi tiêu chí. Hướng sửa: nâng `TidyMaxBank` lên 4 hoặc tính theo từng màn.
5. **Ngưỡng sao 5 và 2 chưa tinh chỉnh bằng dữ liệu.** Màn 2-5 chỉ dư đúng 1 xe so với mức tối thiểu để được sao 2, nên người chơi giỏi nhưng thiếu tập trung dễ mất sao 2. Khảo sát không đo được điều này (không hỏi số sao, chỉ có 2 góp ý về việc không hiểu luật sao), và vì 5/7 chưa thua lần nào và 3/7 thấy quá dễ, rất có thể ngưỡng đang dễ hơn mức mình muốn. Mình chưa chỉnh gì vì chưa có dữ liệu số sao.
6. **Đa số thông số chuyển động và hiệu ứng là cảm giác.** Mình chơi thử và chỉnh đến khi thấy mượt. Chưa có so sánh có hệ thống nhiều giá trị, chưa thử trên nhiều loại điện thoại.
7. **Âm thanh tự tổng hợp và chưa kiểm trên nhiều thiết bị.** Chưa đo độ to thật trên loa điện thoại hay tai nghe, chưa kiểm độ trễ phát tiếng trên WebGL. Mức -24 dBFS và các âm lượng mặc định có thể cần chỉnh.
8. **Chưa đo FPS trên điện thoại thật.** Biện pháp nhẹ máy là phòng ngừa, chưa phải kết quả đã đo.
9. **Chưa có trình tạo màn ngay trong game (bản web).** Công cụ **Car Match > Tạo màn mới** chỉ chạy trong Unity Editor.

Điều mình sẽ làm tiếp nếu có thêm thời gian: gửi lại form cho cùng nhóm 7 người (kèm câu hỏi số lần thua và thời gian mỗi màn) để kiểm lag, bảng sao và chỉnh ngưỡng sao theo dữ liệu; đo FPS trên một vài điện thoại để đặt lại `fxMaxParticles` và kiểm các số ở nhóm hiệu năng; so vài mức `roadSpeed` và `bankCarScale` bằng tay với người chơi; và sửa thành tựu "Ngăn nắp".

---

## Cách đổi một thông số khi cần demo

1. Số nằm ở `GameConfig.asset`: chọn file trong Project, đổi trong Inspector, bấm Play. Ví dụ `roadSpeed` 18 xuống 4 thì xe chạy chậm rõ rệt. Riêng màu ánh nắng và ambient phải chạy lại `CarMatch > Rebuild Main Scene`.
2. Số của một màn: sửa JSON (ví dụ `"bankSize": 3` để thua ngay lập tức, hoặc thêm `"starMaxBank": 3, "starMaxBlocked": 0` để đổi tiêu chí sao của màn đó). Không cần sửa C#.
3. Số âm lượng: mở bảng Cài đặt (nút bánh răng ở HUD hoặc sảnh). Giá trị mặc định ở `AudioManager.DefaultMusic`.
4. Muốn thấy số liệu màn mới sau khi sửa lưới hoặc xe: chạy menu `Car Match > Xuất số liệu màn` (đóng project trước nếu dùng batchmode), nó sinh lại `docs/LEVEL_STATS.md`.
