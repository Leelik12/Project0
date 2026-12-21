# F61 — Sky Gallery / Night Shift

Fourteen original static Blender props, exported individually to
`Assets/_Project/Art/LevelOverhaul/HighFloor`. Hero assets contrast the veneered,
champagne-trimmed corporate reception and conference space with the jade-enamel
service kitchen, personal lockers and sleep capsule. The window parts are open
mullion/gasket modules: preserve the existing environment glass and sky view.
The fire shutter is modelled in a raised position and does not implement gameplay.

- All origins: centered at floor height. Geometry uses metres. Width, depth,
  height per source model are in `geometry_report.json`.
- Scale check: Blender 5.1.2 reimported every FBX and compared bounds, triangles,
  UV presence and Unity external material remap counts; see
  `import_verification.json`. This is not a Unity or physical VR playtest.
- Four 1024² original tile sets: brushed/scratched alloy, orange-peel enamel,
  figured veneer, and woven textile. Each has base colour, tangent normal and a
  finish map. The sixteen materials use shared textures and explicit URP
  material remaps from the model importers. Emission only on selected indicators.
- Shape/detail: machined edge rolls, stamped fan cages, cable sleeves, sewn
  blanket, pressed vessel, kettle handle and spout, punched acoustic panels,
  moulded hardware, and an original geometry-based stencil alphabet.
- `Review/F61-Collection.jpg` is the contact sheet of all 14 individually
  framed studio renders made from `HighFloor_F61.blend`. These are asset-review
  images, not game screenshots.
- Source: `hf_surfaces.py` prepares maps and Unity materials with Blender's
  bundled Python/NumPy. `build_highfloor.py` runs in Blender via MCP and exports
  the assets, restoring the pre-existing scene. `render_highfloor.py` renders
  the saved source; `verify_fbx.py` independently reads the exported models.

## Direction references, not source material

[CD Projekt RED — Kabuki Slums to Corpo Plaza](https://www.cyberpunk.net/en/news/50122/your-trip-to-night-city-best-routes-to-take-your-ride-for-a-spin)
contrasts two lifestyles in a single district. The domestic and lighting direction
also references [Marcin Stępień, Megabuilding Lighting](https://mstepien.artstation.com/projects/OoB4yg)
and [Bojan Tomic, Apartments Environment Art & Lighting](https://anthorax.artstation.com/projects/8bq5r6).
No game meshes, textures, logos, typefaces or footage were imported from these sources.
