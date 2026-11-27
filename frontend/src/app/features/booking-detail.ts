import { Component, inject, signal, OnDestroy } from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule } from "@angular/forms";
import { ActivatedRoute, RouterLink, Router } from "@angular/router";
import { Api, Auth, money, photos } from "../core/api";
import { Badge, Icon, Editor, Field } from "../core/ui";
@Component({
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, Badge, Icon, Editor],
  template: `<main class="booking-detail" [class.container]="!manage">
      <a
        class="back-link"
        [routerLink]="manage ? '/manage/bookings' : '/account/bookings'"
        >← Kembali ke reservasi</a
      >
      @if (data(); as d) {
        <div class="section-head">
          <div>
            <span class="eyebrow">{{
              manage ? "DETAIL OPERASIONAL" : "DETAIL PERJALANAN"
            }}</span>
            <h1>{{ d.booking.code || "Reservasi #" + d.booking.id }}</h1>
            <p class="muted">
              Dibuat
              {{ d.booking.createdAt + "Z" | date: "dd MMM yyyy, HH:mm" }}
            </p>
          </div>
          <he-badge [status]="d.booking.status" />
        </div>
        <div class="checkout-grid">
          <div>
            <section class="card booking-hotel">
              <img [src]="photo(d.hotel.photos)[0]" [alt]="d.hotel.name" />
              <div>
                <span class="eyebrow">{{ d.hotel.city }}</span>
                <h2>{{ d.hotel.name }}</h2>
                <p>{{ d.hotel.address }}</p>
              </div>
            </section>
            <section class="card">
              <h2>Detail menginap</h2>
              <div class="detail-info-grid">
                <div>
                  <small>CHECK-IN</small
                  ><strong>{{ d.booking.checkIn | date: "dd MMM yyyy" }}</strong
                  ><span>Mulai {{ d.hotel.checkInTime }}</span>
                </div>
                <div>
                  <small>CHECK-OUT</small
                  ><strong>{{
                    d.booking.checkOut | date: "dd MMM yyyy"
                  }}</strong
                  ><span>Sebelum {{ d.hotel.checkOutTime }}</span>
                </div>
                <div>
                  <small>TAMU</small
                  ><strong
                    >{{ d.booking.adults }} dewasa ·
                    {{ d.booking.children }} anak</strong
                  >
                </div>
                <div>
                  <small>ZONA WAKTU</small
                  ><strong>{{ d.hotel.timezone }}</strong>
                </div>
              </div>
              <hr />
              @for (item of d.items; track item.id) {
                <h3>{{ item.quantity }} × {{ item.name }}</h3>
                <details>
                  <summary>Rincian tarif tersimpan</summary>
                  @for (
                    n of snapshot(item.priceSnapshot).nights;
                    track n.date
                  ) {
                    <p class="summary-row">
                      <span>{{ n.date }} × {{ item.quantity }}</span
                      ><span>{{ money(n.price * item.quantity) }}</span>
                    </p>
                  }
                </details>
              }
              <h3>Nama tamu utama</h3>
              @for (g of d.guests; track g.id) {
                <span class="guest-name">{{ g.name }}</span>
              }
              @if (d.assignments.length) {
                <h3>Unit kamar</h3>
                <p>{{ roomNumbers(d.assignments) }}</p>
              }
              @if (d.booking.notes) {
                <h3>Permintaan khusus</h3>
                <p>{{ d.booking.notes }}</p>
              }
              <hr />
              <p><strong>Pemesan:</strong> {{ d.booking.guestName }}</p>
              <p>{{ d.booking.email }} · {{ d.booking.phone }}</p>
              @if (d.booking.checkedInAt) {
                <p class="muted">
                  Check-in aktual:
                  {{ d.booking.checkedInAt + "Z" | date: "dd MMM yyyy, HH:mm" }}
                </p>
              }
              @if (d.booking.checkedOutAt) {
                <p class="muted">
                  Check-out aktual:
                  {{
                    d.booking.checkedOutAt + "Z" | date: "dd MMM yyyy, HH:mm"
                  }}
                </p>
              }
            </section>
            <section class="card">
              <h2>Pembayaran & refund</h2>
              @if (!d.payments.length) {
                <p class="muted">Belum ada transaksi pembayaran.</p>
              }
              @for (p of d.payments; track p.id) {
                <div class="transaction-row">
                  <div>
                    <strong>{{ p.provider }}</strong>
                    <p>{{ p.reference }}</p>
                    <small>{{ money(p.amount) }}</small>
                  </div>
                  <he-badge [status]="p.status" />
                </div>
              }
              @for (r of d.refunds; track r.id) {
                <div class="transaction-row">
                  <div>
                    <strong>Refund · {{ money(r.amount) }}</strong>
                    <p>{{ r.reference }}</p>
                    <small>{{ r.reason }}</small>
                  </div>
                  <he-badge [status]="r.status" />
                </div>
              }
              @if (d.payments.length) {
                <button class="btn secondary" (click)="receipt()">
                  Unduh bukti transaksi
                </button>
              }
            </section>
            <section class="card">
              <h2>Permintaan perubahan</h2>
              <p class="muted">
                Tanggal dan jumlah kamar dapat diajukan untuk ditinjau.
                Persetujuan hanya jika inventaris tersedia dan total pembayaran
                tetap sama; perubahan harga memerlukan pemesanan ulang.
              </p>
              @if (
                d.booking.status === "Confirmed" &&
                d.booking.cancellationHours >= 0
              ) {
                <button class="btn secondary" (click)="requestChange()">
                  Ajukan perubahan menginap
                </button>
              }
              @for (change of d.changes; track change.id) {
                <article class="transaction-row">
                  <div>
                    <strong>Permintaan #{{ change.id }}</strong>
                    <p>{{ change.reason }}</p>
                    <p>{{ changeProposal(change.proposedData) }}</p>
                    <small>{{
                      change.decisionReason ||
                        "Reservasi asli tetap berlaku sampai disetujui."
                    }}</small>
                  </div>
                  <he-badge [status]="change.status" />
                </article>
                @if (manage && change.status === "Pending") {
                  <div class="button-row">
                    <button
                      class="btn small"
                      (click)="decideChange(change.id, true)"
                    >
                      Setujui perubahan</button
                    ><button
                      class="btn secondary small"
                      (click)="decideChange(change.id, false)"
                    >
                      Tolak perubahan
                    </button>
                  </div>
                }
              }
            </section>
            <section class="card">
              <h3>Kebijakan hotel</h3>
              <p>{{ d.hotel.policies }}</p>
              <p class="muted">
                {{
                  d.booking.cancellationHours < 0
                    ? "Paket non-refundable. Pembatalan setelah konfirmasi tidak tersedia."
                    : "Pembatalan gratis hingga " +
                      d.booking.cancellationHours +
                      " jam sebelum check-in; permintaan ditinjau petugas hotel."
                }}
              </p>
              @if (d.booking.cancellationReason) {
                <p>Alasan pembatalan: {{ d.booking.cancellationReason }}</p>
              }
            </section>
            @if (d.booking.status === "Checked-out" && !manage) {
              <section class="card">
                <h2>Bagaimana pengalaman menginap Anda?</h2>
                <form (ngSubmit)="review()">
                  <label
                    >Rating<select name="rating" [(ngModel)]="rating">
                      <option [ngValue]="5">5 · Luar biasa</option>
                      <option [ngValue]="4">4 · Sangat baik</option>
                      <option [ngValue]="3">3 · Cukup</option>
                      <option [ngValue]="2">2 · Kurang</option>
                      <option [ngValue]="1">1 · Buruk</option>
                    </select></label
                  ><label
                    >Cerita Anda<textarea
                      name="review"
                      [(ngModel)]="comment"
                      maxlength="2000"
                      required
                    ></textarea></label
                  ><button class="btn" [disabled]="api.busy()">
                    Kirim ulasan
                  </button>
                </form>
              </section>
            }
          </div>
          <aside>
            <section class="card booking-summary sticky">
              <h2>Ringkasan harga</h2>
              <p class="summary-row">
                <span>Subtotal kamar</span
                ><span>{{ money(d.booking.subtotal) }}</span>
              </p>
              <p class="summary-row">
                <span>Pajak</span><span>{{ money(d.booking.tax) }}</span>
              </p>
              <p class="summary-row">
                <span>Biaya layanan</span
                ><span>{{ money(d.booking.service) }}</span>
              </p>
              <p class="summary-row">
                <span>Biaya tambahan</span
                ><span>{{ money(d.booking.extraFee) }}</span>
              </p>
              <p class="summary-row">
                <span>Diskon</span><span>{{ money(d.booking.discount) }}</span>
              </p>
              <div class="summary-total">
                <span>Total</span><strong>{{ money(d.booking.total) }}</strong>
              </div>
              @if (d.booking.status === "Pending Payment") {
                <div class="payment-deadline">
                  <he-icon name="clock" />
                  <div>
                    Selesaikan pembayaran sebelum<strong>{{
                      d.booking.expiresAt + "Z" | date: "dd MMM, HH:mm:ss"
                    }}</strong
                    ><small>Sisa waktu: {{ remaining() }}</small>
                  </div>
                </div>
                <button
                  class="btn full-width"
                  (click)="pay()"
                  [disabled]="api.busy()"
                >
                  {{
                    d.payments.length
                      ? "Lanjutkan pembayaran"
                      : "Pilih pembayaran"
                  }}
                </button>
                @if (localPayment()) {
                  <div class="sandbox-panel">
                    <strong>Mode uji lokal · tanpa uang nyata</strong>
                    <p>
                      Uji perubahan status pembayaran melalui pemroses backend.
                    </p>
                    <button
                      class="btn full-width"
                      (click)="sandbox('Paid')"
                      [disabled]="api.busy()"
                    >
                      Simulasikan pembayaran sukses
                    </button>
                    <div class="button-row">
                      <button
                        class="btn secondary small"
                        (click)="sandbox('Failed')"
                        [disabled]="api.busy()"
                      >
                        Gagal</button
                      ><button
                        class="btn secondary small"
                        (click)="sandbox('Expired')"
                        [disabled]="api.busy()"
                      >
                        Kedaluwarsa
                      </button>
                    </div>
                  </div>
                }
              }
              @if (
                d.booking.status === "Pending Payment" ||
                (d.booking.status === "Confirmed" &&
                  d.booking.cancellationHours >= 0)
              ) {
                <button
                  class="btn danger-outline full-width"
                  (click)="reasonAction('cancel')"
                >
                  Ajukan pembatalan
                </button>
              }
              @if (manage) {
                <hr />
                <span class="eyebrow">TINDAKAN PETUGAS</span>
                @if (d.booking.status === "Confirmed") {
                  <label
                    >Identitas telah diverifikasi<input
                      [(ngModel)]="identity"
                      placeholder="Referensi verifikasi (bukan foto identitas)"
                  /></label>
                  <h4>Tetapkan unit kamar</h4>
                  <div class="room-assignment">
                    @for (room of rooms(); track room.id) {
                      <label class="check-label"
                        ><input
                          type="checkbox"
                          [checked]="selectedRooms.includes(room.id)"
                          (change)="toggleRoom(room.id)"
                          [disabled]="
                            room.status !== 'Ready' ||
                            room.housekeepingStatus !== 'Inspected'
                          " />{{ room.number }} · {{ room.roomTypeName }}
                        <he-badge [status]="room.status"
                      /></label>
                    }
                  </div>
                  <button
                    class="btn full-width"
                    (click)="checkIn()"
                    [disabled]="api.busy()"
                  >
                    Proses check-in</button
                  ><button
                    class="btn secondary full-width"
                    (click)="changeDates()"
                  >
                    Ubah tanggal (harga sama)</button
                  ><button
                    class="btn secondary full-width"
                    (click)="reasonAction('no-show')"
                  >
                    Catat no-show
                  </button>
                }
                @if (d.booking.status === "Checked-in") {
                  <button
                    class="btn full-width"
                    (click)="checkOut()"
                    [disabled]="api.busy()"
                  >
                    Selesaikan check-out
                  </button>
                }
                @if (d.booking.status === "Cancellation Requested") {
                  <button
                    class="btn full-width"
                    (click)="reasonAction('approve')"
                  >
                    Setujui pembatalan</button
                  ><button
                    class="btn secondary full-width"
                    (click)="reasonAction('reject')"
                  >
                    Tolak pembatalan
                  </button>
                }
                @if (
                  d.booking.status === "Pending Payment" && !d.payments.length
                ) {
                  <button
                    class="btn secondary full-width"
                    (click)="manualPayment()"
                  >
                    Catat pembayaran manual
                  </button>
                }
              }
            </section>
          </aside>
        </div>
      } @else {
        <div class="empty">
          <div class="spinner"></div>
          <p>Memuat reservasi…</p>
        </div>
      }
    </main>
    @if (editor()) {
      <he-editor
        [title]="editor()!.title"
        [model]="editor()!.model"
        [fields]="editor()!.fields"
        [busy]="api.busy()"
        (close)="editor.set(null)"
        (save)="saveEditor($event)"
      />
    }`,
})
export class BookingDetail implements OnDestroy {
  api = inject(Api);
  auth = inject(Auth);
  route = inject(ActivatedRoute);
  router = inject(Router);
  data = signal<any>(null);
  rooms = signal<any[]>([]);
  localPayment = signal(false);
  remaining = signal("");
  editor = signal<{
    title: string;
    model: any;
    fields: Field[];
    action: (v: any) => Promise<void>;
  } | null>(null);
  manage = this.router.url.startsWith("/manage");
  money = money;
  photo = photos;
  identity = "";
  selectedRooms: number[] = [];
  rating = 5;
  comment = "";
  timer: ReturnType<typeof setInterval>;
  ticks = 0;
  constructor() {
    void this.load();
    this.timer = setInterval(() => {
      this.countdown();
      if (
        ++this.ticks % 15 === 0 &&
        this.data()?.booking.status === "Pending Payment"
      )
        void this.load();
    }, 1000);
  }
  ngOnDestroy() {
    clearInterval(this.timer);
  }
  async load() {
    const id = this.route.snapshot.params["id"];
    const code = this.route.snapshot.params["code"];
    const d = await this.api.action(() =>
      this.api.get(
        code ? "/booking-code/" + encodeURIComponent(code) : "/bookings/" + id,
      ),
    );
    if (d) {
      this.data.set(d);
      this.countdown();
      if (this.manage)
        this.rooms.set(
          await this.api.get("/manage/hotels/" + d.booking.hotelId + "/rooms"),
        );
      if (
        d.payments[0]?.provider === "LocalSandbox" &&
        d.booking.status === "Pending Payment"
      )
        this.localPayment.set(true);
    }
  }
  countdown() {
    const expires = this.data()?.booking.expiresAt;
    if (!expires) return;
    const seconds = Math.max(
      0,
      Math.floor((Date.parse(expires + "Z") - Date.now()) / 1000),
    );
    this.remaining.set(
      `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, "0")}`,
    );
  }
  snapshot(value: any) {
    try {
      const data = typeof value === "string" ? JSON.parse(value) : value;
      return {
        nights:
          data.Nights?.map((n: any) => ({ date: n.Date, price: n.Price })) ||
          data.nights ||
          [],
      };
    } catch {
      return { nights: [] };
    }
  }
  roomNumbers(list: any[]) {
    return list.map((x) => x.number).join(", ");
  }
  async pay() {
    await this.api.action(async () => {
      const p = await this.api.post(
        "/bookings/" + this.data().booking.id + "/payment",
      );
      if (p.provider === "LocalSandbox") {
        this.localPayment.set(true);
        await this.load();
      } else {
        window.location.assign(p.checkoutUrl);
      }
    });
  }
  async sandbox(result: string) {
    await this.api.action(async () => {
      await this.api.post(
        "/bookings/" + this.data().booking.id + "/sandbox-payment",
        { result },
      );
      this.localPayment.set(false);
      await this.load();
    }, "Status pembayaran diperbarui.");
  }
  reasonAction(action: string) {
    this.editor.set({
      title:
        action === "cancel"
          ? "Ajukan pembatalan"
          : action === "approve"
            ? "Setujui pembatalan"
            : action === "reject"
              ? "Tolak pembatalan"
              : "Catat no-show",
      model: { reason: "" },
      fields: [
        {
          key: "reason",
          label: "Alasan",
          type: "textarea",
          required: true,
          help:
            action === "cancel"
              ? "Estimasi refund jika disetujui: " +
                money(
                  this.data().booking.status === "Confirmed"
                    ? this.data().booking.total
                    : 0,
                )
              : undefined,
        },
      ],
      action: async (v) => {
        const id = this.data().booking.id;
        if (action === "approve" || action === "reject")
          await this.api.post("/manage/bookings/" + id + "/cancellation", {
            ...v,
            approve: action === "approve",
          });
        else
          await this.api.post(
            (action === "cancel" ? "/bookings/" : "/manage/bookings/") +
              id +
              "/" +
              action,
            v,
          );
        await this.load();
      },
    });
  }
  requestChange() {
    const d = this.data();
    const model: any = {
      checkIn: d.booking.checkIn.slice(0, 10),
      checkOut: d.booking.checkOut.slice(0, 10),
      reason: "",
    };
    for (const item of d.items) model["qty" + item.roomTypeId] = item.quantity;
    const fields: Field[] = [
      {
        key: "checkIn",
        label: "Usulan check-in",
        type: "date",
        required: true,
      },
      {
        key: "checkOut",
        label: "Usulan check-out",
        type: "date",
        required: true,
      },
      ...d.items.map((item: any) => ({
        key: "qty" + item.roomTypeId,
        label: item.name + " · Jumlah kamar",
        type: "number",
        min: 1,
        max: 20,
        required: true,
      })),
      {
        key: "reason",
        label: "Alasan perubahan",
        type: "textarea",
        required: true,
      },
    ];
    this.editor.set({
      title: "Ajukan perubahan reservasi",
      model,
      fields,
      action: async (v) => {
        await this.api.post("/bookings/" + d.booking.id + "/change-requests", {
          checkIn: v.checkIn,
          checkOut: v.checkOut,
          reason: v.reason,
          items: d.items.map((item: any) => ({
            roomTypeId: item.roomTypeId,
            quantity: v["qty" + item.roomTypeId],
            ratePlanId: this.snapshotPlan(item.priceSnapshot),
          })),
        });
        await this.load();
      },
    });
  }
  snapshotPlan(value: any) {
    try {
      const d = typeof value === "string" ? JSON.parse(value) : value;
      return d.RatePlanId ?? d.ratePlanId ?? null;
    } catch {
      return null;
    }
  }
  changeProposal(value: any) {
    try {
      const d = typeof value === "string" ? JSON.parse(value) : value;
      return (
        (d.CheckIn || d.checkIn).slice(0, 10) +
        " → " +
        (d.CheckOut || d.checkOut).slice(0, 10) +
        " · " +
        (d.Items || d.items)
          .map((x: any) => (x.Quantity || x.quantity) + " kamar")
          .join(", ")
      );
    } catch {
      return "";
    }
  }
  decideChange(requestId: number, approve: boolean) {
    this.editor.set({
      title: approve ? "Setujui perubahan" : "Tolak perubahan",
      model: { reason: "" },
      fields: [
        {
          key: "reason",
          label: "Alasan keputusan",
          type: "textarea",
          required: true,
        },
      ],
      action: async (v) => {
        await this.api.post(
          "/manage/bookings/" +
            this.data().booking.id +
            "/change-requests/" +
            requestId +
            "/decision",
          { ...v, approve },
        );
        await this.load();
      },
    });
  }
  changeDates() {
    this.editor.set({
      title: "Ubah periode menginap",
      model: {
        checkIn: this.data().booking.checkIn.slice(0, 10),
        checkOut: this.data().booking.checkOut.slice(0, 10),
        reason: "",
      },
      fields: [
        { key: "checkIn", label: "Check-in", type: "date", required: true },
        { key: "checkOut", label: "Check-out", type: "date", required: true },
        {
          key: "reason",
          label: "Alasan perubahan",
          type: "textarea",
          required: true,
        },
      ],
      action: async (v) => {
        await this.api.put(
          "/manage/bookings/" + this.data().booking.id + "/dates",
          v,
        );
        await this.load();
      },
    });
  }
  manualPayment() {
    this.editor.set({
      title: "Verifikasi pembayaran manual",
      model: { reference: "", reason: "" },
      fields: [
        {
          key: "reference",
          label: "Referensi bukti tunai / transfer",
          required: true,
        },
        {
          key: "reason",
          label: "Metode dan catatan verifikasi",
          type: "textarea",
          required: true,
        },
      ],
      action: async (v) => {
        await this.api.post(
          "/manage/bookings/" + this.data().booking.id + "/manual-payment",
          v,
        );
        await this.load();
      },
    });
  }
  async saveEditor(v: any) {
    const action = this.editor()?.action;
    if (action)
      await this.api.action(async () => {
        await action(v);
        this.editor.set(null);
      }, "Perubahan berhasil disimpan.");
  }
  toggleRoom(id: number) {
    this.selectedRooms = this.selectedRooms.includes(id)
      ? this.selectedRooms.filter((x) => x !== id)
      : [...this.selectedRooms, id];
  }
  async checkIn() {
    await this.api.action(async () => {
      await this.api.post(
        "/manage/bookings/" + this.data().booking.id + "/check-in",
        { roomIds: this.selectedRooms, identityReference: this.identity },
      );
      await this.load();
    }, "Check-in berhasil.");
  }
  async checkOut() {
    await this.api.action(async () => {
      await this.api.post(
        "/manage/bookings/" + this.data().booking.id + "/check-out",
      );
      await this.load();
    }, "Check-out berhasil.");
  }
  async receipt() {
    await this.api.action(() =>
      this.api.download(
        "/bookings/" + this.data().booking.id + "/receipt",
        "bukti-transaksi.txt",
      ),
    );
  }
  async review() {
    await this.api.action(
      () =>
        this.api.post("/reviews/" + this.data().booking.id, {
          rating: this.rating,
          comment: this.comment,
        }),
      "Ulasan tersimpan. Terima kasih!",
    );
  }
}
