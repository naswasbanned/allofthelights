```markdown
# Tugas: Visual overhaul Floor 23 (Poolrooms) agar mirip Referensi 1

## Tujuan
Ubah tampilan Floor 23 "Poolrooms" (B-∞) di Unity (URP) sehingga suasana, material, cahaya, dan bentuk arsitekturnya mirip kuat dengan Referensi 1 (foto kolam indoor yang saya lampirkan: ruang serba ubin putih-krem, kolom silinder berlapis ubin, kolam organik melengkung, air teal jernih, sinar matahari rendah dengan patch terang dan bayangan awan di dinding).
Masalah saat ini: perubahan sebelumnya hanya menyetel parameter kecil, hasilnya masih datar. Kali ini WAJIB ada perubahan teknik render (shader, lighting, post-processing), bukan hanya tweak angka.

## Referensi
- **Referensi 1** (foto yang saya lampirkan: kolam indoor ubin krem, kolom putih, air teal, sinar matahari rendah). Tingkat kemiripan: **mirip kuat** (suasana, palet, cahaya, material). Komposisi kamera dan layout tidak harus identik.
- Yang diambil: material ubin, bentuk kolam/kolom/dinding/plafon, air, cahaya matahari, mood warna.
- Yang diabaikan: komposisi kamera persis, jumlah dan posisi kolom persis.

## Konteks project (sudah diverifikasi dari kode)
- Unity + URP. Floor 23 dibangun oleh `BuildFloor23Poolrooms()` di `Assets/_Project/Scripts/Editor/Act5LevelsBuilder.cs`. Prefab output: `Floor_23_Poolrooms.prefab`.
- Shader existing: `Assets/_Project/Shaders/PoolroomsMosaicTile.shader` (`AllOfTheLights/PoolroomsMosaicTile`), `Assets/_Project/Shaders/PoolroomsWater.shader` (`AllOfTheLights/PoolroomsWater`).
- Aset CC0: `Assets/_Project/ThirdParty/Poolroom_CC0/` (Caustics, Ladder, Metal011).
- Post-processing: preset `FloorPostFilterPreset.PoolroomsShinyBlue` di `Assets/_Project/Scripts/Runtime/Environment/FloorPostFilterVolume.cs`.
- Palet: `AllOfTheLights.ArtPalette`. Lighting: `AllOfTheLights.LightingStandards.ApplyZeroLeakSpot(...)`.
- Backup shader lama ada di `AgentScripts/Backup_Poolroom/`. Script scratch simpan di `AgentScripts/`, screenshot di `Screenshots/`.

## Scope
Boleh diubah: geometri, material, shader, lighting, post-processing, ReflectionProbe, dan layout Floor 23 (tidak ada batasan tambahan dari saya).
Tetap harus berfungsi: 2 switch, Trace #3, ExitLift, relocating elevator, spawn/entry/exit anchor di `FloorDefinitionSO` (sesuaikan posisinya jika layout berubah), pintu Elevator persisten di `X = -14, Z = -6`.

## Larangan
- DILARANG hanya mengubah angka parameter (smoothness, intensity, warna) tanpa menambah fitur render baru.
- DILARANG memakai `Default-Material`, hex hardcode di luar `ArtPalette`, `LightType.Point`, atau `LightShadows.None`.
- DILARANG menghapus atau melemahkan aturan `AGENTS.md` Patch #1-#6. Pengecualian yang diizinkan: sinar matahari lewat jendela/skylight boleh memakai pengaturan khusus, tetapi tetap Spot + shadow dan wajib lolos audit.
- DILARANG membuat prop primitif (kursi, meja, dll.); pakai prefab di `Assets/_Project/Prefabs/Props/`.

## Spesifikasi visual (WAJIB, urut per area)

### 1. Ubin (Mosaic shader)
Edit `PoolroomsMosaicTile.shader`:
- Tambahkan bevel dan normal grout yang terlihat (grout cekung, tepi ubin membulat) dengan normal map procedural, bukan sekadar garis warna.
- Tambahkan variasi per-ubin halus (value jitter kecil, sedikit gloss variation) dan sedikit roughness variation agar tidak flat.
- Ubin kecil dan seragam: tile 0.10-0.15 m (perkiraan dari Referensi 1, tandai di Asumsi), warna krem-putih hangat, grout tipis abu-hijau.
- Mapping konsisten di lantai, dinding, plafon, dan kolom (cylindrical UV tanpa seam dan tanpa stretching), termasuk dinding dan plafon melengkung.
- Spekular ceramic yang menangkap cahaya matahari (highlight lembut di lantai dan dinding).

### 2. Air (Water shader)
Edit `PoolroomsWater.shader`:
- Jernih dan tembus pandang: lantai kolam, kolom, dan dinding di bawah air terlihat dengan refraction ringan, warna makin pekat teal sesuai kedalaman (depth-based absorption).
- Refleksi nyata kolom dan dinding: pakai SSR (URP Renderer Feature) atau planar reflection. ReflectionProbe saja tidak cukup.
- Fresnel: lebih reflektif di sudut landai, lebih tembus pandang di sudut tegak.
- Ripple normal halus (skala kecil, kecepatan rendah), caustics animasi di lantai kolam dan dinding.
- Warna dasar teal-hijau seperti Referensi 1.

### 3. Cahaya matahari
- Buat sinar matahari rendah dari satu sisi yang menghasilkan patch terang tegas pada kolom dan dinding (seperti di Referensi 1: bagian bawah kolom terang, bagian atas teduh).
- Tambahkan bayangan awan/cut-out lembut di dinding (gobo/cookie texture pada Spot atau shadow-casting shape).
- Tambahkan volumetric light atau light shaft halus (URP Renderer Feature atau fake volumetric dengan shader) agar sinar terasa berdebu dan hangat.
- Bounce cahaya hangat dari lantai ke plafon (fill lembut), shadow tidak hitam, tetap taupe-krem.
- Semua light wajib shadow dan mengikuti `ApplyZeroLeakSpot` (lihat Larangan).

### 4. Geometri
- Kolam berbentuk organik melengkung (kurva halus, bukan kotak), dengan tepi/coping tebal membulat yang berlapis ubin yang sama.
- Kolom silinder berlapis ubin, diameter dan jarak mengikuti nuansa Referensi 1, dasar kolom menyatu dengan lantai atau dasar kolam.
- Dinding dan plafon melengkung (vaulted/curved) berlapis ubin. Boleh di-generate procedural (mesh) di builder.
- Tangga kolam stainless: pakai `Assets/_Project/ThirdParty/Poolroom_CC0/Ladder` dengan `Mat_Pool_LadderSteel` (brushed metal, refleksi dari probe).

### 5. Post-processing dan mood
Edit preset `PoolroomsShinyBlue` (dan volume terkait):
- Exposure hangat dan terang, highlight lembut (bloom halus, tanpa NaN; clamp `Mathf.PerlinNoise` dengan `Mathf.Clamp01`).
- Warna: krem-putih dominan, teal hanya di air. Tidak boleh ada cast cyan/biru di seluruh layar.
- Tonemapping dan color grading agar rasio terang/gelap mendekati Referensi 1 (area teduh masih berdetail).
- Haze ringan (existing `hazeDens`) boleh disetel, tidak boleh mengaburkan ubin.

## Langkah kerja
1. Baca Referensi 1, lalu baca file di bagian Konteks. Tulis rencana singkat (maks 15 baris) berisi teknik render yang akan ditambahkan per area (1-5). Mulai kerja tanpa menunggu persetujuan, kecuali ada konflik dengan codebase.
2. Backup shader dan builder yang akan diubah ke `AgentScripts/Backup_Poolroom/` (jangan timpa backup lama).
3. Implementasi urut: shader ubin, geometri, shader air, lighting dan matahari, post-processing.
4. Rebuild lewat menu `All of the Lights -> Build Act 5 Trio (Backrooms, Suburban, Poolrooms)`.
5. Setelah setiap area, ambil screenshot dan bandingkan dengan Referensi 1. Perbaiki sampai memenuhi acceptance criteria.
6. Jalankan audit dan cek console (lihat Verifikasi).

## Acceptance criteria
- [ ] Ubin terlihat punya bevel dan grout cekung dari jarak 1 m dan 5 m (bukan garis datar), serta tidak ada seam atau stretching di kolom dan dinding melengkung.
- [ ] Air tembus pandang (dasar kolam terlihat dengan refraction), menampilkan refleksi kolom dan dinding secara nyata (SSR atau planar), ada Fresnel dan ripple.
- [ ] Minimal satu patch sinar matahari tegas di kolom atau dinding dengan bayangan awan/gobo yang terlihat.
- [ ] Kolam organik melengkung dengan tepi tebal membulat, kolom berlapis ubin, dinding dan plafon melengkung.
- [ ] Palet: krem-putih dominan, teal hanya di air. Tidak ada cast biru/cyan di seluruh frame.
- [ ] Screenshot dari kamera sejajar komposisi Referensi 1 secara visual mirip dalam: warna, kontras cahaya, material ubin, bentuk kolam.
- [ ] `All of the Lights -> Audit Scene & Prefabs (Zero Light Leaks)` (`LightLeakAuditor.RunFullAudit()`) hasil `PASS`, `0` issues.
- [ ] `console status`: `0` error. Tidak ada NaN bloom flash.
- [ ] FPS stabil di PC target (asumsi 60 FPS, ukur di Floor 23 sebelum dan sesudah, laporkan angkanya).
- [ ] 2 switch, Trace #3, ExitLift, elevator relocating tetap berfungsi dan bisa dijangkau.

## Verifikasi
- Ambil screenshot dari minimal 3 sudut (komposisi mirip Referensi 1, sisi kolam, lorong/zona lain) ke `Screenshots/` dan bandingkan dengan Referensi 1. Lampirkan hasilnya di laporan akhir.
- Jalankan audit `LightLeakAuditor.RunFullAudit()` dan `console status`.
- Ukur FPS sebelum dan sesudah.

## Deliverable
- File shader, builder, dan preset yang diubah (path lengkap).
- Screenshot sebelum dan sesudah di `Screenshots/`.
- Laporan akhir: daftar teknik render yang ditambahkan per area, hasil audit, angka FPS, kriteria acceptance yang belum terpenuhi (jika ada).
- Jangan commit sebelum audit PASS. Tanpa trailer Co-authored-by dari bot.

## Asumsi
- Target FPS 60 di PC; saya belum menyebutkan angka pastinya.
- Ukuran ubin 0.10-0.15 m adalah perkiraan dari Referensi 1.
- "Ubah semuanya" saya artikan sebagai layout boleh berubah, tetapi fitur gameplay dan anchor elevator tetap dipertahankan.

## Jika ragu
Jika ada hal yang ambigu atau bertentangan dengan codebase atau AGENTS.md, berhenti dan tanyakan. Jika Referensi 1 tidak terlihat atau tidak bisa dibuka, berhenti dan beri tahu saya. Jangan menebak.
```
