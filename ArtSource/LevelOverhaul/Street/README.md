# ARC/09 field repair — FirstLevel outer service lane

Original, single-material environment kit for the rainy approach in TechnoDeath. Main counter faces Blender -Y (Unity +Z in the placed instance). Its purpose is to point into reception without putting a new obstacle into the lane. The separate stool, recessed drain and electrical cabinet can be independently moved or omitted.

| Imported model | Triangles | Physical detail |
| -- | --: | -- |
| Arc09_ServiceKiosk | 44,196 | Folded rain roof and downspout, exposed inspection bench, analog display and indexed dials, soldering station, PCB with leads and gold connector, wire reels, ceramic relays, field batteries and twin task lamps |
| Arc09_GridCabinet | 2,558 | Raised concrete plinth, access latch, stamped vents, hazard plate and fasteners |
| Arc09_FieldStool | 994 | Enamelled seat, tubular legs and welded foot hoop |
| Arc09_DrainSump | 1,232 | Recess, bevelled bars, mounting flange and captive bolts |

All four exported models use the same material and a shared base-colour, OpenGL normal, metallic/smoothness and emission set (four authored 2048px textures). Unity imports albedo/normal at up to 2048 and packed data/emission at up to 1024. No physics or scripts attached to the art. Hero and props together total 48,980 triangles; these are source triangle counts, not a measured frame-time or an on-headset performance result. For scale, the kiosk roof width is approximately 3.4 metres.

**Where to review:** `Review/Kiosk_Overview.png` and `Review/Kiosk_Bench.png` are Blender product shots, not game screenshots. Open `Arc09_Kiosk.blend` for the editable review stage. The Unity model and remapped URP material live at `Assets/_Project/Art/LevelOverhaul/Street`.

**Rebuild:** Run `surface.py` using Blender's bundled Python and NumPy on Windows (original artwork + the existing project photographs). Then execute `build.py` through the local Blender MCP in a dedicated authoring session. This creates a separate scene and exports each mesh separately, plus the author .blend, proofs and `StreetStats.json`. Finish with `bind_unity.py` to preserve Unity-assigned GUIDs and to bind the actual FBX material name to the URP asset. The visible lamp shells are mesh details; pool lighting belongs to the gameplay scene.

**Art/source notes:** The field-repair identity, signage lettering, diagrams, geometry and setup are original. Numeric diagnostic lettering is drawn from authored vectors, not a redistributed font. Material micro-structure uses the project's [CC0 photo-source record](../../../Assets/_Project/Art/CyberStreet/PhotoSources.md) for Poly Haven painted metal, concrete and oxidised surfaces. Automotive fixtures, branding and imagery from other games were not imported. Lighting composition references: Dave Yablonsky's [Kabuki](https://daveyablonsky.artstation.com/projects/L3BGDA) and [Little China](https://daveyablonsky.artstation.com/projects/w6KLRX).