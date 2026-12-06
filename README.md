> **Ghi chú phạm vi mới (06/12/2026):** Tài liệu M0 được giữ làm lịch sử. Nội dung về k-NN, không có multiplayer, bộ HTML cũ và kế hoạch ba tuần đã được thay thế bởi prompt mới: multiplayer, CNN Quick, Draw! chạy trong Unity, kế hoạch bốn ngày. Chuẩn đối chiếu là `reference/`; xem [khảo sát mới](docs/08_PROJECT_SURVEY.md).

# RUNEBOUND — AI Sketch Defense

Đồ án Unity Windows/Android: vẽ phép thuật, bảo vệ cổng qua 10 màn, nhận diện nét vẽ bằng ML, AR Foundation và lưu dữ liệu Cloud qua FastAPI/Docker/MySQL.

**Trạng thái ngày 06/11/2026: đang ở M0, chưa nghiệm thu môi trường. Chưa triển khai M1.**

## Đọc theo thứ tự

1. [Kết quả kiểm tra máy](docs/00_ENVIRONMENT.md).
2. [Phân tích HTML mẫu](docs/01_PROTOTYPE_REVIEW.md).
3. [Kiến trúc đề xuất](docs/02_ARCHITECTURE.md).
4. [Cài đặt và kiểm tra trên Windows](docs/03_WINDOWS_SETUP.md).
5. [So sánh Cloud và quy trình dự kiến M4](docs/04_CLOUD_OPTIONS.md).
6. [Checklist, test case và báo cáo M0](docs/05_M0_ACCEPTANCE.md).
7. [Kế hoạch ba tuần](docs/06_ROADMAP.md).
8. [Kết nối MySQL Server đang có trên máy](docs/07_MYSQL_SETUP.md).

## Cấu trúc

```text
unity/                    Dự án Unity URP đã có, Editor 6000.6.3f1
  runebound_demo_with_menu.html  Prototype gốc được giữ nguyên
backend/                   Chỗ dành cho FastAPI ở milestone sau
ml/                        Chỗ dành cho dataset, training, evaluation ở M3
requirements/              Dependency Python cho môi trường phát triển, đã khóa phiên bản
tools/                     Kiểm tra môi trường M0
docs/                      Phân tích, kiến trúc, hướng dẫn và nghiệm thu
evidence/local/            Kết quả kiểm tra trên máy, được Git bỏ qua
.venv/                     Python 3.13.7, được Git bỏ qua
```

M0 tạo tài liệu và công cụ kiểm tra. `backend/` và `ml/` hiện chỉ có mô tả phạm vi; chưa có API, mô hình hay game mới để chạy.

## Chạy kiểm tra M0

Mở PowerShell tại thư mục chứa README này:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Test-Environment.ps1
& .\.venv\Scripts\python.exe -X utf8 -m pip --version
```

`ExecutionPolicy Bypass` chỉ áp dụng cho tiến trình kiểm tra này. Script trả mã `1` khi còn thiếu điều kiện tự động kiểm tra được; mã `0` vẫn cần các thao tác xác nhận thủ công trong checklist M0.

Docker smoke test chỉ chạy sau khi cài và mở Docker Desktop; xem hướng dẫn Windows. Chưa có `docker-compose.yml` của backend ở M0.

## Quyết định môi trường hiện tại

Giữ Unity **6000.6.3f1**, dùng project hiện có. Người dùng đã xác nhận Play/Stop không báo lỗi. Database local dùng **MySQL Server 8.0.43**, dịch vụ `MySQL80` cổng 3306; đã tạo schema `runebound_dev`, tài khoản ứng dụng riêng và xác minh đăng nhập/ghi đọc bảng tạm bằng Python thành công. Credential ứng dụng lưu local trong file được Git bỏ qua. Không cài PostgreSQL local. Xem `docs/M0_DECISIONS.json` và hướng dẫn MySQL.

## Điều kiện tiếp tục

Hoàn tất checklist M0, xác nhận bản Unity dùng cho đồ án và gửi kết quả kiểm tra. Chỉ chuyển sang M1 sau khi người dùng xác nhận, đúng yêu cầu master prompt.
