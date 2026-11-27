import { Component, Input, Output, EventEmitter } from "@angular/core";
import { CommonModule } from "@angular/common";
import { Badge } from "./ui";
import { money } from "./api";
export interface Column {
  key: string;
  label: string;
  type?: string;
}
@Component({
  selector: "he-table",
  standalone: true,
  imports: [CommonModule, Badge],
  template: `<div class="table-wrap">
    <table>
      <thead>
        <tr>
          @for (col of columns; track col.key) {
            <th>{{ col.label }}</th>
          }
          @if (actions.length) {
            <th class="right">Tindakan</th>
          }
        </tr>
      </thead>
      <tbody>
        @for (row of rows; track $index) {
          <tr>
            @for (col of columns; track col.key) {
              <td>
                @switch (col.type) {
                  @case ("status") {
                    <he-badge [status]="row[col.key] || '—'" />
                  }
                  @case ("money") {
                    <span class="nowrap">{{ money(row[col.key]) }}</span>
                  }
                  @case ("date") {
                    <span class="nowrap">{{
                      row[col.key] | date: "dd MMM yyyy"
                    }}</span>
                  }
                  @case ("bool") {
                    <he-badge
                      [status]="row[col.key] ? 'Active' : 'Suspended'"
                    />
                  }
                  @case ("json") {
                    <details>
                      <summary>Lihat detail</summary>
                      <pre>{{ json(row[col.key]) }}</pre>
                    </details>
                  }
                  @default {
                    <span [class.primary-cell]="$first">{{
                      row[col.key] ?? "—"
                    }}</span>
                  }
                }
              </td>
            }
            @if (actions.length) {
              <td>
                <div class="table-actions">
                  @for (a of actions; track a.key) {
                    <button
                      class="text-btn"
                      (click)="action.emit({ key: a.key, row })"
                    >
                      {{ a.label }}
                    </button>
                  }
                </div>
              </td>
            }
          </tr>
        } @empty {
          <tr>
            <td [attr.colspan]="columns.length + 1">
              <div class="empty"><p>Belum ada data untuk ditampilkan.</p></div>
            </td>
          </tr>
        }
      </tbody>
    </table>
  </div>`,
})
export class Table {
  @Input() columns: Column[] = [];
  @Input() rows: any[] = [];
  @Input() actions: { key: string; label: string }[] = [];
  @Output() action = new EventEmitter<{ key: string; row: any }>();
  money = money;
  json(v: any) {
    try {
      return JSON.stringify(typeof v === "string" ? JSON.parse(v) : v, null, 2);
    } catch {
      return v;
    }
  }
}
