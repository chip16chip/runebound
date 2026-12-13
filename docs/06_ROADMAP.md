> **Ghi chú phạm vi mới (06/12/2026):** Tài liệu M0 được giữ làm lịch sử. Nội dung về k-NN, không có multiplayer, bộ HTML cũ và kế hoạch ba tuần đã được thay thế bởi prompt mới: multiplayer, CNN Quick, Draw! chạy trong Unity, tiến độ 11 ngày (02–12/12/2026, chia 4 giai đoạn). Chuẩn đối chiếu là `reference/`; xem [khảo sát mới](08_PROJECT_SURVEY.md).

# Kế hoạch ba tuần

Kế hoạch theo ngày làm việc dự kiến, không phải cam kết đã hoàn thành. Mỗi milestone dừng để người dùng xác nhận trước khi chuyển tiếp; thời gian phản hồi/cài đặt có thể đổi lịch.

| Thời gian | Milestone | Sản phẩm để nghiệm thu |
|---|---|---|
| Ngày 1–2 | M0 Environment | Công cụ chạy thật, Docker smoke, Editor và ADB, repo/tài liệu; xác nhận |
| Ngày 3–4 | M1 Unity Core | Menu, sách sáu phép, tutorial, arena 3D, chuột/chạm, pause/resume/menu; xác nhận |
| Ngày 5–8 | M2 Gameplay | Nhiều nét giữ nguyên hình, projectile hit, 10 cấu hình màn, quái/boss, damage có trần, win/lose; xác nhận |
| Ngày 9–11 | M3 ML | Thu dataset, split, preprocessing, k-NN, metrics/OOD, inference FastAPI và Unity integration; xác nhận |
| Ngày 12–14 | M4 Docker/Cloud | Backend Compose kết nối MySQL, Cloud MySQL Free, HTTPS, ghi/đọc lại cùng UUID, retry; xác nhận |
| Ngày 15–18 | M5 AR/Build | AR Foundation+ARCore, plane placement trên POCO X4 GT, fallback; exe Windows và APK chạy thật; xác nhận |
| Ngày 19–21 | M6 Testing/Docs | Test tích hợp, cân bằng, hiệu năng, sửa lỗi, báo cáo, demo và bằng chứng cuối kỳ; xác nhận |

## Giữ phạm vi

- Sáu mẫu theo HTML; không phát triển thêm kho spell lớn hoặc CNN trước baseline k-NN.
- Tối đa 10 loại quái; dùng asset miễn phí hợp lệ và biến thể gọn, animation đơn giản.
- Một game loop, một backend, một MySQL; không tài khoản người chơi, multiplayer hay chống gian lận cấp thương mại. Local tận dụng MySQL Server đang có, không cài PostgreSQL.
- Android AR Optional + 3D fallback, Windows 3D. Không iOS/WebGL.
- Ưu tiên chơi được trọn 10 màn trước khi thêm hiệu ứng.

## Rủi ro cần xử lý sớm

1. Docker/WSL và lần build Android đầu: xác minh công cụ ở M0; build và device issues cần chừa thời gian ở M5.
2. Dữ liệu người thật: bắt đầu thu sớm trong M3, không chỉ nhân bản template để làm đẹp accuracy.
3. Cloud Free cold start/quota: có warm-up, timeout, lưu hàng đợi và bằng chứng DB; không tự nâng gói.
4. AR: model có hỗ trợ không bảo đảm mọi ROM; kiểm tra package/camera/tracking thực tế.
5. Đường dẫn Unicode: Python đã xử lý với -X utf8. Giữ Unity 6000.6.3f1 hiện có. Nếu Gradle/NDK thực sự lỗi đường dẫn, cân nhắc bản sao đường dẫn ASCII sau khi đánh giá; không tự di chuyển dự án gốc hoặc hạ phiên bản Editor.

## Bộ bằng chứng cuối kỳ

Exe chạy thật; APK chạy thật; video plane placement/di chuyển camera; cấu hình đủ 10 màn; video projectile nhiều nét; data manifest/split/metrics/confusion matrix; Docker logs + Compose; Cloud session/event cùng UUID được ghi và đọc lại sau restart; tài liệu cài đặt/demo và bảng lỗi còn lại. Thiếu bằng chứng nào thì ghi tiêu chí đó chưa hoàn thành.
