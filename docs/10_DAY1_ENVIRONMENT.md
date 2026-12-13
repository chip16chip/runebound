# Kết quả kiểm tra môi trường Ngày 1–3 — 06/12/2026

Đã chạy kiểm tra chỉ đọc ngoài sandbox, không cài phần mềm hệ thống. Kết quả quan sát:

| Mục | Trạng thái | Kết quả thật |
| --- | --- | --- |
| Docker Desktop | Đạt | 4.98.0 (245422), tiến trình đang chạy |
| Docker Engine | Đạt | 29.9.2, Linux/amd64, trả thông tin server qua CLI |
| Docker Compose | Đạt | v5.6.1 |
| Unity Editor | Đạt về cài đặt/kết nối | ProductVersion 6000.6.3f1_45d8eee7de74, đang mở runebound/unity |
| Unity MCP | Đạt | Đọc project/info, editor/state và Console qua server local, root khớp đích |
| Android Build Support | Đạt về toolchain | Có AndroidPlayer, variations mono và il2cpp |
| Android SDK | Đạt về toolchain | Platforms android-34, android-36, android-37.0; build-tools 36.0.0 |
| ADB | Đạt về executable | Version 36.0.0-13206524, chạy adb version thành công |
| Android NDK | Đạt về file cài đặt | 27.2.12479018, r27c, đọc source.properties |
| OpenJDK | Đạt | Temurin 17.0.18+8, chạy java -version thành công |
| Windows player | Đạt về file cài đặt | Có windowsstandalonesupport |
| Console trước thêm package | Chưa thấy lỗi | Một cảnh báo dùng Input Manager; lần đọc sau thêm AR Foundation trả 0 error/warning |
| APK/AR/ONNX trên thiết bị | Chưa kiểm tra | POCO X4 GT chưa thể nối theo thông tin cuối của người dùng |

Lệnh trong sandbox trước đó không thấy các tiến trình ngoài sandbox. Kiểm tra ngoài sandbox đã xác nhận Editor và Docker đang chạy; không coi lần đọc thiếu tiến trình là phần mềm bị thiếu.

Không cần cài thêm Docker, Editor hoặc module Android. Package Unity và dependency Python cho Ngày 1–3 được cài trong phạm vi dự án đã duyệt; chưa phải nghiệm thu backend, build hay model.

## Commit đề xuất — chưa chạy

```powershell
git add -- README.md backend/README.md ml/README.md docs tools/unity_mcp.py
git commit -m "docs: record Ngày 1–3 toolchain checks"
```
