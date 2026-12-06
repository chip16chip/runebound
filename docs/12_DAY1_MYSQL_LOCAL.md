# MySQL Docker local — đã kiểm chứng ngày 06/12/2026

## Trạng thái thực tế

| Mục | Kết quả |
| --- | --- |
| Project Compose | `runebound-day1`, tách riêng; trước khi tạo không có container/volume/network cùng tên |
| Backend | `runebound-day1-backend-1`: running, healthy; publish `127.0.0.1:8000` |
| MySQL | `runebound-day1-mysql-1`: running, healthy; MySQL 8.4.13 |
| Cổng MySQL ra host | Không publish; `HostConfig.PortBindings` là `{}`. 3306/33060 chỉ là cổng nội bộ container |
| Dữ liệu | Named volume riêng `runebound-day1_mysql_data`, không xoá hoặc reset |
| TLS | TLSv1.3, TLS_AES_256_GCM_SHA384 |
| Xác minh TLS | `CERT_REQUIRED` và `check_hostname=True`, xác nhận từ kết nối SSL thật |
| Bí mật | `.env.docker.local` và `.cache/mysql-tls/` được `git check-ignore` xác nhận trước khi tạo |

Không đọc/sửa `.env.mysql.local`, không in mật khẩu hoặc khóa riêng, không cài chứng chỉ vào Windows, không thay firewall/tunnel/cloud. Chỉ thao tác các container/network/volume thuộc project mới này.

## Thử ghi/đọc thật

Lệnh:

```powershell
& .\.venv\Scripts\python.exe -X utf8 .\tools\Test-LocalDatabase.py --docker '<đường dẫn docker.exe>'
```

- Tạo record kiểm thử ID `0332870c-1ddd-4f79-a0c6-2b84719a9a83` qua `POST /api/runs`: HTTP **201**.
- Gửi lại cùng ID/nội dung: HTTP **200**, `created=false`.
- `GET /api/runs` trả lại record; truy vấn MySQL bằng tham số xác nhận **COUNT=1**, score 123, wave 1, gate_hp 100, duration_s 0.1.
- Thời lượng dùng Double để giữ độ chính xác khi gửi lại cùng payload.
- Record được giữ nguyên, không chạy SQL xoá dữ liệu. Đây là record kiểm thử tích hợp local, không phải một trận game thật hay dữ liệu cloud.

Bằng chứng: `evidence/local/mysql-local-probe-20261206T045414701174Z.json`.

## Lỗi đã xử lý trong phạm vi được duyệt

1. Backend chỉ nằm trong network internal làm cổng loopback chưa được publish thực tế. Đã giữ MySQL trong network internal và thêm bridge riêng cho backend; bind host vẫn chỉ 127.0.0.1.
2. Probe chạy trước khi Uvicorn sẵn sàng. Đã thêm healthcheck HTTP thật cho backend và vòng chờ probe có giới hạn thời gian.
3. Bộ chứng chỉ đầu thiếu Authority Key Identifier, Python/OpenSSL từ chối đúng với mã 85. Đã sửa generator thêm AKI/SKI/KeyUsage và xác minh chain trước khi lưu. Bộ mới nằm trong `.cache/mysql-tls/v2`, không ghi đè bộ cũ hoặc đổi credential; không nới bất kỳ kiểm tra TLS nào.

## Chạy lại

Credential/chứng chỉ đã có; không chạy lại generator với `--generate` vì script sẽ từ chối ghi đè.

```powershell
docker compose --env-file .env.docker.local -p runebound-day1 up --build -d --wait --wait-timeout 180
docker compose --env-file .env.docker.local -p runebound-day1 ps
```

Không in `docker compose config` đã resolve hoặc `docker inspect` toàn bộ vì có thể lộ environment. Chứng chỉ leaf local có hạn 30 ngày; lần gia hạn cần giữ nguyên quy tắc bảo vệ bí mật và dữ liệu.

## Commit đề xuất — chưa chạy

```powershell
git add -- .dockerignore .env.docker.example docker-compose.yml backend/database.py backend/Dockerfile requirements/backend.in tools/Prepare-DockerLocal.py tools/Test-LocalDatabase.py docs/12_DAY1_MYSQL_LOCAL.md
git commit -m "feat: add isolated local MySQL with verified TLS"
```
