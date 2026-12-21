# TechnoDeath — Level Overhaul, first art drop

Art direction: preserve the first exterior encounter. The alley stays open to the rain; the workshop slats and workbench practical light divide warm shelter from cool street light. Props and references are original project content, not copied Cyberpunk 2077 game assets.

- [Kabuki lighting, Dave Yablonsky](https://daveyablonsky.artstation.com/projects/L3BGDA) — local practical lights, luminous signage over dark small spaces.
- [Little China lighting, Dave Yablonsky](https://daveyablonsky.artstation.com/projects/w6KLRX) — street-scale light and large-building silhouettes.
- [Megabuilding lighting, Marcin Stępień](https://mstepien.artstation.com/projects/OoB4yg) — read vertical corporate architecture through layered interior light.
- [Power Plant environment, Kacper Niepokólczycki](https://kacperniepoklczycki.artstation.com/projects/d8RlZW) — industrial density and utility detail.
- [Night City routes, CD Projekt Red](https://www.cyberpunk.net/en/news/50122/your-trip-to-night-city-best-routes-to-take-your-ride-for-a-spin) — contrast between crowded street texture and corporate massing.

## Asset bank

| Set | Production FBX |
| --- | ---: |
| Rain street and ARC/09 | 12 |
| Entry inspection | 9 |
| Basement | 12 |
| HighFloor | 14 |
| Atrium | 12 |
| K-04 and roof | 17 |
| Total | 76 |

Editable Blender sources, authoring scripts, independent reimport reports and proof renders live in the per-set folders. Unity-ready meshes and materials live at Assets/_Project/Art/LevelOverhaul. LODs, prefab instances and repeated materials are not counted as models. The render rigs are studio previews, not in-game footage. Imported axes are preserved beneath the scene's yaw mount instead of overwriting the FBX correction. Do not copy the repository to run a review.

## Scene review

- ScenePlacements.json is the first curated in-scene subset, not the whole art bank. It lists real positions, inspection cameras and route-owned added actors.
- ZeroLevelArtPlacement.Preview opens the existing scenes and reports missing models, invalid material remaps, floor snap and reachable enemy slots. SaveReviewed is an explicit authoring step: do not call over a previously saved placement root.
- ZeroStreetNightPass.Preview generates exterior screenshots without saving the open scene. CommitScene owns the Wet entrance authoring group. The original terrain/navigation and clearable enemy roster remain authoritative; unverified enemy slots are not installed.
- The front street lighting is local and shadowless for the new lights. The rain uses a bounded world-space emitter; the rest of the level is not in the emitter.
- No changes to the helicopter's rig, model or combat logic.

## Acceptance still open

All six proposed full redesigns and a verified additional 10–15 minutes per campaign route are not represented by this first drop. Before claiming that target, compare observed complete runs for HighFloor and Atrium routes on controlled settings; separate active play and shop time, and check the whole campaign, not only the art preview. Quest frame timing, comfort and close-range reachability need a real headset run.

## Second pass: playable levels and shared kit

The six campaign scenes were changed in the existing project. A run still visits five scenes because HighFloor and Atrium are alternatives. The scene authoring is separate from the Play Mode harness. The table describes what was authored and checked in the Unity scene builders, not physical headset acceptance.

| Section | Scene implementation |
| --- | --- |
| Entry | Rain and the original encounter remain. Inspection uses a physically selected cassette and scanner; service uses its own release. Both lead into one sorter with a real conveyor, booth, cover and two required encounter actors. Inspection is the shorter planned NavMesh sequence (21.8 m after choice versus 25.8 m on service). |
| Basement | Cyan shaft power and amber coolant/repair routes remain distinct, each with its own response. The original elevator and optional cache remain. All 12 art roles are represented in the scene; emergency markers add no real-time lights. |
| HighFloor | Two clearances lead to the shared conference transfer. Room2 has a clear 1.62 m opening, an original lower exit and an optional 1.05 m overlook reached by a sloped deck. Exterior glass collision stays in place. |
| Atrium | Observation and D9 both feed the north transfer. The service shutter opens and two arriving agents move across the original baked navigation before the objective unlocks the original elevator. Existing market and food stall remain. |
| K-04 | Either cooling panel completes the interphase action; the boss remains damageable. The repair bay and both routes are authored. |
| Roof | Physical cover from the lift, two approaches to the existing wards and a protected supply location. The existing helicopter, weapon behavior and health are unchanged. |
| Shared kit | 16 original visual modular FBX assets and reusable Unity prefabs, 17,492 imported triangles in total. Materials reuse the existing physically based project surfaces. The prefabs do not silently add colliders or shadow-casting lights; individual levels own those. |

For a new read-only geometry check, open the six saved scenes through `ZeroTowerEpisodeAssembly.Preview`. `TowerCampaignPlayProbe.Begin` checks campaign paths in desktop Editor Play Mode using synthetic inputs. It does not measure human play duration, standalone Quest performance, comfort or input. The immediate pre-rework two-branch build is not verified; November main (without Atrium) is not a timing baseline. For matched Quest playtests, use the same hardware and runtime mode, difficulty, equipment and seed, record active splits separately for the two branches, and keep loading, pause and shop time separate. Only a matched human result can confirm the +10–15 minute target.
