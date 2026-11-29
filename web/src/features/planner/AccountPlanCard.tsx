import { useId } from 'react'
import type { AccountPlan, PlanPurchase, Store } from '../../api/planner'
import { num, panel } from '../../components/ui'
import { formatMoney } from '../../lib/format'

const STORE_NAMES: Record<Store, string> = { AccountStore: 'Account store', NewEdenStore: 'New Eden Store' }

/** DESIGN.md §3 Account plan card: one account's shopping list. */
export function AccountPlanCard({ account }: { account: AccountPlan }) {
  const titleId = useId()

  return (
    <article aria-labelledby={titleId} className={panel.base}>
      <h3 id={titleId} className="text-h4 font-semibold">
        Account {account.accountNumber}
      </h3>
      <ul className="flex flex-col">
        {account.purchases.map((purchase) => (
          <PurchaseRow key={purchase.product.slug} purchase={purchase} />
        ))}
      </ul>
      {account.extraDays > 0 && (
        <p className="text-caption text-ow-muted">
          <span className={num}>{account.extraDays}</span> extra {account.extraDays === 1 ? 'day' : 'days'} of Omega
          beyond what you need.
        </p>
      )}
    </article>
  )
}

function PurchaseRow({ purchase }: { purchase: PlanPurchase }) {
  const { product, store, quantity, price } = purchase

  return (
    <li className="flex items-start justify-between gap-3 border-t border-ow-border py-3 text-body-sm">
      <div className="min-w-0">
        <p className="font-medium">
          <span className={num}>{quantity}</span> × {product.name}
        </p>
        <p className="text-ow-muted">{STORE_NAMES[store]}</p>
      </div>
      <p className={`${num} shrink-0 font-semibold`}>
        {formatMoney(price.amount, price.currency)}
        {quantity > 1 && <span className="font-normal text-ow-muted"> each</span>}
      </p>
    </li>
  )
}
