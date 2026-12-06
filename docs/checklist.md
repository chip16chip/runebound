# Checklist nghiệm thu Runebound

Chỉ đánh dấu đạt khi có kiểm tra thật. Cập nhật theo từng checkpoint; báo cáo môi trường cũ không thay bằng chứng game.

| Mục | Trạng thái hiện tại | Kiểm chứng cần có |
| --- | --- | --- |
| Docker Desktop/Engine/Compose | Đạt về môi trường | `10_DAY1_ENVIRONMENT.md` |
| Unity/Android toolchain | Đạt cài đặt/build | `10_DAY1_ENVIRONMENT.md`, `13_DAY1_APK_CHECKS.md`; APK cũ đã deployment/runtime trên POCO theo log |
| XR Plug-in Management + ARCore Android | Đạt về cấu hình | Một Android loader, ARCore Optional; `13_DAY1_APK_CHECKS.md` |
| APK tối thiểu đặt sân AR | Đạt về build/file | Succeeded, 0 errors; APK ARM64 có ARCore, ZIP và chữ ký v2 đạt |
| AR neo mặt phẳng trên POCO X4 GT | APK cũ lỗi; APK sửa chờ thiết bị | Lỗi load session subsystem đã có bằng chứng; xem `14_DAY1_DEVICE_FIX_RCA.md` và `15_DAY1_DEVICE_RETEST.md` |
| CNN 6 lớp Quick, Draw! | Đạt train/evaluation | 30.000 ảnh, seed 42, test 92,57% trên 3.000 ảnh; metrics/confusion matrix thật |
| runes.onnx | Đạt export/parity | ONNX checker đạt; 30/30 mẫu so khớp PyTorch, sai lệch logits tối đa 1,91e-6 |
| ONNX trong Unity Editor | Đạt kiểm tra mẫu | 6/6 mẫu so khớp ONNX Runtime |
| ONNX trên Android | Đạt trên APK cũ; APK sửa chờ thử lại | Log POCO: 10/10 nhãn và parity, đủ 6 lớp, max error 2.86102295E-06; không suy ra PASS cho APK mới |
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
