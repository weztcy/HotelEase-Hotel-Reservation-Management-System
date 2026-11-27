import { Component, inject, signal } from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule } from "@angular/forms";
import { ActivatedRoute, Router, RouterLink } from "@angular/router";
import { Api, money, query } from "../core/api";
import { Icon, Editor, Field } from "../core/ui";
import { Table, Column } from "../core/table";
@Component({
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, Icon, Table, Editor],
  template: `<div class="section-head page-heading">
      <div>
        <span class="eyebrow">ADMINISTRASI PLATFORM</span>
        <h1>{{ title }}</h1>
        <p class="muted">
          Pantau aktivitas dan kelola kepercayaan di seluruh HotelEase.
        </p>
      </div>
      <button class="btn secondary" (click)="load()">Perbarui data</button>
    </div>
    @if (loading()) {
      <div class="empty"><div class="spinner"></div></div>
    } @else if (section === "dashboard") {
      <div class="dashboard-welcome">
        <div>
          <span class="eyebrow light">HOTELEASE PLATFORM</span>
          <h2>Satu pandangan.<br />Seluruh perjalanan.</h2>
          <p>Pastikan setiap properti dan akun terkelola dengan baik.</p>
          <a routerLink="/admin/hotels" class="btn cream"
            >Tinjau properti <he-icon name="arrow"
          /></a>
        </div>
        <div class="welcome-illustration">
          <he-icon name="shield" /><span>Platform administration</span>
        </div>
      </div>
      <div class="stat-grid">
        <article class="stat-card">
          <span>Properti terdaftar</span
          ><strong>{{ dashboard()?.hotels || 0 }}</strong
          ><small
            >{{ dashboard()?.pendingHotels || 0 }} menunggu peninjauan</small
          >
        </article>
        <article class="stat-card">
          <span>Pelanggan</span
          ><strong>{{ dashboard()?.customers || 0 }}</strong
          ><small>Akun pelanggan terdaftar</small>
        </article>
        <article class="stat-card">
          <span>Reservasi platform</span
          ><strong>{{ dashboard()?.bookings || 0 }}</strong
          ><small>Seluruh status dan hotel</small>
        </article>
        <article class="stat-card">
          <span>Dana bersih diterima</span
          ><strong class="money-stat">{{
            money(dashboard()?.netCollected)
          }}</strong
          ><small>Pembayaran dikurangi refund diproses</small>
        </article>
      </div>
      <section class="card">
        <h2>Transparansi di setiap perubahan.</h2>
        <p class="muted">
          Moderasi hotel, perubahan akses, status reservasi, dan transaksi
          penting dicatat dalam audit log beserta pelaku dan waktu.
        </p>
        <a routerLink="/admin/audit-logs" class="text-link"
          >Telusuri audit log →</a
        >
      </section>
    } @else if (section === "settings") {
      <section class="card settings-card">
        <h2>Pengaturan reservasi</h2>
        <form (ngSubmit)="saveSettings()">
          <label
            >Batas waktu pembayaran (menit)<input
              type="number"
              name="hold"
              [(ngModel)]="holdMinutes"
              min="5"
              max="60"
              required /></label
          ><label
            >Alasan perubahan<textarea
              name="reason"
              [(ngModel)]="settingsReason"
              required
              maxlength="2000"
            ></textarea></label
          ><button class="btn" [disabled]="api.busy()">
            Simpan konfigurasi
          </button>
        </form>
        <p class="muted">
          Perubahan berlaku untuk reservasi baru. Reservasi yang sudah dibuat
          mempertahankan batas waktu sebelumnya.
        </p>
      </section>
    } @else {
      @if (section === "users" || section === "audit-logs") {
        <form class="toolbar" (ngSubmit)="load()">
          <label class="grow"
            >{{
              section === "users" ? "Cari nama / email" : "Cari tindakan audit"
            }}<input
              name="search"
              [(ngModel)]="search"
              placeholder="Ketik kata kunci…"
          /></label>
          @if (section === "audit-logs") {
            <label
              >ID hotel (opsional)<input
                name="hotel"
                type="number"
                [(ngModel)]="hotelId"
                min="1"
            /></label>
          }
          <button class="btn">Cari</button>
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
      @if (section === "payments") {
        <section class="card table-card">
          <h2>Monitoring refund</h2>
          <he-table [rows]="refunds()" [columns]="refundColumns" />
        </section>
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
    }`,
})
export class AdminPage {
  api = inject(Api);
  route = inject(ActivatedRoute);
  router = inject(Router);
  section = "dashboard";
  loading = signal(true);
  dashboard = signal<any>(null);
  rows = signal<any[]>([]);
  refunds = signal<any[]>([]);
  money = money;
  search = "";
  hotelId: number | null = null;
  holdMinutes = 15;
  settingsReason = "";
  editor = signal<{
    title: string;
    fields: Field[];
    model: any;
    save: (v: any) => Promise<void>;
  } | null>(null);
  constructor() {
    this.route.url.subscribe((segments) => {
      this.section = segments.map((x) => x.path).join("/") || "dashboard";
      void this.load();
    });
  }
  get title() {
    return (
      (
        {
          dashboard: "Platform Anda, sekilas.",
          hotels: "Properti yang dipercaya.",
          users: "Kelola akun pengguna.",
          managers: "Pengelola & kewenangan.",
          bookings: "Reservasi lintas properti.",
          payments: "Transaksi yang transparan.",
          "audit-logs": "Jejak setiap perubahan.",
          settings: "Konfigurasi platform.",
        } as Record<string, string>
      )[this.section] || "Administrasi"
    );
  }
  async load() {
    this.loading.set(true);
    await this.api.action(async () => {
      switch (this.section) {
        case "dashboard":
          this.dashboard.set(await this.api.get("/admin/dashboard"));
          break;
        case "settings": {
          const r = await this.api.get("/admin/settings");
          this.holdMinutes = r.holdMinutes;
          break;
        }
        case "payments": {
          const r = await this.api.get("/admin/payments");
          this.rows.set(r.payments);
          this.refunds.set(r.refunds);
          break;
        }
        default:
          this.rows.set(
            await this.api.get(
              "/admin/" +
                this.section +
                "?" +
                query(
                  this.section === "audit-logs"
                    ? { action: this.search, hotelId: this.hotelId }
                    : { q: this.search },
                ),
            ),
          );
      }
    });
    this.loading.set(false);
  }
  get columns(): Column[] {
    switch (this.section) {
      case "hotels":
        return [
          { key: "name", label: "Properti" },
          { key: "city", label: "Kota" },
          { key: "email", label: "Kontak" },
          { key: "status", label: "Publikasi", type: "status" },
        ];
      case "users":
        return [
          { key: "name", label: "Nama" },
          { key: "email", label: "Email" },
          { key: "role", label: "Peran akun" },
          { key: "active", label: "Status", type: "bool" },
          { key: "verified", label: "Email terverifikasi", type: "bool" },
        ];
      case "managers":
        return [
          { key: "name", label: "Pengguna" },
          { key: "email", label: "Email" },
          { key: "hotelName", label: "Hotel" },
          { key: "role", label: "Peran hotel" },
          { key: "active", label: "Status akses", type: "bool" },
        ];
      case "bookings":
        return [
          { key: "id", label: "ID" },
          { key: "code", label: "Kode" },
          { key: "hotelName", label: "Hotel" },
          { key: "guestName", label: "Tamu" },
          { key: "checkIn", label: "Check-in", type: "date" },
          { key: "total", label: "Total", type: "money" },
          { key: "status", label: "Status", type: "status" },
        ];
      case "payments":
        return [
          { key: "reference", label: "Referensi" },
          { key: "hotelId", label: "Hotel ID" },
          { key: "provider", label: "Provider" },
          { key: "amount", label: "Nominal", type: "money" },
          { key: "status", label: "Status", type: "status" },
        ];
      case "audit-logs":
        return [
          { key: "id", label: "ID" },
          { key: "actorName", label: "Pelaku" },
          { key: "hotelId", label: "Hotel" },
          { key: "action", label: "Tindakan" },
          { key: "entityType", label: "Entitas" },
          { key: "entityId", label: "ID entitas" },
          { key: "createdAt", label: "Waktu UTC" },
          { key: "detail", label: "Perubahan", type: "json" },
        ];
      default:
        return [];
    }
  }
  refundColumns: Column[] = [
    { key: "reference", label: "Referensi" },
    { key: "hotelId", label: "Hotel ID" },
    { key: "amount", label: "Nominal", type: "money" },
    { key: "status", label: "Status", type: "status" },
  ];
  get actions() {
    return this.section === "hotels"
      ? [
          { key: "moderate", label: "Tinjau / ubah status" },
          { key: "profile", label: "Lihat profil" },
        ]
      : this.section === "users"
        ? [{ key: "access", label: "Ubah status akun" }]
        : this.section === "bookings"
          ? [{ key: "view", label: "Detail" }]
          : [];
  }
  rowAction(event: any) {
    const r = event.row;
    if (event.key === "moderate")
      this.editor.set({
        title: "Moderasi " + r.name,
        model: {
          status: r.status === "Pending Review" ? "Active" : r.status,
          reason: "",
        },
        fields: [
          {
            key: "status",
            label: "Keputusan status",
            type: "select",
            options: ["Active", "Rejected", "Suspended"].map((s) => ({
              value: s,
              label: s,
            })),
            required: true,
          },
          {
            key: "reason",
            label: "Alasan keputusan",
            type: "textarea",
            required: true,
          },
        ],
        save: async (v) => {
          await this.api.put("/admin/hotels/" + r.id + "/status", v);
        },
      });
    else if (event.key === "access")
      this.editor.set({
        title: "Status akun " + r.name,
        model: { active: !r.active, reason: "" },
        fields: [
          { key: "active", label: "Akun aktif", type: "checkbox" },
          {
            key: "reason",
            label: "Alasan perubahan",
            type: "textarea",
            required: true,
          },
        ],
        save: async (v) => {
          await this.api.put("/admin/users/" + r.id + "/status", v);
        },
      });
    else if (event.key === "view")
      void this.router.navigate(["/manage/bookings", r.id]);
    else if (event.key === "profile") {
      sessionStorage.setItem("he-hotel", String(r.id));
      window.location.assign("/manage/hotel/profile");
    }
  }
  async saveEditor(v: any) {
    const e = this.editor();
    if (e)
      await this.api.action(async () => {
        await e.save(v);
        this.editor.set(null);
        await this.load();
      }, "Perubahan dicatat.");
  }
  async saveSettings() {
    await this.api.action(
      () =>
        this.api.put("/admin/settings", {
          holdMinutes: this.holdMinutes,
          reason: this.settingsReason,
        }),
      "Konfigurasi diperbarui.",
    );
  }
}
