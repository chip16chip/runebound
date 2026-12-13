> **Ghi chú phạm vi mới (06/12/2026):** Tài liệu M0 được giữ làm lịch sử. Nội dung về k-NN, không có multiplayer, bộ HTML cũ và kế hoạch ba tuần đã được thay thế bởi prompt mới: multiplayer, CNN Quick, Draw! chạy trong Unity, tiến độ 11 ngày (02–12/12/2026, chia 4 giai đoạn). Chuẩn đối chiếu là `reference/`; xem [khảo sát mới](08_PROJECT_SURVEY.md).

# M0 — Kết quả kiểm tra môi trường

Ngày kiểm tra: **06/11/2026, Asia/Saigon**. Đây là quan sát thực tế trên máy, không phải danh sách giả định đã cài.

## Đã xác nhận

| Thành phần | Bằng chứng | Đánh giá |
|---|---|---|
| Windows | CIM: Windows 11 Pro 64-bit, build 26200; registry 25H2 | Phù hợp để chuẩn bị Docker/Unity |
| CPU/RAM | Intel Core i7-1185G7; 34.075.971.584 byte RAM, khoảng 31,7 GiB | Đủ cho phạm vi MVP; chưa đo hiệu suất game |
| Dung lượng | C: khoảng 152,5 GiB trống; D: 138,3 GiB trống | Đủ để bắt đầu; kiểm tra lại sau khi tải Editor/image |
| Hypervisor | `HypervisorPresent=True` | Đã có hypervisor; không kết luận BIOS tắt ảo hóa từ các cờ CPU riêng lẻ |
| Git | `git version 2.51.2.windows.1` | CLI hoạt động |
| Python | `Python 3.13.7`; pip toàn cục 25.2 | Giữ Python 3.13 cho MVP k-NN |
| Python venv | `.venv`, Python 3.13.7; pip check không lỗi; dependency đã khóa | FastAPI ASGI, NumPy/SciPy, k-NN, Matplotlib và driver MySQL đã chạy kiểm tra đạt |
| Unity Hub | Registry 3.21.0, tiến trình tại `C:\Users\Bao\Downloads\Unity Hub\Unity Hub.exe` | Đã cài và đang chạy khi kiểm tra |
| Unity Editor | `6000.6.3f1`, revision `45d8eee7de74`; khớp ProjectVersion.txt | Giữ bản Update và project hiện có; không cần cài 6.3 LTS |
| Unity Play/Stop | Người dùng xác nhận ngày 06/11/2026: chạy bình thường, không báo lỗi | Đạt theo báo cáo của người dùng; không gán thành kiểm thử tự động độc lập |
| Windows module | `windowsstandalonesupport`, các player `win64_*_mono` | Có Windows Mono; chưa thấy Windows IL2CPP trong Variations |
| Android module | `AndroidPlayer` và SDK/NDK/OpenJDK | Có toolchain; chưa build APK |
| Android tools | ADB 36.0.0, NDK 27.2.12479018, OpenJDK 17.0.18 | Đã chạy ADB version và Java version |
| Android SDK platforms | android-34, android-36, android-37.0 | Dùng SDK được Editor lựa chọn; không đổi sang preview SDK tùy tiện |
| Visual Studio | Community 2022 17.14.41 và 2026 18.9.1 | `vswhere` tìm thấy Game development with Unity và VC tools |
| WSL | `wsl --version`: 2.6.3.0; kernel 6.6.87.2-1; mặc định WSL2 | Đã chạy container hello-world qua Docker và Compose |
| Docker | Desktop 4.98.0 theo ảnh người dùng; CLI/Engine 29.9.2; Compose v5.6.1 | hello-world và Compose smoke đều exit 0; đã dọn container/network kiểm tra |
| MySQL | MySQL Server 8.0.43; MySQL80 Running, cổng 3306; schema runebound_dev và tài khoản ứng dụng riêng | Đã xác minh authentication và insert/read/rollback bằng Python; credential local được Git bỏ qua |
| SQL Server | SQLEXPRESS Running, cổng 1433 | Có trên máy; không chọn cho đồ án theo xác nhận của người dùng |
| Linux distro | Sau cài Docker, `wsl --status` hiện mặc định `docker-desktop`, version 2 | Docker đã tạo distro riêng; không cần Ubuntu cho bước này |
| Điện thoại | Người dùng xác nhận **POCO X4 GT** | Có trong danh sách ARCore chính thức; chưa kiểm tra máy qua USB |

Một số lệnh CIM/WSL bị sandbox chặn ở lần đầu. Kiểm tra chỉ đọc ngoài sandbox đã lấy được kết quả phía trên. Không xem `E_ACCESSDENIED` trong sandbox là bằng chứng Windows/WSL bị hỏng.

## Thiếu hoặc chưa kiểm chứng

| Mục | Trạng thái và việc cần làm |
|---|---|
| Backend trong Docker | Docker runtime đã đạt smoke test; chưa có backend đồ án chạy bằng Docker |
| Android USB debugging | Đã chạy ADB: không thấy thiết bị; người dùng hiện chưa thể kết nối điện thoại |
| Phiên bản Android/ROM | Chưa nhận được; có thể đọc bằng ADB sau khi kết nối |
| Google Play Services for AR | Chưa xác nhận đã cài/cập nhật trên điện thoại |
| AR Foundation/ARCore | Chưa có trong manifest hiện tại; cài và triển khai ở M5 |
| Backend | FastAPI 0.162.0, Uvicorn 0.54.0, SQLAlchemy 2.0.57, PyMySQL 1.2.3 đã cài trong venv; chưa có API gameplay |
| ML | scikit-learn 1.9.1, NumPy 2.5.4, SciPy 1.18.1 đã cài và smoke test đạt; chưa có dataset/model rune |
| Cloud | Chưa tạo dịch vụ, chưa có URL, chưa gửi hay đọc lại dữ liệu |
| Builds | Chưa kiểm chứng Windows exe hoặc Android APK |

`py -0p` báo không tìm thấy Python dù `python --version` chạy được. Dùng `python`/đường dẫn `.venv\Scripts\python.exe`, chưa cần sửa launcher.

## Hiện trạng mã nguồn

- Chỉ tìm thấy một HTML mẫu: `unity/runebound_demo_with_menu.html`.
- Unity hiện gồm URP template, `SampleScene`, Input System và TutorialInfo; chưa tìm thấy script gameplay RUNEBOUND.
- Package đáng chú ý: URP 17.6.0, Input System 1.20.0, uGUI 2.6.0, Test Framework 1.8.0, Unity MCP qua Git `#main`.
- `EditorBuildSettings.asset` chưa có scene; không thể suy ra đã build được từ việc có module.
- `activeInputHandler: 2` (Both), Android min SDK hiện là 26; giữ nguyên trong M0.
- Repository Git cục bộ được khởi tạo trong M0; chưa commit, chưa thêm remote hay đẩy lên GitHub.

## Lỗi đã xử lý trong M0

1. `venv/ensurepip` bị chặn quyền ghi thư mục tạm trong sandbox: chạy lại lệnh tạo venv với quyền thực thi phù hợp, không tải package từ mạng.
2. Pip in đường dẫn tiếng Việt bị `UnicodeEncodeError` với code page cp1252: kiểm tra lại bằng `python -X utf8 -m pip --version`, đã thành công.
3. Tiến trình mở trước lúc cài Docker chưa có CLI/credential helper trong PATH: script tìm đường dẫn cài tiêu chuẩn và bổ sung thư mục Docker vào PATH của riêng tiến trình kiểm tra. Chạy lại hello-world và Compose thành công; không đổi PATH hệ thống.
4. Thông tin đăng nhập quản trị được cung cấp bị MySQL từ chối với mã 1045. Đã dùng phiên root được Workbench lưu sẵn để tạo tài khoản ứng dụng riêng; Python kết nối bằng tài khoản mới và kiểm tra đạt. Không thay đổi mật khẩu quản trị.

## Đề xuất phiên bản

- Unity mục tiêu: **giữ 6000.6.3f1 Update**, đúng project hiện có; người dùng đã xác nhận Play/Stop. Không yêu cầu cài thêm LTS hoặc tạo project mới.
- Python: dùng **3.13.7 hiện có** và venv; khóa dependency sau khi chạy được pipeline, không dùng package toàn cục làm bằng chứng tái lập.
- Docker: Desktop Stable cho Windows x86_64, WSL2 backend, Compose plugin đi kèm. Ghi phiên bản thực tế sau khi cài.
- AR: dự kiến AR Foundation **6.3.x** + ARCore XR Plug-in **6.3.x**, chốt patch tương thích khi tích hợp; chưa sửa manifest M0.
- Windows MVP: x86_64 Mono. Android: IL2CPP ARM64 khi build; dùng SDK/NDK/JDK đi kèm đúng Editor.
- Database: MySQL 8.0.43 hiện có, driver PyMySQL[rsa]; không dùng PostgreSQL local. Các script PostgreSQL chưa từng được chạy đã được bỏ khỏi repo, driver psycopg đã gỡ khỏi venv.

Nguồn kiểm tra: [Unity releases/support](https://unity.com/releases/unity-6/support), [release 6000.6.3f1](https://unity.com/releases/editor/whats-new/6000.6.3f1), [AR package compatibility](https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@6.3/manual/project-setup/install-arfoundation.html), [ARCore supported devices](https://developers.google.com/ar/devices), [scikit-learn installation](https://scikit-learn.org/stable/install.html).
