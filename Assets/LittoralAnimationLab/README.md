# Littoral Animation Testing Lab

Mở **Littoral → Animation Lab → Open SampleScene**, rồi Play (Unity 6000.6.11f1).
Lab nằm trong SampleScene; scene trận đấu, prefab, mesh, avatar, skeleton, materials và clips production được giữ nguyên. Thư mục `Experimental` chứa các bản sao baseline để chỉnh sửa thử nghiệm; chúng chưa được công nhận là chuyển động đã cải thiện.

## Cách dùng

- **Browser:** chọn clip thực có ở cột trái. Dấu `+` thêm vào hàng đợi, `Play queue` phát lần lượt. Các yêu cầu không có clip riêng ghi `MISSING`. `Rhythm` là layer bổ sung, không phải động tác độc lập.
- **Transport:** Play/Pause/Stop/Restart, Loop, 1/.75/.5/.25x; kéo timeline để dừng ở một frame. Frame và thời lượng hiển thị phía dưới.
- **Movement:** WASD di chuyển tương đối hướng nhân vật; Shift chạy; Space nhảy; Q/E xoay liên tục; R đặt lại vị trí. Gia tốc, giảm tốc, xoay và nhảy do bộ điều khiển riêng trong lab xử lý. Không có clamp sân production. Inspector cho phép chỉnh tốc độ/gia tốc.
- **Skill:** WASD/Shift/Space vẫn hoạt động. E/Q dùng mapping pass/defend từ `Match.asset`; mặc định E chuyền thấp, Q block gần gốc Z hoặc dive ở xa. Mouse attack/set cũng đọc từ settings production. Nút Serve kiểm tra clip Serve độc lập; không giả lập quả bóng hay luật giao bóng. Các nút Pass/Attack sequence nối những clip 60 fps hiện có.
- **Camera:** Front, Side, Rear, Left, Right, Three-quarter, Free. Side là góc bên phải, trùng Right theo yêu cầu. Giữ chuột giữa để orbit; cuộn zoom; Alt + chuột giữa để pan. Trong Free: các phím mũi tên bay ngang/trước/sau, PageUp/PageDown lên/xuống. Nhấn các preset để quay lại bám nhân vật. Chuột trên UI không kích hoạt kỹ thuật hoặc camera.
- **Blend:** cuộn cột phải để chọn source/target bằng Previous/Next, đặt transition duration và exit time (0–1). Start transition phát tự động; kéo manual weight để kiểm tra pose trộn. Playback speed áp dụng đồng hồ animation. Đây là blend pose riêng, không sửa Animator Controller.
- **Compare:** nút Original/Experimental chuyển phiên bản ở cùng thời điểm. Các góc nhìn và tốc độ dùng chung. Experimental hiện là bản sao chưa sửa; không có tuyên bố chất lượng giả.
- **Debug:** cuộn cột phải để bật hierarchy, joint position/axes, quỹ đạo tay/chân, root, pelvis, foot contact, COM estimate và xuyên mặt đất. IK targets được ghi N/A vì raw clip preview không chạy solver contact production.
- **Review:** Passed/Warning/Failed ghi đánh giá trực quan do người dùng thực hiện trong phiên; không tự cấp Passed khi chỉ phát clip thành công. Export session report ghi JSON vào `Application.persistentDataPath/AnimationLabReports`.

Cột phải có thể cuộn; nhiều công cụ nằm dưới màn hình ban đầu. UI được thiết kế cho 1600×1000, Canvas tự scale theo cửa sổ.

## Audit và báo cáo

`AnimationLabReports/AssetAudit.md`: toàn bộ clip, curve bindings, events, controllers, skeleton/avatar, root motion, movement, IK, input và các vai trò thiếu.

`Summary.csv`, `ClipReports.json`, từng `<clip>.json`: duration, fps, bone count, playback, sliding, penetration, joint/root continuity, transitions và visual review. `TransitionSweep.csv`: toàn bộ 625 cặp có thứ tự, duration .2s, exit .8. Các thông số khác cần review riêng. Báo cáo runtime không ghi đè báo cáo sweep.

Menu **Audit assets and test clips** cập nhật library và audit. Menu **Build lab** sao lưu SampleScene trước khi dựng lại bằng Unity API và chạy sweep. Không tự dựng lại khi reload/biên dịch.

## Diễn giải phép đo

Foot contact được suy ra từ độ cao bone và offset sole production (.081m ankle/.033m toe), không đo chính xác bề mặt mesh. Vận tốc trượt chân tính khi hai mẫu liên tiếp được xem là tiếp đất. Với locomotion tại chỗ, đây là tốc độ bàn chân trong preview, chưa chứng minh trượt chân khi nhân vật chạy thực tế. Thay đổi hướng, bước nhảy và chế độ cần xem ở Movement.

Xuyên đất là độ sâu bone đã bù sole dưới Y=0. Joint discontinuity là tốc độ góc local lớn hơn ngưỡng; root/pelvis là vận tốc world lớn hơn ngưỡng. Incorrect landing dựa trên khoảng chênh chân hoặc xuyên đất lúc tiếp xúc lại. COM dùng trọng số segment gần đúng; không phải mô hình động lực học xác thực. Ngưỡng mặc định: slide .12m/s, penetration .015m, joint 1200deg/s, root 9m/s, pelvis 8m/s. Không dùng một chỉ số để tự sửa chuyển động.

Raw preview dùng adapter Pose production cho 19 clip điều khiển field. Sáu clip transform được lấy mẫu trên hierarchy không có Humanoid Animator rồi chép pose lên 65 bone gốc, tương tự PoseLayer. Không phát Animation Events, không mở contact window, không tác động bóng. Production RallyMotion còn có timing, root placement và IK riêng; kết quả raw clip không chứng nhận kết quả gameplay sau solver.

## Cải thiện animation

Ưu tiên review Dive/Recovery/Landing và timing Block/Serve, sau đó footwork ở Movement, rồi tiếp đất và pelvis của các đoạn attack 60fps. Xem số liệu cụ thể trong report mới nhất. Clip 60fps dùng offset/timing production nên không áp lỗi raw-preview trực tiếp vào gameplay.

Các kỹ thuật như Jump Set, Back Set, Jump Serve chưa có clip riêng được xác minh; không dựng animation giả để lấp thiếu. Spike load/follow-through có thể nằm trong một clip nhưng không được coi là clip riêng đã tồn tại.

Chỉnh sửa `.anim` chỉ trong `Experimental`; cập nhật curve có reference động tác rồi review cả trước/sau ở 1/.5/.25x. Không sửa clip gốc, controller, avatar, skin weights hay skeleton. Bộ công cụ chưa thực hiện artist refinement hoặc chứng nhận kỹ thuật bóng chuyền.

## Hoàn tác

Bản sao lưu trước sửa: `Backups/AnimationLab-before-20261216/project-source.tar.gz` và `sha256.json`. Để bỏ lab: đóng SampleScene, khôi phục riêng `Assets/Scenes/SampleScene.unity` từ archive, bỏ thư mục `Assets/LittoralAnimationLab` cùng file `.meta` và các docs/report do lab tạo. Không giải nén đè toàn bộ dự án nếu đã có công việc mới sau bản backup. Mỗi lần Build lab cũng giữ thêm backup SampleScene có timestamp.

## Phase 2 — Universal Framework

Xem [FRAMEWORK.md](FRAMEWORK.md) để dùng importer, registry, batch/cache/resume, version/review, transition graph, sequence builder và production correction preview. Mở **Littoral → Animation Framework → Open dashboard** hoặc nút **Framework** trong SampleScene đang Play. Dữ liệu Phase 2 lưu riêng ở `AnimationLabData`; baseline Experimental không được coi là Refined.
