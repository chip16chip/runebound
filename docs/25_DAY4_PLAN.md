# Kế hoạch Ngày 10–11 (giai đoạn cuối): Online, bản nộp, demo và báo cáo

Nhánh đề xuất: `day4-release`, tách từ `day3-multiplayer` (commit `3dc2d94`). Chỉ tick khi có kiểm tra thật (log, số liệu, ảnh).

## Mục tiêu

Ngày 8–9 đã có multiplayer chạy thật (hai bản Windows, điện thoại–PC qua USB) và lưu trận lên TiDB Cloud. Nhưng backend vẫn chạy trong Docker trên PC, nên hai máy chỉ chơi được với nhau khi cùng nối vào PC đó.

### Chuẩn so sánh: game của bạn bạn (bạn mô tả 10/12)

1. Điện thoại chơi với máy tính, trang server trên cloud hiện **2 người chơi đang hoạt động**.
2. Không cần cùng Wi-Fi: mở app trên hai máy, một máy gửi **mã phòng**, máy kia nhập đúng mã là vào chơi.
3. Tiêu chí bắt buộc: **AR, Docker (server multiplayer), Cloud (server), model AI/DL.**

| Tiêu chí | Runebound hiện có | Còn thiếu cho Ngày 10–11 |
|---|---|---|
| AR | Đạt trên POCO X4 GT: plane detection, raycast, anchor, fallback 3D | Thử lại trên APK cuối |
| Model AI/DL | Đạt: CNN PyTorch 6 lớp, test 92,57%, ONNX chạy trong Unity trên điện thoại | Không |
| Docker (multiplayer) | Backend FastAPI + WebSocket chạy trong Docker, nhưng **trên PC** | Chạy chính image đó trên cloud |
| Cloud (server) | Chỉ database ở cloud (TiDB); server game vẫn ở PC | **Server game trên cloud**, có trang hiện số phòng và người chơi đang online |
| Không cần cùng Wi-Fi | Chưa: điện thoại phải cắm USB vào PC (`adb reverse`) | Nối thẳng `wss://` tới server cloud, thử điện thoại 4G |
| Mã phòng | Có ô nhập mã, nhưng người chơi phải tự nghĩ mã; `/health` chỉ đếm số phòng | Nút **Tạo phòng** sinh mã ngắn để gửi cho đối thủ; server đếm người chơi |

Vì cả bốn tiêu chí đều bắt buộc, phần cloud **chuyển từ P1 lên P0**. Ngày 10–11 làm theo thứ tự:

1. **P0-a, buổi sáng:** server game Docker trên cloud, mã phòng, trang trạng thái người chơi, thử điện thoại 4G với PC.
2. **P0-b, buổi chiều:** bản Windows và APK cuối, kịch bản demo đã tập, báo cáo cuối, gộp code vào `main`.
3. **P2, nợ từ Ngày 2–3:** phiên chơi ≥ 10 phút, Tia chớp nhận diện yếu, FPS khi gửi `state` 10 Hz.

Nguyên tắc: **đóng băng tính năng sau buổi trưa.** Sau mốc đó chỉ sửa lỗi chặn demo, không thêm tính năng hay đổi cân bằng.

## Hiện trạng đầu ngày

| Phần | Trạng thái | Còn thiếu |
|---|---|---|
| Gameplay offline (Dễ/Khó, đấu bot, AR + 3D) | Đạt trên POCO X4 GT | Phiên ≥ 10 phút; Tia chớp nhận yếu |
| Multiplayer | Đạt: hai bản Windows (tự chơi), điện thoại–PC qua USB | Chưa có hai mạng khác nhau; chưa có người bấm hai bản Windows bằng tay |
| Lưu trận TiDB | Đạt, 1 bản ghi mỗi trận, có ảnh SQL Editor | Backend vẫn chạy trên PC |
| Build | `builds/Windows/Runebound-Latest/`, `builds/Android/Runebound-Latest.apk` (commit `5752b61`) | Đều là bản development: HTTP/WS cleartext, chưa ký release |
| Known issue | `low_memory` thường xuyên trên điện thoại (PSS ~476 MB), AssetPackManager P3, test shader Ngày 1–3 fail trong batchmode | Ghi vào báo cáo; không sửa nếu không chặn demo |

## Đã làm đêm 10–11/12 (trong lúc bạn ngủ)

Nhánh `day4-release`, **chưa commit**. Không tạo tài khoản, không đẩy GitHub, không deploy.

| Việc | Kết quả kiểm tra thật | Bằng chứng |
|---|---|---|
| Backend: `/health` có thêm `players`; `/api/status` (JSON) và trang `/status` (HTML tự làm mới 2 s: người chơi online, trận đang đấu, phòng đang mở). Mã phòng trên trang bị che (`AB***`) để người lạ không vào được phòng đang chờ | pytest **25/25** (thêm 3 test) | `evidence/local/day4-pytest-20261211.txt` |
| Backend: `GET /api/rooms/{mã}` cho chức năng vào bằng mã: 404 nếu không có phòng, trả vai còn trống | trong 25/25 ở trên | như trên |
| Dockerfile đọc cổng từ `PORT` (Render), mặc định 8000 cho Compose | Chạy image với `PORT=10000`: `/health`, `/api/status`, `/status` đều 200 | `evidence/local/day4-docker-port-20261211.txt` |
| `render.yaml`: Web Service Docker, gói Free, vùng Singapore, health `/health`. 5 biến `MYSQL_*` nhập tay trên dashboard, không nằm trong repo | Chưa deploy | — |
| Unity: `RoomCodes` (mã 5 ký tự, bỏ 0/O/1/I). Menu Online thêm **Tạo phòng (vai đang chọn)** và **Vào bằng mã** (hỏi server vai còn trống rồi tự chọn vai đó). Màn chờ hiện mã cỡ lớn kèm nút **Sao chép mã**. Mã sai hoặc phòng đủ người thì hiện hộp thoại báo lỗi | EditMode **83/84** (thêm 9 test `RoomCodesTests`); fail duy nhất vẫn là test shader Ngày 1–3 | `evidence/local/day4-editmode-20261211T000456.xml` |
| Hồi quy multiplayer trên bản Windows mới | Build thành công; 4/4 kịch bản (`defwin`, `attwin`, `defleave`, `attleave`) đạt, 0 exception, mỗi trận 1 bản ghi TiDB | `evidence/local/day4-build-win-*.log`, `evidence/local/day3-match-20261210T171240Z/` |
| Bản build | `builds/Windows/Runebound-Latest/` là bản mới; bản cũ chuyển vào `builds/_old/Windows/Runebound-Day3-Win7`. **Chưa build APK**: chờ có địa chỉ server cloud | `builds/README.md` |

Chưa kiểm tra: chưa có người bấm hai nút mới và xem màn chờ hiện mã. Chế độ tự chơi vẫn vào phòng theo cách cũ (gõ mã sẵn).

### Server trên Render (sáng 11/12)

Repo private `chip16chip/runebound` (5 nhánh). Render Blueprint từ nhánh `day4-release`, dịch vụ `https://runebound-server.onrender.com`.

| Kiểm tra | Kết quả | Bằng chứng |
|---|---|---|
| `/health` | 200, `database_configured: true`, đúng bản có `players` | `evidence/local/day4-render-probe-20261211.txt` |
| Lưu trận qua cloud | `POST` 201, gửi lại cùng UUID 200 `created=false`, `GET` đúng 1 bản ghi (phòng `TESTRENDER`) | như trên |
| Hai người qua `wss://` (script Python) | `ready` cả hai, `spawn` chuyển sang bên kia sau 78 ms, rời phòng thì bên kia nhận `left`; `/api/status` trong trận: **players 2, playing 1** | như trên |
| Hai bản Windows mới qua cloud | 4/4 kịch bản đạt, 0 exception, mỗi trận 1 bản ghi | `evidence/local/day3-match-20261210T173848Z/` |
| Game mặc định nối cloud | Khóa lưu mới `runebound.server.day4`, nên máy đã lưu địa chỉ USB của Ngày 8–9 cũng chuyển sang cloud | `MatchController.cs` |
| Build | Windows và APK Latest mới (APK SHA-256 `ac77f9ce020012cc…`) | `builds/README.md` |

### Điện thoại 4G với PC qua cloud (00:46–00:52, 11/12)

POCO X4 GT dùng **LTE, Wi-Fi tắt** (`dumpsys connectivity`: `MOBILE[LTE]`, `wifi_on=0`), `adb reverse` tắt; PC dùng mạng nhà. Hai bên nối `wss://runebound-server.onrender.com`. Người thật bấm trên cả hai máy.

| Trận | Ai tạo phòng | Vai | Kết quả | Bản ghi TiDB |
|---|---|---|---|---|
| `EUAHG` | PC (Thả quái) | Điện thoại vào bằng mã, tự nhận Chống quái (AR) | Bên thả thắng ở giây 87 (cổng 0) | 1 bản ghi `att`, điện thoại lưu (201) |
| `66PQM` | Điện thoại (Thả quái) | PC vào bằng mã, nhận Chống quái | Bên thả (điện thoại) thắng ở giây 100 | 1 bản ghi `att`, PC lưu |
| `AF2G5` | PC | Điện thoại vào bằng mã, nhận Thả quái | Điện thoại rời app ở giây 4 (`app_paused`), bị xử thua; PC thắng | 1 bản ghi `def`, PC lưu |

- Trang `/status` lúc đấu: **2 người chơi đang online, 1 trận đang đấu** (ảnh `evidence/local/cloud/day4-status-2players.png`). Bản ghi trạng thái mỗi 2 s khớp: phòng chờ 1 người, khi điện thoại vào thì `players 2, playing 1`.
- Nhập sai mã (`AF2G6`, `H1` còn lưu từ Ngày 8–9): server trả 404, game báo không có phòng, không vào phòng trống.
- Exception: chỉ có `AssetPackManager` (P3 đã biết từ Ngày 1–3). `low_memory` 36 lần trong log, app không bị đóng.
- Bằng chứng: `evidence/local/day4-phone-4g-20261211/` (`logcat.txt`, `status.txt`).
- Chưa đạt: phiên chơi liên tục ≥ 10 phút (buổi này khoảng 6 phút).

### (Đã xong) Bạn làm khi dậy (khoảng 15 phút), rồi nhắn mình

1. Chốt các quyết định bên dưới (nhất là Render và GitHub).
2. Nếu chọn Render: tạo repo **private** trên GitHub, cho phép mình commit và đẩy nhánh `day4-release` lên.
3. Tạo tài khoản Render, chọn **New → Blueprint**, trỏ vào repo, Render đọc `render.yaml`. Nhập 5 giá trị `MYSQL_HOST`, `MYSQL_PORT`, `MYSQL_USER`, `MYSQL_PASSWORD`, `MYSQL_DATABASE` giống trong `.env.mysql.local` (bạn tự nhập, không gửi mật khẩu qua chat).
4. Gửi mình địa chỉ dịch vụ (dạng `https://runebound-server-xxxx.onrender.com`). Mình kiểm tra `/status` và `POST/GET`, rồi đặt địa chỉ này làm mặc định trong game, build APK và Windows mới, và chuẩn bị bài thử điện thoại 4G với PC.



- [ ] **Deploy server game lên đâu?** Đề xuất: **Render Free**, Web Service build từ `backend/Dockerfile` (chạy đúng image Docker hiện có, có HTTPS/WSS sẵn), database giữ TiDB Cloud. Render build từ repo GitHub nên cần đẩy repo lên GitHub (để private được). Render Free ngủ sau 15 phút không có request và mất khoảng 1 phút để thức, nên trước demo phải mở trang trạng thái. Phương án khác: Railway trial, hoặc máy ảo cloud miễn phí chạy `docker compose` (giống "Docker trên server" nhất nhưng cài đặt lâu hơn, dễ trễ mốc 12:00). Không còn phương án "không deploy", vì Cloud là tiêu chí bắt buộc.
- [ ] **Cho phép tạo tài khoản/dịch vụ cloud và đặt biến môi trường TiDB trên dashboard?** Bạn tự tạo tài khoản và nhập mật khẩu TiDB; mình chỉ chuẩn bị cấu hình và kiểm tra.
- [ ] **Bản nộp có cần ký release không?** Nếu có: bạn tạo keystore (giữ ngoài repo), mình cấu hình build đọc keystore từ biến môi trường. Nếu không: nộp APK development và ghi rõ trong báo cáo.
- [ ] **Báo cáo cuối dạng gì?** Markdown trong `docs/` (mặc định), hay cần Word/PDF/slide theo mẫu của thầy?
- [x] **Cùng Wi-Fi:** bỏ. Theo chuẩn của bạn, hai máy nối qua server cloud, không cần chung mạng; không mở firewall trên PC.

## Quyết định của bạn (11/12)

- [x] Bỏ bài thử chơi liên tục ≥ 10 phút.
- [x] Chưa chốt bản nộp: còn cải thiện đồ họa game.
- [x] Kịch bản demo viết trước (`27_DEMO_SCRIPT.md`); sáng 12/12 bạn đọc và tập thử.
- [x] Chưa viết báo cáo cuối vì game chưa hoàn thiện.
- [x] Chưa gộp các nhánh vào `main`.

## Việc cần làm

### A. Online trên cloud (P0-a, buổi sáng)

- [x] Backend đọc cổng từ biến `PORT` (Render đặt cổng động), giữ ping WS 5 s; CORS và địa chỉ HTTP chỉ còn cho bản development.
- [x] **Trạng thái người chơi:** `/health` và trang `/status` trả số phòng, số người chơi đang kết nối, và từng phòng (mã, vai def/att đã có người, đang chờ hay đang đấu). Trang HTML đơn giản tự làm mới mỗi 2 s để mở trên màn hình khi demo. Không hiện IP người chơi. Có test pytest.
- [x] **Mã phòng:** menu Online có nút **Tạo phòng**, sinh mã 5 ký tự dễ đọc (bỏ 0/O, 1/I), hiện to trên màn chờ kèm nút sao chép; máy kia chọn **Vào phòng** và nhập mã. Bên tạo phòng chọn vai, bên vào nhận vai còn lại. Mã sai hoặc phòng chưa có ai thì báo rõ, không vào phòng trống. Có test EditMode.
- [x] Deploy image backend, đặt biến TiDB trên dashboard (không đưa vào image hay repo). `/health` 200 qua HTTPS.
- [x] Từ PC: `POST` 201 rồi retry 200 cùng UUID, `GET /api/runs` đúng 1 bản ghi; đối chiếu SQL Editor TiDB.
- [ ] Unity: bản release dùng `wss://<host>/ws/{room}` và `https://<host>/api/runs` mặc định; ô nhập server chỉ hiện ở bản development. Kiểm tra cleartext tắt ở release.
- [x] Test tự động: chạy `tools/test_day3_match.py` trỏ vào server cloud (4 kịch bản `defwin`, `attwin`, `defleave`, `attleave`).
- [x] **Thử thật hai mạng:** điện thoại dùng 4G (tắt Wi-Fi, rút USB) bên chống AR, PC dùng mạng nhà bên thả; một lần PC tạo phòng, một lần điện thoại tạo phòng, đổi vai. Trong trận, trang `/status` trên cloud hiện **2 người chơi**, chụp ảnh. Mỗi trận đúng 1 bản ghi TiDB. Đo độ trễ (thời gian từ `spawn` tới khi quái hiện trên điện thoại) và ghi lại.
- [ ] Thử rút mạng điện thoại giữa trận: PC nhận `left` trong khoảng 10 s, trận dừng, không lưu sai.

Nếu đến 12:00 phần A chưa xong: tiếp tục tối đa đến 14:00 (vì là tiêu chí bắt buộc), cắt bớt phần B và rút gọn phần D. Demo USB + Docker local chỉ là dự phòng khi mạng phòng bảo vệ lỗi, không thay được tiêu chí Cloud.

### B. Nợ từ Ngày 2–3 (P2, chỉ làm nếu A xong hoặc song song lúc chờ deploy)

- [ ] ~~Chơi liên tục ≥ 10 phút trên điện thoại~~ (bạn bỏ, 11/12): ghi logcat, số lần `low_memory`, có crash hay không.
- [ ] Đo FPS trên điện thoại khi bên chống gửi `state` 10 Hz: thêm bộ đếm FPS trong build development (log mỗi 5 s) vì `gfxinfo` không đo được surface Unity.
- [ ] Tia chớp: lấy 20 ảnh 28×28 thật vẽ trên điện thoại, so với ảnh train (độ dày nét, tỉ lệ, căn giữa). Chỉ ghi kết luận và đề xuất; **không train lại** vào ngày cuối trừ khi nguyên nhân là lỗi tiền xử lý sửa được trong vài dòng và parity vẫn đạt.

### C. Bản nộp (P0, đầu giờ chiều, sau mốc đóng băng)

- [ ] Chạy hồi quy: pytest backend, EditMode (chấp nhận đúng 1 fail là test shader Ngày 1–3, ghi rõ).
- [ ] Build Windows release (`builds/Windows/Runebound-Latest/`), mở bằng tay: menu, offline Dễ/Khó, Online vào server cloud, Trận gần đây. Xem bằng mắt màn chờ và hộp thoại phòng đầy (còn nợ từ Ngày 8–9), chụp ảnh.
- [ ] Build APK release (ký nếu bạn chọn), cài lên POCO X4 GT, thử nhanh: AR đặt sân, vẽ 6 rune, một trận online với PC.
- [ ] Ghi SHA-256, kích thước, commit của từng bản build. Bản cũ chuyển vào `builds/_old/` theo quy ước.
- [ ] Kiểm tra repo sạch bí mật: `git log --all -- .env*`, quét chuỗi mật khẩu/host TiDB trong file sắp commit.

### D. Demo (P0)

- [x] Viết `docs/27_DEMO_SCRIPT.md` (bản nháp 11/12, chờ bạn tập thử): thứ tự trình bày khoảng 10 phút, mỗi bước có lệnh hoặc thao tác và kết quả mong đợi.
  1. Kiến trúc một hình: Unity (Windows/Android AR) ↔ backend Docker (cloud) ↔ TiDB Cloud; CNN train bằng PyTorch → ONNX → Unity.
  2. AR trên điện thoại: quét mặt phẳng, đặt sân; fallback 3D.
  3. Vẽ rune: 6 lớp, xem độ tin cậy, sát thương theo độ khó.
  4. Multiplayer: PC bấm Tạo phòng, đọc mã; điện thoại 4G nhập mã và vào trận. Mở trang `/status` trên cloud thấy 2 người chơi. Rời trận giữa chừng = xử thua.
  5. Trận gần đây trong game và cùng bản ghi trong TiDB SQL Editor.
  6. Số liệu ML: accuracy 92,57%, confusion matrix, parity ONNX.
- [ ] Danh sách kiểm tra 15 phút trước demo: đánh thức server cloud (`/health`), sạc điện thoại, tắt Wi-Fi điện thoại, mở sẵn SQL Editor, có phương án dự phòng USB + Docker local.
- [ ] Tập demo một lần từ đầu đến cuối, bấm giờ, sửa kịch bản theo chỗ vấp.
- [ ] (Nếu cần) quay video demo làm phương án dự phòng khi mạng ở phòng bảo vệ lỗi.

### E. Báo cáo cuối và đóng dự án (P0, cuối ngày)

- [ ] Viết `docs/26_DAY4_RELEASE.md`: kết quả Ngày 10–11 kèm bằng chứng, như các báo cáo ngày trước.
- [ ] Viết `docs/FINAL_REPORT.md`: mục tiêu, kiến trúc, luật chơi, ML (dataset, model, metrics), backend/DB/cloud, AR, multiplayer, kiểm thử (bảng tổng hợp test và bài thử thiết bị), known issue, hướng phát triển. Lấy số liệu từ các báo cáo 09–26, không viết lại từ trí nhớ.
- [ ] Cập nhật `README.md` (cách chạy backend, cài APK, chạy bản Windows, chạy test), `checklist.md` (cột trạng thái cuối), `PROGRESS.md`.
- [ ] Commit trên `day4-release`, gộp lần lượt `day2-gameplay` → `day3-multiplayer` → `day4-release` vào `main` (khi bạn đồng ý), gắn tag `v1.0`.

## Lịch đề xuất

| Giờ | Việc | Mốc kiểm tra |
|---|---|---|
| 08:00–08:30 | Bạn chốt các quyết định ở trên; tạo nhánh; chạy hồi quy nền | pytest 22/22, EditMode 74/75 |
| 08:30–10:00 | A: `PORT`, trang `/status`, deploy, kiểm tra API cloud; song song nút Tạo phòng/Vào phòng trong Unity | `/status` qua HTTPS, `POST/GET` đúng 1 bản ghi |
| 10:00–12:00 | A: build có URL cloud, test tự động 4 kịch bản, thử 4G + PC hai vai bằng mã phòng, phiên ≥ 10 phút (B) | Ảnh `/status` 2 người chơi; **12:00 đóng băng tính năng** |
| 12:00–13:00 | Nghỉ; phân tích ảnh Tia chớp nếu có | |
| 13:00–15:00 | C: hồi quy, build release Windows/APK, thử bằng tay, chụp ảnh còn thiếu | SHA-256 hai bản build |
| 15:00–16:30 | D: viết kịch bản demo, tập một lần | Demo ≤ 10 phút không vấp |
| 16:30–18:30 | E: báo cáo Ngày 10–11, báo cáo cuối, README, checklist | |
| 18:30–19:00 | Commit, gộp `main`, tag `v1.0` (khi bạn đồng ý) | |

Điểm dừng tối thiểu nếu thiếu thời gian: A (đủ bốn tiêu chí) + C + bản rút gọn của D và E. Bỏ trước: phần B, video dự phòng, các mục phụ trong báo cáo cuối.

## Rủi ro

- **Cloud free ngủ hoặc hết hạn mức đúng lúc demo:** đánh thức trước, giữ USB + Docker local làm dự phòng, quay video.
- **WSS qua proxy của nhà cung cấp cắt kết nối im lặng:** đã có ping 5 s; nếu proxy đóng sau thời gian idle, client cần nối lại hoặc báo lỗi rõ.
- **4G có độ trễ cao:** bên thả có dư 0,25 năng lượng; nếu server vẫn bỏ qua nhiều lượt thả, tăng dư lên 0,5 và ghi số liệu.
- **Bản release khác bản development** (cleartext tắt, ô nhập server ẩn): phải thử APK release trên điện thoại thật, không suy ra từ bản development.
- **`low_memory` trên POCO:** đóng app khác trước demo; ghi vào known issue.
- **Hết giờ:** mốc 12:00 đóng băng tính năng, mốc 16:30 bắt đầu viết báo cáo dù phần trước chưa xong.
