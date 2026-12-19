# All of the Lights

Dec 19, 2026 · @Naufal Aqil

## Overview

All of the Lights is a **story-driven** first-person psychological horror game in which a night guard closes a building floor by floor: he switches off every light by hand, then sprints back to the elevator through the dark before what the dark releases catches him. The first three floors present an ordinary shift that gradually feels wrong. After that, the elevator begins a loop and carries him through increasingly absurd liminal spaces under the watch of a **narrator-villain** (the building's voice).

> **Scope note:** Development focuses on the **story campaign** first. The roguelite / upgrade-draft structure is deferred to a future **Infinite Mode** once the core story game is solid.

| Item | Decision |
| --- | --- |
| Genre | First-person psychological horror (story-driven; Infinite/roguelite mode later) |
| Engine | Unity (Unity 6.3 LTS / URP Forward+) |
| Visual style | 3D first-person, low-poly assets with realistic lighting |
| Platform | PC (Steam) — Keyboard & Mouse first, Controller later |
| Team | Small team, 2–5 people |
| Time per floor | 2–4 minutes (medium-tight floor layouts with 8–10 switches; 6 switches for v0.1 greybox) |
| Storytelling and rule-teaching model | Portal 2: one new rule at a time, then combine, guided/taunted by a narrator-villain |
| Liminal tone model | The Exit 8: familiar spaces that slowly become wrong |

### Design pillars

1. **Plan, execute, escape.** Every floor is a route-planning problem, followed by a sprint. Tension comes from the choices the player makes, not from cheap scripted jumpscares.
2. **The player causes the horror.** The player turns off their own safety, so the chase always feels like their fault.
3. **One rule at a time.** Each space changes one rule, taught safely before it is used against the player.
4. **The elevator is the story.** It is the only constant, so every change to it is personal and meaningful.

## Core loop

Every floor follows the same six steps, takes 2–4 minutes, and ends at the elevator. The shape stays consistent; the space's rules and threats evolve.

1. **Ride.** The elevator arrives. Its sounds, buttons, lights, and the narrator-villain telegraph the tone or rule of the next floor.
2. **Enter and read.** The player steps out from the elevator lobby (next to locked Exit Stairs) and reads the floor layout, doors, vents, and switch locations.
3. **Patrol.** The player navigates rooms/doors and switches off every light zone, in any order they choose. Switching a light off briefly reveals a minimal progress HUD (`X / N`), which can later be subverted for psychological horror twists. The floor grows darker with each switch.
4. **Last switch.** Switching off the final light triggers the turn. Hijacked ventilation shafts release the space's fog wave (and/or rule-specific hazards), while overhead EXIT signs illuminate the way back toward the elevator.
5. **Rush back.** The player sprints back to the elevator in the dark, guided by their flashlight, overhead EXIT navigation signs, and the through-wall elevator highlight.
6. **Escape and descend.** The elevator carries the player to the next floor, where rules, layout, or ambience shift slightly.

### Decisions that drive the loop

- **Route planning & counterplay.** Switch order is free, so early floors let the player plan an easy route back. Later floors keep switches out of the elevator lobby (placed in far wings/rooms), and the **narrator-villain** explicitly notices player optimization—e.g., taunting *"uhh, that seemed too easy for you"* and moving a switch right in front of the player.
- **Navigation under pressure.** Opening/closing doors, tracking which zones remain lit, and remembering corridors from patrol directly pay off during the dark sprint back.

### Anomalies

There is no anomaly-spotting checklist. Anything wrong in a space is atmosphere, narrative foreshadowing, and psychological unease—never a graded quiz.

## Core mechanics

These systems carry the game. Items marked "To test" or "Open" still need validation during prototyping.

| System | How it works | Status |
| --- | --- | --- |
| Player movement | First-person controller with walk, **unlimited sprint**, and **crouch**. **No jump** (preserves grounded horror scale). | Decided |
| Light switches | **8–10 switches** on full medium-tight floors (**6 switches** in v0.1 greybox). Instant tap (`E`), **one-way** (once off, cannot be turned back on by player) with tactile click & brief flicker. Each switch turns off **1 zone** (a room or corridor light group). Elevator lobby stays switch-free after early teaching moments. | Decided |
| Doors | Rooms have **openable/closable doors** (`E`) that add navigation friction, sightline control, and **temporarily delay fog flood-fill (~2–3s)** when closed—giving closing doors behind you tactical value during escape. | Decided |
| Darkness & ambient light | Turning off each zone darkens the floor. Retain a **subtle ambient light** (plus **moonlight through exterior windows** on normal floors 1–3) so the room silhouette stays readable and visually distinct from the fog's shade. | Decided |
| Flashlight | The player's only mobile vision tool. **Unlimited** (no battery limit in core loop). **Starts OFF** at floor start, **automatically switches ON immediately when the last switch is flipped off**, and remains manually toggleable anytime with **`F`**. | Decided |
| Minimal HUD | Hidden during normal play; **briefly reveals switch count (`X / N`) only when flipping a switch**. Enables future horror twists (e.g., totals changing unexpectedly). | Decided |
| Last-switch turn | Switching off the final light triggers the fog release from ventilation points, activates bright overhead EXIT guidance, and turns on the **through-wall elevator highlight**. | Decided |
| Elevator & wayfinding | Always placed beside **locked Exit Stairs**. Cabin is a **safe zone** and remains open even if fog reaches the lobby outside. Escape requires entering the cabin and **pressing the elevator close/panel button (`E`)** (unlocked only after all switches are off). Wayfinding via **bright overhead EXIT signs** + **through-wall elevator highlight** (activated after the last switch). | Decided |
| Lit-area safety | Whether lit zones repel/deter monsters that roam before the last switch. | To test |
| Early scares | Subtle ambience, narrator cues, and (on designated floors) monsters already active before the last light. | Decided (per-floor) |

### Threat types

Two base threat types carry the game, used alone or combined depending on the floor:

- **Fog wave (Flood-Fill).** Released from **warning-marked ventilation shafts** (later framed narratively as hijacked vents) placed far from the elevator. Rather than moving in a straight line or chasing the player directly, the fog spreads via **path-distance flood-fill (grid / NavMesh)** like water flowing through corridors and doorways, **closing up toward the elevator**. Closed doors temporarily **hold/delay fog propagation (~2–3s)** before it seeps through. Its shade is visually distinct from ordinary dark rooms. Contact with the fog **drains the player over 4 seconds until death**, with **no recovery** until the floor is completed. Even if fog reaches the lobby first, the elevator stays open as a safe zone so the player can desperately dash through the fog edge if they still have drain time left.
  - *Act 1 pacing:* On Floors 1–2, the fog moves **very slowly**—meant to evoke a subtle *"what is that? nevermind"* reaction. On Floor 3, it becomes noticeably faster so the player realizes something is genuinely wrong. (Greybox v0.1 ships with swappable ScriptableObject presets: `Act1_Slow`, `Act1_Floor3`, and `Tense_Chase`, defaulting to tense/Floor-3 speed for core-loop testing.)
- **Hunting monsters.** Floor-specific creatures (each with its own brief and floor placement). Unlike the last-switch fog, **monsters can operate outside the fog** and on certain floors are **present from the start** of the patrol. Uses NavMesh pathfinding with readable sight/hearing models.

### Tuning targets

- **Chase speed.** Tuned per floor: barely noticeable on Floors 1–2, alarming on Floor 3, and deadly-but-fair from the Secret Floor onward so a player only just makes it back from the farthest switch.
- **Route length.** Medium-tight floor layouts with 8–10 switches (6 in v0.1 greybox) that naturally support 2–4 minute full floors once doors and room exploration are included.
- **Readability.** The player can always distinguish fog from darkness, and always locate the elevator via overhead EXIT signs and the through-wall highlight.

## Run structure and 8-Act Campaign Outline

The story campaign spans **8 contrasting Acts** so no single visual theme ever drags. Floors 1–3 build an ordinary routine with subtle unease; Acts 2–7 break reality with bold biome shifts, unique Portal 2-style rules, Joker-like narrator chaos, and 3 distinct monsters; Act 8 brings the loop home for the psychological climax. *(Full living outline & monster roster maintained in the `Story Outline (8 Acts)` tab of the Production Tracker Google Sheet.)*

| Act | Title | Spaces / Floors | Signature Twist & Setpiece | Threat / Monster |
| --- | --- | --- | --- | --- |
| **Act 1** | The Closing Shift | Hotel Lobby (`L`) → Floor 1 → Floor 2 → Floor 3 | Matte hotel routine; F1–2 pure tutorial (no fog); F3 introduces first slow dark fog (`0.65 c/s`) + auto-flashlight click | Slow creeping dark fog (F3 only) |
| **Act 2** | Off the Blueprint | Floor 4 (Switch Hallway) → Secret Floor (`B-?`) | Hallway full of 40+ switches (decoy puzzle) + Narrator route-cheese switch relocation → un-cancellable Secret Floor | Fast fog + **MON-01: The Listener** (blind, hunts strictly by sound) |
| **Act 3** | Going Up, Not Down | Broken Lift → Impossible Stairs → Flooded Sub-Pool | Elevator jams mid-escape → force open Locked Exit Stairs → Escher abyss below forces sprint UP → Flooded Pool (lights off = water rises) | Fog + rising water + **MON-02: The Dark-Stalker** (grows aggressive as lights go off) |
| **Act 4** | The High Rise | Midnight Skyscraper / Glass Observatory | Dizzying open-air skyscraper heights + puzzle-parkour walkways / light-powered bridges | Fast fog + **MON-03: The Watcher** (Weeping Angel — freezes in sight/flashlight) |
| **Act 5** | Freefall | Plummeting Elevator → Empty 90s Mall | Elevator cables snap & drop to a random floor; damaged flickering flashlight → navigate vast Mall via sound & `EXIT` signs | **MON-03 (Weeping Angel) + MON-01 (Listener)** combo |
| **Act 6** | Mirage Wing | Fractured Hotel (Hallucination Halls) | Multiple-elevator hallucination (fake highlights & shafts) + unreliable HUD totals (`9/8`) | **MON-02 (Dark-Stalker)** + fake lift traps + fast fog |
| **Act 7** | The Furnace | Infernal Mechanical Core ("Hell" Sub-Level) | Blistering crimson-ember furnace core; switches kill cooling vents → ash fog + rotating gauntlet | All 3 Monsters + multi-vent furnace ash fog |
| **Act 8** | Lights Out | Copy of Guard's Home → Final Hotel Lobby | Quiet domestic calm after Hell → final switch reveals truth beneath the loop (ending choice: obey vs. leave one light on) | Psychological dread + Final Collapse |

### Teaching new rules (Portal 2 pattern)

1. **Introduce.** A new rule appears in a simple, safe space.
2. **Test.** The next space forces the player to use it under pressure.
3. **Twist.** A later space reverses the rule or combines it with an earlier one (with the narrator-villain reacting to how the player solves or cheeses it).

Example space rules (proposals to test):

| Space | Example rule |
| --- | --- |
| Offices | Lights must go off in a set pattern, or narrator moves a switch after noticing player cheese. |
| Flooded pool | Switching off lights makes the water rise. |
| Mall | The flashlight is gone, so the player navigates by sound & EXIT beacons. |
| The player's home | A change that only the player would notice. |

### The loop as story

On death, the player wakes/restarts within the loop. Proposals to test: waking at the start of the shift or current act with subtle shifts so returning players notice details before the narrator explains them.

### Open structure questions

- Whether there is one secret floor or a series of them leading into the Descent.
- Exact floor count and monster roster/briefs for the Descent.
- Checkpoint / death-restart structure for the story campaign (restart floor vs. restart act vs. narrative loop).

## Tone and narrative hooks

- **Psychological horror, not combat.** The player cannot fight. Fear comes from darkness, sound, space, and the sprint.
- **Absurd, not random.** Each liminal space escalates strangeness while echoing the guard's life.
- **Narrator-villain (the building's voice).** Intercom voice evolving from polite corporate PA → dry snark → **Joker-style sarcastic evil madness** (mocking shortcuts, laughing during jammed/falling lifts, rewriting floors, gaslighting the HUD) → chilling quiet reflection in Act 8.
- **Self-doubt tools.** Fake resets, unreliable HUD/switch totals, an unreliable clock, and notes in the guard's own handwriting.
- **Lights as ritual.** Switching off lights becomes the central ritual, suggesting the guard himself keeps feeding the darkness.

### Candidate endings

Undecided. Candidates: the guard is dead, serving the loop as punishment, dreaming, or feeding the building—with a Portal 2-style recontextualization twist at the end.

## Future Mode: Infinite / Roguelite Mode (Post-Story)

Deferred until the story campaign core is proven. Will add:
- **Upgrade draft** (choose 1 of 3 modifiers between floors: Pure buff `+`, Trade-off `+-`, Risk/reward `-+`).
- **Modifier stack** (run speed, fog speed, switch count, etc.) and optional in-run currency/shop.
- Procedural or remixed floor variations for endless replayability.

*(Architecture note: keep gameplay values in `ScriptableObject` configs / modifier-friendly properties so Infinite Mode can hook in cleanly later without blocking the story campaign.)*

## Technical notes (Unity)

The main technical risks are switchable real-time lights, dark-vs-fog visual distinction, and grid/NavMesh flood-fill fog propagation.

| Area | Decision / Recommendation |
| --- | --- |
| Render pipeline | **URP 17.3.0 with Forward+** (already active in `PC_Renderer.asset`). Handles multiple real-time switchable lights well; manage shadow-casting light count & shadow atlas budget per zone. |
| Switchable lights | Real-time/mixed zone lights controlled per `LightZone` (each switch toggles a zone group + emissive ceiling fixtures). Subtle ambient + moonlight on Act 1 exterior windows. |
| Fog threat | **Flood-fill propagation** over a floor grid / NavMesh from warning-marked ventilation nodes toward the elevator. Distinct fog shade/color vs. ambient darkness so it reads clearly in FPS. Drain-to-death damage model. |
| Monster AI | NavMesh pathfinding with sight/hearing models; supports spawning/roaming outside fog from floor start (implemented after core loop prototype). |
| Data-driven design | `FloorConfigSO` / rule hooks as ScriptableObjects so speeds, fog drain, switch counts, and floor rules can be tuned live in the Inspector. |
| Audio | Spatial audio for switch clicks, door creaks, vent hiss, fog roar, and elevator chimes. |
| Input | Unity Input System (New Input System only). Keyboard + Mouse for v0.1; Controller bindings later. |

### Prototype order

1. **Mechanics Prototype (v0.1 — Current Focus):** Single greybox office floor with 6 zone switches (kept out of elevator lobby), openable/closable doors, FPS controller (unlimited sprint + crouch, no jump), unlimited flashlight, minimal HUD on switch flip, vent-origin flood-fill fog closing toward the elevator (drain-to-death), through-wall elevator highlight + locked Exit Stairs + overhead EXIT signs, and win/lose/instant-restart loop.
2. **Act 1 Polish & Multi-Floor Flow:** Floors 1–3 progression, slow-to-fast fog escalation, moonlight exterior windows, narrator voice-line hooks.
3. **Secret Floor & Monsters:** First monster brief implementation (roaming outside fog), first unique floor rule, narrator switch-relocation twist.
4. **Vertical Slice & Campaign:** Full liminal spaces, final lighting/audio, story ending.
5. **Post-Story:** Infinite / Roguelite mode with upgrade drafts.

## Open questions

Tick each one once decided and move the answer into the matching section.

- [x] Default threat for the main loop: **Flood-fill Fog Wave** from hijacked vents closing toward elevator (drain-to-death) + **floor-specific Monsters** that can roam outside fog.
- [x] Should the flashlight have a battery or flicker limit? **No — unlimited flashlight** (player's only vision).
- [x] Movement kit: **Unlimited sprint + Crouch, no Jump**.
- [x] Scope priority: **Story campaign first**; Roguelite / Upgrade Draft deferred to **Infinite Mode**.
- [x] Elevator wayfinding: **Through-wall highlight + locked Exit Stairs + bright overhead EXIT signs**.
- [x] Switch counter UI: **Minimal HUD revealed briefly only when flipping a switch**.
- [x] **Doors vs. Fog flood-fill:** Closed doors temporarily delay/hold fog (~2–3s) before it seeps through.
- [x] **Elevator escape trigger:** Manual button press (`E`) inside elevator cabin (active only after all switches are off).
- [x] **Fog reaching elevator & drain recovery:** Elevator remains open as a safe zone (player can still dash through fog outside if drain hasn't run out). Drain takes **4 seconds** to kill and **does not recover** until the floor ends.
- [x] **Switches & Flashlight & Highlight details:** One-way switches; through-wall elevator highlight activates after the last switch; flashlight starts OFF on lit floors, **auto-switches ON immediately on the last switch**, and remains manually toggleable via `F`.
- [ ] **Lit-area safety:** Tested specifically via **MON-02 (The Dark-Stalker)** in Act 3.
- [x] **Monster roster & briefs:** 3 core monsters locked in `Story Outline (8 Acts)` (**MON-01 Blind Listener**, **MON-02 Dark-Stalker**, **MON-03 Weeping Angel**).
- [x] **Campaign structure:** 8 high-contrast Acts locked in `Story Outline (8 Acts)` & `Level Design` tabs.
