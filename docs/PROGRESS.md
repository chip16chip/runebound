# Tiến độ Runebound

## Bước B — 06/12/2026 (Asia/Saigon)

Trạng thái: đã thực hiện chuyển dự án; dừng chờ người dùng mở bản đích trong Unity Hub. Chưa bắt đầu bước C.

### Kế hoạch và phạm vi đã thực hiện

1. Xác nhận đích trống, không có Unity Editor đang chạy; kiểm tra Git và Python của nguồn.
2. Sao chép bằng robocopy, gồm `.git` và file ẩn; loại `.venv`, `Library`, `Temp`, `Logs`, `obj`. Không dùng `/MIR` hoặc `/MOVE`.
3. Đổi tên thư mục Unity trong bản đích thành `unity`, cập nhật đường dẫn được duyệt.
4. Tạo `.venv` mới bằng Python 3.13.7, cài từ `requirements/setup.lock.txt`, kiểm tra bản sao và môi trường.

Nguồn chỉ đọc: `C:\Users\Bao\Downloads\cnm\Đồ Án Cuối Kỳ`.

Đích: `C:\Users\Bao\Downloads\runebound`.

Tên nguồn thực tế dùng dấu Unicode tổ hợp, khác biểu diễn Unicode của đường dẫn trong prompt. Đã xác định duy nhất thư mục bằng cách đối chiếu tên sau chuẩn hóa Unicode.

### Git nguồn trước khi sao chép

Lần kiểm tra trong sandbox báo `Permission denied`. Đã dừng, báo lỗi và được người dùng cho phép kiểm tra lại Git chỉ đọc ngoài sandbox; lần chạy lại thành công.

Kết quả `git --no-optional-locks status --short --branch` tại nguồn:

```text
## No commits yet on main
?? .env.mysql.example
?? .gitattributes
?? .gitignore
?? "Cu\303\264\314\201i Ky\314\200/"
?? README.md
?? backend/
?? docs/
?? ml/
?? requirements/
?? tools/
```

Nguồn chưa có commit; các tệp trên là untracked. Không tự tạo commit hoặc thay đổi nguồn.

### Kết quả kiểm tra thực tế

| Kiểm tra | Kết quả |
| --- | --- |
| Đích trước sao chép | Trống |
| Unity Editor trước sao chép | Không có tiến trình Unity |
| Robocopy | Mã 1, thành công; sao chép 269 file, không có file thất bại |
| Thư mục Unity | Có đủ Assets, Packages, ProjectSettings; đã đổi tên thành `unity` |
| Unity Editor theo ProjectVersion.txt | 6000.6.3f1, giữ nguyên |
| Assets | Nguồn 40 file, đích 40 file; đường dẫn và SHA-256 khớp từng file |
| Packages | Nguồn 2 file, đích 2 file; đường dẫn và SHA-256 khớp từng file |
| ProjectSettings | Nguồn 24 file, đích 24 file; đường dẫn và SHA-256 khớp từng file |
| File `.meta` trong Assets | Giữ nguyên, 23 file, đã nằm trong phép đối chiếu SHA-256 |
| Cache bị loại | Không phát hiện `.venv`, Library, Temp, Logs, obj bị sao chép; `.venv` đích được tạo mới sau đó |
| `.env.mysql.local` | Đã được `git check-ignore` xác nhận bỏ qua |
| Lịch sử `.env.mysql.local` | `git log --all --oneline -- .env.mysql.local` trả 0 mục |
| Python nguồn | `.venv/pyvenv.cfg` ghi 3.13.7 |
| Python đích | `.venv/Scripts/python.exe` chạy 3.13.7, nằm trong venv mới |
| Cài dependencies | Thành công từ `requirements/setup.lock.txt`, qua HTTPS với TLS được giữ nguyên |
| Phiên bản dependencies | 49/49 gói khớp chính xác file lock |
| `pip check` | `No broken requirements found.` |
| Import thư viện | 13 module chính import thành công |
| Bốn tài liệu đã duyệt | Đối chiếu với nguồn: chỉ đổi đường dẫn Unity và căn khoảng trắng ở dòng cấu trúc README |
| Rà soát đường dẫn cũ | Không còn tên thư mục cũ hoặc đường dẫn cnm ngoài nhật ký chuyển dự án này; không tìm trong env, `.git` và `.venv` |
| Mở bản đích trong Unity, Console, Play/Stop | Chưa kiểm tra; chờ người dùng mở project |
| Game, model, cloud, AR, Docker và các bản build | Chưa kiểm tra trong bước B |

Kiểm tra import chỉ xác minh thư viện Python; không phải kết quả AI, API game hay cloud. Không chạy công cụ ghi đè các báo cáo có sẵn trong `evidence/`.

File env được sao chép bằng robocopy; không mở hoặc in giá trị bí mật. Không sửa `.gitignore` vì quy tắc hiện có đã bỏ qua env và venv. Không sửa `Library/` hay package Unity.

### File và thư mục đã thay đổi ở bản đích

- Sao chép dự án nguồn vào đích, gồm `.git` và các file ẩn theo phạm vi trên.
- Đổi tên thư mục `Cuối Kỳ/` thành `unity/`.
- Tạo `.venv/` mới, được Git bỏ qua.
- Sửa `README.md`, `docs/00_ENVIRONMENT.md`, `docs/01_PROTOTYPE_REVIEW.md`, `docs/03_WINDOWS_SETUP.md`: chỉ cập nhật tên thư mục Unity thành `unity`, theo phê duyệt riêng của người dùng.
- Tạo mới `docs/PROGRESS.md` để ghi lại kết quả và điểm tiếp tục.
- Các tệp trong backend, ml, tools và `.gitignore` không cần sửa đường dẫn trong bước B.

### Người dùng làm tiếp

1. Mở Unity Hub → Projects → Add project from disk.
2. Chọn `C:\Users\Bao\Downloads\runebound\unity`.
3. Mở bằng Unity **6000.6.3f1**; báo lại kết quả mở project.
4. Nhắn **tiếp tục** để bắt đầu bước C; bước C cần báo cáo khảo sát và chờ duyệt trước khi code.

Ghi chú bàn giao: hiện chưa có `reference/` ở bản đích. Bản HTML cũ vẫn ở `unity/runebound_demo_with_menu.html`; chưa tự chuyển hoặc tạo các file tham chiếu còn thiếu. Tài liệu M0 sao chép từ nguồn vẫn mô tả kế hoạch cũ, chưa được sửa nội dung ngoài bốn đường dẫn đã duyệt.

### Kiểm tra lại khi cần

Chạy tại thư mục gốc bản đích:

```powershell
git check-ignore .env.mysql.local
git log --all --oneline -- .env.mysql.local
& .\.venv\Scripts\python.exe --version
& .\.venv\Scripts\python.exe -m pip check
```

### Commit đề xuất — chưa chạy

Nguồn chưa có commit, nên lệnh dưới đây sẽ tạo commit đầu tiên sau khi người dùng xem xét:

```powershell
git add -- .gitattributes .gitignore .env.mysql.example README.md backend docs ml requirements tools unity
git commit -m "chore: migrate Runebound project to standalone workspace"
```

Không thêm `.env.mysql.local`, `.venv` hoặc `evidence/local` vào commit.

## Cập nhật hiện tại — Ngày 1, 06/12/2026

- Người dùng đã duyệt kế hoạch Ngày 1, chiều cao tham chiếu 720 px và ghi chú tài liệu M0; xem `08_PROJECT_SURVEY.md`, `09_DAY1_PLAN.md`.
- Reference đã đầy đủ, là chuẩn chỉ đọc. Bản HTML cũ không dùng đối chiếu.
- Toolchain đã kiểm tra lại ngoài sandbox: Docker Desktop/Engine/Compose và Unity 6000.6.3f1, SDK/NDK/JDK có đủ; xem `10_DAY1_ENVIRONMENT.md`.
- Đã kết nối MCP trực tiếp tới server loopback hiện có và xác nhận đúng project runebound/unity. Đã tạo `tools/unity_mcp.py`, không lưu session-token ra file.
- Đã thêm AR Foundation 6.6.2, ARCore 6.6.2 và AI Inference 2.6.1. XR Android có một loader, ARCore Optional, HTTP chỉ DevelopmentOnly.
- Pipeline `ml/train_runes.py` đã chạy thật trên 30.000 ảnh, seed 42, split 24.000/3.000/3.000. Test accuracy 92,5667%; ONNX checker/parity 30/30 đạt, logits max error 1,91e-6. Artifact: `ml/artifacts/train-20261206T032500091561Z/`; model đã đưa vào `unity/Assets/_Runebound/Models/runes.onnx`. Unity Editor so khớp 6/6 mẫu; Android thật chưa kiểm tra.
- Lỗi đọc tài liệu phụ của skill bị thiếu đã được người dùng cho phép bỏ qua. A.8 được điều chỉnh: tự xử lý lỗi vô hại/compile trong phạm vi; dừng ở các rủi ro người dùng đã liệt kê hoặc cùng lỗi sửa ba lần chưa được.
- Không tạo cloud/tunnel/firewall. POCO X4 GT chưa thể nối theo xác nhận cuối; các bài thử trên thiết bị giữ trạng thái chưa kiểm tra.
- Trạng thái nghiệm thu hiện tại và cách demo nằm trong `checklist.md`.

## Checkpoint CLI và Unity MCP — 06/12/2026

Lượt tiếp tục này chỉ dùng CLI và Unity MCP, không dùng Computer Use. Đã thực hiện đúng thứ tự backend → MySQL → kiểm tra APK.

| Mục người dùng yêu cầu | Trạng thái | Kết quả thật |
| --- | --- | --- |
| Backend/test treo | Đạt | Xác định sandbox chặn socketpair của event loop trước khi app chạy. Đã thêm timeout test/WS; hồi quy 16 passed, 1 warning trong 1,14s |
| MySQL local | Đạt | Hai container project riêng running/healthy; MySQL không publish cổng; backend 127.0.0.1:8000. TLS1.3 và verify certificate/hostname bật; ghi/đọc API+SQL, retry cùng ID chỉ có 1 dòng |
| APK | Đạt về build/file | Build Succeeded, 0 errors, 361 warnings; file 54.752.108 byte, có ARCore ARM64, ZIP và chữ ký APK v2 đạt |
| AR/ONNX trên điện thoại | Chưa kiểm tra | Cần POCO X4 GT thật; không suy ra đạt từ build hoặc Editor |
| Hai Unity PC / Android–PC Wi-Fi | Chưa đạt / chưa kiểm tra | Chưa có bài thử hai client Unity; backend unit tests không thay thế bài thử này |

APK: `C:\Users\Bao\Downloads\runebound\builds\Android\Runebound-Day1-AR.apk`.

Báo cáo chi tiết: `11_DAY1_BACKEND_CHECKS.md`, `12_DAY1_MYSQL_LOCAL.md`, `13_DAY1_APK_CHECKS.md`.

Bằng chứng thật:

- Backend: `evidence/local/backend-tests-final-20261206T045949821Z.log`.
- MySQL: `evidence/local/mysql-local-probe-20261206T045414701174Z.json`; record test ID `0332870c-1ddd-4f79-a0c6-2b84719a9a83` được giữ nguyên. Đây không phải trận gameplay hoặc cloud.
- APK: `evidence/local/apk-build-report-20261206T045645682Z.log`; SHA-256 `11EB5EE9004EBB5368E19E4E7771EDFE15DC190E129CEF340FE44FFAE1F0441D`.

Credential và chứng chỉ riêng đã được người dùng duyệt. Đã xác nhận Git ignore trước khi tạo; không đọc/sửa `.env.mysql.local` hoặc in giá trị bí mật. Bộ TLS đầu thiếu AKI nên bị Python/OpenSSL từ chối; đã tạo bộ đúng trong `.cache/mysql-tls/v2`, giữ file cũ/credential, không nới TLS. Không cài cert vào Windows, không mở firewall/tunnel/cloud, không đụng container/volume khác. Các thao tác Docker chỉ áp dụng project `runebound-day1`.

File thay đổi chính trong checkpoint: `backend/main.py`, `backend/database.py`, `backend/tests/`, `docker-compose.yml`, `tools/run_backend_tests.py`, `tools/Prepare-DockerLocal.py`, `tools/Test-LocalDatabase.py`, các báo cáo 11–13, `checklist.md`, `PROGRESS.md`. Các file bí mật/cache được Git bỏ qua. Không sửa file reference hoặc HTML cũ.

Chưa tự commit. Repository vẫn chưa có commit đầu tiên. Có thể gộp source Ngày 1 và bản chuyển dự án thành commit đầu tiên sau khi người dùng xem xét:

```powershell
git add -- .gitattributes .gitignore .dockerignore .env.mysql.example .env.docker.example README.md backend docker-compose.yml docs requirements tools ml/README.md ml/train_runes.py ml/data/raw/.gitkeep ml/data/processed/.gitkeep ml/artifacts/.gitkeep unity reference
git commit -m "feat: add Day 1 backend, MySQL TLS and AR lab"
```

Không thêm `.env.docker.local`, `.env.mysql.local`, `.cache`, `.venv`, `evidence/local` hoặc build output. Các commit tách nhỏ theo từng mục được đề xuất trong các báo cáo chi tiết. Ngày 1 chưa nghiệm thu đầy đủ cho tới khi các bài thử Unity multiplayer và thiết bị thật hoàn tất.

## Checkpoint sửa lỗi thiết bị Ngày 1 — 06/12/2026

Lượt này chỉ dùng CLI và Unity MCP. Base Git hiện có là `032636b`; chưa stage hoặc commit bản sửa. Không phát triển gameplay Ngày 2.

Người dùng đã thử APK cũ trên POCO X4 GT / Android 13: deployment/runtime/fallback đạt; ONNX đủ 6 lớp có 10/10 prediction và parity PASS, max error 2.86102295E-06. AR initialization lỗi, sân magenta và Enhanced Touch exception đã có bằng chứng trong log UTF-16 gốc. Những kết quả cũ này không được dùng làm PASS cho APK mới.

| Mục | Trạng thái hiện tại | Bằng chứng / giới hạn |
| --- | --- | --- |
| ARCore registration và thứ tự khởi tạo | Đạt về code/artifact; chờ thiết bị | APK mới có 11 callback ARCore, APK cũ 0; thêm link.xml, XR manual trước availability, log state/loader/permission và fallback có lý do |
| Input System / Enhanced Touch | Đạt cấu hình và lifecycle test; chờ thiết bị | Dynamic Input; App UI EditorOnly, callback player giảm 3→0; hotplug/Enable/Disable đạt trong Editor. Click UI giả lập chưa xác nhận, không ghi PASS |
| Rendering | Đạt Editor; chờ AR/fallback trên POCO | Gán URP Mobile thay Built-in, dùng URP Unlit; sân xanh/cổng vàng. Ảnh composited Portrait/Landscape đạt; 5/5 nút trong viewport |
| ONNX hồi quy | Đạt Editor, 6/6 | Giữ model/bitmap/preprocessing/inference/training script; max logit error 2.86102295E-06; APK mới chưa chạy trên POCO |
| Automated tests | Đạt | 11 passed, 0 failed/skipped trong 1,657 giây; Console lượt Play cuối có 0 error |
| Build APK mới | Đạt | Succeeded, 0 errors, 354 warnings; hoàn tất 13:29:06, 1.311,19 giây; IL2CPP ARM64 |
| APK integrity/signature | Đạt | 54.328.543 byte / 51,81 MiB; ZIP CRC đạt; APK v2 signature đạt; CAMERA + ARCore Optional, SDK 26/36 |
| AssetPackManager / Low Memory | Đã phân tích log cũ; chờ bản sửa trên máy | App cũ tiếp tục chạy 10 lượt ONNX sau AssetPackManager exception; lowmemorykiller dừng app nền, không thấy kill PID Unity 22718. Không kết luận hết rủi ro RAM |
| Kiểm thử thiết bị bản sửa | Chưa kiểm tra | ADB không có thiết bị ở lượt kiểm tra; chưa tự cài APK hay đánh dấu AR PASS |

APK bàn giao: `C:\Users\Bao\Downloads\runebound\builds\Android\Runebound-Day1-Fix.apk`.

SHA-256: `09f66621565191b78424ac889fd5cd63ea0b2ddf7688a9dc3370db97623b1c8e`.

RCA, danh sách file/cấu hình và commit đề xuất: `14_DAY1_DEVICE_FIX_RCA.md`. Cách cài giữ dữ liệu, thử quyền camera/plane/anchor/input/render/xoay/ONNX và thu log: `15_DAY1_DEVICE_RETEST.md`.

Bằng chứng cục bộ: `evidence/local/day1-fix-latest-build-report.json`, `day1-fix-build-warnings.json`, `day1-fix-editor-tests-isolated.json`, `apk-device-fix-20261206T080352257833Z.json`; ảnh tại `unity/Logs/Day1Fix/`. Metadata APK cũ FAIL và APK sửa PASS cùng một công cụ kiểm tra. Job MCP hết hạn sau phiên Editor mới được xử lý bằng BuildReport lưu trên đĩa và artifact thực.

Đã bảo toàn reference, HTML cũ, log thiết bị gốc và 28 file backend/model/pipeline/package có hash đối chiếu. Không nâng package, cài phần mềm, dùng Administrator, mở firewall/tunnel/cổng public, tạo cloud hoặc thay credential. Một lần đọc log Unity chung có token đăng nhập trong đầu ra công cụ đã được báo với người dùng; token không được dùng hoặc chép vào tài liệu, và các lần đọc sau chỉ trích dòng build/compile đã lọc.

Lỗi compile tạm CS0200 khi triển khai đã sửa; test clone không còn ghi trạng thái ONNX vào scene đóng gói. Ảnh async thiếu/cắt UI được kiểm tra lại bằng ảnh composited cuối frame. Cảnh báo shader/package còn lại đã ghi rõ; không che exception để giả lập thành công.

Commit đề xuất: `fix: repair Day 1 ARCore startup, input and rendering`. Chưa chạy git add/commit/push. Ngày 1 vẫn chưa nghiệm thu AR thật hoặc Unity multiplayer; cần bằng chứng thử APK sửa trên POCO theo báo cáo 15.
