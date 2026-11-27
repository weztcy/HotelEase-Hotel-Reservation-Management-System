import { Component, inject, signal } from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule } from "@angular/forms";
import { ActivatedRoute, Router, RouterLink } from "@angular/router";
import { Api, Auth, money, photos } from "../core/api";
import { Icon, Badge } from "../core/ui";
@Component({
  standalone: true,
  imports: [FormsModule, RouterLink, Icon],
  template: `<main class="auth-page">
    <div class="auth-art">
      <span class="eyebrow light">SELAMAT DATANG DI HOTELEASE</span>
      <h1>Perjalanan yang baik<br />dimulai dari rasa<br /><em>nyaman.</em></h1>
      <p>Satu akun untuk setiap rencana menginap Anda.</p>
    </div>
    <section class="auth-form card">
      <a class="back-link" routerLink="/">← Kembali ke beranda</a
      ><span class="eyebrow">RUANG UNTUK PERJALANAN ANDA</span>
      <h1>{{ title }}</h1>
      <p class="muted">{{ description }}</p>
      @if (completed()) {
        <div class="inline-success" role="status">{{ completed() }}</div>
        <a routerLink="/login" class="btn full-width">Kembali masuk</a>
      } @else {
        <form (ngSubmit)="submit()">
          @if (mode === "register") {
            <label
              >Nama lengkap<input
                name="name"
                [(ngModel)]="form.name"
                autocomplete="name"
                maxlength="120"
                required
            /></label>
          }
          @if (mode !== "reset-password" && mode !== "verify-email") {
            <label
              >Email<input
                type="email"
                name="email"
                [(ngModel)]="form.email"
                autocomplete="email"
                required
            /></label>
          }
          @if (mode === "register") {
            <label
              >Nomor telepon<input
                type="tel"
                name="phone"
                [(ngModel)]="form.phone"
                autocomplete="tel"
                maxlength="40"
                required
            /></label>
          }
          @if (
            mode === "login" || mode === "register" || mode === "reset-password"
          ) {
            <label
              >{{ mode === "reset-password" ? "Kata sandi baru" : "Kata sandi"
              }}<input
                type="password"
                name="password"
                [(ngModel)]="form.password"
                [attr.autocomplete]="
                  mode === 'login' ? 'current-password' : 'new-password'
                "
                [minlength]="mode === 'login' ? 1 : 10"
                maxlength="128"
                required
            /></label>
          }
          @if (mode === "login") {
            <a class="text-link forgot-link" routerLink="/forgot-password"
              >Lupa kata sandi?</a
            >
          }
          <button class="btn full-width" [disabled]="api.busy()">
            {{ api.busy() ? "Memproses…" : button }}<he-icon name="arrow" />
          </button>
        </form>
        @if (mode === "login") {
          <p class="center muted">
            Belum memiliki akun?
            <a class="text-link" routerLink="/register">Daftar sekarang</a>
          </p>
        } @else if (mode === "register") {
          <p class="center muted">
            Sudah punya akun? <a class="text-link" routerLink="/login">Masuk</a>
          </p>
        }
      }
      <div class="auth-foot">
        <he-icon name="shield" /> Data Anda disimpan dengan aman.
      </div>
    </section>
  </main>`,
})
export class AccessPage {
  api = inject(Api);
  auth = inject(Auth);
  route = inject(ActivatedRoute);
  router = inject(Router);
  mode = this.route.snapshot.routeConfig?.path || "login";
  completed = signal("");
  form = { name: "", email: "", phone: "", password: "" };
  get title() {
    return (
      {
        login: "Senang bertemu lagi.",
        register: "Mulai cerita perjalanan Anda.",
        "forgot-password": "Pulihkan akses Anda.",
        "reset-password": "Kata sandi baru.",
        "verify-email": "Verifikasi email Anda.",
      } as Record<string, string>
    )[this.mode];
  }
  get description() {
    return this.mode === "login"
      ? "Masuk untuk melanjutkan rencana menginap Anda."
      : this.mode === "register"
        ? "Buat akun dan temukan penginapan berikutnya."
        : this.mode === "verify-email"
          ? "Konfirmasikan email melalui tautan yang Anda terima."
          : "Gunakan email terdaftar untuk memulihkan akun Anda.";
  }
  get button() {
    return (
      {
        login: "Masuk ke akun",
        register: "Buat akun",
        "forgot-password": "Kirim tautan pemulihan",
        "reset-password": "Simpan kata sandi",
        "verify-email": "Verifikasi email",
      } as Record<string, string>
    )[this.mode];
  }
  async submit() {
    await this.api.action(async () => {
      if (this.mode === "login" || this.mode === "register") {
        const data = await this.api.post("/auth/" + this.mode, this.form);
        await this.auth.accept(data);
        const next = this.route.snapshot.queryParams["returnUrl"];
        const safe =
          typeof next === "string" &&
          next.startsWith("/") &&
          !next.startsWith("//")
            ? next
            : null;
        await this.router.navigateByUrl(
          safe ||
            (data.user.role === "Admin"
              ? "/admin/dashboard"
              : this.auth.staff()
                ? "/manage/dashboard"
                : "/account/bookings"),
        );
      } else {
        const endpoint = this.mode === "verify-email" ? "verify" : this.mode;
        const result = await this.api.post("/auth/" + endpoint, {
          ...this.form,
          token: this.route.snapshot.queryParams["token"] || "",
        });
        this.completed.set(result.message);
      }
    });
  }
}
@Component({
  standalone: true,
  imports: [FormsModule, RouterLink, Badge],
  template: `<main class="container account-page">
    <span class="eyebrow">AKUN SAYA</span>
    <div class="section-head">
      <h1>Profil & preferensi</h1>
      <button class="btn secondary" (click)="auth.logout()">Keluar akun</button>
    </div>
    <div class="account-tabs">
      <a class="active" routerLink="/account/profile">Profil</a
      ><a routerLink="/account/bookings">Reservasi</a>
    </div>
    <div class="profile-grid">
      <section class="card">
        <h2>Informasi pribadi</h2>
        <form (ngSubmit)="save()">
          <label
            >Nama lengkap<input
              name="name"
              [(ngModel)]="form.name"
              maxlength="120"
              required /></label
          ><label
            >Email<input
              [value]="auth.user()?.email"
              type="email"
              disabled /></label
          ><label
            >Nomor telepon<input
              name="phone"
              [(ngModel)]="form.phone"
              maxlength="40"
              required /></label
          ><button class="btn" [disabled]="api.busy()">Simpan perubahan</button>
        </form>
        <hr />
        <h3>Verifikasi email</h3>
        <p>
          {{
            auth.user()?.verified
              ? "Email Anda telah terverifikasi."
              : "Email Anda belum terverifikasi."
          }}
        </p>
        @if (!auth.user()?.verified) {
          <button class="btn secondary" (click)="verify()">
            Kirim tautan verifikasi
          </button>
        }
      </section>
      <section class="card">
        <h2>Kabar perjalanan</h2>
        @if (!notifications().length) {
          <p class="muted">Notifikasi reservasi Anda akan muncul di sini.</p>
        }
        @for (n of notifications(); track n.id) {
          <article class="notification-item">
            <strong>{{ n.subject }}</strong>
            <p class="prose small-text">{{ n.body }}</p>
            <he-badge [status]="n.status" />
          </article>
        }
      </section>
    </div>
  </main>`,
})
export class ProfilePage {
  api = inject(Api);
  auth = inject(Auth);
  form = {
    name: this.auth.user()?.name || "",
    phone: this.auth.user()?.phone || "",
  };
  notifications = signal<any[]>([]);
  constructor() {
    void this.api.action(async () =>
      this.notifications.set(await this.api.get("/account/notifications")),
    );
  }
  async save() {
    await this.api.action(async () => {
      await this.api.put("/account/profile", this.form);
      await this.auth.restore();
    }, "Profil diperbarui.");
  }
  async verify() {
    await this.api.action(
      () => this.api.post("/account/verification"),
      "Tautan verifikasi dikirim ke email.",
    );
  }
}
@Component({
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, Badge, Icon],
  template: `<main class="container account-page">
    <span class="eyebrow">PERJALANAN ANDA</span>
    <div class="section-head">
      <div>
        <h1>Setiap menginap, satu cerita.</h1>
        <p class="muted">
          Rencana berikutnya dan kenangan perjalanan Anda, dalam satu tempat.
        </p>
      </div>
      <a class="btn secondary" routerLink="/hotels"
        >Cari penginapan <he-icon name="arrow"
      /></a>
    </div>
    <div class="account-tabs">
      <a routerLink="/account/profile">Profil</a
      ><a class="active" routerLink="/account/bookings">Reservasi</a>
    </div>
    <div class="tabs">
      <button [class.active]="filter === 'all'" (click)="filter = 'all'">
        Semua reservasi</button
      ><button
        [class.active]="filter === 'upcoming'"
        (click)="filter = 'upcoming'"
      >
        Akan datang</button
      ><button [class.active]="filter === 'past'" (click)="filter = 'past'">
        Riwayat
      </button>
    </div>
    @if (loading()) {
      <div class="empty"><div class="spinner"></div></div>
    } @else if (!filtered.length) {
      <section class="empty card">
        <he-icon name="bed" />
        <h2>Perjalanan berikutnya menanti.</h2>
        <p>Reservasi Anda akan muncul di sini setelah memesan kamar.</p>
        <a class="btn" routerLink="/hotels">Jelajahi penginapan</a>
      </section>
    }
    @for (b of filtered; track b.id) {
      <article class="my-booking card">
        <img [src]="photo(b.photos)[0]" [alt]="b.hotelName" />
        <div>
          <he-badge [status]="b.status" />
          <h2>{{ b.hotelName }}</h2>
          <p class="muted">
            {{ b.city }} · {{ b.checkIn | date: "dd MMM yyyy" }} →
            {{ b.checkOut | date: "dd MMM yyyy" }}
          </p>
          <p>{{ b.code || "Reservasi #" + b.id }}</p>
        </div>
        <div class="booking-end">
          <strong>{{ money(b.total) }}</strong
          ><a class="btn secondary" [routerLink]="['/account/bookings', b.id]"
            >Lihat reservasi <he-icon name="arrow"
          /></a>
        </div>
      </article>
    }
  </main>`,
})
export class MyBookings {
  api = inject(Api);
  bookings = signal<any[]>([]);
  loading = signal(true);
  filter = "all";
  money = money;
  photo = photos;
  constructor() {
    void this.api.action(async () => {
      this.bookings.set(await this.api.get("/account/bookings"));
      this.loading.set(false);
    });
  }
  get filtered() {
    return this.bookings().filter(
      (b) =>
        this.filter === "all" ||
        (this.filter === "upcoming"
          ? [
              "Pending Payment",
              "Confirmed",
              "Checked-in",
              "Cancellation Requested",
            ].includes(b.status)
          : ![
              "Pending Payment",
              "Confirmed",
              "Checked-in",
              "Cancellation Requested",
            ].includes(b.status)),
    );
  }
}
