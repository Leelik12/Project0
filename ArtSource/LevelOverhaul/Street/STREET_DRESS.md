# ARC/09 — outdoor service props

Eight independent Blender models authored for the dark, rainy FirstLevel approach. Props share the existing atlas files through a separate emissive URP material. Local art directions: Blender +X width, +Z up, front −Y; installed Unity instance fronts +Z (same convention as the existing ARC/09 kiosk). Use measured offsets below to avoid widening the lane or creating new collisions.

| FBX (prefix `ST08_`) | W × D × H (m) | Triangles | Use |
| --- | --- | ---: | --- |
| TarpFreight | 1.130 × 0.830 × 0.755 | 6,382 | Scalloped PVC rain cover, slung straps, hardware, a printed gate tag, and fork channels |
| CourierRack | 1.165 × 0.378 × 0.700 | 2,372 | Galvanized frame rings with anchor plates and reflective strips |
| WallAirReturn | 0.932 × 0.273 × 0.676 | 1,918 | Bevelled frame and overlapping deep louvers, place low on service wall |
| TaskLamp | 0.354 × 0.509 × 0.322 | 1,408 | Rain hood, curved mounting arm, lens and guard; scene owns any actual light |
| RainDownpipe | 0.164 × 0.512 × 2.486 | 3,064 | Open-bore pipe with elbows, wall clips, socket collars and rodding-eye cover |
| DripRail | 1.496 × 0.256 × 0.253 | 1,112 | Physical roof/gutter section, pass-through end outlet and three mounting brackets |
| PublicIntercom | 0.308 × 0.177 × 0.644 | 3,746 | CALL button, speaker, worn screws, exposed cable tail and subtle powered status light |
| ConduitInspection | 0.927 × 0.197 × 0.613 | 2,254 | Lockable inspection cover, ID plate, two routed rigid conduits and junction box |

Total: **22,256 source triangles** across 8 FBX with one shared material slot per model. The six wall-mounted devices are decorative; no collider generation or behavior assignment. Artwork does not create actual interactive functionality or baked light pools. Unit measurements are physical source bounds, not collider or play-space declarations.

`dress_street.py` authoring runs in a local Blender MCP slot and produces the editable scene library and FBX. Its default is to stage the files in the existing Review directory. `bind_street_dress.py --promote` validates signatures and moves them (not duplicates) to the project, preserving GUIDs of any previously imported models. Run promotion only while Unity is closed. `render_street_dress.py` renders directly from `StreetDress_08.blend`, without taking the running Blender MCP socket, then saves a stand-alone editable scene.

Preview files: `Review/StreetDress_Curb.png` and `Review/StreetDress_Utilities.png` (studio views, not game screenshots). Reused texture provenance is documented in `README.md`.