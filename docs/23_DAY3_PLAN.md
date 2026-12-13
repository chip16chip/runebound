# Kế hoạch Ngày 8–9 — Multiplayer trong game và lưu kết quả trận

Nhánh đề xuất: `day3-multiplayer`, tách từ `day2-gameplay` (commit `6e3d3e7`). Chỉ tick khi có kiểm tra thật (log, số liệu, ảnh).

## Mục tiêu

Ngày 1–3 mới có lab mạng riêng (`Day1NetworkLab`, 26/26 qua USB). Ngày 4–7 mới có game offline đấu với bot. Ngày 8–9 ghép hai phần lại:

1. Hai người chơi thật: một bên chống (vẽ rune) và một bên thả quái, chơi cùng phòng qua backend `/ws/{room}`.
2. Kết thúc trận (offline và multiplayer) thì lưu kết quả vào MySQL qua `POST /api/runs`, và menu xem được 20 trận gần nhất.

Không thuộc Ngày 8–9 (để Ngày 10–11): mạng công khai 4G/WSS, deploy container backend lên máy chủ cloud để hai máy ở hai mạng khác nhau chơi được (phần "Online" đầy đủ), bản release ký thật, bản Windows hoàn chỉnh để nộp, demo và báo cáo cuối.

## Hiện trạng liên quan

- **Backend:** FastAPI có `/ws/{room}?role=def|att`, kiểm tra vai, năng lượng và tọa độ; `POST/GET /api/runs` đã chạy với MySQL local và TiDB Cloud (Ngày 1–3).
- **Unity:** đã có `RoomSocket` và `RoomProtocol` (Ngày 1–3); `GameSession` đang offline, bot thay người chống.
- **Lệch luật:** server vẫn tính giá quái theo reference `2 + tier/2`. Ngày 4–7 đã đổi trong game thành 2/3/4/6/10 và quái to phải thả xa cổng. Nếu không đồng bộ, server sẽ từ chối hoặc cho qua sai lượt thả.
- **Lỗi mở từ Ngày 1–3:** `leave_ObjectDisposedException` khi rời phòng (P2).

## Quyết định của bạn (08/12/2026)

- [x] Multiplayer dùng giá quái mới cho cả hai chế độ: 2/3/4/6/10, quái to thả xa cổng (`0,45 − 0,025·tier`). Server đổi theo.
- [x] Thử điện thoại–PC qua USB `adb reverse`; chưa mở Wi-Fi.
- [x] Lưu trận theo tiêu chí của thầy (Docker + Online + Cloud TiDB):
  - Backend chạy trong **Docker** và nối tới **TiDB Cloud** cho các trận thử nghiệm thu.
  - MySQL Docker local chỉ dùng cho test tự động, để không làm bẩn dữ liệu cloud.
  - Cấu hình TiDB đọc từ file env tại máy lúc chạy, không đưa vào image hay repo.

## Tình trạng cuối ngày 10/12/2026

Đã kiểm tra thật trên PC (chi tiết và bằng chứng trong `24_DAY3_MULTIPLAYER.md`); vẫn chưa commit. Bảng dưới thay cho bảng đầu ngày, khi code đã viết nhưng gần như chưa kiểm tra.

| Phần | Code | Đã kiểm tra |
|---|---|---|
| A. Giá quái 2/3/4/6/10 + giới hạn y ở server, test mới | xong (`backend/main.py`, `test_service.py`) | pytest 22/22 (`day3-pytest-20261210b.txt`) |
| A. `docker-compose.cloud.yml` (backend Docker → TiDB, env lúc chạy) | xong | healthy; `POST` 201 rồi 200 cùng UUID, `GET` đúng 1 bản ghi (`day3-tidb-docker-20261210.txt`). Chưa có ảnh SQL Editor |
| B. Sửa `leave_ObjectDisposedException` trong `RoomSocket` | xong, có `RoomSocketLeaveTests.cs` | EditMode 74/75 (lỗi duy nhất là test shader Ngày 1–3); rời giữa trận hai phía trên Windows: 0 exception. Điện thoại chưa thử |
| B. Menu Offline / Multiplayer, màn chờ | xong (`MatchController`, `MultiplayerLink`) | chạy qua chế độ tự chơi `-rb-match`; chưa có người bấm, chưa xem bằng mắt màn chờ, phòng đầy |
| C. `GameSession.Remote` / `Mirror`, state 10 Hz, shot, end | xong, có `MultiplayerRulesTests.cs` | hai bản Windows: trận 120 s bên chống thắng (1108 `state`, 80 shot, 41 spawn), trận bên thả thắng |
| C. Lỗi P1 server ngắt kết nối khi thả sát ngưỡng năng lượng | sửa server (bỏ qua lượt thả) và client (dư 0,25) | 4/4 kịch bản đạt sau khi sửa, 0 lượt thả bị bỏ qua |
| D. Lưu trận một lần theo UUID, Trận gần đây | xong (`SaveRun`, `ShowRuns`) | mỗi trận có kết quả đúng 1 bản ghi TiDB, trận bị rời 0 bản ghi. Chưa thử mất mạng; "Trận gần đây" chưa xem bằng mắt |
| Build | `builds/Windows/Runebound-Day3-Win3`, `builds/Android/Runebound-Day3-Online2.apk` | build sau lần sửa code cuối; APK chưa cài lên điện thoại |

Còn lại: điện thoại–PC qua USB, ảnh SQL Editor TiDB, người thật bấm menu, mục F, commit.

### Kế hoạch ngày 10/12 (đã làm bước 1–4 và phần tài liệu của bước 7, trừ ảnh SQL Editor ở bước 2 và commit; bước 5–6 chuyển sang Ngày 10–11)

1. **Kiểm tra lại nền (khoảng 30 phút):** chạy pytest backend; chạy EditMode, xem riêng `MultiplayerRulesTests` và `RoomSocketLeaveTests`; xem lỗi shader Ngày 1–3 có phải lỗi cũ không, hay Ngày 8–9 làm hỏng.
2. **Backend Docker → TiDB:** dựng `runebound-cloud`, health OK, `POST/GET /api/runs` từ container, mở SQL Editor TiDB thấy đúng bản ghi. Ghi lại log.
3. **Hai bản Windows cùng PC (mục quan trọng nhất):** build lại nếu code đã đổi sau 08/12. Đánh 2 trận 120 giây đổi vai, mỗi bên thắng một lần. Mỗi trận phải ra đúng một bản ghi. Thử rời phòng giữa trận ở cả hai phía.
4. Sửa lỗi phát hiện ở bước 3, rồi build lại APK.
5. **Điện thoại–PC qua `adb reverse`:** điện thoại bên chống (AR), PC bên thả, rồi đổi vai. Lấy logcat (lần trước file rỗng), đo FPS và `low_memory` khi gửi state 10 Hz.
6. Nếu còn thời gian: mục F (chơi ≥ 10 phút, ảnh 28×28 Tia chớp).
7. Đóng ngày: viết `24_DAY3_MULTIPLAYER.md`, cập nhật `checklist.md`, `PROGRESS.md`; commit khi bạn đồng ý.

Điểm dừng tối thiểu nếu thiếu thời gian: xong bước 1–3 (multiplayer chạy thật trên PC + lưu TiDB). Bước 5 chuyển sang đầu Ngày 10–11.

## Việc cần làm

### A. Backend

- [x] Đồng bộ giá quái và giới hạn y với `GameRules` theo quyết định ở trên; cập nhật test backend.
- [x] Chạy lại toàn bộ test backend và Docker Compose healthy. (22/22, 10/12)
- [x] Container backend chọn được database lúc chạy (MySQL local hoặc TiDB Cloud qua TLS) mà không sửa image; thử `POST/GET /api/runs` từ container tới TiDB.

### B. Unity: mạng

- [x] Sửa lỗi `leave_ObjectDisposedException` trong `RoomSocket`: đóng socket không tranh chấp với vòng đọc/ghi đang chạy. Thêm test rời phòng và nối lại nhanh.
- [x] Menu thêm chế độ **Offline / Multiplayer**: nhập mã phòng, địa chỉ server (chỉ bản development), chọn vai; màn chờ đối thủ, báo phòng đầy, đối thủ rời. (điện thoại + PC 10/12: thấy báo phòng đầy khi hai máy cùng vai)

### C. Unity: luật multiplayer

- [x] **Bên chống:** (điện thoại AR và PC, 10/12)
  - `GameSession` có chế độ đối thủ thật: không có bot, quái chỉ đến từ lượt `spawn` của đối thủ, đếm 120 giây.
  - Gửi `state` 10 Hz, gửi `shot` mỗi phát bắn, gửi `end` khi hết trận.
- [x] **Bên thả quái:** (điện thoại và PC, 10/12)
  - Vẽ quái và đạn theo `state`/`shot` nhận được, không tự tính sát thương.
  - Năng lượng tính tại máy khớp với server, gửi `spawn`.
  - Hiện màn kết thúc khi nhận `end`.
- [x] Đối thủ rời giữa trận: bên còn lại được báo và **thắng luôn** (bạn đổi luật 10/12), bên rời bị xử thua; mất kết nối tới server thì dừng trận, không tính. (điện thoại–PC: F1, F2)
- [x] Test EditMode cho chế độ đối thủ thật, ánh xạ `state`/`shot`/`spawn`, năng lượng bên thả.

### D. Lưu kết quả trận

- [x] Hết trận thì `POST /api/runs` một lần theo UUID trận: (mất mạng: giữ trận trên máy, gửi lại khi mở game; `test_day3_save.py` đạt 10/12)
  - Offline: máy người chơi gửi.
  - Multiplayer: bên chống gửi.
  - Mất mạng thì thử lại, không tạo bản ghi trùng.
- [x] Menu có mục **Trận gần đây** đọc `GET /api/runs` (20 trận).

### E. Thử thật

- [x] Hai bản Windows cùng một PC: đủ một trận multiplayer 120 giây, mỗi bên một lần thắng. (tự chơi `-rb-match`, 10/12)
- [x] Điện thoại (bên chống, AR) với PC (bên thả quái) qua USB, rồi đổi vai. (USB1, USB2, 10/12)
- [x] Rời phòng giữa trận ở cả hai phía: không còn `ObjectDisposedException`. (Windows và điện thoại, 10/12; nút Home giữa trận trên điện thoại: phòng H1 đạt)
- [x] Kết quả trận multiplayer xuất hiện ở `GET /api/runs` và trên TiDB Cloud (SQL Editor) đúng một bản ghi mỗi trận. (ảnh `evidence/local/cloud/day3-sqleditor.png`, 10/12: 7 dòng đầu khớp API theo id)
- [ ] (Nếu bạn duyệt) cùng Wi-Fi. Chưa duyệt, không làm ở Ngày 8–9.

### F. Việc mang từ Ngày 4–7 (làm nếu còn thời gian)

- [ ] Chơi liên tục ≥ 10 phút trên điện thoại (có thể gộp vào bài thử multiplayer). Chuyển sang Ngày 10–11.
- [ ] Tia chớp nhận diện yếu: lấy ảnh 28×28 thật của Tia chớp trên điện thoại, so với dữ liệu train để tìm nguyên nhân. Chưa train lại khi chưa có số liệu. Chuyển sang Ngày 10–11.

### G. Đóng Ngày 8–9

- [x] Ghi kết quả vào `24_DAY3_MULTIPLAYER.md`, cập nhật `checklist.md`, `PROGRESS.md`.
- [x] Commit trên `day3-multiplayer` (bạn đồng ý 10/12): `8eea7f1` và commit đóng ngày.

## Thứ tự đề xuất

1. Quyết định → A (backend) → sửa lỗi rời phòng.
2. Chế độ đối thủ thật trong `GameSession`, có test.
3. Menu multiplayer → bên chống → bên thả quái.
4. Thử hai bản Windows.
5. Lưu kết quả và Trận gần đây.
6. Build APK, thử điện thoại qua USB.
7. Việc mang từ Ngày 4–7 → đóng ngày.

## Rủi ro

- Bên chống trên điện thoại gửi `state` 10 Hz trong lúc chạy AR và ONNX: cần đo khung hình và `low_memory`.
- Backend chạy trong Docker trên PC; điện thoại chỉ tới được qua `adb reverse` nếu chưa mở Wi-Fi.
- Lệch luật giữa client và server sẽ làm server từ chối lượt thả; phải có test cho cả hai phía.
