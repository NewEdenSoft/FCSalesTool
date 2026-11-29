# OmegaWatch Design Spec

The single source of truth for how OmegaWatch looks and behaves. Read this before building or changing any UI. Tokens live in `tokens.css` (CSS variables), `tokens.json` (raw values) and `tailwind.preset.js` (Tailwind). Never hard-code a color, size or font that exists as a token.

**In the web app (Tailwind v4):** `web/src/styles/app.css` imports `tokens.css` and maps every token to a utility (`bg-ow-surface`, `text-ow-muted`, `font-heading`, `text-h1`, `rounded-panel`, `max-w-content`, breakpoints `sm/md/lg/xl`). `tailwind.preset.js` is the equivalent for Tailwind v3 projects and is not used by the app. Shared class recipes for buttons, panels and tags live in `web/src/components/ui.ts`.

The design canvas these rules came from: https://claude.ai/artifact/GykVXk8av1SUrdSKtdDKu7

---

## 1. Principles

1. **The number is the hero.** Every screen leads with the one figure the user came for (real cost per month, total, saving). Numbers are big, monospaced and amber when they are "the best".
2. **Honest data.** Every price shows where it came from and when it ends. Never invent or estimate a figure in the UI. If a value is missing, show `—` or a "not available" state, never a guess.
3. **Calm, dark, instrument-panel.** Dark navy ground, flat panels separated by 1 px borders. No gradients, glows, glassmorphism, emoji or decorative space imagery.
4. **One accent means one thing.** Amber = best value / primary action. Cyan = PLEX (in-game currency) and savings. Nothing else gets color.
5. **Accessible by default.** Real `<button>`, `<a>`, `<input>` + `<label>`. Text contrast ≥ 4.5:1. Touch targets ≥ 44 px. Everything works by keyboard and at 360 px wide.

---

## 2. Tokens

### Color

| Token | Hex | Use |
|---|---|---|
| `--ow-bg` | `#0A0E13` | Page background, inputs |
| `--ow-surface` | `#11171F` | Panels, cards, table body |
| `--ow-surface-raised` | `#161E28` | Active nav item, secondary buttons, hover rows |
| `--ow-surface-highlight` | `#1A1710` | Background of the "best value" table row |
| `--ow-border` | `#222D3A` | All 1 px borders and dividers |
| `--ow-border-strong` | `#3A4757` | Neutral bars in charts, inactive timeline dots |
| `--ow-text` | `#E6EBF1` | Primary text |
| `--ow-text-muted` | `#93A1B2` | Secondary text, labels, table headers (passes 4.5:1 on bg and surface) |
| `--ow-text-on-accent` | `#0A0E13` | Text on amber |
| `--ow-accent` | `#F2A93B` | Best value, primary buttons, focus ring, selected controls, links |
| `--ow-accent-hover` | `#FFC566` | Hover state of amber |
| `--ow-plex` | `#6CC6F0` | PLEX amounts, savings, info states |
| `--ow-plex-border` | `#2B5A70` | Outline of PLEX / "Limited time" tags |
| `--ow-danger` | `#F0857A` | Form errors, expired/failed states only |

Rules:
- Amber appears **at most once per region** as a highlight (one best row, one best card, one primary button per form).
- Never put muted text on `--ow-surface-highlight` at sizes under 14 px.
- Charts: neutral series `--ow-border-strong`, highlighted series `--ow-accent`, PLEX series `--ow-plex`. Never rely on hue alone; label values directly.

### Typography

Fonts (Google Fonts): **Space Grotesk** 500/600/700 (headings), **Inter** 400/500/600 (body/UI), **JetBrains Mono** 400/600 (every price, count, date-time and number).

```html
<link href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600&family=JetBrains+Mono:wght@400;600&family=Space+Grotesk:wght@500;600;700&display=swap" rel="stylesheet">
```

| Token | Size / line-height | Font, weight | Use |
|---|---|---|---|
| `display` | 56 / 1.05, −0.02em | Space Grotesk 700 | Home hero headline (one per site) |
| `h1` | 44 / 1.1, −0.02em | Space Grotesk 700 | Page title |
| `h2` | 28 / 1.2 | Space Grotesk 600 | Section title |
| `h3` | 20 / 1.3 | Space Grotesk 600 | Card / panel title |
| `h4` | 18 / 1.3 | Space Grotesk 600 | Small card title |
| `body-lg` | 17–18 / 1.5 | Inter 400 | Page intro text |
| `body` | 15 / 1.5 | Inter 400 | Default |
| `body-sm` | 14 / 1.5 | Inter 400 | Table cells, secondary info |
| `caption` | 13 / 1.4 | Inter 400 | Footnotes, helper text |
| `eyebrow` | 12–13, 0.08em, UPPERCASE | JetBrains Mono 400 | Labels above headings, table headers |
| `num-xl` | 52 / 1 | JetBrains Mono 600 | Hero figure (best price, calculator total) |
| `num-lg` | 22–28 | JetBrains Mono 600 | Stats, secondary figures |
| `num` | 14–15 | JetBrains Mono 400/600 | Prices in tables |

Use `font-variant-numeric: tabular-nums` on all numbers so columns line up.

### Spacing, radius, layout

- 4 px base, mostly 8 px steps: `4, 8, 12, 16, 20, 24, 28, 32, 40, 48, 56, 80`.
- Radius: `4` tags, `7–8` controls and buttons, `10` panels and cards, `50%` dots.
- Content max width **1200 px**, side padding 24 px (16 px under 480 px).
- Page top padding 48–56 px, bottom 80 px. Gap between page sections 32–40 px. Gap inside panels 16–24 px. Panel padding 24 px (28 px for hero cards).
- Breakpoints: `sm 480`, `md 768`, `lg 1024`, `xl 1280`. Layouts are flex-wrap based, so most components need no breakpoint at all.

### Elevation and motion

- No shadows. Separation is borders + surface steps.
- The only "inset" effect: the best table row gets a 3 px amber bar on its left (`box-shadow: inset 3px 0 0 var(--ow-accent)`).
- Transitions: 120 ms ease-out on color/background only. No layout animation. Respect `prefers-reduced-motion`.

### Focus

All interactive elements: `outline: 2px solid var(--ow-accent); outline-offset: 2px` on `:focus-visible`. Never remove focus styles.

---

## 3. Components

Class names below are suggestions (BEM-ish, `ow-` prefix). Match the structure and tokens; the framework is up to the project.

### App header
- Full-width, bottom border `--ow-border`. Inner row max 1200 px, padding 16/24, `flex-wrap`, space-between.
- Left: logo (hexagon outline + circle, 28 px, amber stroke 2 px) + wordmark "OmegaWatch" Space Grotesk 700 20 px.
- Center: nav links, 10/14 padding, radius 8, Inter 500. Inactive `--ow-text-muted`; active has `--ow-surface-raised` background, `--ow-text`, and `aria-current="page"`. Links to signed-in pages (Settings) appear only when signed in, after the public ones.
- Right: currency `<select>` (44 px tall, labelled) + primary button "Get deal alerts" + **account chip** (see below).
- Under 768 px: nav wraps under the logo row; no hamburger needed until there are more than 5 links.

### Buttons
| Variant | Style |
|---|---|
| Primary | bg `--ow-accent`, text `--ow-text-on-accent`, 600, height 44 (48 for main CTAs), padding 0 18, radius 8. Hover `--ow-accent-hover`. |
| Secondary | bg `--ow-surface-raised`, 1 px `--ow-border`, text `--ow-text`. Hover border `--ow-border-strong`. |
| Ghost / table action | transparent, 1 px `--ow-border`, height 40, 14 px 500. |
| Icon button | 44×44, secondary style, needs `aria-label`. |
External links (to the EVE Store) are `<a>` styled as buttons, with `target="_blank" rel="noopener"` and an "opens in new tab" hint for screen readers.

### Segmented control (filters)
- Container: `--ow-surface`, 1 px border, radius 10, padding 4, gap 4, `role="group"` + `aria-label`.
- Options: `<button aria-pressed>`, min-height 40, padding 0 14, radius 7, 14 px 500. Off: transparent, muted text. On: amber bg, dark text.
- Wraps on small screens. Used for: Pay with (Cash / PLEX; ISK from v0.4), Length (All / 1 / 3 / 6 / 12 / 24 mo).
- Filter state is mirrored in the URL query (`?pay=cash&months=12`) so views can be shared.

### Panel / card
- `--ow-surface`, 1 px `--ow-border`, radius 10, padding 24, flex column gap 8–16.
- **Highlight card** (best deal, calculator result): border `--ow-accent` instead of `--ow-border`, padding 28. Only one per screen.
- **Step card** (how-it-works): eyebrow number `01` in amber mono, h4 title, muted body.

### Best unit cost card
The home page's highlight card. A 24-month offer always has the lowest cost per month, so the card shows the best current **unit cost** for each kind of content against its price history, not one "best deal".
Order: eyebrow "Best prices now" (amber) → three rows, one each for Omega (per month), PLEX (per 100) and skill points (per 100k), separated by top borders. Each row: label (muted) → `num-lg` unit cost (the row with the deepest drop below its typical price is amber; at most one) → the offer it comes from + end date (muted) → a price-history line, e.g. "lowest in 24 months · typical $3.60". PLEX figures are cyan. Each row links to the offer's source with "Open in EVE Store" (ghost button).
- State facts only ("lowest in 24 months", "−25% vs list price"). Never "buy now", "wait" or "not a real sale".
- A row with no offer recorded shows `—` and "No offer recorded". If no row has data: regular panel, not highlight, muted eyebrow, h3 "No live offers recorded yet", one muted sentence on what will appear.

### Deals table
- Wrapper: panel styling with `overflow-x: auto`; inner min-width 980 px so it scrolls rather than squashes on phones. Use a real `<table>` in production (the mock uses grid).
- Columns: Offer · Where · Length · Price · Bonus · Real $/mo (or PLEX/mo, ISK/mo) · vs list · Ends · action.
- Header: eyebrow style, muted, 12/20 padding, bottom border.
- Rows: 16/20 padding, bottom border, vertically centered. Numbers in mono. Bonus in cyan. Hover: `--ow-surface-raised`.
- Best row (lowest cost per month in current filter): `--ow-surface-highlight` bg, amber inset bar, cost per month amber 600, "Best value" tag.
- Tags under the offer name: **Best value** (amber fill, dark text) and **Limited time** (cyan text, `--ow-plex-border` outline). 11 px mono uppercase, radius 4.
- Empty state: centered muted sentence in the table body ("No offers at this length for this payment method.").
- Footnote under the table (caption, muted) explains the formula for the current pay mode.
- Phone (< 768 px) alternative allowed: render each row as a stacked card (name + tags, then cost per month large, then a 2-col grid of the other fields).

### Stat
Mono `num-lg` value above a 13 px muted label. Used in a wrapping row with gap 24. With no data the value is `—`.

### Form fields
- Label above, Inter 600 15 px. Optional marker in muted 400.
- Input: height 44, padding 0 12, bg `--ow-bg`, 1 px `--ow-border`, radius 8, text `--ow-text`, placeholder `--ow-text-muted`.
- Helper text under: caption, muted. Error: caption in `--ow-danger`, input border `--ow-danger`, linked via `aria-describedby`.
- **Select**: a native `<select>` with the same label, size, colors, helper and error as the input.
- **Number input**: `type="number"` with `inputmode="numeric"`, value in mono (`num`). State the allowed range in the helper text. For values typed directly or with a wide range; use the stepper for small adjustments.
- **Checkbox card**: whole row is the `<label>`, padding 12/14, bg `--ow-bg`, border, radius 8; 20 px checkbox with amber `accent-color`; title 500 + muted description.
- **Range slider**: full width, amber `accent-color`, 44 px hit area; current value shown top-right of the label row in amber mono; tick labels under it in muted mono 12 px.
- **Stepper**: icon button − / value in mono 22 px / icon button +.

### Status / confirmation
Panel with 1 px `--ow-plex` border, `role="status"`, h3 + muted body + secondary button (optional).
- After saving a form that stays on screen, it sits below the submit button and goes away at the next edit.

### Load error
For content a panel couldn't fetch: in the panel, in place of the content, a `role="alert"` line in `--ow-danger` 14 px saying what couldn't be loaded, then a secondary "Try again" button. While loading, the same spot holds one muted sentence ("Loading your settings…").

### Avatar
- Round (50%), 32 px in lists and the header, 64 px on the account page. 1 px `--ow-border`, `--ow-surface-raised` behind.
- Shows the portrait of the account's chosen EVE character (`images.evetech.net`). With no character, or if the image fails, show 1–2 initials in Space Grotesk 600 on `--ow-surface-raised`.
- Always decorative (`alt=""`): the name is shown next to it.

### Account chip (header)
- Signed out: secondary button "Sign in" (amber is kept for the page's primary CTA).
- Signed in: a link to `/account`, 44 px tall, radius 8, padding 0 8: 32 px avatar + display name (Inter 500, truncated at ~220 px). Hover/active: `--ow-surface-raised` background.
- While the session is loading, reserve the space (no layout jump, no flash of "Sign in").

### Sign-in options
- "Sign in with EVE Online" is a full-width **secondary** button (text only — no EVE logo, see §7), with a caption saying what we learn from EVE. The email form's submit is the one primary button.
- Between the two options: a divider row — 1 px `--ow-border` lines either side of a muted caption "or" (`role="separator"`).
- Form-level errors (wrong password, SSO failed) are a `role="alert"` line in `--ow-danger` 14 px above the form actions; field errors follow Form fields.
- "Check your inbox" and similar results use the Status / confirmation panel.

### Linked character row
Rows separated by top borders, 12 px padding: 32 px avatar + name (500, truncated) + actions on the right — "Avatar" tag (cyan outline, like Limited time) on the current avatar, otherwise a ghost "Use as avatar" button; ghost "Unlink". Action buttons carry the character name in visually hidden text.

### Bar chart (cost per month)
- Rows: 64 px mono label column + bars. Each bar 14 px tall, radius 3, width proportional to the max (the 1-month price). Value label right of the bar in mono 13 px.
- Two series max: list price (`--ow-border-strong`) and with bundle (`--ow-accent`). Legend with 12 px swatches, top right.
- For anything more complex, use a chart library themed with these tokens.

### Timeline list (recent offers)
Rows separated by top borders, 12 px padding: 10 px dot (amber = live, `--ow-border-strong` = past) + title 500 + muted "dates · status" line.

### Comparison card
The Subscription Planner's result: what covering the accounts costs at each set of prices. It is the screen's highlight card.
- Header row: eyebrow "Price comparison" (amber, an `<h2>`); a muted caption "Updating…" on the right while the result for newer inputs loads.
- One list row per set of prices ("Now", "List prices", then one per event tag, the latest sale first), separated by top borders, padding 16/12, wrapping, space-between: the row's name (h4) left; right, a `<dl>` of figures, each a muted caption above a mono value: **Total** (`num-xl`; amber on the "Now" row only), **Per account-month** (`num-lg`) and, on every row but "Now", **Difference to now** (`num-lg`, signed: `+$87.96`, `−$117.00`; neutral color either way).
- A sale row has the sale's title and its UTC dates (muted caption, dates in mono) under the name: "27 Nov 2025 – 2 Dec 2025 UTC", "~ " before an approximate date, "From 27 Nov 2025 UTC, end not known" without an end.
- **Selecting a row** shows its shopping lists. The row's name is a `<button aria-pressed>` (at least 44 px tall) stretched over the whole row; the row has `--ow-surface-raised` on hover and when selected, and the selected one says "Shopping lists shown below" (caption) so color isn't the only sign. "Now" starts selected, and is selected again while the chosen row has no lists.
- A set of prices that can't cover the need keeps its row: instead of figures and button, one muted sentence, "These accounts can't be covered at these prices."
- Footnote (caption, muted) under the rows says which purchase routes were priced and what isn't counted; with sale rows, also which prices those use.
- Facts only: no "buy now", "wait" or recommended row.

### Store check list
How fresh the prices behind a result are: the latest store check of each store the result buys from.
- A list labelled "Store checks" (`aria-label`), no panel: one caption, muted, line per store, gap 4. A store the result doesn't buy from isn't listed.
- "Account store prices last checked 14 Jun 2026, 18:30 UTC": the time in mono, in a `<time>`.
- Never checked: "Account store prices not checked yet".
- State the time only: no age warning or freshness colour.

### Account plan card
One account's shopping list for a comparison row. A regular panel, an `<article>` labelled by its title.
- Title: h4 "Account 1".
- One list row per product, separated by top borders, 12 px vertical padding, 14 px: left, `quantity ×` (mono) + product name (500) above the store name ("Account store" / "New Eden Store", muted); right, the price of one in mono 600, followed by a muted "each" when the quantity is more than 1.
- When the purchases give more than the days needed: caption, muted, "60 extra days of Omega beyond what you need." Nothing when they fit exactly.
- The cards sit under an h2 "Shopping lists" in a grid, `repeat(auto-fit, minmax(260px, 1fr))`, gap 16; one column on phones.
- Under that h2, one muted sentence names the prices the lists are at: "At today's prices.", "At list prices." or "At the prices of Black Friday 2025."

### Footer
Top border, muted 13 px, wrapping row: fan-site disclaimer left ("OmegaWatch is a fan site, not affiliated with CCP Games. EVE Online is a trademark of CCP hf.") and pricing note right. The disclaimer is required on every page.

---

## 4. Page templates

Every page = App header → `<main>` (max 1200, padding 48–56 / 24 / 80, flex column gap 32–40) → Footer.

1. **Hero + highlight** (home): row with `flex-wrap`; text column `flex: 999 1 520px` (eyebrow in cyan, display headline, body-lg intro, stats row) and highlight card `flex: 1 1 380px`.
2. **Filter + table** (any list of offers): section header row (h2 left, segmented controls right, wraps) → table panel → footnote.
3. **Sidebar form + results** (calculator, planner, settings, account): inputs panel `flex: 1 1 360px`, results column `flex: 999 1 560px` with highlight card first, then supporting panels. Stacks on phones with inputs first. A page with no result figure (settings) has no highlight card, only supporting panels.
4. **Form + aside** (alerts, sign-in, sign-up, password reset): page header (eyebrow + h1 + optional intro), then form panel `flex: 999 1 560px`, aside panel `flex: 1 1 340px`.
5. **Explainer grid**: h2 spanning all columns, then `grid-template-columns: repeat(auto-fit, minmax(260px, 1fr))` of step cards.
6. **Planner** (Subscription Planner): page header (eyebrow "Planner" in cyan, h1, body-lg intro), then template 3's row: the inputs panel (h2 as h3 size) `flex: 1 1 360px` and the results column `flex: 999 1 560px` with the comparison card first, then its store check list, then the shopping lists (account plan cards) of the row selected in the card.
   - The inputs have no submit button: the result follows them about 300 ms after the last edit, and they are mirrored in the URL so a plan can be bookmarked and shared.
   - The inputs start from the signed-in player's saved settings, otherwise from the built-in defaults; values in the URL win. Until it is known which, the inputs panel holds one muted sentence, "Loading your inputs…" (a URL that gives every input doesn't wait). If the settings can't be loaded, the defaults are used and a Load error above the inputs says so.
   - Editing never saves. Signed in, a secondary **Save as my settings** button sits under the inputs (Status / confirmation below it, a form-level error above it). If the session has ended, a `role="alert"` line with a "Sign in again" link takes the button's place.
   - The comparison card sits in an `aria-live="polite"` region. The previous result stays on screen while the next one loads.
   - First load: the results column holds a regular panel with one muted sentence, "Working out your plan…".
   - Inputs the API rejects: field errors under their inputs, and in place of the result a panel with a `role="alert"` line, "Check the marked inputs to see a plan." A need that can't be priced: the same panel with the API's explanation. Any other failure: Load error in a panel.

New pages should be composed from these templates before inventing new layouts.

---

## 5. Data & content rules

Terms follow [GLOSSARY.md](../GLOSSARY.md).

- **Cost per month** = `(price − bundle PLEX × PLEX list price per PLEX) ÷ months`. Bundle PLEX is valued at the normal account-store price of PLEX, not CCP's stated saving and not today's sale price. This is the default sort key.
- **Discount vs list price** = `1 − price / list price`. Show `—` when the product has no list price (sale-only bundles) and for list-price offers themselves.
- **Price history**: show the lowest and typical unit cost over the last 24 months next to current figures. Facts only; the site never advises buying or waiting.
- **Pay modes:** Cash (Account store, real money) and PLEX (New Eden Store, in game). ISK (PLEX cost × live PLEX market price) is added in v0.4, when market prices are polled. Column header and footnote change with the mode.
- No affiliate links, creator codes or retailer discounts: links go to CCP's own store.
- An offer is derived from list prices and sales (ADR 0001). The API's offer record has: `id, name, store, sourceUrl, months, price, currency, listPrice (null = sale only), bonusPlex, startsAt, endsAt (null = ongoing or not yet known), lastCheckedAt (latest store check)`. Hide offers past `endsAt` automatically.
- Dates: "26 Nov, 23:59 UTC" style in tables; always state UTC for end times. Show "Always available" for ongoing offers. A past time that may be years old (a store check) includes the year: "14 Jun 2026, 18:30 UTC".
- Money: currency symbol + 2 decimals (`$8.58`). PLEX: thousands separator + " PLEX" (`1,500 PLEX`). ISK: abbreviated with unit (`2.1B ISK`).
- Missing values render as `—`. Never show placeholder text like `[live ISK]` in production.
- Copy voice: short, direct, second person, EVE vocabulary where players use it (Omega, PLEX, ISK, capsuleer, Jita). No hype words ("insane", "epic").

---

## 6. Accessibility checklist

- Landmarks: `header`, `nav[aria-label]`, `main`, `footer`; one `h1` per page.
- Segmented options use `aria-pressed`; current nav link uses `aria-current="page"`.
- Tables use `<table>`, `<th scope="col">`, and a visually hidden caption.
- Icon-only buttons have `aria-label`; decorative SVGs have `aria-hidden="true"`.
- Live result figures (calculator total) sit in an `aria-live="polite"` region.
- Test at 360 px width and 200% zoom; nothing may clip or overlap.

---

## 7. Don'ts

- No EVE Online logos, CCP artwork, or in-game screenshots as decoration.
- No gradients, glows, drop shadows, blurred backgrounds, emoji, or colored left-border cards.
- No new accent colors. No amber on more than one thing per region.
- No numbers in proportional fonts.
- No fake data in production builds.
