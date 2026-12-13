# Ngày 8–9 — Multiplayer trong game và lưu kết quả trận

Nhánh `day3-multiplayer` (chưa commit). Kế hoạch: `23_DAY3_PLAN.md`. Bằng chứng nằm trong `evidence/local` (Git ignore).

## Tóm tắt (10/12/2026)

| Hạng mục | Kết quả | Bằng chứng |
|---|---|---|
| Test backend | **22/22 đạt** | `day3-pytest-20261210b.txt` |
| EditMode | **74/75**. Test hỏng duy nhất là `ArenaShadersHaveActiveUrpForEveryQuality` (Ngày 1–3, chỉ hỏng khi chạy batchmode, đã ghi ở báo cáo 20) | `day3-editmode-20261210T*.xml` |
| Backend Docker → TiDB Cloud | **Đạt.** `docker-compose.cloud.yml` healthy. Gửi `POST` hai lần cùng UUID: lần đầu 201, lần sau 200, `GET` thấy đúng 1 bản ghi | `day3-tidb-docker-20261210.txt` |
| Hai bản Windows cùng PC: trận đủ 120 s, bên chống thắng | **Đạt.** Cả hai bên kết thúc cùng kết quả. 1108 `state` gửi và nhận đủ (≈ 9,2 Hz), 80 phát bắn, 41 lượt thả. Lưu **1** bản ghi `winner=def` lên TiDB | `day3-match-20261210T131308Z/` |
| Hai bản Windows: bên thả thắng | **Đạt.** Cổng thủng ở giây 28. Lưu **1** bản ghi `winner=att` | như trên |
| Rời phòng giữa trận (luật cũ) | Đạt trên Windows lúc 13:13Z: bên còn lại dừng trận, không lưu. Luật này đã thay, xem "Rời trận = xử thua" | như trên |
| Điện thoại–PC qua USB (APK `Online2`) | **Đạt 2 trận.** `USB1`: điện thoại chống bằng AR, PC thả, bên thả thắng ở giây 91. `USB2`: đổi vai, bên chống thắng sau 120 s. Mỗi trận 1 bản ghi (201). Trận thứ ba lộ lỗi rời trận, xem dưới | `day3-phone-usb-*20261211*` |
| Rời trận = xử thua (luật mới) | **Đạt.** Windows tự chơi: 4/4 kịch bản (`defleave`, `attleave`: bên ở lại thắng, 1 bản ghi). Điện thoại–PC: `F1` PC (thả) bấm Rời trận ở giây 35, điện thoại (chống, AR) thắng; `F2` điện thoại (thả) bấm Rời trận ở giây 25, PC thắng. Mỗi phòng 1 bản ghi `winner=def`, 0 exception | `day3-match-20261210T135942Z/`, `day3-phone-usb-forfeit-*` |
| Build cuối | `builds/Windows/Runebound-Day3-Win4`, `builds/Android/Runebound-Day3-Online3.apk` (SHA-256 `e14ac29a57a8a41a…`). EditMode 74/75, pytest 22/22 | `day3-build-*-20261210T205207.log` |
| Bộ nhớ điện thoại | `APP_CMD_LOW_MEMORY` 6 lần trong buổi USB đầu (chủ yếu trận AR) và nhiều lần trong buổi thử lại, kể cả lúc ở menu. PSS khoảng 476 MB. App không bị đóng. Chưa có số FPS (`gfxinfo` không đo được surface của Unity) | như trên |

## Cách chạy bài thử hai bản Windows

Bản Windows có chế độ tự chơi, chỉ bật khi thêm tham số `-rb-match` (`MatchController.Probe.cs`). Chế độ này chỉ thay bàn tay người chơi: chọn menu Online, nhập server và phòng, rồi bắn hoặc thả quái qua đúng code của thao tác chạm. Socket, luật chơi, `state`/`shot`/`end` và việc lưu trận đều là code thật.

```powershell
docker compose -p runebound-cloud -f docker-compose.cloud.yml up -d --build
.venv\Scripts\python.exe tools\test_day3_match.py --player builds\Windows\Runebound-Latest\Runebound.exe
```

Bốn kịch bản: `defwin`, `attwin`, `defleave`, `attleave`. Mỗi kịch bản dùng mã phòng riêng. Script kiểm tra hai bên cùng kết quả, `state` có chạy, đúng 1 bản ghi mỗi trận (0 bản ghi nếu có người rời phòng), không có exception.

## Lỗi tìm thấy và đã sửa hôm nay

**Server ngắt kết nối bên thả quái khi thả đúng lúc vừa đủ năng lượng (P1).** Lần chạy đầu, kịch bản `attwin` dừng ở giây 13 với `failure=server_closed`. Nguyên nhân: đồng hồ năng lượng ở máy bên thả và ở server lệch nhau vài chục ms do độ trễ mạng. Một lượt thả gửi đúng lúc vừa đủ năng lượng có thể đến server sớm hơn một chút, server báo `Insufficient energy` rồi đóng socket với mã 1008, trận bị hủy cho cả hai người. Người chơi thật bấm thả liên tục cũng sẽ gặp lỗi này.

Sửa ở hai phía:
- Server (`backend/main.py`): lượt thả thiếu năng lượng bị **bỏ qua**: không chuyển tiếp, không trừ năng lượng, có ghi log. Server không còn ngắt kết nối vì lỗi này. Tin nhắn sai định dạng, sai vai hoặc gửi quá nhanh vẫn bị ngắt như cũ. Test `test_energy_is_checked_on_server` đã cập nhật: lượt thả thứ 6 bị bỏ qua, trận vẫn tiếp tục.
- Client (`GameRules.CanAffordSummon`): khi chơi online, bên thả chỉ được thả nếu còn dư ít nhất 0,25 năng lượng (khoảng 0,2 s). Khi năng lượng đầy 10 thì không cần dư, vì server cũng giới hạn ở 10. Đã thêm test EditMode `OnlineSummonKeepsAJitterMargin`.

Sau khi sửa, cả bốn kịch bản đều đạt và log backend có 0 lượt thả bị bỏ qua.

**Một bên thoát thì bên kia vẫn chơi tiếp (P1, bạn phát hiện khi thử điện thoại).** Trận thứ ba phòng `USB2`: điện thoại bấm Menu giữa trận. Nút này chỉ mở menu, socket vẫn mở (server còn `rooms: 1`), nên PC không nhận `left` và tiếp tục chơi tới hết 120 s, rồi lưu bản ghi `USB2 def, cổng 24` lúc 13:49:54Z. Bản ghi đó **không phải kết quả thật**.

Theo yêu cầu của bạn, đổi luật: rời trận thì bị xử thua, đối thủ được báo và thắng luôn.
- `MatchController`: giữa trận online, nút Menu mở hộp "Rời trận online?" (Ở lại / Rời trận). Rời trận thì máy đó hiện "BẠN THUA" và rời phòng. Ứng dụng bị đưa xuống nền (`OnApplicationPause`) cũng tính là rời trận.
- Bên ở lại nhận `left` thì trận kết thúc với mình là bên thắng ("Đối thủ đã rời trận, bạn được xử thắng") và lưu kết quả. Bên thả quái cũng lưu trong trường hợp này, vì bên chống (bên thường lưu) đã rời.
- Mất kết nối tới server thì vẫn dừng trận và không tính, vì không biết bên nào thắng.
- Server (`backend/Dockerfile`): ping WebSocket mỗi 5 s, hết hạn sau 5 s, để phát hiện máy rút cáp hoặc app bị tắt đột ngột trong khoảng 10 s.
- Chế độ tự chơi rời trận qua đúng hàm của nút Rời trận; `tools/test_day3_match.py` giờ đòi bên ở lại thắng và đúng 1 bản ghi.

## Hoàn thiện sau commit `8eea7f1`

- **Báo phòng đầy rõ hơn.** Hai máy chọn cùng vai thì máy vào sau thấy hộp thoại giữa màn hình ("Phòng F1 đã có Người chống quái. Chọn vai còn lại hoặc đổi mã phòng.", nút Đóng) thay cho dòng ghi chú cuối menu. Lỗi không kết nối được server cũng hiện như vậy.
- **Lưu trận khi mất mạng.** `RunReporter` thử 3 lần; vẫn lỗi thì giữ trận trong `PlayerPrefs` (tối đa 20), gửi lại khi mở game và sau mỗi lần lưu thành công. Cùng UUID nên không trùng. `tools/test_day3_save.py` (bản Windows thật, chế độ `-rb-save-probe`): tắt backend, kết thúc một trận offline thì trận được giữ lại và màn kết thúc báo "Chưa lưu được"; bật backend, mở lại game thì trận được gửi, server có đúng 1 bản ghi `offline`; 0 exception. Bằng chứng `day3-save-20261210T143305Z/`.
- **Nút Home giữa trận (điện thoại thật).** Phòng `H1`: điện thoại chống (AR), PC thả. Bấm Home ở giây 22: điện thoại ghi `match_forfeit reason=app_paused`, PC nhận `other_left`, thắng và tự lưu (`code=201`). Server có 1 bản ghi `H1 att`. Đây cũng là lần đầu trường hợp bên thả ở lại tự lưu được thử trên máy thật. Log `day3-phone-usb-home-*`.
- **Ảnh SQL Editor TiDB.** `evidence/local/cloud/day3-sqleditor.png`: `SELECT ... FROM runebound.matches ORDER BY created_at DESC LIMIT 20`. 7 dòng thấy trong ảnh (2 offline, `ATTLE/DEFLE/DEFWI/ATTWI141823`, `F2`) khớp `GET /api/runs` đúng id, phòng, bên thắng, điểm, cổng. Bảng trên TiDB tên `matches`, API là `/api/runs`.
- **Trận gần đây.** Ảnh `day3-save-20261210T143305Z/recent-matches.png`: 20 trận đọc từ TiDB qua `GET /api/runs`. Sửa nút Quay lại bị kéo giãn khi danh sách ngắn, nền panel đục hẳn.
- Hồi quy: 4/4 kịch bản multiplayer (`day3-match-20261210T141823Z`), EditMode 74/75. Build `Runebound-Day3-Win6`.

## Việc khác trong ngày

- Gộp đoạn thả quái thành `MatchController.SummonField`, dùng chung cho thao tác chạm và chế độ tự chơi.
- Build APK phải thêm `-buildTarget Android`, vì build Windows đổi target đang chọn. Không thêm thì `Day2AndroidBuild` báo lỗi "Active build target is not Android".

## Chưa làm / giới hạn

- Hai bản Windows mới được thử bằng chế độ tự chơi, chưa có người bấm thật trên menu. Màn chờ, báo phòng đầy, Trận gần đây chưa được xem bằng mắt.
- Rút cáp hoặc tắt hẳn app giữa trận chưa thử trên điện thoại (server ping 5 s sẽ báo đối thủ rời sau khoảng 10 s).
- Chưa đo FPS trên điện thoại khi gửi `state` 10 Hz. Điện thoại báo `low_memory` thường xuyên nhưng không bị đóng app.
- Hộp thoại báo phòng đầy mới mới được kiểm tra qua code và log, chưa chụp màn hình.
- Chưa chụp ảnh SQL Editor TiDB cho các trận hôm nay. Bản ghi được đọc lại qua `GET /api/runs` từ container nối TiDB: `DEFWI131308` (def), `ATTWI131308` (att).
- Các việc mang từ Ngày 4–7 (phiên ≥ 10 phút, Tia chớp) cần điện thoại.

## Bản build (dọn 10/12)

`builds/` giờ chỉ giữ một bản mỗi nền tảng: `builds/Android/Runebound-Latest.apk` và `builds/Windows/Runebound-Latest/` (commit `5752b61`). Các bản cũ, kể cả các bản nhắc trong báo cáo này (`Runebound-Day3-Win3`, `Online2`, `Final`…), nằm trong `builds/_old/` cùng tên. Xem `builds/README.md`.
