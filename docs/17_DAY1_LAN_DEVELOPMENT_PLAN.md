# Điện thoại–PC cùng Wi-Fi — đề xuất development, chưa kích hoạt

## Trạng thái thực tế

- Đọc cấu hình ngày 06/12/2026: interface `WiFi`, IPv4 **192.168.1.205**, profile Windows **Public**. DHCP/profile có thể đổi; kiểm tra lại trước khi dùng.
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

APK `Runebound-Day1-Fix.apk` hiện là AR/ONNX lab, chưa có scene NetworkLab mới. Trước bài thử Wi-Fi cần build APK **development có `Day1NetworkLab.unity`**, dùng đường dẫn mới và giữ APK AR hiện có. Không tự suy ra Android ClientWebSocket/IL2CPP đã đạt từ bản Windows.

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
# Khi biết IP POCO, thêm --phone-ip <IP riêng của POCO> để thu hẹp rule dự kiến.
```

**Lệnh sau chỉ là đề xuất, chưa được chạy và cần phê duyệt trước khi bind LAN:**

```powershell
$env:RUNEB_LAN_IP='192.168.1.205'
docker compose --env-file .env.docker.local -p runebound-day1 -f docker-compose.yml -f docker-compose.lan.dev.yml up -d --no-deps backend
```

Chỉ recreate service backend trong project hiện có; không down project, không xoá volume, không publish MySQL. Cả PC lẫn điện thoại chuyển endpoint sang IP Wi-Fi vì override thay mapping loopback. Publish theo địa chỉ host được mô tả trong [Docker port publishing](https://docs.docker.com/engine/network/port-publishing/).

## 3. Firewall/profile — phải hỏi riêng trước khi thực hiện

Hiện profile là **Public**. Phương án khuyến nghị chỉ dùng mạng riêng đáng tin và rule **Private**. Cần người dùng xác nhận mạng đang dùng có phù hợp để đổi sang Private hay không; không tự đổi profile và không tạo rule Public/Any để vượt bước này.

Khi người dùng đã duyệt profile và phạm vi firewall, đề xuất rule:

```powershell
# Ví dụ reviewable, CHƯA CHẠY. Ưu tiên thay LocalSubnet bằng IP POCO khi đã biết.
New-NetFirewallRule -Name 'Runebound-Day1-Dev-8000' -DisplayName 'Runebound Day1 LAN development' -Direction Inbound -Protocol TCP -LocalPort 8000 -LocalAddress 192.168.1.205 -RemoteAddress LocalSubnet -Profile Private -Action Allow
```

Chỉ TCP 8000, đúng IP PC, Private và subnet/IP điện thoại; không tắt Windows Firewall, không mở cho mọi profile. Rule có hiệu lực ngay khi tạo theo [Microsoft Windows Firewall CLI](https://learn.microsoft.com/en-us/windows/security/operating-system-security/network-security/windows-firewall/configure-with-command-line); các tham số giới hạn scope xem [New-NetFirewallRule](https://learn.microsoft.com/en-us/powershell/module/netsecurity/new-netfirewallrule). Thao tác cần Administrator phải được duyệt riêng. Chưa thực hiện các lệnh này.

Không mở tunnel, router port forwarding hoặc tài nguyên cloud. Nếu LAN không hoạt động, trước tiên đối chiếu IP/profile/AP isolation và container port mapping; không tự nới firewall.

## 4. Kiểm thử sau khi đã duyệt và có điện thoại

1. Cài APK NetworkLab development mới, giữ dữ liệu bằng cài đè khi chữ ký phù hợp; xin phép trước nếu cần gỡ/xoá dữ liệu.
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
