# Checklist nghiệm thu Runebound

Chỉ đánh dấu đạt khi có kiểm tra thật. Cập nhật theo từng checkpoint; báo cáo môi trường cũ không thay bằng chứng game.

| Mục | Trạng thái hiện tại | Kiểm chứng cần có |
| --- | --- | --- |
| Docker Desktop/Engine/Compose | Đạt về môi trường | `10_DAY1_ENVIRONMENT.md` |
| Unity/Android toolchain | Đạt cài đặt/build | `10_DAY1_ENVIRONMENT.md`, `13_DAY1_APK_CHECKS.md`; APK cũ đã deployment/runtime trên POCO theo log |
| XR Plug-in Management + ARCore Android | Đạt về cấu hình | Một Android loader, ARCore Optional; `13_DAY1_APK_CHECKS.md` |
| APK tối thiểu đặt sân AR | Đạt về build/file | Succeeded, 0 errors; APK ARM64 có ARCore, ZIP và chữ ký v2 đạt |
| AR neo mặt phẳng trên POCO X4 GT | **PASS trên APK AR Fix** | 06/12 23:27–23:35: ARCore-Session → SessionTracking, anchor_placed 5 lần, fallback camera_permission_denied, input/xoay không lỗi; người dùng xác nhận Task 1–4 PASS. Log `Runebound-Day1-Fix-Device-Log-20261206.txt`; chạy bền ~7 phút (chưa đủ 10). Xem mục kết quả trong `15_DAY1_DEVICE_RETEST.md` |
| CNN 6 lớp Quick, Draw! | Đạt train/evaluation | 30.000 ảnh, seed 42, test 92,57% trên 3.000 ảnh; metrics/confusion matrix thật |
| runes.onnx | Đạt export/parity | ONNX checker đạt; 30/30 mẫu so khớp PyTorch, sai lệch logits tối đa 1,91e-6 |
| ONNX trong Unity Editor | Đạt kiểm tra mẫu | 6/6 mẫu so khớp ONNX Runtime |
| ONNX trên Android | **Đạt trên APK cũ và APK AR Fix** | APK Fix: 6/6 lớp đúng, parity=True, max_logit_error ≤ 2,86e-6, lưu 28×28 đạt; low_memory 48 lần do áp lực RAM hệ thống, Unity allocated ổn định 62–72 MB |
| Backend game chạy bằng Docker | Đạt backend/API | Hai service riêng healthy; 16 test đạt, API ghi/đọc thật; không thay kiểm chứng Unity multiplayer |
| Hai client Unity PC cùng phòng | Đạt lab giao thức trên một PC | Hai Windows player headless, PID khác nhau: 4/4 case thật đạt (exchange, full, left, connection failure); 15 snapshot, 2 spawn, shot/end và marker khớp. 38 EditMode test đạt. Chưa thử hai máy vật lý/UI bằng tay; xem `16_DAY1_UNITY_MULTIPLAYER.md` |
| APK NetworkLab DEV riêng | Đạt build/artifact | `builds/Android/Development/Runebound-NetworkLab-DEV.apk`; app/package DEV riêng, IL2CPP ARM64, debuggable/INTERNET, ZIP/chữ ký v2 đạt; 0 errors/355 warnings, 38 EditMode test đạt; xem báo cáo 18. Không thay APK AR/bản nộp |
| Android–PC qua USB adb reverse | **Đạt chức năng trên thiết bị thật, 26/26 thủ công** | Người dùng thử Windows + POCO X4 GT/Android 13: USB01 8/8, USB02 8/8, Left 5/5, Full 5/5; spawn/snapshot/shot counter+render/end đạt. Log `networklab-phone-20261206-171214763.log`; policy cleartext False nhưng WS hai chiều đạt. Reverse đã tắt theo người dùng. Còn hai vấn đề runtime, xem mục 10–12 báo cáo 18 |
| WebSocket Leave/lifecycle | **Đã sửa (Ngày 8–9), đạt trên Windows và điện thoại** | `RoomSocket` đóng socket dưới khóa gửi, chỉ dispose sau khi vòng đọc kết thúc; 2 test EditMode rời phòng; rời giữa trận ở cả hai phía trên hai bản Windows: 0 exception (`24_DAY3_MULTIPLAYER.md`). Điện thoại–PC: rời trận ở F1/F2 sạch, 0 exception |
| AssetPackManager startup | Known issue, P3 đề xuất | Unity PlayAssetDelivery wrapper dò lớp thiếu rồi bắt/log exception; app tiếp tục và 26/26 đạt. Không tự thêm dependency; xem RCA mục 11 báo cáo 18 |
| Android–PC cùng Wi-Fi | Chưa kiểm tra; chỉ sau USB nếu cần | `17_DAY1_LAN_DEVELOPMENT_PLAN.md`; IP khảo sát 192.168.1.205, WiFi/index 6/Public; chưa bind LAN/mở firewall/đổi profile. Hỏi riêng trước đổi profile và trước tạo rule TCP 8000/LocalSubnet; MySQL không publish |
| Điện thoại 4G–PC qua WSS | **Đạt (Ngày 10–11)** | Server Docker trên Render `wss://runebound-server.onrender.com`, dữ liệu TiDB. 11/12: POCO dùng LTE (Wi-Fi tắt), PC mạng nhà; 3 trận vào bằng mã phòng (mỗi bên tạo phòng ít nhất một lần, có rời trận = xử thua), mỗi trận 1 bản ghi; `/status` hiện 2 người chơi (`cloud/day4-status-2players.png`). Xem `25_DAY4_PLAN.md` |
| Ghi/đọc MySQL local, lưu một lần | Đạt | MySQL 8.4.13 qua TLS1.3, verify cert/hostname; POST 201, retry 200, COUNT=1 |
| TiDB Cloud configuration/schema | **PASS phiên kiểm chứng** | Người dùng đã bootstrap runebound.matches; backend thử nạp `.env.mysql.local`, TLS/POST/GET thật đạt với quyền DML hiện có. Docker 8000 vẫn dùng MySQL local; không đổi deployment. Xem `19_DAY1_CLOUD_ACCEPTANCE.md` |
| TiDB Cloud TLS | **PASS kết nối thật** | TLSv1.3/TLS_AES_128_GCM_SHA256, certificate/hostname verified, server TiDB v8.5.3-serverless; `evidence/local/cloud/20261206T103302605740Z/preflight.json` |
| POST / GET / TEST-CLOUD persistence trên TiDB | **PASS thực tế** | `api-cloud-20261206T105508606249Z.json`: POST201, retry200/created=false, GET200 khớp; tiến trình mới đọc SQL/TLS sau khi backend thử dừng, count=1. UUID 788f1d04-366f-58c8-9843-2d128c9939a5, room TEST-CLOUD. Không suy từ health |
| Ảnh TEST-CLOUD trên quản trị TiDB | **PASS — đã xem ảnh thật** | `evidence/local/cloud/TEST-CLOUD-admin.png`; TiDB Cloud SQL Editor, đúng UUID/TEST-CLOUD/multiplayer/score123/created_at như API. Ảnh gốc không chỉnh sửa, lưu nội bộ/Git ignore; không có password/connection string, URL còn định danh instance/org |
| Bản Windows | Đạt build và bài thử lab mạng | `builds/Windows/Day1NetworkLab-Final/Runebound-Day1-Net.exe`; x64 Mono development, 0 errors/1 warning, 4/4 integration case đạt; giữ cả thư mục player. UI/hình ảnh/gameplay hoàn chỉnh chưa nghiệm thu |
| Luật offline/vẽ/sát thương/năng lượng/thắng | **Đạt — chơi thật trên POCO X4 GT** | Ngày 4–7: EditMode 64/65 (fail còn lại là test shader Ngày 1–3 chỉ ở batchmode); phòng thủ Dễ/Khó, quái khủng, đấu bot 120 s, chặn vạch quẹt, AR đặt/đặt lại/3D đều thử trên điện thoại 08/12. Công thức `round(22 + 30c + 36·bonus)` bạn đã chốt. APK `Runebound-Day2-Game-Final2.apk`. Còn mở: phiên ≥ 10 phút, Tia chớp nhận yếu. Xem `20_DAY2_GAMEPLAY.md` |
| Multiplayer trong game + lưu trận (Ngày 8–9) | **Đạt trên hai bản Windows và điện thoại–PC qua USB** | Điện thoại–PC 10/12: USB1 (điện thoại chống AR), USB2 (đổi vai), F1/F2 rời trận = xử thua, bên ở lại thắng; mỗi trận 1 bản ghi TiDB. APK `Runebound-Day3-Online3.apk`. Lưu khi mất mạng (giữ trên máy, gửi lại) và Trận gần đây đã kiểm tra. Ảnh SQL Editor TiDB đạt (`cloud/day3-sqleditor.png`). Nút Home giữa trận trên điện thoại đạt (H1). APK cuối `Runebound-Day3-Final.apk` (SHA-256 `8109d611502042bf…`), đã cài lên điện thoại. Xem `24_DAY3_MULTIPLAYER.md` |

## Cách demo dự kiến

1. Chạy backend bằng Compose, mở hai client với hai vai vào cùng mã phòng.
2. Android–PC USB đã đạt 26/26 theo người dùng; khi tái thử dùng báo cáo 18, thu log và tắt reverse sau thử. Kiểm tra lifecycle candidate riêng sau khi được duyệt; chỉ xét Wi-Fi khi USB không đủ và hỏi riêng profile/firewall.
3. Trên Android bật AR, quét mặt phẳng, chạm đặt sân rồi di chuyển camera; thử fallback.
4. Vẽ sáu lớp và nét tự do; xem input 28x28/logits/softmax thật; đối chiếu model đã train.
5. Cloud TLS/POST/GET/SQL và ảnh TEST-CLOUD đã đạt 6/6 theo báo cáo 19. Giữ nguyên record/evidence; marker test không thay bằng chứng một trận gameplay hoàn chỉnh.

## Kết luận Ngày 1–3 hiện tại

**Ngày 1–3 đạt đủ các gate bắt buộc.** Cloud 6/6, USB NetworkLab 26/26, build/ML/backend local giữ nguyên; APK AR Fix PASS AR/input/render/ONNX trên POCO X4 GT ngày 06/12 (chạy bền ~7 phút). Còn theo dõi: lỗi lifecycle Leave P2 chờ duyệt M1, AssetPackManager P3, low_memory là quan sát. Wi-Fi/4G/WSS và gameplay thuộc các ngày sau. Chờ người dùng xác nhận chuyển Ngày 4–7 và quyết định commit.
