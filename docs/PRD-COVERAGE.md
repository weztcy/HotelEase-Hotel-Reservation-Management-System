# Matriks cakupan PRD v1.0

`Implementasi` berarti ada UI/API dan persistensi yang dapat dijalankan. Untuk integrasi eksternal, adapter tersedia namun pengujian merchant membutuhkan kredensial. Prioritas mengikuti PRD; fitur lanjutan yang secara eksplisit di luar MVP tidak diasumsikan sebagai instruksi untuk diaktifkan.

| Persyaratan | Implementasi | Lokasi utama |
| --- | --- | --- |
| AUTH-01–05 | Registrasi, login/logout, reset email, profil | Identity / account |
| AUTH-06–07 | Undangan/reset awal, status/peran HotelUsers, guard backend | Management / staff |
| AUTH-08 | Verifikasi email; telepon tidak diverifikasi melalui SMS | Identity |
| SRCH-01–03, 07 | Lokasi, tanggal, dewasa/anak, kapasitas, hotel aktif, nightly inventory | Catalog / Inventory / discover |
| SRCH-04–06 | Filter tipe, fasilitas, urut harga/popularitas/rating | Catalog / discover |
| SRCH-08 | Koordinat dan tautan peta OpenStreetMap | Hotel detail |
| HOTEL-01–07 | Profil, galeri, fasilitas, kebijakan, tipe, harga, availability | Catalog / hotel |
| HOTEL-08 | Rating/ulasan setelah Checked-out, satu per booking | Catalog / booking-detail |
| MHT-01–06 | Profil, media upload, urutan/hapus referensi foto, fasilitas, kebijakan, submission/moderasi | Management / manager |
| ROOM-01–08 | Tipe vs unit, kapasitas, status fisik, blokir, inventory, assignment | Management / Inventory / Bookings |
| ROOM-09 | Riwayat unit, assignment dan status melalui audit dan event | AuditLogs / RoomAssignments / RoomInventoryHistory |
| RATE-01–06 | Dasar, kalender, weekend, biaya, snapshot/rincian dan histori audit | Pricing / Inventory / Management |
| BOOK-01–08 | Multi-room/type, kontak, tamu, ringkasan, kode, riwayat/detail, pencarian staf | Bookings |
| BOOK-09 | Walk-in + akun pelanggan dan pembayaran manual | Management / Bookings / Payments |
| BOOK-10 | Permintaan tanggal/jumlah dan keputusan manager, total tetap | BookingChanges |
| PAY-01–04 | Midtrans sandbox adapter, LocalSandbox, status, signature, event idempoten, transaksi | Payments |
| PAY-05 | Bukti transaksi teks dapat diunduh | Payments / booking-detail |
| PAY-06 | Pembayaran manual dengan alasan/ref dan audit, manager | Payments |
| PAY-07 | Midtrans server-side GET status dan pemroses yang sama | Payments |
| CANC-01–03 | Snapshot kebijakan, pengajuan, approval/rejection, release inventory | Bookings |
| CANC-04–06 | Refund penuh untuk pembatalan yang memenuhi policy, catatan/status/notifikasi terpisah | Payments / Refunds |
| CI-01–04 | Filter kedatangan, verifikasi, unit siap, check-in dan petugas/waktu | Bookings / manager / booking-detail |
| CO-01–04 | Filter keberangkatan, validasi tagihan, checkout, pembuatan task | Bookings |
| HK-01–06 | Daftar, state berurutan, assignment, notes, history, readiness | Management / HousekeepingTasks |
| REP-01–08 | Operasional, dana/refund/net, status, okupansi, tipe, metode, filter, CSV | Reporting |
| ADM-01–08 | Platform metrics, moderasi, akun, memberships, booking/payments, audit, hold config | Administration |
| NOTIF-01–06 | Persistent SMTP outbox, booking/payment/failure/cancel/refund/reminder, feed staf | OperationsWorker / dashboard |
| 6.1–6.3 | Nightly availability, transaksi/lock hotel, hold configurable, worker expiry, late-payment refund | Inventory / Database / Payments |
| 6.4–6.5 | Snapshot harga/policy, alasan/keputusan cancellation, refund independen | Bookings / Payments |
| 10.1–10.4 | Auth backend, hashing/token, parameterized SQL, validation, transaksi, uang decimal, timezone, responsif | Infrastructure / UI |
| 11 | Angular, Tailwind, ASP.NET Core, MySQL, Docker Compose | frontend / backend / compose.yaml |
| 12 | Acceptance HTTP test dengan database nyata dan uji browser | backend/tests / test-results.json |

## Keputusan yang dibuat untuk menghindari ambiguitas PRD

Guest dapat mencari; checkout wajib akun. Pembayaran penuh, IDR, tanpa komisi. Satu manager dapat mengelola beberapa hotel. Rate plan refundable/non-refundable tersedia, dan kebijakan gabungan menggunakan ketentuan yang paling ketat. Identitas cukup berupa referensi bahwa verifikasi telah dilakukan, tanpa menyimpan foto dokumen. Verifikasi dokumen legal hotel tidak diklaim. Admin meninjau profil/properti dan bertanggung jawab pada keputusannya.

Perubahan jumlah/tanggal yang memerlukan selisih pembayaran diarahkan ke pembatalan/pemesanan ulang; tidak ada perubahan nominal transaksi lama secara diam-diam. Refund awal penuh sesuai policy; partial-refund yang telah dikonfirmasi gateway dapat dicatat sebagai status tetapi tidak ada formulir split refund bebas.

## Fitur lanjutan yang tetap di luar MVP

Loyalty/poin, kupon/referral kompleks, AI dynamic pricing, OTA/channel manager, native mobile, smart lock, layanan restoran/spa/transport komprehensif, multi-currency/language, dan akuntansi penuh mengikuti bagian 2.2. PRD menempatkannya sebagai kandidat setelah proses inti stabil, bukan acceptance requirement MVP.

## Verifikasi eksternal yang belum dapat diselesaikan tanpa konfigurasi pengguna

Midtrans Snap, notifikasi settlement/refund, serta kemampuan refund per metode harus diuji memakai akun merchant sandbox. Email SMTP eksternal, object storage cloud, dan hosting HTTPS tidak disiapkan menggunakan akun pengguna karena tidak ada kredensial/deployment target. Mailpit dan media volume lokal dapat dijalankan sekarang.
