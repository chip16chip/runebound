> **Ghi chú phạm vi mới (06/12/2026):** Tài liệu M0 được giữ làm lịch sử. Nội dung về k-NN, không có multiplayer, bộ HTML cũ và kế hoạch ba tuần đã được thay thế bởi prompt mới: multiplayer, CNN Quick, Draw! chạy trong Unity, kế hoạch bốn ngày. Chuẩn đối chiếu là `reference/`; xem [khảo sát mới](../docs/08_PROJECT_SURVEY.md).

# Backend — chỗ dành cho milestone sau

M0 chưa triển khai API. Thiết kế: FastAPI/Python 3.13, SQLAlchemy + PyMySQL, MySQL, k-NN artifact và các endpoint session/inference; xem `docs/02_ARCHITECTURE.md`. Local dùng MySQL Server đã cài trên Windows theo lựa chọn người dùng.

M3/M4 sẽ bổ sung source, dependency lock, tests, migration, Dockerfile, `.dockerignore`, `.env.example` và Compose tại repository root. Chỉ đánh dấu Docker/Cloud hoàn thành sau khi chạy backend thực, ghi dữ liệu và đọc lại.
