# All of the Lights — VA Voice Studio

A zero-dependency, browser-based voice acting studio built for *All of the Lights* (`REC-01` .. `REC-23`), featuring **real CC0 radio/tape/PA intro & outro cues** and a **real-time Heavy Voice Changer (GLaDOS AI, SCP-079 Mainframe, Corrupted Dispatch, Deep Entity, Studio Enhancer)**.

## Quick Start (Local)
1. Double-click **`start_voice_studio.bat`** (runs Python's local server on `http://localhost:8765`).
2. Browser opens automatically — click **Enable Mic** or press **`R`** to start recording!

## Heavy Voice Changer & Enhancer Modes (Live + Offline WAV Export)
- **Studio Vocal Enhancer** — Broadcast warmth, de-mud & presence EQ for natural VA voices.
- **GLaDOS · Cold Clinical AI** — Dual-window granular pitch shift (`+2 st`), tuned harmonic comb pitch-lock (`172 Hz` + fifth), micro-chorus shimmer & clinical presence EQ.
- **SCP-079 · Mainframe CRT AI** — Cold pitch drop (`-2.5 st`), harsh 8-bit sample-rate decimation & bitcrushing, hostile ring modulation (`68 Hz`), and nasal CRT box resonance.
- **Corrupted Dispatch · Haunted PA** — Degrading building PA mainframe with crunchy bit-reduction & metallic ring.
- **The Dark · Deep Shadow Entity** — Deep pitch drop (`-6.5 st`) with dark sub-comb & eerie low ring-mod.

## Real CC0 Intro / Outro Cues (`sfx/`, 100% Public Domain CC0 1.0)
| File | Label | Author (Freesound) |
|---|---|---|
| `cobra_radio_701327.mp3` | Cobra Radio Key-In | SEF7 (`#701327`, CC0) |
| `walkie_beep_732209.mp3` | Walkie PTT Beep | SoundBiterSFX (`#732209`, CC0) |
| `roger_beep_321906.mp3` | Roger Beep + Static | bruce965 (`#321906`, CC0) |
| `radio_ptt_760245.mp3` | Walkie End Squelch | LukaCafuka (`#760245`, CC0) |
| `radio_ptt_47646.mp3` | Crisp Radio Cutoff | ReadeOnly (`#47646`, CC0) |
| `radio_squelch_524205.mp3` | Heavy Sign-Off Squelch | JovianSounds (`#524205`, CC0) |
| `cassette_651664.mp3` | Mechanical Cassette Click | Beetlemuse (`#651664`, CC0) |
| `cassette_504758.mp3` | Tape Crackle Click | lartti (`#504758`, CC0) |
| `pa_chime_879806.mp3` | Building PA Chime | Qvantor (`#879806`, CC0) |
| `intercom_721020.mp3` | Soft Intercom Ding | chungus43A (`#721020`, CC0) |
| `scanner_beep_202530.mp3` | Sterile Scanner Beep | kalisemorrison (`#202530`, CC0) |
| `terminal_250104.mp3` | Computer Terminal Beep | phatcorns (`#250104`, CC0) |
| `terminal_543054.mp3` | Mainframe CRT Glitch Burst | Clusman (`#543054`, CC0) |

## Exporting Into Unity
- **`RAW .wav` / `Export ZIP (RAW)`**: Clean trimmed & normalized 16-bit WAVs named after `BackupRecordingSO` (`REC_02_Eng1_F01.wav`) for Unity's live `BackupRecordingManager`.
- **`FX .wav` / `Export ZIP (FX)`**: Offline-renders the full Voice Changer (GLaDOS/SCP-079/Enhancer) + Radio/Tape DSP + Real CC0 Intro/Outro Cues directly into a ready-to-play 16-bit WAV!
