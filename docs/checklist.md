# Checklist nghiệm thu Runebound

Chỉ đánh dấu đạt khi có kiểm tra thật. Cập nhật theo từng checkpoint; báo cáo môi trường cũ không thay bằng chứng game.

| Mục | Trạng thái hiện tại | Kiểm chứng cần có |
| --- | --- | --- |
| Docker Desktop/Engine/Compose | Đạt về môi trường | `10_DAY1_ENVIRONMENT.md` |
| Unity/Android toolchain | Đạt về cài đặt | `10_DAY1_ENVIRONMENT.md`; chưa chứng minh build |
| XR Plug-in Management + ARCore Android | Đạt về cấu hình | Một Android loader, ARCore Optional; `13_DAY1_APK_CHECKS.md` |
| APK tối thiểu đặt sân AR | Đạt về build/file | Succeeded, 0 errors; APK ARM64 có ARCore, ZIP và chữ ký v2 đạt |
| AR neo mặt phẳng trên POCO X4 GT | Chưa kiểm tra | Thử thiết bị thật, di chuyển camera, từ chối quyền/fallback |
| CNN 6 lớp Quick, Draw! | Đạt train/evaluation | 30.000 ảnh, seed 42, test 92,57% trên 3.000 ảnh; metrics/confusion matrix thật |
| runes.onnx | Đạt export/parity | ONNX checker đạt; 30/30 mẫu so khớp PyTorch, sai lệch logits tối đa 1,91e-6 |
| ONNX trong Unity Editor | Đạt kiểm tra mẫu | 6/6 mẫu so khớp ONNX Runtime |
| ONNX trên Android | Chưa kiểm tra | Cần chạy trên POCO X4 GT thật |
| Backend game chạy bằng Docker | Đạt backend/API | Hai service riêng healthy; 16 test đạt, API ghi/đọc thật; không thay kiểm chứng Unity multiplayer |
| Hai client Unity PC cùng phòng | Chưa đạt | Hai vai, ready/relay/left và đồng bộ |
| Android–PC cùng Wi-Fi | Chưa kiểm tra | Bản development, cùng room, hai thiết bị thật |
| Điện thoại 4G–PC qua WSS | Chưa kiểm tra | Chỉ thực hiện sau phê duyệt triển khai mạng công khai |
| Ghi/đọc MySQL local, lưu một lần | Đạt | MySQL 8.4.13 qua TLS1.3, verify cert/hostname; POST 201, retry 200, COUNT=1 |
| MySQL cloud qua TLS | Chưa kiểm tra | Chưa tạo tài nguyên cloud |
| Bản Windows game | Chưa kiểm tra | File build và chạy thật |
| Luật offline/vẽ/sát thương/năng lượng/thắng | Chưa kiểm tra | Test Unity và chơi thật theo reference/prompt |

## Cách demo dự kiến

1. Chạy backend bằng Compose, mở hai client với hai vai vào cùng mã phòng.
2. Thử thêm Android cùng Wi-Fi khi APK và thiết bị sẵn sàng; hỏi trước nếu cần firewall.
3. Trên Android bật AR, quét mặt phẳng, chạm đặt sân rồi di chuyển camera; thử fallback.
4. Vẽ sáu lớp và nét tự do; xem input 28x28/logits/softmax thật; đối chiếu model đã train.
5. Hoàn tất một trận, xác minh chỉ có một record, đọc lại API/DB; cloud chỉ nghiệm thu sau phê duyệt và triển khai thật.
