# Backend: server game Runebound

Server FastAPI (Python 3.13) làm ba việc: ghép phòng multiplayer qua WebSocket, lưu kết quả trận vào MySQL/TiDB, và hiện trang trạng thái `/status`. Cách chạy bằng Docker và danh sách API nằm trong [README chính](../README.md).

## File

| File | Nội dung |
|---|---|
| `main.py` | App FastAPI: phòng chơi, WebSocket `/ws/{room_code}`, API lưu/đọc trận, trang `/status` |
| `database.py` | Kết nối MySQL bằng SQLAlchemy + PyMySQL, bảng `matches` |
| `Dockerfile` | Image `python:3.13-slim`, chạy bằng user thường (uid 10001), cổng lấy từ `PORT` (mặc định 8000) |
| `tests/` | Test pytest cho API, phòng và WebSocket; không cần database thật |

Dependency nằm trong [requirements/backend.in](../requirements/backend.in).

## Biến môi trường

| Biến | Bắt buộc | Ý nghĩa |
|---|---|---|
| `MYSQL_HOST` | Không | Không đặt thì server vẫn chạy multiplayer, chỉ không lưu được trận |
| `MYSQL_PORT` | Không | Mặc định `3306` |
| `MYSQL_USER`, `MYSQL_PASSWORD`, `MYSQL_DATABASE` | Có khi đặt `MYSQL_HOST` | Tài khoản database |
| `MYSQL_SSL_CA` | Không | File CA để kiểm tra chứng chỉ MySQL local. Bỏ trống với TiDB Cloud (dùng CA của hệ thống) |
| `RUNEB_MAX_ROOMS` | Không | Số phòng tối đa cùng lúc, mặc định `64`, giới hạn 1–1024 |
| `RUNEB_CORS_ORIGINS` | Không | Danh sách origin được gọi API từ trình duyệt, cách nhau bằng dấu phẩy |
| `PORT` | Không | Cổng lắng nghe; Render tự đặt |

Giá trị thật chỉ nằm trong file `.env.*.local` (Git bỏ qua) hoặc dashboard Render, không nằm trong code hay image.

## Lưu trận

- Kết nối database luôn dùng TLS, kiểm tra chứng chỉ và hostname, cả local lẫn cloud.
- Bảng `matches` được tạo tự động nếu chưa có. Server không bao giờ xóa hay sửa cấu trúc bảng đã có.
- Mỗi trận có một UUID do game tạo. Gửi lại cùng UUID với cùng nội dung thì trả 200 và không tạo bản ghi mới. Cùng UUID mà nội dung khác thì trả 409.
- Database chưa sẵn sàng thì trả 503; game giữ kết quả trên máy và gửi lại sau với cùng UUID.

## Chạy test

```powershell
.\.venv\Scripts\python.exe tools\run_backend_tests.py
```

Kết quả gần nhất: 25 passed. Script tự dừng nếu bộ test chạy quá 90 giây.
