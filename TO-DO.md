# TO-DO — *All of the Lights*

> **Actionable task queue for agents and contributors.**  
> Last synced: `2026-12-24` (complete 8-floor Act 5 `F20–F27` + F24/F25/F26 visual polish).  
> Read [AGENTS.md](AGENTS.md), [Docs/ACT5_RULES.md](Docs/ACT5_RULES.md), [PLANNING.md](PLANNING.md), [WORKFLOW.md](WORKFLOW.md), and [ASSET_LICENSES.md](ASSET_LICENSES.md) before starting any item.

---

## Hard Budgets & Guardrails (Do Not Break)
- **Zero Light Leaks:** `LightLeakAuditor.RunFullAudit()` (`All of the Lights -> Audit Scene & Prefabs (Zero Light Leaks)`) MUST return `PASS` (current: **`550 lights, 1435 structural meshes, 146 switches, 0 leaks, 0 buried/floating switches, atlas=4096`**) and `consoleErrors == 0`.
- **VRAM (`Texture2D`) Cap:** Baseline `183.6 MB` · Hard cap **`223.6 MB`** (`+40 MB` net). Reuse existing loaded PBR materials whenever adding geometry; keep new textures `1K` max (`512px` for minor patches), compressed + mipmapped.
- **No Bot / External Contributors in Commits:** Never add `Co-authored-by` trailers.
- **On Hold / DUMPED (DO NOT re-enable unless user explicitly asks):**
  - **Monsters (`MON-01/02/03`)** — shelved during self-driven story & atmosphere pivot.
  - **Narrator PA** — shelved; keep core loop running cleanly without narrator voice lines.
- **Additive Prefab Rule:** When patching an existing floor prefab (e.g., adding a bridge or prop swap), edit additively via `PrefabUtility.LoadPrefabContents` — **do NOT regenerate the entire prefab**, or you will wipe Tier 1 Skyline, Tier 2 Surfaces, and Furniture V2 overrides.

---

## Completed Milestones (Synced 2026-12-24)
- [x] **Act 1–3 + Tier 1 Skyline + Tier 2 Surfaces + Furniture Makeover V2 + Tier 3 Industrial & 17 Small Props** (`v0.9.9-f15-bridge-and-tier3`, `67d51b3`, `77f9a03`).
- [x] **The Watcher V2** (GPU-instanced 2D almond-eye swarm, F10 East Annex intro room 179 eyes + F11–F13 roaming, `a458d9e`).
- [x] **Act 4→5 HD Elevator Fall Cutscene & Act 5 Trio** (`2c32613`, `c179766`): F20 Yellow Corridor (`999`), F21 Green Suburban Basement (`404`), F23 Curved Serpentine Poolrooms (`B-∞`, single Directional sun + giant pure-white cathedral windows).
- [x] **Remaining Act 5 Realms Built & Wired (`28` total floors):** F22 Switch Gallery (`1000`), F24 Cave Playground (`???`), F25 Multi-Lift Dead Mall (`777`), F26 Endless Red Waiting Room (`666`), F27 Infinite Keycard Hall (`000`).
- [x] **Act 5 Cave / Mall / Red Visual Polish (`2026-12-24`):** 8 new CC0 `1K` ambientCG PBR sets (`AmbientCG_Polish/`), `CreateTiledBox` uniform texel density, `OnAwake` box-projected `ReflectionProbe`s, organic puddles, alpha-transparent grime/chalk decals, mall storefronts/rolling shutters/directory/mirrors/`Act5DistantLiftDingAudio`, crimson marble/mahogany/velvet/circular backward clocks. Zero new shadowed lights (`F24: 7, F25: 7, F26: 8`).

---

## Immediate Optional Polish (Act 5)
- [ ] **F24 Cave:** Optional subtle ceiling fill/hopscotch contrast bump so stalactites read slightly more even without flashlight.
- [ ] **F25 Mall:** Optional upper food-court wall dressing (`Z=90..115`). Ideas requiring new logic (portal door loop, swapping lift indicators, lure ding lantern trigger) are intentionally NOT implemented yet.
- [ ] **F26 Red:** Boost `GiantRotundaClock_W/E` dial emission slightly (~`2.0×`) so the colossal backward clocks read vividly from the Rotunda entrance.
- [ ] **F21 Suburban:** Optional `3D-28` street props enhancement (globe lamps, picket fence, mailbox).

---

## P2 — Draw-Call & Performance Optimization Pass
- **Current measured baselines (Play Mode):**
  - `Floor_01`: `2,822` draw calls / `298,955` tris (pre-Furniture V2: `2,177 / 101,282`)
  - `Floor_02`: `2,512` draw calls / `164,270` tris
  - `Floor_03`: `3,041` draw calls / `783,368` tris
  - `Floor_04`: `3,394` draw calls / `531,832` tris (down from `1.15M` after bevel pruning)
  - `Floor_14`: `620` draw calls / `173,878` tris
  - `Floor_16`: `1,157` draw calls / `138,656` tris
  - `Floor_19`: `610` draw calls / `121,178` tris
- **Identified Root Causes:**
  1. `31+` shadow-casting `Spot` lights × `122+` shadow casters per indoor floor.
  2. `GPUResidentDrawerMode = 0` in URP `17.3.0` Forward+ (`Unity 6.3 LTS` supports GPU Resident Drawer!).
  3. Repeated submesh draws on multi-material Blender furniture (`Furn_ArchiveShelf_V2` = 9 mats × 12 copies = 108 draws before shadow passes).
- **Action Items:**
  - [ ] Profile `Floor_01` & `Floor_04` with Frame Debugger / Profiler (GPU frame time target `<= 16.6 ms` @ 1080p PC).
  - [ ] Test **GPU Resident Drawer** (`PC_RPAsset` / `UniversalRenderPipelineGlobalSettings`) in Forward+ and verify zero artifacts on `Mat_Morph_*`, glass, and `ViewmodelCamera`.
  - [ ] Enable `BatchingStatic` (`StaticBatching: 1` is already enabled in `ProjectSettings.asset`) + evaluate **Occlusion Culling** bake per floor.
  - [ ] Consider combining single-material furniture submeshes or reducing material slots on repeated `Furn_ArchiveShelf_V2` / `Furn_ServerRack_V2` if frame time spikes.
  - [ ] Audit `Texture2D` memory: remove any unused/unreferenced textures from builds so memory stays comfortably under `223.6 MB`.

---

## P3 — Commercial Licensing & Audio Blockers
- [ ] **BLOCKER (`AUD-04`) — Replace `SFX_Door` (`CC BY-NC 4.0`):** Current file (`SFX_Door_684537_raw.mp3` by PNMCarrieRailfan) is **Non-Commercial** and cannot ship commercially. Replace with a verified CC0 or CC-BY 4.0 door SFX and update [ASSET_LICENSES.md](ASSET_LICENSES.md) & [credit.md](credit.md).
- [ ] **Review `FPS_GuardArms_Flashlight` (`3D-23`, `CC BY-SA 3.0`):** BlendSwap #88445 by Giovanni Cartella (*John's Art*). ShareAlike requires derivatives/redistributed copies of this asset to carry CC BY-SA 3.0 attribution — confirm shipping acceptability or replace later with CC0/custom arms.
- [ ] **Replace Act 4 Cutscene procedural SFX placeholders** (`Act4EntranceCutscene.cs`):
  - `AUD-12` `doorCreakClip` — heavy slow steel door creak/hinge (~4.6s, CC0/CC-BY)
  - `AUD-13` `risingWindClip` — rising outdoor wind swell loop (~6s loop)
  - `AUD-14` `distantOutsideClip` — distant outdoor city/canyon air bed (~6s loop)
  - `AUD-15` `earRingClip` — soft high-pitched tinnitus ring loop (~2s loop)
- [ ] **Source UI Font (`UI-01`):** Clean grotesk/mono font (e.g., IBM Plex / Inter / Space Grotesk, OFL/commercial-safe) for crisp Frutiger Aero UI consistency.
- [ ] **Final Credits Pass:** Verify every CC-BY asset (`SFX_GasRelease`, `SFX_PowerDown`, plus any new Tier 3/4 imports) is credited in-game and in [ASSET_LICENSES.md](ASSET_LICENSES.md).

---

## P4 — Vertical Slice Polish, Build & Future Acts
- [ ] **Phase 5 Polish (`P5-01`):**
  - Final Title Screen, Pause Menu, Settings (Audio Mixer, Mouse Sensitivity, FOV, Display, `Reduce flash intensity` UI toggle), Save/Checkpoint validation.
  - Full standalone Windows `.exe` build test (verify shaders, `VolumetricHorrorFog`, `OutdoorDistanceFogController`, Act 4 cutscene, `Floor_15` bridge, and `>= 60 FPS` @ 1080p).
- [ ] **Act 5 Planning & Implementation:** Relocating elevator twist (elevator vanishes on exit and relocates to far end of map; builds on Act 4 standing switches + vast liminal exploration).
- [ ] **Post-Story (`P6-01`, deferred):** Infinite / Roguelite Mode (only after full story campaign is complete).
