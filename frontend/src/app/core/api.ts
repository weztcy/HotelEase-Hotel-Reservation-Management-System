import { inject, Injectable, signal } from "@angular/core";
import { HttpClient, HttpInterceptorFn } from "@angular/common/http";
import { Router } from "@angular/router";
import { firstValueFrom, catchError, throwError } from "rxjs";
export interface Account {
  id: number;
  name: string;
  email: string;
  phone: string;
  role: string;
  active: boolean;
  verified: boolean;
}
function camel(value: any): any {
  if (Array.isArray(value)) return value.map(camel);
  if (value && typeof value === "object")
    return Object.fromEntries(
      Object.entries(value).map(([key, v]) => [
        key.charAt(0).toLowerCase() + key.slice(1),
        camel(v),
      ]),
    );
  return value;
}
@Injectable({ providedIn: "root" })
export class Api {
  private http = inject(HttpClient);
  message = signal("");
  error = signal("");
  busy = signal(false);
  async get<T = any>(path: string): Promise<T> {
    return camel(await firstValueFrom(this.http.get("/api" + path)));
  }
  async post<T = any>(path: string, body: any = {}): Promise<T> {
    return camel(await firstValueFrom(this.http.post("/api" + path, body)));
  }
  async put<T = any>(path: string, body: any): Promise<T> {
    return camel(await firstValueFrom(this.http.put("/api" + path, body)));
  }
  async action<T>(
    work: () => Promise<T>,
    success = "",
  ): Promise<T | undefined> {
    this.error.set("");
    this.busy.set(true);
    try {
      const result = await work();
      if (success) this.toast(success);
      return result;
    } catch (e: any) {
      this.error.set(
        e?.error?.message || e?.message || "Koneksi gagal. Coba kembali.",
      );
      return undefined;
    } finally {
      this.busy.set(false);
    }
  }
  toast(text: string) {
    this.message.set(text);
    setTimeout(() => this.message.set(""), 5000);
  }
  async download(path: string, name: string) {
    const blob = await firstValueFrom(
      this.http.get("/api" + path, { responseType: "blob" }),
    );
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = name;
    a.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  }
}
@Injectable({ providedIn: "root" })
export class Auth {
  api = inject(Api);
  router = inject(Router);
  user = signal<Account | null>(null);
  hotels = signal<any[]>([]);
  ready: Promise<void>;
  constructor() {
    this.ready = this.restore();
  }
  async restore() {
    if (!sessionStorage.getItem("he-token")) return;
    try {
      const data = await this.api.get("/auth/me");
      this.user.set(data.user);
      this.hotels.set(data.hotels);
    } catch {
      sessionStorage.removeItem("he-token");
      this.user.set(null);
    }
  }
  async accept(data: any) {
    sessionStorage.setItem("he-token", data.token);
    this.user.set(data.user);
    await this.restore();
  }
  async logout() {
    await this.api.action(async () => {
      await this.api.post("/auth/logout");
      sessionStorage.removeItem("he-token");
      this.user.set(null);
      this.hotels.set([]);
      await this.router.navigateByUrl("/");
    });
  }
  staff() {
    return this.user()?.role === "Admin" || this.hotels().length > 0;
  }
}
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const token = sessionStorage.getItem("he-token");
  if (token && request.url.startsWith("/api/"))
    request = request.clone({
      setHeaders: { Authorization: "Bearer " + token },
    });
  return next(request).pipe(catchError((e) => throwError(() => e)));
};
export const money = (value: number) =>
  new Intl.NumberFormat("id-ID", {
    style: "currency",
    currency: "IDR",
    maximumFractionDigits: 0,
  }).format(value || 0);
export function isoDay(offset = 0) {
  const date = new Date();
  date.setDate(date.getDate() + offset);
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}-${String(date.getDate()).padStart(2, "0")}`;
}
export const photos = (value: string) =>
  value
    ?.split(/[\n,]+/)
    .map((x) => x.trim())
    .filter(Boolean) || [];
export const query = (value: Record<string, any>) =>
  new URLSearchParams(
    Object.entries(value)
      .filter(([, v]) => v !== null && v !== undefined && v !== "")
      .map(([k, v]) => [k, String(v)]),
  ).toString();
