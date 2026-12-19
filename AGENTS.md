# AGENTS.md — Mandatory Engineering & Floor-Building Patches (*All of the Lights*)

Every agent modifying scenes, prefabs, floors, lights, or materials in this repository **MUST** obey these mandatory patches. Read [Docs/ART_BIBLE.md](Docs/ART_BIBLE.md) and [Docs/GDD.md](Docs/GDD.md) for full context.

## IMPORTANT PATCH #1 — Zero Light Leaks (MANDATORY ON EVERY FLOOR & LIGHT)
Never leave any light unshadowed or allow light to bleed through solid walls, ceilings, floors, or closed doors.

1. **NO `LightShadows.None` on any real-time light:** Every light in the game (ceiling fixtures, lobby lights, elevator cabin, moonlight spots, `EXIT` sign glow, `FogVent` warning strobe, switch indicator LEDs, flashlight, monster lights) MUST cast shadows (`LightShadows.Soft` or `LightShadows.Hard`).
2. **NO `LightType.Point` for room/fixture/sign/vent/switch lights:** Point lights burn **6 cubemap shadow faces** each, overflowing the shadow atlas and tanking FPS. Always route lights through `AllOfTheLights.LightingStandards.ApplyZeroLeakSpot(...)` (`Assets/_Project/Scripts/Runtime/Core/LightingStandards.cs`):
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
- Add brushed-steel corner posts (`0.30 × 3.2 × 0.30m`) at every perpendicular glass partition corner.
- Closed door leaves (`1.335m × 2.295m`, `y: -0.025..2.27m`) must overlap frame jambs (`±0.66m`), lintel (`2.25m`), and tuck `2.5cm` into `FloorSlab` (so shadow bias never leaks under closed doors!), and snap to exact `0.0°` in `DoorController`.
- Keep floor slabs ending at `X = -14.12m` so they never overlap persistent `CabinFloor`; maintain `>= 0.005m` vertical separation on floor decals/rugs (or place non-overlapping).

## IMPORTANT PATCH #3 — Palette, Fog & Multi-Floor Standards
- Single source of color truth: `AllOfTheLights.ArtPalette` (`Assets/_Project/Scripts/Runtime/Core/ArtPalette.cs`). No `Default-Material` or hardcoded hex colors.
- Mount `FogVent` shafts strictly on solid door-free walls (`>= 2.0m` from doorways).
- Run `console status` (`0` errors) and keep Unity scratch scripts in `AgentScripts/` and captures in `Screenshots/` (both gitignored).
