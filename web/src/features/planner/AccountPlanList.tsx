import type { ComparisonRow } from '../../api/planner'
import { AccountPlanCard } from './AccountPlanCard'

/** The shopping lists behind one comparison row. */
export function AccountPlanList({ row }: { row: ComparisonRow }) {
  return (
    <section aria-labelledby="shopping-lists-title" className="flex flex-col gap-4">
      <h2 id="shopping-lists-title" className="text-h2 font-semibold">
        Shopping lists
      </h2>
      <div className="grid grid-cols-[repeat(auto-fit,minmax(min(260px,100%),1fr))] gap-4">
        {row.accounts.map((account) => (
          <AccountPlanCard key={account.accountNumber} account={account} />
        ))}
      </div>
    </section>
  )
}
