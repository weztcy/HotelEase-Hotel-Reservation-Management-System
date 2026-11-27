# Verifikasi implementasi

Dijalankan pada 11 November 2026 pada Docker Desktop Linux containers.

## Pemeriksaan yang selesai

- Build production Angular berhasil, termasuk strict template checking dan lazy route chunks. Bundle awal sekitar 367 kB raw / 96 kB estimasi transfer.
- Publish ASP.NET Core 10 Release berhasil dengan MySqlConnector 2.6.2; restore terbaru tanpa peringatan kerentanan NuGet.
- `npm audit` melaporkan **0 kerentanan**; hasil mesin tersedia pada `dependency-audit.json`. Override glob/minimatch menjaga dependency CLI pada versi yang telah diperbaiki.
- API health melalui reverse proxy mengembalikan `healthy` dan memeriksa koneksi database.
- **49 pemeriksaan acceptance HTTP + MySQL lulus**, termasuk 12 request serentak memperebutkan satu unit. Hasil dan daftar lengkap: `test-results.json`.
- Mailpit menangkap email SMTP lokal dari outbox. Booking, konfirmasi, reminder, cancellation/refund dan recovery dapat ditinjau lewat inbox lokal.

## Pemeriksaan browser

- Registrasi pelanggan melalui formulir UI, kemudian login state dan navigasi akun.
- Pemilihan Deluxe Garden, quote server, rincian checkout, dan penyimpanan booking ke database.
- Pembuatan transaksi LocalSandbox dan settlement sukses melalui backend; UI menampilkan Confirmed serta kode booking.
- Riwayat reservasi pada viewport 390 × 844 piksel; lebar scroll document sama dengan viewport (390), tanpa overflow horizontal.
- Login pengelola, pemilihan properti, dashboard data nyata, modal rate plan, dan laporan yang mencerminkan pembayaran uji.
- Login admin, dashboard platform dan tampilan audit aktivitas yang tersimpan.
- Perbaikan CSP/stylesheet telah diverifikasi setelah reload versi build. Locale Angular menggunakan Bahasa Indonesia.
- Sesi admin diakhiri; tab deliverable berada pada halaman publik.

Screenshot hasil ada pada `screenshots/`: `home.jpg`, `manager-dashboard.jpg`, `admin-dashboard.jpg`, dan `mobile-bookings.jpg`.

## Batas bukti pengujian

Pengujian gateway eksternal memakai kredensial merchant belum dilakukan. Signature palsu ditolak pada endpoint Midtrans, sementara alur sukses/duplikat/expired/late payment diuji melalui provider LocalSandbox. Handler Midtrans, rekonsiliasi, dan bank-confirmed refund mengikuti dokumentasi penyedia tetapi tetap memerlukan validasi akun sandbox pengguna.

Browser QA dilakukan pada browser Chromium yang tersedia. Kompatibilitas Safari/Firefox belum diuji langsung. Uji beban berkepanjangan, failover, backup restore, SMTP eksternal, dan deployment publik berada di luar verifikasi lokal ini.
