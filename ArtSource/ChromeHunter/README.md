# MOTH / Signal Hunter

Original Project Zero character. The Blender file is editable, with UVs, PBR material and 17 named anatomical vertex groups. No stock character body or weapon is included.

## Rebuild
From the repository root, run Blender 5.1 in the background with `-b -P ArtSource/ChromeHunter/author_moth.py`. The authoring pass writes the editable Blender file and the Unity mesh / texture set into `Assets/_Project/Resources/ChromeHunter`. Run against the existing checkout because the photographic material source images are already in it.

The .bytes file stores bone-region anchors, geometry, UV coordinates, one bone assignment per vertex and triangle indices. Blender source and Unity package originate from the same geometry. Distinct articulated joints and overlapping fabric panels are used instead of cloth simulation. Neutral model: 32,390 triangles, 21,433 vertices and one atlas material.

## Source and use
Authored mask, cloth patterns, chassis, fingers, trim, seam stitching, harness and optical housings are new geometry. The atlas combines original wear/surface patterns with selected weave and metal detail from existing Poly Haven CC0 scans in the project (hessian_230 and blue_metal_plate; see Assets/_Project/Art/CyberStreet/PhotoSources.md). No external download or texture dependency at runtime.

Call `ChromeHunterArt.Build(root)` for the neutral inspection pose or `ChromeHunterArt.Build(root, animator)` for an animated instance. Live binding uses the existing humanoid or named generic transforms and their original mesh bindposes. Keep the original skeletal components (their renderers may be disabled); do not change controllers, hitboxes or weapon anchors to mount this art.

