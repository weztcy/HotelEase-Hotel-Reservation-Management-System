import { Component, inject, signal } from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule } from "@angular/forms";
import { ActivatedRoute, Router, RouterLink } from "@angular/router";
import { Api, isoDay, money, photos, query } from "../core/api";
import { Icon } from "../core/ui";
@Component({
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, Icon],
  template: `<main class="container hotel-detail">
    @if (data(); as d) {
      <a class="back-link" routerLink="/hotels" [queryParams]="criteria"
        >← Kembali ke penginapan</a
      >
      <div class="section-head detail-heading">
        <div>
          <span class="eyebrow">{{ d.hotel.city }} · INDONESIA</span>
          <h1>{{ d.hotel.name }}</h1>
          <p class="muted"><he-icon name="pin" /> {{ d.hotel.address }}</p>
        </div>
        <span class="detail-tag"
          ><he-icon name="shield" /> Reservasi terverifikasi</span
        >
      </div>
      <div class="hotel-gallery">
        <img
          class="main-photo"
          [src]="photo(d.hotel.photos)[0]"
          [alt]="d.hotel.name"
        />
        @for (p of photo(d.hotel.photos).slice(1, 3); track p) {
          <img [src]="p" alt="Area dan kamar hotel" />
        }
      </div>
      <div class="hotel-detail-grid">
        <div>
          <section class="detail-section">
            <span class="eyebrow">JEDA YANG ANDA BUTUHKAN</span>
            <h2>Selamat datang di tempat nyaman Anda.</h2>
            <p class="prose">{{ d.hotel.description }}</p>
            <div class="facility-pills large">
              @for (f of d.hotel.facilities.split(","); track f) {
                <span><he-icon name="check" />{{ f }}</span>
              }
            </div>
          </section>
          <section class="detail-section" id="rooms">
            <div class="section-head">
              <div>
                <span class="eyebrow">RUANG UNTUK BERISTIRAHAT</span>
                <h2>Pilih kamar Anda</h2>
              </div>
              <span class="muted">Harga untuk {{ nights }} malam</span>
            </div>
            @for (item of d.roomTypes; track item.roomType.id) {
              <article class="room-card">
                <img
                  [src]="
                    photo(item.roomType.photos)[0] || photo(d.hotel.photos)[0]
                  "
                  [alt]="item.roomType.name"
                />
                <div>
                  <h3>{{ item.roomType.name }}</h3>
                  <p class="muted">
                    {{ item.roomType.size }} m² · Maks.
                    {{ item.roomType.capacity }} tamu
                  </p>
                  <p>{{ item.roomType.description }}</p>
                  <div class="facility-pills">
                    @for (f of item.roomType.facilities.split(","); track f) {
                      <span>{{ f }}</span>
                    }
                  </div>
                  <label class="rate-plan-select"
                    >Paket menginap<select
                      [(ngModel)]="plans[item.roomType.id]"
                      (ngModelChange)="refreshQuote()"
                    >
                      <option [ngValue]="null">
                        Standar · mengikuti kebijakan hotel
                      </option>
                      @for (plan of item.ratePlans; track plan.id) {
                        <option [ngValue]="plan.id">
                          {{ plan.name }} · {{ plan.adjustmentPercent }}% ·
                          {{
                            plan.refundable ? "Refundable" : "Non-refundable"
                          }}
                        </option>
                      }
                    </select></label
                  >
                  <div class="room-select">
                    <div>
                      <strong>{{
                        money(item.quote?.total || item.roomType.basePrice)
                      }}</strong
                      ><small
                        >{{ item.available }} kamar tersedia · termasuk
                        pajak</small
                      >
                    </div>
                    <label
                      >Jumlah kamar<select
                        [(ngModel)]="quantities[item.roomType.id]"
                        (ngModelChange)="refreshQuote()"
                        [disabled]="!item.available"
                      >
                        @for (n of counts(item.available); track n) {
                          <option [ngValue]="n">
                            {{ n === 0 ? "Pilih kamar" : n + " kamar" }}
                          </option>
                        }
                      </select></label
                    >
                  </div>
                </div>
              </article>
            }
          </section>
          <section class="detail-section">
            <h2>Sebelum Anda menginap</h2>
            <div class="policy-times">
              <div>
                <he-icon name="calendar" /><span
                  >Check-in<strong>{{ d.hotel.checkInTime }}</strong></span
                >
              </div>
              <div>
                <he-icon name="clock" /><span
                  >Check-out<strong>{{ d.hotel.checkOutTime }}</strong></span
                >
              </div>
            </div>
            <p class="prose">{{ d.hotel.policies }}</p>
            <p class="muted">
              Pembatalan gratis hingga {{ d.hotel.cancellationHours }} jam
              sebelum check-in. Zona waktu: {{ d.hotel.timezone }}.
            </p>
            <p class="muted">{{ d.hotel.phone }} · {{ d.hotel.email }}</p>
            @if (d.hotel.latitude && d.hotel.longitude) {
              <a
                class="text-link"
                [href]="mapLink(d.hotel)"
                target="_blank"
                rel="noopener"
                >Lihat lokasi di OpenStreetMap ↗</a
              >
            }
          </section>
          <section class="detail-section">
            <h2>Cerita dari tamu</h2>
            @if (!d.reviews.length) {
              <p class="muted">
                Belum ada ulasan. Jadilah yang pertama berbagi setelah menginap.
              </p>
            }
            @for (r of d.reviews; track $index) {
              <article class="review">
                <strong>{{ r.name }} · ★ {{ r.rating }}/5</strong>
                <p>{{ r.comment }}</p>
                <small>{{ r.createdAt | date: "dd MMM yyyy" }}</small>
              </article>
            }
          </section>
        </div>
        <aside>
          <section class="booking-summary card sticky">
            <span class="eyebrow">PERJALANAN ANDA</span>
            <h3>Rencanakan waktu menginap</h3>
            <form (ngSubmit)="load()">
              <div class="form-grid">
                <label
                  >Check-in<input
                    type="date"
                    name="in"
                    [(ngModel)]="criteria.checkIn"
                    [min]="today"
                    required /></label
                ><label
                  >Check-out<input
                    type="date"
                    name="out"
                    [(ngModel)]="criteria.checkOut"
                    [min]="criteria.checkIn"
                    required /></label
                ><label
                  >Dewasa<input
                    type="number"
                    name="adults"
                    [(ngModel)]="criteria.adults"
                    min="1"
                    max="100"
                    required /></label
                ><label
                  >Anak-anak<input
                    type="number"
                    name="children"
                    [(ngModel)]="criteria.children"
                    min="0"
                    max="100"
                    required
                /></label>
              </div>
              <button class="btn secondary full-width" [disabled]="api.busy()">
                Perbarui ketersediaan
              </button>
            </form>
            <hr />
            @if (quote(); as q) {
              <p class="summary-row">
                <span>Kamar · {{ q.nights }} malam</span
                ><span>{{ money(q.subtotal) }}</span>
              </p>
              <p class="summary-row">
                <span>Pajak</span><span>{{ money(q.tax) }}</span>
              </p>
              <p class="summary-row">
                <span>Layanan</span><span>{{ money(q.service) }}</span>
              </p>
              @if (q.extraFee) {
                <p class="summary-row">
                  <span>Biaya tambahan</span
                  ><span>{{ money(q.extraFee) }}</span>
                </p>
              }
              <div class="summary-total">
                <span>Total menginap</span><strong>{{ money(q.total) }}</strong>
              </div>
              <button
                class="btn full-width"
                (click)="checkout()"
                [disabled]="api.busy()"
              >
                Lanjutkan reservasi <he-icon name="arrow" /></button
              ><small class="center muted"
                >Belum ada pembayaran pada langkah ini.</small
              >
            } @else {
              <p class="muted center">
                Pilih jumlah kamar untuk melihat rincian harga.
              </p>
            }
            <div class="summary-assurance">
              <he-icon name="shield" /><span
                >Harga transparan.<br />Konfirmasi setelah pembayaran.</span
              >
            </div>
          </section>
        </aside>
      </div>
    } @else {
      <div class="empty">
        <div class="spinner"></div>
        <p>Memuat detail hotel…</p>
      </div>
    }
  </main>`,
})
export class HotelPage {
  api = inject(Api);
  route = inject(ActivatedRoute);
  router = inject(Router);
  data = signal<any>(null);
  quote = signal<any>(null);
  quantities: Record<string, number> = {};
  plans: Record<string, number | null> = {};
  criteria: any = {
    checkIn: isoDay(1),
    checkOut: isoDay(3),
    adults: 2,
    children: 0,
  };
  today = isoDay();
  money = money;
  photo = photos;
  quoteVersion = 0;
  constructor() {
    const p = this.route.snapshot.queryParams;
    this.criteria = {
      ...this.criteria,
      ...p,
      adults: Number(p["adults"] || 2),
      children: Number(p["children"] || 0),
    };
    void this.load();
  }
  get nights() {
    return Math.max(
      1,
      Math.round(
        (Date.parse(this.criteria.checkOut) -
          Date.parse(this.criteria.checkIn)) /
          86400000,
      ),
    );
  }
  counts(max: number) {
    return Array.from({ length: Math.min(20, max) + 1 }, (_, i) => i);
  }
  async load() {
    const d = await this.api.action(() =>
      this.api.get(
        "/hotels/" +
          this.route.snapshot.params["slug"] +
          "?" +
          query(this.criteria),
      ),
    );
    if (d) {
      this.data.set(d);
      for (const item of d.roomTypes)
        this.quantities[item.roomType.id] = Math.min(
          this.quantities[item.roomType.id] || 0,
          item.available,
        );
      await this.refreshQuote();
    }
  }
  selection() {
    return {
      hotelId: this.data().hotel.id,
      checkIn: this.criteria.checkIn,
      checkOut: this.criteria.checkOut,
      adults: Number(this.criteria.adults),
      children: Number(this.criteria.children),
      items: Object.entries(this.quantities)
        .filter(([, v]) => v > 0)
        .map(([id, quantity]) => ({
          roomTypeId: Number(id),
          quantity: Number(quantity),
          ratePlanId: this.plans[id] || null,
        })),
    };
  }
  async refreshQuote() {
    const version = ++this.quoteVersion;
    this.quote.set(null);
    const selection = this.selection();
    if (!selection.items.length) return;
    const q = await this.api.action(() => this.api.post("/quotes", selection));
    if (version === this.quoteVersion) this.quote.set(q || null);
  }
  checkout() {
    if (!this.quote()) return;
    const id = crypto.randomUUID();
    sessionStorage.setItem(
      "he-selection-" + id,
      JSON.stringify({ ...this.selection(), hotel: this.data().hotel }),
    );
    void this.router.navigate(["/checkout", id]);
  }
  mapLink(h: any) {
    return `https://www.openstreetmap.org/?mlat=${h.latitude}&mlon=${h.longitude}#map=16/${h.latitude}/${h.longitude}`;
  }
}
