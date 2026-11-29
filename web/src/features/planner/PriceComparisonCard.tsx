import type { ComparisonRow, Money } from '../../api/planner'
import { eyebrow, num, panel } from '../../components/ui'
import { formatMoney } from '../../lib/format'

/** DESIGN.md §3 Comparison card: the planner's result, one row for every set of prices. */
export function PriceComparisonCard({ rows, updating }: { rows: ComparisonRow[]; updating: boolean }) {
  return (
    <section aria-labelledby="comparison-title" className={panel.highlight}>
      <div className="flex flex-wrap items-baseline justify-between gap-3">
        <h2 id="comparison-title" className={`${eyebrow} text-ow-accent`}>
          Price comparison
        </h2>
        {updating && <span className="text-caption text-ow-muted">Updating…</span>}
      </div>

      <ul className="flex flex-col">
        {rows.map((row) => (
          <li
            key={row.label}
            className="flex flex-wrap items-end justify-between gap-4 border-t border-ow-border py-4"
          >
            <h3 className="text-h4 font-semibold">{row.label}</h3>
            <dl className="flex flex-wrap items-end gap-6">
              <Figure label="Total" value={row.total} className="text-num-xl text-ow-accent" />
              <Figure label="Per account-month" value={row.costPerAccountMonth} className="text-num-lg" />
            </dl>
          </li>
        ))}
      </ul>

      <p className="text-caption text-ow-muted">
        The cheapest direct Omega subscriptions from the Account store that cover every account. PLEX on hand isn’t
        counted yet.
      </p>
    </section>
  )
}

function Figure({ label, value, className }: { label: string; value: Money; className: string }) {
  return (
    <div className="flex flex-col gap-1">
      <dt className="text-caption text-ow-muted">{label}</dt>
      <dd className={`${num} font-semibold ${className}`}>{formatMoney(value.amount, value.currency)}</dd>
    </div>
  )
}
