# Art Bible — *All of the Lights*

Locked: Dec 19, 2026 · Phase 2 Approved (`A1=A, A2=Approved, A3=1, A4=1, A5=Liminal Frutiger Aero × Portal × Backrooms × Mirror's Edge`)

## 1. Core Art Identity (3-Line Bible)

1. **Style Statement:**
   *"Clean liminal low-poly architecture infused with sterile corporate Frutiger Aero & Mirror's Edge clarity, lit by realistic URP light and shadow — where gleaming white-and-glass spaces invert into moody Backrooms darkness the moment the player switches off the lights."*
2. **Master Palette:**
   Sterile corporate white plaster `#D8DEE2`, charcoal trim `#2A3038`, waxed linoleum slate `#323942`, acoustic ceiling `#8E969C`, brushed steel `#7A8692`, translucent Frutiger Aero aqua glass `#6EC4DE`, deep indigo-slate gradient shadow (`#080D1A` → `#030509`), warm fluorescent `#F5F1E2`, silver moonlight `#7FB5F0`, tungsten flashlight `#FFF3D9`, sanctuary elevator amber `#F5CA88`, dark light-absorbing volumetric smoke (`#060A0D` core / `#162126` rim), emerald wayfinding `#34F29E`, hazard yellow `#E0A928`, strobe danger crimson `#F0382B`.
3. **Light Story & Mood:**
   Act 1 opens inside a suspiciously clean, gleaming 2 AM corporate building — glossy tile reflections, frosted aqua glass, soft warm-white fluorescents, and cool silver moonlight. Each light switch strips away that sterile comfort into deep indigo-blue shadows (never dead pitch gray), leaving only a soft tungsten flashlight cone, emerald overhead `EXIT` signage, red hijacked vents, and thick pitch-dark absorptive smoke (CS2-style volumetric raymarched) rolling across the waxed floor toward the warm amber sanctuary of the elevator.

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

- **No Bare Planes:** Every wall gets charcoal baseboards (`0.12m`) & ceiling crown trim (`0.08m`); floors use crisp square-tile linoleum with satin smoothness (`0.56`) to catch specular reflections; ceilings use acoustic grid panels; doors have steel frames, kickplates, handles, and room plaques.
- **Liminal Frutiger Aero / Mirror's Edge Touches:** Crisp sterile plaster walls, sleek horizontal aqua-cerulean architectural accent stripes in lobbies/corridors, frosted aqua glass interior partitions and exterior moonlight windows.
- **Diegetic Signage:** Real crisp text textures on overhead `EXIT` signs, `STAIRS — LOCKED` door plates, and diagonal yellow-black hazard stripes on `FogVent` collars.
- **Camera & Post-Processing (URP 17.3 Forward+, HDR ON):** ACES Tonemapping, Bloom (`0.38 @ 1.05`), Vignette (`0.24`), Color Adjustments (`Contrast +10, Saturation -5`), subtle Film Grain (`Thin1, 0.14`), clean physical inner/outer cone Flashlight (`24°/58°`). Zero heavy VHS distortion.
- **Scale Metrics:** Ceiling `3.2m`, Standing Eye `1.62m`, Crouch Eye `0.90m`, Doors `1.335m × 2.27m` (airtight inside `1.32m × 2.25m` jamb opening), Switches `1.45m`, Corridors `3.6–4.0m`.

## 5. Geometry & Anti-Z-Fighting Regulations (Mandatory for All Future Floors)

1. **Perpendicular Wall Axis & End-Cap Trim Separation:** Never place `alongX` and `alongZ` walls/trims/stripes on identical coplanar depths. All `alongZ` wall bodies, baseboards, crown trims, aero stripes, and glass partitions use a deterministic `-0.004m` thickness offset and `-0.004m` trim-height separation relative to `alongX` segments. Additionally, all wall trims (`Baseboard`, `Crown`, `AeroStripe`, window/glass frames) inset their length by `0.004m` (`2mm` per end) so trim end-caps never Z-fight wall end-caps.
2. **Corner & Portal Finishing:** Glass partition corners (e.g., Atrium cores) always receive brushed-steel vertical corner posts (`0.30 × 3.2 × 0.30m`); outer drywall corners miter cleanly (`±WallT * 0.5f` on `alongX`); elevator, arch, and door frames wrap `0.31m` deep over wall + baseboard (`0.282m`), with lintels `4mm` wider (`0.314m`) than jambs so upper joints never Z-fight.
3. **Doorway Headers & Slab Seams:** All headers sitting between wall segments use `WallT - 0.004m` (`alongX`) or `WallT - 0.008m` (`alongZ`) thickness. Floor slabs stop cleanly at `X = -14.12m` so they never overlap the persistent `CabinFloor`, bridged by a raised `6mm` brushed-steel elevator threshold plate.
4. **Floor Decals / Rugs / Guide Strips:** Every layered floor element must maintain at least `0.005m` vertical clearance from surfaces underneath or be placed strictly non-overlapping (e.g., Lobby guide strips flank cleanly outside the runner rug).
5. **Airtight Closed Doors & Locked Stairs:** Door leaves (`1.335m × 2.27m`, `y: 0.00..2.27m`) must overlap frame jambs (`±0.66m`) and top lintel (`2.25m`) with zero see-through perimeter gaps, and snap to exact `0.0°` when closed. Locked stair doors use full steel frames (`0.31m`) and oversized slabs (`1.44m × 2.28m`).
6. **Vent & Prop Clearance:** Wall-mounted `FogVent` shafts must sit strictly on door-free walls (`>= 2.0m` away from any doorway).
