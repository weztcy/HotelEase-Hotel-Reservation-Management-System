# REST API

Base URL lokal: `http://localhost:5270/api`. Browser menggunakan proxy same-origin pada port 4270. JSON memakai camelCase untuk model typed; row laporan Dapper dapat memakai PascalCase, dinormalisasi oleh `frontend/src/app/core/api.ts`.

Login/register mengembalikan `{token,user}`. Sertakan `Authorization: Bearer TOKEN` pada endpoint privat. Token berlaku 8 jam dan dapat dicabut. Error: `{message,traceId}`; status 400 validasi, 401 belum masuk, 403 hak akses, 404 tidak ditemukan, 409 konflik state/inventaris/duplikat, 429 rate limit.

## Publik dan akun

| Method | Path | Keterangan |
| --- | --- | --- |
| GET | `/health`, `/config` | Health database dan mode pembayaran |
| POST | `/auth/register` | name, email, phone, password (10–128 karakter) |
| POST | `/auth/login` | email, password |
| POST | `/auth/logout` | Hapus sesi saat ini, 204 |
| GET | `/auth/me` | user dan memberships hotel aktif |
| POST | `/auth/forgot-password` | email, respons generik |
| POST | `/auth/reset-password` | token, password, revoke semua sesi |
| POST | `/auth/verify` | token verifikasi |
| POST | `/account/verification` | Kirim verifikasi email |
| PUT | `/account/profile` | name, phone |
| GET | `/account/bookings`, `/account/notifications` | Data milik pengguna |
| GET | `/hotels` | q, checkIn, checkOut, adults, children, rooms, facility, roomType, sort |
| GET | `/hotels/:slug` | checkIn/checkOut, hotel, tipe, ratePlans, availability, reviews |
| POST | `/quotes` | Pilihan kamar dan tanggal; harga server |
| POST | `/reviews/:bookingId` | rating 1–5, comment; harus selesai menginap |

## Reservasi dan pembayaran

```json
{
  "hotelId": 1,
  "checkIn": "2027-01-10",
  "checkOut": "2027-01-12",
  "adults": 2,
  "children": 0,
  "guestName": "Nama Tamu",
  "email": "tamu@example.com",
  "phone": "081234567890",
  "notes": "Permintaan opsional",
  "items": [{"roomTypeId": 1, "quantity": 1, "ratePlanId": null, "guests": ["Nama Tamu"]}]
}
```

Untuk quote, hanya hotelId, checkIn/out, adults/children, dan items `{roomTypeId,quantity,ratePlanId?}` yang diperlukan. Tanggal contoh harus diganti sesuai kalender aplikasi.

| Method | Path | Keterangan |
| --- | --- | --- |
| POST | `/bookings` | Body di atas; `customerId` hanya untuk staf manual-booking |
| GET | `/bookings/:id`, `/booking-code/:code` | Detail privat lengkap |
| POST | `/bookings/:id/payment` | Buat/ambil transaksi, redirect URL |
| POST | `/bookings/:id/sandbox-payment` | result Paid/Failed/Expired, Development LocalSandbox saja |
| POST | `/payments/midtrans/webhook` | Payload gateway, signature wajib |
| GET | `/bookings/:id/receipt` | Unduhan teks bukti transaksi |
| POST | `/bookings/:id/cancel` | reason; mengajukan pembatalan |
| POST | `/bookings/:id/change-requests` | checkIn/out, items, reason |
| POST | `/manage/bookings/:id/change-requests/:requestId/decision` | approve, reason; Manager |
| POST | `/manage/bookings/:id/cancellation` | approve, reason; Manager/FrontDesk |
| POST | `/manage/bookings/:id/check-in` | roomIds[], identityReference |
| POST | `/manage/bookings/:id/check-out` | Checked-in dan lunas |
| POST | `/manage/bookings/:id/no-show` | reason, sesudah periode menginap |
| PUT | `/manage/bookings/:id/dates` | checkIn/out, reason; total tetap |
| POST | `/manage/bookings/:id/manual-payment` | reference, reason; Manager |
| POST | `/manage/payments/:id/reconcile` | GET status gateway; Manager |
| POST | `/manage/refunds/:id/process` | reference, reason; Manager |

## Hotel workspace

Prefix `H=/manage/hotels/:hotelId`. Seluruh akses diverifikasi melalui HotelUsers atau administrator, bukan dari ID yang dikirim frontend saja.

| Method | Path | Hak / body |
| --- | --- | --- |
| GET/POST | `/manage/hotels` | Daftar hotel pengguna / buat properti sebagai manager |
| GET/PUT | `H` | Profil / update Manager |
| POST | `H/submit` | Draft/Rejected → Pending Review |
| GET/POST/PUT | `H/room-types[/id]` | Tipe; Manager untuk perubahan |
| GET/POST/PUT | `H/rooms[/id]` | Unit, tipe dan nomor; blokir dengan validasi inventory |
| GET | `H/availability?start=…&end=…` | Kalender maks. 62 hari, end eksklusif |
| GET/POST | `H/rates` | roomTypeId, start/end inklusif, price |
| GET/POST/PUT | `H/rate-plans[/id]` | name, roomTypeId, adjustmentPercent, cancellationHours, refundable, active |
| GET | `H/bookings` | q, status, arrival, departure; Manager/FrontDesk |
| POST | `H/customers` | name/email/phone; buat/ambil pelanggan walk-in |
| GET | `H/guests` | Guest list, Manager/FrontDesk |
| GET | `H/payments` | Payments dan refunds; Manager |
| GET/PUT | `H/housekeeping[/id]` | status, assignedTo, notes; role dibatasi |
| GET/POST | `H/staff` | name,email,phone,role,active; Manager |
| POST | `H/media` | Multipart file, max 5 MB, JPEG/PNG/WebP |
| GET | `H/dashboard` | Ringkasan operasional dan feed aktivitas |
| GET | `H/report?start=…&end=…` | Ringkasan keuangan/operasional; Manager |
| GET | `H/report.csv?start=…&end=…` | CSV metrics; Manager |

Manager dapat memperbarui metadata foto tipe/hotel melalui string URL satu per baris, urutan pertama menjadi cover. File upload mengembalikan URL `/media/hotelId/random-name.ext`; hapus referensi galeri tidak menghapus file fisik yang mungkin masih dipakai tipe lain.

## Administrator

| Method | Path | Keterangan |
| --- | --- | --- |
| GET | `/admin/dashboard` | Metrics lintas platform |
| GET | `/admin/hotels`, `/admin/managers`, `/admin/bookings`, `/admin/payments` | Pemantauan lintas hotel |
| PUT | `/admin/hotels/:id/status` | status Active/Rejected/Suspended dan reason |
| GET | `/admin/users?q=…` | Akun, tanpa password hash |
| PUT | `/admin/users/:id/status` | active, reason, revoke sessions |
| GET | `/admin/audit-logs?hotelId=…&action=…` | Audit terbaru, maks. 500 |
| GET/PUT | `/admin/settings` | holdMinutes 5–60 dan reason |

Listing operasional dibatasi untuk menjaga responsivitas (umumnya 300–500 baris). Server-side pagination lanjutan dapat ditambahkan ketika volume data melebihi kebutuhan pengembangan awal.
