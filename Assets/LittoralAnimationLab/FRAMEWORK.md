# Littoral — Universal Animation Framework (Phase 2)

Mở **Littoral → Animation Framework → Open dashboard**. Trong SampleScene đang Play, nút **Framework** cũng mở dashboard và nối với nhân vật đang xem. Các công cụ Browser, camera, Movement, Skill, Blend, Debug và transport cũ vẫn hoạt động.

Framework quản lý animation trong Unity Editor; standalone player giữ các công cụ xem/điều khiển/sequence và production correction, không cung cấp AssetDatabase importer. Không có package hoặc Tripo credit nào được thêm/sử dụng.

## Import và registry

Tab **Registry / Import**:

1. Thêm production scan folder bằng đường dẫn trong Assets, mặc định `Assets/Littoral`.
2. Dùng **Import New Animation** để chép một file nguồn mới vào folder đã chọn, hoặc kéo FBX/.anim/.blend vào Unity như bình thường. Công cụ từ chối ghi đè file đã tồn tại khi import bằng nút.
3. AssetPostprocessor phát hiện import/move/delete của animation, cập nhật registry sau import. **Scan Animation Folder** dùng để đồng bộ toàn bộ thư mục khi cần.
4. Mỗi subclip FBX có ID `asset GUID:local file ID`, không dựa vào tên file hoặc tên clip. Hai take cùng tên nhưng khác ID vẫn được quản lý riêng.
5. Clip chưa nhận diện vào **Pending Classification**. Chọn category, skill/variant, transition role, tag và source project rồi Save; có thể thêm category/profile mới hoàn toàn bằng UI.

Source project của nguồn bên ngoài để Unknown cho đến khi người dùng ghi provenance. FPS là sampling metadata Unity đã import, không bảo đảm là tốc độ quay video nguồn. Humanoid clip được retarget bằng Playables trên Avatar production; generic transform cần khớp các binding path của rig đích. Rig khác không được tự regenerate hoặc giả định tương thích. Skeleton/Avatar/binding/root configuration và compatibility được lưu ở registry.

Mỗi source clip có snapshot trong `Versions/SourceHistory`. Khi nguồn import thay đổi motion hash, snapshot trước được giữ thành version lịch sử, bản hiện tại tăng version và mất trạng thái review cũ. Snapshot là bản gốc lưu trữ, tuyệt đối không được xem là cải thiện.

## Version và refinement workflow

Tab **Versions / Compare**:

- **Create Experimental version:** tạo `.anim` mới, version tăng theo family, giữ parent ID và không sửa file cha.
- Chỉnh Experimental trong Unity Animation window, hoặc xuất take mới từ Blender rồi import qua Registry. Với take nhập từ Blender, chọn parent và **Adopt imported take as a new Experimental child** để tạo candidate riêng trong lab.
- **Refresh motion hash** cập nhật record sau khi chỉnh dữ liệu.
- **Generate evidence / motion change report:** ghi nguồn bằng chứng/đề xuất và danh sách curve được thêm, bỏ, thay đổi.
- **Mark Refined:** bắt buộc có parent và dữ liệu curve khác parent. Chỉ đổi tên, tag, FPS metadata hoặc copy file sẽ không vượt qua gate. Refined vẫn chưa được coi là chuyển động tốt hơn cho đến khi so sánh và được con người duyệt.
- **Compare:** so sánh ở 61 điểm phase normalized, thời lượng thật, bone trajectories, joint angles, root/pelvis, COM proxy, foot contact và vertex deformation. Các bản có timing khác nhau cần xem thêm thời gian thực, không chỉ dựa vào normalized phase.
- **Preview other version at same normalized time:** chuyển version trong cùng SampleScene. Có thể so sánh nhiều version lần lượt; số liệu mỗi cặp lưu riêng có timestamp.

Framework không tự sửa đường cong khớp theo heuristic, không làm mượt động tác bùng nổ và không tự đưa candidate vào gameplay. Chưa có bản Refined thể thao nào được tạo tự động. 25 baseline cũ vẫn là Experimental.

## Batch, cache và resume

Tab **Batch / Dashboard** cho phép chạy một clip, nhiều version được tick, category hoặc toàn bộ source clips. Thoát Play Mode trước khi batch.

Mỗi clip có kết quả riêng cho integrity, skeleton, Avatar, playback, root, foot contact, joint continuity, mesh deformation, transition coverage, performance và production dependencies. Clip không tương thích sẽ Failed và các clip sau vẫn chạy.

Batch xử lý một clip mỗi Editor update, ghi checkpoint sau từng clip. Pause dừng ở ranh giới clip. Sau domain reload, đóng/mở Editor hoặc gián đoạn, nhấn **Resume interrupted batch**. Nếu bị ngắt giữa clip, clip đó được chạy lại; kết quả đã hoàn thành không bị mất.

Cache key bao gồm motion hash, dependency hash, profile, project/Unity version và mã analyzer/sampler. Asset/config không đổi dùng lại cache. Profile hoặc dữ liệu đổi sẽ tạo cache mới. Registry không giữ tham chiếu AnimationClip; batch chỉ resolve asset đang xử lý. Trajectory lưu theo clip trên đĩa, dashboard không đọc toàn bộ trajectory mỗi frame. Không tuyên bố đã benchmark phân tích 500 clip thực: kiểm tra 500 record hiện xác nhận khả năng lưu metadata, còn phân tích thực đã chạy trên 25 clip và các fixture kiểm chứng.

## Analyzer và review cảnh báo

Tab **Profiles** chỉnh ngưỡng/sample rate theo category. Spike/block/dive có profile explosive; tốc độ góc cao được xếp Advisory hoặc Human Review Required thay vì kết luận lỗi kỹ thuật. Locomotion tại chỗ không được xem như trượt chân đã xác nhận.

Mỗi finding lưu clip, frame/time, bone, số đo, ngưỡng, classification, mức độ, giải thích và hướng xử lý. Mỗi metric/bone ghi lần vượt ngưỡng đầu tiên; trajectory đầy đủ còn trong báo cáo clip. Các loại:

- **Confirmed Error:** dữ liệu không hữu hạn hoặc lỗi đã được reviewer xác nhận.
- **Probable Issue:** dấu hiệu cần xác minh, ví dụ sole estimate xuyên đất ngoài ngữ cảnh dive.
- **Advisory:** có thể hợp lệ theo kỹ thuật hoặc chế độ preview.
- **False Positive:** reviewer bác cảnh báo, lưu theo finding ID + motion/profile hash.
- **Human Review Required:** dữ liệu tự động chưa đủ kết luận.

Review decision được áp lại khi dùng cache hoặc chạy batch cùng dữ liệu/config. Không tự sửa animation và không tự chuyển thành Approved vì số đo nằm trong ngưỡng.

Analyzer lưu root/pelvis/COM proxy, positions/local rotations, angular speed/acceleration, foot contact và deformation. COM là ước lượng segment; angular acceleration là đạo hàm độ lớn tốc độ góc local, không phải torque. Mesh kiểm tra các frame cách 4 mẫu và tối đa 512 cạnh xác định; không chứng nhận mọi vertex/frame không lỗi. Performance là CPU sampling trong Editor gồm BakeMesh định kỳ, không phải FPS gameplay trên thiết bị đích. Các phase thể thao chi tiết được ghi checklist theo profile để chuyên gia review, không giả vờ tự nhận diện chuẩn xác penultimate stride/contact/finger technique.

## Transition và sequence

Tab **Transitions** dùng graph 36 cạnh ban đầu theo motion role của các clip thực có, thay cho mọi cặp N². Role là metadata có thể sửa. **Rebuild suggested transitions** giữ custom edges và dựng lại các cạnh đề xuất. Có thể thêm bất kỳ source/target, chỉnh blend duration/exit và preview trong lab.

Mỗi lần Test lưu một file timestamp riêng: joint-rate discontinuity, root displacement/rotation, pelvis speed, foot-slide estimate, movement direction và tham số blend. Chạy trước và sau thay đổi để giữ cả hai kết quả.

Tab **Sequences** tạo chuỗi tùy ý, thêm clip đang chọn, đặt label phase, start/end, speed và blend tại điểm nối. Các phase không có clip riêng có thể đánh dấu bằng một đoạn thời gian trong clip thật, không tạo animation giả. **Test sequence joins** đo các điểm nối; **Play full sequence** thực sự phát các đoạn/pha trong SampleScene bằng sequence player riêng. Hiện không tự dựng trajectory vận động toàn sân hoặc quả bóng.

## Raw và Production Runtime Preview

Cột Inspection Tools trong SampleScene có Raw/Production Runtime switch và toggle foot IK, hand platform, contact alignment, root/pelvis placement.

- Raw dùng adapter field production cho các clip cũ, generic Animator trên hierarchy lấy mẫu không có Humanoid Avatar cho transform clips, và Playables cho Humanoid muscle clips.
- Production correction hỗ trợ sáu đoạn 60 fps pass/attack đã có adapter được xác minh. Gọi lại `GroundLeg`, `PassPlatform`, `RallyMotion.Align`, `AttackTrack`; không chép một thuật toán IK giả sang lab.
- Mỗi frame lấy pose sạch trước rồi áp correction một lần. Tắt tất cả correction giữ nguyên Raw pose. Actor/form/targets đều là instance lab riêng, không dùng Match/Score/Ball/AI đang chạy.
- Contact dùng stationary local target lấy từ hằng số production. Root/pelvis placement dùng policy AttackTrack và airborne offset của chuỗi hiện tại; đây không phải toàn bộ integration chuyển động/ball prediction của trận đấu.
- Clip chưa có adapter phù hợp, kể cả Humanoid mới bất kỳ, hiển thị thông báo và giữ Raw. Không giả vờ solver production hỗ trợ mọi skeleton hoặc kỹ thuật.

## Human review và xuất báo cáo

Tab **Review Queue**: Not Reviewed, Animator Review, Sports Review, Approved, Rejected, Needs Revision. Ghi reviewer, comment, issue, frame, technique và version hash. **Preview finding frame** đưa nhân vật đến mẫu cần xem.

Approved cần có cả Animator Review và Sports Review của đúng motion hash. Candidate Experimental cần qua Refined data gate trước. Approved version trong thư mục Versions bị chặn save đè bằng Editor guard; muốn thay đổi hãy tạo Experimental mới. Không có nút publish gameplay: production promotion là một hành động tích hợp riêng ngoài phạm vi lab.

Export tạo JSON/CSV/HTML có UTC timestamp, Unity/project fingerprint và profile config. JSON từng clip giữ trajectory; report tổng hợp và HTML có kết quả test/finding theo category. So sánh/transition/sequence/change reports lưu riêng trong AnimationLabData với timestamp.

## Lưu trữ và rollback

- `AnimationLabData/registry.json`: metadata/review/graph/sequences/profiles; ghi thay thế atomic và giữ `.previous`.
- `AnimationLabData/batch-checkpoint.json`: resume state.
- `AnimationLabData/Cache`, `Results`, `Transitions`, `Sequences`, `Comparisons`, `Refinement`: dữ liệu có hash/timestamp.
- `Assets/LittoralAnimationLab/Versions`: các version riêng; `SourceHistory`: snapshot bất biến của nguồn đã quan sát.
- `AnimationLabReports/Framework`: báo cáo xuất; `FrameworkVerification`: bằng chứng kiểm thử.
- Backup trước Phase 2: `Backups/AnimationLab-phase2-before-20261216/project-source.tar.gz`, `sha256.json`.

Chỉ khôi phục các file lab đã đổi từ backup khi rollback; không giải nén đè công việc mới. Gameplay scene, scoring, ball physics, AI, source clips, controller, production prefab/skeleton/material và package settings được kiểm tra checksum riêng.

## Đưa animation từ Unity sang Blender bằng JSON

1. Dừng Play Mode. Mở **Littoral → Animation Framework → Open dashboard**.
2. Tìm và chọn **Idle** (hoặc version cần xuất), vào **Versions / Compare**.
3. Bấm **Export RAW poses to Blender JSON (60 fps)** và lưu file. Thư mục gợi ý là `AnimationLabExports`.
4. Trong Blender, **File → Import → FBX**, chọn `Assets/Littoral/Characters/Athlete.fbx`. Để **Automatic Bone Orientation tắt**. Không đổi rest pose hoặc cấu trúc xương trước khi nhập JSON.
5. Chọn Armature vừa import, mở workspace **Scripting**, mở `Tools/Littoral/ImportUnityAnimation.py` trong Text Editor.
6. Sửa `JSON_PATH = ""` thành đường dẫn tuyệt đối tới JSON, rồi **Run Script**.
7. Mở workspace Animation, nhấn Space để xem. Script tạo Action mới `<tên clip>_UnityImport`, không sửa Action cũ. Lưu `.blend` trước khi chỉnh thêm bằng Python.

Exporter dùng instance prefab riêng và `LabPoseSampler` (bao gồm `Athlete.Pose` cho clip direction fields). Dữ liệu chứa rest pose, tên/cha của 65 xương và các pose tại 60 Hz, có mẫu cuối đúng thời lượng clip. Idle 2 giây có 121 mẫu từ frame Blender 1 đến 121. Không bật phát lặp sẽ chỉ chạy khoảng này; khi dựng loop có thể bỏ mẫu cuối trùng đầu tùy workflow.

JSON là **Raw pose**, không gồm production correction, di chuyển toàn sân, bóng hoặc blend đang chạy trong SampleScene. Đây là luồng xuất sang Blender, chưa phải công cụ nhập ngược vào gameplay. Script tự khớp hệ tọa độ và đơn vị bằng rest pose; từ chối rig thiếu xương/sai hierarchy hoặc rest pose không khớp. Rig có constraints/NLA hoạt động cần được xử lý trước.

Chạy Blender không giao diện (tạo file mới, chọn đường dẫn output chưa tồn tại):

```sh
/Applications/Blender.app/Contents/MacOS/Blender --background --python Tools/Littoral/ImportUnityAnimation.py -- /absolute/path/Idle.json Assets/Littoral/Characters/Athlete.fbx /absolute/path/Idle.blend
```

### Xuất trực tiếp từ SampleScene

Trong Unity Editor, mở SampleScene và Play. Chọn một animation trong danh sách **ANIMATION LIBRARY** bên trái, rồi bấm **Export selected JSON** ngay phía trên danh sách. Chọn nơi lưu trong hộp thoại. Không cần dừng Play hoặc mở dashboard. Nút xuất toàn bộ clip đang chọn ở 60 Hz; chọn **Original / Experimental** phía dưới quyết định bản được xuất (nếu chưa có Experimental thì dùng Original). Đây là Raw pose của clip riêng, không phải blend/sequence/production correction đang hiển thị. Chức năng này chỉ có trong Unity Editor; standalone thông báo khi không có exporter.

### Nhập bản Blender đã sửa và ghi đè clip từ SampleScene

- Trong Blender, chọn rig/mesh và Action đã sửa. Chạy `Tools/Littoral/ExportAnimationToUnity.py` rồi chọn tên file JSON mới. Nếu Action chưa có dữ liệu rig và script không tìm được JSON tương ứng trong dự án, chọn JSON gốc từ Unity một lần.
- Trong Unity Editor, SampleScene → Play → chọn animation cùng nguồn trong danh sách. Chọn **Original** nếu muốn ghi đè clip gốc, hoặc **Experimental** để ghi vào bản thử đang gắn.
- JSON xuất từ một bản **Experimental** ghi đè lại chính bản đó. JSON từ **Original** cũng dùng được cho bản **Experimental** cùng animation.
- Bấm **Import edited JSON (overwrite)** dưới nút Export. Chọn JSON vừa xuất từ Blender. Chọn file là thao tác ghi đè; không cần dừng Play. Thanh trạng thái hiển thị đường dẫn clip và bản sao lưu khi hoàn tất, preview tạm dừng ở thời điểm hiện tại để kiểm tra.
- Công cụ ghi vào chính `.anim`, giữ GUID/.meta và các tham chiếu. Sao lưu `.anim` và `.meta` trước khi ghi ở `Backups/AnimationJsonImports/<UTC timestamp-id>/`. Có Undo trong phiên Editor.
- Clip đích phải là `.anim` độc lập có các kênh Athlete. Importer kiểm tra nguồn và timestamp ở 60 fps. Clip Approved cần tạo Experimental để chỉnh sửa. Với JSON phiên bản 1, importer giữ thời lượng, gameplay markers và thiết lập clip. Registry được scan lại sau khi ghi.
- **Rhythm** chỉ ghi đè kênh `focus` dùng cho nhịp nhún. Trong Blender, chỉnh độ cao hông của Action. Lần đầu dùng luồng này, xuất lại Rhythm từ Unity để JSON nguồn có độ cao hông chuẩn.
- Approach, Back, Forward, Left và Right dùng JSON phiên bản 2 để lưu góc xoay 65 xương, vị trí hông theo nhân vật và toàn bộ thời lượng Action ở 60 Hz. Chọn **Original** để cập nhật clip tương ứng trong `Assets/Littoral/Animations`, dùng chung với game. Trong SampleScene, dùng **Browser** và tắt **Production Runtime Preview** để so với Blender. Trong trận, Back, Forward, Left và Right được trộn theo trọng số locomotion. Approach vẫn được hiệu chỉnh theo ngữ cảnh trận đấu. Để rollback, khôi phục nội dung clip từ backup tương ứng và giữ GUID hiện có.

### Script Blender dùng chung cho nhiều animation

Chạy `Tools/Littoral/ExportAnimationToUnity.py` trên Armature/mesh có Action đang chọn. Hộp thoại lưu tự gợi ý `<tên clip>_Edited.json` khi script biết rig Unity của Action. Hai lệnh chạy script cũ `ExportIdleDirections60.py` và `ExportEditedIdle.py` chuyển sang công cụ chung này.

Công cụ kiểm tra rig, Action còn được chọn, nguồn clip khi có metadata, thời lượng và NLA. Exporter lưu dữ liệu rig gốc trong Action để các lần sau có thể xuất trực tiếp, kể cả khi file nguồn đã được di chuyển. Lưu file Blender để giữ dữ liệu này qua các phiên làm việc.
