# Cài và kiểm thử lại APK Ngày 1–3

APK đích: `C:\Users\Bao\Downloads\runebound\builds\Android\Runebound-Day1-Fix.apk`.

Build đã hoàn tất: **0 lỗi, 354 cảnh báo**, file **51,81 MiB**, ZIP và chữ ký v2 đạt. SHA-256: `09f66621565191b78424ac889fd5cd63ea0b2ddf7688a9dc3370db97623b1c8e`. Đây là kiểm chứng build/file; AR, touch/UI và ONNX trên APK mới cần chạy lại theo các bước bên dưới.

Đây là bản development cùng package `com.runebound.sketchdefense`. Cài đè bằng `-r` để giữ dữ liệu. Nếu chữ ký không khớp, dừng và báo lỗi; không tự gỡ app hoặc xoá dữ liệu.

## Cài qua USB

Mở PowerShell tại thư mục dự án; bật USB debugging, mở khoá điện thoại và chấp nhận RSA. Nếu có nhiều thiết bị, thêm `-s <serial>` cho từng lệnh và kiểm tra đúng POCO.

```powershell
$adb = 'C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe'
& $adb devices -l
& $adb install -r '.\builds\Android\Runebound-Day1-Fix.apk'
& $adb shell am start -n com.runebound.sketchdefense/com.unity3d.player.UnityPlayerGameActivity
```

Có thể chép APK sang điện thoại và cài từ Files nếu chưa nối USB. Các hộp thoại cài APK/camera cần người dùng thao tác.

## Task 1 — ARCore và camera

1. Chạy app từ trạng thái đóng. Cho phép camera khi được hỏi. Không chọn Sân 3D trong lượt thử AR đầu.
2. Log cần có `xr_before_init session_descriptors=...ARCore-Session...`, `xr_initialized loader=... session=ARCore-Session`, rồi state Ready → SessionInitializing → SessionTracking. Không yêu cầu trạng thái thoáng qua luôn xuất hiện đầy đủ hoặc đúng số giây cố định.
3. Quét bàn/sàn có hoạ tiết và đủ sáng. Chạm ngoài UI để đặt sân; cần thấy `anchor_placed`, di chuyển và quay lại xem sân có giữ vị trí.
4. Thử Đặt lại, Sân 3D rồi AR. Trong lúc availability/install/khởi tạo lâu, app phải chờ hoặc cho chọn Sân 3D; không tự kết luận Unsupported sau 12 giây.
5. Với lượt thử từ chối quyền, đổi quyền Camera trong Android Settings bằng tay, chạy lại và từ chối. Cần có fallback_reason camera_permission_denied và sân 3D dùng được. Sau đó bật lại quyền để thử AR. Không tự xoá dữ liệu app để reset quyền.

## Task 2 — Input và UI

- Thử AR, Đặt lại, Sân 3D, Thử ONNX, Lưu ảnh 28×28; mỗi lần chạm chỉ kích hoạt một thao tác.
- Chạm UI không đặt lại sân AR. Chạm ngoài UI trên plane mới đặt sân.
- Đưa app xuống nền rồi mở lại; chạm và UI phải tiếp tục hoạt động.
- Log không được có InputUpdateType.None, exception từ EnhancedTouch/Finger hoặc lỗi onDeviceChange. Không bỏ qua lỗi nếu UI vẫn có vẻ bấm được.

## Task 3 — Rendering và xoay màn hình

- Trong AR và fallback, sân phải xanh và cổng vàng, không magenta/nhấp nháy/nhiễu shader.
- Xoay Portrait ↔ Landscape vài lần; cả năm nút và trạng thái AI/AR nằm trong vùng an toàn, không cắt chữ hoặc che lẫn nhau.
- Kiểm tra camera feed AR vẫn hiện, anchor không nhảy do thao tác UI/xoay; ghi ảnh/video nếu sai.

## Task 4 — ONNX và bộ nhớ

- Bấm Thử ONNX sáu lần để chạy đủ circle/lightning/star/sword/crown/dragon. Ghi prediction, probability, parity và max_logit_error thật; không dùng chỉ số trên APK cũ để nghiệm thu APK sửa.
- Lặp ít nhất một vòng và thử Lưu ảnh. Tiêu chí parity hiện có: max error < 0.001; giữ nguyên input và model.
- Chạy AR/3D/ONNX khoảng 10 phút, đổi hướng và nền/foreground. Ghi mọi `[Runebound.Device] low_memory`, crash/ANR hoặc AssetPackManager; RAM cần đo thực tế, không suy ra từ việc build thành công.

## Thu log

Sau khi app đã chạy, tìm PID và bắt log Unity của đúng app. Không cần xoá log hệ thống:

```powershell
$appPid = (& $adb shell pidof -s com.runebound.sketchdefense).Trim()
& $adb logcat --pid=$appPid -v threadtime 'Unity:D' '*:S' |
  Tee-Object -FilePath '.\evidence\local\Runebound-Day1-Fix-Device-Log.txt'
```

Ctrl+C khi kết thúc. Nếu app khởi động lại, PID đổi: chạy lại lệnh lấy PID và dùng tên file mới để giữ log cũ. Unity log không thay log crash hệ thống; khi crash, lưu thêm báo cáo bằng Android Logcat và lọc thông tin riêng tư trước khi chia sẻ.

Gửi kết quả từng tiêu chí **PASS / FAIL / chưa kiểm tra**, log/ảnh và SHA APK đã cài. AR chỉ được ghi PASS khi có bằng chứng camera/plane/anchor trên thiết bị thật.

## Kết quả kiểm thử thiết bị — 06/12/2026, 23:27–23:35 (Asia/Saigon)

Thiết bị: POCO X4 GT (model 22041216G, `xaga_global`), qua USB. Đã cài đè `Runebound-Day1-Fix.apk` bằng `adb install -r` (Success, giữ dữ liệu), SHA-256 APK trên đĩa `09f66621565191b78424ac889fd5cd63ea0b2ddf7688a9dc3370db97623b1c8e`, khởi động lạnh sau `am force-stop`.

Log: `evidence/local/Runebound-Day1-Fix-Device-Log-20261206.txt` — 2.317 dòng, 288.327 byte, SHA-256 `df81ecd7c4691eaf049beef5372b29dbba0ea1542da1697be87b433b6d283dac`. Bộ lọc `Unity:V AndroidRuntime:E DEBUG:V libc:F ActivityManager:W`, bắt từ lúc cài tới 23:35:10. Hai PID app: 6796 (lượt đầu) và 12868 (sau khi người dùng thu hồi quyền Camera — Android tự kết thúc tiến trình, không phải crash).

| Task | Người dùng | Bằng chứng log | Kết luận |
| --- | --- | --- | --- |
| 1. ARCore/camera | PASS | `xr_initialized loader=ARCoreLoader session=ARCore-Session`; CheckingAvailability → Ready → SessionInitializing → SessionTracking; `anchor_placed tracking=Tracking` 5 lần; `fallback_reason=camera_permission_denied` + `fallback_3d_ready`, sau đó bật lại quyền và vào AR lại được. Có các trạng thái tạm InsufficientFeatures/InsufficientLight rồi trở lại SessionTracking | **PASS** |
| 2. Input/UI | PASS | Không có InputUpdateType.None, exception EnhancedTouch/Finger, onDeviceChange hay exception của app. Background/foreground không có dòng log riêng: dựa trên xác nhận người dùng | **PASS** |
| 3. Rendering/xoay | PASS | ArenaBoard và Gate dùng URP/Unlit `supported=True` (OpenGLES3); layout ghi cả portrait 1080×2460 và landscape 2460×1080 với safe area tính lại theo hướng. Màu sân/cổng và không magenta theo quan sát người dùng | **PASS** |
| 4. ONNX/bộ nhớ | PASS | Đủ 6 lớp circle/lightning/star/sword/crown/dragon dự đoán đúng, parity=True, max_logit_error lớn nhất 2,86e-6 (< 0,001); lặp thêm vòng 2; 3 lần `saved_input` PNG. Không crash/ANR/FATAL | **PASS (ONNX); bền bỉ một phần** |

Giới hạn và quan sát:

- Phiên chạy liên tục khoảng **7 phút** (23:27:56–23:35:10), chưa đủ mốc ~10 phút của Task 4. Người dùng chọn ghi nhận luôn; không suy ra độ ổn định dài hơn.
- `[Runebound.Device] low_memory` xuất hiện 48 lần. Cùng thời điểm ActivityManager khởi động lại dịch vụ của ứng dụng khác do mem-pressure, tức máy đang chịu áp lực RAM toàn hệ thống. Bộ nhớ Unity allocated nằm trong khoảng 61,7–71,5 MB, không có xu hướng tăng dần; PSS app đo bằng dumpsys lúc 23:33 ≈ 565 MiB. Ghi là quan sát, không phải lỗi.
- AssetPackManager ClassNotFoundException xuất hiện ở mỗi lần khởi động (known issue P3, báo cáo 18); app tiếp tục bình thường.

**Kết luận: APK AR Fix PASS nghiệm thu AR/device trên POCO X4 GT** (Task 1–4, bài chạy bền 7 phút). Không sửa source, APK, Manifest hay cấu hình trong lượt này.
