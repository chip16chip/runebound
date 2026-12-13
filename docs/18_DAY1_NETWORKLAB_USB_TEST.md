# NetworkLab DEV — thử điện thoại và PC qua USB trước

## 1. Phạm vi và trạng thái

APK riêng: `builds/Android/Development/Runebound-NetworkLab-DEV.apk`.

- Tên ứng dụng: **Runebound NetworkLab DEV**.
- Package: **com.runebound.sketchdefense.networklab.dev**, cài song song với bản AR `com.runebound.sketchdefense`.
- Chỉ scene `Assets/_Runebound/Scenes/Day1NetworkLab.unity`; Android IL2CPP ARM64, development, LandscapeLeft cho UI lab ngang. Đây là bản thử mạng, không phải bản nộp/gameplay/AR.
- Builder tạm đặt tên/package/orientation rồi khôi phục trong finally; không thay model, inference hoặc giao thức reference.
- Build/artifact: **ĐẠT**; Succeeded, **0 errors / 355 warnings**, 1.033,769 giây (17 phút 14 giây), hoàn tất **16:42:18 ngày 06/12/2026**, Asia/Saigon.
- Cập nhật kiểm thử thực tế 06/12/2026: **Android–PC qua USB đạt chức năng, 26/26 tiêu chí thủ công** do người dùng thực hiện trên Windows + POCO X4 GT / Android 13. ADB, cài DEV, reverse và health đạt; reverse đã được tắt sau thử. Còn hai vấn đề runtime được phân tích ở mục 11; chưa nghiệm thu log sạch lỗi.
- Backend giữ `127.0.0.1:8000`; MySQL không publish. Không đổi profile/firewall, không mở LAN/tunnel/cloud.

Kiểm thử tự động trước build cuối: **38 passed, 0 failed/skipped**, 2,055 giây, gồm 6 mẫu ONNX; evidence `evidence/local/networklab-android-dev-editmode-tests.json`. Đây là EditMode trong Editor với target Android, không phải chạy test trên điện thoại.

Canvas NetworkLab đổi từ match width/height=0,5 sang match height=1 để giữ toàn bộ vùng cao tham chiếu 720 khi màn hình ngang rộng; APK dev khóa LandscapeLeft. Thao tác UI và shot rendering trong các bài USB đã đạt theo người dùng; không suy ra Portrait hoặc AR đạt. Lỗi orchestration callback `delayCall` chờ Inspector đã sửa thành callback `EditorApplication.update` một lần; callback cũ được hủy trước, không build trùng.

| Kiểm tra APK thực tế | Kết quả |
| --- | --- |
| File / dung lượng | 54.485.920 byte, khoảng 51,96 MiB |
| SHA-256 | `b748f937fad2835cedc674665a576bf6565e79b3acf80206bce010a15756cb52` |
| Package / tên app / debuggable | Đạt; package DEV riêng, Runebound NetworkLab DEV, debuggable=true |
| Native / permission / SDK | ARM64 IL2CPP, INTERNET có; min SDK 26, target SDK 36 |
| ZIP CRC / chữ ký APK v2 | Đạt |
| Diagnostic khởi tạo Android | Có đăng ký `NetworkLabDevelopmentDiagnostics.ReportAndroidPolicy` trong artifact |
| Cleartext manifest / runtime | Không có `usesCleartextTraffic`/NSC custom; policy default và 127.0.0.1 đều False trong log, **WS thực tế vẫn đạt hai chiều** trên baseline này |
| Runtime/USB/WS/UI trên điện thoại | **Đạt chức năng 26/26 thủ công**; còn AssetPackManager ClassNotFoundException và leave_ObjectDisposedException, xem mục 10–11 |

Log xác nhận `development=True`, `internet=True`, `cleartext_default=False`, `cleartext_127.0.0.1=False`; người dùng xác nhận WebSocket hai chiều đạt. Kết quả này phù hợp với việc Android áp policy theo khả năng của từng network stack, không chặn mọi socket ở mức hệ điều hành; xem [NetworkSecurityPolicy](https://developer.android.com/reference/android/security/NetworkSecurityPolicy). Không cần đổi cleartext policy hoặc thêm NSC cho baseline đã thử. Không suy ra thiết bị, transport hoặc bản release khác cũng đạt; giữ guard WS chỉ Editor/development và release WSS.

Cảnh báo build: 353 dòng shader/keyword (có shader Sentis trên GLES3), một cảnh báo asset test ARCore trong package cache bị Unity thay đổi, và UAC0009 về macro `DEVELOPMENT_BUILD` đã deprecated ở Unity 6000.6. Diagnostic vẫn có trong APK này theo metadata; chưa chuyển macro trong artifact đã bàn giao. Không cài/nâng package, không sửa trực tiếp package cache để che cảnh báo. Shot rendering đã đạt trong bài thử USB theo người dùng; không coi các cảnh báo đã biến mất hoặc suy ra AR/gameplay đạt.

Evidence: `evidence/local/networklab-android-dev-build-20261206T0925048575476Z.json`, `networklab-dev-apk-20261206T094221966284Z.json`, `networklab-android-dev-editmode-tests.json`. Có thể chạy lại kiểm tra chỉ đọc bằng:

```powershell
& .\.venv\Scripts\python.exe tools/verify_networklab_dev_apk.py '.\builds\Android\Development\Runebound-NetworkLab-DEV.apk'
```

Builder đã bổ sung lưu khôi phục ra đĩa và giữ preloaded assets: lượt đầu API đã trở về giá trị gốc nhưng file còn thiết lập tạm; đã flush về main package/tên/AutoRotation và preloaded InputSettings gốc, đối chiếu `ProjectSettings.asset` khớp HEAD. Evidence bổ sung `networklab-restored-project-settings.json`. Đây là sửa Editor orchestration, không thay byte của APK đã kiểm tra. Cache prefilter URP phát sinh lúc build được lưu bản sao trước khi khôi phục; metadata test bị Unity dọn được phục hồi từ HEAD. APK AR `Runebound-Day1-Fix.apk` giữ nguyên SHA-256 `09f66621565191b78424ac889fd5cd63ea0b2ddf7688a9dc3370db97623b1c8e`.

## 2. Chuẩn bị trên PC và điện thoại

Mở PowerShell tại thư mục dự án. ADB đã có sẵn trong Unity, không cần cài thêm:

```powershell
Set-Location 'C:\Users\Bao\Downloads\runebound'
$adb = 'C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe'
& $adb devices -l
Invoke-RestMethod -Uri 'http://127.0.0.1:8000/health' -TimeoutSec 5
```

1. Cắm POCO qua USB, mở khóa màn hình, bật USB debugging và chấp nhận RSA cho PC này nếu được hỏi. Nếu MIUI hỏi quyền cài qua USB, cho phép bản dev này; không tự thay driver hoặc tùy chọn bảo mật khác.
2. `adb devices -l` phải hiện đúng điện thoại với trạng thái `device`. Nếu `unauthorized`, xác nhận trên điện thoại; nếu danh sách trống/offline, xử lý cáp/quyền USB trước, chưa chuyển Wi-Fi hoặc cài phần mềm.
3. Health cần `ok=true`. Nếu không đạt, báo lỗi để kiểm tra backend loopback; không đổi binding/firewall.
4. Chép serial từ danh sách vào biến dưới đây. Tất cả lệnh sau nhắm đúng thiết bị đó:

```powershell
$runeboundSerial = 'THAY_BANG_SERIAL_POCO'
& $adb -s $runeboundSerial get-state
```

## 3. Cài bản dev và bật USB reverse

```powershell
& $adb -s $runeboundSerial install -r -t '.\builds\Android\Development\Runebound-NetworkLab-DEV.apk'
if ($LASTEXITCODE -ne 0) { throw 'Install failed; do not uninstall/clear app data automatically' }
& $adb -s $runeboundSerial reverse --list
```

Nếu đã có mapping `tcp:8000 tcp:8000`, có thể dùng lại. Nếu cổng 8000 đang map sang nơi khác, dừng và báo lại; không ghi đè mapping đang dùng. Nếu chưa có mapping, chạy:

```powershell
& $adb -s $runeboundSerial reverse --no-rebind tcp:8000 tcp:8000
if ($LASTEXITCODE -ne 0) { throw 'Reverse failed; inspect existing mapping before retry' }
& $adb -s $runeboundSerial reverse --list
```

Đây là biến thể không ghi đè của `adb reverse tcp:8000 tcp:8000`: cổng 8000 phía điện thoại được chuyển về cổng 8000 trên PC qua ADB. Cú pháp/list/remove theo [ADB man page chính thức](https://android.googlesource.com/platform/packages/modules/adb/+/refs/heads/main/docs/user/adb.1.md). Không dùng ADB TCP/IP hoặc listen-all.

Trên điện thoại có thể mở trình duyệt tới `http://127.0.0.1:8000/health` để kiểm tra riêng đường USB. Health trong trình duyệt thành công chưa chứng minh policy/WS của ứng dụng Unity thành công; vẫn làm bài thử phòng bên dưới.

## 4. Thử cùng phòng — PC defender, điện thoại attacker

1. Trên PC mở bản Windows đã kiểm chứng:

   ```powershell
   & '.\builds\Windows\Day1NetworkLab-Final\Runebound-Day1-Net.exe' -screen-fullscreen 0 -screen-width 1280 -screen-height 720
   ```

   Nếu Windows hỏi mở firewall cho player, **hủy**, báo lại; lượt USB không cần tạo rule.
2. Trên điện thoại mở đúng **Runebound NetworkLab DEV**, giữ màn hình bật, dùng ngang. Không mở nhầm ứng dụng AR.
3. Hai bên cùng nhập **Server `ws://127.0.0.1:8000`**, **Room `USB01`**. PC chọn **Người chống quái (def)**, điện thoại chọn **Người thả quái (att)**. Bấm **Kết nối** ở mỗi bên.
4. Phải thấy **Hai vai đã sẵn sàng**. PC có bộ đếm snapshot gửi tăng; điện thoại có bộ đếm nhận tăng. Nếu báo lỗi/chỉ chờ, dừng và thu log ở mục 6, chưa sửa firewall.
5. Trên điện thoại chọn **Bé Bông (0)** → **Thả mẫu** một lần, rồi **Vua Kẹo (9)** → **Thả mẫu** một lần. Chỉ hai lượt này (tổng cost 8) để không vượt energy/rate limit của backend. Hai bên cần thấy 2 quái; PC báo Spawn nhận=2. Nút mẫu dùng x=0,5/y=0,15.
6. PC bấm **Đổi snapshot**. Hai bên phải cùng HP **87**, Điểm **123**, Còn **117,5 s**, Quái **2**; marker cùng vị trí quy đổi, HP quái lần lượt 23 và 227, y=0,25.
7. PC bấm **Bắn mẫu** một lần. Điện thoại cần tăng Shot nhận lên 1, thấy nét mẫu màu `#77dfea` trong khoảng 0,52s nếu quan sát kịp. Báo riêng kết quả bộ đếm và hình ảnh, không suy ra hình ảnh đạt chỉ từ bộ đếm.
8. PC bấm **Kết thúc (def)**. Điện thoại nhận Defender thắng; sau khi xử lý nốt message đang gửi, bộ đếm snapshot phải dừng tăng. Hai bên bấm **Rời phòng** trước bài tiếp.

Đây là các thao tác dữ liệu mẫu; không nghiệm thu gameplay combat/vẽ/sát thương hoặc AR từ lab này.

## 5. Đổi vai và tình huống lỗi

- **Đổi vai:** room mới `USB02`, điện thoại def, PC att. Lặp hai spawn ở PC; điện thoại bấm Đổi snapshot/Bắn mẫu/Kết thúc. Xác minh cả chiều Android gửi state/shot/end và Android nhận spawn.
- **Rời phòng:** room mới `USB03`, khác vai; chờ ready rồi điện thoại bấm Rời phòng. PC cần báo đối thủ rời, dừng đồng bộ. Bấm Rời phòng ở PC trước khi nối lại.
- **Vai trùng:** room mới `USB04`; PC def nối trước, điện thoại cũng def nối sau. Điện thoại phải báo vai đã có người, không ready. Rời phòng cả hai.
- **Lỗi server có kiểm soát (tùy chọn):** sau khi rời phòng, điện thoại đổi server sang `ws://127.0.0.1:8001` (không tạo reverse cổng này), nối room mới. Cần báo lỗi trong khoảng deadline 8s, không giả ready. Trả server về 8000 sau đó. Không dừng backend hoặc xóa reverse đang dùng để tạo lỗi.

## 6. Kiểm tra WS/Android cleartext bằng bằng chứng

Sau khi mở app và thử nối, lấy đúng PID rồi chỉ lọc log của ứng dụng:

```powershell
$runeboundPidText = & $adb -s $runeboundSerial shell pidof com.runebound.sketchdefense.networklab.dev
$runeboundPid = "$runeboundPidText".Trim()
if ($runeboundPid -notmatch '^\d+$') { throw 'Expected one running DEV app PID; open it and retry' }
$runeboundPhoneLog = '.\evidence\local\networklab-phone-' + (Get-Date -Format 'yyyyMMdd-HHmmssfff') + '.log'
& $adb -s $runeboundSerial logcat -d "--pid=$runeboundPid" -v threadtime 'Unity:I' 'AndroidRuntime:E' '*:S' |
  Select-String -Pattern '\[Runebound.NetDev\]|\[Runebound.Net\]|CLEARTEXT|cleartext|not permitted|Exception|FATAL EXCEPTION' |
  Tee-Object -FilePath $runeboundPhoneLog
```

Không xóa logcat toàn máy. Diagnostic chỉ có trong Android development package riêng, ghi `development`, quyền `internet`, `cleartext_default` và `cleartext_127.0.0.1`; lỗi diagnostic vẫn log exception thật. API chính thức: [NetworkSecurityPolicy](https://developer.android.com/reference/android/security/NetworkSecurityPolicy).

- Nếu nối room và trao đổi dữ liệu thành công, ghi **WS qua USB đạt trên APK/device này**.
- `cleartext_127.0.0.1=True` chỉ là kết quả chính sách Android; chưa chứng minh ClientWebSocket/IL2CPP nối thành công. `False` hoặc log CLEARTEXT bị chặn cần đối chiếu với lỗi kết nối thật.
- `connect_WebSocketException` riêng lẻ chưa đủ kết luận lỗi cleartext: kiểm tra health trên PC, mapping reverse, thiết bị online, room/role và log trước.
- Unity `DevelopmentOnly` điều khiển plain HTTP của UnityWebRequest; transport hiện là .NET ClientWebSocket, vì vậy phải thử thật, không đồng nhất hai API. Xem [Unity 6000.6 DevelopmentOnly](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityeditor/insecurehttpoption/developmentonly).

**Kết luận sau thử:** WS đã đạt dù policy False, nên **không áp dụng NSC hoặc đổi Manifest**. Mẫu dưới chỉ giữ làm tài liệu dự phòng nếu một phiên/build khác có bằng chứng bị chặn; chưa được triển khai. Khi đó đề xuất sinh resource/manifest riêng lúc build **development + package DEV**, không đặt một manifest mở chung cho mọi build:

```xml
<network-security-config>
    <base-config cleartextTrafficPermitted="false" />
    <domain-config cleartextTrafficPermitted="true">
        <domain includeSubdomains="false">127.0.0.1</domain>
    </domain-config>
</network-security-config>
```

Manifest của bản dev mới sẽ trỏ `android:networkSecurityConfig="@xml/runebound_dev_network_security"`; build release không đóng gói resource/attribute này. Không bật cleartext toàn cục cho release, không thêm CA hay bỏ xác minh TLS. `debug-overrides` trong XML là cho trust anchors, không phải cách đặt cleartext riêng debug; cần điều kiện ở bước build. Cấu trúc theo [Android Network Security Configuration](https://developer.android.com/privacy-and-security/security-config). Chưa có bằng chứng yêu cầu sửa nên hiện chưa thêm config.

## 7. Dọn dẹp ngay sau buổi thử

Hai client bấm **Rời phòng**, đóng app/cửa sổ, rồi chạy trước khi rút cáp:

```powershell
& $adb -s $runeboundSerial reverse --remove tcp:8000
& $adb -s $runeboundSerial reverse --list
```

**Người dùng đã xác nhận tắt reverse sau phiên kiểm thử này.** Giữ hai lệnh trên để dọn sau các lần tái thử. Không dùng remove-all/kill-server, không gỡ app hoặc xóa dữ liệu. USB không thay profile/firewall nên không cần lệnh đổi mạng. Nếu về sau đã duyệt và dùng LAN, dọn đúng rule `Runebound-Day1-Dev-8000`, đưa binding về loopback và khôi phục profile đã lưu theo mục 5 của `17_DAY1_LAN_DEVELOPMENT_PLAN.md`.

## 8. Mẫu báo kết quả

```text
Thiết bị/Android: POCO X4 GT / Android 13
APK: Runebound-NetworkLab-DEV.apk
SHA-256: b748f937fad2835cedc674665a576bf6565e79b3acf80206bce010a15756cb52
Cài bản DEV song song: PASS / FAIL
adb reverse 8000 và health PC: PASS / FAIL
NetDev log: internet=... cleartext_127.0.0.1=...
USB01 PC def / phone att: ready..., spawn..., snapshot..., shot counter..., shot visual..., end...
USB02 phone def / PC att: ...
USB03 left: ...
USB04 full: ...
Lỗi UI/render/input/WS và log đã lọc: ...
Đã tắt adb reverse sau thử: CÓ / CHƯA
```

Kết quả USB hiện tại đã được ghi ở mục 10. Mẫu trên dành cho các lượt tiếp theo; không tự kế thừa PASS sang build mới hoặc sang AR/gameplay. Chỉ xét Wi-Fi nếu USB có giới hạn cụ thể; hỏi riêng từng bước profile và firewall như báo cáo 17. Không tạo cloud/tunnel.

## 9. File và commit đề xuất

Lượt build trước đã thêm `Editor/NetworkLabDevelopmentBuild.cs`, `Scripts/Net/NetworkLabDevelopmentDiagnostics.cs` (cùng .meta), `tools/verify_networklab_dev_apk.py` và tài liệu này; sửa CanvasScaler trong scene/builder NetworkLab, phương án LAN và tool in plan theo ưu tiên USB/LocalSubnet. Lượt phân tích kết quả thiết bị hiện tại chỉ sửa tài liệu 18, checklist và PROGRESS. Reference, HTML cũ, model/inference/training, source, ProjectSettings và package manifest/lock được giữ nguyên trong lượt phân tích.

Đề xuất commit: `feat: add isolated NetworkLab dev APK and USB test guide`. Chưa stage/commit/push; không commit build/evidence local hoặc secret.

## 10. Nghiệm thu chức năng USB thực tế — 06/12/2026

Nguồn kết quả: người dùng thực hiện trên PC Windows và **POCO X4 GT / Android 13**, với APK NetworkLab DEV và ADB Reverse USB. Đây là kết quả kiểm thử thủ công do người dùng báo lại, không phải một lượt automated test mới do agent chạy.

| Bài thử | Kết quả người dùng xác nhận |
| --- | --- |
| USB01: PC def / POCO att | **PASS 8/8** |
| USB02: POCO def / PC att | **PASS 8/8** |
| USB03: Left | **PASS 5/5** |
| USB04: Full / Duplicate Role | **PASS 5/5** |
| Tổng tiêu chí thủ công của bốn bài | **PASS 26/26** |

Các điều kiện chuẩn bị cũng đạt: ADB Connection, Backend Health (`ok=True`, `database_configured=True`), cài APK DEV sau khi xử lý Install via USB, reverse `tcp:8000 tcp:8000`, HTTP health trên điện thoại. Người dùng xác nhận spawn, snapshot, shot counter, shot rendering, end và rời phòng hoạt động đúng; reverse đã tắt sau thử. Những điều kiện chuẩn bị không cộng thêm vào con số 26.

Runtime evidence: `evidence/local/networklab-phone-20261206-171214763.log`, UTF-16 có BOM, 2.274 byte, SHA-256 `100c7dd9ead04b82ef93d9cd81430fcd613585272ea3cebdf2856dd00714a4f2`. Log ghi một AssetPackManager ClassNotFoundException lúc **16:58:24.519**, diagnostic lúc **16:58:27.553**, và một `leave_ObjectDisposedException` lúc **17:08:59.013**, cùng PID **9159**. Thời gian lấy theo nội dung log, không theo thời gian đặt tên file.

Log đã lọc chỉ xác nhận các dòng runtime trên; không chứa đủ trace/payload để agent tự tái dựng từng tiêu chí hoặc gán warning Leave cho USB03/USB04. Tổng 26/26 và việc dọn reverse dựa trên xác nhận của người dùng. File APK cục bộ vẫn có SHA-256 `b748f937fad2835cedc674665a576bf6565e79b3acf80206bce010a15756cb52`; không rebuild hoặc thay artifact baseline.

**Kết luận nghiệm thu:** Android–PC qua USB **đạt kiểm thử chức năng trong phạm vi NetworkLab**, có hai vấn đề runtime còn mở. Không đánh dấu log sạch lỗi, gameplay đầy đủ, AR, Wi-Fi, WSS/4G hoặc cloud đã đạt từ kết quả này.

## 11. Phân tích hai vấn đề runtime — chỉ đề xuất, chưa sửa source

### 11.1. Leave Room / WebSocket Lifecycle

**Mức ưu tiên đề xuất: P2 / trung bình, xử lý trước AssetPackManager.** Một warning có thật; chưa làm hỏng các tiêu chí chức năng theo người dùng. Nó có thể biến thao tác rời phòng bình thường thành trạng thái `Failure` trên UI/log, và bộc lộ rủi ro khi đóng/nối lại nhanh. Tác động reconnect/race chưa được kiểm chứng bằng bài stress riêng.

Đường đi đã xác nhận trong source:

- `Day1NetworkLab.LeaveButton()` (dòng 147) bắt exception từ `await Leave()` rồi gọi `Fail("leave_" + type)`. Đây là nguồn tạo đúng chuỗi warning trong log; `Fail` không phân biệt đóng có chủ đích với lỗi kết nối.
- `Leave()` (139–144) đặt Ready/Connected=false, lấy socket hiện tại ra biến local và gỡ field trước khi await `Disconnect()`. Việc gỡ field là có ích, nhưng không chờ các I/O của socket cũ hoàn tất.
- `RoomSocket.Disconnect()` (86–95) kiểm tra `socket.State == Open`, gọi `CloseOutputAsync` với deadline 2s và cuối cùng `Dispose()`. Không lưu/dùng chung closing task, không phối hợp với sender/receiver đang chạy.
- `ReceiveLoop()` được chạy fire-and-forget (32); `finally` (83) gọi `ClientWebSocket.Abort()` trên luồng nền, cả khi vừa nhận close frame bình thường. Nó không qua cờ `RoomSocket.disposed` của wrapper.
- `Send()` có sender mutex nhưng `Disconnect()` không dùng mutex đó; đường lỗi send cũng gọi Abort. `full`, `left`, lỗi nhận/giao thức và teardown cũng có các đường Dispose.

**Cơ chế nguyên nhân có độ tin cậy cao:** thiếu một chủ sở hữu trình tự shutdown và thiếu đồng bộ với I/O đang chạy. Receiver/send có thể Abort/Dispose socket bên dưới trong lúc Disconnect đang kiểm tra trạng thái hoặc await gửi close. Kiểm tra State trước rồi sử dụng không giữ quyền sở hữu socket trong suốt thao tác.

Đối chiếu thêm mã IL2CPP sinh cho build (`Library/Bee/artifacts/Android/il2cppOutput/cpp/System__11.cpp`, chỉ đọc): `ClientWebSocket.Abort()` đi tới Dispose; `CloseOutputAsync()` gọi `ThrowIfNotConnected()`, nơi trạng thái disposed ném ObjectDisposedException. Điều này hỗ trợ cơ chế race trên đúng runtime của build; chưa phải một lần tái hiện có kiểm soát.

Không quy kết đơn giản là “Dispose gọi hai lần”: wrapper hiện đã có guard `disposed`, nhưng guard đó không bảo vệ toàn bộ close/receive/send và Abort trực tiếp ở lớp bên dưới. Sau full/left, lab cũng còn giữ reference wrapper đã Dispose tới khi người dùng Leave; đây là trường hợp cần kiểm tra tính idempotent, không đủ để khẳng định riêng nó gây warning đã ghi.

**Giới hạn RCA:** log chỉ có tên exception và phần stack Task, không có stack đầy đủ của close/dispose hay thứ tự message. Chưa chứng minh chính xác throw site, thao tác USB nào kích hoạt hoặc có phải close đang tranh chấp với receive/send. Không ghi race đã tái hiện hoặc đã sửa.

Phương án sửa nhỏ được đề xuất, chờ duyệt:

1. Một closing task cho mỗi connection; các lần Leave/Disconnect lặp dùng cùng kết quả. Dừng nhận lệnh gửi mới khi bắt đầu đóng, phối hợp send đang chờ và close trong một deadline tổng rõ ràng.
2. Lưu và quan sát receive task; close handshake và Abort/Dispose có một nơi quyết định thứ tự. Abort vẫn là lối thoát khi timeout/mất kết nối; không Abort vô điều kiện từ receiver trong lúc owner đang đóng bình thường.
3. Đóng full/left/already-closed là thao tác có thể gọi lặp an toàn. Ràng buộc callback/kết quả async vào đúng instance/phiên để task socket cũ không đổi UI hoặc Dispose connection mới.
4. Phân biệt đóng có chủ đích, hủy dự kiến và lỗi thật. Chỉ công nhận đóng thành công sau khi đã hoàn tất cleanup hoặc biết connection đã đóng; không nuốt mọi ObjectDisposedException hay che lỗi để đạt test.

Giữ transport ClientWebSocket, schema/reference, vai, nhịp snapshot và các deadline hữu hạn; không thêm message/dependency hoặc đổi kiến trúc. Quy tắc một send/một receive song song tham chiếu [Microsoft ClientWebSocket](https://learn.microsoft.com/en-us/dotnet/api/system.net.websockets.clientwebsocket).

### 11.2. AssetPackManager ClassNotFoundException

**Mức ưu tiên đề xuất: P3 / thấp đối với baseline này.** Log có exception level Error ở startup, nhưng diagnostic chạy tiếp sau đó và người dùng hoàn thành 26/26. Không thấy bằng chứng nó chặn NetworkLab, gây crash hay là nguyên nhân của lỗi Leave. Không kết luận mọi cách dùng asset packs đều an toàn.

Cơ chế đã tìm được bằng kiểm tra chỉ đọc Java bytecode của `unityLibrary/libs/unity-classes.jar` thuộc Gradle build: constructor `com.unity3d.player.PlayAssetDeliveryUnityWrapper` dùng ClassLoader để nạp đúng lớp `com.google.android.play.core.assetpacks.AssetPackManager`, bắt ClassNotFoundException, ghi `exception.toString()` qua Unity `logError` rồi return. Cơ chế này khớp cả thông điệp và việc app tiếp tục hoạt động. Chuỗi AssetPackManager cũng hiện diện trong `classes.dex` của APK; không có lời gọi AssetPacks trong source dự án hoặc source package đã tìm kiếm.

Nguyên nhân trực tiếp là API Java Play Asset Delivery không có trên classpath app khi Unity wrapper dò nó. Bản lab được build APK thông thường, không phải AAB/PAD; Gradle hiện không khai báo dependency `com.google.android.play:asset-delivery`/PlayCore được tìm kiếm. [Unity AndroidAssetPacks](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/android/androidassetpacks) cũng mô tả các API này phụ thuộc thư viện Play delivery. Không coi đây là lỗi thiếu quyền INTERNET, lỗi WebSocket hoặc lý do đổi cleartext policy. Không gán một mã bug/fix version Unity cụ thể khi chưa có bằng chứng.

Đề xuất giữ thành known issue, theo dõi trên cold start và kiểm tra riêng nếu sau này thật sự dùng tải asset packs. Nếu PAD trở thành yêu cầu, mới đánh giá dependency tương thích và xin phép trước khi cài/thay build. Không thêm Play dependency, nâng Unity, sửa package cache hay lọc bỏ exception chỉ để log trông sạch. Lượt này chưa sửa gì để xử lý vấn đề đó.

## 12. Milestone kế tiếp đề xuất — chờ người dùng xác nhận

**M1: làm chắc lifecycle NetworkLab, bảo toàn baseline USB đã đạt.** Phạm vi dự kiến chỉ `RoomSocket.cs`, các điểm nối lifecycle trong `Day1NetworkLab.cs` và kiểm thử hồi quy tương ứng; chỉ bổ sung diagnostic nhỏ nếu cần bắt đầy đủ thứ tự lỗi. Không đổi gameplay, giao thức, model, dependency, manifest hoặc mạng.

Điều kiện nghiệm thu dự kiến:

- Bài thử đóng có kiểm soát khi receive/send còn chạy; Leave lặp, sau full/left, lúc chưa ready và sau mất USB không treo hay tạo warning giả cho đóng dự kiến.
- Shutdown có deadline tổng; timeout/lỗi bất ngờ vẫn được ghi đúng nguyên nhân, không đánh dấu PASS bằng cách nuốt exception.
- Callback/task phiên cũ không làm hỏng phiên mới; thử lặp 20 chu kỳ/role tự động trên PC và tái thử nhanh trên POCO.
- Hồi quy 38 EditMode, 4 case player PC và 26 tiêu chí thủ công Android–PC; không dùng kết quả baseline thay cho kết quả candidate.
- Candidate PC/APK dev ở đường dẫn mới; giữ nguyên APK/hash và log baseline. Kiểm tra cleanup reverse và rooms về 0 sau thử.

**M2: nghiệm thu AR riêng theo báo cáo 15**, trên APK AR Fix có sẵn: ARSession, plane/đặt sân, camera/render/input/fallback và ONNX. Kết quả NetworkLab không đóng gate AR hoặc gameplay Ngày 1–3. Chưa triển khai M1/M2 trong lượt phân tích này.

USB đã đủ kiểm thử chức năng phòng nên chưa có nhu cầu mở LAN/firewall/cloud hoặc đổi NSC. Theo yêu cầu người dùng, báo cáo và phạm vi trên được trình trước khi sửa source; chưa commit/push, build mới, cài dependency hoặc triển khai thay đổi. Commit tài liệu có thể đề xuất sau khi duyệt: `docs: record USB device acceptance and lifecycle RCA`.
