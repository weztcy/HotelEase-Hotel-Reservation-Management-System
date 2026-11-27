import { registerLocaleData } from "@angular/common";
import localeId from "@angular/common/locales/id";
import { bootstrapApplication } from "@angular/platform-browser";
import { provideRouter } from "@angular/router";
import { provideHttpClient, withInterceptors } from "@angular/common/http";
import { LOCALE_ID, provideZonelessChangeDetection } from "@angular/core";
import { App } from "./app/app";
import { routes } from "./app/routes";
import { authInterceptor } from "./app/core/api";
registerLocaleData(localeId);
bootstrapApplication(App, {
  providers: [
    provideZonelessChangeDetection(),
    { provide: LOCALE_ID, useValue: "id-ID" },
    provideRouter(routes),
    provideHttpClient(withInterceptors([authInterceptor])),
  ],
}).catch(console.error);
