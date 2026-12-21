# CyberStreet: photographic sources

These photographic texture sets are by [Poly Haven](https://polyhaven.com) under [CC0](https://polyhaven.com/license).
Only public asset files are bundled. The original emissive signs are unchanged.

| Unity material | Original set | Creator | Physical repeat |
|---|---|---|---|
| `CS_Pavement` | [damaged_concrete_floor_02](https://polyhaven.com/a/damaged_concrete_floor_02) | Rob Tuytel | 3.5 m per UV tile |
| `CS_PatchDeck` | [metal_plate_02](https://polyhaven.com/a/metal_plate_02) | Rob Tuytel | 2 m per UV tile |
| `CS_GlossGrime` | [concrete_layers_02](https://polyhaven.com/a/concrete_layers_02) | Rob Tuytel | 2 m per UV tile |
| `CS_SteelPetrol` | [blue_metal_plate](https://polyhaven.com/a/blue_metal_plate) | Rob Tuytel | 2.5 m per UV tile |
| `CS_SteelOcher` | [rusty_metal_03](https://polyhaven.com/a/rusty_metal_03) | Amal Kumar | 1.35 m per UV tile |
| `CS_MarketFabric` | [hessian_230](https://polyhaven.com/a/hessian_230) | Rico Cilliers / colormass | 0.269 × 0.267 m per tile; repeat about 3.7 × per metre |

The five floor, concrete and metal sets are native 2048×2048; the cloth set is native 2048×2036. Diffuse is sRGB; OpenGL normal is imported as a Unity Normal Map with no green inversion.
The URP packed map is linear: R = Metallic (zero for concrete and cloth), G = Ambient Occlusion, B = unused, A = 1 − Roughness.
Mipmap streaming enabled on the 2K scans. Painted-metal colours are the actual photographs, not arbitrary albedo channel recolours.
