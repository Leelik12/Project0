# FIN-09 / service hardware

Nine independent static world-space models. One draw/material per model; use the existing pool of scene lights. Surface maps are original 1024² atlases: worn enamel, oxide, scratched alloy, EPDM, copper, ceramic and the two lens colors. Roughness, weak relief and small paint chips vary independently. The faceplates carry bespoke English 5×7 service lettering. Lit lenses are emissive pixels, not sources of dynamic lights.

| FBX (Unity, metres) | Set dressing and placement |
| --- | --- |
| K04_DockCradle | Empty maintenance cradle with independent piston saddles and linked feet. Against the dock wall, not over the safe area or at a spawn. |
| K04_PhaseDesk | Fixed desk, framed glass panel, needle gauges, physical key caps. Indicates a workbench, **not** an interactable or the encounter trigger. Back to wall; leave operator aisle clear. |
| K04_CoolantCart | Paired bottles, collars, hoses, wheels, trolley handle. Park by the service recess. |
| K04_HoseReel | Open spoke hoops, rubber turns and free coupling. Keep by workshop bench, not on walk line. |
| Roof_ExhaustCassette | Twin pitched fan wheels beneath ring guards, service hatch, exhaust fins. Mount outside the traversal space. |
| Roof_SpillParapet | Modular 2.7 m curb with captive rail, guards and embossed NO STEP. Only mount on existing solid edge coverage; decorative, no replacement fall barrier. |
| Roof_ServiceBeacon | Amber caged marker, angled cap and junction box. Distant corner; don't duplicate the boss red/blue indicators. |
| Roof_CeramicFeedthrough | Unequal heights, insulated skirts, overhead copper bus. Frames the urban utility corridor. |
| Roof_RelayJunction | Cable-entry cabinet, replaceable door, hinge and latch. Keep away from the actual destructible relays to avoid false targets. |

Keep floor origins at existing slabs. Do not mount on a boss, relay or phase object. Models are static with no gameplay, colliders, NavMesh or additional light components. Never replace or occlude the safe-centre marker, destructible relays, helicopter silhouette, lift gate or NavMesh links.
## Checked coordinates (world, Unity XYZ)

Read both active YAML scenes including prefab override translations, scaled and rotated parents. These are candidate mounts, not a Play Mode clearance check. Before saving, raycast down to actual tile and reject intersecting renderers/nav corridors.

- HappyRoomAndSmallBossfight: phase desk x−42.35 y−5.80 z32.65 (Wall Plain 17 at x−42.13/z33.52; drum cluster x−44.47…−45.97). Orient lettering into the room, not into the wall.
- HappyRoomAndSmallBossfight: coolant cart x−42.70 y−5.80 z28.10, west of MeshFence (1) x−41.41, outside sofa seating and central lane.
- BossFight: exhaust cassette x382.55 y−418.53 z93.15, north of Catwalk Pillar Rails z92.14, on Floor Tile 04 strip. Do not use the very distant world origin of the object named “Roof” to infer playable height.

## Reference direction (visual study only; original geometry/maps)

- CDPR artist portfolio, [Cyberpunk 2077 / Rooftop Fan Set](https://www.artstation.com/artwork/8eozwq): treat a rooftop unit as a manufactured object, with guarded impellers, accessible panel breaks and a path for actual maintenance. FIN-09 uses an original compact twin-rotor cassette.
- Kacper Niepokólczycki, [Cyberpunk 2077 / Power Plant](https://kacperniepoklczycki.artstation.com/projects/d8RlZW): industrial scale hierarchy and distinct material families, translated into ceramic skirts, a copper bus and separate service cabinets. No downloaded image or model is packaged.

## Annex fixtures

Maintain the same atlas/material and grounded Y-up mesh conventions. K04_LockoutBoard and K04_ObservationPort are wall fixtures; **do not** auto-drop them to floor. The open slats belong in an actual window/recess, not against an unbroken wall. Position K04_EyewashBasin with both heads toward the aisle; K04_StripChartRecorder faces an operator. On the roof, put Roof_DownpourScupper at a gutter/slab edge, Roof_WeatherArray and Roof_BackhaulDish at service positions off the boss flight path, and Roof_AccessHatch outside the playable lane (it is closed and decorative). Never substitute the access hatch for a functioning exit or the backhaul dish for a target. The Annex has no scripts, colliders, gameplay physics or additional runtime materials.

