# Basement // SUB-09 equipment workshop

Blender-authored utility props for the cold network branch and warm inhabited maintenance switchback. This is additive art, not a scene builder: it will not delete the existing battery exchange, spawn colliders, rebake navigation, or add gameplay timers. The separate mechanism pivots are geometry, not scripted interactions.

## Near-view art

| FBX (one file per model) | Read and close detail |
|---|---|
| B01_NarrowRack | Compact blue-painted node; eight slotted blade faces, pull loops, LEDs, twin shrouded fans, grounded chassis. |
| B02_TwinRack | Lower, broader two-bay array; four fans, cabled patch row and separate patch field. |
| B03_BladeDrawer | Extracted blade with finned heat sink, chip banks, ejection handles on separate pivots. |
| B04_CableLadder | Overhead pressed-metal rails, spaced rungs, longitudinal cable bundle with compression bands. |
| B05_IsolationBoard | Floor cabinet with lever hubs, rubber handle, independent disconnect pivot, status/meter and vents. |
| B06_BatteryCart | Four castors with visible hubs, tubular welded side guards, cell carriers, raised push bar. |
| B07_ChargeDock | Three charge shelves; polarized contacts and indicator points; removable service umbilical. |
| B08_CellPack | Insulated 48 V case, separate folding carry grip, guarded power posts, original asset-stamped plate. |
| B09_ReworkBench | Work mat, two-level cabinet, drawers, loop handles, peg tools, bench supply/loose leads; vise jaw pivot. |
| B10_ValveManifold | Double return pipes, flange collars, twin dial instruments, five-spoke manual wheel pivot. |
| B11_SumpPump | Finned motor, bolted volute, flanged outlet, intake hose and service plate. |
| B12_ServiceGate | Two reinforced freight leaves with separate pivots, protected viewports, edge rails, latch and lit status. |

## Look and material ownership

Original hard-surface geometry and industrial design, custom 1024² 16-region English screen-print atlas. Photographic wear / tangent normals / metallic-smoothness are mapped to the project's existing 2K Poly Haven scans: blue_metal_plate, rusty_metal_03 and metal_plate_02 (CC0, full attribution and authors in Assets/_Project/Art/CyberStreet/PhotoSources.md). Existing URP rubber, glass, brushed alloy, powder coat and practical emitter materials are shared; do not duplicate their textures per prop. Each FBX importer explicitly maps named mesh slots to Unity materials by GUID. Distinguish worn painted skins from rubber insets, machined connectors and optics. Architectural texture scale is in metres, not stretched to fill a face. Asset roots are in metres, Z-up in the Blender source and floor-origin in the FBX, except overhead equipment positioned using its own bottom.

Visual references: original project art direction and study of [Cyberpunk Little China/Kabuki visual composition](https://daveyablonsky.artstation.com/projects/L3BGDA) and [night lighting](https://daveyablonsky.artstation.com/projects/w6KLRX); no game models, textures or decals were copied.

## Placement candidates (Unity world coordinates; final orientation visually verified by integration)

The current Basement Route Pass origin is (-50, 35.35, 47). Blue network and amber repair routes converge on the existing lift.

* Replace rack renderers in the old collision footprints at X -56.22 / -51.61, Y 35.35, Z 55.38 + 1.52i, facing inward; retain existing opaque covers/clearance. Use a short run of hero racks, do not multiply all high-detail modules across every bay.
* B04 over the existing fiber run near (-52.64, 38.09, 58.74) along world Z, not on the floor or across the landing.
* B09 within the solder-counter footprint near (-48.86, 35.35, 59.85); face the aisle to +X and avoid intersecting old benchtop or terminal. Keep the existing awning/counter collider. B08 can replace the existing storage-bin renderer at (-55.68, 35.35, 62.92), leaving the exchange and stash intact.
* B12 is a visible closed maintenance door for a sealed service alcove; **not** to be placed across either playable branch or the lift. The header, port and starboard leaf pivots permit later animation if needed.
* No gameplay script, particle loop, new real-time light, navmesh obstacle or mesh collider is attached to these exports.

## Rebuild and QA

Run make_labels.ps1 for the atlas, then run author_basement.py via the local Blender MCP addon. The build exports every FBX at its own local origin before arranging the art review. The studio source only includes the isolated Basement scene. Open the isolated output in background Blender and run publish_source.py to make the review studio the active file on open. Rendering and independent FBX reimport checks are in review_basement.py. verified_models.json measures source triangle counts, extents and part origins; roundtrip_qa.json requires a real fresh FBX reimport, size/slot/UV validation and no zero-area triangles. The Blender sheets do not represent Unity lighting, headset clarity, performance, collision or an accepted level playtest.

## Verified art delivery

12 independent real FBX reimports, 24 combined meshes, 91,352 triangles, 1,887,600 FBX bytes (1.80 MiB total). Triangle count, metre dimensions, UV0 and every material remap matched; no degenerate triangles in reimports. Only 1 new material and 1 new 1024² texture are needed for all twelve. The other ten surface materials already exist. The expensive twin rack (37,852 triangles) and single rack (19,324) are hero props, not a bulk replacement for every existing rack. See Basement_Workshop.png and Basement_Closeup.png for the art review.

## In-engine finishing pass

- Blue branch: first crossing takes the player through the original solid rack/fin lanes and optically isolated cross-feed pocket. One breaker opens the far portal, then pistol/rifle support comes from downstream.
- Amber branch: stop the leaking return valve, walk through the existing workshop switchback, then redirect power from the warm service panel. The separate shield/melee support encounter starts only at that second action. Pump steam is local and fades when the valve is used; there is no timed switch hold.
- The mature battery exchange, original route barriers, side cache, lift, and NavMesh are retained. The arcade contract bypasses campaign gates and reinforcement spawns. The additional warm-side objects stay at the wall/bench margins; the twin server rack fits an existing collidable envelope.
- The original hand-screened machine plates have Basement-only English derivatives, retaining the pictograms, plate silhouette, colours and reflection/emission behavior. The shared source maps are unchanged. Generated via make_wayfinding.ps1. The battery-owned cyan/amber studs add no dynamic lights.
- BASEMENT_FINISH_OK is the required post-assembly witness: 12 model types, English plates, a complete baked route to within reach of the optional stash, and a physical cover ray hit. Four disabled cameras named BA finish 01–04 provide reader-height review views.
- Previous synthetic Unity playthroughs completed both campaign branches including the actual reinforcement logic and lift. Rerun after this finish. The cover geometry, new art, arcade logic and user-visible text can be verified without a headset; actual VR readability, branch play duration, comfort and hardware frame time still require a human Quest playthrough.