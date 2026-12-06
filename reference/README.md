# Runebound

## Chạy
    docker compose up --build
Mở http://localhost:8000

## Chơi 2 người
- Cùng Wi-Fi: điện thoại mở http://<IP-của-máy-tính>:8000
- Khác mạng: chạy `cloudflared tunnel --url http://localhost:8000` rồi gửi link https được cấp
- Hai người nhập cùng mã phòng, chọn hai vai khác nhau

## Dữ liệu
Kết quả trận được ghi vào data/runs.jsonl trên máy chạy server (chưa phải cloud).

## Lưu ý
Camera trên điện thoại cần HTTPS (dùng link tunnel).
