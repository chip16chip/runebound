> **Ghi chú phạm vi mới (06/12/2026):** Tài liệu M0 được giữ làm lịch sử. Nội dung về k-NN, không có multiplayer, bộ HTML cũ và kế hoạch ba tuần đã được thay thế bởi prompt mới: multiplayer, CNN Quick, Draw! chạy trong Unity, tiến độ 11 ngày (02–12/12/2026, chia 4 giai đoạn). Chuẩn đối chiếu là `reference/`; xem [khảo sát mới](08_PROJECT_SURVEY.md).

# Kiến trúc đề xuất — phạm vi ba tuần

Đây là thiết kế M0, **chưa phải chức năng đã triển khai**. Một client Unity, một dịch vụ FastAPI và một MySQL; không thêm microservice, multiplayer hoặc hệ tài khoản người chơi. Dùng Unity 6000.6.3f1 và MySQL Server hiện có theo lựa chọn người dùng.

## Luồng tổng thể

```mermaid
flowchart LR
    I[Chuột hoặc cảm ứng] --> S[Stroke gốc, tách từng nét]
    S --> P[Projectile LineRenderer trong Unity]
    S --> N[Chuẩn hóa và đặc trưng]
    N --> A[FastAPI: k-NN inference]
    A --> Q[Độ giống hình học + complexity + damage]
    Q --> P
    P --> G[Va chạm / combat / 10 màn]
    G --> E[Session và events qua HTTPS]
    E --> B[FastAPI]
    B --> D[(MySQL Cloud)]
    D --> R[Đọc lại session / leaderboard]
    C[ArenaRoot] --> W[Camera 3D Windows / Android fallback]
    C --> AR[Plane raycast và anchor trên Android AR]
```

Unity giữ hình gốc cho hiển thị; biểu diễn chuẩn hóa phục vụ phân tích riêng. Camera/placement thay đổi giữa 3D và AR, nhưng cùng combat và hệ tọa độ arena.

## Các module Unity dự kiến

| Module | Trách nhiệm |
|---|---|
| App/GameFlow | MainMenu, Tutorial, Spellbook, Playing, Paused, Victory, GameOver; mở sách trong trận thì pause nhất quán |
| Drawing | Bắt input trong vùng vẽ, phân biệt nét, Clear/Cancel/Cast; giới hạn thời gian, nét và số điểm |
| SpellAnalysis | Chuẩn hóa theo aspect ratio, resample từng nét; geometry quality và complexity tách classifier |
| Projectile | Giữ từng stroke trong local space; scale cả hình đồng nhất; collider gọn, swept hit nếu cần |
| Combat | HP cổng, target, damage, cooldown, pool quái và projectile |
| Waves | Đọc đúng 10 cấu hình; đếm spawn/alive/defeated/escaped; boss được đặt trong màn 10 |
| Presentation | HUD, mẫu phép, animation, hiệu ứng vừa đủ cho mobile |
| Networking | API base URL, timeout, trạng thái đồng bộ, retry có idempotency, hàng đợi local có giới hạn |
| ARPlacement | Kiểm tra AR availability, quyền camera, plane detection, raycast, anchor, tracking, fallback 3D |

Dữ liệu ScriptableObject dự kiến: `SpellDefinition`, `EnemyDefinition`, `WaveDefinition`, `DamageSettings`, `ApiSettings`. Cấu hình không chứa password/API secret. Prefab arena đặt dưới `ArenaRoot`; movement dùng local space để hoạt động đúng khi đặt/scale trong AR.

### Quy tắc input và projectile

- Windows: giữ chuột trái để vẽ, thả để bắn ở chế độ một nét. Android: một ngón trong vùng vẽ; loại touch bắt đầu trên UI hoặc thao tác đặt arena.
- Ghép nét: mỗi lần thả kết thúc stroke, nút Bắn mới cast toàn bộ; chạm hủy không vô tình cast.
- Mỗi stroke có danh sách điểm riêng; không vẽ đường nối giữa các stroke. Giữ bản gốc để tái dựng; chỉ giảm mẫu bản hiển thị nếu vẫn bảo toàn hình nhận biết được.
- Projectile nhận target khi cast nhưng xử lý mất target; damage chỉ xảy ra một lần khi hit được xác nhận. Không thay hình hiển thị bằng đạn chung.
- Pause đóng băng spawn, movement, projectile, cooldown và thời gian vẽ; resume không cộng thời gian đã pause.

## ML MVP

Ưu tiên scikit-learn **k-NN**, không dùng CNN trước khi có kết quả baseline. API nhận vector nét, chuẩn hóa bằng cùng pipeline lúc train và inference.

### Nguồn dữ liệu và split

Sáu lớp theo prototype. Nguồn chính dự kiến là nét vẽ tự thu thập cho đồ án, ghi người đóng góp bằng mã giả danh, ngày, lớp, thiết bị và sự đồng ý sử dụng. Template tổng hợp có thể bổ sung cho train, phải ghi rõ nguồn từ HTML người dùng cung cấp; chưa xác minh quyền phân phối template ra công khai.

Mục tiêu khả thi: khoảng 60 hình gốc/lớp từ ít nhất 4 người, nhiều lần vẽ; bổ sung khoảng 100 hình ngoài lớp như vòng tròn, chữ, nét rối. Đây là **kế hoạch**, dataset hiện chưa tồn tại. Giữ một hoặc nhiều người riêng cho test khi có thể; nhóm theo người/bản vẽ gốc trước augmentation. Không đưa biến thể của cùng hình vào cả train và test. Nếu chỉ có một người, tách theo phiên vẽ và công bố giới hạn đánh giá.

Đặc trưng baseline: ảnh nét 32×32 hoặc HOG, cộng đặc trưng hình học đã scale; lựa chọn bằng validation. Tune k, metric và ngưỡng unknown trên validation. Test chỉ mở khi đã chốt; báo Accuracy, Macro-F1, confusion matrix, reject rate và tỷ lệ chấp nhận sai OOD. Kiểm tra riêng nét người dùng thực tế, nhiều nét, vẽ đảo chiều, kích thước khác, lặp nét và mất mạng.

ML trả label hoặc `unknown`, khoảng cách và tỷ lệ phiếu để chẩn đoán. Phiếu/khoảng cách không phải xác suất đã hiệu chuẩn và không được dùng trực tiếp làm độ giống mẫu. Chất lượng hình dùng khoảng cách hình học đối xứng giữa ảnh nét chuẩn hóa với template (ví dụ Chamfer), đánh giá riêng trên validation.

CNN nhỏ chỉ cân nhắc nếu k-NN không đạt mục tiêu đã thỏa thuận ở M3 và còn thời gian; không giả định mô hình nhận diện mọi vật thể.

### Sát thương và chống khai thác

```text
Damage = clamp(BaseDamage × ComplexityMultiplier × QualityMultiplier,
               MinDamage, MaxDamage)
```

Giá trị khởi điểm để thử ở M2, chưa được cân bằng: BaseDamage tự do 14; base theo mẫu được cấu hình trong SpellDefinition; ComplexityMultiplier 1–1.8; QualityMultiplier 0.6–1.25; MaxDamage 60; FreeformMaxDamage 24. Không cộng thưởng do tăng số điểm thuần túy.

Resample theo độ dài, bỏ jitter/điểm trùng, tính góc sau làm mượt, giới hạn độ dài so với bounding box, đo nét đi lại bằng occupancy. Ví dụ ngân sách ban đầu: tối đa 8 stroke, 512 điểm/nét, 2048 điểm tổng, thời gian vẽ tối đa 6 giây, cooldown 0,6 giây; chỉnh trong Inspector. Nét quá ngắn/không hữu hạn bị từ chối, nét ngoài danh mục hợp lệ vẫn cast với damage cơ bản có trần. Đo damage/giây gồm thời gian vẽ và so sánh mẫu đơn giản/phức tạp, không thưởng vô hạn cho nét rối.

Khi API timeout/chưa sẵn sàng: báo rõ chưa nhận diện, dùng freeform có trần; không hiện label giả. Warm-up `/health` trước trận để giảm ảnh hưởng cold start của Cloud Free.

## Backend và dữ liệu

FastAPI + Pydantic + SQLAlchemy + Alembic + **MySQL**, driver **PyMySQL[rsa]**. Local tận dụng MySQL Community Server 8.0.43 đang chạy trên Windows, không cài database mới trong Docker. Python 3.13, dependency môi trường phát triển khóa trong `requirements/setup.lock.txt`; bộ dependency production sẽ tách khi triển khai backend. Model artifact huấn luyện offline, đóng vào Docker image; không train lúc container khởi động.

SQLAlchemy dùng dialect `mysql+pymysql`, charset `utf8mb4`, URL tạo bằng `URL.create` để xử lý ký tự đặc biệt trong mật khẩu. UUID lưu bằng CHAR(36) cho MVP; thời gian UTC lưu rõ quy ước với DATETIME(6), không dùng kiểu riêng của PostgreSQL. Tài khoản ứng dụng chỉ được cấp quyền trên schema `runebound_dev`; mật khẩu quản trị không được lưu trong source. [SQLAlchemy MySQL](https://docs.sqlalchemy.org/en/20/dialects/mysql.html).

| Endpoint dự kiến | Ý nghĩa |
|---|---|
| GET /health | Liveness, trạng thái model/DB không lộ bí mật |
| POST /api/inference | Nhận strokes; trả nhận diện, unknown, geometry quality, complexity và phiên bản model |
| POST /api/sessions | Tạo UUID session và token ngẫu nhiên chỉ có quyền ghi session đó |
| POST /api/sessions/{id}/events | Lưu cast/wave; event UUID duy nhất để retry không ghi trùng |
| POST /api/sessions/{id}/complete | Chốt kết quả idempotent: victory/game_over/abandoned |
| GET /api/sessions/{id} | Đọc lại session/events bằng token để kiểm chứng lưu bền |
| GET /api/leaderboard | Điểm session đã hoàn tất; không chứa dữ liệu cá nhân |

`GET session` được thêm để đáp ứng tiêu chí đọc lại dữ liệu; `/api/runs` của HTML không dùng làm hợp đồng Unity.

Hai bảng chính: `sessions(id, started_at, completed_at, platform, mode, max_wave, score, outcome, token_hash)` và `events(id, session_id, occurred_at, event_type, wave, recognized_label, unknown, complexity, quality, damage, model_version)`. Thời gian server UTC, UI chuyển múi giờ khi cần. Không lưu hình hoặc tọa độ gốc trên Cloud mặc định; dataset do người dùng chủ động thu riêng.

Giới hạn kích thước payload, rate limit cơ bản, validate số hữu hạn và damage; leaderboard của đồ án chưa phải hệ chống gian lận thi đấu. Unity không giữ DB credentials hoặc master API key. Token phiên không phải tài khoản người dùng. CORS chỉ cần cấu hình nếu vẫn dùng client web để test; không coi CORS là bảo mật cho native app.

## Docker/Cloud dự kiến

Local M4: Compose chạy **backend**, kết nối MySQL đang có trên Windows qua `host.docker.internal:3306`; credential lấy từ biến môi trường. Không tạo container PostgreSQL/MySQL thứ hai mặc định. Cần kiểm chứng kết nối từ container và cấp quyền host phù hợp cho tài khoản ứng dụng ở M4; tài khoản local-only của công cụ M0 không tự được mở quyền truy cập từ mạng. Có Dockerfile, `.dockerignore`, `.env.example` không chứa secret và hướng dẫn `docker compose up --build`. Database không bắt buộc phải nằm trong Compose để đáp ứng yêu cầu backend Docker.

Cloud đề xuất mới: Render Docker Web Service Free + **Aiven for MySQL Free**, Unity gọi HTTPS; xem so sánh và runbook. Chưa tạo dịch vụ hoặc phát sinh thanh toán. Cần kiểm tra lại phiên bản MySQL, quota, TLS và kết nối từ Render khi làm M4. Việc tạo Dockerfile/backend thuộc M3/M4, smoke test Docker của M0 chỉ kiểm tra engine/Compose.

## AR và build

AR Foundation + ARCore cùng dòng 6.3.x. POCO X4 GT có trong danh sách hỗ trợ Google; vẫn phải kiểm tra ROM, Google Play Services for AR, camera permission và tracking trên thiết bị.

Android app là AR Optional: kiểm tra availability/install, nhận mặt phẳng ngang, tap raycast đặt arena, neo tại pose; sau đó chạm vẽ trên overlay UI. Không cho gameplay bắt đầu khi arena chưa đặt; mất tracking thì pause và cho chọn fallback. Thiết bị không hỗ trợ hoặc người dùng từ chối camera chuyển sang 3D. Windows luôn dùng arena 3D.

M5 chỉ nghiệm thu AR khi video/kiểm tra trên thiết bị cho thấy plane detection và arena giữ vị trí khi di chuyển camera. XR Simulation/camera overlay không đủ bằng chứng. Windows exe và Android APK phải chạy thật, không chỉ báo build thành công.

## Asset và phạm vi

Tối đa 10 loại quái, MVP ưu tiên 3–4 prefab gốc miễn phí có thể tái sử dụng màu/scale/animation và một boss. Ghi URL nguồn, tác giả, giấy phép, điều kiện attribution và ngày tải trong bảng asset license ở milestone dùng asset. Không đưa asset chưa rõ giấy phép vào repo public. Chưa tải hay chấp thuận asset nào trong M0.
