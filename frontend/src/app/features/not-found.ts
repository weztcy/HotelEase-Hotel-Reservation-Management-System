import { Component } from "@angular/core";
import { RouterLink } from "@angular/router";
@Component({
  standalone: true,
  imports: [RouterLink],
  template: `<main class="empty container">
    <span class="eyebrow">404</span>
    <h1>Sepertinya Anda tersesat.</h1>
    <p>Halaman ini tidak ditemukan.</p>
    <a class="btn" routerLink="/">Kembali ke beranda</a>
  </main>`,
})
export class NotFound {}
