> **Ghi chú phạm vi mới (06/12/2026):** Tài liệu M0 được giữ làm lịch sử. Nội dung về k-NN, không có multiplayer, bộ HTML cũ và kế hoạch ba tuần đã được thay thế bởi prompt mới: multiplayer, CNN Quick, Draw! chạy trong Unity, tiến độ 11 ngày (02–12/12/2026, chia 4 giai đoạn). Chuẩn đối chiếu là `reference/`; xem [khảo sát mới](08_PROJECT_SURVEY.md).

# M0 — Checklist, test case và báo cáo

**Trạng thái: Docker, thư viện Python và MySQL đã kiểm tra; giữ Unity 6.6, Play/Stop được người dùng xác nhận. Chờ điện thoại và Cloud. Chưa chuyển M1.**

## Công việc đã làm

- [x] Đọc toàn bộ HTML và phân tích cơ chế tái sử dụng, lỗi và giới hạn.
- [x] Kiểm tra máy bằng command/version, module Unity, registry và CIM chỉ đọc.
- [x] Đối chiếu POCO X4 GT trong danh sách ARCore chính thức.
- [x] Tạo repository Git local, gitignore/gitattributes và cấu trúc tài liệu/backend/ML/tools.
- [x] Tạo venv Python 3.13.7, kiểm tra pip và isolation.
- [x] Viết kiến trúc, kế hoạch ba tuần, so sánh Cloud và checklist Windows.
- [x] Chuẩn bị script tự kiểm tra và Compose smoke test M0.
- [x] Chạy Docker Engine 29.9.2, hello-world và Compose v5.6.1 thực tế; exit 0 và đã dọn container/network kiểm tra.
- [x] Giữ Unity 6000.6.3f1; người dùng xác nhận Play/Stop bình thường, không báo lỗi.
- [x] Cài và khóa thư viện Python; FastAPI ASGI, NumPy/SciPy, k-NN, Matplotlib, SQLAlchemy/PyMySQL smoke test đạt; pip check không lỗi.
- [x] MySQL80 Running, giao thức MySQL tại 127.0.0.1:3306 trả version 8.0.43; không thử mật khẩu.
- [x] Bỏ các script PostgreSQL chưa chạy, gỡ psycopg khỏi venv; không cài PostgreSQL local.
- [x] Tạo schema MySQL runebound_dev và tài khoản ứng dụng local; Python authentication/insert/read/rollback PASS. Credential ứng dụng nằm trong file Git bỏ qua, mật khẩu quản trị không lưu trong source.

## Gate trước M1

- [x] Docker Engine trả server version và hello-world thoát mã 0.
- [x] Compose chạy được `tools/compose.smoke.yml` và dọn container thành công.
- [x] Giữ Editor **6000.6.3f1 Update** và project hiện có.
- [x] Play/Stop không báo lỗi, theo xác nhận của người dùng; không tuyên bố đã kiểm thử tự động độc lập.
- [x] Windows player và Android SDK/NDK/JDK đúng Editor có sẵn.
- [x] Đăng nhập MySQL và kiểm tra ghi/đọc bằng tài khoản đồ án; báo cáo mysql-latest.json ghi PASS.
- [ ] POCO X4 GT hiện trạng thái ADB `device`; ghi Android/ROM và kiểm tra package AR.
- [ ] Đăng nhập được tài khoản GitHub/Render/MySQL Cloud Free, hoặc ghi rõ còn chờ để xử lý trước M4.
- [ ] Người dùng xác nhận kết quả môi trường và đồng ý chuyển M1.

Tài khoản Cloud có thể còn chờ trong M0 nếu chưa tạo; phải ghi rõ, không gán trạng thái “đã triển khai”. Không bắt buộc có backend/model/build/AR game ở M0.

## Test case M0

| ID | Thao tác | Kết quả mong đợi | Kết quả hiện tại |
|---|---|---|---|
| ENV-01 | git --version, rev-parse, status | Git chạy, root đúng, không track Library/secret/venv | Đã kiểm tra sau khởi tạo repo; xem báo cáo kiểm tra |
| ENV-02 | python venv + pip + sys.prefix | Python 3.13, pip từ .venv, isolation True | Đạt bằng -X utf8 |
| ENV-03 | wsl version/status | WSL >= yêu cầu Docker, default 2 | Đạt; distro docker-desktop, Engine đã chạy container |
| ENV-04 | docker info + run hello-world | Engine thật, Hello from Docker!, exit 0 | Đạt với Engine 29.9.2 |
| ENV-05 | Compose smoke up/down | Hello-world qua Compose exit 0, container đã dọn | Đạt với Compose v5.6.1; container/network đã được dọn |
| ENV-06 | Hub/Editor mở SampleScene, Play/Stop | Không lỗi đỏ, đúng Editor | Đạt theo xác nhận của người dùng ngày 06/11/2026, Editor 6000.6.3f1 |
| ENV-07 | Kiểm tra modules/ADB/Java version | Có Windows + Android toolchain | Đạt với Editor 6000.6.3f1; chưa build |
| ENV-08 | adb devices/model/Android/package AR | Một thiết bị authorized, thông tin hệ điều hành và package | ADB chưa thấy máy; người dùng hiện chưa thể kết nối điện thoại |
| ENV-09 | Đăng nhập Cloud dashboard | Chọn được Free, chưa phát sinh thanh toán | Chưa kiểm tra |
| ENV-10 | Test-Environment.ps1 | Báo đúng PASS/MISSING/PENDING; JSON local đọc được | Đã chạy -CheckMySQL: exit 0, 0 kiểm tra tự động bắt buộc còn thiếu; thiết bị/Cloud vẫn chờ |
| ENV-11 | Verify-Python.py và pip check | Kiểm tra runtime thư viện/dialect MySQL đạt, không dependency lỗi | Đạt; versions trong python-latest.json và setup.lock.txt |
| ENV-12 | MySQL-Environment.py probe | Greeting MySQL protocol 10, version thực | Đạt: 8.0.43; authentication được xác minh riêng ở ENV-13 |
| ENV-13 | MySQL-Environment.py configure/verify | Đăng nhập, ghi/đọc bảng tạm và rollback | Đạt bằng tài khoản ứng dụng riêng; không tạo bảng gameplay |

Mã 0 của script chỉ xác nhận các kiểm tra tự động được yêu cầu. Play/Stop được ghi riêng là xác nhận từ người dùng. Khi thêm -CheckMySQL, script phải báo PENDING nếu chưa có tài khoản để ghi/đọc; chưa thể nghiệm thu MySQL chỉ từ greeting. Chưa chạy AR trên điện thoại và chưa nghiệm thu M0.

Kiểm tra tài liệu: parser PowerShell/Python không báo lỗi; 8 liên kết tài liệu nội bộ đều trỏ tới file tồn tại. SHA-256 HTML sau M0 khớp bản đã đọc. Quy tắc Git bỏ qua cache/secret/venv và vẫn cho phép Unity source, placeholder dataset và `.env.mysql.example` đã được kiểm tra.

## File tạo trong M0

```text
.gitignore
.gitattributes
README.md
docs/00_ENVIRONMENT.md
docs/01_PROTOTYPE_REVIEW.md
docs/02_ARCHITECTURE.md
docs/03_WINDOWS_SETUP.md
docs/04_CLOUD_OPTIONS.md
docs/05_M0_ACCEPTANCE.md
docs/06_ROADMAP.md
backend/README.md
ml/README.md
ml/data/raw/.gitkeep
ml/data/processed/.gitkeep
ml/artifacts/.gitkeep
tools/Test-Environment.ps1
tools/compose.smoke.yml
tools/Verify-Python.py
tools/MySQL-Environment.py
requirements/setup.in
requirements/setup.lock.txt
.env.mysql.example
docs/M0_DECISIONS.json
docs/07_MYSQL_SETUP.md
```

Ngoài ra có `.git/`, `.venv/` và `evidence/local/environment-latest.json` trên máy. `.venv` và evidence local bị bỏ qua trong Git. Không sửa HTML gốc, scene, package manifest hoặc ProjectSettings của Unity trong M0.

## Giới hạn và việc tiếp theo

Docker runtime và Python đã kiểm tra, Unity được người dùng xác nhận, MySQL đã xác minh ghi/đọc. Điện thoại hiện chưa thể kết nối và Cloud chưa tạo; M0 chưa nghiệm thu đầy đủ. Tất cả năm tiêu chí cuối kỳ **Docker backend, Cloud lưu/đọc, ML, AR, Windows/Android builds đều chưa hoàn thành**.

Bước Docker/Unity/Python/MySQL đã đạt ở mức môi trường. Chạy -CheckDevice khi điện thoại sẵn sàng; Cloud còn chờ M4 và chưa phát sinh chi phí. M1 chỉ triển khai sau xác nhận milestone của người dùng; mỗi milestone vẫn cần báo cáo, hướng dẫn chạy, test và xác nhận riêng.
