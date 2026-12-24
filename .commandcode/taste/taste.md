# Taste — *All of the Lights*

> Read [AGENTS.md](../../AGENTS.md) (Mandatory Patches #1–#6), [Docs/ART_BIBLE.md](../../Docs/ART_BIBLE.md), [Docs/GDD.md](../../Docs/GDD.md), [ASSET_LICENSES.md](../../ASSET_LICENSES.md) (commercial licensing source of truth), and [credit.md](../../credit.md) before changing scenes, prefabs, floors, lights, UI, or player assets.

## Communication & Repo Safety
- Writes in Indonesian and expects replies in Indonesian (match the language of the user's message if they write in English). Confidence: 0.7
- Do not push to GitHub unless the user explicitly asks; keep commits local until reviewed. Same for Google Sheets updates. Confidence: 0.9
- **No Bot / External Contributors in Commits:** Never add `Co-authored-by` trailers (e.g., `CommandCodeBot` or any AI/bot identity) or external contributor credits to git commits in this repo. Keep Author & Committer solely as the repo owner. Confidence: 1.0
- Shell is **Windows PowerShell 5.1**: use `;` (never `&&` or `||`), and use PowerShell cmdlets instead of assuming POSIX tools. Confidence: 1.0
- Keep one-off Unity verification/capture scripts in `AgentScripts/` and captures in `Screenshots/` (both gitignored). Do not pollute `Assets/` with scratch files. Confidence: 1.0
- Never touch, revert, or stage unrelated dirty files in the working tree unless the user asks. Confidence: 1.0
- **Commercial Licensing Gate:** `ASSET_LICENSES.md` is the single source of truth for commercial release. Allowed: CC0, CC-BY (attributed), MIT/permissive, free Unity Asset Store. Forbidden for new imports: `CC-BY-NC`, `CC-BY-ND`, `CC-BY-SA`, GPL, ripped, unclear, or paid assets. Flag pre-existing blockers (`SFX_Door` is `CC BY-NC 4.0`, `FPS_GuardArms_Flashlight` is `CC BY-SA 3.0`). Confidence: 1.0
- Never reveal plot twists, jumpscares, act counts, or unnumbered floor identities in UI copy, dots, or headers. Keep UI prompts minimal and diegetic/clean. Confidence: 1.0

## Project Snapshot & Architecture
- **Engine:** Unity 6.3 LTS (`6000.3.28f1`), **URP `17.3.0` Forward+**, New Input System.
- **Core Game:** Story-driven first-person psychological horror (*All of the Lights*). Player turns off every light zone switch on a floor; flipping the last switch auto-enables the flashlight (`[F]` toggle), lights up the `EXIT` sign/highlight, and triggers flood-fill fog (`FogFloodFillSystem`) advancing from wall-mounted `FogVent` props toward the persistent Elevator.
- **Primary Scene:** `Assets/_Project/Scenes/Greybox_CoreLoop.unity` (`28`-entry `FloorSequence` built procedurally by `GreyboxCoreLoopBuilder.BuildScene()` + Act 5 builders):
  - `[0]` `lobby` — Hotel Lobby (safe)
  - `[1–4]` `floor_1..floor_4` — **Act 1** (clean matte office, tutorials on F1–F2, first slow fog on F3, F4 clean reference)
  - `[5–9]` `floor_5..floor_9` — **Act 2** (weathered/uncanny escalation; F9 progressive collapse + auto-pressed `'L'`)
  - `[10]` `lobby_return` — Fake Lobby `?` (progressive brick/act morph, mannequin jumpscare, wildcard `?` elevator buttons)
  - `[11–14]` `floor_10..floor_13` — **Act 3** (locked/dramatic exit stairs breach, abyss reveal, **The Watcher V2** F10 East Annex intro room 179 eyes + F11–F13 roaming, on-foot transition into Act 4)
  - `[15–20]` `floor_14..floor_19` — **Act 4 ("The Reveal")** (vast `72m–92m` liminal exploration transition, **3–5 switches** per floor, wildcard `?` elevator buttons like Act 3, sunlit → industrial → golden-dawn → dusk helipad; reached from F13 via `Act4EntranceCutscene`; F19 ends with false `'G'` ding & HD elevator fall cutscene `Act4to5TransitionCutscene` into Act 5)
  - `[21–28]` `floor_20..floor_27` — **Act 5 ("The Absurd")** (80% linear exploration / 20% button pressing, max `3` switches/floor except `F22` `1000`-switch canyon, single relocating persistent elevator, random display codes):
    - `floor_20` (`999`) — Yellow Liminal Arrival Corridor (Backrooms, `2` sw, Trace #1)
    - `floor_21` (`404`) — Green Suburban Basement Hedge Maze (`3` sw, Trace #2)
    - `floor_22` (`1000`) — The False 1,000-Switch Gallery (`1,008` physical 3D switches, `3` real master banks)
    - `floor_23` (`B-∞`) — Poolrooms Serpentine Journey (`699m` 10-chapter curved bullnose poolrooms, single Directional sun + giant pure-white windows, planar water reflections, `2` sw, Trace #3)
    - `floor_24` (`???`) — Cave Playground · Memory Tunnel (damp `Rock030` basalt cavern, ribbed red/blue crouch tubes, `Ground054` sandbox, seesaw, rusted A-frame swings, slide + ball pit, tires/balls/blocks/deflated balloons/child shoes/chalk murals, stalactites/stalagmites/moss/organic puddles, `1` sw, Trace #4, `7` shadowed lights)
    - `floor_25` (`777`) — Multi-Lift Dead Mall Promenade (glossy `Terrazzo006` atrium, `14` storefronts w/ `CorrugatedSteel005` rolling shutters & fictional backlit/dead signs, directory map, dead escalators, food court, chair fountain, `5` mirrored elevator alcoves w/ contradictory plaques & spatial phantom `Act5DistantLiftDingAudio`, `2` sw, `7` shadowed lights)
    - `floor_26` (`666`) — Endless Red Waiting Room (`Marble012` dark floor + `Fabric030` velvet runner/sofas + `Wood066` wainscoting/coffered ceiling + `Plaster007` oxblood walls + grime decals, brass/ivory contrast, `14`+`2` circular backward-ticking clocks, impossible doors, roaring neon silenced to hush, `2` sw, `8` shadowed lights)
    - `floor_27` (`000`) — Infinite Keycard Hall · Guard Camp Closer (`40m` white desk, `12` guard badges, `6` relic vitrines, `"DO NOT TURN IT OFF NEXT TIME."` wall, `1` sw)
- **Active Milestone (`2026-12-24` — Complete Act 5 Built & F24/F25/F26 Polished):**
  - `LightLeakAuditor.RunFullAudit()` PASS: **`550 lights, 1435 structural meshes & 146 switches verified (0 leaks, 0 unshadowed lights, 0 buried/floating switches, atlas=4096)`**, `consoleErrors: 0`.
  - **Latest Polish Pass (F24 Cave, F25 Mall, F26 Red):** Added 8 CC0 `1K` ambientCG PBR sets (`Assets/_Project/ThirdParty/Act5_Textures/AmbientCG_Polish/`: `Marble012`, `Fabric030`, `Wood066`, `Plaster007`, `Terrazzo006`, `CorrugatedSteel005`, `Rock030`, `Ground054`), `Act5RealmGeometryUtil.CreateTiledBox` (uniform world-scale UVs), `AddBoxReflectionProbe` (`OnAwake`, 0 ms/frame), organic curved puddle & circular clock dial meshes, alpha-transparent grime/chalk decals, `Act5DistantLiftDingAudio`, and tuned `FloorPostFilterVolume` presets (`CavePlayground`, `DeadMallPastel`, `CrimsonWaitingRoom`). Zero new real-time shadow-casting lights!
  - **Benchmarks (`1280×720`, Editor Play-free render loop):** F24 `3.45 ms` (`289.6 FPS`), F25 `3.38 ms` (`296.1 FPS`), F26 `2.95 ms` (`338.9 FPS`).
  - **Backups:** Pre-polish backups retained in `AgentScripts/Backup_Act5_Polish/` (gitignored).
  - **Tier 1 Skyline** applied (`Floor_14`, `15`, `16`, `19`): CC0 `Kenney City Kit (Commercial) 2.1` + `ambientCG Facade001/006/015`.
  - **Tier 2 Surfaces** applied (`425` slots across 11 floors): CC0 Poly Haven + ambientCG (`Mat_T2_*.mat`).
  - **Tier 3 Industrial & Small Props** applied (`92` PBR swaps + `17` Blender V2 FBXs in `Assets/_Project/Models/Props_Tier3/`).
  - **Furniture Makeover V2** applied (`53` swaps across 12 prefabs): 15 procedural Blender 5.3.1 FBXs (`Assets/_Project/Models/Furniture_V2/`).
  - **Next Queue:** Optional minor Act 5 polish (F24 ceiling bounce/thicker hopscotch, F25 upper food-court wall dressing, F26 brighter Rotunda giant clock dial emission) → **Act 6–8** story design & build (`Alt · Story & Acts` / `Alt · Floors`) → **Phase 5** (Title/Pause/Settings, `.exe` build, replace `AUD-04` `CC BY-NC 4.0` door SFX + `AUD-16..19` Watcher SFX + `UI-01` font).
- **VRAM / Texture2D Memory Budget:** Original baseline **`183.6 MB`**, hard cap **`223.6 MB` (`+40 MB` net)**. Live Play Mode usage is **`211.2 MB`** (**only `12.4 MB` headroom left!**). Reuse already-loaded PBR materials on new geometry; compress new textures to `1K` (or `512px` for minor patches) with mipmaps.
- **Active Hold-offs:** Keep **Monsters** (`DarkAggressiveMonster`) and **Narrator** held off/disabled until the user explicitly asks to re-enable them; focus on atmosphere, spatial dread, and environmental storytelling.
- **Persistent World Anchors (NEVER move these per floor):**
  - Elevator doorway: `X = -14, Z = -6`
  - Locked Exit Stairs: `X = -14, Z = -3.1`
  - Floor slabs must end at `X = -14.12m` so they never overlap persistent `CabinFloor`.
- **Key Source Locations:**
  - Floor Builders (`Assets/_Project/Scripts/Editor/`): `GreyboxCoreLoopBuilder.cs` (orchestrator + Lobby + Act 1), `Act2FloorBuilder.cs`, `Act3FloorBuilder.cs`, `Act4FloorBuilder.cs`, `Act5LevelsBuilder.cs` (`F20/F21`), `Floor23PoolroomsBuilder.cs` (`F23`), `Act5RealmGeometryUtil.cs`, `Act5RealmsPartABuilder.cs` (`F22/F24`), `Act5RealmsPartBBuilder.cs` (`F25/F26/F27` + full 8-floor Act 5 wiring), `ElevatorBuilder.cs`, `LightSwitchBuilder.cs`, `PropLibraryBuilder.cs`, `ArtAssetGenerator.cs`.
  - Act 5 Runtime Scripts (`Assets/_Project/Scripts/Runtime/Environment/`): `FloorPostFilterVolume.cs`, `Act5FakeElevator.cs`, `Act5DistantLiftDingAudio.cs`, `Act5CrimsonHushController.cs`, `Act5FluorescentAudio.cs`, `UncannyBackwardClock.cs`, `Act4to5TransitionCutscene.cs`.
  - Viewmodel & Rig: `PlayerViewmodelInstaller.cs` (Editor), `PlayerViewmodelController.cs` (Runtime). Uses **BlendSwap #88445** pure-FK arms + flashlight (`Assets/_Project/Models/Player/FPS_GuardArms_Flashlight.fbx`, `AC_FPS_GuardArms.controller`: `Idle`, `FlashClick`, `Interact`, `DoorBash_Fail`, `DoorBash_Break`, `DoorSlam`).
  - Core Standards: `ArtPalette.cs` (single color source), `LightingStandards.cs` (`ApplyZeroLeakSpot`), `LightLeakAuditor.cs` (automated zero-leak audit), `FloorConfigSO.cs`, `FloorDefinitionSO.cs`, `GameLoopManager.cs`.
  - Key Environment Gameplay: `FogFloodFillSystem.cs`, `FogVent.cs`, `OutdoorDistanceFogController.cs` (outdoor scene fog — `ExponentialSquared` on F15–F19, `Linear` near-clear `28m–108m` on F14 only; never apply distance fog indoors!), `Act4EntranceCutscene.cs` (auto-attached to `CoreLoopSystems`, `[E]`-only via `Act3AbyssTrigger.cs`, `F9` debug trigger from F13, `reduceFlashIntensity` toggle, `OpenDoorsWithDing` after recovery), `StandingFloorPulse.cs` (`Prop_StandingSwitch.prefab`), `LightSwitch.cs`, `LightZone.cs`, `DoorController.cs`, `Floor9BrickLobbyTwist.cs`, `ExitStairsKickOpen.cs`, `Floor18FalseExit.cs`.
  - Shaders: `VolumetricHorrorFog.shader` (indoor creeping flood-fill fog) + `VolumetricHorrorFogLegacy.shader` (rollback copy).
  - Third-Party & Furniture Assets: `Assets/_Project/ThirdParty/Tier1_Skyline/`, `Assets/_Project/ThirdParty/Tier2_Surfaces/`, `Assets/_Project/Models/Furniture_V2/`, `BlenderSource/Furniture_Makeover_V2.blend`.
  - UI: `CoreLoopHUD.cs`, `AeroUiSprites.cs` (dark-toned Frutiger Aero / PSP-PS3 glass — matte-gloss, minimal text, zero neon slop).
  - Persistent Custom Meshes: `Assets/_Project/Meshes/` (e.g., `Act4_SkyDomeMesh.asset`).
  - External Google Sheet Tracker: `1TLLcxsx51agfVXuEB_elTAfukkgQLy4ccwUITFQA9nc` (only update when asked or after a milestone is approved).

## Mandatory Non-Negotiable Rules (from `AGENTS.md`)
1. **Zero Light Leaks:** Every real-time light casts shadows (`Soft` or `Hard`, never `None`). Use `LightingStandards.ApplyZeroLeakSpot(...)` (`Spot`, never `Point`). Parent lights to unscaled `(1,1,1)` containers. `UniversalAdditionalLightData.usePipelineSettings = false`, `shadowBias <= 0.005f`, `shadowNormalBias <= 0.015f`, `shadowNearPlane >= 0.10f`. Structural meshes = `ShadowCastingMode.TwoSided`; translucent glass (`_Glass`) = `ShadowCastingMode.Off`. Collinear headers/sills = `+0.04m` wider and `-0.004m` thinner.
2. **Anti-Z-Fighting & Airtight Doors:** `alongZ` walls/trims `-0.004m` thinner/shorter than `alongX`; keep horizontal underside trims `>= 0.006m` below headers; keep `>= 0.005m` separation on floor decals; doors `1.335 × 2.295m` tucked `2.5cm` into `FloorSlab`, snapping to `0.0°`.
3. **Palette & Atmosphere Separation:** Use `ArtPalette` exclusively (no `Default-Material`, no ad-hoc hex colors scattered across scripts). Act 1 stays crisp & clean (`Tiles107`); reserve weathered stone/concrete (`Tiles141`, `Concrete033`) for Act 2+. `FogVent` sits strictly on solid door-free walls (`>= 2.0m` from doorways).
4. **Unique Bespoke Floor Layouts:** NEVER copy-paste the same rectangular box shell across floors. Every floor must have its own distinct footprint, corridor flow, sightlines, ceiling height, and spatial landmark.
5. **Reuse Real 3D Prefabs & Accurate Glass:** Never build cube chairs/desks/computers/mannequins — call `SpawnReusableProp(...)`, `SpawnWorkstation(...)`, `SpawnMannequin(...)`, or `BuildOfficeChair(...)` from `Assets/_Project/Prefabs/Props/`. Keep glass `_EMISSION` off and `_EnvironmentReflections = 0f` (`matteDiffuse: true`).

## Engineering Workflow (Follow This Loop Every Time)
1. **Inspect before editing:** Read the relevant builder/runtime files and existing helper signatures first. Never guess field names, method arguments, or asset paths. Check `git status` if another agent touched the repo recently.
2. **Preserve existing systems:** When rebuilding `Greybox_CoreLoop.unity`, verify you do NOT wipe out `ViewmodelRig`, `ViewmodelCamera`, `FPS_GuardArms_Flashlight`, `Main Camera` `farClipPlane`, or unrelated Act configs. (`BuildScene()` now calls `PlayerViewmodelInstaller.InstallAll()` at the end — never remove that hook.)
3. **Edit in small, clean batches:** Match repo conventions (`ArtPalette`, `LightingStandards`, `CreateBox`, `BuildAct4SwitchPost`, etc.).
4. **Stop Play Mode & Recompile:**
   - `unity cmd editor.playmode stop`
   - `unity cmd script.recompile`
   - Poll `unity cmd script recompile_status --id <id>` until `completed` and `compilationFailed: false`.
   - Fix ALL compiler errors before running builders.
5. **Rebuild & Run Automated Audits (in Edit Mode):**
   - Run builder + `LightLeakAuditor.RunFullAudit()` via `unity cmd script run --file AgentScripts/<script>.cs --entry <Type.Method> --timeout 180` (e.g., `AgentScripts/RebuildAct4V2AndAudit.cs`).
   - **Hard gate:** Must return `PASS` with `0` leaks, `0` unshadowed lights, `atlas=4096`.
   - Verify `ViewmodelRig` / `FPS_GuardArms_Flashlight` survived the rebuild (`anim=AC_FPS_GuardArms`, `flUpdOff=True`, `flRoot=Bone.003`, `fov=64`, `baseLocalPos=(0.08,-0.09,0.04)`, `intPos=(0,0.04,-0.04)`).
6. **Run Runtime Audits & Capture Screenshots (in Play Mode):**
   - `unity cmd editor.playmode start` → wait 3s.
   - Audit EVERY modified floor's switches programmatically:
     - **Unobstructed front raycast:** ray starts `pos + fwd * 0.95f`, goes `-fwd` for `0.82m` (stop *before* the wall behind it to avoid false positives!).
     - **Backing check:** ray from `pos + fwd * 0.10f` along `-fwd` for `0.45m` must hit a real wall/post collider.
     - **Ground check:** ray from `pos + fwd * 0.85f + up * 0.25f` downward for `2.2m` must hit a valid walkable floor collider.
   - Check gameplay wiring (transitions, elevator panel buttons, fog grid bounds & `FogSystem.IsActive == true`, custom twist scripts like `Floor18FalseExit`).
   - Capture multiple angles per floor into `Screenshots/` **AND** capture at least one **live Game View frame** with `unity cmd capture game_view --source screen --output-path Screenshots/<name>.png` to verify the BlendSwap hands, UI overlays, and URP camera stack.
7. **Visually inspect EVERY capture carefully:** Look for black skies, crushed-black ceilings/walls, floating switches/vines/props/beacons, milky overlapping glass, Z-fighting, blocked sightlines, upside-down gradients, flat box silhouettes, and missing hands/arms. Never claim a visual change is "done" without looking at the rendered images.
8. **Fix defects, recompile, rebuild, re-audit, re-capture:** Iterate until screenshots look genuinely cohesive and intentional.
9. **Clean exit:** Stop Play Mode, check `unity cmd console status` (`consoleErrors: 0`, `consoleWarnings: 0`), verify `git status --short`, and summarize concisely with clickable links to changed files and screenshots.

## Visual Taste & Craft Standards
- **Aesthetic:** *Clean Liminal Low-Poly + Matte PBR*, inspired by **Portal 2 × Mirror's Edge × Backrooms × dark Frutiger Aero**. Prefer matte diffuse finishes over shiny plastic so light falloff reads liminal and architectural.
- **Act Contrast:** Each act must feel radically different, never dragging one mood. In **Act 4**, every single floor should read like a different real-world megastructure/biome (overgrown sunlit canyon atrium, octagonal glass observatory, skyscraper skybridges over a chasm, cathedral turbine hall, golden-dawn colonnade, starry dusk helipad).
- **Grounded Physical Lighting:** Outdoor/open-sky areas MUST use real mounts (`LightPole`, `WallSconce`, truss-bolted `HighBayPendant`) — **NEVER** float rectangular office ceiling panels on black wires in empty sky.
- **Skylines & Atmosphere:**
  - Daytime towers = sleek pale blue-grey glass curtain walls with soft aerial haze (NOT dark boxes covered in white night dots).
  - Dusk towers = restrained lit windows (`~8–10%`), stepped setback crowns, spires with beacons, spaced/lowered enough that the starry indigo-mauve sky horizon actually frames the silhouette.
- **UI Style:** Dark-toned translucent Frutiger Aero glass (PSP/PS3 + weathered Win7 feel), crisp typography, zero neon slop, minimal words, zero spoilers.
- **First-Person Framing:** Keep the BlendSwap hands anchored lower-right (`viewmodelFov = 64`, `baseLocalPos = (0.075, -0.085, 0.035)`), with the subtle `Interact` upward lift (`interactPosOffset = (0, 0.042, -0.035)`, `interactEulerOffset = (-4.5, 0, 0)`) and zero shoulder-edge leaks. Do NOT re-run Blender hand edits unless the user explicitly asks.

## Hard-Won Gotchas (Do NOT Repeat These Bugs)
- **Scene rebuilds wipe viewmodel if unhooked:** Always ensure `GreyboxCoreLoopBuilder.BuildScene()` calls `PlayerViewmodelInstaller.InstallAll()` at the end.
- **Runtime `new Mesh()` disappears in Prefabs:** Always persist procedural meshes (like `Act4_SkyDomeMesh.asset`) via `AssetDatabase.CreateAsset(...)` before saving a prefab, otherwise `sharedMesh` serializes as `null` and renders solid black sky.
- **Flattened Cylinder = Broken `CapsuleCollider`:** `GameObject.CreatePrimitive(PrimitiveType.Cylinder)` creates a `CapsuleCollider`. For circular floors (`FloorSlab_Rotunda`, `FloorSlab_Helipad`), destroy it and add a convex `MeshCollider` pointing to `mf.sharedMesh`.
- **Custom Switch Builders Must Add Interaction Pieces & Obey Patch #6 (Anti-Embedding):** `SwitchVisual` sits `-0.052m` behind `swGo` at `1.9×` scale (faceplate back = `-0.052m`, front = `-0.0273m`). Always mount switches at **`wallSurface + 0.060m * outwardNormal`** (`gap ∈ [-0.006m, +0.025m]`, `frontClear >= +0.019m`) on a solid wall/column/post collider (never glass or railing guards!). Include trigger `BoxCollider`, `_switchAssets.toggleClip`, and `IndicatorShadowBias`/`IndicatorShadowNormalBias`. Enforced automatically by `LightLeakAuditor.RunFullAudit()`.
- **Oriented Switch Posts:** Radial/angled posts (like around a circular helipad) must rotate the post to `Quaternion.LookRotation(inward, Vector3.up)` so the wide face is flush behind the switch — otherwise switches float off corners.
- **Multi-part Tilted Props Float When Offsetting in World Space:** Parent cylinders/collars/finder scopes/caps under ONE rotated pivot transform (`Tele_Arm`) and offset along `pivot.up / pivot.forward` so parts stay mathematically flush.
- **Dark Texture × Dark Tint × Linear Ambient = `#000000`:** `Concrete033_Color` is already dark slate. Keep material tint bright (`#C4CCD0`–`#CED4D8`) and give open-sky Act 4 floors bright trilight `ambientLit*` presets (while keeping `ambientDark*` deep so turning off switches still plunges the space into dread!).
- **URP Overlay Camera Stack & Screenshots:** Calling `mainCam.Render()` into a `RenderTexture` skips URP Overlay cameras (`ViewmodelCamera`). Always check hands/arms/UI via `unity cmd capture game_view --source screen --output-path ...`.
- **NaN Bloom White Flashes:** Always wrap `Mathf.PerlinNoise(...)` in `Mathf.Clamp01(...)` before passing to `Mathf.Pow(...)`.
- **`Floor18FalseExit` Final Seal:** On `count >= total`, snap both `_targetLocalPos` and `exitPortal.localPosition` to `localWaypoints[last]` before activating `sealedPanel`, so the bricked portal isn't caught mid-hall behind the player.
- **No Floating Foliage/Beacons:** Hanging vines in shattered openings require a physical steel lintel/header beam above them. Perimeter helipad strobe lights sit on grounded metal bollard housings, never raw floating cubes.
- **Stair/Catwalk Connections:** Double-check elevated catwalk slabs actually span all the way to the wall holding their switch (e.g., F17 `FloorSlab_CatwalkN` must reach `Wall_East X = 32`), with an open entry gap in glass booth dividers.
- **Blender 5.3.1 FBX Export Gotchas:**
  - Always pass **`bake_space_transform=True`** alongside `axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL'`, otherwise Unity imports a `-90°` X root rotation that gets wiped if code sets `localRotation = Quaternion.identity`.
  - Do **NOT** use removed legacy APIs (`mesh.use_auto_smooth`) or deprecated `Material.use_nodes` in Blender 5.3+ (guard `if bpy.app.version < (5, 0, 0):`).
  - Keep bevels off repeated tiny sub-parts (archive boxes, binders, card-catalog drawers, blade faces) to avoid multiplying shadow-caster triangles across floor copies.
- **Ephemeral `unity cmd script run` & `JsonUtility`:** `JsonUtility.ToJson` silently omits `List<NestedClass>` when the class is nested inside a `static` class in ephemeral scripts — use flat `List<string>` (`"a|b|c"`) for undo maps!
- **`Floor_09B_FakeLobby` Morph Shaders:** When swapping geometry on `Floor_09B_FakeLobby` (like `ReceptionDesk`), preserve `Mat_Morph_LobbyWall` / `Mat_Morph_LobbyTrim` so the hallway morph transition stays intact.
- **Unity CLI PowerShell Quoting:** Avoid inline `script eval --code '...'` with nested double quotes in PowerShell 5.1; put scripts in `AgentScripts/<Name>.cs` and run `unity cmd script run --file AgentScripts/<Name>.cs --entry <Type.Method> --result-only`.
- **Two Separate Fog Systems (Never Stack):** Outdoor floors use `OutdoorDistanceFogController` (`RenderSettings.fog`, `Linear` near-clear on F14, `ExponentialSquared` on F15–F19, abyss planes disabled so the void blends into fog). Indoor floors (Acts 1–3, F17–F18) use `FogFloodFillSystem` + `VolumetricHorrorFog.shader` with zero distance fog.
