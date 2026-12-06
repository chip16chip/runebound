# Backend — kết quả kiểm tra ngày 06/12/2026

## Nguyên nhân test treo

Phép thử có deadline 15 giây dừng tại `STEP create client`. Stack trace cho thấy thread AnyIO đang tạo event loop Windows, bị chờ ở `socket._fallback_socketpair → accept`, trước khi app lifespan hoặc handler WebSocket chạy. Cùng phép thử ngoài sandbox đã tạo event loop và trả `/health` HTTP 200 ngay.

Nguyên nhân quan sát được là socketpair loopback nội bộ bị chặn trong ngữ cảnh sandbox hạn chế. Không sửa firewall hoặc thiết lập bảo mật Windows để xử lý.

## Thay đổi

- Thêm `tools/run_backend_tests.py`: deadline toàn bộ lượt test 90 giây, in stack và trả mã 124 nếu quá hạn.
- Thêm deadline 20 giây/test, bao gồm startup và teardown fixture.
- Starlette 1.10 không có timeout ở API WebSocket TestClient. Adapter nhỏ trong `backend/tests/ws_helpers.py` đặt deadline 2 giây cho đúng AnyIO stream mà phiên bản này đang dùng; cần đối chiếu lại khi nâng Starlette.
- Server: accept/send/close tối đa 3 giây, receive tối đa 150 giây để vẫn cho phép người thả quái không gửi trong trận 120 giây. Hết hạn đóng kết nối, dọn phòng và báo `left`.
- Thêm test chứng minh idle socket được đóng và client chờ `ready` có thể timeout.

## Kết quả thật

Chạy ngoài sandbox tại thư mục gốc:

```powershell
& .\.venv\Scripts\python.exe -u -X utf8 .\tools\run_backend_tests.py --maxfail=1
```

Lần đầu sau sửa timeout: **16 passed, 1 warning in 1.03s**, log `evidence/local/backend-tests-20261206T044456897Z.log`.

Lần hồi quy cuối sau khi dùng Double cho thời lượng và kiểm tra retry với số lẻ: **16 passed, 1 warning in 1.14s**, log `evidence/local/backend-tests-final-20261206T045949821Z.log`.

Phạm vi: phòng/vai, ready/full/left, relay spawn/state/shot/end, tier/toạ độ/kiểu dữ liệu, năng lượng server, giới hạn phòng, API validation/idempotency/20 trận mới nhất và database lỗi không làm hỏng phòng. Test database của bộ này dùng SQLite trong RAM; không thay cho kiểm chứng MySQL thật.

Cảnh báo còn lại: Starlette deprecate dùng httpx cũ với TestClient. Không tự cài thêm httpx2 chỉ để xoá cảnh báo; bộ test hiện chạy đạt.

## Commit đề xuất — chưa chạy

```powershell
git add -- backend/main.py backend/tests tools/run_backend_tests.py docs/11_DAY1_BACKEND_CHECKS.md
git commit -m "fix: bound backend tests and websocket waits"
```
