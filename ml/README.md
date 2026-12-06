> **Ghi chú phạm vi mới (06/12/2026):** Tài liệu M0 được giữ làm lịch sử. Nội dung về k-NN, không có multiplayer, bộ HTML cũ và kế hoạch ba tuần đã được thay thế bởi prompt mới: multiplayer, CNN Quick, Draw! chạy trong Unity, kế hoạch bốn ngày. Chuẩn đối chiếu là `reference/`; xem [khảo sát mới](../docs/08_PROJECT_SURVEY.md).

# Machine Learning — chỗ dành cho M3

M0 chưa có dataset, model, training hoặc evaluation của đồ án.

```text
data/raw/        Bản vẽ gốc và thông tin nguồn (mặc định Git bỏ qua)
data/processed/  Dữ liệu sau chuẩn hóa (Git bỏ qua)
artifacts/       Model, metrics và confusion matrix (Git bỏ qua)
```

Ở M3 cần data manifest, nguồn/giấy phép/sự đồng ý đóng góp, split theo nhóm trước augmentation, preprocessing dùng chung train/inference, baseline k-NN, validation unknown và báo cáo test. Chỉ các artifact đã được kiểm tra và lựa chọn mới được đưa vào bản phát hành. Không lấy scikit-learn cài toàn cục làm bằng chứng đã có AI cho đồ án.
