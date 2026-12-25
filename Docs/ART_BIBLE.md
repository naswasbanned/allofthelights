# Art Bible — *All of the Lights*

Locked: Dec 19, 2026 · Revised Dec 25, 2026 (v2.1 — 2-Tier Graphics: Low Matte / Recommended Real-Time)

## 1. Core Art Identity (3-Line Bible)

1. **Style Statement:**
   *"Clean liminal architecture infused with sterile corporate Frutiger Aero & Mirror's Edge clarity on Act 1–3, evolving into rich, physically grounded PBR liminal realms on Act 4–5 — scaling from crisp matte finishes on `Low` graphics to wet specular reflections, real-time bounce lighting, and crisp contact shadows on `Recommended`."*
2. **Master Palette:**
   Sterile matte white plaster `#D8DEE2`, matte charcoal trim `#2A3038`, matte slate floor tiles `#323942`, matte acoustic ceiling `#8E969C`, satin brushed steel `#7A8692`, frosted translucent Frutiger Aero aqua glass `#6EC4DE`, deep indigo-slate gradient shadow (`#080D1A` → `#030509`), warm fluorescent `#F5F1E2`, silver moonlight `#7FB5F0`, tungsten flashlight `#FFF3D9`, sanctuary elevator amber `#F5CA88`, dark light-absorbing volumetric smoke (`#060A0D` core / `#162126` rim), emerald wayfinding `#34F29E`, hazard yellow `#E0A928`, strobe danger crimson `#F0382B`.
3. **Light Story & Mood:**
   Act 1 opens inside a suspiciously clean, quiet 2 AM corporate building — soft matte-plaster light diffusion, matte mineral floor tiles free of distracting specular glare, frosted aqua glass, soft warm-white fluorescents, and cool silver moonlight. Each light switch strips away that sterile comfort into deep indigo-blue shadows (never dead pitch gray), leaving only a soft tungsten flashlight cone, emerald overhead `EXIT` signage, red hijacked vents, and thick pitch-dark absorptive smoke rolling across the matte floor toward the warm amber sanctuary of the elevator.

## 2. Single Source of Truth

All UI elements, gameplay signals (emerald switch/EXIT, hazard yellow, danger crimson, elevator amber), and Act 1–3 corporate floors read from `AllOfTheLights.ArtPalette` (`Assets/_Project/Scripts/Runtime/Core/ArtPalette.cs`). Thematic Act 4–5 realms may define bespoke PBR material palettes and lighting moods so long as gameplay signal colors remain unmistakably legible. Default Unity Lit materials and untinted default UI sprites remain forbidden.

## 3. Gameplay Color Language (Strictly Reserved)

| Signal | Palette Color | Hex | Meaning |
| --- | --- | --- | --- |
| Lit Safety / Sanctuary | Warm Fluorescent / Elevator Amber | `#F5F1E2` / `#F5CA88` | Lit zones & Elevator Cabin safe zone |
| Night / Silhouette | Silver Moonlight + Indigo Gradient Shadow | `#7FB5F0` / `#080D1A` | Non-lethal darkness; keeps architecture readable |
| Advancing Threat | Dark Absorptive Volumetric Smoke (`VolumetricHorrorFog.shader`) | `#060A0D` / `#162126` | CS2-style Beer-Lambert raymarched smoke that swallows light & self-shadows under flashlight |
| Action / Wayfinding | Emerald Signal Green | `#34F29E` | Active switch LEDs, `EXIT` signs, Through-Wall Elevator Highlight, unlocked escape button |
| Warning / Blocked | Hazard Yellow + Strobe Crimson | `#E0A928` / `#F0382B` | Fog vents, locked Exit Stairs, locked elevator button, final `6 / 6` HUD |

## 4. Environment, Material & Camera Rules

- **Tiered PBR Surface Finishes (Matte on `Low`, Full Real-Time PBR on `Recommended`):** Every wall gets baseboards (`0.12m`) & ceiling crown trim (`0.08m`). Dry plaster walls, carpets, and acoustic ceilings keep restrained roughness (`0.05–0.18`), while wet pool ceramics, polished marble, terrazzo, brushed metals, puddles, and glass use full physically based smoothness (`0.45–0.95`), `_EnvironmentReflections On`, per-room Box-Projected Reflection Probes, and URP Decals on `Recommended`. On `Low`, surfaces scale down to lightweight matte finishes.
- **Liminal Frutiger Aero / Mirror's Edge Touches:** Crisp sterile plaster walls, sleek horizontal aqua-cerulean architectural accent stripes in lobbies/corridors, frosted aqua glass interior partitions and exterior moonlight windows.
- **Diegetic Signage:** Real crisp text textures on overhead `EXIT` signs, `STAIRS — LOCKED` door plates, and diagonal yellow-black hazard stripes on `FogVent` collars.
- **Camera & Per-Floor Post-Processing (URP 17.3 Forward+, HDR ON):** ACES Tonemapping, Bloom (`0.38 @ 1.05` baseline), Vignette (`0.20–0.24`), Color Adjustments, subtle Film Grain, clean physical inner/outer cone Flashlight (`24°/58°`). Every floor may apply its own Post-Processing Volume override (color grading, exposure, bloom), and all effects obey the player's Graphics & Comfort settings (`Low / Recommended`, Brightness, FOV, Reduce Flash).
- **Scale Metrics:** Ceiling `3.2m`, Standing Eye `1.62m`, Crouch Eye `0.90m`, Doors `1.335m × 2.27m` (airtight inside `1.32m × 2.25m` jamb opening), Switches `1.45m`, Corridors `3.6–4.0m`.

## 5. Geometry & Anti-Z-Fighting Regulations (Mandatory for All Future Floors)

1. **Perpendicular Wall Axis & End-Cap Trim Separation:** Never place `alongX` and `alongZ` walls/trims/stripes on identical coplanar depths. All `alongZ` wall bodies, baseboards, crown trims, aero stripes, and glass partitions use a deterministic `-0.004m` thickness offset and `-0.004m` trim-height separation relative to `alongX` segments. Additionally, all wall trims (`Baseboard`, `Crown`, `AeroStripe`, window/glass frames) inset their length by `0.004m` (`2mm` per end) so trim end-caps never Z-fight wall end-caps.
2. **Corner & Portal Finishing:** Glass partition corners (e.g., Atrium cores) always receive brushed-steel vertical corner posts (`0.30 × 3.2 × 0.30m`); outer drywall corners miter cleanly (`±WallT * 0.5f` on `alongX`); elevator, arch, and door frames wrap `0.31m` deep over wall + baseboard (`0.282m`), with lintels `4mm` wider (`0.314m`) than jambs so upper joints never Z-fight.
3. **Doorway Headers & Slab Seams:** All headers sitting between wall segments use `WallT - 0.004m` (`alongX`) or `WallT - 0.008m` (`alongZ`) thickness. Floor slabs stop cleanly at `X = -14.12m` so they never overlap the persistent `CabinFloor`, bridged by a raised `6mm` brushed-steel elevator threshold plate.
4. **Floor Decals / Rugs / Guide Strips:** Every layered floor element must maintain at least `0.005m` vertical clearance from surfaces underneath or be placed strictly non-overlapping (e.g., Lobby guide strips flank cleanly outside the runner rug).
5. **Airtight Closed Doors & Locked Stairs:** Door leaves (`1.335m × 2.295m`, `y: -0.025..2.27m`) must overlap frame jambs (`±0.66m`), top lintel (`2.25m`), and tuck `2.5cm` into `FloorSlab` so neither visual cracks nor shadow-bias leaks ever appear underneath, and snap to exact `0.0°` when closed. Locked stair doors use full steel frames (`0.31m`) and oversized slabs (`1.44m × 2.305m`, `y: -0.025..2.28m`).
6. **Vent & Prop Clearance:** Wall-mounted `FogVent` shafts must sit strictly on door-free walls (`>= 2.0m` away from any doorway).

## 6. Zero-Light-Leak & Tiered Lighting Regulations

Follow [AGENTS.md](../AGENTS.md) **Patch #1** (Zero Light Leaks, `AccentFillLight` bounce fill exception, adaptive bias on large/sun lights), **Patch #7** (Reflection Probes / Custom Shaders / Visual Fidelity Gate), and **Patch #8** (`Low` Matte / `Recommended` Real-Time). Always pass `All of the Lights -> Audit Scene & Prefabs (Zero Light Leaks)` (`LightLeakAuditor.RunFullAudit()`) before committing.
