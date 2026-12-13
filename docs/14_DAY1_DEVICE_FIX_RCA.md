# Ngày 1–3 — phân tích lỗi thiết bị và bản sửa

Ngày kiểm tra: 06/12/2026. Phạm vi: lab AR/ONNX, CLI và Unity MCP. Không phát triển gameplay Ngày 4–7.

## Bằng chứng đầu vào

- Đọc source dự án, ProjectSettings, manifest và packages-lock trước khi sửa. Inventory/hash trước sửa: `evidence/local/day1-fix-baseline.json`.
- Log `Runebound-Day1-Log.txt` là UTF-16, 15.850.446 byte, 63.087 dòng. Đã quét toàn file; số dòng bên dưới tính sau giải mã UTF-16.
- Thiết bị do người dùng cung cấp: POCO X4 GT / 22041216G, Android 13 / MIUI 14.0.3, OpenGL ES 3.2, ARM64 / IL2CPP.
- Log cũ: PID Unity 22718. Có đúng 10 kết quả ONNX, đủ sáu lớp; prediction và parity đều đạt, sai số lớn nhất `2.86102295E-06` (dòng 24141, 36431–37011). Đây là bằng chứng trên APK **cũ**, không tự chuyển thành kết quả của APK sửa.
- ADB ở lượt sửa hiện không thấy thiết bị. AR/camera/input/rendering trên APK mới vẫn phải thử lại trên điện thoại.

## Task 1 — ARCore

**Nguyên nhân trực tiếp đã chứng minh:** APK cũ không có callback đăng ký subsystem ARCore trong `assets/bin/Data/RuntimeInitializeOnLoads.json`. Có thư viện ARM64 và native input provider không đủ để tạo managed XRSessionSubsystem. Log dòng 9317–9322 cho thấy native ARCore-Input được đăng ký, sau đó ARCoreLoader không tạo được session.

Đã đọc cả APK cũ và dữ liệu build, không chỉ suy luận từ Console. Nguyên nhân sâu hơn khiến Unity tạo danh sách callback thiếu ở lần build cũ chưa được tái hiện độc lập; không khẳng định chắc là lỗi package hoặc stripping. Cặp AR Foundation/ARCore 6.6.2 và XR Management 4.7.0 được Unity công bố cho Editor 6000.6: [ARCore](https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/packages-all/pack-safe/com-unity-xr-arcore), [AR Foundation](https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/packages-all/pack-safe/com-unity-xr-arfoundation), [XR Management](https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/packages-all/pack-safe/com-unity-xr-management). POCO X4 GT nằm trong [danh sách ARCore được Google hỗ trợ](https://developers.google.com/ar/devices/).

Biện pháp trong phạm vi:

- `link.xml` bảo toàn assembly `Unity.XR.ARCore`; giữ nguyên mức stripping chung và phiên bản package.
- XR được nạp bằng coroutine sau Start/graphics/runtime registration. Kiểm tra descriptor, loader và session thực tế trước khi gọi CheckAvailability.
- Giữ ARCore Optional, OpenGLES3, ARM64 và IL2CPP. Manifest cũ đã có CAMERA và ARCore optional; thiếu quyền chưa giải thích được lỗi tạo subsystem xảy ra trước đó.
- Bỏ mốc 12 giây tự chuyển fallback. Chờ availability/install/quyết định quyền; None, CheckingAvailability, Installing và SessionInitializing không được coi là Unsupported. Cho phép người dùng chọn Sân 3D khi chờ.
- Fallback có lý do rõ khi thiếu đăng ký/loader, Unsupported, cài AR thất bại hoặc người dùng từ chối camera. Log từng thay đổi state, notTrackingReason, descriptor và loader/session; quản lý dừng/huỷ loader mình sở hữu.
- Công cụ `tools/verify_day1_apk.py --require-fixes` kiểm tra callback trong chính APK mới. Build thành công chưa đủ để đánh dấu AR thiết bị PASS.

## Task 2 — Input System

Log dòng 11014–11031: Finger tạo InputStateHistory với update mask None. Source Input System 1.20.0 đặt mask trong EnhancedTouchSupport.Enable; Touch.InitializeGlobalTouchState lại xoá global state tại SubsystemRegistration. App UI 2.1.11 cũng gọi EnhancedTouchSupport.Enable trong pha SubsystemRegistration. APK cũ có callback App UI trước Touch reset trong danh sách runtime init. Chuỗi này phù hợp với lỗi thứ tự khởi tạo được ghi nhận; không có bằng chứng updateMode của game được đặt thành None. Giá trị thực trong Editor trước sửa là Dynamic.

Lab dùng Touchscreen và InputSystemUIInputModule của uGUI; App UI chỉ là dependency của công cụ Inference Editor. Bản sửa dùng tùy chọn `editorOnly` và define `APP_UI_EDITOR_ONLY` của package để loại App UI khỏi player, giữ Editor tools. Tạo InputSettings của dự án với Dynamic Update, không chỉnh package trong Library, không cài/nâng package, không catch hay bỏ qua exception để báo thành công.

Test Enhanced Touch hotplug và Enable/Disable có cân bằng đạt trong Editor. Đây không phải tái hiện toàn bộ thứ tự IL2CPP trên POCO. Bài thử click bằng touchscreen giả lập trong Play Mode chưa xác nhận được click, nên không đánh dấu tự động touch-to-UI PASS. Thiết bị giả lập và InputSettings dùng thử đã được dọn/khôi phục; cấu hình đã lưu vẫn ResetAndDisableNonBackgroundDevices.

## Task 3 — Rendering

**Nguyên nhân đã chứng minh:** GraphicsSettings.defaultRenderPipeline và toàn bộ Quality override đều null, trong khi Arena/Gate/DetectedPlane dùng shader URP Lit. Player chạy Built-in không thể dùng shader URP, gây magenta.

Bản sửa gán Mobile_RPAsset làm pipeline mặc định; quality null sẽ kế thừa nó. Giữ ARBackgroundRendererFeature sẵn có. Vật liệu lab chuyển sang URP Unlit, giữ màu sân xanh/cổng vàng và dùng chung prefab/material cho AR/fallback. Không thêm shader fallback Built-in hoặc giữ shader bằng cách bật toàn bộ shader variants. Ảnh Landscape thực trong Editor đã thấy màu đúng; kết quả AR trên camera thiết bị vẫn chờ xác minh.

## Task 4 — hồi quy và cảnh báo

- Giữ nguyên model/weights, sáu bitmap, manifest logits, `RuneModelProbe.cs` và `ml/train_runes.py`; kiểm tra SHA trước/sau bằng công cụ kiểm tra APK.
- Bộ EditMode có 11 test: XR, URP/material, Dynamic Input/App UI, Enhanced Touch lifecycle, sáu mẫu ONNX, năm button binding. Bằng chứng lưu trong `evidence/local/day1-fix-editor-tests*.json*`.
- Probe test dùng GameObject riêng, không ghi kết quả vào Text/RawImage của scene; UI đóng gói khởi đầu bằng hướng dẫn chạy mẫu, không chứa kết quả PASS sẵn.
- UI được bố trí theo safe area và tỷ lệ riêng Portrait/Landscape. Đã đo 5/5 nút nằm trong viewport ở 1080×2460 và 2460×1080; xem ảnh `unity/Logs/Day1Fix/day1-fix-portrait-stable.png`, `day1-fix-portrait-after-rotation.png`, `day1-fix-landscape-composited.png`. Ảnh async trong lúc đổi frame/thoát Play có thể thiếu/cắt overlay; đã kiểm tra lại ảnh composited cuối frame và không dùng ảnh lỗi để báo PASS. Ảnh/đo bounds chỉ là bằng chứng Editor; notch và thao tác ngón tay trên POCO cần thử lại.
- AssetPackManager: dòng 8250 có ClassNotFoundException ở Unity startup của APK cũ. App tiếp tục chạy và thực hiện 10 lượt inference, không có bằng chứng nó làm app crash hay gây lỗi managed session registration. Chưa xác định đầy đủ nguồn probe nội bộ; không thêm Play Asset Delivery chỉ để bỏ log. Cần ghi nhận tái xuất hiện hay không trên APK sửa.
- Low Memory: Android lowmemorykiller dừng nhiều ứng dụng nền; không thấy nó kill PID 22718, không thấy OutOfMemory/ANR/fatal của Runebound trong log đã cung cấp. Không kết luận hết rủi ro RAM. Thêm Application.lowMemory log số byte allocated/reserved/Mono để đo trên lượt thử mới.
- Lỗi compile tạm CS0200 do gọi setter nội bộ AppUI.settings trong lượt triển khai đã được sửa: dùng asset/config chính thức và define. Các lần MCP mất kết nối trùng domain reload được nối lại; không coi polling lỗi là build/test thất bại.

## File và cấu hình thay đổi

- `unity/Assets/_Runebound/Scripts/AR/ArenaPlacementController.cs`: trình tự XR, availability/permission, log state và fallback/lifecycle.
- `unity/Assets/_Runebound/Scripts/UI/Day1ResponsiveUI.cs`: scale/safe area và bố cục xoay màn hình.
- `unity/Assets/_Runebound/Scripts/Core/Day1DeviceDiagnostics.cs`: log môi trường, shader và low-memory.
- `unity/Assets/_Runebound/Editor/Day1SceneBuilder.cs`: áp dụng cấu hình bằng Unity Editor API; giữ trạng thái UI ban đầu chưa chạy mẫu.
- `unity/Assets/_Runebound/link.xml`: bảo toàn assembly ARCore, không sửa package cache.
- `unity/Assets/_Runebound/Art/{Arena,Gate,DetectedPlane}.mat`: shader URP Unlit, giữ màu gốc.
- `unity/Assets/_Runebound/Scenes/Day1Lab.unity`: thêm layout/diagnostics và trạng thái UI ban đầu.
- `unity/Assets/Settings/Runebound_{XRSettings,AppUISettings,InputSettings}.asset`: XR manual, App UI EditorOnly, input Dynamic; kèm metadata Unity.
- `unity/ProjectSettings/{GraphicsSettings,EditorBuildSettings,ProjectSettings,QualitySettings}.asset`: URP mặc định, config assets, define App UI và thông số chất lượng do Unity cập nhật.
- `unity/Assets/Settings/{DefaultVolumeProfile,Mobile_RPAsset,UniversalRenderPipelineGlobalSettings}.asset` và `unity/ProjectSettings/URPProjectSettings.asset`: Unity tự cập nhật schema, runtime settings và shader prefilter khi kích hoạt/build URP; không đổi phiên bản package.
- `unity/Assets/_Runebound/Tests/Editor/`: test assembly và 11 test hồi quy, chỉ Editor.
- `tools/verify_day1_apk.py`: kiểm tra regression trực tiếp trong APK.
- `.gitignore`: giữ log thiết bị gốc ngoài commit; log không bị sửa/xoá.
- Báo cáo này, `15_DAY1_DEVICE_RETEST.md`, checklist và PROGRESS.

`reference/`, HTML cũ, backend, training script, model/bitmap/weights và package manifest/lock được bảo toàn. Không có cài đặt phần mềm, Administrator, firewall/tunnel/cloud hay đổi kiến trúc gameplay.

## Build và nghiệm thu

**Build và artifact đạt. Thiết bị chưa nghiệm thu bản sửa.**

| Kiểm tra | Kết quả thực tế |
| --- | --- |
| BuildReport Android | Succeeded, 0 errors, 354 warnings; 1.311,19 giây |
| Hoàn tất build | 13:29:06 ngày 06/12/2026, Asia/Saigon |
| APK | `builds/Android/Runebound-Day1-Fix.apk`, 54.328.543 byte / 51,81 MiB |
| SHA-256 | `09f66621565191b78424ac889fd5cd63ea0b2ddf7688a9dc3370db97623b1c8e` |
| Packaging | ARM64; IL2CPP; min SDK 26; target SDK 36; debuggable; ARCore Optional và CAMERA permission |
| ZIP/chữ ký | ZIP CRC PASS; apksigner Verifies, v2=true, 1 signer |
| Callback ARCore trong APK | 11; có Session/Camera/Plane/Anchor/Raycast; APK cũ là 0 |
| Callback App UI trong APK | 0; APK cũ là 3 |
| EditMode cuối | 11 passed / 0 failed / 0 skipped; 1,657 giây |
| ONNX trong lượt EditMode cuối | 6/6 nhãn và parity; max error 2.86102295E-06 |
| Bảo toàn | 28 file backend/model/pipeline/package hash không đổi; reference, HTML cũ và log thiết bị gốc không sửa |
| AR/session/plane/anchor trên POCO với APK mới | Chưa kiểm tra |
| Touch/UI và render trên POCO với APK mới | Chưa kiểm tra; click giả lập Editor chưa xác nhận |
| AssetPackManager / Low Memory trên APK mới | Chưa kiểm tra thiết bị; đã phân tích log cũ và thêm low-memory diagnostic |

Managed stripping hiện là **Minimal**; chỉ bảo toàn assembly ARCore bằng link.xml. Build mới có 33 cảnh báo shader Inference, 320 cảnh báo shader khác và 1 cảnh báo immutable package asset; không tuyên bố build hết warning. Chưa sửa tay package cache để xoá cảnh báo.

Bằng chứng: `evidence/local/day1-fix-latest-build-report.json`, `day1-fix-build-warnings.json`, `day1-fix-editor-tests-isolated.json`, `apk-device-fix-20261206T080352257833Z.json`. Job MCP `build-7882516f33` hết hiệu lực sau phiên Editor mới; đã lấy BuildReport lưu lại, đối chiếu đúng output path và kiểm tra trực tiếp APK, không suy ra thất bại từ lỗi polling.

`tools/verify_day1_apk.py --require-fixes` cho APK cũ FAIL đúng regression và APK sửa PASS. Không chạy lại train hoặc thay model để làm bài test đạt. Không có source C# nào bị sửa sau thời điểm bắt đầu build. Hướng dẫn chạy lại trên thiết bị: `15_DAY1_DEVICE_RETEST.md`.

## Commit đề xuất — chưa stage/commit

Base hiện tại: `032636b` (`feat: add Day 1 backend, MySQL TLS and AR lab`).

```powershell
git add -- .gitignore docs/14_DAY1_DEVICE_FIX_RCA.md docs/15_DAY1_DEVICE_RETEST.md docs/PROGRESS.md docs/checklist.md tools/verify_day1_apk.py unity/Assets/_Runebound unity/Assets/Settings unity/ProjectSettings
git commit -m "fix: repair Ngày 1–3 ARCore startup, input and rendering"
```

APK, log thiết bị và bằng chứng cục bộ được Git bỏ qua. Không thêm file env, private key hoặc log đăng nhập.
