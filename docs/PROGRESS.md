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

## Cập nhật hiện tại — Ngày 1–3, 06/12/2026

- Người dùng đã duyệt kế hoạch Ngày 1–3, chiều cao tham chiếu 720 px và ghi chú tài liệu M0; xem `08_PROJECT_SURVEY.md`, `09_DAY1_PLAN.md`.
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

Chưa tự commit. Repository vẫn chưa có commit đầu tiên. Có thể gộp source Ngày 1–3 và bản chuyển dự án thành commit đầu tiên sau khi người dùng xem xét:

```powershell
git add -- .gitattributes .gitignore .dockerignore .env.mysql.example .env.docker.example README.md backend docker-compose.yml docs requirements tools ml/README.md ml/train_runes.py ml/data/raw/.gitkeep ml/data/processed/.gitkeep ml/artifacts/.gitkeep unity reference
git commit -m "feat: add Ngày 1–3 backend, MySQL TLS and AR lab"
```

Không thêm `.env.docker.local`, `.env.mysql.local`, `.cache`, `.venv`, `evidence/local` hoặc build output. Các commit tách nhỏ theo từng mục được đề xuất trong các báo cáo chi tiết. Ngày 1–3 chưa nghiệm thu đầy đủ cho tới khi các bài thử Unity multiplayer và thiết bị thật hoàn tất.

## Checkpoint sửa lỗi thiết bị Ngày 1–3 — 06/12/2026

Lượt này chỉ dùng CLI và Unity MCP. Base Git hiện có là `032636b`; chưa stage hoặc commit bản sửa. Không phát triển gameplay Ngày 4–7.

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

Commit đề xuất: `fix: repair Day 1 ARCore startup, input and rendering`. Chưa chạy git add/commit/push. Ngày 1–3 vẫn chưa nghiệm thu AR thật hoặc Unity multiplayer; cần bằng chứng thử APK sửa trên POCO theo báo cáo 15.

## Checkpoint Unity PC multiplayer và đề xuất LAN — 06/12/2026

Trạng thái dưới đây thay cập nhật multiplayer còn chờ ở các checkpoint trước. Chỉ dùng CLI và Unity MCP; không đọc Editor.log nguyên bản. Base Git hiện tại `defe09f` đã có scene/source NetworkLab và phương án LAN; lượt này chốt lỗi phép xác minh shot, build và kết quả thật.

| Mục được yêu cầu | Trạng thái | Kết quả / giới hạn |
| --- | --- | --- |
| Hai client Unity PC vào chung phòng theo reference | Đạt lab giao thức | Hai WindowsPlayer headless trên cùng một PC, PID 14652/9804; room NF2A4D00E; ready, 2 spawn, 15 snapshot gửi/nhận, shot đủ stroke/điểm/màu/target, end win=true và left đạt. Snapshot và marker/ngoại suy khớp |
| Regression và tình huống lỗi mạng | Đạt tự động | 38/38 EditMode, 0 failed/skipped, 1,715s; giữ 6/6 mẫu ONNX. 4/4 integration case: exchange, duplicate role full, disconnect left và endpoint không truy cập được |
| Build Windows cuối | Đạt | Succeeded, x64 Mono2x development, 0 errors/1 warning; 22,405s, hoàn tất 16:03:37 Asia/Saigon. File `builds/Windows/Day1NetworkLab-Final/Runebound-Day1-Net.exe`; cần cả thư mục player, tổng 197.768.998 byte |
| Đề xuất Android–PC Wi-Fi | Đạt tài liệu; chưa kiểm tra thiết bị | IP khảo sát 192.168.1.205/profile Public. Base backend vẫn 127.0.0.1:8000, MySQL không publish. LAN override opt-in chỉ IP Wi-Fi; client WS chỉ Editor/development, release WSS. Chưa áp dụng binding/profile/firewall |
| UI bằng tay/hai máy vật lý/Android–PC/AR | Chưa kiểm tra trong lượt này | Không suy ra PASS từ hai tiến trình headless; cần NetworkLab development APK riêng, APK AR hiện có chưa chứa scene mạng |
| Checklist | Đã cập nhật | `checklist.md` tách rõ build/test thật và phần chờ thiết bị/gameplay |

Evidence cuối: `evidence/local/day1-network-editmode-tests-final.json`, `day1-network-final-build-job.json`, `day1-network-final-build-report.json`, `unity-multiplayer-20261206T090420057537Z/summary.json` và JSON/log riêng player. Backend healthy, rooms=0 trước/sau; không ghi record trận cho bài thử này. Player log chỉ lọc dòng lỗi/exception; không thấy lỗi ngoài kỳ vọng.

Lượt player đầu `unity-multiplayer-20261206T085432352614Z` được giữ nguyên với kết quả FAIL. Backend chuyển JSON 0 thành 0.0, làm `JToken.DeepEquals` phân biệt loại token; không phải mất shot. Đã sửa phép kiểm tra thành so giá trị số chính xác và vẫn so mọi tọa độ, số stroke/điểm, màu và target; test từ chối thay dữ liệu vẫn đạt. Rebuild vào thư mục mới rồi chạy lại đủ bốn case PASS; không sửa server/reference để làm test đạt.

Cảnh báo build cuối: URP `_AdditionalShadowParams` vượt array cũ 256/32, đề nghị restart Editor. Không có lỗi build; chưa nghiệm thu hình ảnh/shadow từ headless. Cả hai player báo cùng 1422×693, nên không đánh dấu hai độ phân giải cửa sổ thật đã đạt.

Chi tiết PC và cách mở hai cửa sổ/tái chạy test: `16_DAY1_UNITY_MULTIPLAYER.md`. Đề xuất bind LAN, rule giới hạn TCP 8000/LocalAddress/Private/địa chỉ POCO hoặc LocalSubnet và rollback: `17_DAY1_LAN_DEVELOPMENT_PLAN.md`. Phải hỏi trước khi đổi profile, bind LAN, mở firewall hoặc cần Administrator; chưa thực hiện. Chưa tạo cloud/tunnel hoặc đổi router.

File sửa trong lượt chốt: `RoomProtocol.cs`, `Day1NetworkProbe.cs`, `RoomProtocolTests.cs`, các báo cáo 16, checklist và PROGRESS. Các metadata performance test bị test runner dọn đã được khôi phục từ HEAD chỉ khi file còn thiếu, không để lại xóa ngoài phạm vi. Reference, HTML cũ, model/training/inference và package manifest/lock không đổi so với HEAD; APK AR giữ hash `09f66621565191b78424ac889fd5cd63ea0b2ddf7688a9dc3370db97623b1c8e`.

Commit đề xuất: `fix: validate Unity room synchronization and JSON numeric parity`. Chưa stage/commit/push; không đưa build output hoặc evidence/local vào Git. Ngày 1–3 vẫn chờ nghiệm thu APK sửa trên POCO và các tiêu chí thiết bị/AR nêu trong checklist.

## Checkpoint NetworkLab DEV và hướng dẫn USB — 06/12/2026

Đã thực hiện phần không cần điện thoại theo thứ tự mới: build APK development riêng, kiểm tra artifact/cấu hình, chuẩn bị USB reverse trước LAN và hướng dẫn kiểm thử/dọn dẹp. Chỉ dùng CLI và Unity MCP. ADB lần cuối chưa nhận thiết bị; không tự đánh dấu kiểm thử điện thoại đạt.

| Mục | Trạng thái thật | Bằng chứng / giới hạn |
| --- | --- | --- |
| APK NetworkLab DEV | Đạt build/file | Succeeded, 0 errors/355 warnings, 1.033,769s; hoàn tất 16:42:18 Asia/Saigon. File `builds/Android/Development/Runebound-NetworkLab-DEV.apk`, 54.485.920 byte / 51,96 MiB |
| Tách bản dev | Đạt cấu hình/artifact | Tên Runebound NetworkLab DEV, package `com.runebound.sketchdefense.networklab.dev`, debuggable, IL2CPP ARM64, scene NetworkLab; cài song song bản AR; bản dev dùng LandscapeLeft |
| Kiểm tra APK tự động | Đạt | ZIP CRC/chữ ký v2, INTERNET, ARM64 IL2CPP và diagnostic initializer đạt; min/target SDK 26/36 |
| Regression Editor | Đạt | 38/38, 0 failed/skipped, 2,055s, gồm 6 mẫu ONNX; không thay kiểm thử trên điện thoại |
| USB reverse / WS / UI trên POCO | Chưa kiểm tra | ADB không có thiết bị; chưa cài APK hoặc tạo reverse. Hướng dẫn đã có lệnh no-rebind, hai vai và tiêu chí thật |
| Android cleartext | Đã kiểm tra manifest; runtime còn chờ | Không có usesCleartextTraffic/NSC trong APK. Chưa kết luận ClientWebSocket bị chặn hoặc đã thông; diagnostic policy và NSC dev có điều kiện trong báo cáo 18 |
| LAN/profile/firewall | Chưa thực hiện | WiFi/index 6 vẫn Public, backend healthy 127.0.0.1:8000, MySQL không publish. Chỉ xét LAN nếu USB không đủ; hỏi riêng trước đổi profile và riêng trước rule TCP 8000/LocalSubnet/LocalAddress LAN chính xác |
| Hướng dẫn và dọn dẹp | Đã ghi tài liệu | Báo cáo 18 hướng dẫn USB từng bước và tắt reverse; báo cáo 17 có xóa đúng rule, trả binding loopback, khôi phục profile theo snapshot trước thay đổi. Nhắc người dùng chạy dọn sau thử |

SHA-256 APK DEV: `b748f937fad2835cedc674665a576bf6565e79b3acf80206bce010a15756cb52`.

Evidence: `evidence/local/networklab-android-dev-build-20261206T0925048575476Z.json`, `networklab-dev-apk-20261206T094221966284Z.json`, `networklab-android-dev-editmode-tests.json`, `networklab-restored-project-settings.json`. BuildSummary totalSize bao gồm đầu ra build khác; dung lượng APK nêu trên lấy trực tiếp từ file, không dùng totalSize làm kích thước APK.

Sửa orchestration: MCP reconnect sau đổi platform; callback delayCall chờ Inspector được hủy, thay callback Editor update một lần rồi mới build thật. Builder đã thêm khôi phục preloaded assets và SaveAssets để lưu tên/package/orientation gốc ra đĩa. Đã flush cấu hình main và đối chiếu ProjectSettings.asset khớp HEAD; không cần đổi byte/rebuild APK cho bản sửa Editor-only này. Một snippet kiểm tra sai namespace UIOrientation được sửa trước khi thực thi mutation.

Canvas NetworkLab giữ chiều cao 720 thay vì scale trung bình để tránh cắt thống kê trên landscape rộng; UI/render trên POCO vẫn chờ kiểm tra. 355 cảnh báo gồm 353 shader/keyword, cảnh báo asset test ARCore trong package cache bị Unity thay đổi, và UAC0009 về DEVELOPMENT_BUILD deprecated. Diagnostic có trong APK đã xác minh; chưa nâng/sửa package hoặc suy ra không có lỗi runtime.

Đã lưu bản sao cache URP phát sinh trước khi phục hồi đúng hai trường prefilter về HEAD; phục hồi metadata test bị Unity dọn, không để lại xóa ngoài phạm vi. Reference, HTML cũ, model/training/inference, manifest/package lock và APK AR Fix được bảo toàn; APK AR giữ hash `09f66621565191b78424ac889fd5cd63ea0b2ddf7688a9dc3370db97623b1c8e`. Không cài phần mềm hoặc dùng quyền Administrator; không mở firewall/tunnel/cloud hay thay credential.

File thêm/sửa chính: Editor NetworkLabDevelopmentBuild, runtime NetworkLabDevelopmentDiagnostics, scene/builder CanvasScaler, tools verify_networklab_dev_apk/plan_lan_development, báo cáo 17–18, checklist, PROGRESS. Commit đề xuất: `feat: add isolated NetworkLab dev APK and USB test guide`. Chưa stage/commit/push; người dùng sẽ làm bài thử USB trong báo cáo 18 và báo kết quả.

## Checkpoint nghiệm thu USB thực tế và RCA — 06/12/2026

Người dùng đã hoàn tất kiểm thử NetworkLab DEV giữa Windows và POCO X4 GT / Android 13 qua ADB Reverse USB. Cập nhật này thay trạng thái “chưa có thiết bị/chưa thử USB” của checkpoint trước; các số liệu build/Editor cũ giữ làm lịch sử.

| Mục | Kết quả thực tế / nguồn |
| --- | --- |
| Điều kiện chuẩn bị | Người dùng xác nhận ADB Connection, health backend ok=True/database_configured=True, cài DEV sau xử lý Install via USB, reverse tcp:8000 tcp:8000 và HTTP health điện thoại đều PASS |
| USB01 PC def / POCO att | **PASS 8/8**, thủ công do người dùng |
| USB02 POCO def / PC att | **PASS 8/8**, thủ công do người dùng |
| USB03 Left | **PASS 5/5**, thủ công do người dùng |
| USB04 Full / Duplicate Role | **PASS 5/5**, thủ công do người dùng |
| Tổng chức năng NetworkLab USB | **PASS 26/26**; spawn, snapshot, shot counter/rendering, end và rời phòng hoạt động đúng. Không cộng các điều kiện chuẩn bị vào con số 26 |
| Android policy/runtime | Log xác nhận development=True, internet=True, cleartext_default=False và cleartext_127.0.0.1=False; WS hai chiều vẫn đạt theo người dùng. Không có bằng chứng cần đổi policy/NSC/Manifest |
| Dọn reverse | Người dùng xác nhận đã tắt sau thử; không tự tạo lại mapping để đọc/phân tích log |
| Gameplay/AR/Wi-Fi/WSS/cloud | Không được nghiệm thu bằng kết quả USB; giữ các gate còn chờ trong checklist |

Đã đọc toàn bộ `evidence/local/networklab-phone-20261206-171214763.log`: UTF-16 BOM, 2.274 byte, SHA-256 `100c7dd9ead04b82ef93d9cd81430fcd613585272ea3cebdf2856dd00714a4f2`. Cùng PID 9159 có một AssetPackManager ClassNotFoundException lúc 16:58:24.519, NetDev diagnostic 16:58:27.553 và một leave_ObjectDisposedException lúc 17:08:59.013. Log đã lọc không đủ tái dựng 26 bước hoặc xác minh thao tác dọn reverse độc lập; kết quả thủ công và cleanup được ghi đúng là do người dùng xác nhận.

RCA ưu tiên WebSocket: P2/trung bình đề xuất. LeaveButton ghi đúng prefix warning khi Disconnect/Leave ném lỗi. Source có receive task fire-and-forget, finally Abort trực tiếp socket dưới wrapper, close không phối hợp sender/receiver đang chạy, nhiều đường Dispose và không có closing task dùng chung. Mã IL2CPP sinh cho build xác nhận ClientWebSocket.Abort dẫn tới Dispose và CloseOutputAsync có guard ném ObjectDisposedException. Đây là cơ chế race có độ tin cậy cao; chưa xác định throw site/lịch event chính xác từ log hạn chế hoặc tái hiện bằng bài thử mới. Không kết luận đơn giản double Dispose, không coi cảnh báo đã được sửa và không nuốt exception để giữ PASS.

AssetPackManager: P3/thấp trong baseline. Kiểm tra Java bytecode Unity PlayAssetDeliveryUnityWrapper cho thấy nó dò đúng lớp, bắt ClassNotFoundException rồi logError và return; phù hợp với log startup và app tiếp tục 26/26. Project không có lời gọi AssetPacks được tìm thấy và Gradle không khai báo Play delivery dependency được tìm kiếm. Không phải bằng chứng cần sửa mạng/WS; chưa tự thêm thư viện hoặc gán mã bug Unity cụ thể. Giữ known issue, đánh giá lại khi có nhu cầu PAD hoặc ảnh hưởng chức năng thực tế.

Đã cập nhật báo cáo 18 (kết quả thực, RCA, mức độ/ảnh hưởng, phương án và milestone), checklist và PROGRESS. Chỉ sửa ba tài liệu trong lượt này; không sửa source/test/ProjectSettings/Packages, không build hoặc chạy lại automated tests, không thay APK, cài dependency, đổi Manifest/cleartext/firewall/LAN/cloud hoặc triển khai. Không đọc Editor.log. APK baseline cục bộ vẫn SHA-256 `b748f937fad2835cedc674665a576bf6565e79b3acf80206bce010a15756cb52`.

Milestone đề xuất chờ duyệt: **M1 harden lifecycle NetworkLab** trong RoomSocket/Day1NetworkLab và test liên quan; close có owner/deadline, idempotent Leave, theo dõi receive task, ngăn callback cũ làm hỏng phiên mới, phân biệt đóng dự kiến với lỗi thật. Candidate PC/APK ở đường dẫn mới, hồi quy 38 Editor + 4 PC case + 26 tiêu chí thiết bị; thêm stress đóng/nối lại. **M2 nghiệm thu AR riêng theo báo cáo 15** trên APK AR Fix hiện có. Không phát triển gameplay Ngày 4–7 và chưa thực hiện hai milestone này.

Theo yêu cầu người dùng, chờ xác nhận trước khi sửa source, commit/push hoặc triển khai. Commit tài liệu chỉ là đề xuất: `docs: record USB device acceptance and lifecycle RCA`.

## Checkpoint Cloud Verification & Acceptance — 06/12/2026

Yêu cầu mới ưu tiên tiêu chí bắt buộc số 3 ngay trong Ngày 1–3: Cloud TLS + POST/GET thật + ảnh TEST-CLOUD trong quản trị. Việc xác minh dịch vụ Cloud hiện có và ghi bản thử được người dùng yêu cầu; không tạo cluster/tài nguyên tính phí, mở tunnel/firewall/LAN, đổi baseline hoặc triển khai. Các kế hoạch lịch sử chưa làm Cloud không dùng thay trạng thái hiện tại.

Đã đọc backend/schema/API, Compose, tài liệu/evidence Ngày 1–3 và metadata cấu hình có che secret. `.env.mysql.local` tồn tại, Git ignore, các trường bắt buộc có giá trị, endpoint thuộc TiDB Cloud. Backend không tự load dotenv; runner kiểm chứng nạp file vào environment của chính nó. Docker 8000 vẫn dùng MYSQL_HOST=mysql/CA Docker local và không tự dùng file Cloud. Không tiết lộ hoặc sửa giá trị credential.

Kết nối thật đạt: server `8.0.11-TiDB-v8.5.3-serverless`, TLSv1.3/TLS_AES_128_GCM_SHA256, CERT_REQUIRED và check_hostname=True, chọn đúng schema, SELECT 1 thành công. `MYSQL_SSL_CA` không đặt riêng nên dùng system trust; không tắt xác minh hoặc cài cert. Evidence: `evidence/local/cloud/20261206T103302605740Z/preflight.json`.

Đã thử API HTTP thật trên loopback port riêng từ source `backend.main.create_app` và Database hiện có, không mock DB/TestClient và không đổi container baseline. Precheck lần đầu bị OperationalError2013 trước POST/DDL; retry SELECT có giới hạn đạt, không đổi timeout. Hai lượt API tiếp theo có TLS và health 200/database_configured=True nhưng POST trả **503**. Instrumentation chỉ trong runner tạm xác định driver **1142, CREATE denied**. Chưa có GET đối chiếu hoặc persistence thành công; không đánh dấu PASS từ health.

SHOW GRANTS được xử lý trong bộ nhớ, chỉ lưu tên quyền: SELECT/INSERT/UPDATE/DELETE/USAGE trên schema cấu hình, thiếu CREATE; bảng matches chưa hiện hữu. Không GRANT, DROP, ALTER, DELETE hay UPDATE dữ liệu. Đã dừng thử ghi và hỏi người dùng thao tác quản trị thay vì thử lại vô hạn. SQL `cloud-bootstrap-matches.sql` sinh từ model hiện tại, chỉ CREATE TABLE IF NOT EXISTS với PK/index; đề xuất admin tạo bảng một lần, không cần mở rộng quyền app.

Evidence giữ cả FAIL: `api-cloud-20261206T103854950961Z.json`, `api-cloud-20261206T104137421209Z.json`, `api-cloud-20261206T104307465406Z.json`, `permissions.json` trong cùng thư mục Cloud. Runner tạm `.cache/cloud-acceptance-20261206.py` được Git ignore; không sửa source/backend/schema code. UUID marker dự kiến `788f1d04-366f-58c8-9843-2d128c9939a5`, room TEST-CLOUD — chưa phải record đã được xác minh tồn tại. Runner kiểm tra trước POST/reuse UUID và dự kiến fresh-process SELECT sau khi API đạt.

Trạng thái trước bootstrap của người dùng: Cloud Configuration PENDING (schema bootstrap), TLS PASS, POST FAIL503/1142, GET PENDING, TEST-CLOUD Persistence PENDING, Admin Screenshot PENDING. Hướng dẫn chọn đúng cluster/database, bootstrap, truy vấn theo UUID và lưu ảnh đã che tại `evidence/local/cloud/TEST-CLOUD-admin-redacted.png` nằm trong `19_DAY1_CLOUD_ACCEPTANCE.md`. Chỉ đánh dấu ảnh PASS sau khi có và đã xem ảnh thật.

Đối chiếu Ngày 1–3: môi trường/build/ML/local backend và 4 PC case/26 USB criteria vẫn đạt trong phạm vi đã ghi. ONNX phone cũ đạt; APK AR Fix còn chờ kiểm thử AR/anchor/input/render/ONNX trên thiết bị theo báo cáo 15. Blocker Cloud cụ thể là quyền CREATE; còn thiếu ảnh quản trị và gate AR/device. Leave P2/AssetPackManager P3 giữ nguyên RCA/đề xuất trước, không tự sửa nguồn hoặc phủ nhận USB PASS. Gameplay đầy đủ, WSS/4G và triển khai public không được suy ra đạt hoặc tự mở rộng phạm vi.

**Kết luận: Ngày 1–3 chưa đủ nghiệm thu, chưa xác nhận chuyển Ngày 4–7.** Chỉ cập nhật tài liệu 19, checklist, PROGRESS và evidence kiểm chứng; không commit/push. File prompt gốc không tìm thấy ở đường dẫn cũ; việc đối chiếu dựa trên kế hoạch 09 đã duyệt, checklist/evidence và yêu cầu hiện tại. Lỗi đọc thiếu tài liệu/quoting trước thực thi được xử lý trong phạm vi, không làm phát sinh thay đổi dữ liệu.

### Tiếp diễn sau bootstrap Cloud — hoàn tất 17:55:16, 06/12/2026

Người dùng xác nhận đã tạo `matches` trong database **runebound** và kiểm tra bằng SHOW CREATE TABLE, rồi yêu cầu tiếp tục. Đã chạy lại cùng runner/source, không đổi credential, TLS, timeout hoặc backend Docker. Tài khoản app giữ quyền DML, không cần được cấp CREATE sau khi bảng đã có.

**Kết quả tự động cuối PASS:** precheck xác nhận bảng có và marker count=0; POST `/api/runs` HTTP **201/created=true**, retry cùng UUID **200/created=false**; GET HTTP **200** khớp toàn bộ payload. Sau khi dừng backend loopback thử và dispose engine, tiến trình mới PID 23780 kết nối TLS mới tới TiDB, SELECT đúng record với **id_count=1, marker_count=1**. Không tạo trùng, không xóa record.

Record Cloud thật: id `788f1d04-366f-58c8-9843-2d128c9939a5`, room **TEST-CLOUD**, mode multiplayer, winner def, score 123, wave 1, gate_hp 100, duration_s 1.25, created_at `2026-12-06 10:55:11` UTC do backend ghi. Đây là bản ghi kiểm thử API, không phải một trận gameplay Unity đã hoàn tất.

Evidence cuối: `evidence/local/cloud/20261206T103302605740Z/api-cloud-20261206T105508606249Z.json`. TLSv1.3/TLS_AES_128_GCM_SHA256, certificate/hostname verified, peer public và server `8.0.11-TiDB-v8.5.3-serverless` được kiểm tra trên cả kết nối ban đầu và tiến trình độc lập. Không dùng SQLite/in-memory/MySQL local thay Cloud. Phiên backend thử loopback đã dừng; Docker 127.0.0.1:8000/MySQL local vẫn giữ nguyên.

Trạng thái cập nhật: **Cloud Configuration PASS, TLS PASS, POST PASS, GET PASS, TEST-CLOUD Persistence PASS, Admin Screenshot PENDING**. Lỗi 1142 được giải quyết bằng bootstrap của người dùng; giữ nguyên các evidence FAIL trước đó. Lượt cuối không cần retry kết nối. Đã hướng dẫn chụp SQL Editor có dòng TEST-CLOUD, che host/mật khẩu/connection string/tài khoản và lưu `evidence/local/cloud/TEST-CLOUD-admin-redacted.png`; chưa đánh dấu ảnh PASS khi chưa có ảnh thật.

Báo cáo 19 và checklist đã cập nhật theo kết quả cuối. **Ngày 1–3 vẫn chưa đủ nghiệm thu** vì ảnh Cloud bắt buộc còn thiếu và AR/device gate của APK Fix chưa được xác minh. Baseline USB 26/26 được bảo toàn; không tự thực hiện milestone sửa lifecycle hoặc phát triển gameplay Ngày 4–7. Chưa commit/push hoặc triển khai thêm.

Kiểm tra bảo toàn cuối: 142 file source/config/credential/artifact/log được đối chiếu hash, không thay đổi; diff source hiện có giữ nguyên. Evidence Cloud được kiểm tra không chứa host/password từ cấu hình; summary `acceptance-summary-20261206T110033026305Z.json` ghi đúng 5 PASS/ảnh PENDING. Không tìm thấy ảnh quản trị trong các evidence/project images hiện có; không dùng ảnh Editor AR hoặc confusion matrix thay bằng chứng TiDB.

### Nhận ảnh TiDB Cloud — 18:12:08, 06/12/2026

Người dùng cung cấp ảnh SQL Editor TiDB Cloud thật. Đã xem và đối chiếu: database runebound, bảng matches, một dòng UUID `788f1d04-366f-58c8-9843-2d128c9939a5`, room TEST-CLOUD, mode multiplayer, score 123, created_at `2026-12-06 10:55:11`, khớp JSON POST/GET và SQL persistence trước đó. **Admin Screenshot PASS; Cloud bắt buộc số 3 hoàn tất 6/6.** Không dùng ảnh để suy ra TLS riêng, AR hoặc gameplay đã đạt.

Đã copy ảnh gốc nguyên byte từ attachment tới `evidence/local/cloud/TEST-CLOUD-admin.png`, 1907×927, 321.660 byte, SHA-256 `5e215db2ad6c7d1271216d6d33df25a2b288479580649f1401b44a2d8f536a4f`. Không chỉnh sửa/crop/redact và không gọi ảnh gốc là đã redacted. Không thấy password hoặc connection string; thanh URL có định danh tổ chức/instance không phải credential, không chép các mã đó vào báo cáo. Ảnh được Git ignore/lưu nội bộ; có thể tạo bản che URL riêng trước khi công khai nếu cần.

Review và trạng thái 6/6: `evidence/local/cloud/20261206T103302605740Z/admin-screenshot-review-20261206T111208090287Z.json`. Giữ summary 5/6 cũ làm lịch sử, không ghi đè evidence. Lượt này không chạy lại kết nối/POST/GET, không thay dữ liệu Cloud, source, cấu hình hay APK; không commit/push.

Báo cáo 19/checklist đã cập nhật. **Task ảnh Cloud hoàn thành; Ngày 1–3 còn gate AR/device trên APK Fix theo báo cáo 15.** Baseline USB 26/26 giữ nguyên; Leave Room P2 tiếp tục theo dõi/chờ duyệt milestone sửa, AssetPackManager P3 không tự nâng thành blocker. Commit tài liệu chỉ đề xuất: `docs: accept TiDB Cloud verification with admin screenshot`.

### Nghiệm thu AR/device APK AR Fix — 23:35, 06/12/2026

Người dùng cắm POCO X4 GT qua USB. Đã cài đè `Runebound-Day1-Fix.apk` (SHA-256 `09f66621…623b1c8e`, `install -r` Success), khởi động lạnh và bắt log nền vào `evidence/local/Runebound-Day1-Fix-Device-Log-20261206.txt` (SHA-256 `df81ecd7…3dac`). Người dùng báo Task 1–4 PASS; log xác nhận ARCore-Session/SessionTracking, anchor_placed 5 lần, fallback camera_permission_denied, không lỗi input/exception app, URP Unlit supported, layout portrait/landscape, ONNX 6/6 lớp parity max 2,86e-6 và lưu ảnh 28×28. Không crash/ANR.

Giới hạn: phiên bền ~7 phút thay vì ~10 phút, người dùng chọn ghi nhận luôn. low_memory 48 lần trùng áp lực RAM toàn hệ thống, Unity allocated ổn định 62–72 MB, PSS ≈ 565 MiB. AssetPackManager P3 lặp lại ở mỗi lần khởi động.

**Kết luận: gate AR/device đã PASS; Ngày 1–3 đạt đủ các gate bắt buộc.** Chỉ cập nhật báo cáo 15, checklist, PROGRESS và thêm log evidence; không sửa source/APK/cấu hình, không commit/push. Commit tài liệu đề xuất: `docs: accept Day 1 AR Fix device test on POCO X4 GT`.

## Ngày 4–7 — Gameplay lõi offline (07/12/2026)

Người dùng duyệt bản nháp kế hoạch Ngày 4–7 và yêu cầu commit Ngày 1–3 trước. Ngày 1–3 commit `fa23fb2` trên nhánh `day1-acceptance`; Ngày 4–7 làm trên nhánh `day2-gameplay`.

Đã thêm luật chơi thuần C# (asmdef `Runebound.Gameplay`) port từ reference, rasterizer nét vẽ → 28×28 theo bố cục Quick Draw (thử bằng Python + onnxruntime trước: 6/6 hình mẫu nhận đúng), classifier ONNX, hiển thị quái/đạn trên ArenaRoot, menu/HUD/input runtime và scene `Day2Game` dựng từ bản sao Day1Lab. Lỗi Unity bỏ sót `GameController.cs` khỏi danh sách biên dịch (rsp không cập nhật dù đã reimport) được xử lý bằng cách đổi tên thành `MatchController.cs`.

Kiểm chứng: EditMode 60/60 PASS; Play mode Editor sân 3D chạy được vòng vẽ → nhận diện → bắn → hạ quái và vai thả quái. Công thức sát thương là giả định (xem `20_DAY2_GAMEPLAY.md`). Chưa chơi thật trên điện thoại; multiplayer trong trận và lưu kết quả lên backend để ngày sau.

### 08/12/2026 — Mô phỏng cân bằng, thử điện thoại, sửa collider

- Mô phỏng cân bằng ngoài Unity (`tools/balance_sim`, báo cáo `22_DAY2_BALANCE_SIM.md`): phòng thủ không thắng nổi 10 màn ở mọi cấu hình; sát thương phụ thuộc tốc độ vẽ; đấu bot lệch (dồn tier 9 luôn thắng). Luật khớp reference; chưa chỉnh, chờ quyết định.
- Thử APK trên POCO X4 GT (phải gỡ app AR Fix vì khác chữ ký): khởi động, AR, ra nền/quay lại, xoay màn hình đạt; phòng thủ Dễ thua màn 4, Khó thua màn 5; thả quái thắng bot Dễ.
- Sửa lỗi `SphereCollider/CapsuleCollider doesn't exist` (57 lần) bằng `link.xml`; APK `Runebound-Day2-Game-ColliderFix.apk` trên điện thoại 0 lỗi. Thêm `Day2AndroidBuild` để build từ dòng lệnh.
- Còn mở: vạch thẳng ngắn được nhận là Kiếm (spam được), cân bằng, công thức sát thương. Chi tiết `20_DAY2_GAMEPLAY.md`, checklist `21_DAY2_CHECKLIST.md`.

### 08/12/2026 — Cân bằng theo phản hồi chơi thật, mức Khó và quái khủng

- Sát thương `round(22 + 30c + 36·bonus)`; bỏ tăng HP/tốc độ theo màn, tier 0,4/màn, hồi cổng 25/màn; Dễ 0,7/0,7/1,2. Mức Dễ người chơi thật thắng 10/10, cổng 100 HP.
- Mức Khó: quái vào từ rìa xa (độ sâu ngẫu nhiên), cạnh trái và phải; 3 tier ngẫu nhiên, ×1,2 quái; quái khủng cuối màn 8/9/10 (2/3/4 con, Rồng Con 388 HP, Vua Kẹo 575 HP, to ×1,7, chậm, trừ 20 HP). Lần chơi cuối: thua màn 10, hạ 2/9 quái khủng. Người dùng chốt giữ mức này.
- Mô phỏng thêm hồ sơ người chơi theo log thật, lệnh `quick` và `waves`. EditMode 62/63 (test shader Ngày 1–3 chỉ fail ở batchmode). APK cuối `builds/Android/Runebound-Day2-Game-Boss2.apk`. Chi tiết `20_DAY2_GAMEPLAY.md`, `22_DAY2_BALANCE_SIM.md`.
- Còn mở: vạch thẳng ngắn = Kiếm, chế độ đấu với bot lệch, Tia chớp nhận kém.
- Lần 5 (08/12): chặn vạch thẳng = Kiếm bằng độ phức tạp tối thiểu 0,1 cho thưởng nhận diện. Cân bằng đấu với bot: giá quái 2/3/4/6/10, quái to phải thả xa cổng (`0,45 − 0,025·tier`), bot Dễ 26 dmg/1,6 s, Khó 40 dmg/0,85 s. Mô phỏng (`-- duel`): bot Dễ chỉ thắng người spam tier 0; bot Khó chỉ thua lối tier 9 + bầy tier 0 (60%). EditMode 64/65 (fail vẫn là test shader Ngày 1–3). APK `builds/Android/Runebound-Day2-Game-DuelBalance.apk` (SHA-256 `2ae71e6242ca7567…`), chơi thật: 4/4 vạch quẹt bị tính hình tự do; đấu bot Dễ đủ 120 s, bot thắng còn 20 HP.
- Chốt Ngày 4–7 (08/12): sửa lỗi chuyển AR → 3D (`ARAnchor.OnDisable` gọi manager đã tắt). APK `Runebound-Day2-Game-Final2.apk` thử 12 lần đặt sân, 8 lần Đặt lại, 8 lần sang 3D, 0 lỗi. Bạn chốt công thức sát thương, giữ ảnh hưởng tốc độ vẽ và cân bằng hiện tại. EditMode 64/65. Còn mở sang Ngày 8–9: phiên ≥ 10 phút, Tia chớp nhận yếu.

### 10/12/2026 — Ngày 8–9: multiplayer trong game

- pytest 22/22, EditMode 74/75 (test hỏng vẫn là test shader Ngày 1–3 chỉ hỏng ở batchmode). Backend Docker → TiDB Cloud: POST 201, gửi lại 200, GET đúng 1 bản ghi.
- Thêm chế độ tự chơi `-rb-match` và `tools/test_day3_match.py`: hai bản Windows thật đánh với nhau. Bốn kịch bản đạt: bên chống thắng (120 s, 1108 state), bên thả thắng, bên chống rời, bên thả rời. Mỗi trận có kết quả lưu đúng 1 bản ghi TiDB; rời phòng không có exception.
- Sửa lỗi P1: server đóng socket khi lượt thả đến sớm hơn lúc đủ năng lượng (do độ trễ mạng), làm hủy trận. Giờ server bỏ qua lượt đó, client online giữ dư 0,25 năng lượng.
- Build `Runebound-Day3-Win3`, `Runebound-Day3-Online2.apk`. Còn lại: thử điện thoại–PC qua USB, ảnh TiDB SQL Editor, người chơi thật bấm menu, các việc mang từ Ngày 4–7. Chi tiết `24_DAY3_MULTIPLAYER.md`.
- Điện thoại–PC qua USB (APK `Online2`): USB1 (điện thoại chống AR, bên thả thắng), USB2 (đổi vai, bên chống thắng 120 s), mỗi trận 1 bản ghi. Bạn phát hiện lỗi P1: một bên bấm Menu giữa trận thì bên kia vẫn chơi tiếp. Đổi luật: rời trận (nút Rời trận hoặc app xuống nền) bị xử thua, đối thủ được báo và thắng, bên ở lại lưu kết quả; server ping WebSocket 5 s. Tự chơi Windows 4/4, điện thoại–PC F1/F2 đạt. Build `Win4`, `Runebound-Day3-Online3.apk`.
- Sau commit `8eea7f1`: báo phòng đầy thành hộp thoại; trận không lưu được giữ trong `PlayerPrefs` và gửi lại khi mở game (`tools/test_day3_save.py` đạt); ảnh Trận gần đây; build `Win6`.
- Đóng Ngày 8–9: ảnh SQL Editor TiDB khớp API; nút Home giữa trận trên điện thoại (H1) bị xử thua, PC thắng và lưu. APK cuối `Runebound-Day3-Final.apk`. Chuyển sang Ngày 10–11: chơi ≥ 10 phút trên điện thoại, Tia chớp, đo FPS khi gửi state 10 Hz, `low_memory` thường xuyên.
- Cân bằng sau Ngày 8–9 (10/12): bạn thấy quái quá yếu khi bên chống spam. Trận 1v1 (online và đấu bot) máu quái ×1,5 (`GameRules.MonsterHpBoost`), sát thương bot ×1,5 (Dễ 39, Khó 60) để đấu bot giữ nguyên cân bằng (mô phỏng `duel 100` khớp trước khi sửa). Chế độ 10 màn giữ máu cũ: nếu tăng, mô phỏng Khó 0 % thắng với mọi kiểu người chơi (trước 65 % với người nhanh nhất). EditMode 74/75, 4/4 kịch bản multiplayer. Build `Win7`, `Runebound-Day3-HpBoost.apk` (SHA-256 `c9a3b6159f4dfdcc…`), chưa cài lên điện thoại.
- Dọn bản build (10/12): `builds/Android/Runebound-Latest.apk`, `builds/Windows/Runebound-Latest/` là bản duy nhất để chơi/demo; bản cũ chuyển vào `builds/_old/` (xem `builds/README.md`). Từ nay mỗi lần build mới thì bản trước vào `_old/`.

## Ngày 10–11 — bắt đầu đêm 10–11/12/2026

- Kế hoạch: `25_DAY4_PLAN.md`. Chuẩn so sánh là game của bạn người dùng (server cloud hiện 2 người chơi, vào phòng bằng mã, không cần chung Wi-Fi), nên server game trên cloud thành việc bắt buộc.
- Nhánh `day4-release`, chưa commit. Backend có `/status`, `/api/status`, `GET /api/rooms/{mã}`, đọc cổng `PORT`; pytest 25/25. Có `render.yaml`, chưa deploy.
- Unity có Tạo phòng / Vào bằng mã / Sao chép mã; EditMode 83/84 (fail cũ: shader Ngày 1–3). Bản Windows Latest mới, 4/4 kịch bản multiplayer đạt. Chưa build APK.
- Chờ người dùng: chọn nơi deploy, tạo repo GitHub và tài khoản Render, nhập biến TiDB trên dashboard.
- 11/12 sáng: repo private `chip16chip/runebound`; server Render `https://runebound-server.onrender.com` chạy image Docker, nối TiDB. Lưu trận, WSS hai người, `/status` 2 người chơi, 4/4 kịch bản Windows qua cloud đều đạt. Game mặc định nối cloud; APK và Windows Latest mới. Chưa thử điện thoại 4G.
- 11/12 00:46–00:52: điện thoại 4G (LTE, Wi-Fi tắt) với PC qua server Render, 3 trận vào bằng mã phòng, mỗi trận 1 bản ghi TiDB, `/status` hiện 2 người chơi (có ảnh). Bốn tiêu chí AR, Docker, Cloud, AI đều đã có bằng chứng thật. Chưa có phiên ≥ 10 phút.
