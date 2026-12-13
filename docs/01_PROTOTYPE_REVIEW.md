> **Ghi chú phạm vi mới (06/12/2026):** Tài liệu M0 được giữ làm lịch sử. Nội dung về k-NN, không có multiplayer, bộ HTML cũ và kế hoạch ba tuần đã được thay thế bởi prompt mới: multiplayer, CNN Quick, Draw! chạy trong Unity, tiến độ 11 ngày (02–12/12/2026, chia 4 giai đoạn). Chuẩn đối chiếu là `reference/`; xem [khảo sát mới](08_PROJECT_SURVEY.md).

# Phân tích HTML mẫu

Nguồn: `unity/runebound_demo_with_menu.html`, 49 dòng vật lý, nhiều hàm được minify chung dòng. Đã đọc toàn bộ mã; **chưa kiểm thử tương tác trong trình duyệt**.

SHA-256: `B30401EEC3A18F600618036DE950CF1993EEF94A8367C4CC33FE73AFFE3089EC`.

## Thiết kế tái sử dụng

| Thành phần | Quan sát trong HTML | Hướng Unity |
|---|---|---|
| Main Menu | Ba nút Bắt đầu / Sách phép thuật / Hướng dẫn; menu giữ trận tạm dừng | State machine riêng cho menu, pause, combat và kết thúc |
| Mỹ thuật/UI | Nền xanh đêm, điểm nhấn cyan/vàng, panel bo góc, nét phát sáng | URP, uGUI/TMP, Canvas Scaler và safe area; giảm blur nặng trên Android |
| HUD | Màn /10, điểm, quái còn, HP cổng | UI đọc sự kiện từ game state |
| Vẽ | Pointer input, từng stroke, bật Ghép nét rồi bấm Bắn hình, Xóa | Input System cho chuột/chạm; một vùng vẽ UI tránh chạm nhầm nút |
| Projectile | `normalizeStrokes` giữ danh sách các nét; `drawShape` vẽ mỗi stroke riêng | Một LineRenderer cho mỗi stroke, dùng chung hệ tọa độ local |
| Mục tiêu | Ưu tiên quái gần cổng nhất theo trục y | Đo quãng đường còn lại tới cổng trong arena local |
| Sách phép | 6 mẫu, độ khó 1–5; xem trước và trong trận | SpellDefinition dạng ScriptableObject, thêm base damage và cách vẽ |
| Quái | 10 tên/kiểu dáng đơn giản; HP, tốc độ tăng theo tier | Prefab tái sử dụng asset hợp lệ, animation đơn giản, dữ liệu tách riêng |
| Màn | 10 màn, spawn nhanh dần, hồi 12 HP khi qua màn | WaveDefinition cấu trúc rõ ràng; boss được đặt tường minh ở màn 10 |
| Vẽ tự do | Không nhận diện vẫn bắn được | Giữ fallback cơ bản có trần sát thương |

Sáu mẫu hiện có: **Tia chớp, Trái tim, Ngôi sao, Kiếm, Vương miện, Rồng**. Giữ bộ này cho MVP; chưa cần bổ sung mẫu để đủ số lượng. Hiện sách phép chưa ghi base damage và hướng dẫn thứ tự nét chi tiết.

## Những điểm cần sửa khi hiện thực

### Tiến trình màn có thể bị kẹt

Ở dòng 29, quái chạm cổng bị đặt `hp=0` rồi xóa nhưng không tăng `killed`. Điều kiện qua màn lại yêu cầu `killed >= 2 + wave`. Nếu có một quái lọt cổng và HP cổng còn dương, hết quái vẫn không qua màn.

Thiết kế mới cần phân biệt `spawned`, `alive`, `defeated`, `escaped`; hoàn tất màn khi hết lượt spawn và `alive=0`, nếu cổng còn HP. `remaining` phải gồm quái chưa spawn và quái còn sống.

### Hình nhiều nét bị nối giả trong ML

Ở dòng 27, `strokes.flat()` được đưa vào `raster(P)`. Raster nối các điểm liên tiếp nên sinh đoạn nối từ cuối nét trước đến đầu nét sau. Hình projectile vẫn giữ stroke riêng, nhưng đặc trưng ML khác hình người dùng thực sự vẽ. Unity/API phải truyền `strokes[][]`, raster hóa từng nét và chỉ ghép ảnh sau đó.

### ML có thật nhưng chưa đủ tiêu chí đánh giá

- Có k-NN, k=5, phiếu có trọng số theo khoảng cách; tập ví dụ gồm 6 × 18 = **108 biến thể tổng hợp** từ template. Đây không phải if/else giả làm AI.
- Không có tập test độc lập, dữ liệu người thật, Accuracy, Macro-F1 hay confusion matrix.
- Phép thay đổi scale phần lớn bị bước chuẩn hóa bounding box triệt tiêu; 18 biến thể không tương đương 18 cách vẽ độc lập.
- Ngưỡng phiếu `0.55` và khoảng cách `90` chưa được hiệu chỉnh trên validation/OOD.
- Bonus hiện dùng khoảng cách phân loại; cần thước đo hình học riêng cho chất lượng và hiệu chỉnh độc lập, không lấy phiếu k-NN làm độ giống.

### Sát thương còn dễ bị khai thác

`complexity()` cộng chiều dài, số góc và số stroke rồi clamp. Clamp giới hạn mức thưởng nhưng không ngăn nguệch ngoạc/lặp nét nhanh đạt trần. Cần resample theo độ dài, loại nhiễu, đo độ phủ nét duy nhất, phạt đi lại nét, giới hạn số điểm/nét/thời gian và đo damage mỗi giây vẽ.

### Projectile chưa gây sát thương bằng va chạm thật

HTML giữ hình nhưng sau `life=.52` trừ HP vào object `target` đã chọn, không dựa trên giao nhau hình học. Unity cần collider/swept hit test trong arena, xử lý mục tiêu chết giữa đường và giới hạn gây damage một lần. Tách phần va chạm và phần hiển thị hình gốc.

### Boss chưa được bảo đảm riêng cho màn 10

Tier được chọn ngẫu nhiên bằng công thức dựa trên màn. Boss có thể xuất hiện trước màn 10. Thiết kế mới dùng danh sách spawn trong WaveDefinition; boss màn 10 được cấu hình rõ.

### AR và Cloud mới dừng ở prototype

- Dòng 31 dùng `getUserMedia`: không có plane detection, raycast, anchor hay tracking. `drawBackground` còn tô nền canvas kín nên camera phía dưới có thể không hiển thị. Không nghiệm thu AR từ nút này.
- Dòng 33 gửi `POST /api/runs`; API đề xuất của đồ án dùng session/event/complete. Không cần duy trì endpoint cũ nếu không tiếp tục dùng HTML làm client.
- Payload chỉ có score, wave, hp, timestamp, client; chưa có session ID, inference, complexity, damage hoặc outcome rõ ràng.
- HTTP thành công chỉ chứng minh server phản hồi. Cần đọc lại record và xác nhận database Cloud vẫn lưu sau khi backend khởi động lại.

## Kết luận thiết kế

Tái sử dụng luồng menu, phong cách màu, bộ sáu rune, thao tác ghép nét và nguyên tắc vẽ hình nào bắn hình đó. Viết lại gameplay theo dữ liệu cấu trúc; thêm pipeline ML có đánh giá, backend lưu bền và AR Foundation. HTML gốc được giữ nguyên làm tài liệu tham khảo.
