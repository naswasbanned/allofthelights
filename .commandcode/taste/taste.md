# Taste — *All of the Lights*

> Read [AGENTS.md](../../AGENTS.md) (Mandatory Patches #1–#5), [Docs/ART_BIBLE.md](../../Docs/ART_BIBLE.md), [Docs/GDD.md](../../Docs/GDD.md), and [credit.md](../../credit.md) before changing scenes, prefabs, floors, lights, UI, or player assets.

## Communication & Repo Safety
- Writes in Indonesian and expects replies in Indonesian (match the language of the user's message if they write in English). Confidence: 0.7
- Do not push to GitHub; commit locally only so the user can audit the work before it leaves the machine. Even better: wait to commit/push or update Google Sheets until the user reviews or explicitly asks. Confidence: 0.9
- Shell is **Windows PowerShell 5.1**: use `;` (never `&&` or `||`), and use PowerShell cmdlets instead of assuming POSIX tools. Confidence: 1.0
- Keep one-off Unity verification/capture scripts in `AgentScripts/` and captures in `Screenshots/` (both gitignored). Do not pollute `Assets/` with scratch files. Confidence: 1.0
- Never touch, revert, or stage unrelated dirty files in the working tree unless the user asks. Confidence: 1.0
- When adding external assets (3D models, textures, SFX), record author, source URL, and license in `credit.md` (flag restrictive licenses like `CC BY-NC`). Confidence: 0.9
- Never reveal plot twists, jumpscares, act counts, or unnumbered floor identities in UI copy, dots, or headers. Keep UI prompts minimal and diegetic/clean. Confidence: 1.0

## Project Snapshot & Architecture
- **Engine:** Unity 6.3 LTS (`6000.3.28f1`), **URP `17.3.0` Forward+**, New Input System.
- **Core Game:** Story-driven first-person psychological horror (*All of the Lights*). Player turns off every light zone switch on a floor; flipping the last switch auto-enables the flashlight (`[F]` toggle), lights up the `EXIT` sign/highlight, and triggers flood-fill fog (`FogFloodFillSystem`) advancing from wall-mounted `FogVent` props toward the persistent Elevator.
- **Primary Scene:** `Assets/_Project/Scenes/Greybox_CoreLoop.unity` (`21`-entry `FloorSequence` built procedurally by `GreyboxCoreLoopBuilder.BuildScene()`):
  - `[0]` `lobby` — Hotel Lobby (safe)
  - `[1–4]` `floor_1..floor_4` — **Act 1** (clean matte office, tutorials on F1–F2, first slow fog on F3, F4 clean reference)
  - `[5–9]` `floor_5..floor_9` — **Act 2** (weathered/uncanny escalation; F9 progressive collapse + auto-pressed `'L'`)
  - `[10]` `lobby_return` — Fake Lobby `?` (progressive brick/act morph, mannequin jumpscare, wildcard `?` elevator buttons)
  - `[11–14]` `floor_10..floor_13` — **Act 3** (locked/dramatic exit stairs breach, abyss reveal, on-foot transition into Act 4)
  - `[15–20]` `floor_14..floor_19` — **Act 4 ("The Reveal")** (open-air Portal 2 × Mirror's Edge megastructure, sunlit → industrial → golden-dawn → dusk helipad; F19 ends with false `'G'` ding & cable-snap freefall climax)
- **Active Hold-offs:** Keep **Monsters** (`DarkAggressiveMonster`) and **Narrator** held off/disabled until the user explicitly asks to re-enable them; focus on atmosphere, spatial dread, and environmental storytelling.
- **Persistent World Anchors (NEVER move these per floor):**
  - Elevator doorway: `X = -14, Z = -6`
  - Locked Exit Stairs: `X = -14, Z = -3.1`
  - Floor slabs must end at `X = -14.12m` so they never overlap persistent `CabinFloor`.
- **Key Source Locations:**
  - Floor Builders (`Assets/_Project/Scripts/Editor/`): `GreyboxCoreLoopBuilder.cs` (orchestrator + Lobby + Act 1), `Act2FloorBuilder.cs`, `Act3FloorBuilder.cs`, `Act4FloorBuilder.cs`, `ElevatorBuilder.cs`, `LightSwitchBuilder.cs`, `PropLibraryBuilder.cs`, `ArtAssetGenerator.cs`.
  - Viewmodel & Rig: `PlayerViewmodelInstaller.cs` (Editor), `PlayerViewmodelController.cs` (Runtime). Uses **BlendSwap #88445** pure-FK arms + flashlight (`Assets/_Project/Models/Player/FPS_GuardArms_Flashlight.fbx`, `AC_FPS_GuardArms.controller`: `Idle`, `FlashClick`, `Interact`, `DoorBash_Fail`, `DoorBash_Break`, `DoorSlam`).
  - Core Standards: `ArtPalette.cs` (single color source), `LightingStandards.cs` (`ApplyZeroLeakSpot`), `LightLeakAuditor.cs` (automated zero-leak audit), `FloorConfigSO.cs`, `FloorDefinitionSO.cs`, `GameLoopManager.cs`.
  - Key Environment Gameplay: `FogFloodFillSystem.cs`, `FogVent.cs`, `LightSwitch.cs`, `LightZone.cs`, `DoorController.cs`, `Floor9BrickLobbyTwist.cs`, `ExitStairsKickOpen.cs`, `AbyssCutsceneTrigger.cs`, `Floor18FalseExit.cs`.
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
- **Custom Switch Builders Must Add Interaction Pieces:** Every `LightSwitch` needs a trigger `BoxCollider` (`center=(0,0,0.01)`, `size=(0.42,0.56,0.28)`), `_switchAssets.toggleClip`, and `IndicatorShadowBias`/`IndicatorShadowNormalBias` passed to `ApplyZeroLeakSpot`.
- **Oriented Switch Posts:** Radial/angled posts (like around a circular helipad) must rotate the post to `Quaternion.LookRotation(inward, Vector3.up)` so the wide face is flush behind the switch — otherwise switches float off corners.
- **Multi-part Tilted Props Float When Offsetting in World Space:** Parent cylinders/collars/finder scopes/caps under ONE rotated pivot transform (`Tele_Arm`) and offset along `pivot.up / pivot.forward` so parts stay mathematically flush.
- **Dark Texture × Dark Tint × Linear Ambient = `#000000`:** `Concrete033_Color` is already dark slate. Keep material tint bright (`#C4CCD0`–`#CED4D8`) and give open-sky Act 4 floors bright trilight `ambientLit*` presets (while keeping `ambientDark*` deep so turning off switches still plunges the space into dread!).
- **URP Overlay Camera Stack & Screenshots:** Calling `mainCam.Render()` into a `RenderTexture` skips URP Overlay cameras (`ViewmodelCamera`). Always check hands/arms/UI via `unity cmd capture game_view --source screen --output-path ...`.
- **NaN Bloom White Flashes:** Always wrap `Mathf.PerlinNoise(...)` in `Mathf.Clamp01(...)` before passing to `Mathf.Pow(...)`.
- **`Floor18FalseExit` Final Seal:** On `count >= total`, snap both `_targetLocalPos` and `exitPortal.localPosition` to `localWaypoints[last]` before activating `sealedPanel`, so the bricked portal isn't caught mid-hall behind the player.
- **No Floating Foliage/Beacons:** Hanging vines in shattered openings require a physical steel lintel/header beam above them. Perimeter helipad strobe lights sit on grounded metal bollard housings, never raw floating cubes.
- **Stair/Catwalk Connections:** Double-check elevated catwalk slabs actually span all the way to the wall holding their switch (e.g., F17 `FloorSlab_CatwalkN` must reach `Wall_East X = 32`), with an open entry gap in glass booth dividers.
