# M0 — Dùng MySQL Server đang có

Người dùng đã chọn **MySQL Server**, không dùng PostgreSQL local. Máy có MySQL Server **8.0.43**, MySQL Workbench 8.0 và dịch vụ **MySQL80 Running**, cổng **3306**. SQL Server Express cũng có nhưng không dùng làm database cho đồ án này.

Workbench là công cụ quản lý; Python/backend kết nối tới MySQL Server. **Đã thiết lập:** dùng phiên root đã được Workbench lưu sẵn để tạo schema `runebound_dev` và tài khoản ứng dụng riêng. Python đã đăng nhập bằng tài khoản ứng dụng, ghi/đọc bảng tạm rồi rollback thành công; báo cáo `mysql-latest.json` ghi PASS. Không đọc kho mật khẩu Workbench và không đổi mật khẩu quản trị. Credential ứng dụng lưu trong `.env.mysql.local`, đã được Git bỏ qua. Các bước dưới dùng để tái tạo hoặc kiểm tra lại.

## Kiểm tra không cần mật khẩu

Tại thư mục chứa README:

```powershell
& .\.venv\Scripts\python.exe -X utf8 .\tools\MySQL-Environment.py probe
```

Mong đợi `greeting: PASS` và server version. Đây là đọc giao thức khởi đầu, chưa chứng minh đăng nhập hoặc quyền ghi dữ liệu.

## Cấu hình tài khoản riêng cho đồ án

Mở PowerShell của bạn tại repo, chạy:

```powershell
& .\.venv\Scripts\python.exe -X utf8 .\tools\MySQL-Environment.py configure
```

Nhập username quản trị MySQL bạn đang dùng trong Workbench (Enter để chọn `root` nếu đúng với máy bạn) rồi nhập mật khẩu. Mật khẩu không hiện trên màn hình và không cần gửi vào chat.

Script thực hiện các bước cụ thể:

1. Kết nối MySQL ở `127.0.0.1:3306` bằng thông tin bạn vừa nhập.
2. Tạo schema `runebound_dev` nếu chưa có; không xóa schema/table hiện có.
3. Tạo một tài khoản ứng dụng tên ngẫu nhiên `rb_dev_*`, chỉ đăng nhập local và chỉ có quyền trên schema này.
4. Sinh mật khẩu ứng dụng, lưu ở `.env.mysql.local` đã được Git bỏ qua; không lưu mật khẩu quản trị.
5. Kết nối bằng tài khoản mới, tạo bảng tạm, ghi/đọc một giá trị rồi rollback. Không tạo bảng gameplay ở M0.

Mong đợi `authentication: PASS` và `insert_read_rollback: PASS`. Báo cáo không có mật khẩu nằm ở `evidence/local/mysql-latest.json`. Nếu file cấu hình hợp lệ đã có, lệnh chỉ kiểm tra lại, không đổi mật khẩu của nó.

Nếu không muốn dùng tài khoản quản trị trong script, tự tạo schema và tài khoản bằng Workbench, chép `.env.mysql.example` thành `.env.mysql.local`, điền thông tin tại máy, rồi chạy:

```powershell
& .\.venv\Scripts\python.exe -X utf8 .\tools\MySQL-Environment.py verify
```

Kết nối cần quyền tạo bảng tạm, SELECT và INSERT cho phép thử. Đừng dùng thông tin đăng nhập của database khác để nghiệm thu đồ án.

## Thư viện Python và tái tạo môi trường

Driver: **PyMySQL[rsa]**, tích hợp SQLAlchemy bằng dialect `mysql+pymysql`. Extra `rsa` hỗ trợ các cơ chế xác thực MySQL 8 cần cryptography. [PyMySQL installation](https://pymysql.readthedocs.io/en/latest/user/installation.html), [SQLAlchemy dialect](https://docs.sqlalchemy.org/en/20/dialects/mysql.html).

```powershell
& .\.venv\Scripts\python.exe -X utf8 -m pip install -r .\requirements\setup.lock.txt
& .\.venv\Scripts\python.exe -X utf8 -m pip check
& .\.venv\Scripts\python.exe -X utf8 .\tools\Verify-Python.py
```

Lock hiện dành cho môi trường phát triển Windows/Python 3.13; dependency production Docker sẽ tách ở M3/M4.

## Lỗi thường gặp

| Lỗi | Cách xử lý |
|---|---|
| 2003 / không kết nối được | Kiểm tra dịch vụ MySQL80, host và port của connection Workbench |
| 1045 / Access denied | Kiểm tra username/password và host được cấp quyền; không thử hàng loạt mật khẩu |
| 1044 hoặc 1227 | Tài khoản thiếu quyền tạo database/user hoặc cấp quyền; dùng admin phù hợp hoặc tạo bằng Workbench |
| 1049 / Unknown database | Tạo schema `runebound_dev` hoặc sửa tên schema trong file local |
| 1142 | Thiếu quyền SELECT/INSERT/CREATE TEMPORARY TABLES trên schema kiểm tra |
| configure yêu cầu terminal tương tác | Chạy trực tiếp trong PowerShell của bạn để nhập mật khẩu ẩn; không truyền mật khẩu trên command line |
| File local chưa hoàn chỉnh | Điền file tại máy rồi dùng verify; script không ghi đè cấu hình sẵn có |

## Docker và Cloud ở milestone sau

Backend vẫn chạy bằng Docker/Compose. Khi container kết nối MySQL trên Windows, host sẽ là `host.docker.internal`, không phải `localhost` của container. Cần kiểm tra host grants/network khi tích hợp; M0 không tự mở firewall hoặc cấp quyền database ra mạng.

MySQL local không đáp ứng riêng tiêu chí Cloud. M4 sẽ triển khai MySQL Cloud, bật TLS và kiểm chứng ghi/đọc lại cùng session ID qua HTTPS. Xem `04_CLOUD_OPTIONS.md`.
