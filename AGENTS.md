# AGENTS.md — Mandatory Engineering & Floor-Building Patches (*All of the Lights*)

Every agent modifying scenes, prefabs, floors, lights, or materials in this repository **MUST** obey these mandatory patches. Read [Docs/ART_BIBLE.md](Docs/ART_BIBLE.md) and [Docs/GDD.md](Docs/GDD.md) for full context.

## IMPORTANT PATCH #1 — Zero Light Leaks (MANDATORY ON EVERY FLOOR & LIGHT)
Never leave any light unshadowed or allow light to bleed through solid walls, ceilings, floors, or closed doors.

1. **NO `LightShadows.None` on any real-time light:** Every light in the game (ceiling fixtures, lobby lights, elevator cabin, moonlight spots, `EXIT` sign glow, `FogVent` warning strobe, switch indicator LEDs, flashlight, monster lights) MUST cast shadows (`LightShadows.Soft` or `LightShadows.Hard`).
2. **NO `LightType.Point` for room/fixture/sign/vent/switch lights:** Point lights burn **6 cubemap shadow faces** each, overflowing the shadow atlas and tanking FPS. Always route lights through `AllOfTheLights.LightingStandards.ApplyZeroLeakSpot(...)` (`Assets/_Project/Scripts/Runtime/Core/LightingStandards.cs`): *(Exception approved for Act 5 only: each Act 5 floor may use **1 `LightType.Directional` sun** with `LightShadows.Soft`, `usePipelineSettings = false`, and tight biases — see [Docs/ACT5_RULES.md](Docs/ACT5_RULES.md) and Patch #7.)*
   - Ceiling fixtures, Lobby, Elevator Cabin, `EXIT` signs → wide downward **`Spot`** (`150°–158°`, `1` shadow face).
   - `FogVent` warning & `LightSwitch` indicator → outward-facing **`Spot`** aimed away from mounting wall (`+Z`).
   - `MoonSpot` windows → exterior **`Spot`** aimed inward through the opening (`76°`).
3. **Never parent a `Light` under a non-uniformly scaled mesh (e.g., flat `Fixture` cube `scale.y = 0.06`):** Always parent lights to an unscaled `(1,1,1)` container (`zoneGo`, `lights`, `root`, `swGo`, etc.) so `Spot` cones and shadow frustums are never distorted.
4. **Thin-wall & thin-door shadow biases (`usePipelineSettings = false`):** Every light MUST carry `UniversalAdditionalLightData` with `usePipelineSettings = false`, `shadowBias <= 0.005f`, `shadowNormalBias <= 0.015f`, and `shadowNearPlane >= 0.10f` (preventing leaks under `0.08m` door leaves!). Pipeline asset `Assets/Settings/PC_RPAsset.asset` MUST keep `m_AdditionalLightsShadowmapResolution >= 4096` and `m_ShadowNormalBias <= 0.20`.
5. **`ShadowCastingMode.TwoSided` on structural geometry; `Off` on glass:** Walls, floors, ceilings, headers, window sills, door leaves, door frames, and locked stair doors MUST use `ShadowCastingMode.TwoSided` (via `CreateBox(..., collider: true)` or `castShadows: true`). Translucent glass panes (`_Glass`) MUST use `castShadows: false` so moonlight & atrium light pass cleanly through glass.
6. **Overlap headers/windows/trims collinearly to eliminate hairline light cracks:** Never leave `2mm–5mm` slits between `Door.Header`/`Crown`, `Header_Elevator`, `Header_Stairs`, `Header_LobbyArch`, or windows and their flanking walls. Make collinear headers/sills/crowns **`+0.04m` wider** (`+0.02m` inside each flanking wall) and **`-0.004m` thinner** in depth so there are **zero vertical light cracks AND zero Z-fighting**.
7. **Mandatory Automated Audit before committing:** After building or modifying any floor prefab or lighting setup, run **`All of the Lights -> Audit Scene & Prefabs (Zero Light Leaks)`** (`LightLeakAuditor.RunFullAudit()`). **Do NOT commit or finish unless it returns `PASS` with `0` issues** and `console status` has `0` errors.

## IMPORTANT PATCH #2 — Anti-Z-Fighting & Airtight Doors
- Keep `alongZ` walls/trims `-0.004m` thinner and `-0.004m` shorter in trim height than `alongX` segments; inset free wall trim ends by `0.004m`.
- Keep `ArchTrim_Top` and elevator `Facade_Top` bottom faces **`>= 0.006m` below** `Header_LobbyArch` / `Header_Elevator` (`Y <= 2.394m` under a `Y = 2.400m` header bottom) so horizontal underside faces NEVER Z-fight!
- **Elevator doorway flanking wall clearance (CRITICAL — prevents vertical jamb Z-fighting!):** On the persistent `Elevator`, `Facade_L/R` inner vertical faces sit at **`±0.990m`** and outer edges at **`±1.130m`**. Always cut elevator wall openings at **`doorHalfW >= 1.04m`** (so flanking walls + baseboards including `+0.010m..+0.012m` end overshoot terminate at **`±1.028m..±1.030m`**, keeping `>= 0.038m` clear behind inner steel jambs AND `0.100m` solid overlap behind `Facade_L/R` — zero Z-fighting AND zero light cracks!). Keep flanking walls continuous past `±1.77m` so open sliding doors never overflow.
- Add brushed-steel corner posts (`0.30 × 3.2 × 0.30m`) at every perpendicular glass partition corner.
- Closed door leaves (`1.335m × 2.295m`, `y: -0.025..2.27m`) must overlap frame jambs (`±0.66m`), lintel (`2.25m`), and tuck `2.5cm` into `FloorSlab` (so shadow bias never leaks under closed doors!), and snap to exact `0.0°` in `DoorController`.
- Keep floor slabs ending at `X = -14.12m` so they never overlap persistent `CabinFloor`; maintain `>= 0.005m` vertical separation on floor decals/rugs (or place non-overlapping).

## IMPORTANT PATCH #3 — Palette, Fog & Multi-Floor Standards
- Single source of color truth: `AllOfTheLights.ArtPalette` (`Assets/_Project/Scripts/Runtime/Core/ArtPalette.cs`). No `Default-Material` or hardcoded hex colors.
- **Clean Act 1 vs. Weathered Act 2 Floors:** Keep Act 1 floors (`Lobby`, `Floors 1–4`) crisp, clean, and tidy (`Tiles107` clean matte tile); reserve dirty/weathered stone tiles (`Tiles141`) and damp dark concrete (`Concrete033`) for Act 2+.
- Mount `FogVent` shafts strictly on solid door-free walls (`>= 2.0m` from doorways).
- Run `console status` (`0` errors) and keep Unity scratch scripts in `AgentScripts/` and captures in `Screenshots/` (both gitignored).
- **Zero NaN Bloom Flashes & Unobstructed Switches:** Always clamp `Mathf.PerlinNoise(...)` with `Mathf.Clamp01(...)` before `Mathf.Pow` (unclamped negative Perlin values create `NaN` light intensities that flash URP HDR Bloom solid white for 1 frame!). Never place `LightSwitch` behind shelves, tables, or props — always verify clear wall mounting & raycast reachability.

## IMPORTANT PATCH #4 — Unique Bespoke Floor Layouts (NO Copy-Paste Shells!)
- **NEVER reuse the same floor layout shell across floors.** Only the persistent Elevator doorway (`X = -14, Z = -6`) and Locked Exit Stairs (`X = -14, Z = -3.1`) stay aligned.
- Every floor MUST have its own distinct architectural topology, corridor flow, room sizes, sightlines, and spatial identity (e.g., T-spine, Ring Atrium, Open Bullpen + L-Wing, Parallel Library Stacks, Zig-Zag S-Corridor, H-Shaped Twin Wings, Staggered Pillar Hall, Twin Conference Pavilions, 3-Zone Progressive Collapse).

## IMPORTANT PATCH #5 — Reuse Real 3D Prop Prefabs & Lighting-Accurate Glass
- **NEVER build primitive cube chairs, desks, computers, or mannequins.** Always reuse prefabs from `Assets/_Project/Prefabs/Props/` (built by `PropLibraryBuilder.cs`, menu `All of the Lights -> Rebuild Reusable Prop Prefabs`):
  - `Prop_OfficeDesk_OakWhite`, `Prop_OfficeChair`, `Prop_PC_Monitor`, `Prop_PC_Keyboard`, `Prop_PC_Mouse`, `Prop_PC_Tower`, `Prop_Workstation_Full` (composite desk + chair + PC set!).
  - `Prop_Mannequin_01_TripodArms`, `Prop_Mannequin_02_HeadArmsPedestal`, `Prop_Mannequin_03_ArmlessSquareBase`.
  - In floor builders, call `SpawnReusableProp(...)`, `SpawnWorkstation(...)`, `SpawnMannequin(...)`, or `BuildOfficeChair(...)`.
- **Lighting-accurate glass (`Mat_GlassMoonlight`):** Keep `_EMISSION` **disabled** and `_EnvironmentReflections = 0f` (`matteDiffuse: true`) so glass stays dark & transparent in dark rooms and never emits fake cyan haze!
- **Industrial Toggle Switch (`LightSwitchBuilder.cs`):** Always use `ModelImporterNormals.Calculate` (`30°–35°` smoothing angle so flat faces never smooth-shade dark), crisp cool off-white matte polymer (`#E8EEF2`, `baseMap = null`, `metallic = 0`), single recessed metallic top screw (`Switch_Screw.obj`, NO bottom screw), pure emerald green (`#00E676` post-ACES via `ArtPalette.SwitchLedGreen * 2.1f`) curved hinge slot lens when ON / dark smoked lens when OFF, outward `Spot` only.

## IMPORTANT PATCH #6 — Strict Switch Placement & Anti-Embedding Rule (ALL ACTS)
**Never bury a switch inside a wall/pillar or float it off a post or glass pane.**
- Geometry fact (`LightSwitchBuilder.cs` + `SwitchMeshGenerator.cs`): `SwitchVisual` is offset `-0.052m` along local `-Z` at scale `1.9×`, so the faceplate **back face sits at `-0.052m`** and **front face sits at `-0.0273m`** relative to `swGo.position` along `swGo.forward`.
- **Exact mounting formula:** Place every `LightSwitch` at **`wallSurface + 0.060m * outwardNormal`** (giving `gap = +0.008m` flush clearance and `frontClear = +0.033m`). For `WallT = 0.24m` walls, `0.12m + 0.06m = 0.18m` from wall center; for `alongZ` walls (`0.236m`), `0.118m + 0.06m = 0.178m`. For radial/angled posts, orient the post to `Quaternion.LookRotation(outwardNormal, Vector3.up)` so the wide face is flush behind the switch!
- **Hard limits enforced automatically by `LightLeakAuditor.RunFullAudit()`:**
  - Solid backing wall/column/steel-post collider within `0.35m` behind switch (never glass panes or railing guard colliders).
  - `gap = fpBack - wallD` strictly in **`[-0.006m, +0.025m]`** and `frontClear >= +0.019m`.
  - Zero `OverlapBox` collisions at the faceplate front face; walkable floor collider `0.85m` in front of the switch; trigger `BoxCollider` present.
- **Act 4+ Design Rule:** Act 4 transitions from switch-hunting to vast liminal exploration (**`3–5` switches** on huge `70m–92m` maps, wildcard `?` elevator buttons like Act 3, preparing for Act 5's relocating elevator).


## IMPORTANT PATCH #7 — Act 5 Exceptions & Visual Fidelity Gate
- **Act 5 exceptions:** Floors in Act 5 follow [Docs/ACT5_RULES.md](Docs/ACT5_RULES.md), which **overrides Patch #1 points 1–2 where they conflict** (one shadow-casting `Directional` sun per floor is allowed; shadow resolution tiers must follow the Act 5 shadow budget; Act 5 may use baked lightmaps / Adaptive Probe Volumes and custom shaders). `Point` lights and unshadowed lights stay forbidden. Acts 1–4 are unchanged.
- **Visual Fidelity Gate (floors with a reference image):** An audit `PASS` is NOT proof of visual quality. Before declaring a floor done, you MUST (1) capture screenshots from a camera aligned with the reference into `Screenshots/`, (2) measure and report average RGB per area (floor, bright wall, ceiling, whole frame) against the reference values given in the task, (3) list the 3 biggest remaining differences vs the reference and fix them, repeating at least 3 iterations. Never claim "similar to reference" without numbers and side-by-side screenshots.
- Do not only tweak numeric parameters of existing shaders/lights; add the missing rendering technique (lighting, GI, reflections, procedural geometry) when the reference requires it.
