import { Component, inject } from "@angular/core";
import {
  Router,
  RouterOutlet,
  RouterLink,
  RouterLinkActive,
  NavigationEnd,
} from "@angular/router";
import { Api, Auth } from "./core/api";
import { Icon } from "./core/ui";
@Component({
  selector: "app-root",
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Icon],
  template: `@if (!workspace) {
      <header class="public-header">
        <a class="brand" routerLink="/"
          ><span class="brand-mark"><he-icon name="building" /></span
          >HotelEase<span class="brand-dot">.</span></a
        >
        <nav aria-label="Navigasi utama">
          <a routerLink="/hotels" routerLinkActive="active">Jelajahi hotel</a>
          @if (auth.user()) {
            <a routerLink="/account/bookings" routerLinkActive="active"
              >Reservasi saya</a
            >
            @if (auth.staff()) {
              <a routerLink="/manage/dashboard">Kelola hotel</a>
            }
            @if (auth.user()?.role === "Admin") {
              <a routerLink="/admin/dashboard">Admin</a>
            }
            <a class="avatar-link" routerLink="/account/profile"
              ><span class="avatar">{{ auth.user()?.name?.charAt(0) }}</span
              ><span>{{ auth.user()?.name?.split(" ")?.[0] }}</span></a
            >
          } @else {
            <a routerLink="/login">Masuk</a
            ><a class="btn small" routerLink="/register"
              >Daftar <he-icon name="arrow"
            /></a>
          }
        </nav>
      </header>
    }
    <router-outlet />
    @if (!workspace) {
      <footer class="footer">
        <a class="brand" routerLink="/"
          >HotelEase<span class="brand-dot">.</span></a
        >
        <p>Menginap dengan tenang. Menjelajah lebih jauh.</p>
        <span>© {{ year }} HotelEase · Dibuat untuk perjalanan Anda</span>
      </footer>
    }
    @if (api.error()) {
      <div class="notice error" role="alert">
        <span>{{ api.error() }}</span
        ><button (click)="api.error.set('')" aria-label="Tutup pesan">✕</button>
      </div>
    }
    @if (api.message()) {
      <div class="notice success" role="status">
        <he-icon name="check" />{{ api.message() }}
      </div>
    }`,
})
export class App {
  auth = inject(Auth);
  api = inject(Api);
  router = inject(Router);
  workspace = false;
  year = new Date().getFullYear();
  constructor() {
    this.router.events.subscribe((e) => {
      if (e instanceof NavigationEnd) {
        this.workspace =
          e.urlAfterRedirects.startsWith("/manage") ||
          e.urlAfterRedirects.startsWith("/admin");
        this.api.error.set("");
        window.scrollTo(0, 0);
      }
    });
  }
}
