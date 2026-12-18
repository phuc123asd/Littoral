# Studio production register

On 18 December 2026 the authenticated Tripo CLI 0.7.2 reported zero API credits. The signed-in [Studio workspace](https://studio.tripo3d.ai/workspace/generate) held 3,020 separate web credits. The workspace offered HD Model, Smart Mesh, text and image input, segmentation, retopology, UV and PBR tools. Six private H3.5 Geometry & Texture generations at 60 each left 2,660. Net spend **360 Studio credits**. Each job used a text description because the supplied images show entire venues. Isolating an individual unit avoided reconstructing scenery behind it. No photographs or project files were uploaded for these jobs.

All six were reviewed in the Studio viewer, exported as GLB at the offered 2K setting, then reduced with meshoptimizer and exported to FBX in Blender. The imported triangles below are from the Unity Mesh, after importer cleanup. Source bounds are measured from GLB positions, in X, Y-up, Z order. Studio's default metre setting for normalized assets does not establish real-world dimensions. Each prefab applies the target size locally.

| Studio job | Source m | Original → Unity triangles | Fitted m | Imported FBX under Assets/Arena/Generated | Use |
|---|---|---|---|---|---|
| [VIP chair](https://studio.tripo3d.ai/workspace/generate/125bb4a0-ab84-4849-9e86-346edffe3cbe) | .543 × 1 × .555 | 4,998,794 → 3,270 | .59 × 1.04 × .59 | Seating/StudioVIP.fbx | East and west club seats, with distance proxy |
| [LED floodlight](https://studio.tripo3d.ai/workspace/generate/b069fb9b-9574-4647-a962-8bd43c9f43e2) | 1 × .875 × .669 | 4,999,020 → 3,044 | .92 × .62 × .45 | Lighting/StudioLamp.fbx | Five-unit suspended banks with optical faces |
| [Ball cart](https://studio.tripo3d.ai/workspace/generate/39530e58-9cf5-4de3-b737-e96c90c0c37a) | .662 × 1 × .661 | 4,837,056 → 17,224 | .72 × 1.13 × .72 | VolleyballEquipment/StudioCart.fbx | Two team stations |
| [Steel truss](https://studio.tripo3d.ai/workspace/generate/64fcc582-f482-48af-b5cf-3e06fb15e8a7) | 1 × .345 × .084 | 4,999,832 → 2,370 | 5.98 × 1.36 × .33 | Roof/StudioTruss.fbx | Secondary lighting support |
| [Portal](https://studio.tripo3d.ai/workspace/generate/794df8ea-d494-4e3f-a074-1f9f79dbe310) | 1 × .603 × .451 | 4,982,524 → 4,994 | 2.73 × 2.34 × .49 | Architecture/StudioGate.fbx | Double doors inside entry bays |
| [Scoreboard](https://studio.tripo3d.ai/workspace/generate/9b429090-bb0e-4bb5-89ef-3759e99d0aca) | 1 × .937 × .664 | 4,937,216 → 12,288 | 7.65 × 4.47 × 7.65 | LED/StudioBoard.fbx | Reproportioned central core with four separately fitted display faces |

Original GLBs and reduced intermediate arrays are in ArtSource/Arena. The processing scripts in Tools/Arena extract albedo, convert glTF roughness and metallic into Unity mask channels, retain tangent-space normal maps, and limit working textures to 1024 px. The source images and dense originals remain in the GLBs. Dimensions and UVs of the long truss and squat scoreboard needed local adjustments. No paid regeneration was used. Precise bearing geometry, curved rakes, rails, catwalks, coverings, court lines, team seating, ad cases and programmable displays are authored or adapted modules. Only the six rows above are new Tripo jobs.

## Submitted prompts

**VIP** — One premium VIP stadium chair, individual, deep royal blue upholstered contoured high backrest and matching seat cushion, subtle horizontal stitching, charcoal armrests, short black steel telescopic pedestal with rectangular floor mounting plate. Realistic professional indoor sports arena furniture, clean symmetrical industrial design, front three-quarter view, isolated, no people, no floor, no text or logo.

**Lamp** — One modern stadium LED floodlight fixture, rectangular wide black ribbed heat sink housing, silver visor rim, flat front filled with a regular grid of white circular optical reflectors, dark U shaped steel mounting yoke with pivot bolts. Realistic arena lighting equipment, isolated, no mast, no ground, no lettering.

**Cart** — One volleyball storage cart, royal blue rectangular canvas bin on a silver folding X-frame with four black caster wheels, filled with yellow blue and white volleyballs visible above the rim. Clean professional courtside equipment, realistic proportions, isolated, no people or text.

**Truss** — Single straight modular steel roof truss, 6 meters long and 1 meter high, parallel rectangular graphite steel top and bottom chords, repeating open triangular Warren diagonal webs, heavy bolted silver end plates. One horizontal industrial structural component, crisp straight cut ends, no roof, no pillars, no ground.

**Gate** — One modern indoor arena spectator entrance portal module, dark charcoal rectangular architectural surround, inset closed twin navy metal doors, brushed steel push bars, thin ice blue horizontal light strip over the frame, black slatted acoustic cladding on each side, straight vertical jambs, isolated front view, no floor, no signage.

**Board** — Single four-sided center hung electronic sports scoreboard housing, compact square jumbotron with four flat blank black LED panels facing outwards, broad graphite top rim with slim cyan accent strip, chamfered corners, slightly tapered bottom with vented grille and steel rigging eyes. Symmetric, photorealistic industrial product isolated, no numbers, no text, no graphics, no background.

## How the remaining modules were made

Each category uses one Studio source. The remaining assemblies use measured geometry and existing assets to keep the deck, curved tiers, lighting grid and roof connections aligned. The entries below identify which parts share geometry. Some are sections of a combined mesh rather than individually placeable files.

| Category | Source and authoring | Unity assembly |
| --- | --- | --- |
| Roof | The original Blender membrane, rings and radials form the ceiling. Parametric chords, web diagonals, joint plates and bolts follow the dome. Straight bridge bays span the two guarded access decks and ducts. | Dome, Rings and Radial FBXs, radial truss and six metre Warren bridge prefabs, service mesh in [Rigging.cs](../Assets/Arena/Scripts/Editor/Rigging.cs) |
| Seating | One contoured seat profile, row builder, tread mesh, stair nosings and railings. A separate coarse profile reduces distant triangle counts. The club row has spaces reserved for Studio chairs. | Folded shell and Grandstand 01–12 prefabs in [Bowl.cs](../Assets/Arena/Scripts/Editor/Bowl.cs) |
| Architecture | Five original architectural FBXs, new acoustic slats and mullions, steel guards, entrance recesses and split-level concourse. | Upper acoustic bays, sector meshes and portal placements in [Modules.cs](../Assets/Arena/Scripts/Editor/Modules.cs) and Bowl.cs |
| LED | The Studio core sits within a fitted suspension and bezel assembly. Independent faces, score digits, tier fascia, replaceable panels and two-sided cases carry the event graphics. | Crown and sideline case prefabs, sector fascia and pitchside graphics in [Competition.cs](../Assets/Arena/Scripts/Editor/Competition.cs) |
| Lighting | Studio truss and lamp instances share optical cells, hanging brackets and rails. Catwalk inspection lights and conduit are batched into the service deck. The court and gallery have separate spot lights. | Five-cell bank prefab and service mesh in Rigging.cs |
| Competition equipment | The competition floor adapts Littoral's posts, weave, referee chair and ladder. New guard, seven-seat bench and team cart stations use the same material library as the bowl. | Indoor court and Team bench prefabs with Studio Cart instances in Competition.cs |

[Unity modules](../Assets/Arena/Prefabs) · [Generated assets](../Assets/Arena/Generated) · [Original Studio exports](../ArtSource/Arena)
