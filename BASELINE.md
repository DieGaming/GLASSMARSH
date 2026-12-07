# Glassmarsh — Spesifikasi Rancangan Awal

Dokumen ini disusun pada 7 Desember 2026 berdasarkan prompt awal pengembangan Glassmarsh. Tanggal penguncian sebelum interaksi pertama dengan AI belum terverifikasi.

## Konsep permainan

Glassmarsh dirancang sebagai roguelite aksi 2D pemain tunggal dengan kamera tampak atas. Dalam setiap ekspedisi, pemain memilih rute, mencari jarahan, dan membuka jalan menuju bos. Jalur pendek dapat membawa pemain ke pertarungan yang lebih berbahaya. Pertemuan opsional memberi alasan untuk menyimpang dari jalur utama demi hadiah yang lebih baik. Pemain menang setelah mengalahkan bos dan kalah ketika kesehatan habis. Target durasi satu ekspedisi adalah 5–10 menit.

## Kriteria penerimaan prototipe pertama

| ID | Fitur | Kriteria selesai |
| --- | --- | --- |
| F1 | Kontrol dan pertarungan | Pemain dapat bergerak, membidik, menyerang, dan mengelak. Kesehatan dapat berkurang dan serangan yang mengenai sasaran memberi umpan balik yang jelas. |
| F2 | Peta dan rute | Satu bioma berisi 6–8 area terhubung, dua rute menuju bos, dan sedikitnya satu pertemuan opsional. Seed yang sama menghasilkan tata letak yang sama. |
| F3 | Senjata dan peningkatan | Tersedia tiga senjata dengan taktik berbeda, delapan peningkatan, tiga pilihan pada setiap titik hadiah, dan sedikitnya dua sinergi senjata–peningkatan. Peningkatan selama ekspedisi direset setelah menang atau kalah. Pembukaan permanen menambah pilihan untuk ekspedisi berikutnya. |
| F4 | Musuh dan bos | Pemain dapat menghadapi tiga jenis musuh dan satu bos. |
| F5 | Alur permainan | HUD menampilkan tujuan yang jelas. Kemenangan dan kekalahan masing-masing membuka layar akhir dengan tombol mulai ulang. |

Contoh taktik dalam prompt awal mencakup tebasan lebar untuk jarak dekat, panah tembus untuk musuh yang berbaris, serta cakram yang kembali sehingga posisi pemain memengaruhi lintasan serangan. Salah satu contoh peningkatan perilaku adalah cakram yang terbelah saat kembali.

## Batasan implementasi

Gunakan proyek Unity yang sudah ada. Periksa dan gunakan kembali scene, kontrol, serta sistem yang sesuai. Simpan definisi senjata dan peningkatan sebagai ScriptableObject yang dapat disunting. Pisahkan pembuatan tata letak dari penempatan pertemuan agar penambahan wilayah tidak memerlukan penulisan ulang generator peta.

## Pemeriksaan sebelum perluasan

1. Di Unity Play Mode, selesaikan satu ekspedisi dengan kemenangan dan satu dengan kekalahan. Periksa tombol mulai ulang dari kedua layar akhir.
2. Coba beberapa seed dan pastikan bos dapat dicapai. Ulangi satu seed untuk memeriksa konsistensi tata letak.
3. Bandingkan perilaku serangan sebelum dan sesudah mengambil peningkatan. Periksa sedikitnya dua pasangan senjata–peningkatan.
4. Catat scene awal, cara bermain, dan hasil pengujian. Tinjau durasi bermain terhadap target 5–10 menit.

Empat bioma, 30 senjata, dan 80 peningkatan merupakan sasaran perluasan setelah prototipe pertama selesai. Mode Endless, musik tambahan, distribusi CrazyGames, dan kontrol sentuh diminta pada tahap berikutnya.
