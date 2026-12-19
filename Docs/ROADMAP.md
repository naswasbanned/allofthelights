# Roadmap & Audit Checklist — *All of the Lights*

Papan audit utama pengembangan *All of the Lights*. Setiap fase dianggap selesai apabila seluruh **Deliverables** dan **Audit Gate** terpenuhi.

---

## Phase 0 — Environment & Repo Baseline [DONE]
- [x] Unity CLI `1.4.0` terinstall & tersambung ke Unity `6000.3.28f1` (`com.unity.pipeline` v1.2.0)
- [x] Auto-Tick (`16ms`) & `Run In Background` aktif
- [x] Struktur `Assets/_Project/` + `.asmdef` terpisah (`Runtime` & `Editor`, support `[MethodReload]`)
- [x] `.gitignore` mengecualikan `AgentScripts/` & `Screenshots/`
- [x] GDD v1 tersimpan di `Docs/GDD.md`
- [x] Repo dipush ke `https://github.com/naswasbanned/allofthelights.git`

**Audit Gate:** `unity status` = `ready`, `consoleErrors == 0`, baseline commit aman (`bf30a89`).

---

## Phase 1 — Core Loop Prototype v0.1 (Greybox) [DONE]
- [x] FPS Controller: Walk, Unlimited Sprint (`Shift`), Crouch (`Ctrl`/`C`), No Jump
- [x] Unlimited Flashlight (`F` saja, mulai OFF) + Interaksi instan (`E`) anti self-hit saat diam
- [x] 6 Light Zones + 6 one-way switches (bebas dari Elevator Lobby) + flicker sequence
- [x] Pintu buka-tutup (`E`) + Exit Stairs terkunci di sebelah lift
- [x] Physical `FogVent` (louver, hazard bar, strobe merah, smoke plume) + edge-based airtight flood-fill fog
- [x] Pintu tertutup menahan fog ~2.5 detik; drain kumulatif 4 detik tanpa recovery; kabin lift = safe zone
- [x] Wayfinding pas last switch: overhead EXIT signs + through-wall Elevator Highlight (`ZTest Always`)
- [x] Manual escape via tombol panel di dalam kabin lift + Win/Lose overlay + `[R]` instant restart
- [x] 3 swappable `FloorConfigSO` presets (`Act1_Slow`, `Act1_Floor3`, `Tense_Chase`)
- [x] Procedural spatial SFX untuk semua interaksi & bahaya

**Audit Gate:** Play Mode verified (standing switch OK, fog 0% wall bleed, escape loop OK, `consoleErrors == 0`, commit tagged `v0.1-core-loop`).

---

## Phase 2 — Art Direction (*Art Bible*) & Look-Dev Slice [DONE]
- [x] Kunci **Art Bible** (`Docs/ART_BIBLE.md`): Clean Liminal Low-Poly + Realistic PBR (Frutiger Aero x Portal x Mirror's Edge x Backrooms)
- [x] Single-source palette `ArtPalette.cs` + procedural textures (`FloorTiles`, `CeilingGrid`, `WallPlaster`, `HazardStripes`, `EXIT`, `LOCKED`)
- [x] Full Look-Dev pass di `Greybox_CoreLoop.unity`:
  - [x] Baseboard/crown trim, strip Frutiger Aero aqua, partisi kaca buram, trim pintu/lift/fixture
  - [x] Trilight gradient indigo ambient + URP Global Volume (HDR, ACES, Bloom, Vignette, Color Adjustments, Film Grain `Thin1 0.14`)
  - [x] Physical `SpotLight` falloff (`24°/58°`) & `EXIT` sign menghadap lurus ke jalur lari
  - [x] **CS2-style Volumetric Raymarched Dark Smoke** (`VolumetricHorrorFog.shader`, Beer-Lambert absorption, 48-step 3D billow FBM, 2-step self-shadowing, 4x wall-clamped density volume)

**Audit Gate:** Machine audit hijau (`DefaultMatHits=0`, HDR & Volume aktif), visual scorecard semua sumbu 4/5, smoke diverifikasi 0% wall bleed, `consoleErrors == 0`, user approved, commit tagged `v0.2-lookdev`.

---

## Phase 3 — Multi-Floor Elevator Flow & Act 1 (Floors 1–3) + Narrator Hook [IN PROGRESS]
- [x] **Floor Manager & Multi-Floor Transition:**
  - [x] Ride sequence di dalam lift (pintu tutup -> getaran/suara lift bergerak -> floor indicator `L -> ▲ 1 -> ▲ 2` -> swap prefab lantai -> pintu buka)
  - [x] Data-driven `FloorDefinitionSO` & `FloorInstanceRoot` (layout prefab, `FloorConfigSO`, bounds fog per lantai)
- [x] **Act 1 Tutorial & Slow Fog Progression (`Lobby -> F1 -> F2 -> F3`):**
  - [x] Hotel Lobby pembuka aman (`L`, 0 saklar, lift langsung naik)
  - [x] Floor 1 (`1`, 6 zona, pintu **2 arah**, **NO fog** — murni tutorial)
  - [x] Floor 2 (`2`, Atrium Loop bersih tanpa uncanny/vent clipping, 8 zona, pintu **2 arah**, **NO fog**)
  - [x] Floor 3 (`3`, 7 zona, **fog lambat pertama `0.65 c/s`**, 2 ventilasi bersih bebas pintu)
  - [x] Optimasi awal: hapus 48 cubemap shadow pass lampu plafon, `ShadowCastingMode.Off` pada trim dekoratif, fast shadow proxy di `VolumetricHorrorFog.shader`, 20 Hz density upload (~377–403 FPS di Editor)
- [x] **Narrator-Villain Intercom System:**
  - [x] `NarratorLineSO` + `NarratorController` + PA chime + HUD subtitle bar (12 lines wired)

**Audit Gate:** `Lobby -> F1 -> F2 -> F3` + pintu 2 arah + optimasi FPS terverifikasi di Play Mode (0 error, tagged `v0.3-act1-rev1`). Menunggu playtest ulang user.

---

## Phase 4 — Secret Floor, Monster System & Portal-2 Floor Rules
- [ ] Modular floor rule architecture (`IFloorRule`), termasuk twist narrator memindahkan saklar
- [ ] Secret Floor (Act 2 Break): nomor lantai rahasia, ambience berubah total
- [ ] Monster AI Framework (NavMesh, berkeliaran di luar fog, aktif sejak awal lantai, uji *Lit-Area Safety*) + Monster #1

**Audit Gate:** Secret Floor + Monster #1 playable sampai escape/death, NavMesh mulus melewati pintu, `consoleErrors == 0`, commit tagged `v0.4-secret-floor`.

---

## Phase 5 — Vertical Slice Polish (Audio, Shell, Settings & Feel)
- [ ] Title Screen, Pause Menu, Settings (Audio Mixer, Sensitivity, FOV, Display)
- [ ] Audio Mixer routing, real SFX/ambient drones, spatial mix
- [ ] Save/Loop state & Controller support + subtitle accessibility
- [ ] Profiling URP Forward+ & standalone Windows build test

**Audit Gate:** Build `.exe` stabil >= 60 FPS, lolos `visual-scorecard`, `consoleErrors == 0`, commit tagged `v0.5-vertical-slice`.

---

## Phase 6 — Full Story Campaign & Post-Story Infinite Mode
- [ ] Act 3 Descent spaces (Endless Offices, Flooded Pool, Empty Mall, Guard's Home) + sisa monster roster
- [ ] Story climax & Portal-2 style ending
- [ ] Post-Story Infinite / Roguelite Mode (Upgrade Draft `+`, `+-`, `-+` & modifier stack)

**Audit Gate:** Full campaign playable start-to-credits + Infinite Mode bebas softlock.
