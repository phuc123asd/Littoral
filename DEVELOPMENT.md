# Littoral | Development log

## 16 December 2026 · Baseline

- [x] Inspected the Unity 6000.6.11f1 URP project, package lock, existing court, local animation sources, installed targets and Tripo task history. The only gameplay scene was SampleScene, with indoor court markings and no gameplay code. Preserve it.
- [x] Verified Tripo CLI 0.7.2 authentication, balance and task lookup. The connected plugin exposes a CLI rather than direct MCP methods. It supports text/image/multiview generation, PBR, rig check, rigging, preset retargeting, conversion, mesh tools and task retrieval. The old player and rig are expired. New character generation and rigging approved up to 45 credits.
- [x] Import and validate the new Humanoid and build a separate sand court.
- [x] Retarget Blender actions and add action events, movement and camera.
- [x] Test flight, contact, net and sand in Unity physics.
- [x] Test two-player coordination, serve rotation, sets, match end and rematch.
- [x] Inspect the rendered scene, menus, audio assets and build output.

## System boundaries

Use meters, +Y up, X along the net, Z along the sidelines. Center the court at the origin. The editable match scene owns player, ball and court prefab instances. A settings asset holds input and movement tuning. A match coordinator advances one fixed clock for input, tactical decisions, movement, animation and contact. The Rigidbody owns ball flight. Prediction integrates the same forces and never moves the live ball. A contact marker opens a short reach window. The animated forearms or hands and the live sphere must be close enough.

A team planner elects one receiver and positions the other athlete for the next touch. A separate scoring model owns serving order, sets, ends and statistics. The follow camera and HUD read match state. Local scripts under Tools preserve the Blender conversion. Editor tools generate project assets and run isolated checks. Test in a separate project copy while the original editor is open.

Scoring and dimensions follow the [FIVB beach volleyball rules 2025–2028](https://www.fivb.com/beach-volleyball/the-game/official-rules-of-the-games/).

### Athlete and court

Tripo billed 20 credits for the 43,738-triangle PBR source, 0 for biped verification and 25 for the Mixamo FBX. The preview showed the requested pose and clothing. Blender corrected orientation and extracted the 2K base color and normal. Unity verified a valid Humanoid, hips 1.00 m high and left/right wrists at −0.71/+0.72 m. Eight actions were sampled at 30 Hz from the local 60 fps Blender animation scene. The first edit-mode simulation showed a net rebound but no MonoBehaviour callbacks, so collider checks must measure velocity there and verify callbacks during play.

The revised Unity physics check passed both velocity reversals. Predicted landing at (−2.00, 0.105, 6.00) after 1.650 s. PhysX at 1.640 s measured (−1.98, 0.20, 5.93). Court and ball prefabs use discrete net, sand and padded post colliders.

### Motion

The animation bake produced a directional locomotion blend tree, stride layer and six impact events. Unity sampled the imported pass and fired one event. The blended hand point was (−0.01, 1.21, 0.29) 70 ms after the event. Movement uses planar acceleration and separate vertical jump integration, with the athlete rig driven from joint directions and a two-bone reach adjustment.

### First Play Mode match

The first seeded AI match ended 7–5 with 12 serves, passes, sets and attacks. No team returned a spike, so the full-rally test failed. The blocker was aiming at the projected sand position of the set instead of its attack height. Adjusted the interception position and timing, freed the back defender to dig and added roll shots.

Second Play Mode run reached 9–8, with 44 blocks and 3 dives, before the original test timeout. Several blocks registered too far behind the net. Limited blocks to the top tape area, angled deflections down and extended the test horizon for deuce.

Third run passed in Unity Play Mode. Azure won 7–4 in 102.07 simulated seconds. The 59 contacts included 11 serves, 15 forearm passes, 15 sets, 15 attacks and 3 blocks. Longest rally 8 contacts. Sand collision events, deuce, a deciding set, match completion and reset passed.

### Difficulty and full-match checks

Unity completed all four seeded matches. Short sets use the same two-point lead condition as the standard format.

| AI | Format | Match result | Contacts | Longest rally |
| --- | --- | --- | ---: | ---: |
| Easy | Short | 6–4 | 78 | 17 |
| Normal | Best of three | 2–0 sets, 42–29 total points | 467 | 16 |
| Hard | Short | 6–8 | 71 | 10 |
| Very hard | Short | 0–3 | 39 | 21 |

The standard match included 71 serves, 115 forearm passes, 124 sets, 124 spikes, 31 blocks and two dives. Separate score tests exercised deuce and a 15-point decider. These are reproducible scenarios, not a statistical comparison of the AI levels.

### Presentation and builds

The project has 19 animation assets including a stride layer and six contact events. The venue uses a procedural net grid with a separate shadow mesh, padded posts, sun, ambient occlusion, post-processing, two combined spectator terraces, a working electronic scoreboard, a referee platform, palms, water, boats and light masts. Audio includes synthesized ball, whistle, crowd, surf and footstep sounds. The first capture revealed sand tiling and net aliasing. Replaced the sand noise with a periodic texture and added screen-space filtering to the weave.

The matching Windows Mono module was missing from the installed editor. Its installer was checked against the local Unity manifest checksum and Apple signature, then extracted into a temporary Unity copy. The original editor installation and project build list were preserved. The dedicated player builder filters unused terrain and lighting variants only while building this scene. Revisit the filter before adding terrain, baked GI, other rendering paths or additional lighting.


### Player checks

The first attempt to inject controls inside a tight headless Editor loop did not reproduce a mouse release reliably. In the standalone macOS build, the system mouse could also reclaim the active device between simulated shots. The QA-only launch option now selects the virtual keyboard and mouse after input updates. The production path uses normal Unity Input System devices. The standalone check recorded a successful service, a 6.4 m/s sprint, a jump, a switch to the other athlete and a pause. The three staged incoming trajectories produced one pass, one set and one spike by the controlled athlete. The name tag now clears the incoming ball. See [screenshots and test output](Builds/Verification/).

Both standalone players built with zero errors. The Windows x64 ZIP contains 202 entries, passed CRC validation and includes the game assembly, player runtime, Mono runtime and playable scene. The macOS app passed signature verification and ran locally. Windows execution and performance testing remain open.

## Remaining work

- [ ] Run the Windows player on target hardware and profile frame times, graphics settings and sound levels. This Mac does not have a Windows runtime.
- [ ] Finish distinct player faces, builds and sportswear. The four kit variants currently use the same Tripo athlete. The environment, ball and supporting props were built locally. No extra Tripo runs were purchased.
- [ ] Refine the authored run, jump, dive, block and spike poses. Foot planting, contact recovery, hand orientation, close-up skin and cloth need a dedicated animation and art pass.
- [ ] Improve the simplified crowd and distant scenery, add dynamic reactions, refine audio and evaluate multi-level LODs. No occlusion data was baked for the open court.
- [ ] Playtest difficulty, camera occlusion and human timing with multiple players. Automatic tests cover controlled shots and AI matches, not human game balance.
- [ ] Expand officiating beyond the implemented rally, boundary, touch, antenna, serve order, change-of-end and scoring logic. Net touches by athletes, detailed ball-handling faults, sanctions and tournament timeout procedures are outside this build.
