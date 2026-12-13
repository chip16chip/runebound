# Ngày 1–3 — kế hoạch đã duyệt

## Thứ tự ưu tiên

1. Kiểm tra Docker Desktop/Engine/Compose, Editor 6000.6.3f1, Android Build Support gồm SDK, NDK, JDK. Thiếu phần mềm hệ thống phải liệt kê và hỏi trước khi cài.
2. Thêm AR Foundation 6.6.2, ARCore 6.6.2, AI Inference 2.6.1; cấu hình XR Plug-in Management với ARCore trên Android.
3. Tạo scene tối thiểu đặt sân lên mặt phẳng, có AR Optional/fallback và thao tác đặt sân tách khỏi vẽ/UI. Build APK development càng sớm càng tốt.
4. Chạy train CPU trong .venv đồng thời: 5.000 ảnh mỗi lớp, seed 42, split 80/10/10; xuất runes.onnx thật, accuracy/confusion matrix và so khớp PyTorch–ONNX Runtime. Artifact mỗi lần train nằm trong thư mục mới.
5. Thử ONNX trong Unity và trên điện thoại khi thiết bị sẵn sàng; hỗ trợ xem ảnh đầu vào 28x28 và thiếu model.
6. Backend FastAPI/Docker/Compose và MySQL local; hai client PC cùng phòng, rồi điện thoại–PC cùng Wi-Fi. Giữ nguyên hợp đồng mạng reference, thêm validation và xử lý lỗi.
7. Cập nhật kết quả thật: đạt/chưa đạt/chưa kiểm tra, file thay đổi, hướng dẫn chạy, phần người dùng làm tay và commit đề xuất. Dừng cuối Ngày 1–3.

## Giới hạn đã thống nhất

- Chỉ ghi trong runebound; reference và bản HTML cũ giữ nguyên.
- Không tự commit/push, không xoá dữ liệu, không đọc giá trị .env.mysql.local.
- Không cloud/tunnel/firewall. Nếu cần mở firewall cho Wi-Fi, phải hỏi riêng.
- HTTP/WS chỉ có trong bản development. Release dùng HTTPS/WSS.
- Có APK chưa đồng nghĩa AR đã đạt. Có model chưa đồng nghĩa inference trên điện thoại đã đạt. Hai PC local chưa chứng minh chơi qua 4G.
- Lỗi vô hại/compile mới được tự xử lý và ghi lại; nguy cơ dữ liệu/bí mật, cài phần mềm hệ thống, Administrator, cổng ra ngoài, phí/cloud, đổi phạm vi hoặc cùng lỗi sửa ba lần chưa được: dừng hỏi.

## Checkpoint và commit đề xuất

| Checkpoint | Bằng chứng cần có | Commit đề xuất |
| --- | --- | --- |
| Môi trường | Phiên bản thực của Docker, Unity, SDK/NDK/JDK | `docs: record Day 1 toolchain checks` |
| APK AR | Console/compile, XR settings, build report và file APK; thiết bị ghi riêng | `feat: add minimal AR arena development build` |
| CNN/ONNX | Dataset manifest/split, metrics, confusion matrix, ONNX checker/parity | `feat: train Quick Draw rune CNN and export ONNX` |
| Multiplayer | Test phòng/vai/relay, hai PC rồi Android–PC Wi-Fi | `feat: add validated room server and Unity network probe` |

Các lệnh commit chỉ được đề xuất; người dùng tự quyết định chạy.
