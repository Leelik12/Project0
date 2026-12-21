# Transfer Ward / A7 — Project Zero, Atrium

Twelve original metric environment models for the transfer concourse, lower service wall and clinic. The existing noodle stall, original clinic scanner, scene, baked lighting and NavMesh are not modified by the kit. The public-facing side of each FBX follows the same convention as the existing Atrium cookware: Blender −Y becomes local +Z in the Unity hierarchy; rotate the parent, retaining the imported child conversion.

| Object | Close-view subject | W × D × H (m) | Triangles |
|---|---|---|---:|
| A7_LineAssist | Relay intercom, offset handset, coiled cord, split grille | 0.46 × 0.32 × 0.69 | 5,138 |
| A7_InterchangeMap | Branch schematic, recessed diffuser, cover and hardware | 1.65 × 0.26 × 1.04 | 1,946 |
| A7_PassOptic | Inductive reader, three pickup arcs and optical status | 0.41 × 0.40 × 1.51 | 2,914 |
| A7_NightDesk | After-hours passenger terminal, hood, thermal mouth, louvers | 0.72 × 0.64 × 1.60 | 5,616 |
| A7_D9TwinReturn | Two pressure vessels, clamped fins, rotary gauge, pipe unions | 0.77 × 0.39 × 1.12 | 6,218 |
| A7_D9LineCarrier | Continuous spiral cable, crank, feet, free connector | 0.65 × 0.56 × 0.65 | 7,154 |
| A7_ClinicFieldAnalyser | Open diagnostic case, portable outputs, latches and live panel | 0.70 × 0.50 × 0.55 | 3,296 |
| A7_ClinicReturns | Five docks, three sealed specimens and removable tray | 0.54 × 0.61 × 0.40 | 3,538 |
| A7_TransferCanopy | Folded panel shelter, hanger rods, route header and two lamps | 3.10 × 1.11 × 2.39 | 4,510 |
| A7_FeedChangeover | Two independently modeled lever contacts and indicators | 0.72 × 0.38 × 0.91 | 4,306 |
| A7_ServiceShutter | Fifteen shallow formed shutter slats, tracks, roller housing | 1.86 × 0.40 × 2.26 | 2,776 |
| A7_FieldGenerator | Framed auxiliary supply, fins, exhaust elbow and fill neck | 0.86 × 0.60 × 0.63 | 3,814 |

**Evidence:** `A7_TransferWard_Preview.jpg` contains 12 real Cycles renders; individual PNGs in `Proof/`. Relative catalogue scales are normalized, not a Unity gameplay capture. `mesh-report.json` records 51,226 source triangles and no collapsed triangles; `roundtrip-check.json` records independent FBX reimport, renderer counts, bounds, and 76 resolved URP material-slot bindings. One mesh/renderer per asset, 5–7 material slots. This is not a GPU draw-call guarantee and no Quest timing claim is made. Do not scatter every asset around a single corner. Fittings and lettering are scenery, not new item triggers.

**Sources:** meshes, original two-route transit diagram, serials, telemetry graphics, sign architecture and lighting design authored here. Environment-art references only: [Kabuki – Dave Yablonsky](https://daveyablonsky.artstation.com/projects/L3BGDA) and [Megabuilding – Marcin Stępień](https://mstepien.artstation.com/projects/OoB4yg). No Cyberpunk 2077 game mesh, graphic, texture, corporate logo or lettering is bundled. Coating wear uses local CC0 scans [Blue Metal Plate](https://polyhaven.com/a/blue_metal_plate), [Metal Plate 02](https://polyhaven.com/a/metal_plate_02) (Rob Tuytel) and [Rusty Metal 03](https://polyhaven.com/a/rusty_metal_03) (Amal Kumar). Native sources and attribution also in `Assets/_Project/Art/CyberStreet/PhotoSources.md`. Prints use baked slanted cuts/chevron logomark, diagram and English wordmarks with system letterforms; no font binary or TextMeshPro dependency.

**Regeneration from Project0:** run `PrintTransfer.ps1` and `FacilityPrint.ps1`; run `forge.py` via the local Blender MCP (creates collection in an isolated scene, then restores preceding scene); run `finishpass.py` with Blender Python for enamel/URI material bindings; `preview.py`, `ProofPlate.ps1`, then `validate_fbx.py`. Existing production ownership stays within the Atrium kit folders.