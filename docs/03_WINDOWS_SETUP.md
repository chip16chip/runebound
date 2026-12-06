# Setup Windows từ môi trường hiện tại

Chỉ làm **M0**. Các thao tác đăng nhập, UAC, khởi động lại Windows và cấp quyền trên điện thoại do người dùng thực hiện. Đọc kết quả đã kiểm tra trong `00_ENVIRONMENT.md` trước để tránh cài lại công cụ đã có.

## Checklist nhanh

- [x] Kiểm tra Windows, dung lượng, RAM, Git, Python, Unity và Android tools.
- [x] Tạo venv Python riêng và xác nhận pip hoạt động.
- [x] Cài Docker Desktop, mở Engine và chạy hello-world/Compose smoke test.
- [x] Giữ Editor 6000.6.3f1 và project hiện có.
- [x] Play/Stop không báo lỗi, theo xác nhận của người dùng.
- [x] Xác nhận MySQL80 đang chạy; dùng MySQL Server hiện có.
- [x] Đã cấu hình tài khoản MySQL của đồ án; Python đăng nhập/ghi đọc bảng tạm/rollback thành công (hướng dẫn 07).
- [ ] Cắm POCO X4 GT, cấp quyền USB debugging và đọc phiên bản Android.
- [ ] Xác nhận có thể cài Google Play Services for AR.
- [ ] Xác nhận có tài khoản GitHub, Render và MySQL Cloud Free (chưa cần deploy M0).
- [ ] Chạy script kiểm tra, gửi kết quả và xác nhận trước M1.

## 1. Windows, WSL2 và ảo hóa

**Khuyến nghị:** giữ WSL 2.6.3 đã có, WSL2 backend. [Hướng dẫn chính thức Microsoft](https://learn.microsoft.com/en-us/windows/wsl/install).

Kiểm tra trong PowerShell ngoài sandbox:

```powershell
wsl --version
wsl --status
wsl --list --verbose
```

Mong đợi: hiện version và `Default Version: 2`. Máy hiện đã có distro `docker-desktop` do Docker quản lý. Không bắt buộc cài Ubuntu riêng.

Nếu WSL báo cần cập nhật, mở PowerShell Administrator:

```powershell
wsl --update
wsl --set-default-version 2
```

Chỉ nếu máy khác chưa có WSL:

```powershell
wsl --install --no-distribution
```

Khởi động lại khi Windows yêu cầu, sau khi lưu công việc. Nếu muốn học Linux riêng, tùy chọn `wsl --install -d Ubuntu-24.04`, rồi tạo username/password Linux theo màn hình; không cần cho MVP.

Lỗi: `0x80370102`/virtualization unavailable → kiểm tra Task Manager → Performance → CPU → Virtualization, rồi bật Intel VT-x/AMD SVM trong BIOS nếu cần. Máy hiện báo có hypervisor; không tự thay BIOS chỉ vì một cờ CIM trả `False`. `E_ACCESSDENIED` trong công cụ sandbox → kiểm tra lại ở PowerShell của bạn trước khi sửa Windows.

## 2. Docker Desktop — đã cài và kiểm tra

Trên máy này, Docker CLI/Engine 29.9.2 và Compose v5.6.1 đã chạy hello-world thành công, exit 0. Container và network smoke test đã được dọn. Các bước dưới dành cho việc cài lại hoặc tái lập trên máy khác.

**Khuyến nghị:** bản **Stable Windows x86_64 hiện hành**, WSL2, Linux containers. [Tải và cài chính thức](https://docs.docker.com/desktop/setup/install/windows-install/).

1. Tải installer từ link trên, chọn Windows x86_64; máy này dùng Intel x64.
2. Cài theo hướng dẫn, chọn WSL2 backend nếu được hỏi; per-user mặc định phù hợp khi có lựa chọn.
3. Hoàn tất UAC/reboot nếu có, mở Docker Desktop, chờ Engine sẵn sàng.
4. Mở PowerShell mới, chạy các lệnh dưới.

```powershell
docker --version
docker compose version
docker info --format '{{.ServerVersion}}'
docker run --rm hello-world
```

Mong đợi: CLI và Compose có version, Engine trả version, container in `Hello from Docker!` và thoát mã 0. [Tổng quan Docker](https://docs.docker.com/get-started/get-docker/).

Kiểm tra Compose thật tại repo:

```powershell
docker compose -p runebound-m0 -f .\tools\compose.smoke.yml up --abort-on-container-exit --exit-code-from hello
docker compose -p runebound-m0 -f .\tools\compose.smoke.yml down
```

Smoke test chỉ chạy image hello-world, **chưa chứng minh backend Docker đạt tiêu chí**. Không dùng `down -v` trên database đồ án.

Lỗi: không tìm thấy docker → mở terminal mới; daemon/pipe unavailable → mở Desktop và chờ Engine; WSL outdated → cập nhật WSL; image pull lỗi → kiểm tra mạng/proxy trong Desktop. Ghi nguyên lỗi nếu vẫn thất bại. Không cần cài Docker Engine thứ hai trong Ubuntu.

## 3. Unity Hub và Editor

**Đã chốt:** Hub 3.21.0 và Editor **6000.6.3f1 Update**, dùng project đang có. Người dùng đã thử Play/Stop không lỗi. Không cần cài thêm 6.3 LTS. [Tải Unity/Hub](https://unity.com/download), [chính sách các dòng release](https://unity.com/releases/unity-6/support).

1. Mở Hub, đăng nhập Unity ID, kích hoạt license phù hợp với tài khoản của bạn.
2. Projects → mở thư mục `unity` bằng **6000.6.3f1**.
3. Windows/Android modules đã có; các bước dưới mô tả cách kiểm tra hoặc cài lại trên máy khác.
4. Giữ nguyên phiên bản hiện tại cho đồ án; không downgrade project để dùng LTS cũ hơn.

Xác minh: Hub hiện đúng Editor; mở project, mở SampleScene, Play rồi Stop. Mong đợi không có lỗi đỏ trong Console. Đây chỉ là thử Editor, chưa phải game RUNEBOUND.

Lỗi không thấy Editor: Hub → Installs → Locate, trỏ tới `C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Unity.exe`. License lỗi → xử lý tại Hub Licenses. Package resolve lỗi → ghi lỗi package và kiểm tra mạng; không xóa Library hoặc đổi package hàng loạt. Tài liệu release hiện có: [6000.6.3f1](https://unity.com/releases/editor/whats-new/6000.6.3f1).

## 4. Windows Build Support và Visual Studio

**MVP khuyến nghị:** Windows x86_64, Mono; IL2CPP không bắt buộc cho bản PC của đồ án. Đã thấy player Windows Mono trong Editor hiện tại.

Hub → Installs → bánh răng của **đúng Editor** → Add modules. Nếu muốn IL2CPP, chọn **Windows Build Support (IL2CPP)**; cài Visual Studio Community với **Game development with Unity**, **Desktop development with C++** và Windows SDK. [Visual Studio chính thức](https://visualstudio.microsoft.com/downloads/), [Unity Hub modules](https://docs.unity3d.com/hub/manual/AddModules.html).

Xác minh trong Editor: File → Build Profiles → Windows có thể chọn và không báo thiếu support. Với Mono, module có thể đã được cài cùng Editor, không cần cố tìm một ô riêng trong Hub. Chưa tạo bản build game ở M0.

Lỗi C++ toolchain khi build IL2CPP → Visual Studio Installer → Modify các workload phía trên; kiểm tra Windows SDK. Máy đã có VS 2022/2026 và workload liên quan; chưa cần cài lại.

## 5. Android Build Support, SDK, NDK, JDK

**Khuyến nghị:** dùng bộ tool đi kèm đúng Editor; không cài Android Studio hoặc đổi NDK/JDK toàn hệ thống nếu Unity đã có.

Hub → Installs → đúng Editor → Add modules → **Android Build Support** và hai mục con **Android SDK & NDK Tools**, **OpenJDK**. Trong Editor → Edit → Preferences → External Tools → dùng các đường dẫn cài cùng Unity. [Thiết lập Android chính thức](https://docs.unity3d.com/Manual/android-sdksetup.html).

Hiện tại với 6000.6.3f1, đã kiểm tra ADB 36.0.0, NDK 27.2.12479018, JDK 17.0.18. Dùng đúng toolchain đi kèm Editor này.

```powershell
$editorPath = 'C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor'
& "$editorPath\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" version
& "$editorPath\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\java.exe" -version
```

Mong đợi hai lệnh in version. Build Profiles có Android và chuyển được target. Lỗi SDK/NDK not found → kiểm tra External Tools và module đúng Editor; lỗi tải Gradle/SDK license → kiểm tra mạng và thông báo build, không tự nâng Gradle bằng bản bất kỳ. Android ARM64/IL2CPP và AR settings sẽ cấu hình khi build M5.

## 6. Git và repository

**Đã có:** Git 2.51.2, dùng được cho M0. Máy mới có thể cài bản stable x64 từ [Git for Windows chính thức](https://git-scm.com/install/windows), chọn dùng Git từ command line.

```powershell
git --version
git rev-parse --show-toplevel
git status --short
```

Mong đợi repository root là thư mục chứa README này. Repo được khởi tạo local trong M0; chưa commit hoặc push. `.gitignore` bỏ Library/Temp/Logs, venv, secret, dataset và build. Unity Assets/Packages/ProjectSettings và `.meta` phải được giữ trong source control.

Trước commit đầu tiên, tự cấu hình tên/email Git bạn muốn dùng (`git config --local user.name ...`, `git config --local user.email ...`); không cần gửi thông tin đó trong chat. Lỗi `git not recognized` → mở terminal mới hoặc kiểm tra PATH. Lỗi đường dẫn tiếng Việt trong output → `git -c core.quotepath=false status --short`.

## 7. Python và venv

**Khuyến nghị cho máy này:** Python **3.13.7 hiện có**, venv riêng. [Bản tải chính thức](https://www.python.org/downloads/windows/), [hướng dẫn venv](https://docs.python.org/3.13/library/venv.html). Máy mới chọn installer Python 3.13 x64 và Add python.exe to PATH.

`.venv` đã được tạo; kiểm tra:

```powershell
python --version
& .\.venv\Scripts\python.exe -X utf8 -m pip --version
& .\.venv\Scripts\python.exe -X utf8 -c "import sys; print(sys.prefix != sys.base_prefix)"
```

Mong đợi Python 3.13, pip từ `.venv`, rồi `True`. Khi tái tạo trên máy mới:

```powershell
python -X utf8 -m venv .venv
```

Không cần activate venv; gọi executable trực tiếp tránh lỗi ExecutionPolicy. Nếu Activate.ps1 bị chặn, dùng cách gọi trực tiếp trên. Nếu pip lỗi Unicode, giữ `-X utf8`. Launcher `py` hiện không dò được Python, dùng `python` đang hoạt động. Dependency môi trường phát triển đã cài và khóa trong `requirements/setup.lock.txt`; kiểm tra bằng `tools/Verify-Python.py`. Không cài FastAPI/sklearn toàn cục.

## 8. Công cụ thử API

**Khuyến nghị M0:** PowerShell + `curl.exe` sẵn có. Sau khi có FastAPI, dùng Swagger UI `/docs`, không cần cài Postman. [FastAPI First Steps và interactive docs](https://fastapi.tiangolo.com/tutorial/first-steps/).

```powershell
curl.exe --version
```

Mong đợi có version. Lệnh sau **chỉ dùng ở M3/M4 sau khi backend chạy**:

```powershell
curl.exe --fail-with-body http://localhost:8000/health
```

Mong đợi JSON từ backend; hiện connection refused là bình thường vì M0 chưa có API. Dùng `curl.exe` để tránh alias `curl` của Windows PowerShell. Nếu 404 → kiểm tra path/base URL; timeout → kiểm tra service/port; không tắt firewall toàn hệ thống để thử.

## 9. POCO X4 GT, USB debugging và AR

**Đã đối chiếu:** POCO X4 GT nằm trong [danh sách ARCore của Google](https://developers.google.com/ar/devices). Cần kiểm tra máy thực; không suy ra AR đã chạy chỉ từ tên model.

1. Trên máy: Settings → About phone → chạm nhiều lần mục MIUI version/OS version để bật Developer options (tên mục tùy ROM).
2. Settings → Additional settings → Developer options → bật **USB debugging**.
3. Cắm cáp USB **có truyền dữ liệu**, chọn truyền tệp nếu cần, mở khóa màn hình, chấp nhận RSA cho máy tính của bạn.
4. Mở/cập nhật **Google Play Services for AR** từ [Google Play chính thức](https://play.google.com/store/apps/details?id=com.google.ar.core). Không cần bật USB debugging security settings hoặc unlock bootloader để kiểm tra ADB cơ bản.
5. Chạy:

```powershell
$adbPath = 'C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe'
& $adbPath devices -l
& $adbPath shell getprop ro.product.model
& $adbPath shell getprop ro.build.version.release
& $adbPath shell pm path com.google.ar.core
```

Mong đợi một thiết bị ở trạng thái `device`, model và phiên bản Android, rồi một đường dẫn package AR. Nếu nối nhiều thiết bị, dùng `adb -s <serial>` để chọn; không cần gửi serial trong chat.

Lỗi `unauthorized` → mở khóa và chấp nhận hộp thoại RSA; không hiện thiết bị → đổi cáp/cổng, kiểm tra Device Manager/USB driver từ nhà sản xuất; `offline` → rút/cắm lại. Play Store báo không tương thích → ghi Android/ROM và nguyên thông báo; dùng 3D fallback trong lúc chẩn đoán. [Hướng dẫn Android debugging chính thức](https://developer.android.com/studio/run/device).

M0 chỉ xác nhận kết nối/khả năng chuẩn bị AR. Plane detection, anchor và AR gameplay kiểm thử ở M5.

## 10. Tài khoản Cloud

**Đề xuất mới theo MySQL:** GitHub + Render Free + Aiven for MySQL Free; xem `04_CLOUD_OPTIONS.md` trước khi chọn.

- Đăng nhập/tạo tài khoản ở [GitHub](https://github.com/signup), [Render](https://dashboard.render.com/), [Aiven](https://console.aiven.io/).
- Chọn Free; không nâng gói hoặc nhập thẻ để tiếp tục một dịch vụ tính phí khi chưa thống nhất.
- M0 chỉ xác nhận truy cập dashboard. Tạo database, secret và deploy backend ở M4 theo runbook, sau khi có code đã kiểm thử.
- Mong đợi vào được dashboard tài khoản. Lỗi xác minh email/quyền GitHub → xử lý trên trang dịch vụ; không gửi mật khẩu, OTP hoặc connection string vào chat/Git.

## Gửi kết quả để nghiệm thu M0

Sau các thao tác thủ công, chạy từ repo root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Test-Environment.ps1 -CheckDevice -DockerSmoke
```

Script không cài phần mềm, không đổi BIOS/WSL, không tạo tài khoản Cloud. `-DockerSmoke` kéo/chạy hello-world, `-CheckDevice` dùng ADB và có thể khởi động ADB server. Kết quả JSON nằm trong `evidence/local/environment-latest.json`, không được commit. Gửi bảng trạng thái hoặc thông báo lỗi, model/Android, Editor đã chọn và xác nhận Play; không cần gửi serial/secret.
