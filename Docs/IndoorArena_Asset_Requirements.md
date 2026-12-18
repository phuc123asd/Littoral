# Littoral indoor volleyball arena asset requirements

Phase 1 asset audit · 17 December 2026

## What to supply

- **One modular indoor sports hall package** covering the hall shell, wall bays, ceiling, exposed roof structure and indoor high-bay fixtures. Supply these as independently usable meshes or named FBX children. If one package meets several line items, use its license and source files across those IDs.
- **One seamless maple sports-floor PBR set** with Base Color, Normal and Roughness. Include its physical repeat size. Also supply a wall finish and ceiling finish if the venue package lacks suitable maps. The flat deck, its painted lines and the initial painted equipment finishes can be authored in Unity.
- **One adjustable indoor volleyball equipment package** covering the net, two padded posts, antennas and tension hardware. One kit may cover all four IDs when each component is separable. A professionally authored net is the priority if individual components must be sourced.
- **Asset license records and original source archives** for each supplied package. The project already has a volleyball with a 0.21 m effective diameter and a sphere collider. A close-up ball upgrade is recommended only if the existing visual fails review.

Use the [checklist](IndoorArena_Asset_Checklist.md) for delivery and the [CSV manifest](IndoorArena_Asset_Manifest.csv) to sort the same IDs by priority and status. The suggested standalone FBX filenames describe individual components. One conforming package can satisfy multiple IDs.

## Project audit

Inspection covered serialized scenes, the asset tree and metadata, packages and render settings, the lab runtime and Editor code, and relevant beach-match assets. Findings describe the files on disk. Current in-memory Editor state, lighting appearance, and Play Mode behavior were outside this inspection. No Git checkout was present in the project root.

### Unity configuration

| Item | Observed configuration |
| --- | --- |
| Editor and pipeline | Unity 6000.6.11f1, revision `34837772f4f8`. URP 17.6.0 is selected by the quality overrides. The Graphics Settings default pipeline field is empty. Serialized current quality and Standalone default are both PC (index 1). [Editor version](../ProjectSettings/ProjectVersion.txt) · [Graphics](../ProjectSettings/GraphicsSettings.asset) · [Quality](../ProjectSettings/QualitySettings.asset) |
| Graphics and quality | Linear color space, linear light intensity and color temperature enabled. PC uses full render scale, HDR, 1× MSAA (off), depth and opaque textures, Forward+, and active SSAO (intensity 0.4). Its URP shadow distance is 50 m, with four cascades, 2048 main/additional shadow atlases, and soft and additional-light shadows enabled. PC quality specifies four skin weights and forced anisotropic filtering. Both URP assets enable SRP Batcher and reflection probe blending/box projection/atlas, and use classic Light Probe Groups. Realtime reflection probes and mip streaming are disabled in the quality tiers. [Player settings](../ProjectSettings/ProjectSettings.asset) · [PC URP asset](../Assets/Settings/PC_RPAsset.asset) · [PC Renderer](../Assets/Settings/PC_Renderer.asset) |
| Mobile tier | URP Forward, render scale 0.8, HDR, 1× MSAA, no default depth/opaque copies, no renderer features, one shadow cascade and a 1024 main atlas. Additional-light and soft shadows are disabled. The renderer descriptions above reflect serialized pipeline assets. [Mobile URP asset](../Assets/Settings/Mobile_RPAsset.asset) · [Mobile Renderer](../Assets/Settings/Mobile_Renderer.asset) |
| Packages and input | Direct dependencies relevant here are URP 17.6.0, Input System 1.20.1 (selected in Player Settings), uGUI 2.6.0, and engine Animation, Physics and Cloth modules. The lockfile resolves Render Pipelines Core and Shader Graph 17.6.0, and Test Framework 1.8.0 transitively. The lab uses TextMesh Pro resources and custom Editor/runtime checks. No Animation Rigging, Cinemachine, HDRP, dedicated glTF importer, or Unity MCP provider was found in project package or tool configuration. [Manifest](../Packages/manifest.json) · [Package lock](../Packages/packages-lock.json) |
| Scenes and startup | The Editor Build Settings contains one enabled scene, `Assets/Scenes/SampleScene.unity`, which is the Animation Testing Lab. The separate beach-match scene is `Assets/Littoral/Scenes/Littoral.unity`. No first-party assembly definitions were found. The match and lab use first-party MonoBehaviours and Editor scripts. [Build settings](../ProjectSettings/EditorBuildSettings.asset) · [SampleScene](../Assets/Scenes/SampleScene.unity) · [Beach match](../Assets/Littoral/Scenes/Littoral.unity) |

### Existing environment and reusable resources

| Resource | Evidence and disposition |
| --- | --- |
| Indoor hall, walls, ceiling and structure | No usable indoor hall or separate gym architectural mesh was found in active `Assets/` or local `ArtSource/`. The only active imported geometry source (FBX/OBJ/GLB/Blend) is the athlete FBX. Standalone court and scenery meshes under the beach assets are generated Unity meshes. |
| Lab floor, markings and materials | SampleScene serializes a 24 × 24 m neutral floor cube, 0.12 m thick, centered at Y = −0.06, giving a top at Y = 0. Its BoxCollider has the same top. The separate 1 m grid has 42 LineRenderers, contact guides and meter labels. `StudioFloor.mat`, `Grid.mat` and `ContactReference.mat` support lab readability. No maple sports floor, indoor floor PBR set or active regulation court artwork was found. `Assets/Color` contains simple court-color materials. [Scene](../Assets/Scenes/SampleScene.unity) · [Lab environment generator](../Assets/LittoralAnimationLab/Editor/LabBuilder.cs) |
| Beach court, net and hardware | `Court.prefab` has a generated 16 × 8 m sand court and boundary tape, padded posts, antennas, referee stand and an 8.5 m net proxy. Its net uses a weave quad and separate shadow mesh. Reuse the mesh separation and collider approach as references. The prefabricated beach assembly has different dimensions and appearance from the indoor kit. [Court prefab](../Assets/Littoral/Prefabs/Court.prefab) · [Court generator](../Assets/Littoral/Editor/CourtBuilder.cs) |
| Volleyball | `Ball.prefab` has a sphere visual, `MatchBall.mat`, generated `Panels.png` (1024 × 512), a 0.27 kg Rigidbody with continuous dynamic collision detection, and a SphereCollider with effective radius 0.105 m. Suitable for initial visual reuse, with close-up and physics use subject to the checks below. `Assets/Volleyball.mat` is a separate material. [Ball prefab](../Assets/Littoral/Prefabs/Ball.prefab) · [Ball builder](../Assets/Littoral/Editor/CourtBuilder.cs) |
| Lighting | The lab uses flat ambient, no assigned skybox, and realtime Key/Fill/Rim directional lights (1.4/0.85/1.0, soft shadows on Key only). No scene reflection probe, Light Probe Group or custom baked lighting data was found. The Observation camera has post-processing disabled and no Volume is wired in the scene. A project `SampleSceneProfile` with tonemapping/vignette/Bloom exists on disk, and the pipeline points to `DefaultVolumeProfile`, so neither asset establishes the lab's rendered look. Beach `Sun`, the procedural sky and light mast scenery are references for implementation. No indoor fixture model or HDR/EXR environment was found. [Scene](../Assets/Scenes/SampleScene.unity) · [Volume profile](../Assets/Settings/SampleSceneProfile.asset) · [Beach scene](../Assets/Littoral/Scenes/Littoral.unity) |
| Environment finishes and optional objects | Beach steel, cord, canvas, post padding and apron materials are simple starting references for URP material setup. Quartz/Granules are sand. The beach referee stand and electronic score are optional reference assets. An indoor adaptation can reuse their design approach. No dedicated indoor wall/ceiling PBR pack, acoustic baffle set or cart was found. [Beach materials](../Assets/Littoral/Materials) · [Beach court prefab](../Assets/Littoral/Prefabs/Court.prefab) |

### Animation Lab dependencies and environment constraints

| Dependency | Current implementation and integration requirement |
| --- | --- |
| Production athlete, 65 bones and Humanoid Avatar | `Library.asset` points to `Athlete.prefab` and `Match.asset`. The serialized edit preview uses the mesh and Humanoid Avatar subassets of `Athlete.fbx`, `Lagoon.mat` and the root `Beach.controller`. The scene’s skinned mesh lists 65 bone references and the existing rig audit records a valid Humanoid. Preserve prefab, FBX importer settings, Avatar, `mixamorig:` hierarchy, binding paths, skin, materials and the lab sampler’s transform-only skeleton. The FBX’s existing import scale 1.89 is specific to the athlete. [Library](../Assets/LittoralAnimationLab/Library.asset) · [Player prefab](../Assets/Littoral/Prefabs/Athlete.prefab) · [FBX settings](../Assets/Littoral/Characters/Athlete.fbx.meta) · [Existing rig audit](../AnimationLabReports/AssetAudit.md#production-rig-and-movement) |
| Animation Browser | `AnimationLab` initializes `LabPoseSampler` from the production prefab. The current library has 19 originals and 19 Experimental references. The browser and screen-space overlay expose play, pause, stop, scrub, speed and queue. Preserve the library, clip IDs, shared controller links, Canvas, input and the lab’s fonts. Prior reports listing 25 clips predate the current 19-entry library. [Runtime](../Assets/LittoralAnimationLab/Runtime/AnimationLab.cs) · [UI](../Assets/LittoralAnimationLab/Runtime/LabUI.cs) · [Canonical checks](../Assets/LittoralAnimationLab/Editor/CanonicalAnimationChecks.cs) |
| Movement Tester | Manual root movement handles WASD, sprint, rotations, jump/landing and reset. Landing snaps to world Y = 0 and horizontal travel is softly braked outside 8 m from origin. The floor collider cannot compensate for a change in visual floor height. Keep a level floor through the test zone, preserve the reset transform and provide clearance beyond the soft boundary. [Movement code](../Assets/LittoralAnimationLab/Runtime/AnimationLab.cs) |
| Skill Tester | Uses production settings for pass, contextual block or dive, spike and set. Block/dive selection uses `abs(Z) < 1.4 m`. Keep Z = 0 as the net/center reference and preserve the local contact setup, jump/landing clearance and screen-space pointer handling. Raw preview samples motion without a live ball. [Skill routing](../Assets/LittoralAnimationLab/Runtime/AnimationLab.cs) · [Match settings](../Assets/Littoral/Settings/Match.asset) |
| Seven Camera Views | One Observation camera serves Front, Side, Rear, Left, Right, Three-quarter and Free. The view labels are confirmed in `LabUI`. The existing orbit angles for Side and Right are both 90°. Camera FOV is 36°, near/far clip 0.05/100 m, and orbit distance 1.8–15 m plus free pan. Keep the mount geometry, wall bays, ceiling and net independently hideable in a later diagnostic view. At a 15 m orbit around an athlete near the nominal 8 m radius, the camera can reach roughly 23 m from center before free pan. The proposed minimum hall needs a visibility solution for those shots. Verify the existing framing in all seven modes, including maximum zoom-out and free orbit. [Camera code](../Assets/LittoralAnimationLab/Runtime/AnimationLab.cs) · [View labels](../Assets/LittoralAnimationLab/Runtime/LabUI.cs) |
| Blend Tester and Original/Experimental Comparison | The blend tester samples source/destination poses on the same rig and blends using timed/exit controls or a manual weight. Comparison switches the selected entry’s original/Experimental source and retains versioned clip data. Keep the original and experimental clip bindings and use consistent framing/lighting for comparisons. [Blend and comparison controls](../Assets/LittoralAnimationLab/Runtime/AnimationLab.cs) · [Library](../Assets/LittoralAnimationLab/Library.asset) |
| Skeleton Debugger and Motion Measurement Tools | `LabDebugView` draws bones/joints, paths, foot contacts, center-of-mass estimate, penetration and IK targets. `LabAnalysis` derives sole height from world-space positions with a contact threshold of 0.025 m and penetration tolerance of 0.015 m, and samples slide, joint, root and pelvis speeds. Maintain the meter grid as a diagnostic overlay and preserve visibility/contrast with the new line paint. Preserve the overlay’s references and check for z-fighting and duplicate court lines. [Debugger](../Assets/LittoralAnimationLab/Runtime/LabDebugView.cs) · [Measurements](../Assets/LittoralAnimationLab/Runtime/LabAnalysis.cs) |
| Production IK and contact | Raw clips and the opt-in Production Runtime Preview serve different test contexts. The isolated production adapter uses `GroundLeg`, `PassPlatform`, `RallyMotion.Align`, `AttackTrack` and athlete reach. Its current pass/attack preview relies on a stationary local target and solver context. `GroundLeg` pins to the calibrated sole plane. Preserve those bindings, contact offsets and root placement. Net and ball visuals can be shown independently of simulated contacts. [Adapter](../Assets/LittoralAnimationLab/Runtime/ProductionPreview.cs) · [Foot solver](../Assets/Littoral/Scripts/Animation/PoseLayer.cs) · [Contact solver](../Assets/Littoral/Scripts/Animation/RallyMotion.cs) |

**Ball integration warning.** The beach `VolleyBall.OnCollisionEnter` classifies a collider literally named `Sand` as a landing and sends other collisions to the net-hit path. Reuse the visual/sphere alignment in the indoor lab. A live indoor ball or transfer of match rules needs separate verification and explicit scope. The lab’s movement and measurement remain governed by their current code and datum. [Ball callback](../Assets/Littoral/Scripts/Ball/VolleyBall.cs)

**Scene ownership warning.** The legacy `LabBuilder.Build` creates a fresh scene and saves it over SampleScene. Its standalone build helper calls that method before building. A later arena workflow needs a scene-preserving build path before using that helper on an arena-integrated lab. [Lab builder](../Assets/LittoralAnimationLab/Editor/LabBuilder.cs)

The existing `Unified19` check output records finite poses for all 19 shared clips on the 65-bone rig and one impact event each in its pass and spike sequences. It provides a recorded baseline for a later rerun. [Existing canonical check output](../AnimationLabReports/Unified19/Checks.txt)

## Dimensions and fit

One Unity unit equals one meter. Use Y up, X across the court and along the net, Z along the sidelines, and the finished playing surface at Y = 0. Keep the lab’s world origin and baseline reset orientation. Dimensions below assume the court’s center is at that origin.

| Feature | Requirement or design target |
| --- | --- |
| Playing area | The brief specifies **18 × 9 m**. Outside edges at Z = ±9 m and X = ±4.5 m define the measured rectangle. Each half measures **9 × 9 m** from the center axis to the respective outside end line. |
| Center and attack | Center-line axis at Z = 0. On each half, position the attack line so its rear edge, farthest from the center line, is exactly **3 m** from that axis. Production line-width target is 0.05 m. Center the center-line stroke on its axis and keep boundary strokes inside the rectangle. |
| Net height | Top edge measured at the center is **2.43 m for men** and **2.24 m for women** above the finished court. Author independent fixture presets using the same floor datum. Posts must allow a vertical adjustment of at least 0.19 m. Check the top tape, hardware and both anchors after conversion. |
| Equipment fit | Source a 9.5–10.0 m long × ~1.0 m deep net with ~0.10 m cells, a pair of posts around 2.55 m tall with centers 0.50–1.00 m outside the sidelines, and antennae about 1.80 m long × Ø0.010 m, with 0.80 m above the net. Use X = ±5.25 m as a staging post-center target, subject to hardware fit. Provide cable reach from net ends to the posts. Target Ø0.208–0.213 m for any replacement ball visual. |
| Free zone, hall and camera fit | Keep a clear 24 × 15 m minimum deck planning footprint (3 m beyond each line) and prefer 31 × 19 m (6.5 m end and 5 m side allowance) where the hall permits. Prefer a 36 m long × 32 m wide hall or larger with 12.5 m clear height to the lowest over-court fixture/beam. Keep columns, hard edges, props and changes of level out of the playing and diagnostic area. Treat free-zone, hall and accessory values as sourcing and fit targets. Competition-specific certification would require checking the applicable event rulebook and facility specification. |

The source package should give a unit declaration, pivot diagram or labeled dimensional drawing. Verify the clear interior span and fixture clearance separately from the external building bounds. Check floor and both preset net heights in meters, antenna height/spacing, socket-to-post fit and ball diameter from imported meshes. Units conversion can correct a uniform exporter scale. Incorrect proportions, mesh openings, baked lines or unsuitable equipment anchors need source adjustment.

## Asset intake and Unity import

1. **Model delivery.** Prefer FBX with meter units, Unity-facing orientation documented (+Y up, +Z forward after conversion), correct normals, named meshes and identity scene rotations/scales after normalization. Use a center pivot at the court surface or floor-level origin for hall/deck. Use bottom-center pivots for posts/walls, attachment pivots for fixtures and a true center pivot for the ball. Enable file unit conversion and begin with importer Scale Factor 1, then measure bounds in a scratch import later. Bake axis conversion if needed and verify pivots, normals, lightmap charts and LODs before placing. OBJ is suitable only for simple static geometry delivered with explicit units and separate maps. GLB is source-only for this handoff unless first converted to FBX with the map channels documented.
2. **Meshes and materials.** Static pieces default to Rig None, Import Animation off, BlendShapes off, Read/Write off and Generate Colliders off. Keep imported normals where authored, and import or calculate tangents consistently for normal maps (MikkTSpace when calculated). Create explicit URP material assets and remap stable submeshes. Preserve UV0 for textures and unique padded lightmap UV1 (second channel, called UV2 in some DCC/Unity APIs) for baked static receivers. Use importer Generate Lightmap UVs if supplied charts are missing, then check overlaps, padding and seam visibility. Keep separate pieces only where LOD, lighting, finish, occlusion, or diagnostic toggles require them.
3. **Texture workflow.** Prefer lossless PNG/TGA maps, with JPG accepted for opaque Base Color only when artifacts are absent. Set Base Color and emissive color to sRGB. Import normal maps as Normal map, verify the green channel orientation, and sample Roughness, Metallic, Smoothness, AO and painted masks as linear data. For URP Lit metallic workflow, convert Roughness to Smoothness (1 − Roughness) and pack Smoothness into metallic texture alpha when using a map, with Metallic in red. Use an independent AO map or route its green channel per URP material conventions. Use metallic 0 for wood, fabric, concrete, rubber, plastic and coated surfaces unless a distinct exposed metal is present. Keep source maps for repacking, use mipmaps and platform-supported compression, and visually compare normal/alpha compression on Metal. Use floor anisotropy at grazing angles. The catalog uses BC for Base Color, N for tangent-space Normal, R for Roughness, M for Metallic, AO for Ambient Occlusion, and E for Emission.
4. **Collider separation.** Prefer simple static BoxColliders, capsules or a separate low-poly collision hull when needed. Specify which objects participate in diagnostic-only, ball and world collisions before wiring. A flat collider is enough for the court floor and flush markings need none. The net can use a thin optional ball proxy with no athlete collision during baseline tests. Keep rail/fixture/acoustic/decor pieces out of the contact solver and colliders off by default unless a tested interaction requires them.
5. **M2 starting budget.** Start with 1K–2K repeatable textures, one 2K wood set (4K only after close-up profiling), and 512–1K small-prop maps. Aim for ~100k–180k visible triangles for the near arena shell/equipment combined, excluding the athlete and overlays, and around 20–40 shared arena materials before discovering whether the budget can be raised. Individual catalog budgets are per asset/module and should be checked with repeated instances in the wide shot. Share repeatable fixture/panel materials and make side/ceiling chunks independently cullable. Prefer baked static GI and probes plus one controlled shadowed key for the athlete. Use a masked/mesh LOD for the net and compare thin-line shimmer, overdraw and SSAO on the M2. Profile CPU/GPU frame time, draws and texture memory at 1080p with overlays and the widest view, targeting 16.7 ms/frame for 60 fps as a first pass. These figures are budgets to validate.

## Sourcing and priority

**A · Supplied model.** Authored architecture, net and hardware deliver convincing profiles and close-up detail. They need dimension, topology, UV and material checks and may arrive split across several files.

**B · Unity geometry or scene setup.** A flat finished deck, mathematically placed court strokes and collision proxies can match surveyed dimensions exactly. Geometry provides the shape and final surface materials provide the finish. Lights and probes can be configured as Unity scene objects with no external content. These pieces need integration review for aliasing, lightmap seams, collisions and contact visibility.

**C · Unity materials and textures.** Tileable PBR maps give believable material at modest memory cost. Materials can use constants for solid finish controls and texture sets for detectable variation. Assess physical repeat size and tiling in close and wide shots.

**D · Combination.** Author distinct forms externally and assemble or finish repetitions, mounts and material variations in Unity. This keeps the source package lean. Variants and replacements still need consistent pivots, UV density, clearance and LOD behavior.

**MANDATORY** covers the initial realistic venue, including items built in Unity and reused in place. **RECOMMENDED** improves finish or lighting and can follow baseline integration. **OPTIONAL** can be postponed. Each catalog entry identifies its current status and acquisition route. Local filename examples identify later Unity outputs for procedural assets and incoming source files for supplied assets.

## Asset preparation folder structure

```text
Littoral_Indoor_Arena_Assets/
├── Environment/
│   ├── Arena_Main/
│   ├── Arena_Walls/
│   ├── Arena_Ceiling/
│   └── Structural_Elements/
├── Court/
│   ├── Court_Floor/
│   ├── Court_Markings/
│   └── Court_Textures/
├── Equipment/
│   ├── Volleyball_Net/
│   ├── Volleyball_Posts/
│   ├── Antennas/
│   └── Volleyball/
├── Materials/
│   ├── Wood/
│   ├── Metal/
│   ├── Fabric/
│   ├── Concrete/
│   └── Wall_Materials/
├── Lighting/
│   ├── Light_Fixtures/
│   └── HDRI/
├── Optional/
│   ├── Referee_Stand/
│   ├── Scoreboard/
│   └── Additional_Equipment/
└── Licenses/
    └── Asset_Licenses.txt
```

Stage this folder outside `Assets/` until approval. Keep originals and license evidence there. The later Unity import can mirror the runtime categories under a dedicated arena asset root, with curated FBX/textures and Unity-authored materials, prefabs and lighting assets. Keep cables with `Volleyball_Net`, post padding with `Volleyball_Posts`, ceiling/wall texture bundles in `Wall_Materials`, and optional textures alongside their props. The wood master lives under `Materials/Wood`, with `Court/Court_Textures` available for court-specific derivatives. Keep one copy of shared maps. Record the creator/vendor, item name and version, source URL, license name/version, acquisition date, proof of entitlement, permitted project use/modification, redistribution limits, required notices and IDs served in `Asset_Licenses.txt`. Check bundled maps, fonts and logos individually where their terms differ. Deliver raw source only through channels the license permits. This phase leaves the proposed intake folders uncreated.

## Acceptance checks after delivery and approval

1. Verify hall, fixtures, floor and both net height presets against the dimensional schedule. Compare the visual and collision top of the deck at Y = 0 with the lab’s existing datum. Confirm 1 m grid spacing and no raised line/collider seams across the play and travel zones.
2. Compare original and experimental playback, browser controls, movements, skill mappings, blend weights, debug overlays, analysis values and opt-in production corrections with a reference captured before arena integration. Sample identical clips/times. Include pass and spike contact references, landing, sprint, dive and reset. Confirm that the Avatar and all 65 bone references resolve. Validate the seven camera modes and widest free views, including the net’s effect on silhouette and contact visibility.
3. Review floor sheen, net readability and dynamic athlete lighting on the desktop URP tier. Check imported scale, lightmap layout, shaders and materials, and run the M2 profiling shots. If live ball testing is approved separately, verify ball filters, bounce, collider surfaces and event classification before treating indoor physics results as representative.

## Asset catalog

### Arena environment

#### ENV-01 · Modular indoor sports hall shell

- **Priority and availability** MANDATORY · Supply.
- **Sourcing method** A · Professionally authored model.
- **Exact English search phrases** “modular indoor single court sports hall interior FBX” · “steel portal frame volleyball training arena interior game ready”.
- **Recommended filename and folder** `Arena_Main.fbx` in `Environment/Arena_Main/`.
- **Format** FBX.
- **Textures** Use MAT-04 to MAT-06 and shell package maps where suitable. 1K–2K for atlases.
- **Dimensions** 36 m Z × 32 m X clear interior preferred · 12.5 m clear height to lowest overhead object.
- **Geometry** 15k–35k triangles for unique primary shell pieces, excluding separately listed modules.
- **UV mapping** UV0 and padded second UV channel for static baking.
- **Animation** None.
- **Collision** Separate perimeter proxies only where later required.
- **Material separation** Separate slab, shell, doors/glazing and wall/ceiling/structural groups.
- **Unity import and acceptance** Court-center pivot at finished floor datum. Keep external shell, walls, ceiling and spans as independently hideable objects and verify interior dimensions. Accept one package for ENV-02 through ENV-04 and LGT-01 when each criterion is met.

#### ENV-02 · Interior wall bays and end walls

- **Priority and availability** MANDATORY · Supply or bundled.
- **Sourcing method** A · Professionally authored model.
- **Exact English search phrases** “indoor sports hall modular end wall bays FBX” · “volleyball gym painted concrete wall panel interior 3D asset”.
- **Recommended filename and folder** `Arena_Walls.fbx` in `Environment/Arena_Walls/`.
- **Format** FBX.
- **Textures** MAT-04 concrete and MAT-05 wall finish, 1K–2K tileable sets.
- **Dimensions** Repeatable 3–6 m wide bays to full hall height · lower wall protection zone ~2–3 m tall.
- **Geometry** 0.5k–3k triangles per bay before doors and wall protection.
- **UV mapping** UV0 with consistent tile density and padded second UV channel.
- **Animation** None.
- **Collision** Optional single planar box per solid wall outside test area.
- **Material separation** Separate upper finish, base and lower protection panels.
- **Unity import and acceptance** Floor-edge pivot. Request clean joins and split end/side bays for occlusion and unobstructed camera checks.

#### ENV-03 · Ceiling and roof underside modules

- **Priority and availability** MANDATORY · Supply or bundled.
- **Sourcing method** A · Professionally authored model.
- **Exact English search phrases** “indoor gymnasium standing seam roof underside FBX” · “sports hall perforated acoustic ceiling modular 3D model”.
- **Recommended filename and folder** `Arena_Ceiling.fbx` in `Environment/Arena_Ceiling/`.
- **Format** FBX.
- **Textures** MAT-06 · 1K–2K BC, N, R if bundled.
- **Dimensions** 3–6 m repeat modules · roof underside high enough to keep fixtures and beams at or above 12.5 m over the playing area.
- **Geometry** 0.5k–2.5k triangles per bay · use maps for corrugation away from silhouette.
- **UV mapping** UV0 aligned to panel direction, with padded second UV channel.
- **Animation** None.
- **Collision** None for the lab.
- **Material separation** Separate roof liner and any trim/matte service plates.
- **Unity import and acceptance** Grid-snapped edge pivot. Split long spans into cullable groups. Keep the clear height independent of roof thickness.

#### ENV-04 · Roof beams, trusses and structural columns

- **Priority and availability** MANDATORY · Supply or bundled.
- **Sourcing method** D · Supplied and Unity-authored components.
- **Exact English search phrases** “indoor sports hall portal frame roof steel truss FBX” · “modular gym steel I beam column bracing game ready”.
- **Recommended filename and folder** `Arena_Structure.fbx` in `Environment/Structural_Elements/`.
- **Format** FBX.
- **Textures** MAT-02. Use a 1K bolt/trim atlas only if hardware detail needs it.
- **Dimensions** Portal spans fitted to hall width, around 32 m clear span at 4–6 m bays. Keep supports outside the free zone and beam bottoms ≥12.5 m over the court.
- **Geometry** 2k–6k triangles per visible full-span truss · LOD narrow bracing on wide views.
- **UV mapping** UV0 tiling/trim and padded second UV channel for baked pieces.
- **Animation** None.
- **Collision** Optional box proxies on accessible perimeter columns only.
- **Material separation** Separate paint slot and exposed fasteners where visible.
- **Unity import and acceptance** Supply one authored frame and repeat it in Unity. Use end/base pivots as applicable and preserve authentic beam profiles.

#### ENV-05 · Surrounding floor and circulation apron

- **Priority and availability** MANDATORY · Unity authoring.
- **Sourcing method** D · Supplied and Unity-authored components.
- **Exact English search phrases** “indoor volleyball hall seamless perimeter concourse floor mesh” · “gym rubber perimeter concrete circulation flooring PBR”.
- **Recommended filename and folder** `Arena_Surround_Floor.prefab` in `Court/Court_Floor/`.
- **Format** Unity prefab with static mesh · FBX accepted for authored threshold details.
- **Textures** MAT-01 on sports run-out · MAT-04 or MAT-07 for circulation beyond it.
- **Dimensions** Flush Y = 0 across test and deck/free zone. Extend from the preferred 31 × 19 m deck to the hall walls.
- **Geometry** 2–200 triangles per flat segment · optional authored thresholds outside test route.
- **UV mapping** UV0 at physical repeat scale · padded second UV channel for baked fringe.
- **Animation** None.
- **Collision** Single flat floor proxy or continuous seam-matched boxes shared with CRT-01/EQP-06.
- **Material separation** Separate sports run-out and outer circulation surface slots.
- **Unity import and acceptance** Keep visually distinct surfaces flush. Place expansion joints/threshold detail away from the motion area and keep walls detached.

#### ENV-06 · Acoustic wall panels

- **Priority and availability** RECOMMENDED · Supply or bundled.
- **Sourcing method** D · Supplied and Unity-authored components.
- **Exact English search phrases** “sports hall impact resistant acoustic wall panel FBX” · “perforated acoustic baffle panel gym modular PBR”.
- **Recommended filename and folder** `Arena_Acoustic_Panels.fbx` in `Environment/Arena_Walls/`.
- **Format** FBX.
- **Textures** MAT-05 fabric or painted-perforated variant. Optional shared 1K BC/N/R atlas.
- **Dimensions** 0.6 × 1.2 m or 1.2 × 2.4 m modules, ~30–80 mm deep · mount within wall bays outside play clearance.
- **Geometry** 100–500 triangles per panel. Texture perforation unless silhouette needs modeling.
- **UV mapping** UV0 and second UV channel for baked panels.
- **Animation** None.
- **Collision** None inside the diagnostic/play route.
- **Material separation** One shared finish slot and optional exposed trim.
- **Unity import and acceptance** Base/back anchor and reusable instances. Source integrated wall panels where the shell has a matching system.

#### ENV-07 · Doors, railings, vents and architectural trim

- **Priority and availability** RECOMMENDED · Supply or bundled.
- **Sourcing method** D · Supplied and Unity-authored components.
- **Exact English search phrases** “indoor sports hall double exit door railing air grille modular FBX” · “gym interior vents skirting trim game ready”.
- **Recommended filename and folder** `Arena_Architectural_Details.fbx` in `Environment/Structural_Elements/`.
- **Format** FBX.
- **Textures** Reuse MAT-02, MAT-05 and MAT-07. Optional 1K–2K shared detail atlas.
- **Dimensions** Door ~2.1 × 1.8 m, railing ~1.1 m tall, vents 0.3–1.2 m · fit wall apertures and keep circulation clear.
- **Geometry** ~0.3k–2.5k triangles per prop · bake screws/grille detail where practical.
- **UV mapping** UV0 and second UV channel for scene-baked static items.
- **Animation** None · static closed doors are sufficient.
- **Collision** Optional perimeter boxes for doors/railings if needed in later traversal tests.
- **Material separation** Separate door, rail and grille children · share paint/metal slots.
- **Unity import and acceptance** Set door threshold pivot at floor level. Place signs/vents outside camera silhouette and test region · one shell kit may cover these.

### Volleyball court

#### CRT-01 · Maple sports floor deck

- **Priority and availability** MANDATORY · Unity authoring.
- **Sourcing method** D · Supplied and Unity-authored components.
- **Exact English search phrases** “indoor maple sprung sports floor modular volleyball hall deck FBX” · “seamless hard maple gym flooring PBR meter scale”.
- **Recommended filename and folder** `Court_Floor.prefab` in `Court/Court_Floor/`.
- **Format** Unity prefab with authored planar mesh · FBX accepted for modular decking.
- **Textures** MAT-01 BC/N/R (2K), optional AO. Reuse same wood set across court and sports run-out.
- **Dimensions** 18 × 9 m court within 24 × 15 m minimum or 31 × 19 m preferred contiguous deck · top Y = 0.
- **Geometry** 2–100 triangles for the top per zone · boards and grain represented in the material.
- **UV mapping** UV0 aligned with the board direction and calibrated to tile size · second UV channel for baking.
- **Animation** None.
- **Collision** One flat BoxCollider proxy under the wood surface. Merge with ENV-05 where feasible.
- **Material separation** One shared wood/finish material · painted lines use CRT-02 through CRT-04.
- **Unity import and acceptance** Unit-scale deck centered on court. Require flush top even when a source mesh has bevels. Strip source's baked markings from the usable floor material.

#### CRT-02 · Court boundary paint, four lines

- **Priority and availability** MANDATORY · Unity authoring.
- **Sourcing method** B · Unity geometry or scene setup.
- **Exact English search phrases** “18 x 9 m indoor volleyball court boundary lines 50 mm vector” · “regulation volleyball court line markings dimensions plan”.
- **Recommended filename and folder** `Court_Boundary.prefab` in `Court/Court_Markings/`.
- **Format** Unity prefab/mesh + URP material · PNG/TGA mask if using floor-shader route.
- **Textures** Solid paint or shared linear 2K–4K court mask only if chosen · no independent PBR set.
- **Dimensions** 0.05 m wide, inside outside-edge rectangle X = ±4.5 m and Z = ±9 m, with clean corners.
- **Geometry** Four planar strokes, 8–32 triangles, or one shared floor mask.
- **UV mapping** UV0 for masked route only.
- **Animation** None.
- **Collision** None.
- **Material separation** Shared court paint slot or shader channel for CRT-02 through CRT-04.
- **Unity import and acceptance** Prefer flush material masking or a minimal decal-like mesh offset validated with the lab grid at grazing angles. Use measured geometry to place all edges.

#### CRT-03 · Center-line paint

- **Priority and availability** MANDATORY · Unity authoring.
- **Sourcing method** B · Unity geometry or scene setup.
- **Exact English search phrases** “indoor volleyball court centre center line 50 mm markings” · “volleyball center line technical drawing 9 m”.
- **Recommended filename and folder** `Court_CenterLine.prefab` in `Court/Court_Markings/`.
- **Format** Unity prefab/mesh + URP material · shared PNG/TGA mask if used.
- **Textures** Same CRT-02 paint/material or mask.
- **Dimensions** 9 m along X, centered on Z = 0 · 0.05 m wide.
- **Geometry** One quad, 2 triangles, or shared mask.
- **UV mapping** UV0 only for masked route.
- **Animation** None.
- **Collision** None.
- **Material separation** Share CRT-02 court paint.
- **Unity import and acceptance** Align stroke and net plane by world Z. Keep the dedicated diagnostic contact reference independently visible.

#### CRT-04 · Attack-line paint, two lines

- **Priority and availability** MANDATORY · Unity authoring.
- **Sourcing method** B · Unity geometry or scene setup.
- **Exact English search phrases** “indoor volleyball attack line 3 meter rear edge technical drawing” · “volleyball 50 mm attack line court plan diagram”.
- **Recommended filename and folder** `Court_AttackLines.prefab` in `Court/Court_Markings/`.
- **Format** Unity prefab/mesh + URP material · shared PNG/TGA mask if used.
- **Textures** Same CRT-02 paint/material or mask.
- **Dimensions** Two 9 m strokes along X, 0.05 m wide, rear edges at Z = ±3 m.
- **Geometry** Two quads, 4 triangles, or shared mask.
- **UV mapping** UV0 only for masked route.
- **Animation** None.
- **Collision** None.
- **Material separation** Share CRT-02 court paint.
- **Unity import and acceptance** Measure from the center-line axis to the rear edge of each line. Treat any event-specific extensions as later venue detailing if needed.

### Volleyball equipment

#### EQP-01 · Professional indoor volleyball net

- **Priority and availability** MANDATORY · Supply.
- **Sourcing method** A · Professionally authored model.
- **Exact English search phrases** “professional indoor volleyball net 9.5 meter 100 mm open mesh FBX” · “indoor volleyball regulation net white top tape separate UV 3D model”.
- **Recommended filename and folder** `Volleyball_Net.fbx` in `Equipment/Volleyball_Net/`.
- **Format** FBX.
- **Textures** MAT-03 thread/tape BC/N/R where textured · 1K alpha mask for distance LOD only if chosen.
- **Dimensions** 9.5–10 m span × ~1.0 m deep, ~0.10 m open cells · top centered at Y = 2.43 m or 2.24 m.
- **Geometry** ~8k–22k triangles open strand LOD0 · simplified grid or coverage-preserving alpha clip for distant LOD.
- **UV mapping** UV0 for tone, tape and optional mask · baked channels only if net is dedicated static geometry.
- **Animation** None. Separate adjustable meshes allow both placement presets.
- **Collision** Optional thin ball-only proxy under EQP-06. No per-strand collision.
- **Material separation** Separate open mesh, top/bottom tape and side bands, with no integrated posts required.
- **Unity import and acceptance** Span along local X. Pivot at net centerline/top datum or documented tape reference. Use two-sided rendering where needed · validate strand aliasing, silhouette and shadows with existing PC renderer.

#### EQP-02 · Two padded adjustable indoor net posts

- **Priority and availability** MANDATORY · Supply or bundled.
- **Sourcing method** D · Supplied and Unity-authored components.
- **Exact English search phrases** “indoor volleyball 2.55 m adjustable padded floor socket net posts pair FBX” · “volleyball referee competition telescopic post winch PBR game ready”.
- **Recommended filename and folder** `Volleyball_Posts.fbx` in `Equipment/Volleyball_Posts/`.
- **Format** FBX.
- **Textures** MAT-02 coated tube, MAT-07 pads and handles · 1K–2K shared set if bundled.
- **Dimensions** Two ~2.55 m posts, Ø0.08–0.12 m tubes and ~0.20–0.35 m padded profile. Fit 0.50–1.00 m beyond sidelines.
- **Geometry** 2k–6k triangles per post including pad and hardware.
- **UV mapping** UV0 for pad/decals · second UV channel only for a baked static variant.
- **Animation** None. Model height adjustment as separate pivoted parts.
- **Collision** One simple capsule/box per post if later ball contacts require it.
- **Material separation** Separate metal, pad, exposed lock/fastener and dark plastic.
- **Unity import and acceptance** Floor-base pivot and separate sockets, telescoping tubes and pad. Verify net anchors in both presets. An accurately authored finished profile and hardware can be assembled with parametric tube sections.

#### EQP-03 · Red-and-white net antennas, pair

- **Priority and availability** MANDATORY · Supply or Unity authoring.
- **Sourcing method** D · Supplied and Unity-authored components.
- **Exact English search phrases** “red white fiberglass volleyball antenna 1.8 m 10 mm FBX” · “indoor volleyball net antenna side band clamp 3D model”.
- **Recommended filename and folder** `Volleyball_Antennas.fbx` in `Equipment/Antennas/`.
- **Format** FBX or Unity mesh/prefab.
- **Textures** Procedural or supplied stripe colors · optional 512 px stripe mask. MAT-07 for clamps.
- **Dimensions** Each ~1.80 m × Ø0.010 m with 0.80 m above the net. Fit attachment to the outer edges of the side bands near X = ±4.50 m.
- **Geometry** 100–400 triangles per rod, plus up to ~500 per mount.
- **UV mapping** UV0 only for stripe texture or decals · no dedicated lightmap for moving setup.
- **Animation** None. Parent installation to adjustable net height.
- **Collision** None for baseline. A separate optional rule trigger needs approved live-ball scope.
- **Material separation** One shared striped rod material and optional clamp slot.
- **Unity import and acceptance** Use an attachment pivot and real stripe spacing from the selected kit · if authored in Unity, use a finished round profile and accurate clamp details with distance filtering.

#### EQP-04 · Net tension cables, straps and tension hardware

- **Priority and availability** MANDATORY · Supply or Unity authoring.
- **Sourcing method** D · Supplied and Unity-authored components.
- **Exact English search phrases** “indoor volleyball net tension cable stainless winch strap FBX” · “volleyball net top bottom cable anchor adjuster 3D model”.
- **Recommended filename and folder** `Volleyball_Net_Tension.fbx` in `Equipment/Volleyball_Net/`.
- **Format** FBX or Unity mesh/prefab.
- **Textures** MAT-02 and MAT-03 · small fittings share the post/strap atlas at 512 px–1K.
- **Dimensions** Cable Ø0.003–0.006 m, 20–40 mm straps, adjustable reach from each net end to the selected posts. Fit both height presets.
- **Geometry** 150–800 triangles per cable and fitting group, excluding shared post winch.
- **UV mapping** UV0 for fabric weave or hardware details only.
- **Animation** None · editable endpoints for height changes.
- **Collision** None for baseline.
- **Material separation** Separate metal/cord and woven straps · share the kit finish materials.
- **Unity import and acceptance** Use X-aligned cable section with labeled end anchors. Supply hardware from the same net/post model where possible. Use a measured sweep for cable length and keep textured fittings separate.

#### EQP-05 · Indoor volleyball visual and sphere fit

- **Priority and availability** MANDATORY · Available — reuse · close-up upgrade conditional.
- **Sourcing method** D · Supplied and Unity-authored components.
- **Exact English search phrases** “unbranded indoor match volleyball 210 mm PBR FBX” · “professional indoor panel seam volleyball game ready 3D model”.
- **Recommended filename and folder** `Volleyball_Indoor.fbx` in `Equipment/Volleyball/`.
- **Format** Existing Unity prefab · FBX only for a sourced visual upgrade.
- **Textures** Existing Panels.png (1024 × 512) · upgrade 1K–2K BC/N/R with seam detail and optional AO.
- **Dimensions** Existing Ø0.210 m · a replacement visual should be Ø0.208–0.213 m and concentric with radius ~0.105 m sphere.
- **Geometry** Existing built-in sphere · upgrade ~2k–6k triangles with stable silhouettes.
- **UV mapping** UV0 required for a panel texture · no baked lightmap UV channel.
- **Animation** None. Use transform/Rigidbody motion only when approved.
- **Collision** Reuse matching sphere as a reference · source mesh collider unnecessary.
- **Material separation** One nonmetallic ball material with seams shared across panels.
- **Unity import and acceptance** Start with the current match-ball visual and verify close shots. Center pivot and unit scale on any replacement visual. Keep beach collider callbacks and parameters isolated from baseline lab behavior.

#### EQP-06 · Simplified court and equipment collision proxies

- **Priority and availability** MANDATORY · Unity authoring.
- **Sourcing method** B · Unity geometry or scene setup.
- **Exact English search phrases** “volleyball floor net post simple collision proxy Unity PhysX” · “volleyball ball sphere collider indoor court setup”.
- **Recommended filename and folder** `IndoorArena_Collision.prefab` in `Equipment/Volleyball_Net/`.
- **Format** Unity prefab with primitive colliders · FBX only for a necessary custom static hull.
- **Textures** None.
- **Dimensions** Flat floor proxy top Y = 0 · net proxy typically ~0.02–0.04 m deep using the chosen net dimensions · post proxies match padded outlines · ball radius ~0.105 m.
- **Geometry** Analytic boxes/capsules/sphere · ≤200 triangles per custom static hull if needed.
- **UV mapping** None.
- **Animation** None · target per-height prefab anchors if the net proxy is enabled.
- **Collision** Required floor and ball proxy spec · post/net contacts conditional on later live-ball use.
- **Material separation** No render material. Physics Materials are separate and require future response checks.
- **Unity import and acceptance** Physically separate visuals and collider groups. Keep wall and equipment proxies outside lab movement or disabled for baseline. Apply collision filters only after verifying existing contact behavior.

### Lighting

#### LGT-01 · Ceiling-mounted LED sports luminaires

- **Priority and availability** MANDATORY · Supply or bundled.
- **Sourcing method** A · Professionally authored model.
- **Exact English search phrases** “indoor volleyball arena LED high bay sports luminaire rectangular FBX” · “indoor gymnasium glare controlled sports floodlight game ready”.
- **Recommended filename and folder** `Arena_LED_HighBay.fbx` in `Lighting/Light_Fixtures/`.
- **Format** FBX.
- **Textures** MAT-02 housing · shared 512 px–1K BC/N/R with optional E mask or uniform emissive diffuser.
- **Dimensions** 0.5–1.1 m long × 0.25–0.55 m wide · installed lowest point ≥12.5 m above court in proposed layout.
- **Geometry** 500–2.5k triangles per fixture · 100–500 triangles at far LOD.
- **UV mapping** UV0 · padded second UV channel for baked housing.
- **Animation** None.
- **Collision** None.
- **Material separation** Separate paint/metal housing and emissive diffuser.
- **Unity import and acceptance** Pivot at mounting point and declare beam direction on supplied meshes. Instance repeats. Finish the emissive diffuser separately from actual illumination.

#### LGT-02 · Indoor light rig and lighting settings

- **Priority and availability** MANDATORY · Unity authoring.
- **Sourcing method** B · Unity geometry or scene setup.
- **Exact English search phrases** “Unity URP indoor volleyball baked high bay area light rig” · “sports hall LED 4000K uniform court lighting reference”.
- **Recommended filename and folder** `Arena_Light_Rig.prefab`, `Arena_Lighting.lighting` in `Lighting/Light_Fixtures/`.
- **Format** Unity Light components/prefab and Lighting Settings asset.
- **Textures** None for Lights · optional 512 px–1K linear cookie only for a measured beam shape.
- **Dimensions** Start with 8–16 ceiling emitters in symmetric rows over the measured deck, at fixture height · neutral ~4000–5000 K art target.
- **Geometry** No mesh budget. Start with one controlled realtime shadowed key if needed · bake the repeated light contribution.
- **UV mapping** None.
- **Animation** None.
- **Collision** None.
- **Material separation** Use LGT-01 for visual fixture materials.
- **Unity import and acceptance** A/B light quality with studio reference. Use URP bakeable area lights as appropriate and probe/interpolation checks for the moving player. Do not infer scene light output from material emission alone.

#### LGT-03 · Fixture brackets, suspension and service rails

- **Priority and availability** MANDATORY · Supply or Unity assembly.
- **Sourcing method** D · Supplied and Unity-authored components.
- **Exact English search phrases** “indoor sports hall LED high bay mounting bracket rail FBX” · “roof truss gym luminaire suspension yoke 3D model”.
- **Recommended filename and folder** `Arena_Light_Mounts.fbx` in `Lighting/Light_Fixtures/`.
- **Format** FBX or static Unity prefab with authored inserts.
- **Textures** MAT-02 or shared luminaire atlas · optional 512 px–1K BC/N/R for exposed fittings.
- **Dimensions** 0.2–0.6 m fixture yoke or 1–3 m service rail modules. Size hangers to bridge truss and fixture without lowering the clear height.
- **Geometry** 150–1.2k triangles per set, with repeated mounts shared.
- **UV mapping** UV0 for mapped fittings · second UV channel for baked parts.
- **Animation** None.
- **Collision** None.
- **Material separation** Share painted steel and hardware slots with ENV-04/LGT-01.
- **Unity import and acceptance** Match yoke pivot to fixture suspension and import with named bracket/rail nodes. Use the mount supplied with fixtures if it fits the truss bay.

#### LGT-04 · Baked lightmaps, Light Probe Groups and reflection probes

- **Priority and availability** RECOMMENDED · Unity authoring.
- **Sourcing method** B · Unity geometry or scene setup.
- **Exact English search phrases** “Unity URP indoor sports hall baked reflection probe box projection” · “Unity Light Probe Groups gym dynamic athlete lighting”.
- **Recommended filename and folder** `Arena_Probe_Rig.prefab` in `Lighting/Light_Fixtures/`.
- **Format** Unity probe components, generated lighting assets/cubemaps.
- **Textures** No incoming textures · bake generated lightmaps and begin with 128–256 px reflection cube faces.
- **Dimensions** Cover full deck/diagnostic travel · begin with 3–5 m probe spacing and floor, body and jump height samples. Fit 1–3 box-projected reflection volumes.
- **Geometry** No render meshes. Begin with modest bake texel density and inspect seams before raising it.
- **UV mapping** Padded second UV channel on static receiving meshes · none for probes.
- **Animation** None.
- **Collision** None.
- **Material separation** Works with supplied URP Lit surfaces.
- **Unity import and acceptance** Bake local interior first. Place probe samples away from wall solids and check athlete lighting consistency across the floor. Use baked cubemaps and budget memory on Metal.

#### LGT-05 · Neutral indoor HDR environment for look development

- **Priority and availability** OPTIONAL · Postpone — supply only if needed.
- **Sourcing method** C · Unity materials and textures.
- **Exact English search phrases** “neutral indoor sports hall HDRI equirectangular 2k” · “empty gymnasium high bay indoor reflection HDRI no sunlight”.
- **Recommended filename and folder** `Arena_Indoor_Neutral.exr` in `Lighting/HDRI/`.
- **Format** EXR preferred, HDR accepted.
- **Textures** One scene-linear HDR panorama at 2K × 1K initially · up to 4K × 2K only if detail is justified.
- **Dimensions** 360° × 180° equirectangular. Use plausible neutral interior exposure.
- **Geometry** No mesh.
- **UV mapping** None.
- **Animation** None.
- **Collision** None.
- **Material separation** Optional standalone sky/cubemap material for calibration.
- **Unity import and acceptance** Import as cubemap or convert from equirectangular using Unity’s lat-long path. Verify seams/exposure and keep indoor baked reflections authoritative for final matching.

### Materials

#### MAT-01 · Maple sports wood floor PBR

- **Priority and availability** MANDATORY · Supply or bundled.
- **Sourcing method** C · Unity materials and textures.
- **Exact English search phrases** “seamless hard maple indoor gym sports floor PBR basecolor normal roughness” · “light varnished maple volleyball court flooring texture tileable 2k”.
- **Recommended filename and folder** `Court_Maple_BaseColor.png`, `Court_Maple_Normal.png`, `Court_Maple_Roughness.png` in `Materials/Wood/`.
- **Format** PNG/TGA source maps · URP Lit .mat after import.
- **Textures** BC, N, R mandatory at 2K. Optional AO. Metallic constant 0.
- **Dimensions** Seamless 2–4 m repeat with ~0.057–0.10 m boards · provider states physical repeat.
- **Geometry** No added mesh · one texture set across deck and sports apron.
- **UV mapping** UV0 aligned along the court · calibrate repeat before baking deck lightmaps.
- **Animation** None.
- **Collision** None for surface shading. Court collider remains independent.
- **Material separation** One URP Lit material reused across CRT-01/ENV-05 · separate line paint controls.
- **Unity import and acceptance** Avoid court graphics or prebaked highlights. Convert R to Smoothness and test varnish highlights on all camera angles · use subtle N mapping for realistic finish.

#### MAT-02 · Painted/powder-coated metal PBR

- **Priority and availability** MANDATORY · Unity authoring or bundled.
- **Sourcing method** C · Unity materials and textures.
- **Exact English search phrases** “matte powder coated steel PBR seamless 1k” · “sports hall painted metal truss finish roughness texture”.
- **Recommended filename and folder** `Arena_PaintedSteel.mat`, `Arena_PaintedSteel_BaseColor.png` in `Materials/Metal/`.
- **Format** Unity .mat with optional PNG/TGA maps.
- **Textures** BC/R or solid constants · optional 1K BC/N/R. M only for exposed uncoated metal in a separate region/slot.
- **Dimensions** Typical ~1 m tile · ~0.05–0.25 m hardware trim atlas features.
- **Geometry** No added mesh.
- **UV mapping** UV0 only if mapped · static geometry owns second UV channel.
- **Animation** None.
- **Collision** None.
- **Material separation** Shared coated steel material · dedicated bare fastener variant only where visible.
- **Unity import and acceptance** Use URP Lit with metallic 0 for opaque paint. Reuse existing Steel.mat as a setup reference and prefer one common finish instead of a duplicate material purchase.

#### MAT-03 · Net thread, tape and strap fabrics PBR

- **Priority and availability** MANDATORY · Unity authoring or bundled.
- **Sourcing method** C · Unity materials and textures.
- **Exact English search phrases** “indoor volleyball net black polypropylene mesh white canvas tape PBR” · “volleyball net woven tape roughness normal texture”.
- **Recommended filename and folder** `Volleyball_Net_Fabric.mat`, `Volleyball_Net_Tape.mat` in `Materials/Fabric/`.
- **Format** Unity .mat and optional PNG/TGA maps.
- **Textures** Solid thread and BC/N/R 512 px–1K tape weave where needed · optional 1K coverage mask in net LOD. No metal.
- **Dimensions** Calibrate weave repeat to ~0.05–0.20 m tape swatch · use the EQP-01 open cells for visual openings.
- **Geometry** No added mesh · material is shared with EQP-01/EQP-04.
- **UV mapping** UV0 where textured and stable per strand/tape.
- **Animation** None.
- **Collision** None.
- **Material separation** Separate dark net cord and white tape · use one shared strap variant where suitable.
- **Unity import and acceptance** Prefer opaque/two-sided material for true mesh openings, alpha clip with coverage-preserving mips for distant cards. Check shadows and mip shimmer across all lab views.

#### MAT-04 · Sealed concrete PBR for apron and architecture

- **Priority and availability** RECOMMENDED · Supply or bundled · constants can cover initial distant areas.
- **Sourcing method** C · Unity materials and textures.
- **Exact English search phrases** “sealed indoor concrete floor PBR no cracks seamless 2k” · “sports hall smooth concrete wall and circulation apron texture”.
- **Recommended filename and folder** `Arena_Concrete_BaseColor.png`, `Arena_Concrete_Normal.png`, `Arena_Concrete_Roughness.png` in `Materials/Concrete/`.
- **Format** PNG/TGA source maps · URP Lit .mat after import.
- **Textures** 1K–2K BC/N/R, optional AO in recesses, M = 0.
- **Dimensions** 2–4 m repeat with subtle variation and physically small pores.
- **Geometry** No added mesh.
- **UV mapping** UV0 at consistent meters per repeat on wall and apron geometry.
- **Animation** None.
- **Collision** None for visual finish · use distinct collider proxy.
- **Material separation** One shared map set, with roughness variants only where visibly needed.
- **Unity import and acceptance** Avoid heavy normal relief at level floor joins. Standard URP Lit. Prefer a matching set already delivered with the hall.

#### MAT-05 · Interior wall finish and lower protective band

- **Priority and availability** MANDATORY · Supply or bundled.
- **Sourcing method** C · Unity materials and textures.
- **Exact English search phrases** “indoor sports hall matte painted blockwork seamless PBR 2k” · “gym impact resistant acoustic wall liner texture PBR”.
- **Recommended filename and folder** `Arena_Wall_BaseColor.png`, `Arena_Wall_Normal.png`, `Arena_Wall_Roughness.png` in `Materials/Wall_Materials/`.
- **Format** PNG/TGA · Unity URP Lit variants.
- **Textures** BC/N/R at 1K–2K for textured wall surfaces. Optional shared 1K acoustic/padding atlas. No metal.
- **Dimensions** 2–3 m repeat for masonry/paint. Match finish transition to the wall bay and lower 2–3 m protection zone.
- **Geometry** No added mesh.
- **UV mapping** UV0 at physical scale on wall bays, consistent across corners.
- **Animation** None.
- **Collision** None.
- **Material separation** Separate matte wall/liner or accent colors · use MAT-07 for rubber-faced padding.
- **Unity import and acceptance** Use subdued wall glare and enough player silhouette contrast. Accept hall-bundled wall texture sets where maps are reusable.

#### MAT-06 · Ceiling liner and soffit PBR

- **Priority and availability** MANDATORY · Supply or bundled.
- **Sourcing method** C · Unity materials and textures.
- **Exact English search phrases** “white acoustic perforated steel ceiling liner PBR 2k sports hall” · “matte standing seam gym roof underside normal roughness texture”.
- **Recommended filename and folder** `Arena_Ceiling_BaseColor.png`, `Arena_Ceiling_Normal.png`, `Arena_Ceiling_Roughness.png` in `Materials/Wall_Materials/`.
- **Format** PNG/TGA · Unity URP Lit material.
- **Textures** BC/N/R 1K–2K, optional AO. Metallic only in a distinct exposed metal slot.
- **Dimensions** Use a 1–2 m repeat aligned to panel/roof runs. Scale perforation to real material rather than tile size.
- **Geometry** No added mesh · use textured seams outside silhouettes.
- **UV mapping** UV0 consistent along bays, with static model owning padded lightmap channel.
- **Animation** None.
- **Collision** None.
- **Material separation** Separate matte liner and visible trim · share MAT-02 for matching steel.
- **Unity import and acceptance** Prefer opaque material with normal-mapped perforations. Keep a matte ceiling reading with restrained contrast near fixtures and reflections.

#### MAT-07 · Rubber padding and molded equipment plastic PBR

- **Priority and availability** MANDATORY · Unity authoring or bundled.
- **Sourcing method** C · Unity materials and textures.
- **Exact English search phrases** “gym volleyball post safety padding black rubber PBR” · “matte molded plastic equipment grip tactile 1k PBR”.
- **Recommended filename and folder** `Arena_Rubber.mat`, `Arena_EquipmentPlastic.mat` in `Materials/Fabric/`.
- **Format** Unity .mat plus optional PNG/TGA maps.
- **Textures** Solid BC/R or optional 512 px–1K BC/N/R. AO optional in molded recesses. M = 0.
- **Dimensions** ~0.25–1.0 m repeat for fine grain · match real seams and pad thickness.
- **Geometry** No added mesh.
- **UV mapping** UV0 only for grain/logo/cut lines · props own second UV channel if baked.
- **Animation** None.
- **Collision** None for visual material · colliders use separate physics settings.
- **Material separation** Separate rubber/foam-coated pad and molded plastic finish, shared across equipment.
- **Unity import and acceptance** Keep mipmapped texture detail subtle. Reuse an asset kit’s finish maps when provided. Place source swatches with equipment or shared material intake and reference a single copy.

### Optional equipment

#### OPT-01 · Indoor referee stand

- **Priority and availability** OPTIONAL · Postpone — beach reference available.
- **Sourcing method** A · Professionally authored model.
- **Exact English search phrases** “indoor volleyball referee stand adjustable padded platform 3D FBX” · “competition volleyball umpire chair ladder game ready”.
- **Recommended filename and folder** `Volleyball_Referee_Stand.fbx` in `Optional/Referee_Stand/`.
- **Format** FBX.
- **Textures** MAT-02/MAT-07 plus optional 1K BC/N/R atlas.
- **Dimensions** Footprint roughly 0.8 × 1.2 m, platform ~1.4–1.6 m above floor · preserve camera and movement clearance.
- **Geometry** 2k–6k triangles.
- **UV mapping** UV0 and padded second UV channel when baked.
- **Animation** None.
- **Collision** Optional simple perimeter collider · omit from active diagnostic route.
- **Material separation** Separate frame, treads, deck and pad.
- **Unity import and acceptance** Floor-base pivot. Mesh only for initial visual use if later requested. Use the existing beach stand as reference, or accept stand bundled in an approved kit.

#### OPT-02 · Electronic indoor scoreboard

- **Priority and availability** OPTIONAL · Postpone — beach reference available.
- **Sourcing method** D · Supplied and Unity-authored components.
- **Exact English search phrases** “indoor volleyball electronic LED wall scoreboard 3D model FBX” · “unbranded gym team score clock scoreboard game asset”.
- **Recommended filename and folder** `Arena_Electronic_Scoreboard.fbx` in `Optional/Scoreboard/`.
- **Format** FBX plus Unity material/TMP display if requested later.
- **Textures** 512 px–1K shared BC/N/R and optional E strip/display texture.
- **Dimensions** ~2.5–4.0 m wide × 1.0–2.0 m high, wall-backed clear of play and camera frusta.
- **Geometry** 1k–4k triangles.
- **UV mapping** UV0 and second UV channel on housing · display geometry uses its own UV0.
- **Animation** None · static display initially.
- **Collision** None for wall-mounted display.
- **Material separation** Separate case, glass/diffuser and display/emissive slots.
- **Unity import and acceptance** Rear mounting pivot. Display can use existing TMP patterns for legible text. Any score wiring requires its own authorized scope.

#### OPT-03 · Volleyball ball cart or storage trolley

- **Priority and availability** OPTIONAL · Postpone.
- **Sourcing method** A · Professionally authored model.
- **Exact English search phrases** “indoor volleyball foldable ball cart mesh basket caster wheels FBX” · “unbranded gym equipment ball storage trolley 3D model”.
- **Recommended filename and folder** `Volleyball_Ball_Cart.fbx` in `Optional/Additional_Equipment/`.
- **Format** FBX.
- **Textures** MAT-02 MAT-03 MAT-07, 512 px–1K atlas if bundled.
- **Dimensions** ~0.7–0.9 m wide × 0.6–0.8 m deep × 0.8–1.0 m tall.
- **Geometry** ~1.5k–4k triangles.
- **UV mapping** UV0 · padded second UV channel for baked static version.
- **Animation** None · no wheel rig needed.
- **Collision** Optional simple box in storage area only.
- **Material separation** Separate frame, basket fabric and casters.
- **Unity import and acceptance** Floor-centered pivot. Reuse EQP-05 visual for ball instances · keep trolley out of the free zone and diagnostic view.

#### OPT-04 · Benches and secondary court accessories

- **Priority and availability** OPTIONAL · Postpone.
- **Sourcing method** A · Professionally authored model.
- **Exact English search phrases** “volleyball indoor player bench scorer table sports hall 3D model FBX” · “gym sideline team bench unbranded game ready”.
- **Recommended filename and folder** `Arena_Court_Accessories.fbx` in `Optional/Additional_Equipment/`.
- **Format** FBX.
- **Textures** Share MAT-02 and MAT-07 or 1K BC/N/R atlas from approved source.
- **Dimensions** Benches ~1.8–2.4 m long, 0.45 m seat height · tables ~1.2–1.8 m wide, 0.75 m high.
- **Geometry** ~0.5k–2.5k triangles each.
- **UV mapping** UV0 and padded second UV channel when baked.
- **Animation** None.
- **Collision** Optional simple perimeter boxes outside test routes.
- **Material separation** Shared paint, plastic and tabletop materials.
- **Unity import and acceptance** Keep props separate from shell meshes. Stage at perimeter beyond movement and camera clearance. Use unbranded props for simple licensing.

### Delivery documentation

#### ADM-01 · Asset license register and source entitlement

- **Priority and availability** MANDATORY · Prepare with delivery.
- **Sourcing method** Documentation · undefined.
- **Exact English search phrases** “digital asset license commercial game use modification seat count source redistribution” · “3D model texture attribution proof of license”.
- **Recommended filename and folder** `Asset_Licenses.txt` in `Licenses/`.
- **Format** UTF-8 TXT with supporting license documents kept with the source archives.
- **Textures** Not applicable.
- **Dimensions** One record per source package and separately licensed component · map all covered asset IDs.
- **Geometry** Not applicable.
- **UV mapping** Not applicable.
- **Animation** Not applicable.
- **Collision** Not applicable.
- **Material separation** Not applicable.
- **Unity import and acceptance** Maintain outside runtime Assets. Include receipt or entitled-user proof where applicable, and required notices. Mark original Unity-authored items with their project provenance if entered.

Map filenames may use the asset’s stem with `_BaseColor`, `_Normal`, `_Roughness`, `_Metallic`, `_AO`, `_Emissive` or `_Mask` suffixes. Preserve the original texture naming in the source archive and identify any repacked maps in the intake record.
