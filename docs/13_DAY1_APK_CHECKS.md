# APK AR/ONNX Ngày 1–3 — kết quả kiểm tra 06/12/2026

## Kết quả

**Đạt ở mức build và kiểm tra file.** Build trước đã hoàn tất thành công; không cần chạy lại chỉ vì lần polling trước bị gián đoạn.

- APK: `builds/Android/Runebound-Day1-AR.apk`.
- Kích thước file thực tế: **54.752.108 byte**, khoảng **52,22 MiB**.
- SHA-256: `11EB5EE9004EBB5368E19E4E7771EDFE15DC190E129CEF340FE44FFAE1F0441D`.
- Unity build job `build-abbd9ddcc2`: **Succeeded**, **0 errors**, **361 warnings**; hoàn tất khoảng 11:11:55 ngày 06/12/2026 (Asia/Saigon).
- Scene: `Assets/_Runebound/Scenes/Day1Lab.unity`; kiến trúc **ARM64**, IL2CPP, minimum SDK 26, target SDK 36.
- APK manifest: debuggable, package `com.runebound.sketchdefense`, ARCore metadata **optional**.
- Có `libUnityARCore.so`, `libarcore_sdk_c.so`, `libarcore_sdk_jni.so` cho arm64-v8a.
- ZIP CRC: không phát hiện entry lỗi.
- `apksigner verify --verbose`: **Verifies**, APK Signature Scheme **v2=true**, 1 signer.
- XR Plug-in Management có một loader Android; ARCore Optional. Unity HTTP policy là `DevelopmentOnly`.

BuildReport.summary.totalSize ghi 1.050.455.483 byte; đây không phải kích thước file APK. Báo cáo này dùng số đo file APK trực tiếp khi ghi dung lượng tải/cài.

Bằng chứng build report/Console thực: `evidence/local/apk-build-report-20261206T045645682Z.log`. Việc polling ban đầu bị thiếu dữ liệu trong lúc Editor bận không có nghĩa build thất bại; đã đối chiếu lại build report và file kết quả.

## Cảnh báo và giới hạn

Build còn 361 cảnh báo, gồm các cảnh báo shader trong package Inference, kiểm tra phiên bản Gradle khi active Editor platform không phải Android, resource worker/tensor chưa giải phóng trong Editor và cảnh báo asset package immutable. Không tuyên bố Console sạch hoặc sửa tay Library để xoá cảnh báo. Cần rà soát trước bản phát hành cuối.

**Chưa kiểm tra trên điện thoại thật:** cài/chạy APK, cấp/từ chối quyền camera, dò mặt phẳng và giữ anchor khi di chuyển, inference ONNX trên POCO X4 GT. Có file APK không thay thế các bài thử này.

Đây là lab AR/ONNX Ngày 1–3, chưa phải game hoàn chỉnh. Multiplayer giữa hai Unity client và Android–PC Wi-Fi vẫn chưa được nghiệm thu.

## Thử trên thiết bị khi sẵn sàng

1. Cài APK trên POCO X4 GT; thao tác cấp quyền camera do người dùng thực hiện.
2. Quét mặt phẳng ngang, chạm ngoài UI để đặt sân; di chuyển camera để kiểm tra anchor.
3. Thử Đặt lại, Sân 3D, AR và từ chối camera/fallback.
4. Bấm Thử ONNX để chạy các ảnh test thật; so sánh nhãn/xác suất và parity, lưu ảnh đầu vào 28x28 nếu cần.
5. Ghi log/ảnh/video thật và cập nhật checklist; chưa đánh dấu đạt thiết bị trước khi thử.

## Commit đề xuất — chưa chạy

```powershell
git add -- unity/Assets/_Runebound unity/Assets/Settings unity/Packages unity/ProjectSettings docs/13_DAY1_APK_CHECKS.md
git commit -m "feat: add ARCore optional lab and rune ONNX probe"
```
