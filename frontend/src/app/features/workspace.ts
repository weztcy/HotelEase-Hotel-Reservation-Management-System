import { Component, inject, signal } from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule } from "@angular/forms";
import {
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from "@angular/router";
import { Api, Auth } from "../core/api";
import { Icon } from "../core/ui";
import { Injectable } from "@angular/core";
@Injectable({ providedIn: "root" })
export class HotelContext {
  api = inject(Api);
  auth = inject(Auth);
  hotels = signal<any[]>([]);
  selected = signal(Number(sessionStorage.getItem("he-hotel") || 0));
  role = signal("Manager");
  ready: Promise<void> = Promise.resolve();
  listeners = new Set<() => void>();
  async load() {
    const hotels = await this.api.get("/manage/hotels");
    this.hotels.set(hotels);
    if (!hotels.some((h: any) => h.id === this.selected()))
      this.selected.set(hotels[0]?.id || 0);
    this.updateRole();
  }
  select(value: number) {
    this.selected.set(Number(value));
    sessionStorage.setItem("he-hotel", String(value));
    this.updateRole();
    this.listeners.forEach((fn) => fn());
  }
  updateRole() {
    this.role.set(
      this.auth.user()?.role === "Admin"
        ? "Admin"
        : this.auth.hotels().find((x) => x.id === this.selected())?.role || "",
    );
  }
  manager() {
    return ["Manager", "Admin"].includes(this.role());
  }
}
@Component({
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
    Icon,
  ],
  template: `<div class="workspace">
    <aside class="sidebar" [class.open]="menuOpen">
      <a class="brand" routerLink="/"
        ><span class="brand-mark"><he-icon name="building" /></span
        >HotelEase<span class="brand-dot">.</span></a
      ><span class="sidebar-caption">{{
        isAdmin ? "PLATFORM ADMINISTRATION" : "HOTEL WORKSPACE"
      }}</span>
      @if (!isAdmin) {
        <label class="hotel-switcher"
          ><span>PROPERTI ANDA</span
          ><select
            [ngModel]="context.selected()"
            (ngModelChange)="context.select($event)"
          >
            @for (h of context.hotels(); track h.id) {
              <option [ngValue]="h.id">{{ h.name }}</option>
            }</select
          ><small>{{ context.role() }}</small></label
        >
      }
      <nav aria-label="Navigasi pengelolaan">
        @for (group of groups; track group.label) {
          <span class="nav-group">{{ group.label }}</span>
          @for (link of group.links; track link.path) {
            @if (visible(link)) {
              <a
                [routerLink]="[base + link.path]"
                routerLinkActive="active"
                (click)="menuOpen = false"
                ><he-icon [name]="link.icon" />{{ link.label }}</a
              >
            }
          }
        }
      </nav>
      <div class="sidebar-bottom">
        <a routerLink="/hotels"
          ><he-icon name="arrow" />Kunjungi halaman pelanggan</a
        >
        @if (auth.user()?.role === "Admin") {
          <a [routerLink]="isAdmin ? '/manage/dashboard' : '/admin/dashboard'"
            ><he-icon name="shield" />{{
              isAdmin ? "Workspace hotel" : "Administrasi platform"
            }}</a
          >
        }
        <button (click)="auth.logout()">
          <he-icon name="logout" />Keluar akun
        </button>
      </div>
    </aside>
    <div class="workspace-main">
      <header class="workspace-header">
        <button
          class="icon-btn mobile-toggle"
          (click)="menuOpen = !menuOpen"
          aria-label="Buka menu"
        >
          <he-icon name="menu" />
        </button>
        <div class="breadcrumb">
          {{ isAdmin ? "Platform" : "Workspace" }} <span>/</span>
          <strong>{{
            isAdmin ? "HotelEase Administration" : hotelName
          }}</strong>
        </div>
        <div class="workspace-user">
          <span class="live-dot"></span><span class="muted">Sistem aktif</span
          ><span class="avatar">{{ auth.user()?.name?.charAt(0) }}</span>
          <div>
            <strong>{{ auth.user()?.name }}</strong
            ><small>{{ isAdmin ? "Administrator" : context.role() }}</small>
          </div>
        </div>
      </header>
      <div class="workspace-content"><router-outlet /></div>
      <footer class="workspace-footer">
        HotelEase © {{ year }} <span>Setiap detail, dalam kendali.</span>
      </footer>
    </div>
  </div>`,
})
export class Workspace {
  api = inject(Api);
  auth = inject(Auth);
  router = inject(Router);
  context = inject(HotelContext);
  isAdmin = this.router.url.startsWith("/admin");
  base = this.isAdmin ? "/admin/" : "/manage/";
  year = new Date().getFullYear();
  menuOpen = false;
  managerGroups = [
    {
      label: "RINGKASAN",
      links: [{ path: "dashboard", label: "Dashboard", icon: "grid" }],
    },
    {
      label: "OPERASIONAL",
      links: [
        { path: "bookings", label: "Reservasi", icon: "calendar" },
        {
          path: "check-in",
          label: "Check-in & check-out",
          icon: "bed",
          front: true,
        },
        { path: "guests", label: "Daftar tamu", icon: "users", front: true },
        { path: "housekeeping", label: "Housekeeping", icon: "clean" },
        {
          path: "payments",
          label: "Pembayaran & refund",
          icon: "wallet",
          manager: true,
        },
      ],
    },
    {
      label: "PROPERTI & BISNIS",
      links: [
        {
          path: "hotel/profile",
          label: "Profil hotel",
          icon: "building",
          manager: true,
        },
        {
          path: "room-types",
          label: "Tipe & unit kamar",
          icon: "bed",
          manager: true,
        },
        {
          path: "rates",
          label: "Tarif & kalender",
          icon: "calendar",
          manager: true,
        },
        {
          path: "availability",
          label: "Ketersediaan",
          icon: "grid",
          front: true,
        },
        { path: "reports", label: "Laporan", icon: "chart", manager: true },
        {
          path: "staff",
          label: "Tim & hak akses",
          icon: "users",
          manager: true,
        },
      ],
    },
  ];
  adminGroups = [
    {
      label: "PLATFORM",
      links: [
        { path: "dashboard", label: "Dashboard", icon: "grid" },
        { path: "hotels", label: "Moderasi hotel", icon: "building" },
        { path: "users", label: "Akun pengguna", icon: "users" },
        { path: "managers", label: "Pengelola & akses", icon: "shield" },
        { path: "bookings", label: "Semua reservasi", icon: "calendar" },
        { path: "payments", label: "Transaksi & refund", icon: "wallet" },
        { path: "audit-logs", label: "Audit log", icon: "clock" },
        { path: "settings", label: "Konfigurasi", icon: "settings" },
      ],
    },
  ];
  get groups() {
    return this.isAdmin ? this.adminGroups : this.managerGroups;
  }
  get hotelName() {
    return (
      this.context.hotels().find((h) => h.id === this.context.selected())
        ?.name || "Memuat properti…"
    );
  }
  visible(link: any) {
    if (this.isAdmin) return true;
    if (link.manager) return this.context.manager();
    if (link.front || link.path === "bookings")
      return this.context.role() !== "Housekeeping";
    return true;
  }
  constructor() {
    if (!this.isAdmin)
      this.context.ready = this.context
        .load()
        .catch((e: any) =>
          this.api.error.set(e.error?.message || "Gagal memuat hotel."),
        );
  }
}
