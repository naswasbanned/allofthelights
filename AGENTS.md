# AGENTS.md — Mandatory Engineering & Floor-Building Patches (*All of the Lights*)

Every agent modifying scenes, prefabs, floors, lights, or materials in this repository **MUST** obey these mandatory patches. Read [Docs/ART_BIBLE.md](Docs/ART_BIBLE.md) and [Docs/GDD.md](Docs/GDD.md) for full context.

## IMPORTANT PATCH #1 — Zero Light Leaks & Tiered Lighting (MANDATORY ON EVERY FLOOR & LIGHT)
Never allow gameplay light to bleed through solid walls, ceilings, floors, or closed doors — while permitting artistic bounce/accent lighting under controlled rules.

1. **Structural / Gameplay Lights MUST Cast Shadows:** Every primary structural or gameplay light (`LightZone`, ceiling fixtures, lobby lights, elevator cabin, moonlight spots, `EXIT` sign glow, `FogVent` warning strobe, switch indicator LEDs, flashlight, `Directional` sun) MUST cast shadows (`LightShadows.Soft` or `LightShadows.Hard`).
   - **Approved Exception (`AccentFillLight`):** Short-range interior **bounce fill / accent lights** carrying the `AccentFillLight` component (`range <= 16 m`, strictly contained inside a room without leaking through doorways/walls) may use `LightType.Point` and `LightShadows.None` on `Recommended` tier (auto-disabled on `Low` matte tier).
2. **Single-Face `Spot` for Primary Room Lights + `Directional` Sun on Outdoor/Showcase Floors:** Route primary room/fixture/sign/vent/switch lights through `AllOfTheLights.LightingStandards.ApplyZeroLeakSpot(...)` (`Assets/_Project/Scripts/Runtime/Core/LightingStandards.cs`):
   - Ceiling fixtures, Lobby, Elevator Cabin, `EXIT` signs → wide downward **`Spot`** (`150°–158°`, `1` shadow face).
   - `FogVent` warning & `LightSwitch` indicator → outward-facing **`Spot`** aimed away from mounting wall (`+Z`).
   - `MoonSpot` windows → exterior **`Spot`** aimed inward through the opening (`76°`).
   - **Approved `Directional` Sun:** Outdoor Act 4 floors (`Floor 14–19`) and Act 5 floors (`Floor 20–27`) may use **1 `LightType.Directional` sun** with `LightShadows.Soft` and `usePipelineSettings = false`.
3. **Never parent a `Light` under a non-uniformly scaled mesh (e.g., flat `Fixture` cube `scale.y = 0.06`):** Always parent lights to an unscaled `(1,1,1)` container (`zoneGo`, `lights`, `root`, `swGo`, etc.) so `Spot` cones and shadow frustums are never distorted.
4. **Thin-Wall & Adaptive Shadow Biases (`usePipelineSettings = false`):** Every shadow-casting light MUST carry `UniversalAdditionalLightData` with `usePipelineSettings = false` and `shadowNearPlane >= 0.10f`.
   - Near thin doors (`0.08 m`) & standard Act 1–3 rooms: `shadowBias <= 0.005f`, `shadowNormalBias <= 0.015f`.
   - On `Directional` sun and large-hall / dome lights (`range >= 20 m`) not shining under thin doors: adaptive bias up to `shadowBias <= 0.05f`, `shadowNormalBias <= 0.05f` is allowed to prevent curved-surface shadow acne.
   - Base/High URP assets (`PC_RPAsset.asset`, `PC_RPAsset_Recommended.asset`) keep `m_AdditionalLightsShadowmapResolution >= 4096` and `m_ShadowNormalBias <= 0.20`.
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

## IMPORTANT PATCH #3 — Palette, PBR Fidelity, Fog & Multi-Floor Standards
- **Gameplay & Act 1–3 Palette (`ArtPalette`):** UI, gameplay signals (emerald switch/EXIT, hazard yellow, danger crimson, elevator amber), and Act 1–3 corporate floors read from `AllOfTheLights.ArtPalette` (`Assets/_Project/Scripts/Runtime/Core/ArtPalette.cs`). Thematic Act 4–5 floors may use bespoke PBR palettes, full roughness variation (`0.05–0.95`), `_EnvironmentReflections On`, URP Decals, Light Cookies, and up to `2K` hero textures while preserving gameplay signal readability.
- **Clean Act 1 vs. Weathered Act 2 Floors:** Keep Act 1 floors (`Lobby`, `Floors 1–4`) crisp, clean, and tidy (`Tiles107` clean tile); reserve dirty/weathered stone tiles (`Tiles141`) and damp dark concrete (`Concrete033`) for Act 2+.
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


## IMPORTANT PATCH #7 — Advanced Real-Time Rendering & Visual Fidelity Gate
- **Rendering Unlocks (All Applicable Floors, Act 4–5):** Floors with rich lighting identities may use **Per-Room Box-Projected Reflection Probes**, **Planar Reflections**, **URP Decals**, **Light Cookies**, **Per-Floor Post-Processing Volumes**, **Custom Shaders**, and controlled **`AccentFillLight`** bounce lights. See [Docs/ACT5_RULES.md](Docs/ACT5_RULES.md).
- **Visual Fidelity Gate (floors with a reference image):** An audit `PASS` is NOT proof of visual quality. Before declaring a floor done, you MUST (1) capture screenshots from a camera aligned with the reference into `Screenshots/`, (2) inspect visual depth, reflections, and lighting contrast, and (3) fix remaining visual defects across iterations.
- Do not only tweak numeric parameters of existing shaders/lights; add the missing rendering technique (lighting, reflections, procedural geometry, batching/LODs) when the space benefits from it.

## IMPORTANT PATCH #8 — 2-Tier Graphics Settings Compliance (`Low` / `Recommended`)
Every visual upgrade MUST scale cleanly across the player's 2 finalized graphics tiers in `GameSettingsManager` + `FloorGraphicsTierProfile` while keeping zero gameplay light leaks on both tiers:
1. **`Low` (Matte):** Matte architectural finishes (reflections & planar mirrors disabled, half-res mipmaps, SSAO off, `4` additional lights/object, `2048` shadow atlas, `65 m` shadow distance, FXAA, `AccentFillLight` & per-floor post-volumes off) — maximum FPS on low-end PCs.
2. **`Recommended` (Real-Time):** Full wet/glossy PBR roughness contrast (preserving matte fabrics/carpets), per-room `512px` Box-Projected Reflection Probes, `AccentFillLight` bounce lights, SSAO Medium, SMAA, `8` additional lights/object, `4096` shadow atlas, `135 m` shadow distance, per-floor Post-Processing — peak visual-to-performance ratio in real time.

## IMPORTANT PATCH #9 — Act 4/5 Lessons Learned (MANDATORY Anti-Regression Checklist for Act 1–3)
Never repeat these exact pitfalls discovered during Act 4–5 graphics & lighting upgrades:
1. **No ReflectionProbe Bounding-Box Seams:** Never split a continuous metallic/tiled floor, ceiling, or walkway mesh across the edge of a `ReflectionProbe` box (causes a razor-sharp black rectangle cutoff). Every `ReflectionProbe` MUST either encompass the entire continuous room/corridor volume (`bounds + 0.2 m` margin) or smoothly overlap with matching ambient/background tones.
2. **No Floating `AccentFillLight` Point Lights Near Walls/Pillars/Props:** Never place shadowless `Point` bounce lights close to columns, walls, door frames, or machines — they create unexplained glowing specular dots with no visible lamp. Keep `AccentFillLight` high & centered in open room air at subtle intensity (`<= 14 cd`), or install a real physical lamp housing + emissive lens + downward zero-leak `Spot`.
3. **Never Over-Boost Smoothness on Matte/Industrial Surfaces:** Keep `FloorGraphicsTierProfile.highTierSmoothnessBoost` conservative (`1.10–1.22` for corporate/industrial interiors), and keep matte surfaces (`concrete`, `plaster`, `drywall`, `carpet`, `wood`, `ceiling`, `paver`, `stone`, `hazard`, `grating`, `walkway`, `paper`) excluded from glossy reflection boosts so tiles/floors never turn bluish-plastic or blow out specularly.
4. **Never Leave Legacy Meshes Active Under Upgrades & Zero Coplanar Seams:** Permanently deactivate replaced meshes (`SetActive(false)` + `enabled = false`), keep static mesh batchers strictly skipping deactivated GameObjects, and keep `>= 5 mm` separation on layered floor trims/mats/grating.
5. **Persist All `VolumeProfile` Sub-Assets & Keep Viewmodel Clean:** Whenever creating `PostProfile_*.asset` via script, call `AssetDatabase.AddObjectToAsset(comp, vp)` for every `VolumeComponent` (zero `{fileID: 0}` null refs). Keep `ViewmodelCamera` sharing Renderer 0 with `ViewmodelSkipSsaoFeature` so the FPS hand stays smooth (never grainy, never cyan).
6. **Always Verify Visually on BOTH `Recommended` & `Low` in Play Mode:** Do not rely on `LightLeakAuditor PASS` alone — always capture & inspect Play Mode screenshots of every modified floor on both tiers, checking corners, pillars, ceilings, reflective floors, and transitions.

