# Littoral

An offline, third-person beach volleyball game for two teams of two. Control one athlete and switch to your teammate, or watch the computer play both sides.

## Play

On this Mac, open [Littoral.app](Builds/Mac/Littoral.app). On Windows, extract [the Windows package](Builds/Littoral-Windows-x64.zip) and launch `Littoral.exe`. Keep the data folder and DLLs beside it. In Unity 6000.6.11f1, choose **Littoral → Open match scene** and press Play. The original SampleScene stays available.

Click a row to cycle teams, first player, difficulty, format or first serve. **Play match** gives you one athlete. **Watch AI** runs the same rules and ball simulation with all four athletes automated. Start with a three-point set to learn timing. All formats require a two-point lead.

| Default | Action |
| --- | --- |
| W A S D and Left Shift | Move and sprint |
| Mouse and scroll wheel | Aim, pan and zoom |
| Left mouse at service | Hold for power and release to start the toss |
| E | Forearm pass |
| Right mouse | Set |
| Left mouse in play | Spike. Move into position and hold early for an assisted jump |
| Space | Jump manually |
| Q | Block near the net or dive from the backcourt |
| Tab | Switch teammates between contacts |
| C | Toggle wide view |
| Escape | Pause, see controls, resume, restart or return to the menu |

The yellow-green cross is the target for a serve or attack. Move toward the white cross for your next touch. A cyan cross belongs to your teammate. Hold the shot key through contact. Your teammate moves to cover the next touch. A swing can miss. The ball must reach the player's actual hands or forearms during the contact window.

## Edit and build

- Open `Assets/Littoral/Settings/Match.asset` to change keys, mouse buttons (0 left, 1 right, 2 middle), sensitivity, acceleration, jump speed or scoring. Defaults are best of three to 21, with a 15-point decider. See the [FIVB rules](https://www.fivb.com/beach-volleyball/the-game/official-rules-of-the-games/) for the full sport rules.
- The scene lives at `Assets/Littoral/Scenes/Littoral.unity`. The athlete, match ball, sand court, coastal background and stands are separate prefabs. The scene references those assets directly. All runtime data is local.
- Choose **Littoral → Build Windows x64** in an editor with Windows Build Support (Mono). The build command explicitly selects this scene. It does not require changes to the existing project scene list.
- For a headless build, run the Unity editor executable with `-batchmode -nographics -quit -projectPath "<project>" -buildTarget Win64 -executeMethod Littoral.Editor.Bake.Windows -logFile "<build.log>"`. Close that project in other editor instances first.
- To reproduce the Play Mode check on a working copy, use `-batchmode -nographics -projectPath "<copy>" -executeMethod Littoral.Editor.Bake.Smoke -logFile "<test.log>"` without `-quit`. The check exits with a status and writes its findings to the log. The editor generation methods rebuild authored assets, so use a copy for regeneration.

- On macOS the player accepts `-littoralQA` to replay the input and screenshot checks with virtual devices. It exits after checking a serve, sprint, jump, player switch, pause, forearm pass, set, spike and the results screen. The results screenshot uses a fixed score fixture. The Play Mode suite plays the matches to completion.
- [Test evidence](Builds/Verification/Unity-checks.txt) includes measured results. [Match screenshot](Builds/Verification/Spike.png) shows a player-controlled attack.

## Source material

The approved Tripo generation, task records, native mesh and rig are in `ArtSource`. Only the converted FBX and game textures are imported into the player. The four kit colors share one rig and facial model. Blender scripts in `Tools/Littoral` document the orientation fix and animation sampling. The sampled motion data is included in `Assets/Littoral/Editor/Motion.json`. The original Blender work is unchanged. To inspect the original player, open [the Tripo preview](ArtSource/tripo-out/littoral-player-639cc4b0/preview.png). The Barlow Condensed fonts are distributed with their SIL Open Font License in `Assets/Littoral/UI`.

See [DEVELOPMENT.md](DEVELOPMENT.md) for responsibilities, tests and limitations.
