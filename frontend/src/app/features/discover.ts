import { Component, inject, signal } from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule } from "@angular/forms";
import { ActivatedRoute, Router, RouterLink } from "@angular/router";
import { Api, isoDay, money, photos, query } from "../core/api";
import { Icon } from "../core/ui";
@Component({
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, Icon],
  template: `<main>
    <section class="hero">
      <img
        class="hero-image"
        src="https://images.unsplash.com/photo-1571896349842-33c89424de2d?auto=format&fit=crop&w=2000&q=85"
        alt="Kolam renang di antara taman tropis hotel"
      />
      <div class="hero-shade"></div>
      <div class="hero-content">
        <span class="eyebrow light"
          ><span class="tiny-line"></span> PERJALANAN BAIK DIMULAI DARI
          SINI</span
        >
        <h1>Temukan tempat.<br />Rasakan <em>nyamannya.</em></h1>
        <p>
          Dari liburan singkat hingga perjalanan panjang,<br />ada tempat
          istimewa yang menunggu Anda.
        </p>
        <div class="hero-note">
          <span class="note-icon"><he-icon name="check" /></span
          ><span
            >Pilihan menginap, lebih personal.<small
              >Reservasi mudah. Perjalanan tanpa khawatir.</small
            ></span
          >
        </div>
      </div>
      <span class="hero-location"
        ><he-icon name="pin" /> Seminyak, Bali <span>—</span> Indonesia</span
      >
      <div class="hero-number">01 <span>/ 03</span></div>
    </section>
    <div class="container search-wrap">
      <form class="search-panel" (ngSubmit)="search()">
        <label class="destination"
          ><span><he-icon name="pin" /> DESTINASI</span
          ><input
            name="destination"
            [(ngModel)]="criteria.q"
            placeholder="Mau menginap di mana?"
            list="cities"
          /><datalist id="cities">
            <option>Bali</option>
            <option>Yogyakarta</option>
            <option>Jakarta</option>
            <option>Bandung</option>
          </datalist></label
        ><label
          ><span><he-icon name="calendar" /> CHECK-IN</span
          ><input
            type="date"
            name="checkIn"
            [(ngModel)]="criteria.checkIn"
            [min]="today"
            required /></label
        ><label
          ><span><he-icon name="calendar" /> CHECK-OUT</span
          ><input
            type="date"
            name="checkOut"
            [(ngModel)]="criteria.checkOut"
            [min]="criteria.checkIn"
            required /></label
        ><label class="guest-picker"
          ><span><he-icon name="users" /> TAMU & KAMAR</span
          ><button
            type="button"
            (click)="guestOpen = !guestOpen"
            [attr.aria-expanded]="guestOpen"
          >
            {{ criteria.adults + criteria.children }} tamu ·
            {{ criteria.rooms }} kamar <span>⌄</span>
          </button>
          @if (guestOpen) {
            <div class="guest-pop">
              @for (key of guestKeys; track key.key) {
                <label
                  >{{ key.label
                  }}<input
                    type="number"
                    [name]="key.key"
                    [(ngModel)]="criteria[key.key]"
                    [min]="key.min"
                    max="20"
                    required
                /></label>
              }
              <button
                type="button"
                class="btn small"
                (click)="guestOpen = false"
              >
                Selesai
              </button>
            </div>
          }</label
        ><button class="btn search-btn" [disabled]="loading()">
          <he-icon name="search" />{{ loading() ? "Mencari…" : "Cari hotel" }}
        </button>
      </form>
    </div>
    <section class="container discovery">
      <div class="section-head">
        <div>
          <span class="eyebrow">MENGINAP DENGAN CERITA</span>
          <h2>
            {{
              searched()
                ? "Penginapan untuk perjalanan Anda"
                : "Tempat istimewa, pilihan Anda."
            }}
          </h2>
          <p class="muted">
            {{
              searched()
                ? results().length + " hotel tersedia sesuai pencarian Anda."
                : "Temukan kenyamanan baru di destinasi yang Anda sukai."
            }}
          </p>
        </div>
        <div class="view-meta">
          <span class="live-dot"></span> Ketersediaan langsung
        </div>
      </div>
      <div class="discover-grid">
        <aside class="filters" [class.mobile-visible]="filtersOpen">
          <div class="section-head">
            <h3>Sesuaikan pilihan</h3>
            <button class="text-btn" (click)="resetFilters()">Reset</button>
          </div>
          <hr />
          <h4>Fasilitas favorit</h4>
          @for (f of facilities; track f) {
            <label class="check-label"
              ><input
                type="checkbox"
                [checked]="chosenFacilities.includes(f)"
                (change)="toggleFacility(f)"
              />{{ f }}</label
            >
          }
          <hr />
          <label
            >Tipe kamar<input
              [(ngModel)]="criteria.roomType"
              placeholder="Contoh: Deluxe"
              (change)="search()"
          /></label>
          <div class="filter-note">
            <he-icon name="shield" /><strong>Tenang dari awal.</strong>
            <p>
              Harga transparan, konfirmasi langsung, dan kebijakan yang jelas.
            </p>
          </div>
        </aside>
        <div class="hotel-results">
          <div class="results-toolbar">
            <button
              class="text-btn filter-toggle"
              (click)="filtersOpen = !filtersOpen"
            >
              {{ filtersOpen ? "Tutup filter" : "Filter" }}
            </button>
            <span
              >{{ results().length }} penginapan
              <span class="muted"
                >· {{ criteria.adults + criteria.children }} tamu</span
              ></span
            ><label class="sort-label"
              >Urutkan:
              <select [(ngModel)]="criteria.sort" (change)="search()">
                <option value="price">Harga terendah</option>
                <option value="price-desc">Harga tertinggi</option>
                <option value="popular">Paling populer</option>
                <option value="rating">Rating terbaik</option>
              </select></label
            >
          </div>
          @if (loading()) {
            <div class="empty">
              <div class="spinner"></div>
              <p>Mencari tempat terbaik untuk Anda…</p>
            </div>
          } @else if (results().length === 0) {
            <div class="empty card">
              <he-icon name="search" />
              <h3>Belum menemukan tempat yang pas.</h3>
              <p>Coba destinasi, tanggal, atau jumlah kamar lain.</p>
              <button class="btn secondary" (click)="resetFilters()">
                Hapus filter
              </button>
            </div>
          } @else {
            <div class="hotel-cards">
              @for (item of results(); track item.hotel.id) {
                <article class="hotel-card">
                  <a
                    class="hotel-photo"
                    [routerLink]="['/hotels', item.hotel.slug]"
                    [queryParams]="criteria"
                    ><img
                      [src]="photo(item.hotel.photos)[0]"
                      [alt]="item.hotel.name"
                      loading="lazy"
                    /><span class="image-tag">{{ item.hotel.city }}</span></a
                  >
                  <div class="hotel-card-body">
                    <div class="hotel-top">
                      <span class="tiny-label">PILIHAN MENGINAP</span>
                      @if (item.rating) {
                        <span class="rating"
                          ><he-icon name="star" />{{
                            item.rating | number: "1.1-1"
                          }}</span
                        >
                      } @else {
                        <span class="new-label">Baru di HotelEase</span>
                      }
                    </div>
                    <a
                      class="hotel-title"
                      [routerLink]="['/hotels', item.hotel.slug]"
                      [queryParams]="criteria"
                      ><h3>{{ item.hotel.name }}</h3></a
                    >
                    <p class="hotel-address">
                      <he-icon name="pin" />{{ item.hotel.city }}, Indonesia
                    </p>
                    <div class="facility-pills">
                      @for (
                        f of item.hotel.facilities.split(",").slice(0, 3);
                        track f
                      ) {
                        <span>{{ f }}</span>
                      }
                    </div>
                    <div class="hotel-price">
                      <div>
                        <small>Total {{ nights }} malam · termasuk pajak</small
                        ><strong>{{ money(item.price) }}</strong
                        ><span class="availability"
                          >{{ item.available }} kamar tersedia</span
                        >
                      </div>
                      <a
                        class="round-arrow"
                        [routerLink]="['/hotels', item.hotel.slug]"
                        [queryParams]="criteria"
                        [attr.aria-label]="'Lihat ' + item.hotel.name"
                        ><he-icon name="arrow"
                      /></a>
                    </div>
                  </div>
                </article>
              }
            </div>
          }
        </div>
      </div>
    </section>
    <section class="container destination-section">
      <div>
        <span class="eyebrow">KE MANA SELANJUTNYA?</span>
        <h2>Ikuti rasa ingin tahu Anda.</h2>
      </div>
      <div class="destination-chips">
        @for (
          city of ["Bali", "Yogyakarta", "Jakarta", "Bandung"];
          track city
        ) {
          <button (click)="chooseCity(city)">
            <he-icon name="pin" />{{ city }}<he-icon name="arrow" />
          </button>
        }
      </div>
    </section>
    <section class="promise-strip container">
      <div>
        <he-icon name="shield" />
        <h3>Pesan dengan tenang</h3>
        <p>Transaksi tercatat dan status mudah ditelusuri.</p>
      </div>
      <div>
        <he-icon name="bed" />
        <h3>Kamar yang benar-benar tersedia</h3>
        <p>Ketersediaan diperiksa untuk setiap malam Anda.</p>
      </div>
      <div>
        <he-icon name="heart" />
        <h3>Dirancang untuk Anda</h3>
        <p>Semua detail menginap dalam satu tempat.</p>
      </div>
    </section>
  </main>`,
})
export class Discover {
  api = inject(Api);
  route = inject(ActivatedRoute);
  router = inject(Router);
  today = isoDay();
  results = signal<any[]>([]);
  loading = signal(true);
  searched = signal(false);
  filtersOpen = false;
  guestOpen = false;
  criteria: any = {
    q: "",
    checkIn: isoDay(1),
    checkOut: isoDay(3),
    adults: 2,
    children: 0,
    rooms: 1,
    sort: "price",
    roomType: "",
  };
  chosenFacilities: string[] = [];
  facilities = [
    "Wi-Fi",
    "Kolam renang",
    "Sarapan",
    "Parkir",
    "Restoran",
    "Spa",
  ];
  guestKeys = [
    { key: "adults", label: "Dewasa", min: 1 },
    { key: "children", label: "Anak-anak", min: 0 },
    { key: "rooms", label: "Kamar", min: 1 },
  ];
  money = money;
  photo = photos;
  constructor() {
    this.route.queryParams.subscribe((p) => {
      this.criteria = {
        ...this.criteria,
        ...p,
        adults: Number(p["adults"] || 2),
        children: Number(p["children"] || 0),
        rooms: Number(p["rooms"] || 1),
      };
      this.chosenFacilities = (p["facility"] || "").split(",").filter(Boolean);
      this.searched.set(Object.keys(p).length > 0);
      void this.load();
    });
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
  async load() {
    this.loading.set(true);
    const data = await this.api.action(() =>
      this.api.get(
        "/hotels?" +
          query({
            ...this.criteria,
            facility: this.chosenFacilities.join(","),
          }),
      ),
    );
    this.results.set(data || []);
    this.loading.set(false);
  }
  search() {
    this.guestOpen = false;
    if (this.criteria.checkOut <= this.criteria.checkIn) {
      this.api.error.set("Check-out harus setelah check-in.");
      return;
    }
    void this.router.navigate(["/hotels"], {
      queryParams: {
        ...this.criteria,
        facility: this.chosenFacilities.join(","),
      },
    });
  }
  toggleFacility(f: string) {
    this.chosenFacilities = this.chosenFacilities.includes(f)
      ? this.chosenFacilities.filter((x) => x !== f)
      : [...this.chosenFacilities, f];
    this.search();
  }
  resetFilters() {
    this.chosenFacilities = [];
    this.criteria.roomType = "";
    this.search();
  }
  chooseCity(city: string) {
    this.criteria.q = city;
    this.search();
  }
}
