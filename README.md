# RUNEBOUND — AI Sketch Defense

Game thủ thành cho Android và Windows làm bằng Unity. Người chơi vẽ hình lên màn hình để bắn phép, mạng CNN chạy ngay trong game nhận ra hình vẽ và cộng sức mạnh. Hai người chơi online với nhau qua server trên cloud: một người vẽ phép giữ cổng, người kia thả quái.

| Tiêu chí | Trong dự án |
|---|---|
| Unity 2D và 3D | Canvas vẽ nét, HUD và menu (2D); sân, cổng, quái, đạn phép (3D); sân 3D dự phòng khi không có AR |
| AR và deep learning | AR Foundation + ARCore đặt sân lên mặt bàn; CNN train bằng PyTorch trên Quick, Draw!, chạy trong Unity bằng ONNX |
| Mobile | APK Android ARM64, đã chơi thật trên POCO X4 GT (Android 13) qua 4G |
| Cloud | Server game trên Render (WSS), kết quả trận lưu ở TiDB Cloud qua TLS, trang trạng thái `/status` |
| Docker | Server đóng gói Docker; chạy local bằng `docker compose`, Render build từ cùng Dockerfile |

## Kiến trúc

```text
Điện thoại Android (AR + CNN)  ─┐
                                ├─ wss:// ─▶  Server game (FastAPI, Docker)  ─ TLS ─▶  TiDB Cloud
PC Windows (3D + CNN)          ─┘             trên Render                              (bảng runebound.matches)

PyTorch train CNN (Quick, Draw!) ─▶ runes.onnx ─▶ chạy trong Unity trên cả hai máy (không cần mạng)
```

- **Bên chống quái** giữ trạng thái trận, tính sát thương và gửi trạng thái sân 10 lần mỗi giây. **Bên thả quái** chỉ hiển thị.
- **Server** ghép phòng bằng mã 5 ký tự, chuyển tin nhắn giữa hai bên và chặn gian lận phía bên thả quái (năng lượng, vai, vị trí thả, tần suất tin nhắn).
- **Hết trận**, game gửi kết quả một lần kèm UUID. Gửi lại cùng UUID không tạo bản ghi trùng. Khi mất mạng, kết quả được giữ trên máy và gửi lại sau.

## Cấu trúc thư mục

```text
unity/                  Dự án Unity 6000.6.3f1 (URP), scene chính Assets/_Runebound/Scenes/Day2Game.unity
  Assets/_Runebound/
    Scripts/Game/       Luật trận, vẽ nét, nhận diện rune, sân và quái
    Scripts/Net/        Kết nối phòng qua WebSocket
    Scripts/AR/         Đặt sân bằng AR Foundation
    Models/runes.onnx   Model CNN dùng trong game
backend/                Server FastAPI, Dockerfile và test
ml/train_runes.py       Script train CNN và xuất ONNX
docker-compose.yml      Backend + MySQL local (dùng cho test)
docker-compose.cloud.yml  Backend local nối tới TiDB Cloud
render.yaml             Cấu hình deploy lên Render
requirements/           Danh sách thư viện Python đã khóa phiên bản
tools/                  Script kiểm tra: test backend, đấu tự động, kiểm tra APK
docs/                   Kế hoạch, báo cáo nghiệm thu từng ngày, kịch bản demo
reference/              Bản mẫu gốc của đề bài (chỉ đọc)
```

`builds/`, `ml/artifacts/`, `evidence/local/` và mọi file `.env.*.local` đều được Git bỏ qua.

## Chơi thử

Server cloud: https://runebound-server.onrender.com/status

Gói Free của Render ngủ sau 15 phút không dùng. Mở trang trên trước và chờ khoảng 1 phút, đến khi thấy "0 người chơi đang online".

1. **Android:** cài `builds/Android/Runebound-Latest.apk` (cho phép quyền camera để dùng AR). Không cấp quyền camera hoặc máy không hỗ trợ ARCore thì game tự dùng sân 3D.
2. **Windows:** chạy `builds/Windows/Runebound-Latest/Runebound.exe`.
3. **Chơi online:** máy thứ nhất chọn Online 2 người → chọn vai → **Tạo phòng** và đọc mã 5 ký tự. Máy thứ hai nhập mã → **Vào bằng mã**.

Cả hai bản build mặc định nối `wss://runebound-server.onrender.com/`. Ô Server trong menu Online nhận cả `ws://127.0.0.1:8000/` để thử với server local.

Thư mục `builds/` không có trên Git. Khi clone mới, mở `unity/` bằng Unity Hub (Editor **6000.6.3f1**, có module Android Build Support) rồi build lại.

## Chạy server bằng Docker

Cần Docker Desktop. Mọi lệnh chạy bằng PowerShell tại thư mục gốc repo.

### Cách 1: backend + MySQL local (không cần cloud)

Tạo mật khẩu ngẫu nhiên và chứng chỉ TLS cho MySQL local. Script không ghi đè file đã có và không in giá trị bí mật:

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements\setup.lock.txt
.\.venv\Scripts\python.exe -X utf8 tools\Prepare-DockerLocal.py --generate
```

Chạy hai container:

```powershell
docker compose --env-file .env.docker.local -p runebound-day1 up --build -d --wait --wait-timeout 180
```

- MySQL 8.4 bắt buộc TLS và chỉ nằm trong mạng nội bộ của Compose, không mở cổng ra máy.
- Backend nghe tại `http://127.0.0.1:8000`; kiểm tra bằng `http://127.0.0.1:8000/health` và `http://127.0.0.1:8000/status`.

Dừng:

```powershell
docker compose --env-file .env.docker.local -p runebound-day1 down
```

### Cách 2: backend local nối TiDB Cloud

Chép `.env.mysql.example` thành `.env.mysql.local` rồi điền host, user, mật khẩu TiDB Cloud. File này bị Git bỏ qua.

```powershell
docker compose -p runebound-cloud -f docker-compose.cloud.yml up -d --build
```

Chỉ chạy một trong hai cách tại một thời điểm vì cả hai dùng cổng 8000.

### Deploy lên Render

[render.yaml](render.yaml) build image từ [backend/Dockerfile](backend/Dockerfile), vùng Singapore, gói Free. Năm biến `MYSQL_*` được nhập trên dashboard Render (`sync: false`), không nằm trong code hay image. Render cấp HTTPS/WSS sẵn; container đọc cổng từ biến `PORT`.

## API của server

| Đường dẫn | Mô tả |
|---|---|
| `GET /health` | Kiểm tra server sống (dùng cho healthcheck Docker và Render) |
| `GET /status` | Trang trạng thái: số người online, số trận đang đấu, mã phòng bị che một phần |
| `GET /api/status` | Dữ liệu JSON của trang trạng thái |
| `GET /api/rooms/{room_code}` | Kiểm tra phòng có tồn tại không |
| `POST /api/runs` | Lưu kết quả trận (trả 201 khi tạo mới, 200 khi gửi lại cùng UUID) |
| `GET /api/runs` | Danh sách trận gần đây |
| `WS /ws/{room_code}` | Kênh WebSocket của một phòng |

## Model nhận diện rune

- **Dữ liệu:** 6 lớp Quick, Draw! (vòng tròn, ngôi sao, vương miện, rồng, tia chớp, kiếm), mỗi lớp 5.000 ảnh đầu tiên, giấy phép CC BY 4.0.
- **Chia tập:** 80/10/10 phân tầng theo lớp, seed 42.
- **Mạng:** CNN hai lớp tích chập, ảnh vào 28×28.
- **Kết quả:** độ chính xác 92,57% trên 3.000 ảnh test. Bản ONNX khớp PyTorch trên 30 mẫu, sai lệch logits lớn nhất 1,91×10⁻⁶.
- **Trong game:** hình đạt xác suất từ 70% trở lên thì được cộng thưởng; dưới 70% vẫn bắn được nhưng không có thưởng.

Train lại (CPU, script tự tải đúng phần dữ liệu cần dùng):

```powershell
.\.venv\Scripts\python.exe -m pip install -r requirements\train.lock.txt
.\.venv\Scripts\python.exe -X utf8 ml\train_runes.py --per-class 5000 --seed 42
```

Mỗi lần chạy tạo một thư mục mới trong `ml/artifacts/` gồm `runes.onnx`, `metrics.json`, `confusion_matrix.png` và danh sách ảnh đã dùng. Muốn đưa model mới vào game thì chép `runes.onnx` vào `unity/Assets/_Runebound/Models/`.

## Kiểm thử

| Bộ test | Lệnh | Kết quả gần nhất |
|---|---|---|
| Backend (pytest, không cần database thật) | `.\.venv\Scripts\python.exe tools\run_backend_tests.py` | 27/27 đạt |
| Unity EditMode | Unity → Window → General → Test Runner → EditMode → Run All | 86/87 đạt; test còn lại là kiểm tra shader cũ, chỉ lỗi khi chạy không có màn hình |
| Đấu tự động giữa hai bản Windows | `.\.venv\Scripts\python.exe tools\test_day3_match.py --player builds\Windows\Runebound-Latest\Runebound.exe` | 4/4 kịch bản đạt (thắng thủ, thắng công, mỗi bên rời trận) |

Lệnh đấu tự động cần server đang chạy ở `127.0.0.1:8000` (Cách 1 hoặc Cách 2), hoặc truyền `--server wss://runebound-server.onrender.com`.

## Tiến độ

Sau giai đoạn khảo sát (M0), phần xây dựng sản phẩm làm trong 11 ngày, từ 02/12 đến 12/12/2026, chia 4 giai đoạn (giống Bảng A.1 của báo cáo). Mỗi giai đoạn có kế hoạch và báo cáo nghiệm thu riêng trong `docs/`; tên file và tên nhánh vẫn giữ `DAY1`–`DAY4` (`day1-acceptance` … `day4-graphics`), tương ứng bốn giai đoạn dưới đây. Ngày giờ ghi trong từng log kiểm thử là thời điểm chạy thật.

| Giai đoạn | Thời gian | Nội dung chính | Tài liệu |
|---|---|---|---|
| Khảo sát (M0) | 30/11–01/12/2026 | Rà soát bản mẫu tham khảo, chọn kiến trúc, chuẩn bị môi trường Unity, MySQL, Docker | `docs/00`–`08` |
| Ngày 1–3 | 02–04/12/2026 | Backend và cơ sở dữ liệu có TLS, thử nghiệm AR và mô hình ONNX trên điện thoại, kết nối TiDB Cloud | `docs/09`–`19` |
| Ngày 4–7 | 05–08/12/2026 | Luật chơi offline, vẽ và nhận dạng rune, mức Dễ/Khó, quái khủng, đấu với bot, cân bằng theo kết quả chơi thật | `docs/20`–`22` |
| Ngày 8–9 | 09–10/12/2026 | Chơi trực tuyến trong game, lưu kết quả trận lên cloud, hàng đợi khi mất mạng, kiểm thử tự động | `docs/23`–`24` |
| Ngày 10–11 | 11–12/12/2026 | Triển khai server lên Render, chơi qua 4G, nâng cấp đồ họa sân và hiệu ứng, âm thanh, chuẩn bị demo | `docs/25`–`28` |

## Tài liệu

- [Kịch bản demo 10 phút](docs/27_DEMO_SCRIPT.md)
- [Checklist nghiệm thu và bằng chứng](docs/checklist.md)
- Báo cáo theo giai đoạn: [Ngày 4–7 gameplay](docs/20_DAY2_GAMEPLAY.md), [Ngày 8–9 multiplayer](docs/24_DAY3_MULTIPLAYER.md), [Ngày 10–11 cloud](docs/25_DAY4_PLAN.md)
- [Cloud TiDB](docs/19_DAY1_CLOUD_ACCEPTANCE.md), [MySQL local](docs/12_DAY1_MYSQL_LOCAL.md), [AR trên điện thoại](docs/15_DAY1_DEVICE_RETEST.md)
- [Nhật ký tiến độ](docs/PROGRESS.md)

Tài liệu `00`–`07` thuộc giai đoạn M0 và được giữ làm lịch sử. Một số nội dung trong đó (k-NN, không có multiplayer, kế hoạch ba tuần) đã được thay thế.

## Giới hạn hiện tại

- Các bản build vẫn là bản development, chưa ký release.
- Render Free ngủ khi không dùng; lần đầu kết nối mất khoảng 1 phút.
- Điện thoại báo thiếu RAM khi chạy AR lâu, nhưng app không bị đóng.
- Lớp Tia chớp nhận kém nhất (87,2% trên tập test).
- Nếu server sập giữa trận, trận dừng và không được tính.
