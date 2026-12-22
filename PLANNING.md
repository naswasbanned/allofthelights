# PLANNING — *All of the Lights*

> **Project architecture, floor map, active milestone status, budgets, and roadmap.**  
> Last synced: `2026-12-22` (`origin/main` `2319aa8`, built on `e5b85c1` / `v0.9.8-env-and-furniture`).  
> Companion docs: [AGENTS.md](AGENTS.md) · [TO-DO.md](TO-DO.md) · [WORKFLOW.md](WORKFLOW.md) · [ASSET_LICENSES.md](ASSET_LICENSES.md) · [credit.md](credit.md) · [Docs/GDD.md](Docs/GDD.md) · [Docs/ART_BIBLE.md](Docs/ART_BIBLE.md)

---

## 1. Project Identity & Stack
- **Title:** *All of the Lights* — Story-driven first-person psychological horror (liminal architecture, escalating dread, self-driven exploration).
- **Engine:** **Unity 6.3 LTS (`6000.3.28f1`)**, **URP `17.3.0` Forward+**, New Input System.
- **3D Tooling:** **Blender 5.3.1** (`blender.exe`, headless Python scripting into `BlenderSource/`).
- **Primary Scene:** `Assets/_Project/Scenes/Greybox_CoreLoop.unity` (21-entry `FloorSequence`).
- **Repository:** `https://github.com/naswasbanned/allofthelights.git` (Git LFS enabled via `.gitattributes` for `.fbx`, `.blend`, `.png`, `.jpg`, `.wav`, `.mp3`).
- **External Design Tracker:** Google Sheet `1TLLcxsx51agfVXuEB_elTAfukkgQLy4ccwUITFQA9nc` (*All Of The Lights* — tabs: `Overview`, `Roadmap`, `Floors`, `Story & Acts`, `Assets`, `Final · Acts & Floors`, `To-Update`, `Idea Dump`, plus `[DUMPED]` tabs).

---

## 2. Core Gameplay Loop & Active Pivot
- **Loop:** Player explores each floor, turns off every light zone switch (`[E]`). Flipping the **final switch** auto-enables the flashlight (`[F]` toggle), activates `EXIT` signage / through-wall highlight, and starts creeping flood-fill fog (`FogFloodFillSystem`) advancing from wall/floor `FogVent` props toward the persistent Elevator. Player escapes into the elevator cabin (safe zone) and clicks the destination button on the elevator panel (`?` wildcard buttons from Fake Lobby onward).
- **Self-Driven Atmosphere Pivot (ACTIVE):**
  - **Monsters (`MON-01/02/03`) & Narrator PA** are **DUMPED / HELD OFF** until explicitly requested.
  - All core mechanics, twists, cutscenes, fog, lighting, SFX, and architecture remain **100% active**.
- **No Spoilers Rule:** Never reveal plot twists, jumpscares, total act counts, or unnumbered floor identities in UI copy, dots, or headers.

---

## 3. Persistent World Anchors (NEVER Move Per Floor)
- **Elevator doorway:** `X = -14.0, Z = -6.0`
- **Locked Exit Stairs:** `X = -14.0, Z = -3.1`
- **Floor slabs:** Must end at `X = -14.12m` so they never overlap persistent `CabinFloor`.

---

## 4. Complete 21-Entry `FloorSequence` Map

| Index | ID | Act | Spatial Identity & Key Mechanics | Visual Pass Status |
| --- | --- | --- | --- | --- |
| `[0]` | `lobby` | Safe Intro | Hotel Lobby (0 switches, lift open, welcome transition) | Tier 2 + Furniture V2 |
| `[1]` | `floor_1` | Act 1 | Clean matte office tutorial, 2-way doors, no fog | Tier 2 + Furniture V2 |
| `[2]` | `floor_2` | Act 1 | Ring atrium loop, planter, hotel rooms (`Prop_201/206_Bed`), no fog | Tier 2 + Furniture V2 |
| `[3]` | `floor_3` | Act 1 | Boardroom/lounge/pantry, **first slow fog** | Tier 2 + Furniture V2 |
| `[4]` | `floor_4` | Act 1 | Parallel archive library stacks (12 shelves), card catalog, vault tables (clean reference floor) | Tier 2 + Furniture V2 |
| `[5]` | `floor_5` | Act 2 | Weathered office escalation, wall-facing desks, `3.44m` tall lockers | Furniture V2 (incl. desks) |
| `[6]` | `floor_6` | Act 2 | Stacked chair towers (`Prop_OfficeChair`), drag marks | Base + Chair Prefab |
| `[7]` | `floor_7` | Act 2 | Staggered shadow pillar hall, silhouettes | Base Act 2 |
| `[8]` | `floor_8` | Act 2 | Upside-down ceiling boardroom anomaly (`CeilingBoardTable` inverted @ `Y=3.20`) | Furniture V2 |
| `[9]` | `floor_9` | Act 2 | 3-zone progressive collapse, tilted desk, clean workstation, auto-`'L'` | Furniture V2 |
| `[10]` | `lobby_return` | Transition | Fake Lobby `?`: progressive walk-morph to brick/act transition (`Mat_Morph_*`), mannequin jumpscare, wildcard `?` buttons | Furniture V2 (`Mat_Morph_*` preserved) |
| `[11–14]` | `floor_10..13` | Act 3 | Boarded shortcuts, mannequins, dramatic Exit Stairs breach & abyss reveal; **`Floor_13` ends with `[E]`-only `Act4EntranceCutscene`** | Desk V2 on F10/F11 |
| `[15]` | `floor_14` | Act 4 | Sunlit canyon atrium; spawns at Exit Stairs door `(-12.2, 0.05, -3.1), yaw 90°`; **`Linear` near-clear fog `28m–108m`**; lift opens w/ `*ding*` post-cutscene | Tier 1 Skyline + Tier 2 |
| `[16]` | `floor_15` | Act 4 | Shattered Observatory rotunda, `MeshCollider` circular floor, additive steel-grating seam bridge *(local-only, pending push)* | Tier 1 Skyline + Tier 2 |
| `[17]` | `floor_16` | Act 4 | Vertigo skybridges & cranes (`Deco_Tower*Shaft` w/ `Facade001`, tarp w/ `Fabric060`, mast extensions) | Tier 1 Skyline + Tier 2 |
| `[18]` | `floor_17` | Act 4 | Cathedral turbine hall (indoor volumetric flood-fill fog) | Tier 2 + Fog |
| `[19]` | `floor_18` | Act 4 | Golden-dawn colonnade + `Floor18FalseExit` snapping bricked portal | Tier 2 + Fog |
| `[20]` | `floor_19` | Act 4 | Starry dusk helipad + bridge + false `'G'` ding & cable-snap freefall climax | Tier 1 Skyline + Tier 2 |
| *(Next)* | *Act 5* | Act 5 | Relocating elevator (vanishes on exit → moves to far end of map; builds on Act 4 standing switches & vast exploration) | Planned |

---

## 5. Key Repository & Codebase Map

| Domain | Key Files / Folders |
| --- | --- |
| **Mandatory Rules & Knowledge** | [AGENTS.md](AGENTS.md) (Patches #1–#6), [.commandcode/taste/taste.md](.commandcode/taste/taste.md), [ASSET_LICENSES.md](ASSET_LICENSES.md), [credit.md](credit.md) |
| **Floor Builders (Editor)** | `Assets/_Project/Scripts/Editor/` — `GreyboxCoreLoopBuilder.cs`, `Act2FloorBuilder.cs`, `Act3FloorBuilder.cs`, `Act4FloorBuilder.cs`, `ElevatorBuilder.cs`, `LightSwitchBuilder.cs`, `StandingSwitchBuilder.cs`, `PropLibraryBuilder.cs`, `ArtAssetGenerator.cs`, `Act4BlenderKitBuilder.cs`, `LightLeakAuditor.cs` |
| **Core Runtime** | `Assets/_Project/Scripts/Runtime/Core/` — `ArtPalette.cs`, `LightingStandards.cs`, `FloorDefinitionSO.cs`, `FloorConfigSO.cs`, `GameLoopManager.cs`, `OutdoorDistanceFogController.cs` |
| **Environment Gameplay** | `Assets/_Project/Scripts/Runtime/Environment/` — `LightSwitch.cs`, `LightZone.cs`, `DoorController.cs`, `Floor9BrickLobbyTwist.cs`, `ExitStairsKickOpen.cs`, `Act3AbyssTrigger.cs`, `Act4EntranceCutscene.cs`, `Floor18FalseExit.cs`, `StandingFloorPulse.cs` |
| **Fog Systems** | `Assets/_Project/Scripts/Runtime/Fog/` (`FogFloodFillSystem.cs`, `FogVent.cs`) + `Assets/_Project/Shaders/` (`VolumetricHorrorFog.shader`, `VolumetricHorrorFogLegacy.shader` rollback) |
| **Elevator & Player Viewmodel** | `ElevatorController.cs` (`OpenDoorsWithDing`), `PlayerViewmodelController.cs` (`SetSunShieldPose`), `PlayerViewmodelInstaller.cs`, **BlendSwap #88445** pure-FK arms (`FPS_GuardArms_Flashlight.fbx`, `AC_FPS_GuardArms.controller`) |
| **UI** | `CoreLoopHUD.cs`, `AeroUiSprites.cs` (dark-toned Frutiger Aero / PSP-PS3 matte-glass, minimal words, zero spoilers) |
| **Reusable Prop Prefabs** | `Assets/_Project/Prefabs/Props/` — `Prop_OfficeDesk_OakWhite`, `Prop_PC_Monitor`, `Prop_OfficeChair`, `Prop_PC_Keyboard`, `Prop_PC_Mouse`, `Prop_PC_Tower`, `Prop_Workstation_Full`, `Prop_Mannequin_01..03`, `Prop_StandingSwitch` |
| **Third-Party Upgrades** | `Assets/_Project/ThirdParty/Tier1_Skyline/` (Kenney Commercial 2.1 retextured + ambientCG `Facade001/006/015`; Quaternius Downtown MegaKit retained unreferenced for Tier 3 rails/AC units), `Assets/_Project/ThirdParty/Tier2_Surfaces/` (Poly Haven + ambientCG) |
| **Blender Source & Furniture V2** | `BlenderSource/Furniture_Makeover_V2.blend` → `Assets/_Project/Models/Furniture_V2/` (15 FBXs, `18,556` unique tris); `BlenderSource/Act4_Essentials.blend`, `build_act4_models.py`, `build_clean_hand.py` |
| **Scratch & Captures (Gitignored)** | `AgentScripts/` (one-off C#/Python runners + undo JSON maps), `Screenshots/` (live verification PNGs) |

---

## 6. Two-System Fog Architecture (Never Stack)
1. **Outdoor Distance Fog (`OutdoorDistanceFogController.cs`):**
   - Uses URP scene fog (`RenderSettings.fog`) synced to time-of-day sky horizon + ambient + reflections, `125 m` far clip.
   - `ExponentialSquared` on `Floor_15`, `16`, `19`; **`Linear` near-clear (`28m–108m`)** on **`Floor_14`** only so player spawn feels crisp after the blinding cutscene.
   - Abyss layers/planes are **disabled** so looking down fades smoothly into fog only.
2. **Indoor Creeping Horror Fog (`FogFloodFillSystem.cs` + `VolumetricHorrorFog.shader`):**
   - Used on indoor floors (Acts 1–3, `Floor_17`, `Floor_18`). Distance fog MUST stay off indoors.
   - `VolumetricHorrorFogLegacy.shader` + `Mat_HorrorFogCell_Legacy.mat` are retained as rollback.

---

## 7. Art Direction, Budgets & Commercial Rules
- **Style:** *Clean Liminal Low-Poly + Matte PBR* — *Control* × *Severance* × *Mirror's Edge* × *Portal 2* × dark Frutiger Aero. Crisp matte Act 1 (`Tiles107`, `Concrete034`); weathered Act 2+ (`Tiles141`, `Concrete033`); varied megastructures in Act 4.
- **VRAM Budget (`Texture2D`):** Baseline `183.6 MB` → Tier 1 `190.5 MB` → Tier 2 `211.0 MB` → Furniture V2 **`211.2 MB`** (hard cap **`223.6 MB`**, `12.4 MB` remaining).
- **Commercial License Policy ([ASSET_LICENSES.md](ASSET_LICENSES.md)):**
  - **Allowed:** CC0 1.0, CC-BY (with attribution), MIT/permissive, free Unity Asset Store.
  - **Forbidden for new imports:** `CC-BY-NC`, `CC-BY-ND`, `CC-BY-SA` / GPL, ripped, unclear, or paid assets.
  - **Known pre-existing flags:** `SFX_Door` (`CC BY-NC 4.0`, **commercial blocker**), `FPS_GuardArms_Flashlight` (`CC BY-SA 3.0`, review before ship).

---

## 8. Reversible Upgrade History (Undo Maps)
| Tier / Pass | Scope | Undo Mechanism |
| --- | --- | --- |
| **Tier 1 Skyline** | `35` Kenney towers/floor on `Floor_14`, `15`, `16`, `19` (`Deco_City*` deactivated) | `AgentScripts/ApplyTier1Skyline.cs` (`RevertAll()`) |
| **Tier 2 Surfaces** | `425` material slots across 11 floors (`Mat_T2_*.mat`) | `AgentScripts/ApplyTier2Surfaces.cs` (`RevertAll()`, reads `AgentScripts/tier2_undo_map.json`) |
| **Furniture V2** | `53` swaps across 12 prefabs (old renderers disabled, colliders kept) | `AgentScripts/ApplyFurnitureMakeover.cs` (`RevertAll()`, reads `AgentScripts/furniture_undo_map.json`) |

---

## 9. Milestone Roadmap Summary
| Phase | Status | Tag / Notes |
| --- | --- | --- |
| **P0** Environment & Repo Baseline | `DONE` | `bf30a89` |
| **P1** Core Loop Prototype (FPS, switches, doors, fog, elevator) | `DONE` | `v0.1` → `v0.3` |
| **P2** Art Bible, Zero-Light-Leak Auditor & Matte PBR | `DONE` | `v0.3-act1-rev3` |
| **P3** Multi-Floor Flow + Preview Tool + Act 1–2 Complete | `DONE` | `v0.4-act2-pbr` |
| **P4-02** Monster AI System | `DUMPED` | Shelved per self-driven pivot |
| **P4-03** Act 4 "The Reveal" Overhaul (`F14–F19`) | `DONE` | `v0.9.7-act4-overhaul` |
| **P4-04** Act 4 Cutscene, Outdoor Fog, Tier 1–2 Assets & Blender Furniture V2 | `DONE` | `e5b85c1` / `v0.9.8-env-and-furniture` |
| **Tier 3 / Perf** Hazard trims, railings, grating, draw-call optimization | `NEXT` | See [TO-DO.md](TO-DO.md) P1 & P2 |
| **P5** Vertical Slice Polish, Menus, Real SFX Swap, `.exe` Build | `TODO` | After Tier 3 & commercial blocker fix |
| **P6** Act 5+ Campaign → Post-Story Infinite Mode | `TODO` | Deferred until story campaign completes |
