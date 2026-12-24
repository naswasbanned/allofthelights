# ACT5_RULES.md — Aturan Khusus Act 5 (Floor 20, 21, 23, dst.)

Act 5 sengaja dibuat **berbeda** dari Act 1–4. Jangan menyalin pola visual Act 1–4 (ubin bersih, Spot fill 150–162° dari plafon, ambient biru-abu) ke Act 5. Aturan di sini **mengalahkan** `AGENTS.md` Patch #1 poin 1–2 bila bertentangan. Semua aturan lain di `AGENTS.md` tetap berlaku.

## 1. Pengecualian lighting (disetujui user)
- Setiap floor Act 5 boleh memiliki **maksimal 1 Directional Light matahari** (`LightType.Directional`).
- Directional itu WAJIB `LightShadows.Soft` dan memakai `UniversalAdditionalLightData` dengan `usePipelineSettings = false`.
- Cahaya matahari tidak boleh menembus dinding, plafon, atau lantai tertutup. Sinar hanya masuk lewat bukaan yang disengaja (skylight, jendela, celah plafon).
- `Point` light tetap DILARANG. Semua light lain tetap wajib bershadow.
- `LightLeakAuditor` harus mengizinkan Directional hanya pada floor Act 5 dan maksimal 1 per floor.

## 2. Anggaran shadow (per floor)
- Atlas additional light = 4096². Tier: Low 256, Medium 512, High 1024. Atlas hanya muat sekitar 16 tile High.
- Maksimal **8 light bershadow tier High** (light kunci: matahari-fill utama, light switch zone) dan sisanya Medium/Low. Total light bershadow per floor sebaiknya ≤ 24.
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

## 6. Keputusan render (diisi agent setelah pilot Floor 23)
- Mode render terpilih: **Forward+ (`PC_Renderer.asset`, `m_RenderingMode: 2`)**. Setelah diverifikasi langsung pada `UniversalRendererData.renderingMode`, renderer aktif **sudah** Forward+ (bukan Deferred). Shader custom `PoolroomsMosaicTile` & `PoolroomsWater` (`UniversalForward`) mendukung penuh MainLight Directional soft shadow, Additional Light shadow, dan light cookie di Forward+.
- Metode GI terpilih: **Soft upward bounce fill Spots (`LightShadows.Soft`, tier High/Medium) + `ReflectionProbe` box-projected `512px` + warm Trilight ambient per-floor (`FloorConfig_Act5_F23`)**. Alasan: Floor 23 dimuat dinamis sebagai prefab tunggal ke dalam `ActiveFloorContainer` pada scene persisten `Greybox_CoreLoop.unity` (bukan scene aditif), sehingga Lightmap/APV baked per-scene tidak terbawa otomatis ke prefab.
- Budget shadow final (F23): **Main Light Directional = `4096²` (`shadowDist = 165 m`, `4` cascade)**; Additional Light atlas = `4096²` (`≤ 24` shadowed lights per floor).

## 7. Standar Polish Act 5 (`F22`, `F24–F27` — 2026-12-24)
- **Complete 8-floor Act 5 (`Floor_20`–`Floor_27`, total `28` floor di `Greybox_CoreLoop.unity`):**
  - `Floor_22` (`1000`): Switch Canyon (`1,008` switch fisik 3D, `3` master bank asli).
  - `Floor_23` (`B-∞`): Serpentine Curved Poolrooms (`699m`, 1 Directional sun + jendela putih raksasa, planar water reflection).
  - `Floor_24` (`???`): Cave Playground (`Rock030`, `Ground054`, `Wood066`, `Rust004`, `Moss001`, stalaktit/stalagmit, genangan organik, mainan/kapur/sepatu/balon, `7` shadowed lights).
  - `Floor_25` (`777`): Dead Mall (`Terrazzo006`, `Plaster007`, `CorrugatedSteel005`, 14 etalase & rolling shutter, food court, 5 alcove lift bercermin + `Act5DistantLiftDingAudio`, `7` shadowed lights).
  - `Floor_26` (`666`): Endless Red Waiting Room (`Marble012`, `Fabric030`, `Wood066`, `Plaster007`, grime decals, 14+2 jam terbalik `Mesh_ClockDialDisk`, `8` shadowed lights).
  - `Floor_27` (`000`): Infinite Keycard Hall (meja `40m`, 12 badge, 6 vitrine relik, 1 switch).
- **Tekstur & efisiensi Act 5:** Gunakan `Act5RealmGeometryUtil.CreateTiledBox(...)` untuk kerapatan texel seragam di semua permukaan, `AddBoxReflectionProbe(..., OnAwake)` untuk pantulan murah (`0 ms/frame`), `enableInstancing = true` pada material prop, dan **tanpa** menambah lampu real-time Spot bershadow baru.
- **Catatan decal transparan URP:** Untuk tekstur PNG ber-alpha (kapur, grime, rembesan), selalu set `alphaIsTransparency = true`, `wrapMode = Clamp`, dan matikan `_ENVIRONMENTREFLECTIONS` + `_SPECULARHIGHLIGHTS` (bila non-wet) agar tidak muncul border kotak di sekeliling decal.
