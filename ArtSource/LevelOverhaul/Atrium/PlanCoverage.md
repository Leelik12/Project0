# Atrium / approved plan coverage

Source: [Project Zero level overhaul, section 3B](https://chatgpt.com/space/page_be37b190ff948191a2b403f6d5fb5738). The check is per planned model role, not a claim that twelve additional assets were made in this pass. The original stall, existing clinic counter, lift and NavMesh are retained.

| Planned model / role | Exact production mesh / node | Placement and scope |
|---|---|---|
| Clinic display case | `AtriumDispensaryDisplay.fbx`, **M7 / wrapped display and crimped vials** | Existing RX/24 rear shelf retained: back wall at x3.24, z11.98. |
| Desktop diagnostic scanner | `AtriumClinicScanner.fbx`, **M7 / thermal scanner and Cell 07 dock** | Existing RX/24 counter retained, x2.625, y1.056, z12.57. |
| Implant dock | **Cell 07 dock** geometry within `AtriumClinicScanner.fbx` | Integrated into same FBX, not a separate new mesh. |
| Ampoule crate / organized insert | `A7_ClinicReturns.fbx` | On RX/24 counter, x2.76, y1.056, z11.31. Open five-slot insert with three vials; not a lidded crate. Original packed vials remain on shelves. |
| D9 pump cabinet + panel | Existing built **D9 envelope / pump / breaker** from `AtriumRearService.cs`, plus `A7_FeedChangeover.fbx` | D9 eastern wall. Live selector preserved x10.145,y0.815,z16.37 and local amber indicator responds to chosen feeder. |
| Replaceable filter | `A7_D9TwinReturn.fbx` | Two fitted filter cartridges placed at x10.105,y0.186,z14.61. A dressed fixture, not a pickup. |
| Service hose reel | `A7_D9LineCarrier.fbx` | Existing saved A7 placement by D9 (x9.87,y0.018,z23.13). |
| Framed transfer canopy | `A7_TransferCanopy.fbx` | Sheltered north concourse right wing at x5.65,y3.035,z25.25; outside the validator and original lift corridor. |
| Enclosed observation booth | Authored **A / enclosed observation bay** assembly + `A7_NightDesk.fbx` and existing `A7_InterchangeMap.fbx` | Upper gallery west wall; original gallery glazing stays. Side partitions and canopy, opening remains accessible from main walk. |
| Portable emergency generator | `A7_FieldGenerator.fbx` | North side transfer canopy, x6.39,y3.038,z25.585. |
| North service door | `A7_ServiceShutter.fbx`, **Shutter / sliding visual** | West outboard pocket near x−8.14,y3.018,z24.59. Physically closed, releases and slides at pass validation. Added collider lies outside both mandatory paths. |
| North station sign, physical letters | **NORTH / three-dimensional lettering** | Five hand-described relief letter caps on an opaque sign under the canopy; station map and original lettered signage remain intact. |

After either active feeder, the common validator starts a visible arrival. Two enemies begin at distinct baked positions behind the northern service shutter, walk onto the north concourse on their normal NavMesh agents with real ingress points, and are not in the generic second-wave roster. Their defeat releases only the A7 campaign objective; the original floor still owns the usual combat/exit conditions. The opening, positional sound and local light happen with validation; no waiting for a countdown. Ramp light/edge inlays mark the actual walkable interior, not the railing gap.

**Acceptance:** Unity preview must return all three A7 pads on their authored floors, prove visibility to the arrival waypoint and that the closed shutter cannot block either branch. Synthetic PlayMode must cover both feeder choices, visible deployment and lift lock before late enemies die. Physical headset, seated comfort and the +2–3 minute estimate remain human acceptance, not inferred from nav distance or a simulated warp.
