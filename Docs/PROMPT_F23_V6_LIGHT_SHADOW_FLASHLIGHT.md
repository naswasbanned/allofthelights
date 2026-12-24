# Prompt v6 — Floor 23: sumber cahaya, bayangan, dan senter yang berfungsi

Salin isi blok di bawah apa adanya. Tidak perlu screenshot atau konteks tambahan; agent diminta membaca file project dan memeriksa sendiri hasilnya. Kirim SETELAH prompt perbaikan geometri selesai.

```markdown
# Floor 23 (Poolrooms): sumber cahaya, bayangan realistis, dan senter yang berfungsi

Baca dulu: `AGENTS.md` (terutama Patch #7), `Docs/ACT5_RULES.md` (anggaran shadow, keputusan render di bagian 6), lalu file lighting Floor 23: `Floor23PoolroomsBuilder.cs` (bagian "ACT 5 LIGHTING + ZONE LIGHT CULLER"), `PoolroomsZoneLightCuller.cs`, `PoolSerpentineLayout.cs`, `FlashlightController.cs`, `GreyboxCoreLoopBuilder.cs` (pembuatan light senter, `BuildPlayer`), `GameLoopManager.cs` (ambient, `SetConfig` senter), `FloorPostFilterVolume.cs` (preset `PoolroomsShinyBlue`). Bentuk layout dan bab sudah final; JANGAN diubah.

## Masalah (laporan saya)
1. **Senter tidak berfungsi di Floor 23**: ditekan F (nyala/mati) tidak ada perubahan yang terlihat.
2. **Hampir tidak ada bayangan atau shading**: semua terang dan putih rata, terasa tidak realistis.
3. Tidak ada sumber cahaya alami yang masuk akal (jendela/kaca).

## Temuan awal saya dari kode (verifikasi sendiri, jangan dianggap pasti)
- Senter dibuat sebagai Spot light (shadow Soft, tier High) yang awalnya mati, di-toggle oleh `FlashlightController` (tombol F), dan parameternya diambil dari `FloorConfigSO`: Floor 23 memakai `flashlightIntensity 36`, `range 22`, `spotAngle 60`, sama seperti floor Act 5 lain.
- Floor 23 punya Directional matahari `intensity 3.6` yang selalu menyala, ditambah ~18 Spot fill dan ambient yang sama untuk keadaan "lit" dan "dark" (`ambientLit* == ambientDark*`). Artinya tidak pernah ada keadaan gelap, sehingga cahaya senter tertutup oleh cahaya lain. Dugaan penyebab utama masalah 1 dan 2 adalah cahaya sekitar terlalu dominan. Ini belum saya uji di runtime.
- Kemungkinan lain yang harus Anda periksa (bukan hanya yang di atas): senter ter-cull atau dinonaktifkan oleh sesuatu saat Floor 23 dimuat (mis. `PoolroomsZoneLightCuller`, light layer, `cullingMask`, pergantian `FloorConfigSO`), batas additional light atau atlas shadow di Forward+ membuat shadow senter dibuang, toggle tidak terhubung ke light yang benar setelah floor dimuat sebagai prefab, atau exposure dan bloom di preset `PoolroomsShinyBlue` meratakan perbedaan.

## Tahap 1 — Diagnosis senter (wajib, sebelum mengubah desain cahaya)
Tulis skrip di `AgentScripts/` yang memuat Floor 23 di scene persisten, menaruh pemain di 5 lokasi (satu per bab: 2, 4, 6, 7, 10), lalu untuk tiap lokasi: menonaktifkan/mengaktifkan senter lewat `FlashlightController.SetState`, mengambil screenshot dari kamera pemain, dan mengukur rata-rata luminance seluruh frame, rata-rata di area tengah (30% tengah frame), dan area sorot. Laporkan juga: apakah `spotLight.enabled` benar-benar berubah, nilai intensity/range/angle runtime, dan apakah light senter masuk daftar light yang dirender (cek jumlah additional light dan shadow atlas). Tentukan penyebab nyata dengan bukti angka, lalu perbaiki. Jangan menaikkan intensity senter secara membabi buta sebelum menemukan penyebab.

## Tahap 2 — Desain cahaya per bab (siang terang vs. gelap)
Floor 23 sekarang terang di mana-mana, sehingga senter tidak punya peran. Buat variasi cahaya per bab agar cahaya, bayangan, dan senter bermakna:
- **Terang oleh matahari lewat jendela/skylight:** Bab 2 (aula kolam), Bab 5 (atrium), Bab 9 (jalan layang), Bab 10 (aula kolom). Jendela besar (± 2.5 × 4-5 m, bermullion) dan skylight berkaca (`_Glass`, `castShadows: false`, tanpa emission, transparan) pada bukaan `Window_*` dan `Skylight_*` yang sudah disiapkan; bingkai dan mullion `TwoSided` dan membuat bayangan. Matahari (Directional yang sudah ada) miring (elevasi 20-35°) dan hanya masuk lewat bukaan; pola jendela dan bayangan mullion harus jatuh di lantai dan dinding. Dunia di luar jendela: latar terang (gradien langit pucat hangat, sedikit overexposed).
- **Redup/gelap (tanpa matahari, cahaya rendah):** Bab 1 (sebagian), Bab 3 (colonnade), Bab 4 (koridor loker), Bab 6 (dasar kolam kosong), Bab 7 (terowongan bawah air), Bab 8 (sauna). Ambient rendah dan hangat-dingin sesuai bab, hanya beberapa sumber kecil (panel lampu, lampu darurat). Di bab-bab ini senter harus terasa penting.
- Transisi cahaya antar bab halus (tidak tiba-tiba), tetapi kontras antara terang dan gelap jelas.

## Tahap 3 — Bayangan dan shading
- Rasio key:fill: area terkena matahari minimal 3× lebih terang dari area teduh bermaterial sama. Kurangi fill dan ambient datar; jangan memakai "tambah fill" untuk memperbaiki gelap.
- Bayangan jelas: kolom, mullion, tepi kolam, tangga, dan prop menghasilkan bayangan di lantai dan di air; bayangan kontak (AO/SSAO) terlihat di sudut dan dasar kolom.
- Highlight matahari tidak membakar jadi putih (maks 3% piksel frame ≥ 250/255) dan sisi teduh tidak hitam (≥ 40/255 di bab terang; di bab redup bebas, asal terbaca dengan senter).
- Kualitas shadow: tidak ada shadow acne, peter-panning, atau kebocoran cahaya di dinding tipis. Light leak audit harus PASS.
- Patuhi anggaran di `Docs/ACT5_RULES.md` (maks 8 light shadow tier High, total light bershadow ≤ 24). Hitung senter sebagai satu light bershadow tier High yang selalu dapat aktif. Pastikan culler zona tidak pernah mematikan senter dan menyisakan ruang di atlas untuk senter di setiap bab.

## Tahap 4 — Senter harus jelas berfungsi
- Di semua lokasi uji dan terutama di bab redup: senter nyala menghasilkan lingkaran/kerucut cahaya yang jelas dengan bayangan dari prop dan kolom; senter mati menghilangkan sorotan itu.
- Senter dapat dinyalakan dan dimatikan berulang kali (F) tanpa delay atau desinkronisasi dengan viewmodel, sebelum dan sesudah berpindah bab, dan setelah pemain memuat ulang floor.
- Jangan mengubah `flashlightIntensity/Range/SpotAngle` di config floor lain. Perubahan hanya di config Floor 23 atau bila bug ada di komponen bersama, perbaiki tanpa mengubah perilaku floor lain (uji di minimal 2 floor lain).

## Larangan
- Jangan mengubah layout, bab, switch, Trace #3, atau mekanisme lift.
- Jangan mengubah aturan `AGENTS.md` kecuali agent menemukan konflik nyata (tulis alasannya dan minta persetujuan saya).
- Jangan memakai `Point` light atau light tanpa shadow.
- Jangan membuat kaca menyala sendiri atau menaruh cahaya yang masuk tanpa bukaan.

## Verifikasi (ambil dan periksa screenshot sendiri; simpan di `Screenshots/`)
Laporkan angka sebelum/sesudah:
- Tahap 1: selisih luminance senter nyala vs mati di 5 lokasi (sebelum perbaikan).
- Rasio luminance sunlit : shade pada ≥ 3 pasang area. Target ≥ 3:1.
- Persentase piksel clipping putih. Target ≤ 3% di bab terang.
- Selisih luminance area sorot senter nyala vs mati: ≥ 1.8× di bab redup dan ≥ +15% di bab terang pada permukaan teduh, serta bayangan senter terlihat.
- Rata-rata luminance bab redup ≤ 60% bab terang.
- Bukti tidak ada cahaya bocor: 3 screenshot dari balik dinding dan plafon di dekat jendela.
- `All of the Lights -> Audit Scene & Prefabs (Zero Light Leaks)` PASS 0 issues; `console status` 0 error; FPS di 5 lokasi (turun maks 10% dari sebelum perubahan, atau jelaskan).

## Hasil akhir
Ringkas: penyebab senter tidak berfungsi (dengan bukti), perubahan pencahayaan per bab, tabel angka sebelum/sesudah, dan sisa masalah beserta alasannya.

## Asumsi
- Bab terang dan redup di atas adalah usulan saya; agent boleh menyesuaikan dengan alasan.
- Ambang angka (3:1, 3%, 1.8×, +15%, 40/255) adalah pilihan awal saya, bukan hasil ukur dari referensi.

## Jika ragu
Jika ada hal yang ambigu atau bertentangan dengan codebase atau AGENTS.md, berhenti dan tanyakan. Jangan menebak.
```
