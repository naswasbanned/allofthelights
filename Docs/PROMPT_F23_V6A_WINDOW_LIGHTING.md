# Prompt v6a — Floor 23: kaca sebagai sumber cahaya + pencahayaan ulang (tanpa screenshot dari user)

Bagian 1 dari 2. Bagian 2 (bayangan realistis dan senter) menyusul. Kirim setelah perbaikan geometri selesai.

```markdown
# Floor 23 (Poolrooms): jendela kaca sebagai sumber cahaya + pencahayaan ulang

Baca dulu: `AGENTS.md` (Patch #1, #2, #5, #7), `Docs/ACT5_RULES.md` (anggaran shadow, keputusan render), lalu `Floor23PoolroomsBuilder.cs` (bagian lighting, penanda `Window_*` dan `Skylight_*`, `PoolroomsZoneLightCuller`), `PoolSerpentineLayout.cs` (data bab dan `SerpentineSample.Right`), `LightingStandards.cs`, dan `FloorPostFilterVolume.cs` (preset `PoolroomsShinyBlue`). Layout dan bab sudah final; JANGAN diubah.

## Tujuan
Ganti pencahayaan Floor 23 yang sekarang terang rata (matahari Directional + ~18 Spot fill + ambient tinggi) dengan pencahayaan yang bersumber dari KACA/JENDELA. Cahaya masuk dari samping lewat jendela, membentuk berkas cahaya (ray light) menyamping yang melintasi jalur pemain. Bab tanpa jendela dibuat redup.

## Aturan utama
1. **Letak kaca: di dinding sisi KANAN jalur, relatif terhadap arah pemain berjalan** (vektor `Right` pada garis tengah jalur, spawn ke ExitLift). Karena jalur berkelok, sisi kanan di dunia berubah-ubah; hitung posisi dan arah jendela dari `SerpentineSample.Right` per segmen, bukan dari sumbu dunia tetap.
2. **Cahaya menyamping:** berkas cahaya masuk dari jendela di dinding kanan, hampir horizontal (elevasi 10-25° dari horizon), menyilang jalur ke arah kiri, jatuh sebagai patch cahaya berbentuk jendela di lantai dan di dinding atau kolom seberang. Sudut terhadap normal dinding maksimal ±25°.
3. **Bab terang (punya jendela kanan):** Bab 2 (aula kolam), 3 (colonnade), 5 (atrium), 9 (jalan layang), 10 (aula kolom). Jendela tinggi 2.5-5 m, lebar 1.5-3 m, berulang dengan jarak 6-12 m (di aula besar boleh lebih jarang dan lebih besar). Bila sisi kanan jalur di bab itu berupa air terbuka tanpa dinding, bangun dinding luar/cangkang di sisi itu (tetap kedap) dan pasang jendelanya di sana.
4. **Bab redup (tanpa jendela, tanpa matahari):** Bab 1, 4, 6, 7, 8. Ambient rendah, hanya sumber kecil (panel lampu, lampu darurat). Peralihan terang ke redup di batas bab terjadi halus tetapi kontrasnya jelas.

## Yang harus dikerjakan
1. **Jendela dan kaca:** isi `Window_*` (dan `Skylight_*` bila searah dengan sisi kanan) dengan bingkai dan mullion kokoh (`ShadowCastingMode.TwoSided`, collider), serta kaca `_Glass` (`castShadows: false`, transparan, sedikit fresnel/refleksi, `_EMISSION` mati sesuai Patch #5). Kaca TIDAK menyala sendiri. Gunakan material yang sudah ada (`Mat_Pool_ClerestoryGlass`, `Mat_Pool_DaylightSkyGlow`) bila cocok.
2. **Sumber cahaya jendela:** tiap kelompok jendela mendapat light yang menyorot dari luar menembus kaca ke dalam, arah sesuai aturan 2. Karena matahari Directional hanya satu arah, tentukan sendiri solusi yang paling bersih dan catat alasannya: (a) Directional matahari diarahkan agar sesuai dengan sisi kanan di bab terang yang berkelok, atau (b) Spot soft bershadow per kelompok jendela (sudut sempit ±35-50°, bukan 150°+) di luar dinding, ditambah Directional bila perlu sebagai fill yang lemah. Semua light wajib shadow, bias dan near plane sesuai Patch #1, tanpa `Point`. Pengecualian Directional Act 5 berlaku (maks 1).
3. **Berkas cahaya terlihat (light shaft):** tambahkan volumetric/fake shaft halus dari tiap jendela mengikuti arah berkas (gunakan `PoolroomsLightShaft.shader` dan `Mat_Pool_LightShaft` yang sudah ada). Intensitas tipis, tidak mengaburkan ubin.
4. **Dunia luar:** latar di balik jendela terang (gradien langit pucat hangat, sedikit overexposed) agar kaca terbaca sebagai sumber cahaya. Tidak ada cahaya yang masuk tanpa bukaan.
5. **Pencahayaan ulang:** hapus atau turunkan fill yang menyebabkan terang rata. Turunkan ambient, bedakan ambient per tipe bab (terang vs redup), dan sesuaikan `PoolroomsShinyBlue` (exposure, bloom) supaya patch jendela terlihat jelas tanpa membakar putih. Floor 23 pakai config sendiri; jangan ubah `FloorConfigSO` atau shader floor lain.
6. **Anggaran dan culling:** patuhi `Docs/ACT5_RULES.md` (maks 8 light shadow tier High, total light bershadow ≤ 24). Perbarui `PoolroomsZoneLightCuller` untuk light baru, dan pastikan senter pemain TIDAK pernah ikut dimatikan culler dan tetap punya ruang di atlas shadow.
7. **Cahaya hanya lewat bukaan:** dinding, plafon, dan lantai menghalangi sepenuhnya (Patch #2: overlap header, tidak ada celah). Tidak ada cahaya bocor.

## Larangan
- Jangan mengubah layout, bab, switch, Trace #3, mekanisme lift, floor lain.
- Jangan menaruh jendela di sisi kiri jalur (kecuali bukaan sudah ada dan ditutup).
- Jangan mengaktifkan emission pada kaca; jangan `LightShadows.None`; jangan `Point`.
- Jangan menyentuh tuning bayangan detail dan senter (itu tahap berikutnya), tetapi jangan merusak senter yang ada.

## Verifikasi (agent mengambil dan memeriksa screenshot sendiri; simpan di `Screenshots/`; saya tidak akan mengirim screenshot)
Buat skrip di `AgentScripts/` yang menaruh kamera setinggi mata (1.7 m) di tiap bab terang dan 2 bab redup, menghadap searah jalan, lalu mengukur dan melaporkan:
- Posisi tiap jendela relatif terhadap `Right` jalur: 100% jendela berada di sisi kanan (dot(posisi jendela - titik jalur, Right) > 0).
- Arah berkas: sudut terhadap horizon 10-25° dan sudut terhadap normal dinding ≤ ±25° (hitung dari rotasi light).
- Patch cahaya di lantai/dinding seberang pada tiap bab terang (screenshot bukti, ≥ 1 patch berbentuk jendela per bab).
- Luminance rata-rata frame: bab terang vs bab redup (target bab redup ≤ 60% bab terang).
- Rasio luminance patch cahaya terhadap area teduh bermaterial sama ≥ 2.5:1.
- Piksel clipping putih ≤ 3% per frame bab terang.
- Bukti tanpa bocor: 3 screenshot dari balik dinding dan plafon dekat jendela.
- `All of the Lights -> Audit Scene & Prefabs (Zero Light Leaks)` PASS 0 issues; `console status` 0 error; FPS di 5 lokasi turun maks 10% dari sebelumnya (atau dijelaskan).
- Senter pemain masih menyala dan mati lewat F di semua bab terang (cek `spotLight.enabled`).

## Hasil akhir
Ringkas: pendekatan sumber cahaya yang dipilih (a atau b) dan alasannya, daftar jendela per bab (jumlah dan ukuran), tabel angka sebelum/sesudah, jumlah light per tier shadow, dan sisa masalah beserta alasannya.

## Asumsi
- "Kanan" berarti kanan pemain menurut arah berjalan spawn → ExitLift.
- Pembagian bab terang dan redup serta ukuran jendela adalah usulan saya; agent boleh menyesuaikan dengan alasan.
- Ambang angka (±25°, 2.5:1, 60%, 3%) pilihan awal saya, belum diuji.

## Jika ragu
Jika ada hal yang ambigu atau bertentangan dengan codebase atau AGENTS.md, berhenti dan tanyakan. Jangan menebak.
```
