# HotelEase — API Documentation

**HotelEase** is a multi-property hotel reservation and operations management platform. The backend API provides all business services for room search and booking by guests (*Customer*), daily hotel operations (*Manager*, *FrontDesk*, *Housekeeping*), payment integration (*LocalSandbox* and *Midtrans Sandbox*), rate plan and rate calendar management, occupancy and financial reporting, as well as platform-level moderation and auditing (*Admin*).

- **Language & Runtime:** C# / .NET 10 (`net10.0`)
- **Framework:** ASP.NET Core Minimal APIs (`Microsoft.NET.Sdk.Web`)
- **Database:** MySQL 8.4 (`MySqlConnector` 2.6.2 + `Dapper` 2.1.66)
- **Background Worker:** `OperationsWorker` (20-second interval for reservation expiration, D-1 check-in reminders, and SMTP email queue delivery)
- **Default Port:** `8080` (internal container), mapped to `127.0.0.1:5270` via Docker Compose (`BACKEND_PORT=5270`), and accessed through the Nginx reverse proxy at `http://localhost:4270` (`FRONTEND_PORT=4270`)

---

## 1. General Information & Base URL

### 1.1 Base URL
| Environment | Base URL | Notes |
| :--- | :--- | :--- |
| **Backend Direct (Docker)** | `http://localhost:5270` | Default host port `BACKEND_PORT` (`5270 -> 8080`) from `compose.yaml` |
| **Via Frontend Nginx Proxy (Docker)** | `http://localhost:4270` | Nginx forwards `/api/*` and `/media/*` to `http://backend:8080` |
| **Via Angular Dev Proxy** | `http://localhost:4200` | `frontend/proxy.conf.json` forwards `/api` and `/media` to `http://localhost:5270` |
| **API Route Prefix** | `/api` | All API endpoints are under the `/api` prefix (static photo files at `/media/{hotelId}/{filename}`) |

### 1.2 Request & Response Format
- **General Content-Type:** `application/json` (UTF-8). JSON binding in ASP.NET Core Minimal APIs uses default *camelCase* rules (`JsonSerializerDefaults.Web`, case-insensitive when reading request bodies).
- **Multipart Upload:** `multipart/form-data` is used specifically on `POST /api/manage/hotels/{hotelId}/media` with a file field named `file`.
- **File Downloads:**
  - `GET /api/bookings/{id}/receipt` returns `text/plain` (`receipt-{id}.txt`).
  - `GET /api/manage/hotels/{hotelId}/report.csv` returns `text/csv` with UTF-8 BOM (`\uFEFF`) (`hotelease-report-{hotelId}.csv`).
- **Timestamp & Date Format:**
  - Database timestamps are stored in UTC (`DATETIME(6)` / `UTC_TIMESTAMP(6)`) and serialized as ISO 8601 UTC (e.g., `2026-11-27T07:30:00Z` or `2026-11-27T07:30:00.123456`).
  - Stay dates (`checkIn`, `checkOut`, `start`, `end`, `arrival`, `departure`, `StayDate`) use ISO date format `YYYY-MM-DD` (or `DateTime` with a `00:00:00` time component for `Inventory.Dates` validation). Calculations for "today" and check-in/cancellation cutoff times refer to the hotel's timezone (`Hotels.Timezone`, default `Asia/Jakarta`).
- **ID Type:** All primary keys and foreign keys are of type `BIGINT` (`long`, 64-bit integer).
- **Note on JSON Field Naming in Responses:**
  - C# model objects (`User`, `Hotel`, `RoomType`, `Booking`, `PriceQuote`, `Payment`, `RatePlan`, anonymous objects) are serialized in **camelCase** (e.g., `hotelId`, `guestName`, `basePrice`).
  - Dynamic Dapper query results (`db.Rows(...)`) are serialized according to the SQL column names returned by MySQL (generally **PascalCase** matching the table schema, e.g., `Id`, `Name`, `RoomTypeName`, `HotelName`, `PaymentStatus`).

---

## 2. Authentication & Authorization

### 2.1 Authentication Mechanism
HotelEase uses an **Opaque Bearer Session Token** stored as a SHA-256 hash in the `Sessions` table (not JWT):
1. Upon registration (`POST /api/auth/register`) or login (`POST /api/auth/login`), the server generates a random 32-byte token (`64` lowercase hex characters), stores `SHA256(token)` in the `Sessions` table with an **8-hour** expiration (`DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 8 HOUR)`), and returns the `token` and `user` object.
2. The client sends credentials on subsequent requests via the HTTP header:
   ```http
   Authorization: Bearer <token>
   ```
3. Middleware in `Program.cs` reads the `Authorization` header starting with `Bearer ` (exact case-sensitive `StringComparison.Ordinal`), verifies `Sessions.TokenHash = SHA256(token)`, `Sessions.ExpiresAt > UTC_TIMESTAMP(6)`, and `Users.Active = TRUE`. If valid, the `User` object is attached to `HttpContext.Items["user"]`.
4. **Refresh Token:** There is no refresh token endpoint; sessions have a fixed 8-hour lifetime from login/registration. Once expired, the user must log in again.
5. **Logout:** `POST /api/auth/logout` deletes the session row matching `SHA256(token)` from the `Sessions` table and returns `204 No Content`.
6. **Password Hashing & Recovery/Verification Tokens:**
   - Passwords are hashed using PBKDF2-SHA256 (`600,000` iterations, 16-byte salt, 32-byte length). Password length must be **10–128 characters**.
   - Password reset and email verification tokens (`AccountTokens`) are valid for **1 hour**, single-use (`Used = FALSE`), and upon successful password reset, all active sessions for that user in the `Sessions` table are deleted.

### 2.2 Roles & Permissions (RBAC)
HotelEase has two role layers:
1. **Global Role (`Users.Role`):** `Admin`, `Staff`, `Customer`.
2. **Per-Hotel Role (`HotelUsers.Role` with `Active = TRUE`):** `Manager`, `FrontDesk`, `Housekeeping`.

Access checks in `Security.cs` and `Bookings.cs`:
- `Security.Current(c)`: Requires an authenticated user (`401` status if missing/invalid).
- `Security.Admin(c)`: Requires `Users.Role == "Admin"` (`403` otherwise).
- `Security.HotelRole(db, c, hotelId, allowed...)`: If `Users.Role == "Admin"`, automatically passes as `"Admin"`. Otherwise, checks the `HotelUsers` table for `UserId`, `HotelId`, and `Active = TRUE`, and matches against the `allowed` role list if specified (`403` if not registered or not permitted).
- `Bookings.Access(db, c, id, staffRoles...)`: The booking owner (`Booking.UserId == user.Id`) is allowed to access their own booking; otherwise, the caller must have a `HotelRole` (`Manager` or `FrontDesk`, or global `Admin`) at the associated hotel.

| Role | Scope | Primary Permissions |
| :--- | :--- | :--- |
| **Public (Anonymous)** | Global | Health check, payment configuration, active hotel search & details, price quote calculation, register, login, forgot/reset password, email verification, Midtrans webhook (SHA-512 signature validation). |
| **Customer** | Own (`UserId`) | Account profile, notifications, own booking list & details, create booking, request cancellation, request booking change, create payment transaction & sandbox payment, download receipt, submit review after `Checked-out`. |
| **Housekeeping** | Registered hotel (`HotelUsers`) | View room types, rooms, housekeeping tasks, hotel dashboard (activity logs filtered to `EntityType='HousekeepingTask'` only), update housekeeping task status (`To Clean -> Cleaning -> Clean -> Inspected`, without changing `AssignedTo`). |
| **FrontDesk** | Registered hotel (`HotelUsers`) | All read access for hotel/rooms/rate plans/availability/rate calendar/guests/bookings, create walk-in customers & bookings on behalf of `CustomerId`, process cancellation decisions, check-in, check-out, no-show. |
| **Manager** | Registered hotel (`HotelUsers`) | All `FrontDesk` + `Housekeeping` permissions, create new hotels (if already a Manager at at least 1 hotel), update hotel profile & submit for review (`submit`), CRUD room types, room units, rate calendar, rate plans, upload media photos, hotel staff management, manual payments, Midtrans reconciliation, process refunds, change request decisions, modify booking dates, and financial/occupancy reports (JSON & CSV). |
| **Admin** | Global (all hotels & platform) | Automatically passes all `HotelRole` checks, plus exclusive `/api/admin/*` endpoints: platform dashboard, list all hotels & status moderation (`Active`/`Rejected`/`Suspended`), list users & activate/deactivate accounts, list hotel managers, list all bookings & payments/refunds, global audit logs, and `HoldMinutes` settings. |

---

## 3. Standard Response Format & Error Handling

### 3.1 Success Response Pattern
ASP.NET Core Minimal APIs return raw JSON directly without a uniform wrapper such as `{ data: ... }`:
- **Single Resource / Action Result:** Direct JSON object or concise properties, e.g., `{ "token": "...", "user": { ... } }`, `{ "id": 1 }`, `{ "message": "..." }`, or `{ "booking": { ... }, "hotel": { ... }, ... }`.
- **List / Collection:** Direct JSON array `[ ... ]` (except management/admin payment endpoints which return `{ "payments": [...], "refunds": [...] }`, or hotel details `{ "hotel": {...}, "roomTypes": [...], "reviews": [...] }`).
- **Pagination:** There are no `page`/`limit` pagination parameters; operational lists are bounded directly by SQL `LIMIT` (e.g., `100` for notifications, `300` for housekeeping, `500` for bookings/guests/payments/users/audit-logs, `1000` for rates).
- **204 No Content:** Used by `POST /api/auth/logout`.

### 3.2 Error Response Pattern
All exceptions are handled by global middleware in `Program.cs` with a consistent JSON format:
```json
{
  "message": "User-friendly error message.",
  "traceId": "0HN8ABCD1234:00000001"
}
```
Error message sources:
- `ApiException(status, message)` -> HTTP status per `a.Status`, `message` per `ex.Message`.
- `MySqlException` with number `1062` (duplicate unique key, e.g., duplicate email/slug/room number/review) -> HTTP `409`, `"Data is already in use or action has already been processed."` (or localized equivalent).
- `BadHttpRequestException` / `JsonException` -> HTTP `400`, `"Invalid request format."`.
- Other unexpected exceptions -> HTTP `500`, `"A server error occurred."` (logged to the server logger along with `TraceId`).

### 3.3 HTTP Status Code Table
| Status Code | Meaning & Actual Usage in Codebase |
| :--- | :--- |
| `200 OK` | Request succeeded (GET, PUT, most action/login/register POSTs). |
| `201 Created` | Reservation created (`POST /api/bookings`), includes `Location: /api/bookings/{id}` header. |
| `204 No Content` | Logout succeeded (`POST /api/auth/logout`). |
| `400 Bad Request` | Input validation failed (JSON format, text length, email, password, dates, capacity, file upload, cancellation/check-in policy, mismatched room type). |
| `401 Unauthorized` | Token missing/invalid/expired, login failed, or invalid Midtrans webhook signature. |
| `403 Forbidden` | Insufficient role (not `Admin`, not an allowed `HotelRole`, accessing another user's booking/review). |
| `404 Not Found` | Resource not found (hotel, room, room type, rate plan, booking, booking code, payment, refund, user, change request, or sandbox mode disabled). |
| `409 Conflict` | Status/inventory/duplication conflict (MySQL unique constraint `1062`, out of room stock, booking/hotel/housekeeping status does not allow transition, price changed during date modification/change request, reset token already used). |
| `429 Too Many Requests` | Exceeded `"auth"` rate limiter policy (30 requests per minute per IP). |
| `500 Internal Server Error` | Unexpected server error or DB connection failure. |
| `502 Bad Gateway` | Midtrans gateway failed to respond with success when creating a Snap transaction, reconciling status, or submitting a refund. |
| `503 Service Unavailable` | `Payment:ServerKey` (Midtrans) is not configured when non-sandbox mode is active. |

---

## 4. Endpoint Summary (Quick Reference)

Total documented endpoints: **75** HTTP REST endpoints.

| Module | Method | Endpoint | Auth / Role | Description |
| :--- | :--- | :--- | :--- | :--- |
| **System** | `GET` | `/api/health` | Public | Check API health & MySQL connection |
| **System** | `GET` | `/api/config` | Public | Payment provider & currency configuration |
| **Identity** | `POST` | `/api/auth/register` | Public (Rate Limit) | Register a new Customer account |
| **Identity** | `POST` | `/api/auth/login` | Public (Rate Limit) | Sign in & create an 8-hour session token |
| **Identity** | `GET` | `/api/auth/me` | Authenticated | User profile & list of managed hotels |
| **Identity** | `POST` | `/api/auth/logout` | Public / Authenticated | Delete active session token |
| **Identity** | `PUT` | `/api/account/profile` | Authenticated | Update name and phone number |
| **Identity** | `POST` | `/api/auth/forgot-password` | Public (Rate Limit) | Request password reset link via email |
| **Identity** | `POST` | `/api/auth/reset-password` | Public (Rate Limit) | Reset password using token |
| **Identity** | `POST` | `/api/account/verification` | Authenticated | Send email verification link |
| **Identity** | `POST` | `/api/auth/verify` | Public | Verify email using token |
| **Identity** | `GET` | `/api/account/notifications` | Authenticated | List user's latest 100 notifications |
| **Catalog** | `GET` | `/api/hotels` | Public | Search active hotels, filter, and minimum price |
| **Catalog** | `GET` | `/api/hotels/{slug}` | Public | Active hotel details, room types, rate plans, reviews |
| **Catalog** | `POST` | `/api/quotes` | Public | Calculate stay price breakdown (quote) |
| **Catalog** | `POST` | `/api/reviews/{bookingId}` | Customer (booking owner) | Submit review for a `Checked-out` booking |
| **Bookings** | `POST` | `/api/bookings` | Authenticated (`Manager`/`FrontDesk` if `customerId` is set) | Create a new booking (`Pending Payment`) |
| **Bookings** | `GET` | `/api/account/bookings` | Authenticated | List current user's booking history |
| **Bookings** | `GET` | `/api/bookings/{id}` | Owner / `Manager`, `FrontDesk`, `Admin` | Full booking details (auto-expires if past deadline) |
| **Bookings** | `GET` | `/api/booking-code/{code}` | Owner / `Manager`, `FrontDesk`, `Admin` | Look up booking details by booking code |
| **Bookings** | `POST` | `/api/bookings/{id}/cancel` | Owner / `Manager`, `FrontDesk`, `Admin` | Cancel or request cancellation of a booking |
| **Bookings** | `POST` | `/api/manage/bookings/{id}/cancellation` | `Manager`, `FrontDesk`, `Admin` | Approve or reject a cancellation request |
| **Bookings** | `POST` | `/api/manage/bookings/{id}/check-in` | `Manager`, `FrontDesk`, `Admin` | Process guest check-in & allocate room units |
| **Bookings** | `POST` | `/api/manage/bookings/{id}/check-out` | `Manager`, `FrontDesk`, `Admin` | Process check-out & create housekeeping task |
| **Bookings** | `POST` | `/api/manage/bookings/{id}/no-show` | `Manager`, `FrontDesk`, `Admin` | Mark a `Confirmed` booking as `No-show` |
| **Bookings** | `PUT` | `/api/manage/bookings/{id}/dates` | `Manager`, `Admin` | Modify stay dates (total price must remain equal) |
| **Booking Changes** | `POST` | `/api/bookings/{id}/change-requests` | Owner / `Manager`, `FrontDesk`, `Admin` | Request date/room quantity changes |
| **Booking Changes** | `POST` | `/api/manage/bookings/{id}/change-requests/{requestId}/decision` | `Manager`, `Admin` | Approve/reject a booking change request |
| **Payments** | `POST` | `/api/bookings/{id}/payment` | Owner / `Manager`, `FrontDesk`, `Admin` | Create payment transaction (`LocalSandbox`/`Midtrans`) |
| **Payments** | `POST` | `/api/payments/midtrans/webhook` | Public (Midtrans SHA-512) | Midtrans payment & refund status webhook |
| **Payments** | `POST` | `/api/bookings/{id}/sandbox-payment` | Owner / `Manager`, `FrontDesk`, `Admin` | Simulate payment result in `LocalSandbox` mode |
| **Payments** | `POST` | `/api/manage/bookings/{id}/manual-payment` | `Manager`, `Admin` | Record manual payment at the hotel |
| **Payments** | `POST` | `/api/manage/payments/{id}/reconcile` | `Manager`, `Admin` | Reconcile transaction status with Midtrans API |
| **Payments** | `POST` | `/api/manage/refunds/{id}/process` | `Manager`, `Admin` | Process refund (directly or via Midtrans) |
| **Payments** | `GET` | `/api/bookings/{id}/receipt` | Owner / `Manager`, `FrontDesk`, `Admin` | Download transaction receipt in `.txt` format |
| **Management** | `GET` | `/api/manage/hotels` | Authenticated | List hotels managed by user (all for `Admin`) |
| **Management** | `POST` | `/api/manage/hotels` | `Admin` or existing `Manager` | Create a new hotel profile (`Draft`) |
| **Management** | `GET` | `/api/manage/hotels/{hotelId}` | `Manager`, `FrontDesk`, `Admin` | Hotel profile details for management |
| **Management** | `PUT` | `/api/manage/hotels/{hotelId}` | `Manager`, `Admin` | Update hotel profile and policies |
| **Management** | `POST` | `/api/manage/hotels/{hotelId}/submit` | `Manager`, `Admin` | Submit hotel to `Pending Review` status |
| **Management** | `GET` | `/api/manage/hotels/{hotelId}/room-types` | All `HotelRole`, `Admin` | List hotel room types |
| **Management** | `POST` | `/api/manage/hotels/{hotelId}/room-types` | `Manager`, `Admin` | Add a new room type |
| **Management** | `PUT` | `/api/manage/hotels/{hotelId}/room-types/{id}` | `Manager`, `Admin` | Update a room type |
| **Management** | `GET` | `/api/manage/hotels/{hotelId}/rooms` | All `HotelRole`, `Admin` | List hotel room units with room type name |
| **Management** | `POST` | `/api/manage/hotels/{hotelId}/rooms` | `Manager`, `Admin` | Add a new room unit |
| **Management** | `PUT` | `/api/manage/hotels/{hotelId}/rooms/{id}` | `Manager`, `Admin` | Update room number/inventory status |
| **Management** | `GET` | `/api/manage/hotels/{hotelId}/availability` | `Manager`, `FrontDesk`, `Admin` | Daily room availability calendar (max 62 days) |
| **Management** | `GET` | `/api/manage/hotels/{hotelId}/rates` | `Manager`, `FrontDesk`, `Admin` | List special rates in `RateCalendar` (max 1000) |
| **Management** | `POST` | `/api/manage/hotels/{hotelId}/rates` | `Manager`, `Admin` | Set special date-range pricing in `RateCalendar` |
| **Management** | `GET` | `/api/manage/hotels/{hotelId}/bookings` | `Manager`, `FrontDesk`, `Admin` | List hotel bookings with filters & search |
| **Management** | `GET` | `/api/manage/hotels/{hotelId}/guests` | `Manager`, `FrontDesk`, `Admin` | List guests on hotel bookings (max 500) |
| **Management** | `GET` | `/api/manage/hotels/{hotelId}/payments` | `Manager`, `Admin` | List hotel payments & refunds (max 500 each) |
| **Management** | `GET` | `/api/manage/hotels/{hotelId}/housekeeping` | All `HotelRole`, `Admin` | List room housekeeping tasks (max 300) |
| **Management** | `PUT` | `/api/manage/hotels/{hotelId}/housekeeping/{id}` | `Manager`, `Housekeeping`, `Admin` | Update housekeeping task status & assignment |
| **Management** | `GET` | `/api/manage/hotels/{hotelId}/staff` | `Manager`, `Admin` | List hotel staff (`HotelUsers`) |
| **Management** | `POST` | `/api/manage/hotels/{hotelId}/staff` | `Manager`, `Admin` | Add/invite staff or update staff role |
| **Management** | `POST` | `/api/manage/hotels/{hotelId}/customers` | `Manager`, `FrontDesk`, `Admin` | Find/register walk-in customer account |
| **Management** | `POST` | `/api/manage/hotels/{hotelId}/media` | `Manager`, `Admin` | Upload hotel/room photo (JPEG/PNG/WebP, max 5 MB) |
| **Pricing** | `GET` | `/api/manage/hotels/{hotelId}/rate-plans` | `Manager`, `FrontDesk`, `Admin` | List hotel rate plans |
| **Pricing** | `POST` | `/api/manage/hotels/{hotelId}/rate-plans` | `Manager`, `Admin` | Create a new rate plan |
| **Pricing** | `PUT` | `/api/manage/hotels/{hotelId}/rate-plans/{id}` | `Manager`, `Admin` | Update a rate plan |
| **Reporting** | `GET` | `/api/manage/hotels/{hotelId}/report` | `Manager`, `Admin` | Revenue, occupancy, & payment method report (JSON) |
| **Reporting** | `GET` | `/api/manage/hotels/{hotelId}/dashboard` | All `HotelRole`, `Admin` | Daily operational summary & recent activities |
| **Reporting** | `GET` | `/api/manage/hotels/{hotelId}/report.csv` | `Manager`, `Admin` | Export scalar report metrics in CSV format |
| **Administration** | `GET` | `/api/admin/dashboard` | `Admin` | Global platform metrics summary |
| **Administration** | `GET` | `/api/admin/hotels` | `Admin` | List all hotels on the platform |
| **Administration** | `PUT` | `/api/admin/hotels/{id}/status` | `Admin` | Moderate hotel status (`Active`/`Rejected`/`Suspended`) |
| **Administration** | `GET` | `/api/admin/users` | `Admin` | List platform users (search `q`, max 500) |
| **Administration** | `PUT` | `/api/admin/users/{id}/status` | `Admin` | Activate/deactivate user account & clear sessions |
| **Administration** | `GET` | `/api/admin/managers` | `Admin` | List all staff/manager relations across all hotels |
| **Administration** | `GET` | `/api/admin/bookings` | `Admin` | List 500 latest bookings across all hotels |
| **Administration** | `GET` | `/api/admin/payments` | `Admin` | List 500 latest payments & 500 latest refunds |
| **Administration** | `GET` | `/api/admin/audit-logs` | `Admin` | List 500 latest audit logs with filters |
| **Administration** | `GET` | `/api/admin/settings` | `Admin` | Read `HoldMinutes` setting |
| **Administration** | `PUT` | `/api/admin/settings` | `Admin` | Update `HoldMinutes` (5–60 minutes) |

---

## 5. Endpoint Details by Module

### 5.1 System & Configuration

#### `GET /api/health`
- **Description & Business Behavior:** Checks API service readiness and MySQL database connectivity by executing `SELECT 1`.
- **Access:** Public (unauthenticated).
- **Success Response (`200 OK`):**
  ```json
  {
    "status": "healthy",
    "service": "HotelEase API",
    "utc": "2026-11-27T07:30:00.1234567Z"
  }
  ```
- **Error Response:** `500` if the MySQL query fails.
- **Example `curl`:**
  ```bash
  curl -s http://localhost:5270/api/health
  ```

#### `GET /api/config`
- **Description & Business Behavior:** Returns active payment gateway configuration and system currency. `"LocalSandbox"` mode is active only when `Payment:Provider == "LocalSandbox"` and `ASPNETCORE_ENVIRONMENT == "Development"`.
- **Access:** Public (unauthenticated).
- **Success Response (`200 OK`):**
  ```json
  {
    "paymentProvider": "LocalSandbox",
    "currency": "IDR"
  }
  ```
- **Error Response:** No specific business errors.

---

### 5.2 Identity & Account (`Modules/Identity.cs`)

#### `POST /api/auth/register`
- **Description & Business Behavior:** Registers a new user with `Role = "Customer"`, `Active = true`, `Verified = false`, records a `Register` audit log, and immediately creates an 8-hour login session.
- **Access:** Public. Subject to `"auth"` rate limit policy (max 30 requests/minute/IP).
- **Request Body:**

| Name | Type | Required | Validation / Rules | Description |
| :--- | :--- | :--- | :--- | :--- |
| `name` | string | Yes | Trimmed, 1–120 characters | User full name |
| `email` | string | Yes | Valid email (`MailAddress`), lowercase, max 190 chars, unique | User email address |
| `phone` | string | Yes | Trimmed, 1–40 characters | User phone number |
| `password` | string | Yes | 10–128 characters | Password |

```json
{
  "name": "Budi Santoso",
  "email": "budi@example.com",
  "phone": "08123456789",
  "password": "KataSandiKuat2026!"
}
```
- **Success Response (`200 OK`):**
  ```json
  {
    "token": "9f8e7d6c5b4a3210...",
    "user": {
      "id": 7,
      "name": "Budi Santoso",
      "email": "budi@example.com",
      "phone": "08123456789",
      "role": "Customer",
      "active": true,
      "verified": false
    }
  }
  ```
- **Error Response:** `400` (input validation), `409` (email already registered), `429` (rate limit).
- **Example `curl`:**
  ```bash
  curl -X POST http://localhost:5270/api/auth/register \
    -H "Content-Type: application/json" \
    -d '{"name":"Budi Santoso","email":"budi@example.com","phone":"08123456789","password":"KataSandiKuat2026!"}'
  ```

#### `POST /api/auth/login`
- **Description & Business Behavior:** Verifies email (case-insensitive) and PBKDF2-SHA256 password, ensures `Active = true`, and creates a new session in the `Sessions` table (valid for 8 hours).
- **Access:** Public. Subject to `"auth"` rate limit.
- **Request Body:**

| Name | Type | Required | Validation / Rules | Description |
| :--- | :--- | :--- | :--- | :--- |
| `email` | string | Yes | Trimmed, lowercase | Account email |
| `password` | string | Yes | Password string | Account password |

- **Success Response (`200 OK`):** Returns `{ "token": "...", "user": { ... } }` as in the register endpoint.
- **Error Response:** `400` (invalid JSON), `401` (incorrect email/password or inactive account), `429` (rate limit).
- **Example `curl`:**
  ```bash
  curl -X POST http://localhost:5270/api/auth/login \
    -H "Content-Type: application/json" \
    -d '{"email":"customer@hotelease.test","password":"<SEED_PASSWORD>"}'
  ```

#### `GET /api/auth/me`
- **Description & Business Behavior:** Returns the currently signed-in user's profile along with the list of hotels where they are actively assigned in `HotelUsers`.
- **Access:** Authenticated (all roles).
- **Success Response (`200 OK`):**
  ```json
  {
    "user": {
      "id": 2,
      "name": "Nadia Putri",
      "email": "manager@hotelease.test",
      "phone": "081234567890",
      "role": "Staff",
      "active": true,
      "verified": true
    },
    "hotels": [
      { "Id": 1, "Name": "The Haven Seminyak", "Role": "Manager" }
    ]
  }
  ```
- **Error Response:** `401` if not signed in or token expired.

#### `POST /api/auth/logout`
- **Description & Business Behavior:** Deletes the session token from the `Sessions` table based on the `Authorization: Bearer ...` header.
- **Access:** Public / Authenticated (if token is missing or does not match, deletes 0 rows and still returns `204`).
- **Success Response (`204 No Content`):** No body.

#### `PUT /api/account/profile`
- **Description & Business Behavior:** Updates the currently signed-in user's name and phone number.
- **Access:** Authenticated.
- **Request Body:** `name` (string, required, 1–120 characters), `phone` (string, required, 1–40 characters).
- **Success Response (`200 OK`):** Updated `User` object.
- **Error Response:** `400` (validation), `401` (not logged in).

#### `POST /api/auth/forgot-password`
- **Description & Business Behavior:** If the email is registered and `Active = true`, creates a 1-hour recovery token (`Purpose = 'Reset'`) in `AccountTokens` and queues an email in `Notifications` with the link `{PublicUrl}/reset-password?token={token}`. Returns a generic message to prevent account enumeration.
- **Access:** Public. Subject to `"auth"` rate limit.
- **Request Body:** `{ "email": "budi@example.com" }` (`email` string required).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400`, `429`.

#### `POST /api/auth/reset-password`
- **Description & Business Behavior:** Validates the reset token (`Purpose = 'Reset'`, `Used = FALSE`, `ExpiresAt > UTC_TIMESTAMP(6)`), marks the token as used within a transaction, updates `PasswordHash`, and deletes all active sessions for that user in `Sessions`.
- **Access:** Public. Subject to `"auth"` rate limit.
- **Request Body:** `token` (string, required), `password` (string, required, 10–128 characters).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400` (invalid/expired token or password length not met), `409` (token already used concurrently), `429`.

#### `POST /api/account/verification`
- **Description & Business Behavior:** Creates an email verification token (`Purpose = 'Verify'`, valid for 1 hour) and queues an email with the link `{PublicUrl}/verify-email?token={token}` in `Notifications`.
- **Access:** Authenticated.
- **Request Body:** None.
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `401`.

#### `POST /api/auth/verify`
- **Description & Business Behavior:** Verifies the account email by redeeming a valid, unused `Purpose = 'Verify'` token, then sets `Users.Verified = TRUE` and `AccountTokens.Used = TRUE`.
- **Access:** Public.
- **Request Body:** `{ "token": "<token>" }` (`token` string required).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400` (invalid token).

#### `GET /api/account/notifications`
- **Description & Business Behavior:** Retrieves up to 100 latest notifications belonging to the currently logged-in user (`ORDER BY Id DESC LIMIT 100`).
- **Access:** Authenticated.
- **Success Response (`200 OK`):** Array of `{ "Id", "Subject", "Body", "Status", "CreatedAt" }` objects.
- **Error Response:** `401`.

---

### 5.3 Catalog, Search & Reviews (`Modules/Catalog.cs`)

#### `GET /api/hotels`
- **Description & Business Behavior:** Searches hotels with `Active` status by keyword, stay dates, guest/room count, facilities, and room type. For each hotel meeting capacity (`Capacity * quantity >= guestCount`) and having sufficient room availability across all nights of the stay, calculates the minimum total price (including tax, service fee, and extra fee) via `Inventory.Quote`.
- **Access:** Public.
- **Query Parameters:**

| Parameter | Type | Required | Default | Description |
| :--- | :--- | :--- | :--- | :--- |
| `q` | string | No | `""` | Substring filter on `Name`, `City`, or `Address` |
| `checkIn` | string (`YYYY-MM-DD`) | No | Today (hotel timezone) | Check-in date |
| `checkOut` | string (`YYYY-MM-DD`) | No | `checkIn + 1 day` | Check-out date (1–365 nights) |
| `adults` | integer | No | `2` | Number of adult guests |
| `children` | integer | No | `0` | Number of children |
| `rooms` | integer | No | `1` | Number of rooms required (`1–20`) |
| `facility` | string | No | - | Comma-separated list of facilities (all must match `Hotel.Facilities`, case-insensitive) |
| `roomType` | string | No | - | Substring filter on room type name |
| `sort` | string | No | Lowest price | Values: `price-desc`, `rating`, `popular`; otherwise sorted by lowest price (`price` asc) |

- **Success Response (`200 OK`):** Array of objects containing `{ "hotel": { ... }, "price": 747500, "available": 8, "rating": 4.5, "popularity": 12 }`.
- **Error Response:** `400` if date range is invalid or guest/room counts are out of bounds (`guestCount < 1`, `rooms < 1` or `> 20`).
- **Example `curl`:**
  ```bash
  curl -s "http://localhost:5270/api/hotels?q=Bali&checkIn=2026-12-01&checkOut=2026-12-03&adults=2&rooms=1"
  ```

#### `GET /api/hotels/{slug}`
- **Description & Business Behavior:** Retrieves details of an `Active` hotel by `slug`, a list of all room types with available unit counts for the date range, a standard price quote for 1 room / 1 adult guest, active `ratePlans` per room type, and the 50 latest reviews (`Reviews`).
- **Access:** Public.
- **Path Parameters:** `slug` (string, required) — unique hotel slug.
- **Query Parameters:** `checkIn` (optional, defaults to today in hotel timezone), `checkOut` (optional, defaults to `checkIn + 1 day`).
- **Success Response (`200 OK`):**
  ```json
  {
    "hotel": { "id": 1, "name": "The Haven Seminyak", "slug": "the-haven-seminyak", "..." : "..." },
    "roomTypes": [
      {
        "roomType": { "id": 1, "hotelId": 1, "name": "Deluxe Garden", "basePrice": 650000, "..." : "..." },
        "available": 4,
        "quote": { "nights": 1, "items": [ ... ], "subtotal": 650000, "tax": 65000, "service": 32500, "extraFee": 0, "discount": 0, "total": 747500, "cancellationHours": 24 },
        "ratePlans": [ ... ]
      }
    ],
    "reviews": [
      { "Rating": 5, "Comment": "Comfortable", "CreatedAt": "2026-11-20T08:00:00", "Name": "Dimas Saputra" }
    ]
  }
  ```
- **Error Response:** `400` (invalid dates), `404` (hotel not found).

#### `POST /api/quotes`
- **Description & Business Behavior:** Calculates a price breakdown (`PriceQuote`) for a combination of hotel, stay dates, guest count, room types, quantities, and optional `ratePlanId`. Checks inventory availability (`Rooms` excluding `Maintenance`/`Out of Order` minus active & unexpired `Pending Payment` bookings), total room capacity (`>= adults + children`), nightly rate from `RateCalendar` (or `WeekendPrice` for Friday/Saturday, or `BasePrice`), `RatePlan.AdjustmentPercent`, tax (`TaxPercent`), service (`ServicePercent`), and `ExtraFee`. If `RatePlan.Refundable == false`, `cancellationHours` becomes `-1`.
- **Access:** Public.
- **Request Body (`QuoteInput`):**

| Name | Type | Required | Validation / Rules | Description |
| :--- | :--- | :--- | :--- | :--- |
| `hotelId` | integer | Yes | Hotel must exist & be `Active` | Hotel ID |
| `checkIn` | string (Date) | Yes | `>= today` (hotel timezone), time `00:00:00` | Check-in date |
| `checkOut` | string (Date) | Yes | `> checkIn`, max 365 nights | Check-out date |
| `adults` | integer | Yes | `>= 1`, `adults + children <= 100` | Number of adults |
| `children` | integer | Yes | `>= 0` | Number of children |
| `items` | array | Yes | 1–10 items, `roomTypeId` must be unique | Selected room type list |
| `items[].roomTypeId` | integer | Yes | Must belong to `hotelId` | Room type ID |
| `items[].quantity` | integer | Yes | `1–20`, must be available for all nights | Number of rooms |
| `items[].ratePlanId` | integer / null | No | Must be active and belong to `roomTypeId` | Optional rate plan ID |

- **Success Response (`200 OK`):** `PriceQuote` object containing `nights`, `items` (with `nights[].date`, `nights[].price`, `subtotal`, `ratePlanId`, `ratePlanName` breakdown), `subtotal`, `tax`, `service`, `extraFee`, `discount`, `total`, `cancellationHours`.
- **Error Response:** `400` (date/guest/item/rate plan/capacity validation), `404` (hotel not found), `409` (hotel not active or insufficient room availability).

#### `POST /api/reviews/{bookingId}`
- **Description & Business Behavior:** Saves a guest review for their own booking with `Checked-out` status. Only one review can be submitted per booking (unique constraint `Reviews.BookingId`).
- **Access:** Authenticated (only booking owner `Booking.UserId == currentUser.Id` and `Status == 'Checked-out'`).
- **Path Parameters:** `bookingId` (`long`, required) — booking ID.
- **Request Body:** `rating` (integer, required, `1–5`), `comment` (string, required, 1–2000 characters).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400` (invalid rating/comment), `401`, `403` (not owner or status not `Checked-out`), `409` (review for this booking already exists).

---

### 5.4 Bookings & Front Desk Operations (`Modules/Bookings.cs` & `Modules/BookingChanges.cs`)

#### `POST /api/bookings`
- **Description & Business Behavior:** Creates a new reservation with hotel-level transaction locking (`SELECT Id FROM Hotels WHERE Id=@hotelId FOR UPDATE`) and first expires old bookings (`inv.Expire`). Recalculates price via `inv.Quote`, validates the primary guest name list (`guests.Length == quantity` for each line), sets `ExpiresAt = UTC_TIMESTAMP + HoldMinutes`, saves to `Bookings`, `BookingRooms`, `Guests`, sends a payment notification, and logs `BookingCreated` audit.
  - If `customerId` is provided (walk-in by staff), the caller must have `HotelRole` `Manager` or `FrontDesk` at that hotel and `customerId` must be an active `Customer`.
- **Access:** Authenticated (all active users for themselves; `Manager`/`FrontDesk`/`Admin` if including `customerId`).
- **Request Body (`BookingInput`):**

| Name | Type | Required | Validation / Rules | Description |
| :--- | :--- | :--- | :--- | :--- |
| `hotelId` | integer | Yes | `Active` hotel | Hotel ID |
| `checkIn` | string (Date) | Yes | Valid stay date (`>= today`) | Check-in date |
| `checkOut` | string (Date) | Yes | `> checkIn`, max 365 nights | Check-out date |
| `adults` | integer | Yes | `>= 1`, total guests `<= 100` & `<= capacity` | Number of adults |
| `children` | integer | Yes | `>= 0` | Number of children |
| `guestName` | string | Yes | 1–120 characters | Primary contact guest name |
| `email` | string | Yes | Valid email | Confirmation email |
| `phone` | string | Yes | 1–40 characters | Phone number |
| `notes` | string | Yes | Max 2000 characters (empty string `""` allowed) | Additional notes |
| `items` | array | Yes | 1–10 items, unique `roomTypeId` | Booked room type items |
| `items[].roomTypeId` | integer | Yes | Belongs to `hotelId` | Room type ID |
| `items[].quantity` | integer | Yes | `1–20` | Number of rooms |
| `items[].guests` | string[] | Yes | Array length `== quantity`, each element non-empty max 120 chars | Primary guest name per room |
| `items[].ratePlanId` | integer / null | No | Belongs to `roomTypeId` and `Active = TRUE` | Rate plan ID |
| `customerId` | integer / null | No | Requires `Manager`/`FrontDesk`/`Admin`, target user `Role='Customer'` & `Active=TRUE` | Customer ID (walk-in) |

```json
{
  "hotelId": 1,
  "checkIn": "2026-12-01",
  "checkOut": "2026-12-03",
  "adults": 2,
  "children": 0,
  "guestName": "Dimas Saputra",
  "email": "customer@hotelease.test",
  "phone": "081234567890",
  "notes": "Quiet room if available",
  "items": [
    {
      "roomTypeId": 1,
      "quantity": 1,
      "guests": ["Dimas Saputra"],
      "ratePlanId": null
    }
  ]
}
```
- **Success Response (`201 Created`):** `Location: /api/bookings/{id}` header and full booking details (`booking`, `hotel`, `items`, `guests`, `payments`, `refunds`, `changes`, `assignments`).
- **Error Response:** `400`, `401`, `403`, `404`, `409` (insufficient rooms / hotel not active).
- **Example `curl`:**
  ```bash
  curl -X POST http://localhost:5270/api/bookings \
    -H "Authorization: Bearer <TOKEN>" \
    -H "Content-Type: application/json" \
    -d '{"hotelId":1,"checkIn":"2026-12-01","checkOut":"2026-12-03","adults":2,"children":0,"guestName":"Dimas Saputra","email":"customer@hotelease.test","phone":"081234567890","notes":"","items":[{"roomTypeId":1,"quantity":1,"guests":["Dimas Saputra"]}]}'
  ```

#### `GET /api/account/bookings`
- **Description & Business Behavior:** Returns the list of all bookings belonging to the currently logged-in user (`ORDER BY b.Id DESC`), including `HotelName`, `City`, and hotel `Photos`.
- **Access:** Authenticated.
- **Success Response (`200 OK`):** Array of `Bookings` row objects + hotel columns.

#### `GET /api/bookings/{id}`
- **Description & Business Behavior:** Retrieves full details of a single booking. Before returning data, executes `inv.Expire(b.HotelId)` so any `Pending Payment` past `ExpiresAt` is automatically updated to `Expired`.
- **Access:** Booking owner (`Booking.UserId`) or `Manager`/`FrontDesk`/`Admin` of the associated hotel.
- **Path Parameters:** `id` (`long`, required) — booking ID.
- **Success Response (`200 OK`):** Object `{ "booking": {...}, "hotel": {...}, "items": [...], "guests": [...], "payments": [...], "refunds": [...], "changes": [...], "assignments": [...] }`.
- **Error Response:** `401`, `403`, `404`.

#### `GET /api/booking-code/{code}`
- **Description & Business Behavior:** Retrieves booking details by `Bookings.Code` (booking code such as `HE-XXXXXXXXXXXXXXXX` generated upon full payment).
- **Access:** Booking owner or `Manager`/`FrontDesk`/`Admin` of the associated hotel.
- **Path Parameters:** `code` (string, required).
- **Success Response (`200 OK`):** Same as `GET /api/bookings/{id}`.
- **Error Response:** `401`, `403`, `404` (booking code not found).

#### `POST /api/bookings/{id}/cancel`
- **Description & Business Behavior:** Cancels or requests cancellation of a booking:
  - If status is `Pending Payment`: immediately changed to `Cancelled` and `Pending` payments are marked `Failed`.
  - If status is `Confirmed`: checks cancellation policy (`b.CancellationHours >= 0` and current hotel local time `<= CheckIn + CheckInTime - CancellationHours`). If eligible, status changes to `Cancellation Requested` for hotel review.
- **Access:** Booking owner or `Manager`/`FrontDesk`/`Admin` of the associated hotel.
- **Path Parameters:** `id` (`long`, required).
- **Request Body:** `{ "reason": "Travel schedule changed" }` (`reason`: string, required, 1–2000 characters).
- **Success Response (`200 OK`):** `{ "status": "Cancelled" }` or `{ "status": "Cancellation Requested" }`.
- **Error Response:** `400` (invalid reason or free cancellation window passed / non-refundable), `401`, `403`, `404`, `409` (status is not `Pending Payment`/`Confirmed`).

#### `POST /api/manage/bookings/{id}/cancellation`
- **Description & Business Behavior:** Hotel staff decides on a cancellation request for a booking in `Cancellation Requested` status. If `approve: true`, status becomes `Cancelled` and if a `Paid` `Payment` exists, automatically creates a `Pending` `Refunds` queue entry with reference `RF-...`. If `approve: false`, status reverts to `Confirmed`.
- **Access:** `Manager`, `FrontDesk`, `Admin`.
- **Path Parameters:** `id` (`long`, required).
- **Request Body:** `approve` (boolean, required), `reason` (string, required, 1–2000 characters).
- **Success Response (`200 OK`):** `{ "status": "Cancelled" }` or `{ "status": "Confirmed" }`.
- **Error Response:** `400`, `401`, `403`, `404`, `409` (no cancellation request pending).

#### `POST /api/manage/bookings/{id}/check-in`
- **Description & Business Behavior:** Processes guest check-in on the arrival date (`Security.Today(hotel) == b.CheckIn.Date`) and after hotel check-in time (`LocalNow >= CheckInTime`). Booking must be `Confirmed` and have a `Paid` payment. Allocates unique room units (`RoomIds`) with status `Ready` & `HousekeepingStatus = 'Inspected'`, matching the quantity and room types in `BookingRooms`, and without conflicts in `RoomAssignments`. Updates room status to `Occupied` and booking status to `Checked-in`.
- **Access:** `Manager`, `FrontDesk`, `Admin`.
- **Path Parameters:** `id` (`long`, required).
- **Request Body:** `roomIds` (`long[]`, required, unique, count matching total booked rooms), `identityReference` (string, required, 1–160 characters, e.g., ID card/passport number).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400` (date/time not yet met, units not unique/count or type mismatch, invalid `identityReference`), `401`, `403`, `404`, `409` (not paid/confirmed, room not `Ready`/`Inspected`, or unit already allocated).

#### `POST /api/manage/bookings/{id}/check-out`
- **Description & Business Behavior:** Processes check-out for a `Checked-in` booking with a `Paid` payment. Updates all allocated rooms to `Status = 'Cleaning'`, `HousekeepingStatus = 'To Clean'`, creates new `HousekeepingTasks` entries with status `'To Clean'`, and updates booking status to `Checked-out`.
- **Access:** `Manager`, `FrontDesk`, `Admin`.
- **Path Parameters:** `id` (`long`, required).
- **Request Body:** None.
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `401`, `403`, `404`, `409` (not checked in or payment not settled).

#### `POST /api/manage/bookings/{id}/no-show`
- **Description & Business Behavior:** Marks a `Confirmed` booking as `No-show`. Can only be performed once the check-out date is reached (`Security.Today(hotel) >= b.CheckOut`).
- **Access:** `Manager`, `FrontDesk`, `Admin`.
- **Path Parameters:** `id` (`long`, required).
- **Request Body:** `{ "reason": "Guest did not arrive by check-out date" }` (`reason` required, 1–2000 characters).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400`, `401`, `403`, `404`, `409` (status is not `Confirmed` or stay period has not passed).

#### `PUT /api/manage/bookings/{id}/dates`
- **Description & Business Behavior:** Modifies check-in and check-out dates of a `Confirmed` booking. Recalculates a new quote (excluding this booking itself); if `quote.Total != b.Total`, the change is rejected (`409`) to stay consistent with the recorded payment.
- **Access:** `Manager`, `Admin`.
- **Path Parameters:** `id` (`long`, required).
- **Request Body:** `checkIn` (Date, required), `checkOut` (Date, required), `reason` (string, required, 1–2000 characters).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400`, `401`, `403`, `404`, `409` (status is not `Confirmed`, rooms unavailable, or total price changed).

#### `POST /api/bookings/{id}/change-requests`
- **Description & Business Behavior:** Submits a schedule/room quantity change request for a refundable `Confirmed` booking (`CancellationHours >= 0`). The `RoomTypeId` values in `items` must match the already-booked room types, there must be no other `Pending` `BookingChangeRequests`, and availability is validated via `inv.Quote`. The original booking remains valid until approved by a manager.
- **Access:** Booking owner or `Manager`/`FrontDesk`/`Admin` of the associated hotel.
- **Path Parameters:** `id` (`long`, required).
- **Request Body:** `checkIn` (Date, required), `checkOut` (Date, required), `items` (`Selection[]`: `{ roomTypeId, quantity, ratePlanId? }`, required), `reason` (string, required, 1–2000 characters).
- **Success Response (`200 OK`):** `{ "id": 5, "quote": { ... }, "message": "..." }`.
- **Error Response:** `400` (different room types or invalid dates), `401`, `403`, `404`, `409` (not refundable `Confirmed`, insufficient stock, or another `Pending` request exists).

#### `POST /api/manage/bookings/{id}/change-requests/{requestId}/decision`
- **Description & Business Behavior:** Hotel manager approves or rejects a `Pending` `BookingChangeRequest` on a `Confirmed` booking. If `approve: true`, recalculates the quote; if the total price differs (`quote.Total != b.Total`), approval is rejected (`409`). If equal, updates `BookingRooms`, adjusts `Guests` row counts, updates `CheckIn`/`CheckOut`/`CancellationHours` on `Bookings`, and records status `Approved` (or `Rejected` if rejected).
- **Access:** `Manager`, `Admin`.
- **Path Parameters:** `id` (`long`, required) — booking ID; `requestId` (`long`, required) — change request ID.
- **Request Body:** `approve` (boolean, required), `reason` (string, required, 1–2000 characters).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400`, `401`, `403`, `404`, `409`.

---

### 5.5 Payments, Webhooks & Refunds (`Modules/Payments.cs`)

#### `POST /api/bookings/{id}/payment`
- **Description & Business Behavior:** Creates (or returns if `CheckoutUrl` already exists) a payment transaction for an unexpired `Pending Payment` booking. In `LocalSandbox` mode, `checkoutUrl` is `/payment/{id}`. In `Midtrans` mode, calls the Snap API `https://app.sandbox.midtrans.com/snap/v1/transactions` and stores `redirect_url`.
- **Access:** Booking owner or `Manager`/`FrontDesk`/`Admin` of the associated hotel.
- **Path Parameters:** `id` (`long`, required) — booking ID.
- **Request Body:** None.
- **Success Response (`200 OK`):** `Payment` object:
  ```json
  {
    "id": 10,
    "bookingId": 15,
    "reference": "HE-15-a1b2c3d4e5f67890",
    "provider": "LocalSandbox",
    "amount": 1495000,
    "status": "Pending",
    "checkoutUrl": "/payment/15"
  }
  ```
- **Error Response:** `401`, `403`, `404`, `409` (booking is not awaiting payment), `502` (Midtrans failed), `503` (`Payment:ServerKey` empty).

#### `POST /api/payments/midtrans/webhook`
- **Description & Business Behavior:** Receives transaction and refund webhook notifications from Midtrans. Verifies `signature_key` using `SHA512(order_id + status_code + gross_amount + Payment:ServerKey)` with fixed-time comparison. Handles idempotency via `PaymentEvents.EventKey`:
  - `settlement` / `capture` (`fraud_status == "accept"`): marks `Payments.Status = 'Paid'`. If the booking is still `Pending Payment`, before `ExpiresAt`, and rooms are still available, the booking becomes `Confirmed` with code `HE-...`. If late or stock was released, payment remains `Paid` and automatically creates a `Pending` `Refunds` queue entry.
  - `deny` / `cancel` / `failure` -> `Failed`, `expire` -> `Expired` (and updates `Pending Payment` booking to `Expired`).
  - `refund` / `partial_refund`: updates `Refunds` status (`Processing` or `Processed` if `bank_confirmed_at` is present) and `Payments.Status` (`Partially Refunded` / `Refunded`).
- **Access:** Public (validated via Midtrans `signature_key`).
- **Request Body:** Standard Midtrans webhook JSON payload (`order_id`, `status_code`, `gross_amount`, `signature_key`, `transaction_status`, `fraud_status`, and optional `refunds[]` array).
- **Success Response (`200 OK`):** `{ "received": true }`.
- **Error Response:** `400` (invalid/mismatched amount), `401` (invalid webhook signature), `404` (transaction not found).

#### `POST /api/bookings/{id}/sandbox-payment`
- **Description & Business Behavior:** Simulates payment completion when `LocalSandbox` mode is active (`Payment:Provider == "LocalSandbox"` & `ASPNETCORE_ENVIRONMENT == "Development"`).
- **Access:** Booking owner or `Manager`/`FrontDesk`/`Admin` of the associated hotel.
- **Path Parameters:** `id` (`long`, required) — booking ID.
- **Request Body:** `{ "result": "Paid" }` (`result`: required, one of `"Paid"`, `"Failed"`, `"Expired"`).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400` (transaction not created or invalid `result`), `401`, `403`, `404` (local test mode not active).

#### `POST /api/manage/bookings/{id}/manual-payment`
- **Description & Business Behavior:** Records a manual payment by the hotel manager for a `Pending Payment` booking that has not passed `ExpiresAt` and has no existing transaction in `Payments`. Automatically confirms the booking (`Confirmed`) if inventory is still sufficient.
- **Access:** `Manager`, `Admin`.
- **Path Parameters:** `id` (`long`, required).
- **Request Body:** `reference` (string, required, 1–120 characters, unique), `reason` (string, required, 1–2000 characters).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400`, `401`, `403`, `404`, `409` (booking cannot be paid, online transaction already created, or duplicate `reference`).

#### `POST /api/manage/payments/{id}/reconcile`
- **Description & Business Behavior:** Calls the Midtrans status endpoint `GET https://api.sandbox.midtrans.com/v2/{reference}/status` for `Midtrans` provider transactions, then processes the result through `MidtransEvent`.
- **Access:** `Manager`, `Admin`.
- **Path Parameters:** `id` (`long`, required) — `Payments` record ID.
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400` (API reconciliation is only for Midtrans), `401`, `403`, `404`, `502`, `503`.

#### `POST /api/manage/refunds/{id}/process`
- **Description & Business Behavior:** Processes a `Pending` refund request:
  - If the payment provider is `Midtrans`, submits a refund to `POST https://api.sandbox.midtrans.com/v2/{reference}/refund` and updates refund status to `Processing` (awaiting bank confirmation via webhook/reconciliation).
  - If the provider is `LocalSandbox` or `Manual`, immediately marks the refund as `Processed` with a new reference and updates `Payment` status to `Refunded`.
- **Access:** `Manager`, `Admin`.
- **Path Parameters:** `id` (`long`, required) — `Refunds` record ID.
- **Request Body:** `reference` (string, required, 1–160 characters), `reason` (string, required, 1–2000 characters).
- **Success Response (`200 OK`):** `{ "message": "..." }` (message reflects whether it was already processed, submitted to Midtrans, or recorded).
- **Error Response:** `400`, `401`, `403`, `404`, `502`, `503`.

#### `GET /api/bookings/{id}/receipt`
- **Description & Business Behavior:** Generates and downloads a plain-text transaction receipt (`text/plain`) containing the booking code, payment reference, method, status, and cost breakdown.
- **Access:** Booking owner or `Manager`/`FrontDesk`/`Admin` of the associated hotel.
- **Path Parameters:** `id` (`long`, required).
- **Success Response (`200 OK`):** File download `receipt-{id}.txt` (`Content-Type: text/plain`).
- **Error Response:** `401`, `403`, `404` (no payment yet or booking not found).

---

### 5.6 Hotel, Room, Rate, Housekeeping & Staff Management (`Modules/Management.cs` & `Modules/Pricing.cs`)

#### `GET /api/manage/hotels`
- **Description & Business Behavior:** Returns the list of hotels accessible to the user (`SELECT * FROM Hotels` if `Admin`, or active hotels in `HotelUsers` for the user).
- **Access:** Authenticated.
- **Success Response (`200 OK`):** Array of `Hotel` objects.

#### `POST /api/manage/hotels`
- **Description & Business Behavior:** Creates a new hotel profile in `Draft` status and automatically registers the creator as `Manager` in `HotelUsers`.
- **Access:** Global `Admin`, or a user who already holds an active `Manager` role at least one hotel.
- **Request Body (`Hotel`):**

| Name | Type | Required | Validation / Rules | Description |
| :--- | :--- | :--- | :--- | :--- |
| `name` | string | Yes | 1–160 characters | Hotel name |
| `slug` | string | Yes | Regex `^[a-z0-9]+(?:-[a-z0-9]+)*$`, max 180 chars, unique | Hotel URL slug |
| `city` | string | Yes | 1–120 characters | City |
| `address` | string | Yes | 1–2000 characters | Full address |
| `description` | string | Yes | 1–10000 characters | Property description |
| `phone` | string | Yes | 1–40 characters | Hotel phone |
| `email` | string | Yes | Valid email format, max 190 chars | Hotel email |
| `facilities` | string | No | Max 2000 characters (default `"Wi-Fi"`) | Comma-separated list of facilities |
| `photos` | string | No | Max 20000 characters | Photo URLs/paths separated by newline `\n` |
| `policies` | string | No | Max 10000 characters | Hotel policies |
| `timezone` | string | No | Valid IANA/System TimeZone (default `"Asia/Jakarta"`) | Hotel timezone |
| `checkInTime` | string | No | `HH:mm` format (default `"14:00"`) | Check-in time |
| `checkOutTime` | string | No | `HH:mm` format (default `"12:00"`) | Check-out time |
| `cancellationHours` | integer | No | `0–8760` (default `24`) | Free cancellation cutoff hours before check-in |
| `taxPercent` | decimal | No | `0–100` (default `10`) | Tax percentage |
| `servicePercent` | decimal | No | `0–100` (default `5`) | Service charge percentage |
| `extraFee` | decimal | No | `>= 0` (default `0`) | Fixed extra fee per booking (IDR) |
| `latitude` | decimal / null | No | `-90` to `90` | Latitude coordinate |
| `longitude` | decimal / null | No | `-180` to `180` | Longitude coordinate |

- **Success Response (`200 OK`):** `{ "id": 4 }`.
- **Error Response:** `400` (validation), `401`, `403`, `409` (duplicate slug).

#### `GET /api/manage/hotels/{hotelId}`
- **Description & Business Behavior:** Retrieves `Hotel` object details for management purposes.
- **Access:** `Manager`, `FrontDesk`, `Admin`.
- **Path Parameters:** `hotelId` (`long`, required).
- **Success Response (`200 OK`):** `Hotel` object.

#### `PUT /api/manage/hotels/{hotelId}`
- **Description & Business Behavior:** Updates hotel profile, tax/service rates, operating hours, and policies (does not change publication `Status`).
- **Access:** `Manager`, `Admin`.
- **Path Parameters:** `hotelId` (`long`, required).
- **Request Body:** Same as `POST /api/manage/hotels`.
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400`, `401`, `403`, `409` (duplicate slug).

#### `POST /api/manage/hotels/{hotelId}/submit`
- **Description & Business Behavior:** Submits a `Draft` or `Rejected` hotel for Admin review (`Status = 'Pending Review'`). Validates hotel data completeness and ensures at least 1 room unit has been created.
- **Access:** `Manager`, `Admin`.
- **Path Parameters:** `hotelId` (`long`, required).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400` (invalid profile or no rooms yet), `401`, `403`, `404`, `409` (status is not `Draft`/`Rejected`).

#### `GET /api/manage/hotels/{hotelId}/room-types`
- **Description & Business Behavior:** Retrieves the list of all room types belonging to the hotel.
- **Access:** All `HotelRole` (`Manager`, `FrontDesk`, `Housekeeping`), `Admin`.
- **Success Response (`200 OK`):** Array of `RoomType` objects.

#### `POST /api/manage/hotels/{hotelId}/room-types`
- **Description & Business Behavior:** Adds a new room type to the hotel.
- **Access:** `Manager`, `Admin`.
- **Request Body (`RoomType`):** `name` (required, 1–120 chars), `capacity` (`1–20`), `size` (`>= 1`), `basePrice` (`1–100000000`), `weekendPrice` (`null` or `1–100000000`), `description` (max 10000), `facilities` (max 2000), `photos` (max 20000).
- **Success Response (`200 OK`):** `{ "id": 7 }`.

#### `PUT /api/manage/hotels/{hotelId}/room-types/{id}`
- **Description & Business Behavior:** Updates room type data. Disallows reducing `capacity` if active bookings (`Pending Payment`, `Confirmed`, `Checked-in`, `Cancellation Requested`) exist for that room type.
- **Access:** `Manager`, `Admin`.
- **Path Parameters:** `hotelId` (`long`), `id` (`long` — room type ID).
- **Request Body:** Same as `POST /room-types`.
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400`, `401`, `403`, `404`, `409` (capacity reduced while active bookings exist).

#### `GET /api/manage/hotels/{hotelId}/rooms`
- **Description & Business Behavior:** Retrieves all room units belonging to the hotel sorted by room number, including `RoomTypeName`.
- **Access:** All `HotelRole`, `Admin`.
- **Success Response (`200 OK`):** Array of room unit objects (`Id`, `HotelId`, `RoomTypeId`, `Number`, `Status`, `HousekeepingStatus`, `RoomTypeName`).

#### `POST /api/manage/hotels/{hotelId}/rooms`
- **Description & Business Behavior:** Adds a new physical room unit with initial status `Ready` and `Inspected`, and records daily inventory history (`RoomInventoryHistory`).
- **Access:** `Manager`, `Admin`.
- **Request Body (`RoomInput`):** `roomTypeId` (`long`, required, belongs to `hotelId`), `number` (string, required, 1–30 chars, unique per hotel), `status` (string, ignored on insert as it defaults to `Ready`).
- **Success Response (`200 OK`):** `{ "id": 25 }`.
- **Error Response:** `400`, `401`, `403`, `409` (duplicate room number).

#### `PUT /api/manage/hotels/{hotelId}/rooms/{id}`
- **Description & Business Behavior:** Updates room number or inventory status (`Ready`, `Maintenance`, `Out of Order`). Cannot reassign `roomTypeId`, cannot be modified when room `Status` is `Occupied`/`Cleaning` or `HousekeepingStatus != 'Inspected'`, and when blocked (`!= 'Ready'`), ensures remaining supply is still sufficient for all active bookings on upcoming dates.
- **Access:** `Manager`, `Admin`.
- **Path Parameters:** `hotelId` (`long`), `id` (`long` — room unit ID).
- **Request Body (`RoomInput`):** `roomTypeId` (`long`, must match previous value), `number` (string, 1–30 chars), `status` (`"Ready"`, `"Maintenance"`, or `"Out of Order"`).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400`, `401`, `403`, `404`, `409`.

#### `GET /api/manage/hotels/{hotelId}/availability`
- **Description & Business Behavior:** Returns the daily availability matrix for each room type within the `start` to `end` range (`end` exclusive, max 62 days, past dates allowed).
- **Access:** `Manager`, `FrontDesk`, `Admin`.
- **Query Parameters:** `start` (DateTime `YYYY-MM-DD`, required), `end` (DateTime `YYYY-MM-DD`, required, `> start`, difference `<= 62` days).
- **Success Response (`200 OK`):** Array of `{ "id": 1, "name": "Deluxe Garden", "date": "2026-12-01", "available": 4 }` objects.

#### `GET /api/manage/hotels/{hotelId}/rates`
- **Description & Business Behavior:** Retrieves up to 1000 latest special calendar rate entries (`RateCalendar`) for the hotel.
- **Access:** `Manager`, `FrontDesk`, `Admin`.
- **Success Response (`200 OK`):** Array of `RateCalendar` rows (`RoomTypeId`, `StayDate`, `Price`, `Name`).

#### `POST /api/manage/hotels/{hotelId}/rates`
- **Description & Business Behavior:** Sets or overwrites special nightly rates (`RateCalendar`) for a room type across the date range `start` to `end` (inclusive, max 365 days, `price` between `1` and `100,000,000`).
- **Access:** `Manager`, `Admin`.
- **Request Body (`RateInput`):** `roomTypeId` (`long`), `start` (Date), `end` (Date, `>= start`), `price` (decimal, `1–100000000`).
- **Success Response (`200 OK`):** `{ "message": "..." }`.

#### `GET /api/manage/hotels/{hotelId}/rate-plans`
- **Description & Business Behavior:** Retrieves all *rate plans* for all room types at the hotel.
- **Access:** `Manager`, `FrontDesk`, `Admin`.
- **Success Response (`200 OK`):** Array of `RatePlan` objects + `RoomTypeName`.

#### `POST /api/manage/hotels/{hotelId}/rate-plans`
- **Description & Business Behavior:** Creates a new *rate plan* for one of the hotel's room types.
- **Access:** `Manager`, `Admin`.
- **Request Body (`RatePlan`):** `roomTypeId` (`long`, required, belongs to `hotelId`), `name` (string, required, 1–100 chars), `cancellationHours` (integer, `0–8760`, default `24`), `adjustmentPercent` (decimal, `-90` to `200`, default `0`), `refundable` (boolean, default `true`), `active` (boolean, default `true`).
- **Success Response (`200 OK`):** `{ "id": 3 }`.

#### `PUT /api/manage/hotels/{hotelId}/rate-plans/{id}`
- **Description & Business Behavior:** Updates an existing *rate plan* (`roomTypeId` cannot be changed).
- **Access:** `Manager`, `Admin`.
- **Path Parameters:** `hotelId` (`long`), `id` (`long` — rate plan ID).
- **Request Body:** Same as `POST /rate-plans`.
- **Success Response (`200 OK`):** `{ "message": "..." }`.

#### `GET /api/manage/hotels/{hotelId}/bookings`
- **Description & Business Behavior:** Retrieves up to 500 hotel bookings (`ORDER BY b.Id DESC`) along with `PaymentStatus`.
- **Access:** `Manager`, `FrontDesk`, `Admin`.
- **Query Parameters:** `q` (optional, searches `Code`, `GuestName`, or `Id`), `status` (optional, exact booking status match), `arrival` (optional, Date `CheckIn`), `departure` (optional, Date `CheckOut`).
- **Success Response (`200 OK`):** Array of `Bookings` rows + `PaymentStatus`.

#### `GET /api/manage/hotels/{hotelId}/guests`
- **Description & Business Behavior:** Retrieves up to 500 guest entries (`Guests`) along with booking code, stay dates, status, phone, and email.
- **Access:** `Manager`, `FrontDesk`, `Admin`.
- **Success Response (`200 OK`):** Array of `{ "Name", "Code", "CheckIn", "CheckOut", "Status", "Phone", "Email" }` objects.

#### `GET /api/manage/hotels/{hotelId}/payments`
- **Description & Business Behavior:** Retrieves up to 500 payments and 500 refunds belonging to the hotel.
- **Access:** `Manager`, `Admin`.
- **Success Response (`200 OK`):** `{ "payments": [...], "refunds": [...] }`.

#### `GET /api/manage/hotels/{hotelId}/housekeeping`
- **Description & Business Behavior:** Retrieves up to 300 latest housekeeping tasks along with room number and assignee name (`AssignedName`).
- **Access:** All `HotelRole`, `Admin`.
- **Success Response (`200 OK`):** Array of housekeeping tasks.

#### `PUT /api/manage/hotels/{hotelId}/housekeeping/{id}`
- **Description & Business Behavior:** Updates housekeeping task status in strict sequential order: `To Clean -> Cleaning -> Clean -> Inspected` (or keeps the same status to update notes/assignment). Rejects updates if the room is still `Occupied`. When a task reaches `Inspected`, the room unit status automatically reverts to `Ready` (otherwise `Cleaning`). Changing `assignedTo` is only permitted for `Manager`/`Admin`, and the target user must be active with `Manager` or `Housekeeping` role at that hotel.
- **Access:** `Manager`, `Housekeeping`, `Admin`.
- **Path Parameters:** `hotelId` (`long`), `id` (`long` — housekeeping task ID).
- **Request Body (`TaskInput`):** `status` (string, required), `assignedTo` (`long` / `null`), `notes` (string, max 2000 characters).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400`, `401`, `403`, `404`, `409` (invalid status sequence or room still `Occupied`).

#### `GET /api/manage/hotels/{hotelId}/staff`
- **Description & Business Behavior:** Retrieves the list of all staff registered in `HotelUsers` for that hotel.
- **Access:** `Manager`, `Admin`.
- **Success Response (`200 OK`):** Array of `{ "Id", "Name", "Email", "Phone", "AccountActive", "Role", "Active" }` objects.

#### `POST /api/manage/hotels/{hotelId}/staff`
- **Description & Business Behavior:** Adds/updates a staff membership (`Manager`, `FrontDesk`, or `Housekeeping`) at the hotel. If the email is not yet registered in `Users`, creates a new `Staff` account with a random password and sends a `Reset` token via notification for initial password setup. Users cannot deactivate or demote themselves.
- **Access:** `Manager`, `Admin`.
- **Request Body (`StaffInput`):** `name` (required, 1–120), `email` (required, valid email), `phone` (required, 1–40), `role` (`"Manager"`, `"FrontDesk"`, `"Housekeeping"`), `active` (boolean).
- **Success Response (`200 OK`):** `{ "message": "..." }`.

#### `POST /api/manage/hotels/{hotelId}/customers`
- **Description & Business Behavior:** Finds an active customer by `email` for walk-in bookings, or creates a new `Customer` account with a random password and sends a password reset link if the email does not exist. Note: uses the `Identity.RegisterInput` DTO (the `password` property exists on the record but is ignored and replaced with a random token when creating a new account).
- **Access:** `Manager`, `FrontDesk`, `Admin`.
- **Request Body:** `name` (string, 1–120), `email` (string, valid email), `phone` (string, 1–40), `password` (string, required in JSON if using default record binder or empty `""`).
- **Success Response (`200 OK`):** `{ "id": 12 }`.
- **Error Response:** `400` (email is not an active customer account), `401`, `403`.

#### `POST /api/manage/hotels/{hotelId}/media`
- **Description & Business Behavior:** Uploads a hotel or room photo in `multipart/form-data` format. Validates file *magic bytes* directly (JPEG `FF D8`, PNG `89 50 4E 47`, WebP `RIFF....WEBP`) with size `12 bytes` to `5 MB`, then saves it to `{MediaPath}/{hotelId}/{randomToken}{ext}`.
- **Access:** `Manager`, `Admin`.
- **Request Headers:** `Content-Type: multipart/form-data`
- **Request Body (Form Data):** `file` field (binary JPEG/PNG/WebP, 12 B – 5 MB).
- **Success Response (`200 OK`):** `{ "url": "/media/1/a1b2c3...jpg" }`.
- **Error Response:** `400` (not multipart form, missing file, exceeds 5 MB, or not JPEG/PNG/WebP), `401`, `403`.
- **Example `curl`:**
  ```bash
  curl -X POST http://localhost:5270/api/manage/hotels/1/media \
    -H "Authorization: Bearer <TOKEN>" \
    -F "file=@./kamar.jpg"
  ```

---

### 5.7 Reporting & Hotel Dashboard (`Modules/Reporting.cs`)

#### `GET /api/manage/hotels/{hotelId}/report`
- **Description & Business Behavior:** Generates a hotel financial and occupancy report for the date range `start` to `end` (inclusive, max 367 days: `(end - start).Days <= 366`). Calculates `grossCollected`, `refunds`, `netCollected`, `roomNightsSold`, `availableRoomNights` (based on `RoomInventoryHistory`), `occupancy` (%), arrival/departure summary, daily revenue, performance per room type (via `JSON_TABLE` on `PriceSnapshot`), summary by payment provider/status, and subtotal/tax/service/extra fee components.
- **Access:** `Manager`, `Admin`.
- **Query Parameters:** `start` (DateTime, required), `end` (DateTime, required).
- **Success Response (`200 OK`):** Complete report object with scalar metrics and breakdown arrays (`summary`, `statuses`, `daily`, `roomTypes`, `payments`, `components`).
- **Error Response:** `400` (report period exceeds 367 days), `401`, `403`.

#### `GET /api/manage/hotels/{hotelId}/dashboard`
- **Description & Business Behavior:** Retrieves today's operational summary (based on hotel timezone): 5 latest activity logs (for `Housekeeping` role, only displays `EntityType = 'HousekeepingTask'`), counts of `occupied` rooms, `ready` rooms (Ready & Inspected), today's `arrivals`, today's `departures`, and `cleaning` tasks not yet `Inspected`.
- **Access:** All `HotelRole`, `Admin`.
- **Success Response (`200 OK`):**
  ```json
  {
    "activities": [ ... ],
    "date": "2026-11-27",
    "occupied": 2,
    "ready": 6,
    "arrivals": 1,
    "departures": 0,
    "cleaning": 1
  }
  ```

#### `GET /api/manage/hotels/{hotelId}/report.csv`
- **Description & Business Behavior:** Exports all numeric/string scalar metric properties from `Report(...)` in a two-column CSV format (`Metric,Value`) with UTF-8 BOM.
- **Access:** `Manager`, `Admin`.
- **Query Parameters:** `start` (DateTime, required), `end` (DateTime, required).
- **Success Response (`200 OK`):** File download `hotelease-report-{hotelId}.csv` (`Content-Type: text/csv`).

---

### 5.8 Platform Administration (`Modules/Administration.cs`)

All endpoints in this module are **exclusively accessible by global `Admin`** (`Users.Role == "Admin"`).

#### `GET /api/admin/dashboard`
- **Description & Business Behavior:** Returns global metrics summary: total hotels, total customers, total bookings, `Pending Review` hotel count, and total `netCollected` across the platform.
- **Success Response (`200 OK`):** `{ "hotels": 3, "customers": 1, "bookings": 10, "pendingHotels": 0, "netCollected": 5000000 }`.

#### `GET /api/admin/hotels`
- **Description & Business Behavior:** Returns all hotels (`ORDER BY Id DESC`).
- **Success Response (`200 OK`):** Array of `Hotel` objects.

#### `PUT /api/admin/hotels/{id}/status`
- **Description & Business Behavior:** Moderates hotel publication status to `"Active"`, `"Rejected"`, or `"Suspended"`. If changed to `"Active"`, the system re-validates all hotel data (`ValidateHotel`) and ensures the hotel has at least 1 room unit. Logs `HotelModerated` audit.
- **Path Parameters:** `id` (`long`, required) — hotel ID.
- **Request Body:** `status` (`"Active"`, `"Rejected"`, or `"Suspended"`), `reason` (string, required, 1–2000 characters).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400` (invalid status/profile or no room units yet), `401`, `403`, `404`.

#### `GET /api/admin/users`
- **Description & Business Behavior:** Retrieves up to 500 users (`ORDER BY Id DESC`) with optional `q` filter on `Name` or `Email`.
- **Query Parameters:** `q` (string, optional).
- **Success Response (`200 OK`):** Array of `User` objects.

#### `PUT /api/admin/users/{id}/status`
- **Description & Business Behavior:** Activates or deactivates a user account (`Active = true/false`) and deletes all their active sessions in `Sessions`. Admins cannot deactivate their own account.
- **Path Parameters:** `id` (`long`, required) — user ID.
- **Request Body:** `active` (boolean, required), `reason` (string, required, 1–2000 characters).
- **Success Response (`200 OK`):** `{ "message": "..." }`.
- **Error Response:** `400` (deactivating self or empty reason), `401`, `403`, `404`.

#### `GET /api/admin/managers`
- **Description & Business Behavior:** Retrieves the list of staff/manager relations across all hotels (`HotelUsers` joined with `Users` & `Hotels`).
- **Success Response (`200 OK`):** Array of `{ "Id", "Name", "Email", "HotelName", "HotelId", "Role", "Active" }` objects.

#### `GET /api/admin/bookings`
- **Description & Business Behavior:** Retrieves up to 500 latest bookings across all hotels along with `HotelName`.
- **Success Response (`200 OK`):** Array of `Bookings` rows + `HotelName`.

#### `GET /api/admin/payments`
- **Description & Business Behavior:** Retrieves up to 500 latest payment transactions and 500 latest refunds across all hotels.
- **Success Response (`200 OK`):** `{ "payments": [...], "refunds": [...] }`.

#### `GET /api/admin/audit-logs`
- **Description & Business Behavior:** Retrieves up to 500 latest audit logs (`ORDER BY a.Id DESC`) along with `ActorName`.
- **Query Parameters:** `hotelId` (`long`, optional), `action` (string, optional, `LIKE` filter).
- **Success Response (`200 OK`):** Array of `AuditLogs` objects + `ActorName`.

#### `GET /api/admin/settings`
- **Description & Business Behavior:** Reads the global payment hold timeout setting (`HoldMinutes`).
- **Success Response (`200 OK`):** `{ "holdMinutes": 15 }`.

#### `PUT /api/admin/settings`
- **Description & Business Behavior:** Updates `HoldMinutes` (valid range `5–60` minutes) and logs `SettingsUpdated` audit.
- **Request Body:** `holdMinutes` (integer, required, `5–60`), `reason` (string, required, 1–2000 characters).
- **Success Response (`200 OK`):** `{ "message": "..." }`.

---

## 6. Real-Time / WebSocket / SSE / Webhooks

- **WebSocket / SSE:** The HotelEase API **does not use** WebSockets or Server-Sent Events (SSE); client-server communication is entirely **HTTP REST** (aside from the `OperationsWorker` background process running every 20 seconds on the server to expire reservations and send SMTP notification emails).
- **Inbound Webhook:** 1 HTTP POST webhook endpoint is available:
  - `POST /api/payments/midtrans/webhook` — Receives transaction and refund event notifications from Midtrans Sandbox.
  - Security verification uses `signature_key` with the formula `SHA512(order_id + status_code + gross_amount + Payment:ServerKey)` and idempotent processing backed by the `PaymentEvents` table (`EventKey` as primary key).

---

## 7. Rate Limiting, Security & Operational Notes

- **Rate Limiting:**
  - The `"auth"` policy uses a fixed-window limiter per IP (`RemoteIpAddress`): maximum **30 requests per 1 minute**, no queuing (`QueueLimit = 0`), returning HTTP `429 Too Many Requests` when exceeded.
  - Applied to: `POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/forgot-password`, and `POST /api/auth/reset-password`.
- **CORS:** The ASP.NET Core backend does not enable CORS middleware (`AddCors`/`UseCors` is not configured); cross-origin browser access is handled by serving the API on the same origin via the Nginx reverse proxy (`frontend/nginx.conf`) or Angular dev proxy (`frontend/proxy.conf.json`).
- **Request Size & File Upload Limits:**
  - Kestrel `MaxRequestBodySize`: **6 MB** (`6 * 1024 * 1024` bytes), matching `client_max_body_size 6m` in Nginx.
  - Media upload (`POST /api/manage/hotels/{hotelId}/media`): minimum **12 bytes**, maximum **5 MB**, accepts only **JPEG**, **PNG**, or **WebP** images verified via file *magic bytes*.
- **Query Limits / No Pagination:** List endpoints use fixed `LIMIT` bounds (`100` notifications, `300` housekeeping tasks, `500` bookings/guests/payments/users/audit logs, `1000` calendar rates, `50` hotel reviews).
- **Security Headers:** Every response includes `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin`, and `X-Frame-Options: DENY`.
- **Concurrency & Inventory Integrity:** All booking, payment, check-in, check-out, room modification, and rate plan mutations use `ReadCommitted` database transactions with hotel row locking (`SELECT Id FROM Hotels WHERE Id=@hotelId FOR UPDATE`) to prevent double bookings and race conditions.
- **Background Worker (`OperationsWorker`):** Runs every 20 seconds to: (1) mark `Pending Payment` bookings past `ExpiresAt` as `Expired`, (2) create D-1 check-in reminder notifications for `Confirmed` bookings, and (3) send up to 20 `Pending` emails per cycle via SMTP (`Mail:Host`, default `mailpit:1025`, max 10 attempts).
