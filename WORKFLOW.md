# WORKFLOW — *All of the Lights*

> **Mandatory engineering playbook, agent skills, tooling commands, and hard-won gotchas.**  
> Every AI agent or contributor modifying scenes, prefabs, floors, lights, shaders, UI, or Blender assets MUST follow this loop.  
> Always read [AGENTS.md](AGENTS.md) first. Companion docs: [PLANNING.md](PLANNING.md) · [TO-DO.md](TO-DO.md) · [ASSET_LICENSES.md](ASSET_LICENSES.md).

---

## 1. Environment & Shell Rules
- **OS & Shell:** Windows — **PowerShell 5.1** (NOT bash, NOT pwsh 7+).
  - Chain dependent commands with `;` and check `$LASTEXITCODE` / `$?` — **never** use `&&` or `||`.
  - Use PowerShell cmdlets (`Get-ChildItem`, `Get-Content`, `Select-String`, `Remove-Item`) rather than assuming POSIX flags (`head -n`, `tail -n`, `rm -rf`, `grep`).
- **Unity Editor CLI:** `unity` (`C:\Users\NAS\AppData\Local\Unity\bin\unity.exe`), connected to live Editor (`6000.3.28f1`, port `7800`).
- **Blender:** `blender` (`C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`, **Blender 5.3.1**).
- **Scratch Discipline:**
  - One-off C# / Python runners & undo JSON maps → **`AgentScripts/`** (gitignored — never pollute `Assets/`!).
  - Verification screenshots → **`Screenshots/`** (gitignored).
  - Never commit `**/__pycache__/`, `AgentScripts/`, `Screenshots/`, or unrelated dirty files (e.g. `ProjectSettings/UnityConnectSettings.asset`).

---

## 2. Standard 9-Step Engineering Loop

```text
1. Inspect  →  2. Edit/Build (Additive!)  →  3. Recompile  →  4. LightLeakAuditor (PASS)
   →  5. Play Mode Runtime & Switch Checks  →  6. Capture Screenshots  →  7. Visually Inspect
   →  8. Fix & Iterate  →  9. Clean Exit (console status 0 errors + license log + git hygiene)
```

### Step 1 — Inspect Before Editing
- Read relevant scripts, builders, prefab hierarchies, and `git status --short` first. Never guess field names, method signatures, asset paths, or orientations.
- Check VRAM headroom before adding textures (`211.2 MB` / `223.6 MB` cap — see [PLANNING.md](PLANNING.md#7-art-direction-budgets--commercial-rules)).

### Step 2 — Edit Cleanly & Prefer Additive Prefab Patches
- **CRITICAL (additive-patch lesson):** When adding or tweaking objects on an existing floor prefab (e.g., a bridge, prop swap, or rotation fix), load ONLY that prefab via `PrefabUtility.LoadPrefabContents(...)`, modify the target nodes, and save via `PrefabUtility.SaveAsPrefabAsset(...)`. **Do NOT regenerate the whole prefab from a base builder**, or you will wipe Tier 1 Skyline, Tier 2 Surfaces, and Furniture V2 overrides!
- Keep upgrades **non-destructive & reversible**: disable old `MeshRenderer` (`enabled = false`, preserving colliders!) or deactivate old decorative containers (`SetActive(false)`), and write a flat JSON undo map with a `RevertAll()` method.
- Keep `GreyboxCoreLoopBuilder.BuildScene()` calling `PlayerViewmodelInstaller.InstallAll()` at the end so full rebuilds never wipe `ViewmodelRig` / `ViewmodelCamera` / `FPS_GuardArms_Flashlight`.

### Step 3 — Stop Play Mode & Recompile
```powershell
unity cmd editor.playmode stop
unity cmd script recompile
unity cmd script recompile_status --id <ID>   # poll until 'completed' & compilationFailed: false
```
*(In PowerShell 5.1, avoid inline `unity cmd script eval --code '...'` with nested double quotes — write a small file in `AgentScripts/<Name>.cs` and run `script run` instead.)*

### Step 4 — Run Mandatory Automated Audit (Hard Gate)
```powershell
unity cmd script run --file AgentScripts/RunAudit.cs --entry RunAudit.Go --result-only
```
- **MUST return `PASS`** (`0` light leaks, `0` unshadowed lights, `0` buried/floating switches, `atlas=4096`).
- Current verified baseline: `477 lights, 813 structural meshes & 129 switches`.
- If running a custom script: `unity cmd script run --file AgentScripts/<Script>.cs --entry <Type.Method> --result-only --timeout 180`.

### Step 5 — Enter Play Mode & Verify Runtime
```powershell
unity cmd editor.playmode start
# wait ~3-4s for domain reload
unity cmd script run --file AgentScripts/<VerifyScript>.cs --entry <Type.Start> --result-only
```
Check:
- **Switch accessibility (every modified floor):** front clear ray (`pos + fwd * 0.95f` along `-fwd` for `0.82m`), solid backing collider (`pos + fwd * 0.10f` along `-fwd` for `0.45m`), walkable ground below (`pos + fwd * 0.85f + up * 0.25f` down `2.2m`).
- **Gameplay wiring:** floor transitions, elevator buttons (`?` wildcards where required), `FogFloodFillSystem.IsActive`, `OutdoorDistanceFogController` (never active indoors!), custom twists (`Floor18FalseExit`, `Act4EntranceCutscene`).
- **Metrics:** Measure `TotalLoadedTexture2D_MB` via `Profiler.GetRuntimeMemorySizeLong`, plus `UnityStats.drawCalls` and `UnityStats.triangles`.

### Step 6 & 7 — Capture & Visually Inspect Every Screenshot
- Use `ScreenCapture.CaptureScreenshotAsTexture()` inside a Play Mode coroutine (temporarily disabling ScreenSpace canvases if framing furniture/geometry) **OR** `unity cmd capture game_view --source screen --output-path Screenshots/<name>.png` to verify URP overlay cameras (`ViewmodelCamera` hands/flashlight + UI!).
- **Never** rely solely on `mainCam.Render()` into a `RenderTexture` for hands/UI — it skips URP Overlay cameras.
- **Inspect every rendered PNG visually** for: tipped/rotated meshes, leftover primitive overlays (e.g., stray glass/cyan bars), floating props, black sky/crushed ceilings, Z-fighting, blocked switches, or broken fog/glass seams. Never claim a visual change is done without opening the images.

### Step 8 & 9 — Clean Exit
```powershell
unity cmd editor.playmode stop
unity cmd console status   # MUST show consoleErrors: 0 (and ideally consoleWarnings: 0)
```
- Update [ASSET_LICENSES.md](ASSET_LICENSES.md) for any new/modified external or procedural asset.
- Do **not** commit or push unless the user asks.

---

## 3. Mandatory Patches Summary (Full Spec in [AGENTS.md](AGENTS.md))
| Patch | Non-Negotiable Rule |
| --- | --- |
| **#1 Zero Light Leaks** | NO `LightShadows.None`. NO `Point` lights for rooms/signs/vents/switches — use `LightingStandards.ApplyZeroLeakSpot(...)` (`Spot`). Parent lights to unscaled `(1,1,1)` objects. `usePipelineSettings = false`, `shadowBias <= 0.005f`, `shadowNormalBias <= 0.015f`, `shadowNearPlane >= 0.10f`, `atlas >= 4096`. Structural meshes = `ShadowCastingMode.TwoSided`; translucent glass = `Off`. Collinear headers/sills = `+0.04m` wider, `-0.004m` thinner. |
| **#2 Anti-Z-Fighting & Airtight Doors** | `alongZ` walls/trims `-0.004m` thinner/shorter than `alongX`. Horizontal underside trims `>= 0.006m` below headers. Floor slabs end at `X = -14.12m`; decals `>= 0.005m` separation. Doors `1.335 × 2.295m` tucked `2.5cm` into `FloorSlab`, snapping to `0.0°`. |
| **#3 Palette, Fog & NaN Safety** | Colors via `ArtPalette.cs` only (no `Default-Material`). Act 1 clean matte (`Tiles107`, `Concrete034`); Act 2+ weathered. `FogVent` `>= 2.0m` from doorways. Always clamp `Mathf.Clamp01(Mathf.PerlinNoise(...))` before `Mathf.Pow(...)` (prevents 1-frame white Bloom `NaN` flashes!). |
| **#4 Unique Floor Layouts** | Never copy-paste floor shells. Only Elevator (`-14, -6`) & Exit Stairs (`-14, -3.1`) stay aligned. |
| **#5 Real 3D Props & Glass** | Never build primitive cube chairs/desks/monitors/mannequins — reuse `Assets/_Project/Prefabs/Props/` (`SpawnWorkstation`, `SpawnMannequin`, etc.). Keep `Mat_GlassMoonlight` `_EMISSION` off and `_EnvironmentReflections = 0f`. |
| **#6 Strict Switch Mounting** | Mount every `LightSwitch` at **`wallSurface + 0.060m * outwardNormal`** (`gap ∈ [-0.006m, +0.025m]`, `frontClear >= +0.019m`) on a solid collider (never glass/railings). Orient radial/angled posts to `Quaternion.LookRotation(outwardNormal, Vector3.up)`. |

---

## 4. Blender 5.3.1 → Unity FBX Pipeline
Used for [Furniture_Makeover_V2.blend](BlenderSource/Furniture_Makeover_V2.blend) and future Tier 3/4 custom assets:
1. **Model conventions:** `1 unit = 1 meter`, bottom-center pivot (`min Z = 0.0`), front faces Blender `-Y` (Unity `+Z`), triplanar world-meter box UVs for tiling PBR textures.
2. **Reuse Unity material names** directly on Blender material slots (e.g., `Mat_Prop_LightOak`, `Mat_ElevatorMetal`, `Mat_DarkMetal_Act2`, `Mat_Trim`) so `ApplyFurnitureMakeover.cs` remaps them with `ModelImporter.AddRemap(...)` for **`+0 MB` extra VRAM**.
3. **Blender 5.3.1 API compatibility:**
   - **Never** use removed `mesh.use_auto_smooth = True`.
   - Guard deprecated `Material.use_nodes`: `if bpy.app.version < (5, 0, 0): m.use_nodes = True`.
   - Avoid beveling repeated tiny micro-parts (banker boxes, binders, card-catalog drawers, server blades) to prevent shadow-caster triangle explosions across floor copies.
4. **Export flags (CRITICAL):**
   ```python
   bpy.ops.export_scene.fbx(
       filepath=out_path,
       use_selection=True,
       object_types={'MESH'},
       use_mesh_modifiers=True,
       axis_forward='-Z',
       axis_up='Y',
       apply_scale_options='FBX_SCALE_ALL',
       use_space_transform=True,
       bake_space_transform=True,  # Prevents -90° X root rotation in Unity!
       path_mode='AUTO',
       embed_textures=False,
   )
   ```
5. **Run headless:**
   ```powershell
   blender --background --python "AgentScripts/build_furniture_makeover.py"
   ```
6. **Unity import settings:** `importCameras = false`, `importLights = false`, `importAnimation = false`, `isReadable = false`, `importNormals = Import`, `importTangents = CalculateMikk`, `materialImportMode = ImportViaMaterialDescription`, then `imp.AddRemap(...)` to existing project `.mat` assets. Closed watertight furniture meshes may use `ShadowCastingMode.On` (structural walls/floors/doors remain `TwoSided`).

---

## 5. Third-Party Asset Intake Workflow
1. **Order of work:** **Find** existing commercial-safe asset → **Modify** (recolor/retexture/LOD) → **Generate** procedurally in Blender/Unity (last resort; ask before using any AI generator).
2. **License check:** Verify the exact asset license page (`CC0 1.0`, `CC-BY`, `MIT`, free Unity Asset Store). Reject `NC`, `ND`, `SA`, `GPL`, ripped, unclear, or paid assets.
3. **Isolate:** Import into `Assets/_Project/ThirdParty/<Tier>_<Name>/`. Never overwrite existing assets.
4. **Memory discipline:** Keep only needed maps (`Color`/`diff` + `NormalGL`, delete unused displacement/roughness/AO if unreferenced). Compress textures `1K` max (`512px` for small patches) with mipmaps.
5. **Swap via materials / undo maps** so every tier is 1-click reversible.
6. **Log immediately** in [ASSET_LICENSES.md](ASSET_LICENSES.md) (name, author, URL, license, date, specs, local path, changes).

---

## 6. Hard-Won Gotchas Checklist
- **Ephemeral `script run` + `JsonUtility`:** `JsonUtility.ToJson` silently omits `List<NestedClass>` when the class is nested inside a `static` class in ephemeral Roslyn scripts. Always serialize flat `List<string>` (e.g., `"prefab|path|active|enabled"`).
- **`Floor_09B_FakeLobby` morph shaders:** When replacing desk/geometry on `Floor_09B_FakeLobby`, remap slots to `Mat_Morph_LobbyWall` / `Mat_Morph_LobbyTrim` so the progressive morph hallway effect keeps working.
- **Runtime `new Mesh()` disappears in Prefabs:** Always save procedural meshes via `AssetDatabase.CreateAsset(...)` under `Assets/_Project/Meshes/` (e.g., `Act4_SkyDomeMesh.asset`).
- **Flattened cylinders have broken `CapsuleCollider`:** Replace with convex `MeshCollider` on circular slabs (`Floor_15` rotunda, `Floor_19` helipad).
- **Dark texture × dark tint × linear ambient = pure black:** Keep tints bright (`#C4CCD0–#CED4D8`) on dark textures like `Concrete033` and give outdoor Act 4 floors bright trilight `ambientLit*` presets.
- **Two fog systems never stack:** Indoor floors use `FogFloodFillSystem` (`VolumetricHorrorFog.shader`); outdoor floors use `OutdoorDistanceFogController` (`RenderSettings.fog`).
- **Check leftover primitive overlays:** After swapping a furniture piece, inspect `Props/` for sibling overlay cubes (e.g., `Prop_MeetingTable_Glass`, `Prop_ServerRack_Trim*`, `Atrium_AeroRing`) and hide them cleanly.
- **No Bot / External `Co-authored-by` Trailers (MANDATORY):** Never add `Co-authored-by` trailers (e.g., `CommandCodeBot` or any AI/bot identity) or external contributor credits to git commits in this repo. Keep Author & Committer solely as the repo owner.
- **Check `git status` & LFS before pushing:** Stage explicit paths only; verify `git diff --cached --name-only` contains zero scratch files or unrelated dirty files (`ProjectSettings/UnityConnectSettings.asset`, old `.blend` backups).
