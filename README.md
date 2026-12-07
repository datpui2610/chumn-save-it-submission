# Chumn! Save It

Game hành động 2D bắn thiên thạch theo đợt, làm bằng Unity cho môn Lập trình game cơ bản và Lập trình âm thanh.

Chumn đứng trên lưng con tàu sơ tán và phải bảo vệ nó khi bay qua vành đai thiên thạch. Thiên thạch rơi theo từng đợt; đâm vào tàu sẽ làm tàu mất máu, tàu hết máu là thua.

## Nội dung game

- 3 chương, mỗi chương 10 đợt, mở khóa dần:
  - Chương 1 – Vành đai thiên thạch (đợt 1–10)
  - Chương 2 – Bầu khí quyển (đợt 11–20): gió làm thiên thạch rơi chéo
  - Chương 3 – Hạ cánh (đợt 21–30): mưa đá núi lửa giữa đợt
- Boss mỗi 5 đợt, có thanh máu riêng.
- Cửa hàng giữa các đợt (tiền xu kiếm trong trận): nâng cấp chém, súng, Khiên, Bom, Làm chậm, Drone, Tên lửa, Combo, vật phẩm rơi.
- STAR (nhận khi hoàn thành chương, qua đợt, đạt mốc kỷ lục) dùng mua skin nhân vật và tàu, hoặc hồi sinh khi thua.
- Chế độ vô tận sau khi xong chương 3.
- 3 ô lưu, tiếng Việt / tiếng Anh, cài đặt âm lượng, độ phân giải, rung màn hình.

## Điều khiển

| Phím | Tác dụng |
|---|---|
| A / D hoặc ← / → | Di chuyển |
| Space | Nhảy (nhảy 2 lần được) |
| Chuột trái | Chém |
| Giữ chuột phải | Bắn (sau khi mua súng) |
| Q / E / R | Khiên / Bom / Làm chậm (sau khi mua) |
| Esc | Tạm dừng |

## Mở project

1. Cài **Unity 6000.5.6f1** (Unity Hub → Installs).
2. Unity Hub → Add → chọn thư mục này.
3. Mở scene `Assets/Scenes/MainMenu.unity` rồi bấm Play (âm thanh chỉ có khi chạy từ MainMenu).

Thứ tự scene trong Build Settings: MainMenu (0), Game (1), Intro (2).

## Cấu trúc thư mục

| Thư mục | Nội dung |
|---|---|
| `Assets/Scripts/` | Code game, chia theo tính năng: `Core`, `Player`, `Meteor`, `Ship`, `Waves`, `Shop`, `Skills`, `UI`, `Menu`, `Skins`, `Intro`, `Localization`, `Audio`, `Effects` |
| `Assets/Editor/` | Công cụ dựng giao diện, hiệu ứng, âm thanh trong Unity Editor (menu Tools > Chumn) |
| `Assets/Tests/` | Test EditMode và PlayMode (Window > General > Test Runner) |
| `Assets/Data/` | Thông số từng chương và từng skin (ScriptableObject) |
| `Assets/Art/`, `Assets/Audio/`, `Assets/Prefabs/` | Hình ảnh, âm thanh, prefab |
| `Assets/Resources/Localization/strings.txt` | Bảng chữ tiếng Anh / tiếng Việt |
| `WORKING/pixel-originals/`, `WORKING/skin-reference/` | Ảnh gốc mà công cụ pixel hóa và công cụ skin đọc vào |

`Assets/TextMesh Pro/` là gói chữ của Unity (đã bỏ chú thích trong shader).

## Giấy phép tài nguyên

Phông chữ Chakra Petch và Liberation Sans dùng giấy phép SIL Open Font License, bản giấy phép nằm ở `Assets/StreamingAssets/Licenses/`.
