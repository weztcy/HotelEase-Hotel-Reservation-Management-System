"""Import the HotelEase operating dataset into the local Docker Compose database.

Run from anywhere with: python backend/tools/seed_operations.py
The import is transactional and adds rows only. The batch is installed once per database.
"""

from __future__ import annotations

import base64
import datetime as dt
import hashlib
import json
import random
import secrets
import subprocess
from collections import Counter, defaultdict
from dataclasses import dataclass, field
from decimal import Decimal, ROUND_HALF_UP
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
BATCH = "hotelease-operations-v1"
DAY = dt.timedelta(days=1)
ORIGINAL_HOTELS = ("the-haven-seminyak", "arunika-ubud-retreat", "sora-heritage-yogyakarta")
PHOTO_PREFIX = "https://images.unsplash.com/photo-"
BUILDING_PHOTOS = (
    "1571896349842-33c89424de2d", "1540541338287-41700207dee6", "1566073771259-6a8506099945",
    "1455587734955-081b22074882", "1517840901100-8179e982acb7", "1520250497591-112f2f40a3f4",
    "1542314831-068cd1dbfeeb", "1564501049412-61c2a3083791", "1618773928121-c32242e63f39",
)
ROOM_PHOTOS = (
    "1611892440504-42a792e24d32", "1618773928121-c32242e63f39", "1590490360182-c33d57733427",
    "1566665797739-1674de7a421a", "1591088398332-8a7791972843", "1568495248636-6432b97bd949",
)
COVER_PHOTOS = {3: "1551882547-ff40c63fe5fa", 10: "1522798514-97ceb8c4f1c8"}
GIVEN = (
    "Adelia Adit Adrian Agung Ajeng Aldi Alia Amanda Andika Anindya Annisa Anwar Ardi Arini Aulia "
    "Bagas Bayu Bella Bima Candra Citra Danang Dara Della Denny Desi Dewi Diah Dian Dinda Dito "
    "Eka Erina Farah Fajar Fauzan Fikri Fitri Galih Gita Hana Hendra Ilham Indah Intan Ira Ismail "
    "Jihan Karin Kezia Kinan Laras Lisa Lukman Maya Melati Nabila Nanda Nathania Niken Nisa Nur "
    "Pramudya Rafi Raka Ratih Reza Ria Rina Rizki Rosi Sandi Sarah Sekar Sinta Siska Surya Tari "
    "Tasya Tia Tika Wawan Winda Yoga Yulia Yuni Zahra"
).split()
FAMILY = (
    "Adiputra Anggraini Anjani Ardiansyah Aryani Baskara Cahyadi Danendra Darmawan Dewantara "
    "Fadillah Firmansyah Gunawan Hakim Handoko Hermawan Hidayat Kartika Kurniawan Kusuma "
    "Laksana Mahendra Maharani Maulana Megantara Mulyadi Nirmala Nugraha Nuraini Pamungkas "
    "Pangestu Permana Pertiwi Prabowo Pradana Prameswari Pranata Pratama Purnama Rahardjo "
    "Ramadhan Ramadhani Rasyid Safitri Salim Santoso Santika Sari Sasongko Setiawan Soetanto "
    "Suryani Syahputra Tanjung Utama Utami Wardani Wibisana Widjaja Wijaya Wulandari Yudhistira"
).split()
STAFF_NAMES = (
    "Mira Kencana", "Fahri Nasution", "Novi Handayani", "Dede Haryanto", "Prima Ayuningtyas",
    "Bagus Wicaksono", "Aisyah Nurfadilah", "Ilham Mahadika", "Rita Parameswari", "Fadli Akbar",
    "Juni Prameswari", "Haris Setiadi", "Putri Yuliana", "Yusuf Adiwangsa", "Lia Nurhasanah",
    "Eko Mahardika", "Selvi Anggara", "Irfan Alamsyah", "Dian Permatasari", "Lukman Wahyudi",
    "Maya Lestari", "Candra Utomo", "Rani Mardiana", "Yuda Firdaus", "Farah Rahmadi",
)
BOOKING_NOTES = (
    "Mohon kamar yang jauh dari lift jika memungkinkan.",
    "Kami baru tiba sekitar pukul 21.30. Mohon informasikan prosedur check-in malam.",
    "Kalau tersedia, mohon dua tempat tidur terpisah.",
    "Menginap bersama orang tua. Kami lebih nyaman di lantai yang mudah diakses.",
    "Boleh titip koper sebelum jam check-in? Rencana tiba selepas sarapan.",
    "Mohon bantuan menyiapkan bantal tambahan.",
    "Kami perlu parkir satu mobil hingga hari keberangkatan.",
    "Perjalanan dinas. Mohon siapkan bukti pembayaran untuk administrasi kantor.",
    "Datang untuk wisuda keluarga. Perkiraan tiba sekitar jam empat sore.",
    "Kalau memungkinkan, mohon kamar yang tidak menghadap jalan.",
    "Perlu meja kerja dan sambungan Wi-Fi yang stabil untuk panggilan video pagi.",
    "Mohon tempat tidur bayi jika masih tersedia.",
    "Sarapan hari terakhir mungkin kami ambil lebih awal karena harus mengejar kereta.",
    "Ini perjalanan ulang tahun pernikahan kami. Tidak perlu dekorasi khusus.",
    "Membawa sepeda lipat. Apakah bisa disimpan di area penitipan bagasi?",
    "Mohon tempat tidur tambahan hanya jika kamar masih cukup lega.",
    "Kami membawa makanan bayi. Mohon info soal kulkas kecil di kamar.",
)
CANCELLATIONS = (
    "Jadwal rapat dipindah ke pekan depan sehingga perjalanan ini dibatalkan.",
    "Kereta lanjutan dibatalkan dan keluarga memutuskan pulang lebih awal.",
    "Acara keluarga bergeser tanggal. Kami akan memesan ulang setelah jadwal pasti.",
    "Salah memilih kota saat memesan. Mohon dibantu pembatalan sesuai ketentuan.",
    "Tamu utama sedang kurang sehat sehingga perjalanan harus ditunda.",
    "Agenda kantor berubah menjadi pertemuan daring.",
    "Jadwal penerbangan berubah dan durasi perjalanan tidak lagi memungkinkan.",
)
CHANGE_REASONS = (
    "Jadwal cuti bergeser satu minggu. Jumlah tamu dan tipe kamar tetap.",
    "Mohon pindah ke pekan berikutnya karena acara keluarga dijadwalkan ulang.",
    "Tiket kereta untuk tanggal semula habis. Kami bisa datang pada hari yang sama minggu depan.",
    "Pertemuan kantor dimundurkan satu minggu. Kami tetap membutuhkan jumlah malam yang sama.",
    "Kami ingin menyesuaikan dengan jadwal perjalanan rombongan.",
)
HOUSEKEEPING_NOTES = (
    "Kamar selesai dibersihkan setelah tamu berangkat. Linen dan handuk diganti.",
    "Periksa ulang kamar mandi dan stok air minum sebelum inspeksi.",
    "Seluruh linen diganti, minibar dihitung dan remote AC diuji.",
    "Minta supervisor mengecek wastafel yang agak lambat sebelum kamar dijual kembali.",
    "Pengisi daya tertinggal di meja. Sudah dicatat di loker barang temuan front desk.",
    "Bersihkan kaca balkon dan keringkan lantai setelah hujan.",
    "Tambah dua bantal dan satu handuk setelah penggantian linen.",
    "Cek noda pada pelindung kasur. Linen bersih tersedia di troli lantai.",
    "Handuk dan keset diganti. Tidak ada barang tamu yang tertinggal.",
    "Kartu akses tertinggal di nakas. Front desk sudah diberi tahu.",
    "Kamar mandi sudah dibersihkan. Cek pegangan shower saat inspeksi.",
    "Kursi kerja dan meja telah dibersihkan. Perlengkapan kamar lengkap.",
)
REVIEW_OPENERS = {
    5: (
        "Kami tidur nyenyak dari malam pertama.", "Pengalaman menginapnya menyenangkan sekali.",
        "Proses datang sampai pulang terasa mudah.", "Properti kecil yang dikelola dengan perhatian.",
        "Kami akhirnya menambah waktu sarapan karena suasananya enak.", "Pelayanannya hangat sejak kami tiba.",
        "Senang memilih tempat ini untuk perjalanan singkat kami.", "Kamarnya terasa lebih lapang dari perkiraan.",
    ),
    4: (
        "Secara keseluruhan menginapnya nyaman.", "Tempat istirahat yang pas setelah seharian di luar.",
        "Kondisi kamar sesuai dengan foto.", "Nilainya sepadan untuk harga yang kami bayar.",
        "Dua malam di sini terasa cukup nyaman.", "Secara umum semuanya berjalan lancar.",
    ),
    3: (
        "Kamar bersih saat kami masuk, tetapi persiapannya sedikit terlambat.",
        "Kasurnya nyaman. Pada siang hari suara dari area umum cukup terdengar.",
        "Untuk tidur semalam cukup, walau pencahayaan meja kerja kurang terang.",
        "Sambutannya ramah. Tekanan air shower turun saat jam sibuk.",
        "Letaknya cocok untuk agenda kami, tetapi proses check-in bisa lebih cepat.",
    ),
    2: (
        "Kami perlu dua kali menghubungi resepsionis sebelum masalah AC ditangani.",
        "Kamar baru siap menjelang sore dan informasi saat menunggu kurang jelas.",
        "Kebersihan lantai kamar mandi di hari kedatangan perlu lebih diperhatikan.",
    ),
}
REVIEW_DETAILS = (
    "Petugas malam membantu kami memesan kendaraan untuk pagi-pagi.",
    "Linen terasa segar dan air hangat stabil selama kami menginap.",
    "Kami bisa menitipkan koper beberapa jam setelah check-out.",
    "Staf membantu memberi arah ke tempat makan yang bisa dicapai dengan berjalan kaki.",
    "Internet lancar untuk dua panggilan video dari kamar.",
    "Ada ruang yang cukup untuk membuka dua koper tanpa menghalangi jalan.",
    "Resepsionis cepat menyiapkan bukti pembayaran untuk kantor.",
    "Kami suka bisa memilih kamar dengan dua ranjang.",
    "Area depan sudah rapi bahkan ketika kami berangkat sangat pagi.",
    "Staf tanggap saat kami membutuhkan handuk tambahan.",
    "Pengaturan suhu dan tirai kamar membantu kami beristirahat setelah perjalanan panjang.",
    "Senang karena permintaan kamar yang lebih tenang dibaca sebelum kedatangan.",
    "Tamu keluarga kami bisa duduk bersama di area tunggu.",
    "Petugas memberi informasi jalan yang lebih mudah untuk kendaraan besar.",
    "Kamar mandi dan wastafel bersih, termasuk di sela-sela perlengkapan mandi.",
    "Ada gantungan yang cukup untuk menjemur pakaian setelah hujan.",
    "Pencahayaan kamar enak untuk membaca sebelum tidur.",
    "Kami pulang pagi dan proses pengembalian kartu cukup singkat.",
    "Petugas bersikap ramah setiap kali kami lewat lobi.",
    "Mudah meminta air minum tambahan setelah kembali dari jalan-jalan.",
)
REVIEW_CLOSERS = (
    "Saya akan mempertimbangkan menginap kembali untuk perjalanan berikutnya.",
    "Pilihan yang baik untuk beristirahat tanpa jadwal terlalu padat.",
    "Kami datang berdua dan akan merekomendasikan tempat ini ke keluarga.",
    "Terima kasih untuk tim resepsionis yang bertugas akhir pekan itu.",
    "Rasanya cocok juga untuk perjalanan dinas dengan jadwal padat.",
    "Kami menghargai petugas yang menyampaikan pilihan dengan jelas.",
    "Memilih kamar yang sama lagi rasanya masuk akal untuk kunjungan berikutnya.",
    "Anak kami betah dan kami tidak merasa terburu-buru saat berangkat.",
)
REVIEW_CAVEATS = (
    "Akan lebih nyaman bila ada lebih banyak stopkontak dekat nakas.",
    "Koneksi sempat melambat pada malam pertama.",
    "Sayang tempat menyimpan barang di kamar mandi agak terbatas.",
    "Ada suara pintu dari koridor pada jam sibuk.",
    "Bagus kalau informasi penjemputan bisa disampaikan sebelum kedatangan.",
    "Saya sedikit kesulitan membaca petunjuk arah ke kamar dari lobi.",
    "Untuk kunjungan berikutnya saya akan pilih kamar di bagian yang lebih tenang.",
    "Kalau tiba bersamaan dengan tamu lain, proses di resepsionis agak lama.",
)


@dataclass(frozen=True)
class Sql:
    expression: str


def literal(value):
    if isinstance(value, Sql):
        return value.expression
    if value is None:
        return "NULL"
    if isinstance(value, bool):
        return str(int(value))
    if isinstance(value, (int, Decimal)):
        return str(value)
    if isinstance(value, dt.datetime):
        value = value.isoformat(sep=" ")
    if isinstance(value, dt.date):
        value = value.isoformat()
    if not value:
        return "''"
    return f"CONVERT(0x{value.encode('utf-8').hex()} USING utf8mb4)"


def json_value(data):
    return json.dumps(data, ensure_ascii=False, separators=(",", ":"))


def mysql(script):
    result = subprocess.run(
        ["docker", "compose", "exec", "-T", "mysql", "sh", "-c",
         'export MYSQL_PWD="$MYSQL_PASSWORD"; exec mysql -u "$MYSQL_USER" "$MYSQL_DATABASE" '
         "--default-character-set=utf8mb4 --batch --raw --skip-column-names"],
        cwd=ROOT, input=script.encode("utf-8"), capture_output=True,
    )
    if result.returncode:
        lines = result.stderr.decode("utf-8", errors="replace").splitlines()
        raise RuntimeError(next((line for line in reversed(lines) if line.startswith("ERROR")),
                                "Docker Compose MySQL command failed."))
    return result.stdout.decode("utf-8").splitlines()


class Import:
    def __init__(self):
        self.lines = []
        self.count = Counter()

    def insert(self, table, capture=None, **columns):
        values = ",".join(map(literal, columns.values()))
        self.lines.append(f"INSERT INTO {table} ({','.join(columns)}) VALUES ({values});")
        self.count[table] += 1
        if capture:
            self.lines.append(f"SET {capture} = LAST_INSERT_ID();")
            return Sql(capture)

    def audit(self, hotel, actor, action, kind, entity, when, **detail):
        self.insert("AuditLogs", HotelId=hotel, ActorId=actor, Action=action, EntityType=kind,
                    EntityId=entity, Detail=json_value(detail), CreatedAt=when)

    def notify(self, booking, subject, body, when, now):
        # Historical delivery state is part of the fixture. The worker handles actual new mail.
        self.insert("Notifications", UserId=booking.person.id, HotelId=booking.hotel.id,
                    Subject=subject, Body=body, Status="Sent", CreatedAt=when,
                    SentAt=min(now, when + dt.timedelta(seconds=14)), Attempts=1)


@dataclass(frozen=True)
class Property:
    name: str
    slug: str
    city: str
    address: str
    description: str
    facilities: str
    latitude: str
    longitude: str
    utc_offset: int
    base: int
    status: str = "Active"


PROPERTIES = (
    Property("Serambi Braga", "serambi-braga", "Bandung", "Jl. Braga, Sumur Bandung, Bandung",
             "Hotel butik di jalur pejalan kaki Braga. Lobi menghadap jalan, sedangkan koridor kamar dibuat lebih tenang. Pas untuk menjelajah pusat kota dengan berjalan kaki.",
             "Wi-Fi,Sarapan,Restoran,Parkir,Penitipan bagasi", "-6.917639", "107.609880", 7, 465000),
    Property("Damar Kaliurang Lodge", "damar-kaliurang-lodge", "Yogyakarta", "Jl. Kaliurang, Hargobinangun, Sleman",
             "Penginapan dengan teras menghadap taman di lereng Merapi. Kamar keluarga tersedia di lantai dasar dan sarapan disajikan lebih awal untuk tamu yang hendak berwisata.",
             "Wi-Fi,Sarapan,Parkir,Taman,Kolam renang", "-7.604260", "110.426190", 7, 555000),
    Property("Layar Sanur House", "layar-sanur-house", "Bali", "Jl. Danau Tamblingan, Sanur, Denpasar",
             "Rumah singgah dengan halaman santai di Sanur. Pantai dan jalur sepeda bisa dicapai dengan berjalan kaki, dan meja depan membantu pengaturan keberangkatan ke pelabuhan.",
             "Wi-Fi,Kolam renang,Sarapan,Parkir,Sewa sepeda", "-8.692430", "115.265190", 8, 715000),
    Property("Kelana Gubeng Hotel", "kelana-gubeng-hotel", "Surabaya", "Jl. Sumatera, Gubeng, Surabaya",
             "Hotel kota dekat Stasiun Gubeng dengan meja kerja di setiap kamar. Area makan buka sejak pagi dan staf dapat menyimpan koper sebelum atau sesudah menginap.",
             "Wi-Fi,Sarapan,Parkir,Restoran,Ruang rapat", "-7.266780", "112.749330", 7, 475000),
    Property("Nawasena Kota Lama", "nawasena-kota-lama", "Semarang", "Jl. Letjen Suprapto, Kota Lama, Semarang",
             "Hotel skala kecil yang menghadap kawasan bersejarah. Interior memadukan ubin bermotif, kayu terang, dan sudut baca dekat lobi.",
             "Wi-Fi,Sarapan,Restoran,Parkir,Penitipan bagasi", "-6.968180", "110.428880", 7, 505000),
    Property("Mahitala Batu", "mahitala-batu", "Batu", "Jl. Abdul Gani Atas, Ngaglik, Kota Batu",
             "Peristirahatan di kontur perbukitan, dengan taman bertingkat dan kamar untuk keluarga. Teras makan menawarkan pemandangan kota saat langit cerah.",
             "Wi-Fi,Sarapan,Parkir,Kolam renang,Taman", "-7.882140", "112.514490", 7, 590000),
    Property("Pendar Senggigi", "pendar-senggigi", "Lombok", "Jl. Raya Senggigi, Batu Layar, Lombok Barat",
             "Penginapan pantai dengan halaman teduh dan teras di depan kamar tertentu. Tim meja depan membantu menyiapkan sarapan lebih awal untuk keberangkatan antarpulau.",
             "Wi-Fi,Kolam renang,Sarapan,Parkir,Restoran,Spa", "-8.491890", "116.045580", 8, 655000),
    Property("Teras Rajawali", "teras-rajawali-makassar", "Makassar", "Jl. Rajawali, Mariso, Makassar",
             "Kamar bergaya sederhana di kawasan kuliner Makassar. Tersedia meja kerja yang terang, penitipan bagasi, dan ruang berkumpul kecil di samping lobi.",
             "Wi-Fi,Sarapan,Parkir,Restoran,Ruang rapat", "-5.156110", "119.411440", 8, 520000),
    Property("Paviliun Puspa Ciumbuleuit", "paviliun-puspa-ciumbuleuit", "Bandung", "Jl. Ciumbuleuit, Cidadap, Bandung",
             "Paviliun di lereng Ciumbuleuit dengan taman kecil dan kamar-kamar yang mendapat cahaya pagi. Petugas membantu penitipan koper dan pengaturan keberangkatan awal.",
             "Wi-Fi,Sarapan,Parkir,Taman", "-6.866800", "107.602450", 7, 545000, "Pending Review"),
    Property("Taman Ranu Prawirotaman", "taman-ranu-prawirotaman", "Yogyakarta", "Jl. Prawirotaman, Brontokusuman, Yogyakarta",
             "Ruang singgah di lingkungan kuliner Prawirotaman. Kamar mengitari taman dalam dan terhubung melalui selasar yang sejuk.",
             "Wi-Fi,Parkir,Taman,Penitipan bagasi", "-7.819470", "110.373270", 7, 435000, "Draft"),
    Property("Puri Jati Kemang", "puri-jati-kemang", "Jakarta", "Jl. Kemang Timur, Bangka, Jakarta Selatan",
             "Hotel kecil untuk tamu kunjungan kerja dan keluarga. Ruang makan dan sudut baca tersedia dekat resepsionis.",
             "Wi-Fi,Sarapan,Parkir,Ruang rapat", "-6.262380", "106.826400", 7, 690000, "Rejected"),
    Property("Sela Bukit Jimbaran", "sela-bukit-jimbaran", "Bali", "Jl. Uluwatu, Jimbaran, Badung",
             "Penginapan dengan paviliun rendah di perbukitan Jimbaran, area duduk luar ruangan dan teras untuk bersantai.",
             "Wi-Fi,Parkir,Kolam renang,Taman", "-8.792800", "115.160920", 8, 805000, "Suspended"),
)
NEW_ROOM_TYPES = (
    ("Executive Twin", "Dua ranjang terpisah, meja kerja panjang dan area duduk dekat jendela.", 2, 34,
     "AC,Wi-Fi,TV,Shower,Meja kerja"),
    ("Studio Teras", "Studio dengan ranjang queen, kursi santai dan pintu kaca yang membuka ke teras kecil.", 2, 35,
     "AC,Wi-Fi,TV,Shower,Teras"),
    ("Suite Keluarga", "Area tidur utama dan sudut terpisah untuk anak, dengan kulkas kecil dan meja makan.", 4, 49,
     "AC,Wi-Fi,TV,Shower,Kulkas mini,Ruang duduk"),
)
ORIGINAL_ADDITIONS = (
    ("Family Courtyard", "Kamar keluarga di sayap taman, dengan ranjang queen, dua ranjang tunggal dan teras beratap.", 4, 54,
     "AC,Wi-Fi,TV,Shower,Teras,Kulkas mini"),
    ("Paviliun Lembah", "Paviliun satu lantai dengan teras menghadap pepohonan, sofa kecil dan ranjang tambahan.", 4, 57,
     "AC,Wi-Fi,TV,Shower,Teras,Ruang duduk"),
    ("Suite Prawirotaman", "Suite tenang beraksen kayu dan tegel, dengan area duduk terpisah serta dua ranjang tambahan.", 4, 51,
     "AC,Wi-Fi,TV,Shower,Ruang duduk,Kulkas mini"),
)


def gallery(ids, width):
    return "\n".join(f"{PHOTO_PREFIX}{name}?auto=format&fit=crop&w={width}&q=82" for name in ids)


def day_range(start, end):
    return (start + i * DAY for i in range((end - start).days))


def round_rupiah(value):
    return int(Decimal(value).quantize(Decimal(1), rounding=ROUND_HALF_UP))


@dataclass(frozen=True)
class Person:
    id: Sql
    name: str
    email: str
    phone: str


@dataclass(frozen=True)
class Plan:
    id: Sql
    name: str
    adjustment: int
    hours: int
    refundable: bool


@dataclass
class Unit:
    id: Sql
    number: str
    status: str = "Ready"
    cleaning: str = "Inspected"
    reserved: set = field(default_factory=set)


@dataclass
class RoomType:
    id: Sql
    name: str
    capacity: int
    base: int
    weekend: int
    calendar: dict = field(default_factory=dict)
    plans: list[Plan] = field(default_factory=list)
    rooms: list[Unit] = field(default_factory=list)

    def nights(self, start, end, plan):
        return [
            {"Date": date.isoformat(), "Price": round_rupiah(
                Decimal(self.calendar.get(date, self.weekend if date.weekday() in (4, 5) else self.base))
                * Decimal(100 + plan.adjustment) / 100)}
            for date in day_range(start, end)
        ]


@dataclass
class Hotel:
    id: Sql
    name: str
    slug: str
    offset: int
    check_in: dt.time
    check_out: dt.time
    hours: int
    tax: Decimal
    service: Decimal
    extra: int
    today: dt.date
    status: str
    types: list[RoomType] = field(default_factory=list)
    team: dict = field(default_factory=dict)
    initial_types: int = 0

    def utc(self, day, local_time):
        return dt.datetime.combine(day, local_time) - dt.timedelta(hours=self.offset)


@dataclass(frozen=True)
class Booking:
    hotel: Hotel
    person: Person
    start: dt.date
    end: dt.date
    status: str
    created: dt.datetime
    lines: list
    adults: int
    children: int
    task_status: str = "Inspected"
    change: str | None = None
    refund: str | None = None


class Dataset:
    def __init__(self, now, hold_minutes):
        self.now = now
        self.hold_minutes = hold_minutes
        self.rng = random.Random(236311)
        self.sql = Import()
        self.people = []
        self.demo_customer = None
        self.account_stays = defaultdict(set)
        self.sequence = 0
        self.staff_sequence = 0
        self.admin = None
        self.review_comments = set()

    def account(self, name, email, number, role="Customer", active=True, verified=True):
        # Synthetic accounts have randomized, unusable credentials. Use the existing demo accounts.
        salt = base64.b64encode(secrets.token_bytes(16)).decode()
        digest = base64.b64encode(secrets.token_bytes(32)).decode()
        phone = f"+62 000 540 {number:04d}"
        reference = f"@u{number}"
        id_ = self.sql.insert("Users", reference, Name=name, Email=email, Phone=phone,
                              PasswordHash=f"{salt}:{digest}", Role=role, Active=active, Verified=verified)
        return Person(id_, name, email, phone)

    def customers(self):
        combinations = [(first, last) for first in GIVEN for last in FAMILY]
        for number, (first, last) in enumerate(self.rng.sample(combinations, 815), 1000):
            verified = self.rng.random() < .91
            active = number < 1780 or self.rng.random() < .70
            person = self.account(f"{first} {last}", f"{first}.{last}@tamu.hotelease.test".lower(),
                                  number, active=active, verified=verified)
            if number < 1780:
                self.people.append(person)
            if verified or not active or self.rng.random() < .30:
                purpose = "Verify" if not verified or self.rng.random() < .86 else "Reset"
                expires = self.now - self.rng.randint(2, 115) * DAY
                self.sql.insert("AccountTokens", TokenHash=secrets.token_hex(32), UserId=person.id,
                                Purpose=purpose, ExpiresAt=expires, Used=verified)
            if not active:
                self.sql.audit(None, self.admin, "UserStatusChanged", "User", person.id,
                               self.now - self.rng.randint(3, 65) * DAY, before=True, after=False,
                               reason=self.rng.choice(("Akun ganda atas permintaan pemilik.",
                                                       "Akun ditutup atas permintaan pelanggan.")))

    def add_staff(self, hotel, index, presets):
        for key, user in presets.items():
            hotel.team[key] = user
        roles = ("Manager", "FrontDesk", "Housekeeping", "Housekeeping", "FrontDesk")
        for position, role in enumerate(roles):
            staff_no = self.staff_sequence
            self.staff_sequence += 1
            first = STAFF_NAMES[staff_no % len(STAFF_NAMES)].split()[0]
            last = STAFF_NAMES[(staff_no // len(STAFF_NAMES) + staff_no) % len(STAFF_NAMES)].split()[1]
            name = f"{first} {last}"
            person = self.account(name, f"{first.lower()}.{last.lower()}.{index + 1}@staf.hotelease.test",
                                  2500 + staff_no, role="Staff")
            active = position != 4 or index % 3 != 0
            self.sql.insert("HotelUsers", UserId=person.id, HotelId=hotel.id, Role=role, Active=active)
            if active:
                hotel.team.setdefault(role, person.id)
                if role == "Housekeeping":
                    hotel.team.setdefault("HousekeepingTeam", []).append(person.id)
            days_ago = 202 + index % 4 if hotel.status == "Active" else 18 + index
            self.sql.audit(hotel.id, hotel.team["Manager"], "StaffMembershipUpdated", "User", person.id,
                           self.now - days_ago * DAY, Role=role, Active=active)

    def add_inventory(self, hotel, index, base, moderate=False):
        definitions = ([ORIGINAL_ADDITIONS[index]] if hotel.initial_types
                       else NEW_ROOM_TYPES[:2] if moderate else NEW_ROOM_TYPES)
        for i, (name, description, capacity, size, facilities) in enumerate(definitions, hotel.initial_types):
            price = base + (0, 145000, 295000)[i]
            photos = gallery((ROOM_PHOTOS[(index + i) % len(ROOM_PHOTOS)],
                              ROOM_PHOTOS[(index + i + 2) % len(ROOM_PHOTOS)]), 1200)
            room_id = self.sql.insert("RoomTypes", f"@t{index}_{i}", HotelId=hotel.id, Name=name,
                                      Description=description, Capacity=capacity, Size=size,
                                      BasePrice=price, WeekendPrice=price + 95000, Facilities=facilities, Photos=photos)
            hotel.types.append(RoomType(room_id, name, capacity, price, price + 95000))

        for i, room_type in enumerate(hotel.types):
            for j, (name, adjustment, hours, refundable) in enumerate((
                ("Fleksibel", 0, hotel.hours, True),
                ("Bayar di muka", -12 if i < 2 else -9, 0, False),
                ("Fleksibel Plus", 8, max(hotel.hours, 48), True),
            )):
                plan = self.sql.insert("RatePlans", f"@p{index}_{i}_{j}", RoomTypeId=room_type.id,
                                       Name=name, CancellationHours=hours, AdjustmentPercent=adjustment,
                                       Refundable=refundable, Active=True)
                room_type.plans.append(Plan(plan, name, adjustment, hours, refundable))
            if i >= hotel.initial_types:
                self.add_calendar(hotel, room_type, index, moderate)
            size = (4, 3)[i] if moderate else (8, 7, 6)[i] if index < 3 else (7, 5, 4)[i]
            for j in range(size):
                # New rooms of legacy types get a separate range from existing 1xx/2xx units.
                number = str((5 + i if hotel.initial_types else 1 + i) * 100 + j + 1)
                room_type.rooms.append(Unit(Sql(f"@r{index}_{i}_{j}"), number))
            if not moderate:
                room_type.rooms[-1].status = ("Maintenance" if i == 0 else "Out of Order"
                                              if i == 1 and index % 2 == 0 else "Ready")

    def add_calendar(self, hotel, room_type, index, moderate):
        interval = (-14, 30) if moderate else (-140, 128)
        for date in day_range(hotel.today + interval[0] * DAY, hotel.today + interval[1] * DAY):
            peak = (date.month == 12 and date.day >= 20) or (date.month == 1 and date.day <= 4)
            local_event = ((index % 3 == 2 and date.month == 11 and 13 <= date.day <= 16)
                           or (index % 4 == 0 and date.month == 8 and 14 <= date.day <= 18))
            if not (peak or local_event or (date.weekday() in (4, 5) and date.isocalendar().week % 2)
                    or (date.day in (5, 6, 19) and date.month % 2 == 0)):
                continue
            base = room_type.weekend if date.weekday() in (4, 5) else room_type.base
            price = base + (165000 + index % 3 * 35000 if peak else 80000 if local_event else 35000)
            room_type.calendar[date] = price
            self.sql.insert("RateCalendar", RoomTypeId=room_type.id, StayDate=date, Price=price)

    def insert_units(self, hotel):
        for room_type in hotel.types:
            for unit in room_type.rooms:
                id_ = self.sql.insert("Rooms", unit.id.expression, HotelId=hotel.id,
                                      RoomTypeId=room_type.id, Number=unit.number,
                                      Status=unit.status, HousekeepingStatus=unit.cleaning)
                effective = -205 if hotel.status == "Active" else -21
                self.sql.insert("RoomInventoryHistory", RoomId=id_, EffectiveDate=hotel.today + effective * DAY,
                                Sellable=True)
                if unit.status in ("Maintenance", "Out of Order"):
                    self.sql.insert("RoomInventoryHistory", RoomId=id_, EffectiveDate=hotel.today - 5 * DAY,
                                    Sellable=False)
                    reason = "Pemeriksaan AC dan kelistrikan" if unit.status == "Maintenance" else "Perbaikan sambungan pipa"
                    self.sql.audit(hotel.id, hotel.team["Manager"], "RoomUpdated", "Room", id_,
                                   hotel.utc(hotel.today - 5 * DAY, dt.time(11)), status=unit.status, reason=reason)

    def select_person(self, days, force_demo, blocking):
        demo = self.demo_customer
        if force_demo and not self.account_stays[demo.id].intersection(days):
            person = demo
        else:
            person = self.rng.choice(self.people)
            while self.account_stays[person.id].intersection(days):
                person = self.rng.choice(self.people)
        if blocking:
            self.account_stays[person.id].update(days)
        return person

    def reservation(self, hotel, date, duration, status, *, force_demo=False, force_type=None,
                    change=None, task="Inspected", refund=None, recent_pending=False):
        end = date + duration * DAY
        days = set(day_range(date, end))
        blocking = status in ("Checked-out", "Checked-in", "Confirmed", "Cancellation Requested", "Pending Payment")
        occupied = status in ("Checked-out", "Checked-in")
        choices = self.rng.sample(hotel.types, len(hotel.types)) if force_type is None else [hotel.types[force_type]]
        multi = force_type is None and self.rng.random() < .09 and not change
        lines = []
        for room_type in choices:
            available = [u for u in room_type.rooms
                         if (u.status == "Ready" or (u.status == "Cleaning" and end < hotel.today)
                             or (u.status in ("Maintenance", "Out of Order") and end <= hotel.today - 5 * DAY))
                         and not u.reserved.intersection(days)]
            if not available and blocking:
                continue
            quantity = 2 if (len(available) > 2 and self.rng.random() < .09 and not change
                             and force_type is None and task == "Inspected") else 1
            selected = self.rng.sample(available, quantity) if blocking else []
            may_be_nonrefundable = status not in ("Cancelled", "Cancellation Requested") and not change
            plan = self.rng.choices(room_type.plans, [75, 17 if may_be_nonrefundable else 0, 8])[0]
            if change == "Approved":
                plan = room_type.plans[0]
                old_start, old_end = date - 7 * DAY, end - 7 * DAY
                if [n["Price"] for n in room_type.nights(date, end, plan)] != [
                    n["Price"] for n in room_type.nights(old_start, old_end, plan)
                ]:
                    continue
            lines.append((room_type, plan, quantity, selected))
            if not multi or len(lines) == 2:
                break
        if not lines:
            return False
        if blocking:
            for _, _, _, selected in lines:
                for unit in selected:
                    unit.reserved.update(days)
                    if status == "Checked-in":
                        unit.status = "Occupied"
                    if occupied and task != "Inspected":
                        unit.status, unit.cleaning = "Cleaning", task
        person = self.select_person(days, force_demo, blocking)
        capacity = sum(t.capacity * q for t, _, q, _ in lines)
        rooms = sum(q for _, _, q, _ in lines)
        guests = min(capacity, rooms + self.rng.choices([0, 1, 2, 3, 4], [23, 55, 15, 6, 1])[0])
        children = min(max(guests - rooms, 0), self.rng.choices([0, 1, 2], [74, 20, 6])[0])
        lead = (self.rng.randint(11, 27) if change == "Approved" else self.rng.choices(
            [self.rng.randint(1, 3), self.rng.randint(4, 12),
             self.rng.randint(13, 32), self.rng.randint(33, 55)], [19, 41, 32, 8])[0])
        if status in ("Cancelled", "Cancellation Requested"):
            lead = max(lead, 3 + max(plan.hours for _, plan, _, _ in lines) // 24)
        created = hotel.utc(date - lead * DAY, dt.time(self.rng.randint(8, 22), self.rng.randrange(60)))
        created = min(created, self.now - dt.timedelta(minutes=self.rng.randint(25, 720)))
        if status in ("Cancelled", "Cancellation Requested"):
            created = min(created, self.now - dt.timedelta(hours=4))
        if recent_pending:
            created = self.now - dt.timedelta(minutes=min(1, self.hold_minutes / 4))
        return Booking(hotel, person, date, end, status, created, lines, guests - children, children, task, change, refund)

    def stays(self, hotel, index):
        today = hotel.today
        output = []

        def reserve(offset, nights, status, **kwargs):
            result = self.reservation(hotel, today + offset * DAY, nights, status, **kwargs)
            if result:
                output.append(result)
            return bool(result)

        for offset, nights, status, options in (
            (-2, 2, "Checked-in", {"force_type": 0}),
            (-1, 2, "Checked-in", {"force_type": 1}),
            (-3, 3, "Checked-out", {"task": "To Clean", "force_type": 0}),
            (-2, 2, "Checked-out", {"task": "Cleaning", "force_type": 1}),
            (-1, 1, "Checked-out", {"task": "Clean", "force_type": 2}),
            (0, 2, "Confirmed", {"force_type": 0, "force_demo": index == 0}),
            (0, 1, "Confirmed", {"force_type": 2}),
            (1, 2, "Confirmed", {"force_type": 1}),
            (3, 2, "Cancellation Requested", {}),
            (5, 2, "Cancelled", {"refund": "Pending", "force_demo": index == 0}),
            (7, 1, "Pending Payment", {"recent_pending": True}),
            (8, 2, "Confirmed", {"change": "Pending", "force_demo": index == 0}),
            (12, 2, "Confirmed", {"change": "Rejected"}),
            (16, 2, "Confirmed", {"change": "Approved", "force_type": 0}),
            (-7, 2, "Cancelled", {"refund": "Processed"}),
            (-4, 1, "No-show", {"force_type": 1}),
        ):
            if status == "Checked-out" and offset + nights == 0 and self.now < hotel.utc(today, dt.time(9, 30)):
                offset -= 1
            reserve(offset, nights, status, **options)

        past = list(range(-138, -1))
        weights = [(1.5 if (today + n * DAY).weekday() in (4, 5) else 1) *
                   (2.25 if n >= -52 else 1) for n in past]
        historical_target = (388, 345, 365)[index] if index < 3 else 148 + index % 5 * 12
        history = 0
        for attempt in range(historical_target * 3):
            offset = self.rng.choices(past, weights)[0]
            duration = min(-offset - 1, self.rng.choices([1, 2, 3, 4, 5, 7], [24, 37, 24, 10, 4, 1])[0])
            status = self.rng.choices(["Checked-out", "Cancelled", "Expired", "No-show"],
                                      [85, 7, 6, 2])[0]
            refund = "Processed" if status == "Cancelled" and self.rng.random() < .86 else None
            history += reserve(offset, duration, status, force_demo=index < 4 and attempt % 45 == 0, refund=refund)
            if history == historical_target:
                break
        for attempt in range(48 if index < 3 else 35):
            offset = self.rng.choices(range(1, 64), [4 if i < 16 else 2 if i < 35 else 1 for i in range(1, 64)])[0]
            nights = self.rng.choices([1, 2, 3, 4, 5], [19, 43, 26, 10, 2])[0]
            status = self.rng.choices(["Confirmed", "Cancelled", "Expired", "Cancellation Requested"], [75, 11, 11, 3])[0]
            refund = self.rng.choice(("Pending", "Processed")) if status == "Cancelled" else None
            reserve(offset, nights, status, force_demo=index < 4 and attempt % 20 == 0, refund=refund)
        return output

    def booking_rows(self, booking):
        self.sequence += 1
        seq = self.sequence
        h, person, status, created = booking.hotel, booking.person, booking.status, booking.created
        confirmed = status in ("Confirmed", "Checked-in", "Checked-out", "Cancellation Requested", "No-show")
        paid = confirmed or booking.refund is not None
        code = "HE-" + secrets.token_hex(8).upper() if paid else None
        expires = created + dt.timedelta(minutes=self.hold_minutes)
        cancellation = h.hours
        line_data = []
        for room_type, plan, qty, units in booking.lines:
            nights = room_type.nights(booking.start, booking.end, plan)
            line_data.append((room_type, plan, qty, units, nights, qty * sum(n["Price"] for n in nights)))
            cancellation = max(cancellation, plan.hours) if plan.refundable and cancellation >= 0 else -1
        subtotal = sum(line[-1] for line in line_data)
        tax = round_rupiah(subtotal * h.tax / 100)
        service = round_rupiah(subtotal * h.service / 100)
        total = subtotal + tax + service + h.extra
        reason = self.rng.choice(CANCELLATIONS) if status in ("Cancelled", "Cancellation Requested") else ""
        arrived = departed = None
        if status in ("Checked-in", "Checked-out"):
            arrival_time = max(h.check_in, dt.time(self.rng.randint(14, 20), self.rng.randrange(60)))
            arrived = h.utc(booking.start, arrival_time)
        if status == "Checked-out":
            if booking.end == h.today:
                departure_time = dt.time(8, self.rng.randint(4, 36))
            else:
                departure_time = min(h.check_out, dt.time(self.rng.randint(8, 12), self.rng.randrange(60)))
            departed = h.utc(booking.end, departure_time)
        note = self.rng.choice(BOOKING_NOTES) if self.rng.random() < .37 else ""
        id_ = self.sql.insert(
            "Bookings", "@booking", UserId=person.id, HotelId=h.id, Code=code, CheckIn=booking.start,
            CheckOut=booking.end, Adults=booking.adults, Children=booking.children, GuestName=person.name,
            Email=person.email, Phone=person.phone, Notes=note, Status=status, Subtotal=subtotal,
            Tax=tax, Service=service, ExtraFee=h.extra, Discount=0, Total=total, CancellationHours=cancellation,
            ExpiresAt=expires, CreatedAt=created, CheckedInAt=arrived, CheckedOutAt=departed,
            CancellationReason=reason, IdentityReference=f"Identitas diverifikasi di meja depan • {code[-6:]}"
            if arrived else None,
        )
        self.sql.audit(h.id, person.id, "BookingCreated", "Booking", id_, created,
                       CheckIn=booking.start.isoformat(), CheckOut=booking.end.isoformat(),
                       Adults=booking.adults, Children=booking.children, Subtotal=subtotal, Tax=tax,
                       Service=service, Total=total)
        first_guest = True
        for room_type, plan, qty, units, nights, line_subtotal in line_data:
            snapshot = Sql(
                f"JSON_OBJECT('RoomTypeId',{literal(room_type.id)},'Name',{literal(room_type.name)},"
                f"'Quantity',{qty},'Capacity',{room_type.capacity},'Nights',CAST({literal(json_value(nights))} AS JSON),"
                f"'Subtotal',{line_subtotal},'RatePlanId',{literal(plan.id)},'RatePlanName',{literal(plan.name)})"
            )
            line_id = self.sql.insert("BookingRooms", "@line", BookingId=id_, RoomTypeId=room_type.id,
                                       Quantity=qty, PriceSnapshot=snapshot)
            for _ in range(qty):
                guest = person.name if first_guest else self.rng.choice(self.people).name
                self.sql.insert("Guests", BookingRoomId=line_id, Name=guest)
                first_guest = False
            if arrived:
                for unit in units:
                    self.sql.insert("RoomAssignments", BookingId=id_, RoomId=unit.id, AssignedAt=arrived)

        self.payment_rows(booking, id_, code, total, paid, cancellation, reason)
        if arrived:
            self.sql.audit(h.id, h.team["FrontDesk"], "CheckIn", "Booking", id_, arrived, identityVerified=True)
        if departed:
            self.sql.audit(h.id, h.team["FrontDesk"], "CheckOut", "Booking", id_, departed, rooms=len(line_data))
            self.checkout_rows(booking, id_, departed)
        if status == "No-show":
            when = h.utc(booking.start + DAY, dt.time(8))
            self.sql.audit(h.id, h.team["FrontDesk"], "NoShow", "Booking", id_, when,
                           reason=self.rng.choice(("Tamu tidak datang sampai meja depan tutup.",
                                                   "Tidak ada konfirmasi kedatangan sampai pagi berikutnya.")))
        if booking.change:
            self.change_rows(booking, id_)
        if status == "Confirmed" and booking.start == h.today + DAY:
            when = max(created + dt.timedelta(minutes=15), h.utc(h.today, dt.time(7)))
            self.sql.insert(
                "Notifications", UserId=person.id, HotelId=h.id,
                Subject=Sql(f"CONCAT('Pengingat check-in #',{literal(id_)})"),
                Body=f"Besok Anda menginap di {h.name}. Kode: {code}. Check-in mulai {h.check_in:%H:%M}.",
                Status="Sent", CreatedAt=when, SentAt=when, Attempts=1,
            )

    def payment_rows(self, booking, id_, code, total, paid, cancellation, reason):
        h, person, status, created = booking.hotel, booking.person, booking.status, booking.created
        minutes = dt.timedelta(minutes=min(self.rng.randint(1, 9), self.hold_minutes / 2))
        paid_at = created + minutes if paid else None
        expires = created + dt.timedelta(minutes=self.hold_minutes)
        has_payment = paid or status == "Pending Payment" or self.rng.random() < .72
        reference = None
        cancel_time = None
        if status in ("Cancelled", "Cancellation Requested"):
            if paid:
                deadline = h.utc(booking.start, h.check_in) - dt.timedelta(hours=cancellation + 1)
                cancel_time = max(paid_at + dt.timedelta(hours=2),
                                  min(deadline, self.now - dt.timedelta(hours=5), paid_at + 3 * DAY))
            else:
                cancel_time = created + minutes
        if has_payment:
            provider = "Manual" if paid and booking.refund is None and self.rng.random() < .22 else "LocalSandbox"
            if provider == "Manual":
                channel = self.rng.choice(("TRF", "EDC", "KAS"))
                reference = f"{channel}/{h.slug[:12].upper()}/{created:%y%m}/{secrets.token_hex(4).upper()}"
            else:
                reference = f"HE-{secrets.token_hex(12)}"
            payment_status = (
                "Refunded" if booking.refund == "Processed" else "Paid" if paid
                else "Pending" if status == "Pending Payment" else "Failed" if status == "Cancelled"
                else self.rng.choice(("Expired", "Expired", "Failed"))
            )
            payment_created = created + dt.timedelta(seconds=min(45, minutes.total_seconds() / 2))
            pid = self.sql.insert("Payments", "@payment", BookingId=id_, Reference=reference,
                                  Provider=provider, Amount=total, Status=payment_status,
                                  CreatedAt=payment_created, PaidAt=paid_at)
            if provider == "Manual":
                manual_reason = {
                    "KAS": "Kas diterima di meja depan.", "EDC": "Pembayaran EDC telah dicocokkan.",
                    "TRF": "Mutasi transfer telah dicocokkan.",
                }[channel]
                self.sql.audit(h.id, h.team["Manager"], "ManualPayment", "Booking", id_, payment_created,
                               reference=reference, reason=manual_reason)
                manual_key = hashlib.sha256(f"{reference}manual".encode()).hexdigest()
                self.sql.insert("PaymentEvents", EventKey=manual_key, PaymentId=pid,
                                Payload=json_value({"reason": manual_reason, "reference": reference}),
                                CreatedAt=paid_at)
            event_at = paid_at or (created + minutes if payment_status == "Failed" else expires)
            if provider == "LocalSandbox" and payment_status != "Pending" and (paid or status != "Cancelled"):
                result = "Paid" if paid else payment_status
                event_key = hashlib.sha256(f"{reference}{result}".encode()).hexdigest()
                self.sql.insert("PaymentEvents", EventKey=event_key, PaymentId=pid,
                                Payload=json_value({"source": provider, "Result": result}),
                                CreatedAt=event_at)
                self.sql.audit(h.id, None, "PaymentWebhook", "Payment", pid, event_at, status=result,
                               reference=reference, amount=total)
            if booking.refund:
                refund_time = cancel_time + dt.timedelta(minutes=self.rng.randint(10, 63))
                settled = min(refund_time + dt.timedelta(hours=self.rng.randint(2, 54)), self.now)
                processed = settled if booking.refund == "Processed" else None
                refund_ref = "RF-" + secrets.token_hex(10)
                rid = self.sql.insert("Refunds", "@refund", PaymentId=pid, Amount=total, Status=booking.refund,
                                      Reference=refund_ref, Reason="Pembatalan memenuhi kebijakan pengembalian dana.",
                                      CreatedAt=refund_time, ProcessedAt=processed)
                if processed:
                    self.sql.audit(h.id, h.team["Manager"], "RefundProcessed", "Refund", rid, processed,
                                   reference=refund_ref, amount=total)
                    self.sql.notify(booking, "Refund selesai", f"Pengembalian dana Rp{total:,} untuk {code} telah diproses.",
                                    processed, self.now)
        if paid:
            self.sql.notify(
                booking, "Pembayaran berhasil • Booking terkonfirmasi",
                f"Kode booking Anda: {code}. {booking.start:%d/%m/%Y} – {booking.end:%d/%m/%Y}. Total Rp{total:,}.",
                paid_at, self.now,
            )
        if cancel_time:
            requested_state = "Cancellation Requested" if paid else "Cancelled"
            self.sql.audit(h.id, person.id, "CancellationRequested", "Booking", id_, cancel_time,
                           reason=reason, status=requested_state)
            self.sql.notify(booking, "Pembaruan pembatalan",
                            f"Permintaan pembatalan di {h.name} telah diterima. {reason}", cancel_time, self.now)
            if paid and status == "Cancelled":
                decided = cancel_time + dt.timedelta(minutes=10)
                self.sql.audit(h.id, h.team["Manager"], "CancellationDecision", "Booking", id_, decided,
                               Approve=True, reason=reason)
                self.sql.notify(booking, "Keputusan pembatalan",
                                f"Pembatalan {code} disetujui. Pengembalian dana dicatat terpisah.",
                                decided, self.now)
        if status == "Expired":
            self.sql.audit(h.id, None, "BookingExpired", "Booking", id_, expires)
            if self.rng.random() < .86:
                self.sql.notify(booking, "Pembayaran kedaluwarsa",
                                f"Batas pembayaran reservasi di {h.name} telah lewat. Inventaris telah dilepas.",
                                expires, self.now)

    def checkout_rows(self, booking, id_, departed):
        h = booking.hotel
        states = ("To Clean", "Cleaning", "Clean", "Inspected")
        current = states.index(booking.task_status)
        for _, _, _, units in booking.lines:
            for unit in units:
                assigned = self.rng.choice(h.team["HousekeepingTeam"])
                steps = [departed + dt.timedelta(minutes=min(n, (self.now - departed).total_seconds() / 60))
                         for n in (0, 15, 46, 68)]
                notes = {"To Clean": "Pembersihan setelah check-out",
                         "Cleaning": "Penggantian linen dan pembersihan kamar mandi sedang berlangsung.",
                         "Clean": "Linen sudah diganti. Menunggu pemeriksaan perlengkapan dan minibar."}
                task_id = self.sql.insert(
                    "HousekeepingTasks", "@task", HotelId=h.id, RoomId=unit.id,
                    AssignedTo=assigned if current else None, Status=booking.task_status,
                    Notes=notes.get(booking.task_status) or self.rng.choice(HOUSEKEEPING_NOTES),
                    CreatedAt=departed, UpdatedAt=steps[current],
                )
                for step in range(1, current + 1):
                    self.sql.audit(h.id, assigned, "HousekeepingUpdated", "HousekeepingTask", task_id,
                                   steps[step], Status=states[step], roomNumber=unit.number)
        if booking.task_status == "Inspected" and self.rng.random() < .42:
            rating = self.rng.choices((5, 4, 3, 2), (54, 32, 12, 2))[0]
            reviewed = min(departed + dt.timedelta(hours=self.rng.randint(8, 146)), self.now)
            self.sql.insert("Reviews", BookingId=id_, UserId=booking.person.id, HotelId=h.id, Rating=rating,
                            Comment=self.review_text(rating), CreatedAt=reviewed)

    def review_text(self, rating):
        while True:
            comment = self.rng.choice(REVIEW_OPENERS[rating])
            if self.rng.random() < .84:
                comment += " " + self.rng.choice(REVIEW_DETAILS)
            if self.rng.random() < .75:
                comment += " " + self.rng.choice(REVIEW_CLOSERS if rating == 5 else REVIEW_CAVEATS)
            if comment not in self.review_comments:
                self.review_comments.add(comment)
                return comment

    def change_rows(self, booking, id_):
        h = booking.hotel
        status = booking.change
        duration = booking.end - booking.start
        proposal = booking.start if status == "Approved" else booking.start + 7 * DAY
        reason = self.rng.choice(CHANGE_REASONS)
        when = min(self.now - dt.timedelta(hours=3), booking.created + dt.timedelta(days=1, hours=2))
        decided = None if status == "Pending" else min(when + dt.timedelta(hours=2), self.now)
        decision_reason = {
            "Approved": "Inventaris tersedia dan total pembayaran tetap sama.",
            "Rejected": "Tamu menghubungi hotel dan memilih mempertahankan tanggal semula.",
        }.get(status)
        items = ",".join(
            f"JSON_OBJECT('RoomTypeId',{room_type.id.expression},'Quantity',{qty},'RatePlanId',{plan.id.expression})"
            for room_type, plan, qty, _ in booking.lines
        )
        payload = Sql(
            f"JSON_OBJECT('CheckIn',{literal(proposal.isoformat() + 'T00:00:00')},"
            f"'CheckOut',{literal((proposal + duration).isoformat() + 'T00:00:00')},"
            f"'Items',JSON_ARRAY({items}),'Reason',{literal(reason)})"
        )
        self.sql.insert("BookingChangeRequests", BookingId=id_, ProposedData=payload, Reason=reason,
                        Status=status, DecisionReason=decision_reason, CreatedAt=when, DecidedAt=decided,
                        DecidedBy=h.team["Manager"] if decided else None)
        self.sql.audit(h.id, booking.person.id, "BookingChangeRequested", "Booking", id_, when, reason=reason,
                       previousCheckIn=(booking.start - 7 * DAY).isoformat() if status == "Approved"
                       else booking.start.isoformat())
        if decided:
            self.sql.audit(h.id, h.team["Manager"], "BookingChangeDecision", "Booking", id_, decided,
                           status=status, reason=decision_reason)
            self.sql.notify(booking, "Keputusan perubahan reservasi",
                            f"Permintaan perubahan di {h.name} telah ditinjau. {decision_reason}", decided, self.now)

    def load_original(self, data):
        for i, row in enumerate(data):
            (name, slug, timezone, check_in, check_out, hours, tax, service, extra, state,
             raw_types, raw_staff) = row
            offset = {"Asia/Jakarta": 7, "Asia/Makassar": 8}[timezone]
            hotel = Hotel(Sql(f"@h{i}"), name, slug, offset, dt.time.fromisoformat(check_in),
                          dt.time.fromisoformat(check_out), int(hours), Decimal(tax), Decimal(service),
                          int(extra), (self.now + dt.timedelta(hours=offset)).date(), state)
            for j, (source_id, name, capacity, base, weekend, calendar) in enumerate(raw_types):
                room_type = RoomType(Sql(f"@t{i}_{j}"), name, capacity, int(base), int(weekend or base))
                for date, price in calendar:
                    room_type.calendar[dt.date.fromisoformat(date)] = int(price)
                self.sql.lines.append(f"SET {room_type.id.expression}={source_id};")
                hotel.types.append(room_type)
            if len(hotel.types) != 2:
                raise RuntimeError(f"The legacy demo room types for {slug} have changed.")
            hotel.initial_types = len(hotel.types)
            self.add_staff(hotel, i, {role: Sql(str(id_)) for role, id_ in raw_staff})
            self.add_inventory(hotel, i, (995000, 1105000, 885000)[i])
            yield hotel

    def new_property(self, index, prop):
        status = prop.status
        timezone = "Asia/Makassar" if prop.utc_offset == 8 else "Asia/Jakarta"
        check_in = dt.time(15 if index % 3 == 1 else 14)
        check_out = dt.time(11 if index % 4 == 1 else 12)
        hours = (24, 48, 24, 24, 36)[index % 5]
        tax = Decimal(10)
        service = Decimal((5, 6, 7, 5, 4)[index % 5])
        fee = 17500 if index % 4 == 0 else 0
        today = (self.now + dt.timedelta(hours=prop.utc_offset)).date()
        cover = COVER_PHOTOS.get(index, BUILDING_PHOTOS[(index - 1) % len(BUILDING_PHOTOS)])
        photos = gallery((cover,
                          ROOM_PHOTOS[index % len(ROOM_PHOTOS)],
                          BUILDING_PHOTOS[(index + 2) % len(BUILDING_PHOTOS)]), 1600)
        policies = (f"Check-in mulai {check_in:%H:%M} dan check-out sampai {check_out:%H:%M}. "
                    f"Pembatalan tarif fleksibel mengikuti batas minimal {hours} jam sebelum check-in. "
                    "Kamar bebas asap rokok. Hubungi meja depan jika tiba setelah pukul 22.00.")
        id_ = self.sql.insert("Hotels", f"@h{index}", Name=prop.name, Slug=prop.slug, City=prop.city, Address=prop.address,
                              Description=prop.description, Phone=f"+62 000 441 {6910 + index}",
                              Email=f"reservasi@{prop.slug}.hotelease.test", Status=status,
                              Facilities=prop.facilities, Photos=photos, Policies=policies, Timezone=timezone,
                              CheckInTime=f"{check_in:%H:%M}", CheckOutTime=f"{check_out:%H:%M}",
                              CancellationHours=hours, TaxPercent=tax, ServicePercent=service, ExtraFee=fee,
                              Latitude=Decimal(prop.latitude), Longitude=Decimal(prop.longitude))
        hotel = Hotel(id_, prop.name, prop.slug, prop.utc_offset, check_in, check_out, hours, tax, service,
                      fee, today, status)
        self.add_staff(hotel, index, {})
        manager = "@main_manager" if index not in (5, 10) else "@other_manager"
        self.sql.insert("HotelUsers", UserId=Sql(manager), HotelId=id_, Role="Manager", Active=True)
        if status == "Active" and index in (3, 4, 6, 7):
            for user, role in (("@front", "FrontDesk"), ("@cleaner", "Housekeeping")):
                self.sql.insert("HotelUsers", UserId=Sql(user), HotelId=id_, Role=role, Active=True)
        self.add_inventory(hotel, index, prop.base, moderate=status != "Active")
        created = self.now - (214 + index) * DAY if status == "Active" else self.now - (21 + index) * DAY
        self.sql.audit(id_, hotel.team["Manager"], "HotelCreated", "Hotel", id_, created, slug=prop.slug)
        if status != "Draft":
            submitted = created + 2 * DAY
            self.sql.audit(id_, hotel.team["Manager"], "HotelSubmitted", "Hotel", id_, submitted)
            if status != "Pending Review":
                reason = {"Active": "Profil, kebijakan, dan inventaris awal telah diperiksa.",
                          "Rejected": "Mohon lengkapi dokumen izin sebelum pengajuan berikutnya.",
                          "Suspended": "Publikasi ditangguhkan selama renovasi koridor utama."}[status]
                self.sql.audit(id_, self.admin, "HotelModerated", "Hotel", id_, submitted + 2 * DAY,
                               before="Pending Review" if status != "Suspended" else "Active", after=status,
                               reason=reason)
        return hotel


def original_data():
    ids = ",".join(map(literal, ORIGINAL_HOTELS))
    result = mysql(f"""
        SELECT JSON_ARRAY(h.Name,h.Slug,h.Timezone,h.CheckInTime,h.CheckOutTime,h.CancellationHours,
          h.TaxPercent,h.ServicePercent,h.ExtraFee,h.Status,
          (SELECT JSON_ARRAYAGG(JSON_ARRAY(t.Id,t.Name,t.Capacity,t.BasePrice,t.WeekendPrice,
            COALESCE((SELECT JSON_ARRAYAGG(JSON_ARRAY(r.StayDate,r.Price))
             FROM RateCalendar r WHERE r.RoomTypeId=t.Id),JSON_ARRAY())))
           FROM RoomTypes t WHERE t.HotelId=h.Id),
          (SELECT JSON_ARRAYAGG(JSON_ARRAY(hu.Role,hu.UserId)) FROM HotelUsers hu
           JOIN Users u ON u.Id=hu.UserId
           WHERE hu.HotelId=h.Id AND hu.Active=TRUE AND u.Active=TRUE AND u.Email IN (
             'manager@hotelease.test','othermanager@hotelease.test',
             'frontdesk@hotelease.test','housekeeping@hotelease.test')))
        FROM Hotels h WHERE h.Slug IN ({ids}) ORDER BY FIELD(h.Slug,{ids});
    """)
    if len(result) != len(ORIGINAL_HOTELS):
        raise RuntimeError("Expected the three original demo hotels.")
    rows = [json.loads(row) for row in result]
    for row in rows:
        if row[9] != "Active":
            raise RuntimeError("The three original demo hotels must be active.")
        row[10] = sorted(row[10], key=lambda item: item[0])
    return rows


def start_import():
    env = subprocess.check_output(
        ["docker", "compose", "exec", "-T", "backend", "printenv", "ASPNETCORE_ENVIRONMENT",
         "Payment__Provider", "Mail__Host"], cwd=ROOT, text=True,
    ).splitlines()
    if env != ["Development", "LocalSandbox", "mailpit"]:
        raise RuntimeError("Import requires the local Development stack with LocalSandbox and Mailpit.")
    marker = (f"Action='OperationsSeedImported' AND EntityType='SeedBatch' AND "
              f"JSON_UNQUOTE(JSON_EXTRACT(Detail,'$.batch'))={literal(BATCH)}")
    if mysql(f"SELECT EXISTS(SELECT 1 FROM AuditLogs WHERE {marker});") == ["1"]:
        print(f"{BATCH} is already present. No rows inserted.")
        return
    now, hold = mysql("SELECT UTC_TIMESTAMP(),SettingValue FROM Settings WHERE SettingKey='HoldMinutes';")[0].split("\t")
    data = original_data()
    dataset = Dataset(dt.datetime.fromisoformat(now), int(hold))
    sql = dataset.sql
    account_names = {
        "@admin": "admin", "@main_manager": "manager", "@other_manager": "othermanager",
        "@front": "frontdesk", "@cleaner": "housekeeping", "@demo": "customer",
    }
    original_slugs = ",".join(map(literal, ORIGINAL_HOTELS))
    account_emails = ",".join(literal(f"{name}@hotelease.test") for name in account_names.values())
    sql.lines.extend((
        "SET SESSION time_zone='+00:00';",
        "CREATE TEMPORARY TABLE operations_guard (id INT NOT NULL CHECK (id=1));",
        f"INSERT INTO operations_guard VALUES (GET_LOCK('{BATCH}',10));",
        "START TRANSACTION;",
        f"SELECT Id FROM Hotels WHERE Slug IN ({original_slugs}) ORDER BY Id FOR UPDATE;",
        f"INSERT INTO operations_guard VALUES (NOT EXISTS(SELECT 1 FROM AuditLogs WHERE {marker}));",
        f"INSERT INTO operations_guard VALUES ((SELECT COUNT(*) FROM Hotels WHERE Status='Active' "
        f"AND Slug IN ({original_slugs}))={len(ORIGINAL_HOTELS)});",
        f"INSERT INTO operations_guard VALUES ((SELECT COUNT(*) FROM Users WHERE Active=TRUE "
        f"AND Email IN ({account_emails}))={len(account_names)});",
    ))
    for i, slug in enumerate(ORIGINAL_HOTELS):
        sql.lines.append(f"SET @h{i}=(SELECT Id FROM Hotels WHERE Slug={literal(slug)});")
    for ref, name in account_names.items():
        sql.lines.append(f"SET {ref}=(SELECT Id FROM Users WHERE Email={literal(name + '@hotelease.test')});")
    dataset.admin = Sql("@admin")
    name, email, phone = json.loads(mysql(
        "SELECT JSON_ARRAY(Name,Email,Phone) FROM Users WHERE Email='customer@hotelease.test';")[0])
    dataset.demo_customer = Person(Sql("@demo"), name, email, phone)
    dataset.customers()
    hotels = list(dataset.load_original(data))
    hotels.extend(dataset.new_property(i, prop) for i, prop in enumerate(PROPERTIES, len(hotels)))
    stays = []
    for i, hotel in enumerate(hotels):
        if hotel.status == "Active":
            stays.extend(dataset.stays(hotel, i))
        dataset.insert_units(hotel)
    for booking in sorted(stays, key=lambda item: item.created):
        dataset.booking_rows(booking)
    sql.audit(None, dataset.admin, "OperationsSeedImported", "SeedBatch", 0, dataset.now,
              batch=BATCH, rows=dict(sql.count))
    sql.lines.extend(("COMMIT;", f"DO RELEASE_LOCK('{BATCH}');"))
    print(f"Importing {len(stays):,} reservations for {len(hotels)} properties...", flush=True)
    mysql("\n".join(sql.lines))
    for table, count in sorted(sql.count.items()):
        print(f"{table:24} {count:>6,}")
    print(f"{'Total':24} {sum(sql.count.values()):>6,}")


if __name__ == "__main__":
    start_import()
