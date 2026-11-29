# FCSalesTool — Project Plan

An EVE Online **subscription specials tracker**: record every **Sale** CCP runs (what, how much, when it starts and ends), show what today's prices cost compared with normal prices and recent sales, and say which recurring sales are expected next.

Terms in **bold** are defined in [GLOSSARY.md](../GLOSSARY.md); decisions that are hard to reverse are in [docs/adr/](adr/).

Status: planning · Last updated: 2026-11-29

---

## 1. Goals

1. **Record sales**: a clean history of Omega, PLEX, bundle and skillpoint prices in both **Stores**, with **List prices** and **Sale items** over time.
2. **Show expected sales**: for each recurring **Event tag**, when its sales happened in past years and what prices were then (ADR 0003).
3. **Subscription Planner**: what covering N accounts for M months costs at today's prices, compared with list prices, recent sales and expected sales (ADR 0002).
4. **Skillpoint Planner**: compare the **Unit cost** of skill points across all sources, against their **Price history**.

The site shows facts and leaves the choice to the buyer: it never says "buy now" or "wait".

### Non-goals (v1)

- Scraping CCP's store or news (fragile, possibly against ToS).
- Crowdsourced data entry.
- Automatic currency conversion.
- Price-forecasting models or sale probabilities (ADR 0003).
- Planning subscription renewals per account (ADR 0002).
- Selling or promoting products: no affiliate links, creator codes or retailer discounts.

---

## 2. Decisions

| Topic | Decision |
|---|---|
| Relationship to other projects | Standalone (no shared code with `NewEdenSoft.Hunters`) |
| Data entry | **Admin only**, via a protected admin area |
| Audience | **Public, multi-user** site |
| Authentication | **Local accounts** (ASP.NET Core Identity): sign in with **EVE SSO** and/or a **confirmed email + password**; `Admin` role for data entry (see 7.1) |
| Frontend | **React 19 + TypeScript** SPA (Vite), **Tailwind CSS v4**, **TanStack Router**, **TanStack Query** (see 2.1) |
| Backend | **.NET 10**, ASP.NET Core **Web API** (minimal APIs, OpenAPI) |
| Persistence | EF Core; **PostgreSQL** (also in local dev, via Aspire); API tests use in-memory SQLite |
| Currencies | **EUR and USD**, plus PLEX for the New Eden Store (ADR 0005); every price stored as `(amount, currency)` |
| Offers | Derived from list prices and sales, not stored (ADR 0001) |

### 2.1 Frontend architecture

**Why not Blazor Server:** its SignalR circuit makes every interaction a server round trip and loses UI state on disconnect, which is poor for users with high latency. A client-side SPA keeps the UI responsive and only calls the server for data.

- **React 19 + TypeScript**, built with **Vite**.
- **Tailwind CSS v4** via the `@tailwindcss/vite` plugin; design tokens in CSS (`@theme`), no `tailwind.config.js`.
- **TanStack Router** with file-based routes (`@tanstack/router-plugin`), fully type-safe params and search params. Planner inputs live in **search params**, so a plan is a shareable/bookmarkable URL.
- **TanStack Query** for all server state. Route `loader`s call `queryClient.ensureQueryData(...)` so data starts loading on navigation; components read it with `useSuspenseQuery`.
- **Typed API client generated from the backend's OpenAPI document** (e.g. `@hey-api/openapi-ts` or `openapi-typescript` + `openapi-fetch`), so C# DTO changes surface as TypeScript errors.
- **Planner recalculation:** inputs are debounced (~300 ms) and the result is a query keyed on the inputs (`placeholderData: keepPreviousData`), so the previous result stays on screen while the next one loads: one plain HTTP request per change, no persistent connection.

**Hosting shape:** one deployable. ASP.NET Core serves the built SPA from `wwwroot` with a fallback to `index.html`, and the API under `/api`. Same origin means cookie auth with no CORS. In development, Vite's dev server proxies `/api` and `/auth` to the ASP.NET Core app.

### 2.2 Currency handling

CCP currently charges the same amount regardless of currency (e.g. 14.95 USD = 14.95 EUR). We still store each price per currency so that a regional price change later is a data change, not a schema change.

- The admin entry form takes one amount and **pre-fills it for both currencies**; either can be overridden.
- Users choose their currency, EUR or USD, in settings; planners and comparisons use only **Account store** prices in that currency.
- `Currency` is an enum/lookup (`EUR`, `USD`, `PLEX`), so adding one later is trivial.
- **Rounding:** store full precision, round only for display.
  - Arithmetic, comparisons, the database (`numeric`, no fixed scale) and API responses all use the unrounded amount.
  - The UI rounds to 2 decimals, half away from zero, as the last step.
  - Totals and differences are computed from unrounded amounts, so a displayed total can differ by 0.01 from the sum of the displayed parts.
- **New Eden Store** prices are `Money` in the `PLEX` currency, in whole PLEX (ADR 0005). A product's store fixes which currencies its prices may use: EUR or USD in the Account store, PLEX in the New Eden Store.

---

## 3. Domain model

### 3.1 Entities

| Entity | Purpose | Key fields |
|---|---|---|
| **Product** | Something sold in one **Store** | `Id`, `Slug`, `Name`, `Store` (AccountStore, NewEdenStore), `Kind` (OmegaSub, PlexPack, Bundle, SkillPointPack, StarterPack, Other), `IsActive`, `PurchaseLimitPerAccount?` (starter packs are one per account). Contents are fixed: a pack whose contents change is a new product. A pack sold in both stores is two products. |
| **ProductContent** | What a product contains (a bundle has several rows) | `ProductId`, `ContentType` (OmegaDays, Plex, SkillPoints, Mct, SkillExtractor, Accelerator, Cosmetic, Other), `Quantity`; accelerators also store attribute bonus and duration in hours so their SP can be derived (see 3.3) |
| **ListPrice** | Regular (non-sale) price, valid over a date range | `ProductId`, price (per currency in the Account store, in PLEX in the New Eden Store), `ValidFrom`, `ValidTo?`: whole dates, both included. A product's ranges in one currency don't overlap. Optional: a product sold only during a sale has none. |
| **Sale** | A discount event as CCP announces it | `Id`, `Title`, `StartsAt`, `EndsAt?`, `StartIsApproximate`, `EndIsApproximate`, `EventTagId?`, `SourceUrl?`, `Notes`, `Screenshot?` (deferred to phase 5). One start and one end; discounts ending on different dates are separate sales. `EndsAt` may be empty only while the sale is live; a finished sale has an end date, possibly approximate. Recorded whenever CCP calls it a sale, whether or not it is cheaper. |
| **SaleItem** | One product and its price within a sale | `SaleId`, `ProductId`, price (per currency or in PLEX), `BonusContent?` (extras added for the sale, e.g. +10% PLEX or skins) |
| **EventTag** | Recurring occasion sales are grouped by | `Name`, `TypicalMonth?`. Managed by admins, seeded with Black Friday, Christmas, Anniversary, Summer, Fanfest, Other. |
| **StoreCheck** | An admin's confirmation that every price recorded for a store was correct at a time | `Store`, `CheckedAt`, `CheckedBy?`. Each backfilled sheet tab is one store check. Offers show the time of their store's latest check as "last checked". |
| **MarketPrice** | ISK price snapshot (PLEX, extractors, injectors, Hypercore) | `TypeId`, `Date`, `BuyPrice`, `SellPrice`, `Volume?`, `Source` (Esi, Manual; backfilled values are Manual) |
| **User** (`AppUser`) | Local account (Identity) | `Id`, `DisplayName`, `Email?`, `EmailConfirmed`, `PasswordHash?`, `AvatarCharacterId?`, `CreatedAt` |
| **LinkedCharacter** | EVE character that signs in to an account | `CharacterId` (PK), `UserId`, `Name`, `OwnerHash?`, `LinkedAt`, `LastSignInAt?` |
| **UserSettings** | Per-user planner inputs | `Currency`, `AccountCount`, `Months`, `MaxOneTimeSpend?`, `PlexOnHand`, `CharacterSp?` (Skillpoint Planner), alert preferences |
| **PriceAlert** | "Notify me when X drops below Y" | `UserId`, `Metric`, `Threshold`, `Currency` |

There is no per-account Omega expiry: the planner compares prices and does not plan renewals (ADR 0002).

### 3.2 Entity relationships

```mermaid
erDiagram
    Product ||--o{ ProductContent : contains
    Product ||--o{ ListPrice : "priced at"
    Product ||--o{ SaleItem : "discounted in"
    Sale ||--o{ SaleItem : includes
    EventTag ||--o{ Sale : groups
    User ||--o{ LinkedCharacter : "signs in with"
    User ||--|| UserSettings : has
    User ||--o{ PriceAlert : sets
```

`StoreCheck` and `MarketPrice` stand alone: a store check covers every product in its store at that time.

### 3.3 Offers and unit costs

An **Offer** is derived, never stored (ADR 0001): a product's price at a moment is its **Sale item** price if a sale covers it, otherwise its **List price**. A product with neither has no offer.

Offers are compared by **Unit cost**, per currency at a given date:

- **Cost per month** of Omega. For a bundle, the PLEX it contains is valued at the PLEX list price (the normal cost per PLEX in the account store) and subtracted first: `(price − bundle PLEX × PLEX list unit cost) ÷ months`.
- **Cost per PLEX**, from PLEX packs.
- **Cost per 100k SP**: direct SP plus accelerator SP. Accelerator SP = attribute bonus × duration, which depends on the character's Biology skill; we assume Biology 5 by default (configurable), as the backfill sheet does.

Other contents (skins, MCTs, extractors) are listed as "also included" and get no value. How the Skillpoint Planner treats Omega and PLEX inside an SP pack is decided in phase 4.

### 3.4 Price history and discounts

Every offer is shown against facts, never verdicts:

- **Discount vs list price**: `1 − price ÷ list price`, or `—` when the product has no list price.
- **Price history**: the lowest and typical (median) unit cost for that kind of content over a lookback window (default 24 months, configurable), so a price CCP has since dropped for good doesn't count against today's offers. Example: "PLEX: $2.63 per 100 · lowest in 24 months · typical $3.60".

---

## 4. Expected sales

CCP repeats sales around the same events every year. An **Expected sale** states what happened before; it gives no probability or price forecast (ADR 0003). The dataset will be small for a long time.

### 4.1 Recurrence per event tag

For each **Event tag** × product kind, from the sales in the lookback:

- Which of the past years the event happened ("3 of the last 3 years").
- The date range it ran in each year ("between 24 and 28 Nov").
- The unit costs during those sales ("PLEX then: $2.63–$2.80 per 100").

Approximate dates are shown as such ("~ 12 Nov").

### 4.2 Output

- Per event tag: *"Black Friday: happened 3 of the last 3 years, between 24 and 28 Nov. PLEX then: $2.63–$2.80 per 100. 12-month Omega then: $9.98–$10.42 per month."*
- An **upcoming sales calendar** of expected sales.
- Recomputed whenever a sale is recorded, and nightly.

### 4.3 Bootstrapping

Expected sales are only as good as the history. **Backfill past sales** during phase 1.

**Source:** a public [Google Sheet](https://docs.google.com/spreadsheets/d/1K2CEaO4P3hhAZFMcLy8_E4wtm_QHG8tQlsylVHvANgA) with ~42 store snapshots from Feb 2023 to Nov 2026: one tab per snapshot with USD store prices, NES PLEX prices, "sale" flags, free-text notes (sale end dates), and ISK market prices for PLEX, extractors, large injectors and Hypercore.

**Approach** (tracked in #13): tab layouts drift, so a one-off extraction script (`tools/backfill/`) produces draft JSON per tab; humans curate it into `data/backfill/*.json`; the admin bulk import loads it. Each tab becomes a **Store check**. Dates found in notes are exact; dates inferred only from snapshot dates are flagged approximate. The sheet's "sale" flags are kept as they are (a sale is what CCP calls one).

**Permission:** the sheet is third-party work. Permission and attribution must be agreed before backfilled data is shown publicly (#31).

---

## 5. Dashboard 1 — Subscription Planner

The planner answers "what would covering N accounts for M months cost at today's prices, and how does that compare?" (ADR 0002). It does not plan renewals.

### 5.1 Inputs (from user settings, editable on the page)

- Number of accounts (1–50)
- Months of Omega per account (1–36 whole months, the same for every account)
- Currency (EUR or USD)
- PLEX already on hand (0–1,000,000,000 whole PLEX)
- Optional maximum one-time spend (budget mode, after v0.2)

Inputs outside these bounds are rejected with `ProblemDetails`. A month is 30 days: `requiredDays = months × 30`. Without saved settings, the built-in defaults are USD, 1 account, 12 months and no PLEX on hand.

### 5.2 Comparison (the main result)

The same need priced several ways, side by side:

- **Now**: at today's offers.
- **At list prices**: as if no sale were running.
- **At each recent sale's prices**: the last sale of each event tag within the lookback ("if last Black Friday's prices come back").
- **Expected sales** (phase 3): when each of those sales happened in past years.

A sale row is priced as that sale started: its sale items, and for every other product the list price of that day. No other sale counts, even one that ran at the same time. A sale that hasn't started gives no row; of sales of one event tag that started together, the one ending last counts. A list or sale row whose prices can't cover the need stays in the comparison without figures; only an uncoverable "now" is an error. The lookback is configurable (`Planner:LookbackMonths`, default 24).

Example: *"Covering 3 accounts for 12 months: $432 now. At last Black Friday's prices: $315 (−$117)."* Each figure is a fact; the site gives no advice.

### 5.3 Optimisation model

Each figure is the cheapest combination of **Purchase routes** at that set of prices: Omega bought directly in the account store, or PLEX (alone or in a bundle, possibly in a PLEX sale) spent on Omega in the New Eden Store. PLEX is pooled and moves freely between accounts, so PLEX from one pack can pay for Omega on another account.

**Offers** `o` are every account-store product at the price set being evaluated, with price `c_o`, contents `days_o` (Omega days, bound to the account it is applied to) and `plex_o` (pooled). **NES Omega products** `n` (7 days to 24 months) have PLEX cost `p_n` and `days_n`.

**Variables**

- `x[o,a]`: integer, number of account-bound offer `o` applied to account `a`
- `y[o]`: integer, number of PLEX-only offer `o` bought
- `z[n,a]`: integer, number of NES Omega product `n` redeemed on account `a`

**Constraints**

- Coverage, per account: `Σ_o days_o · x[o,a] + Σ_n days_n · z[n,a] ≥ requiredDays`. Overshoot is allowed (a 24-month product may cover a 20-month need if it is cheaper) and shown as extra days on that account's shopping list.
- PLEX balance: `plexOnHand + Σ_o plex_o · (Σ_a x[o,a] + y[o]) ≥ Σ_n p_n · Σ_a z[n,a]`
- Purchase limits: `Σ_a x[o,a] + y[o] ≤ limit_o · accountCount` where a limit per account applies
- Budget (budget mode only): `Σ c_o · (Σ_a x[o,a] + y[o]) ≤ maxSpend`

**Objective**

- Minimise total cost. Ties are broken, in order, by least leftover PLEX, then fewest purchases, then a stable order by product slug.
- Budget mode: maximise covered account-days, with each account's coverage capped at `requiredDays` (a partly covered account counts; overshoot earns nothing). Ties are broken by lower cost, then the order above.

**Solver**: a hand-written exact solver in Application (ADR 0004). Because every account needs the same days, it lists the non-dominated coverage patterns for one account, chooses how many accounts use each by dynamic programming over accounts, PLEX balance and purchase-limited items, and covers any PLEX shortfall with the cheapest PLEX-only packs. Target: under 50 ms per solve at the largest inputs.

### 5.4 Outputs

- The **comparison** above, with the difference to "now" for each row.
- Total cost and cost per account-month for each row.
- **Leftover PLEX**, shown next to the total; its value is not subtracted.
- A **shopping list per account** explaining each row: what to buy and where to apply it, and how PLEX flows between accounts.
- Contents other than Omega and PLEX are listed as "also included".

---

## 6. Dashboard 2 — Skillpoint Planner

### 6.1 Inputs

- Target SP or a budget
- Currency, optional ISK budget
- Optionally the character's current SP (injector tiers depend on it)

### 6.2 Sources compared

| Source | Paid in | Conversion |
|---|---|---|
| SP packs and bundles (account store) | EUR/USD | direct |
| SP packs and accelerators (New Eden Store) | PLEX | PLEX → EUR/USD via the PLEX list unit cost |
| NES skill injectors | PLEX | as above |
| Market skill injectors | ISK | ISK → PLEX via the PLEX market price → EUR/USD |

A pack's SP is its direct SP plus accelerator SP (3.3). MCTs, extractors and skins are listed as "also included" with no value; an extractor's ISK value may be added later.

Large skill injectors yield fewer SP the more SP the character has (diminishing-returns tiers). The planner applies the tier for the entered character SP. *(Tier values to be confirmed against current game rules and stored as config, not hard-coded.)*

### 6.3 Outputs

- Cost per 100k SP per source, cheapest highlighted
- Each source against its **Price history** (lowest and typical in the lookback)
- Next expected SP sale (from section 4)

---

## 7. Users, settings, and alerts

- **Login:** EVE SSO or email + password. Accounts are local; EVE SSO only proves which character you are. No ESI scopes, and **no EVE tokens are stored**.
- **Roles:** `User` (default), `Admin` (data entry). The first admin is seeded from config by character ID.

### 7.1 Auth implementation

*Decided 2026-11-21: local email/password accounts are required, so we use ASP.NET Core Identity (password hashing, email tokens, lockout) instead of cookie + OAuth only.*

- **Identity** (`AddIdentityCore<AppUser>` + EF stores + `SignInManager`), cookie auth (`ow.auth`, HttpOnly, SameSite=Lax, Secure outside dev, 14-day sliding). Data-protection keys are stored in the database.
- **Accounts:** an account has an optional email + password and any number of **linked EVE characters**. Display name defaults to the character name (EVE sign-up) or the email address, and can be changed. The avatar is the portrait of a chosen linked character, else initials.
- **Email + password:** register → confirmation email → sign in (`RequireConfirmedEmail`). Passwords: min 10 characters, no composition rules; lockout after 5 failures for 15 min. Forgot/reset password by email (a reset also confirms the address). Register / forgot / resend never reveal whether an email has an account; registering an existing address emails its owner instead.
- **EVE SSO:** OAuth handler (`/auth/eve/login`, callback `/auth/eve/callback`). The access token (JWT) is validated against the SSO's JWKS (issuer, both audiences, lifetime) and then discarded. The first sign-in with an unknown character creates an account; later sign-ins find it via `LinkedCharacter`. A signed-in user links more characters with `/auth/eve/link`. A character belongs to one account; if its `owner` hash changes (character transferred), it is detached from the old account.
- **Account safety:** a character can't be unlinked if it is the account's only way to sign in (no password + confirmed email). Email changes take effect only after the new address is confirmed.
- **Endpoints:** `/api/auth/{register,login,logout,confirm-email,confirm-email-change,resend-confirmation,forgot-password,reset-password,providers}`; `/api/me` (GET, PATCH display name), `/api/me/avatar`, `/api/me/characters/{id}` (DELETE), `/api/me/password`, `/api/me/email`, `/api/me/settings` (GET, PUT: saved planner inputs, edited on `/settings`). Anonymous auth endpoints are rate-limited per IP.
- **BFF pattern:** the server does the whole OAuth flow; no tokens in the browser. Unauthenticated API calls return **401, not a redirect**.
- **CSRF:** SameSite=Lax cookies + a required `X-Requested-With` header on state-changing `/api` and `/auth` requests.
- **Email links** use `App:PublicBaseUrl` (required outside Development, so a forged `Host` header can't redirect reset links). Dev mail goes to a Mailpit container.
- **Roles from the database:** `Admin` (not built yet): an `IClaimsTransformation` or claims at sign-in, first admin seeded from config.
- **Frontend:** `/api/me` is a TanStack Query query (`null` when signed out); protected routes check it in `beforeLoad` and redirect to `/login?redirect=…`. Hiding admin UI is only for convenience; the API enforces access.
- **Settings** drive both dashboards; anonymous visitors see the dashboards with default settings.
- **Alerts** (phase 5): email or Discord webhook when a sale starts or a unit cost drops below a threshold.

---

## 8. Architecture

```
FCSalesTool.slnx
aspire.config.json
├─ src/
│  ├─ FCSalesTool.Domain          # entities, value objects (Money, Currency), enums
│  ├─ FCSalesTool.Application     # offers/unit costs, price history, planners, expected sales, use cases
│  ├─ FCSalesTool.Infrastructure  # EF Core DbContext, migrations, ESI client, jobs
│  ├─ FCSalesTool.Api             # minimal API endpoints, EVE SSO (BFF), serves SPA
│  ├─ FCSalesTool.AppHost         # Aspire AppHost: orchestrates postgres, api, web for local dev
│  └─ FCSalesTool.ServiceDefaults # OpenTelemetry, health checks, service discovery
├─ web/                                # React 19 + TS SPA (Vite, pnpm)
│  ├─ src/routes/                      # TanStack Router file-based routes
│  ├─ src/features/                    # planner/, skillpoints/, sales/, admin/, settings/
│  ├─ src/components/                  # shared UI (MoneyDisplay, SaleBadge, …)
│  ├─ src/api/                         # generated OpenAPI client + query option factories
│  └─ src/styles/app.css               # Tailwind v4 entry + @theme tokens
└─ tests/
   ├─ FCSalesTool.Domain.Tests
   ├─ FCSalesTool.Application.Tests   # planner + price history tests (most value here)
   └─ FCSalesTool.Api.Tests           # endpoint tests via WebApplicationFactory
```

Frontend tests: **Vitest + React Testing Library** for components, with `fetch` stubbed per test by `mockApi()`; optionally **Playwright** for a few end-to-end flows (login stubbed).

- **Money:** a `Money(decimal Amount, Currency Currency)` value object (EF Core complex type); arithmetic across currencies throws.
- **DbContext:** the normal scoped-per-request `DbContext` (fine for a Web API). Background jobs create their own scope.
- **API style:** minimal API endpoint groups (`/api/sales`, `/api/products`, `/api/planner/...`, `/api/admin/...`), DTOs separate from entities, `ProblemDetails` for errors, OpenAPI document generated at build for the TypeScript client. The offer record in DESIGN.md §5 is an API shape, not a table.
- **Indexes:** `Sale(StartsAt, EndsAt)`, `SaleItem(ProductId)`, `ListPrice(ProductId, Currency, ValidFrom)`, `StoreCheck(Store, CheckedAt)`, `MarketPrice(TypeId, Date)`: these back the "offer on date" and history queries.
- **Time:** inject `TimeProvider` everywhere "now" matters (offers, price history, expected sales). No `DateTime.UtcNow` in domain/application code, so planner and history tests are deterministic.
- **Planners, price history and expected sales are pure services** in `Application` (inputs in, result out, no DB access inside the algorithm). This is where most tests go.
- **Project conventions:** an `AGENTS.md` at the repo root covering both halves (API conventions, frontend folder layout, how to regenerate the API client, how to run dev).
- **Background jobs** (hosted services or Hangfire): ESI market price polling (daily), expected-sale recompute (nightly + on sale change), alert dispatch.
- **ESI:** public market endpoints only; respect cache headers and the user agent rules.
- **Local orchestration:** .NET Aspire (AppHost) runs Postgres (persistent container), the API, and the Vite dev server with service discovery and the Aspire dashboard for logs/traces.
- **Hosting:** TBD (see open questions). Aspire can publish to Docker Compose, Azure Container Apps, or Kubernetes, which keeps the target open.

---

## 9. UI component plans

State rules:

- **Server state** (sales, prices, plans, expected sales, `/api/me`) lives only in **TanStack Query**. Query keys and `queryOptions(...)` factories live in `src/api/`, one file per resource, shared by loaders and components.
- **Shareable UI state** (planner inputs, filters, selected currency) lives in **TanStack Router search params**, validated with a schema (e.g. Zod) in the route's `validateSearch`.
- **Local UI state** (open panels, form drafts) is plain `useState`.
- **Global client state**, when it is needed, uses **Zustand**; no other global state library. Never copy server data into Zustand; that stays in TanStack Query.
- **Browser-stored app settings** (e.g. theme, currency/planner defaults for anonymous visitors, dismissed banners) use a **Zustand store with the `persist` middleware** (localStorage). Each persisted store sets a unique `name`, a `version` with a `migrate` function, and `partialize` so only settings (not actions or transient state) are saved. Settings for logged-in users that must follow them across devices belong in the server-side `UserSettings` instead.
- Pages (route components) read data and pass it to presentational components as props; components report changes through callback props.

### 9.1 Subscription Planner (`/planner/subscription`)

```
SubscriptionPlannerPage      (reads search params → plan query; holds the input draft)
├── PlannerInputPanel        (accounts, months, currency, PLEX on hand)
├── PriceComparisonCard      (now vs list prices vs each recent sale; expected sales from v0.3)
└── AccountPlanList          (for the selected comparison row)
    └── AccountPlanCard      (shopping list for one account, PLEX flow, also included)
```

Flow: `PlannerInputPanel` → `onChange` → input draft → debounced `navigate({ search })` → `POST /api/planner/subscription` via TanStack Query, keyed on the inputs → result passed down. Defaults come from `UserSettings` (or anonymous defaults); edits on the page don't save unless the user chooses to.

### 9.2 Skillpoint Planner (`/planner/skillpoints`)

```
SkillpointPlannerPage        (owns: SpInput, SourceComparison, history stats)
├── SpInputPanel             (target SP or budget, character SP, currency)
├── SpSourceTable            (cost per 100k SP per source, cheapest highlighted)
│   └── SpSourceRow
├── PriceHistoryStat         (current vs lowest and typical in the lookback)
└── ExpectedSaleCard         (next expected SP sale)
```

### 9.3 Shared components

`MoneyDisplay`, `SaleBadge` (active / upcoming), `PriceHistoryStat`, `ExpectedSaleNote` ("3 of the last 3 years"), reused on history, calendar and both planners.

## 10. Roadmap

Each phase is a GitHub milestone; each feature is a parent issue with one sub-issue per PR (see CONTRIBUTING.md §2). Issue dependencies are set as "blocked by" links.

### Phase 1 — Foundation and data (`v0.1`)

- Done: solution skeleton, Aspire AppHost, home page, local accounts with EVE SSO and email (#1–#8), CI (#14)
- Foundation (#9): generated TypeScript API client, SPA served from `wwwroot`
- Domain model (#10): `Money`, product catalogue with stores, sales with sale items and event tags, store checks, market prices
- Admin data entry (#11): Admin role, products, list prices, sales + sale items, event tags, store checks
- Public sales pages (#12): current active sales (Cash and PLEX), sales history
- Seed and backfill (#13): bulk JSON import, extraction script, curated catalogue and 2023–2026 history, ISK market history, data permission

### Phase 2 — Subscription Planner (`v0.2`, #38)

- Decision: solver (#39, ADR 0004)
- Offer and unit-cost service, price history
- Optimiser over purchase routes; comparison of now vs list prices vs recent sales
- Planner API, user settings page, planner page with comparison and per-account shopping list
- Home page: best unit cost for Omega, PLEX and SP against price history
- After v0.2: budget mode (#43)

### Phase 3 — Expected sales (`v0.3`, #49)

- Recurrence per event tag (aware of approximate dates)
- Upcoming sales calendar
- Expected sales in the Subscription Planner comparison

### Phase 4 — Skillpoint Planner (`v0.4`, #50)

- ESI market price polling (PLEX, injectors); ISK pay mode
- Injector tier config
- SP dashboard with cost-per-SP comparison against price history

### Phase 5 — Polish (`v0.5`, #51)

- Price alerts (email/Discord)
- Price history charts
- Sale screenshots
- Public API / export (optional)

### Launch (`v1.0`, #52)

- Hosting, deploy pipeline, production config, legal and attribution pages, monitoring

Phases 3–5 and launch are single parent issues for now; they are broken down when the previous phase is underway.

---

## 11. Open questions

1. ~~**PLEX transfer cost**~~: resolved: PLEX is pooled and moves freely between accounts at no cost; no market or transfer fees (§5.3, §12).
2. ~~**Bridging subs**~~: resolved: dropped; the planner doesn't plan renewals (ADR 0002).
3. **Hosting**: Azure, VPS, other? Affects database, job setup and file storage. → #52
4. ~~**Historical data**~~: resolved: backfill from the snapshot sheet (§4.3); permission pending (#31).
5. **Catalogue check**: seed from the Nov 2026 snapshot and spot-check against the live store (#33); injector tiers in phase 4.
6. ~~**.NET test framework**~~: resolved: xUnit v3 on Microsoft.Testing.Platform.
7. **Frontend extras**: component primitives (shadcn/ui on Tailwind v4, or hand-rolled), forms (TanStack Form fits the stack; React Hook Form is the alternative), charts (Recharts or similar). Package manager: pnpm.
8. ~~**Third-party retailer discount**~~: resolved: not modelled; the site doesn't sell or promote products.
9. ~~**PLEX prices**~~: resolved: `Money` with a `PLEX` value of `Currency` (§2.2, ADR 0005).
10. **SP packs with Omega or PLEX**: how the Skillpoint Planner values those contents. → #50
11. ~~**Solver**~~: resolved: hand-written exact solver (§5.3, ADR 0004).

## 12. Assumptions

- Prices are as entered by admins; no automatic conversion between currencies.
- The product catalogue is data, not code: CCP changes it, admins update it.
- Omega time from a direct subscription is bound to the account it is purchased on; PLEX is transferable between accounts at no cost.
- 24-month Omega is always the cheapest per month, so the interesting question is how today's prices compare with other times, not which length to buy.
