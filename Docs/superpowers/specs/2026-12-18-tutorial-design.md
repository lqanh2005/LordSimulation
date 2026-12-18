# Tutorial ván mới (FTUE) - thiết kế

Ngày: 18/12/2026 · Trạng thái: chờ duyệt

## 1. Mục đích

Người chơi lần đầu vào ván không biết bắt đầu từ đâu. Dải gợi ý `UI/TutorialHints.cs` hiện có đã lỗi thời
(bảo bấm G khi Cổng còn trống - đợt di cư đầu là tháng 2; không nói về Đường; chỉ là một dòng chữ, không chỉ vào nút nào).
Tutorial mới dẫn tay từng bước trên chính bản đồ của ván thật: dựng khu định cư đầu tiên, đón dân đầu tiên qua Cổng,
rồi đọc được HUD.

**Mục tiêu**
- Người chơi đi hết 7 bước mà không phải đoán phải bấm gì: mỗi bước chỉ đúng nút / đúng ô.
- Hiểu được ba thứ cốt lõi: xây công trình, đường nối từ Cổng, kiểm duyệt gia đình ở Cổng.
- Hết tutorial là ván chơi bình thường, không có trạng thái "nửa vời".

**Không làm (lần này)**
- Không dạy Sắc lệnh, Nghiên cứu, Ngân khố, Thẻ khẩn cấp, dịch bệnh - để sau (gợi ý theo ngữ cảnh khi gặp lần đầu).
- Không có màn / bản đồ tutorial riêng.
- Không lồng tiếng, không hoạt cảnh.

**Coi là thất bại nếu**
- Người chơi kẹt ở một bước (điều kiện không bao giờ thoả, nút bị lớp phủ che, thiếu tài nguyên).
- Bỏ qua giữa chừng làm ván hỏng (dân không bao giờ xuất hiện, tháng đứng yên mãi).
- Tutorial chặn cảnh báo / sự kiện thật làm người chơi thua ngay sau khi xong.

## 2. Luồng (người dùng đã chốt)

Thời gian: **đứng ở tháng 1 suốt tutorial** (người dùng chọn). Tháng chỉ chạy lại khi tutorial kết thúc hoặc bị bỏ qua.

| # | Bước | Người chơi làm | Xong khi |
|---|------|----------------|----------|
| 0 | Mở đầu | Khung chữ giới thiệu ngắn, nút "Bắt đầu" | Bấm nút |
| 1 | Xây 2 Lều | Mở nhóm Dân cư → chọn Lều tạm → đặt trên bản đồ, 2 lần (Lều chứa 3 người, 5 dân khởi đầu cần 2 Lều - người dùng chốt) | Có ≥ 2 Lều |
| 2 | Đường từ Cổng tới Lều | Kéo Đường từ ô Cổng tới Lều | Có chuỗi ô đường liền 4 hướng từ ô cạnh Cổng tới ô cạnh footprint của **mỗi** Lều (hai Lều đặt sát nhau thì một đường là đủ nếu cả hai chạm đường) → 5 dân khởi đầu xuất hiện ở Cổng và đi bộ vào 2 Lều |
| 3 | Lửa trại | Nhóm Hạ tầng → Lửa trại → đặt | Có ≥ 1 Lửa trại |
| 4 | Nông trại | Nhóm Nông nghiệp → Nông trại → đặt | Có ≥ 1 Nông trại (chưa bắt buộc chọn cây) |
| 5 | Trại tài nguyên | Lần lượt: 5a Trại gỗ, 5b Mỏ (Kho than khoá tới nghiên cứu nên không có ở đây) | Có ≥ 1 mỗi loại, theo thứ tự |
| 6 | Gia đình di cư | Thông báo "Đợt di cư tới Cổng" → bấm nút Cổng thành → chuỗi giải thích các phần của popup Cổng → ra phán quyết | Đã Cho vào / Từ chối gia đình đó. Nếu Cho vào: gia đình vô gia cư (2 Lều đã đầy) → bước con 6i nhắc "Dân mới cần chỗ ở" và yêu cầu xây thêm 1 Lều nối đường (xong khi gia đình có nhà) |
| 7 | HUD | Chuỗi giải thích từng ô: Dân số, Dịch bệnh, Hạnh phúc, Lương thực, Gỗ, Than, Vàng, Thảo dược (theo ô có trong scene) | Bấm "Tiếp" hết chuỗi |
| 8 | Kết thúc | Khung chữ: mục tiêu ván (qua mùa đông đầu với ≥ 20 dân), nhắc Space / Tab, và một câu: "Khi xây Tòa thị chính, mọi công trình phải có đường nối tới nó" | Bấm "Bắt đầu cai trị" → tháng chạy |

## 3. Cách làm (đã chọn A)

Ba cách đã cân nhắc:
- **A - Bộ điều phối + lớp phủ chỉ dẫn (đã chọn).** Máy trạng thái bước + popup lớp phủ khoét sáng / mũi tên / khung chữ,
  cùng vài điểm nối nhỏ vào game. Tốn công nhất nhưng làm được bước 2, 6, 7 (phải chỉ vào từng thứ, dân đi từ Cổng vào).
- B - Mở rộng dải gợi ý hiện có + mũi tên nhấp nháy. Nhanh, nhưng một dòng chữ không giải thích được popup Cổng và HUD.
- C - Màn tutorial riêng với bản đồ dựng sẵn. Loại: hai bản đồ phải giữ, không học trên ván thật.

## 4. Thiết kế

### 4.1 Thành phần

- `Data/Tutorial/TutorialDirector.cs` (MonoBehaviour, PlayerContain tự thêm như `EmergencyManager`) - máy trạng thái bước:
  mỗi bước có `OnEnter` (việc làm khi vào bước), `IsDone()` (kiểm tra mỗi 0,25s, thời gian thực), `OnExit`,
  và mô tả chỉ dẫn (đích khoét sáng, chữ, có nút "Tiếp" hay không). Bước 6 và 7 là chuỗi bước con.
- `Data/Tutorial/TutorialState.cs` (static) - cờ toàn cục mà các hệ thống khác đọc: `Active`, `FreezeMonth`, `FreeBuild`.
  Reset trong `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` (project tắt Domain Reload).
- `UI/TutorialOverlay.cs` (kế thừa `BasePopup`, prefab `Assets/Prefabs/UI/Popups/TutorialOverlay.prefab`, address
  `Popup/TutorialOverlay`, `sortingOrder` 250 - trên Cổng 200, dưới `ConfirmDialog` 500). Dựng prefab trong
  `Editor/PopupPrefabBuilder*` (quy ước của project). Gồm:
  - 4 tấm tối (Image) quây quanh một ô chữ nhật "lỗ" - không cần shader. Khung viền sáng nhấp nháy quanh lỗ.
  - Mũi tên (sprite từ `Assets/UI/V2/Icons|Parts`) đặt cạnh lỗ, nhún nhẹ.
  - Khung chữ: tiêu đề bước "Hướng dẫn N/8", nội dung, nút "Tiếp" (tuỳ bước), nút "Bỏ qua hướng dẫn".
    Tự đặt khung ở phía có nhiều chỗ trống nhất so với lỗ.
  - Hai chế độ:
    - **Chỉ UI** (bước 0, 6, 7, 8 và lúc phải bấm nút nhóm / thẻ công trình): tấm tối chặn raycast, chỉ lỗ bấm được.
    - **Bản đồ** (lúc đặt công trình / kéo đường): KHÔNG có tấm tối, mọi Image `raycastTarget = false` trừ khung chữ,
      vì `PlacementManager.IsPointerOverUI()` sẽ chặn đặt công trình nếu chuột nằm trên UI. Đích là ô lưới
      → đổi sang toạ độ màn hình mỗi frame (camera có thể di chuyển).
- Thay thế `TutorialHints`: xoá script + prefab + `Preload` trong `PlacementManager.Start`. Nút "Xem lại hướng dẫn" trong
  `SettingsPopup` đổi thành bật cờ PlayerPrefs để **ván mới tiếp theo** chạy tutorial (thông báo nhỏ "Hướng dẫn sẽ chạy ở ván mới").

### 4.2 Khi nào chạy

- Chỉ ở **ván mới** (`GamePlayController` nhánh `isNewGame`) và khi PlayerPrefs `tutorial.done` chưa bật
  (hoặc đã bật lại từ Cài đặt).
- Nạp bản lưu không bao giờ chạy tutorial. Trạng thái tutorial không ghi vào save.
- Trong lúc tutorial: chặn F5 / lưu (nút Lưu trong menu Tạm dừng báo "Hoàn thành hướng dẫn trước khi lưu") - tránh bản
  lưu ở tháng 1 đóng băng, thiếu dân. *(quyết định của Claude)*
- Xong hoặc bỏ qua → `tutorial.done = 1`.
- Trong lúc tutorial chặn Space / Tab và các nút Dừng / x1 / x2 / x3 trên HUD (tháng đứng yên nên đổi tốc độ vô nghĩa,
  còn Dừng làm đứng dân đi bộ). Mọi bộ đếm giờ của tutorial dùng thời gian thực (`unscaledTime`) vì menu Tạm dừng
  vẫn đặt `timeScale = 0`. *(quyết định của Claude)*
- Rời màn chơi giữa tutorial (Tải, Ván mới, Về menu từ menu Tạm dừng): `TutorialDirector.OnDestroy` xoá mọi cờ
  `TutorialState` (static, project tắt Domain Reload), KHÔNG bật `tutorial.done` → ván mới sau chạy lại tutorial. *(quyết định của Claude)*
- Giờ trong ngày khi đóng băng: lúc bắt đầu tutorial đặt `timeTickProgress` tương ứng **9h sáng** rồi giữ nguyên, để
  dân thức và đi làm (6h là giờ ngủ dậy - dân còn ẩn trong nhà). *(quyết định của Claude)*

### 4.3 Điểm nối vào game

| Điểm nối | Chỗ sửa | Hành vi |
|----------|---------|---------|
| Đóng băng tháng | `GlobalSystemManager` dòng cộng `timeTickProgress` | Bỏ qua khi `TutorialState.FreezeMonth`. Không dùng Pause (`timeScale = 0` làm đứng cả dân đi bộ). Vòng ngày đêm vì thế đứng ở 6h sáng. |
| Xây xong ngay | `PlacementManager` lúc đặt công trình | Khi `FreeBuild`: công trình vào thẳng `Active` (`constructionProgress = 1`, post `BuildingCompleted`, `RoadNetwork.MarkDirty`). Vì tháng đứng yên, Nông trại / Mỏ (2 tháng) sẽ không bao giờ xong. *(quyết định của Claude)* |
| Miễn phí | `PlacementManager` trừ chi phí | Khi `FreeBuild`: không trừ gỗ / vàng, kể cả Đường. Bước 1-5 tốn ~115 gỗ / 70 vàng, đầu ván chỉ 80 gỗ. Giá thẻ trên bảng xây dựng hiện "Miễn phí". *(quyết định của Claude)* |
| Dân khởi đầu | `GamePlayController` | Khi tutorial chạy: KHÔNG gọi `SpawnStartingResidents()` lúc vào ván ("ẩn" = chưa sinh). Bước 2 xong: gọi nó, rồi đặt vị trí hiển thị của 5 người ở ô Cổng và để lịch sinh hoạt / xếp nhà (`RequestReassign`) đưa họ về Lều. Cần hàm mới trong `ResidentManager` để đặt vị trí xuất hiện (vd. `SpawnStartingResidents(Vector2Int? atCell)`). HUD Dân số = 0 tới lúc đó. *(quyết định của Claude)* |
| Đường Cổng → Lều | hàm mới `TutorialDirector.IsGateLinkedTo(Tent)` | BFS 4 hướng trên ô Đường, xuất phát từ các ô đường kề `GridController.GateCell` (Cổng nằm ngoài mép lưới, y = -1 → ô kề là ô trong lưới sát nó), đích là ô đường kề footprint một Lều. Chỉ dùng cho tutorial; luật `RoadNetwork` (hub = Tòa thị chính) không đổi. |
| Gọi gia đình | `ImmigrationManager` | Bước 6 vào: tạo đúng một gia đình 3 người khoẻ, không note bệnh (hàm mới hoặc tham số cho `EnqueueApplicants` / `FamilyRules.CreateFamily`), post thông báo "Đợt di cư tới Cổng" như thật. Đợt tháng 2 vẫn tới bình thường sau tutorial. |
| Chặn đường tắt | `ImmigrationManager.EnqueueWaves` không chạy vì tháng đứng; thương nhân, Thẻ khẩn cấp, thư cũng theo tháng nên tự im. Không cần chặn thêm. |

### 4.4 Chi tiết từng bước

Đích khoét sáng lấy lúc chạy (prefab không giữ tham chiếu scene): HUD qua `HUDLocator` / tìm theo tên; thẻ công trình
qua hàm mới `BuildMenuController.FindOption(BuildingType)` (thẻ được pool nên tìm khi nhóm đang mở).

- **Bước 1-5 (mỗi công trình) gồm 3 pha tự chuyển:**
  1. Bảng xây dựng chưa mở nhóm đúng → khoét nút nhóm (Dân cư / Nông nghiệp / Sản xuất / Hạ tầng), chữ nhắc phím số.
  2. Nhóm đã mở → khoét thẻ công trình.
  3. Đang cầm công trình để đặt → chế độ Bản đồ, khung chữ "Chọn chỗ trống rồi bấm chuột trái" (bước Đường: "Giữ chuột
     và kéo từ Cổng tới Lều"; mũi tên chỉ ô Cổng và Lều).
  Người chơi huỷ đặt (Esc / chuột phải) thì quay về pha phù hợp. Nhóm của từng loại lấy từ `BuildMenuController.GetCategoryLabel(type)`.
- **Bước 2:** mũi tên trên bản đồ ở ô kề Cổng và Lều; camera tự lướt tới Cổng khi vào bước. Xong → khung chữ
  "Những người dân đầu tiên đã tới!", camera theo nhóm dân ~3s, bước tiếp tự chuyển khi họ vào Lều hoặc sau 8s.
- **Bước 6, chuỗi con:**
  6a khoét nút "Cổng thành" trên HUD (phím G) → popup Cổng mở.
  6b-6g lần lượt khoét (nút "Tiếp"): thẻ trái chân dung + "Đang chờ: N gia đình" · tên hộ + dải "Hồ sơ cấp N • gợi ý" ·
  các dòng thông tin (gia đình, tài sản, ghi chú) · mục Thành viên + nút Xem · nút thuế nhập thành · 3 nút Cho vào / Từ chối / Cách ly
  (Cách ly cần Trạm cách ly - nói rõ là chưa có).
  6h chờ phán quyết (không có nút "Tiếp"). Đóng popup Cổng giữa chừng → quay về 6a.
  6i (chỉ khi Cho vào): đóng popup Cổng, nhắc gia đình đang vô gia cư, dẫn xây thêm 1 Lều (3 pha như bước 1-5) và nối đường.
  Nội dung chữ từng mục viết trong bảng chữ của `TutorialDirector` (tiếng Việt, theo quy ước thuật ngữ trong CLAUDE.md).
- **Bước 7:** chế độ Chỉ UI, nút "Tiếp"; duyệt các `HUDStatItem` đang bật trong `CityStatusPanel` rồi `ResourcesPanel`
  theo thứ tự trên màn hình, chữ lấy theo `HUDStatType` (ô nào không có thì bỏ qua).

### 4.5 Bỏ qua

"Bỏ qua hướng dẫn" → `ConfirmDialog.Ask`. Đồng ý thì:
- dân khởi đầu chưa sinh → sinh ngay (vị trí mặc định như hiện nay);
- tắt `FreezeMonth`, `FreeBuild`, đóng lớp phủ;
- gia đình đã gọi ở bước 6 (nếu có) giữ nguyên trong hàng chờ;
- `tutorial.done = 1`.

### 4.6 Kiểm thử

- PlayMode test (`Tests/PlayMode`, dùng `GameSessionFixture`): ván mới có tutorial → tháng không đổi sau N giây ở x3;
  không có dân trước bước 2; giả lập đặt Lều + đường → có 5 dân; bỏ qua ở bước 3 → có 5 dân và tháng chạy;
  công trình đặt khi `FreeBuild` không tốn gỗ và `Active` ngay.
- Test thuần `IsGateLinkedTo` với vài lưới nhỏ (nối / không nối / chéo không tính).
- Chạy tay một lượt đủ 8 bước trong Play mode, chụp màn hình từng bước.

## 5. Để người làm tự quyết

- Bố cục / kích thước khung chữ, tốc độ nhún mũi tên, màu viền khoét sáng (theo skin V2).
- Câu chữ cụ thể từng bước (ngắn, ≤ 2 câu, có phím tắt in đậm).
- Cách camera lướt (dùng hàm nhảy tới công trình sẵn có của `IsoTestCamera` nếu có).

## 6. Quyết định của Claude (để người dùng soát)

1. Công trình trong tutorial xây xong ngay và miễn phí.
2. "Ẩn dân khởi đầu" = chưa sinh ra tới bước 2 (HUD Dân số = 0 tới lúc đó).
3. Chặn lưu trong lúc tutorial.
4. Bước 6 dùng nút Cổng thành trên HUD (không bấm vào hình cổng trên bản đồ).
5. Gia đình bước 6: 3 người khoẻ, không note bệnh.
6. Bước 5 chỉ Trại gỗ + Mỏ (Kho than khoá tới nghiên cứu).
7. Tutorial chỉ ở ván mới; "Xem lại hướng dẫn" trong Cài đặt áp dụng cho ván mới tiếp theo.
8. Chặn Space / Tab / nút tốc độ; rời màn chơi giữa chừng thì xoá cờ, ván mới sau chạy lại tutorial.
9. Đồng hồ đóng băng ở 9h sáng.
10. Câu nhắc luật Tòa thị chính ở khung kết thúc (người dùng chưa trả lời - Claude giữ đề xuất).
11. Cho vào gia đình bước 6 → bước con 6i xây thêm Lều.
