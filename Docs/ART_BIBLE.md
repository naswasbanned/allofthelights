# Art Bible — *All of the Lights*

Locked: Dec 19, 2026 · Phase 2 Approved (`A1=A, A2=Approved, A3=1, A4=1, A5=Liminal Frutiger Aero × Portal × Backrooms × Mirror's Edge`)

## 1. Core Art Identity (3-Line Bible)

1. **Style Statement:**
   *"Clean liminal low-poly architecture infused with sterile corporate Frutiger Aero & Mirror's Edge clarity, rendered with soft **matte architectural finishes** on floors, walls, and ceilings so realistic URP light falloff, shadows, and darkness read naturally — where calm matte-white spaces invert into moody Backrooms darkness the moment the player switches off the lights."*
2. **Master Palette:**
   Sterile matte white plaster `#D8DEE2`, matte charcoal trim `#2A3038`, matte slate floor tiles `#323942`, matte acoustic ceiling `#8E969C`, satin brushed steel `#7A8692`, frosted translucent Frutiger Aero aqua glass `#6EC4DE`, deep indigo-slate gradient shadow (`#080D1A` → `#030509`), warm fluorescent `#F5F1E2`, silver moonlight `#7FB5F0`, tungsten flashlight `#FFF3D9`, sanctuary elevator amber `#F5CA88`, dark light-absorbing volumetric smoke (`#060A0D` core / `#162126` rim), emerald wayfinding `#34F29E`, hazard yellow `#E0A928`, strobe danger crimson `#F0382B`.
3. **Light Story & Mood:**
   Act 1 opens inside a suspiciously clean, quiet 2 AM corporate building — soft matte-plaster light diffusion, matte mineral floor tiles free of distracting specular glare, frosted aqua glass, soft warm-white fluorescents, and cool silver moonlight. Each light switch strips away that sterile comfort into deep indigo-blue shadows (never dead pitch gray), leaving only a soft tungsten flashlight cone, emerald overhead `EXIT` signage, red hijacked vents, and thick pitch-dark absorptive smoke rolling across the matte floor toward the warm amber sanctuary of the elevator.

## 2. Single Source of Truth

All materials, lights, particles, shaders, and UI elements read from `AllOfTheLights.ArtPalette` (`Assets/_Project/Scripts/Runtime/Core/ArtPalette.cs`). Default Unity Lit materials, `Color.gray`, and untinted default UI sprites are forbidden.

## 3. Gameplay Color Language (Strictly Reserved)

| Signal | Palette Color | Hex | Meaning |
| --- | --- | --- | --- |
| Lit Safety / Sanctuary | Warm Fluorescent / Elevator Amber | `#F5F1E2` / `#F5CA88` | Lit zones & Elevator Cabin safe zone |
| Night / Silhouette | Silver Moonlight + Indigo Gradient Shadow | `#7FB5F0` / `#080D1A` | Non-lethal darkness; keeps architecture readable |
| Advancing Threat | Dark Absorptive Volumetric Smoke (`VolumetricHorrorFog.shader`) | `#060A0D` / `#162126` | CS2-style Beer-Lambert raymarched smoke that swallows light & self-shadows under flashlight |
| Action / Wayfinding | Emerald Signal Green | `#34F29E` | Active switch LEDs, `EXIT` signs, Through-Wall Elevator Highlight, unlocked escape button |
| Warning / Blocked | Hazard Yellow + Strobe Crimson | `#E0A928` / `#F0382B` | Fog vents, locked Exit Stairs, locked elevator button, final `6 / 6` HUD |

## 4. Environment, Material & Camera Rules

- **No Bare Planes & Matte Liminal Finish:** Every wall gets matte charcoal baseboards (`0.12m`) & ceiling crown trim (`0.08m`); floors (`smoothness 0.09, metallic 0, _EnvironmentReflections Off`), walls (`smoothness 0.05`), ceilings (`smoothness 0.04`), trims (`smoothness 0.10`), and painted aero stripes (`smoothness 0.16`) use true **matte PBR finishes** so overhead `Spot` falloff, flashlight beams, moonlight, and `EXIT` glows diffuse cleanly without shiny plastic hotspots. Restrained satin sheen is reserved only for brushed steel (`0.46`) and frosted glass (`0.68`).
- **Liminal Frutiger Aero / Mirror's Edge Touches:** Crisp sterile plaster walls, sleek horizontal aqua-cerulean architectural accent stripes in lobbies/corridors, frosted aqua glass interior partitions and exterior moonlight windows.
- **Diegetic Signage:** Real crisp text textures on overhead `EXIT` signs, `STAIRS — LOCKED` door plates, and diagonal yellow-black hazard stripes on `FogVent` collars.
- **Camera & Post-Processing (URP 17.3 Forward+, HDR ON):** ACES Tonemapping, Bloom (`0.38 @ 1.05`), Vignette (`0.24`), Color Adjustments (`Contrast +10, Saturation -5`), subtle Film Grain (`Thin1, 0.14`), clean physical inner/outer cone Flashlight (`24°/58°`). Zero heavy VHS distortion.
- **Scale Metrics:** Ceiling `3.2m`, Standing Eye `1.62m`, Crouch Eye `0.90m`, Doors `1.335m × 2.27m` (airtight inside `1.32m × 2.25m` jamb opening), Switches `1.45m`, Corridors `3.6–4.0m`.

## 5. Geometry & Anti-Z-Fighting Regulations (Mandatory for All Future Floors)

1. **Perpendicular Wall Axis & End-Cap Trim Separation:** Never place `alongX` and `alongZ` walls/trims/stripes on identical coplanar depths. All `alongZ` wall bodies, baseboards, crown trims, aero stripes, and glass partitions use a deterministic `-0.004m` thickness offset and `-0.004m` trim-height separation relative to `alongX` segments. Additionally, all wall trims (`Baseboard`, `Crown`, `AeroStripe`, window/glass frames) inset their length by `0.004m` (`2mm` per end) so trim end-caps never Z-fight wall end-caps.
2. **Corner & Portal Finishing:** Glass partition corners (e.g., Atrium cores) always receive brushed-steel vertical corner posts (`0.30 × 3.2 × 0.30m`); outer drywall corners miter cleanly (`±WallT * 0.5f` on `alongX`); elevator, arch, and door frames wrap `0.31m` deep over wall + baseboard (`0.282m`), with lintels `4mm` wider (`0.314m`) than jambs so upper joints never Z-fight.
3. **Doorway Headers & Slab Seams:** All headers sitting between wall segments use `WallT - 0.004m` (`alongX`) or `WallT - 0.008m` (`alongZ`) thickness. Floor slabs stop cleanly at `X = -14.12m` so they never overlap the persistent `CabinFloor`, bridged by a raised `6mm` brushed-steel elevator threshold plate.
4. **Floor Decals / Rugs / Guide Strips:** Every layered floor element must maintain at least `0.005m` vertical clearance from surfaces underneath or be placed strictly non-overlapping (e.g., Lobby guide strips flank cleanly outside the runner rug).
5. **Airtight Closed Doors & Locked Stairs:** Door leaves (`1.335m × 2.295m`, `y: -0.025..2.27m`) must overlap frame jambs (`±0.66m`), top lintel (`2.25m`), and tuck `2.5cm` into `FloorSlab` so neither visual cracks nor shadow-bias leaks ever appear underneath, and snap to exact `0.0°` when closed. Locked stair doors use full steel frames (`0.31m`) and oversized slabs (`1.44m × 2.305m`, `y: -0.025..2.28m`).
6. **Vent & Prop Clearance:** Wall-mounted `FogVent` shafts must sit strictly on door-free walls (`>= 2.0m` away from any doorway).

## 6. Zero-Light-Leak Lighting Regulations (IMPORTANT PATCH — Mandatory for All Future Floors)

1. **Zero Unshadowed Lights:** `LightShadows.None` is **forbidden** on every real-time light (`LightZone`, `LobbyLight`, `CabinLight`, `MoonSpot`, `ExitGlow`, `WarningLight`, `IndicatorGlow`, `Flashlight`, monster lights). Always route creation through `AllOfTheLights.LightingStandards.ApplyZeroLeakSpot(...)`.
2. **Single-Face Directional `Spot` Over `Point`:** Use wide downward `Spot` lights (`150°–158°`, `1` shadow face) for recessed ceiling fixtures, lobby lights, elevator cabin, and `EXIT` signs; outward-facing `Spot` lights for `FogVent` beacons and switch LEDs; never spawn 6-face `Point` cubemaps on rooms (prevents shadow atlas overflow and FPS drop).
3. **Unscaled Parents Only:** Never parent a `Light` under a non-uniformly scaled mesh (such as a `0.06m`-tall ceiling fixture cube). Use `(1,1,1)` parents so shadow frustums and cones stay accurate.
4. **Thin-Wall & Thin-Door Shadow Bias & `4096` Atlas:** Set `UniversalAdditionalLightData.usePipelineSettings = false` with `shadowBias <= 0.005`, `shadowNormalBias <= 0.015`, `shadowNearPlane >= 0.10` (seals `0.08m` closed doors with zero under-door smear!). Keep `PC_RPAsset.asset` at `m_AdditionalLightsShadowmapResolution >= 4096` and `m_ShadowNormalBias <= 0.20`.
5. **`TwoSided` Structural Shadow Casters & Seamless Headers:** Walls, floors, ceilings, headers, window sills, door leaves, door frames, and locked stair doors MUST use `ShadowCastingMode.TwoSided`; translucent `_Glass` panes MUST use `ShadowCastingMode.Off` so moonlight and atrium glow pass through panes. Collinear headers/crowns/sills overlap flanking walls by `+0.02m` per end (`+0.04m` width) while recessed `-0.004m` in depth to seal every vertical hairline crack without Z-fighting.
6. **Mandatory Audit Gate:** Run `All of the Lights -> Audit Scene & Prefabs (Zero Light Leaks)` (`LightLeakAuditor.RunFullAudit()`) after every floor build and require **`PASS`** before committing (also documented in root [AGENTS.md](../AGENTS.md)).
