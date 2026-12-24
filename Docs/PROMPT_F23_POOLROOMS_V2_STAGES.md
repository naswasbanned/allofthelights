# Prompt v2 — Floor 23 Poolrooms (kerjakan BERURUTAN, satu tahap per sesi agent)

Lampirkan ke setiap tahap: **Referensi 1** (foto kolam indoor ubin krem, kolom putih, air teal, sinar matahari rendah) dan **Referensi 2** (screenshot Floor 23 hasil build sebelumnya: ubin kuning gelap, dinding kotak, tanpa patch matahari). Mulai dari Tahap A. Jangan lanjut ke tahap berikutnya sebelum tahap sebelumnya lolos.

Angka target (diukur dari Referensi 1, rata-rata RGB 0-255 pada screenshot; toleransi ±12 per channel):

| Area | Referensi 1 (target) | Referensi 2 (sekarang) |
|---|---|---|
| Seluruh frame | 173, 176, 146 | 140, 144, 118 |
| Lantai tile (depan) | 202, 199, 171 | 139, 142, 114 |
| Dinding terang | 209, 205, 176 | 159, 161, 136 |
| Plafon | 173, 170, 138 | 139, 131, 103 |

Catatan: foto bukan putih murni, melainkan krem-sage terang. Targetnya adalah kecerahan dan rasio warna, bukan menambah putih atau kuning.

---

## KONTEKS UMUM (ditempel di awal setiap tahap)

```markdown
# Konteks: Floor 23 "Poolrooms" (Act 5), Unity URP

Baca dulu: `AGENTS.md` (terutama Patch #7), `Docs/ACT5_RULES.md` (aturan khusus Act 5, mengalahkan Patch #1 poin 1-2 bila bertentangan), `Docs/ART_BIBLE.md`, `Docs/GDD.md`.
Floor 23 dibangun oleh `BuildFloor23Poolrooms()` di `Assets/_Project/Scripts/Editor/Act5LevelsBuilder.cs` (menu `All of the Lights -> Build Act 5 Trio (Backrooms, Suburban, Poolrooms)`). Shader: `Assets/_Project/Shaders/PoolroomsMosaicTile.shader`, `PoolroomsWater.shader`. Post-process: preset `PoolroomsShinyBlue` di `Assets/_Project/Scripts/Runtime/Environment/FloorPostFilterVolume.cs`. Pipeline asset: `Assets/Settings/PC_RPAsset.asset`, renderer: `PC_Renderer.asset`.

## Referensi
- **Referensi 1** (foto kolam indoor yang saya lampirkan): target visual. Tingkat kemiripan: mirip kuat (suasana, cahaya, material, bentuk). Komposisi kamera tidak harus identik.
- **Referensi 2** (screenshot Floor 23 versi sekarang yang saya lampirkan): kondisi SEBELUM. Hasil akhir harus jelas berbeda dari ini.

## Pengecualian resmi AGENTS.md (disetujui user, berlaku untuk SELURUH Act 5)
- Act 5 boleh memakai **satu Directional Light matahari per floor** (`LightType.Directional`). Light itu TETAP wajib `LightShadows.Soft`, memakai `UniversalAdditionalLightData` dengan `usePipelineSettings = false`, dan tidak boleh bocor menembus dinding/plafon/lantai tertutup.
- Pengecualian ini hanya untuk Directional matahari Act 5. Aturan lain (no Point, semua light bershadow, struktur `TwoSided`, audit light-leak) tetap berlaku.
- `AGENTS.md` Patch #7 dan `Docs/ACT5_RULES.md` sudah dibuat dan mencatat pengecualian ini (jangan ditulis ulang). Tugas agent: ubah `LightLeakAuditor.cs` agar Directional diizinkan hanya pada floor Act 5 dengan maksimal 1 per floor, dan tetap memeriksa shadow, bias, dan kebocoran pada light itu.
- Karena Act 5 sengaja dibuat berbeda dari Act 1-4, boleh memakai teknik render yang belum dipakai sebelumnya (SSR / planar reflection, volumetric light, lightmap baking atau Adaptive Probe Volume, mesh procedural).

## Larangan
- DILARANG hanya menyetel angka parameter tanpa menambah teknik render baru.
- DILARANG `Default-Material`, hex hardcode di luar `ArtPalette`, `LightType.Point`, `LightShadows.None`.
- DILARANG mengubah floor Act 1-4 atau shader/material yang dipakai floor selain Floor 23 (kalau shader dipakai bersama, buat varian baru).
- DILARANG membuat prop primitif; pakai `Assets/_Project/Prefabs/Props/`.
- Jangan commit sebelum semua acceptance criteria tahap ini terpenuhi. Tanpa trailer Co-authored-by dari bot.

## Wajib di setiap tahap
1. Backup file yang akan diubah ke `AgentScripts/Backup_Poolroom/<tahap>/` (jangan timpa backup lama).
2. Setelah build, ambil screenshot di `Screenshots/` dari kamera yang sejajar komposisi Referensi 1 (kolom di kiri dan kanan depan, kolam melengkung di tengah, tangga stainless di kiri bawah), plus minimal 2 sudut lain.
3. Ukur rata-rata RGB tiap area pada tabel angka target di atas dari screenshot (tulis cara mengukurnya, mis. script di `AgentScripts/`). Laporkan angka sebelum dan sesudah.
4. Tulis 3 selisih terbesar antara screenshot dan Referensi 1, lalu perbaiki, ulangi minimal 3 iterasi. Jangan menyatakan selesai karena build lolos atau audit PASS. Kriteria utama adalah angka dan kemiripan visual.
5. Jalankan `All of the Lights -> Audit Scene & Prefabs (Zero Light Leaks)` hingga PASS 0 issues, dan `console status` 0 error.
6. Ukur FPS Floor 23 sebelum dan sesudah (target 60 FPS di PC; asumsi).

## Jika ragu
Jika ada hal yang ambigu atau bertentangan dengan codebase, berhenti dan tanyakan. Jika Referensi 1 atau 2 tidak terlihat atau tidak bisa dibuka, berhenti dan beri tahu saya. Jangan menebak.
```

---

## TAHAP A — Cahaya, GI, dan mood (prioritas tertinggi)

```markdown
# Tahap A: Pencahayaan, global illumination, dan mood Floor 23

(Tempel KONTEKS UMUM di atas dulu.)

## Tujuan
Buat Floor 23 sehangat dan seterang Referensi 1: cahaya memantul lembut, bayangan krem (tidak hitam atau olive), dan ada patch sinar matahari tegas di kolom dan dinding. Tahap ini hanya soal cahaya dan mood; jangan ubah geometri.

## Diagnosis (sudah diverifikasi dari kode, jadikan dasar kerja)
- Tidak ada bounce/GI: ambient scene global Trilight biru-abu (sky 0.42,0.44,0.50) dan fill dari Spot, sehingga frame redup (rata-rata lantai 139 vs target 202). Baking lightmap dan Adaptive Probe Volume DIIZINKAN user untuk Act 5.
- Shadow map terlalu kecil: `AddSpot` di `Act5LevelsBuilder.cs` memakai `AdditionalLightsShadowResolutionTierLow` (256 px) untuk Spot 150-162° dengan range 24-42 m, jadi bayangan buram atau hilang. Ikuti anggaran shadow di `Docs/ACT5_RULES.md` (maks 8 light tier High, sisanya Medium/Low).
- Pencahayaan hampir semua dari atas (Spot menghadap ke bawah), sehingga kolom dan dinding terang rata tanpa sisi gelap. Matahari harus miring.
- Renderer `PC_Renderer.asset` adalah Deferred, sementara shader ubin/air hanya punya pass `UniversalForward`. Uji apakah shadow additional light bekerja pada shader custom, lalu putuskan Forward+/Deferred sesuai `Docs/ACT5_RULES.md` bagian 4 dan catat keputusannya di bagian 6 file itu.
- "Matahari" saat ini adalah Spot `SunKey_Z2_SideA/B`, `SunKey_Z3_Side` (sudut 66-70°, tanpa cookie), jadi tidak ada patch tegas atau bayangan awan.
- Warna kuning-olive berasal dari tiga lapis: haze `(0.76, 0.74, 0.66)` density 0.007, `colorFilter (1.00, 1.00, 0.97)` + white balance hangat di preset `PoolroomsShinyBlue`, dan albedo kuning.

## Yang harus dikerjakan
1. Tambah 1 Directional Light matahari di `BuildFloor23Poolrooms()` (rotasi rendah, sekitar 18-28° di atas horizon, warna krem hangat, `LightShadows.Soft`, `usePipelineSettings = false`, bias sesuai AGENTS.md). Pasang cookie awan (texture grayscale seamless; buat atau pakai CC0 dan catat lisensi di `ASSET_LICENSES.md`) agar menghasilkan bayangan awan seperti di dinding Referensi 1.
2. Pastikan matahari hanya masuk lewat bukaan yang disengaja (skylight, jendela, atau celah plafon) dan tidak menembus plafon/dinding. Atur `Light.shadowNearPlane`, dan pastikan `Main Light Shadowmap Resolution` dan `Shadow Distance` di `PC_RPAsset.asset` cukup untuk map 48×110 m (catat nilai yang dipilih dan alasannya; naikkan cascade bila bayangan buram).
3. Tambahkan bounce: baking lightmap atau Adaptive Probe Volume SUDAH DIIZINKAN; coba itu dulu. Hanya bila baking tidak praktis untuk prefab floor, pakai Spot fill besar hangat yang diarahkan ke plafon dan dinding (soft, bershadow) dengan Reflection Probe box-projected ≥ 256. Ganti ambient Trilight biru-abu dengan ambient krem hangat khusus Floor 23 (lewat prefab/volume, bukan mengubah scene global). Hasil harus membuat sisi teduh kolom tetap berdetail dan krem.
3b. Naikkan shadow tier light kunci (maks 8) ke High dan jangan memakai tier Low untuk Spot bersudut > 90° yang menyinari permukaan besar. Ukur sebelum dan sesudah apakah bayangan kolom/tepi kolam jadi tajam.
4. Tambah volumetric / light shaft halus dari matahari (Renderer Feature di `PC_Renderer.asset` atau shader fake volumetric terbatas pada Floor 23). Intensitas tipis; jangan mengaburkan ubin.
5. Kurangi cast kuning-olive: turunkan atau netralkan haze (warna lebih terang dan netral krem, density lebih kecil), netralkan `colorFilter`, white balance, dan `ShadowsMidtonesHighlights` di preset `PoolroomsShinyBlue` sampai rasio RGB mendekati tabel target. Perhatikan `Mathf.Clamp01` pada Perlin sebelum `Mathf.Pow`.
6. Sesuaikan exposure/bloom/tonemapping agar sisi sunlit hampir terbakar lembut dan sisi teduh tidak gelap.

## Acceptance criteria
- [ ] Rata-rata RGB frame sudut-Referensi 1 ada di dalam ±12 dari target pada keempat area di tabel.
- [ ] Ada ≥1 patch sinar matahari tegas pada kolom dan ≥1 pada dinding, dengan tepi bayangan awan terlihat (Referensi 1).
- [ ] Sisi teduh kolom/dinding berwarna krem hangat (tidak hitam, tidak olive-hijau pekat); `min(luminance)` area teduh ≥ 60/255.
- [ ] Tidak ada cahaya tembus ke ruang tertutup (audit PASS, plus cek visual di balik dinding/plafon dari 3 sudut).
- [ ] Zone 1-3 sama-sama terbaca terang (bukan hanya zona di mana matahari jatuh).
- [ ] `AGENTS.md` dan `LightLeakAuditor` diperbarui sesuai pengecualian, audit PASS 0 issues.
- [ ] FPS ≥ 60 di PC (asumsi) atau angka turunannya dilaporkan.

## Deliverable
File yang diubah (path), screenshot sebelum/sesudah, tabel angka RGB sebelum/sesudah, daftar teknik yang dipakai dan alasannya.
```

---

## TAHAP B — Palet, ubin, dan moiré

```markdown
# Tahap B: Material ubin, palet, dan anti-moiré

(Tempel KONTEKS UMUM dulu. Tahap A harus sudah selesai.)

## Tujuan
Ubin Floor 23 mirip Referensi 1: kecil, halus, grout tipis dan terang, tidak berpola moiré dari jauh, dan menangkap cahaya matahari dengan highlight lembut. Bandingkan juga dengan Referensi 2 yang gridnya besar, grout gelap, dan moiré di dinding.

## Diagnosis
- `tileSize 0.24` dan grout `(0.55-0.57, 0.56-0.58, 0.51-0.53)` gelap, albedo `(0.83-0.85, ...)` condong kuning.
- Triplanar world-space di `PoolroomsMosaicTile.shader` menimbulkan moiré di dinding dan plafon pada jarak jauh.

## Yang harus dikerjakan
1. Ubah ukuran ubin menjadi 0.10-0.14 m (pilih nilai yang paling mirip Referensi 1) di semua `GetPoolMosaicMat` Floor 23; perkecil `_GroutWidth` dan terangkan warna grout (lebih dekat ke albedo ubin, hanya sedikit lebih gelap).
2. Perbaiki albedo agar kecerahan lantai dan dinding sesuai tabel target tanpa mengubah Tahap A; jangan menaikkan albedo > 0.88.
3. Perbaiki `PoolroomsMosaicTile.shader`: anti-aliasing grout yang benar jarak jauh (fade ke warna rata-rata ubin+grout sebelum moiré), mip/filter-aware grout, dan bevel yang tetap terlihat dari dekat. Tidak boleh ada aliasing atau berkedip saat kamera bergerak.
4. Tambahkan variasi halus per ubin (value dan gloss jitter kecil) dan spekular ceramic lembut yang menangkap matahari.
5. Terapkan ke semua permukaan Floor 23: lantai, dinding, plafon, kolom, dan tepi kolam (cylindrical UV untuk kolom tanpa seam).
6. Caustics pada dinding: kurangi intensitas agar halus seperti pantulan air di Referensi 1, bukan pola ramai.

## Acceptance criteria
- [ ] Dari jarak 1 m dan 5 m ubin terlihat berbentuk dengan bevel; dari 20 m tidak ada moiré (cek screenshot di 1 m, 5 m, 20 m).
- [ ] Ukuran ubin 0.10-0.14 m terkonfirmasi di material (laporkan nilai).
- [ ] Rata-rata RGB lantai dan dinding tetap dalam toleransi tabel target.
- [ ] Tidak ada seam atau stretching di kolom dan tepi kolam.
- [ ] Audit PASS 0 issues; console 0 error; FPS tidak turun > 5% dari akhir Tahap A.
```

---

## TAHAP C — Geometri melengkung

```markdown
# Tahap C: Geometri melengkung (kolam organik, dinding & plafon melengkung, kolom)

(Tempel KONTEKS UMUM dulu. Tahap A dan B sudah selesai.)

## Tujuan
Ganti bentuk kotak Floor 23 dengan arsitektur seperti Referensi 1: kolam organik melengkung dengan tepi tebal membulat, kolom silinder berlapis ubin yang berdiri di dekat tepi kolam, serta dinding dan plafon yang melengkung (vault) dan menyatu.

## Diagnosis
- Perimeter dibangun dari `AddWall` dan `CreateBox` (48×110 m kotak, plafon datar 6.8 m). Tidak ada mesh procedural melengkung.

## Yang harus dikerjakan
1. Buat generator mesh procedural (utility di Editor, mis. `PoolroomsMeshUtil.cs`) untuk: (a) kolam dengan outline kurva spline halus dan dinding kolam, (b) coping/tepi kolam tebal membulat, (c) dinding melengkung, (d) plafon vault. UV harus kompatibel dengan shader ubin (world-space, tanpa stretching).
2. Ubah layout Floor 23 agar kolam organik menjadi pusat visual tiap zona, dengan sightline panjang ke kolom, mengikuti komposisi Referensi 1. Layout boleh berubah penuh, tetapi:
   - Pintu elevator persisten tetap di `X = -14, Z = -6`; anchor `spawn`, `entry`, `exit` di `FloorDefinitionSO` harus disesuaikan bila berubah.
   - 2 switch (aturan Patch #6), Trace #3, ExitLift, dan relocating elevator harus tetap berfungsi dan dapat dijangkau.
3. Semua mesh struktural: `ShadowCastingMode.TwoSided`, collider yang benar (pemain bisa berjalan di tepi dan wading di air), tanpa celah cahaya (overlap sesuai Patch #1 poin 6).
4. Kolom: silinder berlapis ubin, diameter mirip Referensi 1 (kolom ~1.2-1.6 m), dasar menyatu dengan lantai atau tepi kolam.
5. Tangga stainless memakai `Assets/_Project/ThirdParty/Poolroom_CC0/Ladder` dengan `Mat_Pool_LadderSteel`, ditempatkan di tepi kolam seperti Referensi 1.

## Acceptance criteria
- [ ] Dari kamera sejajar Referensi 1 terlihat: kolam organik melengkung, tepi tebal membulat, ≥2 kolom silinder ber-ubin, plafon dan dinding melengkung.
- [ ] Tidak ada seam, Z-fighting, atau celah cahaya (audit PASS 0 issues).
- [ ] Pemain bisa berjalan dari spawn ke 2 switch, mengaktifkan keduanya, dan mencapai ExitLift (laporkan cara menguji, mis. script atau playtest).
- [ ] Rata-rata RGB tabel target tetap terpenuhi (±12) setelah geometri berubah.
- [ ] FPS tidak turun > 10% dari akhir Tahap B.
```

---

## TAHAP D — Air

```markdown
# Tahap D: Air yang tenang, jernih, dan reflektif

(Tempel KONTEKS UMUM dulu. Tahap A-C sudah selesai.)

## Tujuan
Air mirip Referensi 1: teal-hijau jernih, tenang, memantulkan kolom dan dinding dengan jelas, dasar kolam terlihat, dan sinar matahari membentuk caustics halus di dasar, bukan pola ramai di permukaan seperti Referensi 2.

## Diagnosis
- `_CausticsIntensity 0.22-0.26` dipakai langsung pada permukaan air sehingga pola ramai terlihat dari atas.
- Tidak ada SSR atau planar reflection yang terhubung ke `PoolroomsWater.shader`; refleksi hanya dari Reflection Probe.

## Yang harus dikerjakan
1. Hubungkan refleksi nyata: SSR (Renderer Feature) atau planar reflection kamera khusus air Floor 23. Refleksi kolom dan dinding harus terbaca jelas dan terdistorsi ripple halus.
2. Fresnel lebih tegas: tembus pandang saat memandang tegak, reflektif saat sudut landai.
3. Refraction dan depth absorption yang benar: dasar kolam terlihat dan warna makin pekat teal sesuai kedalaman. Warna dasar target kira-kira `(0.14, 0.62, 0.56)` sampai `(0.05, 0.38, 0.35)` (nilai awal, setel agar mirip Referensi 1).
4. Caustics: pindahkan ke dasar kolam dan dinding bawah air, pada permukaan air kurangi hampir ke nol. Gerakan lambat.
5. Ripple normal sangat halus; tidak ada pola besar yang ramai.
6. Highlight matahari pada air (spekular dari Directional Light) tampak sebagai kilau lembut.

## Acceptance criteria
- [ ] Refleksi kolom dan dinding terlihat jelas di air dari sudut Referensi 1.
- [ ] Dasar kolam terlihat dengan refraction; warna menjadi lebih pekat di bagian dalam.
- [ ] Tidak ada pola caustics ramai di permukaan air; caustics terlihat di dasar kolam.
- [ ] Rata-rata RGB tabel target tetap terpenuhi (±12) dan teal hanya muncul di air.
- [ ] Wading slow-zone (`PoolWaterSlowZone`) tetap berfungsi.
- [ ] Audit PASS 0 issues; console 0 error; FPS ≥ 60 (asumsi) atau turun ≤ 10% dari akhir Tahap C.
```

---

## Asumsi
- Target 60 FPS di PC (belum dikonfirmasi user).
- Angka RGB target diukur dari rata-rata area pada Referensi 1 (sampling kasar); toleransi ±12 per channel.
- Metode GI (baking vs fill) diserahkan ke agent karena user belum memilih.
- Pengecualian Directional berlaku untuk seluruh Act 5 sesuai persetujuan user; efeknya ke Floor 20 dan 21 tidak dikerjakan di prompt ini.
