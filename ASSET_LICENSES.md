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

## Tier 3 — Industrial Hazard Stripes, Walkway Grating, Crane Plates & Props (`92` Material Slots Swapped, Undo Map: `AgentScripts/tier3_undo_map.json`)

| Asset Name | Author | Source URL | License | Date Added | Verified Specs (Measured) | Local Folder | Changes Made |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Sign031B` (512px PBR) | Lennart Demes (ambientCG) | https://ambientcg.com/a/Sign031B | CC0 1.0 Universal (Public Domain) | 2026-12-22 | `Color` + `NormalGL` downscaled `512×512` compressed mipmapped | `Assets/_Project/ThirdParty/Tier3_Industrial/AmbientCG/Sign031B/` | Pruned unused maps. Applied via `Mat_T3_Hazard_Sign031B.mat` (scale `3.0×0.45`, bump `0.85`); swapped `Mat_Act4_Hazard` across F14–F19 incl. `Floor_15` bridge. |
| `MetalWalkway001` (512px PBR) | Lennart Demes (ambientCG) | https://ambientcg.com/a/MetalWalkway001 | CC0 1.0 Universal (Public Domain) | 2026-12-22 | `Color` + `NormalGL` downscaled `512×512` compressed mipmapped | `Assets/_Project/ThirdParty/Tier3_Industrial/AmbientCG/MetalWalkway001/` | Pruned unused maps. Applied via `Mat_T3_Grating_MetalWalkway001.mat` (scale `2.8×2.8`, bump `0.95`, metallic `0.55`); swapped `Mat_Act4_Grating` on `Floor_15` bridge, `Floor_16` skybridges & `Floor_17` catwalk. |
| `MetalPlates008` (512px PBR) | Lennart Demes (ambientCG) | https://ambientcg.com/a/MetalPlates008 | CC0 1.0 Universal (Public Domain) | 2026-12-22 | `Color` + `NormalGL` downscaled `512×512` compressed mipmapped | `Assets/_Project/ThirdParty/Tier3_Industrial/AmbientCG/MetalPlates008/` | Pruned unused maps. Applied via `Mat_T3_CraneYellow_MetalPlates008.mat` (weathered amber `#D9A12B`, bump `0.85`); swapped `Mat_Act4_CraneYellow` across Act 4 cranes. |
| Tier 3/4 Small Props Pack (17 FBXs: `Prop_WaterCooler_V2`, `Prop_CoffeeMug_V2`, `Prop_PaperStack_V2`, `Prop_TrashBin_V2`, `Prop_WallClock_V2`, `Prop_ACUnit_V2`, `Prop_Padlock_V2`, `Prop_PushBar_V2`, `Prop_DeskPhone_V2`, `Prop_Clipboard_V2`, `Prop_DeskLamp_V2`, `Prop_CoatRack_V2`, `Prop_CoffeeTable_V2`, `Prop_KeyRack_V2`, `Prop_PottedPlant_V2`, `Prop_WetFloorSign_V2`, `Prop_IntercomSpeaker_V2`) | Internal Project (`AgentScripts/build_tier3_props.py`, `build_ac_unit.py`, `build_remaining_small_props.py` → `BlenderSource/Props_Tier3_V2.blend`, `Props_Small_V2.blend`) | Original procedural Blender 5.3.1 assets | Original / Internal (100% commercial-safe) | 2026-12-22 | **4,864** total unique tris (`36–976` tris each), `bake_space_transform=True` upright `(0,0,0)`, **+0.0 MB** extra VRAM (reuses existing project PBR materials) | `Assets/_Project/Models/Props_Tier3/` | Installed across Lobby, F1–F4, F6–F7, F10–F13 (incl. 6 `Prop_Padlock_V2` on `Floor_11` cage gates, push-bars on `LockedExitStairs`, rooftop `Prop_ACUnit_V2` on F16/F19). Combined Tier 3 VRAM: **`219.78 / 223.60 MB`** cap. |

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
| Cutscene placeholders (`doorCreakClip`, `risingWindClip`, `distantOutsideClip`, `earRingClip`) | Procedural runtime synthesis (`Act4EntranceCutscene.cs`) | Internal project code | Original / Internal | **REPLACED (2026-12-23)** by verified CC0 1.0 Freesound recordings (`AUD-12`–`AUD-15`) listed below; procedural code remains solely as inactive null-safety fallback. |
| `The Watcher` 2D Almond-Eye System (`WatcherEye2D.shader`, `WatcherEye2D_Sclera.png`, `WatcherEye2D_Iris.png`) | Internal Project (`AgentScripts/generate_watcher_2d.py`) | Original procedural 2D textures & custom URP HLSL shader | Original / Internal (100% commercial-safe) | Replaces previous 3D sphere model on `WatcherEyeUnit.prefab`; `512×256` + `256×256` compressed, zero lights/shadows/colliders, Play Mode VRAM **`219.07 / 223.60 MB`**. *(Original user-supplied `Unity_TheWatcher_Entity.zip` files retained unused on disk.)* |
| Watcher audio placeholders (`WatcherBreathClip`, `WatcherSpiralCueClip`) | Procedural runtime synthesis (`ProceduralAudioBank.cs`) | Internal project code | Original / Internal | Temporary placeholders logged as `AUD-16`–`AUD-17` in Google Sheet (`Assets!A52:F53`) with Freesound search keywords pending final SFX. |
| Act 4→5 Transition Scroll Strip (`Assets/_Project/Cutscenes/Act4to5/*.png`, `Resources/Cutscenes/Act4to5/Act4to5_MainStrip.png`, `Act4to5_ParallaxStrip.png`) | Internal Project (`Act4to5StripCaptureTool.cs`, `Act4to5StripBuilder.cs`) | Original in-engine captures | Original / Internal (100% commercial-safe) | 16 eye-level `640×360` captures (Acts 1–4, zero UI/hands/flashlight) stitched reverse-order into compressed `512×4096` + `256×1024` mipmapped strips (~1.5 MB VRAM, loaded/unloaded strictly during cutscene). |
| Act 5 Floor 1 Yellow Corridor Textures (`Act5_YellowCarpet_Color.png`, `Act5_YellowWallpaper_Color.png`, `Act5_YellowCeiling_Color.png`) | Internal Project (recolored from pre-existing CC0 `Carpet012`, `Plaster002`, `OfficeCeiling001`) | Derived via `Act4to5StripBuilder.cs` | CC0 1.0 Universal (derived) | Zero new third-party downloads; luminance-mapped damp ochre-yellow carpet, pale faded yellow wallpaper & olive acoustic tiles; normal maps reused from existing `Carpet012`, `Plaster002`, `OfficeCeiling001`. |
| Act 4→5 & Act 5 audio placeholders (`AUD-20`–`AUD-25`) | Procedural runtime synthesis (`ProceduralAudioBank.cs`) | Internal project code | Original / Internal | **REPLACED (2026-12-23)** by verified CC0 1.0 Freesound recordings listed below; procedural code remains solely as inactive null-safety fallback. |

---

## Act 4→5 Transition & Act 5 CC0 Audio Assets (Added 2026-12-23 — Commercial-Safe)

| Asset File | ID | Author | Source URL | License | Duration / Size | Replaces |
| --- | --- | --- | --- | --- | --- | --- |
| `SFX_Act4to5_DoorSlam_570004.mp3` | `AUD-20` | Sheyvan | https://freesound.org/people/Sheyvan/sounds/570004/ | CC0 1.0 Universal (Public Domain) | `6.94s` / `145 KB` | `ElevatorSlamCrackClip` |
| `SFX_Act4to5_CableCreak_861827.mp3` | `AUD-21` | qubodup | https://freesound.org/people/qubodup/sounds/861827/ | CC0 1.0 Universal (Public Domain) | `2.67s` / `66 KB` | `CableCreakLoopClip` |
| `SFX_Act4to5_WindRoar_875997.mp3` | `AUD-22` | SignatureSoundsOrg | https://freesound.org/people/SignatureSoundsOrg/sounds/875997/ | CC0 1.0 Universal (Public Domain) | `40.95s` / `918 KB` | `ShaftWindRoarLoopClip` |
| `SFX_Act4to5_FallImpact_673424.mp3` | `AUD-23` | courtneyeck | https://freesound.org/people/courtneyeck/sounds/673424/ | CC0 1.0 Universal (Public Domain) | `2.05s` / `40 KB` | `FallImpactThudClip` |
| `SFX_Act4to5_WakeBreath_808406.mp3` | `AUD-24` | crackedlilith | https://freesound.org/people/crackedlilith/sounds/808406/ | CC0 1.0 Universal (Public Domain) | `16.45s` / `381 KB` | `WakeUpBreathClip` |
| `SFX_Act4to5_EarRing_456698.mp3` | `AUD-15` | deleted_user_9482149 | https://freesound.org/people/deleted_user_9482149/sounds/456698/ | CC0 1.0 Universal (Public Domain) | `12.00s` / `241 KB` | `EarRingLoopClip` |
| `SFX_ElevatorDoorSlide_843022.mp3` | `AUD-31` | LukaCafuka | https://freesound.org/people/LukaCafuka/sounds/843022/ | CC0 1.0 Universal (Public Domain) | `6.02s` / `142 KB` | `ProceduralAudioBank._elevatorDoorsClip` |
| `SFX_Act5_FluorescentHum_119838.mp3` | `AUD-25` | kbnevel | https://freesound.org/people/kbnevel/sounds/119838/ | CC0 1.0 Universal (Public Domain) | `11.90s` / `277 KB` | `FluorescentHumLoopClip` |

---

## Boosted Act 4→5, Act 3→4 Cutscene & Surface Footstep CC0 Audio Assets (Added 2026-12-23 — Commercial-Safe)

| Asset File | ID | Author | Source URL | License | Duration / Size | Purpose / Replaces |
| --- | --- | --- | --- | --- | --- | --- |
| `SFX_Act4to5_MetalSqueak_742598.mp3` | `AUD-21` | xkeril | https://freesound.org/people/xkeril/sounds/742598/ | CC0 1.0 Universal (Public Domain) | `11.26s` / `262 KB` | Upgraded `CableCreakLoopClip` (stronger metallic squeak; supersedes `861827`) |
| `SFX_Act4to5_ExtremeWind_334452.mp3` | `AUD-22` | j0rd4nkzf | https://freesound.org/people/j0rd4nkzf/sounds/334452/ | CC0 1.0 Universal (Public Domain) | `15.44s` / `374 KB` | Upgraded `ShaftWindRoarLoopClip` (stronger rushing wind; supersedes `875997`) |
| `SFX_Act4to5_FallWhoosh_730959.mp3` | `AUD-32` | SoundBiterSFX | https://freesound.org/people/SoundBiterSFX/sounds/730959/ | CC0 1.0 Universal (Public Domain) | `26.58s` / `604 KB` | Act 4→5 fast-fall heavy whoosh layer (`fallWhooshLoopClip`) |
| `SFX_Act4to5_ElevRail_531791.mp3` | `AUD-33` | conath | https://freesound.org/people/conath/sounds/531791/ | CC0 1.0 Universal (Public Domain) | `20.79s` / `480 KB` | Act 4→5 elevator shaft rail & descent loop (`elevRailLoopClip`) |
| `SFX_Act4to5_RailScrape_385939.mp3` | `AUD-34` | Pól | https://freesound.org/people/P%C3%B3l/sounds/385939/ | CC0 1.0 Universal (Public Domain) | `4.25s` / `97 KB` | Act 4→5 metallic rail scrape one-shot (`railScrapeClip`) |
| `SFX_Step_Carpet_371018.mp3` | `AUD-29` | theshuggie | https://freesound.org/people/theshuggie/sounds/371018/ | CC0 1.0 Universal (Public Domain) | `4.44s` / `76 KB` | `FootstepSurface.Carpet` (Backrooms / carpet floors, auto-sliced) |
| `SFX_Step_Concrete_455056.mp3` | `AUD-29` | audioninja001 | https://freesound.org/people/audioninja001/sounds/455056/ | CC0 1.0 Universal (Public Domain) | `39.64s` / `965 KB` | `FootstepSurface.Concrete` (concrete/asphalt/pavers, auto-sliced) |
| `SFX_Step_Grass_521587.mp3` | `AUD-29` | Fission9 | https://freesound.org/people/Fission9/sounds/521587/ | CC0 1.0 Universal (Public Domain) | `4.35s` / `78 KB` | `FootstepSurface.Grass` (Suburban lawn/hedge turf, auto-sliced) |
| `SFX_Step_Wood_536770.mp3` | `AUD-29` | doctorphil | https://freesound.org/people/doctorphil/sounds/536770/ | CC0 1.0 Universal (Public Domain) | `43.11s` / `1003 KB` | `FootstepSurface.Wood` (wooden stairs/floors/desks, auto-sliced) |
| `SFX_Step_Water_861369.mp3` | `AUD-28` | ChristopherJngs | https://freesound.org/people/ChristopherJngs/sounds/861369/ | CC0 1.0 Universal (Public Domain) | `8.87s` / `221 KB` | `FootstepSurface.Water` (Poolrooms shallow water wading, auto-sliced) |
| `SFX_Step_Metal_698697.mp3` | `AUD-29` | IENBA | https://freesound.org/people/IENBA/sounds/698697/ | CC0 1.0 Universal (Public Domain) | `10.31s` / `233 KB` | `FootstepSurface.Metal` (elevator/grating/catwalks, auto-sliced) |
| `SFX_Act3to4_DoorCreak_402459.mp3` | `AUD-12` | LampEight | https://freesound.org/people/LampEight/sounds/402459/ | CC0 1.0 Universal (Public Domain) | `19.99s` / `484 KB` | Act 3→4 `doorCreakClip` (replaces procedural placeholder) |
| `SFX_Act3to4_WindSwell_390740.mp3` | `AUD-13` | FunWithSound | https://freesound.org/people/FunWithSound/sounds/390740/ | CC0 1.0 Universal (Public Domain) | `85.68s` / `1585 KB` | Act 3→4 `risingWindClip` (replaces procedural placeholder) |
| `SFX_Act3to4_DistantCity_475867.mp3` | `AUD-14` | rionka | https://freesound.org/people/rionka/sounds/475867/ | CC0 1.0 Universal (Public Domain) | `32.60s` / `749 KB` | Act 3→4 `distantOutsideClip` (replaces procedural placeholder) |
| `SFX_Step_Water_619849.mp3` | `AUD-28` | EminYILDIRIM | https://freesound.org/people/EminYILDIRIM/sounds/619849/ | **CC BY 4.0** (attribution required) | `9.00s` / `171 KB` | Poolrooms `FootstepSurface.Water` (strictly first 3 steps auto-sliced; supersedes `861369`) |
| `SFX_Act5_WarehouseVent_671456.mp3` | `AUD-26` | jamesdrake89 | https://freesound.org/people/jamesdrake89/sounds/671456/ | CC0 1.0 Universal (Public Domain) | `34.32s` / `786 KB` | Act 5 Floor 21 (Suburban Warehouse) ambient ventilation hum loop |
| `SFX_Act5_PoolWaterLap_817173.mp3` | `AUD-27` | craigsmith | https://freesound.org/people/craigsmith/sounds/817173/ | CC0 1.0 Universal (Public Domain) | `62.10s` / `1361 KB` | Act 5 Floor 23 (Poolrooms) ambient echoing water lapping loop |

---

## Act 5 Visual Enhancement PBR Textures & Custom Shader (Added 2026-12-23 — Commercial-Safe)

| Asset Name | ID | Author | Source URL | License | Local Folder | Usage |
| --- | --- | --- | --- | --- | --- | --- |
| `Tiles036` (1K PBR) | `TEX-09` | Lennart Demes (ambientCG) | https://ambientcg.com/a/Tiles036 | CC0 1.0 Universal (Public Domain) | `Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/Tiles036/` | Shiny white ceramic mosaic tile for `Floor_23_Poolrooms` (`Mat_Pool_WhiteTile`, `Mat_Pool_FloorTile`) |
| `WoodSiding009` (1K PBR) | `TEX-07` | Lennart Demes (ambientCG) | https://ambientcg.com/a/WoodSiding009 | CC0 1.0 Universal (Public Domain) | `Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/WoodSiding009/` | Clapboard house siding for `Floor_21_Suburban` (`Mat_Sub_HouseCream/Sage/Blue`) |
| `RoofingTiles012A` (1K PBR) | `TEX-07` | Lennart Demes (ambientCG) | https://ambientcg.com/a/RoofingTiles012A | CC0 1.0 Universal (Public Domain) | `Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/RoofingTiles012A/` | Roof shingles for `Floor_21_Suburban` (`Mat_Sub_Roof`) |
| `Grass004` (1K PBR) | `TEX-08` | Lennart Demes (ambientCG) | https://ambientcg.com/a/Grass004 | CC0 1.0 Universal (Public Domain) | `Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/Grass004/` | Astroturf lawn & hedge foliage for `Floor_21_Suburban` (`Mat_Sub_Astroturf/Hedge/HedgeTop`) |
| `PoolroomsWater.shader` | `SHD-01` | Internal Project (`Assets/_Project/Shaders/PoolroomsWater.shader`) | Original URP HLSL shader | Original / Internal (100% commercial-safe) | `Assets/_Project/Shaders/` | Scene-depth Beer-Lambert teal absorption, calm micro-ripples, refraction, Fresnel ReflectionProbe sheen & Calinou CC0 caustics |
| `PoolroomsMosaicTile.shader` | `SHD-02` | Internal Project (`Assets/_Project/Shaders/PoolroomsMosaicTile.shader`) | Original URP HLSL shader | Original / Internal (100% commercial-safe) | `Assets/_Project/Shaders/` | World-space triplanar + seamless cylindrical column ivory square ceramic mosaic with thin grey-green grout & animated wall caustic bounce |
| `PoolroomsLightShaft.shader` | `SHD-03` | Internal Project (`Assets/_Project/Shaders/PoolroomsLightShaft.shader`) | Original URP HLSL shader | Original / Internal (100% commercial-safe) | `Assets/_Project/Shaders/` | Soft additive volumetric dust light shafts streaming from Floor 23 East clerestory opening |
| `Poolrooms_CloudSunCookie.png` | `TEX-12` | Internal Project (`PoolroomsProceduralGeometry.cs`) | Original procedural grayscale cookie | Original / Internal (100% commercial-safe) | `Assets/_Project/Materials/Act5/` | Seamless `512×512` dappled cloud-shadow cookie for Act 5 Floor 23 Directional sunlight (`Poolrooms_SunDir`) |
| `Caustic textures` (`caust00.png`) | `TEX-10` | Calinou (OpenGameArt) | https://opengameart.org/content/caustic-textures | CC0 1.0 Universal (Public Domain) | `Assets/_Project/ThirdParty/Poolroom_CC0/Caustics/` | Seamless scrolling caustic map for Poolrooms water floor & wall/column bounce *(leeor_net explicitly excluded!)* |
| `Pool Ladder` (`PoolLadder.obj`) | `3D-29` | plaggy (OpenGameArt) | https://opengameart.org/node/49893 | CC0 1.0 Universal (Public Domain) | `Assets/_Project/ThirdParty/Poolroom_CC0/Ladder/` | Scaled & rim-mounted curved pool ladder in Zone 2 with `Metal011` brushed stainless steel |
| `Metal011` (1K PBR) | `TEX-11` | Lennart Demes (ambientCG) | https://ambientcg.com/a/Metal011 | CC0 1.0 Universal (Public Domain) | `Assets/_Project/ThirdParty/Poolroom_CC0/Metal011/` | Brushed stainless steel material (`Mat_Pool_LadderSteel.mat`) on Poolrooms ladders |
