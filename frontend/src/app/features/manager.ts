import { Component, inject, signal, OnDestroy } from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule } from "@angular/forms";
import { ActivatedRoute, Router, RouterLink } from "@angular/router";
import { Api, Auth, isoDay, money, photos, query } from "../core/api";
import { Icon, Badge, Editor, Field } from "../core/ui";
import { Table, Column } from "../core/table";
import { HotelContext } from "./workspace";
@Component({
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, Icon, Badge, Editor, Table],
  template: `<div class="manager-page">
    <div class="section-head page-heading">
      <div>
        <span class="eyebrow">{{
          section === "dashboard"
            ? "SELAMAT DATANG KEMBALI, " + firstName.toUpperCase()
            : "WORKSPACE HOTEL"
        }}</span>
        <h1>{{ title }}</h1>
        <p class="muted">{{ subtitle }}</p>
      </div>
      <div class="button-row">
        @if (section === "hotel/profile") {
          <button class="btn secondary" (click)="createHotel()">
            + Properti baru</button
          ><button class="btn" (click)="editHotel()">Edit profil</button>
        }
        @if (section === "room-types") {
          <button class="btn secondary" (click)="editRoom()">
            + Unit kamar</button
          ><button class="btn" (click)="editType()">+ Tipe kamar</button>
        }
        @if (section === "rates") {
          <button class="btn secondary" (click)="editPlan()">+ Rate plan</button
          ><button class="btn" (click)="editRate()">+ Tarif periode</button>
        }
        @if (section === "staff") {
          <button class="btn" (click)="editStaff()">+ Undang anggota</button>
        }
        @if (section === "bookings") {
          <button class="btn" (click)="manualBooking()">
            + Reservasi langsung
          </button>
        }
        @if (section === "dashboard") {
          <span class="date-chip"
            ><he-icon name="calendar" />{{
              today | date: "EEEE, dd MMM yyyy"
            }}</span
          >
        }
      </div>
    </div>
    @if (loading()) {
      <div class="empty">
        <div class="spinner"></div>
        <p>Memuat data operasional…</p>
      </div>
    } @else {
      @switch (section) {
        @case ("dashboard") {
          <div class="dashboard-welcome">
            <div>
              <span class="eyebrow light">SETIAP DETAIL, DALAM KENDALI</span>
              <h2>Siap menyambut<br />cerita baru hari ini?</h2>
              <p>Pantau hotel Anda dan pastikan setiap tamu merasa nyaman.</p>
              <a routerLink="/manage/bookings" class="btn cream"
                >Lihat reservasi <he-icon name="arrow"
              /></a>
            </div>
            <div class="welcome-illustration">
              <he-icon name="building" /><span>{{ hotel?.name }}</span>
            </div>
          </div>
          <div class="stat-grid">
            <article class="stat-card">
              <div class="stat-top">
                <span>Kedatangan hari ini</span><he-icon name="calendar" />
              </div>
              <strong>{{ dashboard()?.arrivals || 0 }}</strong
              ><small>Tamu yang dijadwalkan datang</small>
            </article>
            <article class="stat-card">
              <div class="stat-top">
                <span>Keberangkatan hari ini</span><he-icon name="arrow" />
              </div>
              <strong>{{ dashboard()?.departures || 0 }}</strong
              ><small>Reservasi menunggu check-out</small>
            </article>
            <article class="stat-card">
              <div class="stat-top">
                <span>Kamar terisi</span><he-icon name="bed" />
              </div>
              <strong>{{ dashboard()?.occupied || 0 }}</strong
              ><small>Okupansi fisik saat ini</small>
            </article>
            <article class="stat-card">
              <div class="stat-top">
                <span>Kamar siap</span><he-icon name="check" />
              </div>
              <strong>{{ dashboard()?.ready || 0 }}</strong
              ><small>Sudah bersih dan lolos inspeksi</small>
            </article>
          </div>
          <div class="dashboard-bottom">
            <section class="card">
              <div class="section-head">
                <h2>Aktivitas operasional</h2>
                <span class="live-dot"></span>
              </div>
              <div class="operation-link">
                <span class="operation-icon"><he-icon name="clean" /></span>
                <div>
                  <strong
                    >{{ dashboard()?.cleaning || 0 }} tugas housekeeping
                    terbuka</strong
                  >
                  <p class="muted">
                    Pastikan kamar siap menyambut tamu berikutnya.
                  </p>
                </div>
                <a routerLink="/manage/housekeeping" class="round-arrow"
                  ><he-icon name="arrow"
                /></a>
              </div>
              <div class="operation-link">
                <span class="operation-icon"><he-icon name="calendar" /></span>
                <div>
                  <strong>Reservasi & front desk</strong>
                  <p class="muted">
                    Cari booking, verifikasi tamu, dan proses kedatangan.
                  </p>
                </div>
                <a routerLink="/manage/bookings" class="round-arrow"
                  ><he-icon name="arrow"
                /></a>
              </div>
              @for (activity of dashboard()?.activities; track $index) {
                <div class="activity-item">
                  <span
                    >{{ activityLabel(activity.action) }} #{{
                      activity.entityId
                    }}</span
                  ><small>{{
                    activity.createdAt + "Z" | date: "dd MMM, HH:mm"
                  }}</small>
                </div>
              }
            </section>
            <section class="card quick-note">
              <span class="eyebrow">PENGINGAT HARI INI</span>
              <h2>Pelayanan baik dimulai dari kesiapan.</h2>
              <p>
                Check-in mulai {{ hotel?.checkInTime || "14:00" }} · Check-out
                {{ hotel?.checkOutTime || "12:00" }}.
              </p>
              <p class="muted">
                Zona waktu hotel: {{ hotel?.timezone || "Asia/Jakarta" }}.
              </p>
              <a routerLink="/manage/availability" class="text-link"
                >Periksa ketersediaan →</a
              >
            </section>
          </div>
        }
        @case ("hotel/profile") {
          @if (hotel) {
            <section class="property-card card">
              <img [src]="photo(hotel.photos)[0]" [alt]="hotel.name" />
              <div>
                <he-badge [status]="hotel.status" />
                <h2>{{ hotel.name }}</h2>
                <p class="muted">{{ hotel.address }} · {{ hotel.city }}</p>
                <p>{{ hotel.description }}</p>
                <p>{{ hotel.phone }} · {{ hotel.email }}</p>
                <div class="facility-pills">
                  @for (f of hotel.facilities.split(","); track f) {
                    <span>{{ f }}</span>
                  }
                </div>
                @if (["Draft", "Rejected"].includes(hotel.status)) {
                  <button
                    class="btn"
                    (click)="submitHotel()"
                    [disabled]="api.busy()"
                  >
                    Ajukan peninjauan hotel
                  </button>
                }
              </div>
            </section>
            <div class="profile-grid">
              <section class="card">
                <h2>Kebijakan & biaya</h2>
                <p class="prose">{{ hotel.policies }}</p>
                <p>
                  Check-in {{ hotel.checkInTime }} · Check-out
                  {{ hotel.checkOutTime }}
                </p>
                <p>Zona waktu: {{ hotel.timezone }}</p>
                <p>
                  Pajak {{ hotel.taxPercent }}% · Layanan
                  {{ hotel.servicePercent }}% · Biaya tambahan
                  {{ money(hotel.extraFee) }}
                </p>
                <p>
                  Pembatalan gratis hingga {{ hotel.cancellationHours }} jam
                  sebelum check-in.
                </p>
              </section>
              <section class="card">
                <h2>Galeri foto</h2>
                <p class="muted">
                  Unggah foto, lalu atur urutannya pada Edit profil. Baris
                  pertama menjadi sampul.
                </p>
                <input
                  type="file"
                  accept="image/jpeg,image/png,image/webp"
                  (change)="upload($event)"
                />
                <div class="photo-thumbs">
                  @for (p of photo(hotel.photos); track p) {
                    <div>
                      <img [src]="p" alt="Galeri hotel" /><button
                        class="text-btn"
                        (click)="removePhoto(p)"
                      >
                        Hapus dari galeri
                      </button>
                    </div>
                  }
                </div>
              </section>
            </div>
          }
        }
        @case ("room-types") {
          <input
            id="room-type-photo"
            type="file"
            accept="image/jpeg,image/png,image/webp"
            hidden
            (change)="uploadRoomPhoto($event)"
          />
          <div class="tabs">
            <button
              [class.active]="roomTab === 'types'"
              (click)="roomTab = 'types'"
            >
              Tipe kamar</button
            ><button
              [class.active]="roomTab === 'rooms'"
              (click)="roomTab = 'rooms'"
            >
              Unit fisik
            </button>
          </div>
          <section class="card table-card">
            @if (roomTab === "types") {
              <he-table
                [rows]="types()"
                [columns]="typeColumns"
                [actions]="typeActions"
                (action)="typeAction($event)"
              />
            } @else {
              <he-table
                [rows]="rows()"
                [columns]="roomColumns"
                [actions]="editActions"
                (action)="editRoom($event.row)"
              />
            }
          </section>
        }
        @case ("reports") {
          <form class="toolbar" (ngSubmit)="load()">
            <label
              >Dari<input
                type="date"
                name="start"
                [(ngModel)]="start"
                required /></label
            ><label
              >Sampai<input
                type="date"
                name="end"
                [(ngModel)]="end"
                required /></label
            ><button class="btn secondary">Tampilkan</button
            ><button type="button" class="btn" (click)="exportReport()">
              Unduh CSV
            </button>
          </form>
          @if (report(); as r) {
            <div class="stat-grid">
              <article class="stat-card">
                <span>Dana diterima</span
                ><strong class="money-stat">{{
                  money(r.grossCollected)
                }}</strong
                ><small>Berdasarkan tanggal pembayaran (UTC)</small>
              </article>
              <article class="stat-card">
                <span>Refund diproses</span
                ><strong class="money-stat">{{ money(r.refunds) }}</strong
                ><small>Berdasarkan tanggal refund (UTC)</small>
              </article>
              <article class="stat-card">
                <span>Pendapatan bersih</span
                ><strong class="money-stat">{{ money(r.netCollected) }}</strong
                ><small>Dana diterima dikurangi refund</small>
              </article>
              <article class="stat-card">
                <span>Okupansi periode</span><strong>{{ r.occupancy }}%</strong
                ><small
                  >{{ r.roomNightsSold }} / {{ r.availableRoomNights }} room
                  nights</small
                >
              </article>
            </div>
            <section class="card">
              <div class="section-head">
                <h2>Pembayaran per hari</h2>
                <span class="muted">{{ start }} — {{ end }}</span>
              </div>
              @if (r.daily.length) {
                <div class="bar-chart">
                  @for (day of r.daily; track day.date) {
                    <div>
                      <span>{{ day.date | date: "dd MMM" }}</span>
                      <div class="bar-track">
                        <div [style.width.%]="barWidth(day.amount)"></div>
                      </div>
                      <strong>{{ money(day.amount) }}</strong>
                    </div>
                  }
                </div>
              } @else {
                <div class="empty">
                  <p>Belum ada pembayaran pada periode ini.</p>
                </div>
              }
            </section>
            <div class="profile-grid">
              <section class="card table-card">
                <h2>Komposisi transaksi</h2>
                <he-table
                  [rows]="r.payments"
                  [columns]="paymentSummaryColumns"
                />
              </section>
              <section class="card table-card">
                <h2>Status reservasi</h2>
                <he-table [rows]="r.statuses" [columns]="statusColumns" />
              </section>
            </div>
            <section class="card table-card">
              <h2>Performa tipe kamar</h2>
              <he-table
                [rows]="r.roomTypes"
                [columns]="roomPerformanceColumns"
              />
            </section>
            <section class="card">
              <h3>Definisi laporan</h3>
              <p class="muted">
                Room nights terisi dihitung dari reservasi Checked-in /
                Checked-out dalam tanggal menginap. Inventaris pembagi mengikuti
                riwayat unit yang dapat dijual per tanggal lokal hotel.
                Transaksi keuangan menggunakan waktu UTC. Harga kamar, pajak,
                dan layanan tercatat terpisah.
              </p>
              <he-table [rows]="r.components" [columns]="componentColumns" />
            </section>
          }
        }
        @case ("availability") {
          <form class="toolbar" (ngSubmit)="load()">
            <label
              >Dari<input
                type="date"
                name="start"
                [(ngModel)]="start"
                required /></label
            ><label
              >Sampai (eksklusif)<input
                type="date"
                name="end"
                [(ngModel)]="end"
                required /></label
            ><button class="btn">Periksa</button>
          </form>
          <section class="card table-card">
            <he-table [rows]="rows()" [columns]="availabilityColumns" />
          </section>
        }
        @case ("rates") {
          <section class="card table-card">
            <h2>Rate plan & kebijakan</h2>
            <he-table
              [rows]="plans()"
              [columns]="planColumns"
              [actions]="editActions"
              (action)="editPlan($event.row)"
            />
          </section>
          <section class="card table-card">
            <h2>Tarif per tanggal</h2>
            <he-table [rows]="rows()" [columns]="columns" />
          </section>
        }
        @case ("payments") {
          <section class="card table-card">
            <div class="card-title">
              <h2>Transaksi pembayaran</h2>
              <button class="text-btn" (click)="load()">Perbarui</button>
            </div>
            <he-table
              [rows]="rows()"
              [columns]="paymentColumns"
              [actions]="reconcileActions"
              (action)="reconcile($event.row)"
            />
          </section>
          <section class="card table-card">
            <h2>Antrean refund</h2>
            <he-table
              [rows]="refunds()"
              [columns]="refundColumns"
              [actions]="refundActions"
              (action)="processRefund($event.row)"
            />
          </section>
        }
        @default {
          @if (section === "bookings" || section === "check-in") {
            <form class="toolbar" (ngSubmit)="load()">
              <label class="grow"
                >Cari reservasi<input
                  name="search"
                  [(ngModel)]="search"
                  placeholder="Kode booking, nama tamu, atau ID" /></label
              ><label
                >Status<select name="status" [(ngModel)]="status">
                  <option value="">Semua status</option>
                  @for (s of bookingStatuses; track s) {
                    <option>{{ s }}</option>
                  }
                </select></label
              ><label
                >Kedatangan<input
                  type="date"
                  name="arrival"
                  [(ngModel)]="arrival" /></label
              ><label
                >Keberangkatan<input
                  type="date"
                  name="departure"
                  [(ngModel)]="departure" /></label
              ><button class="btn">Cari</button>
            </form>
          }
          <section class="card table-card">
            <he-table
              [rows]="rows()"
              [columns]="columns"
              [actions]="actions"
              (action)="rowAction($event)"
            />
          </section>
        }
      }
    }
    @if (editor()) {
      <he-editor
        [title]="editor()!.title"
        [fields]="editor()!.fields"
        [model]="editor()!.model"
        [busy]="api.busy()"
        (close)="editor.set(null)"
        (save)="saveEditor($event)"
      />
    }
  </div>`,
})
export class ManagerPage implements OnDestroy {
  api = inject(Api);
  auth = inject(Auth);
  ctx = inject(HotelContext);
  route = inject(ActivatedRoute);
  router = inject(Router);
  section = "dashboard";
  loading = signal(true);
  rows = signal<any[]>([]);
  types = signal<any[]>([]);
  plans = signal<any[]>([]);
  refunds = signal<any[]>([]);
  dashboard = signal<any>(null);
  report = signal<any>(null);
  hotel: any;
  editor = signal<{
    title: string;
    model: any;
    fields: Field[];
    save: (v: any) => Promise<void>;
  } | null>(null);
  today = isoDay();
  start = isoDay(-30);
  end = isoDay();
  search = "";
  status = "";
  arrival = "";
  departure = "";
  roomTab = "types";
  money = money;
  photo = photos;
  editActions = [{ key: "edit", label: "Edit" }];
  reconcileActions = [{ key: "reconcile", label: "Rekonsiliasi" }];
  refundActions = [{ key: "refund", label: "Proses refund" }];
  bookingStatuses = [
    "Pending Payment",
    "Confirmed",
    "Checked-in",
    "Checked-out",
    "Cancellation Requested",
    "Cancelled",
    "Expired",
    "No-show",
  ];
  typeColumns: Column[] = [
    { key: "name", label: "Tipe kamar" },
    { key: "capacity", label: "Kapasitas" },
    { key: "size", label: "Luas (m²)" },
    { key: "basePrice", label: "Harga dasar", type: "money" },
    { key: "weekendPrice", label: "Akhir pekan", type: "money" },
  ];
  roomColumns: Column[] = [
    { key: "number", label: "Nomor kamar" },
    { key: "roomTypeName", label: "Tipe kamar" },
    { key: "status", label: "Status unit", type: "status" },
    { key: "housekeepingStatus", label: "Kebersihan", type: "status" },
  ];
  bookingColumns: Column[] = [
    { key: "code", label: "Kode booking" },
    { key: "guestName", label: "Nama tamu" },
    { key: "checkIn", label: "Check-in", type: "date" },
    { key: "checkOut", label: "Check-out", type: "date" },
    { key: "total", label: "Total", type: "money" },
    { key: "status", label: "Status", type: "status" },
  ];
  paymentColumns: Column[] = [
    { key: "reference", label: "Referensi" },
    { key: "code", label: "Booking" },
    { key: "provider", label: "Metode" },
    { key: "amount", label: "Nominal", type: "money" },
    { key: "status", label: "Status", type: "status" },
  ];
  refundColumns: Column[] = [
    { key: "reference", label: "Referensi" },
    { key: "code", label: "Booking" },
    { key: "amount", label: "Nominal", type: "money" },
    { key: "status", label: "Status", type: "status" },
  ];
  availabilityColumns: Column[] = [
    { key: "name", label: "Tipe kamar" },
    { key: "date", label: "Tanggal", type: "date" },
    { key: "available", label: "Kamar dapat dijual" },
  ];
  paymentSummaryColumns: Column[] = [
    { key: "provider", label: "Metode" },
    { key: "status", label: "Status", type: "status" },
    { key: "count", label: "Jumlah" },
    { key: "amount", label: "Nominal", type: "money" },
  ];
  statusColumns: Column[] = [
    { key: "status", label: "Status", type: "status" },
    { key: "count", label: "Jumlah" },
  ];
  roomPerformanceColumns: Column[] = [
    { key: "name", label: "Tipe kamar" },
    { key: "roomNights", label: "Room nights terisi" },
    { key: "revenue", label: "Pendapatan kamar", type: "money" },
  ];
  componentColumns: Column[] = [
    { key: "subtotal", label: "Kamar", type: "money" },
    { key: "tax", label: "Pajak", type: "money" },
    { key: "service", label: "Layanan", type: "money" },
    { key: "extraFee", label: "Biaya tambahan", type: "money" },
  ];
  activityLabel(action: string) {
    return (
      (
        {
          BookingCreated: "Reservasi baru",
          PaymentWebhook: "Status pembayaran diperbarui",
          CancellationRequested: "Permintaan pembatalan",
          CheckIn: "Tamu check-in",
          CheckOut: "Tamu check-out",
          HousekeepingUpdated: "Status housekeeping diperbarui",
        } as Record<string, string>
      )[action] || action
    );
  }
  onHotel = () => void this.load();
  constructor() {
    this.ctx.listeners.add(this.onHotel);
    this.route.url.subscribe((segments) => {
      const p = segments.map((x) => x.path).join("/");
      this.section =
        p.startsWith("hotel/") || p === "settings"
          ? "hotel/profile"
          : p === "rooms"
            ? "room-types"
            : p === "check-out"
              ? "check-in"
              : p || "dashboard";
      if (p === "rooms") this.roomTab = "rooms";
      if (this.section === "availability") {
        this.start = isoDay();
        this.end = isoDay(7);
      } else {
        this.start = isoDay(-30);
        this.end = isoDay();
      }
      void this.load();
    });
  }
  ngOnDestroy() {
    this.ctx.listeners.delete(this.onHotel);
  }
  get firstName() {
    return this.auth.user()?.name.split(" ")[0] || "";
  }
  get title() {
    return (
      (
        {
          dashboard: "Hotel Anda, sekilas.",
          bookings: "Kelola reservasi.",
          "check-in": "Sambut & antar tamu.",
          "hotel/profile": "Identitas properti Anda.",
          "room-types": "Ruang untuk setiap tamu.",
          rates: "Atur harga dengan leluasa.",
          availability: "Ketersediaan per malam.",
          housekeeping: "Setiap kamar, siap kembali.",
          guests: "Kenali tamu Anda.",
          payments: "Setiap transaksi, tercatat.",
          reports: "Cerita di balik angka.",
          staff: "Tim yang membuat perbedaan.",
        } as Record<string, string>
      )[this.section] || "Workspace hotel"
    );
  }
  get subtitle() {
    return this.section === "dashboard"
      ? "Ringkasan operasional terkini untuk properti Anda."
      : "Kelola data " +
          (this.hotel?.name || "properti Anda") +
          " dengan satu sumber informasi.";
  }
  path() {
    return "/manage/hotels/" + this.ctx.selected();
  }
  async load() {
    await this.ctx.ready;
    this.loading.set(true);
    await this.api.action(async () => {
      const base = this.path();
      this.hotel = this.ctx.hotels().find((h) => h.id === this.ctx.selected());
      switch (this.section) {
        case "dashboard":
          this.dashboard.set(await this.api.get(base + "/dashboard"));
          break;
        case "hotel/profile":
          this.hotel = await this.api.get(base);
          break;
        case "room-types":
          this.types.set(await this.api.get(base + "/room-types"));
          this.rows.set(await this.api.get(base + "/rooms"));
          break;
        case "reports":
          this.report.set(
            await this.api.get(
              base + "/report?" + query({ start: this.start, end: this.end }),
            ),
          );
          break;
        case "availability":
          this.rows.set(
            await this.api.get(
              base +
                "/availability?" +
                query({ start: this.start, end: this.end }),
            ),
          );
          break;
        case "payments": {
          const data = await this.api.get(base + "/payments");
          this.rows.set(data.payments);
          this.refunds.set(data.refunds);
          break;
        }
        case "rates":
          this.rows.set(await this.api.get(base + "/rates"));
          this.plans.set(await this.api.get(base + "/rate-plans"));
          break;
        case "bookings":
        case "check-in":
          this.rows.set(
            await this.api.get(
              base +
                "/bookings?" +
                query({
                  q: this.search,
                  status: this.status,
                  arrival: this.arrival,
                  departure: this.departure,
                }),
            ),
          );
          break;
        default:
          this.rows.set(await this.api.get(base + "/" + this.section));
      }
    });
    this.loading.set(false);
  }
  get columns(): Column[] {
    switch (this.section) {
      case "bookings":
      case "check-in":
        return this.bookingColumns;
      case "rates":
        return [
          { key: "name", label: "Tipe kamar" },
          { key: "stayDate", label: "Tanggal", type: "date" },
          { key: "price", label: "Harga per malam", type: "money" },
        ];
      case "housekeeping":
        return [
          { key: "number", label: "Kamar" },
          { key: "status", label: "Status", type: "status" },
          { key: "assignedName", label: "Petugas" },
          { key: "notes", label: "Catatan" },
        ];
      case "staff":
        return [
          { key: "name", label: "Nama" },
          { key: "email", label: "Email" },
          { key: "role", label: "Peran" },
          { key: "active", label: "Akses hotel", type: "bool" },
          { key: "accountActive", label: "Akun aktif", type: "bool" },
        ];
      case "guests":
        return [
          { key: "name", label: "Tamu" },
          { key: "code", label: "Kode booking" },
          { key: "checkIn", label: "Kedatangan", type: "date" },
          { key: "checkOut", label: "Keberangkatan", type: "date" },
          { key: "status", label: "Status", type: "status" },
        ];
      default:
        return [];
    }
  }
  get actions() {
    if (["bookings", "check-in"].includes(this.section))
      return [{ key: "view", label: "Lihat detail" }];
    if (this.section === "housekeeping" && this.ctx.role() !== "FrontDesk")
      return this.editActions;
    if (this.section === "staff") return this.editActions;
    return [];
  }
  rowAction(event: any) {
    if (event.key === "view")
      void this.router.navigate(["/manage/bookings", event.row.id]);
    else if (this.section === "staff") this.editStaff(event.row);
    else if (this.section === "housekeeping") void this.editTask(event.row);
  }
  open(
    title: string,
    model: any,
    fields: Field[],
    save: (v: any) => Promise<void>,
  ) {
    this.editor.set({ title, model: { ...model }, fields, save });
  }
  async saveEditor(v: any) {
    const editor = this.editor();
    if (editor)
      await this.api.action(async () => {
        await editor.save(v);
        this.editor.set(null);
        await this.load();
      }, "Perubahan disimpan.");
  }
  hotelFields: Field[] = [
    { key: "name", label: "Nama hotel", required: true },
    { key: "slug", label: "Slug URL", required: true },
    { key: "city", label: "Kota / lokasi", required: true },
    { key: "address", label: "Alamat", required: true },
    { key: "email", label: "Email hotel", type: "email", required: true },
    { key: "phone", label: "Telepon", required: true },
    {
      key: "description",
      label: "Deskripsi hotel",
      type: "textarea",
      required: true,
    },
    {
      key: "facilities",
      label: "Fasilitas (pisahkan dengan koma)",
      type: "textarea",
    },
    {
      key: "photos",
      label: "Foto (satu URL per baris; urutan tampilan)",
      type: "textarea",
    },
    {
      key: "policies",
      label: "Kebijakan anak, hewan, merokok, pembatalan",
      type: "textarea",
      required: true,
    },
    { key: "checkInTime", label: "Jam check-in", type: "time", required: true },
    {
      key: "checkOutTime",
      label: "Jam check-out",
      type: "time",
      required: true,
    },
    { key: "timezone", label: "Zona waktu IANA", required: true },
    {
      key: "cancellationHours",
      label: "Batas pembatalan (jam sebelum check-in)",
      type: "number",
      min: 0,
      required: true,
    },
    {
      key: "taxPercent",
      label: "Pajak (%)",
      type: "number",
      min: 0,
      max: 100,
      required: true,
    },
    {
      key: "servicePercent",
      label: "Layanan (%)",
      type: "number",
      min: 0,
      max: 100,
      required: true,
    },
    {
      key: "extraFee",
      label: "Biaya tambahan / booking (Rp)",
      type: "number",
      min: 0,
      required: true,
    },
    {
      key: "latitude",
      label: "Lintang (opsional)",
      type: "number",
      min: -90,
      max: 90,
    },
    {
      key: "longitude",
      label: "Bujur (opsional)",
      type: "number",
      min: -180,
      max: 180,
    },
  ];
  editHotel() {
    this.open("Edit profil hotel", this.hotel, this.hotelFields, async (v) => {
      await this.api.put(this.path(), v);
      await this.ctx.load();
    });
  }
  createHotel() {
    this.open(
      "Tambah properti",
      {
        name: "",
        slug: "",
        city: "",
        address: "",
        email: "",
        phone: "",
        description: "",
        facilities: "Wi-Fi",
        photos: "",
        policies: "",
        timezone: "Asia/Jakarta",
        checkInTime: "14:00",
        checkOutTime: "12:00",
        cancellationHours: 24,
        taxPercent: 10,
        servicePercent: 5,
        extraFee: 0,
        latitude: null,
        longitude: null,
      },
      this.hotelFields,
      async (v) => {
        const result = await this.api.post("/manage/hotels", v);
        await this.auth.restore();
        await this.ctx.load();
        this.ctx.select(result.id);
      },
    );
  }
  async submitHotel() {
    await this.api.action(async () => {
      await this.api.post(this.path() + "/submit");
      await this.ctx.load();
      await this.load();
    }, "Hotel diajukan untuk peninjauan.");
  }
  typeActions = [
    { key: "edit", label: "Edit" },
    { key: "photo", label: "Unggah foto" },
  ];
  photoType: any = null;
  typeAction(event: any) {
    if (event.key === "edit") this.editType(event.row);
    else {
      this.photoType = event.row;
      document.getElementById("room-type-photo")?.click();
    }
  }
  async uploadRoomPhoto(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file || !this.photoType) return;
    await this.api.action(async () => {
      const form = new FormData();
      form.append("file", file);
      const result = await this.api.post(this.path() + "/media", form);
      await this.api.put(this.path() + "/room-types/" + this.photoType.id, {
        ...this.photoType,
        photos: [...photos(this.photoType.photos), result.url].join("\n"),
      });
      await this.load();
    }, "Foto tipe kamar ditambahkan.");
    input.value = "";
  }
  typeFields: Field[] = [
    { key: "name", label: "Nama tipe kamar", required: true },
    {
      key: "capacity",
      label: "Kapasitas total tamu",
      type: "number",
      min: 1,
      max: 20,
      required: true,
    },
    { key: "size", label: "Luas (m²)", type: "number", min: 1, required: true },
    {
      key: "basePrice",
      label: "Harga dasar (Rp / malam)",
      type: "number",
      min: 1,
      required: true,
    },
    {
      key: "weekendPrice",
      label: "Harga Jumat & Sabtu (Rp)",
      type: "number",
      min: 1,
    },
    { key: "description", label: "Deskripsi", type: "textarea" },
    { key: "facilities", label: "Fasilitas (pisahkan koma)", type: "textarea" },
    { key: "photos", label: "Foto (satu URL per baris)", type: "textarea" },
  ];
  editType(row?: any) {
    this.open(
      row ? "Edit tipe kamar" : "Tambah tipe kamar",
      row || {
        name: "",
        capacity: 2,
        size: 28,
        basePrice: 500000,
        weekendPrice: null,
        description: "",
        facilities: "AC,Wi-Fi",
        photos: "",
      },
      this.typeFields,
      async (v) => {
        const url = this.path() + "/room-types";
        if (row) await this.api.put(url + "/" + row.id, v);
        else await this.api.post(url, v);
      },
    );
  }
  editRoom(row?: any) {
    this.open(
      row ? "Kelola unit kamar" : "Tambah unit kamar",
      row || { roomTypeId: this.types()[0]?.id, number: "", status: "Ready" },
      [
        { key: "number", label: "Nomor kamar", required: true },
        {
          key: "roomTypeId",
          label: "Tipe kamar",
          type: "select",
          required: true,
          options: this.types().map((t) => ({ value: t.id, label: t.name })),
        },
        ...(row
          ? [
              {
                key: "status",
                label: "Status inventaris",
                type: "select",
                options: ["Ready", "Maintenance", "Out of Order"].map((s) => ({
                  value: s,
                  label: s,
                })),
              },
            ]
          : []),
      ],
      async (v) => {
        if (row) await this.api.put(this.path() + "/rooms/" + row.id, v);
        else await this.api.post(this.path() + "/rooms", v);
      },
    );
  }
  async editRate() {
    await this.api.action(async () => {
      this.types.set(await this.api.get(this.path() + "/room-types"));
      this.open(
        "Atur tarif periode",
        {
          roomTypeId: this.types()[0]?.id,
          start: isoDay(),
          end: isoDay(1),
          price: 500000,
        },
        [
          {
            key: "roomTypeId",
            label: "Tipe kamar",
            type: "select",
            options: this.types().map((t) => ({ value: t.id, label: t.name })),
            required: true,
          },
          {
            key: "price",
            label: "Tarif / malam (Rp)",
            type: "number",
            min: 1,
            required: true,
          },
          {
            key: "start",
            label: "Mulai (inklusif)",
            type: "date",
            required: true,
          },
          {
            key: "end",
            label: "Selesai (inklusif)",
            type: "date",
            required: true,
          },
        ],
        async (v) => {
          await this.api.post(this.path() + "/rates", v);
        },
      );
    });
  }
  planColumns: Column[] = [
    { key: "name", label: "Rate plan" },
    { key: "roomTypeName", label: "Tipe kamar" },
    { key: "adjustmentPercent", label: "Penyesuaian (%)" },
    { key: "refundable", label: "Refundable", type: "bool" },
    { key: "cancellationHours", label: "Batas batal (jam)" },
    { key: "active", label: "Aktif", type: "bool" },
  ];
  async editPlan(row?: any) {
    await this.api.action(async () => {
      this.types.set(await this.api.get(this.path() + "/room-types"));
      this.open(
        row ? "Edit rate plan" : "Tambah rate plan",
        row || {
          roomTypeId: this.types()[0]?.id,
          name: "",
          adjustmentPercent: 0,
          cancellationHours: 24,
          refundable: true,
          active: true,
        },
        [
          { key: "name", label: "Nama rate plan", required: true },
          {
            key: "roomTypeId",
            label: "Tipe kamar",
            type: "select",
            options: this.types().map((t) => ({ value: t.id, label: t.name })),
            required: true,
          },
          {
            key: "adjustmentPercent",
            label: "Penyesuaian tarif (%)",
            type: "number",
            min: -90,
            max: 200,
            required: true,
          },
          {
            key: "cancellationHours",
            label: "Batas pembatalan (jam)",
            type: "number",
            min: 0,
            required: true,
          },
          {
            key: "refundable",
            label: "Dapat dibatalkan dengan refund",
            type: "checkbox",
          },
          {
            key: "active",
            label: "Tersedia untuk pemesanan baru",
            type: "checkbox",
          },
        ],
        async (v) => {
          if (row) await this.api.put(this.path() + "/rate-plans/" + row.id, v);
          else await this.api.post(this.path() + "/rate-plans", v);
        },
      );
    });
  }
  editStaff(row?: any) {
    this.open(
      row ? "Edit akses anggota" : "Undang anggota tim",
      row || {
        name: "",
        email: "",
        phone: "",
        role: "FrontDesk",
        active: true,
      },
      [
        { key: "name", label: "Nama lengkap", required: true },
        { key: "email", label: "Email", type: "email", required: true },
        { key: "phone", label: "Telepon", required: true },
        {
          key: "role",
          label: "Peran",
          type: "select",
          options: ["Manager", "FrontDesk", "Housekeeping"].map((s) => ({
            value: s,
            label: s,
          })),
          required: true,
        },
        { key: "active", label: "Akses hotel aktif", type: "checkbox" },
      ],
      async (v) => {
        await this.api.post(this.path() + "/staff", v);
        await this.auth.restore();
        this.ctx.updateRole();
      },
    );
  }
  async editTask(row: any) {
    let staff: any[] = [];
    if (this.ctx.manager()) staff = await this.api.get(this.path() + "/staff");
    const next: Record<string, string> = {
      "To Clean": "Cleaning",
      Cleaning: "Clean",
      Clean: "Inspected",
    };
    this.open(
      "Perbarui housekeeping",
      { ...row, status: next[row.status] || row.status },
      [
        {
          key: "status",
          label: "Status pekerjaan",
          type: "select",
          options: [row.status, next[row.status]]
            .filter(Boolean)
            .map((s) => ({ value: s, label: s })),
          required: true,
        },
        ...(this.ctx.manager()
          ? [
              {
                key: "assignedTo",
                label: "Petugas",
                type: "select",
                options: [
                  { value: null, label: "Belum ditugaskan" },
                  ...staff
                    .filter(
                      (s) =>
                        ["Manager", "Housekeeping"].includes(s.role) &&
                        s.active,
                    )
                    .map((s) => ({ value: s.id, label: s.name })),
                ],
              },
            ]
          : []),
        {
          key: "notes",
          label: "Catatan kondisi / barang tertinggal",
          type: "textarea",
        },
      ],
      async (v) => {
        await this.api.put(this.path() + "/housekeeping/" + row.id, v);
      },
    );
  }
  async upload(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    await this.api.action(async () => {
      const form = new FormData();
      form.append("file", file);
      const result = await this.api.post(this.path() + "/media", form);
      await this.api.put(this.path(), {
        ...this.hotel,
        photos: [...photos(this.hotel.photos), result.url].join("\n"),
      });
      await this.load();
    }, "Foto ditambahkan ke galeri.");
    input.value = "";
  }
  async removePhoto(p: string) {
    await this.api.action(async () => {
      await this.api.put(this.path(), {
        ...this.hotel,
        photos: photos(this.hotel.photos)
          .filter((x) => x !== p)
          .join("\n"),
      });
      await this.load();
    }, "Foto dihapus dari galeri.");
  }
  barWidth(amount: number) {
    const max = Math.max(1, ...this.report().daily.map((d: any) => d.amount));
    return (amount / max) * 100;
  }
  async exportReport() {
    await this.api.action(() =>
      this.api.download(
        this.path() +
          "/report.csv?" +
          query({ start: this.start, end: this.end }),
        "laporan-hotel.csv",
      ),
    );
  }
  async reconcile(row: any) {
    await this.api.action(async () => {
      await this.api.post("/manage/payments/" + row.id + "/reconcile");
      await this.load();
    }, "Rekonsiliasi selesai.");
  }
  processRefund(row: any) {
    this.open(
      "Proses refund " + money(row.amount),
      { reference: row.reference, reason: "" },
      [
        {
          key: "reference",
          label: "Referensi bukti refund / gateway",
          required: true,
        },
        {
          key: "reason",
          label: "Alasan dan metode refund",
          type: "textarea",
          required: true,
        },
      ],
      async (v) => {
        await this.api.post("/manage/refunds/" + row.id + "/process", v);
      },
    );
  }
  async manualBooking() {
    await this.api.action(async () => {
      this.types.set(await this.api.get(this.path() + "/room-types"));
      this.open(
        "Reservasi langsung / walk-in",
        {
          name: "",
          email: "",
          phone: "",
          roomTypeId: this.types()[0]?.id,
          quantity: 1,
          checkIn: isoDay(),
          checkOut: isoDay(1),
          adults: 1,
          children: 0,
        },
        [
          { key: "name", label: "Nama pelanggan", required: true },
          {
            key: "email",
            label: "Email pelanggan",
            type: "email",
            required: true,
          },
          { key: "phone", label: "Telepon", required: true },
          {
            key: "roomTypeId",
            label: "Tipe kamar",
            type: "select",
            options: this.types().map((t) => ({ value: t.id, label: t.name })),
            required: true,
          },
          {
            key: "quantity",
            label: "Jumlah kamar",
            type: "number",
            min: 1,
            max: 20,
            required: true,
          },
          {
            key: "adults",
            label: "Dewasa",
            type: "number",
            min: 1,
            required: true,
          },
          {
            key: "children",
            label: "Anak-anak",
            type: "number",
            min: 0,
            required: true,
          },
          { key: "checkIn", label: "Check-in", type: "date", required: true },
          { key: "checkOut", label: "Check-out", type: "date", required: true },
        ],
        async (v) => {
          const customer = await this.api.post(this.path() + "/customers", v);
          const result = await this.api.post("/bookings", {
            hotelId: this.ctx.selected(),
            customerId: customer.id,
            checkIn: v.checkIn,
            checkOut: v.checkOut,
            adults: v.adults,
            children: v.children,
            guestName: v.name,
            email: v.email,
            phone: v.phone,
            notes: "Reservasi langsung front desk",
            items: [
              {
                roomTypeId: v.roomTypeId,
                quantity: v.quantity,
                guests: Array.from({ length: v.quantity }, () => v.name),
              },
            ],
          });
          await this.router.navigate(["/manage/bookings", result.booking.id]);
        },
      );
    });
  }
}
