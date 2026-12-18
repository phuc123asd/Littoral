# Littoral project context — 2026-12-16

Confirmed Unity 6000.6.11f1, URP 17.6, Input System 1.20.1, uGUI 2.6. No Pipeline or Unity Test Framework dependency in manifest. No Git repository or AGENTS.md found.

Production: `Assets/Littoral/Scenes/Littoral.unity`. SampleScene is a pre-existing court; user authorizes replacing it with an independent animation lab. Backed up under `Backups/AnimationLab-before-20261216` with source archive and SHA256 manifest.

Runtime code: `Assets/Littoral/Scripts`. MonoBehaviour match coordinator owns fixed 100 Hz simulation, scoring, ball, AI and inputs. Athlete.Bind disables both Animators; manually evaluates Beach controller, maps animated Athlete direction fields to humanoid bones in private Pose, then RallyMotion overlays six transform clips with contact alignment and GroundLeg foot IK. PoseLayer requires 65 original mixamorig bones. Do not regenerate avatar or skeleton.

Original assets: Athlete.prefab wraps Athlete.fbx, Humanoid avatar and Lagoon material. 19 direction-field clips in Animations; six 60 fps transform clips under Resources/LittoralMotion. Beach and Net controllers. Clips must be audited through AssetDatabase, including embedded clips. Root movement owned by Athlete.Step, not root motion. Preserve all production files.

Inputs in MatchSettings asset; E pass/Q contextual defense, mouse left attack, right set. Lab uses separate Movement and Skill modes to resolve Q/E rotation conflict. No production mapping change.

Existing verification is custom Editor smoke/benchmark plus standalone PreviewCheck. Test new scene in a separate project copy while production Editor remains open. Lab code/assets live only under Assets/LittoralAnimationLab; reports under AnimationLabReports. Editor generators use Unity APIs; never hand-edit scene YAML.

Sources: DEVELOPMENT.md, LITTORAL.md, ProjectVersion.txt, manifest.json, Athlete.cs, RallyMotion.cs, PoseLayer.cs, MotionBuilder.cs, Match.cs, MatchSettings.cs, Athlete prefab and FBX importer. Visual quality remains unverified until rendered review; numeric warnings do not imply incorrect technique.

## Unified animation sources — 2026-12-17

The 19 clips in Assets/Littoral/Animations are authoritative for both game and SampleScene. RallyMotion resolves its six sequence phases from the existing Beach controller references and samples Athlete fields through Athlete.SamplePose, preserving gameplay marker times. Preparation/recovery phases scale to their sequence windows. Retired transform sources and trials are backed up outside Assets in Backups/UnifyAnimations19; no runtime Resources.Load of LittoralMotion remains. Raw lab preview omits contextual gameplay IK; Production Runtime Preview adds the same correction solvers.
