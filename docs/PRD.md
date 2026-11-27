# Product Requirements Document (PRD)

# HotelEase --- Hotel Reservation & Management System

**Versi:** 1.0\
**Tanggal:** 9 November 2026\
**Status:** Draft untuk validasi kebutuhan\
**Platform:** Web application\
**Bahasa antarmuka awal:** Bahasa Indonesia

------------------------------------------------------------------------

## 1. Ringkasan Produk

HotelEase adalah platform reservasi hotel dan pengelolaan operasional
penginapan berbasis web. Sistem melayani dua kebutuhan utama:

1.  **Reservasi pelanggan:** mencari hotel, memeriksa ketersediaan
    kamar, melakukan pemesanan, membayar, dan memperoleh kode booking.
2.  **Operasional pengelola:** mengelola properti, kamar, tarif,
    inventaris kamar, reservasi, tamu, pembayaran, housekeeping,
    check-in/check-out, dan laporan.

Administrator platform mengelola akun, hotel yang terdaftar, serta
aktivitas dan performa keseluruhan platform.

### 1.1 Tujuan Produk

-   Memungkinkan pelanggan menemukan dan memesan kamar hotel secara
    mandiri.
-   Menampilkan ketersediaan dan harga kamar berdasarkan periode
    menginap yang dipilih.
-   Mengurangi risiko pemesanan ganda (*double booking*).
-   Menyatukan proses reservasi dan operasional hotel dalam satu sistem.
-   Memberikan informasi transaksi dan status reservasi yang dapat
    ditelusuri.
-   Menyediakan data operasional dan pendapatan untuk membantu pengelola
    mengambil keputusan.

### 1.2 Sasaran Keberhasilan

-   Pelanggan dapat menyelesaikan pencarian hingga memperoleh kode
    booking tanpa bantuan staf.
-   Sistem tidak mengonfirmasi reservasi melebihi inventaris kamar yang
    tersedia.
-   Pengelola dapat memperbarui status reservasi, kamar, dan
    housekeeping.
-   Setiap pembayaran, pembatalan, dan perubahan status memiliki catatan
    transaksi.
-   Laporan dapat difilter berdasarkan hotel dan rentang tanggal.

------------------------------------------------------------------------

## 2. Ruang Lingkup Produk

### 2.1 Termasuk dalam Ruang Lingkup

-   Registrasi, login, dan pengelolaan profil.
-   Pencarian hotel dan kamar.
-   Halaman detail hotel dan tipe kamar.
-   Pemeriksaan ketersediaan berdasarkan tanggal dan jumlah tamu.
-   Pemesanan kamar dan pengisian data tamu.
-   Pembayaran online melalui payment gateway.
-   Kode booking dan detail reservasi.
-   Pengelolaan hotel, kamar, tipe kamar, tarif, dan inventaris.
-   Pengelolaan reservasi, pelanggan, pembayaran, check-in, dan
    check-out.
-   Housekeeping dan status kesiapan kamar.
-   Pembatalan dan pencatatan pengembalian dana.
-   Dashboard dan laporan operasional.
-   Panel administrator untuk pengelolaan platform.

### 2.2 Tidak Termasuk dalam MVP

Fitur berikut dapat dipertimbangkan untuk pengembangan lanjutan:

-   Program loyalitas, poin, dan membership.
-   Kupon promosi kompleks dan sistem referral.
-   Dynamic pricing berbasis AI.
-   Integrasi dengan banyak Online Travel Agent (OTA) atau channel
    manager eksternal.
-   Aplikasi mobile native.
-   Integrasi kunci kamar pintar.
-   Pengelolaan restoran, spa, transportasi, dan layanan tambahan hotel
    secara menyeluruh.
-   Multi-mata uang dan multi-bahasa.
-   Sistem akuntansi hotel lengkap.

------------------------------------------------------------------------

## 3. Pengguna dan Hak Akses

HotelEase memiliki empat peran utama.

  -----------------------------------------------------------------------
  Peran                   Deskripsi               Akses utama
  ----------------------- ----------------------- -----------------------
  Guest                   Pengunjung yang belum   Melihat dan mencari
                          login                   hotel serta kamar

  Customer                Pelanggan terdaftar     Mengelola profil,
                                                  melakukan reservasi,
                                                  membayar, melihat dan
                                                  membatalkan reservasi
                                                  sesuai kebijakan

  Hotel Staff / Manager   Pengelola hotel         Mengelola data hotel,
                                                  kamar, tarif,
                                                  reservasi, tamu,
                                                  pembayaran,
                                                  housekeeping, dan
                                                  laporan hotel yang
                                                  menjadi kewenangannya

  Platform Administrator  Administrator HotelEase Mengelola akun, hotel
                                                  terdaftar, status
                                                  hotel, dan pemantauan
                                                  platform
  -----------------------------------------------------------------------

### 3.1 Prinsip Hak Akses

-   Pelanggan hanya dapat melihat dan mengelola reservasi miliknya
    sendiri.
-   Staf hotel hanya dapat mengakses hotel yang ditugaskan kepadanya.
-   Hak akses staf dapat dibedakan berdasarkan tugas, misalnya Front
    Desk, Housekeeping, dan Manager.
-   Administrator platform memiliki akses lintas hotel sesuai kebutuhan
    administrasi.
-   Setiap perubahan penting harus mencatat pengguna, waktu, dan data
    yang berubah.

### 3.2 Hak Akses Staf yang Disarankan

  Modul                            Manager       Front Desk            Housekeeping
  ------------------------------ --------- ---------------- -----------------------
  Dashboard hotel                       Ya         Terbatas                Terbatas
  Data hotel dan fasilitas              Ya            Lihat                   Tidak
  Tipe kamar, kamar, dan tarif          Ya            Lihat                   Lihat
  Reservasi                             Ya               Ya   Lihat kebutuhan kamar
  Check-in/check-out                    Ya               Ya                   Tidak
  Pembayaran dan refund                 Ya      Sesuai izin                   Tidak
  Status housekeeping                   Ya            Lihat                      Ya
  Laporan pendapatan                    Ya   Tidak/terbatas                   Tidak
  Manajemen akun staf                   Ya            Tidak                   Tidak

------------------------------------------------------------------------

## 4. Alur Utama Pengguna

### 4.1 Alur Reservasi Pelanggan

1.  Pelanggan membuka halaman pencarian hotel.
2.  Pelanggan memasukkan kota/lokasi, tanggal check-in, tanggal
    check-out, dan jumlah tamu.
3.  Sistem menampilkan hotel yang memiliki kamar tersedia pada periode
    tersebut.
4.  Pelanggan memilih hotel dan melihat detail fasilitas, kebijakan,
    tipe kamar, foto, dan harga.
5.  Pelanggan memilih tipe kamar serta jumlah kamar yang dipesan.
6.  Sistem memvalidasi ulang ketersediaan dan menghitung total harga.
7.  Pelanggan login atau mendaftar jika belum memiliki akun.
8.  Pelanggan mengisi data tamu dan informasi kontak.
9.  Sistem membuat reservasi berstatus menunggu pembayaran dan menahan
    inventaris kamar untuk jangka waktu tertentu.
10. Pelanggan menyelesaikan pembayaran melalui payment gateway.
11. Sistem menerima konfirmasi pembayaran dari payment gateway.
12. Reservasi berubah menjadi terkonfirmasi dan kode booking
    diterbitkan.
13. Pelanggan dapat melihat detail reservasi pada halaman akun.

### 4.2 Alur Check-in dan Check-out

1.  Front Desk mencari reservasi menggunakan kode booking, nama tamu,
    atau tanggal kedatangan.
2.  Front Desk memeriksa status pembayaran dan status reservasi.
3.  Petugas memverifikasi identitas tamu serta data pemesanan.
4.  Petugas menetapkan kamar fisik yang tersedia dan siap ditempati.
5.  Sistem mencatat waktu check-in dan mengubah status reservasi menjadi
    Checked-in.
6.  Saat tamu keluar, petugas memeriksa penyelesaian tagihan dan status
    kamar.
7.  Petugas memproses check-out.
8.  Sistem mengubah status reservasi menjadi Checked-out dan mengirim
    kamar ke antrean housekeeping.

### 4.3 Alur Housekeeping

1.  Sistem menampilkan daftar kamar berdasarkan status kebersihan dan
    kesiapan.
2.  Housekeeping memilih kamar yang akan dikerjakan.
3.  Status kamar diubah menjadi Cleaning.
4.  Setelah pekerjaan selesai, petugas memperbarui status menjadi Clean.
5.  Petugas atau Front Desk memverifikasi kesiapan kamar.
6.  Status kamar menjadi Inspected/Ready sesuai alur operasional hotel.

------------------------------------------------------------------------

## 5. Persyaratan Fungsional

Prioritas fitur: - **P0:** wajib tersedia pada MVP. - **P1:** penting,
tetapi dapat menyusul setelah alur inti berjalan. - **P2:** pengembangan
lanjutan.

### 5.1 Autentikasi dan Akun

  -----------------------------------------------------------------------
  ID                Fitur             Persyaratan       Prioritas
                                      fungsional        
  ----------------- ----------------- ----------------- -----------------
  AUTH-01           Registrasi        Pengunjung dapat  P0
                    pelanggan         membuat akun      
                                      menggunakan nama, 
                                      email, nomor      
                                      telepon, dan kata 
                                      sandi.            

  AUTH-02           Login             Pengguna dapat    P0
                                      login menggunakan 
                                      email dan kata    
                                      sandi.            

  AUTH-03           Logout            Pengguna dapat    P0
                                      mengakhiri sesi   
                                      login.            

  AUTH-04           Lupa kata sandi   Pengguna dapat    P0
                                      meminta           
                                      tautan/token      
                                      untuk mengatur    
                                      ulang kata sandi. 

  AUTH-05           Profil pelanggan  Pelanggan dapat   P0
                                      melihat dan       
                                      memperbarui nama, 
                                      nomor telepon,    
                                      dan informasi     
                                      profil.           

  AUTH-06           Manajemen staf    Manager/admin     P0
                                      dapat mengundang, 
                                      mengaktifkan,     
                                      menonaktifkan,    
                                      dan menetapkan    
                                      peran staf.       

  AUTH-07           Otorisasi         Sistem membatasi  P0
                                      akses berdasarkan 
                                      peran dan hotel   
                                      yang ditugaskan.  

  AUTH-08           Verifikasi        Sistem dapat      P1
                    email/telepon     memverifikasi     
                                      alamat email atau 
                                      nomor telepon     
                                      pengguna.         
  -----------------------------------------------------------------------

**Aturan:** - Email harus unik untuk setiap akun. - Kata sandi disimpan
dalam bentuk hash yang aman, bukan teks biasa. - Akun nonaktif tidak
dapat melakukan login. - Perubahan peran dan status akun dicatat dalam
audit log.

### 5.2 Pencarian dan Penemuan Hotel

  -----------------------------------------------------------------------
  ID                Fitur             Persyaratan       Prioritas
                                      fungsional        
  ----------------- ----------------- ----------------- -----------------
  SRCH-01           Pencarian lokasi  Pengguna dapat    P0
                                      mencari           
                                      berdasarkan kota, 
                                      nama hotel, area, 
                                      atau kata kunci   
                                      lokasi.           

  SRCH-02           Tanggal menginap  Pengguna dapat    P0
                                      menentukan        
                                      tanggal check-in  
                                      dan check-out.    

  SRCH-03           Jumlah tamu       Pengguna dapat    P0
                                      menentukan jumlah 
                                      dewasa dan anak.  

  SRCH-04           Filter tipe kamar Pengguna dapat    P1
                                      memfilter hasil   
                                      berdasarkan tipe  
                                      kamar atau        
                                      kapasitas.        

  SRCH-05           Filter fasilitas  Pengguna dapat    P1
                                      memfilter hotel   
                                      berdasarkan       
                                      fasilitas,        
                                      misalnya Wi-Fi,   
                                      kolam renang,     
                                      parkir, atau      
                                      sarapan.          

  SRCH-06           Pengurutan        Pengguna dapat    P1
                                      mengurutkan       
                                      berdasarkan       
                                      harga,            
                                      popularitas, atau 
                                      rating jika       
                                      rating tersedia.  

  SRCH-07           Hasil pencarian   Sistem hanya      P0
                                      menampilkan hotel 
                                      aktif yang        
                                      memiliki kamar    
                                      tersedia pada     
                                      periode           
                                      pencarian.        

  SRCH-08           Tampilan peta     Pengguna dapat    P2
                                      melihat lokasi    
                                      hotel pada peta.  
  -----------------------------------------------------------------------

**Aturan pencarian:** - Tanggal check-out harus setelah tanggal
check-in. - Sistem menghitung jumlah malam secara otomatis. - Hasil
pencarian harus memperhitungkan kapasitas kamar dan inventaris yang
tersedia. - Hotel yang dinonaktifkan atau belum disetujui administrator
tidak ditampilkan kepada publik. - Jika tidak ada hasil, sistem
menampilkan kondisi kosong dan opsi mengubah kriteria pencarian.

### 5.3 Detail Hotel

  ---------------------------------------------------------------------------
  ID                Fitur             Persyaratan           Prioritas
                                      fungsional            
  ----------------- ----------------- --------------------- -----------------
  HOTEL-01          Informasi hotel   Menampilkan nama,     P0
                                      deskripsi, alamat,    
                                      kontak, dan lokasi    
                                      hotel.                

  HOTEL-02          Galeri foto       Menampilkan foto      P0
                                      hotel, area umum,     
                                      fasilitas, dan kamar. 

  HOTEL-03          Fasilitas         Menampilkan fasilitas P0
                                      yang tersedia di      
                                      hotel.                

  HOTEL-04          Kebijakan         Menampilkan jam       P0
                                      check-in/check-out,   
                                      kebijakan anak, hewan 
                                      peliharaan, merokok,  
                                      dan pembatalan.       

  HOTEL-05          Tipe kamar        Menampilkan tipe      P0
                                      kamar, kapasitas,     
                                      luas, fasilitas       
                                      kamar, foto, dan      
                                      deskripsi.            

  HOTEL-06          Harga kamar       Menampilkan harga per P0
                                      malam dan komponen    
                                      biaya lain secara     
                                      transparan.           

  HOTEL-07          Ketersediaan      Menampilkan tipe      P0
                                      kamar yang tersedia   
                                      berdasarkan tanggal   
                                      dan jumlah tamu.      

  HOTEL-08          Rating dan ulasan Pelanggan dapat       P2
                                      memberikan rating dan 
                                      ulasan setelah        
                                      menginap.             
  ---------------------------------------------------------------------------

### 5.4 Manajemen Hotel oleh Pengelola

  --------------------------------------------------------------------------
  ID                Fitur             Persyaratan          Prioritas
                                      fungsional           
  ----------------- ----------------- -------------------- -----------------
  MHT-01            Profil hotel      Manager dapat        P0
                                      membuat dan          
                                      memperbarui          
                                      informasi hotel.     

  MHT-02            Foto hotel        Manager dapat        P0
                                      mengunggah,          
                                      menghapus, dan       
                                      mengatur urutan      
                                      foto.                

  MHT-03            Fasilitas hotel   Manager dapat        P0
                                      menambahkan,         
                                      mengubah, dan        
                                      menghapus fasilitas. 

  MHT-04            Kebijakan hotel   Manager dapat        P0
                                      mengatur jam         
                                      check-in/check-out   
                                      dan kebijakan        
                                      penginapan.          

  MHT-05            Status publikasi  Manager dapat        P0
                                      mengajukan hotel     
                                      untuk ditinjau dan   
                                      melihat status       
                                      persetujuan.         

  MHT-06            Kontak hotel      Manager dapat        P0
                                      memperbarui nomor    
                                      telepon, email, dan  
                                      alamat hotel.        
  --------------------------------------------------------------------------

**Status hotel yang disarankan:** Draft, Pending Review, Active,
Rejected, Suspended.

Hotel hanya dapat menerima reservasi jika statusnya Active.

### 5.5 Tipe Kamar, Unit Kamar, dan Inventaris

HotelEase membedakan **tipe kamar** dengan **unit kamar fisik**.
Contohnya, tipe kamar Deluxe memiliki 20 unit kamar dengan nomor
berbeda.

  -----------------------------------------------------------------------
  ID                Fitur             Persyaratan       Prioritas
                                      fungsional        
  ----------------- ----------------- ----------------- -----------------
  ROOM-01           Tipe kamar        Manager dapat     P0
                                      membuat tipe      
                                      kamar beserta     
                                      nama, deskripsi,  
                                      kapasitas, luas,  
                                      dan fasilitas.    

  ROOM-02           Unit kamar        Manager dapat     P0
                                      menambahkan unit  
                                      kamar dengan      
                                      nomor/identitas   
                                      unik dalam satu   
                                      hotel.            

  ROOM-03           Penetapan tipe    Setiap unit kamar P0
                                      harus terhubung   
                                      ke satu tipe      
                                      kamar.            

  ROOM-04           Status kamar      Sistem menyimpan  P0
                                      status kamar:     
                                      Ready, Occupied,  
                                      Cleaning,         
                                      Maintenance, dan  
                                      Out of Order.     

  ROOM-05           Kapasitas         Sistem            P0
                                      memvalidasi       
                                      jumlah tamu       
                                      terhadap          
                                      kapasitas kamar.  

  ROOM-06           Blokir kamar      Manager dapat     P0
                                      memblokir kamar   
                                      untuk perbaikan   
                                      atau penggunaan   
                                      internal.         

  ROOM-07           Inventaris        Sistem menghitung P0
                    tersedia          unit yang dapat   
                                      dijual untuk      
                                      setiap tipe kamar 
                                      dan tanggal.      

  ROOM-08           Penugasan kamar   Front Desk dapat  P0
                                      menetapkan unit   
                                      kamar fisik ke    
                                      reservasi.        

  ROOM-09           Riwayat kamar     Sistem menyimpan  P1
                                      riwayat perubahan 
                                      status dan        
                                      penugasan kamar.  
  -----------------------------------------------------------------------

**Aturan inventaris:** - Unit kamar yang berstatus Maintenance atau Out
of Order tidak dapat dijual. - Unit kamar yang telah dialokasikan ke
reservasi aktif tidak dapat dialokasikan kembali pada tanggal yang
bertumpang tindih. - Status Occupied tidak boleh digunakan sebagai
satu-satunya dasar penghitungan ketersediaan masa depan; sistem harus
memperhitungkan rentang tanggal reservasi. - Perubahan inventaris tidak
boleh menyebabkan reservasi terkonfirmasi melebihi kapasitas.

### 5.6 Tarif dan Perhitungan Harga

  -----------------------------------------------------------------------
  ID                Fitur             Persyaratan       Prioritas
                                      fungsional        
  ----------------- ----------------- ----------------- -----------------
  RATE-01           Harga dasar       Manager dapat     P0
                                      menetapkan harga  
                                      dasar per tipe    
                                      kamar.            

  RATE-02           Harga berdasarkan Manager dapat     P1
                    tanggal           mengatur harga    
                                      berbeda untuk     
                                      tanggal atau      
                                      periode tertentu. 

  RATE-03           Harga akhir pekan Manager dapat     P1
                                      menetapkan tarif  
                                      khusus hari       
                                      tertentu.         

  RATE-04           Biaya tambahan    Sistem mendukung  P1
                                      biaya tambahan    
                                      yang ditetapkan   
                                      hotel, jika       
                                      berlaku.          

  RATE-05           Ringkasan harga   Sistem            P0
                                      menampilkan       
                                      rincian harga per 
                                      malam, jumlah     
                                      malam, biaya,     
                                      pajak, diskon,    
                                      dan total.        

  RATE-06           Riwayat tarif     Sistem menyimpan  P1
                                      riwayat perubahan 
                                      tarif.            
  -----------------------------------------------------------------------

**Aturan perhitungan:** - Total harga kamar = penjumlahan tarif setiap
malam untuk seluruh kamar yang dipesan. - Biaya tambahan, pajak, dan
diskon harus ditampilkan secara terpisah. - Harga yang disepakati ketika
reservasi dikonfirmasi disimpan sebagai *price snapshot* agar tidak
berubah ketika pengelola memperbarui tarif. - Aturan pajak dan biaya
layanan harus dapat dikonfigurasi sesuai kebijakan hotel dan ketentuan
yang berlaku.

### 5.7 Reservasi dan Booking

  -----------------------------------------------------------------------
  ID                Fitur             Persyaratan       Prioritas
                                      fungsional        
  ----------------- ----------------- ----------------- -----------------
  BOOK-01           Buat reservasi    Pelanggan dapat   P0
                                      memesan satu atau 
                                      lebih kamar       
                                      berdasarkan       
                                      ketersediaan.     

  BOOK-02           Data pemesan      Sistem menyimpan  P0
                                      identitas dan     
                                      kontak pemesan.   

  BOOK-03           Data tamu         Pelanggan dapat   P0
                                      mengisi nama tamu 
                                      untuk setiap      
                                      kamar sesuai      
                                      kebutuhan.        

  BOOK-04           Ringkasan booking Sistem            P0
                                      menampilkan       
                                      hotel, tipe       
                                      kamar, tanggal,   
                                      jumlah malam,     
                                      tamu, dan rincian 
                                      harga sebelum     
                                      konfirmasi.       

  BOOK-05           Kode booking      Sistem            P0
                                      menghasilkan kode 
                                      booking unik      
                                      untuk reservasi   
                                      terkonfirmasi.    

  BOOK-06           Detail reservasi  Pelanggan dapat   P0
                                      melihat detail    
                                      dan status        
                                      reservasi.        

  BOOK-07           Riwayat reservasi Pelanggan dapat   P0
                                      melihat daftar    
                                      reservasi         
                                      sebelumnya dan    
                                      yang akan datang. 

  BOOK-08           Pencarian         Staf dapat        P0
                    reservasi staf    mencari reservasi 
                                      berdasarkan kode  
                                      booking, nama     
                                      tamu, atau        
                                      tanggal.          

  BOOK-09           Reservasi manual  Front Desk dapat  P1
                                      membuat reservasi 
                                      langsung dari     
                                      dashboard hotel.  

  BOOK-10           Ubah reservasi    Pelanggan/staf    P1
                                      dapat mengajukan  
                                      atau memproses    
                                      perubahan tanggal 
                                      atau jumlah kamar 
                                      sesuai kebijakan. 
  -----------------------------------------------------------------------

**Status reservasi:** - Pending Payment - Confirmed - Checked-in -
Checked-out - Cancellation Requested - Cancelled - Expired - No-show

**Aturan booking:** - Kode booking harus unik dan tidak mudah ditebak. -
Reservasi Pending Payment menahan inventaris selama batas waktu
pembayaran yang ditentukan. - Jika pembayaran tidak diterima sampai
batas waktu, reservasi menjadi Expired dan inventaris dilepas. -
Reservasi hanya menjadi Confirmed setelah sistem menerima status
pembayaran sukses yang valid dari payment gateway atau pembayaran manual
diverifikasi oleh petugas berwenang. - Sistem harus melakukan validasi
ketersediaan kembali saat pembuatan reservasi dan saat konfirmasi
pembayaran. - Permintaan reservasi yang bertabrakan tidak boleh
sama-sama memperoleh inventaris kamar yang sama. - Satu reservasi dapat
berisi lebih dari satu kamar, termasuk data tamu per kamar.

### 5.8 Pembayaran

  ----------------------------------------------------------------------------
  ID                Fitur             Persyaratan fungsional Prioritas
  ----------------- ----------------- ---------------------- -----------------
  PAY-01            Payment gateway   Sistem mengarahkan     P0
                                      pelanggan ke metode    
                                      pembayaran online yang 
                                      disediakan penyedia    
                                      pembayaran.            

  PAY-02            Status pembayaran Sistem menyimpan       P0
                                      status Pending, Paid,  
                                      Failed, Expired, dan   
                                      Refunded/Partially     
                                      Refunded.              

  PAY-03            Konfirmasi        Sistem memproses       P0
                    pembayaran        notifikasi             
                                      server-to-server dari  
                                      payment gateway.       

  PAY-04            Riwayat transaksi Pelanggan dan staf     P0
                                      berwenang dapat        
                                      melihat riwayat        
                                      pembayaran.            

  PAY-05            Bukti pembayaran  Sistem menyediakan     P1
                                      detail atau bukti      
                                      transaksi yang dapat   
                                      diunduh/ditampilkan.   

  PAY-06            Pembayaran manual Staf dapat mencatat    P1
                                      pembayaran             
                                      tunai/transfer sesuai  
                                      kewenangan hotel.      

  PAY-07            Rekonsiliasi      Manager dapat          P1
                                      membandingkan          
                                      pembayaran tercatat    
                                      dengan transaksi dari  
                                      penyedia pembayaran.   
  ----------------------------------------------------------------------------

**Aturan keamanan pembayaran:** - Data kartu atau kredensial pembayaran
sensitif tidak disimpan oleh HotelEase. - Status pembayaran tidak boleh
ditentukan hanya berdasarkan halaman redirect pelanggan. - Webhook harus
diverifikasi keasliannya dan diproses secara idempoten agar notifikasi
berulang tidak membuat transaksi ganda. - Setiap transaksi memiliki
referensi unik dari sistem dan/atau payment gateway.

### 5.9 Pembatalan dan Refund

  -----------------------------------------------------------------------
  ID                Fitur             Persyaratan       Prioritas
                                      fungsional        
  ----------------- ----------------- ----------------- -----------------
  CANC-01           Kebijakan         Setiap            P0
                    pembatalan        tarif/reservasi   
                                      dapat memiliki    
                                      aturan pembatalan 
                                      yang jelas.       

  CANC-02           Ajukan pembatalan Pelanggan dapat   P0
                                      mengajukan        
                                      pembatalan jika   
                                      masih memenuhi    
                                      kebijakan.        

  CANC-03           Proses pembatalan Staf berwenang    P0
                                      dapat menyetujui  
                                      atau menolak      
                                      permintaan sesuai 
                                      kebijakan.        

  CANC-04           Hitung refund     Sistem menghitung P1
                                      estimasi          
                                      pengembalian      
                                      berdasarkan       
                                      aturan            
                                      pembatalan.       

  CANC-05           Catat refund      Sistem mencatat   P1
                                      jumlah, waktu,    
                                      metode,           
                                      referensi, dan    
                                      status refund.    

  CANC-06           Notifikasi        Pelanggan         P1
                                      menerima          
                                      informasi hasil   
                                      pembatalan dan    
                                      refund.           
  -----------------------------------------------------------------------

**Aturan:** - Kebijakan pembatalan harus ditampilkan sebelum pelanggan
membayar. - Reservasi yang sudah Checked-in tidak dapat dibatalkan
melalui alur pembatalan normal. - Pembatalan yang disetujui melepaskan
inventaris untuk tanggal yang bersangkutan. - Status Cancelled tidak
otomatis berarti refund telah berhasil; status refund dicatat secara
terpisah.

### 5.10 Check-in dan Check-out

  -----------------------------------------------------------------------
  ID                Fitur             Persyaratan       Prioritas
                                      fungsional        
  ----------------- ----------------- ----------------- -----------------
  CI-01             Daftar kedatangan Front Desk dapat  P0
                                      melihat reservasi 
                                      yang dijadwalkan  
                                      check-in hari     
                                      ini.              

  CI-02             Verifikasi tamu   Front Desk dapat  P0
                                      memeriksa         
                                      identitas tamu    
                                      dan detail        
                                      reservasi.        

  CI-03             Penetapan kamar   Front Desk dapat  P0
                                      menetapkan unit   
                                      kamar yang sesuai 
                                      dan siap.         

  CI-04             Check-in          Front Desk dapat  P0
                                      memproses         
                                      check-in untuk    
                                      reservasi yang    
                                      memenuhi syarat.  

  CO-01             Daftar            Front Desk dapat  P0
                    keberangkatan     melihat tamu yang 
                                      dijadwalkan       
                                      check-out.        

  CO-02             Check-out         Front Desk dapat  P0
                                      menyelesaikan     
                                      check-out dan     
                                      mencatat waktu    
                                      aktual.           

  CO-03             Tagihan akhir     Sistem            P1
                                      menampilkan       
                                      tagihan yang      
                                      belum lunas       
                                      sebelum check-out 
                                      diselesaikan.     

  CO-04             Status kamar      Sistem mengubah   P0
                    pasca-check-out   status kamar      
                                      menjadi Cleaning  
                                      atau status       
                                      housekeeping yang 
                                      ditentukan.       
  -----------------------------------------------------------------------

**Aturan operasional:** - Check-in hanya dapat dilakukan pada reservasi
Confirmed, kecuali Manager memiliki kewenangan khusus untuk melakukan
override dengan alasan tercatat. - Kamar yang ditetapkan harus sesuai
tipe kamar atau aturan upgrade/downgrade yang disetujui. - Check-out
mengakhiri penggunaan kamar dan memicu proses housekeeping. - Sistem
menyimpan waktu aktual check-in/check-out dan petugas yang memproses.

### 5.11 Housekeeping

  -----------------------------------------------------------------------
  ID                Fitur             Persyaratan       Prioritas
                                      fungsional        
  ----------------- ----------------- ----------------- -----------------
  HK-01             Daftar tugas      Housekeeping      P0
                                      dapat melihat     
                                      daftar kamar yang 
                                      perlu dibersihkan 
                                      atau diperiksa.   

  HK-02             Status pekerjaan  Petugas dapat     P0
                                      mengubah status   
                                      menjadi To Clean, 
                                      Cleaning, Clean,  
                                      dan Inspected.    

  HK-03             Penugasan petugas Manager dapat     P1
                                      menetapkan tugas  
                                      kepada petugas    
                                      housekeeping.     

  HK-04             Catatan kondisi   Petugas dapat     P1
                                      menambahkan       
                                      catatan kerusakan 
                                      atau barang       
                                      tertinggal.       

  HK-05             Riwayat           Sistem menyimpan  P1
                    housekeeping      waktu, petugas,   
                                      dan perubahan     
                                      status.           

  HK-06             Kesiapan kamar    Front Desk dapat  P0
                                      melihat kamar     
                                      yang siap         
                                      ditempati.        
  -----------------------------------------------------------------------

**Aturan:** - Kamar yang sedang Cleaning atau belum lolos inspeksi tidak
dapat dipilih untuk check-in. - Kamar yang selesai dibersihkan tidak
otomatis menjadi Ready jika hotel mewajibkan inspeksi. - Status
housekeeping dan status okupansi harus dikelola sebagai informasi
berbeda agar kondisi kamar tidak ambigu.

### 5.12 Dashboard dan Laporan Hotel

  -----------------------------------------------------------------------
  ID                Fitur             Persyaratan       Prioritas
                                      fungsional        
  ----------------- ----------------- ----------------- -----------------
  REP-01            Ringkasan         Menampilkan       P0
                    dashboard         reservasi hari    
                                      ini, kedatangan,  
                                      keberangkatan,    
                                      kamar terisi, dan 
                                      kamar tersedia.   

  REP-02            Pendapatan        Menampilkan       P0
                                      pendapatan        
                                      berdasarkan       
                                      periode yang      
                                      dipilih.          

  REP-03            Status reservasi  Menampilkan       P0
                                      jumlah reservasi  
                                      berdasarkan       
                                      status.           

  REP-04            Okupansi          Menampilkan       P1
                                      tingkat okupansi  
                                      berdasarkan       
                                      periode.          

  REP-05            Performa tipe     Menampilkan       P1
                    kamar             jumlah malam      
                                      terjual dan       
                                      pendapatan per    
                                      tipe kamar.       

  REP-06            Laporan           Menampilkan       P1
                    pembayaran        transaksi         
                                      berdasarkan       
                                      metode dan status 
                                      pembayaran.       

  REP-07            Filter laporan    Pengguna dapat    P0
                                      memfilter laporan 
                                      berdasarkan       
                                      tanggal dan tipe  
                                      laporan.          

  REP-08            Ekspor laporan    Manager dapat     P1
                                      mengunduh laporan 
                                      dalam CSV atau    
                                      PDF.              
  -----------------------------------------------------------------------

**Definisi metrik:** - **Room nights sold:** jumlah unit kamar yang
terjual dikalikan jumlah malam. - **Occupancy rate:** room nights terisi
dibagi room nights yang tersedia untuk dijual pada periode yang sama. -
**Gross booking value:** nilai total reservasi sebelum pengurangan
refund atau biaya lain, sesuai definisi laporan. - **Net collected
revenue:** pembayaran yang benar-benar diterima dikurangi refund yang
telah diproses. Pajak dan biaya layanan harus ditampilkan secara
terpisah jika relevan.

Definisi metrik harus konsisten di seluruh dashboard dan laporan.
Reservasi Cancelled, Expired, atau No-show tidak boleh dihitung sebagai
kamar terisi aktual.

### 5.13 Panel Administrator Platform

  -----------------------------------------------------------------------
  ID                Fitur             Persyaratan       Prioritas
                                      fungsional        
  ----------------- ----------------- ----------------- -----------------
  ADM-01            Dashboard         Menampilkan       P0
                    platform          jumlah hotel,     
                                      pelanggan,        
                                      reservasi, dan    
                                      ringkasan         
                                      transaksi seluruh 
                                      platform.         

  ADM-02            Manajemen hotel   Administrator     P0
                                      dapat melihat,    
                                      meninjau,         
                                      mengaktifkan,     
                                      menolak, atau     
                                      menangguhkan      
                                      hotel.            

  ADM-03            Manajemen akun    Administrator     P0
                                      dapat mencari,    
                                      melihat,          
                                      mengaktifkan, dan 
                                      menonaktifkan     
                                      akun.             

  ADM-04            Manajemen         Administrator     P0
                    pengelola         dapat melihat     
                                      pengelola dan     
                                      hubungan akun     
                                      dengan hotel.     

  ADM-05            Monitoring        Administrator     P1
                    reservasi         dapat menelusuri  
                                      reservasi lintas  
                                      hotel untuk       
                                      kebutuhan         
                                      dukungan dan      
                                      pengawasan.       

  ADM-06            Monitoring        Administrator     P1
                    transaksi         dapat melihat     
                                      status transaksi  
                                      dan refund lintas 
                                      hotel.            

  ADM-07            Audit log         Administrator     P0
                                      dapat menelusuri  
                                      aktivitas penting 
                                      pengguna dan      
                                      sistem.           

  ADM-08            Konfigurasi       Administrator     P1
                    platform          dapat mengelola   
                                      konfigurasi umum  
                                      platform.         
  -----------------------------------------------------------------------

Administrator tidak boleh mengubah data transaksi atau reservasi secara
diam-diam. Setiap tindakan korektif harus memiliki alasan dan tercatat.

### 5.14 Notifikasi

  -------------------------------------------------------------------------
  ID                Fitur               Persyaratan       Prioritas
                                        fungsional        
  ----------------- ------------------- ----------------- -----------------
  NOTIF-01          Booking dibuat      Sistem mengirim   P0
                                        pemberitahuan     
                                        bahwa reservasi   
                                        menunggu          
                                        pembayaran.       

  NOTIF-02          Pembayaran berhasil Sistem mengirim   P0
                                        konfirmasi        
                                        pembayaran dan    
                                        kode booking.     

  NOTIF-03          Pembayaran          Sistem memberi    P1
                    gagal/expired       tahu pelanggan    
                                        bahwa pembayaran  
                                        gagal atau        
                                        kedaluwarsa.      

  NOTIF-04          Pengingat check-in  Sistem dapat      P1
                                        mengirim          
                                        pengingat sebelum 
                                        tanggal           
                                        kedatangan.       

  NOTIF-05          Pembatalan/refund   Sistem mengirim   P1
                                        pembaruan status  
                                        pembatalan dan    
                                        refund.           

  NOTIF-06          Notifikasi staf     Sistem            P1
                                        menampilkan       
                                        pemberitahuan     
                                        reservasi baru    
                                        dan perubahan     
                                        penting pada      
                                        dashboard hotel.  
  -------------------------------------------------------------------------

Kanal awal yang disarankan adalah email. Notifikasi WhatsApp/SMS dapat
ditambahkan melalui penyedia pihak ketiga.

------------------------------------------------------------------------

## 6. Aturan Bisnis Inti

### 6.1 Perhitungan Ketersediaan

Ketersediaan dihitung per tipe kamar dan rentang tanggal menginap. Untuk
setiap malam dalam rentang check-in sampai sebelum check-out:

**Kamar tersedia = unit kamar yang dapat dijual − unit yang telah
dialokasikan atau ditahan oleh reservasi yang masih berlaku.**

-   Tanggal check-in termasuk dalam periode menginap.
-   Tanggal check-out tidak dihitung sebagai malam menginap.
-   Reservasi Pending Payment hanya mengurangi inventaris selama masa
    penahanan yang masih aktif.
-   Reservasi Confirmed dan Checked-in mengurangi inventaris pada malam
    yang dipesan.
-   Reservasi Cancelled dan Expired tidak lagi mengurangi inventaris.
-   Kamar Maintenance/Out of Order tidak masuk inventaris yang dapat
    dijual.

### 6.2 Pencegahan Double Booking

-   Validasi inventaris dilakukan di sisi backend, bukan hanya frontend.
-   Proses penahanan inventaris dan pembuatan reservasi harus bersifat
    atomik.
-   Permintaan bersamaan untuk unit terakhir harus menghasilkan paling
    banyak satu reservasi yang berhasil menahan inventaris.
-   Sistem perlu menerapkan transaksi database, penguncian yang sesuai,
    atau mekanisme konkurensi lain.
-   Ketersediaan diperiksa ulang sebelum reservasi dikonfirmasi.

### 6.3 Masa Penahanan Pembayaran

-   Batas waktu pembayaran ditentukan oleh konfigurasi platform atau
    hotel.
-   Nilai awal yang disarankan untuk MVP: 15 menit, dapat diubah melalui
    konfigurasi.
-   Ketika batas waktu habis tanpa pembayaran valid, reservasi menjadi
    Expired.
-   Proses kedaluwarsa harus berjalan otomatis dan aman terhadap
    pemrosesan berulang.
-   Jika notifikasi pembayaran sukses datang setelah reservasi
    kedaluwarsa, sistem harus menjalankan aturan penanganan pembayaran
    terlambat dan tidak boleh mengalokasikan kamar tanpa validasi
    inventaris ulang.

### 6.4 Kebijakan Harga

-   Harga yang ditampilkan saat pencarian dapat berubah sebelum
    reservasi dibuat.
-   Setelah reservasi dibuat, sistem menyimpan rincian harga sebagai
    snapshot.
-   Perubahan harga berikutnya tidak mengubah nilai reservasi yang sudah
    dikonfirmasi.
-   Pajak, biaya layanan, dan biaya tambahan harus memiliki dasar
    perhitungan yang jelas.

### 6.5 Kebijakan Pembatalan

-   Kebijakan pembatalan harus terhubung dengan tarif atau reservasi.
-   Sistem menyimpan waktu pengajuan, alasan, keputusan, dan nilai
    refund.
-   Pengembalian dana dicatat sebagai proses terpisah dari pembatalan.
-   Jika refund dilakukan di luar payment gateway, staf harus mencatat
    bukti atau referensi transaksi.

------------------------------------------------------------------------

## 7. Struktur Halaman dan Navigasi

### 7.1 Area Publik dan Pelanggan

-   `/` --- Beranda dan pencarian hotel
-   `/hotels` --- Hasil pencarian
-   `/hotels/:hotelSlug` --- Detail hotel
-   `/checkout/:roomSelectionId` --- Ringkasan dan proses pemesanan
-   `/payment/:bookingId` --- Status/instruksi pembayaran
-   `/booking/:bookingCode` --- Detail reservasi
-   `/login` --- Login
-   `/register` --- Registrasi
-   `/forgot-password` --- Pemulihan kata sandi
-   `/account/profile` --- Profil pelanggan
-   `/account/bookings` --- Daftar reservasi
-   `/account/bookings/:id` --- Detail reservasi pelanggan

### 7.2 Dashboard Pengelola Hotel

-   `/manage/dashboard`
-   `/manage/hotel/profile`
-   `/manage/hotel/facilities`
-   `/manage/hotel/policies`
-   `/manage/room-types`
-   `/manage/rooms`
-   `/manage/rates`
-   `/manage/availability`
-   `/manage/bookings`
-   `/manage/bookings/:id`
-   `/manage/guests`
-   `/manage/check-in`
-   `/manage/check-out`
-   `/manage/housekeeping`
-   `/manage/payments`
-   `/manage/reports`
-   `/manage/staff`
-   `/manage/settings`

### 7.3 Dashboard Administrator

-   `/admin/dashboard`
-   `/admin/hotels`
-   `/admin/hotels/:id`
-   `/admin/users`
-   `/admin/managers`
-   `/admin/bookings`
-   `/admin/payments`
-   `/admin/audit-logs`
-   `/admin/settings`

Rute di atas merupakan rancangan awal. Nama dan pengelompokan halaman
dapat disesuaikan saat desain UI dan implementasi.

------------------------------------------------------------------------

## 8. Model Data Konseptual

Entitas inti yang perlu disiapkan:

  -----------------------------------------------------------------------
  Entitas                 Fungsi                  Atribut penting
  ----------------------- ----------------------- -----------------------
  User                    Menyimpan akun seluruh  id, name, email,
                          pengguna                password_hash, phone,
                                                  status

  Role                    Menentukan jenis hak    id, name
                          akses                   

  UserRole / HotelUser    Menghubungkan pengguna, user_id, hotel_id,
                          peran, dan hotel        role_id

  Hotel                   Menyimpan data properti id, name, slug,
                                                  address, city,
                                                  description, status

  HotelPhoto              Menyimpan foto hotel    id, hotel_id,
                                                  file_path, sort_order

  Facility                Master fasilitas        id, name, category

  HotelFacility           Relasi fasilitas hotel  hotel_id, facility_id

  RoomType                Menyimpan kategori      id, hotel_id, name,
                          kamar                   capacity, description

  Room                    Menyimpan unit kamar    id, hotel_id,
                          fisik                   room_type_id,
                                                  room_number, status

  RoomPhoto               Menyimpan foto tipe     id, room_type_id,
                          kamar                   file_path

  RatePlan                Menyimpan aturan tarif  id, room_type_id, name,
                          dan pembatalan          cancellation_policy

  RateCalendar            Menyimpan harga per     id, rate_plan_id, date,
                          tanggal                 price,
                                                  availability_limit

  Booking                 Data utama reservasi    id, booking_code,
                                                  user_id, hotel_id,
                                                  check_in, check_out,
                                                  status, total

  BookingRoom             Detail tipe kamar dan   id, booking_id,
                          jumlah kamar            room_type_id,
                                                  rate_plan_id, quantity,
                                                  price_snapshot

  Guest                   Data tamu yang menginap id, booking_room_id,
                                                  name,
                                                  identity_reference

  RoomAssignment          Penetapan unit fisik    id, booking_room_id,
                                                  room_id, assigned_at

  Payment                 Data transaksi          id, booking_id,
                          pembayaran              provider_reference,
                                                  amount, status

  Refund                  Data pengembalian dana  id, payment_id, amount,
                                                  status, reference

  HousekeepingTask        Tugas kebersihan kamar  id, room_id,
                                                  assigned_to, status,
                                                  notes

  AuditLog                Catatan aktivitas       id, actor_id, action,
                          penting                 entity_type, entity_id,
                                                  timestamp

  Notification            Riwayat notifikasi      id, user_id, channel,
                                                  type, status
  -----------------------------------------------------------------------

### 8.1 Catatan Pemodelan

-   Satu hotel memiliki banyak tipe kamar.
-   Satu tipe kamar memiliki banyak unit kamar fisik.
-   Satu reservasi dapat memiliki beberapa detail kamar.
-   Satu detail kamar dapat memiliki satu atau lebih tamu.
-   Satu reservasi dapat memiliki lebih dari satu transaksi pembayaran
    atau refund jika kebijakan sistem mengizinkan.
-   Tarif perlu mendukung harga berdasarkan tanggal dan *rate plan*.
-   Penetapan unit kamar fisik dapat dilakukan setelah reservasi dibuat,
    selama tipe kamar dan kapasitas sesuai.
-   Relasi pengguna dengan hotel harus eksplisit untuk mendukung staf
    yang bekerja pada hotel tertentu.

------------------------------------------------------------------------

## 9. Kebutuhan Integrasi

### 9.1 Payment Gateway

Sistem membutuhkan penyedia payment gateway untuk: - Membuat transaksi
pembayaran. - Menampilkan instruksi atau halaman pembayaran. - Menerima
webhook perubahan status. - Memeriksa status transaksi. - Memproses
refund jika didukung penyedia.

Pemilihan penyedia dilakukan pada tahap teknis. Integrasi harus
menggunakan sandbox saat pengembangan.

### 9.2 Email dan Notifikasi

Integrasi email digunakan untuk: - Verifikasi akun dan pemulihan kata
sandi. - Konfirmasi booking dan pembayaran. - Informasi pembatalan,
refund, dan pengingat check-in.

### 9.3 Penyimpanan Media

Foto hotel dan kamar disimpan pada object storage atau layanan
penyimpanan file yang sesuai. Database hanya menyimpan metadata dan
referensi file, bukan binary gambar berukuran besar.

### 9.4 Peta dan Geocoding

Integrasi peta bersifat opsional pada MVP. Jika digunakan, sistem
menyimpan koordinat hotel dan menampilkan lokasi melalui penyedia peta.

------------------------------------------------------------------------

## 10. Persyaratan Nonfungsional

Walaupun PRD berfokus pada fungsionalitas, kebutuhan berikut menjadi
batas minimum implementasi.

### 10.1 Keamanan

-   Autentikasi dan otorisasi diterapkan di backend untuk setiap
    endpoint terlindungi.
-   Password menggunakan algoritma hashing yang sesuai.
-   Validasi input dilakukan di frontend dan backend.
-   Proteksi terhadap SQL injection, XSS, CSRF sesuai pola autentikasi,
    dan serangan umum aplikasi web.
-   Secret, connection string, dan kredensial tidak disimpan langsung
    dalam source code.
-   Data pelanggan hanya dapat diakses oleh pihak yang memiliki
    kewenangan.
-   Aktivitas administratif dan perubahan transaksi dicatat.

### 10.2 Konsistensi Data

-   Operasi booking dan inventaris menggunakan transaksi database.
-   Endpoint pembayaran dan webhook harus idempoten.
-   Perubahan status reservasi mengikuti transisi yang diizinkan.
-   Semua nilai uang menggunakan tipe numerik presisi, bukan floating
    point.
-   Waktu disimpan secara konsisten; tanggal menginap diproses
    berdasarkan zona waktu hotel.

### 10.3 Kinerja dan Ketersediaan

-   Halaman pencarian dan detail hotel harus tetap responsif pada beban
    penggunaan normal.
-   Pencarian menggunakan indeks database yang sesuai, terutama pada
    lokasi, status hotel, tipe kamar, dan kalender tarif.
-   Operasi berat seperti pengiriman email dan pembuatan laporan dapat
    dijalankan melalui background job.
-   Sistem menyediakan pencatatan error dan monitoring layanan.

### 10.4 Kompatibilitas

-   Antarmuka responsif untuk desktop, tablet, dan ponsel.
-   Mendukung browser modern berbasis Chromium, Firefox, dan Safari.
-   Formulir dan navigasi harus dapat digunakan dengan keyboard.

------------------------------------------------------------------------

## 11. Arsitektur dan Teknologi

  -----------------------------------------------------------------------
  Lapisan                 Teknologi               Tanggung jawab
  ----------------------- ----------------------- -----------------------
  Frontend                Angular + TypeScript    Halaman publik, proses
                                                  booking, akun
                                                  pelanggan, dashboard
                                                  hotel, dashboard admin

  Styling                 Tailwind CSS            Sistem desain dan
                                                  layout responsif

  Backend                 C# + ASP.NET Core       REST API, autentikasi,
                                                  business rules,
                                                  booking, pembayaran,
                                                  laporan

  Database                MySQL                   Penyimpanan data
                                                  operasional dan
                                                  transaksi

  Container               Docker                  Packaging aplikasi dan
                                                  layanan

  Orchestration lokal     Docker Compose          Menjalankan frontend,
                                                  backend, database, dan
                                                  layanan pendukung
  -----------------------------------------------------------------------

### 11.1 Rekomendasi Pembagian Backend

-   **Identity Module:** akun, autentikasi, role, dan otorisasi.
-   **Hotel Module:** hotel, fasilitas, foto, dan kebijakan.
-   **Inventory Module:** tipe kamar, unit kamar, status, dan
    ketersediaan.
-   **Pricing Module:** tarif, kalender harga, dan perhitungan biaya.
-   **Booking Module:** reservasi, kode booking, dan status.
-   **Payment Module:** transaksi, webhook, dan refund.
-   **Front Desk Module:** tamu, check-in, check-out, dan penetapan
    kamar.
-   **Housekeeping Module:** tugas dan status kebersihan.
-   **Reporting Module:** dashboard dan laporan.
-   **Administration Module:** moderasi hotel, akun, dan audit.

Modul dapat dimulai sebagai satu aplikasi ASP.NET Core modular monolith.
Pemisahan menjadi microservices tidak diperlukan untuk MVP.

### 11.2 Layanan Docker Compose

Komponen minimum: - `frontend`: aplikasi Angular. - `backend`: ASP.NET
Core API. - `mysql`: database MySQL. - `worker` (opsional): background
job untuk kedaluwarsa reservasi, notifikasi, dan tugas terjadwal. -
`proxy` (opsional): reverse proxy untuk routing dan terminasi HTTPS pada
deployment.

Gunakan Docker volume untuk persistensi database dan konfigurasi
environment untuk secret serta koneksi layanan.

------------------------------------------------------------------------

## 12. Validasi dan Kriteria Penerimaan MVP

Fitur MVP dianggap memenuhi kebutuhan jika skenario berikut berhasil.

### 12.1 Pencarian dan Ketersediaan

-   Pengguna dapat mencari hotel berdasarkan lokasi dan tanggal.
-   Sistem menolak rentang tanggal yang tidak valid.
-   Hasil pencarian hanya menampilkan hotel aktif dengan inventaris yang
    mencukupi.
-   Jumlah kamar tersedia berkurang ketika inventaris ditahan oleh
    reservasi yang masih berlaku.
-   Dua pengguna yang mencoba memesan unit terakhir secara bersamaan
    tidak dapat sama-sama memperoleh konfirmasi atas inventaris yang
    sama.

### 12.2 Reservasi dan Pembayaran

-   Pelanggan dapat memilih kamar, mengisi data tamu, dan melihat
    rincian harga.
-   Sistem membuat reservasi Pending Payment dan batas waktu pembayaran.
-   Pembayaran sukses yang tervalidasi mengubah status menjadi
    Confirmed.
-   Webhook yang sama diterima berulang kali tanpa membuat pembayaran
    atau konfirmasi ganda.
-   Pembayaran gagal atau kedaluwarsa tidak menghasilkan reservasi
    terkonfirmasi.
-   Kode booking unik dapat digunakan untuk mencari reservasi.

### 12.3 Pengelolaan Hotel

-   Manager dapat mengelola profil hotel, tipe kamar, unit kamar, tarif,
    dan fasilitas.
-   Hotel yang belum aktif tidak muncul pada pencarian publik.
-   Staf tidak dapat mengakses data hotel lain tanpa hak akses.
-   Perubahan penting terekam dalam audit log.

### 12.4 Operasional Hotel

-   Front Desk dapat mencari reservasi dan memproses check-in yang
    memenuhi syarat.
-   Kamar yang tidak siap atau sedang maintenance tidak dapat ditetapkan
    untuk check-in.
-   Check-out mengubah status reservasi dan membuat tugas housekeeping.
-   Housekeeping dapat memperbarui status kamar sampai siap digunakan
    kembali.

### 12.5 Laporan

-   Dashboard menampilkan ringkasan reservasi dan operasional hotel.
-   Laporan dapat difilter berdasarkan periode.
-   Nilai pendapatan konsisten dengan transaksi pembayaran dan refund
    yang tercatat.
-   Data laporan satu hotel tidak tercampur dengan hotel lain.

------------------------------------------------------------------------

## 13. Prioritas Rilis

### Release 1 --- MVP

Fokus: satu alur reservasi end-to-end dan operasional dasar.

-   Autentikasi dan role.
-   Profil hotel dan persetujuan hotel.
-   Tipe kamar, unit kamar, harga dasar, dan inventaris.
-   Pencarian, detail hotel, dan ketersediaan.
-   Reservasi, data tamu, kode booking.
-   Integrasi satu payment gateway.
-   Dashboard reservasi pengelola.
-   Check-in dan check-out.
-   Status housekeeping dasar.
-   Pembatalan sesuai kebijakan dasar.
-   Dashboard dan laporan dasar.
-   Panel administrator dan audit log dasar.

### Release 2 --- Penyempurnaan Operasional

-   Tarif berdasarkan tanggal dan rate plan.
-   Reservasi manual oleh Front Desk.
-   Pembayaran manual dan rekonsiliasi.
-   Refund terintegrasi.
-   Penugasan housekeeping.
-   Ekspor laporan.
-   Notifikasi pengingat.
-   Filter pencarian lanjutan.

### Release 3 --- Pengembangan Lanjutan

-   Rating dan ulasan.
-   Peta dan pencarian berbasis lokasi.
-   Promosi, kupon, dan loyalitas.
-   Integrasi OTA/channel manager.
-   Dynamic pricing.
-   Multi-bahasa dan multi-mata uang.
-   Analitik performa hotel yang lebih mendalam.

------------------------------------------------------------------------

## 14. Risiko dan Mitigasi

  -----------------------------------------------------------------------
  Risiko                  Dampak                  Mitigasi
  ----------------------- ----------------------- -----------------------
  Double booking          Dua pelanggan memesan   Transaksi atomik,
                          inventaris yang sama    locking/concurrency
                                                  control, dan validasi
                                                  ulang

  Webhook pembayaran      Status pembayaran tidak Verifikasi signature,
  terlambat/berulang      konsisten               idempotency, dan
                                                  rekonsiliasi status

  Harga berubah setelah   Perbedaan nilai         Simpan price snapshot
  pelanggan memilih kamar pembayaran              saat reservasi dibuat

  Kamar fisik belum siap  Gangguan operasional    Pisahkan status
  saat check-in                                   inventaris, okupansi,
                                                  dan housekeeping

  Akses lintas hotel      Kebocoran data          Otorisasi berbasis role
                                                  dan hotel pada backend

  Pembatalan dan refund   Ketidaksesuaian         Pisahkan status booking
  tidak sinkron           keuangan                dan refund serta simpan
                                                  audit trail

  Reservasi kedaluwarsa   Ketersediaan tidak      Background job dan
  tidak melepas           akurat                  proses kedaluwarsa yang
  inventaris                                      idempoten
  -----------------------------------------------------------------------

------------------------------------------------------------------------

## 15. Asumsi dan Keputusan yang Perlu Dikonfirmasi

PRD ini menggunakan asumsi awal berikut agar ruang lingkup dapat
dirancang secara konkret:

1.  HotelEase merupakan platform multi-hotel, sehingga satu platform
    dapat menampung banyak hotel dan pengelola.
2.  Setiap hotel memiliki pengelolaan inventaris dan tarif
    masing-masing.
3.  Reservasi online memerlukan pembayaran melalui satu payment gateway
    pada MVP.
4.  Pelanggan wajib memiliki akun sebelum menyelesaikan reservasi.
5.  Reservasi menahan inventaris selama 15 menit secara default; nilai
    ini dapat dikonfigurasi.
6.  Pengelola hotel bertanggung jawab atas kebenaran informasi, tarif,
    fasilitas, dan kebijakan hotel.
7.  Penetapan nomor kamar fisik dapat dilakukan oleh Front Desk pada
    saat menjelang check-in.
8.  Mata uang awal adalah Rupiah (IDR) dan zona waktu mengikuti lokasi
    hotel.
9.  Pembayaran tunai atau transfer yang dicatat manual dapat ditambahkan
    pada Release 2.
10. Satu reservasi dapat mencakup beberapa kamar dalam hotel yang sama.

### Keputusan Produk yang Masih Dibutuhkan

-   Apakah pelanggan wajib login sebelum checkout, atau boleh melakukan
    guest checkout?
-   Apakah platform memungut komisi dari setiap reservasi hotel?
-   Apakah hotel dapat mengatur beberapa rate plan, seperti refundable
    dan non-refundable?
-   Apakah pembayaran harus lunas di awal atau mendukung deposit/partial
    payment?
-   Apakah reservasi dapat diubah langsung oleh pelanggan atau harus
    melalui permintaan perubahan?
-   Apakah satu akun pengelola dapat mengelola beberapa hotel?
-   Apakah check-in memerlukan unggahan/penyimpanan identitas tamu?
-   Apakah platform membutuhkan verifikasi dokumen legal hotel sebelum
    publikasi?

------------------------------------------------------------------------

## 16. Ringkasan

HotelEase dibangun sebagai platform reservasi sekaligus sistem
operasional hotel dengan tiga area utama: pengalaman pelanggan,
manajemen hotel, dan administrasi platform. Prioritas implementasi
adalah memastikan alur **pencarian → validasi ketersediaan → reservasi →
pembayaran → konfirmasi → check-in → check-out → housekeeping** berjalan
konsisten.

Keberhasilan MVP sangat bergantung pada ketepatan pengelolaan inventaris
kamar, pencegahan double booking, validasi pembayaran, pemisahan status
reservasi dan status kamar, serta pembatasan akses data antarhotel.
Fitur tambahan seperti loyalty, promosi, OTA, dan dynamic pricing
sebaiknya dikembangkan setelah proses inti stabil.
