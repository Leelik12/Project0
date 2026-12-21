# Atrium route identity

Shared town-network plates and notices for the Atrium. Commercial signs and
the noodles shop are separate; these assets do not replace them.

Use these URP materials with full UV0 0–1:
- **ATX_Entry, ATX_Gallery, ATX_Service, ATX_Lift:** 1000 × 392, 2.55:1.
- **ATX_RouteMap:** 1000 × 704, 1.42:1. Abstract topology agrees with the level:
  exterior entrance, western high route, lower service ramp with an eastern
  return, and a common lift. Cyan is the high route; amber is the service path.
- **ATX_TransitNotices:** 576 × 784, adhesive/ripped alpha, no emission.
- **ATX_Maintenance:** 878 × 448, painted C-9/D-9 maintenance plaque, no emission.
- **ATX_TactileHazard:** 512² repeat tile with tangent normals; ~0.6–0.9 m per tile.

The seven sign materials share one 2048² colour/alpha texture and one 2048²
emission texture. The five active backlights use the standalone URP XR diffuser
with an explicit gain; matte signs still use Lit. UV crop is configured in
the material. Text/pictograms,
wear, and normal data are authored in the bundled generator; it is optional
at play time and touches only this directory and the contact proof.

Integration: call `AtriumRouteProps.Apply(scenic.transform, ContentDir)` once
after geometry/dressing, before saving. Its independent root and shared cached
frame meshes do not introduce colliders or alter scene navigation. Other
builders can mount `AtriumRouteProps.Panel(...)` (local XY / facing +Z).

Revision NR03 / NIGHT NETWORK: All destinations, maps, maintenance notices and repeaters are English. Original Railcut 03 hand-drawn lettering (source paths in the generator) is baked into the same shared atlas. All six repeater strips share its remaining unused area. No system display face or runtime font dependency for those signs. For a reproducible asset bake run GenerateAtriumIdentity.py from the project root using Windows Python with NumPy.
