# EN-07 / City Security Intake

Nine original, real-scale first-floor assets for Project Zero. Source: `EN07_InspectionSet.blend`, authored in Blender 5.1.2 through Blender MCP. The cyan strip, safety yellow, dark rubber bumper and petrol enamel repeat deliberately: players can recognize city security even under the street's mixed light. No geometry, lettering, branding or textures from Cyberpunk 2077 are included.

## Layout and moving parts

- Roll the **InspectionTunnel** and **RollerSorter** up to one another along the local X axis. Their roller crowns sit around 0.79 m. Units in metres; asset origins are at floor level except the freestanding tray/case, whose origin is at their base.
- **InspectionTunnel** has an actual open joggled tunnel shell and twelve hanging curtain strips at each end. The strips share one child mesh. It is not a player doorway.
- **RollerSorter** has a separate finned motor and removable orange inspection bin. The standalone **InspectionTray** is a second, smaller pressed tray.
- The **SplitGate** includes fixed housing, left leaf and right leaf. For an open passage, slide each leaf along local X outward or dress the model beside the real playable door. Its closed leaves are not a pass-through. Do not box-collide the entire open gate.
- **TriarmTurnstile** has a separate rotor with its pivot at the spindle. **CredentialReader** and the **PassLockers** belong on the side of the player approach so their panels can be read. **InspectionDesk** includes its own lit task lamp; the removable **SampleCase** and **InspectionTray** can sit on its surface at 0.892 m.
- English equipment plates share one 2048 × 1024 atlas. Unity FBX materials are remapped to existing project URP materials via external GUIDs, plus one new EN07 printed material. No new texture copies for steel, rubber, enamel or lighting. Add only coarse gameplay collision where needed, not mesh collision per fastener.
- The FBXs are static art with separately pivoted moving parts, not a gameplay implementation. No automatic doors/interaction, scene changes or lighting edits are made by this package.

## Art references

[Corpo Plaza, Krzysztof Kornatka / CDPR](https://www.artstation.com/artwork/qJeykz): institutional scale and weight. [Megabuilding, Krzysztof Olborski / CDPR](https://krzysztofolborski.artstation.com/projects/WmWPDQ): modular architecture and hierarchy. [Little China decoration, Mark Foreman / CDPR](https://oggyart.artstation.com/projects/nYLPmX): local signage serving orientation. The existing Atrium food stall sets the in-project quality target: close human-scale functional objects, contact details and multiple surface finishes. Photo references/licensing for the existing project metal textures: `Assets/_Project/Art/CyberStreet/PhotoSources.md`.

## Rebuild and validation

1. From this checkout run `press.ps1` to rasterize the six authored English faces. This uses installed Bahnschrift/Consolas for baked lettering; it does not redistribute typefaces.
2. Execute `entry_build.py` via the project's isolated Blender MCP worker. It uses its own scene and collection, exports nine FBXs and writes the source library. It does not write or clear an open user scene.
3. Reimport using a clean Blender background process with `--python-exit-code 2 --python entry_verify.py`. All nine exports checked for mesh-part count, triangles, UV layer presence, matching URP material remaps and real size (2 mm tolerance). Machine-readable measurements: `manifest.json`, `Review/FBX-check.json`.
4. The clear workshop view is `Review/EntryWorkshop0001.png`. For the atmospheric proof render, open the blend in a background Blender and pass `--python entry_hero.py`. Review frames are Blender turntable/product views, not Unity screenshots.
