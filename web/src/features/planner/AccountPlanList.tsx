import type { CoveredRow } from '../../api/planner'
import { AccountPlanCard } from './AccountPlanCard'

/** The shopping lists behind one comparison row. */
export function AccountPlanList({ row }: { row: CoveredRow }) {
  return (
    <section aria-labelledby="shopping-lists-title" className="flex flex-col gap-4">
      <div className="flex flex-col gap-1">
        <h2 id="shopping-lists-title" className="text-h2 font-semibold">
          Shopping lists
        </h2>
        <p className="text-ow-muted">{pricesOf(row)}</p>
      </div>
      <div className="grid grid-cols-[repeat(auto-fit,minmax(min(260px,100%),1fr))] gap-4">
        {row.accounts.map((account) => (
          <AccountPlanCard key={account.accountNumber} account={account} />
        ))}
      </div>
    </section>
  )
}

/** Which prices the lists are at, so they can't be mistaken for what is on sale today. */
function pricesOf({ kind, sale }: CoveredRow): string {
  if (sale) return `At the prices of ${sale.title}.`
  return kind === 'list' ? 'At list prices.' : 'At today’s prices.'
}
