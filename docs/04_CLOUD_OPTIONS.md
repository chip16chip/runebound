> **Ghi chú phạm vi mới (06/12/2026):** Tài liệu M0 được giữ làm lịch sử. Nội dung về k-NN, không có multiplayer, bộ HTML cũ và kế hoạch ba tuần đã được thay thế bởi prompt mới: multiplayer, CNN Quick, Draw! chạy trong Unity, tiến độ 11 ngày (02–12/12/2026, chia 4 giai đoạn). Chuẩn đối chiếu là `reference/`; xem [khảo sát mới](08_PROJECT_SURVEY.md).

# Cloud — so sánh và runbook dự kiến

Đối chiếu ngày **06/11/2026**. Hạn mức có thể thay đổi; kiểm tra lại ngay trước M4. **Chưa tạo tài nguyên Cloud, chưa thanh toán và chưa triển khai dịch vụ.**

Người dùng đã chọn **MySQL Server**. Phương án Neon/PostgreSQL trước đây đã được thay bằng MySQL để giữ cùng hệ quản trị giữa local và Cloud.

## Lựa chọn

| Phương án | Chi phí khởi đầu / giới hạn | Độ phức tạp | Đánh giá cho ba tuần |
|---|---|---|---|
| Render Free + Aiven for MySQL Free | $0 trong hạn mức; Render có cold start và quota Free. Aiven có Free cho MySQL, không yêu cầu thẻ và không có thời hạn cố định, có thể tắt dịch vụ không hoạt động | Hai dashboard, TLS certificate và cấu hình PyMySQL | **Đề xuất mới**; kiểm tra quota, vùng và phiên bản MySQL trong dashboard trước khi tạo |
| Railway Trial/Free | Trial một lần $5 trong tối đa 30 ngày; sau đó Free $1 credit/tháng; Hobby từ $5/tháng cộng cách tính usage | Deploy Docker/DB thuận tiện, cần theo dõi credit | Có thể hết credit trong demo; không bật Hobby khi chưa được đồng ý |

Nguồn: [Render Free](https://render.com/docs/free), [Aiven Free tier](https://aiven.io/docs/platform/concepts/service-pricing#free-tier), [Railway trial](https://docs.railway.com/pricing/free-trial), [Railway plans](https://docs.railway.com/pricing/plans). Không coi MySQL đang chạy trên laptop là Cloud.

Render Free có filesystem tạm; không đặt SQLite hoặc dữ liệu trận cần giữ trong container. External database lưu bền riêng. Free plan còn quota bandwidth/build và giới hạn traffic; không cam kết SLA cho buổi bảo vệ. Chọn vùng gần nhau khi cả hai provider có hỗ trợ, preflight `/health` trước demo và giữ local Docker làm phương án trình diễn bổ sung. Local Docker không thay bằng chứng Cloud thực.

## Quy trình M4 dự kiến — chưa chạy ở M0

Các tên bảng/payload dưới đây là hợp đồng thiết kế; phải đối chiếu OpenAPI thực tế sau khi hiện thực. Không chạy API ví dụ khi backend chưa tồn tại.

1. **Tài khoản:** tạo/đăng nhập Render, Aiven, GitHub; xác minh email và chọn Free. Nếu trang yêu cầu chuyển sang gói trả phí, dừng phần đó để trao đổi, không tự chấp nhận.
2. **Database:** trong Aiven tạo dịch vụ MySQL, chọn đúng **Free**, vùng phù hợp và kiểm tra phiên bản server. Lấy host/port/user/password và CA certificate trong thông tin kết nối. Tạo schema ứng dụng; không giả định cổng Cloud là 3306. Giữ password tại secret dashboard, không đưa vào báo cáo.
3. **Source:** ở M4, backend phải có Dockerfile, dependency lock, model artifact, migration và `/health` đã chạy local. Push source được kiểm tra secret lên repo do người dùng chỉ định; không push Library/dataset thô/venv.
4. **Backend Render:** New Web Service → kết nối repo → Language/Runtime **Docker**, Dockerfile Path `backend/Dockerfile`, build context repository root. Chọn Free; service phải bind `0.0.0.0` và port Render cấp qua `PORT`.
5. **Biến môi trường:** đặt host/port/user/password/database cho MySQL, `MYSQL_SSL_CA`, `MODEL_PATH`, `ENVIRONMENT=production`, các giới hạn API. SQLAlchemy tạo URL với dialect `mysql+pymysql`, bật TLS xác minh certificate/hostname bằng CA của provider; không dùng secrets baked vào image. DB migration dùng credential từ environment. Thực hiện migration theo entrypoint/release procedure đã kiểm thử; Render Free không có shell tiện dụng để sửa tay sau deploy.
6. **HTTPS:** deploy, đọc log đã che secret, healthcheck path `/health`, lấy URL dạng `https://<service>.onrender.com`. URL trong ví dụ là placeholder, không phải service đã được tạo.
7. **Unity:** ApiSettings lưu URL HTTPS công khai, timeout và retry; không lưu DATABASE_URL/token quản trị. Cold start không được khóa gameplay vô hạn: warm-up, timeout và freeform fallback có thông báo.
8. **Ghi dữ liệu:** tạo session qua Unity hoặc Swagger, nhận session ID/token; gửi một event cast có label, complexity, quality, damage và model version; hoàn tất trận với score/wave/outcome. Kiểm tra server đã commit transaction trước khi trả thành công.
9. **Đọc lại API:** gọi `GET /api/sessions/{id}` với token phiên; so khớp session ID, score, outcome và event ID. `GET /api/leaderboard` phải có session hoàn tất hợp lệ.
10. **Đọc lại DB:** kết nối MySQL Workbench tới host/port Cloud với TLS và CA certificate, chạy truy vấn kiểm chứng chỉ lấy trường gameplay. Lưu ảnh/result đã ẩn secret; restart/redeploy backend rồi đọc lại cùng UUID để chứng minh dữ liệu nằm trong DB Cloud.

[Render Docker deployment chính thức](https://render.com/docs/docker), [Aiven Console](https://console.aiven.io/), [SQLAlchemy PyMySQL](https://docs.sqlalchemy.org/en/20/dialects/mysql.html#module-sqlalchemy.dialects.mysql.pymysql).

Ví dụ truy vấn sẽ dùng sau khi schema được tạo ở M4:

```sql
SELECT id, started_at, max_wave, score, outcome
FROM sessions
ORDER BY started_at DESC
LIMIT 5;

SELECT session_id, event_type, recognized_label, complexity, quality, damage
FROM events
ORDER BY occurred_at DESC
LIMIT 10;
```

## Bằng chứng nghiệm thu Cloud ở M4

- URL HTTPS `/health` truy cập thật và image được build bằng Docker.
- Request ghi với một UUID cụ thể, response thành công và record đọc lại qua API.
- SQL Cloud có cùng UUID và giá trị gameplay, vẫn còn sau backend restart.
- Leaderboard lấy từ DB; mất mạng không hiện trạng thái “đã lưu” giả.
- Không có connection string/API secret trong Git, binary Unity, ảnh hoặc log công khai.

Một ảnh dashboard, nút Lưu Cloud hoặc HTTP 200 không đủ để đánh dấu toàn bộ tiêu chí Cloud hoàn thành.
