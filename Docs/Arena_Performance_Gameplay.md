# Championship arena verification

18 December 2026 · Unity 6000.6.11f1 · Apple M2 · PC quality · URP Forward+

**The indoor match completed and the controls worked. The stricter animation suite failed in both venues.** The four scripted movement traces match across scenes, including their defects. No player rig, clip, animation controller or ball physics asset was rewritten to change those results.

## Scene and match

| Check | Observed result |
| --- | --- |
| Asset and scene integrity | 1,000 transforms, 400 renderers, 19 lights. No missing behaviours or invalid materials. The gameplay audit inspected 3,003 visible reference fields, four valid humanoid avatars and ten controller base states. No broken visible references or duplicate behaviours found. |
| Play area | Measured 9 × 18 m. Boundary probes accepted the corner and rejected points 10 mm outside either edge. The 9.5 m net collider top and gameplay tape height agreed at 2.240 and 2.430 m. The match run used the men's setting. |
| Clearance | A 19 × 31 m physics query from Y=0.02 to 12.50 m found only the ball, net and two padded posts. The display suspension and bezel mesh starts at 13.015 m. Cosmetic objects without colliders are outside the scope of the query. |
| Player and ball | Four unit-scale roots with 65 attached skin bones each. Skinned bounds height 2.012 m, which is a renderer bound rather than a stature measurement. Ball collider 0.210 m diameter, mass 0.27 kg. |
| Play Mode exhibition | Seed 701, short match, 12–10. 87 contacts across 22 serves, 21 passes, 21 sets, 21 spikes and two blocks. 45 crossings and five net hits. Restart reset the score and returned human control at service Z = −9.7 m. All 16 digit offsets matched 1–2 during the second rally sequence. |
| Controls | Virtual keyboard and mouse passed service, sprint at 6.30 m/s, manual jump, swap, pause and resume. The human feeds registered a pass, a set and both spikes. The test exercises inputs in Play Mode and does not test physical gamepads or menu clicks. |
| Original beach match | [Smoke test](ArenaChecks/BeachSmoke.txt) passed the short game and four difficulty levels. Original scenes, build settings, player and ball prefabs, controller and clips matched the source archive. [Source differences](ArenaChecks/SourceComparison.txt) are four runtime files for the indoor variant and one Editor test file. Both backup checksums and the untouched Blender source were verified. |
| Visibility | [Eight radial sections](ArenaChecks/Sightlines.txt) cleared seat backs and the front rail or LED rim with a 1.16 m seated eye height. Tightest modeled clearance was 34 mm from the upper sideline toward the near line. This does not verify every oblique angle, occupied row or aisle rail. |

The [file inventory](ArenaChecks/FileInventory.txt) lists the five modified source files and all additions. Of 743 archived project files, 738 matched byte-for-byte and none was missing. The final rebuild reported two existing Animation Lab warnings, CS0618 in FrameworkWindow.cs and UAC1001 in RefinementWorkflow.cs. Neither prevented compilation or scene loading.

## Shared motion defects

The original binding test [stopped in both venues](ArenaChecks/BindingBaseline.txt) because it assumed all curves target Athlete. The existing Approach asset also drives a separate transform hierarchy in Athlete.LoadFullPose. [RallyChecks](../Assets/Littoral/Editor/RallyChecks.cs) now checks the 37 athlete channels and validates the additional marker, hips and 65 sets of quaternion curves against the rig. The optional `-allCases` switch records independent failures and preserves the failure exit code. No contact, angle or support tolerances changed.

| Test | Indoor and beach observations |
| --- | --- |
| Pass | Contact at 180 ms, skin gap 1.03 mm. A 144.25° right-hand step at tick 164 exceeded the 32° limit during recovery. |
| Full and short spikes | Contact at 190 ms, skin gap 0.83 mm and jump 0.777 m. Minimum skinned vertex reached 94.68 mm below the floor, exceeding the 1 mm tolerance. The traces also show a 98.69° left-arm step. |
| AI contacts | Seed 761, 17,000 ticks. No late marker dispatch. Worst overlap during a pass was 33.94 mm against a 9 mm limit in both scenes. Indoor had 86 contacts and beach had 88. |

[Indoor measurements](ArenaChecks/Checks.txt) · [Beach measurements](ArenaChecks/Beach/Checks.txt) · [Matching movement hashes](ArenaChecks/PoseTraces.sha256) · [Indoor AI data](ArenaChecks/AI.csv) · [Beach AI data](ArenaChecks/Beach/AI.csv) · [Pass contact](ArenaChecks/Pass-contact.png) · [Spike contact](ArenaChecks/Spike-contact.png)

These results isolate the remaining issues to motion shared by the two matches. They warrant a separate animation pass. The comparison was run before the last cosmetic addition of catwalk inspection lamps and conduit. That addition changed a combined roof mesh with no colliders.

## Render timing

| Play Mode run | Mean | Median | 95th percentile | FPS equivalent |
| --- | ---: | ---: | ---: | ---: |
| [Immediately after rebuilding](ArenaChecks/AfterRebuild.txt) | 15.98 ms | 15.61 ms | 21.55 ms | 62.6 |
| [Saved scene in a fresh Editor process](ArenaViews/Measurements.txt) | 25.29 ms | 25.44 ms | 29.17 ms | 39.5 |

Both runs passed the arena checks and finished the same match after 17,437 ticks. The fresh load was slower, so these measurements do not demonstrate a sustained 60 fps. All eight PNGs differed at the byte level between captures. Visual inspection of the reloaded views showed the expected seating, roof, lights, court, four players and score. The saved gallery uses the fresh-load captures. No claim of pixel-identical rendering is made.

The test used eight warm-up frames and 60 measured 1280 × 720 frames with two simulation ticks, a camera update, the score and floor effects, a camera render and a synchronous one-pixel GPU readback per frame. It excluded the menu and HUD. Editor load and readback affect these numbers. They are not standalone frame-rate guarantees. No standalone or mobile build was tested. The [inspection images](Arena_Upgrade_Report.md) are separate 1920 × 1080 captures.

## Repeat the checks

Run from the project root with the project closed in other Editor instances. The commands open Play Mode and exit automatically. The review refreshes its image and measurement files. Both detailed rally commands currently return a failure status for the motion checks above.

```sh
unity="/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/MacOS/Unity"
"$unity" -batchmode -projectPath "$PWD" -executeMethod Championship.Editor.ArenaReview.Run -logFile /tmp/arena-review.log
"$unity" -batchmode -projectPath "$PWD" -executeMethod Littoral.Editor.Bake.Smoke -logFile /tmp/arena-beach.log
"$unity" -batchmode -projectPath "$PWD" -executeMethod Littoral.Editor.RallyChecks.Start -championship -allCases -captureRally -report "$PWD/Docs/ArenaChecks" -logFile /tmp/arena-indoor-input.log
"$unity" -batchmode -projectPath "$PWD" -executeMethod Littoral.Editor.RallyChecks.Start -allCases -captureRally -report "$PWD/Docs/ArenaChecks/Beach" -logFile /tmp/arena-beach-input.log
python3 Tools/Arena/Sightlines.py
```
