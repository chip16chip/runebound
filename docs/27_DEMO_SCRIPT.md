# Kịch bản demo Runebound (tối 12/12/2026, khoảng 12 phút)

Viết theo đúng phiếu chấm "Assessment Rubric New Technology and Application Development in IT": 5 tiêu chí × 20 điểm, cộng phần **supporting work** (thiếu thì trừ 20). Mỗi phần dưới đây ghi rõ nó lấy điểm ở tiêu chí nào, và câu nào chạm đúng chữ trong cột **Excellent 18–20**.

| Tiêu chí | Cột Excellent yêu cầu | Chứng minh ở phần |
|---|---|---|
| Unity 2D và 3D | 2D và 3D hoàn chỉnh, ổn định, tích hợp trong app | 2 |
| AR và deep learning | AR chạy ổn trên máy thật; model tích hợp, cho kết quả có ý nghĩa | 3, 4 |
| Mobile deployment | Cài và test trên điện thoại; điều khiển, bố cục, hiệu năng hợp máy | 3 (nói xen) |
| IO cloud integration | Trao đổi dữ liệu ổn định; có dashboard; credentials xử lý đúng | 5, 6 |
| Docker | Container cho service hỗ trợ; build và chạy được, có hướng dẫn rõ | 7 |
| Supporting work | Planning, testing, evidence of integration, documentation, demo | 8 |

## Chuẩn bị

### Trước khi đi (ở nhà)

- [ ] Điện thoại POCO X4 GT sạc đầy, đã cài bản mới nhất `builds/Android/Runebound-Latest.apk` (build 12/12, có âm thanh).
- [ ] PC demo có thư mục `builds/Windows/Runebound-Latest/` (chép qua USB nếu PC trong phòng không phải máy của bạn). Mang thêm cáp USB-C.
- [ ] Điện thoại: bật **Không làm phiền**. Đang đấu online mà app bị đẩy xuống nền là **bị xử thua**.
- [ ] Điện thoại: kiểm tra còn dữ liệu 4G.
- [ ] Mang theo laptop có repo nếu PC trong phòng không cho cài/chạy exe.

### Mở sẵn trên PC (theo thứ tự tab, để chuyển nhanh)

1. **Trình duyệt tab 1:** https://runebound-server.onrender.com/status (đánh thức server, xem bên dưới).
2. **Trình duyệt tab 2:** TiDB Cloud → SQL Editor, gõ sẵn (chưa chạy):
   ```sql
   SELECT room, mode, winner, score, gate_hp, duration_s, created_at
   FROM runebound.matches ORDER BY created_at DESC LIMIT 10;
   ```
3. **Trình duyệt tab 3:** https://github.com/chip16chip/runebound (README, lịch sử commit). Đăng xuất hoặc dùng tab ẩn danh nếu không muốn lộ tài khoản.
4. **VS Code** mở thư mục repo, sẵn các tab: `backend/Dockerfile`, `docker-compose.yml`, `render.yaml`, `docs/checklist.md`.
5. **Ảnh** `ml/artifacts/train-20261206T032500091561Z/confusion_matrix.png`.
6. **Ảnh dự phòng:** `evidence/local/cloud/day4-status-2players.png`, `evidence/local/cloud/day3-sqleditor.png`.
7. **Docker Desktop** đã chạy (chỉ cần nếu muốn demo Docker sống, xem phần 7).

### 15 phút trước giờ demo

1. **Đánh thức server:** tải lại tab `/status`. Gói Free ngủ sau 15 phút, lần đầu mất khoảng 1 phút. Thấy "0 người chơi đang online" là xong. Nếu tới lượt mình còn lâu, cứ 10 phút tải lại một lần.
2. Điện thoại: **tắt Wi-Fi, bật 4G**, đóng app khác.
3. Mở game trên cả hai máy, vào menu **Online 2 người** thử tạo phòng rồi thoát, để chắc cả hai tới được server.
4. Bật âm lượng điện thoại vừa phải (nhạc và tiếng cổ vũ giúp demo sinh động). Trên PC, nếu phòng ồn hoặc loa to quá thì tắt bằng nút **Nhạc** trong menu.

## Kịch bản

"Nói" là gợi ý, nói theo giọng của bạn. Thời gian ghi trong ngoặc.

### 1. Mở đầu (1 phút)

**Chiếu:** README trên GitHub (tab 3), kéo tới bảng tiêu chí và sơ đồ kiến trúc.

**Nói:** "Em xin giới thiệu Runebound, game thủ thành chơi được trên Android và Windows. Người chơi vẽ hình lên màn hình để bắn phép; một mạng CNN chạy ngay trong game nhận ra hình vẽ và cộng sức mạnh. Trên điện thoại, sân đấu được đặt lên mặt bàn bằng AR. Hai người chơi online qua server Docker chạy trên cloud, kết quả trận lưu ở database cloud."

```
Điện thoại Android (AR + CNN)  ─┐
                                ├─ wss:// ─▶  Server game (FastAPI, Docker)  ─ TLS ─▶  TiDB Cloud
PC Windows (3D + CNN)          ─┘             trên Render                              (bảng matches)

PyTorch train CNN (Quick, Draw!) ─▶ runes.onnx ─▶ chạy trong Unity trên cả hai máy
```

**Nói:** "Em sẽ demo lần lượt theo 5 tiêu chí của thầy: Unity 2D/3D, AR và deep learning, mobile, cloud, Docker; cuối cùng là tài liệu và kiểm thử."

### 2. Unity 2D và 3D (1,5 phút) → tiêu chí 1

**Làm (trên PC):** mở `Runebound.exe` → menu chính. Bấm mở **Sách phép thuật** cho thầy thấy hình mẫu từng rune. Chọn **Offline (bot)**, vai **Người chống quái** → vào trận. Vẽ vài phép bắn quái.

**Chỉ vào màn hình và nói:**
- "Phần **2D** là lớp giao diện Unity UI: menu, HUD máu cổng và điểm, thanh máu trên đầu quái, sách phép thuật có hình mẫu, và canvas vẽ nét có hiệu ứng phát sáng."
- "Phần **3D** là sân trường dựng bằng Unity URP: cổng sân khấu, bãi xe máy, cây cọ, lan can, khán giả cổ vũ. Mỗi loại quái có hình riêng lấy từ bảng dữ liệu; quái nhảy, co giãn, quay mặt theo hướng đi. Trúng đòn thì nháy sáng, bị đẩy lùi, hiện số sát thương bay lên. Boss có vương miện và vòng hào quang. Đạn phép có vệt sáng và hạt nổ."
- "Âm thanh: tiếng bắn, trúng, hạ quái, cổng bị đánh, thắng thua, nhạc menu và nhạc trận, bật tắt được trong menu."
- Câu chốt: "2D và 3D tích hợp trong cùng một scene và chạy ổn định ở cả bản Windows lẫn bản Android."

### 3. AR trên điện thoại + mobile (2 phút) → tiêu chí 2 (AR) và 3 (Mobile)

**Làm:** điện thoại → **Offline (bot)**, vai **Người chống quái** → vào trận. Quét mặt bàn đến khi thấy mặt phẳng, chạm để đặt sân. Cầm máy đi một vòng quanh sân, rồi vẽ 1–2 phép.

**Nói:**
- "Đây là bản APK cài trên điện thoại thật POCO X4 GT, Android 13, ARM64."
- "AR dùng AR Foundation và ARCore: dò mặt phẳng, bắn tia từ điểm chạm xuống mặt phẳng, gắn anchor. Em đi quanh mà sân vẫn đứng yên trên bàn."
- "Máy không hỗ trợ ARCore hoặc không cấp quyền camera thì game tự chuyển sang sân 3D, không bị crash."
- Mobile: "Giao diện đã chỉnh cho màn hình dọc lẫn ngang, nút đủ to cho ngón tay. Nét vẽ có chống vuốt nhầm, chỉ nhận nét vẽ trong vùng canvas. Âm thanh xin luồng 48 kHz để Android cho dùng đường âm thanh nhanh, đỡ trễ."

### 4. Deep learning nhận diện rune (2 phút) → tiêu chí 2 (model)

**Làm (trên điện thoại hoặc PC, chỗ nào dễ cho thầy nhìn):** vẽ lần lượt vòng tròn, ngôi sao, vương miện, rồng. Chỉ vào ô **ảnh AI 28×28** ở góc và dòng kết quả. Rồi vẽ một hình nguệch ngoạc.

**Nói:**
- "Nét vẽ được thu về ảnh 28×28 giống dữ liệu train, đưa vào CNN. Model chạy ngay trong Unity bằng ONNX (Unity Inference Engine), không cần mạng."
- "Xác suất từ 70% trở lên thì được công nhận và cộng thưởng theo độ khó: rồng khó nhất nên mạnh nhất. Dưới 70% vẫn bắn, chỉ không có thưởng."
- Khi vẽ nguệch ngoạc: "Hình tự do vẫn gây sát thương theo độ phức tạp nét; model không nhận nó là rune."

**Chiếu:** ảnh confusion matrix.

**Nói:** "CNN hai lớp tích chập, train bằng PyTorch trên 30.000 ảnh thật của Google Quick, Draw!: 6 lớp × 5.000 ảnh, chia 80/10/10, seed 42. Độ chính xác trên 3.000 ảnh test là **92,57%**. Bản ONNX đưa vào game được so với PyTorch trên 30 mẫu, sai lệch lớn nhất 1,9×10⁻⁶, tức là model trong game cho đúng kết quả như lúc train."

### 5. Multiplayer qua cloud (3 phút) → tiêu chí 4, phần quan trọng nhất

**Làm:**
1. PC: **Online 2 người** → chọn **Người thả quái** → **Tạo phòng (vai đang chọn)**. Đọc to mã 5 ký tự.
2. Điện thoại (vẫn 4G): **Online 2 người** → nhập mã → **Vào bằng mã**. Điện thoại tự nhận vai Người chống quái và đặt sân AR.
3. Chuyển sang tab `/status`, tải lại: **2 người chơi đang online, 1 trận đang đấu.**
4. Chơi khoảng 1 phút: PC thả quái, điện thoại vẽ phép chặn. Cho thầy nhìn cả hai màn hình cùng lúc.

**Nói:**
- "Điện thoại đang dùng 4G, PC dùng mạng của phòng. Hai máy không chung mạng, chỉ gặp nhau qua server trên cloud bằng WebSocket bảo mật wss."
- "Trang `/status` là **dashboard** của server thật trên Render: số người online, số trận đang đấu. Mã phòng bị che một phần để người lạ không vào được."
- "Bên chống quái tính sát thương và gửi trạng thái sân 10 lần mỗi giây; bên thả quái hiển thị. Server kiểm tra năng lượng, vai, vị trí thả và tần suất tin nhắn để chống gian lận."

**Tùy thời gian:** PC bấm Menu → **Rời trận**. Điện thoại báo đối thủ rời và được xử thắng. "Rời giữa chừng bị xử thua, trận vẫn được lưu."

### 6. Dữ liệu lên cloud (1,5 phút) → tiêu chí 4 (data exchange, credentials)

**Làm:**
1. Trong game: menu → **Trận gần đây**: trận vừa đấu nằm dòng đầu.
2. Tab TiDB SQL Editor → chạy câu lệnh đã gõ sẵn: thấy cùng trận đó (mã phòng, bên thắng, điểm, máu cổng, thời gian).

**Nói:**
- "Hết trận, game gửi kết quả một lần kèm UUID. Mất mạng thì kết quả nằm trong hàng đợi trên máy và gửi lại sau; gửi lại cùng UUID thì server không tạo bản ghi trùng."
- "Database là TiDB Cloud, tương thích MySQL, kết nối bắt buộc TLS."
- **Credentials:** "Mật khẩu database không nằm trong code, image hay Git. Trên Render em nhập vào biến môi trường của dashboard; ở máy local là file `.env.*.local` đã bị Git bỏ qua."

### 7. Docker (1 phút) → tiêu chí 5

**Chiếu (VS Code):** `backend/Dockerfile` → `docker-compose.yml` → `render.yaml` → phần "Chạy server bằng Docker" trong README.

**Nói:** "Server game là service hỗ trợ, đóng gói bằng Docker. Có hai cách chạy: `docker-compose.yml` dựng backend cùng MySQL 8.4 bắt buộc TLS để test ở máy, và `docker-compose.cloud.yml` chạy backend local nối TiDB Cloud. Render build đúng Dockerfile này từ GitHub để chạy server cloud mà em vừa demo. Compose có healthcheck gọi `/health`. README ghi đủ lệnh để người khác chạy lại."

**Nếu còn thời gian và Docker Desktop đang chạy** (tùy chọn, mất khoảng 30 giây nếu image đã build sẵn), chạy trong terminal:

```powershell
docker compose -p runebound-cloud -f docker-compose.cloud.yml up -d
```

Rồi mở `http://127.0.0.1:8000/status`. Xong thì dừng bằng:

```powershell
docker compose -p runebound-cloud -f docker-compose.cloud.yml down
```

### 8. Supporting work và kết (1 phút) → tránh bị trừ 20 điểm

Phiếu chấm yêu cầu **planning, testing, evidence of integration, documentation, project demonstration**. Nói lướt nhưng nói đủ cả 5 từ khóa:

**Chiếu:** thư mục `docs/` trong VS Code, rồi `docs/checklist.md`, rồi lịch sử commit trên GitHub.

**Nói:**
- **Planning:** "Dự án có kế hoạch từ đầu: `06_ROADMAP`, kế hoạch từng ngày `09_DAY1_PLAN`, `23_DAY3_PLAN`, `25_DAY4_PLAN`, và quyết định kiến trúc trong `02_ARCHITECTURE`."
- **Testing:** "27 test backend bằng pytest đều đạt; 86/87 test EditMode của Unity đạt (test còn lại kiểm tra shader cũ, chỉ lỗi khi chạy không màn hình); 4 kịch bản đấu tự động giữa hai bản Windows qua server; script mô phỏng cân bằng game; kiểm tra APK trên điện thoại thật."
- **Evidence of integration:** "Checklist nghiệm thu ghi lại từng bằng chứng: log build, kết quả test, ảnh dashboard và SQL Editor, log chạy trên điện thoại."
- **Documentation:** "README hướng dẫn cài, chạy Docker, API và train lại model; báo cáo nghiệm thu từng ngày trong `docs/`."
- **Git:** "Code quản lý trên GitHub theo từng nhánh mỗi ngày, đã gộp vào `main`."

**Kết:** "Em xin hết phần demo, mời thầy đặt câu hỏi."

## Nếu có sự cố

| Sự cố | Cách xử lý |
|---|---|
| Server không thức sau 2 phút | Chiếu ảnh `day4-status-2players.png` và `day3-sqleditor.png`. Dự phòng: `docker compose -p runebound-cloud -f docker-compose.cloud.yml up -d` trên PC, cắm USB điện thoại, chạy `adb reverse tcp:8000 tcp:8000`, gõ `ws://127.0.0.1:8000/` vào ô Server trên cả hai máy. Vẫn chứng minh được Docker và TiDB, chỉ không chứng minh được "khác mạng" |
| 4G yếu | Bật Wi-Fi điện thoại. Vẫn đi qua server cloud |
| AR không tìm được mặt phẳng | Đặt máy hướng xuống mặt bàn có hoa văn hoặc tờ phiếu chấm, bật thêm đèn. Không được thì nói về fallback và chơi trên sân 3D |
| App bị xử thua vì thông báo | Mở lại game, tạo phòng mới, giải thích luật rời app = rời trận |
| AI nhận sai hình | Nói thẳng: 92,57% trên tập test, tia chớp là lớp yếu nhất. Vẽ lại to, rõ nét, một hình liền |
| PC phòng thi không chạy được exe | Dùng laptop mang theo; hoặc cho hai điện thoại đấu nhau nếu có máy thứ hai |

## Câu hỏi thầy có thể hỏi

- **Vì sao CNN mà không k-NN như bản mẫu?** CNN học được hình dạng nét, ít nhạy với vị trí và kích thước hơn so khớp điểm ảnh; test 92,57% trên 6 lớp.
- **Lớp nào nhận kém nhất?** Tia chớp: 436/500 ảnh test đúng (87,2%), hay nhầm thành rồng (32) và kiếm (20). Vòng tròn tốt nhất: 484/500 (96,8%).
- **Ngưỡng 70% có loại được hình lạ không?** Không hoàn toàn. Softmax luôn chia xác suất cho 6 lớp nên hình lạ vẫn có thể vượt 70%; ngưỡng chỉ giảm số lần cộng thưởng sai.
- **2D và 3D khác nhau ở đâu trong project?** 2D là Unity UI (Canvas, HUD, nét vẽ, sách phép thuật); 3D là sân, quái, đạn, khán giả trong thế giới 3D với camera, ánh sáng URP và hạt.
- **Vì sao server không tự tính trận?** Bên chống quái giữ trạng thái để khỏi đồng bộ vật lý qua mạng; server vẫn chặn gian lận phía bên thả quái.
- **Hai người cùng tạo một mã?** 32⁵ ≈ 33,5 triệu mã; trùng thì người vào sau chọn cùng vai sẽ nhận báo phòng đầy.
- **Server sập giữa trận?** Trận dừng, không tính kết quả vì không biết ai thắng.
- **Vì sao Render và TiDB?** Có gói miễn phí; Render chạy container Docker và có sẵn HTTPS/WSS; TiDB tương thích MySQL nên dùng lại code và test đã chạy với MySQL local.
- **Credentials quản lý thế nào?** Biến môi trường trên dashboard Render (`sync: false` trong `render.yaml`), file `.env.*.local` bị Git bỏ qua, image không chứa mật khẩu, kết nối DB bắt buộc TLS.
- **Giới hạn hiện tại?** Render Free ngủ khi không dùng; điện thoại báo thiếu RAM khi chạy AR lâu (app không bị đóng); bản build là development, chưa ký release.

## Ghi chú sau buổi demo

(Ghi chỗ vấp, câu thầy hỏi, để sửa lần sau.)
