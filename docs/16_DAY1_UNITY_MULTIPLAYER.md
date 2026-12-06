# Ngày 1 — Unity PC và giao thức phòng

## 1. Phạm vi và nguồn chuẩn

Nguồn chỉ đọc: `reference/server.py` và các hàm sendState/shoot/summon/onNet trong `reference/static/index.html`. Không dùng HTML cũ. Scene mới `Assets/_Runebound/Scenes/Day1NetworkLab.unity` là lab kiểm chứng phòng, truyền dữ liệu và vị trí 3D; không phải hoàn thiện gameplay/combat/vẽ/sát thương của Ngày 2.

Scene AR/ONNX và APK `Runebound-Day1-Fix.apk` được giữ riêng. Lab mạng dùng Newtonsoft và ClientWebSocket đã có sẵn trong Unity; không cài/nâng package.

| Message | Hướng | Nội dung / hành vi |
| --- | --- | --- |
| ready | server → hai vai | Chỉ bắt đầu gửi snapshot sau ready |
| full | server → vai bị từ chối | Không vào trận; báo chọn vai/phòng khác |
| left | server → peer còn lại | Dừng đồng bộ và đóng kết nối lab |
| spawn | att → def | type trong 0/2/3/6/9, x chuẩn hóa 0..1, y 0..0,45 |
| state | def → att | hp, score, left, m; defender gửi mỗi 0,1 giây |
| shot | def → att | shape nhiều stroke, color, target x/y; giữ nguyên đường nét |
| end | def → att | win boolean, dừng gửi snapshot |

Mỗi monster trong `m`: `[id,type,x,y,hp,maxHp,speed]`. x/y và speed chuẩn hóa; mẫu lab dùng chiều cao tham chiếu 720 px đã duyệt. Attacker nhận snapshot và ngoại suy vị trí giữa các snapshot; không tự tính lại HP/score. Tọa độ cùng quy đổi lên sân 0,6×0,9 m, không phụ thuộc kích thước màn hình.

Client không thêm ack/event type mới. Giữ đúng `/ws/{room}?role=def|att`. Backend hiện có thêm validation/rate limit/energy; test lab dùng hai spawn có tổng chi phí 8, không bỏ qua giới hạn đó.

## 2. Source và cấu hình bổ sung

- `Scripts/Net/RoomProtocol.cs`: schema, parse/validation, endpoint policy development/release và phép chiếu tọa độ.
- `Scripts/Net/RoomSocket.cs`: ClientWebSocket, receive queue về main thread, một sender/một receiver; connect 8s, send 3s, receive 150s, close 2s; frame/queue có giới hạn.
- `Scripts/Net/Day1NetworkLab.cs`: UI phòng/vai, snapshot 10 Hz, marker 3D, multi-stroke shot, full/left/end và rời phòng.
- `Scripts/Net/Day1NetworkProbe.cs`: chỉ chạy với đối số probe trên development build; ghi bằng chứng từ socket thật, không thay bằng mock.
- `Editor/Day1NetworkSceneBuilder.cs`, scene NetworkLab và material `NetworkMarker.mat`: tạo scene mới, không ghi đè scene AR cũ.
- `Tests/Editor/RoomProtocolTests.cs` và reference DLL trong asmdef test: 26 test protocol/endpoint; giữ 11 test cũ.
- `tools/test_unity_multiplayer.py`: chạy nhiều Unity Windows player thật và thu JSON, deadline/cleanup chỉ cho tiến trình do script tạo.
- `docker-compose.lan.dev.yml`, `tools/plan_lan_development.py`: đề xuất LAN opt-in, không kích hoạt; xem báo cáo 17.

Client chỉ cho WS loopback/RFC1918 khi Editor/development. Release từ chối WS và chỉ dùng WSS với xác minh chứng chỉ mặc định. Không có bỏ kiểm tra TLS hoặc tự mở firewall.

## 3. Kiểm chứng tự động

EditMode: **37 passed, 0 failed/skipped**, 2,061 giây. Bao gồm 7 message contract, 5 tier spawn, payload sai, JSON key trùng/nội dung dư, endpoint LAN/release và phép chiếu normalized; 11 test AR/ONNX/Input trước đó vẫn đạt. Bằng chứng: `evidence/local/day1-network-editmode-tests.json`.

Một lỗi compile test ban đầu do assembly test thiếu reference Newtonsoft đã được sửa bằng reference DLL đã cài sẵn và import lại asmdef. Lượt 11 test cũ trước khi sửa không được dùng làm bằng chứng cho 26 test mới. Timeout MCP khi switch platform được xử lý bằng kiểm tra trạng thái, không lặp thao tác switch hoặc coi đó là kết quả build.

Build Windows và bài thử hai player sẽ được chốt sau khi đối chiếu BuildReport, JSON của từng player và trạng thái room backend. Không đánh dấu hai client đạt chỉ từ test codec/Editor.

## 4. Chạy lab bằng tay

Sau khi bản Windows đã được kiểm tra, mở hai tiến trình từ cùng executable:

```powershell
.\builds\Windows\Day1NetworkLab\Runebound-Day1-Net.exe -screen-fullscreen 0 -screen-width 960 -screen-height 540
```

Hai cửa sổ cùng server `ws://127.0.0.1:8000` và cùng room `IUH01`; một def, một att. Bấm Kết nối ở cả hai. Att chọn tier rồi Thả mẫu; def thấy marker mới và att nhận snapshot. Def dùng Đổi snapshot/Bắn mẫu/Kết thúc để kiểm tra các trường tương ứng; đây là thao tác mẫu rõ ràng, không phải gameplay tự động hoàn chỉnh.

Thử Rời phòng, vai bị trùng và server không truy cập được; client phải hiển thị trạng thái thực, không giả ready. Backend local hiện cần đang chạy tại 127.0.0.1:8000; MySQL không cần thêm record cho bài thử wire này.

Tái chạy kiểm chứng hai tiến trình headless:

```powershell
& .\.venv\Scripts\python.exe tools/test_unity_multiplayer.py --player .\builds\Windows\Day1NetworkLab\Runebound-Day1-Net.exe
```

Hai Unity Windows player trên **cùng một PC** kiểm tra socket và áp dữ liệu vào scene; không tự coi là hai máy vật lý, UI bấm bằng người, Android–PC hoặc AR PASS. Kết quả từng case và đường dẫn evidence do script in ra.

## 5. LAN và phần còn chờ

Phương án Wi-Fi, IP/profile hiện tại, port override và rule firewall dự kiến nằm trong `17_DAY1_LAN_DEVELOPMENT_PLAN.md`. Chưa bind LAN, đổi profile, mở firewall, tunnel hoặc tạo cloud. APK AR/ONNX hiện tại chưa có NetworkLab; Android cần development build riêng và thử thật sau khi được duyệt.
