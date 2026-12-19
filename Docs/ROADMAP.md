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

**Audit Gate:** Play Mode verified (standing switch OK, fog 0% wall bleed, escape loop OK, `consoleErrors == 0`, playtest approved).

---

## Phase 2 — Art Direction (*Art Bible*) & Look-Dev Slice [NEXT]
- [ ] Kunci **Art Bible** (`Docs/ART_BIBLE.md`): sub-gaya 3D low-poly, fixed color palette, aturan material/tekstur, target post-processing
- [ ] Upgrade **1 Look-Dev Slice** (Lobby Lift + 1 Koridor + 1 Ruangan):
  - [ ] Lighting & shadow atlas tuning di URP Forward+ (siluet, moonlight, flashlight feel)
  - [ ] Upgrade visual `HorrorFogCell` & `FogVent` sesuai Art Bible
  - [ ] Upgrade prop kunci (pintu, saklar, panel lift, EXIT sign)
  - [ ] First-person camera/HUD polish sesuai arah visual

**Audit Gate:** 4 sudut capture lolos review & `visual-scorecard` (semua sumbu >= 3/5), `consoleErrors == 0`, commit tagged `v0.2-lookdev`.

---

## Phase 3 — Multi-Floor Elevator Flow & Act 1 (Floors 1–3) + Narrator Hook
- [ ] Multi-floor elevator ride sequence & data-driven `FloorDefinitionSO`
- [ ] Act 1 Layouts: Floor 1 (slow fog), Floor 2 (subtle uncanny), Floor 3 (fast fog realization)
- [ ] Event-driven Narrator-Villain intercom & subtitle system (`NarratorLineSO`)

**Audit Gate:** Main berkelanjutan Floor 1 -> 2 -> 3 via lift tanpa bug state, narator bereaksi akurat, `consoleErrors == 0`, commit tagged `v0.3-act1`.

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
