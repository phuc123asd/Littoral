# Littoral indoor arena asset delivery checklist

Phase 1 · 17 December 2026

Use the [asset requirements](IndoorArena_Asset_Requirements.md) for technical acceptance and the [CSV manifest](IndoorArena_Asset_Manifest.csv) for filtering. Check **Not found** after an unsuccessful sourcing search. The other boxes are milestones. A vendor package can cover several IDs. Record the same source and license for all components it supplies. **Ready for Unity import** means the scale, formats, maps, license and row-specific checks pass. **Supplied to the project** means the files have been delivered for review. The proposed staging folder can remain outside `Assets/` until approval.

For Unity-authored items, use **Ready for Unity import** and **Supplied to the project** once the authored files exist. The download steps apply to sourced files. For the available ball, confirm suitability and check the visual if it is reused. The optional assets can remain unchecked during the initial delivery.

## Arena environment

### ENV-01 · Modular indoor sports hall shell

**MANDATORY** · Supply · `Arena_Main.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### ENV-02 · Interior wall bays and end walls

**MANDATORY** · Supply or bundled · `Arena_Walls.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### ENV-03 · Ceiling and roof underside modules

**MANDATORY** · Supply or bundled · `Arena_Ceiling.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### ENV-04 · Roof beams, trusses and structural columns

**MANDATORY** · Supply or bundled · `Arena_Structure.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### ENV-05 · Surrounding floor and circulation apron

**MANDATORY** · Unity authoring · `Arena_Surround_Floor.prefab`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### ENV-06 · Acoustic wall panels

**RECOMMENDED** · Supply or bundled · `Arena_Acoustic_Panels.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### ENV-07 · Doors, railings, vents and architectural trim

**RECOMMENDED** · Supply or bundled · `Arena_Architectural_Details.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

## Volleyball court

### CRT-01 · Maple sports floor deck

**MANDATORY** · Unity authoring · `Court_Floor.prefab`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### CRT-02 · Court boundary paint, four lines

**MANDATORY** · Unity authoring · `Court_Boundary.prefab`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### CRT-03 · Center-line paint

**MANDATORY** · Unity authoring · `Court_CenterLine.prefab`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### CRT-04 · Attack-line paint, two lines

**MANDATORY** · Unity authoring · `Court_AttackLines.prefab`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

## Volleyball equipment

### EQP-01 · Professional indoor volleyball net

**MANDATORY** · Supply · `Volleyball_Net.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### EQP-02 · Two padded adjustable indoor net posts

**MANDATORY** · Supply or bundled · `Volleyball_Posts.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### EQP-03 · Red-and-white net antennas, pair

**MANDATORY** · Supply or Unity authoring · `Volleyball_Antennas.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### EQP-04 · Net tension cables, straps and tension hardware

**MANDATORY** · Supply or Unity authoring · `Volleyball_Net_Tension.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### EQP-05 · Indoor volleyball visual and sphere fit

**MANDATORY** · Available — reuse · close-up upgrade conditional · `Volleyball_Indoor.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### EQP-06 · Simplified court and equipment collision proxies

**MANDATORY** · Unity authoring · `IndoorArena_Collision.prefab`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

## Lighting

### LGT-01 · Ceiling-mounted LED sports luminaires

**MANDATORY** · Supply or bundled · `Arena_LED_HighBay.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### LGT-02 · Indoor light rig and lighting settings

**MANDATORY** · Unity authoring · `Arena_Light_Rig.prefab`, `Arena_Lighting.lighting`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### LGT-03 · Fixture brackets, suspension and service rails

**MANDATORY** · Supply or Unity assembly · `Arena_Light_Mounts.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### LGT-04 · Baked lightmaps, Light Probe Groups and reflection probes

**RECOMMENDED** · Unity authoring · `Arena_Probe_Rig.prefab`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### LGT-05 · Neutral indoor HDR environment for look development

**OPTIONAL** · Postpone — supply only if needed · `Arena_Indoor_Neutral.exr`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

## Materials

### MAT-01 · Maple sports wood floor PBR

**MANDATORY** · Supply or bundled · `Court_Maple_BaseColor.png`, `Court_Maple_Normal.png`, `Court_Maple_Roughness.png`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### MAT-02 · Painted/powder-coated metal PBR

**MANDATORY** · Unity authoring or bundled · `Arena_PaintedSteel.mat`, `Arena_PaintedSteel_BaseColor.png`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### MAT-03 · Net thread, tape and strap fabrics PBR

**MANDATORY** · Unity authoring or bundled · `Volleyball_Net_Fabric.mat`, `Volleyball_Net_Tape.mat`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### MAT-04 · Sealed concrete PBR for apron and architecture

**RECOMMENDED** · Supply or bundled · constants can cover initial distant areas · `Arena_Concrete_BaseColor.png`, `Arena_Concrete_Normal.png`, `Arena_Concrete_Roughness.png`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### MAT-05 · Interior wall finish and lower protective band

**MANDATORY** · Supply or bundled · `Arena_Wall_BaseColor.png`, `Arena_Wall_Normal.png`, `Arena_Wall_Roughness.png`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### MAT-06 · Ceiling liner and soffit PBR

**MANDATORY** · Supply or bundled · `Arena_Ceiling_BaseColor.png`, `Arena_Ceiling_Normal.png`, `Arena_Ceiling_Roughness.png`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### MAT-07 · Rubber padding and molded equipment plastic PBR

**MANDATORY** · Unity authoring or bundled · `Arena_Rubber.mat`, `Arena_EquipmentPlastic.mat`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

## Optional equipment

### OPT-01 · Indoor referee stand

**OPTIONAL** · Postpone — beach reference available · `Volleyball_Referee_Stand.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### OPT-02 · Electronic indoor scoreboard

**OPTIONAL** · Postpone — beach reference available · `Arena_Electronic_Scoreboard.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### OPT-03 · Volleyball ball cart or storage trolley

**OPTIONAL** · Postpone · `Volleyball_Ball_Cart.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

### OPT-04 · Benches and secondary court accessories

**OPTIONAL** · Postpone · `Arena_Court_Accessories.fbx`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

## Delivery documentation

### ADM-01 · Asset license register and source entitlement

**MANDATORY** · Prepare with delivery · `Asset_Licenses.txt`

- [ ] Not found
- [ ] Downloaded
- [ ] License verified
- [ ] Ready for Unity import
- [ ] Supplied to the project

