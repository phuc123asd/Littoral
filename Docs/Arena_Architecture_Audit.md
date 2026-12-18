# Indoor arena | architectural survey before construction
18 December 2026 · Unity 6000.6.11f1 · Blender 5.3

## Source and scale
The actual stadium is in the supplied Untitled4 - Volleyball PBR.blend, collection Collection, empty ROOT with 1,626 children. Its camera and lone light are peers. Unity has no indoor stadium root. SampleScene is the enabled animation laboratory with a 24 × 24 m floor, grid, key/fill/rim lights and observation camera. Littoral is the playable beach match with Coast, East and West stands, Sun, court, electronic score and broadcast rig. Preserve both scenes, use the match as the gameplay base for a sibling indoor scene and import the actual dome into it. No Git repository, Unity MCP, pipeline package, first-party test assemblies or active Editor found. PC quality selects URP 17.6 Forward+, Input System 1.20.1. Project evidence in Docs/AI/UnityProjectContext.md remains applicable.

Blender world-space vertex extrema, unit scale 1. Source is normalized with horizontal center near (0,0.05176). These measurements are in saved units, not evidence of an intended metre conversion.

| Assembly | Survey | Assessment |
|---|---|---|
| Dome | 0.878 diameter, spring 0.12654, crown 0.25848 | Keep 48 membrane pieces, 48 radial members, 120 rings and trims. Thin webs need structural depth, bracing, services and catwalks. |
| Enclosure | 24 acoustic bays and 24 plinth sections, 48 columns, 24 glazed door groups with frames | Retain faceted envelope and reinforce openings, add concourse access and light. |
| Bowl | 0.655 × 0.701, top 0.04286. 32 seating meshes, 132,480 triangles, approximately 6,624 folded shells at 20 triangles each | Narrow shells around 0.002 units wide. Existing disconnected terraces, local upper banks, grey walks, 32 rail meshes and low capped barrier leave broad gaps. Rebuild rakes, continuous tiers, portals and aisles at human scale. |
| Deck | 48 plates over 0.25821 × 0.34429, top 0.000855, surrounding rubber track and drain | Preserve palette, replace the painted play area with measured surfaces and freestanding equipment. No functioning indoor net, competition scoreboard, team stations or roof lighting array. Exterior mast does not light the field. |
| Finishes | 26 Blender materials, five packed 4K relief images. Unity has 14 separate arena materials plus five sets of tint, metallic, normal and roughness maps | Reuse textures, pack smoothness and AO, add LED artwork and differentiated polymer, steel and concrete finishes. |

## Competition coordinates
Use X along net, +Y vertical, Z along sidelines. The beach prefab has a 16 × 8 m boundary, 8.5 m net, 2.43 m tape, posts at ±4.95 m and a useful referee stand. Ball has diameter 0.21 m, mass 0.27 kg, and a floor callback keyed to Sand. Athlete root scale is one, serialized skinned bounds extent Y 1.006 m, 65 bones, existing controller and 19 canonical clips. No player rescale. Match currently serves at 8.7 m and scores against ±4/8, so adjust only the indoor instance. Preserve the lab and beach settings, physics material and existing movement, camera and animation code paths.

Use [FIVB rules 2025–2028, rules 1 and 2](https://www.fivb.com/wp-content/uploads/2025/01/FIVB-Volleyball_Rules2025_2028-EN.pdf#page=14) as dimensional reference. Mark an 18 × 9 m rectangle within at least 31 × 19 m free playing footprint, clear through 12.5 m. Use 2.43 or 2.24 m net presets. The normalized plate aspect ratio alone cannot define an accurate court. Fit the envelope around the required footprint and spectator rakes independently of player scale.

## Sequence
1. Archive source and project. Capture existing Blender arrangement. Retain shell and radial geometry in local coordinates.
2. Source modular seat, plant, architectural and courtside assets. Use parametric repetitive geometry for constant pitch, sightlines and efficient batches. Add split rakes, protected walks, continuous fascia and entry tunnels.
3. Reinforce existing roof, suspend a four-sided screen, support floodlights, ducting and access decks. Maintain clear height.
4. Assemble a separate match variant, reuse athlete, ball, camera, referee and net assets. Fit deck, competition hardware, boards and live scoring. Tune real light falloff and material response.
5. Render five angles, check imports and clearances, simulate rallies and compare original file hashes. This is a game environment, not an engineering or venue safety certification.
