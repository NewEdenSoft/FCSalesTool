// Display formatting rules from design/DESIGN.md §5. Missing values always render as "—".

export const MISSING = '—'

export const CURRENCIES = ['USD', 'EUR'] as const
export type Currency = (typeof CURRENCIES)[number]

const moneyFormatters = new Map<string, Intl.NumberFormat>()

function moneyFormatter(currency: Currency, signDisplay: 'auto' | 'exceptZero'): Intl.NumberFormat {
  const key = `${currency} ${signDisplay}`
  let formatter = moneyFormatters.get(key)
  if (!formatter) {
    formatter = new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency,
      signDisplay,
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    })
    moneyFormatters.set(key, formatter)
  }
  return formatter
}

/** Currency symbol + 2 decimals: `$8.58`, `€8.58`. */
export function formatMoney(amount: number | null | undefined, currency: Currency): string {
  if (amount == null || !Number.isFinite(amount)) return MISSING
  return moneyFormatter(currency, 'auto').format(amount)
}

/** A difference between two prices: `+$8.58`, `−$8.58`, and `$0.00` when it rounds to nothing. */
export function formatMoneyDifference(amount: number | null | undefined, currency: Currency): string {
  if (amount == null || !Number.isFinite(amount)) return MISSING
  // A true minus sign, which is as wide as the plus and doesn't break the line.
  return moneyFormatter(currency, 'exceptZero').format(amount).replace('-', '−')
}

const integerFormatter = new Intl.NumberFormat('en-US', { maximumFractionDigits: 0 })

/** Thousands separator + " PLEX": `1,500 PLEX`. Zero or missing renders as "—". */
export function formatPlex(amount: number | null | undefined): string {
  if (amount == null || !Number.isFinite(amount) || amount === 0) return MISSING
  return `${integerFormatter.format(amount)} PLEX`
}

/** Abbreviated with unit: `2.1B ISK`, `850M ISK`. */
export function formatIsk(amount: number | null | undefined): string {
  if (amount == null || !Number.isFinite(amount)) return MISSING
  const units: [number, string][] = [
    [1e12, 'T'],
    [1e9, 'B'],
    [1e6, 'M'],
    [1e3, 'K'],
  ]
  for (const [size, suffix] of units) {
    if (Math.abs(amount) >= size) {
      const value = amount / size
      const digits = Math.abs(value) >= 100 ? 0 : 1
      return `${Number(value.toFixed(digits))}${suffix} ISK`
    }
  }
  return `${integerFormatter.format(amount)} ISK`
}

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']

/** End time in UTC: `26 Nov, 23:59 UTC`; `null` means the offer is ongoing. */
export function formatEndsAt(endsAt: string | Date | null): string {
  if (endsAt == null) return 'Always available'
  const date = typeof endsAt === 'string' ? new Date(endsAt) : endsAt
  if (Number.isNaN(date.getTime())) return MISSING
  return `${date.getUTCDate()} ${MONTHS[date.getUTCMonth()]}, ${utcTime(date)}`
}

/** A moment that may be years old, in UTC and with its year: `26 Nov 2025, 23:59 UTC`. */
export function formatDateTime(moment: string): string {
  const date = new Date(moment)
  if (Number.isNaN(date.getTime())) return MISSING
  return `${utcDate(date)}, ${utcTime(date)}`
}

/** The UTC date of a moment, with its year: `26 Nov 2025`. The text around it has to say that it is UTC. */
export function formatUtcDate(moment: string): string {
  const date = new Date(moment)
  return Number.isNaN(date.getTime()) ? MISSING : utcDate(date)
}

function utcDate(date: Date): string {
  return `${date.getUTCDate()} ${MONTHS[date.getUTCMonth()]} ${date.getUTCFullYear()}`
}

function utcTime(date: Date): string {
  const hh = String(date.getUTCHours()).padStart(2, '0')
  const mm = String(date.getUTCMinutes()).padStart(2, '0')
  return `${hh}:${mm} UTC`
}
