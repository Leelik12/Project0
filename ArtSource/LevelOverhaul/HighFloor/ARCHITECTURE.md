# F61 — Sky Gallery architecture pass

Scope: HighFloor.unity only. Dark corporate sky lobby and conference; green graphite service route with amber maintenance accents. The approved F61 table, authored furniture, skylines, glass, door hardware, placed enemies, routing/interaction logic and gameplay collision stay intact.

## Source and runtime assets

- Blender MCP: F61_Architecture.blend and build_f61_architecture.py. Five paired modules: CorporateWall, ServiceWall, CorporateFloor, ServiceFloor, Jamb. Each separates finish plates from trim, vents and fixings. Their high/low naming, geometry counts and texture set are in F61_Architecture.geometry.json.
- Painter: F61_Architecture.spp, one shared atlas. Matched real high mesh by name, 2048 px, OpenGL/Per Vertex, 6 mm front/rear projection and 16× supersampling. Seven mesh maps; six material-layer treatments. Exported Albedo, OpenGL Normal, Metallic/Smoothness using Painter’s URP Metallic preset. No generated image maps outside Painter.
- Placement: 204 physical floor footprints, 80 wall surfaces into 68 static mesh chunks, not individual renderer instances for each module. Original floors and plain wall meshes stay in the scene as collision/shadow hosts. Preserve inset alcoves, corners, actual windows, doors, ceiling, ramp deck and structural portals. Colliders verified unchanged at 1,705.
- Coverage camera fixtures: entry, west service, conference, upper terrace, south exit; 12 matched before/after points including two under grazing light. Capture commands F61ArchitectureVisualQA.Before / After. Placement and capture results go to Logs/LevelOverhaul without creating a checkout copy. Before any push, run the acceptance checklist in ../../SubstancePainterBakeQA.md.

Style reference: [CD Projekt Red, Kabuki to Corpo Plaza](https://www.cyberpunk.net/en/news/50122/your-trip-to-night-city-best-routes-to-take-your-ride-for-a-spin) for the material and lighting contrast, not game-asset reuse.



## Corpo revision: screenshot-led pass

Visual references (composition and material hierarchy only; no source game assets):
- Marcin Stępień, [Arasaka Lobby Lighting](https://mstepien.artstation.com/projects/B1JGok): cool architectural pools, silhouettes in shadow and bright fixtures at a destination.
- Javier Pintor, [Konpeki Plaza](https://jpthrash.artstation.com/projects/L3B15l): broad quiet surfaces, intentional skyline openings and warm local light.
- Mark Foreman, [2020 Arasaka Tower](https://oggyart.artstation.com/projects/zOBYvw): heavy dark surfaces with real utility infrastructure rather than a noise layer.

The original v1 material is retained for comparison. Get the new wall finish from `F61_Architecture_Corpo.spp` (same Blender MCP low/high pair and baked normals). Split-channel Painter layers replace the all-metal noisy fills with dielectric smoked ceramic/electrostatic powder coat and distinct exposed metal hardware. Two flat source-atlas patches changed from P95 adjacent albedo green delta of 37–43/255 to 0; metallic medians are 25/255 and 18/255 instead of 255/255. Very subtle variation is intentional; the hardware gets contrast from the actual bevels and lighting.

`F61_FloorLookdev.blend`, its two FBXs and `F61_FloorLookdev.spp` are the editable floor sources. They contain continuous charcoal executive resin and service screed with finish marks **only in roughness**. Both surface swatches baked in Painter (OpenGL; Mikk-compatible per-vertex tangent space; matching meshes; 4 mm cage; bake completed) before exporting URP metallic textures. Floor coverage follows the real room outlines, not the old decorative grid. UV pattern scale: one 1.5 m repeat across all uninterrupted floor sections. Blender/Painter automation does not generate any texture pixels outside Painter.

F61-only integration: `F61CorpoRevisionInstall.Apply`, not a runtime dependency. Keep the two-level room and intentional glass skyline, close structural joints with real opaque backing, use a single shared conference mouth, and retain actual transitions and encounter triggers. Verify actual in-game spawn weights, skins, animation and eye-level screenshots rather than substituting isolated render previews. No Quest acceptance implied by a desktop test.

