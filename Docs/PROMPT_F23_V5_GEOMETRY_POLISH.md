# Prompt v5 — Floor 23: Polish geometri (collision, tangga, melayang, air kosong, rounded corner)

Layout "Serpentine Journey" sudah disetujui, jadi bentuk jalur DIKUNCI. Prompt ini hanya untuk membereskan kualitas geometri dan aksesibilitas. Jendela, bayangan, dan realisme (Part 2-5 di file v3) menyusul setelah ini lolos.

Lampirkan ke agent:
- **Referensi 1**: `Screenshots/F23_layout_topdown.png` (layout yang sudah disetujui; bentuk jalur tidak boleh berubah).
- **Referensi 2**: screenshot masalah yang Anda temukan (tabrakan, tangga bertabrakan, bangunan melayang, spot kosong tanpa air, sudut kaku). Beri keterangan tiap gambar: bab dan posisi. Kalau ada koordinat atau nama objek di Unity, tuliskan juga.
- **Referensi 3**: foto kolam krem (gaya sudut membulat: tepi kolam bullnose, kolom silinder, plafon lengkung).

Tempel **KONTEKS UMUM** dari `PROMPT_F23_V3_MAP_LIGHT_REALISM.md`, lalu prompt di bawah.

Catatan dari pemeriksaan saya pada laporan agent sebelumnya (`AgentScripts/part1_v4_report.txt`): verifikasinya hanya menguji garis tengah jalur (357/358 titik jalan), bukan seluruh geometri. Itu sebabnya tabrakan, tangga, bangunan melayang, dan ruang kosong lolos, dan satu titik `NoFloor@Ch01 (-76.0, 0.0, -12.6)` sudah terdeteksi tetapi tidak dianggap masalah. Builder juga masih memakai segmen dinding sumbu-X/Z (`AddWallSegX`, `AddWallSegZ`) dan `AddStaircase(start, end, ...)` di `Floor23PoolroomsBuilder.cs`. Dugaan saya, dari dua hal itulah sudut kaku dan tangga bertabrakan muncul, tapi saya belum memeriksa kode builder secara menyeluruh, jadi agent harus memverifikasinya sendiri.

---

```markdown
# Polish geometri Floor 23 (layout dikunci)

(Tempel KONTEKS UMUM dulu.)

## Tujuan
Geometri Floor 23 harus rapi dan bisa dilalui: tidak ada tabrakan yang menyangkut, tangga yang bertabrakan, bangunan melayang, ruang kosong tanpa air, atau sudut kaku. Seluruh jalur harus dapat diakses dari spawn sampai ExitLift.

## Referensi
- **Referensi 1** (top-down layout yang disetujui): bentuk jalur dan urutan bab DIKUNCI. Boleh menggeser titik kontrol maksimal 1 m bila perlu untuk menghilangkan tabrakan; catat setiap pergeseran di laporan.
- **Referensi 2** (screenshot masalah yang saya lampirkan): tiap gambar adalah bug yang harus hilang. Jika sebuah gambar tidak terlihat atau lokasinya tidak jelas, tanyakan, jangan menebak.
- **Referensi 3** (foto kolam krem): gaya sudut yang diinginkan, yaitu tepi kolam bullnose membulat, kolom silinder, plafon dan dinding melengkung halus.

## File yang relevan
`Assets/_Project/Scripts/Editor/`: `Floor23PoolroomsBuilder.cs`, `PoolSerpentineLayout.cs`, `PoolroomsMeshUtil.cs`, `PoolroomsProceduralGeometry.cs`, `PoolroomsPropsBuilder.cs`. Skrip verifikasi sebelumnya ada di `AgentScripts/` (mis. `verify_part1_v4_serpentine.cs`) dan perlu DIPERLUAS, bukan diganti dengan yang lebih lemah.

## Larangan
- DILARANG mengubah bentuk jalur, urutan bab, jumlah switch, posisi Trace #3, dan mekanisme lift (hanya boleh bergeser ≤ 1 m).
- DILARANG memperbaiki dengan menutupi masalah (mis. collider raksasa tak terlihat, menyembunyikan objek, atau menurunkan kualitas visual).
- DILARANG menambah tambalan manual per lokasi bila penyebabnya ada di generator. Perbaiki generatornya (sumber tunggal), lalu rebuild.
- DILARANG mengubah floor lain, shader floor lain, atau aturan `AGENTS.md`.
- Pencahayaan dan shading tidak dikerjakan di sini, tetapi harus tetap berfungsi dan lolos audit.

## TAHAP 0 — Bangun harness verifikasi LEBIH DULU (sebelum memperbaiki apa pun)
Buat skrip editor (`AgentScripts/verify_f23_polish.cs`, menu atau method statis) yang menghasilkan laporan `AgentScripts/f23_polish_report.txt` dengan bagian di bawah. Jalankan pada build SEKARANG dan simpan sebagai `f23_polish_report_BEFORE.txt` agar progres terukur.

1. **Tumpang tindih struktur (collision):** untuk semua collider struktural di prefab (lantai, dinding, tangga, plafon, kolom, railing), hitung penetrasi antar pasangan dengan `Physics.ComputePenetration`. Laporkan semua pasangan dengan penetrasi > 0.05 m yang bukan overlap sengaja (overlap sengaja yang diizinkan: dinding ke dalam lantai ≤ 0.05 m untuk menyegel cahaya, header kolinear +0.04 m, pintu masuk lantai 0.025 m). Tulis nama kedua objek, posisi, dan kedalaman.
2. **Bangunan melayang:** untuk setiap objek struktural (kolom, dinding, jalan layang, tangga, tiang, plafon), pastikan ada dukungan: raycast ke bawah dari titik-titik bawah bounding-nya menemukan collider lain dalam ≤ 0.02 m, atau objek tersebut ditandai tergantung (plafon, lampu gantung) dan raycast ke atas menemukan penyangga. Jalan layang (bab 9) harus punya tiang penyangga atau dinding di bawahnya setiap ≤ 8 m. Laporkan objek yang gagal.
3. **Ruang kosong tanpa air / void:** rasterisasi seluruh footprint (grid 0.5 m) dan klasifikasikan tiap sel: lantai jalur, permukaan air (dengan dasar kolam/lantai di bawahnya), padat (dinding/isi), atau VOID (tidak ada lantai, tidak ada air, tidak padat, dan terlihat dari jalur). Laporkan jumlah dan koordinat void. Tambahkan juga 48 tangkapan kamera setinggi mata yang diarahkan keluar dari jalur; hitung fraksi piksel yang memperlihatkan warna latar/skybox (void) atau bagian bawah dasar kolam yang bolong.
4. **Tangga:** untuk setiap tangga, laporkan lebar, tinggi riser, kedalaman tread, headroom (jarak dari anak tangga ke geometri atas), sambungan pendaratan atas/bawah (selisih tinggi dengan lantai jalur), dan jumlah collider lain yang tumpang tindih. Targetnya: riser 0.15-0.18 m, tread ≥ 0.28 m, lebar ≥ 1.8 m, headroom ≥ 2.2 m, sambungan landing ±0.01 m.
5. **Aksesibilitas:** simulasi berjalan dengan `PlayerController` dan `CharacterController` ASLI (pengaturan step offset, slope limit, radius, tinggi seperti di `PlayerController.cs`) sepanjang garis tengah dalam dua arah (spawn ke lift dan sebaliknya), plus di offset ±40% lebar jalur. Laporkan titik macet (kecepatan maju < 30% selama > 0.5 detik), lompatan tak disengaja, dan jatuh. Semua titik berikut harus dapat dijangkau dengan berjalan: spawn, 2 switch, Trace #3, ExitLift, semua landmark, dan tiap ceruk atmosfer.
6. **Sambungan:** celah atau tonjolan > 0.02 m antara segmen jalur, antar bab, dan antara lantai dengan ambang/tangga/jembatan.
7. **Sudut:** ukur semua sudut dinding vertikal (interior dan eksterior) di area yang bisa dilihat pemain dan laporkan jumlah sudut dengan radius < 0.5 m. Ukur juga tepi horizontal (coping, dasar dinding, plafon).
8. **Audit lama:** `LightLeakAuditor.RunFullAudit()` dan `console status`.

## Perbaikan (kerjakan sesuai urutan; setelah tiap kelompok, jalankan ulang harness)

### A. Generator dinding, lantai, dan plafon dari satu sumber (akar masalah sudut kaku dan tabrakan)
- Bangkitkan lantai, dinding, plafon, dan coping jalur sebagai **mesh ribbon kontinu** dari offset kiri/kanan spline (satu mesh per rentang), bukan dari kotak dinding sumbu-X/Z yang disambung. Join sudut memakai arc, bukan sambungan lurus.
- Radius belokan minimum: tepi dalam ≥ 0.6 m pada dinding; pada belokan jalur, radius dalam ≥ lebar jalur / 2. Sudut tegak lurus antar ruang diganti fillet radius ≥ 0.6 m. Tidak ada sudut vertikal tajam di area yang dilihat pemain.
- Plafon: cove (lengkung halus) di pertemuan dinding dan plafon; dasar dinding (baseboard) mengikuti kurva.
- Lantai: satu ribbon kontinu per bab, tinggi konsisten ±0.01 m, sambungan antar bab memakai potongan transisi yang tidak menimbulkan celah atau tonjolan.
- Collider: gunakan `MeshCollider` (non-convex statis) atau rangkaian box yang tidak saling menembus; tidak boleh ada dua collider struktural yang tumpang tindih di luar toleransi.

### B. Air dan dasar kolam
- Turunkan poligon air dari footprint: area dalam batas luar yang bukan jalur dan bukan padat. Setiap area air harus punya dasar kolam (lantai ubin) dan dinding kolam tertutup, sehingga tidak ada celah menembus ke void.
- Semua sel pada raster verifikasi yang terlihat dari jalur adalah air (dengan dasar), padat, atau jalur. Tidak ada void. Ketinggian air konsisten per badan air.
- Pagar air dalam (collider tak terlihat atau coping bullnose) tetap menahan pemain; wading di bab 5 dan 6 tetap berfungsi.

### C. Tangga dan tanjakan
- Bangun ulang pembangkit tangga (`AddStaircase`): hitung jumlah anak tangga dari selisih tinggi, riser 0.15-0.18 m, tread ≥ 0.28 m, lebar ≥ 1.8 m, stringer di samping, handrail yang tidak menutup jalur, landing atas dan bawah rata dengan lantai (±0.01 m).
- Pakai collider tanjakan (ramp) tak terlihat selaras tangga agar pemain naik/turun mulus; visual anak tangga tidak punya collider sendiri yang bertabrakan.
- Headroom ≥ 2.2 m. Jika bertabrakan dengan plafon, balok, atau jalan layang, naikkan plafon lokal atau pindahkan tangga (≤ 1 m) dan catat.
- Tangga tidak boleh menembus dinding, kolom, atau tangga lain; verifikasi dengan `OverlapBox` per anak tangga terhadap collider non-induk.

### D. Bangunan melayang
- Setiap objek yang gagal uji "melayang" diperbaiki di generator: tambahkan penyangga/tiang/dinding/pier yang menyambung, atau turunkan/naikkan objek hingga menempel (≤ 0.02 m). Jalan layang bab 9 diberi tiang atau dinding penyangga setiap ≤ 8 m dan pelat tepi yang menyambung ke dinding atau kolom.
- Kolom menyentuh lantai dan plafon. Plafon menyatu dengan dinding. Landmark dan prop menempel pada permukaan.

### E. Rounded corner di seluruh area yang terlihat
- Tepi kolam: coping bullnose (radius ≥ 0.06 m) kontinu di seluruh tepi air, tanpa putus di sudut.
- Kolom silinder halus (≥ 24 segmen), dasar kolom dengan plinth membulat.
- Lengkungan dan pintu: bentuk arch, bukan potongan persegi; bingkai dengan chamfer.
- Pertemuan dinding-lantai dan dinding-plafon pakai cove/baseboard membulat.
- Ubin dan UV tetap kontinu di permukaan lengkung (tidak melar, tidak retak di sambungan).

### F. Sambungan, tepi peta, dan sisa-sisa
- Tutup seluruh footprint dengan cangkang luar kedap; tidak ada void atau bukaan ke luar peta. Bukaan `Window_*` dan `Skylight_*` hanya boleh ada pada lokasi yang disediakan dan tertutup (kaca atau penutup sementara).
- Hapus objek yatim: sisa layout lama, collider tanpa mesh, mesh tanpa collider yang seharusnya padat, komponen tak terpakai (mis. sisa `PoolroomsDrainTwist` bila twist sudah dihapus dan tidak dipakai).
- Tidak ada Z-fighting pada sambungan (cek 20 titik sambungan bab; screenshot dari jarak 1 m dan 5 m).
- Titik `NoFloor@Ch01 (-76.0, 0.0, -12.6)` yang sebelumnya terdeteksi harus diperbaiki (bukan diabaikan).

## Acceptance criteria (semua diukur oleh harness dan dilaporkan sebelum/sesudah)
- [ ] Tabrakan struktural: 0 pasangan dengan penetrasi > 0.05 m (di luar overlap sengaja yang terdaftar).
- [ ] Melayang: 0 objek struktural tanpa dukungan; jalan layang punya penyangga ≤ 8 m.
- [ ] Void: 0 sel void terlihat dari jalur pada raster 0.5 m; fraksi piksel void pada 48 tangkapan = 0%.
- [ ] Tangga: semua tangga memenuhi riser 0.15-0.18 m, tread ≥ 0.28 m, lebar ≥ 1.8 m, headroom ≥ 2.2 m, landing ±0.01 m, 0 tabrakan dengan collider lain.
- [ ] Aksesibilitas: simulasi `CharacterController` asli menempuh spawn ke ExitLift dan kembali tanpa macet (0 titik macet), di garis tengah dan offset ±40% lebar; semua titik penting terjangkau dengan berjalan; tidak ada jebakan (pemain bisa keluar dari tiap sudut dan ceruk).
- [ ] Sambungan: 0 celah atau tonjolan > 0.02 m pada seluruh sambungan segmen.
- [ ] Sudut: 0 sudut vertikal dengan radius < 0.5 m di area yang terlihat pemain; tepi kolam bullnose kontinu.
- [ ] Z-fighting: 0 kasus pada 20 titik sambungan (bukti screenshot).
- [ ] Bentuk jalur sama dengan Referensi 1 (overlay top-down baru terhadap lama, pergeseran ≤ 1 m).
- [ ] `LightLeakAuditor.RunFullAudit()` PASS 0 issues, `console status` 0 error, FPS tidak turun > 5% dari sebelum polish di 5 lokasi (bab 2, 5, 6, 9, 10).
- [ ] Setiap gambar di Referensi 2 punya screenshot "sesudah" dari posisi yang sama, tanpa masalah tersebut.

## Deliverable
Laporan sebelum/sesudah (`f23_polish_report_BEFORE.txt`, `f23_polish_report_AFTER.txt`), daftar perubahan pada generator (file dan fungsi), screenshot sebelum/sesudah per masalah di Referensi 2, daftar pergeseran titik kontrol (jika ada), dan sisa masalah yang belum selesai beserta alasannya.

## Asumsi
- Toleransi angka (0.05 m penetrasi, 0.02 m sambungan, riser 0.15-0.18 m, tread ≥ 0.28 m, lebar tangga ≥ 1.8 m, radius ≥ 0.5-0.6 m) adalah pilihan saya, bukan standar yang Anda konfirmasi.
- Pergeseran titik kontrol maksimal 1 m diizinkan.

## Jika ragu
Jika ada hal yang ambigu atau bertentangan dengan codebase atau AGENTS.md, berhenti dan tanyakan. Jika Referensi 1, 2, atau 3 tidak terlihat atau tidak bisa dibuka, berhenti dan beri tahu saya. Jangan menebak.
```
