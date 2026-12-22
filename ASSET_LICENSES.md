# ASSET_LICENSES.md — *All of the Lights*

Single source of truth for **commercial-release licensing** of third-party assets imported into *All of the Lights*.

**Allowed licenses:** CC0 1.0 (Public Domain), CC-BY (with attribution), MIT / permissive commercial-safe licenses, Free Unity Asset Store license.  
**Not allowed:** CC-BY-NC, CC-BY-ND, CC-BY-SA / GPL (for new imports), ripped assets, unclear licenses, or paid assets.

---

## Tier 1 — Skyline & Building Facades (Applied to `Floor_14`, `Floor_15`, `Floor_16`, `Floor_19`)

| Asset Name | Author | Source URL | License | Date Added | Verified Specs (Measured) | Local Folder | Changes Made |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Facade001` (1K PBR) | Lennart Demes (ambientCG) | https://ambientcg.com/a/Facade001 | CC0 1.0 Universal (Public Domain) | 2026-12-22 | Texture (`Color`, `NormalGL`, `Roughness`, `Metalness`), `1K` compressed mipmapped | `Assets/_Project/ThirdParty/Tier1_Skyline/AmbientCG_Facades/Facade001/` | Pruned unused files. Applied via `Mat_Skyline_Facade001.mat` (cool tint `#C2CCD6`, `URP/Lit`) on baked Kenney skyline towers. |
| `Facade006` (1K PBR) | Lennart Demes (ambientCG) | https://ambientcg.com/a/Facade006 | CC0 1.0 Universal (Public Domain) | 2026-12-22 | Texture (`Color`, `NormalGL`, `Roughness`, `Metalness`), `1K` compressed mipmapped | `Assets/_Project/ThirdParty/Tier1_Skyline/AmbientCG_Facades/Facade006/` | Pruned unused files. Applied via `Mat_Skyline_Facade006.mat` (cool tint `#B8C4D1`, `URP/Lit`) on baked Kenney skyline towers. |
| `Facade015` (1K PBR + Emission) | Lennart Demes (ambientCG) | https://ambientcg.com/a/Facade015 | CC0 1.0 Universal (Public Domain) | 2026-12-22 | Texture (`Color`, `NormalGL`, `Roughness`, `Emission`), `1K` compressed mipmapped | `Assets/_Project/ThirdParty/Tier1_Skyline/AmbientCG_Facades/Facade015/` | Pruned unused files. Shared by `Mat_Skyline_Facade015_Day.mat` (emission off on F14/F15/F16) and `Mat_Skyline_Facade015_Dusk.mat` (muted warm emission `0.55×` on F19). Combined 3-facade `Texture2D` memory: **10.01 MB**. |
| `City Kit (Commercial) 2.1` | Kenney (`www.kenney.nl`) | https://kenney.nl/assets/city-kit-commercial | CC0 1.0 Universal (Public Domain) — verified in bundled `License.txt` | 2026-12-22 | Baked **9 near** (`building-skyscraper-a..e`, `building-j/k/l/n`) + **5 far** (`low-detail-*`) static box-UV `.asset` meshes (`UploadMeshData(true)`), **35 towers/floor** (`36,322–49,186` tris/floor, shadows Off, no colliders, `BatchingStatic`) | `Assets/_Project/ThirdParty/Tier1_Skyline/Kenney_Retextured/` (source in `Kenney_CityKitCommercial/`) | **Applied live** under `Tier1_KenneySkyline_Ring` on `Floor_14`, `15`, `16`, `19`; old `Deco_City*` towers kept deactivated (`SetActive(false)`) for 1-click undo (`ApplyTier1Skyline.RevertAll()`). |
| `Downtown City MegaKit [Standard]` *(Rejected as skyline; retained for Tiers 2–4 reuse)* | Quaternius (`quaternius.com`) | https://quaternius.itch.io/downtown-city-megakit | CC0 1.0 Universal (Public Domain) — verified in bundled `License_Standard.txt` | 2026-12-22 | `Building_Large_2` (`44,786` tris), `Medium_2_001` (`25,612` tris), `Small_1` (`18,152` tris), `Prop_ACUnit` (`136` tris); 14 PNGs (`11.01 MB`, unreferenced in scenes) | `Assets/_Project/ThirdParty/Tier1_Skyline/Quaternius_DowntownCityMegaKit/` | Not used in skyline (12.8× heavier tris). Retained solely for candidate CC0 textures (`T_Concrete`, `T_Trim`, `T_RoofSlate`), `Prop_ACUnit`, and `Stairs_Rails_Metal*` in Tiers 2–4. |

---

## Tier 2 — Walls, Floors, Pavers, Moss & Tarp (`425` Material Slots Swapped, Undo Map: `AgentScripts/tier2_undo_map.json`)

| Asset Name | Author | Source URL | License | Date Added | Verified Specs (Measured) | Local Folder | Changes Made |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `precast_concrete_wall` (1K PBR) | Dimitrios Savva (Poly Haven) | https://polyhaven.com/a/precast_concrete_wall | CC0 1.0 Universal (Public Domain) | 2026-12-22 | `diff_1k` (`DXT1`, `1.36 MB`) + `nor_gl_1k` (`DXT5`, `2.71 MB`) | `Assets/_Project/ThirdParty/Tier2_Surfaces/PolyHaven/precast_concrete_wall/` | Created `Mat_T2_PrecastConcrete.mat` (scale `3.2×2.2`, tint `#BDC4CC`, bump `0.75`); swapped `Mat_Act4_Concrete` & `Mat_AbyssParapetCream` across F14–F19. |
| `concrete_floor_worn_001` (1K PBR) | Dimitrios Savva, Rico Cilliers (Poly Haven) | https://polyhaven.com/a/concrete_floor_worn_001 | CC0 1.0 Universal (Public Domain) | 2026-12-22 | `diff_1k` (`1.36 MB`) + `nor_gl_1k` (`2.71 MB`) | `Assets/_Project/ThirdParty/Tier2_Surfaces/PolyHaven/concrete_floor_worn_001/` | Created `Mat_T2_WornConcreteDark.mat` (`#737D85`) and `Mat_T2_WornConcreteWarm.mat` (`#A8B0B5`); swapped `Mat_Act4_ConcreteDark`, `Mat_Act4_FloorDark`, `Mat_Act4_ConcreteWarm`. |
| `square_tiles` (1K PBR) | Charlotte Baglioni (Poly Haven) | https://polyhaven.com/a/square_tiles | CC0 1.0 Universal (Public Domain) | 2026-12-22 | `diff_1k` (`1.36 MB`) + `nor_gl_1k` (`2.71 MB`) | `Assets/_Project/ThirdParty/Tier2_Surfaces/PolyHaven/square_tiles/` | Created `Mat_T2_SquareTilesPlaza.mat` (scale `2.6×2.6`, tint `#ADB8BF`, bump `0.78`); swapped `Mat_Act4_Floor` across F14–F19. |
| `concrete_tiles` (1K PBR) | Dimitrios Savva (Poly Haven) | https://polyhaven.com/a/concrete_tiles | CC0 1.0 Universal (Public Domain) | 2026-12-22 | `diff_1k` (`1.36 MB`) + `nor_gl_1k` (`2.71 MB`) | `Assets/_Project/ThirdParty/Tier2_Surfaces/PolyHaven/concrete_tiles/` | Created `Mat_T2_ConcreteTilesAlt.mat` (scale `2.4×2.4`, tint `#A8B2BA`, bump `0.75`); swapped `Mat_Act4_FloorWarm`. |
| `Concrete034` (1K PBR) | Lennart Demes (ambientCG) | https://ambientcg.com/a/Concrete034 | CC0 1.0 Universal (Public Domain) | 2026-12-22 | `Color` (`1024×512 DXT1`, `0.71 MB`) + `NormalGL` (`1024×512 DXT5`, `1.42 MB`) | `Assets/_Project/ThirdParty/Tier2_Surfaces/AmbientCG/Concrete034/` | Pruned unused maps. Created `Mat_T2_CleanWallAct1.mat` (`#D6DBE0`, crisp matte) on `Floor_HotelLobby` & `Floor_01`–`04`. |
| `Moss001` (512 PBR) | Lennart Demes (ambientCG) | https://ambientcg.com/a/Moss001 | CC0 1.0 Universal (Public Domain) | 2026-12-22 | Downscaled `512×512` (`DXT1` `0.36 MB` + `DXT5` `0.71 MB`) | `Assets/_Project/ThirdParty/Tier2_Surfaces/AmbientCG/Moss001/` | Pruned unused maps. Created `Mat_T2_Moss.mat` & `Mat_T2_MossDark.mat` (muted sage-olive tints); swapped Act 4 moss patches. |
| `Fabric060` (512 PBR) | Lennart Demes (ambientCG) | https://ambientcg.com/a/Fabric060 | CC0 1.0 Universal (Public Domain) | 2026-12-22 | Downscaled `512×512` (`DXT1` `0.36 MB` + `DXT5` `0.71 MB`) | `Assets/_Project/ThirdParty/Tier2_Surfaces/AmbientCG/Fabric060/` | Pruned unused maps. Created `Mat_T2_TarpOrange.mat` (muted rust-ochre `#A6623B`); swapped `Mat_Act4_TarpOrange`. |
| `Facade001` *(reused, 0 extra VRAM)* | Lennart Demes (ambientCG) | https://ambientcg.com/a/Facade001 | CC0 1.0 Universal (Public Domain) | 2026-12-22 | Shared from Tier 1 (`0 MB` extra) | `Assets/_Project/ThirdParty/Tier2_Surfaces/Materials/Mat_T2_TowerShaft_Facade001.mat` | Replaced stretched `Mat_Act4_SkylineNear` on Floor 16 `Deco_TowerW/Mid/E_Shaft`. |

---

## Tier 4 (Partial) — Original Project Furniture Makeover (Blender 5.3.1, Acts 1–3)

| Asset Name | Author | Source URL | License | Date Added | Verified Specs (Measured) | Local Folder | Changes Made |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Furniture Makeover V2 (15 FBXs: `Furn_OfficeDesk_V2`, `Furn_PC_Monitor_V2`, `Furn_ReceptionDesk_V2`, `Furn_ReceptionDesk_Compact_V2`, `Furn_LoungeBench_V2`, `Furn_LoungeSofa_V2`, `Furn_ConferenceTable_V2`, `Furn_ArchiveShelf_V2`, `Furn_ServerRack_V2`, `Furn_StorageCabinet_V2`, `Furn_TallLocker_V2`, `Furn_PantryCounter_V2`, `Furn_CatalogDesk_V2`, `Furn_PlanterBox_V2`, `Furn_HotelBed_V2`) | Internal Project (`AgentScripts/build_furniture_makeover.py` → `BlenderSource/Furniture_Makeover_V2.blend`) | Original procedural Blender 5.3.1 assets | Original / Internal (100% commercial-safe) | 2026-12-22 | **18,556** total unique tris across 15 FBXs (`408–3,116` tris each), `bake_space_transform=True` upright `(0,0,0)`, **+0.2 MB** `Texture2D` delta (reuses existing project PBR materials, zero new textures) | `Assets/_Project/Models/Furniture_V2/` (`BlenderSource/Furniture_Makeover_V2.blend`) | **53 swaps across 12 prefabs** (`Prop_OfficeDesk_OakWhite`, `Prop_PC_Monitor`, `Prop_Workstation_Full`, `Floor_HotelLobby`, `Floor_09B_FakeLobby` preserving `Mat_Morph_*`, `Floor_01`–`05`, `Floor_08`, `Floor_09`). Old meshes kept disabled; 1-click undo via `ApplyFurnitureMakeover.RevertAll()` (`AgentScripts/furniture_undo_map.json`). |

---

## Pre-Existing Project Assets (Mirrored from `credit.md` — Review Before Commercial Ship)

| Asset Name | Author | Source URL | License | Notes / Commercial Risk |
| --- | --- | --- | --- | --- |
| `FPS_GuardArms_Flashlight` (*Unity 5 - Flashlight with Hand*, BlendSwap #88445) | Giovanni Cartella (aka. John's Art) | http://www.blendswap.com/blends/view/88445 | **CC BY-SA 3.0** | ShareAlike: derivatives/redistributed copies of this asset remain CC BY-SA 3.0. |
| `SFX_Door` (`SFX_Door_684537_raw.mp3`) | PNMCarrieRailfan | https://freesound.org/people/PNMCarrieRailfan/sounds/684537/ | **CC BY-NC 4.0** | **BLOCKER for commercial release** — must be replaced with CC0/CC-BY before commercial ship. |
| `SFX_GasRelease` (`SFX_GasRelease_555745_raw.mp3`) | MGA95 | https://freesound.org/people/MGA95/sounds/555745/ | CC BY 4.0 | Keep attribution in final credits. |
| `SFX_PowerDown.wav` | duckduckpony | https://freesound.org/people/duckduckpony/sounds/187326/ | CC BY 4.0 | Keep attribution in final credits. |
| `SFX_SwitchToggle_371372`, `SFX_Flashlight_863876`, `SFX_Footsteps_830501`, `SFX_ElevatorDing`, `SFX_ElevatorRide_Loop`, `SFX_FogHiss_Loop`, `SFX_QuietOffice_Loop`, `SFX_Heartbeat_Loop` | See [credit.md](credit.md) | See [credit.md](credit.md) | CC0 | Commercial safe. |
| Cutscene placeholders (`doorCreakClip`, `risingWindClip`, `distantOutsideClip`, `earRingClip`) | Procedural runtime synthesis (`Act4EntranceCutscene.cs`) | Internal project code | Original / Internal | Temporary placeholders logged as `AUD-12`–`AUD-15` in Google Sheet pending final recorded SFX. |
