# HotelEase - Hotel Reservation & Management System

![Project Banner](screenshots/banner.webp)

![Project Type](https://img.shields.io/badge/Project_Type-Full--Stack-blue)
![Primary Language](https://img.shields.io/badge/Primary_Language-C%23_%2F_TypeScript-blue)
![Framework](https://img.shields.io/badge/Framework-ASP.NET_Core_%26_Angular-orange)
![Runtime / Platform](https://img.shields.io/badge/Runtime_%2F_Platform-.NET_10_%2F_Node.js-green)
![Package Manager](https://img.shields.io/badge/Package_Manager-npm_%2F_NuGet-red)
![Build Tool](https://img.shields.io/badge/Build_Tool-Angular_CLI_%26_dotnet-purple)
![Database](https://img.shields.io/badge/Database-MySQL-informational)
![Project Status](https://img.shields.io/badge/Project_Status-Production--Ready-success)
![Project Year](https://img.shields.io/badge/Project_Year-2026-blue)
![License](https://img.shields.io/badge/License-MIT-yellow)

## Project Overview

HotelEase is a full-stack, multi-property hotel reservation and hospitality operations platform designed to unify guest booking experiences, front-desk workflows, housekeeping readiness, and platform-wide governance in a single transactional system. It addresses common operational failure modes in hospitality software—such as double-booking under concurrent checkout traffic, stale room-readiness states, and fragmented payment reconciliation—by combining an Angular single-page application with an ASP.NET Core modular monolith backed by MySQL InnoDB row-level hotel locking. The platform serves four distinct user domains: public travelers discovering and booking accommodations, hotel managers configuring room inventory and rate plans, front-desk and housekeeping staff executing daily arrival, departure, and cleaning workflows, and platform administrators moderating properties and auditing system-wide transactions.

## Key Features

- **Guest Discovery & Multi-Room Booking**: Supports destination search, stay-date filtering, adult/child occupancy matching, facility filters, sorting by price/popularity/rating, server-computed quotes, and multi-room reservations with per-room guest assignment.
- **Transactional Nightly Inventory Engine**: Computes peak nightly room availability across `[checkIn, checkOut)` intervals under MySQL InnoDB `READ COMMITTED` transactions with hotel-level `FOR UPDATE` locking to eliminate concurrent overselling.
- **Dynamic Pricing & Immutable Price Snapshots**: Supports base rates, Friday/Saturday weekend rates, date-specific `RateCalendar` overrides, percentage-adjusted `RatePlans` with configurable cancellation policies, and JSON price snapshots locked at booking creation.
- **Idempotent Payment & Refund Lifecycle**: Integrates a Midtrans Snap sandbox adapter (with HMAC/SHA-512 webhook signature verification) alongside a `LocalSandbox` development provider, manual payment recording, server-side reconciliation, and decoupled refund tracking.
- **Front-Desk & Housekeeping Operations**: Enforces sequential room readiness (`To Clean` → `Cleaned` → `Inspected`/`Ready`), physical room unit assignment on check-in, invoice settlement validation on check-out, no-show marking, and walk-in customer creation.
- **Reservation Change Requests & Cancellations**: Enables guests to request stay-date or quantity modifications (with manager approval) and policy-enforced cancellations that release held inventory immediately while tracking refunds independently.
- **Financial & Occupancy Reporting**: Generates date-filtered hotel reports calculating funds collected, processed refunds, net revenue, daily payment breakdowns, period occupancy rates, and downloadable CSV exports.
- **Background Operations Worker & SMTP Outbox**: Periodically expires overdue `Pending Payment` holds every 20 seconds, dispatches next-day check-in reminders in each hotel's IANA timezone, and retries persistent email notifications via SMTP/Mailpit.
- **Platform Administration & Immutable Audit Trail**: Provides cross-property KPIs, hotel publication moderation (`Draft` → `Pending Review` → `Active`/`Rejected`/`Suspended`), user and staff access governance, global hold-duration settings, and detailed JSON audit logs.

## Tech Stack

| Category | Technology | Purpose |
| --- | --- | --- |
| Frontend Framework | Angular 21 | Component-driven SPA with lazy-loaded feature routes and reactive state |
| Frontend Language | TypeScript | Strongly typed UI components, API client normalization, and routing guards |
| Styling | Tailwind CSS & PostCSS | Utility-first responsive styling and custom theme configuration |
| Backend Framework | ASP.NET Core 10 Minimal API | Modular monolith exposing REST endpoints for identity, bookings, payments, and ops |
| Backend Language | C# (.NET 10) | Business logic, decimal IDR pricing calculations, security utilities, and workers |
| Data Access | Dapper & MySqlConnector | Parameterized SQL execution and explicit InnoDB transaction management |
| Database | MySQL 8.4 (InnoDB) | Relational persistence for bookings, nightly inventory history, payments, and audits |
| Reverse Proxy | Nginx | Static SPA hosting, CSP/security header enforcement, and `/api/` & `/media/` proxy |
| Email Testing | Mailpit (SMTP) | Local SMTP capture inbox for verification, booking, reminder, and refund emails |
| Payment Integration | Midtrans Snap & LocalSandbox | Hosted checkout initiation, signed webhook processing, and payment reconciliation |
| Containerization | Docker & Docker Compose | Multi-service orchestration for frontend, backend, MySQL, and Mailpit |
| Automated Testing | Python (`urllib`, `concurrent.futures`) | End-to-end HTTP + MySQL acceptance test suite covering concurrency and RBAC |

## Application Architecture

HotelEase follows a containerized modular-monolith architecture where Nginx acts as the single public entry point, serving the compiled Angular SPA while proxying `/api/*` and `/media/*` requests to the ASP.NET Core 10 backend. Within the backend, domain modules (`Identity`, `Catalog`, `Bookings`, `BookingChanges`, `Payments`, `Management`, `Pricing`, `Reporting`, and `Administration`) share a scoped `Database` transaction manager and `Inventory` service backed by MySQL 8.4 InnoDB, while a background `OperationsWorker` service handles reservation hold expirations and SMTP outbox delivery to Mailpit.

```mermaid
flowchart LR
    Client["Browser (Angular 21 SPA)"] -->|"HTTP :4270"| Nginx["Nginx Reverse Proxy & Static Server"]
    Nginx -->|"/api/* & /media/*"| API["ASP.NET Core 10 Modular Monolith (:8080)"]
    API -->|"Dapper / Parameterized SQL (FOR UPDATE)"| DB[("MySQL 8.4 InnoDB")]
    API -->|"Read / Write Uploads"| Media["Persistent Media Volume (/app/media)"]
    API -->|"Snap Checkout & Status GET"| Midtrans["Midtrans Sandbox / LocalSandbox"]
    Midtrans -->|"Signed SHA-512 Webhook"| API
    Worker["OperationsWorker (20s PeriodicTimer)"] -->|"Expire Holds & Outbox Query"| DB
    Worker -->|"SMTP :1025"| Mailpit["Mailpit / SMTP Relay (:8270)"]
```

## Screenshots / Preview

### 1. Authentication & Sign-In Screen
![Authentication & Sign-In Screen](screenshots/image1.webp)
Split-screen authentication interface pairing an editorial brand showcase on the left with a clean email and password sign-in form on the right. Users can authenticate into customer, staff, or administrator accounts, navigate to registration, or initiate password recovery.

### 2. Hotel Discovery & Search Portal
![Hotel Discovery & Search Portal](screenshots/image2.webp)
Primary public landing page featuring a full-width hero banner and an integrated search bar for destination, check-in/check-out dates, and guest/room counts. Below the hero, travelers can filter active properties by facilities and sort results with live availability indicators.

### 3. Hotel Detail & Room Selection
![Hotel Detail & Room Selection](screenshots/image3.webp)
Property detail page for Serambi Braga presenting the multi-image photo gallery, address metadata, amenity checklist, and a sticky stay-date planner widget. Travelers adjust stay dates and guest counts here to inspect real-time nightly pricing and select room types.

### 4. Reservation Checkout & Guest Details
![Reservation Checkout & Guest Details](screenshots/image4.webp)
Multi-step checkout screen capturing booker contact information, per-room primary guest names, and optional special requests. A sticky summary panel itemizes room subtotals, taxes, service charges, extra fees, discounts, and the final IDR total prior to creating the reservation hold.

### 5. Customer Reservation History
![Customer Reservation History](screenshots/image5.webp)
Customer account booking ledger displaying reservation cards filtered by status tabs (`All`, `Upcoming`, `History`). Each card highlights the property thumbnail, stay window, generated booking code, confirmation or cancellation badge, and total payment amount.

### 6. Customer Booking Detail & Cancellation
![Customer Booking Detail & Cancellation](screenshots/image6.webp)
Detailed reservation view presenting booking code `HE-67D6D180460D0C0A`, check-in/check-out times in the property's local timezone, room rate breakdown, and guest notes. The right-hand summary panel provides price transparency and an action to request cancellation within policy rules.

### 7. Customer Profile & Notification Feed
![Customer Profile & Notification Feed](screenshots/image7.webp)
Account preferences page combining an editable personal profile form and email verification status on the left with a chronological journey notification feed on the right. Travelers can review persisted booking confirmations, cancellation decisions, and refund updates directly in-app.

### 8. Hotel Manager Workspace Dashboard
![Hotel Manager Workspace Dashboard](screenshots/image8.webp)
Operational command center for property managers featuring a property switcher in the sidebar, a welcome banner, and four live KPI cards tracking today's arrivals, departures, occupied rooms, and ready rooms. The lower panels display recent operational events alongside daily check-in readiness reminders.

### 9. Manager Reservations Directory
![Manager Reservations Directory](screenshots/image9.webp)
Comprehensive hotel reservation table allowing managers to search by booking code, guest name, or ID and filter by status, arrival date, or departure date. A primary action button enables staff to initiate direct walk-in reservations from the workspace.

### 10. Manager Operational Booking Detail
![Manager Operational Booking Detail](screenshots/image10.webp)
Staff-facing reservation inspection screen displaying full guest contact details, room type pricing snapshots, stay metadata, and payment/refund audit controls. Operational staff use this view to review booking states and execute front-desk or financial actions.

### 11. Manager Check-In & Check-Out Queue
![Manager Check-In & Check-Out Queue](screenshots/image11.webp)
Dedicated arrival and departure operations view designed for processing daily guest check-ins and check-outs. Staff can narrow the reservation list by date filters and booking status to locate guests scheduled for arrival or departure.

### 12. Manager Guest Directory
![Manager Guest Directory](screenshots/image12.webp)
Chronological guest manifest mapping individual guest names to their booking codes, arrival and departure dates, and current reservation status. This view gives property managers quick visibility into incoming and in-house guests across reservations.

### 13. Manager Housekeeping Board
![Manager Housekeeping Board](screenshots/image13.webp)
Room readiness board tracking physical room numbers alongside sequential housekeeping statuses (`To Clean`, `Cleaned`, `Inspected`), assigned staff members, and operational notes. Managers and supervisors monitor room turnover here before units become eligible for check-in.

### 14. Manager Payments & Refunds Ledger
![Manager Payments & Refunds Ledger](screenshots/image14.webp)
Property financial transaction log listing payment references, associated booking codes, payment providers (`LocalSandbox`, `Manual`), IDR totals, and settlement or refund statuses. Managers can trigger gateway reconciliation directly from each transaction row.

### 15. Manager Property Profile & Media Gallery
![Manager Property Profile & Media Gallery](screenshots/image15.webp)
Property profile management screen presenting hotel description, amenities, check-in/check-out times, timezone, tax/service fees, and cancellation policies. An integrated media uploader lets managers upload JPEG, PNG, or WebP photos and manage gallery cover ordering.

### 16. Manager Room Types Configuration
![Manager Room Types Configuration](screenshots/image16.webp)
Room category management tab displaying room type names, guest capacities, floor areas in square meters, base nightly rates, and weekend tariffs. Managers can add new room types, edit specifications, or upload room-specific gallery photos.

### 17. Manager Physical Room Units Management
![Manager Physical Room Units Management](screenshots/image17.webp)
Unit-level inventory view mapping each physical room number to its parent room type, operational readiness (`Ready`, `Occupied`, `Blocked`), and housekeeping state. This separation between sellable room types and physical units prevents blocking actions from overselling held inventory.

### 18. Manager Rate Plans & Date-Specific Pricing
![Manager Rate Plans & Date-Specific Pricing](screenshots/image18.webp)
Pricing administration view displaying configurable rate plans with percentage adjustments, refundable flags, and cancellation hour windows, followed by date-specific calendar tariff overrides. Managers use this interface to fine-tune seasonal pricing and booking flexibility.

### 19. Manager Nightly Room Availability Calendar
![Manager Nightly Room Availability Calendar](screenshots/image19.webp)
Nightly inventory availability table calculating exact sellable room counts per room type for each night across a selected `[start, end)` range. Staff can verify remaining capacity before confirming group or walk-in bookings.

### 20. Manager Financial & Occupancy Analytics Report
![Manager Financial & Occupancy Analytics Report](screenshots/image20.webp)
Date-range revenue and occupancy analytics dashboard summarizing funds collected, processed refunds, net revenue, and room-night occupancy percentage. A daily payment bar chart visualizes cashflow trends, accompanied by a one-click CSV report export.

### 21. Manager Team & Role-Based Access Control
![Manager Team & Role-Based Access Control](screenshots/image21.webp)
Property staff directory listing team members, email addresses, assigned hotel roles (`Manager`, `FrontDesk`, `Housekeeping`), hotel access states, and account statuses. Managers can invite new staff members or adjust property-level access rights.

### 22. Front Desk Workspace Dashboard
![Front Desk Workspace Dashboard](screenshots/image22.webp)
Role-scoped operational dashboard tailored for `FrontDesk` staff, displaying live arrival, departure, occupancy, and ready-room metrics. Notice that administrative and financial configuration menus are omitted from the sidebar according to backend RBAC permissions.

### 23. Front Desk Reservations Queue
![Front Desk Reservations Queue](screenshots/image23.webp)
Front-desk booking lookup view supporting search by booking code or guest name, status filtering, and walk-in booking creation. Reception staff rely on this queue to locate reservations and assist arriving travelers.

### 24. Front Desk Reservation Detail View
![Front Desk Reservation Detail View](screenshots/image24.webp)
Operational detail page accessible to `FrontDesk` staff showing guest contact metadata, room type breakdown, stay schedule, and price summary. It surfaces staff-authorized actions without exposing manager-only pricing or refund configuration controls.

### 25. Front Desk Check-In & Check-Out Operations
![Front Desk Check-In & Check-Out Operations](screenshots/image25.webp)
Arrival and departure processing table used by reception staff to verify guest readiness and filter stays by arrival or departure dates. From here, staff open individual reservations to assign ready physical units during check-in or finalize check-out.

### 26. Front Desk Guest Roster
![Front Desk Guest Roster](screenshots/image26.webp)
Front-desk guest list displaying scheduled and in-house guests alongside booking codes, stay dates, and confirmation badges. This allows receptionists to quickly cross-reference guest names during check-in inquiries.

### 27. Front Desk Housekeeping Status Monitor
![Front Desk Housekeeping Status Monitor](screenshots/image27.webp)
Operational housekeeping status view enabling front-desk personnel to inspect which rooms are `To Clean`, `Cleaned`, or `Inspected` before assigning them to arriving guests. Notes from housekeeping staff are surfaced inline for immediate coordination.

### 28. Front Desk Nightly Availability Lookup
![Front Desk Nightly Availability Lookup](screenshots/image28.webp)
Nightly room inventory query view scoped to `FrontDesk` permissions for checking sellable unit counts across upcoming dates. Reception staff use this table to answer phone inquiries and confirm walk-in availability accurately.

### 29. Housekeeping Workspace Dashboard
![Housekeeping Workspace Dashboard](screenshots/image29.webp)
Minimal, task-focused dashboard for `Housekeeping` personnel, restricting sidebar navigation exclusively to Dashboard and Housekeeping. Live room readiness counters and recent housekeeping status logs keep staff aligned on turnover priorities.

### 30. Housekeeping Task Queue & Room Readiness
![Housekeeping Task Queue & Room Readiness](screenshots/image30.webp)
Housekeeping task table listing room numbers, sequential cleaning statuses, assigned attendants, and room inspection notes. Attendants update task stages sequentially so rooms only become `Ready` after passing inspection.

### 31. Platform Administrator Dashboard
![Platform Administrator Dashboard](screenshots/image31.webp)
Global platform administration overview aggregating total registered properties, customer accounts, cross-property reservations, and net collected funds. Quick-access actions lead directly to hotel moderation queues and the system-wide audit log.

### 32. Admin Hotel Moderation Queue
![Admin Hotel Moderation Queue](screenshots/image32.webp)
Platform-wide property governance table listing every hotel with its city, contact email, and publication status (`Draft`, `Pending Review`, `Active`, `Rejected`, `Suspended`). Administrators review property submissions and approve or suspend public visibility with mandatory audit reasons.

### 33. Admin User Account Management
![Admin User Account Management](screenshots/image33.webp)
Global user directory enabling administrators to search accounts by name or email, inspect customer vs. staff roles, verify email verification flags, and activate or suspend accounts (automatically revoking active sessions upon suspension).

### 34. Admin Manager & Property Access Matrix
![Admin Manager & Property Access Matrix](screenshots/image34.webp)
Cross-hotel authorization overview mapping every staff member to their assigned properties, hotel-scoped roles (`Manager`, `FrontDesk`, `Housekeeping`), and access status. Administrators use this matrix to audit multi-property staff memberships across the platform.

### 35. Admin Cross-Property Reservations Monitor
![Admin Cross-Property Reservations Monitor](screenshots/image35.webp)
Unified reservation ledger displaying bookings across all properties with booking IDs, codes, hotel names, guest names, check-in dates, IDR totals, and statuses (`Confirmed`, `Completed`, `Cancelled`, `Expired`, `No-show`).

### 36. Admin Platform Transactions & Refunds Monitor
![Admin Platform Transactions & Refunds Monitor](screenshots/image36.webp)
Global financial monitoring view aggregating payment references, hotel IDs, providers (`LocalSandbox`, `Manual`), amounts, and payment/refund lifecycle states across all participating hotels.

### 37. Admin Immutable Audit Log Explorer
![Admin Immutable Audit Log Explorer](screenshots/image37.webp)
Searchable platform audit explorer recording actor names, hotel IDs, action types (such as `BookingExpired`, `HotelModerated`, and `NoShow`), target entities, UTC timestamps, and expandable JSON change payloads.

### 38. Admin Global Platform Configuration
![Admin Global Platform Configuration](screenshots/image38.webp)
Platform settings interface allowing administrators to configure the global reservation payment-hold duration (`HoldMinutes`, 5–60 minutes) while requiring an explicit change reason stored in the audit log.

## Prerequisites

- **Docker & Docker Compose** (v2.20+ recommended for containerized full-stack execution with MySQL 8.4 and Mailpit)
- **PowerShell** (Windows PowerShell 5.1 or PowerShell 7+ for running `setup.ps1`)
- **Python 3.10+** (optional, required only for running the HTTP + MySQL acceptance test suite in `backend/tests/integration.py`)
- **.NET 10 SDK & Node.js 24 / npm** (optional, required only if running or building backend/frontend outside Docker containers)

## Installation & Setup

1. Clone the repository and enter the project directory:
   ```bash
   git clone https://github.com/weztcy/HotelEase-Hotel-Reservation-Management-System.git
   cd "HotelEase - Hotel Reservation & Management System"
   ```

2. Generate local secrets in `.env` (from `.env.example`) and build/start all Docker Compose services using the provided setup script:
   ```powershell
   .\setup.ps1
   ```
   Alternatively, if you prefer manual setup without `setup.ps1`, copy `.env.example` to `.env`, populate `MYSQL_PASSWORD`, `MYSQL_ROOT_PASSWORD`, and `SEED_PASSWORD`, and launch the stack:
   ```bash
   cp .env.example .env
   docker compose up -d --build
   ```

3. (Optional) To install frontend dependencies locally for IDE support or standalone builds:
   ```bash
   cd frontend
   npm ci
   ```

## Usage

Once the Docker Compose stack (`mysql`, `mailpit`, `backend`, `frontend`) is healthy, the web application, API, and local email inbox are bound to loopback ports:

1. Open the HotelEase web application in your browser at `http://localhost:4270`.
2. Inspect captured transactional emails (registration verification, password reset, booking confirmations, check-in reminders, and refunds) in Mailpit at `http://localhost:8270`.
3. Query the backend health or configuration endpoints directly via `http://localhost:5270/api/health` or `http://localhost:5270/api/config`.
4. Sign in with any seeded demo role using the `SEED_PASSWORD` value generated inside your local `.env` file:
   - Customer: `customer@hotelease.test`
   - Hotel Manager: `manager@hotelease.test`
   - Front Desk: `frontdesk@hotelease.test`
   - Housekeeping: `housekeeping@hotelease.test`
   - Platform Administrator: `admin@hotelease.test`

## Environment Variables

Configuration is managed through `.env` at the repository root (see `.env.example` for the template) and injected into `compose.yaml`. Never commit `.env` with live credentials to version control.

| Variable | Description | Example |
| --- | --- | --- |
| `MYSQL_PASSWORD` | Password for the `hotelease` MySQL application user | `generated-hex-secret` |
| `MYSQL_ROOT_PASSWORD` | Root password for the MySQL 8.4 container | `generated-hex-secret` |
| `SEED_PASSWORD` | Shared initial password for seeded demo accounts | `HotelEase!generated` |
| `PAYMENT_PROVIDER` | Active payment adapter (`LocalSandbox` or `Midtrans`) | `LocalSandbox` |
| `MIDTRANS_SERVER_KEY` | Midtrans Sandbox merchant server key (when using Midtrans) | `SB-Mid-server-xxxx` |
| `FRONTEND_PORT` | Host loopback port mapped to the Nginx Angular frontend | `4270` |
| `BACKEND_PORT` | Host loopback port mapped to the ASP.NET Core API | `5270` |
| `MAIL_PORT` | Host loopback port mapped to the Mailpit web UI | `8270` |

```env
MYSQL_PASSWORD=generate-with-setup
MYSQL_ROOT_PASSWORD=generate-with-setup
SEED_PASSWORD=generate-with-setup
PAYMENT_PROVIDER=LocalSandbox
MIDTRANS_SERVER_KEY=
FRONTEND_PORT=4270
BACKEND_PORT=5270
MAIL_PORT=8270
```

## API Documentation

The backend exposes a RESTful JSON API under `/api` (proxied on `:4270/api` and directly reachable on `:5270/api`). Protected routes require `Authorization: Bearer <TOKEN>`. Full endpoint contracts are documented in [docs/API.md](docs/API.md).

| Method | Endpoint | Description | Authentication |
| --- | --- | --- | --- |
| `GET` | `/api/health`, `/api/config` | Database health check and active payment/currency mode | Public |
| `POST` | `/api/auth/register`, `/api/auth/login` | Register customer account or issue 8-hour Bearer token | Public (Rate Limited) |
| `GET` | `/api/hotels`, `/api/hotels/:slug` | Search active properties, nightly availability, and reviews | Public |
| `POST` | `/api/quotes` | Compute server-side room and rate-plan pricing breakdown | Public |
| `POST` | `/api/bookings` | Create reservation hold under hotel-level InnoDB lock | Authenticated |
| `POST` | `/api/bookings/:id/payment` | Initiate or reuse idempotent payment checkout session | Authenticated |
| `POST` | `/api/payments/midtrans/webhook` | Verify SHA-512 signature and settle/refund booking | Midtrans Signature |
| `POST` | `/api/bookings/:id/cancel` | Submit policy-validated cancellation request | Authenticated |
| `POST` | `/api/manage/bookings/:id/check-in` | Assign ready physical room units and record identity ref | Manager / FrontDesk |
| `GET` | `/api/manage/hotels/:hotelId/report` | Retrieve financial revenue, refunds, and occupancy metrics | Manager |
| `PUT` | `/api/admin/hotels/:id/status` | Approve, reject, or suspend hotel publication with audit reason | Admin |
| `GET` | `/api/admin/audit-logs` | Query up to 500 recent immutable platform audit records | Admin |

Example quote/booking payload and login response:

```json
{
  "hotelId": 1,
  "checkIn": "2027-01-10",
  "checkOut": "2027-01-12",
  "adults": 2,
  "children": 0,
  "guestName": "Dimas Saputra",
  "email": "guest@example.com",
  "phone": "081234567890",
  "notes": "Quiet room away from elevator",
  "items": [
    {
      "roomTypeId": 1,
      "quantity": 1,
      "ratePlanId": null,
      "guests": ["Dimas Saputra"]
    }
  ]
}
```

## API Integration

HotelEase integrates external and local service adapters for payment processing, location mapping, and transactional email delivery.

| API / Service | Purpose | Usage |
| --- | --- | --- |
| Midtrans Snap Sandbox API | Hosted payment checkout & server-side status reconciliation | `POST https://app.sandbox.midtrans.com/snap/v1/transactions` and status `GET` in `Modules/Payments.cs` |
| Mailpit / SMTP Relay | Transactional email delivery and local inspection | `System.Net.Mail.SmtpClient` inside `OperationsWorker.cs` dispatching persisted outbox rows |
| OpenStreetMap | Property geographic coordinate visualization | External map links rendered from hotel `Latitude` and `Longitude` coordinates |

## Database Configuration

Persistence is powered by **MySQL 8.4** using the **InnoDB** storage engine with `READ COMMITTED` transaction isolation and row-level locking (`SELECT Id FROM Hotels WHERE Id=@hotelId FOR UPDATE`) to serialize inventory-mutating actions per property.

1. On backend startup (`Seed.Initialize` and `InventoryHistory.Initialize`), the API automatically executes [backend/src/HotelEase.Api/Infrastructure/schema.sql](backend/src/HotelEase.Api/Infrastructure/schema.sql) to idempotently create all 21 relational tables (`Users`, `Hotels`, `HotelUsers`, `Sessions`, `AccountTokens`, `RoomTypes`, `Rooms`, `RatePlans`, `RateCalendar`, `Bookings`, `BookingRooms`, `Guests`, `RoomAssignments`, `Payments`, `PaymentEvents`, `Refunds`, `HousekeepingTasks`, `AuditLogs`, `Notifications`, `Reviews`, `Settings`, `BookingChangeRequests`, and `RoomInventoryHistory`).
2. Incremental schema updates are applied automatically via [backend/src/HotelEase.Api/Infrastructure/Migrations.cs](backend/src/HotelEase.Api/Infrastructure/Migrations.cs).
3. To inspect or query the running MySQL instance inside Docker Compose:
   ```bash
   docker compose exec mysql sh -c 'MYSQL_PWD="$MYSQL_ROOT_PASSWORD" mysql -u root hotelease'
   ```

## Authentication & Authorization

Authentication is implemented natively in the ASP.NET Core backend without ambient cookie reliance, preventing CSRF cookie attacks while isolating role permissions per hotel.

- **Password Hashing**: Uses `PBKDF2-SHA256` with a 16-byte cryptographic random salt, 600,000 iterations, and constant-time comparison (`CryptographicOperations.FixedTimeEquals`).
- **Bearer Session Tokens**: Login issues a 256-bit random token stored client-side in `sessionStorage` and persisted server-side only as a `SHA-256` hash in `Sessions` with an 8-hour expiration window; logout, password reset, and account suspension revoke tokens immediately.
- **Rate Limiting & Upload Hardening**: Authentication routes enforce a fixed-window rate limiter (30 requests/minute per IP), media uploads validate magic bytes (`JPEG`/`PNG`/`WebP`) up to 5 MB with randomized filenames, and Nginx enforces strict `Content-Security-Policy`, `X-Frame-Options: DENY`, and `X-Content-Type-Options: nosniff` headers.
- **Multi-Tenant Role Scopes**: Platform roles (`Admin`, `Staff`, `Customer`) are separated from property-level `HotelUsers` memberships (`Manager`, `FrontDesk`, `Housekeeping`), and every `/api/manage/hotels/:hotelId/*` request is validated server-side against active membership records.

## Testing

The repository includes an automated HTTP + MySQL acceptance test suite ([backend/tests/integration.py](backend/tests/integration.py)) covering concurrency locking (12 concurrent requests competing for a single remaining room unit), idempotent payments, forged webhook rejection, housekeeping stage enforcement, and role-based access control. Recorded verification artifacts in [docs/test-results.json](docs/test-results.json) and [docs/VERIFICATION.md](docs/VERIFICATION.md) document 49 passing acceptance checks and 0 `npm audit` vulnerabilities ([docs/dependency-audit.json](docs/dependency-audit.json)).

- **Acceptance Suite (`backend/tests/integration.py`)**: Executes end-to-end HTTP assertions against the live Docker Compose API and MySQL database.
- **Frontend Production Check (`frontend/package.json`)**: Runs Angular strict template type-checking and production bundling (`ng build`).

```bash
# Run the full 49-check HTTP + MySQL acceptance suite (with Docker Compose running)
python backend/tests/integration.py

# Verify Angular production build and strict templates
cd frontend && npm run build
```

## Build & Deployment

Both application tiers use multi-stage Docker builds orchestrated by [compose.yaml](compose.yaml) with named persistent volumes (`mysql_data`, `media_data`) and loopback port bindings (`127.0.0.1`).

1. **Backend Container ([backend/Dockerfile](backend/Dockerfile))**: Builds and publishes `HotelEase.Api.csproj` using `mcr.microsoft.com/dotnet/sdk:10.0` and runs on `mcr.microsoft.com/dotnet/aspnet:10.0` under the non-root `app` user.
2. **Frontend Container ([frontend/Dockerfile](frontend/Dockerfile))**: Compiles the Angular 21 production bundle using `node:24-alpine` and serves static assets via `nginx:1.28-alpine` configured with [frontend/nginx.conf](frontend/nginx.conf).
3. **Production Build & Launch**:
   ```bash
   docker compose build
   docker compose up -d
   ```

## Contributing

Contributions are welcome to improve HotelEase features, test coverage, or documentation. Follow standard Git workflow practices when submitting changes:

1. Fork the repository.
2. Create a feature or bugfix branch (`git checkout -b feat/your-feature`).
3. Make and test your changes against the local Docker Compose stack.
4. Commit and push your branch (`git push origin feat/your-feature`).
5. Open a pull request with a clear explanation of the changes and verification results.

## License

This project is licensed under the MIT License.
See the [LICENSE](LICENSE) file for details.

## Author & Contact

**Yohanes Dimas Pratama**

- GitHub: [github.com/weztcy](https://github.com/weztcy)
- Portfolio: [yohanesdimas.com](https://yohanesdimas.com)
- LinkedIn: [linkedin.com/in/yohanes-dimas](https://www.linkedin.com/in/yohanes-dimas)
