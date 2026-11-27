import { Component, inject, signal } from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule } from "@angular/forms";
import { ActivatedRoute, Router, RouterLink } from "@angular/router";
import { Api, Auth, money, photos } from "../core/api";
import { Icon } from "../core/ui";
@Component({
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, Icon],
  template: `<main class="container checkout-page">
    <div class="steps">
      <span class="done">1 · Pilih kamar</span
      ><span class="current">2 · Detail pemesanan</span
      ><span>3 · Pembayaran</span>
    </div>
    <h1>Satu langkah lebih dekat<br />ke perjalanan Anda.</h1>
    @if (selection && quote(); as q) {
      <form class="checkout-grid" (ngSubmit)="submit()">
        <div>
          <section class="card">
            <h2>Informasi pemesan</h2>
            <p class="muted">
              Konfirmasi reservasi akan dikirim ke email akun Anda.
            </p>
            <div class="form-grid">
              <label class="full"
                >Nama lengkap<input
                  name="name"
                  [(ngModel)]="contact.guestName"
                  maxlength="120"
                  required
                  autocomplete="name" /></label
              ><label
                >Email<input
                  type="email"
                  name="email"
                  [(ngModel)]="contact.email"
                  required
                  autocomplete="email" /></label
              ><label
                >Nomor telepon<input
                  type="tel"
                  name="phone"
                  [(ngModel)]="contact.phone"
                  maxlength="40"
                  required
                  autocomplete="tel"
              /></label>
            </div>
          </section>
          <section class="card">
            <h2>Siapa yang menginap?</h2>
            <p class="muted">Isi nama tamu utama untuk setiap kamar.</p>
            @for (item of q.items; track item.roomTypeId) {
              <h3>{{ item.name }} · {{ item.ratePlanName }}</h3>
              @for (
                guest of guests[item.roomTypeId];
                track $index;
                let i = $index
              ) {
                <label
                  >Nama tamu · Kamar {{ i + 1
                  }}<input
                    [(ngModel)]="guests[item.roomTypeId][i]"
                    [name]="'guest-' + item.roomTypeId + '-' + i"
                    maxlength="120"
                    required
                /></label>
              }
            }
            <label
              >Permintaan khusus <span class="muted">(opsional)</span
              ><textarea
                name="notes"
                [(ngModel)]="contact.notes"
                rows="3"
                maxlength="2000"
                placeholder="Ada yang dapat kami bantu untuk menginap Anda?"
              ></textarea>
            </label>
          </section>
          <section class="card">
            <h3>Kebijakan pembatalan</h3>
            <p>
              {{
                q.cancellationHours < 0
                  ? "Paket non-refundable: pembatalan setelah konfirmasi tidak tersedia."
                  : "Pembatalan gratis hingga " +
                    q.cancellationHours +
                    " jam sebelum jam check-in hotel."
              }}
              Pembatalan setelah pembayaran memerlukan persetujuan hotel; refund
              dicatat dan diproses terpisah.
            </p>
            <p class="muted">{{ selection.hotel.policies }}</p>
            <label class="check-label"
              ><input
                type="checkbox"
                name="agree"
                [(ngModel)]="agreed"
                required
              />Saya menyetujui rincian reservasi dan kebijakan hotel.</label
            >
          </section>
        </div>
        <aside class="card booking-summary sticky">
          <img
            class="summary-photo"
            [src]="photo(selection.hotel.photos)[0]"
            [alt]="selection.hotel.name"
          /><span class="eyebrow">{{ selection.hotel.city }}</span>
          <h2>{{ selection.hotel.name }}</h2>
          <p>
            {{ selection.checkIn | date: "dd MMM yyyy" }} →
            {{ selection.checkOut | date: "dd MMM yyyy" }}
          </p>
          <p class="muted">
            {{ q.nights }} malam ·
            {{ selection.adults + selection.children }} tamu
          </p>
          <hr />
          @for (item of q.items; track item.roomTypeId) {
            <p class="summary-row">
              <span>{{ item.quantity }} × {{ item.name }}</span
              ><span>{{ money(item.subtotal) }}</span>
            </p>
            <details>
              <summary class="muted">Rincian per malam</summary>
              @for (n of item.nights; track n.date) {
                <p class="summary-row small-text">
                  <span
                    >{{ n.date | date: "dd MMM" }} × {{ item.quantity }}</span
                  ><span>{{ money(n.price * item.quantity) }}</span>
                </p>
              }
            </details>
          }
          <p class="summary-row">
            <span>Pajak</span><span>{{ money(q.tax) }}</span>
          </p>
          <p class="summary-row">
            <span>Biaya layanan</span><span>{{ money(q.service) }}</span>
          </p>
          <p class="summary-row">
            <span>Biaya tambahan</span><span>{{ money(q.extraFee) }}</span>
          </p>
          <p class="summary-row">
            <span>Diskon</span><span>{{ money(q.discount) }}</span>
          </p>
          <div class="summary-total">
            <span>Total pembayaran</span><strong>{{ money(q.total) }}</strong>
          </div>
          <button class="btn full-width" [disabled]="api.busy() || !agreed">
            {{ api.busy() ? "Memproses…" : "Buat reservasi" }}
            <he-icon name="arrow" /></button
          ><small class="muted center"
            >Kamar ditahan sementara selama batas waktu pembayaran.</small
          >
        </aside>
      </form>
    } @else {
      <div class="empty card">
        <p>
          {{
            selection
              ? "Memeriksa harga dan ketersediaan…"
              : "Pilihan kamar tidak ditemukan atau telah digunakan."
          }}
        </p>
        <a routerLink="/hotels" class="btn">Pilih penginapan</a>
      </div>
    }
  </main>`,
})
export class Checkout {
  api = inject(Api);
  auth = inject(Auth);
  route = inject(ActivatedRoute);
  router = inject(Router);
  selection: any;
  quote = signal<any>(null);
  guests: Record<string, string[]> = {};
  agreed = false;
  money = money;
  photo = photos;
  contact = { guestName: "", email: "", phone: "", notes: "" };
  constructor() {
    try {
      this.selection = JSON.parse(
        sessionStorage.getItem(
          "he-selection-" + this.route.snapshot.params["selectionId"],
        ) || "null",
      );
    } catch {}
    const user = this.auth.user();
    if (user)
      this.contact = {
        guestName: user.name,
        email: user.email,
        phone: user.phone,
        notes: "",
      };
    if (this.selection) void this.init();
  }
  async init() {
    const q = await this.api.action(() =>
      this.api.post("/quotes", this.selection),
    );
    if (q) {
      this.quote.set(q);
      for (const item of q.items)
        this.guests[item.roomTypeId] = Array.from(
          { length: item.quantity },
          () => this.contact.guestName,
        );
    }
  }
  async submit() {
    if (!this.agreed || !this.quote()) return;
    await this.api.action(async () => {
      const result = await this.api.post("/bookings", {
        ...this.selection,
        ...this.contact,
        items: this.selection.items.map((item: any) => ({
          ...item,
          guests: this.guests[item.roomTypeId],
        })),
      });
      sessionStorage.removeItem(
        "he-selection-" + this.route.snapshot.params["selectionId"],
      );
      await this.router.navigate(["/payment", result.booking.id]);
    }, "Reservasi dibuat. Selesaikan pembayaran.");
  }
}
