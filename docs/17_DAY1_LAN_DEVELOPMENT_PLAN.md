# Điện thoại–PC cùng Wi-Fi — đề xuất development, chưa kích hoạt

**Thứ tự được duyệt mới:** build NetworkLab DEV → thử USB `adb reverse tcp:8000 tcp:8000` theo `18_DAY1_NETWORKLAB_USB_TEST.md` trước. Chỉ xét LAN nếu có giới hạn USB thực tế cần xử lý. Không có điện thoại để thử chưa phải lý do chuyển sang LAN. Nếu cần LAN, hỏi riêng trước bước đổi profile và hỏi riêng lần nữa trước bước tạo firewall; không gộp hai phê duyệt.

## Trạng thái thực tế

- Đọc cấu hình ngày 06/12/2026: interface `WiFi`, InterfaceIndex **6**, IPv4 **192.168.1.205**, profile Windows **Public**. DHCP/profile/index có thể đổi; kiểm tra lại và lưu trạng thái trước khi dùng.
- Backend đang publish **127.0.0.1:8000**, MySQL không publish cổng. Chưa đổi binding, profile, firewall hoặc router.
- Đã chuẩn bị `docker-compose.lan.dev.yml` và `tools/plan_lan_development.py`; chỉ kiểm tra merge/config bằng `.env.docker.example`, không chạy container theo cấu hình LAN.
- Compose 5.6.1 hiện có đọc được `!override`; config preview xác nhận chỉ một mapping tới IP Wi-Fi, không vô tình giữ/thêm wildcard. `!override` thay toàn bộ danh sách port theo [Docker Compose merge](https://docs.docker.com/reference/compose-file/merge/).

## 1. Phương án kết nối

PC làm máy chủ backend; hai Unity client là defender/attacker cùng nhập:

```text
Server: ws://192.168.1.205:8000
Room:   IUH01
PC:     def
Phone:  att
```

Hai vai có thể đổi cho nhau. Điện thoại dùng IP Wi-Fi của PC; `127.0.0.1` trên điện thoại trỏ về chính điện thoại. Hai thiết bị cần cùng Wi-Fi, không guest/AP/client isolation.

Client chỉ cho WS loopback/RFC1918 trong Editor hoặc development build. Release từ chối WS kể cả loopback và yêu cầu WSS với xác minh TLS mặc định; không vô hiệu hoá kiểm tra chứng chỉ. Đây không phải phương án Internet/4G.

APK `Runebound-Day1-Fix.apk` là AR/ONNX lab, chưa có scene NetworkLab. Bản riêng **`builds/Android/Development/Runebound-NetworkLab-DEV.apk`** đã build/kiểm tra artifact; package `com.runebound.sketchdefense.networklab.dev`, tên Runebound NetworkLab DEV. Cài song song và thử USB trước theo báo cáo 18; chưa có kết quả ClientWebSocket/IL2CPP trên điện thoại để suy ra Wi-Fi đạt.

## 2. Binding chỉ cho phiên development đã được duyệt

Base Compose giữ loopback. File LAN là opt-in, không mang tên auto-override và không được dùng bởi lệnh Compose bình thường:

```yaml
services:
  backend:
    ports: !override
      - target: 8000
        published: "8000"
        host_ip: "${RUNEB_LAN_IP:?Use the approved private Wi-Fi IPv4 address}"
        protocol: tcp
```

Preview, không thay đổi máy:

```powershell
& .\.venv\Scripts\python.exe tools/plan_lan_development.py --ip 192.168.1.205
```

**Lệnh sau chỉ là đề xuất, chưa được chạy và cần phê duyệt trước khi bind LAN:**

```powershell
$env:RUNEB_LAN_IP='192.168.1.205'
docker compose --env-file .env.docker.local -p runebound-day1 -f docker-compose.yml -f docker-compose.lan.dev.yml up -d --no-deps backend
```

Chỉ recreate service backend trong project hiện có; không down project, không xoá volume, không publish MySQL. Cả PC lẫn điện thoại chuyển endpoint sang IP Wi-Fi vì override thay mapping loopback. Publish theo địa chỉ host được mô tả trong [Docker port publishing](https://docs.docker.com/engine/network/port-publishing/).

## 3. Firewall/profile — phải hỏi riêng trước khi thực hiện

Hiện profile là **Public**. Phương án khuyến nghị chỉ dùng mạng riêng đáng tin và rule **Private**. Cần người dùng xác nhận mạng đang dùng có phù hợp để đổi sang Private hay không; không tự đổi profile và không tạo rule Public/Any để vượt bước này. **Hỏi trước riêng bước đổi profile; sau đó hỏi lại trước riêng bước tạo rule.** Phải lưu profile ban đầu trước mọi thay đổi; ví dụ chỉ đọc/lưu metadata sau khi đã tới bước LAN:

```powershell
$runeboundProfileBefore = Get-NetConnectionProfile -InterfaceAlias 'WiFi'
$runeboundProfileFile = '.\evidence\local\runebound-wifi-before-' + (Get-Date -Format 'yyyyMMdd-HHmmssfff') + '.json'
$runeboundProfileBefore | Select-Object InterfaceAlias,InterfaceIndex,@{Name='NetworkCategory';Expression={$_.NetworkCategory.ToString()}} | ConvertTo-Json | Set-Content -LiteralPath $runeboundProfileFile
```

Đường dẫn snapshot phải được giữ lại để dọn dẹp. Chưa thực hiện thay đổi profile/rule trong lượt USB.

Khi người dùng đã duyệt profile và phạm vi firewall, đề xuất rule:

```powershell
# Ví dụ reviewable, CHƯA CHẠY. Giữ RemoteAddress LocalSubnet theo yêu cầu mới.
New-NetFirewallRule -Name 'Runebound-Day1-Dev-8000' -DisplayName 'Runebound Day1 LAN development' -Direction Inbound -Protocol TCP -LocalPort 8000 -LocalAddress 192.168.1.205 -RemoteAddress LocalSubnet -Profile Private -Action Allow
```

Chỉ TCP 8000, đúng IP PC, Private và **LocalSubnet**; không tắt Windows Firewall, không mở cho mọi profile. Nếu tên rule đã tồn tại, dừng để đối chiếu quyền sở hữu, không ghi đè rule cũ. Rule có hiệu lực ngay khi tạo theo [Microsoft Windows Firewall CLI](https://learn.microsoft.com/en-us/windows/security/operating-system-security/network-security/windows-firewall/configure-with-command-line); các tham số giới hạn scope xem [New-NetFirewallRule](https://learn.microsoft.com/en-us/powershell/module/netsecurity/new-netfirewallrule). Thao tác cần Administrator phải được duyệt riêng. Chưa thực hiện các lệnh này.

Không mở tunnel, router port forwarding hoặc tài nguyên cloud. Nếu LAN không hoạt động, trước tiên đối chiếu IP/profile/AP isolation và container port mapping; không tự nới firewall.

## 4. Kiểm thử sau khi đã duyệt và có điện thoại

1. Chỉ tới bước này khi USB không đủ và đã có phê duyệt mạng riêng. Cài APK NetworkLab DEV với package riêng; `install -r -t` chỉ cập nhật package DEV, không thay ứng dụng AR. Nếu lỗi chữ ký, hỏi trước khi gỡ/xóa dữ liệu.
2. Sau khi binding được duyệt, kiểm tra port mapping vẫn đúng IP Wi-Fi và MySQL không có host port.
3. Trên điện thoại thử `http://192.168.1.205:8000/health`, rồi hai client nhập cùng room và khác role.
4. Thử ready, spawn các tier hợp lệ, snapshot HP/score/time/monster, multi-stroke shot/color/target, end/win, rời phòng và vai trùng.
5. Đổi hai vai PC/phone; ghi platform, build hash, log/ảnh thật và kết quả từng bước. Chưa đánh dấu Android–PC PASS trước bằng chứng này.

## 5. Thu hồi sau phiên thử

Chỉ sau khi rule/LAN đã được duyệt và tạo, dùng đúng tên rule do phiên thử sở hữu; không tác động rule/container/volume khác:

```powershell
Remove-NetFirewallRule -Name 'Runebound-Day1-Dev-8000'
docker compose --env-file .env.docker.local -p runebound-day1 -f docker-compose.yml up -d --no-deps backend
```

Sau đó kiểm tra mapping trở lại `127.0.0.1:8000`. Không tự đổi lại profile mạng nếu chưa thống nhất với người dùng.

Khôi phục đúng profile trước phiên LAN, sau khi đối chiếu file snapshot ở mục 3 và đã thống nhất dọn dẹp. Nếu mở PowerShell mới, gán lại `$runeboundProfileFile` bằng đúng đường dẫn file đã ghi trước khi đổi mạng:

```powershell
# Dùng đúng file snapshot đã ghi ở mục 3, không lấy trạng thái sau thay đổi.
$runeboundSaved = Get-Content -LiteralPath $runeboundProfileFile -Raw | ConvertFrom-Json
$runeboundCurrent = Get-NetConnectionProfile -InterfaceIndex $runeboundSaved.InterfaceIndex
if ($runeboundCurrent.InterfaceAlias -ne $runeboundSaved.InterfaceAlias) { throw 'Interface changed; verify before restoring profile' }
Set-NetConnectionProfile -InterfaceIndex $runeboundSaved.InterfaceIndex -NetworkCategory $runeboundSaved.NetworkCategory
Get-NetConnectionProfile -InterfaceIndex $runeboundSaved.InterfaceIndex
```

Trạng thái khảo sát là WiFi/index 6/Public, nhưng dùng snapshot thực tế của phiên LAN thay vì hardcode. Các lệnh rule/profile chỉ dành cho phiên LAN đã được duyệt và có thể cần Administrator; phiên USB không chạy chúng.

**Nhắc dọn sau khi thử:** tắt reverse đúng cổng đã dùng, không xóa mọi mapping ADB:

```powershell
& $adb -s $runeboundSerial reverse --remove tcp:8000
& $adb -s $runeboundSerial reverse --list
```

Nếu chỉ thử USB thì đây là bước dọn mạng duy nhất; không đổi profile/firewall. Không dùng `reverse --remove-all`, `adb kill-server` hoặc xóa container/volume.
