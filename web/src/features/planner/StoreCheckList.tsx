import type { SubscriptionPlan } from '../../api/planner'
import { num } from '../../components/ui'
import { formatDateTime } from '../../lib/format'
import { STORE_NAMES } from './storeNames'

/** DESIGN.md §3 Store check list: how fresh the prices of each store the plan buys from are. */
export function StoreCheckList({ plan }: { plan: SubscriptionPlan }) {
  const used = storesUsed(plan)
  const checks = plan.storeChecks.filter((check) => used.has(check.store))

  return (
    <ul aria-label="Store checks" className="flex flex-col gap-1 text-caption text-ow-muted">
      {checks.map(({ store, checkedAt }) => (
        <li key={store}>
          {STORE_NAMES[store]} prices{' '}
          {checkedAt === null ? (
            'not checked yet'
          ) : (
            <>
              last checked{' '}
              <time dateTime={checkedAt} className={num}>
                {formatDateTime(checkedAt)}
              </time>
            </>
          )}
        </li>
      ))}
    </ul>
  )
}

/** The stores whose prices the plan's purchases are at, in any row. */
function storesUsed(plan: SubscriptionPlan) {
  return new Set(
    plan.rows.flatMap((row) => row.accounts.flatMap((account) => account.purchases.map((purchase) => purchase.store))),
  )
}
