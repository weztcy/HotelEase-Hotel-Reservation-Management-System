import { Component, Input, Output, EventEmitter } from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule } from "@angular/forms";
@Component({
  selector: "he-icon",
  standalone: true,
  template: `<svg
    width="20"
    height="20"
    viewBox="0 0 24 24"
    fill="none"
    stroke="currentColor"
    stroke-width="1.6"
    stroke-linecap="round"
    stroke-linejoin="round"
    aria-hidden="true"
  >
    <path [attr.d]="paths[name] || paths['grid']" />
  </svg>`,
})
export class Icon {
  @Input() name = "grid";
  paths: Record<string, string> = {
    search: "m21 21-5-5 M18 10a8 8 0 1 1-16 0 8 8 0 0 1 16 0",
    pin: "M20 10c0 6-8 12-8 12S4 16 4 10a8 8 0 1 1 16 0 M15 10a3 3 0 1 1-6 0 3 3 0 0 1 6 0",
    calendar: "M4 5h16v16H4z M4 10h16 M8 3v4 M16 3v4",
    users:
      "M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2 M13 7a4 4 0 1 1-8 0 4 4 0 0 1 8 0 M20 21v-2a4 4 0 0 0-3-3.87 M16 3a4 4 0 0 1 0 8",
    arrow: "M4 12h16 M14 6l6 6-6 6",
    grid: "M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z",
    bed: "M3 18V7 M3 12h18v8 M3 16h18 M7 12V8h10v4",
    check: "m5 12 4 4L19 6",
    wallet: "M3 6h17v15H3z M3 6V3h14v3 M15 11h6v6h-6z",
    building:
      "M4 22V3h16v19 M8 7h2 M14 7h2 M8 11h2 M14 11h2 M8 15h2 M14 15h2 M10 22v-4h4v4",
    chart: "M3 3v18h18 M7 16v-4 M12 16V7 M17 16V4",
    clean: "m4 20 5-9 5 3-5 8z M12 12l6-9 M15 6l4 2 M3 17l7 4",
    logout: "M9 3H3v18h6 M9 12h12 M17 8l4 4-4 4",
    star: "m12 3 3 6 7 1-5 5 1 7-6-3-6 3 1-7-5-5 7-1z",
    shield: "M12 2l9 4v6c0 6-9 10-9 10S3 18 3 12V6z M8 12l3 3 5-6",
    menu: "M3 6h18 M3 12h18 M3 18h18",
    clock: "M22 12a10 10 0 1 1-20 0 10 10 0 0 1 20 0 M12 6v6l4 2",
    heart: "M20 5c-4-4-8 1-8 1S8 1 4 5s-1 7 8 15c9-8 12-11 8-15",
    settings:
      "M12 8a4 4 0 1 1 0 8 4 4 0 0 1 0-8 M12 2v3 M12 19v3 M2 12h3 M19 12h3 M5 5l2 2 M17 17l2 2 M5 19l2-2 M17 7l2-2",
  };
}
@Component({
  selector: "he-badge",
  standalone: true,
  template: `<span
    class="badge"
    [class.positive]="positive"
    [class.negative]="negative"
    >{{ label }}</span
  >`,
})
export class Badge {
  @Input() status = "";
  get label() {
    return (
      (
        {
          "Pending Payment": "Menunggu bayar",
          Confirmed: "Terkonfirmasi",
          "Checked-in": "Menginap",
          "Checked-out": "Selesai",
          "Cancellation Requested": "Pengajuan batal",
          Cancelled: "Dibatalkan",
          Expired: "Kedaluwarsa",
          Paid: "Lunas",
          Failed: "Gagal",
          Refunded: "Dikembalikan",
          Ready: "Siap",
          Occupied: "Terisi",
          Cleaning: "Dibersihkan",
          "To Clean": "Perlu dibersihkan",
          Clean: "Bersih",
          Inspected: "Lolos inspeksi",
          Active: "Aktif",
          Draft: "Draft",
          "Pending Review": "Menunggu tinjauan",
          Suspended: "Ditangguhkan",
          Rejected: "Ditolak",
          Maintenance: "Perbaikan",
          Processed: "Diproses",
          Pending: "Menunggu",
        } as Record<string, string>
      )[this.status] || this.status
    );
  }
  get positive() {
    return [
      "Confirmed",
      "Checked-out",
      "Paid",
      "Active",
      "Ready",
      "Inspected",
      "Processed",
      "Sent",
    ].includes(this.status);
  }
  get negative() {
    return [
      "Cancelled",
      "Expired",
      "Failed",
      "Suspended",
      "Rejected",
      "Out of Order",
    ].includes(this.status);
  }
}
export interface Field {
  key: string;
  label: string;
  type?: string;
  required?: boolean;
  options?: { value: any; label: string }[];
  min?: number;
  max?: number;
  help?: string;
}
@Component({
  selector: "he-editor",
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `<div class="modal-backdrop" (click)="close.emit()">
    <section
      class="modal"
      role="dialog"
      aria-modal="true"
      [attr.aria-label]="title"
      (click)="$event.stopPropagation()"
    >
      <div class="section-head">
        <h2>{{ title }}</h2>
        <button class="icon-btn" aria-label="Tutup" (click)="close.emit()">
          ✕
        </button>
      </div>
      <form (ngSubmit)="save.emit(model)">
        <div class="form-grid">
          @for (field of fields; track field.key) {
            <label [class.full]="field.type === 'textarea'"
              >{{ field.label }}
              @if (field.type === "textarea") {
                <textarea
                  [(ngModel)]="model[field.key]"
                  [name]="field.key"
                  [required]="!!field.required"
                  rows="3"
                ></textarea>
              } @else if (field.type === "select") {
                <select
                  [(ngModel)]="model[field.key]"
                  [name]="field.key"
                  [required]="!!field.required"
                >
                  @for (opt of field.options; track opt.value) {
                    <option [ngValue]="opt.value">{{ opt.label }}</option>
                  }
                </select>
              } @else if (field.type === "checkbox") {
                <input
                  type="checkbox"
                  [(ngModel)]="model[field.key]"
                  [name]="field.key"
                />
              } @else {
                <input
                  [type]="field.type || 'text'"
                  [(ngModel)]="model[field.key]"
                  [name]="field.key"
                  [required]="!!field.required"
                  [attr.step]="field.type === 'number' ? 'any' : null"
                  [min]="field.min ?? null"
                  [max]="field.max ?? null"
                />
              }
              @if (field.help) {
                <small>{{ field.help }}</small>
              }
            </label>
          }
        </div>
        <div class="modal-actions">
          <button type="button" class="btn secondary" (click)="close.emit()">
            Batal</button
          ><button class="btn" [disabled]="busy">
            {{ busy ? "Menyimpan…" : "Simpan" }}
          </button>
        </div>
      </form>
    </section>
  </div>`,
})
export class Editor {
  @Input() title = "Edit";
  @Input() model: any = {};
  @Input() fields: Field[] = [];
  @Input() busy = false;
  @Output() close = new EventEmitter<void>();
  @Output() save = new EventEmitter<any>();
}
