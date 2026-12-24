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
- Budget shadow final: **Main Light Directional = `4096²` (`shadowDist = 85 m`, `4` cascade)**; Additional Light atlas = `4096²` dengan **`6` Spot tier High (`1024 px`, ≤ 8)**, **`6` Spot tier Medium (`512 px`)**, dan **`2` switch LED indicator tier Low (`256 px`, range `1.6 m`)** — total `14` shadowed Spot + `1` Directional sun (`≤ 24`).
