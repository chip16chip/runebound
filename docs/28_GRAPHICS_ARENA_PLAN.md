# Kế hoạch cải thiện đồ họa và sân đấu

Nhánh đề xuất: `day4-graphics`, tách từ `day4-release` (commit `1ce03e6`). Chỉ tick khi có kiểm tra thật (ảnh trước/sau, log FPS, kết quả test).

## Vì sao cần làm

Theo quyết định ngày 11/12, bản nộp chưa chốt vì đồ họa còn sơ sài. Gameplay, AI, multiplayer và cloud đều đã đạt. Vì vậy phần này **chỉ đổi phần nhìn**. Không đổi `GameRules`, `GameSession`, giao thức phòng hay cân bằng, để 4 kịch bản multiplayer và các test hiện có vẫn đạt.

## Hiện trạng (đọc từ code và ảnh chụp)

| Phần | Hiện có | Vấn đề khi nhìn |
|---|---|---|
| Mặt sân | `ArenaMinimal.prefab`: một khối cube dẹt 0,6 × 0,9 m, vật liệu `Arena.mat` màu xanh rêu đậm, không có texture | Trông như một tấm phẳng; không thấy đường quái đi, không thấy đâu là cổng, đâu là điểm sinh quái |
| Cổng | Một cube 0,16 × 0,1 × 0,025 m (`Gate.mat`) | Không giống cổng; khi cổng mất máu không có phản hồi trên sân |
| Quái | `ArenaView.CreateMonster`: sphere/capsule/cube theo tier, một thanh tối làm "mắt", thanh HP 2 quad | 10 loại quái chỉ khác màu và kích thước; không có biểu cảm như bản HTML gốc (tai, mắt, miệng, hào quang) |
| Đạn phép | `LineRenderer` rộng 4 mm, vật liệu đặc, 2 màu (nhận diện được / vẽ tự do) | Mảnh, không phát sáng; khó thấy trên điện thoại, nhất là trong AR |
| Trúng/chết | Một sphere phóng to rồi biến mất sau 0,5 s | Không có hạt, không có số sát thương, không có nháy trúng đòn |
| Ánh sáng, nền | Skybox mặc định của Unity, không sương; URP Mobile có HDR, render scale 0,8, MSAA tắt; có `DefaultVolumeProfile` chứa Bloom | Sân 3D (fallback) nhìn như cảnh test |
| Giao diện | Nút là hình chữ nhật phẳng, rất to (ảnh `evidence/local/day2-phone-start-20261208.png`), font mặc định | Khác xa menu HTML gốc (nền gradient, chữ tiêu đề có hào quang, nút bo góc) |

Ràng buộc: điện thoại POCO X4 GT đã báo `low_memory` thường xuyên (PSS ~476 MB), nên mọi thứ thêm vào phải nhẹ: ưu tiên mesh dựng bằng code, texture nhỏ sinh lúc chạy, dùng lại vật liệu (`ArenaView.Mat` đã cache), không thêm asset nặng.

## Nguyên tắc

1. **Chỉ phần nhìn.** Logic trận, mạng và dữ liệu TiDB giữ nguyên. Mọi thay đổi nằm trong `ArenaView`, prefab sân, vật liệu, scene và phần dựng UI trong `MatchController`.
2. **Giữ phong cách bản HTML gốc** (`unity/runebound_demo_with_menu.html`): nền xanh đêm `#080e1d`, nét phép xanh ngọc `#68e1db`, vàng `#ffd68a`, vòng phép đồng tâm quanh cổng, quái dễ thương có mắt và hào quang.
3. **Làm bằng code và tài nguyên có sẵn** (primitive ghép, `LineRenderer`, `ParticleSystem`, shader URP có sẵn). Không tải asset ngoài nếu bạn chưa đồng ý (xem mục Quyết định).
4. **AR là ưu tiên.** Sân phải đẹp khi đặt trên mặt bàn thật: không dựa vào skybox, có bóng dưới chân để sân "dính" vào mặt bàn.
5. **Hiệu năng không được tệ hơn:** ≥ 30 FPS trên POCO X4 GT khi có 10 quái và 5 đạn; PSS không tăng quá 30 MB so với bản `Runebound-Latest` hiện tại.

## Việc cần làm

### P0. Sân đấu (làm trước, dễ thấy nhất)

- [ ] **Mặt sân có hình:** thay cube phẳng bằng bàn đá có viền nổi 4 cạnh (4 cube mảnh). Mặt sân dùng texture 256×256 sinh bằng code: vòng phép đồng tâm và tia sáng giống `drawBackground` trong bản HTML, mờ dần về phía xa.
- [ ] **Đường đi của quái:** dải sáng nhạt từ đầu xa (`farZ`) tới cổng (`gateZ`), cộng vạch "đường cổng" phát sáng ngay trước cổng để người chơi thấy quái còn cách cổng bao xa.
- [ ] **Cổng phép thuật:** thay cube bằng 2 trụ đá + vòng cung (vòng tròn `LineRenderer` hoặc torus thấp poly) và vầng sáng elip dưới chân, có dòng chữ nhỏ "✦ CỔNG PHÉP THUẬT ✦" như bản HTML.
- [ ] **Phản hồi máu cổng trên sân:** khi cổng mất máu thì cổng nháy đỏ 0,2 s; dưới 30% HP vầng sáng chuyển đỏ và nhấp nháy chậm. Chỉ đọc `GameSession`, không đổi logic.
- [ ] **Điểm sinh quái:** vòng tím mờ ở đầu xa của sân, sáng lên mỗi khi có quái xuất hiện.
- [ ] **Trang trí viền:** 4 cột đá thấp ở 4 góc, mỗi cột có viên ngọc phát sáng (sphere + vật liệu emission); vài tảng đá nhỏ. Tổng dưới 30 object.
- [ ] **AR:** thêm bóng mờ (quad với texture tròn mờ) dưới sân và dưới từng quái; ẩn mặt phẳng phát hiện được (`DetectedPlane`) sau khi đã neo sân, để mặt bàn thật không bị phủ lưới.
- [ ] **Sân 3D (fallback):** nền gradient xanh đêm thay skybox mặc định, sương nhẹ, một đèn chính hơi vàng và một đèn ven xanh; camera giữ góc nhìn hiện tại.

Kiểm tra: ảnh trước/sau ở chế độ AR và 3D trên điện thoại, ảnh trên Windows; EditMode vẫn 83/84 (fail cũ là test shader Ngày 1–3).

### P1. Quái, phép và hiệu ứng trúng đòn

- [ ] **Quái có hình dạng riêng:** giữ thân primitive nhưng ghép thêm chi tiết theo 10 kiểu trong bản HTML (blob, lá, bí ngô, mèo, sứa, cáo, tinh linh, nấm, rồng, vua kẹo): tai/sừng/mũ, 2 mắt tròn, miệng. Viết dạng bảng dữ liệu trong `ArenaView`, không tạo prefab riêng cho từng loại.
- [ ] **Chuyển động:** nhún lên xuống và nghiêng nhẹ khi đi (đã có `Wiggle`, chỉ đổi cách hiển thị); quái quay mặt về phía cổng.
- [ ] **Trúng đòn:** quái nháy trắng 0,1 s và bị đẩy lùi một chút (chỉ hình ảnh); hiện số sát thương nổi lên (chữ 3D hoặc TextMesh), màu vàng nếu nét vẽ được nhận diện.
- [ ] **Boss:** to hơn như hiện tại, thêm vương miện và hào quang xoay dưới chân, thanh HP rộng hơn có viền.
- [ ] **Đạn phép phát sáng:** nét dày hơn (khoảng 8 mm), vật liệu additive URP Unlit, một lớp nét mờ rộng hơn phía sau làm "glow" (không cần Bloom); vệt mờ (`TrailRenderer`) theo đường bay.
- [ ] **Nổ khi quái chết:** thay sphere phóng to bằng `ParticleSystem` dùng chung (Emit theo vị trí, 15–25 hạt màu của quái) cộng 9 tia sáng như bản HTML. Quái chạm cổng thì nổ màu đỏ và rung camera nhẹ (chỉ ở sân 3D, không rung trong AR).

Kiểm tra: video 30 s một trận Dễ trên điện thoại; FPS ghi bằng log (trung bình và thấp nhất) khi có ≥ 10 quái; 4 kịch bản multiplayer `tools/test_day3_match.py` (`defwin`, `attwin`, `defleave`, `attleave`) vẫn đạt, 0 exception.

### P2. Giao diện và hậu kỳ (nếu còn thời gian)

- [ ] **Menu giống bản HTML:** nền gradient (texture nhỏ sinh bằng code), tiêu đề RUNEBOUND có bóng sáng, nút bo góc (sprite 9-slice sinh bằng code), nút chính có gradient xanh ngọc–tím. Giảm chiều cao nút để menu không tràn hết màn hình điện thoại.
- [ ] **HUD trong trận:** khung bo góc nửa trong suốt, thanh máu cổng gradient đỏ–cam, biểu tượng nhỏ cho màn/điểm/quái còn lại.
- [ ] **Bloom:** bật Bloom nhẹ trên bản Windows (`PC_RPAsset`); trên điện thoại chỉ bật nếu đo FPS vẫn ≥ 30, không thì dựa vào lớp glow giả ở P1.
- [ ] **Sách phép thuật:** vẽ 6 mẫu rune bằng `LineRenderer`/UI thay vì chỉ có chữ.

Kiểm tra: ảnh menu, HUD và sách phép trên điện thoại (dọc) và Windows.

### Đóng việc

- [ ] Build Windows và APK mới vào `builds/*/Runebound-Latest`, chuyển bản cũ vào `builds/_old/`, cập nhật `builds/README.md`.
- [ ] Đo lại trên POCO X4 GT: FPS, PSS, số lần `low_memory` trong một trận 3 phút; so với bản hiện tại.
- [ ] Một trận điện thoại 4G với PC qua Render để chắc phần nhìn mới không làm chậm mạng.
- [ ] Ảnh trước/sau vào `evidence/local/day5-graphics-*/`; cập nhật `27_DEMO_SCRIPT.md` nếu cảnh demo thay đổi.

## Thứ tự và thời lượng ước tính

| Bước | Ước tính | Ghi chú |
|---|---|---|
| P0 sân đấu | 3–4 giờ | Tác động thị giác lớn nhất, ít rủi ro vì chỉ là object tĩnh |
| P1 quái và phép | 3–4 giờ | Cần đo FPS ngay sau khi xong |
| P2 giao diện | 2–3 giờ | Bỏ được nếu sát giờ demo |
| Build, đo, bằng chứng | 1–1,5 giờ | Bắt buộc trước khi nộp |

Nếu demo vẫn là sáng 12/12: làm P0 và phần đạn/nổ của P1, rồi đóng băng. Phần còn lại để sau demo.

## Rủi ro

1. **FPS và bộ nhớ trên điện thoại:** nhiều `LineRenderer` + hạt + đèn có thể làm tụt FPS. Giảm bằng cách dùng chung vật liệu, một `ParticleSystem` cho mọi vụ nổ, không bật bóng đổ thời gian thực (dùng bóng giả bằng quad).
2. **Tỷ lệ trong AR:** sân thật chỉ 0,6 × 0,9 m, chi tiết nhỏ hơn 1 cm sẽ không thấy. Kiểm tra trên điện thoại sau mỗi bước, không chỉ trong Editor.
3. **Hồi quy multiplayer:** không động vào `MultiplayerLink`, `RoomProtocol`, `GameSession`; vẫn chạy lại 4 kịch bản sau P1.
4. **Test shader Ngày 1–3** đang fail trong batchmode; không để nó che lỗi mới: so sánh đúng danh sách test fail trước/sau.

## Quyết định của bạn

- [ ] **Dùng asset miễn phí bên ngoài không?** Đề xuất: **không**, làm hoàn toàn bằng code để nhẹ và không phải ghi nguồn. Nếu muốn đẹp hơn nhanh, có thể dùng gói mô hình CC0 (ví dụ bộ low-poly của Kenney); mình sẽ hỏi lại tên file, nguồn và dung lượng trước khi tải.
- [ ] **Bloom trên điện thoại?** Đề xuất: chỉ bật nếu đo FPS vẫn ≥ 30; mặc định dùng glow giả.
- [ ] **Phạm vi trước demo:** chỉ P0 + một phần P1 (đề xuất), hay làm đủ P0–P2 và dời demo?
- [ ] **Giao diện menu (P2)** có nằm trong phạm vi "đồ họa" bạn muốn không, hay chỉ tập trung vào sân và trận đấu?
