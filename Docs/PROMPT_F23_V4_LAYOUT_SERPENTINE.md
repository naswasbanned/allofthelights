# Prompt v4 — Floor 23 Poolrooms: Layout "Serpentine Journey" (linear, besar, fokus ke jalan keluar)

Ini PENGGANTI Part 1 di `PROMPT_F23_V3_MAP_LIGHT_REALISM.md`. Part 2-5 di file itu (jendela, bayangan, realisme, QA) dilanjutkan setelah layout ini disetujui, dan perlu disesuaikan dengan layout baru (zona/bukaan jendela mengikuti bab di bawah).

Lampirkan ke agent:
- **Referensi 1**: gambar peta papan permainan jalur berkelok (hanya untuk STRUKTUR ALUR, bukan gaya gambar).
- **Referensi 2**: foto kolam indoor ubin krem (mood, material, skala ruang).
- **Referensi 3** (opsional tapi disarankan): screenshot top-down atau layout hasil Part 1 lama, dengan keterangan "jangan diulang, terlalu kecil dan tanpa rasa eksplorasi".

Tempel **KONTEKS UMUM** dari file v3 di awal, lalu prompt di bawah.

---

```markdown
# Part 1 (v4): Layout baru Floor 23 — "Serpentine Journey"

(Tempel KONTEKS UMUM dari PROMPT_F23_V3_MAP_LIGHT_REALISM.md dulu.)

## Tujuan
Ganti total layout Floor 23. Hasil sebelumnya terlalu kecil dan tidak terasa eksplorasi. Yang saya mau: satu perjalanan panjang, BESAR, dan LINEAR (satu jalur utama berkelok-kelok seperti Referensi 1), melewati ruang-ruang poolroom liminal yang megah dan berbeda-beda. Fokus pemain adalah menemukan jalan keluar dan menikmati ruangnya, BUKAN berburu switch.

## Referensi
- **Referensi 1** (gambar peta jalur berkelok yang saya lampirkan: satu jalur panjang yang berbelok tajam, melingkar mengelilingi badan air, dengan beberapa bendera sebagai penanda). Ambil: struktur alur (satu jalur, banyak tikungan balik/hairpin, jalur mengitari air sehingga bagian jalur lain terlihat dari seberang air, penanda di sepanjang jalur). Abaikan: warna dan gaya gambarnya. Kemiripan: struktur alur harus sama dalam semangat; ukuran dan detail bebas.
- **Referensi 2** (foto kolam indoor krem yang saya lampirkan): skala dan mood tiap ruang, bukan layout.
- **Referensi 3** (layout lama, bila dilampirkan): contoh yang TIDAK boleh diulang.
- Motif liminal poolroom (dari estetika Backrooms "Poolrooms" dan liminal space): ruang ubin tak berujung, aula kolam kosong berlangit-langit tinggi, koridor lengkung berulang, kolam yang tampak tak berdasar, ruang kedap dengan dengung lampu dan gema air, perasaan "tempat ini seharusnya ramai tapi kosong", skala ruang yang membuat pemain terasa kecil. Gunakan sebagai inspirasi tiap bab; jangan menyalin gambar tertentu.

## Prinsip desain (WAJIB)
1. **Linear tapi besar.** Hanya satu jalur utama dari spawn ke lift keluar. Tidak ada cabang yang menyesatkan atau jalur buntu "mencari kunci/switch". Pemain tidak boleh tersesat; yang menantang adalah luasnya ruang dan ketidaktahuan seberapa jauh lagi.
2. **Jalur berkelok seperti Referensi 1.** Jalur melakukan banyak tikungan balik (hairpin/switchback) dan melingkar mengelilingi badan air, sehingga jarak lurus spawn-lift pendek tetapi jarak tempuh panjang.
3. **Visual rhyme lewat air.** Jalur di sisi lain badan air tampak dari jalur sekarang (bagian yang sudah dilewati atau yang akan dilewati) tetapi tidak bisa dijangkau langsung (dipisah air dalam, bukan tembok). Ini membuat pemain merasakan peta yang besar dan tahu dia sudah "jauh".
4. **Lift keluar tersembunyi.** Pintu lift baru terlihat saat pemain di bab terakhir. Tidak ada garis pandang ke lift dari spawn, bab 1-9, atau titik mana pun > 12 m dari pintu lift.
5. **Penanda (landmark) seperti bendera di Referensi 1.** Tiap bab punya 1 landmark dengan siluet dan warna unik yang terlihat dari jauh sebagai tujuan sementara (mis. menara pengawas, lengkungan besar, papan kedalaman raksasa, tangga kolam, lampu gantung). Landmark bab berikutnya harus terlihat atau terisyaratkan (cahaya, suara, bayangan) dari akhir bab sekarang, kecuali dari bab 9 ke 10.
6. **Pemain tidak diberi UI penunjuk arah.** Arah dibaca dari: lebar dan lantai jalur (jalur utama selalu lantai ubin bersih/terang), gradien cahaya, landmark, dan suara air.
7. **Variasi skala.** Bergantian antara ruang sempit-rendah (2.6-3.2 m) dan aula megah (8-12 m); pemain berulang kali merasakan "kompresi lalu pelepasan".

## Spesifikasi skala
- Panjang garis tengah jalur (centerline): **500-700 m**. Waktu jalan normal sekitar 8-12 menit.
- Footprint total boleh sampai sekitar 220 m × 160 m. Lebar jalur: 3-6 m di koridor, 6-12 m di aula.
- Rasio panjang jalur : jarak lurus spawn ke lift ≥ **3:1**.
- Minimal **6 tikungan balik ≥ 120°** di sepanjang jalur.

## Bab (default saya; agent boleh menyesuaikan urutan/ukuran dengan alasan, tapi minimal 9 bab dengan karakter berbeda)
1. **Arrival Vestibule** (~25 m, lorong ubin sempit di depan lift masuk, langit-langit 3 m). Spawn di sini. Keluar membuka ke aula besar (efek pelepasan).
2. **Grand Pool Hall** (~70 m, tinggi 9-10 m, kolam organik besar dengan kolom ubin seperti Referensi 2). Jalur memutari kolam; landmark: lengkungan besar jauh di seberang air.
3. **Arched Colonnade Causeway** (~60 m, jalan sempit di atas air dengan lengkungan berulang di kedua sisi, air di kedua sisi).
4. **Locker Winding Corridor** (~50 m, rendah, berkelok-kelok, loker, cahaya redup, suasana sempit sebelum pelepasan berikutnya). Switch #1 ditempatkan di dinding jalur ini (lihat bagian Switch).
5. **Shallow Flooded Atrium** (~80 m, berjalan di air setinggi mata kaki dengan slow-zone, skylight, kolom, cermin air; landmark tinggi di tengah).
6. **Descent into the Drained Basin** (~60 m, tangga turun ke dalam kolam kosong; berjalan di dasar kolam dengan garis lane di lantai dan dinding setinggi 5 m, tangga logam di dinding). Trace #3 ditempatkan di sini.
7. **Under-Water Service Tunnel** (~45 m, terowongan servis dengan panel kaca ke bawah permukaan kolam; terlihat aula bab 2 dari sisi lain, visual rhyme). Switch #2 di sini.
8. **Steam & Sauna Tile Rooms** (~50 m, ruang ubin rapat, sightline pendek, uap tipis, pintu lengkung berulang).
9. **Mezzanine Catwalk over the Whole Route** (~80 m, jalan layang setinggi 6 m yang menunjukkan hamparan bab-bab sebelumnya di bawah, menegaskan skala; lift TIDAK terlihat).
10. **Pillar Forest & Exit** (~90 m, aula kolom grid dengan sedikit lengkung, cahaya memudar; lift keluar baru terlihat dalam radius 12 m, di balik lengkungan terakhir).
(Total ≈ 610 m.)

## Switch, Trace, dan Lift
- Switch tetap **2** (sistem game ini mengandalkan lampu), tetapi bukan fokus: tempatkan di dinding padat dalam jarak ≤ 3 m dari garis tengah jalur utama, terlihat jelas, tanpa perlu dicari (Patch #6 tetap berlaku). Pemain melewati keduanya secara alami.
- Trace #3 di bab 6. ExitLift dan relocating elevator di bab 10. Perbarui `spawnPos`, `entryPos`, `entryYaw`, `exitPos`, `exitYaw`, dan anchor Elevator persisten di `FloorDefinitionSO` mengikuti mekanisme Floor 23 saat ini (`useRelocatingElev`, `hasEntryAnchor`).
- Hapus twist "pompa pengurasan dan air turun" dari versi sebelumnya (jika sudah ada); tidak dipakai di layout ini.

## Cara membangun (WAJIB data-driven)
1. Definisikan jalur sebagai **spline/daftar control point 2D** (satu tabel data di builder, mis. `PoolSerpentineLayout`) dengan atribut per segmen: lebar, tinggi langit-langit, tipe lantai, tipe bab. Semua geometri (lantai jalur, coping/tepi, dinding luar, badan air, kolom) dibangkitkan dari data itu secara procedural, supaya saya bisa mengubah bentuk jalur dengan mengubah tabel tanpa membangun ulang manual.
2. Gunakan ulang material, shader ubin dan air, dan utility mesh procedural lengkung yang sudah ada. Jangan membuang kualitas visual yang sudah dicapai (ubin, air, tangga). Hapus hanya layout lama.
3. Badan air di sisi jalur: air dalam, dengan tepi/coping dan collider tak terlihat atau pagar rendah supaya pemain tidak bisa menyeberang atau jatuh keluar peta. Satu-satunya air yang boleh dilewati adalah zona wading di bab 5 dan 6.
4. Semua struktur `TwoSided` dengan collider yang benar; Patch #2 (overlap header, tidak ada celah cahaya) tetap berlaku.
5. Kinerja skala besar: bagi map jadi bab/zona dengan occlusion culling (baked) atau culling per zona, aktifkan light per zona (`LightZones` / mekanisme zona existing) agar jumlah light bershadow aktif sekaligus ≤ 24 (anggaran `Docs/ACT5_RULES.md`), pakai batching/instancing untuk kolom dan lengkungan berulang, dan atur far clip dan fog agar tidak ada pop-in menyolok.
6. Siapkan penanda bukaan `Window_*` dan `Skylight_*` (belum diisi kaca) di bab 2, 5, 9, 10 untuk part jendela berikutnya. Biarkan pencahayaan yang ada tetap cukup terbaca; jangan mengerjakan shading/shadow di part ini.

## Larangan
- DILARANG layout kotak dengan jalur lurus, atau cabang yang menyesatkan.
- DILARANG membuat jalur buntu (kecuali ceruk atmosfer ≤ 12 m yang jelas bukan jalur utama, maks 6 buah, berisi prop atau lore).
- DILARANG lift terlihat dari spawn atau dari bab 1-9.
- DILARANG jalan pintas: pemain tidak boleh bisa melompati air atau memotong tikungan (collider harus menutup).
- DILARANG mengubah floor lain atau shader yang dipakai floor lain.
- DILARANG menaruh switch tersembunyi atau di balik prop.

## Verifikasi (WAJIB, kerjakan lewat script di AgentScripts/)
1. **Peta top-down**: render dan simpan `Screenshots/F23_layout_topdown.png` dengan jalur, bab (diberi nomor), spawn, switch, Trace, lift, dan landmark ditandai (mirip gaya Referensi 1).
2. **Panjang dan tikungan**: hitung panjang centerline, jarak lurus spawn ke lift, rasio, dan jumlah tikungan ≥ 120°.
3. **Visibilitas lift**: sampel grid titik berjalan setinggi mata 1.7 m, raycast ke pintu lift; laporkan jumlah titik yang bisa melihat lift menurut bab dan jarak.
4. **Tidak ada jalan pintas**: hitung jalur terpendek NavMesh (atau graf) spawn ke lift dan bandingkan dengan panjang centerline.
5. **Visual rhyme**: tunjukkan ≥ 3 titik pandang (screenshot) di mana pemain melihat bagian jalur lain melintasi air.
6. **Playtest end-to-end** (script atau manual): spawn sampai ExitLift; laporkan waktu tempuh.
7. Audit `All of the Lights -> Audit Scene & Prefabs (Zero Light Leaks)` dan `console status`; ukur FPS di 5 lokasi (bab 2, 5, 6, 9, 10).

## Acceptance criteria
- [ ] Panjang centerline 500-700 m; rasio panjang jalur : jarak lurus ≥ 3:1; ≥ 6 tikungan ≥ 120°.
- [ ] Minimal 9 bab, masing-masing dengan karakter dan skala berbeda; ada kompresi/pelepasan skala berulang.
- [ ] 0 titik grid yang melihat pintu lift dari bab 1-9 atau dari jarak > 12 m.
- [ ] Jalur terpendek NavMesh ≤ 1.1× panjang centerline (tidak ada jalan pintas).
- [ ] ≥ 3 titik visual rhyme melintasi air dan ≥ 8 landmark unik; landmark bab berikutnya terlihat atau terisyaratkan di akhir tiap bab (kecuali bab 9 ke 10).
- [ ] 2 switch berada ≤ 3 m dari jalur dan lolos Patch #6; Trace #3 di bab 6; ExitLift dan relocating elevator berfungsi; spawn tidak berada di sumbu pandang lift.
- [ ] Peta top-down tersimpan dan jalur menyerupai alur Referensi 1 (berkelok, hairpin, mengitari air).
- [ ] Tidak bisa jatuh keluar peta atau menyeberang air dalam (uji tabrakan di 10 titik tepi).
- [ ] Audit PASS 0 issues, console 0 error, FPS ≥ 60 (asumsi) di 5 lokasi, atau penjelasan bottleneck dan rencana perbaikan.
- [ ] Layout dapat diubah hanya dengan mengubah tabel data jalur (jelaskan cara di akhir laporan).

## Deliverable
File builder/data yang diubah (path), peta top-down, tabel hasil verifikasi, daftar bab dengan panjang aktual dan landmark, serta catatan batasan.

## Asumsi (jangan ditebak lebih jauh; tanyakan bila bertentangan dengan codebase)
- Panjang 500-700 m, footprint ≤ 220×160 m, 10 bab; target 60 FPS di PC (belum dikonfirmasi saya).
- Jumlah switch tetap 2 karena sistem game bergantung padanya.

## Jika ragu
Jika ada hal yang ambigu atau bertentangan dengan codebase atau AGENTS.md, berhenti dan tanyakan. Jika Referensi 1, 2, atau 3 tidak terlihat atau tidak bisa dibuka, berhenti dan beri tahu saya. Jangan menebak.
```
