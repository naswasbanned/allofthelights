# ACT5_RULES.md — Aturan Khusus Act 5 (Floor 20, 21, 23, dst.)

Act 5 sengaja dibuat **berbeda** dari Act 1–4. Jangan menyalin pola visual Act 1–4 (ubin bersih, Spot fill 150–162° dari plafon, ambient biru-abu) ke Act 5. Aturan di sini **mengalahkan** `AGENTS.md` Patch #1 poin 1–2 bila bertentangan. Semua aturan lain di `AGENTS.md` tetap berlaku.

## 1. Pengecualian lighting & 2-Tier Graphics (disetujui user)
- Setiap floor Act 5 boleh memiliki **maksimal 1 Directional Light matahari** (`LightType.Directional`, wajib `LightShadows.Soft`, `usePipelineSettings = false`, bias adaptif `<= 0.05`).
- Lampu aksen / bounce fill jarak pendek ber-komponen **`AccentFillLight`** (`range <= 16 m`, tidak bocor ke ruang sebelah) diizinkan menggunakan `Point` & `LightShadows.None` pada tier **`Recommended`** (otomatis mati di tier **`Low`**).
- Semua lampu struktural utama lain tetap wajib bershadow.
- `LightLeakAuditor` mengizinkan 1 Directional pada floor outdoor Act 4 & seluruh Act 5, serta `AccentFillLight` yang memenuhi batas jarak.

## 2. Anggaran shadow (per floor — target Recommended)
- Atlas additional light = `4096²` (`Recommended`) dan `2048²` (`Low`). Tier: Low 256, Medium 512, High 1024.
- Maksimal **8 light bershadow tier High** (light kunci: matahari-fill utama, light switch zone) dan sisanya Medium/Low. Total light bershadow per floor target `<= 24` pada `Recommended`; pada `Low` otomatis diturunkan resolusi & jaraknya lewat `PC_RPAsset_Low`.
- Jangan memakai tier Low untuk light dengan sudut > 90° yang menyinari permukaan besar. Shadow map 256 px pada sudut lebar hasilnya buram.
- Light kecil (range < 3 m) yang seluruhnya berada di satu ruangan tertutup dan tidak dekat bukaan boleh tier Low.

## 3. Ambient, GI, dan reflection
- Jangan bergantung pada ambient Trilight scene global (biru-abu). Act 5 memakai ambient hangat sendiri yang dipasang lewat floor prefab atau volume, bukan dengan mengubah scene global untuk floor lain.
- **Baking lightmap dan Adaptive Probe Volume DIIZINKAN** untuk Act 5. Gunakan untuk bounce hangat (lantai ke plafon, kolom). Jika baking tidak praktis untuk prefab floor, gunakan Spot fill besar yang soft dan bershadow, ditambah Reflection Probe box-projected.
- Reflection Probe wajib box-projected dan beresolusi ≥ 256.

## 4. Mode render
- Renderer sekarang Deferred (`PC_Renderer.asset`, `m_RenderingMode: 2`), sedangkan shader custom Poolrooms hanya punya pass `UniversalForward`. Agent WAJIB menguji apakah shadow additional light bekerja benar pada shader custom di Deferred.
- Jika tidak benar: pindahkan ke Forward+ (jika versi Unity mendukung) atau ubah shader. Catat keputusan dan alasannya di akhir file ini. Jangan mengubah renderer yang dipakai Act 1–4 tanpa membuat renderer terpisah untuk Act 5 atau memverifikasi semua floor lain.

## 5. Visual Fidelity Gate
Berlaku untuk floor yang punya gambar referensi. Lihat `AGENTS.md` Patch #7.

## 6. Keputusan render & 2-Tier Graphics (Finalisasi 2026-12-25)
- Mode render terpilih: **Forward+ (`PC_Renderer_*.asset`, `m_RenderingMode: 2`)** dengan 2 preset grafik untuk player:
  - **`Low` (Matte):** `PC_RPAsset_Low` (`2048²` shadow atlas, `4` additional lights/obj, SSAO Off, FXAA, half-res mipmap, `65 m` shadow distance, matte finishes via `FloorGraphicsTierProfile`, `AccentFillLight` & Reflection Probes nonaktif).
  - **`Recommended` (Real-Time):** `PC_RPAsset_Recommended` (`4096²` shadow atlas, `8` additional lights/obj, SSAO Medium, SMAA, `135 m` shadow distance, full wet/glossy PBR, per-room `512px` Box-Projected Reflection Probes, `AccentFillLight` bounce fill, per-floor Post-Processing).
- Budget shadow final (`Recommended`): **Main Light Directional = `4096²` (`shadowDist = 135 m`, `4` cascade)**; Additional Light atlas = `4096²` (`≤ 24` shadowed lights per floor).

## 7. Standar Polish Act 5 (`F20–F27` — Updated 2026-12-25)
- **Complete 8-floor Act 5 (`Floor_20`–`Floor_27`, total `28` floor di `Greybox_CoreLoop.unity`):**
  - `Floor_20` (`999`): Yellow Liminal Arrival Corridor (Backrooms).
  - `Floor_21` (`404`): Green Suburban Basement (Hedge Maze).
  - `Floor_22` (`1000`): Switch Canyon (`1,008` switch fisik 3D, `3` master bank asli).
  - `Floor_23` (`B-∞`): Poolrooms Rework V4 (`Poolrooms_Rework_v4.fbx`, wet glazed ceramic, turquoise water + planar reflections, skylights & vaulted arches).
  - `Floor_24` (`???`): Cave Playground (`Rock030`, `Ground054`, `Wood066`, `Rust004`, `Moss001`, stalaktit/stalagmit, genangan organik, layered `CaveVoices_244593` CC0).
  - `Floor_25` (`777`): **Grand Casino 777** (Persona 5 inspired, `Casino_777_v3.fbx`, sealed dome pilasters, walkable smoked-glass roulette deck, soil-filled urn pots, 4 standing switches `7-7-7`/`ZONK` puzzle, normalized CC0 spin/jackpot/coins/zonk SFX; `Floor_25_DeadMall.prefab` disimpan untuk rollback).
  - `Floor_26` (`666`): Endless Red Waiting Room (`Marble012`, `Fabric030`, `Wood066`, `Plaster007`, grime decals, 14+2 jam terbalik `Mesh_ClockDialDisk`).
  - `Floor_27` (`000`): Infinite Keycard Hall (meja `40m`, 12 badge, 6 vitrine relik, 1 switch).
- **Tekstur & efisiensi Act 5:** Prioritaskan **`AccentFillLight` bounce fill (`Recommended`)**, per-room `ReflectionProbe` box-projected, Light Cookies, URP Decals, dan `enableInstancing = true` sebelum menambah lampu Spot bershadow baru.
- **Catatan decal transparan URP:** Untuk tekstur PNG ber-alpha (kapur, grime, rembesan), selalu set `alphaIsTransparency = true`, `wrapMode = Clamp`, dan matikan `_ENVIRONMENTREFLECTIONS` + `_SPECULARHIGHLIGHTS` (bila non-wet) agar tidak muncul border kotak di sekeliling decal.
