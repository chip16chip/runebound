# Checklist Ngày 4–7 — Gameplay lõi offline

Nhánh `day2-gameplay`. Chỉ tick khi có kiểm tra thật (log, ảnh, số liệu). Chi tiết phần đã làm: `20_DAY2_GAMEPLAY.md`.

## A. Đã xong (có bằng chứng)

- [x] Luật chơi thuần C# `GameRules`/`GameSession` (10 quái, 10 màn, Dễ/Khó, năng lượng, duel 120 s, bot bắn chặn)
- [x] Rasterizer nét vẽ → 28×28 theo bố cục Quick Draw
- [x] `RuneClassifier` chạy `runes.onnx`, ngưỡng nhận diện 0,7; thiếu model vẫn bắn hình tự do
- [x] `ArenaView` gắn dưới `ArenaRoot` (đi theo anchor AR hoặc sân 3D)
- [x] Menu, HUD, Sách phép thuật, Tạm dừng, màn kết thúc, safe area, xoay dọc/ngang
- [x] Scene `Day2Game` là scene build đầu tiên; `Day1Lab` giữ nguyên
- [x] EditMode 60/60 PASS (38 Ngày 1–3 + 22 Ngày 4–7)
- [x] Play mode Editor sân 3D: vẽ → nhận diện → bắn → hạ quái; vai thả quái đúng tọa độ, năng lượng trừ đúng
- [x] Build APK `builds/Android/Runebound-Day2-Game.apk` (0 lỗi, SHA-256 `d872e37a…d5cb3`)

## B. Thử trên điện thoại POCO X4 GT (chưa làm)

Cài đè sẽ thay app AR Fix (cùng package `com.runebound.sketchdefense`). Bật `adb logcat -s Unity` và lưu log vào `evidence/`.

**Cài và khởi động**
- [x] Cài APK thành công (phải gỡ app AR Fix vì khác chữ ký)
- [x] App mở vào menu Ngày 4–7, không crash, không lỗi `classifier_error` trong log
- [x] Lỗi `SphereCollider/CapsuleCollider doesn't exist`: sửa bằng `link.xml`, APK ColliderFix trên điện thoại 0 lỗi (trước 57)
- [x] Vạch thẳng ngắn được nhận là Kiếm → chặn bằng độ phức tạp tối thiểu 0,1 (dưới mức này là hình tự do); điện thoại: 4/4 vạch quẹt bị tính hình tự do, 22 sát thương
- [x] Xoay dọc/ngang: layout tính lại đúng safe area (theo log; hình ảnh chờ bạn xác nhận)

**AR và sân**
- [x] Bật AR, quét mặt phẳng, chạm đặt sân (`anchor_placed`)
- [x] Nút Đặt lại đặt lại sân được (bản Final: 2 lần `placement_reset` rồi đặt lại sân)
- [x] Bấm Sân 3D → `fallback_3d_ready`

**Vai phòng thủ (vẽ bằng ngón tay)**
- [x] Vẽ đủ 6 hình nhận ≥ 0,7: cả 6 đạt sau 2 phiên (Ngôi sao 4/7 ở phiên 2); Tia chớp chỉ 2/6 tổng cộng
- [x] Ảnh AI 28×28 trên HUD giống hình vừa vẽ (bạn xác nhận trên điện thoại, 08/12)
- [x] Vẽ nguệch ngoạc → "hình tự do", vẫn bắn, 52 sát thương: thấp hơn Rồng/Ngôi sao nhận diện, cao hơn Vòng tròn (47–50) vì trần hình tự do là 22 + 30; giữ theo công thức đã chốt
- [x] Ghép nét (phát 3 nét bắn được) và Xóa nét (bạn xác nhận) hoạt động
- [x] Hạ quái được cộng điểm (190 điểm đến màn 4)
- [x] Quái chạm cổng → cổng mất 12 HP; qua màn hồi 12 HP (88→76→64, sau đó 64→76)
- [x] Chơi Dễ qua đủ 10 màn: thắng với bản Balance (bản cũ thua màn 4)
- [x] Chơi Khó: thua màn 5, 310 điểm, 36 phát
- [x] Cổng về 0 → màn thua; Chơi lại chạy

**Vai thả quái**
- [x] Chạm sân sinh quái; chạm quá vạch bị **kẹp về y = 0,45** (giống reference), không bị từ chối
- [x] Năng lượng trừ đúng giá và hồi lại (log `energy`)
- [x] Bot Khó đã thử (bản DuelBalance): bot thắng, cổng còn 74 HP; bot Dễ đã đổi 26 dmg/1,6 s
- [x] Hết 120 giây: trận đấu bot Dễ kết thúc đúng 120 s (13:33:51 → 13:35:51), bên chống thắng

**Độ bền**
- [ ] Chơi liên tục ≥ 10 phút: chưa đạt. Phiên dài nhất có chơi ~6 phút; app sống ~13 phút (13:33–13:46, có nghỉ) không crash; lần cuối bạn chơi 5 phút vì hết thời gian → chuyển sang Ngày 8–9
- [x] Chuyển AR → 3D: sửa lỗi `Cannot remove an anchor from a disabled anchor manager`; bản Final2 đặt sân 12 lần, Đặt lại 8, sang 3D 8, 0 lỗi
- [x] Chuyển app ra nền rồi quay lại: AR khởi động lại về SessionTracking, app chạy tiếp

## B2. Mô phỏng cân bằng (không cần Unity)

- [x] Mô phỏng 300 trận/cấu hình bằng `tools/balance_sim`, kết quả trong `22_DAY2_BALANCE_SIM.md`
- [x] Phòng thủ: đã chỉnh 08/12, mô phỏng người chơi trung bình Dễ 99% / Khó 28% (trước 0%)
- [x] Chơi thử APK Balance: thắng cả Dễ và Khó, cổng 100 HP, 0 lần bị trúng
- [x] Mức Khó: quái ra nhiều hướng/khoảng cách, ×1,6 số quái (mô phỏng: người bắn 1,2 s/phát thắng ~67%)
- [x] Chơi thử APK HardSpawn: Khó thua màn 9, cổng bị trúng 13 lần (bản trước thắng, 0 lần)
- [x] Mức Khó: quái khủng màn 8–10 (2/3/4 con), tier đa dạng hơn, quái thường không còn 1 phát Vòng tròn
- [x] Chơi thử APK Boss: thắng Khó, 0 lần bị trúng, hạ 9/9 quái khủng (~3 s mỗi con)
- [x] Quái khủng trâu ×2,5 (Vua Kẹo 575 HP), ra dày hơn
- [x] Chơi thử APK Boss2: thua màn 10 (cuối), hạ 2/9 quái khủng, màn 1–7 không bị trúng
- [x] Sát thương phụ thuộc tốc độ vẽ (cùng hình 32 ↔ 52): bạn chốt giữ nguyên cho Ngày 4–7 (08/12), để ngày sau
- [x] Đấu với bot (mô phỏng): giá 2/3/4/6/10, quái to thả xa cổng, bot Dễ 26/1,6 s, Khó 40/0,85 s → bot Dễ thắng người spam tier 0; bot Khó chỉ thua lối tier 9 + bầy tier 0 (60%)
- [x] Đấu với bot: chơi thử APK DuelBalance, bot Dễ thắng sát nút (cổng còn 20 HP) khi thả chủ yếu tier 0/2

## C. Cần bạn quyết định

- [x] Công thức sát thương: bạn chốt `round(22 + 30·complexity + 36·bonus)`, `bonus = min(1.5, level×0.22) × xác suất`, chỉ khi xác suất ≥ 0,7 và complexity ≥ 0,1 (08/12)
- [x] Cân bằng phòng thủ Dễ/Khó: bạn chốt như hiện tại (bản Boss2 + DuelBalance, 08/12)

## D. Đóng Ngày 4–7

- [x] Ghi kết quả mục B vào `20_DAY2_GAMEPLAY.md` (log, số liệu) và cập nhật `checklist.md`, `PROGRESS.md`
- [x] Thay đổi lạ: xóa `Resources/PerformanceTestRun*.json` (file tạm của gói performance test) và `Mobile_RPAsset.asset` (Unity tự tính shader prefilter) đã vào commit 60e6bd8; đều do Unity sinh
- [ ] Commit trên `day2-gameplay` (chỉ khi bạn đồng ý)

## E. Để ngày sau (không thuộc Ngày 4–7)

- Ghép multiplayer vào trận thật, sửa lỗi Leave/lifecycle P2
- Lưu kết quả trận lên backend/TiDB khi kết thúc
- Âm thanh, hiệu ứng, mô hình quái riêng
