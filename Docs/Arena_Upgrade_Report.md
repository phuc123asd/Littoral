# Littoral International Arena

Open [Championship.unity](../Assets/Arena/Championship.unity) in Unity 6000.6.11f1, or choose **Littoral → Arena → Open Championship**. Press Play and select **Play Match** or **Watch AI**. The existing controls screen is available in the menu. The project still boots the animation lab by default. The existing beach build commands continue to target Littoral.

## Before and after

| Supplied Blender preview before construction | Unity Play Mode after construction |
| --- | --- |
| ![Original dome and partial terraces](ArenaViews/Before-Source.png) | ![Indoor exhibition from the corner](ArenaViews/02-Corner.png) |

The original indoor model was a Blender source, separate from both serialized Unity scenes. The two pictures show different camera positions and renderers. The after images are captures of live Unity geometry, with the match HUD omitted for inspection.

[Endline](ArenaViews/06-Endline.png) · [Court level](ArenaViews/01-Court.png) · [Elevated corner](ArenaViews/02-Corner.png) · [Overview](ArenaViews/03-Overview.png) · [Roof](ArenaViews/04-Roof.png) · [Seats](ArenaViews/05-Seating.png) · [Bench](ArenaViews/07-Technical.png) · [Game camera](ArenaViews/08-Gameplay.png)

## Scope

The scene combines the supplied stadium envelope with the existing Littoral 2 v 2 exhibition. Its four athletes, rig bindings, ball, menu and broadcast camera remain part of the match. The arena follows indoor dimensions while player count, tactics, service rotation and end changes retain Littoral's exhibition rules. It does not implement a six-player national-team ruleset.

| Assembly | Installed work |
| --- | --- |
| Original dome | Eight grouped FBXs preserve the source shell, radial ribs, rings, acoustic walls, piers, door glazing, portal frames and plinths. Center offset removed in Blender. Horizontal scale 120 and vertical scale 158 adapt the normalized architecture to a 105.36 m roof span, 20 m spring line and 40.84 m crown. Athletes retain unit root scale. |
| Bowl | 24 sectors from 12 opposed modular pairs, 14 lower and 21 upper occupied rows on 36 tread levels with one level reserved for circulation. 11,162 standard spectator positions plus 8 club seats. The two seven-place team benches are separate. Pitch 0.79 m, nominal width per seat 0.505 m, 2.5 m additional concourse depth and 16 recessed door modules. |
| Structure | 24 reinforced radial frames, two compression rings, bolted bridge units, secondary chords, ductwork and guarded maintenance decks. Tripo truss units support the two suspended lighting lines. |
| Lighting | Fourteen banks of five modeled fixtures, six court spots, twelve gallery spots and one directional key. Soft shadows on the key and two center spots. The remaining fixtures share light coverage to control shadow cost. No forced change to the PC or mobile render assets. |
| Court | 18 × 9 m competition area, 50 mm white lines, center, attack and service markings. Deck collider top at Y=0. The hidden collider is still named Sand because the existing volleyball identifies ground hits by name. Padding, antenna positions, net weave and stand are adapted from the original court prefab. |
| Broadcast | A fitted, four-sided suspended score array reads actual points and team selection. Separate UV-controlled digits use a shared atlas. The tier fascia and two-sided sponsor panels use replaceable graphics. These surfaces carry original event graphics. There is no live video feed. |
| Materials | 45 Unity materials including screen and graphic variants. Existing tint, tangent normal and packed metallic, occlusion and smoothness maps provide surface response. Roughness is represented by inverse smoothness. The sport finish adds a view-dependent approximation of fixture reflections and soft contact shading. There is no ray tracing or baked global illumination. |
| Reuse | 26 prefabs and 71 generated mesh assets, plus six Tripo and eight source-shell FBXs. Standard seats are batched by sector with a distant profile. VIP chairs use a separate LOD group. Cosmetic geometry has no gameplay collisions. Spectator paths, service decks and enclosed doors are scenery and are not a navigable crowd simulation. |

## Operation and maintenance

- On **05 • Competition floor**, set **Competition Net → Division** to Men or Women before starting a match. The default is Men. The net, its collider, antenna assembly and the match's crossing threshold follow this selection.
- **Littoral → Arena → Rebuild Championship from beach scene** regenerates the sibling scene and generated assets. Save a copy of any hand edits first. Normal play needs no rebuild, Python, network, or Tripo session.
- The Editor sources in [Scripts/Editor](../Assets/Arena/Scripts/Editor) hold the module dimensions, seating distribution, material definitions and assembly logic. [Tools/Arena](../Tools/Arena) contains the Blender extraction, optimization, graphics and sightline utilities. Source GLBs remain outside the Unity asset database.
- [Backup](../Backups/Arena-20261218) contains the original project source archive, original Blender file and SHA-256 manifest. Restore into a separate directory to compare versions. The original Unity scenes, prefab files, animations and Blender source remain in place.

## Visual review against the supplied references

The supplied references use a brighter rectangular truss hall with tight seating banks. The preserved dome has a taller, darker radial crown. The result retains that silhouette and introduces the continuous blue bowl, white aisle details, suspended electronics, steel framing, cool deck and warm playing area. The final look is a real-time game environment. At close range the molded seats and reduced cart remain visibly simplified.

The first capture showed a pale yellow field, hidden fascia, and a clipped scoreboard. Adjustments reduced wash intensity, recalibrated the floor finishes, reserved a circulation level, raised the fascia, framed the camera wider and added a satin clearcoat. A repeat build also exposed stale mesh data during in-session rendering. The builder now updates native mesh buffers in place. The final review covered all eight views, including the game camera during a set with a score of 1–2.

[Original survey](Arena_Architecture_Audit.md) · [Tripo register](Tripo_Asset_Generation.md) · [Verification](Arena_Performance_Gameplay.md)
