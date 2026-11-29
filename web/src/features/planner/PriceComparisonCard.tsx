import type { ReactNode } from 'react'
import { rowKey, type ComparisonRow, type CoveredRow, type RowSale } from '../../api/planner'
import { eyebrow, num, panel } from '../../components/ui'
import { formatMoney, formatMoneyDifference, formatUtcDate } from '../../lib/format'

interface PriceComparisonCardProps {
  rows: ComparisonRow[]
  /** The `rowKey` of the row whose shopping lists show. */
  selectedKey: string
  onSelect: (key: string) => void
  updating: boolean
}

/** DESIGN.md §3 Comparison card: the planner's result, one row for every set of prices. */
export function PriceComparisonCard({ rows, selectedKey, onSelect, updating }: PriceComparisonCardProps) {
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
          <Row
            key={rowKey(row)}
            row={row}
            selected={rowKey(row) === selectedKey}
            onSelect={() => onSelect(rowKey(row))}
          />
        ))}
      </ul>

      <p className="text-caption text-ow-muted">
        The cheapest direct Omega subscriptions from the Account store that cover every account. PLEX on hand isn’t
        counted yet.
      </p>
      {rows.some((row) => row.sale) && (
        <p className="text-caption text-ow-muted">
          A sale row uses the prices of the most recent sale of its kind, and the list prices of the day it started.
        </p>
      )}
    </section>
  )
}

function Row({ row, selected, onSelect }: { row: ComparisonRow; selected: boolean; onSelect: () => void }) {
  // The whole of a row that has shopping lists selects it: its button stretches over the row.
  const interaction = row.coverable ? `transition-colors hover:bg-ow-raised ${selected ? 'bg-ow-raised' : ''}` : ''

  return (
    <li
      className={`relative flex flex-wrap items-end justify-between gap-4 border-t border-ow-border px-3 py-4 ${interaction}`}
    >
      <div className="flex min-w-0 flex-col gap-1">
        <h3 className="text-h4 font-semibold">
          {row.coverable ? (
            <button
              type="button"
              aria-pressed={selected}
              onClick={onSelect}
              className="min-h-11 cursor-pointer text-left after:absolute after:inset-0"
            >
              {row.label}
            </button>
          ) : (
            row.label
          )}
        </h3>
        {row.sale && <SaleReference sale={row.sale} />}
        {selected && <p className="text-caption">Shopping lists shown below</p>}
      </div>
      {row.coverable ? (
        <Figures row={row} />
      ) : (
        <p className="text-body-sm text-ow-muted">These accounts can’t be covered at these prices.</p>
      )}
    </li>
  )
}

/** Which sale a sale row means. */
function SaleReference({ sale }: { sale: RowSale }) {
  const start = <SaleDate at={sale.startsAt} approximate={sale.startIsApproximate} />

  return (
    <div className="text-caption text-ow-muted">
      <p>{sale.title}</p>
      <p>
        {sale.endsAt === null ? (
          <>From {start} UTC, end not known</>
        ) : (
          <>
            {start} – <SaleDate at={sale.endsAt} approximate={sale.endIsApproximate} /> UTC
          </>
        )}
      </p>
    </div>
  )
}

function SaleDate({ at, approximate }: { at: string; approximate: boolean }) {
  return (
    <time dateTime={at} className={num}>
      {approximate && '~ '}
      {formatUtcDate(at)}
    </time>
  )
}

function Figures({ row }: { row: CoveredRow }) {
  const { total, costPerAccountMonth, differenceToNow } = row
  // Amber is for what can be bought today.
  const isNow = row.kind === 'now'

  return (
    <dl className="flex flex-wrap items-end gap-6">
      <Figure label="Total" className={isNow ? 'text-num-xl text-ow-accent' : 'text-num-xl'}>
        {formatMoney(total.amount, total.currency)}
      </Figure>
      <Figure label="Per account-month" className="text-num-lg">
        {formatMoney(costPerAccountMonth.amount, costPerAccountMonth.currency)}
      </Figure>
      {!isNow && (
        <Figure label="Difference to now" className="text-num-lg">
          {formatMoneyDifference(differenceToNow.amount, differenceToNow.currency)}
        </Figure>
      )}
    </dl>
  )
}

function Figure({ label, className, children }: { label: string; className: string; children: ReactNode }) {
  return (
    <div className="flex flex-col gap-1">
      <dt className="text-caption text-ow-muted">{label}</dt>
      <dd className={`${num} font-semibold ${className}`}>{children}</dd>
    </div>
  )
}
