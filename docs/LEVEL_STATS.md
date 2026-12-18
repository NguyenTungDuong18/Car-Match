# Số liệu các màn chơi Car Match

Xuất lúc: **2026-12-18 00:35:29**. File này và `level_stats.csv` (mở bằng Excel, UTF-8) do code sinh tự động, không sửa tay. Mọi số do `GameState`, `LevelSolver` và `GameConfig.asset` tính ra.

Xuất lại: menu **Car Match > Xuất số liệu màn** trong Unity Editor, hoặc dòng lệnh (đóng Unity trước):

```
"C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe" -batchmode -quit -projectPath "C:\Users\Admin\Downloads\Car Match" -executeMethod CarMatch.EditorTools.LevelStatsExporter.Export -statsOut "C:\Users\Admin\Downloads\Car Match\docs" -logFile stats.log
```

Giải thích các chỉ số chính:

- **MinPeakBank**: số xe ít nhất phải cùng có mặt trong bãi chờ (tính cả xe thứ 3 vừa vào trước khi bộ 3 bị xoá) trên MỌI lời giải thắng. Càng nhỏ càng dễ. `-1` = không giải được hoặc vượt giới hạn tìm kiếm.
- **Chỗ trống dư** = `bankSize - MinPeakBank`: người chơi giỏi nhất còn dư bao nhiêu chỗ.
- **Thua ngẫu nhiên**: tỉ lệ thua khi mỗi lượt chạm ngẫu nhiên một xe ra được (1000 ván, seed 12345).
- **Tham lam id nhỏ nhất**: luôn chạm xe ra được có id nhỏ nhất.
- **Mật độ**: tổng số ô các xe chiếm / số ô lưới.

## Tổng quan

| Màn | Tên | Lưới | Bãi | Xe | Màu | Rào (vĩnh viễn) | Mật độ % | Ra được ngay | Lời giải (nước) | MinPeakBank | Chỗ dư | Thua ngẫu nhiên % | Tham lam | 3 sao khả thi | Sao tối đa |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Làm quen | 4x5 | 7 | 6 | 2 | 0 (0) | 60 | 4/6 | 6 | 3 | 4 | 0 | thắng | có | 3 |
| 2 | Khởi động | 5x5 | 7 | 9 | 3 | 0 (0) | 76 | 5/9 | 9 | 4 | 3 | 0 | thắng | có | 3 |
| 3 | Rào chắn | 5x6 | 7 | 12 | 4 | 1 (0) | 80 | 3/12 | 12 | 4 | 3 | 19.9 | thắng | có | 3 |
| 4 | Ngã tư | 6x6 | 7 | 15 | 5 | 3 (1) | 86.11 | 5/15 | 15 | 4 | 3 | 47.5 | thắng | có | 3 |
| 5 | Giờ cao điểm | 6x7 | 7 | 18 | 6 | 3 (1) | 88.1 | 5/18 | 18 | 4 | 3 | 79 | thua | có | 3 |

Mã màu trong bản đồ: `R` = Red, `Bl` = Blue, `Y` = Yellow, `G` = Green, `O` = Orange, `W` = White, `Br` = Brown.

## Màn 1: Làm quen

Lưới 4x5 (20 ô), bãi chờ 7 chỗ, 6 xe, 2 màu (Red 3, Blue 3), màn hướng dẫn: có (6 bước).

Bản đồ (số = id xe, mũi tên = hướng mũi xe, `#n` = rào mở sau n bộ 3, `##` = rào vĩnh viễn):

```
y=4 Bl4< Bl4  .    R2^
y=3 .    .    R1   R2
y=2 Bl3  Bl3> R1v  Bl5^
y=1 .    .    .    Bl5
y=0 R0   R0>  .    .
    x0   x1   x2   x3
```

| Id | Màu | Ô đuôi | Hướng | Dài | Ra được ngay? |
|---|---|---|---|---|---|
| 0 | Red | (0,0) | Right | 2 | có |
| 1 | Red | (2,3) | Down | 2 | có |
| 2 | Red | (3,3) | Up | 2 | có |
| 3 | Blue | (0,2) | Right | 2 | không |
| 4 | Blue | (1,4) | Left | 2 | có |
| 5 | Blue | (3,1) | Up | 2 | không |

Kết quả solver:

- Giải được: **có**; chạy lại lời giải bằng `GameState` thì THẮNG.
- Lời giải DFS (6 nước): `0-1-2-4-5-3`; đỉnh bãi của lời giải này: 3.
- MinPeakBank = **3**, chỗ trống dư = 4, 3 sao khả thi: có (cần MinPeakBank <= 5, vì chơi không va chạm lần nào thì tiêu chí va chạm luôn đạt).
- Xe ra được ngay lúc đầu: 4, bị chặn: 2. Mật độ 60 %.
- Thua khi chơi ngẫu nhiên: 0 %; chơi tham lam id nhỏ nhất: thắng.
- Theo hướng: Up 2, Down 1, Left 1, Right 2; theo độ dài: dài 2: 6.

## Màn 2: Khởi động

Lưới 5x5 (25 ô), bãi chờ 7 chỗ, 9 xe, 3 màu (Blue 3, Red 3, Yellow 3), màn hướng dẫn: không (0 bước).

Bản đồ (số = id xe, mũi tên = hướng mũi xe, `#n` = rào mở sau n bộ 3, `##` = rào vĩnh viễn):

```
y=4 Y2<  Y2   .    Bl6  Bl6>
y=3 R3^  .    Bl0^ Y8<  Y8
y=2 R3   Bl5^ Bl0  .    .
y=1 R7   Bl5  Bl0  Y4   Y4>
y=0 R7v  R1<  R1   .    .
    x0   x1   x2   x3   x4
```

| Id | Màu | Ô đuôi | Hướng | Dài | Ra được ngay? |
|---|---|---|---|---|---|
| 0 | Blue | (2,1) | Up | 3 | có |
| 1 | Red | (2,0) | Left | 2 | không |
| 2 | Yellow | (1,4) | Left | 2 | có |
| 3 | Red | (0,2) | Up | 2 | không |
| 4 | Yellow | (3,1) | Right | 2 | có |
| 5 | Blue | (1,1) | Up | 2 | không |
| 6 | Blue | (3,4) | Right | 2 | có |
| 7 | Red | (0,1) | Down | 2 | có |
| 8 | Yellow | (4,3) | Left | 2 | không |

Kết quả solver:

- Giải được: **có**; chạy lại lời giải bằng `GameState` thì THẮNG.
- Lời giải DFS (9 nước): `0-6-2-5-4-3-8-7-1`; đỉnh bãi của lời giải này: 4.
- MinPeakBank = **4**, chỗ trống dư = 3, 3 sao khả thi: có (cần MinPeakBank <= 5, vì chơi không va chạm lần nào thì tiêu chí va chạm luôn đạt).
- Xe ra được ngay lúc đầu: 5, bị chặn: 4. Mật độ 76 %.
- Thua khi chơi ngẫu nhiên: 0 %; chơi tham lam id nhỏ nhất: thắng.
- Theo hướng: Up 3, Down 1, Left 3, Right 2; theo độ dài: dài 2: 8, dài 3: 1.

## Màn 3: Rào chắn

Lưới 5x6 (30 ô), bãi chờ 7 chỗ, 12 xe, 4 màu (Red 3, Yellow 3, Green 3, Blue 3), màn hướng dẫn: có (6 bước).

Bản đồ (số = id xe, mũi tên = hướng mũi xe, `#n` = rào mở sau n bộ 3, `##` = rào vĩnh viễn):

```
y=5 G9^   G10<  G10   .     Bl7
y=4 G9    .     Y3^   .     Bl7v
y=3 G6^   Bl11^ Y3    Y1<   Y1
y=2 G6    Bl11  #1    R0<   R0
y=1 R5    R5>   .     Bl8   Y2
y=0 .     R4    R4>   Bl8v  Y2v
    x0    x1    x2    x3    x4
```

| Id | Màu | Ô đuôi | Hướng | Dài | Ra được ngay? |
|---|---|---|---|---|---|
| 0 | Red | (4,2) | Left | 2 | không |
| 1 | Yellow | (4,3) | Left | 2 | không |
| 2 | Yellow | (4,1) | Down | 2 | có |
| 3 | Yellow | (2,3) | Up | 2 | không |
| 4 | Red | (1,0) | Right | 2 | không |
| 5 | Red | (0,1) | Right | 2 | không |
| 6 | Green | (0,2) | Up | 2 | không |
| 7 | Blue | (4,5) | Down | 2 | không |
| 8 | Blue | (3,1) | Down | 2 | có |
| 9 | Green | (0,4) | Up | 2 | có |
| 10 | Green | (2,5) | Left | 2 | không |
| 11 | Blue | (1,2) | Up | 2 | không |

| Rào | Ô | Mở sau (bộ 3) |
|---|---|---|
| 1 | (2,2) | 1 |

Kết quả solver:

- Giải được: **có**; chạy lại lời giải bằng `GameState` thì THẮNG.
- Lời giải DFS (12 nước): `2-8-4-5-9-6-10-3-11-0-1-7`; đỉnh bãi của lời giải này: 7.
- MinPeakBank = **4**, chỗ trống dư = 3, 3 sao khả thi: có (cần MinPeakBank <= 5, vì chơi không va chạm lần nào thì tiêu chí va chạm luôn đạt).
- Xe ra được ngay lúc đầu: 3, bị chặn: 9. Mật độ 80 %.
- Thua khi chơi ngẫu nhiên: 19.9 %; chơi tham lam id nhỏ nhất: thắng.
- Theo hướng: Up 4, Down 3, Left 3, Right 2; theo độ dài: dài 2: 12.

## Màn 4: Ngã tư

Lưới 6x6 (36 ô), bãi chờ 7 chỗ, 15 xe, 5 màu (Orange 3, Red 3, Blue 3, Green 3, Yellow 3), màn hướng dẫn: không (0 bước).

Bản đồ (số = id xe, mũi tên = hướng mũi xe, `#n` = rào mở sau n bộ 3, `##` = rào vĩnh viễn):

```
y=5 R1<   R1    Bl13  Bl13> Bl9^  G11^
y=4 O12   Y14   Y14>  .     Bl9   G11
y=3 O12v  .     #2    #2    Bl9   Y10^
y=2 O0    O0>   G8    O5^   Y4^   Y10
y=1 G3    ##    G8v   O5    Y4    R6
y=0 G3v   R7<   R7    Bl2<  Bl2   R6v
    x0    x1    x2    x3    x4    x5
```

| Id | Màu | Ô đuôi | Hướng | Dài | Ra được ngay? |
|---|---|---|---|---|---|
| 0 | Orange | (0,2) | Right | 2 | không |
| 1 | Red | (1,5) | Left | 2 | có |
| 2 | Blue | (4,0) | Left | 2 | không |
| 3 | Green | (0,1) | Down | 2 | có |
| 4 | Yellow | (4,1) | Up | 2 | không |
| 5 | Orange | (3,1) | Up | 2 | không |
| 6 | Red | (5,1) | Down | 2 | có |
| 7 | Red | (2,0) | Left | 2 | không |
| 8 | Green | (2,2) | Down | 2 | không |
| 9 | Blue | (4,3) | Up | 3 | có |
| 10 | Yellow | (5,2) | Up | 2 | không |
| 11 | Green | (5,4) | Up | 2 | có |
| 12 | Orange | (0,4) | Down | 2 | không |
| 13 | Blue | (2,5) | Right | 2 | không |
| 14 | Yellow | (1,4) | Right | 2 | không |

| Rào | Ô | Mở sau (bộ 3) |
|---|---|---|
| 1 | (2,3) | 2 |
| 2 | (3,3) | 2 |
| 3 | (1,1) | 0 (vĩnh viễn) |

Kết quả solver:

- Giải được: **có**; chạy lại lời giải bằng `GameState` thì THẮNG.
- Lời giải DFS (15 nước): `1-6-3-7-8-11-2-9-13-4-10-14-5-0-12`; đỉnh bãi của lời giải này: 4.
- MinPeakBank = **4**, chỗ trống dư = 3, 3 sao khả thi: có (cần MinPeakBank <= 5, vì chơi không va chạm lần nào thì tiêu chí va chạm luôn đạt).
- Xe ra được ngay lúc đầu: 5, bị chặn: 10. Mật độ 86.11 %.
- Thua khi chơi ngẫu nhiên: 47.5 %; chơi tham lam id nhỏ nhất: thắng.
- Theo hướng: Up 5, Down 4, Left 3, Right 3; theo độ dài: dài 2: 14, dài 3: 1.

## Màn 5: Giờ cao điểm

Lưới 6x7 (42 ô), bãi chờ 7 chỗ, 18 xe, 6 màu (White 3, Yellow 3, Blue 3, Brown 3, Red 3, Green 3), màn hướng dẫn: không (0 bước).

Bản đồ (số = id xe, mũi tên = hướng mũi xe, `#n` = rào mở sau n bộ 3, `##` = rào vĩnh viễn):

```
y=6 Bl15  W2<   W2    R11   R11>  Br14^
y=5 Bl15v Bl3<  Bl3   Y7<   Y7    Br14
y=4 Bl17  Y1^   W0    W0>   W4    W4>
y=3 Bl17v Y1    #1    #2    G13^  G16
y=2 R8    Y10   Y10>  G9    G13   G16v
y=1 R8    Br5<  Br5   G9v   ##    Br6
y=0 R8v   R12   R12>  .     .     Br6v
    x0    x1    x2    x3    x4    x5
```

| Id | Màu | Ô đuôi | Hướng | Dài | Ra được ngay? |
|---|---|---|---|---|---|
| 0 | White | (2,4) | Right | 2 | không |
| 1 | Yellow | (1,3) | Up | 2 | không |
| 2 | White | (2,6) | Left | 2 | không |
| 3 | Blue | (2,5) | Left | 2 | không |
| 4 | White | (4,4) | Right | 2 | có |
| 5 | Brown | (2,1) | Left | 2 | không |
| 6 | Brown | (5,1) | Down | 2 | có |
| 7 | Yellow | (4,5) | Left | 2 | không |
| 8 | Red | (0,2) | Down | 3 | có |
| 9 | Green | (3,2) | Down | 2 | có |
| 10 | Yellow | (1,2) | Right | 2 | không |
| 11 | Red | (3,6) | Right | 2 | không |
| 12 | Red | (1,0) | Right | 2 | không |
| 13 | Green | (4,2) | Up | 2 | không |
| 14 | Brown | (5,5) | Up | 2 | có |
| 15 | Blue | (0,6) | Down | 2 | không |
| 16 | Green | (5,3) | Down | 2 | không |
| 17 | Blue | (0,4) | Down | 2 | không |

| Rào | Ô | Mở sau (bộ 3) |
|---|---|---|
| 1 | (2,3) | 1 |
| 2 | (3,3) | 2 |
| 3 | (4,1) | 0 (vĩnh viễn) |

Kết quả solver:

- Giải được: **có**; chạy lại lời giải bằng `GameState` thì THẮNG.
- Lời giải DFS (18 nước): `4-0-6-14-8-5-11-12-9-16-17-15-2-3-1-7-13-10`; đỉnh bãi của lời giải này: 7.
- MinPeakBank = **4**, chỗ trống dư = 3, 3 sao khả thi: có (cần MinPeakBank <= 5, vì chơi không va chạm lần nào thì tiêu chí va chạm luôn đạt).
- Xe ra được ngay lúc đầu: 5, bị chặn: 13. Mật độ 88.1 %.
- Thua khi chơi ngẫu nhiên: 79 %; chơi tham lam id nhỏ nhất: thua.
- Theo hướng: Up 3, Down 6, Left 4, Right 5; theo độ dài: dài 2: 17, dài 3: 1.

## Công thức sao

`RunStats.Stars(maxBank, maxBlocked)` (`Assets/Scripts/Core/Achievements.cs`): mỗi sao một tiêu chí, số sao = 1 + số tiêu chí đạt. Ngưỡng mặc định lấy từ `GameConfig`: `starMaxBank` = 5, `starMaxBlocked` = 2; mỗi màn có thể ghi đè bằng `starMaxBank` / `starMaxBlocked` trong JSON (-1 hoặc thiếu = dùng mặc định).

| Sao | Tiêu chí |
|---|---|
| 1 | thắng màn |
| 2 | bãi chờ đông nhất (`MaxBank`) <= 5 xe |
| 3 | số lần chạm vào xe bị chặn / va chạm (`BlockedTaps`) <= 2 lần |

`MaxBank` tính cả xe thứ 3 vừa vào trước khi bộ 3 bị xoá, cùng cách tính với `MinPeakBank`, nên cột "Sao tối đa" ở bảng tổng quan = sao cao nhất mà người chơi hoàn hảo (không chạm xe bị chặn) đạt được.

## Thông số GameConfig.asset

Đọc từ `Assets/Settings/GameConfig.asset` bằng reflection (tên field, giá trị, tooltip). Các nhóm theo `[Header]` trong `GameConfig.cs`.

### Kích thước (đơn vị thế giới)

| Tên | Giá trị | Mô tả |
|---|---|---|
| `cellSize` | 1 | Cạnh một ô lưới. Đổi số này là phóng to/thu nhỏ cả bàn (camera tự căn lại). |
| `tileHeight` | 0.06 | Độ dày tấm ô lưới. |
| `floorMargin` | 0.35 | Viền sàn nhô ra ngoài mép lưới. |
| `floorThickness` | 0.3 |  |
| `carWidthRatio` | 0.78 | Bề ngang thân xe so với cạnh ô (0..1). |
| `carLengthGap` | 0.14 | Thân xe ngắn hơn length*cellSize một đoạn này để có khe giữa 2 xe nối đuôi. |
| `carHeight` | 0.45 | Chiều cao thân xe (chỉ dùng cho hộp dự phòng khi thiếu model FBX, và cho vòng sáng hướng dẫn). |
| `cabinHeight` | 0.25 | Chiều cao khối cabin/kính (hộp dự phòng khi thiếu model FBX, và cho vòng sáng hướng dẫn). |

### Chuyển động xe

| Tên | Giá trị | Mô tả |
|---|---|---|
| `exitStartSpeed` | 4 | Tốc độ lúc bắt đầu chạy (ô/giây). |
| `exitAcceleration` | 45 | Gia tốc lúc vọt (ô/giây^2). Lớn = xe vọt nhanh. |
| `roadSpeed` | 18 | Tốc độ tối đa của xe trên đường vòng (ô/giây). Nhỏ = xe đi chậm, lâu tới bãi chờ. |
| `turnRadius` | 0.6 | Bán kính bo cua trên đường (đơn vị thế giới). Lớn = cua rộng, mượt. |
| `cornerSpeed` | 10 | Tốc độ tối đa khi đang vào cua (ô/giây). |
| `parkSpeed` | 1.5 | Tốc độ khi tới ô bãi chờ (ô/giây). Xe giảm dần về mức này khi lái vào ô. |
| `parkDecel` | 40 | Độ phanh khi vào ô (ô/giây^2). Lớn = phanh gấp, vào ô muộn hơn. |
| `bankShiftTime` | 0.17 | Thời gian (giây) xe trong bãi trượt sang ô mới khi thứ tự bãi đổi. |
| `bankMaxSpeed` | 60 | Tốc độ tối đa khi xe trong bãi trượt sang ô khác (đơn vị/giây). |
| `bankCarScale` | 0.62 | Xe trong bãi thu nhỏ còn bao nhiêu lần. |

### Hiệu ứng

| Tên | Giá trị | Mô tả |
|---|---|---|
| `fxMaxParticles` | 60 | Số hạt khói/bụi sống cùng lúc tối đa (cả màn). Nhỏ = nhẹ máy hơn. |
| `dustColor` | RGBA(0.72, 0.68, 0.6, 0.6) #B8AD99 | Màu bụi (lúc vọt, lúc vào cua); alpha = độ đục lúc mới sinh. Tia va chạm dùng trắng. |
| `smokeColor` | RGBA(0.6, 0.57, 0.53, 0.5) #999187 | Màu khói xả sau đuôi xe; alpha = độ đục lúc mới sinh (mờ dần về 0). |
| `launchPitch` | 6 | Đầu xe ngóc lên bao nhiêu độ lúc vọt. |
| `launchPitchTime` | 0.15 | Thời gian ngóc đầu lúc vọt (giây). |
| `launchDustCount` | 3 | Số cụm bụi sau đuôi lúc vọt. |
| `smokeInterval` | 0.09 | Khoảng cách giữa 2 hạt khói xả (giây). |
| `smokeSize` | 0.14 | Kích thước tối đa của hạt khói (đơn vị thế giới). |
| `smokeLife` | 0.4 | Thời gian sống của hạt khói (giây): lớn dần rồi nhỏ lại. |
| `maxRoll` | 8 | Độ nghiêng thân tối đa khi vào cua (độ). |
| `rollFullRate` | 400 | Tốc độ xoay (độ/giây) mà ở đó thân nghiêng tối đa. Nhỏ = nghiêng nhạy hơn. |
| `parkPitch` | 4 | Xe chúi đầu bao nhiêu độ khi phanh vào ô. |
| `parkBounce` | 0.08 | Xe nhún phồng thêm bao nhiêu (tỉ lệ) khi vào ô. |
| `parkRingRadius` | 0.7 | Bán kính vòng sáng khi xe đỗ vào ô (đơn vị thế giới). |
| `parkRingDuration` | 0.35 | Thời gian vòng sáng khi đỗ (giây). |
| `sparkCount` | 6 | Số tia trắng bắn ra khi xe bị chặn va vào xe khác. |
| `matchWaveRadius` | 1.6 | Bán kính sóng tròn khi 3 xe nổ (đơn vị thế giới). |
| `matchWaveDuration` | 0.4 | Thời gian sóng tròn khi nổ (giây). |

### Xe bị chặn

| Tên | Giá trị | Mô tả |
|---|---|---|
| `blockedSpeed` | 9 | Tốc độ xe chạy tới chỗ bị chặn (ô/giây). |
| `blockedBounceDistance` | 0.12 | Xe giật lùi QUÁ chỗ cũ bao nhiêu ô trước khi về đúng chỗ. |
| `blockedReturnDuration` | 0.3 | Thời gian xe lùi về chỗ cũ (giây). |
| `blockerShakeAmount` | 0.07 | Biên độ rung của xe chặn (đơn vị). |
| `blockerShakeDuration` | 0.3 |  |

### Rào chắn

| Tên | Giá trị | Mô tả |
|---|---|---|
| `barrierScale` | 1 | Phóng to/thu nhỏ mô hình rào (Barrier.fbx dài 0.86 ô khi = 1). |
| `barrierLabelLift` | 0.3 | Nhãn số đếm ngược nằm cao hơn đỉnh rào bao nhiêu (đơn vị thế giới). |
| `barrierLabelSize` | 0.4 | Đường kính nền tròn của nhãn số (đơn vị thế giới). |
| `barrierLabelColor` | RGBA(1, 1, 1, 1) #FFFFFF | Màu chữ số trên nhãn. |
| `barrierLabelBackColor` | RGBA(0.03, 0.06, 0.18, 1) #080F2E | Màu nền tròn sau chữ số (tối để chữ trắng dễ đọc). |
| `barrierLabelRimColor` | RGBA(0.3, 0.65, 1, 1) #4CA6FF | Màu viền nền tròn của nhãn số. |
| `barrierOpenDuration` | 0.55 | Thời gian rào mở (nâng lên rồi thu nhỏ biến mất), giây. |
| `barrierLiftHeight` | 0.9 | Rào nâng lên cao bao nhiêu khi mở (đơn vị thế giới). |
| `barrierFxColor` | RGBA(0.35, 0.7, 1, 0.85) #59B2FF | Màu khói/vòng sáng khi rào mở; alpha = độ đục lúc sinh. |
| `barrierRingRadius` | 1.3 | Bán kính vòng sáng khi rào mở (đơn vị thế giới). |
| `barrierPuffCount` | 8 | Số hạt khói xanh khi rào mở. |

### Bãi chờ

| Tên | Giá trị | Mô tả |
|---|---|---|
| `bankSlotSpacing` | 0.6 | Khoảng cách giữa tâm 2 ô bãi chờ. Số ô bãi lấy từ bankSize trong JSON. |
| `bankOffsetFromBoard` | 0.8 | Khoảng trống giữa mép dưới bàn chơi và bãi chờ. |

### Match / kết thúc

| Tên | Giá trị | Mô tả |
|---|---|---|
| `matchPopDuration` | 0.4 | Thời gian hiệu ứng nổ khi đủ 3 xe cùng màu (giây). |
| `matchPopScale` | 1.35 | Xe phồng lên tới mức này rồi mới biến mất. |
| `burstCount` | 8 | Số mảnh vỡ khi 3 xe nổ. |
| `resultDelay` | 0.3 | Đợi bao lâu sau khi mọi xe đứng yên mới hiện bảng thắng/thua (giây). |

### Camera

| Tên | Giá trị | Mô tả |
|---|---|---|
| `cameraPitch` | 55 | Góc nghiêng camera (độ). 90 = nhìn thẳng từ trên xuống. |
| `cameraFov` | 32 | Góc mở camera dọc (độ). Nhỏ = gần kiểu chiếu song song. |
| `cameraPadding` | 0.5 | Lề thêm quanh bàn + bãi chờ khi tự căn camera (đơn vị thế giới). |
| `hudReserve` | 150 | Chiều cao vùng HUD phía trên (đơn vị Canvas 1080x1920) camera chừa lại. |
| `tutorialReserve` | 230 | Chừa thêm chỗ cho hộp hướng dẫn nhỏ phía trên (chỉ màn isTutorial); hộp cao 150, bắt đầu cách mép trên 158; thêm chỗ cho huy hiệu rào phía trên bàn. |
| `bottomReserve` | 40 | Chừa lề dưới (đơn vị Canvas). |
| `shadowDistance` | 30 | Khoảng cách đổ bóng (nhỏ = bóng nét hơn). |

### Màu sắc

| Tên | Giá trị | Mô tả |
|---|---|---|
| `palette` | Red = RGBA(0.93, 0.2, 0.22, 1) #ED3338; Blue = RGBA(0.2, 0.45, 0.96, 1) #3373F5; Green = RGBA(0.22, 0.78, 0.34, 1) #38C757; Yellow = RGBA(1, 0.84, 0.15, 1) #FFD626; Purple = RGBA(0.62, 0.34, 0.9, 1) #9E57E6; Orange = RGBA(1, 0.52, 0.08, 1) #FF8514; Pink = RGBA(1, 0.5, 0.76, 1) #FF80C2; Cyan = RGBA(0.1, 0.85, 0.9, 1) #1AD9E6; White = RGBA(0.96, 0.96, 0.96, 1) #F5F5F5; Brown = RGBA(0.55, 0.32, 0.15, 1) #8C5226 | Bảng màu xe: tên phải khớp trường color trong JSON (không phân biệt hoa thường). Màu lạ -> hồng tím + cảnh báo. |
| `backgroundColor` | RGBA(0.74, 0.85, 0.93, 1) #BDD9ED | Nền camera = màu sương mù (màu trời nhạt) để cỏ ở xa tan vào nền. Sảnh có nền UI đặc nên không thấy. |
| `cabinColor` | RGBA(0.14, 0.19, 0.27, 1) #243045 |  |
| `headlightColor` | RGBA(1, 0.97, 0.8, 1) #FFF7CC |  |
| `highlightColor` | RGBA(1, 0.9, 0.15, 1) #FFE626 |  |

### Bối cảnh (bãi đỗ / đường / cỏ)

| Tên | Giá trị | Mô tả |
|---|---|---|
| `asphaltColor` | RGBA(0.2, 0.21, 0.24, 1) #33363D | Nền nhựa đường của bãi đỗ (bàn chơi + bãi chờ). |
| `lineColor` | RGBA(0.93, 0.93, 0.88, 1) #EDEDE0 | Vạch sơn trắng: chia ô bàn, chia ô bãi chờ, vạch đứt giữa đường. |
| `curbColor` | RGBA(0.66, 0.67, 0.64, 1) #A8ABA3 | Lề đường (bờ thấp) bao quanh bãi đỗ. |
| `roadColor` | RGBA(0.31, 0.32, 0.35, 1) #4F5259 | Mặt đường nhựa chạy vòng quanh bãi đỗ. |
| `grassColor` | RGBA(0.42, 0.62, 0.36, 1) #6B9E5C | Mặt cỏ ngoài cùng (che kín nền camera). Dịu hơn màu xe để xe nổi bật. |
| `treeLeafColor` | RGBA(0.3, 0.55, 0.32, 1) #4C8C52 | Thân cây. |
| `treeTrunkColor` | RGBA(0.45, 0.32, 0.22, 1) #735238 |  |
| `grassLightColor` | RGBA(0.48, 0.67, 0.41, 1) #7AAB69 | Mảng cỏ sáng rải trên nền cỏ cho bớt phẳng. |
| `grassDarkColor` | RGBA(0.38, 0.57, 0.33, 1) #619154 | Mảng cỏ sẫm rải trên nền cỏ cho bớt phẳng. |
| `sidewalkColor` | RGBA(0.75, 0.71, 0.64, 1) #BFB5A3 | Vỉa hè lát gạch (dải ngoài đường vòng). |
| `sidewalkJointColor` | RGBA(0.65, 0.61, 0.54, 1) #A69C8A | Ron giữa các viên gạch vỉa hè. |
| `pineColor` | RGBA(0.25, 0.47, 0.3, 1) #40784C | Tán cây thông (hình nón). |
| `bushColor` | RGBA(0.33, 0.58, 0.33, 1) #549454 | Bụi cây thấp và hàng rào cây. |
| `flowerColors` | RGBA(0.97, 0.78, 0.83, 1) #F7C7D4; RGBA(0.8, 0.76, 0.95, 1) #CCC2F2; RGBA(0.99, 0.94, 0.7, 1) #FCF0B2; RGBA(0.98, 0.97, 0.94, 1) #FAF7F0 | Màu hoa pastel trong bồn hoa (chọn luân phiên). Giữ nhạt để không trùng màu xe. |
| `wallColors` | RGBA(0.93, 0.87, 0.75, 1) #EDDEBF; RGBA(0.85, 0.8, 0.74, 1) #D9CCBD; RGBA(0.79, 0.85, 0.88, 1) #C9D9E0; RGBA(0.92, 0.8, 0.74, 1) #EBCCBD | Tường nhà/cửa hàng (chọn luân phiên). Màu kem nhạt, không chói. |
| `roofColors` | RGBA(0.7, 0.46, 0.4, 1) #B27566; RGBA(0.46, 0.53, 0.6, 1) #758799; RGBA(0.52, 0.6, 0.5, 1) #859980 | Mái nhà (chọn luân phiên). Màu dịu, tránh đỏ/xanh bão hoà của xe. |
| `windowColor` | RGBA(0.6, 0.76, 0.85, 1) #99C2D9 | Cửa sổ nhà. |
| `doorColor` | RGBA(0.55, 0.42, 0.34, 1) #8C6B57 | Cửa ra vào và mái hiên cửa hàng. |
| `signColor` | RGBA(0.32, 0.47, 0.7, 1) #5278B2 | Biển báo P bãi đỗ (nền biển). |
| `benchColor` | RGBA(0.6, 0.47, 0.35, 1) #997859 | Ghế đá và thùng rác. |
| `sunColor` | RGBA(1, 0.94, 0.84, 1) #FFF0D6 | Ánh nắng (đèn Directional). Ấm dịu. Đổi xong chạy lại SceneBuilder.Rebuild. |
| `ambientSkyColor` | RGBA(0.52, 0.6, 0.72, 1) #8599B8 | Ambient: màu trời (mặt hướng lên). Đổi xong chạy lại SceneBuilder.Rebuild. |
| `ambientGroundColor` | RGBA(0.44, 0.4, 0.36, 1) #70665C | Ambient: màu đất (mặt hướng xuống, bóng đổ ấm). Đổi xong chạy lại SceneBuilder.Rebuild. |

### Hướng dẫn cầm tay

| Tên | Giá trị | Mô tả |
|---|---|---|
| `tutorialDimAlpha` | 0.5 | Độ tối (0-1) phủ lên mọi thứ ngoài mục tiêu khi bước hướng dẫn có lockToHighlight. |
| `guideTapPeriod` | 1.1 | Chu kỳ một lần 'nhấn' của ngón tay chỉ (giây). |
| `guidePulseSpeed` | 6 | Tốc độ vòng sáng nhịp đập quanh mục tiêu (rad/giây). |
| `guideGlideSpeed` | 10 | Tốc độ ngón tay/vòng sáng trượt sang mục tiêu mới (càng lớn càng nhanh). |
| `tutorialTextSlideTime` | 0.3 | Thời gian chữ hướng dẫn mới trượt/mờ vào (giây). |
| `tutorialNudgeTime` | 0.4 | Thời gian ngón tay nhún + hộp chữ lắc khi chạm nhầm xe bị khoá (giây). |
| `tutorialPanelDelay` | 0.45 | Sau khi hoạt ảnh xe xong, đợi bấy nhiêu giây rồi mới mở bảng thông tin lớn (giây). |

### Khen thưởng

| Tên | Giá trị | Mô tả |
|---|---|---|
| `comboTapWindow` | 3 | Số lượt chạm tối đa chứa 2 lần ghép liên tiếp thì tính Combo (3: ghép ở lượt 5 và lượt 7 là combo). |
| `praiseDuration` | 1.2 | Thời gian chữ khen bật lên rồi bay lên mờ dần (giây). |
| `praiseFontSize` | 96 | Cỡ chữ khen (đơn vị Canvas). |
| `praiseRise` | 170 | Chữ khen bay lên bao nhiêu (đơn vị Canvas). |
| `starMaxBank` | 5 | Sao 2: bãi chờ đông nhất không quá số xe này (mặc định cho mọi màn; JSON starMaxBank ghi đè theo màn). |
| `starMaxBlocked` | 2 | Sao 3: số lần chạm vào xe bị chặn (va chạm) không quá số này (mặc định cho mọi màn; JSON starMaxBlocked ghi đè theo màn). Sao 1 = thắng màn. |
| `starPopInterval` | 0.35 | Khoảng cách giữa 2 ngôi sao hiện lần lượt trên bảng thắng (giây). |
| `starPopDuration` | 0.45 | Thời gian một ngôi sao nảy vào (giây). |
| `confettiPerSide` | 45 | Số mảnh pháo giấy bắn ra từ MỖI góc khi thắng. |
| `confettiLife` | 2.6 | Thời gian sống của mảnh pháo giấy (giây). |
| `confettiGravity` | 1500 | Lực kéo xuống của pháo giấy (đơn vị Canvas/giây^2). |
| `toastDuration` | 2.5 | Thời gian toast thành tựu hiện cả vào + giữ + ra (giây). |
| `toastSlideTime` | 0.35 | Thời gian toast trượt vào / ra (giây). |

### Vật liệu

| Tên | Giá trị | Mô tả |
|---|---|---|
| `baseMaterial` | CarBase (Material) | Material Standard gốc; mọi màu được nhân bản từ đây (SceneBuilder tự gán). |
| `fxMaterial` | FxFade (Material) | Material Standard chế độ Fade (Assets/Materials/FxFade.mat) cho khói, bụi, vòng sáng, mảnh vỡ: mờ dần bằng alpha. |
