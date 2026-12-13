# Khảo sát theo prompt mới — 06/12/2026

Đã được người dùng duyệt triển khai Ngày 1–3. Prompt mới được ưu tiên khi khác M0; `reference/` là chuẩn luật chơi và giao thức, chỉ đọc. `unity/runebound_demo_with_menu.html` là bản cũ, giữ nguyên và không dùng đối chiếu.

## Hiện trạng và phần giữ lại

- Unity 6000.6.3f1, URP 17.6.0, Input System 1.20.0, uGUI 2.6.0; ban đầu chỉ có scene và script hướng dẫn của template URP.
- Giữ cấu trúc backend, ml, requirements, docs, tools, evidence hiện có. Backend và ML ban đầu chỉ có mô tả, chưa có phần triển khai game.
- Sáu file reference đã đọc đủ; lần đối chiếu chỉ đọc xác nhận SHA-256 không đổi. Không thực thi server mẫu vì module đó tạo thư mục data khi import.
- Giữ menu, hai vai, offline/multiplayer, Dễ/Khó, 10 tier, các công thức wave/energy và hình đạn tách từng nét từ bản chuẩn.
- Chiều cao tham chiếu đã duyệt: 720 px. Tốc độ trong Unity = tốc độ px/s / 720 × chiều cao sân Unity, sau khi áp dụng hệ số wave/độ khó.

## Hợp đồng mạng phải giữ

- `/ws/{room}?role=def|att`; mỗi phòng có một def và một att.
- Server: `ready`, `full`, `left`. Att: `spawn{type,x,y}`. Def: `state{hp,score,left,m}`, `shot{shape,color,x,y}`, `end{win}`.
- `m` gồm `[id,type,x,y,hp,maxHp,speed]`; x/y chuẩn hóa, gốc trên trái; speed theo chiều cao sân/giây. Def gửi state 10 Hz.
- `shot.x/y` là vị trí đích; `end.win` nghĩa là bên chống thắng. Att hiển thị state/shot, không tự quyết định sát thương.
- Tier được thả: 0,2,3,6,9; y không vượt 0.45. Server cần kiểm tra năng lượng, vai, kiểu/phạm vi, kích thước/tần suất và giới hạn phòng.
- Hàm complexity lấy từ reference. Bản chuẩn đã sửa điều kiện qua màn: sinh đủ và không còn quái; không yêu cầu tất cả quái phải bị tiêu diệt.

## Phần thay theo prompt mới

- Thay k-NN mẫu bằng CNN PyTorch trên Quick, Draw!; thứ tự `circle, lightning, star, sword, crown, dragon`, level `2,1,3,3,4,5`. Circle thay Trái tim của mẫu.
- 5.000 ảnh/lớp, split 80/10/10, seed 42. ONNX trả logits; Unity softmax, ngưỡng >=0.7, bonus và damage đúng prompt. Tiền xử lý 28x28 phải được đối chiếu ảnh thực, giữ từng stroke riêng.
- Server mẫu chỉ relay và ghi JSONL local, CORS mở toàn bộ. Backend mới cần validation, rate limit, MySQL/TLS và lưu một lần theo ID trận; GET trả 20 trận mới nhất. Không coi JSONL là cloud.
- AR phải có plane detection, raycast, anchor và fallback; camera overlay mẫu không đạt tiêu chí AR.
- Giữ tài liệu M0 để tham khảo lịch sử, thêm ghi chú phần đã được thay thế. Tiến độ hiện tại là 11 ngày (02–12/12/2026, chia 4 giai đoạn), có multiplayer và inference trong Unity.

## Rủi ro và kiểm chứng

- Ưu tiên APK AR sớm và train chạy đồng thời. Toolchain đã kiểm tra lại ngoài sandbox; xem `10_DAY1_ENVIRONMENT.md`.
- POCO X4 GT chưa thể kết nối theo xác nhận cuối của người dùng; AR/ONNX thật và multiplayer điện thoại chưa được nghiệm thu.
- Server MCP local có thể truy cập trực tiếp ở 127.0.0.1:8080, đã xác nhận đúng root runebound/unity. Không thay cấu hình MCP toàn máy.
- Tài liệu phụ `references/resources-reference.md` của skill bị thiếu; đã được người dùng cho phép dùng schema trực tiếp. A.8 mới cho phép tự sửa lỗi vô hại/compile trong phạm vi; cùng lỗi sửa ba lần chưa được thì dừng hỏi.
- Không tạo cloud, mở tunnel hay firewall. HTTP/WS trên điện thoại chỉ bật ở build development; bản release giữ HTTPS/WSS.

Các kết quả runtime và artifact chỉ được đánh dấu đạt sau kiểm tra thực tế trong `checklist.md`.
