# TO-DO — *All of the Lights*

> **Actionable task queue for agents and contributors.**  
> Last synced: `2026-12-22` (`origin/main` `2319aa8`, `v0.9.8-env-and-furniture`).  
> Read [AGENTS.md](AGENTS.md), [PLANNING.md](PLANNING.md), [WORKFLOW.md](WORKFLOW.md), and [ASSET_LICENSES.md](ASSET_LICENSES.md) before starting any item.

---

## Hard Budgets & Guardrails (Do Not Break)
- **Zero Light Leaks:** `LightLeakAuditor.RunFullAudit()` (`AgentScripts/RunAudit.cs` → `RunAudit.Go`) MUST return `PASS` (`477 lights, 813 structural meshes, 129 switches, 0 leaks, 0 buried/floating switches, atlas=4096`) and `consoleErrors == 0`.
- **VRAM (`Texture2D`) Cap:** Baseline `183.6 MB` · Hard cap **`223.6 MB`** (`+40 MB` net) · Current live Play Mode **`211.2 MB`** (**`12.4 MB` headroom left!**). Reuse existing loaded PBR materials whenever adding geometry; keep new textures `1K` max (`512px` for minor patches), compressed + mipmapped.
- **On Hold / DUMPED (DO NOT re-enable unless user explicitly asks):**
  - **Monsters (`MON-01/02/03`)** — shelved during self-driven story & atmosphere pivot.
  - **Narrator PA** — shelved; keep core loop running cleanly without narrator voice lines.
- **Additive Prefab Rule:** When patching an existing floor prefab (e.g., adding a bridge or prop swap), edit additively via `PrefabUtility.LoadPrefabContents` — **do NOT regenerate the entire prefab**, or you will wipe Tier 1 Skyline, Tier 2 Surfaces, and Furniture V2 overrides.

---

## P0 — Immediate User Audits & Verification
- [ ] **Audit Furniture Makeover V2 live in-game** (`Assets/_Project/Models/Furniture_V2/`, `53` swaps across `12` prefabs):
  - Check `Floor_HotelLobby` (fluted reception desk + tufted bench) and **`Floor_09B_FakeLobby`** (verify `Mat_Morph_LobbyWall` / `Mat_Morph_LobbyTrim` hallway morph transition still blends cleanly).
  - Check `Floor_01` (reception, meeting table without glass cover, 42U server racks without stray cyan strips, break counter), `Floor_02` (concrete planter + moss bed, `V2_201_Bed` rotated upright `(0,0,0)` against south window wall, `V2_206_Bed`), `Floor_03` (sofa, boardroom, pantry), `Floor_04` (12 archive shelves + card catalog + switch reachability), `Floor_05` (tall lockers), `Floor_08` (inverted ceiling tables), `Floor_09` (tilted desk + clean workstation).
  - *1-click undo:* `ApplyFurnitureMakeover.RevertAll()` (`AgentScripts/furniture_undo_map.json`).
- [ ] **Verify & push `Floor_15` Shattered Observatory bridge** (currently local-only, not yet on `origin/main`): confirm steel-grating bridge + seam guard rails feel fall-safe and Tier 1 Kenney towers + Tier 2 surfaces render properly (push without bot `Co-authored-by` trailers).
- [ ] **Verify Act 4 Entrance Cutscene (`Floor_13` → `Floor_14`) in final build**: `[E]`-only trigger, `F9` debug shortcut, ~16s white-out, spawn at Exit Stairs door `(-12.2, 0.05, -3.1), yaw 90°`, `Linear` near-clear fog `28m–108m` on `Floor_14`, elevator opens with `*ding*` after recovery, `Reduce flash intensity` toggle.

---

## P1 — Tier 3 Environment Upgrade (Stop & Show Before/After)
*(Follow [WORKFLOW.md](WORKFLOW.md) licensing gate — CC0 / CC-BY / MIT / free Unity Asset Store only; record every addition in [ASSET_LICENSES.md](ASSET_LICENSES.md).)*
- [ ] **Dirty Hazard Stripe Trim:** Import CC0 `ambientCG Sign031B` (`https://ambientcg.com/a/Sign031B`, `1K` or `512px` compressed) to replace flat hazard stripes on parapets/vents/machinery.
- [ ] **Modular Steel Railings:** First test existing CC0 `Assets/_Project/ThirdParty/Tier1_Skyline/Quaternius_DowntownCityMegaKit/Exports/FBX (Unity)/Stairs_Rails_Metal*.fbx` (already in repo, `0 MB` extra texture memory if reusing project metal materials!). Fallback: Sketchfab *Metal Railing Modular* (Mark Peters, CC-BY) / Unity Asset Store *Modular Industrial Catwalk Kit [Free]* (LineKotsi) / procedural Blender 5.3 railing.
- [ ] **Industrial Grating, Metal Plates & Cranes:** Search/apply CC0 grating + worn steel materials on `Floor_16` skybridges, `Floor_17` turbine hall, `Floor_18`, `Floor_19`, and tower cranes (stay strictly `<= 223.6 MB` `Texture2D`!).
- [ ] **Small Unupgraded Props (Tier 4 leftover):**
  - Upgrade `Floor_01` `Prop_WaterCooler_Base/Jug` (simple cylinder/box placeholder).
  - Add/source high-value narrative & dressing props logged in Google Sheet `Assets` tab (`11 Needed`, `6 Partial`):
    - `3D-08` Detailed Office Door Leaf/Frame + Steel Fire Exit Push-Bar Door (`High`)
    - `3D-11` Corded Office Desk Phone (`High`)
    - `3D-12` Coffee Mug & Thermo Cup (`High` — Floor 2 warm mug detail)
    - `3D-13` Loose Desk Paper Stacks, Folders & Clipboard (`Partial` — shelf binders done)
    - `3D-14` Minimalist Desk Lamp / Lobby Reception Lamp (`Medium`)
    - `3D-16` Coat Rack & Trash Bin (`Partial` — banker boxes done)
    - `3D-17` Coffee Table & Key Rack (`Partial` — sofa & bench done)
    - `3D-18` Minimalist Potted Indoor Plant (`Partial` — concrete planter box done)
    - `3D-19` Analog Round Wall Clock (`Medium`)
    - `3D-20` Water Dispenser / Vending Machine & Yellow Wet Floor Sign (`Medium`)
    - `3D-21` Intercom Speaker Box & Recessed Ceiling Troffer Fixture (`Medium`)
    - `3D-22` Hanging Double-Sided `EXIT` Sign Housing (`Low`)
  - Note: `Quaternius_DowntownCityMegaKit` already contains `Prop_ACUnit.fbx` (`136` tris, CC0) for rooftop/industrial dressing.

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
