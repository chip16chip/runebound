# Ngày 2 — Gameplay lõi offline

Kế hoạch được người dùng duyệt ngày 07/12/2026 ("Duyệt, làm luôn"). Prompt 4 ngày gốc không còn; phạm vi lấy từ `08_PROJECT_SURVEY.md` và luật trong `reference/static/index.html` (chỉ đọc). Nhánh: `day2-gameplay` (tách từ `day1-acceptance`).

## Đã làm

| Phần | File | Ghi chú |
| --- | --- | --- |
| Luật chơi thuần C# | `Scripts/Gameplay/GameRules.cs`, `GameSession.cs` (asmdef `Runebound.Gameplay`, không phụ thuộc Unity) | Bảng 10 quái, wave/HP/tốc độ, Dễ/Khó, năng lượng/chi phí, PICKS 0/2/3/6/9, y thả ≤ 0.45, sát thương cổng, điểm, hồi 12 HP/màn, qua màn khi sinh đủ và hết quái, 10 màn, duel 120 s, bot bắn chặn |
| Vẽ → 28×28 | `Scripts/Gameplay/StrokeRasterizer.cs` | Nét trắng khử răng cưa trên nền đen, giữ tỉ lệ, cạnh dài ~24 px, căn giữa, từng nét riêng (không nối các nét). Tham số đo từ ảnh probe Quick Draw thật |
| Nhận dạng | `Scripts/Game/RuneClassifier.cs` | `runes.onnx` CPU, softmax trên 6 logits; thiếu model thì vẫn bắn như hình tự do |
| Sân và hiển thị | `Scripts/Game/ArenaView.cs` | Quái/HP bar/đạn hình nét vẽ gắn dưới `ArenaRoot`, nên đi theo anchor AR hoặc sân 3D |
| Menu, HUD, input | `Scripts/Game/MatchController.cs`, `StrokeGraphic.cs` | Menu vai/độ khó, Sách phép thuật, HUD màn/điểm/quái/cổng, Tạm dừng, AR/Đặt lại/Sân 3D, Ghép nét, Bắn, Xóa nét, ảnh AI 28×28, thả quái bằng chạm vào sân, màn kết thúc Chơi lại/Về menu; safe area và xoay dọc/ngang |
| Scene | `Editor/Day2SceneBuilder.cs` → `Scenes/Day2Game.unity` | Sao chép Day1Lab (giữ nguyên Day1Lab), bỏ UI lab/probe, thêm game; là scene build đầu tiên |
| Test | `Tests/Day2/GameplayRulesTests.cs` | 22 test |

## Công thức sát thương (giả định cần xác nhận)

Prompt gốc ghi "bonus và damage đúng prompt" nhưng file prompt đã mất. Đang dùng công thức reference `round(14 + 30·complexity + 18·bonus)`, thay chất lượng k-NN bằng xác suất CNN:

- Nhận diện khi xác suất ≥ 0,7: `bonus = min(1.5, level × 0.22) × probability`.
- Dưới 0,7: hình tự do, bonus = 0, vẫn bắn.
- Bot (vai thả quái) bắn 22 (Dễ, 1,8 s) / 38 (Khó, 1 s) như reference.

Nếu prompt gốc có công thức khác, chỉ cần sửa `GameRules.Damage` và test tương ứng.

## Kiểm chứng

- EditMode: **60/60 PASS** (38 Ngày 1 + 22 Ngày 2). Có test chạy model thật: 6 hình mẫu vẽ qua rasterizer C# đều nhận đúng nhãn với xác suất ≥ 0,7.
- Play mode trong Editor (sân 3D): menu hiển thị; vào trận, quái sinh và tiến về cổng; vẽ ngôi sao → "Nhận diện: Ngôi sao (100%) 56 sát thương", hạ 1 quái +25 điểm; vẽ rồng → 86%, 47 sát thương, ảnh 28×28 hiển thị; vai thả quái: chạm vào điểm sân (0,30; 0,20) sinh quái đúng tọa độ, năng lượng 10 → 8.
- APK development `builds/Android/Runebound-Day2-Game.apk`: Build Succeeded, 0 lỗi / 355 cảnh báo, 54.576.835 byte, SHA-256 `d872e37ad8c9aa34c79cdb2ef90123ffc621438d423e79c1711812b8742d5cb3`. Cùng package `com.runebound.sketchdefense` nên cài đè sẽ thay app AR Fix trên máy. Chưa cài/chạy trên điện thoại.
- Chưa kiểm: chơi bằng tay trên điện thoại (AR + vẽ bằng ngón tay), cân bằng độ khó qua đủ 10 màn bằng tay.

## Chưa làm (để ngày sau)

- Ghép multiplayer vào trận thật (giao thức Ngày 1 đã có), sửa lifecycle Leave P2.
- Lưu kết quả trận lên backend/Cloud khi kết thúc (reference `saveRun`).
- Âm thanh, hiệu ứng, mô hình quái riêng (đang dùng khối cơ bản có màu theo reference).

## Thử trên điện thoại POCO X4 GT (08/12/2026, 11:26–11:32)

Đã gỡ app AR Fix (khác chữ ký với APK Ngày 2, `INSTALL_FAILED_UPDATE_INCOMPATIBLE`), sau khi sao lưu 3 ảnh rune Ngày 1 vào `evidence/local/day1-fix-phone-files/`. Cài `Runebound-Day2-Game.apk` (SHA-256 khớp). Log: `evidence/local/day2-phone-log-20261208.txt`, ảnh menu `evidence/local/day2-phone-start-20261208.png`.

**Đạt theo log**
- Khởi động vào menu, một tiến trình (PID 19258) suốt ~6 phút, không crash/ANR.
- AR: xin quyền camera, SessionTracking, `anchor_placed`; chuyển Sân 3D (`fallback_3d_ready`) được.
- Ra nền rồi quay lại (11:30:11 → 11:30:16): AR khởi động lại về SessionTracking, app chạy tiếp.
- Xoay dọc ↔ ngang: layout tính lại đúng safe area (ngang chừa 100 px bên tai thỏ).
- Phòng thủ Dễ (AR): 12 phát bắn, thua ở màn 4, điểm 190.
- Thả quái Dễ: 2 trận đều thắng sau ~24 s và ~39 s bằng tier 6/9.

**Nhận diện trên ngón tay thật (12 phát)**

| Hình | Phát | Nhận ≥ 0,7 | Sát thương |
| --- | --- | --- | --- |
| Tia chớp | 4 | 2 (0,999 / 0,998); 0,55 và 0,65 trượt | 27–44 |
| Rồng | 3 | 1 (0,85); 0,48 và 0,69 trượt | 29–51 |
| Kiếm | 2 | 2 (0,87 / 0,99) | 24–38 |
| Vòng tròn | 1 | 1 (0,998) | 32 |
| Vương miện | 1 | 1 (1,00) | 48 |
| Ngôi sao | 1 | 0 (0,45) | 24 |

7/12 phát nhận diện (58%), thấp hơn nhiều so với 6/6 hình mẫu trong Editor. Ngôi sao chưa lần nào được nhận. Độ phức tạp đo được 0,29–0,67 khớp hồ sơ "vẽ nhanh" của mô phỏng (`22_DAY2_BALANCE_SIM.md`). Hai nét gần ngưỡng (0,65; 0,69) có complexity 1,0 nên vẫn gây 44, cao hơn hầu hết phát được nhận diện.

**Lỗi và vấn đề**
1. **Lỗi mới: `Can't add component because class 'SphereCollider'/'CapsuleCollider' doesn't exist!`** 57 lần (52 Sphere, 5 Capsule) mỗi khi tạo quái/đạn. Nguyên nhân: `stripEngineCode: 1` cắt module Physics vì code không dùng collider, nhưng `GameObject.CreatePrimitive` (`ArenaView.Primitive`) vẫn cố thêm collider. Không crash nhưng spam log mỗi frame tạo vật thể. Sửa: tạo vật thể bằng `MeshFilter` + `MeshRenderer` với mesh dựng sẵn thay vì `CreatePrimitive`, hoặc giữ module Physics trong `link.xml`. Chưa sửa.
2. **Cân bằng** khớp mô phỏng: phòng thủ thua sớm (màn 4), bot Dễ không chặn được quái tier 6/9 nào.
3. **Thả quái ngoài vùng 45% bị kẹp về y = 0,45 chứ không bị từ chối** (6 lần `y=0,45`). Giống reference (`Math.min`), checklist ghi "từ chối" là sai mô tả.
4. Giao diện menu (ảnh): nút rất cao (~500 px/nút), chữ HUD "RUNEBOUND"/"Sân 3D" lộ mờ phía sau menu.
5. `low_memory` 21 lần, `AssetPackManager` P3: như Ngày 1.
6. Trận phòng thủ thứ hai (11:30:00) không có `match_end`: thoát về menu giữa trận. Cần bạn xác nhận đó là thao tác chủ ý.

**Chưa kiểm**: chơi đủ 10 màn (không khả thi với cân bằng hiện tại), Khó, duel đủ 120 s, phiên ≥ 10 phút (phiên này ~6 phút).

## Sửa lỗi collider (08/12/2026)

- `unity/Assets/_Runebound/link.xml`: giữ `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider` của `UnityEngine.PhysicsModule` để engine stripping không cắt module Physics mà `GameObject.CreatePrimitive` cần. Sửa luôn cho `Day1NetworkLab` (cũng dùng `CreatePrimitive(Capsule)`). Không đổi code game.
- Thêm `Editor/Day2AndroidBuild.cs`: build Android development từ dòng lệnh (`-executeMethod Runebound.Editor.Day2AndroidBuild.BuildFromCommandLine -apkName <tên>`), không ghi đè APK có sẵn, ghi báo cáo JSON vào `evidence/local/`.
- EditMode batchmode: 59/60. Test fail là `Day1DeviceFixTests.ArenaShadersHaveActiveUrpForEveryQuality` (`FindPass("Unlit")` = -1). Test này fail cả khi đã gỡ hai thay đổi trên (10/11 trong nhóm Day1DeviceFix), nên là vấn đề khi chạy Unity batchmode, không do bản sửa. Trong Editor có giao diện hôm qua test này đạt.
- APK `builds/Android/Runebound-Day2-Game-ColliderFix.apk`: Succeeded, 0 lỗi / 346 cảnh báo, 58.067.309 byte (lớn hơn bản trước ~3,5 MB do giữ module Physics), SHA-256 `33fefa7c9dc7dfbc5d850655666ee40cbd52655980a4e0c977c4a689b2278fe4`. Báo cáo `evidence/local/day2-android-build-20261208T043905Z.json`. Cài đè lên bản Ngày 2 thành công (cùng chữ ký).
- **Kiểm trên điện thoại: PASS.** Log `evidence/local/day2-colliderfix-log-20261208.txt` (11:44–11:46): trận Người chống quái Khó, AR đặt sân, 36 phát bắn, quái sinh/bị hạ, thua màn 5 với 310 điểm. **0 dòng `doesn't exist`** (bản trước 57). Không crash; tiến trình đầu kết thúc do bạn vuốt app khỏi đa nhiệm (`am_kill ... SwipeUpClean`), mở lại chạy bình thường.

**Quan sát thêm từ trận này (chưa sửa)**
- Nhận diện 26/36 phát (72%): Kiếm 12/13, Rồng 8/10, Ngôi sao 4/7, Vòng tròn 2/4, Tia chớp 0/2. Ngôi sao lần này đã được nhận (0,81–0,98).
- **Lỗ hổng "vạch thẳng = Kiếm":** 8/13 phát Kiếm thật ra là một vạch ngắn 5–7 điểm, độ phức tạp 0, model vẫn cho Kiếm 0,71–0,91 nên được thưởng 22–25 sát thương. Vạch nhanh hơn vẽ hình nhiều, nên người chơi có thể spam. Hướng xử lý cần quyết định: đặt độ dài tối thiểu theo pixel thay vì 5 điểm, hoặc không thưởng khi độ phức tạp quá thấp.

## Chỉnh cân bằng (08/12/2026)

Theo phản hồi sau khi chơi thật (sát thương nhỏ, Khó quá khó, quái nhanh): tăng sát thương thành `round(22 + 30c + 36·bonus)`, bỏ tăng HP/tốc độ theo màn, tier tăng 0,4/màn, hồi cổng 25/màn, Dễ 0,7/0,7/1,2, Khó 0,85/0,8/1,0. Chi tiết và kết quả mô phỏng: `22_DAY2_BALANCE_SIM.md`. Người chơi trung bình mô phỏng: Dễ 99%, Khó 28% thắng (trước 0%).

- EditMode batchmode 59/60: 22 test Ngày 2 đạt với số mới (đổi tên `...MatchTunedBalance`, `DamageUsesTunedFormulaAndThreshold`); test fail vẫn là shader Ngày 1 chỉ lỗi ở batchmode.
- APK `builds/Android/Runebound-Day2-Game-Balance.apk`: Succeeded, 58.067.305 byte, SHA-256 `a61f911f9db71cf0abb70f61f0711a650181af95e08d0e6c1acaf1a82b98fbd0`; đã cài đè lên điện thoại.

**Chơi thử bản Balance (08/12, 12:14–12:20, log `evidence/local/day2-balance-log-20261208.txt`)**

| Trận | Thời gian | Phát bắn | Nhịp | Nhận diện | Sát thương TB | Kết quả |
| --- | --- | --- | --- | --- | --- | --- |
| Dễ, AR → Sân 3D | 3 phút 32 s | 103 | 2,1 s/phát | 76% | 47 | **Thắng 10 màn, cổng 100 HP, 0 lần bị trúng**, 3.975 điểm |
| Khó, Sân 3D | 2 phút 26 s | 119 | 1,2 s/phát | 83% | 48 | **Thắng 10 màn, cổng 100 HP, 0 lần bị trúng**, 3.975 điểm |

- Nhận diện theo hình (2 trận): Vòng tròn 77/83, Kiếm 42/48, Ngôi sao 32/44, Tia chớp 11/16, Vương miện 7/10, Rồng 8/21 (Rồng yếu nhất). 18 phát là vạch thẳng ngắn được nhận Kiếm.
- Trận Khó chủ yếu dùng Vòng tròn (60/119 phát): hình nhanh, nhận 95%, ~48 sát thương.
- 0 lỗi collider, không crash.
- Nhận xét: người chơi đã quen tay nhanh hơn mức "Giỏi" của mô phỏng (1,8 s/phát), nên cả Dễ lẫn Khó đều thắng tuyệt đối. Với bộ số mới, Khó không còn thử thách cho người chơi quen tay; cần quyết định có nâng Khó lên không.

## Mức Khó nhiều hướng (08/12/2026, lần 2)

Theo nhận xét: Dễ ổn (quái chậm, ra từ rìa xa, chắc thắng 10/10); Khó cần quái ra từ nhiều hướng, xa/gần, đông hơn để khác rõ Dễ. Chỉ đổi mức Khó: `GameRules.VariedSpawn` (50% rìa xa ở độ sâu ngẫu nhiên tới y = 0,35, 25% cạnh trái, 25% cạnh phải, đi chéo về cổng x 0,3–0,7), số quái ×1,6, hệ số 0,85 / 0,9 / 0,9. Chi tiết `22_DAY2_BALANCE_SIM.md`.

- EditMode batchmode 61/62 (thêm 2 test Ngày 2 cho sinh quái; fail vẫn là test shader Ngày 1 ở batchmode).
- APK `builds/Android/Runebound-Day2-Game-HardSpawn.apk`: Succeeded, SHA-256 `96cafc6256568684e39ae33ac36d27abfd86603a4b0d81223641dd7ee38936bd`. File 77,7 MB thay vì 58 MB do ~22 MB vùng trống giữa các entry (Gradle ghi đè APK cũ); nội dung entry giống bản Balance, zip hợp lệ, cài thành công.
- **Chơi thật (12:39–12:42, log `evidence/local/day2-hardspawn-log-20261208.txt`)**: Khó, AR rồi Sân 3D, 121 phát (~1,5 s/phát), nhận 69%, sát thương TB 46. **Thua ở màn 9**, 3.595 điểm, cổng bị trúng 13 lần (lần đầu ở phút thứ 2). So với bản Balance (thắng, 0 lần bị trúng), Khó giờ khác rõ Dễ. 0 lỗi collider, không exception.
- Nhận diện phiên này: Rồng 14/17, Ngôi sao 12/14, Vòng tròn 42/55, Kiếm 10/19, Tia chớp 5/15, Vương miện 1/1. 27 phát là vạch/nét rất ngắn (≤ 9 điểm, độ phức tạp ~0).

## Quái khủng mức Khó (08/12/2026, lần 3)

Theo nhận xét (quái chưa đa dạng, chưa có quái khủng, quái thường 1 phát Vòng tròn): mức Khó thêm 2/3/4 quái khủng cuối màn 8/9/10 (Rồng Con / Vua Kẹo, to ×1,7, chậm, máu đỏ, trừ 20 HP khi lọt), tier trải 3 bậc, quái to dần theo tier; hệ số Khó 1,0 / 0,8 / 0,9, ×1,2 quái. Log thêm `boss=`/`wave=` ở `gate_hit` và dòng `boss_killed`. Chi tiết `22_DAY2_BALANCE_SIM.md`.

- EditMode batchmode 62/63 (thêm test quái khủng; fail vẫn là test shader Ngày 1 ở batchmode).
- APK `builds/Android/Runebound-Day2-Game-Boss.apk`: Succeeded, SHA-256 `14853314a4c068d480a7bfca518185ea7bc4cdde459bd97c9760693bd1e8d7b3`; đã cài, log ghi vào `evidence/local/day2-boss-log-20261208.txt`.
- **Chơi thật (13:00–13:03)**: Khó, 182 phát trong 3 phút 15 giây (~1,1 s/phát), nhận 93%, sát thương TB 53. **Thắng 10 màn, cổng 100 HP, 0 lần bị trúng**, 5.345 điểm. Hạ đủ 9/9 quái khủng (2 + 3 + 4), mỗi con trong khoảng 3 s. 0 lỗi collider, không exception. Người chơi đã vượt xa mức "rất nhanh" của mô phỏng (1,2 s/phát, 83%).

## Quái khủng trâu hơn (08/12/2026, lần 4)

`BossHp` 2,5 (Rồng Con 388 HP, Vua Kẹo 575 HP), giãn cách quái khủng 2 nhịp. EditMode batchmode 62/63 (fail vẫn là test shader Ngày 1). APK `builds/Android/Runebound-Day2-Game-Boss2.apk`, SHA-256 `8e1a875c85a3d17dcff41b2a9119d11c49770e30dc3f1c0e5e0b42fbe33882c2`, đã cài; log `evidence/local/day2-boss2-log-20261208.txt`.

**Chơi thật (13:12–13:16)**: Khó, 173 phát trong 3 phút 22 giây (~1,2 s/phát), nhận 88%, sát thương TB 51. **Thua ở màn 10 (màn cuối)**, 4.595 điểm. Màn 1–7 không bị trúng lần nào. Hạ 2/9 quái khủng (Rồng Con ở màn 8 và 9); 6 lần cổng bị quái khủng đánh (màn 8: 1, màn 9: 2, màn 10: 2 cú cuối), 4 lần bị quái thường tier 2–5 lọt ở đầu màn 10 khi đang dồn bắn. 0 lỗi collider, không exception.
