# Prompt v3 — Floor 23 Poolrooms: map baru, jendela & bayangan, realisme

Kirim BERURUTAN, satu part per sesi agent. Tiap sesi = **KONTEKS UMUM** + satu **PART**. Jangan lanjut sebelum part sebelumnya lolos acceptance criteria dan sudah Anda cek sendiri di screenshot.

Urutan: **1 Layout** → **2 Jendela & matahari** → **3 Bayangan & shading** → **4 Realisme & props** → **5 QA akhir**.

Lampirkan ke setiap part:
- **Referensi 1**: foto kolam indoor ubin krem (target mood & cahaya).
- **Referensi 2**: screenshot Floor 23 versi sekarang yang terang rata tanpa bayangan (kondisi SEBELUM; tolong lampirkan screenshot terbaru Anda).

Catatan koreksi: saya sebelumnya menyebut renderer Deferred. Setelah agent memverifikasi, `m_RenderingMode: 2` ternyata Forward+. Itu sudah tercatat di bagian 6 `Docs/ACT5_RULES.md`. Prompt ini memakai Forward+.

---

## KONTEKS UMUM (tempel di awal setiap part)

```markdown
# Konteks: Floor 23 "Poolrooms" (Act 5), Unity URP Forward+

Baca dulu: `AGENTS.md` (terutama Patch #4, #5, #6, #7), `Docs/ACT5_RULES.md` (termasuk keputusan render di bagian 6), `Docs/ART_BIBLE.md`, `Docs/GDD.md`.
Floor 23 dibangun oleh `BuildFloor23Poolrooms()` di `Assets/_Project/Scripts/Editor/Act5LevelsBuilder.cs` (menu `All of the Lights -> Build Act 5 Trio (Backrooms, Suburban, Poolrooms)`). Shader: `PoolroomsMosaicTile.shader`, `PoolroomsWater.shader`. Post-process: preset `PoolroomsShinyBlue` di `FloorPostFilterVolume.cs`. Floor dimuat dinamis sebagai prefab ke `ActiveFloorContainer` di scene persisten `Greybox_CoreLoop.unity`.

## Status saat ini (dari saya, user)
Visual material, ubin, air, dan mood sudah jauh lebih baik. Masih ada tiga masalah:
1. **Tidak ada bayangan sama sekali.** Semua terang dan putih, lighting terasa tidak realistis.
2. **Layout terlalu lurus**: pemain berjalan lurus lalu langsung melihat lift. Saya mau eksplorasi.
3. Kurang sentuhan realistis, dan tidak ada sumber cahaya alami (kaca/jendela).

## Referensi
- **Referensi 1** (foto kolam indoor yang saya lampirkan): target mood, material, kualitas cahaya (sinar miring, sisi teduh jelas). Kemiripan: mirip kuat untuk cahaya dan material. Layout BEBAS, tidak harus meniru foto.
- **Referensi 2** (screenshot Floor 23 sekarang yang saya lampirkan): kondisi SEBELUM; terang rata tanpa bayangan. Hasil akhir harus jelas berbeda.

## Aturan (ringkasan; detail di file yang disebut)
- Pengecualian Act 5: 1 Directional matahari per floor, wajib `LightShadows.Soft`, `usePipelineSettings = false`, tidak boleh bocor. `Point` dan light tanpa shadow tetap dilarang. Anggaran shadow mengikuti `Docs/ACT5_RULES.md`.
- Glass (`_Glass`) `castShadows: false`; bingkai, mullion, dinding, plafon `TwoSided`.
- Patch #4: layout unik, jangan salin shell floor lain. Patch #5: prop memakai prefab di `Assets/_Project/Prefabs/Props/`; prop baru (loker, bangku, dll.) dibuat lewat `PropLibraryBuilder.cs` sebagai prefab reusable, bukan primitif cube. Patch #6: switch ditempel tepat 0.060 m dari permukaan dinding padat.
- Jangan mengubah floor lain (Act 1-4, Floor 20, Floor 21) atau shader yang dipakai floor lain (buat varian baru bila perlu).
- Tanpa commit sebelum acceptance criteria part ini terpenuhi dan audit PASS. Tanpa trailer Co-authored-by dari bot.

## Wajib di setiap part
1. Backup file yang diubah ke `AgentScripts/Backup_Poolroom/<part>/`.
2. Rebuild, lalu screenshot ke `Screenshots/` dari minimal 4 sudut, termasuk 1 sudut sejajar komposisi Referensi 1.
3. Ukur dan laporkan angka (script ukur disimpan di `AgentScripts/`), jangan cuma bilang "sudah mirip".
4. Tulis 3 selisih terbesar dengan Referensi 1, perbaiki, ulangi minimal 3 iterasi.
5. `All of the Lights -> Audit Scene & Prefabs (Zero Light Leaks)` hasil PASS 0 issues; `console status` 0 error; ukur FPS (target 60 di PC, asumsi).

## Jika ragu
Jika ada hal yang ambigu atau bertentangan dengan codebase atau AGENTS.md, berhenti dan tanyakan. Jika Referensi 1 atau 2 tidak terlihat atau tidak bisa dibuka, berhenti dan beri tahu saya. Jangan menebak.
```

---

## PART 1 — Layout baru (eksplorasi, twist, lift tersembunyi)

```markdown
# Part 1: Layout baru Floor 23 (anggap map baru)

(Tempel KONTEKS UMUM dulu.)

## Tujuan
Bangun ulang layout Floor 23 dari nol sebagai tempat eksplorasi. Pemain harus menjelajah dan tersesat sedikit, ada satu twist, dan lift keluar TIDAK boleh terlihat dari spawn maupun dari jalur utama sebelum waktunya.

## Aturan layout (WAJIB)
1. Tidak ada koridor lurus dari spawn ke lift. Jalur menuju lift minimal berbelok 4 kali dan melewati minimal 4 zona berbeda (bentuk, ukuran, dan suasana berbeda).
2. **Lift keluar harus tersembunyi:** pintu lift keluar tidak boleh terlihat (tidak ada raycast tak terhalang dari mata pemain, tinggi 1.7 m) dari spawn, dari titik mana pun dalam radius 10 m dari spawn, maupun dari titik mana pun yang berjarak > 12 m dari pintu lift. Pintu lift baru boleh terlihat setelah pemain berada ≤ 12 m dan sudah melewati twist.
3. **Twist (default yang saya minta; boleh diganti agent bila punya ide lebih baik, dengan alasan):** kedua switch (jumlah tetap 2) menyalakan pompa pengurasan. Setelah keduanya aktif, permukaan air di aula utama turun perlahan (animasi, ~20-30 detik), membuka lorong bawah air yang sebelumnya tergenang, yaitu satu-satunya jalan menuju ruang lift. Sebelum itu, ada jalur palsu yang buntu di mezzanine yang memberi petunjuk visual (cahaya caustic dari jendela atau tanda arah rusak) ke arah yang benar.
4. Ada minimal satu loop (jalur yang membuat pemain bisa kembali ke aula utama dari sisi lain) dan minimal satu lokasi dari mana pemain bisa melihat aula utama dari ketinggian (mezzanine/balkon) tanpa bisa melihat lift.
5. Aula utama: kolam organik melengkung, kolom berubin, plafon vault, sightline panjang (sesuai Referensi 1). Zona lain harus kontras: contoh (agent boleh menyesuaikan) lorong ruang ganti/loker yang sempit dan rendah, area shower/sauna berubin rapat, ruang pompa industri, lorong servis, dan mezzanine.
6. Ukuran map: bebas, tetapi total jalur tercepat dari spawn ke lift 120-220 m dan waktu jalan normal sekitar 3-5 menit tanpa tersesat lama.
7. Pertahankan fitur gameplay: 2 switch (aturan Patch #6, bukan tersembunyi di balik prop, dan wajib bisa dijangkau), Trace #3, ExitLift, dan relocating elevator. Perbarui `entryPos`, `entryYaw`, `exitPos`, `exitYaw`, `spawnPos`, dan koneksi Elevator persisten di `FloorDefinitionSO` mengikuti mekanisme yang dipakai Floor 23 saat ini (`useRelocatingElev`, `hasEntryAnchor`).
8. Struktur: gunakan mesh procedural melengkung dari Tahap C sebelumnya bila sudah ada (jangan dibuang), dan perluas. Semua struktur `TwoSided` dengan collider yang benar. Patch #2 (overlap header, tidak ada celah cahaya) tetap berlaku.
9. Siapkan lubang/bukaan untuk jendela besar (Part 2) di dinding aula utama dan di plafon vault; tandai node `Window_*` dan `Skylight_*` (belum perlu kaca).
10. Placeholder: bila gameplay di poin 3 tidak bisa dibuat dalam part ini, buat versi minimal yang bekerja (air turun dengan animasi sederhana, collider lorong bawah air aktif setelah air turun) dan catat batasannya.

## Larangan
- DILARANG menyalin layout lama (kotak 48×110 dengan jalur lurus) atau layout floor lain.
- DILARANG menaruh lift di sumbu pandang spawn.
- DILARANG membuat jalur buntu tanpa petunjuk sama sekali; pemain harus punya dasar untuk menebak arah.

## Verifikasi
- Buat script (`AgentScripts/`) yang: (a) mengambil sampel grid titik berjalan (navigable) setinggi mata 1.7 m, (b) raycast ke pintu lift keluar, (c) melaporkan jumlah titik yang bisa melihat lift beserta jaraknya, dan (d) menghitung panjang jalur terpendek spawn-ke-lift dan jumlah belokan (bisa dengan NavMesh atau graf zona).
- Gambar peta layout 2D (top-down screenshot atau PNG schematic) ke `Screenshots/F23_layout.png` yang menandai zona, spawn, switch, lift, dan twist.
- Playtest (script atau manual): pemain bisa dari spawn menyalakan 2 switch, melewati twist, dan sampai ke ExitLift.

## Acceptance criteria
- [ ] Hasil raycast: 0 titik di dalam radius 10 m dari spawn yang melihat pintu lift; 0 titik yang berjarak > 12 m dari pintu lift melihat pintu lift.
- [ ] Jalur terpendek 120-220 m, ≥ 4 belokan, ≥ 4 zona yang berbeda secara visual.
- [ ] Ada ≥ 1 loop dan ≥ 1 titik pandang tinggi ke aula utama.
- [ ] Twist berfungsi (switch → air turun → lorong terbuka → lift terjangkau).
- [ ] 2 switch, Trace #3, ExitLift, relocating elevator berfungsi.
- [ ] Audit PASS 0 issues, console 0 error, FPS ≥ 60 (asumsi) atau turun ≤ 10% dari sebelum part ini.
- [ ] Ada bukaan `Window_*` dan `Skylight_*` yang siap diisi Part 2.
```

---

## PART 2 — Jendela kaca sebagai sumber cahaya

```markdown
# Part 2: Jendela, skylight, dan matahari yang masuk lewat kaca

(Tempel KONTEKS UMUM dulu. Part 1 selesai.)

## Tujuan
Berikan sumber cahaya alami yang masuk akal: jendela besar dan skylight berkaca dengan bingkai (mullion) yang membentuk pola cahaya dan bayangan tegas di lantai, kolom, dan dinding. Cahaya HANYA masuk lewat jendela, bukan dari udara kosong.

## Yang harus dikerjakan
1. Isi bukaan `Window_*` (dinding aula utama, minimal 3 jendela tinggi/arched ukuran sekitar 2.5 m × 4-5 m) dan `Skylight_*` (celah di plafon vault) dengan: bingkai dan mullion kokoh (`TwoSided`, cast shadow), dan kaca `_Glass` (`castShadows: false`, transparan, sedikit refleksi/fresnel, `_EMISSION` mati sesuai Patch #5).
2. Matahari (Directional yang sudah ada) harus **miring** (elevasi 20-35° dari horizon) dan diarahkan sehingga masuk lewat jendela, membentuk patch cahaya berbentuk jendela dan bayangan mullion di lantai dan dinding seberang. Atur rotasi, `shadowNearPlane`, dan bias agar tepi bayangan tajam tapi tidak bocor di dinding tipis. Tutup semua jalur lain yang membuat matahari masuk (plafon dan dinding di luar bukaan harus menghalangi sepenuhnya).
3. Buat dunia luar jendela: bidang/skybox terang di luar (gradien langit pucat hangat, sedikit overexposed dengan bloom) supaya jendela terlihat seperti sumber cahaya. Jangan memakai Point light. Boleh tambah Spot soft bershadow di belakang jendela (ke dalam ruangan) sebagai bounce langit, mengikuti anggaran shadow.
4. Cookie awan/pohon (gobo) yang lembut pada matahari boleh dipakai untuk bayangan dinamis. Light shaft (volumetric) halus yang terlihat dari jendela.
5. Beberapa jendela hanya menyinari zona tertentu (zona lain sengaja teduh dan lebih gelap) agar tiap zona punya karakter cahaya berbeda: aula terang bersinar, lorong ruang ganti redup, ruang pompa dingin dan gelap.
6. Pantulan air: cahaya matahari yang jatuh ke kolam memantul sebagai caustic bergerak di plafon dan dinding atas (bukan hanya di dasar).
7. Skylight tidak boleh membuat dinding sekitarnya terbakar putih; kontrol dengan exposure/tonemapping, bukan dengan mematikan shadow.

## Larangan
- DILARANG mengaktifkan emission pada kaca atau membuatnya "menyala" sendiri.
- DILARANG cahaya yang masuk tanpa bukaan (cek dari luar bangunan: tidak ada cahaya bocor).
- DILARANG `Point` light dan light tanpa shadow.

## Acceptance criteria
- [ ] Dari sudut sejajar Referensi 1 terlihat ≥ 1 patch matahari berbentuk jendela dengan bayangan mullion tegas di lantai atau dinding, dan tepi patch memiliki penumbra tipis (tidak kabur total, tidak bergerigi).
- [ ] Patch matahari: luminance rata-rata di area patch ≥ 2.5× luminance di area teduh bermaterial sama dalam frame yang sama (laporkan angka dari screenshot).
- [ ] Kaca tembus pandang, tidak menyala sendiri, dan tidak membuat bayangan; mullion dan bingkai membuat bayangan.
- [ ] Zona tanpa jendela jelas lebih gelap dari aula (rata-rata luminance frame zona ≤ 60% dari aula; laporkan).
- [ ] Audit PASS 0 issues; tidak ada cahaya bocor (3 screenshot dari balik dinding dan plafon sebagai bukti).
- [ ] FPS ≥ 60 (asumsi) atau turun ≤ 10% dari akhir Part 1.
```

---

## PART 3 — Bayangan dan shading yang realistis

```markdown
# Part 3: Bayangan, shading, dan rasio cahaya yang realistis

(Tempel KONTEKS UMUM dulu. Part 1 dan 2 selesai.)

## Tujuan
Hilangkan tampilan "terang rata dan putih tanpa bayangan". Setiap objek harus punya sisi terang dan sisi teduh, ada bayangan kontak (contact shadow), dan ada gradien cahaya dari area terang ke area gelap.

## Diagnosis yang harus Anda verifikasi dulu (tulis hasilnya sebelum mengubah apa pun)
Cari penyebab kerataan, minimal periksa: (a) total intensitas Spot fill dan bounce yang menetralkan matahari, (b) intensitas dan warna ambient Trilight per-floor, (c) exposure/tonemapping/bloom yang memutihkan highlight dan mengangkat shadow, (d) `shadowStrength`, `shadowBias`, `shadowNormalBias`, dan resolusi shadow main light, (e) apakah shader ubin dan air benar-benar menerima shadow main light (keyword `_MAIN_LIGHT_SHADOWS_*`, `TransformWorldToShadowCoord`) dan shadow additional light di Forward+, (f) apakah SSAO/AO aktif dan terlihat, (g) light cookie dan layer yang meniadakan shadow.
Laporkan 3 penyebab terbesar dengan bukti (screenshot atau nilai), lalu perbaiki.

## Yang harus dikerjakan
1. **Rasio key:fill.** Matahari adalah key utama. Fill (ambient + bounce + Spot) dikurangi hingga rasio luminance area terkena matahari terhadap area teduh bermaterial sama minimal 3:1 (target 3-5:1). Jangan memakai "tambah fill" sebagai solusi gelap.
2. **Ambient.** Turunkan ambient Trilight dan jangan putih (krem hangat redup); biarkan sisi teduh menerima warna dari bounce, bukan dari ambient datar.
3. **Contact shadow dan AO.** Pastikan SSAO (atau AO tambahan) terlihat di sudut dinding/lantai, dasar kolom, tepi kolam, dan bawah balkon. Tambahkan occlusion geometris di shader ubin bila perlu (AO dari jarak ke permukaan terdekat atau vertex AO hasil bake dari builder).
4. **Shadow kualitas.** Main light shadow resolution dan cascade cukup agar bayangan kolom tajam dalam radius 25 m; tidak ada shadow acne atau peter-panning (cek tepi kolom, lantai, tepi kolam).
5. **Exposure dan tonemapping.** Sesuaikan agar highlight matahari tidak mem-clipping jadi putih rata (target: piksel ≥ 250/255 pada semua channel ≤ 3% dari frame) dan sisi teduh tidak hitam (area teduh ≥ 45/255 luminance, tetap berdetail).
6. **Bayangan di air.** Air menerima shadow (bayangan kolom dan mullion terlihat di permukaan dan dasar kolam).
7. **Bounce hangat berwarna.** Bayangan terdekat ke dinding terang mendapat tint hangat dari bounce (pakai probe, lightmap, atau Spot fill kecil bershadow) tetapi tetap lebih gelap dari area matahari.
8. Pertahankan palet krem-sage Referensi 1: jangan mengorbankan warna ubin demi kontras.

## Acceptance criteria (semua diukur dari screenshot, laporkan angka)
- [ ] Rasio luminance sunlit : shade pada material yang sama ≥ 3:1 di minimal 3 pasang area berbeda (lantai, kolom, dinding).
- [ ] ≤ 3% piksel frame yang clipping putih; min luminance area teduh ≥ 45/255.
- [ ] Bayangan kolom terlihat jelas di lantai dan di air; bayangan kontak di dasar kolom dan tepi kolam terlihat dari jarak 1 m dan 5 m.
- [ ] Standar deviasi luminance frame sudut-Referensi 1 ≥ 45 (frame tidak datar; angka referensi pembanding dilaporkan dari Referensi 1).
- [ ] Tidak ada shadow acne atau peter-panning pada 4 screenshot dekat (kolom, tepi kolam, tangga, pintu).
- [ ] Audit PASS 0 issues, console 0 error, FPS ≥ 60 (asumsi) atau turun ≤ 10% dari akhir Part 2.
```

---

## PART 4 — Sentuhan realistis dan props

```markdown
# Part 4: Detail realistis, props, dan storytelling lingkungan

(Tempel KONTEKS UMUM dulu. Part 1-3 selesai.)

## Tujuan
Buat Floor 23 terasa seperti kompleks kolam renang nyata yang ditinggalkan: detail fungsional, keausan halus, dan petunjuk cerita, tanpa merusak palet krem-sage dan tanpa menutup jalur.

## Yang harus dikerjakan
1. **Props reusable (Patch #5):** tambahkan lewat `PropLibraryBuilder.cs` (prefab di `Assets/_Project/Prefabs/Props/`, jangan cube primitif): loker pakaian, bangku ruang ganti, lane rope/pelampung pembatas, papan penanda kedalaman, kursi pengawas (lifeguard chair), handrail, keranjang handuk, bak cuci kaki, drain grate, papan tanda (exit/arah) yang aus. Gunakan model Blender bila tersedia di project; catat lisensi aset eksternal di `ASSET_LICENSES.md`.
2. **Keausan halus pada material:** noda air dan tanda ketinggian air pada dinding, retak ubin yang jarang, grout kotor di sudut, karat tipis di logam (pakai variasi di shader/decal, bukan mengotori semua permukaan). Act 5 memperbolehkan lebih lusuh dari Act 1, tapi pertahankan krem-sage.
3. **Air lebih nyata:** genangan di lantai dekat tepi kolam (reflektif), kilau basah di lantai pinggir kolam, tetesan atau riak kecil dari pipa bocor.
4. **Partikel halus:** debu di light shaft, uap tipis dekat area shower/sauna, kondensasi di kaca (efek shader ringan pada `_Glass`, tetap `castShadows: false`).
5. **Skala dan kejanggalan:** tempatkan elemen yang menandakan sesuatu yang aneh tetapi tidak berlebihan (mis. satu lane rope yang mengarah ke lorong, satu kursi pengawas yang menghadap ke arah lift tersembunyi). Petunjuk harus membantu eksplorasi (Part 1), bukan membocorkan lift.
6. **Audio ambient per zona:** pertahankan `Act5_PoolWaterLapAudio`; tambahkan reverb atau layer berbeda per zona (aula: gema panjang; lorong loker: dengung lampu pendek). Pakai aset CC0 dan catat lisensi.
7. **Optimasi:** gunakan GPU instancing/combine mesh untuk prop berulang; tidak ada material dengan `Default-Material`.

## Larangan
- DILARANG menutup jalur pemain, switch, atau sightline ke jendela dengan prop.
- DILARANG prop yang membocorkan posisi lift.
- DILARANG prop primitif cube/capsule untuk loker, bangku, dan kursi.

## Acceptance criteria
- [ ] ≥ 10 jenis prop baru, semuanya prefab reusable di `Assets/_Project/Prefabs/Props/` dan dipakai oleh builder via `SpawnReusableProp` atau helper setara.
- [ ] Tiap zona punya minimal 3 jenis prop yang sesuai fungsi zona itu.
- [ ] Genangan dan lantai basah terlihat memantulkan cahaya jendela.
- [ ] Switch tetap terjangkau (Patch #6; audit tidak menandai) dan tidak terhalang prop.
- [ ] Jalur terpendek Part 1 tetap berfungsi; raycast visibilitas lift Part 1 diulang dan hasilnya tetap 0 pelanggaran.
- [ ] Audit PASS 0 issues, console 0 error, FPS ≥ 60 (asumsi) atau turun ≤ 10% dari akhir Part 3.
```

---

## PART 5 — QA akhir dan laporan

```markdown
# Part 5: QA akhir Floor 23

(Tempel KONTEKS UMUM dulu. Part 1-4 selesai.)

## Tujuan
Verifikasi seluruh hasil Floor 23 dan perbaiki regresi. Jangan menambah fitur baru.

## Yang harus dikerjakan
1. Jalankan ulang semua pengukuran dan skrip dari Part 1-4 pada build terbaru dan kumpulkan hasilnya dalam satu laporan `Docs/F23_QA_REPORT.md`.
2. Playtest end-to-end (script atau manual): spawn → 2 switch → twist → lift keluar; lakukan 2 kali dengan urutan switch berbeda.
3. Cek regresi: Floor 20, Floor 21, dan minimal 2 floor Act 1-4 tetap dibangun dan lolos audit, dan tidak ada perubahan visual yang tidak disengaja pada mereka (screenshot sebelum/sesudah untuk 2 floor di antaranya).
4. Performa: ukur FPS rata-rata dan 1% low di 5 lokasi (aula utama, mezzanine, lorong bawah air, ruang pompa, dekat lift) dan laporkan; jelaskan bottleneck bila di bawah 60 FPS.
5. Isi bagian 6 `Docs/ACT5_RULES.md` dengan keputusan final (mode render, GI, budget shadow, jumlah light per zona).
6. Daftar 5 kekurangan visual terbesar yang masih ada dibanding Referensi 1 dan usulan perbaikan (jangan dikerjakan).

## Acceptance criteria
- [ ] Semua acceptance criteria Part 1-4 terpenuhi lagi pada build final (centang satu per satu di laporan dengan angka).
- [ ] Audit PASS 0 issues di seluruh floor yang diaudit; console 0 error; tidak ada NaN bloom flash.
- [ ] FPS ≥ 60 (asumsi) di 5 lokasi, atau dijelaskan.
- [ ] Laporan berisi screenshot side-by-side dengan Referensi 1 dan tabel angka (rasio sunlit:shade, % clipping, luminance per zona, panjang jalur, hasil raycast lift).
```

---

## Asumsi
- Twist default (pompa pengurasan menurunkan air, membuka lorong bawah air) adalah usulan saya; saya belum mendapat konfirmasi Anda. Boleh diganti.
- Target 60 FPS di PC dan jalur 120-220 m (3-5 menit) adalah perkiraan saya.
- Angka rasio (3:1 sunlit:shade, ≤ 3% clipping, min shade 45/255, std dev ≥ 45) adalah ambang awal yang saya pilih, bukan hasil ukur dari foto. Bandingkan dengan Referensi 1 dan sesuaikan bila terasa terlalu ketat atau longgar.
- Floor 20, Floor 21, dan Act 1-4 tidak diubah.
