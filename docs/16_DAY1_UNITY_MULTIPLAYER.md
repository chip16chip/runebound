# Ngày 1–3 — Unity PC và giao thức phòng

## 1. Phạm vi và nguồn chuẩn

Nguồn chỉ đọc: `reference/server.py` và các hàm sendState/shoot/summon/onNet trong `reference/static/index.html`. Không dùng HTML cũ. Scene mới `Assets/_Runebound/Scenes/Day1NetworkLab.unity` là lab kiểm chứng phòng, truyền dữ liệu và vị trí 3D; không phải hoàn thiện gameplay/combat/vẽ/sát thương của Ngày 4–7.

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
- `Tests/Editor/RoomProtocolTests.cs` và reference DLL trong asmdef test: 27 test protocol/endpoint; giữ 11 test cũ.
- `tools/test_unity_multiplayer.py`: chạy nhiều Unity Windows player thật và thu JSON, deadline/cleanup chỉ cho tiến trình do script tạo.
- `docker-compose.lan.dev.yml`, `tools/plan_lan_development.py`: đề xuất LAN opt-in, không kích hoạt; xem báo cáo 17.

Client chỉ cho WS loopback/RFC1918 khi Editor/development. Release từ chối WS và chỉ dùng WSS với xác minh chứng chỉ mặc định. Không có bỏ kiểm tra TLS hoặc tự mở firewall.

## 3. Kiểm chứng tự động

EditMode cuối: **38 passed, 0 failed/skipped**, 1,715 giây. Bao gồm 7 message contract, 5 tier spawn, payload sai, JSON key trùng/nội dung dư, endpoint LAN/release, phép chiếu normalized và so sánh shot sau chuẩn hóa số JSON; 11 test AR/ONNX/Input trước đó vẫn đạt, gồm 6/6 mẫu ONNX. Bằng chứng: `evidence/local/day1-network-editmode-tests-final.json`.

Một lỗi compile test ban đầu do assembly test thiếu reference Newtonsoft đã được sửa bằng reference DLL đã cài sẵn và import lại asmdef. Lượt 11 test cũ trước khi sửa không được dùng làm bằng chứng cho 26 test mới. Timeout MCP khi switch platform được xử lý bằng kiểm tra trạng thái, không lặp thao tác switch hoặc coi đó là kết quả build.

### Build Windows cuối

**Succeeded**, Windows x64, Mono2x, development; **0 errors, 1 warning**, 22,405 giây theo BuildReport, hoàn tất **16:03:37 ngày 06/12/2026** (Asia/Saigon). Scene build duy nhất là NetworkLab. Artifact: `builds/Windows/Day1NetworkLab-Final/Runebound-Day1-Net.exe`; cần giữ cả thư mục cùng `_Data`, `MonoBleedingEdge`, `UnityPlayer.dll` và các DLL đi kèm, tổng 197.768.998 byte. Không chỉ chép riêng executable.

Cảnh báo duy nhất: `_AdditionalShadowParams` vượt kích thước array trước đó (256 so với 32), Unity đề nghị restart Editor để tạo lại array. Không có lỗi build; bài thử headless không nghiệm thu hình ảnh/shadow. Bằng chứng: `evidence/local/day1-network-final-build-job.json`, `day1-network-final-build-report.json`. Bản build đầu trong `Day1NetworkLab/` được giữ nguyên, không dùng thay cho bản cuối.

### Hai Unity Windows player thật

**4/4 tình huống PASS** qua backend đang chạy tại `127.0.0.1:8000`, không mock socket. Evidence: `evidence/local/unity-multiplayer-20261206T090420057537Z/summary.json` và JSON/log riêng từng player.

| Tình huống | Kết quả thực tế |
| --- | --- |
| Cùng phòng, khác vai | PASS; room `NF2A4D00E`, defender PID 14652, attacker PID 9804, đều `WindowsPlayer` |
| Đồng bộ dữ liệu | PASS; 2 spawn, 15 snapshot gửi/nhận, 1 shot nhiều stroke; HP 87, score 123, left 117,5 và monster khớp nhau; end win=true và peer left được nhận |
| Vai bị trùng | PASS; client thứ hai nhận full, cả hai không giả ready |
| Rời phòng | PASS; peer nhận left, kết thúc đồng bộ |
| Endpoint không truy cập được | PASS; ghi nhận `connect_WebSocketException`, ready=0, không giả kết nối thành công |

Bốn case trong summary là exchange (gồm đồng bộ dữ liệu), duplicate role, disconnect và unavailable endpoint. Marker của defender khớp tọa độ sân; attacker khớp giới hạn ngoại suy 0,25 giây. Backend healthy, rooms=0 trước và sau bài thử. Log riêng player đã lọc lỗi/exception, không thấy lỗi ngoài kỳ vọng; không đọc Editor.log nguyên bản.

Lượt player đầu được giữ tại `evidence/local/unity-multiplayer-20261206T085432352614Z/`: báo FAIL ở phép xác minh shot dù đã nhận đủ dữ liệu. Nguyên nhân là `JToken.DeepEquals` phân biệt số nguyên `0` với số thực `0.0` do backend chuẩn hóa. Đã sửa probe dùng `RoomProtocol.EquivalentShot`: so chính xác giá trị số, màu, target, số stroke/điểm và từng tọa độ; không thêm dung sai hoặc bỏ trường. Test mới xác nhận thay tọa độ/màu/target vẫn bị từ chối. Sau đó build lại và cả bốn case đạt như trên.

Giới hạn: đây là **hai tiến trình headless trên cùng một PC**, kiểm tra transport và dữ liệu/Transform trong scene. Cả hai báo 1422×693 dù tham số màn hình khác nhau; chưa nghiệm thu hai độ phân giải player thật, UI bấm bằng người, hình ảnh cửa sổ, hai máy vật lý hoặc Android/AR. Test tọa độ không phụ thuộc màn hình là kiểm tra tự động riêng, không thay kết quả thiết bị.

## 4. Chạy lab bằng tay

Sau khi bản Windows đã được kiểm tra, mở hai tiến trình từ cùng executable:

```powershell
.\builds\Windows\Day1NetworkLab-Final\Runebound-Day1-Net.exe -screen-fullscreen 0 -screen-width 960 -screen-height 540
```

Hai cửa sổ cùng server `ws://127.0.0.1:8000` và cùng room `IUH01`; một def, một att. Bấm Kết nối ở cả hai. Att chọn tier rồi Thả mẫu; def thấy marker mới và att nhận snapshot. Def dùng Đổi snapshot/Bắn mẫu/Kết thúc để kiểm tra các trường tương ứng; đây là thao tác mẫu rõ ràng, không phải gameplay tự động hoàn chỉnh.

Thử Rời phòng, vai bị trùng và server không truy cập được; client phải hiển thị trạng thái thực, không giả ready. Backend local hiện cần đang chạy tại 127.0.0.1:8000; MySQL không cần thêm record cho bài thử wire này.

Tái chạy kiểm chứng hai tiến trình headless:

```powershell
& .\.venv\Scripts\python.exe tools/test_unity_multiplayer.py --player .\builds\Windows\Day1NetworkLab-Final\Runebound-Day1-Net.exe
```

Hai Unity Windows player trên **cùng một PC** kiểm tra socket và áp dữ liệu vào scene; không tự coi là hai máy vật lý, UI bấm bằng người, Android–PC hoặc AR PASS. Kết quả từng case và đường dẫn evidence do script in ra.

## 5. LAN và phần còn chờ

Phương án Wi-Fi, IP/profile hiện tại, port override và rule firewall dự kiến nằm trong `17_DAY1_LAN_DEVELOPMENT_PLAN.md`. Chưa bind LAN, đổi profile, mở firewall, tunnel hoặc tạo cloud. APK AR/ONNX hiện tại chưa có NetworkLab; Android cần development build riêng và thử thật sau khi được duyệt.

## 6. Phạm vi thay đổi và commit đề xuất

Lượt chốt này sửa `RoomProtocol.cs`, `Day1NetworkProbe.cs`, `RoomProtocolTests.cs`, báo cáo này, `checklist.md` và `PROGRESS.md`. Source NetworkLab/transport, scene và phương án LAN đã có ở base Git `defe09f`. File metadata performance test bị Unity test runner dọn đã được khôi phục đúng byte từ HEAD khi còn thiếu, không ghi đè file đang tồn tại.

Reference, HTML cũ, model, training/inference source và manifest/package lock không đổi so với HEAD. APK AR giữ SHA-256 `09f66621565191b78424ac889fd5cd63ea0b2ddf7688a9dc3370db97623b1c8e`. Không cài phần mềm, dùng Administrator, đổi credential hay tác động Docker ngoài bài đọc health/status của project hiện có.

Đề xuất commit phần chốt: `fix: validate Unity room synchronization and JSON numeric parity`. Chưa stage/commit/push; build và evidence local đang được Git ignore.
