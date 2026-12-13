# Ngày 1–3 — Cloud verification và nghiệm thu

## 1. Kết luận hiện tại — 06/12/2026

**Cloud bắt buộc số 3 đã hoàn tất: 6/6 tiêu chí PASS, gồm ảnh quản trị thật. Ngày 1–3 vẫn chờ nghiệm thu AR/device trên APK AR Fix.** Người dùng đã bootstrap `runebound.matches`; kiểm chứng tự động hoàn tất lúc **17:55:16 ngày 06/12/2026 (Asia/Saigon)**: POST 201, retry 200/created=false, GET 200 và SELECT bằng tiến trình/kết nối TLS mới đều đạt, count=1. Ảnh SQL Editor do người dùng cung cấp đã được xem và đối chiếu đúng bản ghi, lưu lúc **18:12:08** cùng ngày; không dùng kết quả Cloud thay cho AR/gameplay.

Yêu cầu Cloud bắt buộc số 3 hiện tại được ưu tiên hơn kế hoạch lịch sử để Cloud tới M4/không thao tác Cloud trong tài liệu 04/09. Lượt này chỉ dùng dịch vụ TiDB đã có và cấu hình hiện có; không tạo cluster/tài nguyên tính phí, mở mạng, đổi source hoặc triển khai backend công khai.

## 2. Bảng kiểm chứng Cloud

| Tiêu chí | PASS/FAIL/PENDING | Evidence | Việc còn thiếu |
| --- | --- | --- | --- |
| Cloud Configuration | **PASS** | `.env.mysql.local` được nạp vào backend kiểm chứng; user đã tạo runebound.matches; lượt cuối xác minh schema/cột và quyền DML hoạt động | Không thiếu cho phiên kiểm chứng; Docker 8000 vẫn giữ MySQL local, chưa chuyển cấu hình deployment |
| TLS Connection | **PASS** | `preflight.json` và `tls_before` trong API evidence: TLSv1.3 / TLS_AES_128_GCM_SHA256, CERT_REQUIRED, check_hostname, server TiDB v8.5.3-serverless | Không thiếu cho bài thử kết nối hiện tại; không coi là chứng minh mọi request tương lai đều thành công |
| POST Cloud | **PASS** | `api-cloud-20261206T105508606249Z.json`: POST HTTP 201/created=true; retry cùng UUID 200/created=false | Không thiếu cho record kiểm thử này; không phải một trận gameplay thật |
| GET Cloud | **PASS** | Cùng evidence cuối: GET `/api/runs` HTTP 200, một record đúng UUID và mọi trường payload | Không thiếu cho bài kiểm chứng này |
| TEST-CLOUD Persistence | **PASS** | Sau khi backend thử dừng, tiến trình mới PID 23780 mở TLS mới, SELECT đúng record trên TiDB, id_count=1 và marker_count=1 | Không cần tạo thêm record; giữ dữ liệu làm bằng chứng |
| Admin Screenshot | **PASS** | `evidence/local/cloud/TEST-CLOUD-admin.png`: ảnh thật TiDB Cloud SQL Editor, đúng UUID/TEST-CLOUD/multiplayer/123/created_at như API | Không thiếu; ảnh gốc lưu nội bộ, không phải ảnh đã redaction |

Các tên evidence trong bảng thuộc `evidence/local/cloud/20261206T103302605740Z/`. Các lượt FAIL trước bootstrap được giữ nguyên. Tài khoản app vẫn không cần CREATE khi bảng đã tồn tại; không mở rộng quyền để đạt bài thử.

Summary trước ảnh: `acceptance-summary-20261206T110033026305Z.json` ghi 5 PASS/ảnh PENDING và được giữ làm lịch sử. Kết quả cuối có ảnh: `admin-screenshot-review-20261206T111208090287Z.json`, **6/6 PASS**. Kiểm tra bảo toàn 142 file source/config/credential/artifact/log và diff source ở lượt Cloud không thay đổi; lượt nhận ảnh này cũng không đổi source. Evidence JSON/SQL không chứa host/password từ file cấu hình.

## 3. Phạm vi thật của backend và cấu hình

- `backend/database.py` dùng SQLAlchemy `mysql+pymysql` với SSLContext, `CERT_REQUIRED`, `check_hostname=True`; connect/read/write timeout hiện là 5s. Không có nhánh fallback SQLite/in-memory cho lưu trận.
- Backend không tự đọc `.env.mysql.local`; nó đọc environment của tiến trình. Phiên kiểm chứng này nạp file bằng python-dotenv, không in giá trị, rồi tạo đúng `Database.from_environment()` và `backend.main.create_app(database=...)` hiện có.
- Docker hiện tại cố định `MYSQL_HOST=mysql`, dùng `.env.docker.local` và CA Docker local. Backend `127.0.0.1:8000` vẫn dùng **MySQL local**, không được đánh dấu là đang dùng TiDB. Hai container vẫn healthy; MySQL không publish host port.
- Phiên kiểm chứng API dùng HTTP thật trên socket **127.0.0.1 với port hệ điều hành cấp riêng**; không dùng mock database/TestClient và không đổi backend 8000. Phiên thử đã dừng sau mỗi lượt. Chưa triển khai HTTP API công khai/HTTPS/WSS.
- Kết nối Cloud đã xác nhận peer là địa chỉ public, endpoint thuộc TiDB Cloud, server trả `8.0.11-TiDB-v8.5.3-serverless`, chọn đúng schema từ cấu hình và SELECT 1 thành công. Evidence chỉ lưu hash endpoint, không host/user/password/URL kết nối.
- Không đặt `MYSQL_SSL_CA` riêng vẫn dùng system trust store. Bài thử đã kiểm tra socket SSL thật và xác minh hostname/certificate, không tắt TLS verification hoặc cài chứng chỉ.
- `.env.mysql.local`, `.env.docker.local`, `.cache` và `evidence/local` được Git ignore. Không sửa hoặc chép secret vào Git, Unity hay tài liệu.

`/health` chỉ trả `database_configured = engine is not None`; không mở kết nối và không chứng minh quyền tạo/ghi/đọc. Trong lượt kiểm chứng này health HTTP 200/flag True vẫn đi kèm POST 503 — là bằng chứng rõ cần kiểm tra từng bước.

## 4. Những lượt đã chạy và giới hạn

1. `preflight.json`: TLS/hostname/certificate/server identity/SELECT thật đạt; bảng matches chưa có.
2. `api-cloud-20261206T103854950961Z.json`: FAIL ở precheck, lỗi kết nối 2013, trước POST/DDL. Một lần SELECT/TLS retry có giới hạn sau đó đạt, giữ nguyên timeout/backend source. Chưa đủ bằng chứng kết luận nguyên nhân chính xác của lỗi 2013.
3. `api-cloud-20261206T104137421209Z.json`: TLS đạt, health 200, POST 503; chưa có record xác minh thành công.
4. `api-cloud-20261206T104307465406Z.json`: thêm quan sát lỗi đã che secret, TLS đạt, POST 503 do **CREATE bị từ chối, MySQL/TiDB error 1142**. Dừng thử ghi tiếp để chờ thao tác quản trị; không che các lượt FAIL.
5. `permissions.json`: đọc SHOW GRANTS trong bộ nhớ, chỉ ghi tên quyền. Tài khoản có SELECT/INSERT/UPDATE/DELETE/USAGE trên phạm vi schema được cấu hình, không có CREATE. Không chạy GRANT và không xóa/cập nhật dữ liệu.
6. Người dùng tạo `runebound.matches` bằng script quản trị và xác nhận SHOW CREATE TABLE. `api-cloud-20261206T105508606249Z.json`: bảng có sẵn, marker count trước POST=0; HTTP POST 201 tạo record, retry cùng ID 200 không tạo thêm; GET 200 khớp payload. Backend thử dừng, tiến trình mới SELECT lại qua TLS tới TiDB và thấy đúng một record. Lượt này không cần retry kết nối và không sửa timeout/source.

Runner tạm nằm trong `.cache/cloud-acceptance-20261206.py` (Git ignore), dùng source hiện có và lưu JSON đã che thông tin nhạy cảm. Nó kiểm tra marker trước POST, dùng cùng UUID và chỉ chạy bước fresh-process persistence sau khi POST/GET đạt. Pipeline tự động và gate ảnh thủ công đều đã PASS. Không sửa app để bỏ qua lỗi hoặc tăng timeout nhằm biến kết quả thành PASS.

Marker dùng cột **room = 'TEST-CLOUD'** của schema hiện có, không thêm cột tên riêng. UUID đã được POST/GET và SELECT xác minh:

```text
788f1d04-366f-58c8-9843-2d128c9939a5
```

Record hiện đã tồn tại trên TiDB: multiplayer/def, score 123, wave 1, gate_hp 100, duration_s 1.25, created_at `2026-12-06 10:55:11` (giá trị UTC do backend ghi). Các lần retry giữ cùng UUID; tổng marker và id đều có count=1. Không xóa dữ liệu kiểm thử sau nghiệm thu.

## 5. Bootstrap đã hoàn tất bởi người dùng

**Đã xong:** người dùng tạo bảng trong database **runebound** và xác nhận SHOW CREATE TABLE; kiểm chứng API sau đó đã PASS. Không cần tạo lại bảng hoặc cấp CREATE cho app trong phiên này. Quy trình dưới giữ làm tham khảo nếu cần bootstrap một schema mới ở tương lai.

Lý do cần thao tác tay: tài khoản ứng dụng bị từ chối CREATE, không phải thiếu mật khẩu trong báo cáo. Đã chuẩn bị script cụ thể từ model `backend.database.Match`:

`evidence/local/cloud/20261206T103302605740Z/cloud-bootstrap-matches.sql`

Script chỉ **CREATE TABLE IF NOT EXISTS matches**, có khóa chính id và index created_at. Không DROP/ALTER/DELETE/GRANT, không tạo database/cluster, không đổi quyền ứng dụng. Đây là phương án bootstrap một lần bằng quản trị viên, giữ tài khoản app ở quyền DML hiện có.

1. Truy cập [TiDB Cloud Console](https://tidbcloud.com/), đăng nhập tài khoản có quyền quản trị database.
2. Chọn đúng organization/project và cluster/instance. Đối chiếu thông tin Connect **riêng tại máy** với `.env.mysql.local`; không gửi host, username/password hoặc connection string vào chat.
3. Vào **SQL Editor** của cluster. Chọn database trùng `MYSQL_DATABASE` trong file local. Để chắc chắn context, chạy `USE TEN_DATABASE_CUA_BAN;` sau khi thay tên tại máy bằng giá trị thực. Không chạy nguyên placeholder.
4. Mở và chạy nội dung `cloud-bootstrap-matches.sql`. Nếu bảng đã có do thao tác khác, IF NOT EXISTS không sửa cấu trúc hoặc dữ liệu; báo lại để agent kiểm tra schema trước khi POST. Không tự xóa bảng để thử lại.
5. Báo **“đã tạo bảng”**. Agent sẽ chạy lại API Cloud; chưa cần tự INSERT TEST-CLOUD vì phải có bằng chứng POST qua backend.

Không nhất thiết cấp CREATE cho tài khoản app. Nếu không có tài khoản quản trị hoặc SQL Editor không khả dụng, ghi rõ còn chờ quyền và báo lại; không tạo thêm dịch vụ hoặc đổi cấu hình mạng để vượt bước này. Theo [hướng dẫn TiDB SQL Editor](https://docs.pingcap.com/tidbcloud/explore-data-with-chat2query/), giao diện có thể tùy loại cluster; có thể chạy query bằng Run/Ctrl+Enter khi SQL Editor được hỗ trợ.

## 6. Nghiệm thu TEST-CLOUD và ảnh quản trị sau khi API đạt

**Đã hoàn thành:** ảnh do người dùng gửi hiển thị giao diện TiDB Cloud SQL Editor, database runebound, query lọc room/UUID và một dòng kết quả: UUID `788f1d04-366f-58c8-9843-2d128c9939a5`, room TEST-CLOUD, mode multiplayer, score 123, created_at `2026-12-06 10:55:11`. Các trường nhìn thấy khớp evidence API và SQL độc lập. Đây là ảnh quản trị thật, không phải ảnh terminal hoặc ảnh tạo lại.

Ảnh gốc đã copy nguyên byte tới `evidence/local/cloud/TEST-CLOUD-admin.png`, **1907×927**, **321.660 byte**, SHA-256 `5e215db2ad6c7d1271216d6d33df25a2b288479580649f1401b44a2d8f536a4f`. Không crop/redact/chỉnh dữ liệu ảnh. Không thấy mật khẩu hoặc connection string trong ảnh; URL có mã tổ chức/instance không phải credential. Các mã này không được chép vào báo cáo, ảnh được Git ignore và giữ nội bộ. Nếu cần công khai, có thể crop/che URL trong một bản sao riêng; không gọi ảnh gốc này là đã redacted.

Review: `evidence/local/cloud/20261206T103302605740Z/admin-screenshot-review-20261206T111208090287Z.json`. Không chạy lại POST/GET hoặc thay dữ liệu Cloud trong lượt nhận ảnh. Quy trình sau giữ để tái nghiệm thu khi cần:

1. Giữ đúng cluster đã đối chiếu ở mục 5; database **runebound**, bảng **matches**. Không dùng MySQL local hoặc GET tại backend 8000 để thay ảnh TiDB Cloud.
2. Mở file SQL đã chuẩn bị:
   `evidence/local/cloud/20261206T103302605740Z/TEST-CLOUD-admin-query-788f1d04-366f-58c8-9843-2d128c9939a5.sql`.
3. Chạy truy vấn sau (chọn đúng database trước):

```sql
USE runebound;

SELECT id, room, mode, winner, score, wave, gate_hp, duration_s, created_at
FROM matches
WHERE room = 'TEST-CLOUD'
  AND id = '788f1d04-366f-58c8-9843-2d128c9939a5';

SELECT COUNT(*) AS test_cloud_id_count
FROM matches
WHERE room = 'TEST-CLOUD'
  AND id = '788f1d04-366f-58c8-9843-2d128c9939a5';
```

4. Đối chiếu record với JSON API/SQL cuối: đúng UUID, room TEST-CLOUD và các trường gameplay, count=1. Nếu chạy COUNT sau cùng, chọn lại result của SELECT dòng hoặc chạy riêng SELECT đầu trước khi chụp, để ảnh có dòng TEST-CLOUD chứ không chỉ số đếm. Nếu không có dòng hoặc dữ liệu khác, báo lại; không INSERT tay để làm ảnh khớp.
5. Chụp vùng **TiDB Cloud SQL Editor + query + bảng kết quả** có dòng TEST-CLOUD và UUID đọc được. Chừa dấu hiệu giao diện TiDB Cloud để phân biệt với MySQL local; ảnh terminal/API không thay ảnh trang quản trị.
6. **Che host, password, connection string, token/API key, username/email và định danh tài khoản nhạy cảm trước khi lưu/chia sẻ.** Đóng Connect dialog/secret panel; crop hoặc che phần sidebar nhạy cảm. Giữ query, marker, UUID và dữ liệu kiểm thử rõ ràng. Không lưu bản raw có secret vào repo.
7. Lưu ảnh đã che tại:
   **`C:\Users\Bao\Downloads\runebound\evidence\local\cloud\TEST-CLOUD-admin-redacted.png`**.
8. Báo ảnh đã lưu để agent kiểm tra. Chỉ đánh dấu Admin Screenshot PASS sau khi có và đã xem ảnh thật; không tạo ảnh mô phỏng/placeholder hoặc suy ra PASS từ việc có file cùng tên.

Đường dẫn `TEST-CLOUD-admin-redacted.png` ở quy trình trên dành cho bản đã che nếu tạo sau này; ảnh gốc đã được nghiệm thu hiện nằm tại `TEST-CLOUD-admin.png`.

TiDB yêu cầu TLS xác minh danh tính khi dùng endpoint public; xem [TiDB connection guidance](https://docs.pingcap.com/ai/connect/). Evidence local hiện đã xác minh điều đó, nhưng ảnh quản trị và POST/GET vẫn là các gate riêng.

## 7. Đối chiếu Ngày 1–3 và việc thực sự còn chặn

| Gate Ngày 1–3 theo kế hoạch đã duyệt và yêu cầu mới | Trạng thái có bằng chứng | Phần còn thiếu |
| --- | --- | --- |
| Docker/Unity/Android toolchain | PASS môi trường/build | Không cần cài thêm cho lượt Cloud |
| Backend Docker và MySQL local TLS | PASS; 16 test cũ và ghi/đọc local thật; hiện hai container healthy | Không dùng thay bằng chứng TiDB |
| CNN Quick, Draw! / export ONNX / parity Editor | PASS train/export; 38 test Editor gần nhất gồm 6 mẫu ONNX | Không tự suy ra phiên bản APK khác đã được thử trên máy |
| ONNX trên điện thoại | APK cũ PASS 10/10, đủ 6 lớp | APK AR Fix hiện tại còn chờ hồi quy theo báo cáo 15 |
| Hai Unity PC / Android–PC NetworkLab | PASS 4 case PC và 26/26 thủ công USB | Không coi là gameplay đầy đủ; USB thay bước thử LAN trước theo điều chỉnh đã duyệt |
| APK AR Fix và AR plane/anchor thật | PASS build/file; APK cũ từng lỗi AR | Bản Fix chưa có bằng chứng device AR/anchor/render/input; làm theo báo cáo 15 |
| Cloud bắt buộc số 3 | **PASS 6/6, có ảnh quản trị** | Không còn thiếu bằng chứng Cloud của bài TEST-CLOUD; giữ record/evidence |
| Wi-Fi/4G/WSS, cloud-hosted backend, gameplay Ngày 4–7 | Chưa nghiệm thu | Không tự mở mạng/cloud hoặc biến phần việc ngày sau thành PASS từ NetworkLab |

**Blocker Cloud 1142 đã được gỡ và ảnh quản trị đã đạt**, không sửa source hay mở quyền app. **Gate bằng chứng còn thiếu:** AR/device retest cho APK Fix. Lỗi kết nối 2013 trước đó chưa tái xuất hiện trong lượt tự động cuối; không khẳng định độ ổn định dài hạn từ một lượt PASS. File prompt gốc không còn ở đường dẫn đính kèm cũ; đối chiếu dựa trên `09_DAY1_PLAN.md`, checklist, các báo cáo/evidence và yêu cầu Cloud bắt buộc hiện tại, không tự thêm gameplay Ngày 4–7 vào gate Ngày 1–3.

`leave_ObjectDisposedException` là lỗi P2 cần milestone sửa lifecycle đã đề xuất, chưa được duyệt sửa source; chưa có bằng chứng nó làm hỏng 26/26 chức năng USB nên không tự biến kết quả đó thành FAIL. AssetPackManager là known issue P3 không chặn chức năng đã thử. Không thêm dependency chỉ để bỏ log; xem báo cáo 18.

**Kết luận: Cloud bắt buộc số 3 đã hoàn tất; Ngày 1–3 chưa đủ nghiệm thu vì AR/device trên APK Fix còn chờ.** Không suy ra gameplay, AR hoặc Wi-Fi/WSS đã đạt từ bằng chứng Cloud/NetworkLab. Không commit/push, xóa dữ liệu, đổi network/Manifest/cleartext, sửa source hoặc triển khai backend/tài nguyên Cloud mới trong lượt này. Commit tài liệu chỉ đề xuất: `docs: accept TiDB Cloud verification with admin screenshot`.
