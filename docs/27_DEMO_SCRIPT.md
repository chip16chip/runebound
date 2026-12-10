# Kịch bản demo Runebound (khoảng 10 phút)

Bản nháp ngày 11/12/2026, viết để bạn đọc và tập thử sáng 12/12. Đồ họa game sẽ còn đổi, nên tên nút hay màu sắc trên màn hình có thể khác một chút; thứ tự demo giữ nguyên. Sau buổi tập, ghi chỗ vấp vào cuối file để mình sửa.

## Chuẩn bị

### Tối hôm trước

- [ ] Điện thoại POCO X4 GT sạc đầy, đã cài `builds/Android/Runebound-Latest.apk`.
- [ ] PC có `builds/Windows/Runebound-Latest/Runebound.exe`.
- [ ] Tắt thông báo trên điện thoại (bật Không làm phiền). Thông báo che màn hình làm app bị đưa xuống nền, và theo luật thì đang đấu mà rời app là **bị xử thua** (trận `AF2G5` hôm 11/12 bị đúng lỗi này).
- [ ] Mở sẵn các file để chiếu:
  - Ảnh confusion matrix `ml/artifacts/train-20261206T032500091561Z/confusion_matrix.png`
  - Ảnh `/status` 2 người `evidence/local/cloud/day4-status-2players.png` (dự phòng)
  - Ảnh SQL Editor `evidence/local/cloud/day3-sqleditor.png` (dự phòng)

### 15 phút trước giờ demo

1. **Đánh thức server.** Mở https://runebound-server.onrender.com/status trên trình duyệt PC. Gói Free ngủ sau 15 phút không dùng; lần đầu có thể mất khoảng 1 phút. Trang hiện "0 người chơi đang online" là đã sẵn sàng. Để tab này mở suốt buổi demo.
2. Mở TiDB Cloud → SQL Editor, gõ sẵn câu lệnh (chưa chạy):
   ```sql
   SELECT room, mode, winner, score, gate_hp, duration_s, created_at
   FROM runebound.matches ORDER BY created_at DESC LIMIT 10;
   ```
3. Điện thoại: **tắt Wi-Fi**, bật dữ liệu di động (4G). Đóng các app khác để đỡ thiếu RAM.
4. Mở game trên cả hai máy, vào thử menu Online để chắc cả hai kết nối được server.
5. Đóng tab trình duyệt có dashboard Render và GitHub, để không lộ thông tin tài khoản khi chiếu màn hình.

## Kịch bản

Cột "Nói" là gợi ý, bạn đổi theo cách nói của mình.

### 1. Giới thiệu (1 phút)

**Nói:** "Runebound là game thủ thành. Người chơi vẽ hình lên màn hình để bắn phép, AI nhận ra hình vẽ và cộng sức mạnh. Game có hai vai: người chống quái vẽ phép giữ cổng, người thả quái tiêu năng lượng để thả quái. Hai người chơi online với nhau, ở hai mạng khác nhau."

**Chiếu:** sơ đồ kiến trúc (vẽ lên bảng hoặc slide):

```
Điện thoại Android (AR + CNN)  ─┐
                                ├─ wss:// ─▶  Server game (FastAPI, Docker)  ─ TLS ─▶  TiDB Cloud
PC Windows (3D + CNN)          ─┘             trên Render (cloud)                       (lưu kết quả trận)

PyTorch train CNN (Quick, Draw!) ─▶ runes.onnx ─▶ chạy trong Unity trên cả hai máy
```

**Nói:** "Bốn tiêu chí: AR trên điện thoại, model deep learning chạy ngay trong game, server multiplayer đóng gói Docker, và server cùng database đều ở trên cloud."

### 2. AR trên điện thoại (1,5 phút)

**Làm:** điện thoại → chế độ Offline, vai Người chống quái → Vào trận. Quét mặt bàn cho tới khi thấy mặt phẳng, chạm để đặt sân. Cầm điện thoại đi vòng quanh sân.

**Nói:** "Game dùng AR Foundation và ARCore: tìm mặt phẳng, bắn tia từ điểm chạm xuống mặt phẳng, rồi gắn anchor. Sân đứng yên tại chỗ khi em di chuyển điện thoại. Máy không hỗ trợ AR hoặc không cho quyền camera thì game tự chuyển sang sân 3D."

### 3. Vẽ rune và AI (2 phút)

**Làm:** vẽ lần lượt vài hình: vòng tròn, ngôi sao, vương miện, rồng. Chỉ vào ô "Ảnh AI 28×28" ở góc và dòng kết quả nhận diện. Sau đó vẽ một hình nguệch ngoạc.

**Nói:**
- "Mỗi nét vẽ được giữ riêng, thu về ảnh 28×28 giống dữ liệu train, rồi đưa vào mạng CNN. Model chạy ngay trong Unity bằng ONNX, không cần mạng."
- "Xác suất từ 70% trở lên thì hình được công nhận và cộng thưởng theo độ khó của rune: rồng khó nhất nên mạnh nhất. Dưới 70% thì vẫn bắn được, chỉ không có thưởng."
- Khi vẽ hình nguệch ngoạc: "Hình tự do vẫn gây sát thương theo độ phức tạp của nét."

**Chiếu:** ảnh confusion matrix.

**Nói:** "Mạng CNN hai lớp tích chập, train bằng PyTorch trên 30.000 ảnh thật của Google Quick, Draw!: 6 lớp, mỗi lớp 5.000 ảnh, chia 80/10/10, seed 42. Độ chính xác trên tập test 3.000 ảnh là 92,57%. Bản ONNX được so với PyTorch trên 30 mẫu, sai lệch lớn nhất 1,9×10⁻⁶."

### 4. Multiplayer qua cloud (3 phút): phần quan trọng nhất

**Làm:**
1. PC: Online 2 người → chọn **Người thả quái** → **Tạo phòng**. Đọc to mã 5 ký tự trên màn hình.
2. Điện thoại (vẫn đang 4G): Online 2 người → nhập mã → **Vào bằng mã**. Điện thoại tự nhận vai Người chống quái.
3. Chuyển sang tab `/status`: **2 người chơi đang online, 1 trận đang đấu.**
4. Chơi khoảng 1 phút: PC thả quái, điện thoại vẽ phép chặn trên sân AR.

**Nói:**
- "Điện thoại đang dùng 4G, PC dùng mạng ở đây. Hai máy không chung Wi-Fi, chỉ gặp nhau qua server trên cloud."
- "Mã phòng 5 ký tự, bỏ các ký tự dễ nhầm như 0 với O, 1 với I. Nhập sai mã thì server báo không có phòng."
- "Trang này là server thật trên Render, đếm người chơi đang kết nối. Mã phòng bị che một phần để người lạ không vào được."
- "Bên chống quái là bên quyết định: tính sát thương và gửi trạng thái sân 10 lần mỗi giây. Bên thả quái chỉ hiển thị. Server kiểm tra năng lượng, vai và vị trí thả quái để chống gian lận."

**Tùy thời gian:** bấm Menu → Rời trận trên PC. Điện thoại báo đối thủ rời trận và được xử thắng. **Nói:** "Rời trận giữa chừng thì bị xử thua, bên còn lại được tính thắng và trận vẫn được lưu."

### 5. Lưu kết quả lên cloud (1,5 phút)

**Làm:**
1. Trong game: menu → **Trận gần đây**: trận vừa đấu nằm ở dòng đầu.
2. TiDB SQL Editor → chạy câu lệnh đã gõ sẵn: thấy cùng trận đó (mã phòng, bên thắng, điểm).

**Nói:** "Hết trận, game gửi kết quả lên server một lần, kèm mã UUID của trận. Mất mạng thì kết quả được giữ trên máy và gửi lại sau; gửi lại cùng UUID thì server không tạo bản ghi trùng. Database là TiDB Cloud, kết nối có TLS."

### 6. Docker và kết thúc (1 phút)

**Chiếu:** `backend/Dockerfile` và `render.yaml` (mở trong VS Code).

**Nói:** "Server đóng gói Docker. Render build chính Dockerfile này từ GitHub, mật khẩu database nhập trên dashboard chứ không nằm trong code hay image. Ở máy local, cùng image này chạy bằng docker compose để test tự động: 25 test backend đều đạt, 83 trên 84 test Unity đạt (test còn lại là kiểm tra shader cũ, chỉ lỗi khi chạy không có màn hình), và 4 kịch bản đấu tự động giữa hai bản Windows qua server cloud."

**Kết:** "Em xin hết phần demo." (Chờ câu hỏi.)

## Nếu có sự cố

| Sự cố | Cách xử lý |
|---|---|
| Server không thức sau 2 phút | Chiếu ảnh `day4-status-2players.png` và `day3-sqleditor.png`. Dự phòng như Ngày 3: chạy `docker compose -p runebound-cloud -f docker-compose.cloud.yml up -d` trên PC, cắm USB điện thoại và chạy `adb reverse tcp:8000 tcp:8000`, rồi gõ `ws://127.0.0.1:8000/` vào ô Server trên cả hai máy. Cách này không mở firewall nhưng không chứng minh được "khác mạng" |
| 4G yếu trong phòng | Bật Wi-Fi điện thoại. Vẫn đi qua server cloud, chỉ không còn chứng minh được "khác mạng" |
| AR không tìm được mặt phẳng | Đặt điện thoại lên mặt bàn có hoa văn, bật thêm đèn. Không được thì nói về fallback và chơi trên sân 3D |
| App bị đóng hoặc bị xử thua vì thông báo | Mở lại game, tạo phòng mới. Giải thích luật rời app = rời trận |
| AI nhận sai hình | Nói thẳng: model 92,57% trên tập test, Tia chớp là lớp yếu nhất (xem phần câu hỏi). Vẽ lại to, rõ nét |

## Câu hỏi thầy có thể hỏi

- **Vì sao dùng CNN mà không dùng k-NN như bản mẫu?** CNN học được hình dạng nét, ít nhạy với vị trí và kích thước hơn so với so khớp điểm ảnh; độ chính xác test 92,57% trên 6 lớp.
- **Lớp nào nhận kém nhất?** Tia chớp: 436/500 ảnh test đúng (87,2%), hay bị nhầm thành rồng (32 ảnh) và kiếm (20 ảnh). Vòng tròn tốt nhất: 484/500 (96,8%).
- **Ngưỡng 70% có loại được hình lạ không?** Không hoàn toàn. Softmax luôn chia xác suất cho 6 lớp, nên một hình lạ vẫn có thể vượt 70%. Ngưỡng chỉ giảm số lần cộng thưởng sai.
- **Vì sao server không tự tính trận?** Bên chống quái giữ trạng thái trận để không phải đồng bộ cả vật lý lẫn sát thương qua mạng. Server vẫn chặn gian lận ở phía bên thả quái (năng lượng, tier, vị trí thả, tần suất tin nhắn).
- **Hai người cùng tạo một mã thì sao?** Có 32⁵ ≈ 33,5 triệu mã. Nếu trùng, người vào sau chọn cùng vai sẽ nhận báo phòng đầy.
- **Server sập giữa trận thì sao?** Trận dừng và không tính kết quả, vì không biết bên nào thắng.
- **Vì sao dùng Render và TiDB?** Đều có gói miễn phí. Render chạy được container Docker và có sẵn HTTPS/WSS; TiDB tương thích MySQL nên dùng lại được code và test đang chạy với MySQL local.
- **Giới hạn hiện tại?** Gói Free của Render ngủ khi không dùng; điện thoại báo thiếu RAM khi chạy AR lâu (app không bị đóng); bản build vẫn là bản development, chưa ký release.

## Ghi chú sau buổi tập

(Bạn ghi ở đây: chỗ vấp, thời gian từng phần, câu nào muốn sửa.)
