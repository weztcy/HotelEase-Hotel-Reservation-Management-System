import { inject } from "@angular/core";
import { Routes, Router, CanActivateFn } from "@angular/router";
import { Auth } from "./core/api";
const signedIn: CanActivateFn = async (_, state) => {
  const auth = inject(Auth),
    router = inject(Router);
  await auth.ready;
  return auth.user()
    ? true
    : router.createUrlTree(["/login"], {
        queryParams: { returnUrl: state.url },
      });
};
const staff: CanActivateFn = async () => {
  const auth = inject(Auth),
    router = inject(Router);
  await auth.ready;
  return auth.staff() ? true : router.createUrlTree(["/login"]);
};
const admin: CanActivateFn = async () => {
  const auth = inject(Auth),
    router = inject(Router);
  await auth.ready;
  return auth.user()?.role === "Admin" ? true : router.createUrlTree(["/"]);
};
export const routes: Routes = [
  {
    path: "",
    pathMatch: "full",
    loadComponent: () => import("./features/discover").then((m) => m.Discover),
  },
  {
    path: "hotels",
    loadComponent: () => import("./features/discover").then((m) => m.Discover),
  },
  {
    path: "hotels/:slug",
    loadComponent: () => import("./features/hotel").then((m) => m.HotelPage),
  },
  ...[
    "login",
    "register",
    "forgot-password",
    "reset-password",
    "verify-email",
  ].map((path) => ({
    path,
    loadComponent: () => import("./features/account").then((m) => m.AccessPage),
  })),
  {
    path: "checkout/:selectionId",
    canActivate: [signedIn],
    loadComponent: () => import("./features/checkout").then((m) => m.Checkout),
  },
  {
    path: "payment/:id",
    canActivate: [signedIn],
    loadComponent: () =>
      import("./features/booking-detail").then((m) => m.BookingDetail),
  },
  {
    path: "booking/:code",
    canActivate: [signedIn],
    loadComponent: () =>
      import("./features/booking-detail").then((m) => m.BookingDetail),
  },
  {
    path: "account/profile",
    canActivate: [signedIn],
    loadComponent: () =>
      import("./features/account").then((m) => m.ProfilePage),
  },
  {
    path: "account/bookings",
    canActivate: [signedIn],
    loadComponent: () => import("./features/account").then((m) => m.MyBookings),
  },
  {
    path: "account/bookings/:id",
    canActivate: [signedIn],
    loadComponent: () =>
      import("./features/booking-detail").then((m) => m.BookingDetail),
  },
  {
    path: "manage",
    canActivate: [staff],
    loadComponent: () =>
      import("./features/workspace").then((m) => m.Workspace),
    children: [
      { path: "", pathMatch: "full", redirectTo: "dashboard" },
      {
        path: "bookings/:id",
        loadComponent: () =>
          import("./features/booking-detail").then((m) => m.BookingDetail),
      },
      {
        path: "**",
        loadComponent: () =>
          import("./features/manager").then((m) => m.ManagerPage),
      },
    ],
  },
  {
    path: "admin",
    canActivate: [admin],
    loadComponent: () =>
      import("./features/workspace").then((m) => m.Workspace),
    children: [
      { path: "", pathMatch: "full", redirectTo: "dashboard" },
      {
        path: "**",
        loadComponent: () =>
          import("./features/admin").then((m) => m.AdminPage),
      },
    ],
  },
  {
    path: "**",
    loadComponent: () => import("./features/not-found").then((m) => m.NotFound),
  },
];
