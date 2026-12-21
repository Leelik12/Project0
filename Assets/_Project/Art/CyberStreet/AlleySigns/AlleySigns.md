# AlleySigns

One authored 2048 × 2048 colour/alpha atlas and one shared emission atlas.
All seven materials address their own slice. Use a standard full UV0 (0–1) quad
with the proportions below. Do not copy materials for texture cropping and do
not override the scale/offset. No external images or fonts are embedded; the
generator rasterises the installed Windows lettering and authors the icons and
wear in the image. No generator is needed at runtime.

| Material | Atlas region | Shape | Use |
|---|---:|---:|---|
| AL_Implant | 1000 × 392 | 2.55:1 | clinic diagnostics, cool cyan |
| AL_Pharmacy | 960 × 520 | 1.85:1 | emergency pharmacy, faded magenta |
| AL_Noodles | 1000 × 360 | 2.78:1 | warm night kitchen, amber tube |
| AL_Battery | 960 × 416 | 2.31:1 | cell exchange, muted acid |
| AL_StreetNotice | 576 × 816 | 0.71:1 | non-emissive layered torn paper |
| AL_Warning | 1000 × 500 | 2:1 | non-emissive industrial warning |
| AL_Graffiti | 960 × 400 | 2.4:1 | non-emissive painted wall stencil |

Use a little material contrast and at most one broad coloured spill per storefront.
Place paper and painted decals a few millimetres off their wall to avoid z-fighting.
Use mipmaps and the existing VR environment post stack; nothing requires a separate
light, collider, shader feature, or material instance.
