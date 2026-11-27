# Arsitektur dan keputusan implementasi

```mermaid
flowchart LR
  U[Browser Angular] --> N[Nginx / API proxy]
  N --> A[ASP.NET Core modular monolith]
  A --> DB[(MySQL InnoDB)]
  A --> M[Media volume]
  A --> P[Midtrans sandbox / LocalSandbox]
  W[Operations worker] --> DB
  W --> SMTP[Mailpit / SMTP]
  P -->|Signed webhook| A
```

## Konsistensi inventaris

Seluruh pembuatan/konfirmasi booking, pembatalan, perubahan tanggal/jumlah, pemblokiran unit, serta tindakan front desk menggunakan transaksi InnoDB dengan isolation **READ COMMITTED** dan `SELECT Id FROM Hotels ... FOR UPDATE`. Lock per hotel menyederhanakan konsistensi lintas tipe kamar dan berlaku untuk beberapa instance API. Transaksi yang gagal di-rollback saat scoped connection dibuang.

Ketersediaan dihitung **untuk setiap malam** `[checkIn, checkOut)`: unit yang dapat dijual dikurangi jumlah unit pada Confirmed, Checked-in, Cancellation Requested, dan Pending Payment yang belum lewat batas. Minimum sepanjang periode menentukan apakah satu pilihan dapat dijual. Occupied tidak otomatis menghapus inventaris semua tanggal masa depan.

Pembatasan per hotel bersifat konservatif: tindakan pada tipe kamar berbeda tetap mengantre. Untuk trafik tinggi, strategi ini dapat diturunkan ke lock per tipe/malam dengan urutan lock konsisten. Index pencarian hotel dan rentang booking tersedia pada schema.

RoomInventoryHistory merekam perubahan kelayakan jual per tanggal hotel untuk denominator laporan. Satu hari menggunakan status terakhir; laporan tidak merekonstruksi inventaris sebelum event pertama. Housekeeping mempunyai status tersendiri: Clean belum Ready; Inspected membuat unit Ready.

## Harga dan uang

Uang menggunakan C# `decimal` dan MySQL `DECIMAL(18,0)` dalam Rupiah, bukan float. Pajak/layanan dibulatkan ke Rupiah dengan `AwayFromZero`. Harga setiap malam menggunakan kalender jika ada, lalu Jumat/Sabtu atau dasar; penyesuaian rate plan diterapkan terakhir.

BookingRooms menyimpan JSON price snapshot berisi tarif setiap malam, jumlah, nama tipe, dan rate plan yang disepakati. Booking menyimpan subtotal, tax, service, extra fee, discount dan total terpisah. Perubahan tarif berikutnya tidak mengubah snapshot booking.

## State machine

```mermaid
stateDiagram-v2
  [*] --> PendingPayment
  PendingPayment --> Confirmed: validated settlement
  PendingPayment --> Expired: deadline / failure
  PendingPayment --> Cancelled: cancel before payment
  Confirmed --> CancellationRequested
  CancellationRequested --> Confirmed: rejected
  CancellationRequested --> Cancelled: approved
  Confirmed --> CheckedIn: paid + date/time + ready units
  Confirmed --> NoShow: stay period ended
  CheckedIn --> CheckedOut: settled invoice
```

Late payment pada Cancelled/Expired mencatat pembayaran dan membuat refund Pending; tidak menghidupkan booking atau mengambil inventaris baru. Payment event key unik dan pengecekan state di bawah lock membuat callback berulang idempoten.

Refund Midtrans: Pending → Processing setelah gateway menerima permintaan → Processed setelah konfirmasi bank pada webhook/reconciliation. Refund manual/LocalSandbox dicatat Processed setelah manager memberikan referensi bukti. Status Cancelled dan status refund selalu terpisah.

## Identitas dan keamanan

- Password PBKDF2-SHA256, salt acak 16 byte, 600.000 iterasi, perbandingan constant time.
- Bearer token acak 256 bit, hanya hash SHA-256 tersimpan di Sessions, masa berlaku 8 jam, pencabutan saat logout/reset/nonaktif akun.
- Frontend menyimpan token di sessionStorage dan hanya mengirim Authorization ke API sendiri. Tidak memakai autentikasi cookie; endpoint API tidak mengandalkan cookie ambient untuk otorisasi sehingga pola CSRF cookie tidak berlaku.
- Semua akses data privat divalidasi di backend. UserRole platform dan HotelUsers per properti dibedakan; Manager, FrontDesk, Housekeeping mempunyai akses modul berbeda.
- SQL berparameter melalui Dapper. Interpolasi pengguna tidak menjadi SQL. Angular text binding, tidak ada raw HTML dari input pengguna.
- Rate limit endpoint autentikasi, batas body/file upload, magic-byte media check, nama file acak, hanya JPEG/PNG/WebP. Nginx menerapkan CSP dan header keamanan.
- Webhook Midtrans memverifikasi SHA-512 berdasarkan order ID, status code, gross amount, server key; nominal harus cocok. Checkout redirect bukan bukti pembayaran.
- Audit log menyimpan actor, hotel, tindakan, entitas, UTC timestamp, dan detail perubahan. Alasan diwajibkan pada moderasi, pembayaran manual, refund, dan perubahan transaksi.

## Waktu dan worker

Timestamp kejadian disimpan UTC. Stay dates adalah kalender lokal hotel (IANA timezone), tanpa konversi tanggal menginap ke UTC. Jam check-in/pembatalan diperiksa pada zona waktu hotel. Filter transaksi keuangan menggunakan batas tanggal UTC yang disebutkan pada UI.

Worker memeriksa expiry dan outbox setiap 20 detik, mengirim reminder untuk check-in besok, dan mencoba pengiriman email hingga 10 kali. Notifikasi masih dapat dilihat di akun walaupun SMTP belum berhasil. Deployment saat ini menjalankan satu worker di proses API; tidak ada klaim exactly-once SMTP lintas replika.

## Persistensi dan deployment

Compose menjalankan frontend, backend, MySQL, dan Mailpit. MySQL tidak diekspos ke host; port aplikasi/API/inbox hanya bind loopback. Database dan media menggunakan named volumes. Runtime backend menggunakan user non-root `app`. File `.env` diabaikan Git dan tidak masuk ZIP.

Schema awal idempoten dan perubahan tambahan melalui `Infrastructure/Migrations.cs`. Untuk pengembangan tim dengan migrasi kompleks, lanjutkan dengan migrasi bernomor/EF migration runner sebelum perubahan schema produksi.
