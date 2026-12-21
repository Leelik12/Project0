# F61 conference table — Blender → Substance 3D Painter

The editable Painter source is F61Table_Painter.spp (Painter 11.0.1). The retained low/high FBXs are the bake inputs.

- Blender source: F61Table_Painter.blend; rebuild through Blender MCP with build_f61_painter_pair.py.
- Low: F61Table_Painter_low.fbx, 10,360 triangulated faces, one F61_Table texture set and a 0–1 atlas. The precision revision keeps long bevel strips continuous; see the verified close-up in Unity.
- High: F61Table_Painter_high.fbx, 36,696 triangles; four mesh-name pairs; separate wood, dark alloy, champagne trim and rubber material IDs. The softened edge profiles and captive hardware are modeled, not painted into a Python normal map.
- Paint only in Painter. Load the low FBX, assign the high FBX, match by mesh name (_low / _high), and bake Normal, AO, Curvature, Position, World Space Normal and ID (high material colors). Use OpenGL normals and 2K for the close-range VR review. Inspect bevels and cross-projection first.
- Material target: satin walnut with lengthwise grain on the slab; satin warm metallic reveal underneath; dark powder-coated pedestals with restrained wear along exposed edges. Use Painter resource layers and ID masks, keep wear localized.
- Export PBR maps from Painter for Unity URP (base color sRGB, normal as Normal Map, linear packed metallic/smoothness and AO). No texture maps from the old script are part of this source.
- Only swap the table shell after the .spp and maps are verified; preserve scene colliders, terminal, furniture props and routes. Review close-up and eye-level in F61 before replacing the old asset.


## Authoring record

Painter baked seven maps from the high FBX by mesh name at 2048 px. The editable stack uses satin walnut, warm brushed metal and dark cast steel scoped to the corresponding meshes. The Unity URP Metallic Standard export contains Albedo, tangent-space OpenGL Normal, and packed Metallic/Smoothness. No external noise maps or old table-shell textures are used.


## Precision revision

Projection reduced from 25 mm to 8 mm front and rear, with 16x supersampling. Refined Blender corner geometry and continuous bevel strips removed the visible banding at the table edge and pedestal caps in the matched Unity raking-light comparison, with normal maps enabled. Collision and tabletop accessories were not changed.

