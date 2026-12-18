# Universal short-sleeve volleyball jersey

Open [UniversalJersey.fbx](UniversalJersey.fbx) in Blender with its sibling Textures folder in place. This is the only garment mesh in the package. It is unweighted and contains no character, armature, animation or additional clothing.

[Front](Inspection/Front.png) · [Back](Inspection/Back.png) · [Collar and seams](Inspection/Detail.png) · [Print placement](Artwork/PrintGuide.svg)

## Source and fit

One private [Tripo Studio H3.5 generation](https://studio.tripo3d.ai/workspace/generate/a8192661-0740-4989-8aa4-97e5cec4a4f2) used 60 credits. The original GLB in Downloads has 4,998,748 triangles and angled sleeves. Its sampled surface relief was transferred to a fitted quad layout with straightened sleeves and a new UV atlas. Artwork/TripoSource preserves the original 2K maps for the original Studio UVs. They do not match the new atlas.

The final FBX uses the rest coordinates of Assets/Littoral/Characters/Athlete.fbx. Import both at the same scale in Blender and keep their origins aligned. Unity applies 1.89 to the existing athlete source. Do not apply that factor twice. At that scale the fitted shirt spans about 76.7 cm cuff to cuff and 74.6 cm vertically.

The athlete has 52 skin groups within a 65-bone hierarchy. For later rigging, transfer deform weights from the existing athlete using nearest face interpolation, bind the separate garment to that same armature and normalize the weights. Hand-paint the clavicle, upper arm and underarm transitions. Check the neck, waistband and cuffs during passes, serves, overhand reaches and spikes. The thin cloth surface needs two-sided shading for visible interiors. Animated clearance remains untested until binding. No Unity integration has been performed.

## Team artwork

The one material slot accepts different team materials. Use Team.png as sRGB base color. KnitNormal.png is a tangent-space normal and Roughness.png is linear roughness. Invert roughness for a smoothness input. Use zero metallic.

The 4096 × 4096 atlas has a front at upper left, back at upper right, separate sleeves below and a collar strip along the bottom. Use [UV-Wire.png](Artwork/UV-Wire.png) for exact edges. The editable PrintGuide.svg references Team.png and marks nine print areas. Add graphics in the team-artwork group and hide guides-hide-before-export before exporting a replacement color texture. Check final lettering on the model because cloth curvature affects proportions.

ColorZones.png stores base, trim and accent weights in red, green and blue respectively. Combine three chosen colors with those weights, multiply by FabricShading.png and overlay team graphics. Keep the knit normal and roughness for each team.

## Checks on the reimported FBX

- One connected mesh with 9,650 vertices and 9,528 quads. Four open boundaries at the neck, sleeves and waist. No self-intersections between nonadjacent faces and no intersection with the original athlete surface in the rest pose.
- Five UV islands with 78.2% coverage, zero flipped faces and no measurable overlap. All three material images resolved in Blender. The inspection renders use the exported FBX.
- Isolated Unity checks ran without the jersey. The indoor exhibition completed 12–10, the beach match passed four difficulty levels and virtual controls passed. The existing motion checks still flag pass recovery, both spike floor clearances and AI ball overlap. These match the [previous baseline](../../Docs/Arena_Performance_Gameplay.md).
