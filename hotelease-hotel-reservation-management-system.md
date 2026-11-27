# Portfolio Project Data — HotelEase - Hotel Reservation & Management System

- **Category:** `web-development` (`Web Development`)
- **Accent Color:** `cyan`
- **Target Assets Folder:** `public/images/projects/hotelease_hotel_reservation_management/`
- **Required Local Images:** `banner.webp`, `image01.webp` .. `image38.webp`

## TypeScript Data (`ProjectCaseStudy`)

```typescript
{
  "id": "hotelease-hotel-reservation-management-system",
  "code": "PRO-82 // WEB-22",
  "title": "HotelEase - Hotel Reservation & Management System",
  "category": "web-development",
  "categoryLabel": "Website",
  "year": "2026",
  "status": "Completed",
  "accentColor": "cyan",
  "repoUrl": "https://github.com/weztcy/HotelEase-Hotel-Reservation-Management-System",
  "license": "MIT License",
  "banner": "/images/projects/hotelease_hotel_reservation_management/banner.webp",
  "summary": "Full-stack multi-property hotel reservation and operations platform with nightly inventory locking, housekeeping workflows, and Midtrans payments.",
  "projectDescription": "HotelEase unifies traveler hotel discovery, multi-room booking, front-desk check-in/out, housekeeping readiness, and platform moderation into a containerized ASP.NET Core and Angular system backed by transactional MySQL InnoDB locking and idempotent payment reconciliation.",
  "architectureSummary": "Nginx proxies the Angular 21 SPA to an ASP.NET Core 10 modular monolith backed by MySQL 8.4 InnoDB locks, Midtrans/LocalSandbox adapters, and an SMTP worker.",
  "techStack": [
    "Angular",
    "TypeScript",
    "Tailwind CSS",
    "PostCSS",
    "ASP.NET Core",
    "C#",
    "Dapper",
    "MySQL",
    "Nginx",
    "Docker",
    "Mailpit",
    "Midtrans"
  ],
  "telemetryMatrix": {
    "projectType": "Full-Stack Hospitality Platform",
    "targetPlatform": "Web Browser & Docker Containers",
    "primaryDomain": "Hotel Reservation & Operations",
    "architecturePipeline": "Angular -> Nginx -> ASP.NET Core -> MySQL",
    "testingAndAudit": "Passed",
    "projectStatus": "Completed",
    "projectYear": "2026"
  },
  "projectInfo": {
    "projectType": "Full-Stack Web Application",
    "developmentStatus": "Completed",
    "developmentYear": "2026",
    "platform": "Web Browser & Containerized Services",
    "projectCategory": "Web Development"
  },
  "projectBackground": "Hospitality operations frequently suffer from fragmented tools where public booking engines lack real-time unit readiness, concurrent checkouts oversell limited rooms, and refund tracking diverges from payment records. HotelEase resolves these gaps in one cohesive multi-property system.",
  "problemStatements": [
    {
      "title": "Concurrent Room Overselling Under Checkout Contention",
      "description": "Without serialized database locking across stay dates, simultaneous guest bookings or staff unit blocks can allocate the same physical room inventory twice.",
      "issueCode": "ISSUE_01"
    },
    {
      "title": "Disconnected Housekeeping & Front-Desk Readiness",
      "description": "When physical room inspection states are tracked outside the reservation system, front-desk staff risk assigning uncleaned or uninspected rooms at check-in.",
      "issueCode": "ISSUE_02"
    },
    {
      "title": "Duplicate Payment Callbacks & Late-Settlement Conflicts",
      "description": "Payment gateway retries or delayed webhook settlements arriving after a hold expires can corrupt booking confirmation states or lose refund accountability.",
      "issueCode": "ISSUE_03"
    },
    {
      "title": "Cross-Tenant Staff Access & Price Drift Risks",
      "description": "Multi-hotel platforms require strict property-scoped role enforcement and immutable booking price snapshots so subsequent rate edits never alter confirmed folios.",
      "issueCode": "ISSUE_04"
    }
  ],
  "projectObjectives": [
    {
      "title": "Zero Overselling via Hotel-Level InnoDB Locking",
      "description": "Serialize all availability-mutating actions with READ COMMITTED transactions and SELECT FOR UPDATE hotel locks across nightly intervals.",
      "targetTag": "TARGET_01"
    },
    {
      "title": "Enforced Sequential Room Readiness Pipeline",
      "description": "Separate sellable room types from physical room units and require sequential To Clean, Cleaned, and Inspected transitions before check-in.",
      "targetTag": "TARGET_02"
    },
    {
      "title": "Idempotent Settlement & Decoupled Refund Ledger",
      "description": "Deduplicate gateway callbacks using unique PaymentEvents keys and record late settlements as separate Refund entries without reviving expired holds.",
      "targetTag": "TARGET_03"
    },
    {
      "title": "Verifiable Multi-Role Governance & Audit Trail",
      "description": "Enforce server-side RBAC across Customer, Manager, FrontDesk, Housekeeping, and Admin roles with immutable JSON audit logging.",
      "targetTag": "TARGET_04"
    }
  ],
  "coreFeatures": [
    {
      "title": "Nightly Availability & Multi-Room Checkout",
      "description": "Calculates peak nightly occupancy across [checkIn, checkOut) dates, supports multi-room-type selections with per-room guest names, and holds inventory during payment.",
      "badge": "Booking Engine"
    },
    {
      "title": "Dynamic Rate Calendar & Rate Plans",
      "description": "Applies date-specific RateCalendar overrides, weekend tariffs, and percentage-adjusted refundable or non-refundable rate plans with JSON price snapshots.",
      "badge": "Revenue & Pricing"
    },
    {
      "title": "Front-Desk Check-In, Check-Out & Walk-In Ops",
      "description": "Validates payment status, local check-in window, and physical unit readiness during check-in, and generates housekeeping tasks automatically upon check-out.",
      "badge": "Front Office"
    },
    {
      "title": "Housekeeping Sequential Task Board",
      "description": "Tracks room cleaning stages sequentially from To Clean through Cleaned to Inspected with staff assignments and room notes.",
      "badge": "Housekeeping"
    },
    {
      "title": "Midtrans Snap & LocalSandbox Payment Flows",
      "description": "Supports SHA-512 verified Midtrans webhooks, manual staff payments, gateway status reconciliation, downloadable text receipts, and decoupled refunds.",
      "badge": "Payments"
    },
    {
      "title": "Financial & Occupancy Reporting with CSV Export",
      "description": "Computes collected funds, processed refunds, net revenue, daily payment breakdowns, and period occupancy rates using RoomInventoryHistory denominators.",
      "badge": "Analytics"
    },
    {
      "title": "Platform Moderation & Audit Explorer",
      "description": "Provides administrators with hotel publication approval workflows, user/staff suspension with instant session revocation, global hold settings, and audit logs.",
      "badge": "Governance"
    }
  ],
  "interfaceShowcase": [
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image01.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image02.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image03.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image04.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image05.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image06.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image07.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image08.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image09.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image10.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image11.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image12.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image13.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image14.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image15.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image16.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image17.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image18.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image19.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image20.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image21.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image22.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image23.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image24.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image25.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image26.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image27.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image28.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image29.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image30.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image31.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image32.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image33.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image34.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image35.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image36.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image37.webp" },
    { "imageUrl": "/images/projects/hotelease_hotel_reservation_management/image38.webp" }
  ],
  "userFlow": {
    "summary": "Travelers search active properties by dates and guest capacity, review server-computed quotes, place an inventory-locked reservation hold, and settle payment while property staff coordinate check-in, housekeeping inspection, and check-out inside role-scoped workspaces.",
    "steps": [
      {
        "step": "01",
        "title": "Property Discovery & Availability Search",
        "description": "Guest filters active hotels by destination, stay window, occupancy, and facilities via GET /api/hotels.",
        "actorOrNode": "Guest / Discover UI"
      },
      {
        "step": "02",
        "title": "Room Selection & Server Quote",
        "description": "Traveler chooses room types and rate plans; POST /api/quotes computes nightly tariffs, tax, and service fees.",
        "actorOrNode": "Hotel Detail / Pricing Module"
      },
      {
        "step": "03",
        "title": "Transactional Booking Hold",
        "description": "Authenticated user submits guest details; POST /api/bookings acquires a hotel FOR UPDATE lock and creates a Pending Payment hold.",
        "actorOrNode": "Bookings Module / MySQL InnoDB"
      },
      {
        "step": "04",
        "title": "Payment Initiation & Settlement",
        "description": "User completes LocalSandbox or Midtrans Snap checkout; verified settlement generates an unpredictable booking code and confirms inventory.",
        "actorOrNode": "Payments Module / Gateway"
      },
      {
        "step": "05",
        "title": "Front-Desk Check-In & Unit Assignment",
        "description": "FrontDesk verifies identity reference and assigns an Inspected physical room unit on or after the hotel check-in time.",
        "actorOrNode": "FrontDesk / Manager Workspace"
      },
      {
        "step": "06",
        "title": "Check-Out & Housekeeping Turnover",
        "description": "Settled folio transitions booking to Checked-out, spawns a To Clean housekeeping task, and returns unit to Ready after inspection.",
        "actorOrNode": "Housekeeping / OperationsWorker"
      }
    ]
  },
  "systemArchitecture": {
    "summary": "HotelEase runs as a four-container Docker Compose topology pairing an Nginx-fronted Angular 21 client with an ASP.NET Core 10 modular monolith, a MySQL 8.4 InnoDB relational database, persistent media volume storage, and a background operations worker connected to Mailpit SMTP.",
    "layers": [
      {
        "name": "Client & Edge Proxy Layer",
        "role": "Serves the compiled Angular 21 SPA, enforces CSP and security headers, and proxies /api and /media traffic.",
        "components": ["Angular 21 SPA", "Nginx Reverse Proxy", "Route Guards"]
      },
      {
        "name": "Application & Domain Modules Layer",
        "role": "Executes Minimal API endpoints, RBAC validation, decimal IDR pricing, and transactional booking workflows.",
        "components": ["Identity & Catalog", "Bookings & BookingChanges", "Payments & Pricing", "Management, Reporting & Administration"]
      },
      {
        "name": "Background Processing & Notification Layer",
        "role": "Expires overdue Pending Payment holds every 20 seconds and delivers persistent SMTP outbox messages.",
        "components": ["OperationsWorker", "PeriodicTimer", "Mailpit SMTP Client"]
      },
      {
        "name": "Persistence & Storage Layer",
        "role": "Provides ACID row-level hotel locking, audit trails, nightly inventory history, and local media storage.",
        "components": ["MySQL 8.4 InnoDB", "Dapper Data Access", "Media Docker Volume"]
      }
    ]
  },
  "databaseDataFlow": {
    "type": "Database Schema / ERD",
    "summary": "Relational MySQL 8.4 InnoDB schema separating hotel catalogs, sellable room types, physical room units, immutable booking price snapshots, idempotent payment events, housekeeping tasks, and audit logs.",
    "entitiesOrPipelines": [
      {
        "name": "Users & HotelUsers",
        "type": "Table",
        "fields": ["Id", "Email", "PasswordHash", "Role", "Active", "Verified", "HotelId"]
      },
      {
        "name": "Hotels & RoomTypes",
        "type": "Table",
        "fields": ["Id", "Slug", "Status", "Timezone", "TaxPercent", "ServicePercent", "BasePrice", "WeekendPrice"]
      },
      {
        "name": "Rooms & RoomInventoryHistory",
        "type": "Table",
        "fields": ["Id", "HotelId", "RoomTypeId", "Number", "Status", "HousekeepingStatus", "EffectiveDate", "Sellable"]
      },
      {
        "name": "Bookings & BookingRooms",
        "type": "Table",
        "fields": ["Id", "Code", "CheckIn", "CheckOut", "Status", "Total", "ExpiresAt", "PriceSnapshot"]
      },
      {
        "name": "Payments, PaymentEvents & Refunds",
        "type": "Table",
        "fields": ["Reference", "Provider", "Amount", "Status", "EventKey", "Payload", "Reason", "ProcessedAt"]
      },
      {
        "name": "HousekeepingTasks, Notifications & AuditLogs",
        "type": "Table",
        "fields": ["RoomId", "AssignedTo", "Status", "Subject", "Attempts", "ActorId", "Action", "Detail"]
      }
    ]
  },
  "technicalImplementation": [
    {
      "category": "Concurrency",
      "title": "Per-Hotel InnoDB Row-Level Locking",
      "description": "Every booking creation, cancellation, date change, room block, and front-desk state transition executes inside a READ COMMITTED transaction acquiring SELECT Id FROM Hotels WHERE Id=@hotelId FOR UPDATE to serialize concurrent writes across API instances.",
      "badge": "ACID Locking"
    },
    {
      "category": "Financial Precision",
      "title": "Integer IDR Decimal Arithmetic & Rate Snapshots",
      "description": "All monetary values use C# decimal and MySQL DECIMAL(18,0) with AwayFromZero rounding, persisting per-night tariffs, rate plans, and cancellation hours inside BookingRooms.PriceSnapshot JSON so later rate changes never affect existing bookings.",
      "badge": "Decimal Safe"
    },
    {
      "category": "Payment Integrity",
      "title": "SHA-512 Webhook Verification & Idempotent Events",
      "description": "Midtrans callbacks validate SHA-512 signatures against order ID, status code, gross amount, and server key, while unique PaymentEvents.EventKey constraints prevent duplicate settlements and convert late payments on cancelled bookings into Pending refunds.",
      "badge": "Idempotent"
    },
    {
      "category": "Security",
      "title": "PBKDF2-SHA256 Auth, Token Hashing & CSP",
      "description": "Passwords use 600,000-iteration PBKDF2-SHA256 with constant-time verification; 256-bit Bearer tokens are stored strictly as SHA-256 hashes with 8-hour TTL; Nginx enforces strict CSP and X-Frame-Options headers; auth routes apply 30 req/min rate limiting.",
      "badge": "Hardened Auth"
    },
    {
      "category": "Verification",
      "title": "49-Check HTTP & MySQL Acceptance Test Suite",
      "description": "Validated end-to-end against live Docker Compose MySQL containers, including a 12-thread concurrent contention test for the last available room unit, forged webhook rejection, and zero npm audit vulnerabilities.",
      "badge": "49 Checks Passed"
    }
  ],
  "primaryTechSpecs": {
    "programmingLanguage": "C# & TypeScript",
    "framework": "ASP.NET Core & Angular",
    "database": "MySQL"
  },
  "architectureQuality": {
    "badges": [
      "Transactional Inventory Lock",
      "Role Scoped RBAC",
      "Idempotent Webhook Flow",
      "Immutable Audit Trail"
    ]
  }
}
```
