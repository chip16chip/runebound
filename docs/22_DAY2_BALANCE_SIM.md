# Ngày 4–7 — Mô phỏng sát thương và cân bằng (07/12/2026)

Chạy không cần Unity: `tools/balance_sim` biên dịch trực tiếp `GameRules.cs` + `GameSession.cs` (bản đang có trên nhánh `day2-gameplay`) bằng .NET 10, mô phỏng bước 1/60 s, 300 trận mỗi cấu hình, seed cố định.

```powershell
dotnet run -c Release --project tools/balance_sim -- 300
```

Lưu ý: `.gitignore` đang bỏ qua `*.csproj`, nên khi commit cần `git add -f tools/balance_sim/BalanceSim.csproj`.

## Giả định của mô phỏng

- Nét vẽ = mẫu hình của rune được lấy điểm lại theo khoảng cách cố định, cộng rung ngón tay ngẫu nhiên. `MatchController` chỉ lấy điểm khi ngón tay đã đi > 3 px, nên khoảng cách điểm phụ thuộc tốc độ vẽ. Có 3 hồ sơ vẽ (nhanh / thường / chậm).
- Hồ sơ "Vẽ nhanh" khớp số đo Play mode hôm nay: Ngôi sao 100% → 56 (mô phỏng 56), Rồng 86% → 47 (mô phỏng 46 ở p = 0,85).
- Người phòng thủ giả: vẽ xong một hình mất 1,5–4 s (±20%), bắn ngay vào quái gần cổng nhất (giống game), CNN nhận đúng 50–95% số lần.
- Người thả quái giả: chạm cách nhau ≥ 0,4 s, thả ở nửa trên sân (y 0,31–0,45).
- Chưa mô phỏng: người thật chọn mục tiêu khác, độ trễ do AR/khung hình, model nhận sai sang hình khác.

## Kết luận chính

1. **Chế độ phòng thủ hiện tại không thể thắng 10 màn**, kể cả ở mức Dễ, với người chơi vẽ nhanh nhất (1,5 s/hình) và nhận diện 95%: 0% thắng ở mọi cấu hình. Dễ thường thua ở màn 6–7, Khó ở màn 5–6.
   - Lý do: một phát mạnh nhất ~64 sát thương, tức tối đa ~43 sát thương/giây. Màn 7 mức Dễ có ~1.220 HP quái, mà từ con đầu xuất hiện đến con cuối chạm cổng chỉ ~23 s (tối đa ~980 sát thương). Màn 10 cần ~3.760 HP (Dễ) hoặc ~5.880 HP (Khó) trong ~20 s.
   - HP quái tăng theo cả tier (gần 1 tier/màn, Vua Kẹo 230 HP) lẫn hệ số +9%/màn, còn sát thương người chơi không tăng.
2. **Phần độ phức tạp nặng hơn phần thưởng nhận diện**:
   - Độ phức tạp đóng góp 0–30, thưởng nhận diện chỉ 0–19,8 (Rồng p = 1).
   - Vẽ chậm làm độ phức tạp chạm trần 1,0 với mọi hình. Khi đó nét nguệch ngoạc gây 44, hình đúng nhất 64.
   - Cùng một hình Vòng tròn gây 32 khi vẽ nhanh nhưng 52 khi vẽ chậm, vì công thức đếm "góc gắt" trên từng 3 điểm liên tiếp nên đếm cả rung tay.
   - Cùng một hình nhận diện được, sát thương thay đổi tới 1,6 lần chỉ vì tốc độ vẽ.
3. **Đấu với bot bị lệch hẳn về hai phía**:
   - Bot Dễ (22 sát thương/1,8 s) thua 100% với mọi chiến thuật.
   - Bot Khó (38/1 s) thắng 100% trừ khi người chơi dồn tier 9. Dồn tier 9 thắng 100% chỉ với 4 con: Vua Kẹo 230 HP cần ~6 s để bot hạ, nhưng chỉ ~3,5 s là tới cổng, và mỗi con lọt trừ 26 HP.
   - Vì vậy chế độ đấu có một chiến thuật duy nhất đúng.

Đã đối chiếu với `reference/static/index.html`: công thức HP (+9%/màn), tốc độ (+5,5%/màn), tier `(wave-1)·0,96 + random·2` và bảng quái giống hệt bản port. Khác biệt duy nhất: reference tính tốc độ theo pixel của cửa sổ thật, còn bản Unity quy về chiều cao chuẩn 720 px (đã duyệt). Trên màn hình desktop cao hơn 720 px, quái trong reference đi chậm hơn một chút, nhưng không đủ bù vài nghìn HP ở các màn cuối. Như vậy đây là vấn đề cân bằng của thiết kế gốc, không phải lỗi port. Cần bạn quyết định có chỉnh hay không.

## Hướng chỉnh đề xuất (chưa làm, chờ duyệt)

| Vấn đề | Hướng chỉnh | Cách kiểm |
| --- | --- | --- |
| Phòng thủ không thắng được | Giảm tăng trưởng HP (ví dụ bỏ +9%/màn hoặc tier tăng 0,6/màn thay vì 0,96), hoặc tăng sát thương theo màn | Chạy lại sim, mục tiêu: người vẽ 2,5 s/85% thắng Dễ ~70–90%, Khó ~20–40% |
| Sát thương phụ thuộc tốc độ vẽ | Lấy mẫu lại nét theo khoảng cách cố định trước khi tính độ phức tạp, hoặc giảm trọng số độ phức tạp, tăng trọng số nhận diện | Bảng mục 1 cho ra cùng sát thương ở cả 3 hồ sơ vẽ |
| Đấu: dồn tier 9 luôn thắng, bot Dễ luôn thua | Tăng giá tier 9 hoặc HP cổng ở chế độ đấu; bot Dễ bắn nhanh hơn | Mục 5: không chiến thuật nào thắng > 80% với bot Khó |

## Đã chỉnh 08/12/2026 (theo phản hồi: sát thương nhỏ, Khó quá khó, quái chạy nhanh)

Mô phỏng được hiệu chỉnh theo 2 phiên chơi thật trên POCO X4 GT: độ phức tạp 0,3–0,7 mỗi hình (hồ sơ "vẽ nhanh"), ~2,2–3 s mỗi phát, nhận diện 58–72%. Với luật cũ, người chơi trung bình thua màn 5 mức Khó trong mô phỏng, đúng như trận thật (thua màn 5).

| Thông số | Reference (cũ) | Mới |
| --- | --- | --- |
| Sát thương | round(14 + 30c + 18·bonus) | **round(22 + 30c + 36·bonus)** |
| HP quái tăng theo màn | +9%/màn | **không tăng** |
| Tốc độ quái tăng theo màn | +5,5%/màn | **không tăng** |
| Tier quái tăng theo màn | 0,96 tier/màn (màn 10: tier 8–9) | **0,4 tier/màn (màn 10: tier 3–5)** |
| Hồi cổng mỗi màn | 12 HP | **25 HP** |
| Dễ (HP / tốc độ / giãn cách sinh) | 0,8 / 0,75 / 1,15 | **0,7 / 0,7 / 1,2** |
| Khó (HP / tốc độ / giãn cách sinh) | 1,25 / 1,2 / 0,75 | **0,85 / 0,8 / 1,0** |

Sát thương mỗi phát (vẽ nhanh, p = 0,85): Tia chớp 26 → 37, Vòng tròn 31 → 46, Kiếm 40 → 58, Vương miện 48 → 70, Rồng 46 → 71, Ngôi sao 54 → 72; nét không nhận diện 22–44 → 30–52. Thưởng nhận diện giờ nặng gần bằng độ phức tạp.

Kết quả mô phỏng (300 trận mỗi ô, hồ sơ vẽ nhanh):

| Người chơi | Dễ: cũ → mới | Khó: cũ → mới |
| --- | --- | --- |
| Giỏi: 1,8 s/hình, nhận 90% | 0% (màn 6,9) → **100%** | 0% (màn 5,2) → **100%**, còn 62 HP |
| Trung bình: 2,5 s/hình, nhận 75% | 0% (màn 6,0) → **99%** | 0% (màn 5,0) → **28%**, TB tới màn 10 |
| Mới chơi: 3,5 s/hình, nhận 60% | 0% (màn 5,4) → **4%**, TB tới màn 9,8 | 0% (màn 4,3) → **0%**, TB tới màn 8,7 |

Chưa đổi: chế độ đấu với bot (bot Dễ vẫn luôn thua, dồn tier 9 vẫn luôn thắng bot Khó), lỗ hổng vạch thẳng = Kiếm. Chế độ đấu không dùng hệ số Dễ/Khó và hồi máu nên không bị ảnh hưởng.

Lệnh xem nhanh: `dotnet run -c Release --project tools/balance_sim -- quick 300`.

## Mức Khó tách khỏi Dễ (08/12/2026, lần 2)

Phản hồi sau khi chơi bản Balance: Dễ ổn (quái ra chậm từ rìa xa, chắc thắng); Khó chưa khác Dễ đủ nhiều. Người chơi thật thắng cả hai, cổng 100 HP, bắn 1,2 s/phát, nhận 83%.

Thay đổi chỉ cho mức Khó (Dễ và chế độ đấu giữ nguyên):
- **Sinh quái nhiều hướng, nhiều khoảng cách** (`GameRules.VariedSpawn`): 50% từ rìa xa ở độ sâu ngẫu nhiên tới y = 0,35 (gần cổng hơn), 25% từ cạnh trái, 25% từ cạnh phải (y 0,05–0,45); mọi con đi chéo về một điểm cổng ngẫu nhiên x 0,3–0,7.
- **Số quái ×1,6** (màn 1: 5 con, màn 10: 19 con; Dễ vẫn 3 → 12).
- Hệ số Khó HP / tốc độ / giãn cách: 0,85 / 0,8 / 1,0 → **0,85 / 0,9 / 0,9**.

Mô phỏng (200 trận mỗi ô, hồ sơ vẽ nhanh):

| Người chơi | Dễ | Khó (bản Balance) | Khó (mới) |
| --- | --- | --- | --- |
| Rất nhanh: 1,2 s/hình, nhận 83% | 100% | 100%, còn 65 HP | **67%**, còn 29 HP |
| Giỏi: 1,8 s/hình, nhận 90% | 100% | 100%* | **0%**, TB tới màn 9 |
| Trung bình: 2,5 s/hình, nhận 75% | 100% | 28% | **0%**, TB tới màn 7,5 |
| Mới chơi: 3,5 s/hình, nhận 60% | 4% | 0% | **0%**, TB tới màn 6 |

\* số của bảng trước, đo với 300 trận.

Mức Khó giờ là chế độ cho người chơi đã quen tay; người chơi thật bắn tốt hơn người chơi giả (phiên Balance thắng tuyệt đối, mô phỏng dự báo mất ~35 HP), nên mục tiêu là người chơi nhanh thắng ~2/3 trong mô phỏng.

## Quái khủng và quái đa dạng ở mức Khó (08/12/2026, lần 3)

Phản hồi sau khi chơi bản HardSpawn (thua màn 9): quái chưa đa dạng, chưa có quái khủng; quái thường bị Vòng tròn hạ 1 phát. Yêu cầu: 2–3 màn cuối có vài con quái bự.

Thay đổi chỉ cho mức Khó:
- **Quái khủng cuối màn 8/9/10: 2/3/4 con**, xen kẽ Rồng Con (155 HP) và Vua Kẹo (230 HP); to gấp 1,7 lần, thanh máu đỏ, đi chậm (×0,55), luôn vào từ rìa xa, cách nhau 3 lần nhịp sinh thường; lọt cổng trừ 20 HP. HUD báo "Cuối màn có N quái khủng!".
- **Tier trải rộng hơn** (`VariedSpawnTier`): 3 tier ngẫu nhiên, tăng 0,3/màn (màn 1: tier 0–2, màn 10: tier 2–5). Kích thước quái tăng theo tier ở cả hai mức.
- Hệ số Khó HP / tốc độ / giãn cách / số quái: 0,85 / 0,9 / 0,9 / ×1,6 → **1,0 / 0,8 / 0,9 / ×1,2** (ít quái thường hơn nhưng trâu hơn; tier 3 trở lên cần ≥ 2 phát Vòng tròn). Màn 10: 14 quái thường + 4 quái khủng (Dễ: 12).

Thử các bộ trong mô phỏng: để quái khủng ×1,6–2,2 HP và ra sát nhau thì người chơi rất nhanh luôn thua ở màn 9–10 (0–4% thắng), nên chọn quái khủng giữ HP gốc của tier, ra giãn cách.

| Người chơi | Khó HardSpawn | Khó mới (quái khủng) |
| --- | --- | --- |
| Rất nhanh: 1,2 s/hình, nhận 83% | 67% | **83%**, còn 35 HP |
| Giỏi: 1,8 s/hình, nhận 90% | 0%, tới màn 9 | 0%, tới màn 9,2 |
| Trung bình: 2,5 s/hình, nhận 75% | 0%, tới màn 7,5 | 0%, tới màn 8,1 |

Lần chơi thật bản HardSpawn kém hơn mô phỏng (thua màn 9 khi mô phỏng báo 67% thắng; nhận diện thật 69% thay vì 83%), nên bản này nhích về phía dễ hơn một chút. Lệnh chẩn đoán từng màn: `dotnet run -c Release --project tools/balance_sim -- waves 200`.

## Quái khủng trâu hơn (08/12/2026, lần 4)

Chơi thật bản Boss: thắng Khó, 0 lần bị trúng, 1,1 s/phát, nhận 93% (110/111 Vòng tròn), hạ mỗi quái khủng trong ~3 s. Theo yêu cầu "quái khủng trâu hơn": `BossHp` 1,0 → **2,5** (Rồng Con 388 HP, Vua Kẹo 575 HP), giãn cách giữa quái khủng 3 → **2** nhịp. Quái thường giữ nguyên.

| Người chơi (mô phỏng, 200 trận) | Quái khủng ×1,0, giãn 3 | ×2,0, giãn 3 | ×2,0, giãn 2 | **×2,5, giãn 2 (chọn)** |
| --- | --- | --- | --- | --- |
| Bạn (phiên 13:00): 1,1 s/hình, nhận 93% | 100%, còn 64 HP | 85% | 77% | **63%**, còn 11 HP |
| Rất nhanh: 1,2 s/hình, nhận 83% | 83% | 32% | 23% | **12%** |
| Giỏi: 1,8 s/hình, nhận 90% | 0% | 0% | 0% | **0%**, tới màn 9 |

Ở bản trước, người chơi thật thắng với 100 HP trong khi mô phỏng chỉ dự báo còn 64 HP. Vì người chơi thật vẫn mạnh hơn mô phỏng, tôi chọn mức có tỉ lệ thắng mô phỏng thấp nhất trong các bộ đã thử.

## Chặn vạch thẳng = Kiếm (08/12/2026, lần 5)

Log điện thoại 08/12 (mọi phát được nhận diện, chia theo độ phức tạp): Kiếm < 0,05 có 62 phát, 0,1–0,2 có 2, ≥ 0,2 có 24; Vòng tròn, Ngôi sao, Vương miện, Rồng gần như toàn ≥ 0,1. Hình thật hầu như luôn ≥ 0,1, còn vạch quẹt nhanh < 0,05. Thêm `MinRuneComplexity = 0,1`: dưới ngưỡng này phát bắn là **hình tự do** (không thưởng nhận diện) dù model đoán ≥ 0,7. Màn hình ghi "Nét quá đơn giản (AI đoán Kiếm …)". Mô phỏng phòng thủ không đổi, vì hình mô phỏng nhỏ nhất (Tia chớp) có độ phức tạp trung bình 0,26.

## Cân bằng đấu với bot (08/12/2026, lần 5)

Lệnh `dotnet run -c Release --project tools/balance_sim -- duel 200`. Bản trước: bot Dễ thua mọi chiến thuật, bot Khó thua 100% khi dồn tier 9. Nguyên nhân: tier 9 có HP trên mỗi năng lượng gấp ~3 lần tier 0 (38 so với 13) và tới cổng trước khi bot kịp hạ.

Đã chỉnh:

- Giá quái 2/3/3/5/6 → **2/3/4/6/10** NL (tier 0/2/3/6/9).
- Quái càng to càng phải thả xa cổng: y tối đa `0,45 − 0,025·tier` (tier 9 → 0,225).
- Bot Dễ 22 dmg/1,8 s → **26 dmg/1,6 s**, đủ hạ tier 0 trong một phát.
- Bot Khó 38 dmg/1 s → **40 dmg/0,85 s**.

| Chiến thuật (200 trận) | Bot Dễ: người chơi thắng | Bot Khó: người chơi thắng |
| --- | --- | --- |
| Spam tier 0 | 0% | 0% |
| Đầy NL rồi xả bầy tier 0 | 0% | 0% |
| Spam tier 2/3 | 100% | 0% |
| Đầy NL rồi xả tier 2/3 | 100% | 0% |
| Dồn tier 6 | 100% | 0% |
| Dồn tier 9 | 100% | 0% (bot còn 74 HP) |
| Tier 6 dẫn đầu + bầy tier 0 | 100% | 0% |
| **Tier 9 dẫn đầu + bầy tier 0** | 100% | **60%** |
| Ngẫu nhiên (chọn rồi để dành NL) | 100% | 0% (bot còn 86 HP) |

Bot Dễ thắng được người chỉ spam quái rẻ nhất; mọi cách khác thắng bot Dễ. Bot Khó chỉ thua lối phối hợp: quái to đi đầu hút đạn, bầy nhỏ lọt theo sau. Không chiến thuật nào vượt 80%. Thử thêm: Khó 0,8 s → mọi chiến thuật ≤ 2%; 0,9 s → phối hợp 88%; 1 s (giá mới) → dồn tier 9 vẫn 100%. Mô phỏng chưa có người chơi chọn vị trí thả khéo (thả lệch hai bên) nên người thật có thể thắng nhiều hơn.

## Kết quả đầy đủ (luật reference ban đầu, chạy 07/12)

## 1. Sát thương mỗi phát — Vẽ nhanh: hình 500 px, điểm cách 12 px, rung 0.8 px (200 mẫu)

| Hình | Level | Complexity TB | Sát thương p=1.0 | p=0.85 | p=0.70 | Không nhận diện (p<0.7) |
| --- | --- | --- | --- | --- | --- | --- |
| Vòng tròn | 2 | 0.35 | 32.3 | 31.3 | 30.3 | 24.3 |
| Tia chớp | 1 | 0.26 | 25.7 | 25.5 | 24.7 | 21.7 |
| Ngôi sao | 3 | 1.00 | 56.0 | 54.0 | 52.0 | 44.0 |
| Kiếm | 3 | 0.53 | 42.1 | 40.1 | 38.1 | 30.1 |
| Vương miện | 4 | 0.69 | 50.4 | 48.4 | 45.6 | 34.5 |
| Rồng | 5 | 0.51 | 49.0 | 46.1 | 43.2 | 29.7 |
| Nguệch ngoạc | – | 0.41 | – | – | – | 26.3 |

## 1. Sát thương mỗi phát — Vẽ thường: hình 500 px, điểm cách 8 px, rung 1 px (200 mẫu)

| Hình | Level | Complexity TB | Sát thương p=1.0 | p=0.85 | p=0.70 | Không nhận diện (p<0.7) |
| --- | --- | --- | --- | --- | --- | --- |
| Vòng tròn | 2 | 0.82 | 46.6 | 45.5 | 44.2 | 38.7 |
| Tia chớp | 1 | 0.74 | 40.2 | 39.4 | 39.1 | 36.2 |
| Ngôi sao | 3 | 1.00 | 56.0 | 54.0 | 52.0 | 44.0 |
| Kiếm | 3 | 0.99 | 55.8 | 53.9 | 51.9 | 43.9 |
| Vương miện | 4 | 1.00 | 60.0 | 57.0 | 55.0 | 44.0 |
| Rồng | 5 | 1.00 | 63.9 | 60.9 | 57.9 | 43.9 |
| Nguệch ngoạc | – | 0.76 | – | – | – | 37.0 |

## 1. Sát thương mỗi phát — Vẽ chậm: hình 400 px, điểm cách 4 px, rung 1.5 px (200 mẫu)

| Hình | Level | Complexity TB | Sát thương p=1.0 | p=0.85 | p=0.70 | Không nhận diện (p<0.7) |
| --- | --- | --- | --- | --- | --- | --- |
| Vòng tròn | 2 | 1.00 | 52.0 | 51.0 | 50.0 | 44.0 |
| Tia chớp | 1 | 1.00 | 48.0 | 47.0 | 47.0 | 44.0 |
| Ngôi sao | 3 | 1.00 | 56.0 | 54.0 | 52.0 | 44.0 |
| Kiếm | 3 | 1.00 | 56.0 | 54.0 | 52.0 | 44.0 |
| Vương miện | 4 | 1.00 | 60.0 | 57.0 | 55.0 | 44.0 |
| Rồng | 5 | 1.00 | 64.0 | 61.0 | 58.0 | 44.0 |
| Nguệch ngoạc | – | 0.99 | – | – | – | 43.8 |

Các mục sau dùng hồ sơ: Vẽ thường: hình 500 px, điểm cách 8 px, rung 1 px

## 2. Áp lực từng màn (giá trị kỳ vọng, chế độ phòng thủ)

| Màn | Số quái | Tier TB | HP/quái TB Dễ | Khó | Tổng HP Dễ | Khó | Thời gian đi tới cổng (s) Dễ | Khó | Giãn cách sinh (s) Dễ | Khó |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 3 | 0.5 | 24 | 38 | 73 | 114 | 32.6 | 20.4 | 1.97 | 1.28 |
| 2 | 4 | 1.5 | 34 | 53 | 137 | 213 | 26.2 | 16.4 | 1.86 | 1.22 |
| 3 | 5 | 2.4 | 46 | 72 | 230 | 359 | 21.1 | 13.2 | 1.76 | 1.15 |
| 4 | 6 | 3.4 | 62 | 97 | 371 | 580 | 17.1 | 10.7 | 1.66 | 1.08 |
| 5 | 7 | 4.3 | 82 | 128 | 572 | 894 | 14.4 | 9.0 | 1.55 | 1.01 |
| 6 | 8 | 5.3 | 106 | 166 | 849 | 1327 | 12.4 | 7.7 | 1.45 | 0.95 |
| 7 | 9 | 6.3 | 136 | 212 | 1222 | 1909 | 10.7 | 6.7 | 1.35 | 0.88 |
| 8 | 10 | 7.2 | 173 | 271 | 1734 | 2710 | 9.3 | 5.8 | 1.24 | 0.81 |
| 9 | 11 | 8.2 | 242 | 378 | 2659 | 4155 | 8.1 | 5.1 | 1.14 | 0.74 |
| 10 | 12 | 8.8 | 313 | 490 | 3762 | 5878 | 7.4 | 4.6 | 1.04 | 0.68 |

## 3. Chế độ phòng thủ: người chơi giả (300 trận mỗi dòng)

| Người chơi | Độ khó | Thắng % | Màn TB khi kết thúc | Màn thua sớm nhất (P10) | HP cổng cuối TB (trận thắng) | Lần cổng bị trúng TB | Thời lượng TB (phút) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Trộn 6 hình, vẽ 1.5s, nhận 85% | Dễ | 0 | 7.3 | 7 | – | 10.4 | 1.9 |
| Trộn 6 hình, vẽ 1.5s, nhận 85% | Khó | 0 | 6.0 | 6 | – | 11.0 | 1.3 |
| Trộn 6 hình, vẽ 2.0s, nhận 85% | Dễ | 0 | 7.0 | 7 | – | 11.0 | 1.9 |
| Trộn 6 hình, vẽ 2.0s, nhận 85% | Khó | 0 | 5.4 | 5 | – | 11.1 | 1.3 |
| Trộn 6 hình, vẽ 2.5s, nhận 85% | Dễ | 0 | 6.4 | 6 | – | 11.0 | 1.9 |
| Trộn 6 hình, vẽ 2.5s, nhận 85% | Khó | 0 | 5.0 | 5 | – | 11.0 | 1.3 |
| Trộn 6 hình, vẽ 3.0s, nhận 85% | Dễ | 0 | 6.0 | 6 | – | 10.9 | 1.9 |
| Trộn 6 hình, vẽ 3.0s, nhận 85% | Khó | 0 | 5.0 | 5 | – | 11.3 | 1.3 |
| Trộn 6 hình, vẽ 4.0s, nhận 85% | Dễ | 0 | 5.8 | 5 | – | 11.0 | 2.0 |
| Trộn 6 hình, vẽ 4.0s, nhận 85% | Khó | 0 | 4.7 | 4 | – | 11.5 | 1.3 |
| Chỉ Ngôi sao, vẽ 2.0s, nhận 95% | Dễ | 0 | 7.0 | 7 | – | 11.0 | 1.9 |
| Chỉ Ngôi sao, vẽ 2.0s, nhận 95% | Khó | 0 | 5.4 | 5 | – | 11.0 | 1.3 |
| Chỉ Tia chớp, vẽ 1.5s, nhận 95% | Dễ | 0 | 7.0 | 7 | – | 10.8 | 1.9 |
| Chỉ Tia chớp, vẽ 1.5s, nhận 95% | Khó | 0 | 5.6 | 5 | – | 10.8 | 1.3 |
| Trộn 6 hình, vẽ 2.5s, nhận 50% | Dễ | 0 | 6.3 | 6 | – | 11.0 | 1.9 |
| Trộn 6 hình, vẽ 2.5s, nhận 50% | Khó | 0 | 5.0 | 5 | – | 11.1 | 1.3 |

## 4. Diễn biến từng màn — trộn 6 hình, vẽ 2.5s, nhận 85% (300 trận)

| Màn | Dễ: % trận còn sống khi vào màn | Dễ: cổng bị trúng TB trong màn | Khó: % còn sống | Khó: cổng bị trúng TB |
| --- | --- | --- | --- | --- |
| 1 | 100 | 0.0 | 100 | 0.0 |
| 2 | 100 | 0.0 | 100 | 0.1 |
| 3 | 100 | 0.0 | 100 | 2.1 |
| 4 | 100 | 0.8 | 100 | 4.4 |
| 5 | 100 | 3.6 | 100 | 4.5 |
| 6 | 100 | 5.8 | 0 | 0.0 |
| 7 | 39 | 2.2 | 0 | 0.0 |
| 8 | 0 | 0.0 | 0 | 0.0 |
| 9 | 0 | 0.0 | 0 | 0.0 |
| 10 | 0 | 0.0 | 0 | 0.0 |
| Thắng | 0 | | 0 | |

## 5. Đấu với bot (người chơi thả quái, 300 trận mỗi dòng, chạm cách nhau ≥ 0.4 s)

| Chiến thuật | Độ khó bot | Người chơi thắng % | HP cổng bot cuối TB | Quái thả TB |
| --- | --- | --- | --- | --- |
| Spam tier 0 (2 NL) | Dễ | 100 | 0 | 23.6 |
| Spam tier 0 (2 NL) | Khó | 0 | 100 | 70.0 |
| Spam tier 2/3 (3 NL) | Dễ | 100 | 0 | 13.3 |
| Spam tier 2/3 (3 NL) | Khó | 0 | 93 | 47.0 |
| Dồn tier 6 (5 NL) | Dễ | 100 | 0 | 5.7 |
| Dồn tier 6 (5 NL) | Khó | 0 | 75 | 28.0 |
| Dồn tier 9 (6 NL) | Dễ | 100 | 0 | 4.0 |
| Dồn tier 9 (6 NL) | Khó | 100 | 0 | 4.0 |
| Ngẫu nhiên khi đủ NL | Dễ | 100 | 0 | 20.6 |
| Ngẫu nhiên khi đủ NL | Khó | 0 | 89 | 68.4 |

Ghi chú: chế độ đấu, mỗi quái lọt cổng trừ 8 + 2·tier HP; bot bắn 22 dmg/1.8 s (Dễ) hoặc 38 dmg/1 s (Khó), chỉ nhắm quái đã qua y = 0.12.
