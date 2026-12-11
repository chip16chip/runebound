# Machine Learning: model nhận diện rune

[train_runes.py](train_runes.py) train một mạng CNN nhận 6 loại hình vẽ, xuất ra `runes.onnx` để Unity chạy trực tiếp trên điện thoại và PC (Unity AI Inference, không cần mạng).

## Dữ liệu

- **Nguồn:** Google Quick, Draw! bản `numpy_bitmap` (ảnh 28×28), giấy phép CC BY 4.0.
- **Lớp:** vòng tròn, tia chớp, ngôi sao, kiếm, vương miện, rồng. Mỗi lớp lấy 5.000 ảnh đầu tiên, tổng 30.000 ảnh, không tạo thêm ảnh giả.
- **Cách tải:** script chỉ tải phần đầu file cần dùng (HTTP range) và ghi lại hash từng phần.
- **Chia tập:** 80/10/10 phân tầng theo lớp (24.000 / 3.000 / 3.000), seed 42.

## Mạng

```text
Ảnh 1×28×28
→ Conv 3×3, 16 kênh → ReLU → MaxPool 2×2
→ Conv 3×3, 32 kênh → ReLU → MaxPool 2×2
→ Fully connected 64 → ReLU → Dropout 0,15
→ Fully connected 6 (logits)
```

Train 12 epoch trên CPU, Adam (lr 0,001, weight decay 0,0001), batch 128. Lấy epoch có độ chính xác validation cao nhất.

## Kết quả (lần train đang dùng trong game)

| Chỉ số | Giá trị |
|---|---|
| Validation tốt nhất | 93,4% (epoch 11) |
| Test, 3.000 ảnh | **92,57%** |
| Lớp tốt nhất | Vòng tròn, 484/500 (96,8%) |
| Lớp kém nhất | Tia chớp, 436/500 (87,2%), hay nhầm thành rồng và kiếm |
| ONNX so với PyTorch | 30/30 mẫu khớp, sai lệch logits lớn nhất 1,91×10⁻⁶ |
| Unity Editor và Android | 6/6 mẫu thử khớp ONNX Runtime |

Artifact của lần train này: `ml/artifacts/train-20261206T032500091561Z/` (`metrics.json`, `confusion_matrix.png`, `dataset_manifest.json`, `split_indices.json`, `runes.pt`, `runes.onnx`).

## Train lại

```powershell
.\.venv\Scripts\python.exe -m pip install -r requirements\train.lock.txt
.\.venv\Scripts\python.exe -X utf8 ml\train_runes.py --per-class 5000 --seed 42
```

Tham số khác: `--epochs` (mặc định 12), `--batch-size` (128), `--threads` (4). Mỗi lần chạy tạo một thư mục mới trong `artifacts/`, không ghi đè lần trước. Muốn đưa model mới vào game thì chép `runes.onnx` vào `unity/Assets/_Runebound/Models/`.

## Thư mục

```text
data/raw/        Phần dữ liệu Quick, Draw! đã tải (Git bỏ qua)
data/processed/  Dữ liệu đã xử lý (Git bỏ qua)
artifacts/       Model, metrics, confusion matrix của từng lần train (Git bỏ qua)
```
